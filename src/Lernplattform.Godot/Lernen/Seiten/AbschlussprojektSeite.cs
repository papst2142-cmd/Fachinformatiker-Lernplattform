using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Projekt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn): Seite "Abschlussprojekt" wie die App-Datei AbschlussprojektSeite. Kopfzeile mit Auswahl, "Neues Projekt",
/// "Löschen", "Als PDF", "Als Text" (bricht um), darunter 6 Reiter als Pillen. Ein Reiter wird beim ersten Oeffnen gebaut und danach
/// wiederverwendet; ein neuer Reiter beginnt oben. Ablauf, Speichern, PDF und Text unveraendert im Core (<see cref="ProjektAblauf"/>):
/// 800 ms nach dem letzten Tastendruck, beim Verlassen eines Feldes, Reiterwechsel, Projektwahl, Seite verlassen und Beenden.
/// </summary>
internal sealed partial class AbschlussprojektSeite : ScrollContainer, ISeiteGeladen
{
    private static readonly bool Handy = OperatingSystem.IsAndroid();

    private readonly Palette _p;
    private readonly VBoxContainer _seite = AppStil.Stapel(14);
    private readonly MarginContainer _bereich = new();
    private readonly Dictionary<string, Control> _reiter = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Action> _auffrischen = new(StringComparer.Ordinal);
    private readonly Godot.Timer _takt = new() { OneShot = true };
    private readonly ProjektAblauf _a;
    private readonly Action _beimSpeichern;
    private Action? _vorlagenFuellen;
    private OptionButton _projekte = null!;
    private PillenReihe _pillen = null!;
    private List<string> _kennungen = [];
    private bool _setzen;
    private int _gebautMit;
    private bool _exportLaeuft;

    public AbschlussprojektSeite(Palette p)
    {
        _p = p;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        _a = new ProjektAblauf(() => Zustand.Schreiber, () => Zustand.Einstellungen.Laden(), Zustand.Aendere, Zustand.FachfragenSicht,
            () => Core.Daten.Abgleich.Eingerichtet(Zustand.Einstellungen.Laden()));
        _a.NachSpeichern += AbgleichDienst.NachDemLernen;
        _a.NeuGeladen += Neuaufbau;
        _a.Geaendert += Auffrischen;
        _a.MenueGeaendert += MenueFuellen;
        _a.FragenNeu += () =>
        {
            // _set_category: Reiter "Fachgespräch" neu bauen
            if (_reiter.Remove("fachgespraech", out var alt))
            {
                if (alt.GetParent() == _bereich)
                {
                    _bereich.RemoveChild(alt);
                }
                alt.QueueFree();
            }
            _auffrischen.Remove("fachgespraech");
        };
        _takt.Timeout += Takt;
        AddChild(_takt);
        _beimSpeichern = Speichern;
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var s in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + s, 16);
        }
        // die App legt die Scrollleiste ueber den Inhalt, Godot stellt sie daneben: rechts 6 weniger Rand, solange sie zu sehen ist
        var leiste = GetVScrollBar();
        void RandRechts() => rand.AddThemeConstantOverride("margin_right", leiste.Visible ? 10 : 16);
        leiste.VisibilityChanged += RandRechts;
        RandRechts();
        _seite.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _seite.AddChild(Kopfzeile());
        _pillen = new PillenReihe(p, Abschlussprojekt.Reiter, _a.Reiter, ReiterZeigen);
        // die Pillen der App haben unten 8 Rand, der Stapel darunter 14 Abstand
        _seite.AddChild(_pillen);
        _bereich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _seite.AddChild(_bereich);
        rand.AddChild(_seite);
        AddChild(rand);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        _a.Laden();
        LadenMs = uhr.Elapsed.TotalMilliseconds;
    }

    /// <summary>Das Projekt laedt im Konstruktor wie in der App; die Seite ist sofort fertig.</summary>
    public Task Geladen { get; } = Task.CompletedTask;

    internal ProjektAblauf Ablauf => _a;

    /// <summary>Zeit fuer das erste Laden des Projekts samt Reiter (Messwert).</summary>
    public double LadenMs { get; }

    private Color F(string n) => AppStil.F(_p, n);

    public override void _EnterTree()
    {
        Zustand.BeiEingabenSpeichern -= _beimSpeichern;
        Zustand.BeiEingabenSpeichern += _beimSpeichern;
        Zustand.BeimBeenden -= _beimSpeichern;
        Zustand.BeimBeenden += _beimSpeichern;
    }

    public override void _ExitTree()
    {
        // Seite verlassen: offene Eingaben speichern wie MainView.Zeige der App
        Speichern();
        Zustand.BeiEingabenSpeichern -= _beimSpeichern;
        Zustand.BeimBeenden -= _beimSpeichern;
    }

    /// <summary>Phase 9 W2: nach dem Wechsel der Sicht die Vorlagen (Testprojekte) neu fuellen, sobald die Inhalte fertig sind.</summary>
    public void SichtNeu() => _ = Zustand.Inhalte.ContinueWith(_ => Callable.From(() => _vorlagenFuellen?.Invoke()).CallDeferred(), TaskScheduler.Default);

    // -- Aufbau ---------------------------------------------------------------------------------

    private Control Kopfzeile()
    {
        _projekte = LernTeile.Themenliste(_p, ProjektTexte.Projekt);
        _projekte.ItemSelected += i =>
        {
            if (!_setzen && i >= 0 && i < _kennungen.Count)
            {
                _a.Waehlen(_kennungen[(int)i]);
            }
        };
        var beschriftung = AppStil.Text(ProjektTexte.Projekt, AppStil.Klein, false, F("text_dim"));
        beschriftung.AutowrapMode = TextServer.AutowrapMode.Off;
        // App: Rand rechts 10 (die Reihe gibt 8)
        var mitRand = new MarginContainer();
        mitRand.AddThemeConstantOverride("margin_right", 2);
        mitRand.AddChild(beschriftung);
        var neu = LernTeile.Knopf(ProjektTexte.NeuesProjekt, false, _p);
        neu.Pressed += () => _a.NeuesProjekt();
        var loeschen = LernTeile.Knopf(ProjektTexte.Loeschen, false, _p);
        loeschen.Pressed += async () => await LoeschenAsync();
        var pdf = LernTeile.Knopf(ProjektTexte.AlsPdf, true, _p);
        pdf.Pressed += async () => await ExportAsync("pdf");
        var text = LernTeile.Knopf(ProjektTexte.AlsText, false, _p);
        text.Pressed += async () => await ExportAsync("txt");
        // WrapPanel der App: die ComboBox bekommt ihre Wunschbreite, hoechstens die Breite der Reihe
        var reihe = new WunschUmbruch();
        // App: die ComboBox steht oben in der Zeile, Beschriftung und Knoepfe (46 hoch) mittig
        foreach (var c in (Control[])[mitRand, _projekte, neu, loeschen, pdf, text])
        {
            c.SizeFlagsVertical = c == _projekte ? SizeFlags.ShrinkBegin : SizeFlags.ShrinkCenter;
            reihe.AddChild(c);
        }
        BreiteDerAuswahl();
        // die Knoepfe der App haben unten 8 Rand, auch in der letzten Zeile
        return Rand(reihe, unten: 8);
    }

    /// <summary>ComboBox der App: so breit wie der gewaehlte Eintrag, mindestens 220, hoechstens 420.</summary>
    private void BreiteDerAuswahl() => AuswahlBreite(_projekte, 220, 420);

    /// <summary>
    /// ComboBox der App: so breit wie der gewaehlte Eintrag (Innenabstand 11, Pfeil mit Rand), zwischen min und max, hoechstens aber die
    /// Breite der Reihe (<see cref="WunschUmbruch"/> liest die Wunschbreite aus der Meta "wunsch"; fest ist nur min).
    /// </summary>
    private static void AuswahlBreite(OptionButton liste, float min, float max)
    {
        liste.FitToLongestItem = false;
        liste.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var schrift = AppStil.Schrift(AppStil.G(AppStil.Normal), false);
        var text = liste.Selected >= 0 ? liste.GetItemText(liste.Selected) : "";
        var b = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, AppStil.G(AppStil.Normal)).X + 11 + 12 + 12 + 12 + 2;
        liste.CustomMinimumSize = new Vector2(min, 32);
        liste.SetMeta("wunsch", Mathf.Clamp(Mathf.Ceil(b), min, max));
        (liste.GetParent() as Container)?.QueueSort();
    }

    /// <summary>_load_project: Reiter abbauen, Auswahl neu, gezeigten Reiter neu bauen.</summary>
    private void Neuaufbau()
    {
        _takt.Stop();
        foreach (var r in _reiter.Values)
        {
            if (r.GetParent() == _bereich)
            {
                _bereich.RemoveChild(r);
            }
            r.QueueFree();
        }
        _reiter.Clear();
        _auffrischen.Clear();
        _gebautMit = _a.MaxStunden;
        MenueFuellen();
        ReiterZeigen(_a.Reiter, wechseln: false);
    }

    private void MenueFuellen()
    {
        var menue = _a.Menue();
        _setzen = true;
        _kennungen = [.. menue.Select(m => m.Kennung)];
        _projekte.Clear();
        foreach (var (_, titel) in menue)
        {
            _projekte.AddItem(titel);
        }
        _projekte.Selected = _a.Projekt is { } p ? _kennungen.IndexOf(p) : -1;
        BreiteDerAuswahl();
        _setzen = false;
    }

    /// <summary>_on_tab: erst speichern, Reiter bauen oder wiederverwenden, nach oben, Werte auffrischen.</summary>
    private void ReiterZeigen(string reiter) => ReiterZeigen(reiter, wechseln: true);

    private void ReiterZeigen(string reiter, bool wechseln)
    {
        if (wechseln)
        {
            _a.ReiterWechseln(reiter);
        }
        if (!_reiter.TryGetValue(reiter, out var inhalt))
        {
            inhalt = _reiter[reiter] = reiter switch
            {
                "uebersicht" => Uebersicht(),
                "antrag" => Antrag(),
                "zeitplan" => Zeitplan(),
                "kosten" => Kosten(),
                "doku" => Doku(),
                _ => Fachgespraech(),
            };
        }
        foreach (var alt in _bereich.GetChildren())
        {
            _bereich.RemoveChild(alt);
        }
        _bereich.AddChild(inhalt);
        _pillen.Waehle(reiter);
        ScrollVertical = 0;
        Auffrischen();
    }

    private void Auffrischen()
    {
        foreach (var auffrischen in _auffrischen.Values.ToList())
        {
            auffrischen();
        }
    }

    private PanelContainer Karte(string titel, string? untertitel, Control inhalt) => LernTeile.KopfKarte(_p, titel, untertitel, inhalt);

    private Label Hinweis(string text) => AppStil.Text(text, AppStil.Klein, false, F("muted"));

    /// <summary>_entry: einzeiliges Feld (ganze Breite oder fest <paramref name="breite"/>); speichert 800 ms nach dem Tippen und beim Verlassen.</summary>
    private LineEdit Feld(string feld, string vorgabe = "", int? breite = null, string? name = null)
    {
        var box = LernTeile.Feld(_p, "", breite ?? 0, breite ?? 0);
        box.Text = _a.Startwert(feld, vorgabe);
        box.PlaceholderText = "";
        box.AccessibilityName = name ?? "";
        box.SizeFlagsHorizontal = breite is null ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
        if (breite is { } b)
        {
            box.CustomMinimumSize = new Vector2(b, 32);
        }
        _a.Eingabe(feld, () => box.Text, false);
        box.TextChanged += _ =>
        {
            if (breite is { } b2)
            {
                box.CustomMinimumSize = new Vector2(b2, 32);
            }
            Getippt(feld);
        };
        box.FocusExited += Speichern;
        return box;
    }

    /// <summary>_textarea: mehrzeilig, waechst mit (min bis max Zeilen, dann Rollbalken).</summary>
    private TextEdit Textfeld(string feld, string name, int min = 3, int max = 14)
    {
        var zeile = AppStil.Normal * AppStil.Faktor * 1.45;
        var box = PruefTeile.Mitwachsend(_p, name, _a.Startwert(feld), (float)(min * zeile + 12), (float)(max * zeile + 12));
        _a.Eingabe(feld, () => box.Text, true);
        box.TextChanged += () => Getippt(feld);
        box.FocusExited += Speichern;
        return box;
    }

    private void Getippt(string feld)
    {
        _a.Getippt(feld);
        _takt.Stop();
        _takt.Start(Abschlussprojekt.SpeicherVerzug / 1000.0);
    }

    private void Takt()
    {
        _takt.Stop();
        if (!_a.Takt() && _a.Frist is { } frist)
        {
            _takt.Start(Math.Max(0.001, (frist - DateTimeOffset.UtcNow).TotalSeconds));
        }
    }

    /// <summary>_flush von aussen (Seite verlassen, Beenden, Hintergrund, vor Sicherung und Uebernahme).</summary>
    public void Speichern()
    {
        _takt.Stop();
        _a.Speichern();
    }

    /// <summary>_form_row: Beschriftung links (340), Feld daneben; schmal steht das Feld darunter.</summary>
    private Formzeile Zeile(string beschriftung, Control feld)
    {
        var z = new Formzeile(340, 140) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        z.AddChild(AppStil.Text(beschriftung, AppStil.Klein, false, F("text_dim")));
        z.AddChild(feld);
        return z;
    }

    private VBoxContainer Checkliste(IEnumerable<(string Schluessel, string Text)> punkte)
    {
        var liste = AppStil.Stapel(4);
        foreach (var (schluessel, text) in punkte)
        {
            var haken = PruefTeile.Haken(_p, text, AppStil.Klein, "text_soft", Abschlussprojekt.Abgehakt(_a.Felder, schluessel));
            haken.Toggled += an => _a.Haken(schluessel, an);
            liste.AddChild(haken);
        }
        return liste;
    }

    private static VBoxContainer Stapel(int abstand, params Control[] kinder)
    {
        var s = AppStil.Stapel(abstand);
        foreach (var k in kinder)
        {
            s.AddChild(k);
        }
        return s;
    }

    /// <summary>Margin der App (links, oben, rechts, unten) um ein Element.</summary>
    private static MarginContainer Rand(Control c, int links = 0, int oben = 0, int rechts = 0, int unten = 0)
    {
        var m = new MarginContainer { SizeFlagsHorizontal = c.SizeFlagsHorizontal, SizeFlagsVertical = c.SizeFlagsVertical };
        m.AddThemeConstantOverride("margin_left", links);
        m.AddThemeConstantOverride("margin_top", oben);
        m.AddThemeConstantOverride("margin_right", rechts);
        m.AddThemeConstantOverride("margin_bottom", unten);
        m.AddChild(c);
        return m;
    }

    // -- Reiter --------------------------------------------------------------------------------

    private Control Uebersicht()
    {
        var eckdaten = AppStil.Stapel(8);
        foreach (var (feld, name) in Abschlussprojekt.Uebersicht)
        {
            eckdaten.AddChild(Zeile(name, Feld(feld, name: name)));
        }
        // wie die ComboBox der App: so breit wie der gewaehlte Eintrag (mindestens 260), hoechstens der Platz (Begrenzer); Godots
        // fit_to_longest_item machte sie so breit wie der laengste Fachbereich und schob die Seite bei 384 riesig ueber den Rand
        var fachbereich = LernTeile.Themenliste(_p, ProjektTexte.Fachbereich, begrenzt: true);
        var werte = Fachbereiche.Alle.Prepend(ProjektTexte.KeinFachbereich).ToList();
        foreach (var w in werte)
        {
            fachbereich.AddItem(w);
        }
        fachbereich.Selected = Math.Max(0, werte.IndexOf(_a.Fachbereich));
        fachbereich.ItemSelected += i =>
        {
            if (i >= 0 && werte[(int)i] != _a.Fachbereich)
            {
                _a.FachbereichSetzen(werte[(int)i]);
            }
        };
        // die Auswahl ist mindestens 260 breit (Themenliste): reicht der Platz daneben nicht, steht sie darunter
        var fz = new Formzeile(340, 260) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        fz.AddChild(AppStil.Text(ProjektTexte.Fachbereich, AppStil.Klein, false, F("text_dim")));
        fz.AddChild(LernTeile.Begrenzt(fachbereich));
        eckdaten.AddChild(fz);

        var fortschritt = AppStil.Text("", AppStil.Normal, true, F("text"));
        var offen = Hinweis("");
        var stand = Stapel(8, fortschritt, Checkliste(Abschlussprojekt.ChecklisteUebersicht), offen);

        var note = Stapel(6, Hinweis(ProjektTexte.ProjektnoteHinweis),
            Zeile(ProjektTexte.ErwartetePunkte, Feld(Abschlussprojekt.SchaetzungFeld, breite: 90, name: ProjektTexte.ErwartetePunkte)));

        var vorlage = Stapel(8, Hinweis(ProjektTexte.VorlageHinweis));
        // WrapPanel der App: jede ComboBox so breit wie ihr gewaehlter Eintrag, hoechstens die Breite der Reihe (bei 384 riesig war
        // "Netzwerk & Protokolle" breiter als die Karte und schob die Seite ueber den Rand)
        var reihe = new WunschUmbruch();
        var bereich = LernTeile.Themenliste(_p, VorleseTexte.VorlageFachbereich);
        foreach (var f in Fachbereiche.Alle)
        {
            bereich.AddItem(f);
        }
        var auftrag = LernTeile.Themenliste(_p, VorleseTexte.VorlageTestprojekt);
        List<Lerninhalt> auswahl = [];
        void Fuellen()
        {
            var testprojekte = Zustand.Inhalte.IsCompletedSuccessfully ? Zustand.Inhalte.Result?.Testprojekte ?? [] : [];
            var gewaehlt = bereich.Selected >= 0 ? bereich.GetItemText(bereich.Selected) : null;
            auswahl = [.. testprojekte.Where(p => p.Fachbereich == gewaehlt)];
            auftrag.Clear();
            foreach (var p in auswahl)
            {
                auftrag.AddItem(p.Titel ?? "");
            }
            auftrag.Selected = auswahl.Count > 0 ? 0 : -1;
            AuswahlBreite(auftrag, 260, float.MaxValue);
        }
        bereich.ItemSelected += _ =>
        {
            AuswahlBreite(bereich, 260, float.MaxValue);
            Fuellen();
        };
        auftrag.ItemSelected += _ => AuswahlBreite(auftrag, 260, float.MaxValue);
        _vorlagenFuellen = Fuellen;
        bereich.Selected = 0;
        AuswahlBreite(bereich, 260, float.MaxValue);
        Fuellen();
        var uebernehmen = LernTeile.Knopf(ProjektTexte.Uebernehmen, false, _p);
        uebernehmen.Pressed += () =>
        {
            if (auftrag.Selected is >= 0 and var i && i < auswahl.Count)
            {
                Vorlage(auswahl[i]);
            }
        };
        foreach (var c in (Control[])[bereich, auftrag, uebernehmen])
        {
            c.SizeFlagsVertical = c == uebernehmen ? SizeFlags.ShrinkCenter : SizeFlags.ShrinkBegin;
            reihe.AddChild(c);
        }
        // Auswahl und Knopf der App mit Rand unten 8
        vorlage.AddChild(Rand(reihe, unten: 8));
        if (!Zustand.Inhalte.IsCompleted)
        {
            _ = Zustand.Inhalte.ContinueWith(_ => Callable.From(Fuellen).CallDeferred(), TaskScheduler.Default);
        }

        _auffrischen["uebersicht"] = () =>
        {
            fortschritt.Text = _a.ErledigtText();
            offen.Text = _a.AntragText();
        };
        return Stapel(14,
            Karte(ProjektTexte.Eckdaten, ProjektTexte.EckdatenUntertitel, eckdaten),
            Karte(ProjektTexte.Stand, ProjektTexte.StandUntertitel, stand),
            Karte(ProjektTexte.Projektnote, ProjektTexte.ProjektnoteUntertitel, note),
            Karte(ProjektTexte.Vorlage, ProjektTexte.VorlageUntertitel, vorlage));
    }

    private Control Antrag()
    {
        var felder = AppStil.Stapel(2);
        foreach (var f in Abschlussprojekt.Antrag)
        {
            felder.AddChild(Rand(AppStil.Text(f.Name, AppStil.Normal, true, F("text")), oben: 12, unten: 2));
            felder.AddChild(Hinweis(f.Zusatz));
            felder.AddChild(Textfeld(f.Schluessel, f.Name));
        }
        return Stapel(14,
            Karte(ProjektTexte.Antrag, ProjektTexte.AntragUntertitel, felder),
            Karte(ProjektTexte.AntragPruefen, null, Checkliste(Abschlussprojekt.ChecklisteAntrag(_a.MaxStunden))));
    }

    private Control Zeitplan()
    {
        var zeilen = AppStil.Stapel(8);
        foreach (var p in Abschlussprojekt.Phasen)
        {
            Control links;
            if (p.Schluessel.StartsWith("frei", StringComparison.Ordinal))
            {
                var u = AppStil.Umbruch(0, 0);
                var name = Feld("phase_name_" + p.Schluessel, breite: 300, name: ProjektTexte.Weitere);
                u.AddChild(name);
                var h = Hinweis(ProjektTexte.WeiterePhase);
                h.AutowrapMode = TextServer.AutowrapMode.Off;
                h.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                u.AddChild(Rand(h, links: 10));
                links = u;
            }
            else
            {
                links = AppStil.Text(p.Name, AppStil.Klein, false, F("text_dim"));
            }
            var z = new Formzeile(240, 70, rechts: true) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            z.AddChild(links);
            z.AddChild(Feld("phase_" + p.Schluessel, p.Vorgabe != 0 ? p.Vorgabe.ToString(System.Globalization.CultureInfo.InvariantCulture) : "",
                70, p.Name.Length > 0 ? p.Name : ProjektTexte.Weitere));
            zeilen.AddChild(z);
        }
        var summe = AppStil.Text("", AppStil.Normal, true, F("text"));
        var warnung = AppStil.Text("", AppStil.Klein, false, F("yellow"));
        zeilen.AddChild(Rand(summe, oben: 4));
        zeilen.AddChild(warnung);
        var karte = Karte(ProjektTexte.Zeitplanung, Beschriftungen.Einsetzen(ProjektTexte.ZeitplanUntertitel, _a.MaxStunden), zeilen);
        _auffrischen["zeitplan"] = () =>
        {
            var (text, rot) = _a.SummeText();
            summe.Text = text;
            summe.AddThemeColorOverride("font_color", F(rot ? "red" : "text"));
            warnung.Text = _a.WarnungenText();
            warnung.Visible = warnung.Text.Length > 0;
        };
        return karte;
    }

    /// <summary>Betragsfeld (100) mit Abstand und "€" in der Zeile der Sachkosten.</summary>
    private const int SachBetragBreite = 122;

    private Control Kosten()
    {
        var saetze = AppStil.Stapel(8);
        foreach (var f in Abschlussprojekt.Kostenfelder)
        {
            saetze.AddChild(Zeile(f.Name, Feld("kosten_" + f.Schluessel, f.Zusatz, 100, f.Name)));
        }
        // Bezeichnung 300 breit, Betrag daneben; reicht die Breite nicht (Handy, grosse Schrift), steht der Betrag darunter
        var kopf = new Formzeile(300, SachBetragBreite, abstand: 8) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        kopf.AddChild(AppStil.Text(ProjektTexte.Bezeichnung, AppStil.Klein, true, F("muted")));
        kopf.AddChild(AppStil.Text(ProjektTexte.Betrag, AppStil.Klein, true, F("muted")));
        var sach = Stapel(6, kopf);
        for (var n = 0; n < Abschlussprojekt.Sachkostenzeilen; n++)
        {
            var nummer = Beschriftungen.Einsetzen(ProjektTexte.Position, n + 1);
            var betrag = Feld("material_betrag_" + n, breite: 100, name: ProjektTexte.Betrag + " " + nummer);
            var zeile = new Formzeile(300, SachBetragBreite, abstand: 8) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            zeile.AddChild(Feld("material_name_" + n, name: ProjektTexte.Bezeichnung + " " + nummer));
            var rechts = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            rechts.AddThemeConstantOverride("separation", 0);
            rechts.AddChild(betrag);
            var euro = Hinweis(ProjektTexte.Euro);
            euro.AutowrapMode = TextServer.AutowrapMode.Off;
            rechts.AddChild(Rand(euro, links: 6));
            zeile.AddChild(rechts);
            sach.AddChild(zeile);
        }
        var ergebnis = AppStil.Text("", AppStil.Normal, false, F("text_soft"));
        _auffrischen["kosten"] = () => ergebnis.Text = _a.KostenText();
        return Stapel(14,
            Karte(ProjektTexte.Kostenrechnung, ProjektTexte.KostenUntertitel, saetze),
            Karte(ProjektTexte.Sachkosten, ProjektTexte.SachkostenUntertitel, sach),
            Karte(ProjektTexte.Ergebnis, null, ergebnis));
    }

    private Control Doku()
    {
        var inhalt = AppStil.Stapel(2);
        inhalt.AddChild(Zeile(ProjektTexte.Seitenvorgabe, Feld(Abschlussprojekt.SeitenFeld,
            Abschlussprojekt.SeitenVorgabe.ToString(System.Globalization.CultureInfo.InvariantCulture), 70, ProjektTexte.Seitenvorgabe)));
        var seiten = AppStil.Text("", AppStil.Normal, true, F("text"));
        inhalt.AddChild(Rand(seiten, oben: 8));
        inhalt.AddChild(Hinweis(Beschriftungen.Einsetzen(ProjektTexte.SeitenHinweis, Abschlussprojekt.ZeichenJeSeite)));
        foreach (var k in Abschlussprojekt.Kapitel)
        {
            inhalt.AddChild(Rand(AppStil.Text(k.Name, AppStil.Normal, true, F("text")), oben: 12, unten: 2));
            inhalt.AddChild(Hinweis(k.Zusatz));
            inhalt.AddChild(Textfeld("kapitel_" + k.Schluessel, k.Name, 4, 18));
        }
        _auffrischen["doku"] = () =>
        {
            var (text, rot) = _a.SeitenText();
            seiten.Text = text;
            seiten.AddThemeColorOverride("font_color", F(rot ? "red" : "text"));
        };
        return Karte(ProjektTexte.Dokumentation, ProjektTexte.DokuUntertitel, inhalt);
    }

    private Control Fachgespraech()
    {
        var praesentation = Karte(ProjektTexte.Praesentation, ProjektTexte.PraesentationUntertitel, Checkliste(Abschlussprojekt.ChecklistePraesentation));
        var stand = AppStil.Text("", AppStil.Klein, false, F("text_dim"));
        var frage = AppStil.Text("", AppStil.Mittel, true, F("text"));
        var status = AppStil.Text("", AppStil.Klein, true, F("muted"));
        var hinweis = AppStil.Text("", AppStil.Normal, false, F("text_soft"));
        var umschalten = LernTeile.Knopf(ProjektTexte.HinweisZeigen, true, _p);
        var weiter = LernTeile.Knopf(ProjektTexte.NaechsteFrage, false, _p);
        var gewusst = LernTeile.Knopf(ProjektTexte.Gewusst, true, _p);
        var nichtGewusst = LernTeile.Knopf(ProjektTexte.NichtGewusst, false, _p);
        var wusstest = AppStil.Text(ProjektTexte.WusstestDu, AppStil.Normal, false, F("text_dim"));
        wusstest.AutowrapMode = TextServer.AutowrapMode.Off;
        var bewerten = AppStil.Umbruch();
        // App: "Wusstest du es?" mit Rand rechts 12 (die Reihe gibt 8), mittig zu den Knoepfen
        foreach (var c in (Control[])[Rand(wusstest, rechts: 4), gewusst, nichtGewusst])
        {
            c.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            bewerten.AddChild(c);
        }
        var bewertenRand = Rand(bewerten, oben: 4, unten: 8);
        bewertenRand.Visible = false;
        var knoepfe = AppStil.Umbruch();
        knoepfe.AddChild(umschalten);
        knoepfe.AddChild(weiter);
        var anzahl = _a.AktuelleFragen().Count;
        var uebung = Karte(ProjektTexte.FachgespraechUeben, Beschriftungen.Einsetzen(ProjektTexte.FragenUntertitel, anzahl),
            Stapel(6, stand, Rand(frage, oben: 6), status, hinweis, Rand(knoepfe, oben: 6, unten: 8), bewertenRand));
        void Malen()
        {
            if (_a.AktuelleFrage() is not { } aktuell)
            {
                return;
            }
            frage.Text = aktuell.Frage.Frage;
            status.Text = aktuell.Bewertung switch { true => ProjektTexte.Gewusst, false => ProjektTexte.NichtGewusst, _ => ProjektTexte.NichtBewertet };
            status.AddThemeColorOverride("font_color", F(aktuell.Bewertung switch { true => "green", false => "red", _ => "muted" }));
            hinweis.Text = _a.HinweisOffen ? aktuell.Frage.Hinweis : "";
            hinweis.Visible = _a.HinweisOffen;
            umschalten.Text = _a.HinweisOffen ? ProjektTexte.HinweisAusblenden : ProjektTexte.HinweisZeigen;
            bewertenRand.Visible = _a.HinweisOffen;
            stand.Text = _a.FragenStand();
        }
        umschalten.Pressed += () =>
        {
            _a.HinweisUmschalten();
            Malen();
        };
        weiter.Pressed += () =>
        {
            _a.Weiter();
            Malen();
        };
        gewusst.Pressed += () =>
        {
            _a.Bewerten(true);
            Malen();
        };
        nichtGewusst.Pressed += () =>
        {
            _a.Bewerten(false);
            Malen();
        };
        if (anzahl > 0)
        {
            _auffrischen["fachgespraech"] = Malen;
        }
        return Stapel(14, praesentation, uebung);
    }

    // -- Aktionen ------------------------------------------------------------------------------

    private async Task LoeschenAsync()
    {
        var (titel, text) = _a.LoeschenFrage();
        if (await Dialoge.Zeigen(this, _p, titel, text, [TrainerTexte.Ja, TrainerTexte.Nein]) == 0)
        {
            _takt.Stop();
            _a.Loeschen();
        }
    }

    /// <summary>use_template (Reiter Übersicht oder Knopf auf der Seite Testprojekt).</summary>
    public void Vorlage(Lerninhalt testprojekt)
    {
        _takt.Stop();
        Kurzhinweis.Zeigen(this, _p, _a.Vorlage(testprojekt));
    }

    /// <summary>
    /// _export: speichern, Datei-Dialog (PC und Handy gleich), PDF oder Text (PC CRLF + BOM, Handy LF ohne BOM). Misslingt das Schreiben:
    /// Nr 28, Einzelheiten nur ins Fehlerprotokoll.
    /// </summary>
    private async Task ExportAsync(string endung)
    {
        if (_exportLaeuft)
        {
            return;               // Doppelklick: ein Dialog genuegt
        }
        _exportLaeuft = true;
        try
        {
            await ExportSchreibenAsync(endung);
        }
        finally
        {
            _exportLaeuft = false;
        }
    }

    private async Task ExportSchreibenAsync(string endung)
    {
        _takt.Stop();
        var vorschlag = _a.ExportName(endung);
        string? pfad;
        try
        {
            pfad = await DateiWahl.SpeichernAsync(this, ProjektTexte.DialogTitel, vorschlag,
                [endung == "pdf" ? "*.pdf;" + ProjektTexte.PdfTyp : "*.txt;" + ProjektTexte.TextTyp]);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            await Dialoge.Zeigen(this, _p, ProjektTexte.SpeichernFehlgeschlagen, ProjektTexte.DateiNichtGespeichert, [Dialoge.Ok]);
            return;
        }
        if (pfad is null)
        {
            return;
        }
        try
        {
            DateiWahl.Schreiben(pfad, _a.ExportDaten(endung, Handy, DateTime.Now));
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            await Dialoge.Zeigen(this, _p, ProjektTexte.SpeichernFehlgeschlagen, ProjektTexte.DateiNichtGespeichert, [Dialoge.Ok]);
            return;
        }
        Kurzhinweis.Zeigen(this, _p, Beschriftungen.Einsetzen(ProjektTexte.Gespeichert, Path.GetFileName(pfad)));
    }

    /// <summary>on_show (beim Zeigen und nach dem Abgleich): nachladen, wenn nichts offen ist.</summary>
    public void Gezeigt()
    {
        if (!_a.Zeigen() && _gebautMit != _a.MaxStunden)
        {
            Neuaufbau();          // andere Ausbildung: Stundentexte der Reiter neu
        }
    }

    /// <summary>Nur Proben: Reiter zeigen (mit Speichern davor wie ein Klick).</summary>
    internal void Probe(string reiter) => ReiterZeigen(reiter);

    /// <summary>Nur Proben: Hinweis der Frage zeigen bzw. schliessen (ohne zu bewerten).</summary>
    internal void ProbeHinweis(bool offen)
    {
        if (_a.HinweisOffen != offen)
        {
            _a.HinweisUmschalten();
        }
        Auffrischen();
    }
}
