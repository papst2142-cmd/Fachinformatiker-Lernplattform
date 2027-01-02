using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Ein Knopf auf einer Tafel, wahlweise mit einer Erklaerung darunter.</summary>
public readonly record struct Tafelknopf(string Text, Action Tun, string Dazu = "");

/// <summary>
/// Alles, was flach ueber dem Meer liegt: Signalbalken, Abschnitt mit Pause, Ring am Bruch, Sticks und Knoepfe fuer den Finger und Tafeln.
/// Sticks und Knoepfe kommen aus der gemeinsamen Grundlage (<see cref="ArkadeTouchSticks"/>, <see cref="ArkadeTouchKnoepfe"/>) und loesen dieselben Aktionen aus wie der
/// Controller. Gezeichnet werden sie mit der uebrigen Anzeige in <see cref="Zeichenflaeche"/>: das spart ihre eigenen Zeichenaufrufe.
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
    private Button? _erster, _gedrueckt;
    private VBoxContainer? _textSpalte;
    private readonly ArkadeTouchSticks _sticks;
    private readonly ArkadeTouchKnoepfe _runde;
    private readonly ArkadeGeraet _geraet;
    /// <summary>Flaechen der beiden Sticks und wo sie in Ruhe stehen; <c>Wo</c> = wo der Daumen sie gerade haelt.</summary>
    private (Rect2 Flaeche, Vector2 Ruhe, Vector2 Wo, int Finger) _stickLinks = (default, default, default, -1), _stickRechts = (default, default, default, -1);
    private const float Breite = 520;

    private Abschnitt _abschnitt = new();
    private Regeln? _regeln;
    private Camera3D? _kamera;
    private bool _finger;

    public event Action? PauseGedrueckt;

    /// <summary>Eine neue Tafel mit dieser Ueberschrift ist aufgegangen.</summary>
    public event Action<string>? TafelOffen;

    /// <summary>Alle waehlbaren Knoepfe der offenen Tafel mit ihrer Mitte auf dem Bildschirm.</summary>
    public IEnumerable<(string Text, Vector2 Mitte)> Knoepfe() => KnopfKnoten().Select(b => (b.GetChild<Label>(0).Text, b.GetGlobalRect().GetCenter()));

    /// <summary>Dieselben Knoepfe als Knoten, in der Reihenfolge der Tafel (fuer die Knopfprobe).</summary>
    public IEnumerable<Button> KnopfKnoten() => AlleKnoepfe().Where(b => !b.Disabled);

    /// <summary>Knoepfe, die gerade nichts tun duerfen: Abschnitte und Meere, die noch nicht erreicht sind.</summary>
    public IEnumerable<Button> GesperrteKnoepfe() => AlleKnoepfe().Where(b => b.Disabled);

    private IEnumerable<Button> AlleKnoepfe() => _tafel.Visible ? _tafel.FindChildren("*", nameof(Button), owned: false).Cast<Button>() : [];

    /// <summary>Alle Texte der offenen Tafel, auch die der Bestenliste.</summary>
    public IEnumerable<string> TafelTexte() => _tafel.Visible ? _tafel.FindChildren("*", nameof(Label), owned: false).Cast<Label>().Select(l => l.Text) : [];

    public Anzeige(IReadOnlyDictionary<string, string> texte, ArkadeGeraet geraet)
    {
        (_texte, _geraet) = (texte, geraet);
        // rechts ziehen zielt und schickt gleich den Schall dorthin
        _sticks = new ArkadeTouchSticks(geraet) { ZiehenLoestAus = Tasten.Echolot, Modulate = Colors.Transparent };
        _runde = new ArkadeTouchKnoepfe(RundeKnoepfe) { Modulate = Colors.Transparent };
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

    private float Mass => Mathf.Max(0.6f, Einheit(GetViewport().GetVisibleRect().Size));

    /// <summary>
    /// Bildpunkte je Bildschirmeinheit (720 = ganze Hoehe bei 16:9): nach der Hoehe, aber auf Bildern schmaler als 4:3 (Handy hoch, schmales Fenster) nach der Breite,
    /// damit Tafeln, Leiste und Schilder ganz ins Bild passen (ARK-159). Fuer 4:3 und breiter ist es genau die Hoehe / 720 wie vorher.
    /// </summary>
    public static float Einheit(Vector2 bild) => Mathf.Min(bild.Y / 720f, bild.X / 960f);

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
        AddChild(_sticks);
        AddChild(_runde);
        _pause.Pressed += () => PauseGedrueckt?.Invoke();
        AddChild(_pause);
        _schleier.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_schleier);
        _mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _mitte.AddChild(_tafel);
        AddChild(_mitte);
        GetViewport().SizeChanged += Anordnen;
        _geraet.Gewechselt += FingerZeigen;
        Anordnen();
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= Anordnen;
        _geraet.Gewechselt -= FingerZeigen;
    }

    /// <summary>
    /// Alle Kaesten der Tafeln kommen aus einem Bild (nebeneinander, siehe <see cref="Form"/>), und alle Schrift liegt eine Ebene darueber:
    /// so fasst Godot eine ganze Tafel in eine Handvoll Zeichenaufrufe, und mit der Welt dahinter bleibt auch jede Tafel unter der Grenze von 32.
    /// </summary>
    private StyleBoxTexture Kasten(Color farbe, float rand, Form form = Form.Knopf)
    {
        var m = Mass;
        var ecke = form == Form.Tafel ? 18 * m : 10 * m;
        if (_kastenMass != m)
        {
            (_kastenMass, _kaesten) = (m, ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(KaestenMalen(m)))));
        }
        var feld = _kaesten!.GetHeight();
        var b = ArkadeFesthalten.Halten(new StyleBoxTexture { Texture = _kaesten, RegionRect = new Rect2(feld * (int)form, 0, feld, feld), ModulateColor = farbe });
        b.SetTextureMarginAll(form is Form.Rund or Form.Reif ? 0 : Mathf.Ceil(ecke) + 1);
        foreach (var (seite, breite) in new[] { (Side.Left, rand), (Side.Right, rand), (Side.Top, rand * 0.55f), (Side.Bottom, rand * 0.55f) })
        {
            b.SetContentMargin(seite, breite);
        }
        return b;
    }

    /// <summary>Rund und Reif: Stationen der Seekarte, sie werden als Ganzes gestreckt statt an den Ecken.</summary>
    private enum Form { Knopf, Rahmen, Tafel, Rund, Reif }

    private static Image KaestenMalen(float m)
    {
        var feld = (2 * ((int)Mathf.Ceil(18 * m) + 1)) + 4;
        var bild = Image.CreateEmpty(feld * 5, feld, false, Image.Format.Rgba8);
        for (var x = 0; x < feld * 5; x++)
        {
            for (var y = 0; y < feld; y++)
            {
                var form = (Form)(x / feld);
                var halb = feld / 2f;
                var ecke = form switch { Form.Tafel => 18 * m, Form.Rund or Form.Reif => halb - 0.5f, _ => 10 * m };
                var ab = new Vector2(Mathf.Max(0, Mathf.Abs((x % feld) + 0.5f - halb) - halb + ecke), Mathf.Max(0, Mathf.Abs(y + 0.5f - halb) - halb + ecke)).Length() - ecke;
                var deckung = Mathf.Clamp(0.5f - ab, 0f, 1f);
                bild.SetPixel(x, y, new Color(1, 1, 1, form is Form.Rahmen or Form.Reif ? deckung - Mathf.Clamp(0.5f - ab - (3 * m), 0f, 1f) : deckung));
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
        _pause.Size = new Vector2(Mathf.Max(200 * m, ThemeDB.FallbackFont.GetStringSize(AbschnittText, HorizontalAlignment.Left, -1, LeistenGross).X + (74 * m)), (LeisteUnten - LeisteOben) * m);
        _pause.Position = new Vector2(bild.X - rand.Rechts - _pause.Size.X - (22 * m), LeisteOben * m);
        // Finger: links steuern, rechts zielen und senden, dazwischen in Reichweite des rechten Daumens Greifarm und Echolot (ARK-86a)
        var hoch = 330 * m;
        var links = new Rect2(rand.Links, bild.Y - hoch, Mathf.Min(420 * m, bild.X * 0.35f), hoch);
        var rechts = new Rect2(bild.X - rand.Rechts - (240 * m), bild.Y - hoch, 240 * m, hoch);
        _stickLinks = (links, new Vector2(rand.Links + (125 * m), bild.Y - (100 * m)), default, -1);
        _stickRechts = (rechts, new Vector2(bild.X - rand.Rechts - (120 * m), bild.Y - (100 * m)), default, -1);
        _sticks.Legen(links, _stickLinks.Ruhe, rechts, _stickRechts.Ruhe, StickGross * m);
        (_greifarmOrt, _echolotOrt) = (new Vector2(bild.X - rand.Rechts - (290 * m), bild.Y - (78 * m)), new Vector2(bild.X - rand.Rechts - (420 * m), bild.Y - (78 * m)));
        FingerZeigen();
        // eine offene Tafel wurde fuer die alte Groesse gebaut (ARK-159: hoch gestartet, dann gedreht): einmal je Bild neu bauen, auch beim Ziehen am Fenster
        if (_tafel.Visible && _aufbau.Count > 0 && _gebautFuer != bild && !_nachbauGeplant)
        {
            _nachbauGeplant = true;
            Callable.From(Nachbauen).CallDeferred();
        }
    }

    /// <summary>
    /// Wie die offene Tafel gebaut wurde, in der Reihenfolge der Aufrufe (Tafel, dazu die Seekarte): aendert sich die Groesse des Bilds, baut
    /// <see cref="Nachbauen"/> sie damit fuer das neue Mass neu. Nur die Anzeige wird neu gebaut, das Spiel merkt davon nichts (kein Zaehlen, kein Speichern).
    /// </summary>
    private readonly List<Action> _aufbau = [];
    private Vector2 _gebautFuer;
    private bool _nachbauGeplant, _nachbau;
    private int _karteGewaehlt;

    /// <summary>Nach jedem Neubau der offenen Tafel fuer eine neue Bildgroesse: Bild, Mass, Lage der Tafel und ob sie mit allen Knoepfen ganz im Bild liegt.</summary>
    public event Action<string>? Nachgebaut;

    /// <summary>Nur fuer die Gegenprobe: die Tafel bleibt so, wie sie fuer die erste Groesse gebaut wurde (der Fehler vor ARK-159).</summary>
    public bool NieNachbauen { get; set; }

    private void Neu(Action bau)
    {
        _aufbau.Clear();
        _aufbau.Add(bau);
        bau();
    }

    private void Nachbauen()
    {
        _nachbauGeplant = false;
        var bild = GetViewport().GetVisibleRect().Size;
        if (!_tafel.Visible || _aufbau.Count == 0 || _gebautFuer == bild || NieNachbauen)
        {
            return;
        }
        // was der Spieler an der Tafel schon getan hat, bleibt: Rahmen, neue Aufschrift (Helligkeit), gedrueckter Knopf
        var vorher = AlleKnoepfe().ToList();
        var texte = vorher.Select(b => b.GetChild<Label>(0).Text).ToList();
        var (fokus, gedrueckt, erster) = (vorher.FindIndex(b => b.HasFocus()), _gedrueckt is null ? -1 : vorher.IndexOf(_gedrueckt), _erster is null ? -1 : vorher.IndexOf(_erster));
        var beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        _nachbau = true;
        try
        {
            foreach (var bau in _aufbau.ToList())
            {
                bau();
            }
        }
        finally
        {
            _nachbau = false;
        }
        var neu = AlleKnoepfe().ToList();
        if (neu.Count == vorher.Count)
        {
            for (var i = 0; i < neu.Count; i++)
            {
                neu[i].GetChild<Label>(0).Text = texte[i];
            }
            (_gedrueckt, _erster) = (gedrueckt >= 0 ? neu[gedrueckt] : _gedrueckt, erster >= 0 ? neu[erster] : _erster);
            if (fokus >= 0)
            {
                neu[fokus].GrabFocus();
            }
        }
        if (Nachgebaut is not null)
        {
            NachgebautMelden(bild, System.Diagnostics.Stopwatch.GetElapsedTime(beginn));
        }
    }

    private async void NachgebautMelden(Vector2 bild, TimeSpan dauer)
    {
        // erst im naechsten Bild hat Godot die neue Tafel angeordnet
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!_tafel.Visible || GetViewport().GetVisibleRect().Size != bild)
        {
            return;
        }
        var (passt, wo, _) = TafelImBild();
        Nachgebaut?.Invoke(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"TAFELNEU bild={bild.X:0}x{bild.Y:0} mass={Mass:0.00} tafel={wo.Position.X:0},{wo.Position.Y:0},{wo.Size.X:0}x{wo.Size.Y:0} knoepfe={KnopfKnoten().Count()} ergebnis={(passt ? "im_bild" : "RAGT_HINAUS")} bau_us={dauer.TotalMicroseconds:0}"));
    }

    private const float StickGross = 170, KnopfRadius = 58;
    private Vector2 _greifarmOrt, _echolotOrt;

    private IEnumerable<ArkadeKnopf> RundeKnoepfe() =>
        [new(Tasten.Greifarm, _texte["greifarm"], _greifarmOrt, KnopfRadius * Mass), new(Tasten.Echolot, _texte["echolot"], _echolotOrt, KnopfRadius * Mass)];

    /// <summary>Wo ein Bedienelement fuer den Finger liegt, in Bildpunkten (fuer Proben).</summary>
    public Vector2 FingerOrt(string was) => was switch { "links" => _stickLinks.Ruhe, "rechts" => _stickRechts.Ruhe, "pause" => _pause.GetGlobalRect().GetCenter(), Tasten.Greifarm => _greifarmOrt, _ => _echolotOrt };

    /// <summary>Halbmesser der Sticks in Bildpunkten (fuer Proben).</summary>
    public float StickRadius => StickGross / 2 * Mass;

    /// <summary>Das Echolot ist nur gedrueckt, weil der rechte Stick auf dem Bildschirm gezogen wird: mit einer Mine am Arm zielt das den Wurf und sendet nichts.</summary>
    public bool NurGezogen => _runde.Visible && _echolotFinger < 0;

    private int _echolotFinger = -1;

    /// <summary>Merkt sich nur, wo die Daumen die Sticks halten, damit sie dort gezeichnet werden; die Eingabe selbst kommt aus der Grundlage.</summary>
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventScreenTouch t || !_runde.Visible)
        {
            return;
        }
        if (!t.Pressed)
        {
            _stickLinks.Finger = _stickLinks.Finger == t.Index ? -1 : _stickLinks.Finger;
            _stickRechts.Finger = _stickRechts.Finger == t.Index ? -1 : _stickRechts.Finger;
            _echolotFinger = _echolotFinger == t.Index ? -1 : _echolotFinger;
            return;
        }
        if (RundeKnoepfe().FirstOrDefault(k => k.Mitte.DistanceTo(t.Position) < k.R * 1.25f) is { R: > 0 } knopf)
        {
            _echolotFinger = knopf.Aufgabe == Tasten.Echolot ? t.Index : _echolotFinger;
        }
        else if (_stickLinks is { Finger: < 0 } && _stickLinks.Flaeche.HasPoint(t.Position))
        {
            (_stickLinks.Wo, _stickLinks.Finger) = (t.Position, t.Index);
        }
        else if (_stickRechts is { Finger: < 0 } && _stickRechts.Flaeche.HasPoint(t.Position))
        {
            (_stickRechts.Wo, _stickRechts.Finger) = (t.Position, t.Index);
        }
    }

    /// <summary>Eine Groesse fuer alle Schrift ausser den Ueberschriften: jede weitere kostet einen Zeichenaufruf.</summary>
    private const float TextGross = 21;

    public int LeistenGross => (int)(TextGross * Mass);

    /// <summary>Fadenkreuz am Mauszeiger, gezeichnet mit der uebrigen Anzeige und darum ohne eigenen Zeichenaufruf.</summary>
    public bool Fadenkreuz { get; set; }

    /// <summary>Zielt ein Stick, steht das Fadenkreuz hier statt am Mauszeiger (Bildpunkte); null = kein Stick zielt.</summary>
    public Vector2? StickKreuz { get; set; }

    /// <summary>Eine Tafel (Start, Teile-Wahl, Wissen, Pause, Ende) liegt ueber dem Spiel.</summary>
    public bool TafelSichtbar => _tafel.Visible;

    /// <summary>Etappe der Endlosfahrt statt der Nummer des Abschnitts, 0 = Reise.</summary>
    public int Etappe { get; set; }

    private string AbschnittText => string.Format(_texte[Etappe > 0 ? "abschnitt_endlos" : "abschnitt"], _abschnitt.Name, Etappe > 0 ? Etappe : _abschnitt.Nummer);

    private void FingerZeigen()
    {
        // liegt ein Controller am Tablet, verschwinden Sticks und Knoepfe, bis wieder ein Finger tippt
        var an = _finger && !_tafel.Visible;
        _sticks.An = an;
        _runde.An = an && _geraet.Jetzt == ArkadeGeraet.Art.Finger;
        if (!_runde.An)
        {
            (_stickLinks.Finger, _stickRechts.Finger, _echolotFinger) = (-1, -1, -1);
        }
        _flaeche.QueueRedraw();
    }

    public void Zeigen(Regeln r, Camera3D kamera)
    {
        (_regeln, _kamera) = (r, kamera);
        _flaeche.QueueRedraw();
    }

    /// <summary>Die ganze Anzeige liegt in einer Zeile am oberen Rand, von hier bis hier in Bildschirmeinheiten (720 = ganze Hoehe); darunter haengen die Schilder.</summary>
    private const float LeisteOben = 12;
    public const float LeisteUnten = 52;

    private Rect2 SignalFeld => new(_flaeche.RandLinks + (22 * Mass), LeisteOben * Mass,
        ThemeDB.FallbackFont.GetStringSize(_texte["signal"], HorizontalAlignment.Left, -1, LeistenGross).X + ((44 + ((_regeln?.Werte.Balken ?? 5) * 34)) * Mass), (LeisteUnten - LeisteOben) * Mass);

    private Rect2 PunkteFeld => new(SignalFeld.End.X + (10 * Mass), SignalFeld.Position.Y,
        ThemeDB.FallbackFont.GetStringSize(PunkteText, HorizontalAlignment.Left, -1, LeistenGross).X + (28 * Mass), SignalFeld.Size.Y);

    private string PunkteText => string.Format(_texte["punkte"], _regeln?.Punkte ?? 0);

    /// <summary>Alle Felder der Anzeige, die gerade im Bild sind (fuer die Pruefung der Schilder).</summary>
    public IEnumerable<(string Name, Rect2 Wo)> Felder()
    {
        if (_tafel.Visible)
        {
            yield break;
        }
        yield return ("Signal", SignalFeld);
        yield return ("Abschnitt", new Rect2(_pause.Position, _pause.Size));
        yield return ("Punkte", PunkteFeld);
        if (_runde.Visible)
        {
            yield return ("Stick", _stickLinks.Flaeche);
            yield return ("Zielstick", _stickRechts.Flaeche);
            foreach (var k in RundeKnoepfe())
            {
                yield return ("Knopf", new Rect2(k.Mitte - (Vector2.One * k.R), Vector2.One * 2 * k.R));
            }
        }
    }

    // ---------- Tafeln ----------

    /// <param name="reihen">Knoepfe von oben nach unten; mehrere in einer Reihe teilen sich ihre Breite.</param>
    public void TafelZeigen(string titel, IReadOnlyList<string> zeilen, bool mitBedienung, params Tafelknopf[][] reihen) =>
        TafelZeigen(titel, zeilen, null, mitBedienung, reihen);

    /// <param name="zusatz">Steht unter den Zeilen, vor den Knoepfen (die Uebersicht der eingebauten Teile bei der Teile-Wahl, ARK-54).</param>
    public void TafelZeigen(string titel, IReadOnlyList<string> zeilen, Func<float, float, Control>? zusatz, bool mitBedienung, params Tafelknopf[][] reihen) =>
        Neu(() => TafelZeigen(titel, zeilen, TextGross, zusatz, mitBedienung, reihen));

    private void TafelZeigen(string titel, IReadOnlyList<string> zeilen, float schrift, Func<float, float, Control>? zusatz, bool mitBedienung, Tafelknopf[][] reihen)
    {
        foreach (var k in _tafel.GetChildren())
        {
            _tafel.RemoveChild(k);
            k.QueueFree();
        }
        var m = Mass;
        // undurchsichtig: sonst scheint die Schrift der Schilder dahinter durch
        _tafel.AddThemeStyleboxOverride("panel", Kasten(new Color(0.01f, 0.2f, 0.28f), 34 * m, Form.Tafel));
        var spalte = Spalte(m);
        _tafel.AddChild(spalte);
        _textSpalte = spalte;
        spalte.AddChild(Text(titel, 40 * m, Hell));
        foreach (var z in zeilen)
        {
            spalte.AddChild(Text(z, schrift * m, Colors.White));
        }
        if (zusatz is not null)
        {
            spalte.AddChild(zusatz(m, Breite * m));
        }
        if (mitBedienung)
        {
            spalte.AddChild(Bedienung(m));
        }
        var knopfSpalte = spalte;
        _gebautFuer = GetViewport().GetVisibleRect().Size;
        var knoepfe = KnopfReihen(knopfSpalte, Breite, m, reihen);
        // Waere die Tafel hoeher als das Bild (lange Liste eingebauter Teile vor der Teile-Wahl, ARK-51), stehen Text und Knoepfe
        // nebeneinander: jede Zeile und jeder Knopf bleibt ganz im Bild und in voller Schriftgroesse lesbar.
        if (!Einspaltig && reihen.Length > 0 && Hoehe(spalte, m) > TafelPlatz.Y)
        {
            knopfSpalte = Spalte(m);
            knopfSpalte.Alignment = BoxContainer.AlignmentMode.Center;
            foreach (var reihe in spalte.GetChildren().OfType<HBoxContainer>().ToList())
            {
                spalte.RemoveChild(reihe);
                knopfSpalte.AddChild(reihe);
            }
            _tafel.RemoveChild(spalte);
            var nebeneinander = new HBoxContainer();
            nebeneinander.AddThemeConstantOverride("separation", (int)(18 * m));
            nebeneinander.AddChild(spalte);
            nebeneinander.AddChild(knopfSpalte);
            _tafel.AddChild(nebeneinander);
        }
        TafelAuf(titel, knoepfe);
    }

    private void TafelAuf(string titel, IReadOnlyList<Button> knoepfe)
    {
        (_schleier.Visible, _tafel.Visible, _pause.Visible) = (true, true, false);
        FingerZeigen();
        _knoepfe = knoepfe;
        // die Lesezeit gehoert zur Wissen-Karte, nicht zur Tafel danach (beim Neubau derselben Tafel bleibt sie)
        _gesperrtBis = _nachbau ? _gesperrtBis : 0;
        RahmenFuehren();
        _erster = knoepfe.FirstOrDefault();
        _erster?.GrabFocus();
        TafelOffen?.Invoke(titel);
    }

    /// <summary>
    /// Fuehrt den Rahmen fuer Pfeiltasten, Steuerkreuz und Stick (ARK-95): links und rechts durch die Reihe, hoch und runter in die naechste Reihe zum Knopf,
    /// der dort am ehesten darunter liegt. Godots eigene Suche nach dem naechsten Knopf liess je nach Breite der Knoepfe einzelne aus, sie waren ohne Maus und
    /// Finger nicht zu erreichen. Eine Reihe sind die Knoepfe in demselben Behaelter; gesperrte zaehlen fuer die Lage mit, werden aber uebersprungen.
    /// </summary>
    private void RahmenFuehren()
    {
        var reihen = _tafel.FindChildren("*", nameof(Button), owned: false).Cast<Button>().GroupBy(b => b.GetParent())
            .Select(g => g.Select((b, i) => (Knopf: b, Lage: (i + 0.5f) / g.Count())).Where(k => k.Knopf.FocusMode != Control.FocusModeEnum.None).ToList())
            .Where(r => r.Count > 0).ToList();
        for (var r = 0; r < reihen.Count; r++)
        {
            for (var i = 0; i < reihen[r].Count; i++)
            {
                var (b, lage) = reihen[r][i];
                NodePath Zu(Button ziel) => b.GetPathTo(ziel);
                NodePath Reihe(int welche) => welche >= 0 && welche < reihen.Count ? Zu(reihen[welche].MinBy(k => Mathf.Abs(k.Lage - lage)).Knopf) : Zu(b);
                (b.FocusNeighborLeft, b.FocusNeighborRight) = (Zu(reihen[r][Math.Max(0, i - 1)].Knopf), Zu(reihen[r][Math.Min(reihen[r].Count - 1, i + 1)].Knopf));
                (b.FocusNeighborTop, b.FocusNeighborBottom) = (Reihe(r - 1), Reihe(r + 1));
            }
        }
    }

    private List<Button> KnopfReihen(VBoxContainer spalte, float breit, float m, Tafelknopf[][] reihen)
    {
        List<Button> knoepfe = [];
        foreach (var reihe in reihen)
        {
            var neben = new HBoxContainer();
            neben.AddThemeConstantOverride("separation", (int)(12 * m));
            spalte.AddChild(neben);
            foreach (var (text, tun, dazu) in reihe)
            {
                var b = dazu.Length > 0 ? Wahlknopf(text, dazu, m) : Knopf(text, m);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.CustomMinimumSize = new Vector2(((breit * m) - (12 * m * (reihe.Length - 1))) / reihe.Length, b.CustomMinimumSize.Y);
                b.Pressed += () =>
                {
                    if (Time.GetTicksMsec() < _gesperrtBis)
                    {
                        return;
                    }
                    _gedrueckt = b;
                    tun();
                };
                neben.AddChild(b);
                knoepfe.Add(b);
            }
        }
        return knoepfe;
    }

    /// <summary>
    /// Ergebnis mit Bestenliste (Weisung ARK-88): Ueberschrift, darunter links die Zeilen und rechts die Liste, darunter die Knoepfe ueber die ganze Breite.
    /// Nach jedem Abschnitt gleich gross, egal wie viele Zeilen es sind (feste Groesse, ARK-59).
    /// </summary>
    public void ErgebnisZeigen(string titel, IReadOnlyList<string> zeilen, Func<float, float, Control> liste, params Tafelknopf[] knoepfe) =>
        Neu(() => ErgebnisBauen(titel, zeilen, liste, knoepfe));

    private void ErgebnisBauen(string titel, IReadOnlyList<string> zeilen, Func<float, float, Control> liste, Tafelknopf[] knoepfe)
    {
        const float Luecke = 26;
        _gebautFuer = GetViewport().GetVisibleRect().Size;
        foreach (var k in _tafel.GetChildren())
        {
            _tafel.RemoveChild(k);
            k.QueueFree();
        }
        var m = Mass;
        _tafel.AddThemeStyleboxOverride("panel", Kasten(new Color(0.01f, 0.2f, 0.28f), 34 * m, Form.Tafel));
        // auf schmalen Bildern (4:3) werden beide Haelften schmaler, die Zeilen brechen dann um; noch schmaler (hoch gehalten, ARK-159) steht die Liste unter den Zeilen
        var untereinander = GetViewport().GetVisibleRect().Size is var bild && bild.X * 0.75f < bild.Y;
        var halb = untereinander ? Mathf.Min(Breite, TafelPlatz.X / m) : Mathf.Min(Breite, ((TafelPlatz.X / m) - Luecke) / 2);
        var ganz = untereinander ? halb : (2 * halb) + Luecke;
        var spalte = Spalte(m);
        spalte.AddThemeConstantOverride("separation", (int)(20 * m));
        spalte.CustomMinimumSize = new Vector2(ganz * m, 0);
        _tafel.AddChild(spalte);
        _textSpalte = spalte;
        spalte.AddChild(Text(titel, 40 * m, Hell));
        BoxContainer neben = untereinander ? new VBoxContainer() : new HBoxContainer();
        neben.AddThemeConstantOverride("separation", (int)(Luecke * m));
        spalte.AddChild(neben);
        var links = Spalte(m);
        links.Alignment = BoxContainer.AlignmentMode.Center;
        var zeile = ThemeDB.FallbackFont.GetHeight((int)(TextGross * m));
        links.CustomMinimumSize = new Vector2(halb * m, (MeisteZeilen * zeile) + ((MeisteZeilen - 1) * 12 * m));
        foreach (var z in zeilen)
        {
            var l = Text(z, TextGross * m, Colors.White);
            l.CustomMinimumSize = new Vector2(halb * m, 0);
            links.AddChild(l);
        }
        neben.AddChild(links);
        neben.AddChild(liste(m, halb * m));
        TafelAuf(titel, KnopfReihen(spalte, ganz, m, [knoepfe]));
    }

    /// <summary>So viele Zeilen hat das laengste Ergebnis (Schluss der Reise): danach richtet sich die Groesse jeder Ergebnistafel.</summary>
    private const int MeisteZeilen = 7;

    private IReadOnlyList<Button> _knoepfe = [];

    /// <summary>Der Rahmen liegt auf diesem Knopf der offenen Tafel statt auf dem ersten (Reihenfolge wie beim Zeigen, ab 0).</summary>
    public void KnopfWaehlen(int nummer)
    {
        _erster = _knoepfe[nummer];
        _erster.GrabFocus();
    }

    /// <summary>Bis hierher (Godot-Uhr in ms) nehmen die Knoepfe der Wissen-Karte noch keinen Druck an.</summary>
    private ulong _gesperrtBis;

    /// <summary>Eigene Karte "Hast du schon gewusst?" (ARK-62 Frage 1 a) mit neutralem Wissens-Zeichen (Gluehbirne) und grosser Schrift; die Knoepfe nehmen erst nach 1 s einen Druck an.</summary>
    public void WissenZeigen(string kopf, string satz, params Tafelknopf[][] reihen) => Neu(() => WissenBauen(kopf, satz, reihen));

    private void WissenBauen(string kopf, string satz, Tafelknopf[][] reihen)
    {
        // die grosse Schrift gleich beim Aufbau: nur so stimmt die Rechnung, ob die Karte ins Bild passt
        TafelZeigen(kopf, [satz], 30, (m, b) => Kabelbild(150 * m), false, reihen);
        var knoepfe = _knoepfe;
        // erst nach 1 s bereit (nicht Disabled: dessen eigener Kasten kostet je Knopf einen Zeichenaufruf), so lange blass; ein Neubau verlaengert das nicht
        _gesperrtBis = _nachbau ? _gesperrtBis : Time.GetTicksMsec() + 1000;
        if (_gesperrtBis <= Time.GetTicksMsec())
        {
            return;
        }
        foreach (var k in knoepfe)
        {
            k.Modulate = new Color(1, 1, 1, 0.4f);
        }
        GetTree().CreateTimer((_gesperrtBis - Time.GetTicksMsec()) / 1000.0).Timeout += () =>
        {
            foreach (var k in knoepfe.Where(GodotObject.IsInstanceValid))
            {
                k.Modulate = Colors.White;
            }
        };
    }

    /// <summary>
    /// Neutrales Wissens-Zeichen (ARK-57 Punkt 4): eine leuchtende Gluehbirne mit tuerkisem Glas, warmem Gluehfaden und Schraubsockel, dazu
    /// Strahlen. Sie sagt nur "hier kommt Wissen" und verspricht kein Thema, passt also zu jedem Satz. Ein Bild, ein Zeichenaufruf.
    /// </summary>
    private static TextureRect Kabelbild(float hoch)
    {
        var n = Math.Max(16, (int)hoch);
        var bild = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        var s = n / 100f;
        var glas = new Vector2(50, 40) * s;
        for (var y = 0; y < n; y++)
        {
            for (var x = 0; x < n; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var farbe = new Color(0, 0, 0, 0);
                void Mal(float abstand, Color f)
                {
                    var a = Mathf.Clamp(0.5f - abstand, 0f, 1f);
                    if (a > 0)
                    {
                        farbe = farbe.Lerp(f, a) with { A = Mathf.Max(farbe.A, a * f.A) };
                    }
                }
                var d = p - glas;
                // Strahlen rundum (8 kurze Striche)
                var w = Mathf.Atan2(d.Y, d.X);
                var stufe = Mathf.PosMod(w + (Mathf.Pi / 8), Mathf.Pi / 4) - (Mathf.Pi / 8);
                var r = d.Length();
                if (d.Y < 20 * s)
                {
                    Mal(Mathf.Max(Mathf.Abs(stufe * r) - (2.2f * s), Mathf.Max((38 * s) - r, r - (47 * s))), new Color(Hell, 0.9f));
                }
                // weicher Schein hinter dem Glas
                Mal((r - (34 * s)) / (6 * s), new Color(Hell, 0.25f));
                // Glas: Kugel, unten in den Hals uebergehend
                var hals = Mathf.Max(Mathf.Abs(p.X - (50 * s)) - Mathf.Lerp(16f, 11f, Mathf.Clamp((p.Y - (55 * s)) / (14 * s), 0f, 1f)) * s, Mathf.Max((52 * s) - p.Y, p.Y - (70 * s)));
                var kolben = Mathf.Min(r - (26 * s), hals);
                Mal(kolben, Color.FromHtml("#bff6ff"));
                Mal(kolben + (3 * s), Color.FromHtml("#3fd8e8"));
                // Gluehfaden: kleiner Bogen mit zwei Haltedraehten
                var faden = Mathf.Abs(new Vector2(p.X - (50 * s), (p.Y - (40 * s)) * 1.4f).Length() - (8 * s)) - (1.6f * s);
                Mal(p.Y < 40 * s ? faden : 9e9f, Color.FromHtml("#fff2b0"));
                foreach (var dx in new[] { -8f, 8f })
                {
                    Mal(Mathf.Max(Mathf.Abs(p.X - ((50 + dx) * s)) - (1.3f * s), Mathf.Max((40 * s) - p.Y, p.Y - (62 * s))), Color.FromHtml("#e8d890"));
                }
                // Sockel: drei Gewinderinge und die Spitze
                for (var i = 0; i < 3; i++)
                {
                    var oy = (72 + (i * 6.5f)) * s;
                    Mal(Mathf.Max(Mathf.Abs(p.X - (50 * s)) - (11.5f * s), Mathf.Abs(p.Y - oy) - (2.6f * s)), Color.FromHtml(i % 2 == 0 ? "#b8c4cc" : "#8a98a2"));
                }
                Mal(Mathf.Max(Mathf.Abs(p.X - (50 * s)) - (5 * s), Mathf.Abs(p.Y - (93 * s)) - (3 * s)), Color.FromHtml("#5a666e"));
                bild.SetPixel(x, y, farbe);
            }
        }
        return new TextureRect { Texture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild))), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(n, n) };
    }

    private static VBoxContainer Spalte(float m)
    {
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", (int)(12 * m));
        spalte.CustomMinimumSize = new Vector2(Breite * m, 0);
        return spalte;
    }

    /// <summary>Platz fuer eine Tafel samt ihrem Rand: das ganze Bild ohne einen schmalen Rand rundherum.</summary>
    private Vector2 TafelPlatz => GetViewport().GetVisibleRect().Size - (Vector2.One * 2 * 12 * Mass) - new Vector2(2 * 34 * Mass, 2 * 34 * 0.55f * Mass);

    /// <summary>
    /// Hoehe einer Spalte, wie sie gezeichnet wird: umgebrochener Text nach der Schrift auf der Spaltenbreite, Knoepfe nach ihrer Mindesthoehe
    /// (vor dem ersten Zeichnen kennt Godot die Hoehe umbrechender Zeilen noch nicht).
    /// </summary>
    private static float Hoehe(VBoxContainer spalte, float m)
    {
        var teile = spalte.GetChildren().OfType<Control>().ToList();
        var hoch = 12 * m * Math.Max(0, teile.Count - 1);
        foreach (var c in teile)
        {
            hoch += c switch
            {
                Label l => ThemeDB.FallbackFont.GetMultilineStringSize(l.Text, HorizontalAlignment.Center, Breite * m, l.GetThemeFontSize("font_size")).Y,
                HBoxContainer h => h.GetChildren().OfType<Control>().Select(k => k.CustomMinimumSize.Y).DefaultIfEmpty(0).Max(),
                _ => c.GetCombinedMinimumSize().Y,
            };
        }
        return hoch;
    }

    /// <summary>Nur fuer die Gegenprobe der Pruefung: Tafeln bleiben immer einspaltig (dann ragt die laengste Teile-Wahl aus dem Bild).</summary>
    public bool Einspaltig { get; set; }

    /// <summary>Liegt die offene Tafel mit allen Knoepfen ganz im Bild? Dazu ihre Lage und ob Text und Knoepfe nebeneinander stehen.</summary>
    public (bool Passt, Rect2 Wo, bool Nebeneinander) TafelImBild()
    {
        var bild = GetViewport().GetVisibleRect();
        var wo = _tafel.GetGlobalRect();
        var knoepfe = _tafel.FindChildren("*", nameof(Button), owned: false).Cast<Control>().Select(b => b.GetGlobalRect());
        return (bild.Encloses(wo) && knoepfe.All(bild.Encloses), wo, _tafel.GetChild(0) is HBoxContainer);
    }

    /// <summary>Neue Aufschrift fuer den eben gedrueckten Knopf.</summary>
    public void Beschriften(string text) => _gedrueckt!.GetChild<Label>(0).Text = text;

    /// <summary>Name in Hellblau, darunter in Weiss, was es bringt.</summary>
    private Button Wahlknopf(string name, string dazu, float m)
    {
        var b = Knopf(name, m);
        var oben = b.GetChild<Label>(0);
        oben.AddThemeColorOverride("font_color", Hell);
        oben.VerticalAlignment = VerticalAlignment.Top;
        var unten = Text(dazu, TextGross * m, Colors.White);
        unten.MouseFilter = Control.MouseFilterEnum.Ignore;
        unten.CustomMinimumSize = Vector2.Zero;
        var zeile = ThemeDB.FallbackFont.GetHeight((int)(TextGross * m));
        var innen = (Breite - 32) * m;
        var hoch = ThemeDB.FallbackFont.GetMultilineStringSize(dazu, HorizontalAlignment.Center, innen, (int)(TextGross * m)).Y;
        (oben.OffsetTop, oben.OffsetBottom) = (10 * m, 0);
        unten.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (unten.OffsetLeft, unten.OffsetRight, unten.OffsetTop) = (16 * m, -16 * m, (12 * m) + zeile);
        b.AddChild(unten);
        b.CustomMinimumSize = new Vector2(0, (26 * m) + zeile + hoch);
        return b;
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

    /// <summary>
    /// Seekarte zwischen Untertitel und Knoepfen der offenen Tafel: eine Station je Abschnitt entlang des Kabels, geschaffte leuchten, noch nicht erreichte sind grau. Gibt es einen
    /// Abschnitt mehrfach (Tag und Nacht), stehen seine Missionen darunter zur Wahl; sonst steht dort sein Name.
    /// </summary>
    /// <param name="meerWaehlen">Blaettert zu einem der vier Meere (je eine Seite mit zehn Stationen).</param>
    public void KarteZeigen(IReadOnlyList<Abschnitt> missionen, int gewaehlt, Func<int, bool> geschafft, Func<int, bool> offen, Action<int> waehlen, Action<int> meerWaehlen)
    {
        _karteGewaehlt = gewaehlt;
        void Merken(int welche)
        {
            _karteGewaehlt = welche;
            waehlen(welche);
        }
        // beim Neubau gilt die Station, die zuletzt gewaehlt wurde
        _aufbau.Add(() => KarteBauen(missionen, _karteGewaehlt, geschafft, offen, Merken, meerWaehlen));
        KarteBauen(missionen, gewaehlt, geschafft, offen, Merken, meerWaehlen);
    }

    private void KarteBauen(IReadOnlyList<Abschnitt> missionen, int gewaehlt, Func<int, bool> geschafft, Func<int, bool> offen, Action<int> waehlen, Action<int> meerWaehlen)
    {
        var m = Mass;
        var meer = Reise.Meer(missionen[gewaehlt].Nummer);
        var erste = (meer * Reise.JeMeer) + 1;
        var stationen = Enumerable.Range(erste, Reise.JeMeer).Select(n => Enumerable.Range(0, missionen.Count).Where(i => missionen[i].Nummer == n).ToList()).ToList();
        // Kopf der Seite: Name des Meers, zu beiden Seiten ein Pfeil zum Blaettern (nur zu Meeren, die schon offen sind)
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, 54 * m) };
        kopf.AddThemeConstantOverride("separation", (int)(12 * m));
        foreach (var (richtung, ziel) in new[] { ("‹", meer - 1), ("", meer), ("›", meer + 1) })
        {
            if (richtung.Length == 0)
            {
                var name = Text(_texte["meer_" + meer], TextGross * m, Hell);
                (name.SizeFlagsHorizontal, name.VerticalAlignment, name.CustomMinimumSize) = (Control.SizeFlags.ExpandFill, VerticalAlignment.Center, Vector2.Zero);
                kopf.AddChild(name);
                continue;
            }
            var pfeil = Knopf(richtung, m);
            pfeil.CustomMinimumSize = new Vector2(70 * m, 54 * m);
            if (ziel is < 0 or >= Reise.Stationen / Reise.JeMeer || !offen((ziel * Reise.JeMeer) + 1))
            {
                (pfeil.Disabled, pfeil.FocusMode, pfeil.Modulate) = (true, Control.FocusModeEnum.None, Colors.Transparent);
            }
            else
            {
                pfeil.Pressed += () => meerWaehlen(ziel);
            }
            kopf.AddChild(pfeil);
        }
        var karte = new Seekarte(Kasten(new Color(0, 0.1f, 0.16f), 0), Kasten(Colors.White, 0, Form.Rund), [.. stationen.Select(s => s.Any(geschafft))], m);
        var wahl = new HBoxContainer { CustomMinimumSize = new Vector2(0, 54 * m) };
        wahl.AddThemeConstantOverride("separation", (int)(12 * m));
        var gruppe = new ButtonGroup();
        for (var i = 0; i < stationen.Count; i++)
        {
            var hier = stationen[i];
            var b = Knopf((erste + i).ToString(System.Globalization.CultureInfo.InvariantCulture), m);
            b.CustomMinimumSize = Vector2.One * Seekarte.Station * m;
            b.Size = b.CustomMinimumSize;
            b.Position = (karte.Ort(i) * m) - (b.Size / 2);
            foreach (var (stand, farbe) in new[] { ("normal", "#0b5870"), ("hover", "#0f6f8c"), ("pressed", "#2fe0fa"), ("hover_pressed", "#2fe0fa"), ("disabled", "#1c3540") })
            {
                b.AddThemeStyleboxOverride(stand, Kasten(Color.FromHtml(farbe), 0, Form.Rund));
            }
            b.AddThemeStyleboxOverride("focus", Kasten(Colors.White, 0, Form.Reif));
            Waehlbar(b, gruppe, hier.Contains(gewaehlt), () =>
            {
                waehlen(hier[0]);
                Wahl(hier, hier[0]);
                RahmenFuehren();
            });
            if (hier.Count == 0 || !offen(erste + i))
            {
                (b.Disabled, b.FocusMode) = (true, Control.FocusModeEnum.None);
                b.GetChild<Label>(0).AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.45f));
            }
            karte.AddChild(b);
        }
        Wahl(stationen.First(s => s.Contains(gewaehlt)), gewaehlt);
        var spalte = _textSpalte!;
        spalte.AddChild(kopf);
        spalte.MoveChild(kopf, 2);
        spalte.AddChild(karte);
        spalte.MoveChild(karte, 3);
        spalte.AddChild(wahl);
        spalte.MoveChild(wahl, 4);
        RahmenFuehren();

        void Wahl(List<int> hier, int an)
        {
            foreach (var k in wahl.GetChildren())
            {
                wahl.RemoveChild(k);
                k.QueueFree();
            }
            if (hier.Count == 1)
            {
                var name = Text(missionen[an].Name, TextGross * m, Colors.White);
                (name.SizeFlagsHorizontal, name.VerticalAlignment) = (Control.SizeFlags.ExpandFill, VerticalAlignment.Center);
                name.SizeFlagsVertical = Control.SizeFlags.Fill;
                wahl.AddChild(name);
                return;
            }
            var arten = new ButtonGroup();
            foreach (var welche in hier)
            {
                var b = Knopf(missionen[welche].Name, m);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                foreach (var stand in new[] { "pressed", "hover_pressed" })
                {
                    b.AddThemeStyleboxOverride(stand, Kasten(Hell, 16 * m));
                }
                // der helle Rahmen waere auf der hellen Flaeche nicht zu sehen
                ((StyleBoxTexture)b.GetThemeStylebox("focus")).ModulateColor = Colors.White;
                Waehlbar(b, arten, welche == an, () => waehlen(welche));
                wahl.AddChild(b);
            }
        }
    }

    private static void Waehlbar(Button b, ButtonGroup gruppe, bool an, Action waehlen)
    {
        (b.ToggleMode, b.ButtonGroup, b.ButtonPressed) = (true, gruppe, an);
        var schrift = b.GetChild<Label>(0);
        void Faerben(bool hell) => schrift.AddThemeColorOverride("font_color", hell ? Color.FromHtml("#04303e") : Colors.White);
        Faerben(an);
        b.Toggled += Faerben;
        b.Toggled += jetzt =>
        {
            if (jetzt)
            {
                waehlen();
            }
        };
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
            return ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild)));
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
            var ort = new Vector2(RandLinks + (22 * m), LeisteOben * m);
            var wort = _a._texte["signal"];
            var breit = Breit(wort);
            Rund(_a.SignalFeld, 10 * m, Grund);
            _schrift.Add((ort + new Vector2(18 * m, 28 * m), wort, Colors.White));
            for (var i = 0; i < r.Werte.Balken; i++)
            {
                var farbe = i >= r.Balken ? new Color(1, 1, 1, 0.22f) : r.Balken == 1 ? Color.FromHtml("#ff6a4a") : Hell;
                Rechteck(new Rect2(ort + new Vector2(breit + ((30 + (i * 34)) * m), 10 * m), new Vector2(29 * m, 20 * m)), farbe);
            }

            // Punkte, rechts der Abschnitt mit Pause
            var pause = new Rect2(_a._pause.Position, _a._pause.Size);
            Rund(pause, 10 * m, _a._pause.IsHovered() ? Grund.Lightened(0.15f) : Grund);
            Rechteck(new Rect2(pause.End.X - (38 * m), pause.Position.Y + (10 * m), 7 * m, 20 * m), Colors.White);
            Rechteck(new Rect2(pause.End.X - (26 * m), pause.Position.Y + (10 * m), 7 * m, 20 * m), Colors.White);
            _schrift.Add((pause.Position + new Vector2(18 * m, 28 * m), _a.AbschnittText, Colors.White));
            Rund(_a.PunkteFeld, 10 * m, Grund);
            _schrift.Add((_a.PunkteFeld.Position + new Vector2(14 * m, 28 * m), _a.PunkteText, Colors.White));

            if (_a._runde.Visible)
            {
                foreach (var k in _a.RundeKnoepfe())
                {
                    Knopf(k);
                }
                Stick(_a._stickLinks.Finger >= 0 ? _a._stickLinks.Wo : _a._stickLinks.Ruhe, ArkadeEingabe.Richtung(), _a._stickLinks.Finger >= 0);
                Stick(_a._stickRechts.Finger >= 0 ? _a._stickRechts.Wo : _a._stickRechts.Ruhe, ArkadeEingabe.Ziel(), _a._stickRechts.Finger >= 0);
            }
            // Ring am Bruch oder Netz: wie weit ist geflickt oder geschnitten
            var ringe = r.Brueche.Where(b => b is { Geflickt: false, Vorbei: false, Fortschritt: > 0 })
                .Select(b => (Ort: _a._kamera!.UnprojectPosition(new Vector3(b.Meter, r.Abschnitt.KabelHoehe(b.Meter), 0)), b.Fortschritt))
                .Concat(r.Netze.Where(n => n is { Weg: false, Fortschritt: > 0 } && n.X > r.Links).Select(n => (_a._kamera!.UnprojectPosition(new Vector3(n.X, n.Y, 1)), n.Fortschritt))).ToList();
            foreach (var (wo, fortschritt) in ringe)
            {
                Kreis(wo, 51 * m, new Color(0, 0.1f, 0.15f, 0.3f));
                // der Bogen aus dicht liegenden Punkten: ein eigener Bogen kostete drei Zeichenaufrufe
                for (var i = 0; i <= fortschritt * 90; i++)
                {
                    Kreis(wo + (Vector2.Up.Rotated(Mathf.Tau * i / 90) * 46 * m), 4 * m, Hell);
                }
            }
            if (_a.Fadenkreuz || _a.StickKreuz is not null)
            {
                var maus = _a.StickKreuz ?? GetLocalMousePosition();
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

            void Knopf(ArkadeKnopf k)
            {
                Kreis(k.Mitte, k.R, Input.IsActionPressed(k.Aufgabe) ? KnopfGedrueckt : Knopfgrund);
                Kreis(k.Mitte, k.R, new Color(1, 1, 1, 0.8f), reif: true);
                _schrift.Add((k.Mitte + new Vector2(-Breit(k.Text) / 2, 7 * m), k.Text, Colors.White));
            }

            void Stick(Vector2 mitte, Vector2 lage, bool gehalten)
            {
                var radius = _a.StickRadius;
                Kreis(mitte, radius, Knopfgrund with { A = gehalten ? 0.55f : 0.4f });
                Kreis(mitte, radius, gehalten ? Hell : new Color(1, 1, 1, 0.6f), reif: true);
                var spitze = mitte + (new Vector2(lage.X, -lage.Y).LimitLength(1) * radius * 0.7f);
                Kreis(spitze, radius * 0.42f, gehalten ? Hell with { A = 0.8f } : new Color(1, 1, 1, 0.5f));
            }
        }
    }
}
