using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Views;

namespace Lernplattform.Spiel;

/// <summary>
/// Phase 7, W4 (Weisung P7-9): Seite "Spiel" mit der begehbaren 3D-Stadt im Vollbild (W1 war die
/// Stichprobe). Die 3D-Flaeche fuellt die ganze Seite; Kopfzeile (Tag, Spielzeit, Bilder/s),
/// "Spiel verlassen", Ortsliste, Hinweiszeile mit Knoepfen und die Namensschilder der Orte liegen
/// als Ebenen darueber. Keine ScrollView umschliesst die Flaeche (sonst nimmt sie am Handy die
/// Gesten, Fehler aus der S24-Probe W1); nur die Ortsliste selbst scrollt. Ohne OpenGL nach
/// <see cref="GlWarten"/>: Hinweis und Ortsliste statt der Flaeche (Plan D3). Die Inhalte laden im
/// Hintergrund (Seite oeffnet sofort). Bis W6 ist der Spielstand nur im Arbeitsspeicher (eigene
/// Probe-Spielfigur), nichts wird gespeichert.
/// </summary>
public sealed partial class SpielSeite : Grid
{
    /// <summary>So lange wartet die Seite auf OpenGL, dann gilt "ohne Grafik".</summary>
    public static readonly TimeSpan GlWarten = TimeSpan.FromSeconds(4);

    internal const double Rand = 12;
    private const double OrtslisteBreite = 300;
    private const double UntenBreite = 720;

    private readonly Action _verlassen;
    private readonly TextBlock _kopfzeile;
    private readonly TextBlock _probeZeile;
    private readonly TextBlock _leistungZeile;

    /// <summary>Welle D2: Zeile der Leistungsanzeige (Start-Test).</summary>
    internal TextBlock LeistungZeile => _leistungZeile;
    private readonly TextBlock _zeile;
    private readonly ScrollViewer _zeileRolle;
    private readonly WrapPanel _knoepfe;
    // Phase 12 Welle 2: passen die Knoepfe auch mit gekuerztem Text nicht mehr ins Bild (riesige Schrift, niedriges
    // Fenster, viele Knoepfe), rollen sie in der Karte (Layoutpruefung: Knoepfe in einer Rolle erreicht man durch Rollen)
    private readonly ScrollViewer _knoepfeRolle;
    private readonly Border _unten;
    private readonly Border _kopf;
    private readonly Grid _mitte;
    private readonly Button _betreten;
    private readonly Button _zurStadt;
    private readonly Button _warten;
    private readonly Button _orteKnopf;
    private readonly Button _einrichten;
    private readonly WrapPanel _ortKnoepfe = new();

    /// <summary>Knoepfe des Ortes je Aktion (Start-Test, Welle A 0.81.0: Hinsetzen, Hinlegen, Aufstehen).</summary>
    public IReadOnlyDictionary<string, Button> OrtKnoepfe => _ortKnoepfeJeAktion;

    /// <summary>Sammelliste 382 (Start-Test): Knoepfe der Einrichten-Tafel nach Beschriftung (heute „Übernehmen“).</summary>
    internal Dictionary<string, Button> EinrichtenKnoepfe { get; } = [];

    /// <summary>Sammelliste 382 (Start-Test): Knopf „Einrichten“/„Fertig“.</summary>
    internal Button EinrichtenKnopf => _einrichten;

    private readonly Dictionary<string, Button> _ortKnoepfeJeAktion = new(StringComparer.Ordinal);
    // Phase 12 Welle 2: ohne 3D die Knoepfe der Moebel am Ort oben in der Ortsliste (sie rollt; unten in der Karte
    // passten sie bei grosser Schrift am Handy nicht mehr ins Bild)
    private readonly WrapPanel _ortAktionen = new() { IsVisible = false, Margin = new Thickness(0, 0, 0, 8) };
    private readonly StackPanel _einrichtenTafel = new() { Spacing = 6 };
    private string _tafelSchluessel = "";
    private readonly StackPanel _liste = new() { Spacing = 8 };
    private readonly Border _ortsliste;
    private readonly Border _ersatz;
    private readonly Border _flaecheRahmen;
    private readonly Canvas _schilder = new() { ClipToBounds = true };
    private readonly Border _ladeanzeige;
    private readonly Views.VerlaufRing _ladeRing;
    private readonly DispatcherTimer _ladeTakt;
    private readonly Dictionary<string, Button> _schildKnoepfe = [];
    private readonly Dictionary<Button, (double Schrift, Size Groesse)> _schildGroessen = [];
    private readonly DispatcherTimer _takt;
    private readonly long _gebaut = Stopwatch.GetTimestamp();
    private long _ersteMalAngehaengt;
    private long _betretenVerlassen;
    private long _abgehaengtAb;

    /// <summary>Welle A 1.41.0: so lange (ms) darf die Seite vor dem ersten Stadt-Bild abgehaengt sein, ohne als verlassen zu gelten.</summary>
    public const double VerlassenAbMs = 1000;
    private long _angehaengt = Stopwatch.GetTimestamp();

    /// <summary>Sammelliste 491: Zeitstempel, an dem der Spielstand zum ersten Mal da war; 0 = noch nicht.</summary>
    private long _spielDa;

    // Welle A 1.41.0 (Weisung P12-548 Punkt 1): Stempel je Schritt des Blocks nach dem Laden des Spielstands (0 = noch nicht)
    private long _geladen;
    private long _tafelGebaut;
    private long _eingesetzt;
    private long _gezeigt;
    private long _angeordnet;
    private long _erstesBildIrgendein;

    /// <summary>Welle A 1.41.0 (Weisung P12-548 Punkt 1): misst vom Bau der Seite bis zum ersten Stadt-Bild das groesste Stueck im Oberflaechen-Faden.</summary>
    public FadenWaechter Waechter { get; } = WaechterStarten();

    private static FadenWaechter WaechterStarten()
    {
        var waechter = new FadenWaechter();
        waechter.Starten();
        return waechter;
    }
    private readonly TaskCompletionSource<bool> _glEntschieden = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _ersatzErzwungen;
    private int _anhaengen;
    private TopLevel? _oben;
    private bool _autoRandVorher = true;
    private Control? _randInhalt;
    private bool _randVorher;

    /// <summary>Stadt mit Spielstand und Spielansichten (W6): die Tafel liegt ueber der Stadt.</summary>
    public SpielSeite(Func<SpielSitzung> laden, Action verlassen, Tafel.SpielWege? wege) : this(verlassen)
    {
        Geladen = SitzungLadenAsync(laden, wege);
    }

    /// <summary>Nur die Stadt (Probe aus dem Arbeitsspeicher, ohne Spielansichten).</summary>
    public SpielSeite(Func<StadtSpiel> laden, Action verlassen) : this(verlassen)
    {
        Geladen = LadenAsync(laden);
    }

    private SpielSeite(Action verlassen)
    {
        // Welle A 1.51.0 (Weisung P12-628): die Vulkan-Probe laeuft nie bei offenem Spiel (Betreten, Hochladen, erstes Bild, Spiel)
        VulkanMessung.SpielBetreten();
        // Welle A 0.95.0: vor dem Verlassen frei Gegangenes abschliessen (ein Ereignis), Gehtasten los
        _verlassen = () =>
        {
            Flaeche?.GehTastenLos();
            Spiel?.FreiHalt();
            verlassen();
        };
        Flaeche = new StadtFlaeche { FesteKamera = true };
        Focusable = true;
        // Phase 11 W2 (Antwort 2a): die Seite traegt den Fokus fuer die Tasten der Stadt; die 3D-Stadt selbst liest der
        // Screenreader nicht vor
        Avalonia.Automation.AutomationProperties.SetName(this, Core.Texte.VorleseTexte.Stadt);
        _flaecheRahmen = new Border { Child = Flaeche, ClipToBounds = true };
        // Patch A 1.20.4 (Weisung P12-457 Punkt 2): unsichtbare Marke hinter der Stadt (Teile von „bis Abgabe“ im Bericht)
        Flaeche.Marke = new BildschirmMarke();
        Children.Add(Flaeche.Marke);
        Children.Add(_flaecheRahmen);
        Children.Add(_schilder);
        // Welle A 0.96.0 (Weisung P12-309): die Sticks liegen ueber Stadt und Namensschildern, unter Kopfzeile und Leiste
        SticksAnlegen();
        // Weisung P8-55 (W12, Nico 1a): Ladeanzeige ueber der Stadt, solange vorgeladen wird (erst ab 0,3 s sichtbar)
        _ladeRing = new Views.VerlaufRing(0, "accent", "accent2", 5) { Width = 34, Height = 34 };
        _ladeanzeige = Schrift.Karte(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children = { _ladeRing, Schrift.Text(SpielProbeTexte.StadtLaedt, "Normal", FontWeight.SemiBold) },
        });
        _ladeanzeige.Padding = new Thickness(18, 12);
        _ladeanzeige.HorizontalAlignment = HorizontalAlignment.Center;
        _ladeanzeige.VerticalAlignment = VerticalAlignment.Center;
        _ladeanzeige.IsVisible = false;
        Children.Add(_ladeanzeige);
        // Patch A 1.22.1 (Weisungen P12-473/P12-474): dasselbe Ladezeichen mit „Wird geladen …“, solange die Seite sonst nur den Hintergrund
        // zeigt (vor der Spielstand-Auswahl, nach „Starten“ bis zum ersten Spielbild); erst ab 0,3 s wie die Ladeanzeigen sonst
        _warteRing = new Views.VerlaufRing(0, "accent", "accent2", 5) { Width = 34, Height = 34 };
        var warteText = Schrift.Text(SpielProbeTexte.WirdGeladen, "Normal", FontWeight.SemiBold);
        warteText.TextWrapping = TextWrapping.Wrap;
        warteText.VerticalAlignment = VerticalAlignment.Center;
        _warteRing.Margin = new Thickness(0, 0, 12, 0);
        DockPanel.SetDock(_warteRing, Dock.Left);
        _warteanzeige = Schrift.Karte(new DockPanel { Children = { _warteRing, warteText } });
        _warteanzeige.Padding = new Thickness(18, 12);
        _warteanzeige.Margin = new Thickness(16);
        _warteanzeige.HorizontalAlignment = HorizontalAlignment.Center;
        _warteanzeige.VerticalAlignment = VerticalAlignment.Center;
        _warteanzeige.IsHitTestVisible = false;
        _warteanzeige.IsVisible = false;
        Avalonia.Automation.AutomationProperties.SetName(_warteanzeige, SpielProbeTexte.WirdGeladen);
        Children.Add(_warteanzeige);
        _warteTakt = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background, (_, _) => WarteanzeigeSetzen());
        // Welle A 0.83.0 (Weisung P12-282): Schild beim Betreten eines Stadtteils
        StadtteilSchildBauen();
        _ladeTakt = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background, (_, _) => LadeanzeigeSetzen());
        Flaeche.VorladenGeaendert += () => Dispatcher.UIThread.Post(LadeanzeigeSetzen);

        _kopfzeile = Schrift.Text(SpielProbeTexte.GrafikStartet, "Normal", FontWeight.Bold);
        _probeZeile = Schrift.Text("", "Klein", FontWeight.Normal, "Pinsel.muted");
        // Welle D2 (Weisung P12-157 Frage 5 = a): Leistungsanzeige nur mit dem Schalter in den Optionen
        _leistungZeile = Schrift.Text("", "Klein", FontWeight.Normal, "Pinsel.muted");
        _leistungZeile.IsVisible = false;
        var kopf = Schrift.Karte(new StackPanel { Spacing = 2, Children = { _kopfzeile, _probeZeile, _leistungZeile } });
        kopf.Padding = new Thickness(14, 8);
        kopf.HorizontalAlignment = HorizontalAlignment.Left;
        // Welle A 1.13.0 (Sammelliste 464): oben, auch wenn die Zeile mit dem Hinweis daneben hoeher ist (ganzer Text offen)
        kopf.VerticalAlignment = VerticalAlignment.Top;
        _kopf = kopf;
        // Welle A 0.81.0 (Sammelliste 350, Weisung P12-274, Nico „Spiel verlassen in die Leiste“): der Knopf steht nicht mehr
        // oben rechts, sondern in der unteren Leiste vor dem Klapp-Pfeil, immer zu sehen (auch zugeklappt); gleiches Verhalten
        var verlassenKnopf = Schrift.Knopf(StadtTexte.Verlassen, true);
        verlassenKnopf.Margin = new Thickness(0, 0, 4, 6);
        verlassenKnopf.VerticalAlignment = VerticalAlignment.Top;
        verlassenKnopf.Click += (_, _) => _verlassen();
        VerlassenKnopf = verlassenKnopf;

        _zeile = Schrift.Text("");
        _betreten = Schrift.Knopf(SpielProbeTexte.Betreten, true);
        _betreten.Click += (_, _) => Spiel?.Betreten();
        _zurStadt = Schrift.Knopf(SpielProbeTexte.ZurStadt, true);
        _zurStadt.Click += (_, _) => Spiel?.Verlassen();
        _warten = Schrift.Knopf(StadtTexte.Warten);
        _warten.Click += (_, _) => Spiel?.Warten();
        _orteKnopf = Schrift.Knopf(SpielProbeTexte.Orte);
        _orteKnopf.Click += (_, _) => OrtslisteZeigen(!_ortsliste!.IsVisible);
        _einrichten = Schrift.Knopf(SpielProbeTexte.Einrichten);
        _einrichten.Click += (_, _) => Spiel?.EinrichtenUmschalten();
        // Welle A 0.81.0 (Sammelliste 350, Weisung P12-274): „Übersicht“ und „Karte“ gibt es nur noch als Reiter im Spiel-Handy;
        // ohne 3D bleibt „Orte“ (die Ortsliste ist dort die Bedienung)
        // Welle A 0.92.0 (Weisung P12-301 Punkt 1): Eintrag „Ich-Sicht“ im aufgeklappten Menue (an/aus, Screenreader hoert es)
        _ichKnopf = Schrift.Knopf(SpielProbeTexte.IchSichtKnopf);
        _ichKnopf.Click += (_, _) =>
        {
            Flaeche.IchUmschalten();
            IchKnopfSetzen();
        };
        Flaeche.IchAnsage += (_, text) => Dispatcher.UIThread.Post(() =>
        {
            Views.Ansage.Sagen(text);
            IchKnopfSetzen();
        });
        // Welle A 1.0.0 (Sammelliste 402, Nico c): „Ich-Sicht“ steht nicht mehr bei den Knoepfen des Orts, sondern in der Reihe der
        // zwei mittigen Symbole links, gleich breit wie „Spiel verlassen“ rechts (die Reihe ist symmetrisch). Sammelliste 404 (Nico:
        // „Tastatur und Tastenbelegung reichen“): Springen, Ducken und Kriechen stehen nicht mehr im Menue (Tasten, am Handy die
        // runden Knoepfe am rechten Daumen).
        _knoepfe = new WrapPanel { Children = { _ortKnoepfe, _betreten, _einrichten, _zurStadt, _warten, _orteKnopf } };
        if (Leistungsprobe.An)
        {
            // Weisung P8-52: nur in der Probe-APK; waehrend der Probe nicht antippbar
            var probe = Schrift.Knopf(SpielProbeTexte.Leistungsprobe);
            probe.Click += async (_, _) =>
            {
                if (Spiel is not { ImInnenraum: false } spiel || !Flaeche.GlBereit)
                {
                    return;
                }
                probe.IsEnabled = false;
                try
                {
                    await Leistungsprobe.LaufenAsync(Flaeche, spiel);
                }
                finally
                {
                    ZeitenSchreiben(true);
                    probe.IsEnabled = true;
                }
            };
            _knoepfe.Children.Add(probe);
        }
        if (Nachladeprobe.An)
        {
            // Welle Nachladen A 0.82.0 (Weisung P12-280): nur in der Probe-APK; grosse Testkarte laden, Gang und Ankunft messen
            // (Zeilen in spiel_bilder.log), danach bleibt die Testkarte zum Selbstgehen bis „Spiel verlassen“
            var karte = Schrift.Knopf(SpielProbeTexte.Testkarte);
            karte.Click += async (_, _) =>
            {
                if (Spiel is not { ImInnenraum: false } spiel || !Flaeche.GlBereit || Nachladeprobe.Laden() is not { } datei)
                {
                    return;
                }
                karte.IsEnabled = false;
                try
                {
                    Leistungsprobe.BildschirmAn?.Invoke(true);
                    var neu = Nachladeprobe.Spiel(datei, spiel);
                    SpielSetzen(neu);
                    for (var i = 0; i < 20 && !Flaeche.NachladenAktiv; i++)
                    {
                        await Flaeche.NaechstesBildAsync();
                    }
                    var gang = await Nachladeprobe.GangAsync(Flaeche, neu, Nachladeprobe.Schlange(neu.Szene.Breite, neu.Szene.Tiefe, 64f, 32f), 3 * StadtSpiel.Tempo);
                    Flaeche.Zeiten.Probe.Add(Nachladeprobe.Zeile("Gang (dreifaches Gehtempo)", gang));
                    var (ankunft, vorbereitet) = await Nachladeprobe.AnkunftAsync(Flaeche, neu, 32f, 32f);
                    Flaeche.Zeiten.Probe.Add(Nachladeprobe.Zeile("Ankunft (Ziel vorbereitet: " + (vorbereitet ? "ja" : "nein") + ")", ankunft));
                }
                finally
                {
                    Leistungsprobe.BildschirmAn?.Invoke(false);
                    ZeitenSchreiben(true);
                    karte.IsEnabled = true;
                }
            };
            _knoepfe.Children.Add(karte);
        }
        // Phase 8 W10 (Sammelliste 148): bis A 1.12.0 klappte ein Pfeil (Dreieck) das Hinweisfeld zu. Welle A 1.13.0 (Sammelliste
        // 464, Weisung P12-394, Nico 4a 5a): kein Dreieck mehr; mit der Handlung steht der Hinweis als Zeile oben
        // (SpielSeite.HinweisOben.cs), beim Einrichten und ohne 3D bleibt die Tafel unten offen.
        // Welle A 0.99.0 (Sammelliste 399, Nico 20.11.2026: „die Symbole muessen in die Mitte verlegt werden und beim aufklappen
        // erweitern sie sich gleichmaessig nach links und rechts“): Handy-Knopf und Klapp-Pfeil stehen unten in der Mitte (zwei
        // gleich breite Spalten links und rechts, die Leiste steht mittig); aufgeklappt waechst die Leiste nach beiden Seiten
        // gleich, die zwei Symbole bleiben an ihrer Stelle. Darueber die Knoepfe des Orts, rechts neben dem Pfeil „Spiel
        // verlassen“ (passt er nicht, in einer eigenen Zeile darunter). Bis A 0.98.0: Handy links, Pfeil rechts (Gegenprobe
        // <see cref="LeisteLinksAltFuerTests"/>).
        var klappZeile = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto") };
        _klappZeile = klappZeile;
        klappZeile.SizeChanged += (_, _) => QuestZeileSetzen();
        var questKnopf = QuestKnopfBauen();
        Grid.SetRow(questKnopf, 2);
        Grid.SetColumn(questKnopf, 1);
        // Welle A 1.13.0 (Sammelliste 464, B-6): ohne Pfeil steht der Handy-Knopf allein in der Mitte (beide mittigen Spalten)
        Grid.SetColumnSpan(questKnopf, 2);
        questKnopf.HorizontalAlignment = HorizontalAlignment.Center;
        questKnopf.Margin = new Thickness(4, 0, 4, 6);
        klappZeile.Children.Add(questKnopf);
        Grid.SetRow(verlassenKnopf, 2);
        Grid.SetColumn(verlassenKnopf, 3);
        klappZeile.Children.Add(verlassenKnopf);
        // Sammelliste 402: „Ich-Sicht“ links neben dem Handy-Knopf (in einer Huelle, die zugeklappt mit den Knoepfen verschwindet;
        // der Knopf selbst zeigt weiter, ob es die Ich-Sicht gerade gibt)
        _ichKnopf.Margin = new Thickness(0, 0, 4, 6);
        _ichKnopf.VerticalAlignment = VerticalAlignment.Top;
        _ichHuelle = new Panel { Children = { _ichKnopf }, HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetRow(_ichHuelle, 2);
        Grid.SetColumn(_ichHuelle, 0);
        klappZeile.Children.Add(_ichHuelle);
        _knoepfe.HorizontalAlignment = HorizontalAlignment.Center;
        _knoepfeRolle = new ScrollViewer
        {
            Content = _knoepfe,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, 0, 6),
        };
        Grid.SetColumnSpan(_knoepfeRolle, 4);
        klappZeile.Children.Add(_knoepfeRolle);
        // lange Zeilen (Hinweis zur Bedienung) rollen in der Karte, die Knoepfe bleiben immer zu sehen
        // (Handy quer: wenig Hoehe); die Rolle umfasst nur den Text, nie die 3D-Flaeche
        // FW9 (Weisung P11-17, Sammelliste 192): rechts Platz fuer die Scrollleiste (Layoutpruefung (6)); der Rand
        // kommt aus dem Innenabstand der Karte, die Textbreite bleibt gleich
        _zeileRolle = new ScrollViewer
        {
            Content = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, Dialog.RandFuerLeiste, 0), Children = { _zeile, _einrichtenTafel } },
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        };
        klappZeile.Margin = new Thickness(0, 0, Dialog.RandFuerLeiste, 0);
        var unten = Schrift.Karte(new StackPanel { Spacing = 8, Children = { FAnzeigeBauen(), _zeileRolle, klappZeile } });
        unten.Padding = new Thickness(14, 10, 14 - Dialog.RandFuerLeiste, 2);
        unten.MaxWidth = UntenBreite;
        unten.HorizontalAlignment = HorizontalAlignment.Center;
        _unten = unten;

        _ortsliste = Schrift.Karte(new ScrollViewer
        {
            Content = new StackPanel { Children = { _ortAktionen, _liste } },
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        });
        _liste.Margin = new Thickness(0, 0, Dialog.RandFuerLeiste, 0);    // FW9 (Sammelliste 192) wie oben
        _ortAktionen.Margin = new Thickness(0, 0, Dialog.RandFuerLeiste, 8);
        _ortsliste.Padding = new Thickness(14, 10, 14 - Dialog.RandFuerLeiste, 10);
        _ortsliste.Width = OrtslisteBreite;
        _ortsliste.HorizontalAlignment = HorizontalAlignment.Right;
        _ortsliste.Margin = new Thickness(Rand, Rand, 0, Rand);
        _ortsliste.IsVisible = false;
        _ersatz = Schrift.Karte(Schrift.Text(SpielProbeTexte.OhneGrafik));
        _ersatz.Margin = new Thickness(0, Rand, 0, Rand);
        _ersatz.VerticalAlignment = VerticalAlignment.Top;
        _ersatz.IsVisible = false;

        // Ebene ueber der Flaeche: ohne Hintergrund, leere Stellen lassen jeden Finger zur Flaeche durch
        var ebene = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(Rand),
        };
        ebene.Children.Add(kopf);
        // Ersatz und Ortsliste ueber beide Spalten, der Ersatz-Hinweis ueber der Liste: sonst macht die
        // Ortsliste die rechte Spalte breit und drueckt am schmalen Handy die Kopfzeile zusammen; ist die
        // Seite schmaler als die Liste, wird die Liste schmaler
        var mitte = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        mitte.Children.Add(_ersatz);
        Grid.SetRow(_ortsliste, 1);
        mitte.Children.Add(_ortsliste);
        Grid.SetRow(mitte, 1);
        Grid.SetColumnSpan(mitte, 2);
        ebene.Children.Add(mitte);
        _mitte = mitte;
        // Welle A 0.81.0 (Sammelliste 350): die Leiste misst am groessten Platz (Breite der Ebene); die steht erst nach dem Anordnen
        // der Kinder fest, darum hier noch einmal setzen
        ebene.SizeChanged += (_, _) =>
        {
            Anordnen();
            QuestZeileSetzen();
        };
        _ortsliste.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                Anordnen();
            }
        };
        Grid.SetRow(unten, 2);
        Grid.SetColumnSpan(unten, 2);
        ebene.Children.Add(unten);
        Children.Add(ebene);
        Ebene = ebene;
        // Patch A 1.22.1 (Sammelliste 478, Weisung P12-470): bis der Spielstand geladen ist, zeigt die Seite nichts von der Ebene.
        // Bis A 1.22.0 stand sie sofort da, noch ohne Spiel: die Knoepfe hatten ihren Grundzustand (Einrichten, Orte, Ich-Sicht,
        // Handy, „Spiel verlassen“ unten) und Kopf- und Probezeile sagten beide „3D startet …“, bis die Spielstand-Auswahl kam.
        // Sichtbar wird sie mit dem Spiel (Einsetzen) bzw. wenn die Tafel zuruecktritt; Gegenprobe LeisteVorAuswahlAltFuerTests.
        // Weisung P12-472: auch nach der Auswahl erst mit dem ersten Spielbild bzw. ohne 3D mit der Ortsliste (EbeneSetzen).
        _vorAuswahlAlt = LeisteVorAuswahlAltFuerTests.Value;
        _nachAuswahlAlt = LeisteNachAuswahlAltFuerTests.Value;
        ebene.IsVisible = _vorAuswahlAlt;
        _ohneWarteAlt = OhneWarteanzeigeAltFuerTests.Value;
        WarteanzeigeSetzen();
        // Welle A 1.22.0: ueber allem die Ebene der Szene am Bahnhof (nur waehrend der Szene sichtbar)
        ZugEbeneAnlegen();
        // Welle A 0.99.0 (Sammelliste 400): runde Knoepfe am rechten Daumen ueber der Ebene (nur Handy und Tablet)
        DaumenKnoepfeAnlegen();
        // Welle A 1.6.0 (Sammelliste 444): Handlung statt Dreieck-Menue (X und Handy oben rechts, runde Knoepfe links)
        HandlungAnlegen(ebene);
        // Welle A 1.13.0 (Sammelliste 464): Hinweis als Zeile oben neben der Uhr
        HinweisObenAnlegen(ebene);
        // Nachtrag 1 zu P7-13 (Wunsch 2): die Kamera haelt die Figur zwischen Kopfzeile und Textkarte
        ebene.LayoutUpdated += (_, _) =>
        {
            ZeileKuerzen();
            FreiSetzen();
        };

        Flaeche.BildGezeichnet += () =>
        {
            // Welle Grafik G3b (V5): nach dem ersten Bild der Zielstadt einer Zugfahrt die alte Stadt ganz zurueckgeben
            _sitzung?.NachBild(Flaeche.Spiel);
            if (_erstesBildIrgendein == 0)
            {
                _erstesBildIrgendein = Stopwatch.GetTimestamp();
            }
            // Welle A 1.41.0 (Weisung P12-548 Punkt 1): "Spiel betreten" endet am ersten Stadt-Bild nach dem Spielstand, nicht am
            // Himmel-Bild des Vorladens (das kam an S24, PC und Mac vor dem Spielstand und verdeckte den Block danach); Messpunkt
            // (Phase 11 W3) nur, wenn die Seite bis dahin nicht verlassen wurde (sonst misst er die Zeit fern vom Spiel mit)
            if (ErstesBildMs is null && _spielDa != 0 && !Flaeche.LaedtVor)
            {
                ErstesBildMs = Stopwatch.GetElapsedTime(_gebaut).TotalMilliseconds;
                if (_betretenVerlassen == 0)
                {
                    Programm.Messpunktdienst.Notieren(Core.Diagnose.Messpunkte.Punkt.SpielBetreten, ErstesBildMs.Value);
                }
            }
            BetretenAbschliessen(false);
            OeffnenMs ??= Stopwatch.GetElapsedTime(_angehaengt).TotalMilliseconds;
            // Patch A 1.22.1 (Weisung P12-472): mit dem ersten Spielbild kommt die Ebene
            if (!_spielbildDa && Spiel is not null)
            {
                _spielbildDa = true;
                EbeneSetzen();
            }
            SchilderSetzen();
            HinweisObenBild();
            UmbauBlaseSetzen();
            StadtteilSchildTakt();
            // Welle A 1.22.0 (V2 „Zug sichtbar“): Ebene der Szene am Bahnhof (Ab- und Aufblenden, Eingaben gesperrt)
            ZugEbeneSetzen();
        };
        // Sammelliste 162: neue Groesse (Fenster schmaler, waehrend eine andere Seite zu sehen war) sofort
        // beruecksichtigen; sonst standen die Schilder bis zum naechsten Bild an der alten Stelle ueber dem Rand
        Flaeche.SizeChanged += (_, _) => SchilderSetzen();
        Flaeche.GlGestartet += () =>
        {
            if (Flaeche.GlBereit)
            {
                // Welle Grafik G1 (Nico 4 = b): beim ersten Start einmal die Stufe nach dem Geraet waehlen
                Avalonia.Threading.Dispatcher.UIThread.Post(() => GrafikErsterStart());
                _glEntschieden.TrySetResult(true);
                if (_ersatz!.IsVisible && !_ersatzErzwungen)
                {
                    // OpenGL kam erst nach der Wartezeit (kalter Start): 3D zurueckholen, Ortsliste bleibt ueber "Orte"
                    _ersatz.IsVisible = false;
                    _ortsliste!.IsVisible = false;
                    _flaecheRahmen!.IsVisible = true;
                    Beschriften();
                }
            }
            else
            {
                ErsatzZeigen();
            }
        };
        _takt = new DispatcherTimer(TimeSpan.FromMilliseconds(500), DispatcherPriority.Background, (_, _) =>
        {
            var beginn = Stopwatch.GetTimestamp();
            // Welle Ruckeln 2 (Weisung P12-582 Punkt 1): Abschnitte benennen (A9+ 1:34: Auftraege 208 ms ohne Angabe)
            Beschriften();
            using (FadenWaechter.Abschnitt("Takt: Messzeilen"))
            {
                ZeitenSchreiben(false);
            }
            if (Spiel is { ImInnenraum: true } drin)
            {
                // Weisung P8-55 (W12): neues Fest oder neue Jahreszeit: Szene und Festgestalten schon im Haus vorbereiten
                using var _ = FadenWaechter.Abschnitt("Takt: Szene vorbereiten");
                drin.SzeneVorbereiten();
                Flaeche.Vorausbauen();
            }
            Flaeche.AuftragGemessen(Stopwatch.GetElapsedTime(beginn).TotalMilliseconds);
        });
        AttachedToVisualTree += (_, _) =>
        {
            // die Seite wird beim Seitenwechsel ab- und angehaengt; OpenGL richtet sich dann neu ein
            _angehaengt = Stopwatch.GetTimestamp();
            if (_abgehaengtAb != 0 && Stopwatch.GetElapsedTime(_abgehaengtAb, _angehaengt).TotalMilliseconds > VerlassenAbMs)
            {
                _betretenVerlassen = _abgehaengtAb;
            }
            _abgehaengtAb = 0;
            if (_ersteMalAngehaengt == 0)
            {
                _ersteMalAngehaengt = _angehaengt;
            }
            OeffnenMs = null;
            _takt.Start();
            // Phase 8 W8: Toene (Geraet oeffnen und Toene lesen im Hintergrund)
            TonDienst.SpielBetreten();
            Flaeche.AnfordernBild();
            _oben = TopLevel.GetTopLevel(this);
            if (_oben is not null)
            {
                _oben.BackRequested += Zurueck;
                _oben.LayoutUpdated += LayoutGezaehlt;
                // P7-10 Nachtrag 1: die 3D-Flaeche reicht bis an den Rand (auch neben die Kamera-Aussparung),
                // nur die Knoepfe und Karten bleiben im sicheren Bereich
                // Nachtrag 1 zu P7-13 (schwarzer Rand links, S24): Avalonia liest AutoSafeAreaPadding am Inhalt
                // des TopLevel (MainView, TopLevel.InvalidateChildInsetsPadding), nicht am TopLevel selbst;
                // vorher blieb der sichere Rand als Innenabstand der MainView stehen (schwarzer Streifen
                // neben der Kamera-Aussparung) und die Ebene zog ihn ein zweites Mal ab
                _randInhalt = _oben.Content as Control;
                if (_randInhalt is not null)
                {
                    _autoRandVorher = TopLevel.GetAutoSafeAreaPadding(_randInhalt);
                    TopLevel.SetAutoSafeAreaPadding(_randInhalt, false);
                }
                if (_oben.InsetsManager is { } rand)
                {
                    // Nachtrag 1 zu P7-12 (S24): ohne Rand-zu-Rand legt Android die Ansicht neben die
                    // Kamera-Aussparung (schwarzer Streifen links im Querformat), trotz ShortEdges
                    _randVorher = rand.DisplayEdgeToEdgePreference;
                    rand.DisplayEdgeToEdgePreference = true;
                    rand.SafeAreaChanged += SicherAendern;
                }
                SicherSetzen();
            }
            Flaeche.Focus();
            if (Tafel is { } tafel && _tafelAn)
            {
                tafel.Geoeffnet();
            }
            var anhaengen = ++_anhaengen;
            DispatcherTimer.RunOnce(() =>
            {
                // nur, wenn die Seite seitdem durchgehend zu sehen war und OpenGL nicht kam
                if (anhaengen == _anhaengen && IsAttachedToVisualTree() && !Flaeche.GlBereit)
                {
                    ErsatzZeigen();
                }
            }, GlWarten);
        };
        DetachedFromVisualTree += (_, _) =>
        {
            // Weisung P7-17: beim Verlassen des Spiels alle Spielschritte fertig schreiben
            Core.Spiel.Spielschlange.AlleLeeren();
            // Welle A 1.41.0: vor dem Stadt-Bild abgehaengt (Verlassen erst ab VerlassenAbMs)
            if (ErstesBildMs is null && _betretenVerlassen == 0)
            {
                _abgehaengtAb = Stopwatch.GetTimestamp();
            }
            // Phase 8 W8: Toene nur auf der Spielseite
            TonDienst.SpielVerlassen();
            _anhaengen++;
            _takt.Stop();
            _ladeTakt.Stop();
            ZeitenSchreiben(true);
            if (_oben is not null)
            {
                _oben.BackRequested -= Zurueck;
                _oben.LayoutUpdated -= LayoutGezaehlt;
                if (_oben.InsetsManager is { } rand)
                {
                    rand.SafeAreaChanged -= SicherAendern;
                    rand.DisplayEdgeToEdgePreference = _randVorher;
                }
                if (_randInhalt is not null)
                {
                    TopLevel.SetAutoSafeAreaPadding(_randInhalt, _autoRandVorher);
                    _randInhalt = null;
                }
                _oben = null;
            }
        };
        Beschriften();
    }

    private void SicherAendern(object? sender, Avalonia.Controls.Platform.SafeAreaChangedArgs e) => SicherSetzen();

    /// <summary>Weisung P8-55 (W12): Ladeanzeige nach dem Stand des Vorladens; die Namensschilder warten bis danach.</summary>
    private void LadeanzeigeSetzen()
    {
        var laedt = Flaeche.LaedtVor;
        _ladeanzeige.IsVisible = Core.Spiel.Probe.Ladeanzeige.Zeigen(laedt, Flaeche.VorladenSekunden);
        _ladeRing.Anteil = Flaeche.VorladenAnteil;
        _schilder.Opacity = laedt ? 0 : 1;
        // Phase 11 W2: unsichtbare Schilder (Vorladen) sind mit der Tab-Taste nicht erreichbar
        KeyboardNavigation.SetTabNavigation(_schilder, laedt ? KeyboardNavigationMode.None : KeyboardNavigationMode.Continue);
        if (laedt)
        {
            _ladeTakt.Start();
        }
        else
        {
            _ladeTakt.Stop();
        }
    }

    /// <summary>Weisung P8-55 (W12): ist die Ladeanzeige gerade zu sehen (Start-Test, Fotos)?</summary>
    public bool LadeanzeigeSichtbar => _ladeanzeige.IsVisible;

    /// <summary>Weisung P8-55 (W12): die Ladeanzeige selbst (Start-Test: Layoutpruefung).</summary>
    public Border LadeanzeigeKarte => _ladeanzeige;

    /// <summary>Rand der Ebene = fester Rand plus sicherer Bereich des Geraets (Kamera-Aussparung, Leisten).</summary>
    private void SicherSetzen()
    {
        var sicher = _oben?.InsetsManager?.SafeAreaPadding ?? default;
        Ebene.Margin = new Thickness(Rand + sicher.Left, Rand + sicher.Top, Rand + sicher.Right, Rand + sicher.Bottom);
    }

    private async Task<StadtSpiel> LadenAsync(Func<StadtSpiel> laden)
    {
        var spiel = await LadenOderEbeneAsync(laden);
        SpielSetzen(spiel);
        return spiel;
    }

    /// <summary>
    /// Patch A 1.22.1: laden im Hintergrund; schlaegt das Laden fehl, kommt die Ebene wie bis A 1.22.0 zurueck (mit „Spiel
    /// verlassen“ bleibt ein Weg aus dem Spiel), sonst bliebe die Seite leer.
    /// </summary>
    private async Task<T> LadenOderEbeneAsync<T>(Func<T> laden)
    {
        try
        {
            return await Task.Run(laden);
        }
        catch (Exception)
        {
            _ladeFehler = true;
            EbeneSetzen();
            throw;
        }
    }

    private readonly bool _vorAuswahlAlt;
    private readonly bool _nachAuswahlAlt;
    private readonly bool _ohneWarteAlt;
    private bool _ladeFehler;
    private bool _spielbildDa;

    /// <summary>
    /// Patch A 1.22.1 (Weisungen P12-470/P12-472): die Ebene (Kopfkarte, Leiste, X, Handlung) ist nur zu sehen, wenn es ein Spiel
    /// gibt, die Spielansichten (Tafel) sie nicht verdecken und die Stadt schon da ist: ein erstes Spielbild ist gezeichnet oder
    /// ohne 3D steht die Ortsliste. Schlaegt das Laden fehl, kommt sie wie bis A 1.22.0 zurueck (Weg hinaus). Wird sie sichtbar,
    /// stellt <see cref="Beschriften"/> Knoepfe, Handlung und Daumen nach der neuen Lage ein.
    /// </summary>
    private void EbeneSetzen()
    {
        var an = _ladeFehler || _vorAuswahlAlt
            || (Spiel is not null && Tafel is not { IsVisible: true } && (_spielbildDa || _ersatz.IsVisible || _nachAuswahlAlt));
        if (Ebene.IsVisible == an)
        {
            WarteanzeigeSetzen();
            return;
        }
        Ebene.IsVisible = an;
        WarteanzeigeSetzen();
        if (an && Spiel is not null)
        {
            Beschriften();
        }
    }

    private readonly Border _warteanzeige;
    private readonly Views.VerlaufRing _warteRing;
    private readonly DispatcherTimer _warteTakt;
    private long? _warteSeit;

    /// <summary>
    /// Patch A 1.22.1 (Weisung P12-473): „Wird geladen …“, solange weder Ebene noch Tafel zu sehen sind (und nicht schon die Anzeige
    /// „Stadt wird geladen …“ steht), erst ab 0,3 s; der Ring laeuft als Zeichen, dass es weitergeht.
    /// </summary>
    private void WarteanzeigeSetzen()
    {
        var wartet = !_ladeFehler && !Ebene.IsVisible && Tafel is not { IsVisible: true } && !_ohneWarteAlt;
        if (!wartet)
        {
            _warteSeit = null;
            _warteanzeige.IsVisible = false;
            _warteTakt.Stop();
            return;
        }
        _warteSeit ??= Stopwatch.GetTimestamp();
        var sekunden = Stopwatch.GetElapsedTime(_warteSeit.Value).TotalSeconds;
        _warteanzeige.IsVisible = WarteanzeigeErzwungen || (!_ladeanzeige.IsVisible && Core.Spiel.Probe.Ladeanzeige.Zeigen(true, sekunden));
        _warteRing.Anteil = sekunden % 1;
        _warteTakt.Start();
    }

    /// <summary>Patch A 1.22.1: ist „Wird geladen …“ gerade zu sehen (Start-Test, Fotos)?</summary>
    public bool WarteanzeigeSichtbar => _warteanzeige.IsVisible;

    /// <summary>Patch A 1.22.1: die Karte „Wird geladen …“ (Start-Test: Layout und Kontrast).</summary>
    public Border WarteanzeigeKarte => _warteanzeige;

    /// <summary>Nur Start-Test und Fotos: „Wird geladen …“ sofort zeigen (ohne die 0,3 s abzuwarten).</summary>
    internal bool WarteanzeigeErzwungen { get; set; }

    /// <summary>Nur Start-Test: die Karte „Wird geladen …“ auf der fertigen Seite kurz zeigen (Layoutpruefung bei der aktuellen
    /// Schriftgroesse) und wieder nach der Regel setzen.</summary>
    internal void WarteanzeigeVorfuehren(bool an)
    {
        if (an)
        {
            _warteanzeige.IsVisible = true;
        }
        else
        {
            WarteanzeigeSetzen();
        }
    }

    /// <summary>Patch A 1.22.1 (Weisung P12-473): Gegenprobe des Start-Tests; an = ohne „Wird geladen …“ (Stand vor P12-473).</summary>
    internal static readonly AsyncLocal<bool> OhneWarteanzeigeAltFuerTests = new();

    /// <summary>
    /// Patch A 1.22.1 (Weisung P12-472): Gegenprobe des Start-Tests; an = die Ebene kommt wie im ersten Stand von A 1.22.1 schon
    /// mit dem Spiel, vor dem ersten Spielbild. Wirkt beim Bau der Seite (AsyncLocal, Sammelliste 307).
    /// </summary>
    internal static readonly AsyncLocal<bool> LeisteNachAuswahlAltFuerTests = new();

    /// <summary>
    /// Patch A 1.22.1 (Sammelliste 478): Gegenprobe des Start-Tests; an = die Ebene steht wie bis A 1.22.0 sofort da (vor dem
    /// Spielstand). Wirkt beim Bau der Seite im selben Ablauf (AsyncLocal, Sammelliste 307).
    /// </summary>
    internal static readonly AsyncLocal<bool> LeisteVorAuswahlAltFuerTests = new();

    private async Task<StadtSpiel> SitzungLadenAsync(Func<SpielSitzung> laden, Tafel.SpielWege? wege)
    {
        _mitTafel = true;
        Flaeche.Startphase = true;
        var sitzung = await LadenOderEbeneAsync(laden);
        _geladen = Stopwatch.GetTimestamp();
        // Patch A 1.42.0 (Weisung P12-557 Punkt 2): die Flaeche bekommt das Spiel sofort, damit das Vorladen der Stadt (Kacheln,
        // Autos, Figur, Innenraeume) neben den Schritten der Tafel laeuft und nicht erst nach ihnen beginnt (S24: 240 ms spaeter).
        // Bis zum Ende des Vorladens zeichnet die Flaeche nur den Himmel wie bisher; EinsetzenAnfang setzt dasselbe Spiel nicht
        // noch einmal (sonst begaenne alles neu: Kamera, Nachladen)
        Flaeche.Spiel = sitzung.Spiel;
        // Welle A 1.41.0 (Weisung P12-548 Punkt 2): der Block nach dem Laden laeuft in Schritten; zwischen zwei Schritten darf
        // der Oberflaechen-Faden zeichnen (vorher ein Stueck von 95 ms am PC, am Tablet mehrere Sekunden ohne Bild). Die Tafel
        // bleibt bis zum Ende unsichtbar und nicht antippbar, damit kein halb gebauter Zustand zu sehen ist.
        await AtmenAsync();
        Tafel.SpielTafel tafel;
        using (FadenWaechter.Abschnitt("Tafel bauen"))
        {
            tafel = new Tafel.SpielTafel(sitzung, _verlassen, wege) { Opacity = 0, IsHitTestVisible = false };
        }
        _tafelGebaut = Stopwatch.GetTimestamp();
        await AtmenAsync();
        EventHandler? erstAnordnung = null;
        erstAnordnung = (_, _) =>
        {
            _angeordnet = Stopwatch.GetTimestamp();
            tafel.LayoutUpdated -= erstAnordnung;
        };
        tafel.LayoutUpdated += erstAnordnung;
        tafel.Geaendert += () =>
        {
            Beschriften();
            Flaeche.AnfordernBild();
        };
        // die Tafel deckt die ganze Seite ab: Ebene und Namensschilder darunter treten solange zurueck
        tafel.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                EbeneSetzen();
                _schilder.IsVisible = !tafel.IsVisible && !_ersatz.IsVisible;
            }
        };
        Tafel = tafel;
        _sitzung = sitzung;
        // Welle A 1.22.0 (V2): die Szene am Bahnhof nur, wenn die Flaeche die Stadt in 3D zeichnet (sonst bliebe sie stehen)
        sitzung.MitBild = () => Flaeche.GlBereit;
        _tafelAn = true;
        Children.Add(tafel);
        // Phase 11 W2 (Weisung P11-20): auch beim ersten Zeigen der Tafel treten Ebene und Namensschilder zurueck; sonst
        // landete die Tab-Taste auf verdeckten Knoepfen und Schildern unter der Tafel (Fokusrahmen mitten im Spielmenue)
        EbeneSetzen();
        _schilder.IsVisible = !tafel.IsVisible && !_ersatz.IsVisible;
        sitzung.SpielGewechselt += () =>
        {
            if (_tafelAn)
            {
                Einsetzen(sitzung.Spiel);
            }
        };
        await AtmenAsync();
        using (FadenWaechter.Abschnitt("Einsetzen"))
        {
            EinsetzenAnfang(sitzung.Spiel);
        }
        await AtmenAsync();
        // jeweils das Spiel, das gerade eingesetzt ist (wechselt es in einer Pause, gilt das neue)
        if (Spiel is { } fuerListe)
        {
            using var _ = FadenWaechter.Abschnitt("Ortsliste");
            OrtslisteBauen(fuerListe);
        }
        await AtmenAsync();
        if (Spiel is { } fuerSchilder)
        {
            FadenWaechter.Marke schilder = FadenWaechter.Abschnitt("Schilder");
            await SchilderBauenInStueckenAsync(fuerSchilder);
            schilder.Dispose();
        }
        await AtmenAsync();
        using (FadenWaechter.Abschnitt("Beschriften"))
        {
            EinsetzenEnde();
        }
        await AtmenAsync();
        // Patch A 1.42.0 (Weisung P12-557 Punkt 2): das Zeigen der Tafel in Schritten, solange sie noch unsichtbar ist; sichtbar und
        // antippbar wird sie wie bisher im selben Schritt wie ihr letztes Zeichnen (kein halb gezeichneter Zustand zu sehen)
        if (IsAttachedToVisualTree())
        {
            FadenWaechter.Marke zeigen = FadenWaechter.Abschnitt("Tafel zeigen");
            await tafel.GezeigtAsync(AtmenAsync);
            zeigen.Dispose();
        }
        else
        {
            tafel.Zeichnen();
        }
        tafel.Opacity = 1;
        tafel.IsHitTestVisible = true;
        _gezeigt = Stopwatch.GetTimestamp();
        BetretenAbschliessen(true);
        return sitzung.Spiel;
    }

    /// <summary>Die Spielansichten ueber der Stadt (null ohne Spielstand, nur Probe).</summary>
    public Tafel.SpielTafel? Tafel { get; private set; }

    private SpielSitzung? _sitzung;
    private bool _tafelAn;

    /// <summary>
    /// Spiel einsetzen (der Start-Test setzt je Durchgang ein frisches aus dem Arbeitsspeicher ein):
    /// die Spielansichten treten dann zurueck, bis <see cref="TafelZeigen"/> sie wieder holt.
    /// </summary>
    public void SpielSetzen(StadtSpiel spiel)
    {
        _tafelAn = false;
        if (Tafel is { } tafel)
        {
            tafel.IsVisible = false;
        }
        Einsetzen(spiel);
    }

    /// <summary>
    /// Weisung P8-5 (L1): nach einem Abgleich mit neuen oder entfernten Eintraegen den Spielstand neu lesen
    /// (Stadt und Spielansichten); nicht, solange nur die Probe oder ein Spiel aus dem Start-Test zu sehen ist.
    /// </summary>
    public void NachAbgleich()
    {
        if (Tafel is { } tafel && _tafelAn)
        {
            tafel.NachAbgleich();
        }
    }

    /// <summary>Spielansichten wieder zeigen (zurueck zum Spielstand der Sitzung).</summary>
    public void TafelZeigen()
    {
        if (Tafel is not { } tafel || _sitzung is null)
        {
            return;
        }
        _tafelAn = true;
        Einsetzen(_sitzung.Spiel);
        tafel.Geoeffnet();
    }

    private void Einsetzen(StadtSpiel spiel)
    {
        EinsetzenAnfang(spiel);
        ListeBauen();
        EinsetzenEnde();
    }

    /// <summary>
    /// Welle A 1.41.0 (Weisung P12-548 Punkt 2): dem Oberflaechen-Faden Zeit zum Zeichnen geben (alles mit hoeherer Stufe als
    /// "Hintergrund", also auch das Bild, laeuft vorher), dann weiter.
    /// </summary>
    private static Task AtmenAsync() => Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask();

    /// <summary>Erster Teil von <see cref="Einsetzen"/>: Spiel an Tafel, Flaeche und Ereignisse haengen (danach die Ortsliste).</summary>
    private void EinsetzenAnfang(StadtSpiel spiel)
    {
        if (_spielDa == 0)
        {
            _spielDa = Stopwatch.GetTimestamp();
        }
        if (Tafel is { } tafel)
        {
            if (Spiel is { } vorher)
            {
                vorher.Aktion -= tafel.AktionAusfuehren;
            }
            if (_tafelAn)
            {
                spiel.Aktion += tafel.AktionAusfuehren;
            }
        }
        if (Spiel is { } alt)
        {
            alt.Geaendert -= Beschriften;
            alt.SzeneGeaendert -= ListeBauen;
            alt.Ton -= TonDienst.Anlass;
            alt.GehAnsage -= GehAnsage;
            alt.FreiHalt();
        }
        Spiel = spiel;
        // A 1.52.0 (Ursache Kaufhaus Sortiment): dasselbe Spiel wird der Flaeche nie noch einmal gesetzt, auch ausserhalb von
        // SitzungLadenAsync (TafelZeigen nach Geschaeft/Kaufhaus). Sonst begann alles neu (Kamera, Nachladen) und die Flaeche lud im
        // naechsten Bild die Stadt mit allen noetigen Kacheln samt Hausnetzen neu (seit dem sauberen Fassadenbau ueber 1 s ohne Bild)
        if (!ReferenceEquals(Flaeche.Spiel, spiel))
        {
            Flaeche.Spiel = spiel;
        }
        if (TuerenSelbstFuerTests)
        {
            spiel.TuerenOeffnenSelbst = true;
        }
        spiel.Ton += TonDienst.Anlass;
        spiel.GehAnsage += GehAnsage;
        spiel.Geaendert += Beschriften;
        spiel.SzeneGeaendert += ListeBauen;
        // Welle Ruckeln 2 (Weisung P12-582 Punkt 5): erste Wegsuche der Szene im Hintergrund statt beim ersten Antippen
        spiel.WegsucheAnwaermen();
        // Patch A 1.22.1 (Sammelliste 478): mit dem Spiel kommt die Ebene, solange die Spielansichten sie nicht verdecken
        EbeneSetzen();
    }

    /// <summary>Letzter Teil von <see cref="Einsetzen"/> (nach der Ortsliste): beschriften.</summary>
    private void EinsetzenEnde()
    {
        Beschriften();
        if (_eingesetzt == 0)
        {
            _eingesetzt = Stopwatch.GetTimestamp();
        }
    }

    /// <summary>
    /// Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 8): so lange nach dem ersten Stadt-Bild wartet die Zeile „Spiel betreten in
    /// Teilen“ hoechstens auf das Ende von Einsetzen und Tafel; danach steht fuer das Fehlende ehrlich „?“ bzw. „nein“.
    /// </summary>
    public const double BetretenWartenMs = 15000;

    private bool _betretenGeschrieben;

    /// <summary>Die Zeile „Spiel betreten in Teilen“ steht im Kopf von spiel_bilder.log (Start-Test).</summary>
    public bool BetretenGeschrieben => _betretenGeschrieben;

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 8): die Zeile „Spiel betreten in Teilen“ erst schreiben (und den Waechter erst
    /// beenden), wenn nach dem ersten Stadt-Bild auch Einsetzen und Tafel fertig sind. Bis A 1.47.0 stand sie schon beim ersten
    /// Stadt-Bild; kam das mitten im Einsetzen (Tab 12 Pro: Bild bei 3274 ms, Einsetzen ab 3253 ms), fehlten „bis“ und „Tafel
    /// gezeigt“, und Stuecke nach dem Bild zaehlten nicht mit. Ohne Tafel (Probe ohne Spielstand) gilt das erste Stadt-Bild.
    /// <paramref name="ende"/> = Aufruf am Ende des Ladens (Tafel gezeigt).
    /// </summary>
    private void BetretenAbschliessen(bool ende)
    {
        if (_betretenGeschrieben || ErstesBildMs is not { } bild)
        {
            return;
        }
        var fertig = !_mitTafel || _gezeigt != 0 || ende;
        if (!fertig && Stopwatch.GetElapsedTime(_gebaut).TotalMilliseconds - bild < BetretenWartenMs)
        {
            return;
        }
        _betretenGeschrieben = true;
        Flaeche.Startphase = false;
        Waechter.Beenden();
        // Sammelliste 491: Teilzeiten in den Kopf von spiel_bilder.log (nur Angabe, nichts anderes aendert sich)
        var teile = Core.Diagnose.Messpunkte.BetretenTeile(BetretenZeitenJetzt());
        // Welle Ruckeln 2 (Weisung P12-582 Punkt 10): dazu die Teilzeiten des Spielstand-Ladens (nur mit Spielstand)
        if (_mitTafel && SpielStart.LadenTeile.Length > 0)
        {
            teile += "\n" + SpielStart.LadenTeile;
        }
        Flaeche.BetretenZeile = teile;
        Flaeche.Zeiten.Kopf = Flaeche.Zeiten.Kopf.Length > 0 ? Flaeche.Zeiten.Kopf + "\n" + teile : teile;
    }

    /// <summary>Welle Ruckeln 2: die Seite laedt einen Spielstand mit Tafel (dann wartet die Betreten-Zeile auf sie).</summary>
    private bool _mitTafel;

    /// <summary>Welle A 1.41.0 (Weisung P12-548 Punkt 1): die Teilzeiten von "Spiel betreten" in ms ab Seite gebaut.</summary>
    private Core.Diagnose.Messpunkte.BetretenZeiten BetretenZeitenJetzt()
    {
        double? AbGebaut(long stempel) => stempel == 0 ? null : Stopwatch.GetElapsedTime(_gebaut, stempel).TotalMilliseconds;
        var vorladenAb = Flaeche.VorladenBeginn;
        return new()
        {
            AmFenster = AbGebaut(_ersteMalAngehaengt),
            GlBeginn = AbGebaut(Flaeche.GlInitBeginn),
            GlMs = Flaeche.GlInitMs >= 0 ? Flaeche.GlInitMs : null,
            Geladen = AbGebaut(_geladen),
            TafelGebaut = AbGebaut(_tafelGebaut),
            Einsetzen = AbGebaut(_spielDa),
            Eingesetzt = AbGebaut(_eingesetzt),
            Gezeigt = AbGebaut(_gezeigt),
            Angeordnet = AbGebaut(_angeordnet),
            VorladenBeginn = AbGebaut(vorladenAb),
            VorladenFertig = vorladenAb != 0 && Flaeche.VorladenMs is { } v ? AbGebaut(vorladenAb) + v : null,
            ErstesBild = ErstesBildMs ?? Stopwatch.GetElapsedTime(_gebaut).TotalMilliseconds,
            GroesstesStueckMs = Waechter.GroesstesMs > 0 ? Waechter.GroesstesMs : null,
            GroesstesStueckAb = AbGebaut(Waechter.GroesstesAb),
            GroesstesStueckIn = Waechter.GroesstesIn,
            Systemwerte = Systemwerte.Seit?.Invoke(_gebaut),
            Verlassen = AbGebaut(_betretenVerlassen),
        };
    }

    /// <summary>Welle A 1.41.0 (Start-Test, Gegenprobe zur alten Regel): erstes Bild ueberhaupt (auch Himmel), ms ab Seite gebaut.</summary>
    public double? ErstesBildIrgendeinMs => _erstesBildIrgendein == 0 ? null : Stopwatch.GetElapsedTime(_gebaut, _erstesBildIrgendein).TotalMilliseconds;

    /// <summary>Welle A 1.41.0 (Start-Test): Zeitstempel in ms ab Seite gebaut.</summary>
    public double AbGebautMs(long stempel) => Stopwatch.GetElapsedTime(_gebaut, stempel).TotalMilliseconds;

    /// <summary>Welle A 1.41.0: die Seite wurde vor dem ersten Stadt-Bild verlassen (dann kein Messpunkt "Spiel betreten").</summary>
    public bool BetretenVerlassen => _betretenVerlassen != 0;

    /// <summary>Welle A 1.41.0 (Start-Test): Spielstand eingesetzt, ms ab Seite gebaut (null = noch nicht).</summary>
    public double? SpielDaMs => _spielDa == 0 ? null : Stopwatch.GetElapsedTime(_gebaut, _spielDa).TotalMilliseconds;

    public StadtFlaeche Flaeche { get; }

    /// <summary>Welle A 0.95.0: Ansagen beim freien Gehen („Hier geht es nicht weiter“, „Vor dir: …“) fuer den Screenreader.</summary>
    private void GehAnsage(string text) => Dispatcher.UIThread.Post(() => Views.Ansage.Sagen(text));

    /// <summary>Das Spiel, sobald die Inhalte geladen sind (sonst null).</summary>
    public StadtSpiel? Spiel { get; private set; }

    /// <summary>Fertig, wenn Inhalte und Stadt geladen sind.</summary>
    public Task<StadtSpiel> Geladen { get; } = null!;

    public Button VerlassenKnopf { get; }

    /// <summary>Ebene ueber der 3D-Flaeche (Start-Test: laesst sie die Mitte frei?).</summary>
    public Grid Ebene { get; }

    /// <summary>Vom Bauen der Seite bis zum ersten gezeichneten 3D-Bild (null = noch nicht).</summary>
    public double? ErstesBildMs { get; private set; }

    /// <summary>Vom letzten Anhaengen (Seite gezeigt) bis zum ersten 3D-Bild danach (null = noch nicht).</summary>
    public double? OeffnenMs { get; private set; }

    /// <summary>true = OpenGL steht, false = Ersatz (Ortsliste) ohne 3D.</summary>
    public Task<bool> GlEntschieden => _glEntschieden.Task;

    private bool IsAttachedToVisualTree() => TopLevel.GetTopLevel(this) is not null;

    public bool OrtslisteSichtbar => _ortsliste.IsVisible;

    /// <summary>
    /// Ebene an die Groesse anpassen: Ortsliste hoechstens 300 breit; ist Platz fuer Liste und untere
    /// Karte nebeneinander (PC, Handy quer), reicht die Liste bis unten und die Karte wird schmaler,
    /// sonst bleibt die Liste ueber der Karte. Der Text der unteren Karte bekommt hoechstens ein
    /// Viertel der Hoehe, damit die Knoepfe am Handy quer nie aus dem Bild rutschen.
    /// </summary>
    private long _zeitenStand = -1;
    private long _zeitenUm;

    /// <summary>
    /// Nachtrag 1 zu P7-13 (Wunsch 4): Bildzeiten alle 10 s (und beim Verlassen) nach spiel_bilder.log im
    /// Datenordner schreiben, im Hintergrund; "Problem melden" zeigt die Datei mit.
    /// </summary>
    private void ZeitenSchreiben(bool sofort)
    {
        var zeiten = Flaeche.Zeiten;
        if (zeiten.Gesamt == _zeitenStand || (!sofort && Stopwatch.GetElapsedTime(_zeitenUm).TotalSeconds < BildZeiten.FensterSekunden))
        {
            return;
        }
        _zeitenStand = zeiten.Gesamt;
        _zeitenUm = Stopwatch.GetTimestamp();
        var text = zeiten.Text();
        string pfad;
        try
        {
            pfad = Path.Combine(Core.Daten.Ablage.Datenordner(), BildZeiten.DateiName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return;
        }
        _ = Task.Run(() =>
        {
            try
            {
                File.WriteAllText(pfad, text);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // nur Messung: ohne Datei geht es weiter
            }
        });
    }

    /// <summary>Verdeckte Hoehe oben (bis unter die Kopfzeile) und unten (ab der Textkarte) an die Flaeche geben.</summary>
    private void LayoutGezaehlt(object? sender, EventArgs e) => Flaeche.LayoutGezaehlt();

    /// <summary>Weisung P7-15: Layout der Spielseite messen (Zeit gehoert zur Luecke vor dem naechsten Bild).</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var beginn = Stopwatch.GetTimestamp();
        var groesse = base.MeasureOverride(availableSize);
        Flaeche.LayoutGemessen(Stopwatch.GetElapsedTime(beginn).TotalMilliseconds);
        return groesse;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var beginn = Stopwatch.GetTimestamp();
        var groesse = base.ArrangeOverride(finalSize);
        Flaeche.LayoutGemessen(Stopwatch.GetElapsedTime(beginn).TotalMilliseconds);
        return groesse;
    }

    /// <summary>
    /// Phase 12 Welle 1: ragt die untere Karte unten aus der Seite (viele Knoepfe, grosse Schrift, schmales Handy), wird die
    /// Textrolle darueber kuerzer (der Text rollt, die Knoepfe bleiben ganz im Bild); hoechstens bis 40 Punkte.
    /// </summary>
    private void ZeileKuerzen()
    {
        var hoehe = Ebene.Bounds.Height;
        var ueber = _unten.Bounds.Bottom - hoehe;
        // Welle A 0.99.0 (Sammelliste 399): seit die Knoepfe des Orts eine eigene Zeile ueber Handy und Pfeil haben, ist die
        // Karte hoeher; am schmalen Handy hoch reichte sie mit offenem Hinweis bis ueber die Mitte der 3D-Flaeche (Gesten in der
        // Mitte trafen den Text). Im Hochformat wird die Textrolle darum auch kuerzer, bis die Karte unter der Mitte endet
        // (hoechstens bis 40); quer bleibt es wie bisher
        var ueberMitte = Ebene.Bounds.Width < hoehe ? (hoehe / 2) + 8 - _unten.Bounds.Top : 0;
        if (!_unten.IsVisible || !_zeileRolle.IsVisible || hoehe <= 0 || (ueber <= 0.5 && ueberMitte <= 0.5))
        {
            return;
        }
        var neu = Math.Max(40, Math.Floor(_zeileRolle.Bounds.Height - Math.Max(ueber, ueberMitte)));
        if (neu < _zeileRolle.MaxHeight - 0.5)
        {
            _zeileRolle.MaxHeight = neu;
            return;
        }
        if (ueber <= 0.5)
        {
            return;
        }
        // Phase 12 Welle 2: der Text ist schon so kurz wie moeglich, dann rollen die Knoepfe (rechts Platz fuer die Leiste)
        var knoepfe = Math.Max(60, Math.Floor(_knoepfeRolle.Bounds.Height - ueber));
        if (_zeileRolle.IsVisible && knoepfe < _knoepfeRolle.MaxHeight - 0.5)
        {
            _knoepfeRolle.MaxHeight = knoepfe;
            _knoepfe.Margin = new Thickness(0, 0, Dialog.RandFuerLeiste, 0);
        }
    }

    /// <summary>Phase 12 Welle 2: Knoepfe wieder ohne Rolle (neue Knoepfe oder neue Groesse).</summary>
    private void KnoepfeVoll()
    {
        _knoepfeRolle.MaxHeight = double.PositiveInfinity;
        _knoepfe.Margin = default;
    }

    /// <summary>
    /// Hoechste Hoehe der Textrolle ohne Kuerzung (ein Viertel der Seite). Welle A 1.6.0 (Sammelliste 444): mit der Handlung ist der
    /// Hinweis eine kurze Zeile (hoechstens zwei Zeilen hoch, der Rest rollt).
    /// </summary>
    private double ZeileHoehe => HandlungModus
        ? Math.Min(Math.Max(40, Ebene.Bounds.Size.Height / 4), Math.Max(40, Math.Ceiling(_zeile.FontSize * 2.8)))
        : Math.Max(40, Ebene.Bounds.Size.Height / 4);

    private void FreiSetzen()
    {
        if (_kopf.TranslatePoint(new Point(0, _kopf.Bounds.Height), Flaeche) is { } oben
            && _unten.TranslatePoint(default, Flaeche) is { } unten && Flaeche.Bounds.Height > 1)
        {
            // Welle A 1.13.0 (Sammelliste 464): oben endet der freie Bereich unter Uhr und Hinweiszeile (die tiefere zaehlt)
            var obenY = HinweisObenUnterkante() is { } h ? Math.Max(oben.Y, h) : oben.Y;
            Flaeche.Frei = (Math.Clamp(obenY, 0, Flaeche.Bounds.Height), _unten.IsVisible ? Math.Clamp(Flaeche.Bounds.Height - unten.Y, 0, Flaeche.Bounds.Height) : 0);
            // Welle A 0.99.0 (Sammelliste 399): links und rechts neben der mittigen Leiste ist unten Platz fuer die Daumen
            Flaeche.LeisteX = _unten.IsVisible ? (unten.X, unten.X + _unten.Bounds.Width) : (0, 0);
        }
        DaumenSetzen();
        // Welle A 1.9.0 (Sammelliste 450): Bearbeiten-Modus „Knöpfe anordnen“ folgt Groesse und Drehung (nur bei einer Aenderung)
        AnordnenLegen();
    }

    private void Anordnen()
    {
        var groesse = Ebene.Bounds.Size;
        if (groesse.Width <= 0 || groesse.Height <= 0)
        {
            return;
        }
        _ortsliste.Width = Math.Max(0, Math.Min(OrtslisteBreite, groesse.Width - Rand));
        var nebeneinander = groesse.Width >= (2 * OrtslisteBreite) + (3 * Rand);
        Grid.SetRowSpan(_mitte, nebeneinander ? 2 : 1);
        _unten.MaxWidth = nebeneinander && _ortsliste.IsVisible
            ? Math.Min(UntenBreite, groesse.Width - _ortsliste.Width - (2 * Rand))
            : UntenBreite;
        _zeileRolle.MaxHeight = ZeileHoehe;
        KnoepfeVoll();
    }

    public bool ErsatzSichtbar => _ersatz.IsVisible;

    /// <summary>Sichtbare Namensschilder ueber der Stadt (Start-Test, Fotos).</summary>
    public int SchilderSichtbar => _schildKnoepfe.Values.Count(k => k.IsVisible);

    /// <summary>W8b (Start-Test): hat das Haus ohne Ort (Stellwerk) ein Namensschild?</summary>
    public bool HatSchild(string name) => _schildKnoepfe.ContainsKey("zier:" + name);

    /// <summary>
    /// Gegenprobe Patch A 0.75.1 (Sammelliste 343): die Ortsliste bleibt beim Betreten offen wie bis A 0.75.0. Je Seite (nicht
    /// statisch, nicht AsyncLocal): die Seite aktualisiert sich auch aus Rueckrufen des Dispatchers, in die ein AsyncLocal nicht
    /// immer mitkommt (Lehre Start-Test: Gegenprobe am PC einmal nicht erkannt).
    /// </summary>
    internal bool OrtslisteAltFuerTests { get; set; }

    /// <summary>Patch A 0.75.1 (Start-Test 343): ist der Knopf „Orte“ zum Oeffnen und Schliessen der Ortsliste zu sehen?</summary>
    public bool OrteKnopfSichtbar => _orteKnopf.IsVisible;

    public void OrtslisteZeigen(bool sichtbar)
    {
        // Welle A 0.80.0 (P12-258): mit 3D ist das Ortsmenue in die Karte im Handy gezogen; die Liste gibt es nur noch ohne 3D
        _ortsliste.IsVisible = (sichtbar && OrtslisteAltFuerTests) || _ersatz.IsVisible;
        BusZeitenSetzen();
    }

    /// <summary>Ohne OpenGL: Hinweis und Ortsliste statt der 3D-Flaeche (Plan D3).</summary>
    public void ErsatzZeigen()
    {
        _ersatz.IsVisible = true;
        _ortsliste.IsVisible = true;
        _flaecheRahmen.IsVisible = false;
        _schilder.IsVisible = false;
        _glEntschieden.TrySetResult(false);
        EbeneSetzen();
        Beschriften();
    }

    /// <summary>Start-Test: Ersatzansicht vorfuehren (und wieder zurueck), ohne OpenGL abzuschalten.</summary>
    public void ErsatzVorfuehren(bool an)
    {
        _ersatzErzwungen = an;
        _ersatz.IsVisible = an || !Flaeche.GlBereit;
        _ortsliste.IsVisible = an || _ersatz.IsVisible;
        _flaecheRahmen.IsVisible = !_ersatz.IsVisible;
        _schilder.IsVisible = !_ersatz.IsVisible;
        EbeneSetzen();
        Beschriften();
    }

    /// <summary>Esc und Zurueck-Taste: aus dem Buero zur Stadt, aus der Stadt "Spiel verlassen".</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Spiel is { ZugszeneAktiv: true })
        {
            // Welle A 1.22.0 (E1, Weisung P12-466 angenommen): waehrend der Szene am Bahnhof tun Tasten nichts (auch Esc)
            e.Handled = true;
            return;
        }
        if (_anordnen is not null)
        {
            // Welle A 1.9.0: im Bearbeiten-Modus ist das Spiel angehalten (keine Spieltasten); Esc bricht ab
            if (e.Key == Key.Escape && !e.Handled)
            {
                e.Handled = true;
                AnordnenEnde(false);
            }
            return;
        }
        if (e.Key == Key.Escape && !e.Handled && _auswahl is { IsVisible: true })
        {
            // Welle A 1.6.0: Esc schliesst zuerst die Auswahl der Handlungen
            e.Handled = true;
            AuswahlZu();
        }
        else if (e.Key == Key.Escape && !e.Handled)
        {
            Zurueck(this, e);
        }
        else if (!e.Handled && e.Source is not TextBox && e.KeyModifiers == KeyModifiers.None && Tafel is not { IsVisible: true }
            && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) == Core.Spiel.Probe.Tastenbelegung.Handeln
            && HandelnTasteRunter())
        {
            // Welle A 1.6.0 (Sammelliste 444): F = Handlung hier, gehalten die Auswahl (frei belegbar)
            e.Handled = true;
        }
        else if (!e.Handled && e.Source is not TextBox && e.KeyModifiers == KeyModifiers.None && Tafel is not { IsVisible: true }
            && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) == Core.Spiel.Probe.Tastenbelegung.Hinweis
            && HinweisObenAn)
        {
            // Welle A 1.13.0 (Sammelliste 464, Nico 3a): H zeigt den ganzen Hinweis oben und schliesst ihn wieder (frei belegbar)
            e.Handled = true;
            HinweisObenTippen();
        }
        else if (!e.Handled && e.Source is not TextBox && e.KeyModifiers == KeyModifiers.None
            && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) == Core.Spiel.Probe.Tastenbelegung.Auftraege
            && Spiel is { Einrichten: false })
        {
            e.Handled = true;
            _ = QuestlogZeigenAsync();
        }
        else if (!e.Handled && e.Source is not TextBox && e.KeyModifiers == KeyModifiers.None && Tafel is not { IsVisible: true }
            && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) is { } aufgabe && HaltungAusfuehren(aufgabe))
        {
            // Welle A 0.93.0: Leertaste springt, C duckt, X kriecht (frei belegbar)
            e.Handled = true;
        }
        else if (!e.Handled && e.Source is not TextBox && e.KeyModifiers == KeyModifiers.None && Tafel is not { IsVisible: true }
            && Flaeche.GehTaste(e.Key, true))
        {
            // Welle A 0.95.0 (Sammelliste 385): W/A/S/D gehen, solange sie gehalten werden (frei belegbar)
            e.Handled = true;
        }
    }

    /// <summary>Welle A 0.95.0: eine Gehtaste losgelassen (immer, auch mit Umschalt- oder Strg-Taste dazu).</summary>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (Flaeche.GehTaste(e.Key, false))
        {
            e.Handled = true;
        }
        else if (Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) == Core.Spiel.Probe.Tastenbelegung.Handeln && HandelnTasteHoch())
        {
            e.Handled = true;
        }
    }

    private TopLevel? _fokusFenster;

    /// <summary>Welle A 0.95.0: verliert das Fenster den Fokus (Alt+Tab), gelten alle Gehtasten als losgelassen.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _fokusFenster = TopLevel.GetTopLevel(this);
        if (_fokusFenster is Window fenster)
        {
            fenster.Deactivated += FensterInaktiv;
        }
    }

    /// <summary>Welle A 0.95.0: die Seite verschwindet (anderer Bereich, Spiel verlassen): Tasten los, Halt schreiben.</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        VulkanMessung.SpielVerlassen();
        if (_fokusFenster is Window fenster)
        {
            fenster.Deactivated -= FensterInaktiv;
        }
        _fokusFenster = null;
        Flaeche.GehTastenLos();
        Spiel?.FreiHalt();
    }

    private void FensterInaktiv(object? sender, EventArgs e) => Flaeche.GehTastenLos();

    /// <summary>Start-Test: wie das Ereignis „Fenster nicht mehr vorn“ (Alt+Tab), das sich von aussen nicht ausloesen laesst.</summary>
    internal void FokusVerlorenFuerMessung() => FensterInaktiv(this, EventArgs.Empty);

    private void Zurueck(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (Spiel is { ZugszeneAktiv: true })
        {
            // Welle A 1.22.0 (E1): die Zurueck-Taste tut waehrend der Szene am Bahnhof nichts, das Spiel bleibt offen
            return;
        }
        if (_anordnen is not null)
        {
            // Welle A 1.9.0: Zurueck-Taste im Bearbeiten-Modus = „Abbrechen“
            AnordnenEnde(false);
            return;
        }
        if (Tafel is { IsVisible: true } tafel && tafel.Zurueck())
        {
            return;
        }
        if (Spiel is { Einrichten: true } einrichten)
        {
            einrichten.EinrichtenUmschalten();
        }
        else if (Spiel is { ImInnenraum: true } spiel)
        {
            spiel.Verlassen();
        }
        else
        {
            _verlassen();
        }
    }

    /// <summary>Welle A 0.67.0: Bus-Zeilen der Ortsliste je Ort (Teil, Zeiten, Knopf).</summary>
    private readonly Dictionary<string, (StackPanel Teil, TextBlock Zeit, Button Knopf)> _busZeilen = new(StringComparer.Ordinal);

    private string _busSchluessel = "";

    /// <summary>Start-Test: Zeiten beim naechsten Zeigen neu rechnen (Messpunkt wiederholbar).</summary>
    public void BusZeitenVergessen() => _busSchluessel = "";

    /// <summary>Start-Test: steht beim Ort der Knopf „Mit dem Bus“?</summary>
    public bool BusKnopfSichtbar(string ort) => _ortsliste.IsVisible && _busZeilen.TryGetValue(ort, out var z) && z.Teil.IsVisible && z.Knopf.IsEnabled;

    /// <summary>
    /// Zeiten „zu Fuss / mit dem Bus“ der sichtbaren Ortsliste neu rechnen, wenn sich Tag, Uhr, Ort oder Stelle geaendert haben
    /// (ohne Haltestelle nichts; die Wege zu Fuss rechnet das Laufraster, darum nur bei Bedarf).
    /// </summary>
    private void BusZeitenSetzen()
    {
        if (Spiel is not { } spiel || !_ortsliste.IsVisible)
        {
            return;
        }
        var jetzt = spiel.Jetzt;
        var schluessel = spiel.Linie is null ? "-" : string.Join("|", jetzt.Tag, jetzt.Uhr, jetzt.Ort, spiel.ImFreien, spiel.Geht,
            spiel.ImFreien ? spiel.FigurX.ToString(CultureInfo.InvariantCulture) + "," + spiel.FigurZ.ToString(CultureInfo.InvariantCulture) : "");
        if (schluessel == _busSchluessel)
        {
            return;
        }
        _busSchluessel = schluessel;
        foreach (var (id, (teil, zeit, knopf)) in _busZeilen)
        {
            var lohnt = spiel.Linie is null || spiel.Geht ? null : spiel.BusLohnt(id);
            teil.IsVisible = lohnt is not null;
            if (lohnt is { } l)
            {
                zeit.Text = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.BusZeiten, l.ZuFuss, l.Bus);
                Avalonia.Automation.AutomationProperties.SetName(knopf,
                    string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.MitDemBusName, spiel.Name(id), l.Bus));
            }
        }
    }

    private void ListeBauen()
    {
        if (Spiel is not { } spiel)
        {
            return;
        }
        // neue Szene (Fest, Jahreszeit): auch ihre erste Wegsuche im Hintergrund
        using var _ = FadenWaechter.Abschnitt("neue Szene: Ortsliste und Schilder");
        spiel.WegsucheAnwaermen();
        OrtslisteBauen(spiel);
        SchilderBauen(spiel);
    }

    /// <summary>Erster Teil von <see cref="ListeBauen"/>: die Ortsliste (Knoepfe "Hingehen" und "Mit dem Bus").</summary>
    private void OrtslisteBauen(StadtSpiel spiel)
    {
        _liste.Children.Clear();
        foreach (var ort in spiel.Szene.Orte)
        {
            var id = ort.Id;
            var knopf = Schrift.Knopf(SpielProbeTexte.Hingehen);
            knopf.Click += (_, _) =>
            {
                spiel.GeheZu(id);
                if (_ersatz.IsVisible)
                {
                    // ohne 3D sofort ankommen (die Wegzeit zaehlt trotzdem)
                    spiel.SofortAnkommen();
                }
                Flaeche.AnfordernBild();
            };
            // Welle A 0.67.0 (Sammelliste 302, Nico 5a): Zeiten und Knopf „Mit dem Bus“, nur wenn der Bus schneller ist
            var busZeit = Schrift.Text("", "Klein");
            busZeit.TextWrapping = TextWrapping.Wrap;
            var bus = Schrift.Knopf(SpielProbeTexte.MitDemBus);
            bus.Click += (_, _) =>
            {
                spiel.MitBusZu(id);
                if (_ersatz.IsVisible)
                {
                    spiel.SofortAnkommen();
                }
                Flaeche.AnfordernBild();
            };
            var busTeil = new StackPanel { Spacing = 4, IsVisible = false, Children = { busZeit, bus } };
            _busZeilen[id] = (busTeil, busZeit, bus);
            _liste.Children.Add(new StackPanel { Spacing = 4, Children = { Schrift.Text(ort.Name, "Normal", FontWeight.SemiBold), knopf, busTeil } });
        }
        _busSchluessel = "";
        BusZeitenSetzen();
    }

    /// <summary>
    /// Zweiter Teil von <see cref="ListeBauen"/> (Welle A 1.41.0, Weisung P12-548 Punkt 2: beim Betreten mit einer Pause davor):
    /// die Namensschilder der Haeuser.
    /// </summary>
    private void SchilderBauen(StadtSpiel spiel)
    {
        SchilderAbbauen();
        foreach (var (id, name, gehe) in SchilderListe(spiel))
        {
            SchildAnlegen(id, name, gehe);
        }
        SchilderSetzen();
    }

    /// <summary>
    /// Patch A 1.42.0 (Weisung P12-557 Punkt 2): beim Betreten dieselben Schilder in derselben Reihenfolge, aber in Stuecken von
    /// hoechstens <see cref="SchilderStueckMs"/>; dazwischen darf der Oberflaechen-Faden zeichnen (vorher ein Stueck, lokal 82 ms,
    /// am S24 vermutlich das Stueck von 309 ms). Die Schilder sind bis zum Ende des Vorladens ohnehin unsichtbar. Wechselt das Spiel
    /// in einer Pause, hat <see cref="ListeBauen"/> die Schilder schon fuer das neue Spiel gebaut: dann hier nichts mehr.
    /// </summary>
    private async Task SchilderBauenInStueckenAsync(StadtSpiel spiel)
    {
        SchilderAbbauen();
        var beginn = Stopwatch.GetTimestamp();
        foreach (var (id, name, gehe) in SchilderListe(spiel))
        {
            if (Stopwatch.GetElapsedTime(beginn).TotalMilliseconds >= SchilderStueckMs)
            {
                await AtmenAsync();
                beginn = Stopwatch.GetTimestamp();
            }
            if (!ReferenceEquals(Spiel, spiel))
            {
                return;
            }
            SchildAnlegen(id, name, gehe);
        }
        SchilderSetzen();
    }

    /// <summary>Patch A 1.42.0: so lange baut das Betreten am Stueck an den Schildern.</summary>
    public const double SchilderStueckMs = 8;

    private void SchilderAbbauen()
    {
        foreach (var alt in _schildKnoepfe.Values)
        {
            _schilder.Children.Remove(alt);
        }
        _schildKnoepfe.Clear();
        _schildGroessen.Clear();
    }

    /// <summary>
    /// W8b (Nico 3a): auch Haeuser ohne Ort (Stellwerk) tragen ein Schild; nicht betretbar, ein Tippen fuehrt die Figur nur ans
    /// Ende ihres Gehwegs an der Strasse.
    /// </summary>
    private static List<(string Id, string Name, Action Gehe)> SchilderListe(StadtSpiel spiel) =>
        [.. spiel.Szene.Orte.Select(o => (o.Id, o.Name, (Action)(() => spiel.GeheZu(o.Id))))
            .Concat(spiel.Szene.Zierhaeuser.Select(z => (ZierId(z), z.Name, (Action)(() => spiel.GeheZu(z.GehX, z.GehZ)))))];

    private void SchildAnlegen(string id, string name, Action gehe)
    {
        var text = new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.NoWrap }.Groesse("Klein");
        text.Farbe(TextBlock.ForegroundProperty, "Pinsel.text");
        var schild = new Button
        {
            Content = text,
            Padding = new Thickness(10, 4),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            IsVisible = false,
        };
        schild.Farbe(Button.BackgroundProperty, "Pinsel.card").Farbe(Button.BorderBrushProperty, "Pinsel.border_hi");
        Avalonia.Automation.AutomationProperties.SetName(schild, name);
        schild.Click += (_, _) =>
        {
            gehe();
            Flaeche.AnfordernBild();
        };
        _schildKnoepfe[id] = schild;
        _schilder.Children.Add(schild);
    }

    /// <summary>Schluessel des Schilds eines Hauses ohne Ort (kann nie eine Ort-id sein).</summary>
    private static string ZierId(StadtZierhaus z) => "zier:" + z.Name;

    /// <summary>Namensschilder ueber die Haeuser setzen (je Bild); nur ganz sichtbare Schilder zeigen.</summary>
    private void SchilderSetzen()
    {
        if (Spiel is not { } spiel || Flaeche.AktuelleKamera is not { } kamera)
        {
            return;
        }
        var breite = (float)Flaeche.Bounds.Width;
        var hoehe = (float)Flaeche.Bounds.Height;
        var skalierung = Math.Max(1, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
        foreach (var ort in spiel.Szene.Orte.Select(o => (o.Id, o.Schild, o.KastenMin, o.KastenMax))
            .Concat(spiel.Szene.Zierhaeuser.Select(z => (Id: ZierId(z), z.Schild, z.KastenMin, z.KastenMax))))
        {
            if (!_schildKnoepfe.TryGetValue(ort.Id, out var schild))
            {
                continue;
            }
            if (spiel.ImInnenraum || !Flaeche.GlBereit || _ersatz.IsVisible || kamera.Bildpunkt(ort.Schild, breite, hoehe) is not { } p)
            {
                schild.IsVisible = false;
                continue;
            }
            // Sammelliste 112: ein unsichtbares Schild misst 0 x 0 (Avalonia). Mit dieser Groesse lag es beim
            // ersten Zeigen um die halbe Breite zu weit rechts und galt als ganz sichtbar; ohne weiteres Bild
            // (Bildschleife ruht) blieb es so und ragte ueber den Rand. Darum gilt die zuletzt sichtbar gemessene
            // Groesse (je Schriftgroesse); fehlt sie, wird das Schild einmal sichtbar gemessen.
            var warSichtbar = schild.IsVisible;
            var schrift = ((TextBlock)schild.Content!).FontSize;
            if (warSichtbar || !_schildGroessen.TryGetValue(schild, out var gemerkt) || gemerkt.Schrift != schrift)
            {
                schild.IsVisible = true;
                if (!schild.IsMeasureValid)
                {
                    schild.Measure(Size.Infinity);
                }
                gemerkt = (schrift, schild.DesiredSize);
                _schildGroessen[schild] = gemerkt;
            }
            var w = gemerkt.Groesse.Width;
            var h = gemerkt.Groesse.Height;
            // auf ganze Bildpunkte gerundet und nur bei einer Aenderung gesetzt: jede neue Lage ordnet die
            // Ebene neu an (Wunsch 4, Nachtrag 1 zu P7-13)
            var links = Math.Round((p.X - (w / 2)) * skalierung) / skalierung;
            var oben = Math.Round((p.Y - h) * skalierung) / skalierung;
            // Nachtrag 1 zu P7-13 (Wunsch 2): nah an der Figur liegt das Schild eines Hauses oft ueber dem
            // Bild; steht das Haus (Mitte der Front am Boden) im freien Bereich, haengt das Schild oben an dessen Rand
            var frei = Flaeche.Frei.Oben;
            if (oben < frei && kamera.Bildpunkt(new System.Numerics.Vector3((ort.KastenMin.X + ort.KastenMax.X) / 2, 0, ort.KastenMax.Z), breite, hoehe) is { } front
                && front.Y >= frei + h && front.Y <= hoehe - Flaeche.Frei.Unten)
            {
                oben = Math.Round(frei * skalierung) / skalierung;
            }
            var sichtbar = links >= 0 && oben >= 0 && links + w <= breite && oben + h <= hoehe;
            if (schild.IsVisible != sichtbar)
            {
                schild.IsVisible = sichtbar;
            }
            if (!warSichtbar && !sichtbar)
            {
                continue;
            }
            if (Canvas.GetLeft(schild) != links)
            {
                Canvas.SetLeft(schild, links);
            }
            if (Canvas.GetTop(schild) != oben)
            {
                Canvas.SetTop(schild, oben);
            }
            // Sammelliste 162: bis zum naechsten Layout-Durchgang behielt ein gerade gezeigtes oder verschobenes
            // Schild seine alte Lage (nach dem Verkleinern des Fensters ueber dem Rand); darum gleich dort anordnen
            if (sichtbar && schild.Bounds != new Rect(links, oben, w, h))
            {
                if (!schild.IsMeasureValid)
                {
                    schild.Measure(Size.Infinity);
                }
                schild.Arrange(new Rect(links, oben, w, h));
            }
        }
    }

    /// <summary>Welle Grafik G1 (Weisung P12-182): Werte der gemerkten Grafikstufe an die Stadt geben (ohne Merker Mittel).</summary>
    internal void GrafikAnwenden()
    {
        Flaeche.GrafikWerte = Core.Spiel.Probe.Grafikstufen.Aktuell(Programm.Zustand.Werte);
        // Welle Ruckeln 2 (Punkt 6, Nico 1a): Stufe fuer die Aufloesung am Mac (nur Niedrig und Mittel in logischen Bildpunkten)
        Flaeche.MacStufe = Core.Spiel.Probe.Grafikstufen.Lesen(Programm.Zustand.Werte) ?? Core.Spiel.Probe.Grafikstufe.Mittel;
        // Welle G1 A 1.43.0 (Nico 1a 2a): Anpassung an Waerme und Last nach dem Schalter in den Optionen (Vorgabe an)
        Flaeche.Anpassung.An = !StadtFlaeche.AnpassungGesperrt && Core.Spiel.Probe.Lastanpassung.Lesen(Programm.Zustand.Werte);
        StadtFlaeche.AnpassungImSpiel = Flaeche.Anpassung;
    }

    /// <summary>
    /// Welle Grafik G1 (Nico 4 = b): fehlt der Merker <c>grafik_stufe</c> (erster Start, auch nach dem Update), einmal die
    /// Stufe nach dem Geraet waehlen (<see cref="Core.Spiel.Probe.Grafikstufen.Automatisch"/>) und merken; danach nie von
    /// allein aendern. Rueckgabe: die Wahl (null = Merker war schon da oder Grafik noch nicht gestartet).
    /// </summary>
    internal Core.Spiel.Probe.Grafikstufen.Wahl? GrafikErsterStart()
    {
        if (!Flaeche.GlBereit)
        {
            return null;
        }
        var geraet = Core.Spiel.Probe.Grafikstufen.DiesesGeraet(Flaeche.GlRenderer, Core.Diagnose.Hardware.Plattform?.Invoke().Modell);
        if (Core.Spiel.Probe.Grafikstufen.Lesen(Programm.Zustand.Werte) is not null)
        {
            // Welle G1 A 1.43.0 (Nico 3a): einmal nach dem Update die Geraeteliste auf eine automatisch gewaehlte Stufe anwenden
            if (Programm.Zustand.Werte[Core.Spiel.Probe.Grafikstufen.SchluesselListe] is null && !Programm.Zustand.Einstellungen.NurAnzeige)
            {
                var geaendert = false;
                Programm.Zustand.Aendere(w => geaendert = Core.Spiel.Probe.Grafikstufen.NachListe(w, geraet));
                if (geaendert)
                {
                    GrafikAnwenden();
                }
            }
            return null;
        }
        var wahl = Core.Spiel.Probe.Grafikstufen.Automatisch(geraet);
        if (!Programm.Zustand.Einstellungen.NurAnzeige)
        {
            // Patch A 1.20.4 (Weisung P12-457 Punkt 1): als automatische Wahl merken (eine eigene Wahl in den Optionen loescht den Merker)
            Programm.Zustand.Aendere(w =>
            {
                Core.Spiel.Probe.Grafikstufen.AutoWert(w, wahl.Stufe);
                w[Core.Spiel.Probe.Grafikstufen.SchluesselListe] = 1;
            });
        }
        GrafikAnwenden();
        return wahl;
    }

    /// <summary>Patch A 1.20.4: Ergebnis der letzten Pruefung 60 FPS in dieser Sitzung (Start-Test, Tests), null = keine.</summary>
    internal Core.Spiel.Probe.Bildpruefung.Ergebnis? PruefungErgebnis { get; private set; }

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 1, Nico: 30 FPS als Vorgabe an schwachen Geraeten): bei jedem Beschriften. Steht die
    /// Pruefung 60 FPS noch aus (Stufe automatisch gewaehlt, noch nie geprueft), beginnt sie; ist sie fertig, wird das Ergebnis gemerkt
    /// und ein schwaches Geraet bekommt hoechstens 30 Bilder je Sekunde (eine eigene Wahl bleibt immer, <see cref="Core.Spiel.Probe.Grafikstufen.NachPruefung"/>).
    /// </summary>
    private void PruefungTakt()
    {
        if (!Flaeche.GlBereit || Programm.Zustand.Einstellungen.NurAnzeige)
        {
            return;
        }
        if (Flaeche.Pruefung is null)
        {
            if (Core.Spiel.Probe.Grafikstufen.PruefungOffen(Programm.Zustand.Werte))
            {
                Flaeche.Pruefung = new Core.Spiel.Probe.Bildpruefung();
            }
            return;
        }
        if (Flaeche.Pruefung.Fertig is not { } ergebnis)
        {
            return;
        }
        Flaeche.Pruefung = null;
        PruefungErgebnis = ergebnis;
        if (Core.Spiel.Probe.Grafikstufen.PruefungOffen(Programm.Zustand.Werte))
        {
            Programm.Zustand.Aendere(w => Core.Spiel.Probe.Grafikstufen.NachPruefung(w, ergebnis));
            Flaeche.Zeiten.Probe.Add(ergebnis.Text);
        }
        GrafikAnwenden();
    }

    /// <summary>
    /// Sammelliste 452 (Weisung P12-370): Start-Test misst, wie lange die Teile der Tafel brauchen (Summe je Teil ueber alle
    /// Aufrufe, solange gesetzt); null = nicht messen. Nur Bericht, aendert nichts an der Tafel.
    /// </summary>
    internal Dictionary<string, double>? BeschriftenTeile { get; set; }

    private long _teilBeginn;

    private void Teil(string name)
    {
        if (BeschriftenTeile is { } teile)
        {
            var jetzt = Stopwatch.GetTimestamp();
            teile[name] = teile.GetValueOrDefault(name) + Stopwatch.GetElapsedTime(_teilBeginn, jetzt).TotalMilliseconds;
            _teilBeginn = jetzt;
        }
    }

    internal void Beschriften()
    {
        using var _ = FadenWaechter.Abschnitt("Beschriften");
        _teilBeginn = Stopwatch.GetTimestamp();
        var inv = CultureInfo.InvariantCulture;
        var teile = new List<string>();
        if (Flaeche.GlBereit && !_ersatzErzwungen)
        {
            teile.Add(string.Format(inv, SpielProbeTexte.Bilder, Flaeche.BilderJeSekunde));
            teile.Add(Flaeche.GlKurz);
        }
        else if (!_ersatz.IsVisible)
        {
            teile.Add(SpielProbeTexte.GrafikStartet);
        }
        _probeZeile.Text = string.Join(" · ", teile);
        _probeZeile.IsVisible = teile.Count > 0;
        PruefungTakt();
        GrafikAnwenden();
        Teil("Probezeile und Grafik");
        var leistung = Flaeche.GlBereit && !_ersatzErzwungen && Core.Spiel.Probe.Leistungsanzeige.Lesen(Programm.Zustand.Werte);
        _leistungZeile.IsVisible = leistung;
        if (leistung)
        {
            // Welle Grafik G1: dazu die Belastung (RAM, CPU, GPU), sobald eine Sekunde gemessen ist
            var zeile = Core.Spiel.Probe.Leistungsanzeige.Zeile(Flaeche.BilderJeSekunde, Flaeche.LetzteDreiecke, Flaeche.LetzteZeichenaufrufe);
            _leistungZeile.Text = Flaeche.Belastung.Aktuell is { } last ? zeile + "\n" + Core.Spiel.Probe.GrafikTexte.Kurzzeile(last) : zeile;
        }
        Teil("Leistung");
        if (Spiel is not { } spiel)
        {
            _betreten.IsVisible = _zurStadt.IsVisible = _warten.IsVisible = false;
            return;
        }
        // Welle A 0.81.0: Sitzen und Liegen nur mit 3D (ohne 3D Knoepfe wie bis A 0.80.0)
        spiel.OhneDreiDSetzen(_ersatz.IsVisible);
        _kopfzeile.Text = spiel.Kopfzeile;
        // Weisung P12-307 Fund 2: mit „Antippen zum Gehen“ aus verspricht die Tafel kein Antippen (ohne 3D wie immer)
        _zeile.Text = SpielProbeTexte.Tafelzeile(spiel.Zeile, AntippenGilt);
        Teil("Kopf und Zeile");
        HinweisfeldZeigen(spiel);
        // Welle A 1.10.0 (Nico 3c, Hinweis 1a): einmal nach einem Umbau der Wohnung
        UmbauHinweisZeigen(spiel);
        Teil("Hinweisfeld");
        _betreten.IsVisible = spiel.KannBetreten;
        // Phase 13 Welle 5: hinaus geht es nur im Erdgeschoss
        _zurStadt.IsVisible = spiel.ImInnenraum && !spiel.Einrichten && spiel.Etage == 0;
        _warten.IsVisible = spiel.KannWarten;
        OrteKnoepfeSetzen(spiel);
        Teil("Orte-Knoepfe");
        if (spiel.ImInnenraum && _ortsliste.IsVisible && !_ersatz.IsVisible && !OrtslisteAltFuerTests)
        {
            // Patch A 0.75.1 (Sammelliste 343): drinnen gibt es den Knopf „Orte“ nicht; eine offene Ortsliste blieb sonst
            // ohne Knopf zum Schliessen stehen. Sie schliesst sich beim Betreten (ohne 3D bleibt sie, sie ist dort die Bedienung)
            OrtslisteZeigen(false);
        }
        _einrichten.IsVisible = spiel.KannEinrichten;
        IchKnopfSetzen();
        Teil("Ich-Knopf");
        HaltungKnoepfeSetzen();
        Teil("Haltung-Knoepfe");
        if (_einrichten.Content is TextBlock einrichtenText)
        {
            einrichtenText.Text = spiel.Einrichten ? SpielProbeTexte.Fertig : SpielProbeTexte.Einrichten;
        }
        else
        {
            _einrichten.Content = spiel.Einrichten ? SpielProbeTexte.Fertig : SpielProbeTexte.Einrichten;
        }
        TafelBauen(spiel);
        Teil("Tafel bauen");
        BusZeitenSetzen();
        Teil("Buszeiten");
        QuestKnopfSetzen(spiel);
        Teil("Quest-Knopf");
        HandlungSetzen();
        Teil("Handlung");
        QuestZeileSetzen();
        Teil("Quest-Zeile");
    }

    private readonly Button _ichKnopf;

    /// <summary>Sammelliste 402: Huelle des Knopfs „Ich-Sicht“ in der Reihe der mittigen Symbole (zugeklappt unsichtbar).</summary>
    private Panel _ichHuelle = new();

    /// <summary>Welle A 0.92.0: Knopf „Ich-Sicht“ (nur mit 3D, nicht beim Einrichten) mit dem Text nach dem Zustand.</summary>
    private void IchKnopfSetzen()
    {
        _ichKnopf.IsVisible = Flaeche.GlBereit && !_ersatz.IsVisible && Spiel is { Einrichten: false };
        var text = Flaeche.IchAn ? SpielProbeTexte.IchSichtBeenden : SpielProbeTexte.IchSichtKnopf;
        if (_ichKnopf.Content is TextBlock block)
        {
            block.Text = text;
        }
        else
        {
            _ichKnopf.Content = text;
        }
        Avalonia.Automation.AutomationProperties.SetName(_ichKnopf, text);
        HandlungKnoepfeLegen();
        // Sammelliste 402: Text und Sichtbarkeit aendern die gemeinsame Breite der zwei Knoepfe neben den Symbolen
        QuestZeileSetzen();
    }

    /// <summary>Welle A 0.92.0: Start-Test: der Knopf „Ich-Sicht“ (Name, sichtbar, Klick).</summary>
    public Button IchKnopf => _ichKnopf;

    /// <summary>Welle A 0.95.0 (Weisung P12-307): die Tafelzeile, wie sie gerade steht (Start-Test).</summary>
    public string TafelText => _zeile.Text ?? "";

    /// <summary>Weisung P12-307: Antippen gilt, wenn der Schalter an ist oder es keine 3D-Ansicht gibt (Ortsliste).</summary>
    private bool AntippenGilt => Core.Spiel.Gehbedienung.AntippenAn || _ersatz.IsVisible;

    private void HinweisfeldZeigen(StadtSpiel spiel)
    {
        // Welle A 1.13.0 (Sammelliste 464): mit der Handlung steht der Text oben (nicht in der Karte unten); beim Einrichten, ohne
        // 3D und mit dem alten Menue bleibt er offen in der Karte unten (Nico 4a). Gegenprobe HinweisfeldAltFuerTests: Text unten.
        var oben = HinweisObenAn;
        _zeileRolle.IsVisible = !oben;
        _knoepfe.IsVisible = true;
        // Nachbesserung A 1.13.0 (Weisung P12-398, Nico 26.11.2026): „Spiel verlassen“ unten entfaellt, das Spiel verlaesst man nur
        // noch ueber das X oben rechts (in jeder Lage sichtbar); Gegenprobe VerlassenUntenAltFuerTests: Knopf unten wie bisher
        VerlassenKnopf.IsVisible = VerlassenUntenAltFuerTests;
        _ichHuelle.IsVisible = true;
        HinweisObenTakt(spiel);
        UntenSetzen();
        QuestZeileSetzen();
    }

    /// <summary>Knoepfe des Ortes (place_message) und beim Einrichten Auswahl und Karton (wie Python _home_editor).</summary>
    private void TafelBauen(StadtSpiel spiel)
    {
        var karton = spiel.Einrichten ? spiel.ImKarton() : [];
        var schluessel = string.Join("|", spiel.Knoepfe.Select(k => k.Aktion + k.Name)) + "#" + spiel.Einrichten + "#" + spiel.Ausgewaehlt
            + "#" + spiel.AusgewaehltSteht + "#" + (spiel.Vorschau is null) + "#" + string.Join(",", karton.Select(k => k.Stueck))
            + "#" + (spiel.Einrichten ? WohnungSchluessel(spiel) : "") + "#" + Schrift.Gross + "#" + _ersatz.IsVisible + "#" + spiel.AusgewaehltRueckkauf
            + "#" + (_ersatz.IsVisible && spiel.ImInnenraum
                ? string.Join(",", Spielwelt.ErsatzKnoepfe(spiel.Ablauf.Stand, spiel.Ort, [.. spiel.Knoepfe.Select(k => k.Aktion)]).Select(k => k.Aktion))
                    + "#" + string.Join(",", spiel.EtagenErsatzKnoepfe().Select(k => k.Aktion))
                : "");
        if (schluessel == _tafelSchluessel)
        {
            return;
        }
        _tafelSchluessel = schluessel;
        _ortKnoepfe.Children.Clear();
        _ortKnoepfeJeAktion.Clear();
        foreach (var (aktion, name) in spiel.Knoepfe)
        {
            var knopf = Schrift.Knopf(name, true);
            knopf.Click += (_, _) => spiel.Knopf(aktion);
            _ortKnoepfe.Children.Add(knopf);
            _ortKnoepfeJeAktion[aktion] = knopf;
        }
        _ortAktionen.Children.Clear();
        if (_ersatz.IsVisible && !spiel.Einrichten && spiel.ImInnenraum)
        {
            // Phase 12 Welle 1/2: ohne 3D geht die Figur nicht zu den Moebeln; Kleiderschrank, PC, Regal, Bett, Paket,
            // Firma und Feierabend stehen dann immer am Ort (Spielwelt.ErsatzKnoepfe), oben in der Ortsliste
            foreach (var (aktion, name) in Spielwelt.ErsatzKnoepfe(spiel.Ablauf.Stand, spiel.Ort, [.. spiel.Knoepfe.Select(k => k.Aktion)]))
            {
                var knopf = Schrift.Knopf(name, true);
                knopf.Click += (_, _) => Tafel?.AktionAusfuehren(aktion);
                _ortAktionen.Children.Add(knopf);
            }
            // Phase 13 Welle 5: Treppen und Fahrstuehle der Etage ebenso (ohne 3D geht die Figur nicht hin)
            foreach (var (aktion, name) in spiel.EtagenErsatzKnoepfe().Where(k => !spiel.Knoepfe.Any(v => v.Aktion == k.Aktion)))
            {
                var knopf = Schrift.Knopf(name, true);
                knopf.Click += (_, _) => Tafel?.AktionAusfuehren(aktion);
                _ortAktionen.Children.Add(knopf);
            }
        }
        _ortAktionen.IsVisible = _ortAktionen.Children.Count > 0;
        _ortKnoepfe.IsVisible = _ortKnoepfe.Children.Count > 0;
        // neue Knoepfe: Textrolle wieder voll hoch, ZeileKuerzen kuerzt sie beim naechsten Layout, falls noetig
        _zeileRolle.MaxHeight = ZeileHoehe;
        KnoepfeVoll();
        _einrichtenTafel.Children.Clear();
        EinrichtenKnoepfe.Clear();
        _einrichtenTafel.IsVisible = spiel.Einrichten;
        if (!spiel.Einrichten)
        {
            return;
        }
        if (spiel.AusgewaehltName is { } name2)
        {
            _einrichtenTafel.Children.Add(Schrift.Text(SpielProbeTexte.Ausgewaehlt, "Klein", FontWeight.Bold, "Pinsel.muted"));
            _einrichtenTafel.Children.Add(Schrift.Text(name2, "Normal", FontWeight.Bold));
            var reihe = new WrapPanel();
            var drehen = Schrift.Knopf(SpielProbeTexte.Drehen);
            drehen.Click += (_, _) => spiel.Drehen();
            reihe.Children.Add(drehen);
            if (spiel.Vorschau is not null)
            {
                var aufstellen = Schrift.Knopf(SpielProbeTexte.Aufstellen, true);
                aufstellen.Click += (_, _) => spiel.Aufstellen();
                reihe.Children.Add(aufstellen);
            }
            if (spiel.KannUebernehmen)
            {
                // Sammelliste 382 (Weisung P12-298, Nico): Platz bestaetigen, Auswahl aufheben, im Einrichten bleiben
                var uebernehmen = Schrift.Knopf(SpielProbeTexte.Uebernehmen, true);
                uebernehmen.Click += (_, _) => spiel.Uebernehmen();
                reihe.Children.Add(uebernehmen);
                EinrichtenKnoepfe[SpielProbeTexte.Uebernehmen] = uebernehmen;
            }
            if (spiel.AusgewaehltSteht)
            {
                var karton2 = Schrift.Knopf(SpielProbeTexte.InDenKarton);
                karton2.Click += (_, _) => spiel.InDenKarton();
                reihe.Children.Add(karton2);
            }
            if (spiel.AusgewaehltRueckkauf is { } preis)
            {
                // Phase 12 Welle 1 (Nico 3b): jedes Moebel zum halben Preis zurueckverkaufen, mit Rueckfrage
                var euro = Wohnung.GanzeEuro(preis);
                var verkaufen = Schrift.Knopf(PyFormat.Prozent(SpielProbeTexte.Zurueckverkaufen, euro));
                verkaufen.Click += async (_, _) =>
                {
                    if (await Dialog.Zeigen(SpielProbeTexte.VerkaufenTitel, PyFormat.Prozent(SpielProbeTexte.VerkaufenFrage, name2, euro),
                        "Abbrechen", SpielProbeTexte.VerkaufenJa) == 1)
                    {
                        spiel.Verkaufen();
                    }
                };
                reihe.Children.Add(verkaufen);
            }
            _einrichtenTafel.Children.Add(reihe);
        }
        _einrichtenTafel.Children.Add(Schrift.Text(SpielProbeTexte.ImKarton, "Klein", FontWeight.Bold, "Pinsel.muted"));
        if (karton.Count == 0)
        {
            _einrichtenTafel.Children.Add(Schrift.Text(SpielProbeTexte.AllesAusgepackt, "Klein", FontWeight.Normal, "Pinsel.muted"));
        }
        foreach (var (stueck, name) in karton)
        {
            var aufstellen = Schrift.Knopf(SpielProbeTexte.Aufstellen);
            aufstellen.Click += (_, _) => spiel.Waehlen(stueck);
            var reihe = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var text = Schrift.Text(name, "Normal", FontWeight.SemiBold);
            text.VerticalAlignment = VerticalAlignment.Center;
            reihe.Children.Add(text);
            Grid.SetColumn(aufstellen, 1);
            reihe.Children.Add(aufstellen);
            _einrichtenTafel.Children.Add(reihe);
        }
        WohnungKarte(spiel);
    }

    // -- Phase 9 W5 (Weisung P9-11 Teil B, Sammelliste 179): Umziehen beim Einrichten wie Python --------

    /// <summary>Was die Karte "Wohnung" zeigt (neu bauen, wenn sich Wohnung, Geld, Miete oder der Schalter aendern).</summary>
    private static string WohnungSchluessel(StadtSpiel spiel)
    {
        var stand = spiel.Ablauf.Stand;
        return string.Join(",", Py.Str(stand.Wohnung), Py.Str(stand.Geld), Py.Str(stand.Miete), Py.Str(stand.Kaution), spiel.Ablauf.MieteSchalter());
    }

    /// <summary>
    /// Karte "Wohnung" wie Python (fisi_game_gui.py _build_below, mobile/src/spiel.py _home_editor): Untertitel
    /// HOME_SUBTITLE zum Schalter aus Optionen &gt; Spiel, "Du wohnst in: ...", rent_text, Beschreibung der
    /// Wohnung, je groessere Wohnung Name, Beschreibung, Preiszeile (move_texts[0]) und "Umziehen" (nur mit genug
    /// Geld), sonst "Du wohnst schon in der größten Wohnung.".
    /// </summary>
    private void WohnungKarte(StadtSpiel spiel)
    {
        var stand = spiel.Ablauf.Stand;
        if (Wohnung.Bleibe(stand.Wohnung, stand.Inhalt) is not { } jetzt)
        {
            return;
        }
        var miete = spiel.Ablauf.MieteSchalter();
        var teile = _einrichtenTafel.Children;
        teile.Add(Schrift.Text(Wohnung.WohnungTitel, "Klein", FontWeight.Bold, "Pinsel.muted"));
        teile.Add(Schrift.Text(Wohnung.WohnungUntertitel(miete), "Klein", FontWeight.Normal, "Pinsel.muted"));
        teile.Add(Schrift.Text(Wohnung.WohntIn(jetzt), "Normal", FontWeight.Bold));
        if (Wohnung.MietText(stand) is { Length: > 0 } mietText)
        {
            teile.Add(Schrift.Text(mietText, "Klein", FontWeight.Bold, "Pinsel.orange"));
        }
        if (Py.Str(SpielDaten.Get(jetzt, "text", "")) is { Length: > 0 } beschreibung)
        {
            teile.Add(Schrift.Text(beschreibung, "Klein", FontWeight.Normal, "Pinsel.text_dim"));
        }
        var ziele = Wohnung.Umzuege(stand);
        foreach (var ziel in ziele)
        {
            var zeilen = new StackPanel { Spacing = 2 };
            zeilen.Children.Add(Schrift.Text(Py.Str(ziel["name"]), "Normal", FontWeight.SemiBold));
            if (Py.Str(SpielDaten.Get(ziel, "text", "")) is { Length: > 0 } text)
            {
                zeilen.Children.Add(Schrift.Text(text, "Klein", FontWeight.Normal, "Pinsel.muted"));
            }
            zeilen.Children.Add(Schrift.Text(Wohnung.UmzugTexte(stand, ziel, miete).Preis, "Klein", FontWeight.Normal, "Pinsel.text_dim"));
            var knopf = Schrift.Knopf(Wohnung.UmziehenKnopf);
            knopf.IsEnabled = !Py.Wahr(Wohnung.UmzugAngebot(stand, ziel, miete)["fehlt"]);
            knopf.VerticalAlignment = VerticalAlignment.Center;
            var id = ziel["id"];
            knopf.Click += async (_, _) => await UmziehenAsync(spiel, id);
            if (Schrift.Gross)
            {
                // ab 160 % untereinander (lange Namen wie "Loft mit Dachterrasse" sonst getrennt)
                knopf.HorizontalAlignment = HorizontalAlignment.Left;
                zeilen.Children.Add(knopf);
                teile.Add(zeilen);
                continue;
            }
            var reihe = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            reihe.Children.Add(zeilen);
            Grid.SetColumn(knopf, 1);
            reihe.Children.Add(knopf);
            teile.Add(reihe);
        }
        if (ziele.Count == 0)
        {
            teile.Add(Schrift.Text(Wohnung.GroessteWohnung, "Klein", FontWeight.Normal, "Pinsel.text_dim"));
        }
    }

    /// <summary>
    /// _move: den Schalter einmal lesen, mit ihm fragen (move_texts[1]) und umziehen; "Ja" zieht um
    /// (<see cref="StadtSpiel.Umziehen"/>), Fehler stehen in der Zeile.
    /// </summary>
    internal async Task<bool> UmziehenAsync(StadtSpiel spiel, object? wohnung)
    {
        var stand = spiel.Ablauf.Stand;
        if (Wohnung.Bleibe(wohnung, stand.Inhalt) is not { } ziel)
        {
            return false;
        }
        var miete = spiel.Ablauf.MieteSchalter();
        if (await Dialog.Zeigen(Wohnung.UmziehenKnopf, Wohnung.UmzugTexte(stand, ziel, miete).Frage, "Abbrechen", "Ja") != 1)
        {
            return false;
        }
        return spiel.Umziehen(wohnung, miete);
    }
}
