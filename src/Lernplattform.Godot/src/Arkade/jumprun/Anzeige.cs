using System.Text.RegularExpressions;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Herzen, Zellen, Ping, Sprueche, Bildschirmknoepfe und die Tafeln (Titel, Levelauswahl, Pause, Geschafft). Die Knoepfe loesen Godot-Aktionen aus.</summary>
internal sealed partial class Anzeige : CanvasLayer
{
    public enum Welche { Keine, Titel, Auswahl, Pause, Ende, Bilder, Lesen, Buch, Nachwort }

    [Signal]
    public delegate void WeiterEventHandler();

    /// <summary>Die Tafel eines aufgehobenen Tablets ist zu.</summary>
    [Signal]
    public delegate void GelesenEventHandler();

    /// <summary>Das Einsatzbuch soll aufgehen (aus der Pause oder der Levelauswahl).</summary>
    [Signal]
    public delegate void BuchGewuenschtEventHandler();

    [Signal]
    public delegate void VerlassenEventHandler();

    [Signal]
    public delegate void NochEinmalEventHandler();

    /// <summary>Dieses Level spielen.</summary>
    [Signal]
    public delegate void GewaehltEventHandler(string kennung);

    /// <summary>Die Levelauswahl zeigen.</summary>
    [Signal]
    public delegate void AuswahlEventHandler();

    /// <summary>Aus der Levelauswahl zurueck.</summary>
    [Signal]
    public delegate void ZurueckEventHandler();

    [Signal]
    public delegate void RuhigGeaendertEventHandler(bool ruhig);

    [Signal]
    public delegate void HaltenGeaendertEventHandler(bool halten);

    private static readonly Color Tuerkis = new("2fd6c8"), Tafelgrund = new(0.03f, 0.06f, 0.13f, 1);
    private static readonly Color Leistengrund = new(0.03f, 0.06f, 0.13f, 0.72f);
    private readonly bool _touch;
    private readonly ArkadeGeraet _geraet = null!;
    private readonly Zeichnung _bild = null!;
    private readonly ArkadeTouchSticks? _sticks;
    private readonly ArkadeTouchKnoepfe _knoepfe = null!;
    private readonly Label _wer = null!, _spruch = null!;
    private readonly PanelContainer _spruchTafel = null!, _tafel = null!;
    private readonly Label _tafelTitel = null!, _tafelText = null!;
    private readonly Button _weiter = null!, _ruhig = null!, _halten = null!, _nochmal = null!, _naechstes = null!, _auswahl = null!, _zurueck = null!, _verlassen = null!;
    private readonly GridContainer _liste = null!;
    private readonly Button _buch = null!;
    private readonly HBoxContainer _reiter = null!;
    private readonly ScrollContainer _rolle = null!;
    private readonly Label _buchText = null!;

    /// <summary>Reiter „Bestenliste“ (Weisung ARK-39): die Tabelle des ganzen Durchlaufs aus der Arkade-Grundlage, darunter die Level.</summary>
    private readonly ArkadeBestenTafel _besten = null!;
    private readonly Label _bestenText = null!;
    private Action<int>? _reiterWahl;
    private int _reiterOffen;
    private Action _nachwortDanach = () => { };
    private string _naechste = "";
    private Welche _welche;
    private bool _istRuhig, _istHalten;
    private float _mass = 1;

    /// <summary>Hoehe der Tafel mit dem Spruch als Anteil des Bildes, 0 = keine da.</summary>
    public float SpruchHoehe => _spruchTafel.Visible ? _spruchTafel.Size.Y / GetViewport().GetVisibleRect().Size.Y : 0;

    public bool InPause => _welche == Welche.Pause;

    public bool InLesen => _welche == Welche.Lesen;

    public bool InBuch => _welche == Welche.Buch;

    /// <summary>Eine andere Tafel als die Pause ist offen.</summary>
    public bool InTafel => _welche is not (Welche.Keine or Welche.Pause);

    /// <summary>Irgendeine Tafel ist offen, das Spiel steht.</summary>
    public bool Steht => _welche != Welche.Keine;

    /// <summary>Wo im Bild der Sprecher ist; null = er ist nicht zu sehen (Durchsage), dann steht der Spruch oben in der Mitte.</summary>
    public Vector2? Sprecher { get; set; }

    /// <summary>Was die Blase nicht verdecken soll, das Wichtigste zuerst: Ping (wenn er da ist), zuletzt die Figur.</summary>
    public IReadOnlyList<Rect2> Frei { get; set; } = [];

    /// <summary>Wo die Blase steht, null = keine da.</summary>
    public Rect2? Blase => _spruchTafel.Visible ? _spruchTafel.GetRect() : null;

    /// <summary>Die Leiste oben links mit Herzen, Ping und Waffe.</summary>
    public Rect2 Leiste { get; private set; }

    private int _blasenPlatz;

    public Anzeige()
    {
    }

    public Anzeige(bool touch, ArkadeGeraet geraet)
    {
        (_touch, _geraet) = (touch, geraet);
        Layer = 5;
        if (touch)
        {
            AddChild(_sticks = new ArkadeTouchSticks(geraet));
        }
        _bild = new Zeichnung { Haupt = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_bild);
        AddChild(_knoepfe = new ArkadeTouchKnoepfe(Knoepfe));
        _spruchTafel = Tafelrahmen();
        var zeilen = new VBoxContainer();
        _spruchTafel.AddChild(zeilen);
        _wer = new Label();
        _spruch = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        zeilen.AddChild(_wer);
        zeilen.AddChild(_spruch);
        // ein Schriftbild fuer alles, was im Spiel als Schrift ueber dem Bild steht: zusammen ein Aufruf
        foreach (var l in new[] { _wer, _spruch })
        {
            l.AddThemeFontOverride("font", ArkadeFlaeche.Schrift(ThemeDB.FallbackFont));
        }

        _tafel = Tafelrahmen();
        _tafel.Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        _tafel.AddChild(spalte);
        _tafelTitel = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _tafelText = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        spalte.AddChild(_tafelTitel);
        spalte.AddChild(_tafelText);
        _liste = new GridContainer { Columns = 5, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _liste.AddThemeConstantOverride("h_separation", 8);
        _liste.AddThemeConstantOverride("v_separation", 8);
        spalte.AddChild(_liste);
        _reiter = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _reiter.AddThemeConstantOverride("separation", 8);
        spalte.AddChild(_reiter);
        foreach (var (name, nr) in new[] { ("Tablets", 0), ("Einsatzbuch", 1), ("Hast du schon gewusst?", 2), ("Was wirklich geschah", 3), ("Bestenliste", 4) })
        {
            Knopf(_reiter, () => _reiterWahl?.Invoke(nr)).Text = name;
        }
        _rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        spalte.AddChild(_rolle);
        var buchSpalte = new VBoxContainer();
        buchSpalte.AddThemeConstantOverride("separation", 14);
        _rolle.AddChild(buchSpalte);
        _buchText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        buchSpalte.AddChild(_buchText);
        _besten = new ArkadeBestenTafel { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        buchSpalte.AddChild(_besten);
        _bestenText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        buchSpalte.AddChild(_bestenText);
        _naechstes = Knopf(spalte, () => EmitSignal(SignalName.Gewaehlt, _naechste));
        _weiter = Knopf(spalte, () =>
        {
            if (_welche == Welche.Nachwort)
            {
                NachwortZu();
            }
            else
            {
                EmitSignal(_welche == Welche.Lesen ? SignalName.Gelesen : SignalName.Weiter);
            }
        });
        _weiter.Text = "Weiterspielen";
        _nochmal = Knopf(spalte, () => EmitSignal(SignalName.NochEinmal));
        _nochmal.Text = "Noch einmal";
        _auswahl = Knopf(spalte, () => EmitSignal(SignalName.Auswahl));
        _auswahl.Text = "Level wählen";
        _buch = Knopf(spalte, () => EmitSignal(SignalName.BuchGewuenscht));
        _buch.Text = "Einsatzbuch";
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
        _zurueck = Knopf(spalte, () => EmitSignal(SignalName.Zurueck));
        _zurueck.Text = "Zurück";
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

    /// <summary>
    /// Weisung ARK-59 (Nico: das Auswahlfenster wurde beim Ueberfahren mit der Maus groesser und kleiner und flackerte): jedes Fenster bekommt beim
    /// Oeffnen einmal die Hoehe fuer den laengsten Titel und den laengsten Text, die darin je erscheinen koennen (<see cref="Vorrat"/>), danach wechselt
    /// nur noch die Schrift. Gemessen wird mit Godots eigener Zeilenrechnung (das Label selbst bei seiner festen Breite und Schriftgroesse).
    /// </summary>
    private string[] _titelVorrat = [], _textVorrat = [];
    private (Welche, float, int, int, int) _vorratStand;

    /// <summary>Gegenprobe der Fensterprobe: die alte Fassung ohne Vorrat (Hoehe folgt dem Text, fehlende Knoepfe nehmen keinen Platz; ARK-64: die Maus schreibt nur den Text, ohne den Rahmen mitzunehmen).</summary>
    public static bool OhneVorrat;

    /// <summary>Alle Titel und Texte, die das gerade geoeffnete Fenster zeigen kann; der jetzige zaehlt immer mit.</summary>
    public void Vorrat(IEnumerable<string> titel, IEnumerable<string> text)
    {
        (_titelVorrat, _textVorrat) = ([.. titel.Append(_tafelTitel.Text)], [.. text.Append(_tafelText.Text)]);
        _vorratStand = default;
    }

    /// <summary>Ein Knopf, den es in diesem Fenster gerade nicht gibt, haelt trotzdem seinen Platz (unsichtbar, nicht waehlbar), damit das Fenster gleich gross bleibt.</summary>
    /// <param name="grau">Statt unsichtbar grau und nicht waehlbar zu sehen (ARK-65, Titel beim ersten Start).</param>
    private static void Platzhalter(Button b, bool da, bool grau = false)
    {
        b.Visible = b.Visible && (da || !OhneVorrat);
        (b.Modulate, b.Disabled) = (da || (grau && !OhneVorrat) ? Colors.White : Colors.Transparent, !da);
        (b.FocusMode, b.MouseFilter) = da ? (Control.FocusModeEnum.All, Control.MouseFilterEnum.Stop) : (Control.FocusModeEnum.None, Control.MouseFilterEnum.Ignore);
    }

    /// <summary>Hoechste Hoehe, die das Label bei seiner jetzigen Breite fuer einen dieser Texte braucht; der angezeigte Text bleibt.</summary>
    private static float Hoehe(Label l, string[] texte)
    {
        var (alt, h) = (l.Text, 0f);
        foreach (var t in texte)
        {
            l.Text = t;
            h = Math.Max(h, l.GetMinimumSize().Y);
        }
        l.Text = alt;
        return h;
    }

    /// <summary>Fuer die Fensterprobe: wo die Tafel steht und wie gross sie ist (mit Verkleinerung), und was darin steht.</summary>
    public Rect2 TafelRechteck => new(_tafel.Position, _tafel.Size * _tafel.Scale);

    public string TafelInhalt => _tafelTitel.Text + "\n" + (_tafelText.Visible ? _tafelText.Text : "") + (_rolle.Visible ? _buchText.Text : "")
        + string.Concat(_reiter.GetChildren().OfType<Button>().Where(r => r.IsVisibleInTree()).Select(r => r.Text));

    /// <summary>Fuer die Fensterprobe: was man im offenen Fenster umschalten kann, ohne es zu schliessen (Ueberfahren, Auswahl, Reiter, Einstellungen).</summary>
    /// <summary>Text, den jeder Level-Knopf der Auswahl oben zeigt (ARK-64: Pruefung, dass Text und Rahmen zum selben Level gehoeren).</summary>
    private readonly Dictionary<Button, string> _auswahlText = [];

    /// <summary>Knopf, auf den die Probe zuletzt die Maus geschoben hat (null nach Tastatur oder Controller).</summary>
    private Button? _mausAuf;

    /// <summary>Probe: die echte Maus ueber die Mitte des Knopfs schieben (wie eine Bewegung der Hand, nicht nur das Signal).</summary>
    private void MausAuf(Button b)
    {
        _mausAuf = b;
        var mitte = b.GetGlobalRect().GetCenter();
        GetViewport().WarpMouse(mitte);
        ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = mitte, GlobalPosition = mitte, Relative = Vector2.One });
    }

    /// <summary>Levelauswahl: Knoepfe, deren Schrift breiter ist als der Knopf (sie waere dort abgeschnitten).</summary>
    public IEnumerable<string> Abgeschnitten => _welche != Welche.Auswahl ? [] : _liste.GetChildren().OfType<Button>()
        .Where(b => Breite(b, b.GetThemeFontSize("font_size")) > b.Size.X - b.GetThemeStylebox("normal").GetMinimumSize().X).Select(b => b.Text.Split('\n')[0]);

    private static float Breite(Button b, int schrift) => b.GetThemeFont("font").GetMultilineStringSize(b.Text, HorizontalAlignment.Left, -1, schrift).X;

    /// <summary>Platz fuer den Namen auf einem Level-Knopf. Aus der Breite der Tafel gerechnet, nicht am Knopf gemessen: der kennt seine Breite im ersten Bild noch nicht.</summary>
    private float Platz(Button b, float tafel) =>
        MathF.Floor((tafel - (2 * TafelRand) - ((_liste.Columns - 1) * _liste.GetThemeConstant("h_separation"))) / _liste.Columns) - b.GetThemeStylebox("normal").GetMinimumSize().X;

    /// <summary>Die Knoepfe der Levelauswahl sind alle gleich breit; ein langer Name („4-Bonus Weltraumspaziergang“) wird kleiner geschrieben statt abgeschnitten.</summary>
    private int Passend(Button b, int schrift, float tafel)
    {
        while (!OhneVorrat && schrift > 9 && Breite(b, schrift) > Platz(b, tafel))
        {
            schrift--;
        }
        return schrift;
    }

    /// <summary>Levelauswahl: leer, wenn der Text oben zum markierten Knopf gehoert (oder noch keiner gewaehlt ist), sonst was nicht passt.</summary>
    public string AuswahlFehler => _welche != Welche.Auswahl ? ""
        : _mausAuf is { } maus && GetViewport().GuiGetFocusOwner() != maus ? $"Maus auf {maus.Text.Split('\n')[0]}, Rahmen auf {(GetViewport().GuiGetFocusOwner() as Button)?.Text.Split('\n')[0] ?? "nichts"}"
        : _tafelText.Text.Length == 0 ? ""
        : GetViewport().GuiGetFocusOwner() is Button f && _auswahlText.TryGetValue(f, out var soll)
            ? soll == _tafelText.Text ? "" : $"Rahmen auf {f.Text.Split('\n')[0]}, Text gehoert zu {_auswahlText.FirstOrDefault(e => e.Value == _tafelText.Text).Key?.Text.Split('\n')[0] ?? "keinem Level"}"
            : "Text oben, aber kein Level markiert";

    public IEnumerable<(string Name, Action Schalten)> Zustaende() => _welche switch
    {
        Welche.Auswahl => _liste.GetChildren().OfType<Button>().Where(b => !b.Disabled).SelectMany(b => new (string, Action)[]
            { ($"Maus {b.Text.Split('\n')[0]}", () => MausAuf(b)), ($"Fokus {b.Text.Split('\n')[0]}", () => { _mausAuf = null; b.GrabFocus(); }) }),
        Welche.Pause => [("Schwierigkeit", () => _ruhig.EmitSignal(BaseButton.SignalName.Pressed)), ("Schiessen", () => _halten.EmitSignal(BaseButton.SignalName.Pressed)),
            ("Schwierigkeit zurueck", () => _ruhig.EmitSignal(BaseButton.SignalName.Pressed)), ("Schiessen zurueck", () => _halten.EmitSignal(BaseButton.SignalName.Pressed))],
        Welche.Buch => _reiter.GetChildren().OfType<Button>().Where(b => b.Visible).Select(b => ($"Reiter {b.Text}", (Action)(() => b.EmitSignal(BaseButton.SignalName.Pressed)))),
        _ => [],
    };

    private PanelContainer Tafelrahmen()
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var s = ArkadeFesthalten.Halten(new StyleBoxFlat { BgColor = Tafelgrund, BorderColor = Tuerkis });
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
        foreach (var (name, farbe, rand) in new[] { ("normal", "1a2846", "3a4d78"), ("hover", "24375f", "2fd6c8"), ("pressed", "0f6f68", "2fd6c8"), ("focus", "00000000", "ffb300"), ("disabled", "0c1322", "22304f") })
        {
            var s = ArkadeFesthalten.Halten(new StyleBoxFlat { BgColor = new(farbe), BorderColor = new(rand) });
            s.SetBorderWidthAll(name == "focus" ? 4 : 2);
            s.SetCornerRadiusAll(8);
            s.SetContentMarginAll(10);
            b.AddThemeStyleboxOverride(name, s);
        }
        b.Pressed += was;
        wohin.AddChild(b);
        return b;
    }

    public void Titel(string name) => _titel = name;

    private string _titel = "";

    public void Einstellen(bool ruhig, bool halten)
    {
        (_istRuhig, _istHalten) = (ruhig, halten);
        _ruhig.Text = ruhig ? "Schwierigkeit: Ruhig (5 Herzen)" : "Schwierigkeit: Normal (3 Herzen)";
        _halten.Text = halten ? "Schießen: gedrückt halten" : "Schießen: einmal antippen";
    }

    public void Tafel(Welche w)
    {
        // nur im Buch hat „Zurück“ einen Nachbarn links (den letzten Reiter), in der Levelauswahl nicht
        _zurueck.FocusNeighborLeft = "";
        AllesLos();
        (_welche, _tafel.Visible) = (w, w != Welche.Keine);
        if (_seite is not null)
        {
            // die Bilder liegen ueber allem: was auch immer danach aufgeht, sie duerfen nicht davor stehen bleiben
            _seite.Visible = w == Welche.Bilder;
        }
        (_titelVorrat, _textVorrat, _vorratStand) = ([], [], default);
        // am Ende dieses Schritts, wenn auch die Texte stehen, aber noch vor dem Zeichnen
        Callable.From(Anordnen).CallDeferred();
        _weiter.Visible = w is Welche.Pause or Welche.Titel or Welche.Lesen or Welche.Nachwort;
        _nochmal.Visible = w is Welche.Pause or Welche.Ende;
        _naechstes.Visible = w == Welche.Ende;
        Platzhalter(_naechstes, _naechste.Length > 0);
        _auswahl.Visible = w is not (Welche.Auswahl or Welche.Lesen or Welche.Buch or Welche.Nachwort);
        Platzhalter(_auswahl, true);
        _liste.Visible = w == Welche.Auswahl;
        _zurueck.Visible = w is Welche.Auswahl or Welche.Buch;
        _buch.Visible = w is Welche.Pause or Welche.Auswahl;
        _reiter.Visible = w == Welche.Buch;
        _rolle.Visible = w is Welche.Buch or Welche.Nachwort;
        _verlassen.Visible = w is not (Welche.Auswahl or Welche.Lesen or Welche.Buch or Welche.Nachwort);
        _ruhig.Visible = w is Welche.Pause or Welche.Titel;
        _halten.Visible = w == Welche.Pause;
        _tafelText.Visible = w is not (Welche.Buch or Welche.Nachwort);
        _tafelText.HorizontalAlignment = HorizontalAlignment.Center;
        switch (w)
        {
            case Welche.Pause:
                (_tafelTitel.Text, _tafelText.Text, _weiter.Text) = ("Pause", Steuerung(_touch), "Weiterspielen");
                _weiter.GrabFocus();
                break;
            case Welche.Titel:
                _weiter.GrabFocus();
                break;
            case Welche.Lesen or Welche.Nachwort:
                _weiter.Text = "Weiter";
                _weiter.GrabFocus();
                break;
            case Welche.Ende:
                (_naechste.Length > 0 ? _naechstes : _auswahl).GrabFocus();
                break;
        }
    }

    public void Titelbild(string level, bool schonGespielt, string satz)
    {
        Tafel(Welche.Titel);
        (_tafelTitel.Text, _tafelText.Text) = ("Neustart", satz);
        _weiter.Text = (schonGespielt ? "Weiter: " : "Los: ") + level;
        // ARK-65 (Nico 26.12.): beim allerersten Start ein grauer Knopf „Level wählen“, nie waehlbar, erst nach dem ersten geschafften Level
        Platzhalter(_auswahl, schonGespielt, grau: true);
        Vorrat([], []);
    }

    /// <summary>
    /// Probe ARK-65: leer, wenn der Knopf „Level wählen“ am Titel zu sehen ist und beim ersten Start weder per Maus, Tasten, Controller noch
    /// direkt den Fokus bekommt; danach waehlbar. Sonst, was nicht stimmt. Der Fokus steht danach wieder auf dem ersten Knopf.
    /// </summary>
    public string TitelKnopfFehler(bool ersterStart)
    {
        var b = _auswahl;
        var fehler = !b.IsVisibleInTree() || b.Modulate.A < 0.99f ? "nicht zu sehen"
            : ersterStart && !b.Disabled ? "drueckbar"
            : ersterStart && b.MouseFilter != Control.MouseFilterEnum.Ignore ? "Maus erreicht ihn"
            : ersterStart && _weiter.FindValidFocusNeighbor(Side.Bottom) == b ? "Tasten oder Controller erreichen ihn"
            : !ersterStart && (b.Disabled || b.FocusMode == Control.FocusModeEnum.None) ? "nicht waehlbar" : "";
        b.GrabFocus();
        var fokus = GetViewport().GuiGetFocusOwner() == b;
        fehler = fehler.Length > 0 ? fehler : ersterStart && fokus ? "bekommt den Fokus" : !ersterStart && !fokus ? "bekommt keinen Fokus" : "";
        _weiter.GrabFocus();
        return fehler;
    }

    /// <summary>Name der Gesamtliste (Nico 27.12.2026: Summe der Bestzeiten statt ganzer Durchlauf).</summary>
    internal const string GesamtName = "Summe deiner Bestzeiten";

    internal static string Uhr(float zeit) => $"{(int)zeit / 60}:{(int)zeit % 60:00}";

    private static string Notizen(Level l, LevelStand s) => string.Join("\n", l.Dinge.Where(d => d.Art == "karte").Select((d, nr) => s.Karten.Contains(nr) ? "„" + d.Text + "“" : "").Where(x => x.Length > 0));

    /// <summary>Ein aufgehobenes Tablet: geht sofort auf, ein Druck schliesst es (Nico, Weisung ARK-20).</summary>
    /// <param name="vorrat">Alle Titel und Texte, die ein Tablet haben kann (ARK-59: jedes Tablet ist gleich gross).</param>
    public void Lesen(string titel, string text, (IEnumerable<string> Titel, IEnumerable<string> Text) vorrat = default)
    {
        Tafel(Welche.Lesen);
        (_tafelTitel.Text, _tafelText.Text) = (titel, text);
        Vorrat(vorrat.Titel ?? [], vorrat.Text ?? []);
    }

    /// <summary>Einsatzbuch: in Ruhe nachlesen, was man gefunden hat. Drei Reiter: Geschichts-Tablets, Eintraege am Ende jeder Welt, Wissen.</summary>
    /// <param name="listen">Bestenlisten fuer den fuenften Reiter (null = Reiter fehlt).</param>
    public void Buch(Reihe reihe, Fortschritt stand, IReadOnlyDictionary<string, Level> alle, Texte texte, int reiter = 0,
        (ArkadeBestenliste Durchlauf, IReadOnlyDictionary<string, ArkadeBestenliste> Level, double Spielzeit)? listen = null)
    {
        Tafel(Welche.Buch);
        _tafelTitel.Text = "Einsatzbuch";
        _reiterWahl = nr => Buch(reihe, stand, alle, texte, nr, listen);
        _reiter.GetChild<Button>(4).Visible = listen is not null;
        reiter = reiter == 4 && listen is null ? 0 : reiter;
        // „Was wirklich geschah“ verraet die ganze Geschichte: den Reiter gibt es erst, wenn die Station gerettet ist (Weisung ARK-25)
        var gerettet = stand.Von(reihe.Alle[^1]).Geschafft;
        _reiter.GetChild<Button>(3).Visible = gerettet;
        reiter = reiter == 3 && !gerettet ? 0 : reiter;
        _reiterOffen = reiter;
        (_besten.Visible, _bestenText.Visible) = (reiter == 4, reiter == 4);
        var zeilen = new List<string>();
        switch (reiter)
        {
            case 0:
                foreach (var k in reihe.Alle.Where(k => alle[k].Dinge.Any(d => d.Art == "karte")))
                {
                    var (l, s) = (alle[k], stand.Von(k));
                    var tablets = l.Dinge.Where(d => d.Art == "karte").Select((d, nr) => s.Karten.Contains(nr) ? "„" + d.Text + "“" : "noch nicht gefunden");
                    zeilen.Add(l.Name + "\n" + string.Join("\n", tablets));
                }
                break;
            case 1:
                foreach (var w in reihe.Welten)
                {
                    var ende = w.Level[^1];
                    var eintrag = texte.Von(ende).Einsatzbuch;
                    if (eintrag.Length > 0)
                    {
                        zeilen.Add(w.Name + "\n" + (stand.Von(ende).Geschafft ? eintrag : "noch offen"));
                    }
                }
                break;
            case 3:
                zeilen.Add(texte.Nachwort.Ganz);
                break;
            case 4:
                zeilen.Add($"Gesamtspielzeit: {ArkadeBestenstand.Dauer(listen!.Value.Spielzeit)} (alle Versuche, ohne Pausen)");
                zeilen.Add($"{GesamtName}: alle deine Bestzeiten zusammengezählt, auch die der Bonuslevel. Sie steht, sobald jedes Level eine Bestzeit hat, und wird nur mit einer neuen Bestzeit kürzer.");
                _besten.Fuellen(listen.Value.Durchlauf, Groesse(20));
                _bestenText.Text = "Je Level: deine Bestzeit und dein Platz\n" + string.Join("\n", reihe.MitBonus.Select(k => (k, l: listen.Value.Level[k])).Select(e =>
                    $"{alle[e.k].Name}: " + (e.l.EigenerBestwert > 0 ? $"Bestzeit {ArkadeBestenliste.Text(e.l.EigenerBestwert, e.l.Wertung)}, Platz {Platz(e.l)}" : "noch keine Zeit")
                    + $"   (Platz 1: {e.l.Eintraege[0].Name} {ArkadeBestenliste.Text(e.l.Eintraege[0].Wert, e.l.Wertung)})"));
                break;
            default:
                foreach (var k in reihe.MitBonus.Where(k => alle[k].Dinge.Any(d => d.Art == "wissen")))
                {
                    var d = alle[k].Dinge.First(d => d.Art == "wissen");
                    zeilen.Add(stand.Von(k).Wissen ? d.Titel + "\n" + d.Text : alle[k].Name + "\nnoch versteckt");
                }
                zeilen.AddRange(stand.Von(reihe.Alle[^1]).Geschafft ? texte.NachSchluss.Select(n => n.Titel + "\n" + n.Text) : ["Nach dem Schluss kommt hier noch etwas dazu."]);
                break;
        }
        _buchText.Text = string.Join("\n\n", zeilen);
        _rolle.ScrollVertical = 0;
        // vom letzten Reiter nach rechts auf „Zurück“ und von dort nach links zurueck: sonst kaeme man ohne Maus erst am Ende des langen Textes dorthin
        var letzter = _reiter.GetChildren().OfType<Button>().Last(r => r.Visible);
        foreach (var r in _reiter.GetChildren().OfType<Button>())
        {
            r.FocusNeighborRight = r == letzter ? r.GetPathTo(_zurueck) : "";
        }
        _zurueck.FocusNeighborLeft = _zurueck.GetPathTo(letzter);
        (_reiter.GetChild<Button>(reiter)).GrabFocus();
    }

    /// <summary>Platz der eigenen Bestzeit in der Liste („nicht unter den besten zehn“, wenn sie herausgefallen ist).</summary>
    private static string Platz(ArkadeBestenliste l) => l.Eintraege.Select((e, i) => (e, i)).FirstOrDefault(x => x.e.Eigen && x.e.Wert == l.EigenerBestwert) is { e: not null } t
        ? $"{t.i + 1}" : "nicht unter den besten zehn";

    /// <summary>
    /// Nach den Schlussbildern: „Was wirklich geschah“ als eigene Seite (Weisung ARK-25), undurchsichtig wie ein Tablet und mit derselben Schrift wie das Buch.
    /// Der Text rollt wie im Buch; „Weiter“, Zurueck und Pause schliessen sie sofort, danach geht es mit <paramref name="danach"/> weiter.
    /// </summary>
    public void Nachwort(NachwortText text, Action danach)
    {
        Tafel(Welche.Nachwort);
        (_tafelTitel.Text, _buchText.Text, _nachwortDanach) = (text.Titel, text.Ganz, danach);
        (_besten.Visible, _bestenText.Visible) = (false, false);
        _rolle.ScrollVertical = 0;
    }

    private void NachwortZu()
    {
        Tafel(Welche.Keine);
        _nachwortDanach();
    }

    /// <summary>Rollt den Text im Buch oder im Nachwort so weit wie moeglich nach unten (fuer die Bilderprobe).</summary>
    public void GanzUnten() => _rolle.ScrollVertical = (int)_rolle.GetVScrollBar().MaxValue;

    /// <summary>Levelauswahl: je Welt ihre Level; gesperrte zeigen nur ihre Nummer. Wer ein Level anwaehlt, liest darunter die gefundenen Notizen.</summary>
    /// <param name="bestzeit">Eigene Bestzeit je Level aus der Bestenliste (mit Fehlversuchen); 0 = keine, dann die Zeit aus dem Spielstand.</param>
    public void Karte(Reihe reihe, Fortschritt stand, IReadOnlyDictionary<string, Level> alle, Func<string, double>? bestzeit = null)
    {
        _mausAuf = null;
        _auswahlText.Clear();
        foreach (var alt in _liste.GetChildren())
        {
            _liste.RemoveChild(alt);
            alt.QueueFree();
        }
        Tafel(Welche.Auswahl);
        (_tafelTitel.Text, _tafelText.Text) = ("Level wählen", "");
        Button? zuerst = null;
        var texte = new List<string>();
        foreach (var k in reihe.MitBonus)
        {
            var (frei, s, l) = (stand.Frei(reihe, k), stand.Von(k), alle[k]);
            s = bestzeit?.Invoke(k) is > 0 and var eigen ? s with { Bestzeit = (float)eigen } : s;
            var karten = l.Dinge.Count(d => d.Art == "karte");
            var b = Knopf(_liste, () => EmitSignal(SignalName.Gewaehlt, k));
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Disabled = !frei;
            b.FocusMode = frei ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
            var bonus = reihe.WeltVon(k) is var welt && welt.Bonus == k;
            b.ClipText = true;
            b.Text = bonus && !frei ? $"{k}\nTablets: {stand.Karten(welt)} von {Fortschritt.KartenFuerBonus(welt)}" : !frei ? $"{k}\nnoch dunkel"
                : $"{l.Name}\n" + (!s.Geschafft ? "nicht geschafft" : bonus ? $"{Uhr(s.Bestzeit)}, Ziel {Uhr(l.Zielzeit)}" : karten > 0 ? $"{Uhr(s.Bestzeit)}, Tablets {s.Karten.Count} von {karten}" : Uhr(s.Bestzeit));
            string Text(LevelStand st) => karten == 0 ? bonus ? $"{l.Name}: eine Erinnerung von Ping an die Station, als sie noch hell war" : l.Name : Notizen(l, st) is { Length: > 0 } n ? $"Tablets aus {k}:\n{n}" : $"{k}: noch kein Tablet gefunden";
            void Lesen() => _tafelText.Text = Text(s);
            _auswahlText[b] = Text(s);
            b.FocusEntered += Lesen;
            if (!OhneVorrat)
            {
                // ARK-64: einzige Markierung ist der gelbe Rahmen; der tuerkise Rand unter der Maus waere eine zweite, sobald Tastatur
                // oder Controller den Rahmen weiterschieben, waehrend die Maus noch auf dem alten Level steht
                b.AddThemeStyleboxOverride("hover", b.GetThemeStylebox("normal"));
            }
            // ARK-64: immer nur EIN Level ausgewaehlt. Die Maus setzt den Fokus (gelber Rahmen) auf ihren Knopf, der Text folgt dem Fokus.
            // Vorher schrieb die Maus nur den Text, der Rahmen blieb auf dem Level von Tastatur oder Controller.
            b.MouseEntered += OhneVorrat ? Lesen : () =>
            {
                if (!b.Disabled)
                {
                    b.GrabFocus();
                }
            };
            zuerst = frei ? b : zuerst;
            // ARK-59: auch der Text, wenn alle Tablets gefunden sind, damit das Fenster mit dem Spielstand nicht waechst
            texte.Add(Text(s));
            texte.Add(Text(s with { Karten = [.. Enumerable.Range(0, karten)] }));
        }
        // ARK-59: die Hoehe fuer den laengsten Text, der beim Ueberfahren erscheinen kann (vorher wuchs und schrumpfte das Fenster mit ihm)
        _tafelText.Text = "";
        Vorrat([], texte);
        (zuerst ?? _zurueck).GrabFocus();
    }

    /// <summary>Die Zeile oben in der Mitte; im Bonuslevel steht hinter dem Titel die Uhr.</summary>
    public string Titelzeile => !_tafel.Visible && Visible ? _titel : "";

    /// <summary>Alles, was sonst gerade als Schrift ueber dem Spiel steht, ohne die Tafel der Pause (fuer die Probe: nie eine Taste nennen).</summary>
    public IEnumerable<string> Eingeblendet => _tafel.Visible ? [] : _bild.Geschrieben.Concat(_knoepfe.Texte).Concat(new[] { _wer, _spruch }.Where(l => l.IsVisibleInTree()).Select(l => l.Text));

    /// <summary>Uebersicht fuer die Pause: beide Geraete, denn hier schaut man nach, bevor man wechselt; am Tablet Bildschirm und Controller.</summary>
    private static string Steuerung(bool touch)
    {
        var zeilen = new List<string>();
        if (touch)
        {
            zeilen.Add("Bildschirm\nLaufen: linker Stick   Springen: Knopf oder linker Stick nach oben\nAktion, Rutschen, Stampfen: Knopf oder linker Stick nach unten\n"
                + "Zielen und schießen: rechter Stick   Dauerfeuer: Knopf Schießen   Waffe wechseln: Knopf Waffe");
        }
        foreach (var (geraet, kopf) in new[] { (ArkadeGeraet.Art.Tastatur, "Maus und Tastatur"), (ArkadeGeraet.Art.Controller, "Controller") }.Skip(touch ? 1 : 0))
        {
            string T(params string[] aufgaben) => string.Join(" / ", aufgaben.SelectMany(a => ArkadeEingabe.Zeichen(a, geraet, alle: true)).Select(z => z.Text).Distinct());
            zeilen.Add($"{kopf}\nLaufen: {T(ArkadeBelegung.Links, ArkadeBelegung.Rechts)}   Springen: {T(ArkadeBelegung.Springen)}\nAktion, Rutschen, Stampfen: {T(ArkadeBelegung.Handeln)}\n"
                + $"Zielen: {T(ArkadeBelegung.MausZielen)}   Schießen: {T(ArkadeBelegung.Schiessen)}{(geraet == ArkadeGeraet.Art.Tastatur ? "\n" : "   ")}Waffe wechseln: {T(ArkadeBelegung.Waffe)}");
        }
        return string.Join("\n\n", zeilen);
    }

    /// <param name="einsatzbuch">Am Ende einer Welt der Eintrag ins Einsatzbuch, sonst leer.</param>
    /// <param name="ergebnis">Zeit des Levels mit Fehlversuchen, Bestzeit und Platz (Weisung ARK-39); null = nur die Zeit dieses Laufs.</param>
    /// <param name="durchlauf">Sobald jedes Level der Reihe eine Bestzeit hat: die Summe der Bestzeiten mit Platz in der Gesamtliste.</param>
    /// <param name="vorrat">Alle Titel und Texte, die diese Tafel je zeigen kann (ARK-59, <see cref="EndeText"/>).</param>
    public void Geschafft(Lauf l, LevelStand stand, (string Kennung, string Name)? weiter, (string Titel, string Zeile) nachricht, string einsatzbuch = "",
        ArkadeErgebnis? ergebnis = null, ArkadeErgebnis? durchlauf = null, (IEnumerable<string> Titel, IEnumerable<string> Text) vorrat = default)
    {
        _naechste = weiter?.Kennung ?? "";
        // ohne naechstes Level haelt der Knopf seinen Platz (ARK-59), darum auch dann eine Zeile Text
        _naechstes.Text = weiter is { } w ? $"Weiter: {w.Name}" : "Weiter";
        Tafel(Welche.Ende);
        _tafelTitel.Text = nachricht.Titel;
        var (karten, roboter) = (l.Level.Dinge.Count(d => d.Art == "karte"), l.Gegner.Count(g => g.IstRoboter));
        _tafelText.Text = EndeText(ergebnis is { } e ? Ergebnis("Zeit", e) + "\n" : $"Zeit {Uhr(l.Zeit)}   ", durchlauf is { } d ? Ergebnis(GesamtName, d) + "\n" : "",
            l.ZellenZeile, (karten, l.Karten), l.Level.Dinge.Any(d => d.Art == "wissen") ? stand.Wissen || l.Wissen : null, (roboter, l.Abgeschaltet, l.Treffer, l.Stuerze),
            nachricht.Zeile, einsatzbuch, Notizen(l.Level, stand));
        Vorrat(vorrat.Titel ?? [], vorrat.Text ?? []);
    }

    /// <summary>Text der Tafel im Ziel; auch fuer den Vorrat der laengsten moeglichen Tafel (ARK-59).</summary>
    /// <param name="wissen">null = das Level hat kein Wissens-Tablet.</param>
    internal static string EndeText(string zeit, string durchlauf, string zellen, (int Alle, int Gefunden) karten, bool? wissen, (int Alle, int Aus, int Treffer, int Stuerze) roboter,
        string zeile, string einsatzbuch, string notizen) =>
        // jede Angabe bleibt in einer Zeile zusammen, umbrochen wird nur zwischen ihnen
        Regex.Replace(zeit + durchlauf + zellen + (karten.Alle > 0 ? $"   Tablets {karten.Gefunden} von {karten.Alle}" : "")
        + (wissen is { } w ? w ? "   Wissen gefunden" : "   Wissen noch versteckt" : "")
        + "\n" + (roboter.Alle > 0 ? $"Roboter abgeschaltet {roboter.Aus} von {roboter.Alle}   Treffer {roboter.Treffer}   " : "") + $"Abstürze {roboter.Stuerze}", "(?<! ) (?! )", "\u00a0")
        + (zeile.Length > 0 ? "\n\n" + zeile : "")
        + (einsatzbuch.Length > 0 ? "\n\nEinsatzbuch: " + einsatzbuch : "")
        + (notizen.Length > 0 ? "\n\nAuf den Tablets steht:\n" + notizen : "");

    /// <summary>Eine Zeile wie „Zeit 0:41   Bestzeit 0:38   Platz 4 von 10“; ein Platz ausserhalb der Liste wird so gesagt.</summary>
    internal static string Ergebnis(string was, ArkadeErgebnis e) =>
        $"{was} {ArkadeBestenliste.Text(e.Wert, ArkadeWertung.Zeit)}   " + (was == GesamtName ? e.NeueBestzeit ? "Kürzer als vorher!   " : ""
            : e.NeueBestzeit ? "Neue Bestzeit!   " : $"Bestzeit {ArkadeBestenliste.Text(e.Bestwert, ArkadeWertung.Zeit)}   ")
        + (e.Platz > 0 ? $"Platz {e.Platz} von {ArkadeBestenliste.Plaetze}" : "noch nicht unter den besten zehn");

    public void Zeigen(Lauf l, bool feuer)
    {
        (_bild.Lauf, _bild.Feuer) = (l, feuer);
        Anordnen();
        var g = _bild.Size;
        SticksSetzen(g, l);
        if (l.Level.Zielzeit > 0)
        {
            _titel = $"{l.Level.Name}   {Uhr(l.Zeit)} / {Uhr(l.Level.Zielzeit)}";
        }

        var spricht = l.BlaseNr >= 0 && !_tafel.Visible;
        if (spricht)
        {
            var s = l.Level.Sprueche[l.BlaseNr];
            var b = Math.Min((Sprecher is null ? 760 : 520) * _mass, g.X * 0.6f);
            Umbruch(_spruch, b);
            (_wer.Text, _wer.Visible, _spruch.Text) = (s.Wer, s.Wer.Length > 0, s.Text);
            _wer.AddThemeFontSizeOverride("font_size", Groesse(20));
            _wer.AddThemeColorOverride("font_color", s.Wer == "Ping" ? Tuerkis : new("ff7a5c"));
            _spruch.AddThemeFontSizeOverride("font_size", Groesse(22));
            _spruchTafel.Size = new(b, 0);
            // die Blase steht ueber dem Sprecher und bleibt immer ganz im Bild und unter der Leiste oben
            var oben = 66 * _mass;
            _spruchTafel.Position = BlasenOrt(g, new(b, _spruchTafel.Size.Y), oben);
        }
        else
        {
            _blasenPlatz = 0;
        }
        _spruchTafel.Visible = spricht;
    }

    /// <summary>
    /// Masse, Lage und Schriftgroessen des offenen Fensters (und das Bild dahinter). Laeuft jedes Bild und zusaetzlich, sobald ein Fenster aufgeht (<see cref="Tafel"/>):
    /// was erst nach dem Rechenschritt des Spiels aufgeht, stand sonst ein Bild lang ungeordnet da (Bildergeschichte: Text unter den Knoepfen; Probe <c>--erstbildprobe</c>).
    /// </summary>
    private void Anordnen()
    {
        var g = GetViewport().GetVisibleRect().Size;
        _mass = Math.Min(g.X / 1280, g.Y / 720);
        _bild.Size = g;
        _bild.QueueRedraw();
        _knoepfe.An = !_tafel.Visible && _welche != Welche.Bilder;
        BilderSetzen(g);
        // auch solange man sie nicht sieht, sonst ist die Tafel in ihrem ersten Bild haushoch
        var tafel = Math.Min((_welche == Welche.Auswahl ? 1180 : 860) * _mass, g.X * 0.94f);
        Umbruch(_tafelText, tafel);
        Umbruch(_tafelTitel, tafel);
        if (_tafel.Visible)
        {
            _tafelTitel.AddThemeFontSizeOverride("font_size", Groesse(34));
            foreach (var c in new Control[] { _tafelText, _buchText, _bestenText, _buch, _naechstes, _weiter, _nochmal, _auswahl, _ruhig, _halten, _zurueck, _verlassen }.Concat(_liste.GetChildren().OfType<Control>()).Concat(_reiter.GetChildren().OfType<Control>()))
            {
                c.AddThemeFontSizeOverride("font_size", c.GetParent() == _liste ? Passend((Button)c, Groesse(17), tafel) : Groesse(22));
            }
            // ARK-59: einmal je Fenster (und wenn sich Breite oder Schrift aendern) die Hoehe fuer den laengsten Inhalt, nie beim Ueberfahren
            var stand = (_welche, tafel, Groesse(22), _titelVorrat.Length, _textVorrat.Length);
            if (stand != _vorratStand)
            {
                _vorratStand = stand;
                _tafelTitel.CustomMinimumSize = new(_tafelTitel.CustomMinimumSize.X, OhneVorrat ? 0 : Hoehe(_tafelTitel, _titelVorrat));
                _tafelText.CustomMinimumSize = new(_tafelText.CustomMinimumSize.X, OhneVorrat ? 0 : Hoehe(_tafelText, _textVorrat));
            }
            if (_welche is Welche.Buch or Welche.Nachwort)
            {
                // das Buch ist laenger als jedes Bild: es rollt in einem festen Fenster, statt die Tafel zu verkleinern
                _buchText.CustomMinimumSize = new(tafel - (2 * TafelRand) - (14 * _mass), 0);
                _rolle.CustomMinimumSize = new(0, g.Y * 0.5f);
                // ARK-59: Platz fuer alle Reiter, auch die, die erst spaeter dazukommen (sonst wird das Buch nach der Rettung breiter)
                var reiter = _reiter.GetChildren().OfType<Button>().ToList();
                _reiter.CustomMinimumSize = new(OhneVorrat ? 0 : reiter.Sum(r => r.GetMinimumSize().X) + (_reiter.GetThemeConstant("separation") * (reiter.Count - 1)), 0);
                _bestenText.CustomMinimumSize = _buchText.CustomMinimumSize;
                foreach (var c in _besten.GetChildren().OfType<Label>())
                {
                    c.AddThemeFontSizeOverride("font_size", Groesse(20));
                }
            }
            _tafel.Size = new(tafel, 0);
            // in einem niedrigen Fenster waere die Pause hoeher als das Bild: dann schrumpft sie als Ganzes, bis alle Knoepfe zu sehen sind
            _tafel.Scale = Vector2.One * Math.Min(1, (g.Y - (16 * _mass)) / _tafel.Size.Y);
            // ganze Bildpunkte: auf einem halben rundete Godot je nach vorheriger Lage auf oder ab, die Tafel sprang um einen Punkt
            _tafel.Position = ((g - (_tafel.Size * _tafel.Scale)) / 2).Round();
        }
    }

    /// <summary>
    /// Platz fuer die Blase: am liebsten ueber dem Sprecher, sonst daneben oder darunter, nie ueber der Leiste oben links und nie ueber Ping. Der einmal gewaehlte
    /// Platz bleibt, solange er frei ist, sonst huepfte sie hin und her.
    /// </summary>
    private Vector2 BlasenOrt(Vector2 g, Vector2 gross, float oben)
    {
        var (rand, luft) = (14 * _mass, 18 * _mass);
        Vector2 Drin(float x, float y) => new(Math.Clamp(x, rand, g.X - gross.X - rand), Math.Clamp(y, oben, g.Y - gross.Y - rand));
        var wo = Sprecher ?? new(g.X / 2, oben + gross.Y + luft);
        var rechtsDaneben = Leiste.End.X + (8 * _mass);
        var (links, rechts, tief) = (Frei.Append(new(wo, Vector2.Zero)).Min(r => r.Position.X), Frei.Append(new(wo, Vector2.Zero)).Max(r => r.End.X), Frei.Append(new(wo, Vector2.Zero)).Max(r => r.End.Y));
        Vector2[] plaetze =
        [
            Drin(wo.X - (gross.X / 2), wo.Y - gross.Y - luft),
            Drin(Math.Max(wo.X - (gross.X / 2), rechtsDaneben), wo.Y - gross.Y - luft),
            // oben am Bildrand, dort ist der Weg vor der Figur frei
            Drin(Math.Max(wo.X - (gross.X / 2), rechtsDaneben), oben),
            Drin(Math.Max(rechts + luft, rechtsDaneben), oben),
            Drin(links - gross.X - luft, Leiste.End.Y + luft),
            Drin(rechts + luft, wo.Y),
            Drin(links - gross.X - luft, wo.Y),
            Drin(wo.X - (gross.X / 2), tief + luft),
        ];
        // je weniger verdeckt, desto besser: Leiste und Ping nie, dann die Figur (letztes Rechteck), zuletzt der Weg auf ihrer Hoehe, von dort kommen die Gegner
        int Schlecht(Vector2 p)
        {
            var blase = new Rect2(p, gross);
            var schlecht = blase.Intersects(Leiste) ? 100 : 0;
            for (var i = 0; i < Frei.Count; i++)
            {
                schlecht += blase.Intersects(Frei[i]) ? i < Frei.Count - 1 ? 100 : 10 : 0;
            }
            schlecht += Frei.Count > 0 && blase.End.Y > Frei[^1].Position.Y ? 1 : 0;
            return schlecht;
        }
        if (Schlecht(plaetze[_blasenPlatz]) > 0)
        {
            var besser = Enumerable.Range(0, plaetze.Length).MinBy(i => Schlecht(plaetze[i]));
            _blasenPlatz = Schlecht(plaetze[besser]) < Schlecht(plaetze[_blasenPlatz]) ? besser : _blasenPlatz;
        }
        return plaetze[_blasenPlatz];
    }

    private int Groesse(float s) => Math.Max(12, (int)(s * _mass));

    // ---------- Bildschirmknoepfe ----------

    /// <summary>ARK-86a: links laufen, rechts zielen; jeder Daumen darf in seiner unteren Bildhaelfte irgendwo aufsetzen.</summary>
    private void SticksSetzen(Vector2 g, Lauf l)
    {
        if (_sticks is null)
        {
            return;
        }
        var oben = g.Y * 0.28f;
        _sticks.Legen(new(0, oben, g.X * 0.45f, g.Y - oben), new(165 * _mass, g.Y - (165 * _mass)), new(g.X * 0.5f, oben, g.X * 0.5f, g.Y - oben), new(g.X - (165 * _mass), g.Y - (165 * _mass)), 190 * _mass);
        _sticks.An = !Steht && !l.Geschafft;
        _sticks.Zielt = l.WaffeNr >= 0;
    }

    /// <summary>Mitte eines Sticks in Ruhe und sein Halbmesser (fuer die Proben).</summary>
    public (Vector2 Mitte, float R) StickOrt(bool rechts) => (_sticks!.Mitte(rechts), 95 * _mass);

    /// <summary>Knoepfe auf dem Bildschirm.</summary>
    private IEnumerable<ArkadeKnopf> Knoepfe()
    {
        var g = _bild.Size;
        var m = _mass;
        if (!_touch && _geraet.Maus)
        {
            // beim Zielen mit der Maus soll ein Schuss nach rechts oben nicht die Pause treffen: die Taste steht auf der ersten Tafel
            yield break;
        }
        yield return new(ArkadeBelegung.Pause, "II", new(g.X - (50 * m), 46 * m), 30 * m, AlsEreignis: true);
        if (_geraet.Jetzt != ArkadeGeraet.Art.Finger)
        {
            // am Tablet mit Controller ist das Bild frei; die erste Beruehrung bringt Sticks und Knoepfe zurueck
            yield break;
        }
        // im Bogen um den rechten Stick, der bei Waffen dort steht
        yield return new(ArkadeBelegung.Springen, "Springen", new(g.X - (340 * m), g.Y - (84 * m)), 62 * m);
        if (_bild.Lauf is { } l)
        {
            if (l.WaffeNr >= 0)
            {
                yield return new(ArkadeBelegung.Schiessen, _bild.Ruht ? "Schießen\nruht" : _bild.Feuer ? "Schießen\nan" : "Schießen\naus", new(g.X - (90 * m), g.Y - (340 * m)), 56 * m, An: _bild.Feuer && !_bild.Ruht);
            }
            if (l.WaffenAnzahl > 1)
            {
                yield return new(ArkadeBelegung.Waffe, "Waffe", new(g.X - (232 * m), g.Y - (338 * m)), 46 * m);
            }
            if (l.DingHier() >= 0 || l.Level.Rutschen)
            {
                yield return new(ArkadeBelegung.Handeln, l.AmBoden && l.DingHier() >= 0 ? "Aktion" : l.AmBoden || l.Stampft ? "Rutschen" : "Stampfen", new(g.X - (345 * m), g.Y - (226 * m)), 56 * m);
            }
        }
    }

    /// <summary>Steht nur die Pause im Bild, keine Sticks und Spielknoepfe (fuer die Zielprobe)?</summary>
    public bool NurPause => _sticks is not { Visible: true } && Knoepfe().All(k => k.Aufgabe == ArkadeBelegung.Pause);

    /// <summary>Mitte eines Knopfs (fuer die Eingabeprobe).</summary>
    public Vector2 Ort(string aktion) => Knoepfe().First(k => k.Aufgabe == aktion).Mitte;

    public override void _Input(InputEvent e)
    {
        if (_tafel is not null && _welche is Welche.Lesen or Welche.Buch or Welche.Nachwort or Welche.Auswahl or Welche.Bilder
            && (e.IsActionPressed(ArkadeBelegung.Zurueck) || e.IsActionPressed(ArkadeBelegung.Pause)))
        {
            // Zurueck und Pause schliessen, was man oeffnen konnte, wie der Knopf dazu; die Bilder ueberspringen sie
            GetViewport().SetInputAsHandled();
            switch (_welche)
            {
                case Welche.Nachwort:
                    NachwortZu();
                    break;
                case Welche.Bilder:
                    BilderEnde();
                    break;
                default:
                    EmitSignal(_welche == Welche.Lesen ? SignalName.Gelesen : SignalName.Zurueck);
                    break;
            }
            return;
        }
        if (_tafel is not null && _welche is Welche.Buch or Welche.Nachwort && RolltText(e))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_tafel is null || _tafel.Visible)
        {
            return;
        }
        switch (e)
        {
            // aus einem Finger gemachte Klicks nicht: den Finger wertet der Bildschirmknopf selbst aus, sonst ginge die Pause auf und gleich wieder zu
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, Device: not (int)InputEvent.DeviceIdEmulation } b when Knoepfe().FirstOrDefault() is { R: > 0 } k && b.Position.DistanceTo(k.Mitte) < 34 * _mass:
                Ausloesen(ArkadeBelegung.Pause);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    /// <summary>Wohin Pfeil, Steuerkreuz oder Stick den Text gerade rollen (1 = runter, 0 = gar nicht), und wie lange schon.</summary>
    private int _rollt;
    private float _rolltSeit, _rollRest;

    /// <summary>
    /// Im Buch rollen Pfeile, Steuerkreuz und Stick den Text, die Reiter wechselt man nach links und rechts. Am Ende des Textes geht es mit
    /// „runter“ weiter auf „Zurück“ und von dort mit „hoch“ wieder zu den Reitern, sonst waere der Knopf ohne Maus nicht zu erreichen.
    /// </summary>
    private bool RolltText(InputEvent e)
    {
        var wohin = e.IsActionPressed("ui_down", true) ? 1 : e.IsActionPressed("ui_up", true) ? -1 : 0;
        if (wohin == 0)
        {
            return false;
        }
        if (_rollt == wohin)
        {
            // Wiederholung der gehaltenen Taste oder ein Zittern des Sticks: das Rollen laeuft schon (RollenWeiter)
            return true;
        }
        var amEnde = _rolle.ScrollVertical >= _rolle.GetVScrollBar().MaxValue - _rolle.GetVScrollBar().Page - 1;
        if (_welche == Welche.Buch && !e.IsEcho() && (wohin > 0 ? amEnde : GetViewport().GuiGetFocusOwner() == _zurueck))
        {
            return false;
        }
        (_rollt, _rolltSeit, _rollRest) = (wohin, 0, 0);
        _rolle.ScrollVertical += (int)(wohin * 80 * _mass);
        return true;
    }

    public override void _Process(double delta)
    {
        if (_rollt == 0)
        {
            return;
        }
        if (_welche is not (Welche.Buch or Welche.Nachwort) || !Input.IsActionPressed(_rollt > 0 ? "ui_down" : "ui_up"))
        {
            _rollt = 0;
            return;
        }
        // kurz gedrueckt ist es ein Schritt; gehalten laeuft der Text weiter und wird nach und nach schneller (das Buch ist bis zu elf Bilder lang)
        _rolltSeit += (float)delta;
        var tempo = _rolltSeit < 0.35f ? 0 : Math.Min(2400, 500 + ((_rolltSeit - 0.35f) * 700)) * _mass;
        _rollRest += tempo * (float)delta;
        _rolle.ScrollVertical += _rollt * (int)_rollRest;
        _rollRest -= (int)_rollRest;
    }

    private static void Ausloesen(string aktion) => ArkadeFesthalten.Senden(new InputEventAction { Action = aktion, Pressed = true });

    /// <summary>Laesst Bildschirmknoepfe und Sticks los (Tafel offen, Spiel zu Ende).</summary>
    public void AllesLos()
    {
        _knoepfe.AllesLos();
        if (_sticks is not null)
        {
            _sticks.An = false;
        }
    }

    /// <summary>Zeichnet Herzen, Zellen und Ping.</summary>
    internal sealed partial class Zeichnung : Control
    {
        public Anzeige Haupt { get; set; } = null!;
        public Lauf? Lauf { get; set; }
        public bool Feuer { get; set; }

        /// <summary>Schießen ist an, aber die Figur rutscht oder stampft gerade und hat keine Hand frei.</summary>
        public bool Ruht => Feuer && Lauf is { HaendeVoll: true };

        /// <summary>Welche Worte das letzte Bild enthielt.</summary>
        public List<string> Geschrieben { get; } = [];

        private readonly ArkadeFlaeche _f = new();

        /// <summary>Alle Formen (auch der Grund der Sprechblase) sind ein Zeichenaufruf, alle Schrift ein zweiter (Weisung ARK-110).</summary>
        public override void _Draw()
        {
            Geschrieben.Clear();
            if (Lauf is not { } l)
            {
                return;
            }
            var m = Haupt._mass;
            var schrift = ArkadeFlaeche.Schrift(GetThemeDefaultFont());
            _f.Anfang();
            if (Haupt._welche is Welche.Titel or Welche.Auswahl or Welche.Bilder)
            {
                DrawRect(new(Vector2.Zero, Size), new(0, 0, 0, 0.45f));
                return;
            }
            // solange eine Tafel offen ist, kein Levelname: er stuende halb verdeckt hinter ihrem oberen Rand
            // eine Tafel hinter allem, damit Schrift und Zeichen vor jeder Wand lesbar sind
            var waffe = l.WaffeNr >= 0 ? l.Werte.Waffen[l.WaffeNr].Name + (l.Geschafft ? "" : Ruht ? ": ruht" : Feuer ? ": schießt" : "") : "";
            var breit = Math.Max((150 + (l.HerzenMax * 36)) * m, (waffe.Length > 0 ? 32 * m : 0) + schrift.GetStringSize(waffe, HorizontalAlignment.Left, -1, Haupt.Groesse(20)).X + (12 * m));
            breit = l.PingGestoert ? Math.Max(breit, (176 + (l.PingMax * 28)) * m) : breit;
            var titel = schrift.GetStringSize(Haupt._titel, HorizontalAlignment.Left, -1, Haupt.Groesse(26)).X + (36 * m);
            if (!Haupt._tafel.Visible)
            {
                _f.Tafel(new((Size.X - titel) / 2, 10 * m, titel, 48 * m), 10, Leistengrund);
                _f.Text(schrift, new((Size.X - titel) / 2, 46 * m), Haupt._titel, Haupt.Groesse(26), Colors.White, HorizontalAlignment.Center, titel, new(0, 0, 0, 0.75f));
            }
            Haupt.Leiste = new(14 * m, 10 * m, breit, (56 + (l.PingDa ? 36 : 0) + (waffe.Length > 0 ? 36 : 0)) * m);
            _f.Tafel(Haupt.Leiste, 10, Leistengrund);
            if (Haupt._spruchTafel.Visible && Haupt.Sprecher is { } wo && new Rect2(default, Size).HasPoint(wo))
            {
                // Zipfel der Blase zum Sprecher hin, vom naechsten Rand aus, nur kurz: er zeigt hin und zieht keinen Strich durchs Bild
                Vector2 Spitze(float x, float y) => new Vector2(x, y).MoveToward(wo, 34 * m);
                var (von, bis) = (Haupt._spruchTafel.Position, Haupt._spruchTafel.Position + Haupt._spruchTafel.Size);
                var mitte = wo.Clamp(von + new Vector2(30, 24) * m, bis - new Vector2(30, 24) * m);
                if (wo.Y > bis.Y + (4 * m) || wo.Y < von.Y - (4 * m))
                {
                    var y0 = wo.Y > bis.Y ? bis.Y - 2 : von.Y + 2;
                    _f.Vieleck(Spitze(mitte.X, y0), [new(mitte.X - (12 * m), y0), new(mitte.X + (12 * m), y0)], Tuerkis);
                }
                else if (wo.X > bis.X + (4 * m) || wo.X < von.X - (4 * m))
                {
                    var x0 = wo.X > bis.X ? bis.X - 2 : von.X + 2;
                    _f.Vieleck(Spitze(x0, mitte.Y), [new(x0, mitte.Y - (12 * m)), new(x0, mitte.Y + (12 * m))], Tuerkis);
                }
            }
            for (var i = 0; i < l.HerzenMax; i++)
            {
                Herz(new((44 + (i * 36)) * m, 38 * m), 15 * m, i < l.Herzen ? new("ff5a5f") : new(1, 1, 1, 0.22f));
            }
            var x = (62 + (l.HerzenMax * 36)) * m;
            _f.Rechteck(new(x, 24 * m, 13 * m, 28 * m), new("ffb300"));
            _f.Rechteck(new(x + (3 * m), 19 * m, 7 * m, 5 * m), new("e6ebf2"));
            Text(schrift, new(x + (24 * m), 48 * m), l.AnzahlZellen.ToString(System.Globalization.CultureInfo.InvariantCulture), 28);
            var y = 84 * m;
            if (l.PingDa)
            {
                Text(schrift, new(30 * m, y + (8 * m)), "Ping", 22);
                for (var i = 0; i < l.PingMax; i++)
                {
                    var c = new Vector2((98 + (i * 28)) * m, y);
                    Vector2[] raute = [c + new Vector2(0, -12 * m), c + new Vector2(11 * m, 0), c + new Vector2(0, 12 * m), c + new Vector2(-11 * m, 0)];
                    _f.Vieleck(c, raute, l.PingLadung >= i + 1 ? Tuerkis : new(0, 0, 0, 0.45f));
                    _f.Umriss(c, raute, 2 * m, l.PingGestoert ? new("ff3a2a") : l.PingLadung >= i + 1 ? Tuerkis : new(1, 1, 1, 0.6f));
                }
                if (l.PingGestoert)
                {
                    Text(schrift, new((90 + (l.PingMax * 28)) * m, y + (8 * m)), "gestört", 20, new("ff6a5a"));
                }
                y += 36 * m;
            }
            if (waffe.Length > 0)
            {
                Text(schrift, new(30 * m, y + (8 * m)), waffe, 20, Ruht ? new("9aa3b5") : null);
            }
            _f.Fertig(this);
            if (Haupt._tafel.Visible)
            {
                DrawRect(new(Vector2.Zero, Size), new(0, 0, 0, 0.5f));
            }
        }

        private void Text(Font f, Vector2 ort, string text, float groesse, Color? farbe = null)
        {
            Geschrieben.Add(text);
            var g = Haupt.Groesse(groesse);
            _f.Text(f, ort, text, g, farbe ?? Colors.White, umriss: new(0, 0, 0, 0.75f));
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
            _f.Vieleck(c, p, f);
        }
    }
}
