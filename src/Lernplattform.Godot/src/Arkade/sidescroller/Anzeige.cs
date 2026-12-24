using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Alles, was flach ueber dem Meer liegt: Signalbalken, Abschnitt mit Pause, Ring am Bruch, Bildschirm-Stick und Tafeln.
/// Der Stick ist probeweise Godots <see cref="VirtualJoystick"/> (Antwort zu Meldung SS-1); er loest dieselben Aktionen aus wie Tastatur und Controller.
/// </summary>
public sealed partial class Anzeige : CanvasLayer
{
    private static readonly Color Grund = new(0f, 0.16f, 0.22f, 0.78f);
    private static readonly Color Hell = Color.FromHtml("#2fe0fa");

    private readonly IReadOnlyDictionary<string, string> _texte;
    private readonly Zeichenflaeche _flaeche;
    /// <summary>Nur die Flaeche zum Antippen: gezeichnet wird alles zusammen in <see cref="Zeichenflaeche"/> (wenige Zeichenaufrufe).</summary>
    private readonly Button _pause = new() { FocusMode = Control.FocusModeEnum.None, Flat = true };
    private readonly ColorRect _schleier = new() { Color = new Color(0f, 0.09f, 0.14f, 0.62f), Visible = false };
    private readonly CenterContainer _mitte = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private float _kastenMass;
    private ImageTexture? _kaesten;
    private readonly PanelContainer _tafel = new() { Visible = false };
    private Button? _erster;
    private readonly VirtualJoystick _stick = new();
    private readonly TouchScreenButton _greifarm = new() { Action = Tasten.Greifarm };
    private readonly TouchScreenButton _echolot = new() { Action = Tasten.Echolot };
    private const float Breite = 520;

    private Abschnitt _abschnitt = new();
    private Regeln? _regeln;
    private Camera3D? _kamera;
    private bool _finger;

    public event Action? PauseGedrueckt;

    public Anzeige(IReadOnlyDictionary<string, string> texte)
    {
        _texte = texte;
        _flaeche = new Zeichenflaeche(this);
    }

    /// <summary>Die Mission, deren Name oben steht.</summary>
    public Abschnitt Abschnitt
    {
        get => _abschnitt;
        set
        {
            _abschnitt = value;
            if (IsInsideTree())
            {
                Anordnen();
            }
        }
    }

    private float Mass => Mathf.Max(0.6f, GetViewport().GetVisibleRect().Size.Y / 720f);

    public bool Finger
    {
        get => _finger;
        set
        {
            _finger = value;
            FingerZeigen();
        }
    }

    public override void _Ready()
    {
        _flaeche.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_flaeche);
        AddChild(_stick);
        AddChild(_greifarm);
        AddChild(_echolot);
        _pause.Pressed += () => PauseGedrueckt?.Invoke();
        AddChild(_pause);
        _schleier.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_schleier);
        _mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _mitte.AddChild(_tafel);
        AddChild(_mitte);
        (_stick.ActionLeft, _stick.ActionRight, _stick.ActionUp, _stick.ActionDown) = (ArkadeBelegung.StickLinks, ArkadeBelegung.StickRechts, ArkadeBelegung.StickHoch, ArkadeBelegung.StickRunter);
        _stick.JoystickMode = VirtualJoystick.JoystickModeEnum.Dynamic;
        GetViewport().SizeChanged += Anordnen;
        Anordnen();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Anordnen;

    /// <summary>
    /// Alle Kaesten der Tafeln kommen aus einem Bild (nebeneinander: kleiner Kasten, Rahmen, grosser Kasten), und alle Schrift liegt eine Ebene darueber:
    /// so fasst Godot eine ganze Tafel in eine Handvoll Zeichenaufrufe, und mit der Welt dahinter bleibt auch jede Tafel unter der Grenze von 32.
    /// </summary>
    private StyleBoxTexture Kasten(Color farbe, float rand, Form form = Form.Knopf)
    {
        var m = Mass;
        var ecke = form == Form.Tafel ? 18 * m : 10 * m;
        if (_kastenMass != m)
        {
            (_kastenMass, _kaesten) = (m, ImageTexture.CreateFromImage(KaestenMalen(m)));
        }
        var feld = _kaesten!.GetHeight();
        var b = new StyleBoxTexture { Texture = _kaesten, RegionRect = new Rect2(feld * (int)form, 0, feld, feld), ModulateColor = farbe };
        b.SetTextureMarginAll(Mathf.Ceil(ecke) + 1);
        foreach (var (seite, breite) in new[] { (Side.Left, rand), (Side.Right, rand), (Side.Top, rand * 0.55f), (Side.Bottom, rand * 0.55f) })
        {
            b.SetContentMargin(seite, breite);
        }
        return b;
    }

    private enum Form { Knopf, Rahmen, Tafel }

    private static Image KaestenMalen(float m)
    {
        var feld = (2 * ((int)Mathf.Ceil(18 * m) + 1)) + 4;
        var bild = Image.CreateEmpty(feld * 3, feld, false, Image.Format.Rgba8);
        for (var x = 0; x < feld * 3; x++)
        {
            for (var y = 0; y < feld; y++)
            {
                var form = (Form)(x / feld);
                var (ecke, halb) = (form == Form.Tafel ? 18 * m : 10 * m, feld / 2f);
                var ab = new Vector2(Mathf.Max(0, Mathf.Abs((x % feld) + 0.5f - halb) - halb + ecke), Mathf.Max(0, Mathf.Abs(y + 0.5f - halb) - halb + ecke)).Length() - ecke;
                var deckung = Mathf.Clamp(0.5f - ab, 0f, 1f);
                bild.SetPixel(x, y, new Color(1, 1, 1, form == Form.Rahmen ? deckung - Mathf.Clamp(0.5f - ab - (3 * m), 0f, 1f) : deckung));
            }
        }
        return bild;
    }

    private void Anordnen()
    {
        var bild = GetViewport().GetVisibleRect().Size;
        // Aussparungen (Kameraloch) am Handy: nichts darunter legen
        var sicher = DisplayServer.GetDisplaySafeArea();
        var fenster = DisplayServer.WindowGetSize();
        var rand = (Links: 0f, Rechts: 0f);
        if (OS.HasFeature("mobile") && fenster.X > 0)
        {
            rand = (Mathf.Max(0, sicher.Position.X), Mathf.Max(0, fenster.X - sicher.End.X));
        }
        var m = Mass;
        _flaeche.RandLinks = rand.Links;
        // so breit wie der Name des Abschnitts, damit er nie unter das Pausezeichen laeuft
        _pause.Size = new Vector2(Mathf.Max(200 * m, ThemeDB.FallbackFont.GetStringSize(AbschnittText, HorizontalAlignment.Left, -1, LeistenGross).X + (74 * m)), 48 * m);
        _pause.Position = new Vector2(bild.X - rand.Rechts - _pause.Size.X - (22 * m), 20 * m);
        // Finger: Stick links, Greifarm innen, Echolot aussen (Konzept Abschnitt 4)
        _stick.JoystickSize = 170 * m;
        _stick.TipSize = 62 * m;
        _stick.Size = new Vector2(Mathf.Min(420 * m, bild.X * 0.4f), 330 * m);
        _stick.Position = new Vector2(rand.Links, bild.Y - _stick.Size.Y);
        _stick.InitialOffsetRatio = new Vector2(125 * m / _stick.Size.X, 1f - (115 * m / _stick.Size.Y));
        Knopf(_echolot, new Vector2(bild.X - rand.Rechts - (100 * m), bild.Y - (125 * m)), 62 * m);
        Knopf(_greifarm, new Vector2(bild.X - rand.Rechts - (250 * m), bild.Y - (90 * m)), 62 * m);
        FingerZeigen();

        static void Knopf(TouchScreenButton k, Vector2 mitte, float radius)
        {
            k.Shape = new CircleShape2D { Radius = radius * 1.15f };
            k.ShapeCentered = false;
            k.Position = mitte;
        }
    }

    /// <summary>Eine Groesse fuer alle Schrift ausser den Ueberschriften: jede weitere kostet einen Zeichenaufruf.</summary>
    private const float TextGross = 21;

    private int LeistenGross => (int)(TextGross * Mass);

    /// <summary>Fadenkreuz am Mauszeiger, gezeichnet mit der uebrigen Anzeige und darum ohne eigenen Zeichenaufruf.</summary>
    public bool Fadenkreuz { get; set; }

    private string AbschnittText => string.Format(_texte["abschnitt"], _abschnitt.Name, _abschnitt.Nummer);

    private void FingerZeigen()
    {
        var an = _finger && !_tafel.Visible;
        (_stick.Visible, _greifarm.Visible, _echolot.Visible) = (an, an, an);
        _flaeche.QueueRedraw();
    }

    public void Zeigen(Regeln r, Camera3D kamera)
    {
        (_regeln, _kamera) = (r, kamera);
        _flaeche.QueueRedraw();
    }

    /// <summary>Von wo bis wo zwischen Signal und Abschnittsnamen nichts liegt, in Bildpunkten.</summary>
    public Vector2 FreiOben() => new(SignalFeld.End.X, _pause.Position.X);

    private Rect2 SignalFeld => new(_flaeche.RandLinks + (22 * Mass), 20 * Mass,
        ThemeDB.FallbackFont.GetStringSize(_texte["signal"], HorizontalAlignment.Left, -1, LeistenGross).X + ((44 + ((_regeln?.Werte.Balken ?? 5) * 34)) * Mass), 48 * Mass);

    /// <summary>Alle Felder der Anzeige, die gerade im Bild sind (fuer die Pruefung der Schilder); die Punkte so breit wie der Abschnittsname.</summary>
    public IEnumerable<(string Name, Rect2 Wo)> Felder()
    {
        if (_tafel.Visible)
        {
            yield break;
        }
        yield return ("Signal", SignalFeld);
        yield return ("Abschnitt", new Rect2(_pause.Position, _pause.Size));
        yield return ("Punkte", new Rect2(_pause.Position + new Vector2(0, _pause.Size.Y + (6 * Mass)), _pause.Size.X, 36 * Mass));
        if (_stick.Visible)
        {
            yield return ("Stick", new Rect2(_stick.Position, _stick.Size));
            foreach (var k in new[] { _greifarm, _echolot })
            {
                yield return ("Knopf", new Rect2(k.Position - (Vector2.One * 62 * Mass), Vector2.One * 124 * Mass));
            }
        }
    }

    // ---------- Tafeln ----------

    public void TafelZeigen(string titel, IReadOnlyList<string> zeilen, bool mitBedienung, params (string Text, Action Tun)[] knoepfe)
    {
        foreach (var k in _tafel.GetChildren())
        {
            _tafel.RemoveChild(k);
            k.QueueFree();
        }
        var m = Mass;
        _tafel.AddThemeStyleboxOverride("panel", Kasten(new Color(0.01f, 0.2f, 0.28f, 0.96f), 34 * m, Form.Tafel));
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", (int)(12 * m));
        spalte.CustomMinimumSize = new Vector2(Breite * m, 0);
        _tafel.AddChild(spalte);
        spalte.AddChild(Text(titel, 40 * m, Hell));
        foreach (var z in zeilen)
        {
            spalte.AddChild(Text(z, TextGross * m, Colors.White));
        }
        if (mitBedienung)
        {
            spalte.AddChild(Bedienung(m));
        }
        Button? erster = null;
        foreach (var (text, tun) in knoepfe)
        {
            var b = Knopf(text, m);
            b.Pressed += tun;
            spalte.AddChild(b);
            erster ??= b;
        }
        (_schleier.Visible, _tafel.Visible, _pause.Visible) = (true, true, false);
        FingerZeigen();
        _erster = erster;
        erster?.GrabFocus();
    }

    /// <summary>Nach dem Laden sichtbar geworden: ein unsichtbarer Knopf haelt keinen Fokus.</summary>
    public void Bereit()
    {
        if (_tafel.Visible)
        {
            _erster?.GrabFocus();
        }
    }

    private Button Knopf(string text, float m)
    {
        var l = Text(text, TextGross * m, Colors.White);
        l.VerticalAlignment = VerticalAlignment.Center;
        l.AutowrapMode = TextServer.AutowrapMode.Off;
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        l.CustomMinimumSize = Vector2.Zero;
        l.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var b = new Button { CustomMinimumSize = new Vector2(ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, (int)(TextGross * m)).X + (32 * m), 54 * m) };
        b.AddChild(l);
        b.AddThemeStyleboxOverride("normal", Kasten(Color.FromHtml("#0b5870"), 16 * m));
        b.AddThemeStyleboxOverride("hover", Kasten(Color.FromHtml("#0f6f8c"), 16 * m));
        b.AddThemeStyleboxOverride("pressed", Kasten(Color.FromHtml("#0a4759"), 16 * m));
        b.AddThemeStyleboxOverride("focus", Kasten(Hell, 16 * m, Form.Rahmen));
        return b;
    }

    /// <summary>Setzt die Auswahl der Mission zwischen Untertitel und Knoepfe der offenen Tafel; die gewaehlte ist hell gefuellt.</summary>
    public void MissionenZeigen(IReadOnlyList<Abschnitt> missionen, int gewaehlt, Action<int> waehlen)
    {
        var m = Mass;
        var reihe = new GridContainer { Columns = 2 };
        reihe.AddThemeConstantOverride("h_separation", (int)(12 * m));
        reihe.AddThemeConstantOverride("v_separation", (int)(12 * m));
        var gruppe = new ButtonGroup();
        for (var i = 0; i < missionen.Count; i++)
        {
            var welche = i;
            var b = Knopf(missionen[i].Name, m);
            (b.ToggleMode, b.ButtonGroup, b.ButtonPressed, b.SizeFlagsHorizontal) = (true, gruppe, i == gewaehlt, Control.SizeFlags.ExpandFill);
            // der helle Rahmen waere auf der hellen Flaeche nicht zu sehen
            ((StyleBoxTexture)b.GetThemeStylebox("focus")).ModulateColor = Colors.White;
            foreach (var stand in new[] { "pressed", "hover_pressed" })
            {
                b.AddThemeStyleboxOverride(stand, Kasten(Hell, 16 * m));
            }
            var schrift = b.GetChild<Label>(0);
            void Faerben(bool an) => schrift.AddThemeColorOverride("font_color", an ? Color.FromHtml("#04303e") : Colors.White);
            Faerben(b.ButtonPressed);
            b.Toggled += Faerben;
            b.Toggled += an =>
            {
                if (an)
                {
                    waehlen(welche);
                }
            };
            reihe.AddChild(b);
        }
        var spalte = _tafel.GetChild(0);
        spalte.AddChild(reihe);
        spalte.MoveChild(reihe, 2);
    }

    public void TafelWeg()
    {
        (_schleier.Visible, _tafel.Visible, _pause.Visible) = (false, false, true);
        FingerZeigen();
    }

    private Label Text(string text, float gross, Color farbe)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Breite * Mass, 0), ZIndex = 1 };
        l.AddThemeFontSizeOverride("font_size", (int)gross);
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }

    /// <summary>Die Bedienung mit den Tasten und Knoepfen, die gerade wirklich belegt sind (auch nach eigener Belegung).</summary>
    private GridContainer Bedienung(float m)
    {
        var g = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        g.AddThemeConstantOverride("h_separation", (int)(26 * m));
        foreach (var (was, aktionen) in new[]
        {
            ("schweben", Tasten.Schweben),
            ("echolot", [Tasten.Echolot]),
            ("greifarm", [Tasten.Greifarm]),
        })
        {
            foreach (var (text, farbe) in new[] { (_texte[was], Hell), (Tasten.Namen(aktionen, controller: false), Colors.White), (Tasten.Namen(aktionen, controller: true), Colors.White) })
            {
                var l = Text(text, TextGross * m, farbe);
                l.AutowrapMode = TextServer.AutowrapMode.Off;
                l.CustomMinimumSize = Vector2.Zero;
                l.HorizontalAlignment = HorizontalAlignment.Left;
                g.AddChild(l);
            }
        }
        return g;
    }

    // ---------- Gezeichnetes ----------

    /// <summary>
    /// Erst alle Flaechen aus einem Bild (Kreis und Reif), dann alle Schrift in einer Groesse: Godot fasst beides je in einen Zeichenaufruf.
    /// </summary>
    private sealed partial class Zeichenflaeche : Control
    {
        private const int Feld = 128;
        // dunkel genug fuer weisse Schrift, auch wenn weisse Blasen oder das Signal dahinter liegen
        private static readonly Color Knopfgrund = new(0, 0.2f, 0.25f, 0.72f), KnopfGedrueckt = new(0.02f, 0.4f, 0.5f, 0.88f);

        private readonly Anzeige _a;
        private readonly ImageTexture _formen = Formen();
        private readonly List<(Vector2 Ort, string Text, Color Farbe)> _schrift = [];

        public float RandLinks { get; set; }

        public Zeichenflaeche(Anzeige a)
        {
            _a = a;
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.Linear;
        }

        /// <summary>Links ein voller Kreis, rechts ein Reif, beide mit weichem Rand.</summary>
        private static ImageTexture Formen()
        {
            var bild = Image.CreateEmpty(Feld * 2, Feld, false, Image.Format.Rgba8);
            for (var y = 0; y < Feld; y++)
            {
                for (var x = 0; x < Feld; x++)
                {
                    var weit = new Vector2(x + 0.5f - (Feld / 2f), y + 0.5f - (Feld / 2f)).Length();
                    bild.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(62f - weit, 0, 1)));
                    bild.SetPixel(x + Feld, y, new Color(1, 1, 1, Mathf.Clamp(62f - weit, 0, 1) * Mathf.Clamp(weit - 58.5f, 0, 1)));
                }
            }
            return ImageTexture.CreateFromImage(bild);
        }

        private void Rechteck(Rect2 r, Color farbe) => DrawTextureRectRegion(_formen, r, new Rect2(Feld / 2f - 8, Feld / 2f - 8, 16, 16), farbe);

        private void Kreis(Vector2 mitte, float radius, Color farbe, bool reif = false)
        {
            var r = radius * Feld / 124f;
            DrawTextureRectRegion(_formen, new Rect2(mitte - new Vector2(r, r), new Vector2(r, r) * 2), new Rect2(reif ? Feld : 0, 0, Feld, Feld), farbe);
        }

        /// <summary>Kasten mit runden Ecken aus dem Kreis.</summary>
        private void Rund(Rect2 r, float ecke, Color farbe)
        {
            float[] zx = [r.Position.X, r.Position.X + ecke, r.End.X - ecke, r.End.X], zy = [r.Position.Y, r.Position.Y + ecke, r.End.Y - ecke, r.End.Y];
            float[] q = [2, Feld / 2f, Feld / 2f, Feld - 2];
            for (var i = 0; i < 9; i++)
            {
                var (x, y) = (i % 3, i / 3);
                DrawTextureRectRegion(_formen, new Rect2(zx[x], zy[y], zx[x + 1] - zx[x], zy[y + 1] - zy[y]), new Rect2(q[x], q[y], Mathf.Max(0.01f, q[x + 1] - q[x]), Mathf.Max(0.01f, q[y + 1] - q[y])), farbe);
            }
        }

        public override void _Draw()
        {
            if (_a._regeln is not { } r || _a._tafel.Visible)
            {
                return;
            }
            var (m, schrift) = (_a.Mass, ThemeDB.FallbackFont);
            var gross = _a.LeistenGross;
            float Breit(string t) => schrift.GetStringSize(t, HorizontalAlignment.Left, -1, gross).X;
            _schrift.Clear();

            // Signal: fuenf Balken
            var ort = new Vector2(RandLinks + (22 * m), 20 * m);
            var wort = _a._texte["signal"];
            var breit = Breit(wort);
            Rund(_a.SignalFeld, 10 * m, Grund);
            _schrift.Add((ort + new Vector2(18 * m, 32 * m), wort, Colors.White));
            for (var i = 0; i < r.Werte.Balken; i++)
            {
                var farbe = i >= r.Balken ? new Color(1, 1, 1, 0.22f) : r.Balken == 1 ? Color.FromHtml("#ff6a4a") : Hell;
                Rechteck(new Rect2(ort + new Vector2(breit + ((30 + (i * 34)) * m), 14 * m), new Vector2(29 * m, 20 * m)), farbe);
            }

            // Abschnitt mit Pause, darunter die Punkte
            var pause = new Rect2(_a._pause.Position, _a._pause.Size);
            Rund(pause, 10 * m, _a._pause.IsHovered() ? Grund.Lightened(0.15f) : Grund);
            Rechteck(new Rect2(pause.End.X - (38 * m), pause.Position.Y + (14 * m), 7 * m, 20 * m), Colors.White);
            Rechteck(new Rect2(pause.End.X - (26 * m), pause.Position.Y + (14 * m), 7 * m, 20 * m), Colors.White);
            _schrift.Add((pause.Position + new Vector2(18 * m, 32 * m), _a.AbschnittText, Colors.White));
            var punkte = string.Format(_a._texte["punkte"], r.Punkte);
            var pBreit = Breit(punkte) + (28 * m);
            Rund(new Rect2(pause.End.X - pBreit, pause.End.Y + (6 * m), pBreit, 36 * m), 8 * m, Grund);
            _schrift.Add((new Vector2(pause.End.X - pBreit + (14 * m), pause.End.Y + (31 * m)), punkte, Colors.White));

            if (_a._greifarm.Visible)
            {
                Knopf(_a._greifarm, "greifarm", Tasten.Greifarm);
                Knopf(_a._echolot, "echolot", Tasten.Echolot);
            }
            // Ring am Bruch: wie weit ist geflickt
            var ringe = r.Brueche.Where(b => b is { Geflickt: false, Vorbei: false, Fortschritt: > 0 })
                .Select(b => (Ort: _a._kamera!.UnprojectPosition(new Vector3(b.Meter, r.Abschnitt.KabelHoehe(b.Meter), 0)), b.Fortschritt)).ToList();
            foreach (var (wo, fortschritt) in ringe)
            {
                Kreis(wo, 51 * m, new Color(0, 0.1f, 0.15f, 0.3f));
                // der Bogen aus dicht liegenden Punkten: ein eigener Bogen kostete drei Zeichenaufrufe
                for (var i = 0; i <= fortschritt * 90; i++)
                {
                    Kreis(wo + (Vector2.Up.Rotated(Mathf.Tau * i / 90) * 46 * m), 4 * m, Hell);
                }
            }
            if (_a.Fadenkreuz)
            {
                var maus = GetLocalMousePosition();
                // erst dunkel und breiter, dann hell: auf jedem Hintergrund zu sehen
                foreach (var (farbe, dick) in new[] { (new Color(0, 0, 0, 0.65f), 5 * m), (Hell, 2.4f * m) })
                {
                    for (var i = 0; i < 40; i++)
                    {
                        Kreis(maus + (Vector2.Up.Rotated(Mathf.Tau * i / 40) * 13 * m), dick / 2 * 1.2f, farbe);
                    }
                    foreach (var (x, y) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0) })
                    {
                        var von = maus + (new Vector2(x, y) * 14.5f * m);
                        Rechteck(new Rect2(von - (new Vector2(x == 0 ? dick : 11 * m, y == 0 ? dick : 11 * m) / 2), new Vector2(x == 0 ? dick : 11 * m, y == 0 ? dick : 11 * m)), farbe);
                    }
                    Kreis(maus, dick * 0.7f, farbe);
                }
            }
            foreach (var (wo, text, farbe) in _schrift)
            {
                DrawString(schrift, wo, text, HorizontalAlignment.Left, -1, gross, farbe);
            }

            void Knopf(TouchScreenButton k, string text, string aktion)
            {
                Kreis(k.Position, 62 * m, Input.IsActionPressed(aktion) ? KnopfGedrueckt : Knopfgrund);
                Kreis(k.Position, 62 * m, new Color(1, 1, 1, 0.8f), reif: true);
                _schrift.Add((k.Position + new Vector2(-Breit(_a._texte[text]) / 2, 7 * m), _a._texte[text], Colors.White));
            }
        }
    }
}
