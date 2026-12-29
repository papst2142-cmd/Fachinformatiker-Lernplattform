using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn): Seiten AP1-Szenarien, AP2-Szenarien und Testprojekt wie Views/SzenarioSeite der App. Liste links, rechts
/// Aufgabe, eigene Loesung (nur Szenarien, nur fuer die Sitzung), Musterloesung bzw. Loesungsansaetze zum Aufdecken mit "Gewusst"/
/// "Nicht gewusst". Ablauf und Speichern unveraendert in <see cref="Szenarioablauf"/> (Core). Ab <see cref="LernRahmen.BreitGrenze"/>
/// stehen Liste und Aufgabe nebeneinander (2 : 5, Liste mindestens so breit wie das laengste Titelwort), sonst untereinander.
/// Testprojekt: Knopf "Als Vorlage fürs Abschlussprojekt".
/// </summary>
internal sealed partial class SzenarioSeite : ScrollContainer, ISeiteGeladen
{
    private readonly Palette _p;
    private readonly string _quelle;
    private readonly Action<Lerninhalt>? _alsVorlage;
    private readonly Aufteilung _raster = new();
    private readonly VBoxContainer _detail = AppStil.Stapel(14);
    private readonly List<Action> _wartend = [];
    private readonly System.Diagnostics.Stopwatch _uhr = System.Diagnostics.Stopwatch.StartNew();
    private readonly Action _beimBeenden;
    private Szenarioablauf? _a;
    private ListenTeil _liste = null!;
    private Control _listenKarte = null!;
    private Label _statuszeile = null!;
    private LernText _titel = null!;
    private LernText _kopfzeile = null!;
    private TabellenText _aufgabe = null!;
    private TextEdit _eigene = null!;
    private TabellenText _loesung = null!;
    private Control _bewerten = null!;
    private Button _umschalten = null!;
    private bool _eigeneSetzen;

    public SzenarioSeite(Palette p, string quelle, Action<Lerninhalt>? alsVorlage = null)
    {
        (_p, _quelle, _alsVorlage) = (p, quelle, alsVorlage);
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var s in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + s, 16);
        }
        // die App legt die Scrollleiste (6) ueber den Inhalt, Godot stellt sie daneben: rechts 6 weniger Rand, solange Godot sie zeigt
        // (wie FragenLernen); so sind Liste und Aufgabe so breit wie in der App
        var leiste = GetVScrollBar();
        void RandRechts() => rand.AddThemeConstantOverride("margin_right", leiste.Visible ? 10 : 16);
        leiste.VisibilityChanged += RandRechts;
        RandRechts();
        _raster.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_raster);
        AddChild(rand);
        _raster.AddChild(AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, F("text_dim")));
        _beimBeenden = () => _a?.Speichern();
        Zustand.BeimBeenden += _beimBeenden;      // flush_inputs beim Beenden
        TreeExiting += () => _a?.Speichern();
        Resized += () => Aufteilen(Size.X);
        Geladen = LadenAsync();
    }

    /// <summary>Fertig aufgebaut (Lernstand gelesen, erster Eintrag gezeigt).</summary>
    public Task Geladen { get; }

    /// <summary>Zeit vom Bauen der Seite bis der erste Eintrag steht (Messwert).</summary>
    public double? InhaltMs { get; private set; }

    internal Szenarioablauf? Ablauf => _a;

    private bool Projekt => _quelle == Quellen.Projekt;

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>Vor dem Verwerfen der Seite (Neubau, Wechsel der Fachrichtung) speichern und abmelden.</summary>
    public void Abmelden()
    {
        _a?.Speichern();
        Zustand.BeimBeenden -= _beimBeenden;
    }

    public override void _ExitTree() => Zustand.BeimBeenden -= _beimBeenden;

    public override void _EnterTree()
    {
        Zustand.BeimBeenden -= _beimBeenden;
        Zustand.BeimBeenden += _beimBeenden;
    }

    private async Task LadenAsync()
    {
        try
        {
            var inhalte = await Zustand.Inhalte;
            if (inhalte is null)
            {
                return;
            }
            var eintraege = _quelle switch
            {
                Quellen.Ap1 => inhalte.Ap1Szenarien,
                Quellen.Ap2 => inhalte.Ap2Szenarien,
                _ => inhalte.Testprojekte,
            };
            var ablauf = eintraege.Count == 0 ? null : new Szenarioablauf(_quelle, eintraege, Zustand.BuchLesen, Zustand.Schreiber);
            if (ablauf is not null)
            {
                await Task.Run(() => ablauf.Stati());
            }
            var fertig = new TaskCompletionSource();
            Callable.From(() =>
            {
                try
                {
                    if (ablauf is null)
                    {
                        // Phase 9 W2: FIAE, FIDP und FIDV haben hier (noch) keine eigenen Aufgaben
                        Leeren();
                        _raster.AddChild(AppStil.Karte(FortschrittSeite.Stapel(6, KartenTitel(ListenTitel),
                            new LernText(FachrichtungTexte.KeineAufgaben, AppStil.Normal, false, F("text_dim"))), _p));
                    }
                    else
                    {
                        _a = ablauf;
                        Aufbauen(ablauf);
                        ablauf.NachSpeichern += AbgleichDienst.NachDemLernen;     // notify_progress: bald abgleichen
                        Laden(0, sprung: false);
                        foreach (var schritt in _wartend)
                        {
                            schritt();
                        }
                        _wartend.Clear();
                    }
                    InhaltMs = _uhr.Elapsed.TotalMilliseconds;
                }
                catch (Exception fehler)
                {
                    Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                }
                fertig.SetResult();
            }).CallDeferred();
            await fertig.Task;
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private string ListenTitel => _quelle switch { Quellen.Ap1 => SzenarienTexte.Ap1Titel, Quellen.Ap2 => SzenarienTexte.Ap2Titel, _ => TestprojektTexte.ListeTitel };

    private void Leeren()
    {
        foreach (var kind in _raster.GetChildren())
        {
            _raster.RemoveChild(kind);
            kind.QueueFree();
        }
    }

    private void Mit(Action schritt)
    {
        if (_a is not null)
        {
            schritt();
        }
        else
        {
            _wartend.Add(schritt);
        }
    }

    /// <summary>load_scenario/load_project von aussen (Suchtreffer, Notizblock): gespeicherte Position (Nummer - 1).</summary>
    public void Oeffnen(int gespeichert) => Mit(() =>
    {
        if (_a!.Position(gespeichert) is var position and >= 0)
        {
            Laden(position);
        }
    });

    /// <summary>„Üben“ eines Pruefungsteils: nur die Szenarien dieses Teils zeigen und das erste laden.</summary>
    public void NurTeil(IReadOnlyList<Lerninhalt> eintraege, string name) => Mit(() =>
    {
        var positionen = eintraege.Select(e => _a!.Position((int)(e.Nummer - 1))).Where(p => p >= 0).Distinct().Order().ToList();
        if (positionen.Count == 0)
        {
            return;
        }
        _liste.Nur(positionen, name);
        Laden(positionen[0]);
    });

    /// <summary>Einschraenkung auf einen Teil aufheben (Suche, Notizblock zeigen die ganze Liste dieser Quelle).</summary>
    public void AlleZeigen() => Mit(() => _liste.Nur(null, null));

    /// <summary>Suchtreffer: das erste Szenario mit gleichem Titel (open_search_hit).</summary>
    public void Springen(string titel) => Mit(() =>
    {
        for (var i = 0; i < _a!.Eintraege.Count; i++)
        {
            if (_a.Eintraege[i].Titel == titel)
            {
                Laden(i);
                return;
            }
        }
    });

    /// <summary>on_show: der Lernstand kann sich (Abgleich, andere Seite) geaendert haben.</summary>
    public void Gezeigt()
    {
        if (_a is { } a)
        {
            a.NeuLesen();
            _liste.Neu(seiteBehalten: true);
            StatusZeigen();
        }
    }

    private Label KartenTitel(string text) => AppStil.Text(text, AppStil.Mittel, true, F("text"));

    private void Aufbauen(Szenarioablauf a)
    {
        Leeren();
        var anzahl = a.Eintraege.Count;
        var listenKopf = FortschrittSeite.Stapel(2, KartenTitel(ListenTitel),
            AppStil.Text(Projekt ? Beschriftungen.Einsetzen(TestprojektTexte.AnzahlAuftraege, Core.Dashboard.DashboardTexte.DeInt(anzahl))
                : Beschriftungen.Einsetzen(SzenarienTexte.AnzahlAufgaben, anzahl), AppStil.Klein, false, F("muted")));
        _liste = Projekt
            ? new ListenTeil(_p, a.Eintraege, "schwierigkeit", SzenarienTexte.Schwierigkeit, true, SzenarienTexte.Kundenauftraegen,
                TestprojektTexte.Unterzeile, a.Stati, p => Laden(p))
            : new ListenTeil(_p, a.Eintraege, "theme", SzenarienTexte.Thema, false, SzenarienTexte.Aufgaben,
                e => e.Text("theme") ?? "", a.Stati, p => Laden(p));
        _listenKarte = AppStil.Karte(FortschrittSeite.Stapel(10, listenKopf, _liste), _p);
        _liste.Neu();
        _statuszeile = AppStil.Text("", AppStil.Klein, true, F("muted"));
        // halbfett der App steht in Godot fett (Abweichungsliste)
        _titel = new LernText("", AppStil.Gross, true, F("text")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        // Sammelliste 177: Tabellen in fester Zeichenbreite, schmal seitlich rollbar
        _aufgabe = new TabellenText(_p, "", AppStil.Normal, false, "text_soft");
        _loesung = new TabellenText(_p, "", AppStil.Normal, false, "text_soft");
        foreach (var kind in _detail.GetChildren())
        {
            _detail.RemoveChild(kind);
            kind.QueueFree();
        }
        if (Projekt)
        {
            _kopfzeile = new LernText("", AppStil.Klein, false, F("muted")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _detail.AddChild(FortschrittSeite.Stapel(2, _titel, _kopfzeile, _statuszeile));
            _detail.AddChild(AppStil.Karte(FortschrittSeite.Stapel(8, KartenTitel(TestprojektTexte.Kundenauftrag), _aufgabe), _p));
        }
        else
        {
            _detail.AddChild(AppStil.Karte(FortschrittSeite.Stapel(8, KartenTitel(SzenarienTexte.Aufgabenstellung), _statuszeile, _titel, _aufgabe), _p));
            _eigene = LernTeile.Eingabe(_p, SzenarienTexte.DeineLoesung, 96);
            _eigene.TextChanged += () =>
            {
                if (!_eigeneSetzen && _a is { } ablauf)
                {
                    ablauf.EigeneLoesungSetzen(ablauf.Index, _eigene.Text);
                }
            };
            var unter = new LernText(SzenarienTexte.DeineLoesungUnter, AppStil.Klein, false, F("muted")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var hinweis = new LernText(SzenarienTexte.DeineLoesungHinweis, AppStil.Klein, false, F("text_dim")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _detail.AddChild(AppStil.Karte(FortschrittSeite.Stapel(6, KartenTitel(SzenarienTexte.DeineLoesung), unter, hinweis, _eigene), _p));
        }
        var gewusst = LernTeile.Knopf(KartenTexte.Gewusst, true, _p);
        gewusst.Pressed += () => Bewerten(true);
        var nichtGewusst = LernTeile.Knopf(KartenTexte.NichtGewusst, false, _p);
        nichtGewusst.Pressed += () => Bewerten(false);
        var wusstest = AppStil.Text(KartenTexte.Wusstest, AppStil.Normal, false, F("text_dim"));
        wusstest.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var bewerten = AppStil.Umbruch();
        bewerten.AddChild(wusstest);
        bewerten.AddChild(gewusst);
        bewerten.AddChild(nichtGewusst);
        _bewerten = FortschrittSeite.Abstand(bewerten, 12);
        _bewerten.Visible = false;
        _detail.AddChild(AppStil.Karte(FortschrittSeite.Stapel(8, KartenTitel(Projekt ? TestprojektTexte.Loesungsansaetze : SzenarienTexte.Musterloesung),
            _loesung, _bewerten), _p));
        _umschalten = LernTeile.Knopf(Projekt ? TestprojektTexte.Anzeigen : SzenarienTexte.Anzeigen, true, _p);
        _umschalten.Pressed += Umschalten;
        var naechstes = LernTeile.Knopf(Projekt ? TestprojektTexte.Naechstes : SzenarienTexte.Naechstes, false, _p);
        naechstes.Pressed += () => Laden(_liste.NaechsteNach(a.Index));
        var knoepfe = AppStil.Umbruch();
        knoepfe.AddChild(_umschalten);
        knoepfe.AddChild(naechstes);
        if (Projekt && _alsVorlage is { } alsVorlage)
        {
            var vorlage = LernTeile.Knopf(ProjektTexte.AlsVorlage, false, _p);
            vorlage.Pressed += () => alsVorlage(a.Eintrag);
            knoepfe.AddChild(vorlage);
        }
        _detail.AddChild(knoepfe);
        _detail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _raster.Setzen(_listenKarte, _detail);
        _laengstes = null;
        Aufteilen(Size.X);
    }

    private (float Faktor, float Breite)? _laengstes;

    /// <summary>Trennzeichen der App (LernText.Leerraum): Leerzeichen, geschuetztes Leerzeichen, Zeilenende, Tab.</summary>
    private static readonly char[] Leerraum = [' ', '\u00A0', '\n', '\r', '\t'];

    /// <summary>
    /// Breit: Liste und Aufgabe nebeneinander (2 : 5), die Liste mindestens so breit, dass das laengste Wort eines Titels (halbfett, 14
    /// wie die App) ganz bleibt. Reicht dafuer weniger als die Haelfte der Breite nicht oder ist das Fenster schmaler als
    /// <see cref="LernRahmen.BreitGrenze"/>, stehen beide untereinander.
    /// </summary>
    private void Aufteilen(float breite)
    {
        if (breite <= 0 || _a is not { } a)
        {
            return;
        }
        if (_laengstes is not { } l || !Mathf.IsEqualApprox(l.Faktor, (float)AppStil.Faktor))
        {
            var schrift = AppStil.Schrift(AppStil.Normal, true);
            // Trennzeichen wie LernText.LaengstesWort der App: auch das geschuetzte Leerzeichen nach der Nummer ("19.\u00A0Zwei-...")
            var woerter = a.Eintraege.Select((e, i) => SzenarienTexte.Eintrag(i, e.Titel ?? "", true))
                .SelectMany(t => t.Split(Leerraum, StringSplitOptions.RemoveEmptyEntries)).Distinct(StringComparer.Ordinal);
            _laengstes = l = ((float)AppStil.Faktor, woerter.Select(w => schrift.GetStringSize(w, HorizontalAlignment.Left, -1, AppStil.Normal).X).DefaultIfEmpty(0).Max());
        }
        // Rand der Seite, Karte, Zeile und Farbstreifen
        var noetig = l.Breite + 2 * 16 + 2 * 16 + 2 * 11 + 14 + 8;
        var inhalt = breite - 32;
        var listenBreite = Math.Max(inhalt * 2 / 7, noetig);
        var breit = breite >= LernRahmen.BreitGrenze && listenBreite <= inhalt / 2;
        _raster.Breit(breit, listenBreite);
    }

    /// <summary>load_scenario / load_project: offene Aufdeckung speichern, Eintrag zeigen, Loesung ausgeblendet.</summary>
    private void Laden(int position, bool sprung = true)
    {
        if (_a is not { } a)
        {
            return;
        }
        a.Laden(position);
        var eintrag = a.Eintrag;
        _bewerten.Visible = false;
        _titel.Neu(eintrag.Titel ?? "");
        if (Projekt)
        {
            _kopfzeile.Neu(TestprojektTexte.Kopfzeile(eintrag));
            _aufgabe.Text = TestprojektTexte.Aufgabe(eintrag);
            _loesung.Text = TestprojektTexte.NochAusgeblendet;
            _umschalten.Text = TestprojektTexte.Anzeigen;
        }
        else
        {
            _aufgabe.Text = eintrag.Text("text") ?? "";
            _loesung.Text = SzenarienTexte.NochAusgeblendet;
            _umschalten.Text = SzenarienTexte.Anzeigen;
            _eigeneSetzen = true;
            _eigene.Text = a.EigeneLoesung(position);
            _eigeneSetzen = false;
        }
        _umschalten.AccessibilityName = _umschalten.Text;
        _liste.Neu(seiteBehalten: true);
        _liste.Zeigen(position);
        StatusZeigen();
        if (sprung && !_raster.IstBreit)
        {
            // am Handy (untereinander) rueckt die Aufgabe ins Bild
            Callable.From(() => ScrollVertical = (int)_detail.Position.Y).CallDeferred();
        }
    }

    /// <summary>toggle_solution / toggle_hints.</summary>
    private void Umschalten()
    {
        if (_a is not { } a)
        {
            return;
        }
        a.Umschalten();
        if (a.Sichtbar)
        {
            _loesung.Text = Projekt ? TestprojektTexte.Hinweise(a.Eintrag) : a.Eintrag.Text("solution") ?? "";
            _umschalten.Text = Projekt ? TestprojektTexte.Ausblenden : SzenarienTexte.Ausblenden;
        }
        else
        {
            _loesung.Text = Projekt ? TestprojektTexte.Ausgeblendet : SzenarienTexte.Ausgeblendet;
            _umschalten.Text = Projekt ? TestprojektTexte.Anzeigen : SzenarienTexte.Anzeigen;
        }
        _umschalten.AccessibilityName = _umschalten.Text;
        _bewerten.Visible = a.Offen is not null;
    }

    /// <summary>rate: Selbsteinschaetzung, danach Liste und Status neu.</summary>
    private void Bewerten(bool richtig)
    {
        if (_a is not { } a)
        {
            return;
        }
        _bewerten.Visible = false;
        a.Bewerten(richtig);
        _liste.Neu(seiteBehalten: true);
        StatusZeigen();
    }

    private void StatusZeigen()
    {
        if (_a is not { } a)
        {
            return;
        }
        var (text, farbe) = a.StatusZeile;
        _statuszeile.Text = text;
        _statuszeile.AddThemeColorOverride("font_color", LernTeile.Farbe(_p, farbe));
    }

    /// <summary>
    /// Proben und Bilder (wie der Start ohne Bedienung der App): 0 = laengster Titel mit aufgedeckter Loesung und "Wusstest du es?"
    /// (ohne zu speichern), 1 = letzte Seite der Liste, -1 = zurueck auf den ersten Eintrag.
    /// </summary>
    internal void Probe(int art)
    {
        if (_a is not { } a)
        {
            return;
        }
        if (art < 0)
        {
            Laden(0, sprung: false);
            return;
        }
        if (art == 1)
        {
            _liste.Blaettern(1000);
            return;
        }
        var lang = Enumerable.Range(0, a.Eintraege.Count).MaxBy(i => (a.Eintraege[i].Titel ?? "").Length + (a.Eintraege[i].Text("solution") ?? "").Length / 50);
        Laden(lang, sprung: false);
        _loesung.Text = Projekt ? TestprojektTexte.Hinweise(a.Eintrag) : a.Eintrag.Text("solution") ?? "";
        _umschalten.Text = Projekt ? TestprojektTexte.Ausblenden : SzenarienTexte.Ausblenden;
        _bewerten.Visible = true;
    }

    /// <summary>
    /// Raster der App: breit zwei Spalten (Liste fest <c>listenBreite</c> mit Rand rechts 8, Aufgabe Rest mit Rand links 8, oben
    /// buendig), sonst untereinander (Liste, 14 Abstand, Aufgabe).
    /// </summary>
    private sealed partial class Aufteilung : Container
    {
        private Control? _liste;
        private Control? _detail;
        private bool _breit;
        private float _listenBreite;

        public bool IstBreit => _breit;

        public void Setzen(Control liste, Control detail)
        {
            (_liste, _detail) = (liste, detail);
            AddChild(liste);
            AddChild(detail);
            QueueSort();
        }

        public void Breit(bool breit, float listenBreite)
        {
            if (_breit == breit && (!breit || Mathf.Abs(listenBreite - _listenBreite) < 1))
            {
                return;
            }
            (_breit, _listenBreite) = (breit, listenBreite);
            UpdateMinimumSize();
            QueueSort();
        }

        public override Vector2 _GetMinimumSize()
        {
            if (_liste is null || _detail is null)
            {
                return GetChildren().OfType<Control>().Select(c => c.GetCombinedMinimumSize()).Aggregate(Vector2.Zero, (a, b) => new Vector2(Mathf.Max(a.X, b.X), a.Y + b.Y));
            }
            var l = _liste.GetCombinedMinimumSize();
            var d = _detail.GetCombinedMinimumSize();
            return _breit ? new Vector2(0, Mathf.Max(l.Y, d.Y)) : new Vector2(0, l.Y + 14 + d.Y);
        }

        public override void _Notification(int what)
        {
            if (what != NotificationSortChildren)
            {
                return;
            }
            if (_liste is null || _detail is null)
            {
                foreach (var c in GetChildren().OfType<Control>())
                {
                    FitChildInRect(c, new Rect2(0, 0, Size.X, c.GetCombinedMinimumSize().Y));
                }
                return;
            }
            if (_breit)
            {
                // die Seite hat 16 Rand: die Spalte der App (listenBreite) zaehlt ab dem Inhalt
                FitChildInRect(_liste, new Rect2(0, 0, _listenBreite - 8, _liste.GetCombinedMinimumSize().Y));
                FitChildInRect(_detail, new Rect2(_listenBreite + 8, 0, Size.X - _listenBreite - 8, _detail.GetCombinedMinimumSize().Y));
            }
            else
            {
                var h = _liste.GetCombinedMinimumSize().Y;
                FitChildInRect(_liste, new Rect2(0, 0, Size.X, h));
                FitChildInRect(_detail, new Rect2(0, h + 14, Size.X, _detail.GetCombinedMinimumSize().Y));
            }
            UpdateMinimumSize();
        }
    }
}
