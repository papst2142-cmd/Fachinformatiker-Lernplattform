using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Oberflaeche des Prototyps (Gestaltung wie in den Spielbildern AEA-6/6a, hud6.py): oben Vorrat, Leute, Tag/Nacht und Mut; links die
/// drei Forschenden; unten die Auswahl mit ihren Befehlen und das Baumenue; Feldbuch, Pause und Ende als Tafeln. Keine Bedienungshinweise
/// im Bild (Nico): die einzige Tafel mit Tasten steht am Start in der Welt; die Pause zeigt eine Uebersicht.
/// </summary>
public sealed partial class AeOberflaeche : CanvasLayer
{
    private AeSim _sim = null!;
    private AeBild _bild = null!;
    private Label _vorrat = null!, _zeit = null!, _meldung = null!, _auswahlText = null!, _wesenTafel = null!;
    private ProgressBar _mut = null!;
    private Control _oben = null!;
    private PanelContainer _auswahl = null!, _wesenTafelRahmen = null!;
    private HFlowContainer _knoepfe = null!;
    private HBoxContainer _reihe = null!;
    private PanelContainer _bauTafel = null!;
    private Button _bauKnopf = null!;
    private Control _spielTafeln = null!;
    private VBoxContainer _helden = null!;
    private PanelContainer _feldbuch = null!, _pause = null!, _ende = null!;
    private Label _feldbuchText = null!, _endeText = null!;
    private VBoxContainer _endeKnoepfe = null!;
    private GridContainer _endeTabelle = null!;
    private bool _auswahlSoll, _bauSoll;
    private Control _rechts = null!;
    private double _meldungBis;
    private PanelContainer _meldungTafel = null!;
    private StyleBoxFlat _meldungPlatte = null!;

    /// <summary>Nur fuer die Gegenprobe der Kontrast-Pruefung: Meldung ohne Platte (Stand AEA-8a).</summary>
    public bool MeldungOhnePlatte
    {
        get => _meldungPlatte.BgColor.A == 0;
        set
        {
            _meldungPlatte.BgColor = _meldungPlatte.BgColor with { A = value ? 0 : 0.82f };
            _meldungPlatte.BorderColor = _meldungPlatte.BorderColor with { A = value ? 0 : 0.8f };
        }
    }

    /// <summary>Rahmen der Meldung auf dem Bild (leer, wenn keine Meldung steht) und ihre Schriftfarbe.</summary>
    public string MeldungText => _meldung.Text;

    public Rect2? MeldungRahmen => _meldungTafel.IsVisibleInTree() ? _meldungTafel.GetGlobalRect() : null;
    private float _schrift = 1;
    public Action<GebArt>? Bauen;
    public Action? Weiter, AmMorgen, Verlassen, Pausieren, Menue, AuswahlWeg;

    /// <summary>Schaltet „Mehrere“ (wie Umschalt) oder liest es (null).</summary>
    public Func<bool?, bool>? Mehrere;
    private bool _finger;
    public Action<string>? Faehigkeit;
    public bool FeldbuchOffen => _feldbuch.Visible;
    /// <summary>Uebersicht offen, auch wenn gerade das Feldbuch davor liegt.</summary>
    public bool PauseOffen => _pause.Visible || (_feldbuch.Visible && _buchAusPause);
    private bool _buchAusPause;
    public bool EndeOffen => _ende.Visible;
    public static readonly Color Gold = new(0.95f, 0.8f, 0.45f);
    private readonly List<Control> _flaechen = [];

    public void Aufbauen(AeSim sim, AeBild bild, bool finger)
    {
        (_sim, _bild) = (sim, bild);
        _schrift = finger ? 1.35f : 1;
        Layer = 5;
        var wurzel = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(wurzel);
        // erst im Baum und mit Offsets: sonst blieb die Wurzel 0 breit und „mittig“ hiess „am linken Rand“ (Anzeige oben ragte links hinaus)
        wurzel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // oben: Vorrat, Tag/Nacht, Mut
        var oben = Tafel(wurzel, Control.LayoutPreset.CenterTop, new Vector2(0, 8));
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 22);
        // mit dem Finger ist die Schrift groesser: Waren und Tageszeit dann in zwei Zeilen, sonst ragt die Anzeige aus dem Bild
        _oben = oben;
        var obenBox = new VBoxContainer();
        oben.AddChild(obenBox);
        if (finger)
        {
            _vorrat = Text(obenBox, "", 17);
        }
        obenBox.AddChild(zeile);
        if (!finger)
        {
            _vorrat = Text(zeile, "", 17);
        }
        _zeit = Text(zeile, "", 17);
        var mutBox = new HBoxContainer();
        zeile.AddChild(mutBox);
        Text(mutBox, "Mut", 17);
        _mut = new ProgressBar { MinValue = 0, MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(120 * _schrift, 16 * _schrift), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        Balkenfarbe(_mut, new Color(0.95f, 0.75f, 0.3f));
        mutBox.AddChild(_mut);
        // Meldungszeile
        // Meldungszeile auf einer dunklen Platte (Weisung AE-44 Fund 1: goldene Schrift mit duennem Umriss stand frei auf dem hellen
        // Tagboden, Helligkeit fast wie der Sand, der Umriss wirkte wie eine zweite, verschobene Schrift). Feste Breite (ARK-59),
        // nur der Text wechselt; lange Meldungen brechen um.
        var mStreifen = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        wurzel.AddChild(mStreifen);
        mStreifen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        mStreifen.GrowVertical = Control.GrowDirection.End;
        (mStreifen.OffsetTop, mStreifen.OffsetBottom) = ((finger ? 88 : 60) * _schrift, (finger ? 88 : 60) * _schrift);
        _meldungTafel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(660 * _schrift, 0) };
        _meldungPlatte = Rahmen(new Color(0.05f, 0.07f, 0.06f, 0.82f), new Color(0.6f, 0.5f, 0.3f, 0.8f));
        _meldungTafel.AddThemeStyleboxOverride("panel", _meldungPlatte);
        mStreifen.AddChild(_meldungTafel);
        _meldung = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        Stil(_meldung, 18, Gold);
        _meldungTafel.AddChild(_meldung);
        // links: die drei Forschenden
        var links = Tafel(wurzel, Control.LayoutPreset.CenterLeft, new Vector2(8, -120));
        _helden = new VBoxContainer();
        links.AddChild(_helden);
        // unten: Auswahl und Befehle
        _auswahl = Tafel(wurzel, Control.LayoutPreset.CenterBottom, new Vector2(0, -8));
        var unten = new VBoxContainer();
        _auswahl.AddChild(unten);
        _auswahlText = Text(unten, "", 16);
        _knoepfe = new HFlowContainer { CustomMinimumSize = new Vector2(760 * _schrift, 0) };
        _knoepfe.AddThemeConstantOverride("h_separation", 6);
        _knoepfe.AddThemeConstantOverride("v_separation", 6);
        unten.AddChild(_knoepfe);
        // wenige Knoepfe (Bauen, Alle ins Licht, Abbrechen) in einer Reihe: die Tafel ist dann nur so breit wie sie
        _reihe = new HBoxContainer();
        _reihe.AddThemeConstantOverride("separation", 6);
        unten.AddChild(_reihe);
        unten.MoveChild(_reihe, _knoepfe.GetIndex()); // Baumenue: Gruppen oben, Gebaeude darunter
        // Knopf „Bauen“ klein in der Ecke unten rechts (Weisung AE-33 Fund 1: das offene Baumenue deckte die Bildmitte unten ab)
        _bauTafel = new PanelContainer();
        _bauTafel.AddThemeStyleboxOverride("panel", Rahmen(new Color(0.05f, 0.07f, 0.06f, 0.78f), new Color(0.6f, 0.5f, 0.3f, 0.8f)));
        wurzel.AddChild(_bauTafel);
        _bauTafel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        _bauTafel.GrowHorizontal = Control.GrowDirection.Begin;
        _bauTafel.GrowVertical = Control.GrowDirection.Begin;
        (_bauTafel.OffsetRight, _bauTafel.OffsetBottom) = (-8, -8);
        // Feldbuch auch als Knopf: bisher ging es nur mit der Taste I auf, nicht mit Maus, Controller oder Finger
        var ecke = new HBoxContainer();
        ecke.AddThemeConstantOverride("separation", 6);
        _bauTafel.AddChild(ecke);
        _finger = finger;
        Control buch = ecke;
        if (finger)
        {
            // am Tablet gibt es keine Tasten: Pause und Uebersicht (dort auch Verlassen) brauchen Knoepfe. Oben rechts untereinander:
            // unten rechts laege die Reihe ueber der breiten Tafel des Lagers
            var rechts = new PanelContainer();
            rechts.AddThemeStyleboxOverride("panel", Rahmen(new Color(0.05f, 0.07f, 0.06f, 0.78f), new Color(0.6f, 0.5f, 0.3f, 0.8f)));
            wurzel.AddChild(rechts);
            rechts.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
            rechts.GrowHorizontal = Control.GrowDirection.Begin;
            (rechts.OffsetRight, rechts.OffsetTop) = (-8, 88 * _schrift);
            _flaechen.Add(rechts);
            _rechts = rechts;
            buch = new VBoxContainer();
            rechts.AddChild(buch);
            Knopf(buch, "Pause", () => Pausieren?.Invoke());
            Knopf(buch, "Übersicht", () => Menue?.Invoke());
        }
        Knopf(buch, "Feldbuch", FeldbuchZeigen);
        _bauKnopf = Knopf(ecke, "Bauen", () => BauOffen = true);
        _flaechen.Add(_bauTafel);
        // Tafel am Wesen (Name und was es tut)
        _wesenTafelRahmen = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _wesenTafelRahmen.AddThemeStyleboxOverride("panel", Rahmen(new Color(0.1f, 0.05f, 0.16f, 0.9f), new Color(0.7f, 0.45f, 1f)));
        _wesenTafel = Text(_wesenTafelRahmen, "", 15);
        _wesenTafel.AutowrapMode = TextServer.AutowrapMode.Off;
        wurzel.AddChild(_wesenTafelRahmen);
        // Feldbuch, Pause, Ende
        _spielTafeln = wurzel;
        _feldbuch = Gross(wurzel, out var fb);
        Text(fb, "Feldbuch", 24).AddThemeColorOverride("font_color", Gold);
        _feldbuchText = Text(fb, "", 15);
        _feldbuchText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _feldbuchText.CustomMinimumSize = new Vector2(640 * _schrift, 0);
        Knopf(fb, "Schließen", FeldbuchZeigen);
        _pause = Gross(wurzel, out var pa);
        Text(pa, "Pause", 26).AddThemeColorOverride("font_color", Gold);
        var befehle = Text(pa, Uebersicht(finger), 15);
        befehle.CustomMinimumSize = new Vector2(620 * _schrift, 0);
        befehle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Knopf(pa, "Weiter", () => Weiter?.Invoke());
        Knopf(pa, "Feldbuch", () => FeldbuchZeigen());
        Knopf(pa, "Am letzten Morgen neu beginnen", () => AmMorgen?.Invoke());
        Knopf(pa, "Spiel verlassen", () => Verlassen?.Invoke());
        // die Ende-Tafel liegt nicht bei den Tafeln des Spiels: am Ende verschwinden diese, sonst liessen sich hinter ihr noch Knoepfe druecken
        var schluss = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(schluss);
        schluss.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _ende = Gross(schluss, out var en);
        _endeText = Text(en, "", 18);
        _endeText.CustomMinimumSize = new Vector2(560 * _schrift, 0);
        _endeText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        // Platz, Name und Zeit in eigenen Spalten: mit Leerzeichen aufgefuellt standen die Zeiten schief (die Schrift ist nicht gleich breit)
        _endeTabelle = new GridContainer { Columns = 3 };
        _endeTabelle.AddThemeConstantOverride("h_separation", (int)(18 * _schrift));
        en.AddChild(_endeTabelle);
        _endeKnoepfe = new VBoxContainer();
        en.AddChild(_endeKnoepfe);
    }

    public static string Uebersicht(bool finger) => finger
        ? "Tippen: Leute wählen. Danach tippen: Befehl (gehen, fällen, bauen, angreifen, lesen). Lange halten und ziehen: mehrere wählen. Ziehen: Karte schieben. Zwei Finger: zoomen, verdrehen dreht, gemeinsam hoch oder runter neigt.\nBaumenü: Knopf „Bauen“ unten, dann Finger auf die Karte: Vorschau folgt, loslassen setzt. Fähigkeiten links bei den Forschenden. Die Nacht kommt: Leute ins Licht bringen, Leuchtfeuer bauen."
        : "Linke Maustaste: wählen (ziehen für mehrere). Rechte Maustaste: Befehl (gehen, fällen, bauen, angreifen, lesen). Mausrad: zoomen, mittlere Taste: drehen. WASD oder Bildrand: Karte schieben.\nLeertaste: Pause an/aus (Befehle gehen auch in der Pause). B: Baumenü auf/zu. Q: Spähen (Kartografin), E: alle ins Licht, R: Reparieren (Techniker), I: Feldbuch, Tab: ganze Karte.\nController: linker Stick Zeiger, A wählen (halten und ziehen für mehrere, mit LB dazu), X Befehl, B abbrechen. Rechter Stick Karte, gedrückt halten: drehen. LT/RT zoomen, LS ganze Karte. Steuerkreuz: oben Baumenü, unten ins Licht, rechts Feldbuch. RB Spähen, Y Reparieren, Back Pause.";

    // ---------------- Bausteine
    private PanelContainer Tafel(Control wurzel, Control.LayoutPreset ort, Vector2 versatz)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", Rahmen(new Color(0.05f, 0.07f, 0.06f, 0.78f), new Color(0.6f, 0.5f, 0.3f, 0.8f)));
        _flaechen.Add(p);
        if (ort is Control.LayoutPreset.CenterTop or Control.LayoutPreset.CenterBottom)
        {
            // ein Streifen ueber die ganze Breite, die Tafel immer mittig darin: waechst der Text, rechnet Godot die Mitte neu
            // (vorher wuchs die Tafel oben nach links aus dem Bild, „e 6/10“)
            var oben = ort == Control.LayoutPreset.CenterTop;
            var streifen = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            wurzel.AddChild(streifen);
            streifen.SetAnchorsAndOffsetsPreset(oben ? Control.LayoutPreset.TopWide : Control.LayoutPreset.BottomWide);
            streifen.GrowVertical = oben ? Control.GrowDirection.End : Control.GrowDirection.Begin;
            (streifen.OffsetTop, streifen.OffsetBottom) = (versatz.Y, versatz.Y);
            streifen.AddChild(p);
            return p;
        }
        // links mittig: ein Streifen ueber die ganze Hoehe am linken Rand, die Tafel senkrecht mittig darin. Frei mit Anker „links Mitte“
        // lag die Tafel der Forschenden ausserhalb des Bildes (in keinem Bild von AEA-8 zu sehen; gefunden mit dem Rueckruf-Beleg, AE-33)
        var links = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        wurzel.AddChild(links);
        links.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        links.GrowHorizontal = Control.GrowDirection.End;
        (links.OffsetLeft, links.OffsetTop, links.OffsetBottom) = (versatz.X, versatz.Y, versatz.Y);
        links.AddChild(p);
        return p;
    }

    private PanelContainer Gross(Control wurzel, out VBoxContainer innen)
    {
        var p = new PanelContainer { Visible = false };
        p.AddThemeStyleboxOverride("panel", Rahmen(new Color(0.05f, 0.06f, 0.05f, 0.94f), Gold));
        // in einem Behaelter ueber das ganze Bild, der die Tafel mittig haelt: frei mit Anker „Mitte“ wuchs die Tafel nach links oben aus dem
        // Bild (Feldbuch und Ende-Tafel halb abgeschnitten, gefunden mit den Belegbildern zu Weisung AE-33)
        var mitte = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        wurzel.AddChild(mitte);
        mitte.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        mitte.AddChild(p);
        innen = new VBoxContainer();
        innen.AddThemeConstantOverride("separation", 10);
        p.AddChild(innen);
        _flaechen.Add(p);
        return p;
    }

    private static StyleBoxFlat Rahmen(Color grund, Color rand) => new()
    {
        BgColor = grund,
        BorderColor = rand,
        BorderWidthBottom = 2, BorderWidthTop = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
        CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
        ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 8, ContentMarginBottom = 8,
    };

    private Label Text(Control eltern, string t, int groesse)
    {
        var l = new Label { Text = t, MouseFilter = Control.MouseFilterEnum.Ignore };
        Stil(l, groesse, new Color(0.93f, 0.9f, 0.82f));
        eltern.AddChild(l);
        return l;
    }

    private void Stil(Label l, int groesse, Color farbe)
    {
        l.AddThemeFontSizeOverride("font_size", (int)(groesse * _schrift));
        l.AddThemeColorOverride("font_color", farbe);
        l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        l.AddThemeConstantOverride("outline_size", 4);
    }

    private Button Knopf(Control eltern, string t, Action wenn, bool aus = false)
    {
        // wirkt beim Druecken, nicht erst beim Loslassen: Anzeigen mit Zahlen entstehen laufend neu, dazwischen ginge der Klick sonst verloren
        var b = new Button { Text = t, Disabled = aus, FocusMode = Control.FocusModeEnum.None, ActionMode = BaseButton.ActionModeEnum.Press };
        b.AddThemeFontSizeOverride("font_size", (int)(15 * _schrift));
        b.CustomMinimumSize = new Vector2(0, 30 * _schrift);
        b.Pressed += wenn;
        eltern.AddChild(b);
        return b;
    }

    private static void Balkenfarbe(ProgressBar b, Color c)
    {
        b.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = c, CornerRadiusBottomLeft = 3, CornerRadiusTopLeft = 3, CornerRadiusBottomRight = 3, CornerRadiusTopRight = 3 });
        b.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.55f), CornerRadiusBottomLeft = 3, CornerRadiusTopLeft = 3, CornerRadiusBottomRight = 3, CornerRadiusTopRight = 3 });
    }

    /// <summary>Alle Meldungen, die gezeigt wurden (fuer die Umlaut-Probe).</summary>
    public HashSet<string> Gemeldet { get; } = [];

    public string LetzteMeldung { get; private set; } = "";

    public void Melden(string text, double jetzt)
    {
        Gemeldet.Add(text);
        LetzteMeldung = text;
        _meldung.Text = text;
        _meldungTafel.Visible = true;
        _meldungBis = jetzt + 3.5;
    }

    public static string GutName(int i) => i switch { 0 => "Holz", 1 => "Stein", 2 => "Nahrung", 3 => "Lichtkristall", 4 => "Bretter", _ => "Werkzeug" };

    public static string Kosten(int[] k) => string.Join(" ", k.Select((v, i) => (v, i)).Where(x => x.v > 0).Select(x => $"{x.v} {GutName(x.i)}"));

    public static string GebName(GebArt a) => a switch
    {
        GebArt.Lager1 => "Zeltlager",
        GebArt.Lager2 => "Holzlager",
        GebArt.Zelt => "Zelt",
        GebArt.Holzfaeller => "Holzfäller",
        GebArt.Steinbruch => "Steinbruch",
        GebArt.Sammler => "Sammlerhütte",
        GebArt.Fischer => "Fischer",
        GebArt.Vorrat => "Vorratszelt",
        GebArt.Palisade => "Palisade",
        GebArt.Tor => "Tor",
        GebArt.Wachturm => "Wachturm",
        GebArt.Leuchtfeuer => "Leuchtfeuer",
        GebArt.Vorposten => "Vorposten",
        GebArt.Saegewerk => "Sägewerk",
        GebArt.Schmiede => "Schmiede",
        GebArt.Kristallgrube => "Kristallgrube",
        GebArt.Acker => "Acker",
        GebArt.Foerster => "Förster",
        GebArt.Uebungsplatz => "Übungsplatz",
        GebArt.Heilerzelt => "Heilerzelt",
        GebArt.Werkstatt => "Werkstatt",
        GebArt.Blockhaus => "Blockhaus",
        GebArt.Steinmauer => "Steinmauer",
        GebArt.Laternenpfahl => "Laternenpfahl",
        GebArt.Balliste => "Balliste",
        _ => "Holzbrücke",
    };

    /// <summary>Wozu ein Gebaeude da ist (im Baumenue unter dem Zeiger, beim Setzen und wenn es ausgewaehlt ist).</summary>
    public static string GebInfo(GebArt a) => a switch
    {
        GebArt.Lager1 or GebArt.Lager2 => "Hier werden Leute angeworben und Waren gelagert.",
        GebArt.Zelt => "Schlafplätze für 4 Leute.",
        GebArt.Holzfaeller => "Ein Arbeiter fällt Bäume in der Nähe.",
        GebArt.Steinbruch => "Ein Arbeiter bricht Felsen in der Nähe.",
        GebArt.Sammler => "Ein Arbeiter sammelt Beeren in der Nähe.",
        GebArt.Fischer => "Ein Arbeiter fischt am Ufer.",
        GebArt.Vorrat => "Kurze Wege: Waren können auch hier abgegeben werden.",
        GebArt.Palisade => "Hält Wesen auf.",
        GebArt.Tor => "Durchgang in einer Mauer.",
        GebArt.Wachturm => "Schießt auf Wesen in der Nähe.",
        GebArt.Leuchtfeuer => "Großes Licht, verbrennt je Nacht 1 Lichtkristall.",
        GebArt.Vorposten => "Kleines Lager weit draußen, dort wo die Kartografin steht.",
        GebArt.Saegewerk => "Ein Arbeiter sägt aus Holz Bretter.",
        GebArt.Schmiede => "Ein Arbeiter macht aus Holz und Stein Werkzeug.",
        GebArt.Kristallgrube => "Ein Arbeiter holt Lichtkristall aus der Ader.",
        GebArt.Acker => "Ein Arbeiter baut Nahrung an, ganz ohne Beeren und Fische.",
        GebArt.Foerster => "Ein Arbeiter pflanzt neue Bäume. Sie brauchen Zeit zum Wachsen.",
        GebArt.Uebungsplatz => "Neue Wachen sind schneller fertig und stärker.",
        GebArt.Heilerzelt => "Heilt alle Leute in der Nähe.",
        GebArt.Werkstatt => "Repariert beschädigte Gebäude in der Nähe.",
        GebArt.Blockhaus => "Schlafplätze für 8 Leute.",
        GebArt.Steinmauer => "Hält mehr als doppelt so viel aus wie eine Palisade.",
        GebArt.Laternenpfahl => "Kleines Licht, braucht keinen Lichtkristall.",
        GebArt.Balliste => "Schießt sehr weit und hart, aber langsam.",
        _ => "Weg über die Schlucht nach Norden.",
    };

    public static string WesenName(WesenArt a) => a switch
    {
        WesenArt.Echse => "Schatten-Echse",
        WesenArt.Baum => "Wandelnder Baum",
        WesenArt.Netzweber => "Netzweber",
        WesenArt.Schwarm => "Mottenschwarm", // Name wie Tabelle WESEN von Teil B (AEB-11)
        WesenArt.Golem => "Runen-Golem",
        _ => "Irrgeist",
    };

    public static string WesenInfo(WesenArt a, bool verwundbar) => a switch
    {
        WesenArt.Echse => "schnell, kommt in Rudeln",
        WesenArt.Baum => "langsam, reißt Gebäude ein",
        WesenArt.Netzweber => "spinnt Netze, macht langsam",
        WesenArt.Schwarm => "fliegt über den Fluss",
        WesenArt.Golem => verwundbar ? "Runen erloschen: jetzt verwundbar" : "unverwundbar, solange ein Riss offen ist",
        _ => "nimmt den Mut",
    };

    // ---------------- je Bild
    private int _auswahlStand = -1;
    private string _heldenStand = "";

    public void Zeichnen(double jetzt, bool pause, IReadOnlyList<Person> auswahl, Gebaeude? geb, Wesen? wesen, GebArt? baut)
    {
        var s = _sim.S;
        _vorrat.Text = $"Holz {s.Vorrat[0]}   Stein {s.Vorrat[1]}   Nahrung {s.Vorrat[2]}   Kristall {s.Vorrat[3]}   Bretter {s.Vorrat[4]}   Werkzeug {s.Vorrat[5]}   Leute {_sim.Bewohner}/{_sim.Plaetze}";
        var rest = _sim.IstNacht ? _sim.BisMorgen : _sim.BisNacht;
        _zeit.Text = (_sim.IstNacht ? $"Nacht {s.Nacht}: Morgen in {AeBestenliste.Uhr(rest)}" : $"Tag {_sim.Tag}: Nacht in {AeBestenliste.Uhr(rest)}") + (pause ? "   PAUSE" : "");
        _zeit.AddThemeColorOverride("font_color", _sim.IstNacht ? new Color(0.7f, 0.75f, 1f) : rest < 60 ? new Color(1, 0.6f, 0.35f) : new Color(0.93f, 0.9f, 0.82f));
        _mut.Value = s.Leute.Count == 0 ? 0 : s.Leute.Where(p => !p.Umgefallen).DefaultIfEmpty().Average(p => p?.Mut ?? 0);
        if (_meldungTafel.Visible && jetzt > _meldungBis)
        {
            _meldungTafel.Visible = false;
        }
        Helden();
        var stand = HashCode.Combine(auswahl.Count, auswahl.FirstOrDefault()?.Id ?? -1, geb?.Id ?? -1, geb?.Fertig ?? false, geb?.Art ?? GebArt.Zelt, baut, (int)(jetzt * 2), HashCode.Combine(s.Ausbildung.Count, _bauOffen));
        if (stand != _auswahlStand)
        {
            _auswahlStand = stand;
            Auswahl(auswahl, geb, baut);
        }
        WesenTafel(wesen);
        if (_feldbuch.Visible)
        {
            _feldbuchText.Text = FeldbuchText();
        }
        Freiraeumen();
    }

    /// <summary>
    /// Feldbuch und Uebersicht sind mit der groesseren Schrift am Tablet so breit, dass sie andere Tafeln halb verdecken: abgeschnittene Texte
    /// und Knoepfe, die nur am Rand noch gehen. Eine Tafel, ueber der eine grosse liegt, ist solange ganz weg.
    /// </summary>
    private void Freiraeumen()
    {
        var gross = _feldbuch.Visible ? _feldbuch : _pause.Visible ? _pause : null;
        bool Frei(Control t) => gross is null || !gross.GetGlobalRect().Intersects(t.GetGlobalRect());
        _auswahl.Visible = _auswahlSoll;
        // den Behaelter ausblenden, nicht die Tafel: unsichtbare Tafeln ordnet Godot nicht mehr an, ihr Platz waere dann veraltet
        foreach (var t in new[] { _oben, _helden.GetParent<Control>(), _auswahl, _meldungTafel })
        {
            t.GetParent<Control>().Visible = Frei(t);
        }
        _bauTafel.Visible = _bauSoll && Frei(_bauTafel);
        if (_rechts is not null)
        {
            _rechts.Visible = Frei(_rechts);
        }
        _wesenTafelRahmen.Visible &= Frei(_wesenTafelRahmen);
    }

    private void Helden()
    {
        var text = string.Join("|", _sim.S.Leute.Where(p => AeSim.Held(p.Beruf)).Select(p => $"{p.Beruf}{(int)p.Leben}{(int)p.Mut}{p.Umgefallen}{(int)p.Rueckruf}{(int)p.Faehigkeit}{_sim.RueckrufKosten().Sum()}"));
        if (text == _heldenStand)
        {
            return;
        }
        _heldenStand = text;
        foreach (var c in _helden.GetChildren())
        {
            c.QueueFree();
        }
        foreach (var b in new[] { Beruf.Kartografin, Beruf.Professor, Beruf.Techniker })
        {
            var p = _sim.HeldVon(b);
            if (p is null)
            {
                continue;
            }
            var box = new VBoxContainer();
            _helden.AddChild(box);
            var name = b switch { Beruf.Kartografin => "Kartografin", Beruf.Professor => "Professor", _ => "Techniker" };
            var l = Text(box, p.Umgefallen ? $"{name} (umgefallen)" : $"{name}  Leben {(int)p.Leben}  Mut {(int)p.Mut}", 15);
            if (p.Umgefallen)
            {
                l.AddThemeColorOverride("font_color", new Color(1, 0.55f, 0.45f));
                if (p.Rueckruf >= 0)
                {
                    Text(box, $"kommt in {p.Rueckruf:0} s ans Lagerfeuer", 13);
                }
                else
                {
                    var held = p;
                    Knopf(box, $"Zurückrufen ({Kosten(_sim.RueckrufKosten())}, {_sim.W.RueckrufSekunden:0} s)", () => Faehigkeit?.Invoke("rueckruf:" + (int)held.Beruf));
                }
                continue;
            }
            var (titel, kennung) = b switch
            {
                Beruf.Kartografin => ("Spähen", "spaehen"),
                Beruf.Professor => ("Zum Obelisken", "obelisk"),
                _ => ("Reparieren", "reparieren"),
            };
            var wartet = p.Faehigkeit > 0;
            Knopf(box, wartet ? $"{titel} ({p.Faehigkeit:0} s)" : titel, () => Faehigkeit?.Invoke(kennung), wartet || (kennung == "obelisk" && !_sim.S.GolemBesiegt));
        }
    }

    private void Auswahl(IReadOnlyList<Person> auswahl, Gebaeude? geb, GebArt? baut)
    {
        _auswahlText.Visible = true;
        _plan.Clear();
        Auswahl2(auswahl, geb, baut);
        // Knoepfe nur neu bauen, wenn sich an ihnen etwas aendert. Vorher entstanden sie zweimal je Sekunde neu: ein Klick, der genau
        // dazwischen losgelassen wurde, ging verloren, und ein Tipp am Knopf verschwand sofort wieder.
        var stand = string.Join("|", _plan.Select(k => $"{k.Reihe}{k.Text}{k.Aus}{k.Aktiv}")) + $"#{geb?.Id}";
        if (stand != _planStand)
        {
            _planStand = stand;
            foreach (var c in _knoepfe.GetChildren().Concat(_reihe.GetChildren()))
            {
                c.GetParent().RemoveChild(c);
                c.QueueFree();
            }
            foreach (var k in _plan)
            {
                var b = Knopf(k.Reihe ? _reihe : _knoepfe, k.Text, k.Wenn, k.Aus);
                b.TooltipText = k.Tipp;
                if (k.Aktiv is { } an)
                {
                    b.ToggleMode = true;
                    b.SetPressedNoSignal(an);
                }
            }
        }
        _knoepfe.Visible = _knoepfe.GetChildCount() > 0;
        _reihe.Visible = _reihe.GetChildCount() > 0;
        // ohne Auswahl und bei geschlossenem Baumenue steht unten in der Mitte nichts
        _auswahlSoll = _knoepfe.Visible || _reihe.Visible || _auswahlText.Visible;
        _auswahl.ResetSize();
        // nur „Bauen“ selbst geht weg, solange das Baumenue offen ist oder gesetzt wird; am PC steht „Feldbuch“ daneben und bleibt
        _bauKnopf.Visible = !_bauOffen && baut is null;
        _bauSoll = _bauKnopf.Visible || !_finger;
        _bauTafel.ResetSize();
    }

    private readonly List<(bool Reihe, string Text, Action Wenn, bool Aus, string Tipp, bool? Aktiv)> _plan = [];
    private string _planStand = "";

    private void Plan(bool reihe, string text, Action wenn, bool aus = false, string tipp = "", bool? aktiv = null) => _plan.Add((reihe, text, wenn, aus, tipp, aktiv));

    private void Auswahl2(IReadOnlyList<Person> auswahl, Gebaeude? geb, GebArt? baut)
    {
        if (baut is { } b)
        {
            _auswahlText.Text = AeSim.Mauer(b) ? $"{GebName(b)}: Anfang und Ende der Linie anklicken. {GebInfo(b)}" : $"{GebName(b)} setzen ({Kosten(_sim.W.Gebaeude[b].Kosten)}). {GebInfo(b)}";
            Plan(true, "Abbrechen", () => Bauen?.Invoke((GebArt)(-1)));
            if (!AeSim.Mauer(b))
            {
                MehrerePlan("Mehrere setzen");
            }
            return;
        }
        if (geb is not null)
        {
            var w = _sim.W.Gebaeude[geb.Art];
            var bedarf = _sim.W.Gebaeude[geb.Art].Kosten.Select((k, i) => k - geb.Geliefert[i]).ToArray();
            _auswahlText.Text = geb.Fertig
                ? $"{GebName(geb.Art)}   Leben {(int)geb.Leben}/{(int)w.Leben}" + $"   {GebInfo(geb.Art)}" + (AeSim.Huette(geb.Art) ? geb.Arbeiter >= 0 ? "   Arbeiter: fest zugeteilt" : "   Arbeiter fehlt" : "")
                : $"{GebName(geb.Art)} im Bau: {(int)(geb.Fortschritt * 100)} %   fehlt noch: {(bedarf.Sum() > 0 ? Kosten(bedarf) : "nichts")}";
            if (geb.Fertig && geb.Art is GebArt.Lager1 or GebArt.Lager2)
            {
                foreach (var beruf in new[] { Beruf.Arbeiter, Beruf.Traeger, Beruf.Speer, Beruf.Armbrust, Beruf.Laterne })
                {
                    var anz = AeSim.Wache(beruf) ? " (3)" : "";
                    var bb = beruf;
                    Plan(false, $"{AeSim.Name(beruf)}{anz}: {Kosten(_sim.W.Leute[beruf].Kosten)}", () => Faehigkeit?.Invoke("anwerben:" + (int)bb));
                }
                if (geb.Art == GebArt.Lager1)
                {
                    Plan(false, $"Ausbauen zum Holzlager: {Kosten(_sim.W.Gebaeude[GebArt.Lager2].Kosten)}", () => Bauen?.Invoke(GebArt.Lager2));
                }
                if (_sim.S.Ausbildung.Count > 0)
                {
                    _auswahlText.Text += $"   Ausbildung: {_sim.S.Ausbildung.Count}";
                }
            }
            if (AeSim.Abreissbar(geb))
            {
                var weg = geb;
                Plan(true, "Abreißen (halbes Material zurück)", () => Faehigkeit?.Invoke("abreissen:" + weg.Id));
            }
            if (geb.Fertig && AeSim.Huette(geb.Art) && geb.Arbeiter >= 0)
            {
                var h = geb;
                Plan(true, "Arbeiter freigeben", () => Faehigkeit?.Invoke("freigeben:" + h.Id));
            }
            if (!geb.Fertig && geb.Art is not (GebArt.Lager1 or GebArt.Lager2))
            {
                var g = geb;
                Plan(false, "Abbrechen (Vorrat zurück)", () => Faehigkeit?.Invoke("abbrechen:" + g.Id));
            }
            return;
        }
        // Weisung AE-33 Fund 1: das Baumenue ist zu, bis man es oeffnet (Knopf „Bauen“ oder Taste); sonst deckte es ein Fuenftel des Bildes ab
        if (auswahl.Count == 0)
        {
            _auswahlText.Text = _bauOffen ? "Bauen" : "";
        }
        else
        {
            var gruppen = auswahl.GroupBy(p => p.Beruf).Select(g => g.Count() > 1 ? $"{g.Count()} {AeSim.Name(g.Key)}{(AeSim.Wache(g.Key) ? "n" : "")}" : AeSim.Name(g.Key));
            var erste = auswahl[0];
            _auswahlText.Text = string.Join(", ", gruppen) + (auswahl.Count == 1 ? $"   Leben {(int)erste.Leben}   Mut {(int)erste.Mut}   {TunText(erste)}{(erste.Huette >= 0 && _sim.Geb(erste.Huette) is { } h ? $" (fest: {GebName(h.Art)})" : "")}" : "");
            Plan(true, "Alle ins Licht", () => Faehigkeit?.Invoke("licht"));
            if (_finger)
            {
                MehrerePlan("Dazu wählen");
                Plan(true, "Auswahl aufheben", () => AuswahlWeg?.Invoke());
            }
        }
        if (_bauOffen)
        {
            BauKnoepfe();
            Plan(false, "Schließen", () => BauOffen = false);
        }
        _auswahlText.Visible = _auswahlText.Text.Length > 0;
    }

    /// <summary>Sichtbare Tafeln, die sich ueberdecken (fuer die Spielprobe).</summary>
    public IEnumerable<string> Ueberdeckt()
    {
        var da = _flaechen.Where(f => f.IsVisibleInTree()).Select(f => f.GetGlobalRect()).ToList();
        for (var i = 0; i < da.Count; i++)
        {
            for (var j = i + 1; j < da.Count; j++)
            {
                if (da[i].Intersects(da[j]))
                {
                    yield return $"{da[i]} und {da[j]}";
                }
            }
        }
    }

    private void MehrerePlan(string text) => Plan(true, text, () => { Mehrere?.Invoke(!Mehrere(null)); _auswahlStand = -1; }, aktiv: Mehrere?.Invoke(null) ?? false);

    private bool _bauOffen;

    /// <summary>Gegenprobe AE-64: Stand TP2, „Bauen“ bei angeklicktem Haus nimmt den Knopf weg und zeigt kein Menue.</summary>
    public bool AltesBaumenueFuerProbe { get; set; }

    /// <summary>Ist das Baumenue offen? (Setzen auch fuer die Gegenprobe der Probe.)</summary>
    public bool BauOffen
    {
        get => _bauOffen;
        set
        {
            _bauOffen = value;
            _auswahlStand = -1;
            if (value && _bild is not null && !AltesBaumenueFuerProbe)
            {
                // ein angeklicktes Haus belegte dieselbe Tafel: „Bauen“ verschwand, aber das Baumenue kam nicht (gefunden mit der Bestzeit-Probe)
                _bild.GewaehltesGebaeude = -1;
                // hinter Feldbuch oder Uebersicht waere das Baumenue nicht zu sehen
                if (PauseOffen)
                {
                    Weiter?.Invoke();
                }
                _feldbuch.Visible = false;
            }
        }
    }

    /// <summary>Baumenue nach Gruppen, damit 24 Gebaeude uebersichtlich bleiben.</summary>
    public static readonly IReadOnlyList<(string Name, GebArt[] Arten)> BauGruppen =
    [
        ("Rohstoffe", [GebArt.Holzfaeller, GebArt.Steinbruch, GebArt.Sammler, GebArt.Fischer, GebArt.Acker, GebArt.Foerster, GebArt.Kristallgrube]),
        ("Handwerk", [GebArt.Saegewerk, GebArt.Schmiede, GebArt.Werkstatt, GebArt.Vorrat]),
        ("Leute", [GebArt.Zelt, GebArt.Blockhaus, GebArt.Heilerzelt, GebArt.Uebungsplatz]),
        ("Licht und Wege", [GebArt.Laternenpfahl, GebArt.Leuchtfeuer, GebArt.Vorposten, GebArt.Bruecke]),
        ("Schutz", [GebArt.Palisade, GebArt.Steinmauer, GebArt.Tor, GebArt.Wachturm, GebArt.Balliste]),
    ];

    /// <summary>Welche Gruppe des Baumenues offen ist.</summary>
    public int BauGruppe { get; set; }

    private void BauKnoepfe()
    {
        for (var i = 0; i < BauGruppen.Count; i++)
        {
            var nr = i;
            Plan(true, BauGruppen[i].Name, () => (BauGruppe, _auswahlStand, _planStand) = (nr, -1, ""), aktiv: i == BauGruppe);
        }
        foreach (var a in BauGruppen[BauGruppe].Arten)
        {
            if (a == GebArt.Bruecke && !_sim.S.BrueckePlan)
            {
                continue;
            }
            var aa = a;
            var verbot = a switch
            {
                GebArt.Wachturm or GebArt.Balliste => _sim.Lager?.Art != GebArt.Lager2 || !(_sim.Lager?.Fertig ?? false),
                GebArt.Bruecke => _sim.S.Gebaeude.Any(g => g.Art == GebArt.Bruecke),
                _ => false,
            };
            Plan(false, $"{GebName(a)} ({Kosten(_sim.W.Gebaeude[a].Kosten)})", () =>
            {
                BauOffen = false;
                Bauen?.Invoke(aa);
            }, verbot, GebInfo(a) + (verbot && a != GebArt.Bruecke ? " Erst das Zeltlager zum Holzlager ausbauen." : ""));
        }
    }

    private string TunText(Person p) => p.Tun switch
    {
        Tun.Sammelt => p.Last is { } l ? $"bringt {GutName((int)l)}" : "sammelt",
        Tun.Baut => "baut",
        Tun.Traegt => "trägt",
        Tun.Kaempft => "kämpft",
        Tun.Liest => "liest Runen",
        Tun.Fischt => "fischt",
        Tun.Werkelt => "arbeitet",
        Tun.Zerstoert => "greift den Riss an",
        Tun.Flieht => "flieht ins Licht",
        Tun.Geht => "geht",
        _ => "wartet",
    };

    /// <summary>Tafel ueber dem gewaehlten Wesen; gibt Ort und Groesse fuer die Pruefung zurueck.</summary>
    public (Vector2 Anker, Rect2 Tafel, float TextBreite)? WesenTafel(Wesen? w)
    {
        if (w is null || _bild.Kamera.IsPositionBehind(w.Pos))
        {
            _wesenTafelRahmen.Visible = false;
            return null;
        }
        var hoehe = w.Art switch { WesenArt.Golem => 4.6f, WesenArt.Baum => 3.6f, WesenArt.Schwarm => 2.2f, _ => 1.9f };
        var anker = _bild.Kamera.UnprojectPosition(_bild.Ort(w) + new Vector3(0, hoehe, 0));
        var text = $"{WesenName(w.Art)}: {WesenInfo(w.Art, _sim.Verwundbar(w))}";
        if (_wesenTafel.Text != text)
        {
            _wesenTafel.Text = text;
            _wesenTafelRahmen.ResetSize();
        }
        var gr = _wesenTafelRahmen.GetCombinedMinimumSize();
        _wesenTafelRahmen.Size = gr;
        _wesenTafelRahmen.Position = anker - new Vector2(gr.X / 2, gr.Y + 6);
        _wesenTafelRahmen.Visible = true;
        var schrift = _wesenTafel.GetThemeFont("font");
        var breite = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, _wesenTafel.GetThemeFontSize("font_size")).X;
        return (anker, new Rect2(_wesenTafelRahmen.Position, gr), breite);
    }

    public Rect2 WesenTafelInnen => new(_wesenTafel.GlobalPosition, _wesenTafel.Size);

    public string FeldbuchText()
    {
        var t = string.Join("\n", _sim.S.Feldbuch.TakeLast(14));
        if (_sim.S.BrueckePlan)
        {
            t += "\n\nHast du schon gewusst? Die Balkenbrücke\n" + AeTexte.Balkenbruecke;
        }
        return t;
    }

    public void FeldbuchZeigen()
    {
        _feldbuchText.Text = FeldbuchText();
        if (_feldbuch.Visible)
        {
            _feldbuch.Visible = false;
            _pause.Visible = _buchAusPause;
        }
        else
        {
            // immer nur eine grosse Tafel: vorher lag die Uebersicht vor dem Feldbuch, das man aus ihr geoeffnet hatte
            _buchAusPause = _pause.Visible;
            _pause.Visible = false;
            _feldbuch.Visible = true;
        }
    }

    public void PauseZeigen(bool an)
    {
        _buchAusPause = false;
        _pause.Visible = an;
        if (an)
        {
            _feldbuch.Visible = false;
        }
    }

    public void EndeZeigen(string text, IEnumerable<(string Titel, Action Wenn)> knoepfe, IEnumerable<(string Wer, string Zeit)>? tabelle = null)
    {
        _endeText.Text = text;
        foreach (var c in _endeTabelle.GetChildren())
        {
            _endeTabelle.RemoveChild(c);
            c.QueueFree();
        }
        var platz = 0;
        foreach (var (wer, zeit) in tabelle ?? [])
        {
            foreach (var (t, rechts) in new[] { ($"{++platz}.", true), (wer, false), (zeit, true) })
            {
                var l = Text(_endeTabelle, t, 18);
                l.HorizontalAlignment = rechts ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                l.SizeFlagsHorizontal = Control.SizeFlags.Fill;
                if (wer == "Du")
                {
                    l.AddThemeColorOverride("font_color", Gold);
                }
            }
        }
        _endeTabelle.Visible = platz > 0;
        foreach (var c in _endeKnoepfe.GetChildren())
        {
            c.QueueFree();
        }
        foreach (var (titel, wenn) in knoepfe)
        {
            Knopf(_endeKnoepfe, titel, wenn);
        }
        PauseZeigen(false);
        (_feldbuch.Visible, BauOffen, _spielTafeln.Visible) = (false, false, false);
        _ende.Visible = true;
    }

    public void EndeWeg() => (_ende.Visible, _spielTafeln.Visible) = (false, true);

    /// <summary>Alle sichtbaren Anzeigen auf dem Bild (Tafeln, Meldung, Tafel am Wesen) fuer die Probe „nichts Wichtiges darunter“.</summary>
    public IEnumerable<(string Name, Rect2 Rahmen)> Anzeigen()
    {
        foreach (var f in _flaechen.Where(f => f.IsVisibleInTree()))
        {
            yield return (f == _auswahl ? "unten" : f == _bauTafel ? "Bauen" : f == _helden.GetParent() ? "Forschende" : f == _oben ? "oben" : "Tafel", f.GetGlobalRect());
        }
        if (_meldungTafel.IsVisibleInTree())
        {
            yield return ("Meldung", _meldungTafel.GetGlobalRect());
        }
        if (_wesenTafelRahmen.Visible)
        {
            yield return ("Wesen-Tafel", _wesenTafelRahmen.GetGlobalRect());
        }
    }

    public Rect2 TafelRahmen(string welche) => (welche switch { "oben" => _oben, "unten" => _auswahl, _ => _helden.GetParent<Control>() }).GetGlobalRect();
}

/// <summary>Texte fuer Nico (Wissensseite: Chat prueft, ob sie sachlich stimmen).</summary>
public static class AeTexte
{
    public const string Balkenbruecke =
        "Die Balkenbrücke ist die einfachste Brücke: Balken liegen auf zwei Auflagern an den Ufern, bei längeren Strecken zusätzlich auf Pfeilern. " +
        "Unter Last biegt sich der Balken: oben wird das Holz zusammengedrückt, unten auseinandergezogen. " +
        "Weil die Biegung mit der Spannweite schnell wächst, braucht eine längere Holzbrücke Pfeiler dazwischen oder dickere Balken. " +
        "So ist auch die Brücke der Expedition gebaut: zwei Pfeilerpaare im Fluss tragen die Längsbalken, darauf liegen die Bohlen.";
}
