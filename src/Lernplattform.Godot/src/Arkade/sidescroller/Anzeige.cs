using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Alles, was flach ueber dem Meer liegt: Signalbalken, Abschnitt mit Pause, Hinweise, Ring am Bruch, Bildschirm-Stick und Tafeln.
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
    private readonly PanelContainer _tafel = new() { Visible = false };
    private readonly VirtualJoystick _stick = new();
    private readonly TouchScreenButton _greifarm = new() { Action = Tasten.Greifarm };
    private readonly TouchScreenButton _echolot = new() { Action = Tasten.Echolot };
    private const float Breite = 520;

    private Abschnitt _abschnitt = new();
    private float _hinweisRest;
    private string[] _hinweis = [];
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

    private static StyleBoxFlat Kasten(Color farbe, float rund, float rand) => new()
    {
        BgColor = farbe, CornerRadiusBottomLeft = (int)rund, CornerRadiusBottomRight = (int)rund, CornerRadiusTopLeft = (int)rund, CornerRadiusTopRight = (int)rund,
        ContentMarginLeft = rand, ContentMarginRight = rand, ContentMarginTop = rand * 0.55f, ContentMarginBottom = rand * 0.55f,
    };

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

    private int LeistenGross => (int)(21 * Mass);

    private string AbschnittText => string.Format(_texte["abschnitt"], _abschnitt.Name, _abschnitt.Nummer);

    private void FingerZeigen()
    {
        var an = _finger && !_tafel.Visible;
        (_stick.Visible, _greifarm.Visible, _echolot.Visible) = (an, an, an);
        _flaeche.QueueRedraw();
    }

    public void Zeigen(Regeln r, Camera3D kamera, float dt)
    {
        (_regeln, _kamera) = (r, kamera);
        if (_hinweisRest > 0)
        {
            _hinweisRest -= dt;
        }
        _flaeche.QueueRedraw();
    }

    public void Hinweis(string schluessel)
    {
        _hinweis = _texte[schluessel].Split(' ');
        _hinweisRest = 7f;
    }

    public void HinweisWeg() => _hinweisRest = 0;

    // ---------- Tafeln ----------

    public void TafelZeigen(string titel, IReadOnlyList<string> zeilen, bool mitBedienung, params (string Text, Action Tun)[] knoepfe)
    {
        foreach (var k in _tafel.GetChildren())
        {
            _tafel.RemoveChild(k);
            k.QueueFree();
        }
        var m = Mass;
        _tafel.AddThemeStyleboxOverride("panel", Kasten(new Color(0.01f, 0.2f, 0.28f, 0.96f), 18 * m, 34 * m));
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", (int)(12 * m));
        spalte.CustomMinimumSize = new Vector2(Breite * m, 0);
        _tafel.AddChild(spalte);
        spalte.AddChild(Text(titel, 40 * m, Hell));
        foreach (var z in zeilen)
        {
            spalte.AddChild(Text(z, 21 * m, Colors.White));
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
        HinweisWeg();
        FingerZeigen();
        erster?.GrabFocus();
    }

    private static Button Knopf(string text, float m)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 54 * m) };
        b.AddThemeFontSizeOverride("font_size", (int)(23 * m));
        b.AddThemeStyleboxOverride("normal", Kasten(Color.FromHtml("#0b5870"), 10 * m, 16 * m));
        b.AddThemeStyleboxOverride("hover", Kasten(Color.FromHtml("#0f6f8c"), 10 * m, 16 * m));
        b.AddThemeStyleboxOverride("pressed", Kasten(Color.FromHtml("#0a4759"), 10 * m, 16 * m));
        var fokus = Kasten(new Color(0, 0, 0, 0), 10 * m, 16 * m);
        fokus.SetBorderWidthAll((int)(3 * m));
        fokus.BorderColor = Hell;
        b.AddThemeStyleboxOverride("focus", fokus);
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
            ((StyleBoxFlat)b.GetThemeStylebox("focus")).BorderColor = Colors.White;
            foreach (var stand in new[] { "pressed", "hover_pressed" })
            {
                b.AddThemeStyleboxOverride(stand, Kasten(Hell, 10 * m, 16 * m));
            }
            foreach (var stand in new[] { "font_pressed_color", "font_hover_pressed_color" })
            {
                b.AddThemeColorOverride(stand, Color.FromHtml("#04303e"));
            }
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
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Breite * Mass, 0) };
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
                var l = Text(text, 18 * m, farbe);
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
            Rund(new Rect2(ort, new Vector2(breit + (44 * m) + (r.Werte.Balken * 34 * m), 48 * m)), 10 * m, Grund);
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

            if (_a._hinweisRest > 0)
            {
                // zwischen Signal und Pause; die Hoehe kommt aus dem umbrochenen Text
                var hinweisBreit = Mathf.Min(660 * m, Size.X - (2 * Mathf.Max(295 * m, Size.X - pause.Position.X + (14 * m))));
                var zeilen = Umbrechen(_a._hinweis, hinweisBreit - (36 * m));
                var zeileHoch = 30 * m;
                var deckt = Mathf.Clamp(_a._hinweisRest * 2f, 0f, 1f);
                Rund(new Rect2((Size.X - hinweisBreit) / 2, 20 * m, hinweisBreit, (zeilen.Count * zeileHoch) + (20 * m)), 12 * m, new Color(Grund, Grund.A * deckt));
                for (var i = 0; i < zeilen.Count; i++)
                {
                    _schrift.Add((new Vector2((Size.X - Breit(zeilen[i])) / 2, (52 * m) + (i * zeileHoch)), zeilen[i], new Color(1, 1, 1, deckt)));
                }
            }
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
            foreach (var (wo, text, farbe) in _schrift)
            {
                DrawString(schrift, wo, text, HorizontalAlignment.Left, -1, gross, farbe);
            }

            List<string> Umbrechen(string[] worte, float platz)
            {
                List<string> zeilen = [""];
                foreach (var w in worte)
                {
                    var probe = zeilen[^1].Length == 0 ? w : zeilen[^1] + " " + w;
                    if (zeilen[^1].Length > 0 && Breit(probe) > platz)
                    {
                        zeilen.Add(w);
                    }
                    else
                    {
                        zeilen[^1] = probe;
                    }
                }
                return zeilen;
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
