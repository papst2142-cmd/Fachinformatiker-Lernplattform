using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Probe EE-W1/EE-W2: der Pruefungstrainer der App (Views/TrainerSeite.cs, Art "Übung") 1:1 in echten Godot-Controls: Pillen
/// Übung | Prüfung, Karte "Test-Session" (Fachbereich, Status, Thema, Fragenanzahl, Session starten, Pool), Karte Fortschritt
/// (Frage x / y, richtig, Uhr), Karte "Prüfungsaufgabe" (Frage, Antworten als Auswahlknoepfe, Erklaerung), darunter Antwort
/// einreichen und Session abbrechen. Ablauf und Texte kommen aus dem Core (<see cref="Uebung"/>, <see cref="TrainerTexte"/>,
/// <see cref="KartenTexte"/>); die Seite zeigt nur an. Mit <c>--tastatur</c> (Hand-Probe) zusaetzlich ein Freitextfeld fuer die
/// Bildschirmtastatur (gibt es in der App beim Trainer nicht, nur bei den Karteikarten).
/// </summary>
internal sealed partial class FragenLernen : ScrollContainer
{
    private readonly LernDaten _daten;
    private readonly Palette _p;
    private readonly Label _fortschritt, _punkte, _uhr, _pool, _anzahl;
    private readonly RichTextLabel _frage;
    private readonly LernText _erklaerung;
    private readonly VBoxContainer _optionen = AppStil.Stapel(6);
    private readonly TextEdit _freitext = new();
    private readonly Button _einreichen, _abbrechen, _starten;
    private readonly ButtonGroup _gruppe = new();
    private readonly Control _artPillen, _sessionKarte;
    private readonly List<(PanelContainer Zeile, CheckBox Wahl, string Text)> _zeilen = [];
    private double _uhrTakt;

    public FragenLernen(LernDaten daten, Palette p, bool freitext)
    {
        _daten = daten;
        _p = p;
        HorizontalScrollMode = ScrollMode.Disabled;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        // die App legt die Scrollleiste (6) ueber den Inhalt, Godot stellt sie daneben: rechts 6 weniger Rand, gleiche Kartenbreite.
        // EE-W6 F6: nur solange Godot die Leiste zeigt; passt alles (Trainer eingebettet am Tablet), bleibt der Rand 16 wie die App
        var leiste = GetVScrollBar();
        void RandRechts() => rand.AddThemeConstantOverride("margin_right", leiste.Visible ? 10 : 16);
        leiste.VisibilityChanged += RandRechts;
        RandRechts();
        AddChild(rand);
        var liste = AppStil.Stapel(14);
        rand.AddChild(liste);
        _artPillen = Pillen(p, TrainerTexte.Arten, TrainerTexte.Uebung);
        liste.AddChild(_artPillen);

        // Karte Test-Session (Abstand 6)
        var session = AppStil.Stapel(6);
        session.AddChild(AppStil.Text(TrainerTexte.SessionTitel, AppStil.Mittel, true, F("text")));
        session.AddChild(AppStil.Text(U.Katalog, AppStil.Klein, false, F("muted")));
        session.AddChild(AppStil.Beschriftung(KartenTexte.Fachbereich, p));
        session.AddChild(Pillen(p, Fachbereiche.Alle.Select(f => (f, Fachbereiche.Kurzname[f])).Prepend((KartenTexte.Alle, KartenTexte.Alle)), KartenTexte.Alle));
        session.AddChild(AppStil.Beschriftung(KartenTexte.Status, p));
        session.AddChild(Pillen(p, KartenTexte.StatusReiter, FragenStatus.Alle));
        session.AddChild(AppStil.Beschriftung(KartenTexte.Thema, p));
        session.AddChild(Themenliste());
        var anzahlZeile = AppStil.Umbruch(0, 0);
        var anzahlText = AppStil.Zeile(TrainerTexte.Fragenanzahl, AppStil.Normal, false, F("text_dim"));
        anzahlZeile.AddChild(Rand(anzahlText, 0, 0, 10, 8));
        anzahlZeile.AddChild(Rand(AppStil.Rundknopf("-", TrainerTexte.Weniger, p), 0, 0, 0, 8));
        _anzahl = AppStil.Zeile(U.Anzahl.ToString(System.Globalization.CultureInfo.InvariantCulture), AppStil.Normal, true, F("text"));
        _anzahl.HorizontalAlignment = HorizontalAlignment.Center;
        var anzahlFeld = new PanelContainer { CustomMinimumSize = new Vector2(58, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        anzahlFeld.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), Colors.Transparent, 0, 10, 8, 6));
        anzahlFeld.AddChild(_anzahl);
        anzahlZeile.AddChild(Rand(anzahlFeld, 6, 0, 6, 8));
        anzahlZeile.AddChild(Rand(AppStil.Rundknopf("+", TrainerTexte.Mehr, p), 0, 0, 0, 8));
        _starten = AppStil.Knopf(TrainerTexte.Starten, true, p);
        anzahlZeile.AddChild(Rand(_starten, 8, 0, 8, 8));
        session.AddChild(Rand(anzahlZeile, 0, 8, 0, 0));
        _pool = AppStil.Text(U.PoolText, AppStil.Normal, false, F("muted"));
        session.AddChild(_pool);
        _sessionKarte = AppStil.Karte(session, p);
        liste.AddChild(_sessionKarte);

        // Karte Fortschritt
        var kopf = new HBoxContainer();
        _fortschritt = AppStil.Text(TrainerTexte.FortschrittLeer, AppStil.Normal, true, F("text_dim"));   // bricht um wie Schrift.Text der App (sonst bei riesig breiter als 384)
        _fortschritt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _punkte = AppStil.Zeile("", AppStil.Klein, false, F("muted"));
        _uhr = AppStil.Zeile(TrainerTexte.UhrLeer, AppStil.Normal, true, F("accent"));
        kopf.AddChild(_fortschritt);
        kopf.AddChild(_punkte);
        kopf.AddChild(new Control { CustomMinimumSize = new Vector2(16 - 4, 0) });
        kopf.AddChild(_uhr);
        liste.AddChild(AppStil.Karte(kopf, p));

        // Karte Pruefungsaufgabe (Abstand 10)
        var aufgabe = AppStil.Stapel(10);
        aufgabe.AddChild(AppStil.Text(TrainerTexte.AufgabeTitel, AppStil.Mittel, true, F("text")));
        _frage = new RichTextLabel
        {
            FitContent = true,
            BbcodeEnabled = false,
            ScrollActive = false,
            SelectionEnabled = true,
            ContextMenuEnabled = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Text = TrainerTexte.StartHinweis,
        };
        _frage.AddThemeColorOverride("default_color", F("text_soft"));
        FrageSchrift(AppStil.G(AppStil.Gross));
        _frage.Resized += FrageGroesse;
        aufgabe.AddChild(_frage);
        aufgabe.AddChild(_optionen);
        _erklaerung = new LernText("", AppStil.Normal, false, F("text_dim"));   // App: LernText (lange Woerter bleiben ganz)
        // EE-W5 Punkt 4: wie die App immer sichtbar, auch leer (eine leere Zeile 17 hoch plus Abstand 10; vorher versteckt, die
        // Knoepfe darunter standen 27 Bildpunkte hoeher)
        aufgabe.AddChild(_erklaerung);
        if (freitext)
        {
            var hinweis = AppStil.Text(KartenTexte.FreitextHinweis, AppStil.Normal, false, F("muted"));
            aufgabe.AddChild(hinweis);
            _freitext.CustomMinimumSize = new Vector2(0, 90);
            _freitext.WrapMode = TextEdit.LineWrappingMode.Boundary;
            _freitext.PlaceholderText = KartenTexte.AntwortTitel;
            _freitext.AccessibilityName = KartenTexte.AntwortTitel;
            aufgabe.AddChild(_freitext);
        }
        liste.AddChild(AppStil.Karte(aufgabe, p));

        var knoepfe = AppStil.Umbruch();
        _einreichen = AppStil.Knopf(TrainerTexte.Einreichen, true, p);
        _einreichen.Disabled = true;
        _einreichen.Pressed += Einreichen;
        _abbrechen = AppStil.Knopf(TrainerTexte.Abbrechen, false, p);
        _abbrechen.Disabled = true;
        knoepfe.AddChild(_einreichen);
        knoepfe.AddChild(_abbrechen);
        liste.AddChild(Rand(knoepfe, 0, 0, 0, 8));    // Rand 8 unten wie die App-Knoepfe
        _starten.Pressed += () => Starten();
        FingerDurchlassen(liste);
    }

    /// <summary>
    /// A 1.67.6 (EE-W8 A5, Wurzel "Scrollen hakelt"): Godot rollt einen ScrollContainer per Finger nur, wenn der Zug bei ihm ankommt.
    /// Karten (PanelContainer) und Knoepfe stehen in Godot auf Filter "Stop" und behielten den Zug (Emulator-Lauf 51642006733: jede
    /// Beruehrung endete an "PanelContainer:Stop" oder "TextEdit:Stop", 1667 px Fingerzug, Bildlauf 0). Mit "Pass" reichen sie ihn
    /// weiter; beginnt der Bildlauf, bricht Godot den Druck auf einen Knopf ab (BaseButton bei NOTIFICATION_SCROLL_BEGIN), ein Tippen
    /// bleibt ein Tippen. Eingabefelder (TextEdit, LineEdit) behalten "Stop": dort waehlt der Finger Text wie in jedem Feld.
    /// </summary>
    private static void FingerDurchlassen(Control c)
    {
        if (c is TextEdit or LineEdit)
        {
            return;
        }
        if (c.MouseFilter == MouseFilterEnum.Stop)
        {
            c.MouseFilter = MouseFilterEnum.Pass;
        }
        foreach (var k in c.GetChildren())
        {
            if (k is Control kind)
            {
                FingerDurchlassen(kind);
            }
        }
    }

    private Color F(string n) => AppStil.F(_p, n);

    private static MarginContainer Rand(Control c, int l, int o, int r, int u)
    {
        var m = new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        m.AddThemeConstantOverride("margin_left", l);
        m.AddThemeConstantOverride("margin_top", o);
        m.AddThemeConstantOverride("margin_right", r);
        m.AddThemeConstantOverride("margin_bottom", u);
        m.AddChild(c);
        return m;
    }

    /// <summary>Pillen der App (Views/Pillen.cs): Innenabstand 14/6, Rand 8 rechts und unten, Ecken 16, Rand 1 border; gewaehlt
    /// Verlauf primary (schraeg) mit on_accent, sonst card_alt mit text_dim. Bricht bei wenig Platz um.</summary>
    internal static MarginContainer Pillen(Palette p, IEnumerable<(string Wert, string Text)> optionen, string gewaehlt)
    {
        Color F(string n) => AppStil.F(p, n);
        var reihe = AppStil.Umbruch();
        foreach (var (wert, text) in optionen)
        {
            var aktiv = wert == gewaehlt;
            var k = new Button { Text = text, AccessibilityName = text };
            AppStil.Schrift(k, AppStil.Normal, false);
            // App: der Rand der gewaehlten Pille ist auf dem Verlauf nicht zu sehen (Bildvergleich); Hoehe 31 wie die App (Text 17
            // aufgerundet, Innenabstand 6, Rand 1; EE-W5 Punkt 4: vorher 6 + 1 als Ausgleich der gerundeten Texthoehe 16)
            var kasten = AppStil.PillenKasten(AppStil.Kasten(aktiv ? Colors.Transparent : F("card_alt"), aktiv ? Colors.Transparent : F("border"), 1, 16, 14, 6));
            AppStil.Flaechen(k, kasten);
            AppStil.SchriftFarbe(k, F(aktiv ? "on_accent" : "text_dim"));
            if (aktiv)
            {
                var v = new Verlauf(p.Verlaeufe["primary"], waagerecht: false, ecke: 16);
                k.AddChild(v);
                v.SetAnchorsPreset(LayoutPreset.FullRect);
                v.ShowBehindParent = true;
            }
            reihe.AddChild(k);
        }
        return Rand(reihe, 0, 0, 0, 8);    // die App-Pillen haben Rand 8 unten, auch in der letzten Zeile
    }

    /// <summary>Aufklappliste "Thema" (LernTeile.Themenliste: Fluent ComboBox, mindestens 260 breit, card_alt, Rand 1, Ecken 4).</summary>
    private OptionButton Themenliste()
    {
        // wie die App (Pillen.Themenliste: MinWidth 260, MaxWidth 520): die Breite folgt dem gewaehlten Eintrag, nicht dem laengsten der
        // Liste (Godots fit_to_longest_item machte die Seite bei 384 Punkten breiter als das Fenster)
        var liste = new OptionButton { CustomMinimumSize = new Vector2(260, 32), SizeFlagsHorizontal = SizeFlags.ShrinkBegin, AccessibilityName = KartenTexte.Thema, FitToLongestItem = false };
        liste.AddItem(KartenTexte.Alle);
        foreach (var t in U.Themen)
        {
            liste.AddItem(t.Name);
        }
        var rand = _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        AppStil.Flaechen(liste, AppStil.Kasten(F("card_alt"), rand, 1, 4, 11, 5));
        AppStil.SchriftFarbe(liste, F("text"));
        AppStil.Schrift(liste, AppStil.Normal, false);
        liste.AddThemeIconOverride("arrow", LernSymbol.AusSvg(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12'><path d='M1 3.5 L6 8.5 L11 3.5' fill='none' stroke='#{F("text").ToHtml(false)}' stroke-width='1'/></svg>",
            "pfeil" + F("text").ToHtml(false)));
        liste.AddThemeConstantOverride("arrow_margin", 12);
        return liste;
    }

    private Uebung U => _daten.Uebung;

    /// <summary>
    /// EE-W6 F6: wie die App, wenn der Pruefungstrainer in AP1/AP2 eingebettet erscheint (TrainerSeite.Eingebettet): ohne die Pillen
    /// Übung | Prüfung und ohne die Karte "Test-Session"; darueber steht der Kopf der Seite (<see cref="Ap1Kopf"/>).
    /// </summary>
    public void Eingebettet()
    {
        _artPillen.Visible = false;
        _sessionKarte.Visible = false;
    }

    /// <summary>EE-W3 F2: die angezeigte Uhr (Beleg, dass sie laeuft).</summary>
    public string UhrText => _uhr.Text;

    /// <summary>Wie "Session starten": feste Fragen (Probe <c>--fragen</c>) in dieser Reihenfolge, sonst wie die App gemischt.</summary>
    public void Starten(IReadOnlyList<string>? feste = null)
    {
        if (feste is { Count: > 0 })
        {
            U.Ueben(feste, reihenfolgeBehalten: true);
        }
        else
        {
            U.Starten();
        }
        _starten.Disabled = true;
        _abbrechen.Disabled = false;
        _einreichen.Disabled = false;
        Zeigen();
    }

    /// <summary>A 1.67.6 (EE-W8 A5, nur Bildlauf-Probe <c>--uhr-aus</c>): die Uhr der Sitzung zaehlt nicht weiter.</summary>
    public bool UhrAnhalten { get; set; }

    public override void _Process(double delta)
    {
        FrageZeileAbgleichen();
        if (UhrAnhalten)
        {
            return;
        }
        _uhrTakt += delta;
        if (_uhrTakt >= 0.5)
        {
            _uhrTakt = 0;
            _uhr.Text = U.Uhr;
        }
    }

    private bool _frageAbgeglichen;
    private int _frageGroesse;

    /// <summary>Schrift der Frage in der wirklichen Groesse (Zeilenabstand neu, danach wieder gegen die App-Hoehe abgleichen).</summary>
    private void FrageSchrift(int groesse)
    {
        _frageGroesse = groesse;
        var (schrift, abstand) = AppStil.SchriftRichTextGroesse(groesse, true);
        _frage.AddThemeFontSizeOverride("normal_font_size", groesse);
        _frage.AddThemeFontOverride("normal_font", schrift);
        _frage.AddThemeConstantOverride("line_separation", abstand);
        _frageAbgeglichen = false;
    }

    /// <summary>
    /// Die App zeigt die Frage als LernText ("Gross", halbfett): passt das laengste Wort nicht in die Zeile, wird nur die Frage so weit
    /// verkleinert, dass es ganz bleibt, nie unter Stufe Normal (<see cref="GodotTeil.LernTextGroesse"/>).
    /// </summary>
    private void FrageGroesse()
    {
        if (_frage.Size.X <= 0)
        {
            return;
        }
        var g = GodotTeil.LernTextGroesse.Groesse(_frage.Text, _frage.Size.X, AppStil.G(AppStil.Gross), AppStil.Gross,
            (w, n) => AppStil.Schrift(n, true).GetStringSize(w, HorizontalAlignment.Left, -1, n).X);
        if (g != _frageGroesse)
        {
            FrageSchrift(g);
        }
    }

    /// <summary>
    /// EE-W5 Punkt 4: die Hoehe einer Zeile im RichTextLabel einmal gegen die App-Hoehe messen (Godot liefert die Inhaltshoehe) und
    /// den Zeilenabstand um den Rest berichtigen. Die halben Abstaende aus <see cref="AppStil.SchriftRichText"/> treffen nicht jede
    /// Groesse genau (18 fett: 21 statt 22, Rundung im RichTextLabel); gemessen statt geraten.
    /// </summary>
    private void FrageZeileAbgleichen()
    {
        if (_frageAbgeglichen || !_frage.IsVisibleInTree() || _frage.GetLineCount() != 1 || _frage.GetContentHeight() <= 0)
        {
            return;
        }
        _frageAbgeglichen = true;
        var soll = (int)AppStil.Schrift(_frageGroesse, true).GetHeight(_frageGroesse);
        var rest = soll - _frage.GetContentHeight();
        if (rest != 0)
        {
            _frage.AddThemeConstantOverride("line_separation", _frage.GetThemeConstant("line_separation") + rest);
        }
    }

    private void Zeigen()
    {
        _fortschritt.Text = U.Fortschritt;
        _punkte.Text = U.RichtigText;
        _uhr.Text = U.Uhr;
        _frage.Text = U.FrageText;
        FrageGroesse();
        _erklaerung.Neu("");
        foreach (var k in _optionen.GetChildren())
        {
            k.QueueFree();
        }
        _zeilen.Clear();
        var optionen = U.Optionen.ToList();
        if (OptionenVorgabe is { Count: > 0 } vorgabe)
        {
            optionen = optionen.OrderBy(o => vorgabe.Select((v, i) => (Wert: TippProbe.Aehnlichkeit(v, o), i)).MaxBy(x => x.Wert).i).ToList();
        }
        foreach (var o in optionen)
        {
            _optionen.AddChild(Option(o));
        }
        _einreichen.Text = TrainerTexte.Einreichen;
    }

    /// <summary>Antwort wie LernTeile.Option: Zeile card_alt, Rand 1 border, Ecken 12, Innenabstand 10/4; darin ein Auswahlknopf
    /// (Kreis 20 wie Fluent, 8 Abstand) mit dem Text 14 in text_soft.</summary>
    private PanelContainer Option(string text)
    {
        var zeile = new PanelContainer();
        zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 10, 4));
        var wahl = new CheckBox
        {
            Text = text,
            ButtonGroup = _gruppe,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AccessibilityName = text,
            CustomMinimumSize = new Vector2(0, 32),   // Fluent RadioButton MinHeight 32
        };
        var leer = new StyleBoxEmpty();
        AppStil.Flaechen(wahl, leer);
        AppStil.SchriftFarbe(wahl, F("text_soft"));
        AppStil.Schrift(wahl, AppStil.Normal, false);
        wahl.AddThemeConstantOverride("h_separation", 8);
        wahl.AddThemeIconOverride("radio_unchecked", AppStil.Auswahlkreis(_p, false));
        wahl.AddThemeIconOverride("radio_checked", AppStil.Auswahlkreis(_p, true));
        wahl.AddThemeIconOverride("radio_unchecked_disabled", AppStil.Auswahlkreis(_p, false));
        wahl.AddThemeIconOverride("radio_checked_disabled", AppStil.Auswahlkreis(_p, true));
        zeile.AddChild(wahl);
        // App (Pillen.Option): der Text der Antwort ist ein LernText, sehr lange Woerter bleiben ganz (Fix A 0.14.2). Ohne diese Regel
        // trennte Godot "Unterauftragsverarbeiter" in schmal 384 bei Stufe riesig mitten im Wort (Layoutprobe, Lauf 52463138201).
        float? passt = null;   // Breite des laengsten Worts in Stufengroesse, einmal je Antwort gemessen
        wahl.Resized += () => OptionGroesse(wahl, text, ref passt);
        FingerDurchlassen(zeile);
        _zeilen.Add((zeile, wahl, text));
        return zeile;
    }

    /// <summary>
    /// Regel von LernText (<see cref="GodotTeil.LernTextGroesse"/>) fuer den Text eines Auswahlknopfs: passt das laengste Wort nicht in
    /// die Breite neben dem Auswahlkreis, wird nur dieser Text verkleinert, nie unter Stufe Normal.
    /// </summary>
    private static void OptionGroesse(CheckBox wahl, string text, ref float? passt)
    {
        if (wahl.Size.X <= 0)
        {
            return;
        }
        var soll = AppStil.G(AppStil.Normal);
        float Breite(string w, int n) => AppStil.Schrift(n, false).GetStringSize(w, HorizontalAlignment.Left, -1, n).X;
        // fast jede Antwort passt: dann nur ein Vergleich je Groessenwechsel, gemessen wird nur einmal (Messpunkt lernen_oeffnen)
        passt ??= text.Split((char[])[' ', '\u00a0', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Select(w => Breite(w, soll)).DefaultIfEmpty(0).Max();
        var breite = wahl.Size.X - wahl.GetThemeIcon("radio_unchecked").GetWidth() - wahl.GetThemeConstant("h_separation");
        var g = passt <= breite ? soll : GodotTeil.LernTextGroesse.Groesse(text, breite, soll, AppStil.Normal, Breite);
        if (g != wahl.GetThemeFontSize("font_size"))
        {
            wahl.AddThemeFontOverride("font", AppStil.Schrift(g, false));
            wahl.AddThemeFontSizeOverride("font_size", g);
        }
    }

    private void Einreichen()
    {
        if (!U.Laeuft)
        {
            return;
        }
        if (U.Beantwortet)
        {
            Weiter();
            return;
        }
        var auswahl = _zeilen.FirstOrDefault(z => z.Wahl.ButtonPressed).Text;
        var richtig = U.Frage?.Antwort;
        if (U.Einreichen(auswahl) is not { } a || a.Warnung is not null)
        {
            return;
        }
        // LernTeile.Aufdecken: richtige Antwort Rand green, eigene falsche Rand red (Breite bleibt 1)
        foreach (var (zeile, wahl, text) in _zeilen)
        {
            var farbe = text == richtig ? "green" : wahl.ButtonPressed ? "red" : null;
            if (farbe is not null)
            {
                zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F(farbe), 1, 12, 10, 4));
            }
        }
        _erklaerung.Neu(a.Erklaerung);
        _erklaerung.AddThemeColorOverride("font_color", F(a.Richtig ? "green" : "text_dim"));
        _punkte.Text = U.RichtigText;
        _einreichen.Text = a.Knopf;
    }

    public void Weiter()
    {
        if (U.Weiter() is { } ergebnis)
        {
            _frage.Text = ergebnis.Text;
            FrageGroesse();
            foreach (var k in _optionen.GetChildren())
            {
                k.QueueFree();
            }
            _zeilen.Clear();
            _erklaerung.Neu("");
            _starten.Disabled = false;
            _abbrechen.Disabled = true;
            _einreichen.Disabled = true;
            return;
        }
        Zeigen();
    }

    /// <summary>Nur Probe: Fragetext ganz markieren und in die Zwischenablage kopieren (wie Strg+A, Strg+C).</summary>
    public string FrageMarkierenUndKopieren()
    {
        _frage.SelectAll();
        var text = _frage.GetSelectedText();
        DisplayServer.ClipboardSet(text);
        return text;
    }

    /// <summary>Nur Probe: Fokus ins Freitextfeld (Godot oeffnet am Tablet die Bildschirmtastatur) und ein Wort tippen.</summary>
    public void FreitextFokus()
    {
        _freitext.GrabFocus();
        _freitext.InsertTextAtCaret("Subnetz");
        // EE-W4 F4: Text markiert, damit das Bild die Markierung im Feld zeigt (Lesbarkeit hell und dunkel)
        _freitext.SelectAll();
    }

    /// <summary>Nur Probe (EE-W5 Punkt 2): Text ins Freitextfeld, ohne Fokus (den setzt das echte Tippen).</summary>
    public void FreitextVorbereiten() => _freitext.Text = "Subnetz";

    /// <summary>Nur Probe: das Freitextfeld.</summary>
    public Control Freitext => _freitext;

    /// <summary>Nur Probe: erste Antwortzeile (Ziel des Tippens in der App) und der Knopf "Antwort einreichen".</summary>
    public Control? ErsteOption => _zeilen.Count > 0 ? _zeilen[0].Zeile : null;

    /// <summary>Nur Probe.</summary>
    public Control EinreichenKnopf => _einreichen;

    /// <summary>Nur Probe: Text der ersten Antwort.</summary>
    public string ErsteOptionText => _zeilen.Count > 0 ? _zeilen[0].Text : "";

    /// <summary>Nur Probe (EE-W5 Punkt 1): Antworten in der Reihenfolge der App (Texterkennung), je die aehnlichste.</summary>
    public IReadOnlyList<string>? OptionenVorgabe { get; set; }

    /// <summary>Nur Messung: die erste Antwort waehlen und einreichen (wie ein Tippen).</summary>
    public void ErsteOptionWaehlenUndEinreichen()
    {
        if (_zeilen.Count > 0)
        {
            _zeilen[0].Wahl.ButtonPressed = true;
        }
        Einreichen();
    }

    /// <summary>Nur Bilder: ganz nach unten rollen (Antworten und Knoepfe im Bild).</summary>
    public void NachUnten() => ScrollVertical = (int)GetVScrollBar().MaxValue;
}
