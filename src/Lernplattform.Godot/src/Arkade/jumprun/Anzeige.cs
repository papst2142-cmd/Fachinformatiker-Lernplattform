using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Herzen, Zellen, Ping, Sprueche, Bildschirmknoepfe und die Tafeln (Pause, Geschafft). Die Knoepfe loesen Godot-Aktionen aus.</summary>
internal sealed partial class Anzeige : CanvasLayer
{
    public enum Welche { Keine, Pause, Ende }

    [Signal]
    public delegate void WeiterEventHandler();

    [Signal]
    public delegate void VerlassenEventHandler();

    [Signal]
    public delegate void NochEinmalEventHandler();

    /// <summary>Zum anderen Abschnitt (im Prototyp jederzeit frei).</summary>
    [Signal]
    public delegate void AbschnittEventHandler();

    [Signal]
    public delegate void RuhigGeaendertEventHandler(bool ruhig);

    [Signal]
    public delegate void HaltenGeaendertEventHandler(bool halten);

    private static readonly Color Tuerkis = new("2fd6c8"), Tafelgrund = new(0.03f, 0.06f, 0.13f, 0.94f);
    private readonly StyleBoxFlat _grund = new() { BgColor = new(0.03f, 0.06f, 0.13f, 0.72f) };
    private readonly bool _touch;
    private readonly ArkadeGeraet _geraet = null!;
    private readonly Zeichnung _bild = null!;
    private readonly Label _titel = null!, _wer = null!, _spruch = null!;
    private readonly PanelContainer _spruchTafel = null!, _tafel = null!;
    private readonly Label _tafelTitel = null!, _tafelText = null!;
    private readonly Button _weiter = null!, _ruhig = null!, _halten = null!, _nochmal = null!, _abschnitt = null!, _verlassen = null!;
    private readonly Dictionary<int, string> _finger = [];
    private bool _istRuhig, _istHalten;
    private float _mass = 1;

    /// <summary>Hoehe der Tafel mit dem Spruch als Anteil des Bildes, 0 = keine da.</summary>
    public float SpruchHoehe => _spruchTafel.Visible ? _spruchTafel.Size.Y / GetViewport().GetVisibleRect().Size.Y : 0;

    public bool InPause => _tafel.Visible && _weiter.Visible;

    public Anzeige()
    {
    }

    public Anzeige(bool touch, ArkadeGeraet geraet)
    {
        (_touch, _geraet) = (touch, geraet);
        Layer = 5;
        _grund.SetCornerRadiusAll(10);
        _bild = new Zeichnung { Haupt = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_bild);
        _titel = Schrift(HorizontalAlignment.Center);
        _spruchTafel = Tafelrahmen();
        var zeilen = new VBoxContainer();
        _spruchTafel.AddChild(zeilen);
        _wer = new Label();
        _spruch = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        zeilen.AddChild(_wer);
        zeilen.AddChild(_spruch);

        _tafel = Tafelrahmen();
        _tafel.Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        _tafel.AddChild(spalte);
        _tafelTitel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _tafelText = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        spalte.AddChild(_tafelTitel);
        spalte.AddChild(_tafelText);
        _weiter = Knopf(spalte, () => EmitSignal(SignalName.Weiter));
        _weiter.Text = "Weiterspielen";
        _nochmal = Knopf(spalte, () => EmitSignal(SignalName.NochEinmal));
        _nochmal.Text = "Noch einmal";
        _abschnitt = Knopf(spalte, () => EmitSignal(SignalName.Abschnitt));
        _ruhig = Knopf(spalte, () =>
        {
            Einstellen(!_istRuhig, _istHalten);
            EmitSignal(SignalName.RuhigGeaendert, _istRuhig);
        });
        _halten = Knopf(spalte, () =>
        {
            Einstellen(_istRuhig, !_istHalten);
            EmitSignal(SignalName.HaltenGeaendert, _istHalten);
        });
        _verlassen = Knopf(spalte, () => EmitSignal(SignalName.Verlassen));
        _verlassen.Text = "Zurück zur Halle";
    }

    /// <summary>
    /// Ein umbrechender Text rechnet seine Hoehe aus der Breite, die er gerade hat, beim ersten Zeigen also aus null: ein Wort je Zeile, und die
    /// Tafel verdeckt einen Augenblick lang das halbe Bild. Darum bekommt er seine Breite vor dem Text und bevor man die Tafel sieht.
    /// </summary>
    private static void Umbruch(Label text, float tafel)
    {
        var breite = tafel - (2 * TafelRand);
        if (Math.Abs(text.CustomMinimumSize.X - breite) > 0.5f)
        {
            text.CustomMinimumSize = new(breite, 0);
            text.Size = new(breite, 0);
        }
    }

    private const int TafelRand = 16;

    private Label Schrift(HorizontalAlignment lage)
    {
        var l = new Label { HorizontalAlignment = lage, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeConstantOverride("outline_size", 8);
        l.AddThemeColorOverride("font_outline_color", new(0, 0, 0, 0.75f));
        AddChild(l);
        return l;
    }

    private PanelContainer Tafelrahmen()
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var s = new StyleBoxFlat { BgColor = Tafelgrund, BorderColor = Tuerkis };
        s.SetBorderWidthAll(2);
        s.SetCornerRadiusAll(12);
        s.SetContentMarginAll(TafelRand);
        p.AddThemeStyleboxOverride("panel", s);
        AddChild(p);
        return p;
    }

    private static Button Knopf(Control wohin, Action was)
    {
        var b = new Button();
        foreach (var (name, farbe, rand) in new[] { ("normal", "1a2846", "3a4d78"), ("hover", "24375f", "2fd6c8"), ("pressed", "0f6f68", "2fd6c8"), ("focus", "00000000", "ffb300") })
        {
            var s = new StyleBoxFlat { BgColor = new(farbe), BorderColor = new(rand) };
            s.SetBorderWidthAll(name == "focus" ? 4 : 2);
            s.SetCornerRadiusAll(8);
            s.SetContentMarginAll(10);
            b.AddThemeStyleboxOverride(name, s);
        }
        b.Pressed += was;
        wohin.AddChild(b);
        return b;
    }

    public void Titel(string name, string anderer) => (_titel.Text, _abschnitt.Text) = (name, anderer);

    public void Einstellen(bool ruhig, bool halten)
    {
        (_istRuhig, _istHalten) = (ruhig, halten);
        _ruhig.Text = ruhig ? "Schwierigkeit: Ruhig (5 Herzen)" : "Schwierigkeit: Normal (3 Herzen)";
        _halten.Text = halten ? "Schießen: gedrückt halten" : "Schießen: einmal antippen";
    }

    public void Tafel(Welche w)
    {
        AllesLos();
        _tafel.Visible = w != Welche.Keine;
        (_weiter.Visible, _nochmal.Visible) = (w == Welche.Pause, w == Welche.Ende);
        _ruhig.Visible = _halten.Visible = w == Welche.Pause;
        if (w == Welche.Pause)
        {
            _tafelTitel.Text = "Pause";
            _tafelText.Text = _touch ? "" : Steuerung();
            _tafelText.Visible = !_touch;
            _weiter.GrabFocus();
        }
        else if (w == Welche.Ende)
        {
            _tafelText.Visible = true;
            (_ersterFertig ? _abschnitt : _nochmal).GrabFocus();
        }
    }

    /// <summary>Alles, was gerade als Schrift ueber dem Spiel steht, ohne die Tafel der Pause (fuer die Probe: nie eine Taste nennen).</summary>
    public IEnumerable<string> Eingeblendet => _tafel.Visible ? [] : _bild.Geschrieben.Concat(new[] { _titel, _wer, _spruch }.Where(l => l.IsVisibleInTree()).Select(l => l.Text));

    /// <summary>Uebersicht fuer die Pause: beide Geraete, denn hier schaut man nach, bevor man wechselt.</summary>
    private static string Steuerung()
    {
        var zeilen = new List<string>();
        foreach (var (geraet, kopf) in new[] { (ArkadeGeraet.Art.Tastatur, "Maus und Tastatur"), (ArkadeGeraet.Art.Controller, "Controller") })
        {
            string T(params string[] aufgaben) => string.Join(" / ", aufgaben.SelectMany(a => ArkadeEingabe.Zeichen(a, geraet)).Select(z => z.Text).Distinct());
            zeilen.Add($"{kopf}\nLaufen: {T(ArkadeBelegung.Links, ArkadeBelegung.Rechts)}   Springen: {T(ArkadeBelegung.Springen)}   Aktion, Rutschen, Stampfen: {T(ArkadeBelegung.Handeln)}\n"
                + $"Zielen: {T(ArkadeBelegung.MausZielen)}   Schießen: {T(ArkadeBelegung.Schiessen)}\nWaffe wechseln: {T(ArkadeBelegung.Waffe)}");
        }
        return string.Join("\n\n", zeilen);
    }

    private bool _ersterFertig;

    public void Geschafft(Lauf l, int alleZellen, int alleKarten, bool weiter)
    {
        _ersterFertig = weiter;
        Tafel(Welche.Ende);
        _tafelTitel.Text = "Der Strom ist wieder da!";
        _tafelText.Text = $"Zeit {(int)l.Zeit / 60}:{(int)l.Zeit % 60:00}   Stromzellen {l.AnzahlZellen} von {alleZellen}   Schlüsselkarten {l.Karten} von {alleKarten}\nRoboter abgeschaltet {l.Abgeschaltet} von {l.Gegner.Count(g => g.IstRoboter)}   Treffer {l.Treffer}   Abstürze {l.Stuerze}";
    }

    public void Zeigen(Lauf l, bool feuer)
    {
        var g = GetViewport().GetVisibleRect().Size;
        _mass = Math.Min(g.X / 1280, g.Y / 720);
        _bild.Size = g;
        (_bild.Lauf, _bild.Feuer) = (l, feuer);
        _bild.QueueRedraw();
        var gross = Groesse(26);
        Setzen(_titel, new(g.X / 2 - (250 * _mass), 14 * _mass), new(500 * _mass, 44 * _mass), gross);

        var spricht = l.SpruchNr >= 0 && !_tafel.Visible;
        if (spricht)
        {
            var s = l.Level.Sprueche[l.SpruchNr];
            var b = Math.Min(760 * _mass, g.X * 0.6f);
            Umbruch(_spruch, b);
            (_wer.Text, _wer.Visible, _spruch.Text) = (s.Wer, s.Wer.Length > 0, s.Text);
            _wer.AddThemeFontSizeOverride("font_size", Groesse(20));
            _wer.AddThemeColorOverride("font_color", s.Wer == "Ping" ? Tuerkis : new("ff7a5c"));
            _spruch.AddThemeFontSizeOverride("font_size", Groesse(22));
            _spruchTafel.Size = new(b, 0);
            _spruchTafel.Position = new((g.X - b) / 2, 66 * _mass);
        }
        _spruchTafel.Visible = spricht;
        // auch solange man sie nicht sieht, sonst ist die Tafel in ihrem ersten Bild haushoch
        var tafel = Math.Min(860 * _mass, g.X * 0.9f);
        Umbruch(_tafelText, tafel);
        if (_tafel.Visible)
        {
            _tafelTitel.AddThemeFontSizeOverride("font_size", Groesse(34));
            foreach (var c in new Control[] { _tafelText, _weiter, _nochmal, _abschnitt, _ruhig, _halten, _verlassen })
            {
                c.AddThemeFontSizeOverride("font_size", Groesse(22));
            }
            _tafel.Size = new(tafel, 0);
            _tafel.Position = (g - _tafel.Size) / 2;
        }
    }

    private int Groesse(float s) => Math.Max(12, (int)(s * _mass));

    private static void Setzen(Label l, Vector2 ort, Vector2 groesse, int schrift)
    {
        l.AddThemeFontSizeOverride("font_size", schrift);
        (l.Position, l.Size) = (ort, groesse);
    }

    // ---------- Bildschirmknoepfe ----------

    /// <summary>Knoepfe auf dem Bildschirm: Aktion, Beschriftung, Mitte und Halbmesser.</summary>
    private IEnumerable<(string Aktion, string Text, Vector2 Mitte, float R)> Knoepfe()
    {
        var g = _bild.Size;
        var m = _mass;
        if (!_touch && _geraet.Maus)
        {
            // beim Zielen mit der Maus soll ein Schuss nach rechts oben nicht die Pause treffen: die Taste steht auf der ersten Tafel
            yield break;
        }
        yield return (ArkadeBelegung.Pause, "II", new(g.X - (50 * m), 46 * m), 30 * m);
        if (!_touch)
        {
            yield break;
        }
        yield return (ArkadeBelegung.Links, "◀", new(98 * m, g.Y - (98 * m)), 66 * m);
        yield return (ArkadeBelegung.Rechts, "▶", new(250 * m, g.Y - (98 * m)), 66 * m);
        yield return (ArkadeBelegung.Springen, "Springen", new(g.X - (98 * m), g.Y - (98 * m)), 76 * m);
        if (_bild.Lauf is { } l)
        {
            if (l.WaffeNr >= 0)
            {
                yield return (ArkadeBelegung.Schiessen, _bild.Feuer ? "Schießen\nan" : "Schießen\naus", new(g.X - (258 * m), g.Y - (92 * m)), 64 * m);
            }
            if (l.WaffenAnzahl > 1)
            {
                yield return (ArkadeBelegung.Waffe, "Waffe", new(g.X - (238 * m), g.Y - (222 * m)), 46 * m);
            }
            if (l.DingHier() >= 0 || l.Level.Rutschen)
            {
                yield return (ArkadeBelegung.Handeln, l.AmBoden && l.DingHier() >= 0 ? "Aktion" : l.AmBoden || l.Stampft ? "Rutschen" : "Stampfen", new(g.X - (108 * m), g.Y - (254 * m)), 58 * m);
            }
        }
    }

    /// <summary>Mitte eines Knopfs (fuer die Eingabeprobe).</summary>
    public Vector2 Ort(string aktion) => Knoepfe().First(k => k.Aktion == aktion).Mitte;

    public override void _Input(InputEvent e)
    {
        if (_tafel is null || _tafel.Visible)
        {
            return;
        }
        switch (e)
        {
            case InputEventScreenTouch { Pressed: true } t:
                Finger(t.Index, t.Position);
                break;
            case InputEventScreenTouch t:
                Finger(t.Index, null);
                break;
            case InputEventScreenDrag d when _finger.TryGetValue(d.Index, out var alt) && alt is ArkadeBelegung.Links or ArkadeBelegung.Rechts:
                Finger(d.Index, d.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b when !_touch && Knoepfe().FirstOrDefault() is { R: > 0 } k && b.Position.DistanceTo(k.Mitte) < 34 * _mass:
                Ausloesen(ArkadeBelegung.Pause);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    private void Finger(int nr, Vector2? ort)
    {
        var neu = ort is { } o ? Knoepfe().Where(k => k.Mitte.DistanceTo(o) < k.R * 1.25f).OrderBy(k => k.Mitte.DistanceTo(o) / k.R).Select(k => k.Aktion).FirstOrDefault() : null;
        if (_finger.TryGetValue(nr, out var alt))
        {
            if (alt == neu)
            {
                return;
            }
            _finger.Remove(nr);
            if (!_finger.ContainsValue(alt))
            {
                Input.ActionRelease(alt);
            }
        }
        if (neu == ArkadeBelegung.Pause)
        {
            Ausloesen(neu);
        }
        else if (neu is not null)
        {
            _finger[nr] = neu;
            Input.ActionPress(neu);
        }
    }

    private static void Ausloesen(string aktion) => Input.ParseInputEvent(new InputEventAction { Action = aktion, Pressed = true });

    /// <summary>Laesst alle Bildschirmknoepfe los (Tafel offen, Spiel zu Ende).</summary>
    public void AllesLos()
    {
        foreach (var a in _finger.Values.Distinct())
        {
            Input.ActionRelease(a);
        }
        _finger.Clear();
    }

    /// <summary>Zeichnet Herzen, Zellen, Ping und die runden Knoepfe.</summary>
    internal sealed partial class Zeichnung : Control
    {
        public Anzeige Haupt { get; set; } = null!;
        public Lauf? Lauf { get; set; }
        public bool Feuer { get; set; }

        /// <summary>Welche Worte das letzte Bild enthielt.</summary>
        public List<string> Geschrieben { get; } = [];

        public override void _Draw()
        {
            Geschrieben.Clear();
            if (Lauf is not { } l)
            {
                return;
            }
            var m = Haupt._mass;
            var schrift = GetThemeDefaultFont();
            // eine Tafel hinter allem, damit Schrift und Zeichen vor jeder Wand lesbar sind
            var waffe = l.WaffeNr >= 0 ? l.Werte.Waffen[l.WaffeNr].Name + (Feuer ? ": an" : ": aus") : "";
            var breit = Math.Max((150 + (l.HerzenMax * 36)) * m, (waffe.Length > 0 ? 32 * m : 0) + schrift.GetStringSize(waffe, HorizontalAlignment.Left, -1, Haupt.Groesse(20)).X);
            var titel = schrift.GetStringSize(Haupt._titel.Text, HorizontalAlignment.Left, -1, Haupt.Groesse(26)).X + (36 * m);
            DrawStyleBox(Haupt._grund, new((Size.X - titel) / 2, 10 * m, titel, 48 * m));
            DrawStyleBox(Haupt._grund, new(14 * m, 10 * m, breit, (56 + (l.PingDa ? 36 : 0) + (waffe.Length > 0 ? 36 : 0)) * m));
            for (var i = 0; i < l.HerzenMax; i++)
            {
                Herz(new((44 + (i * 36)) * m, 38 * m), 15 * m, i < l.Herzen ? new("ff5a5f") : new(1, 1, 1, 0.22f));
            }
            var x = (62 + (l.HerzenMax * 36)) * m;
            DrawRect(new(x, 24 * m, 13 * m, 28 * m), new("ffb300"));
            DrawRect(new(x + (3 * m), 19 * m, 7 * m, 5 * m), new("e6ebf2"));
            Text(schrift, new(x + (24 * m), 48 * m), l.AnzahlZellen.ToString(System.Globalization.CultureInfo.InvariantCulture), 28);
            var y = 84 * m;
            if (l.PingDa)
            {
                Text(schrift, new(30 * m, y + (8 * m)), "Ping", 22);
                for (var i = 0; i < l.PingMax; i++)
                {
                    var c = new Vector2((98 + (i * 28)) * m, y);
                    Vector2[] raute = [c + new Vector2(0, -12 * m), c + new Vector2(11 * m, 0), c + new Vector2(0, 12 * m), c + new Vector2(-11 * m, 0)];
                    DrawColoredPolygon(raute, l.PingLadung >= i + 1 ? Tuerkis : new(0, 0, 0, 0.45f));
                    DrawPolyline([.. raute, raute[0]], l.PingLadung >= i + 1 ? Tuerkis : new(1, 1, 1, 0.6f), 2 * m, true);
                }
                y += 36 * m;
            }
            if (waffe.Length > 0)
            {
                Text(schrift, new(30 * m, y + (8 * m)), waffe, 20);
            }
            if (Haupt._tafel.Visible)
            {
                DrawRect(new(Vector2.Zero, Size), new(0, 0, 0, 0.5f));
                return;
            }
            foreach (var (aktion, text, mitte, r) in Haupt.Knoepfe())
            {
                var gedrueckt = Haupt._finger.ContainsValue(aktion);
                var an = aktion == ArkadeBelegung.Schiessen && Feuer;
                DrawCircle(mitte, r, an ? Tuerkis with { A = 0.6f } : new(0.08f, 0.1f, 0.16f, gedrueckt ? 0.75f : 0.5f));
                DrawArc(mitte, r, 0, Mathf.Tau, 48, an || gedrueckt ? Tuerkis : new(1, 1, 1, 0.75f), 3 * m, true);
                if (text is "◀" or "▶")
                {
                    var v = new Vector2(text == "▶" ? 1 : -1, 0);
                    var q = new Vector2(-v.Y, v.X);
                    DrawColoredPolygon([mitte + (v * r * 0.45f), mitte - (v * r * 0.3f) + (q * r * 0.42f), mitte - (v * r * 0.3f) - (q * r * 0.42f)], Colors.White);
                }
                else if (text == "II")
                {
                    foreach (var s in new[] { -1, 1 })
                    {
                        DrawRect(new(mitte + new Vector2((s * r * 0.28f) - (r * 0.12f), -r * 0.4f), new(r * 0.24f, r * 0.8f)), Colors.White);
                    }
                }
                else
                {
                    var zeilen = text.Split('\n');
                    Geschrieben.AddRange(zeilen);
                    var g = (int)Math.Min(24 * m, r * 0.4f);
                    for (var i = 0; i < zeilen.Length; i++)
                    {
                        DrawString(schrift, mitte + new Vector2(-r, (g * 0.36f) + ((i - ((zeilen.Length - 1) / 2f)) * g * 1.15f)), zeilen[i], HorizontalAlignment.Center, r * 2, g);
                    }
                }
            }
        }

        private void Text(Font f, Vector2 ort, string text, float groesse)
        {
            Geschrieben.Add(text);
            var g = Haupt.Groesse(groesse);
            DrawStringOutline(f, ort, text, HorizontalAlignment.Left, -1, g, 6, new(0, 0, 0, 0.75f));
            DrawString(f, ort, text, HorizontalAlignment.Left, -1, g);
        }

        private void Herz(Vector2 c, float r, Color f)
        {
            var p = new Vector2[24];
            for (var i = 0; i < p.Length; i++)
            {
                var t = i / (float)p.Length * Mathf.Tau;
                var s = MathF.Sin(t);
                p[i] = c + (new Vector2(16 * s * s * s, -((13 * MathF.Cos(t)) - (5 * MathF.Cos(2 * t)) - (2 * MathF.Cos(3 * t)) - MathF.Cos(4 * t))) * r / 16);
            }
            DrawColoredPolygon(p, f);
        }
    }
}
