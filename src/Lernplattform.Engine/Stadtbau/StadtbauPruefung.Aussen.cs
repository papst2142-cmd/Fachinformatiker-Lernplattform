using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Stadtbau;

/// <summary>
/// Phase 13 Welle 3 (Weisung P12-18, Plan Abschnitt 4): die Regeln fuer die Stadt aussen als gemeinsame Pruefung fuer
/// Werkzeug, CI und Einbau. Es sind die Regeln, die bisher nur die Tests des Spiels fuer Stadt 1 prueften, gerechnet auf
/// derselben 3D-Szene wie im Spiel (<see cref="StadtSzene.Bauen"/> mit einem Spielstand, in dem alle Orte zu sehen sind):
/// <list type="bullet">
/// <item>jeder Fussweg (Ort und Zierhaus) endet auf einer Strasse (<c>StadtTuerenTests</c>);</item>
/// <item>Gehwegmitte = Tuermitte (hoechstens <see cref="MittigGrenze"/>), der Gehweg beginnt nicht im Haus, die Tuer liegt
/// auf der Wand ihres Hauses (<c>StadtTuerenTests.GehwegMuendetMittig</c>, <c>JedesBetretbareHausHatTuer</c>);</item>
/// <item>jede Laterne steht nach <see cref="Nachtlicht.Regeln"/> am Strassenrand, hoechstens <see cref="LaterneVerschoben"/>
/// von ihrem Wunschplatz und nicht im Lichtraum eines Gleises (<c>StadtDarstellungTests.LaternenNachDenRegeln</c>);</item>
/// <item>der Lichtraum am Bahnuebergang bleibt frei (<see cref="Bahnuebergang.LichtraumHalb"/>), auch von Haeusern, Baeumen
/// und Beeten (<c>StadtDarstellungTests.BahnuebergangLichtraumFrei</c>);</item>
/// <item>Haeuser ueberschneiden sich nicht und stehen nicht auf einer Strasse samt Gehweg; Baeume, Beete und Laternen
/// stehen nicht in einem Haus;</item>
/// <item>alles liegt auf der Karte, jede Strasse hat mindestens zwei Punkte, Gehwege sind 0 bis <see cref="GehwegHoechstens"/>
/// breit, jedes Haus nutzt ein Modell, das es im Spiel gibt;</item>
/// <item>der Paketplatz vor der Wohnung liegt ausserhalb jedes Hauses, neben dem Fussweg und frei von Fest-Deko und Baeumen
/// (<c>SpielSpielweltTests.KartonstapelNebenDerTuer</c>).</item>
/// </list>
/// Fassung 0 ist mit allen Regeln gruen (Test im Werkzeug). Rot sperrt den Export.
/// </summary>
public static partial class StadtbauPruefung
{
    /// <summary>
    /// A 1.52.0 (Weisung P12-688, Werkzeug schneller): Vorrat der Pruefung draussen. Das Werkzeug prueft nach jeder Aenderung die ganze
    /// Stadt; mit dem Vorrat uebernimmt die Szene der Pruefung unveraenderte Hausnetze (Teilbau, gleiche Eingaben = gleiches Netz) und die
    /// Bauprüfung unveraenderter Haeuser. An nur im Werkzeug (<see cref="PruefVorratAn"/> beim Start der Oberflaeche) und in Tests, die es
    /// ausdruecklich wollen (<see cref="MitPruefVorratFuerTests"/>); sonst baut die Pruefung wie bisher alles neu.
    /// </summary>
    public static void PruefVorratAn() => Interlocked.CompareExchange(ref _pruefVorrat, new StadtSzene.Vorrat(), null);

    private static StadtSzene.Vorrat? _pruefVorrat;

    /// <summary>Nur Tests (je Ablauf): die Pruefung nutzt diesen Vorrat (Vergleich mit und ohne).</summary>
    public static StadtSzene.Vorrat? MitPruefVorratFuerTests { get => MitPruefVorrat.Value; set => MitPruefVorrat.Value = value; }
    private static readonly AsyncLocal<StadtSzene.Vorrat?> MitPruefVorrat = new();

    private static StadtSzene.Vorrat? PruefVorratJetzt() => MitPruefVorrat.Value ?? _pruefVorrat;

    /// <summary>Gehwegmitte = Tuermitte (Weisung P8-30, wie <c>StadtTuerenTests.MittigGrenze</c>).</summary>
    public const float MittigGrenze = 0.02f;

    /// <summary>Weiteste Verschiebung einer Laterne laengs der Strasse (Regel "Laternen", Test 0,21 mit Rundung).</summary>
    public const float LaterneVerschoben = 0.21f;

    /// <summary>Breitester erlaubter Gehweg je Strassenseite.</summary>
    public const double GehwegHoechstens = 0.6;

    /// <summary>
    /// So weit darf ein Haus ueber den Rand von Strasse oder Gehweg ragen (Bordstein; das Stellwerk in Stadt 1 steht 0,06
    /// ueber dem Rand der Strasse).
    /// </summary>
    public const float StrassenSpielraum = 0.1f;

    /// <summary>Spielraum der Tuer zur Wand mit CC0-Modellen (wie der Test mit Grafik).</summary>
    public const float WandAbstandModell = 0.4f;

    /// <summary>Tipp zu jedem Fund der Stadtteil-Namen.</summary>
    public const string StadtteilTipp = "Den Stadtteil unter „Stadtteil-Namen“ umbenennen, verschieben oder löschen.";

    private static string Zf(double wert) => wert.ToString("0.##", CultureInfo.GetCultureInfo("de-DE"));


    /// <summary>Alle Regeln aussen fuer eine Fassung (Spielinhalte wie bei <see cref="Inhalt"/>); leer = in Ordnung.</summary>
    /// <summary>Gegenprobe V3b (nur Tests, je Ablauf): die Teile der Pruefung der Reihe nach wie bis A 1.27.0.</summary>
    public static bool NacheinanderFuerTests { get => Nacheinander.Value; set => Nacheinander.Value = value; }
    private static readonly AsyncLocal<bool> Nacheinander = new();

    public static List<StadtbauFund> Aussen(StadtFassung fassung, PyObjekt inhalt, GrafikBibliothek? grafik, PyObjekt? feste = null,
        Func<StadtSzene, IEnumerable<StadtbauFund>>? zusatz = null) => Aussen(fassung, inhalt, grafik, feste, zusatz, null);

    /// <summary>
    /// V3c (Weisung P12-482): wie oben; <paramref name="szeneFertig"/> bekommt die fertig gebaute Szene mit dem Probestand (ohne
    /// Festzeit, Sommer), sobald sie steht, damit ein anderer Teil (Laufzeiten des Werkzeugs) dieselbe Stadt nicht noch einmal
    /// baut. Gerufen hoechstens einmal und nur, wenn die Szene gebaut ist; die Szene wird danach nur noch gelesen.
    /// </summary>
    public static List<StadtbauFund> Aussen(StadtFassung fassung, PyObjekt inhalt, GrafikBibliothek? grafik, PyObjekt? feste,
        Func<StadtSzene, IEnumerable<StadtbauFund>>? zusatz, Action<StadtSzene>? szeneFertig)
    {
        var funde = new List<StadtbauFund>();
        // V3b: nebeneinander rechnet die Pruefung nur auf grossen Karten (Nachladen); auf kleinen kostete es mehr Rechenzeit,
        // als es spart (Messung Stadt 1)
        var nebeneinander = false;
        try
        {
            var welt = Objekt(fassung.Karte["welt"]);
            var (breite, hoehe) = (Py.F(welt["breite"]), Py.F(welt["hoehe"]));
            nebeneinander = !NacheinanderFuerTests && (breite > Stadtteile.AltesFormatBis || hoehe > Stadtteile.AltesFormatBis);
            // Welle K1: Radien und Kurven auf den Daten (kaputtes Feld "radien" = Szene nicht bauen)
            var kurvenHeil = KurvenDaten(welt, funde);
            // Welle Z: falsch gespeicherte Fusswege = Szene nicht bauen
            var fusswegeHeil = FusswegDaten(fassung, breite, hoehe, funde);
            // Welle A 0.54.0: falsch gespeicherte Zebrastreifen (die Szene laesst sie weg, Rot sperrt den Export)
            ZebraDaten(fassung, breite, hoehe, funde);
            // Welle A 0.83.0 (Weisung P12-282): Stadtteil-Namen (nur Anzeige; ein falscher Eintrag fehlt im Spiel, Rot sperrt den Export)
            foreach (var (text, x, z) in Stadtteile.Fehler(fassung.Stadtdaten, breite, hoehe))
            {
                funde.Add(new StadtbauFund(text, StadtteilTipp, true, x, z));
            }
            // Welle A 0.60.0: falsch gespeicherte Ampeln (die Szene laesst sie weg, Rot sperrt den Export)
            AmpelDaten(fassung, breite, hoehe, funde);
            // Welle A 0.61.0: falsch gespeicherte Haltestellen und Parkplaetze
            HaltDaten(fassung, breite, hoehe, funde);
            // Welle A 0.66.0: Gelaende (falsch gespeicherte Huegel zeichnet die Szene nicht, Rot sperrt den Export)
            GelaendeDaten(fassung, breite, hoehe, funde);
            // Sammelliste 264: Farben der Gebaeude (die Szene laesst ungueltige Werte weg, Rot sperrt den Export)
            FarbenDaten(fassung, welt, funde);
            // Welle G5a: Texturwahl der Gebaeude und Boeden (die Szene nimmt ungueltige Werte nicht, Rot sperrt den Export)
            TexturenDaten(fassung, welt, funde);
            if (!DatenPruefen(fassung, welt, breite, hoehe, funde) || !kurvenHeil || !fusswegeHeil)
            {
                // ohne Fussweg baut das Spiel die Stadt nicht: erst diese Funde loesen
                return funde;
            }
        }
        catch (Exception fehler) when (fehler is InvalidDataException or KeyNotFoundException or InvalidCastException or FormatException or ArgumentException)
        {
            funde.Add(new StadtbauFund("Die Stadt lässt sich nicht laden (" + fehler.GetType().Name + ").", "Letzte Änderung rückgängig machen.", true));
            return funde;
        }
        IStadtSicht stadt;
        ISpielSicht stand;
        try
        {
            // Welle Q2: die Quest-Ebene prueft StadtbauPruefung.Inhalt bzw. die Quest-Pruefung des Werkzeugs
            stadt = SpielKern.Regeln.Stadt(fassung, fassung.MitKarte(inhalt), nachsichtig: true);
            stand = SpielKern.Regeln.Probestand(stadt.Inhalt);
        }
        catch (Exception fehler) when (fehler is InvalidDataException or IOException or KeyNotFoundException or InvalidCastException or FormatException or OverflowException or SpielFehler or ArgumentException)
        {
            funde.Add(new StadtbauFund("Die Stadt lässt sich nicht laden (" + fehler.GetType().Name + ").", "Letzte Änderung rückgängig machen.", true));
            return funde;
        }
        // V3b (Weisung P12-481): die Szene mit neuem Spielstand (Laternen) entsteht nebenher; Fehler und Funde wie bisher an
        // derselben Stelle (Gegenprobe NacheinanderFuerTests)
        Task<StadtSzene>? neuNebenher = fassung.Laternen.Count == 0 || !nebeneinander ? null : Nebenher.Starten(() =>
        {
            var n = StadtSzene.Bauen(stadt, null, grafik, null, feste);
            n.FertigWarten();
            return n;
        });
        StadtSzene szene;
        try
        {
            szene = StadtSzene.Bauen(stadt, stand, grafik, null, feste, vorrat: PruefVorratJetzt());
            // Engine-Welle A 1.4.0: ein Fehler im Laufraster (entsteht nebenher) bleibt ein Fund wie bisher
            szene.FertigWarten();
        }
        catch (Exception fehler) when (fehler is InvalidOperationException or ArgumentException or KeyNotFoundException or InvalidCastException or IndexOutOfRangeException)
        {
            funde.Add(new StadtbauFund("Die Stadt lässt sich nicht zeichnen (" + fehler.GetType().Name + ").", "Letzte Änderung rückgängig machen.", true));
            neuNebenher?.ContinueWith(t => _ = t.Exception, TaskScheduler.Default);
            return funde;
        }
        if (szeneFertig is not null)
        {
            // V3c: was die Szene erst beim ersten Lesen rechnet und auch der andere Teil liest, vorher rechnen (dann lesen beide nur)
            _ = szene.QuestgeberJeHaus;
            szeneFertig(szene);
        }
        // V3b: die Regeln der Haltestellen (mit „Bus steckt“, der laengsten Regel) nebenher; ihre Funde kommen an ihrer Stelle dazu
        var haltFunde = new List<StadtbauFund>();
        var haltNebenher = !nebeneinander ? null : Nebenher.Starten(() => HaltRegeln(szene, fassung, haltFunde));
        Fusswege(stadt, szene, funde);
        Tueren(stadt, stand, szene, funde);
        // A 1.52.0 (Weisungen P12-677, P12-682): Bauprüfung jedes Hauses (Spiel und Werkzeug dieselbe Funktion); Modellfehler gelb mit Text
        funde.AddRange(szene.Baupruefen().Select(f => new StadtbauFund($"Bauprüfung {f.Art}, „{f.Haus}“: {f.Text}", f.Tipp, !f.Modell, f.Ort.X, f.Ort.Z)));
        // Laternen wie der Test des Spiels mit einem neuen Spielstand (LaternenJeJahresUndFestzeit)
        StadtSzene? neu = null;
        try
        {
            neu = fassung.Laternen.Count == 0 ? szene : neuNebenher is { } t ? t.GetAwaiter().GetResult() : StadtSzene.Bauen(stadt, null, grafik, null, feste);
            neu.FertigWarten();
        }
        catch (Exception fehler) when (fehler is InvalidOperationException or ArgumentException or KeyNotFoundException or InvalidCastException or IndexOutOfRangeException)
        {
            funde.Add(new StadtbauFund("Die Stadt lässt sich nicht zeichnen (" + fehler.GetType().Name + ").", "Letzte Änderung rückgängig machen.", true));
        }
        if (neu is not null)
        {
            Laternen(neu, funde);
        }
        // Phase 13 Welle 4a (Weisung P12-30, Sammelliste 220): auch im spaeten Spielstand (alle Orte zu sehen), sonst
        // rueckt eine Laterne erst spaeter vor die Tuer eines neuen Orts
        if (!ReferenceEquals(neu, szene))
        {
            Laternen(szene, funde, spaet: true);
        }
        // V3b (Weisung P12-481): die weiteren Regelgruppen lesen nur Szene, Stand und Fassung und schreiben je in eine eigene
        // Liste; sie laufen nebeneinander, ihre Funde kommen in der festen Reihenfolge wie bisher dazu (Gegenprobe
        // NacheinanderFuerTests). Was die Szene erst beim ersten Lesen rechnet (Querungen, Questgeber), ist vorher gerechnet.
        if (nebeneinander)
        {
            _ = szene.Querungen;
            _ = szene.QuestgeberJeHaus;
        }
        Gruppen(funde, nebeneinander,
        [
            f => Lichtraum(stadt, stand, szene, fassung, f),
            f => Ueberschneidung(szene, fassung, f),
            f => StrassenAufeinander(fassung, f),
            f => KatalogDraussen(szene, fassung, f),
            f => Paketplatz(stadt, szene, f),
            f => WasserRegeln(stadt, stand, szene, fassung, f),
            f => KurvenRegeln(szene, fassung, f),
            f => BahnRegeln(szene, fassung, f),
            f => KreisverkehrRegeln(szene, fassung, f),
            f => StreckenRegeln(szene, f),
            f => FusswegRegeln(szene, fassung, f),
            f => ZebraRegeln(szene, fassung, f),
            f => AmpelRegeln(szene, fassung, f),
            f =>
            {
                if (haltNebenher is { } h)
                {
                    h.GetAwaiter().GetResult();
                    f.AddRange(haltFunde);
                }
                else
                {
                    HaltRegeln(szene, fassung, f);
                }
            },
            f => GelaendeRegeln(stadt, stand, szene, fassung, f, () =>
            {
                Gelaende.Weglassen = true;
                try
                {
                    return StadtSzene.Bauen(stadt, stand, grafik, null, feste);
                }
                finally
                {
                    Gelaende.Weglassen = false;
                }
            }),
            f => AussehenRegeln(fassung, inhalt, szene, f),
            f => OrtsnamenRegeln(fassung, f),
            // Fund 262 (Weisung P12-122): Regeln nur des Werkzeugs auf derselben Szene (Tueren buendig), das Spiel ruft ohne
            f =>
            {
                if (zusatz is not null)
                {
                    f.AddRange(zusatz(szene));
                }
            },
        ]);
        return funde;
    }

    /// <summary>
    /// V3b: Regelgruppen nebeneinander (je eine eigene Liste), Funde danach in der Reihenfolge der Gruppen; wirft eine Gruppe,
    /// zaehlen wie der Reihe nach nur die Funde davor und der Fehler geht weiter. Mit <see cref="NacheinanderFuerTests"/> oder ohne <paramref name="nebeneinander"/> der Reihe nach.
    /// </summary>
    private static void Gruppen(List<StadtbauFund> funde, bool nebeneinander, IReadOnlyList<Action<List<StadtbauFund>>> gruppen)
    {
        if (NacheinanderFuerTests || !nebeneinander)
        {
            foreach (var g in gruppen)
            {
                g(funde);
            }
            return;
        }
        var listen = new List<StadtbauFund>[gruppen.Count];
        var fehler = new System.Runtime.ExceptionServices.ExceptionDispatchInfo?[gruppen.Count];
        Parallel.For(0, gruppen.Count, i =>
        {
            listen[i] = [];
            try
            {
                gruppen[i](listen[i]);
            }
            catch (Exception e)
            {
                fehler[i] = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e);
            }
        });
        for (var i = 0; i < gruppen.Count; i++)
        {
            funde.AddRange(listen[i]);
            fehler[i]?.Throw();
        }
    }

    /// <summary>
    /// Strassen, Gehwege, Lage auf der Karte, bekannte Modelle und Fusswege mit mindestens zwei Punkten (ohne Szene).
    /// false = ein Fussweg fehlt oder es gibt Laternen ohne Strasse (dann laesst sich die Szene nicht bauen).
    /// </summary>
    private static bool DatenPruefen(StadtFassung fassung, PyObjekt welt, double breite, double hoehe, List<StadtbauFund> funde)
    {
        bool Drauf(double x, double y) => x >= 0 && y >= 0 && x <= breite && y <= hoehe;
        var modelle = new HashSet<string>(StringComparer.Ordinal);
        foreach (var quelle in new[] { Get(fassung.Karte, "modelle"), Get(fassung.Stadtdaten, "neue_modelle") })
        {
            if (quelle is PyObjekt m)
            {
                foreach (var (k, _) in m)
                {
                    modelle.Add(k);
                }
            }
        }
        var nr = 0;
        var bahnNr = 0;
        foreach (var l in ListeOderLeer(welt, "landschaft").OfType<PyObjekt>())
        {
            switch (l["typ"] as string)
            {
                case "bahn":
                    // Welle K2: Punkte der Bahn (StadtbauPruefung.Bahn.cs, Regel 1)
                    BahnDaten(l, ++bahnNr, breite, hoehe, funde);
                    break;
                case "strasse":
                    nr++;
                    var punkte = ListeOderLeer(l, "punkte").OfType<List<object?>>().ToList();
                    if (punkte.Count < 2)
                    {
                        funde.Add(new StadtbauFund($"Straße Nr. {nr} hat weniger als zwei Punkte.", "Straße löschen und neu setzen.", true));
                        break;
                    }
                    foreach (var p in punkte)
                    {
                        if (!Drauf(Py.F(p[0]), Py.F(p[1])))
                        {
                            funde.Add(new StadtbauFund($"Straße Nr. {nr} reicht über den Rand der Karte ({Zf(Py.F(p[0]))}; {Zf(Py.F(p[1]))}).",
                                "Straße zurück auf die Karte schieben.", true, Py.F(p[0]), Py.F(p[1])));
                            break;
                        }
                    }
                    if (Py.Hat(l, "gehweg") && (l["gehweg"] is not (long or double) || Py.F(l["gehweg"]) < 0 || Py.F(l["gehweg"]) > GehwegHoechstens))
                    {
                        funde.Add(new StadtbauFund($"Der Gehweg an Straße Nr. {nr} ist breiter als {Zf(GehwegHoechstens)} oder keine Zahl.",
                            "Eine Breite von 0 bis " + Zf(GehwegHoechstens) + " eintragen.", true, Py.F(punkte[0][0]), Py.F(punkte[0][1])));
                    }
                    break;
                case "gebaeude":
                    var gm = Py.Str(l["modell"]);
                    if (!modelle.Contains(gm))
                    {
                        funde.Add(new StadtbauFund($"Das Haus-Modell „{gm}“ gibt es im Spiel nicht.", "Haus löschen und aus dem Katalog neu setzen.", true, Py.F(l["x"]), Py.F(l["y"])));
                    }
                    if (!Drauf(Py.F(l["x"]), Py.F(l["y"])))
                    {
                        funde.Add(new StadtbauFund($"Ein Haus („{gm}“) liegt außerhalb der Karte.", "Haus zurück auf die Karte schieben.", true, Py.F(l["x"]), Py.F(l["y"])));
                    }
                    // Welle E (Weisung P12-67 Frage 1 = a): Haeuser nur in Vierteln gedreht (sonst zeichnete das Spiel es ungedreht)
                    if (Py.Hat(l, Hausdrehung.Feld) && !Hausdrehung.Erlaubt(l[Hausdrehung.Feld]))
                    {
                        funde.Add(new StadtbauFund($"Das Haus „{gm}“ hat die Drehung " + PythonJson.Text(l[Hausdrehung.Feld]) + " statt 0, 1, 2 oder 3 Vierteln.",
                            "Haus auswählen und mit „Drehen“ neu drehen.", true, Py.F(l["x"]), Py.F(l["y"])));
                    }
                    // Welle A 0.70.0 (Sammelliste 314): feine Drehung nur 15, 30, 45, 60 oder 75 Grad
                    if (Py.Hat(l, Hausdrehung.GradFeld) && !Hausdrehung.GradErlaubt(l[Hausdrehung.GradFeld]))
                    {
                        funde.Add(new StadtbauFund($"Das Haus „{gm}“ hat die feine Drehung " + PythonJson.Text(l[Hausdrehung.GradFeld]) + " statt 15, 30, 45, 60 oder 75 Grad.",
                            "Haus auswählen und mit „Drehen“ neu drehen.", true, Py.F(l["x"]), Py.F(l["y"])));
                    }
                    break;
                case "baum":
                    foreach (var p in ListeOderLeer(l, "punkte").OfType<List<object?>>())
                    {
                        if (!Drauf(Py.F(p[0]), Py.F(p[1])))
                        {
                            funde.Add(new StadtbauFund($"Ein Baum liegt außerhalb der Karte ({Zf(Py.F(p[0]))}; {Zf(Py.F(p[1]))}).", "Baum zurück auf die Karte schieben.", true, Py.F(p[0]), Py.F(p[1])));
                        }
                    }
                    break;
                case "park":
                    if (Py.F(l["w"]) <= 0 || Py.F(l["h"]) <= 0 || !Drauf(Py.F(l["x"]), Py.F(l["y"])) || !Drauf(Py.F(l["x"]) + Py.F(l["w"]), Py.F(l["y"]) + Py.F(l["h"])))
                    {
                        funde.Add(new StadtbauFund("Ein Park liegt nicht ganz auf der Karte.", "Park verschieben oder kleiner machen.", true, Py.F(l["x"]), Py.F(l["y"])));
                    }
                    break;
            }
        }
        foreach (var quelle in new[] { Get(fassung.Karte, "orte"), Get(fassung.Stadtdaten, "neue_orte") })
        {
            foreach (var o in quelle is List<object?> liste ? liste.OfType<PyObjekt>() : [])
            {
                var name = o["name"] as string ?? Py.Str(o["id"]);
                if (!modelle.Contains(Py.Str(o["modell"])))
                {
                    funde.Add(new StadtbauFund($"Das Modell von „{name}“ gibt es im Spiel nicht.", "Bitte CC Bescheid geben.", true, Py.F(o["x"]), Py.F(o["y"])));
                }
                if (!Drauf(Py.F(o["x"]), Py.F(o["y"])))
                {
                    funde.Add(new StadtbauFund($"„{name}“ liegt außerhalb der Karte.", "Haus zurück auf die Karte schieben.", true, Py.F(o["x"]), Py.F(o["y"])));
                }
            }
        }
        nr = 0;
        foreach (var (x, z, _) in fassung.Laternen)
        {
            nr++;
            if (!Drauf(x, z))
            {
                funde.Add(new StadtbauFund($"Laterne Nr. {nr} liegt außerhalb der Karte.", "Laterne zurück auf die Karte schieben.", true, x, z));
            }
        }
        nr = 0;
        foreach (var b in fassung.Beete)
        {
            nr++;
            if (!Drauf(b.X, b.Y))
            {
                funde.Add(new StadtbauFund($"Beet Nr. {nr} liegt außerhalb der Karte.", "Beet zurück auf die Karte schieben.", true, b.X, b.Y));
            }
        }
        var wege = true;
        var namen = new[] { Get(fassung.Karte, "orte"), Get(fassung.Stadtdaten, "neue_orte") }.SelectMany(q => q as List<object?> ?? []).OfType<PyObjekt>()
            .GroupBy(o => Py.Str(o["id"])).ToDictionary(g => g.Key, g => g.First()["name"] as string ?? g.Key, StringComparer.Ordinal);
        var darstellung = Get(fassung.Stadtdaten, "darstellung") as PyObjekt;
        // A 0.43.1 (Weisung P12-39): Schalter "kleingruen" nur true oder false (sonst bliebe unklar, was das Spiel zeichnet)
        if (darstellung is not null && Py.Hat(darstellung, "kleingruen") && darstellung["kleingruen"] is not bool)
        {
            funde.Add(new StadtbauFund("Der Schalter „kleingruen“ hat den Wert " + PythonJson.Text(darstellung["kleingruen"]) + " statt true oder false.",
                "In der Stadt-Datei „kleingruen“ auf true (mit Kleingrün) oder false (ganz frei) setzen.", true));
        }
        // Welle E: Drehung je Ort (darstellung.hausdreh) nur fuer vorhandene Orte und nur 1 bis 3 Viertel
        if (darstellung is not null && Py.Hat(darstellung, Hausdrehung.Abschnitt))
        {
            if (darstellung[Hausdrehung.Abschnitt] is not PyObjekt hd)
            {
                funde.Add(new StadtbauFund("Der Abschnitt „" + Hausdrehung.Abschnitt + "“ ist keine Liste von Orten.", "Bitte CC Bescheid geben.", true));
            }
            else
            {
                foreach (var (id, wert) in hd)
                {
                    if (!namen.ContainsKey(id))
                    {
                        funde.Add(new StadtbauFund($"Die Drehung gilt für den Ort „{id}“, den es in der Stadt nicht gibt.", "Bitte CC Bescheid geben.", true));
                    }
                    else if (!Hausdrehung.Erlaubt(wert) || Py.F(wert) == 0)
                    {
                        funde.Add(new StadtbauFund($"„{namen[id]}“ hat die Drehung " + PythonJson.Text(wert) + " statt 1, 2 oder 3 Vierteln.",
                            "Haus auswählen und mit „Drehen“ neu drehen.", true));
                    }
                }
            }
        }
        // Welle A 0.70.0 (Sammelliste 314): feine Drehung je Ort (darstellung.hausgrad) nur fuer vorhandene Orte, 15 bis 75 Grad
        if (darstellung is not null && Py.Hat(darstellung, Hausdrehung.GradAbschnitt))
        {
            if (darstellung[Hausdrehung.GradAbschnitt] is not PyObjekt hg)
            {
                funde.Add(new StadtbauFund("Der Abschnitt „" + Hausdrehung.GradAbschnitt + "“ ist keine Liste von Orten.", "Bitte CC Bescheid geben.", true));
            }
            else
            {
                foreach (var (id, wert) in hg)
                {
                    if (!namen.ContainsKey(id))
                    {
                        funde.Add(new StadtbauFund($"Die feine Drehung gilt für den Ort „{id}“, den es in der Stadt nicht gibt.", "Bitte CC Bescheid geben.", true));
                    }
                    else if (!Hausdrehung.GradErlaubt(wert))
                    {
                        funde.Add(new StadtbauFund($"„{namen[id]}“ hat die feine Drehung " + PythonJson.Text(wert) + " statt 15, 30, 45, 60 oder 75 Grad.",
                            "Haus auswählen und mit „Drehen“ neu drehen.", true));
                    }
                }
            }
        }
        var zugaenge = new[] { "zugaenge", "zugaenge_neu" }.Select(k => Get(fassung.Stadtdaten, k) as PyObjekt ?? []).SelectMany(z => z)
            .Select(z => (Name: namen.GetValueOrDefault(z.Key, z.Key), Zugang: z.Value))
            .Concat((darstellung is null ? [] : ListeOderLeer(darstellung, "zierwege")).OfType<PyObjekt>().Select(z => (Name: z["name"] as string ?? Py.Str(z["modell"]), Zugang: (object?)z)));
        foreach (var (name, zugang) in zugaenge.Where(z => !z.Name.StartsWith('_')))
        {
            if (zugang is not PyObjekt z || Linie(Get(z, "weg")).Count < 2)
            {
                funde.Add(new StadtbauFund($"„{name}“ hat keinen Fußweg.", "Haus an eine Straße schieben.", true));
                wege = false;
            }
        }
        // Laternen brauchen eine Strasse (sonst baut das Spiel die Stadt nicht)
        if (fassung.Laternen.Count > 0 && !ListeOderLeer(welt, "landschaft").OfType<PyObjekt>().Any(l => Py.Gleich(l["typ"], "strasse") && Linie(l["punkte"]).Count >= 2))
        {
            funde.Add(new StadtbauFund("Es gibt Laternen, aber keine Straße.", "Erst eine Straße bauen, dann Laternen an ihren Rand setzen.", true));
            wege = false;
        }
        return wege;
    }

    private static List<Vector2> Linie(object? liste) =>
        [.. (liste as List<object?> ?? []).OfType<List<object?>>().Select(p => new Vector2((float)Py.F(p[0]), (float)Py.F(p[1])))];

    /// <summary>Jeder Fussweg (Orte und Zierhaeuser) endet auf einer Strasse.</summary>
    private static void Fusswege(IStadtSicht stadt, StadtSzene szene, List<StadtbauFund> funde)
    {
        var strassen = szene.Strassen;
        void Pruefen(string name, object? zugang)
        {
            if (zugang is not PyObjekt z)
            {
                return;
            }
            var weg = Linie(z["weg"]);
            if (weg.Count == 0)
            {
                funde.Add(new StadtbauFund($"„{name}“ hat keinen Fußweg.", "Haus an eine Straße schieben.", true));
                return;
            }
            var ende = weg[^1];
            if (strassen.Count == 0 || strassen.Min(s => Kurve.Abstand(ende, s)) > 0.02f)
            {
                funde.Add(new StadtbauFund($"Der Fußweg von „{name}“ erreicht keine Straße.", "Haus näher an eine Straße schieben oder eine Straße bis vor die Tür bauen.", true, ende.X, ende.Y));
            }
        }
        foreach (var (id, zugang) in stadt.Zugaenge)
        {
            if (szene.Ort(id) is { } ort)
            {
                Pruefen(ort.Name, zugang);
            }
        }
        foreach (var z in StadtTueren.Zierwege(stadt))
        {
            Pruefen(z["name"] as string ?? Py.Str(z["modell"]), z);
        }
    }

    /// <summary>
    /// Gehwegmitte = Tuermitte, der Gehweg beginnt nicht im Haus, die Tuer sitzt auf einer Wand eines Blocks ihres Hauses
    /// (mit CC0-Modellen bis <see cref="WandAbstandModell"/> dahinter; Rechnung wie <c>StadtTuerenTests</c>).
    /// </summary>
    private static void Tueren(IStadtSicht stadt, ISpielSicht stand, StadtSzene szene, List<StadtbauFund> funde)
    {
        var modelle = StadtModelle.Modelle(stadt.Inhalt, stadt.Daten);
        var kontext = StadtModelle.Kontext(stand, stadt.Inhalt);
        foreach (var gezeichnet in szene.Tueren)
        {
            // Welle A 0.70.0 (Weisung P12-218 Punkt 1): eine Tuer am Vorbau gilt an der Wand dahinter (dort beginnt der Weg)
            var tuer = gezeichnet.Windfang ? gezeichnet with { Mitte = gezeichnet.AnWand } : gezeichnet;
            var name = szene.Ort(tuer.Ort)?.Name ?? tuer.Ort;
            var versatz = TuerVersatz(tuer);
            if (versatz > MittigGrenze)
            {
                funde.Add(new StadtbauFund($"Der Fußweg von „{name}“ trifft nicht die Mitte der Tür ({Zf(versatz)} daneben, erlaubt {Zf(MittigGrenze)}).",
                    "Haus oder Weg so verschieben, dass der Weg gerade auf die Tür zuläuft.", true, tuer.Mitte.X, tuer.Mitte.Y));
            }
            if (Vector2.Dot(tuer.WegAnfang - tuer.Mitte, tuer.Aussen) < -0.05f)
            {
                funde.Add(new StadtbauFund($"Der Fußweg von „{name}“ beginnt im Haus.", "Weg an die Hauswand legen.", true, tuer.Mitte.X, tuer.Mitte.Y));
            }
            if (stadt.Regeln.FirstOrDefault(r => Py.Gleich(r["id"], tuer.Ort)) is { } ort)
            {
                float ox = (float)Py.F(ort["x"]), oz = (float)Py.F(ort["y"]);
                var modell = Py.Str(ort["modell"]);
                var bloecke = StadtModelle.Teile(modelle, modell, kontext)
                    .Where(t => Py.Gleich(t.Teil["art"], "block") && StadtSzene.Darstellung(modell, t.Nr) is not null)
                    .Select(t => (X: ox + (float)Py.F(t.Teil["x"]) + StadtSzene.Darstellung(modell, t.Nr)!.Value, Z: oz + (float)Py.F(t.Teil["y"]), W: (float)Py.F(t.Teil["w"]), T: (float)Py.F(t.Teil["t"])))
                    .ToList();
                // S 0.21.0 (selbst gefunden): ein gedrehter Ort (darstellung.hausdreh, Welle E) hat gedrehte Bloecke, wie die
                // Szene sie zeichnet (Mitte aller Bloecke des Modells, Hausdrehung.Mitte); vorher galt die Tuer eines gedrehten
                // Hauses als neben der Wand
                if (Hausdrehung.VonOrt(stadt.Daten, tuer.Ort) is var dreh and > 0)
                {
                    var mitte = new Vector2(ox, oz) + Hausdrehung.Mitte(Get(modelle, modell));
                    bloecke = [.. bloecke.Select(b =>
                    {
                        var a = Hausdrehung.Drehen(new Vector2(b.X, b.Z), mitte, dreh);
                        var e = Hausdrehung.Drehen(new Vector2(b.X + b.W, b.Z + b.T), mitte, dreh);
                        var min = Vector2.Min(a, e);
                        var max = Vector2.Max(a, e);
                        return (X: min.X, Z: min.Y, W: max.X - min.X, T: max.Y - min.Y);
                    })];
                }
                var grenze = szene.Grafik is null ? 0.02f : WandAbstandModell;
                // Welle A 0.70.0: ein fein gedrehter Ort prueft die Tuer im Rahmen des Hauses (Bloecke nur viertelgedreht)
                var tuerLokal = new Hausdrehung.Feinlage(new Vector2(ox, oz) + Hausdrehung.Mitte(Get(modelle, modell)), Hausdrehung.GradVonOrt(stadt.Daten, tuer.Ort))
                    .Zurueck(tuer.Mitte);
                if (bloecke.Count > 0 && bloecke.Min(b => AufWand(b.X, b.Z, b.W, b.T, tuerLokal)) > grenze)
                {
                    funde.Add(new StadtbauFund($"Die Tür von „{name}“ liegt nicht auf der Wand des Hauses.", "Weg und Tür an die Hauswand legen.", true, tuer.Mitte.X, tuer.Mitte.Y));
                }
            }
        }
    }

    /// <summary>Abstand quer zur Tuer zwischen Tuermitte und Anfang des Fusswegs (Gehwegmitte = Tuermitte).</summary>
    /// <remarks>A 1.51.0 (Weisung P12-640): gemessen an der Stelle vor dem Ruecken durch das Spiel (<see cref="StadtTuer.Gerueckt"/>);
    /// dort fuehrt der Weg selbst mittig an die gerueckte Tuer.</remarks>
    internal static float TuerVersatz(StadtTuer tuer) =>
        MathF.Abs(Vector2.Dot(tuer.WegAnfang - tuer.Mitte, new Vector2(-tuer.Aussen.Y, tuer.Aussen.X)) + tuer.Gerueckt);

    /// <summary>Abstand eines Punkts zur naechsten Wand eines Blocks (innerhalb ihrer Spanne, sonst gross).</summary>
    internal static float AufWand(float x, float z, float w, float t, Vector2 p)
    {
        var inX = p.X >= x - 0.02f && p.X <= x + w + 0.02f;
        var inZ = p.Y >= z - 0.02f && p.Y <= z + t + 0.02f;
        var d = float.MaxValue;
        if (inX)
        {
            d = MathF.Min(d, MathF.Min(MathF.Abs(p.Y - z), MathF.Abs(p.Y - (z + t))));
        }
        if (inZ)
        {
            d = MathF.Min(d, MathF.Min(MathF.Abs(p.X - x), MathF.Abs(p.X - (x + w))));
        }
        return d;
    }

    /// <summary>Laternen nach den Regeln des Spiels (Rand, laengs verschoben, nicht im Lichtraum).</summary>
    private static void Laternen(StadtSzene szene, List<StadtbauFund> funde, bool spaet = false)
    {
        if (szene.LaternenSkizze.Count == 0)
        {
            return;
        }
        IReadOnlyList<Nachtlicht.Laterne> laternen;
        try
        {
            laternen = szene.Laternen;
        }
        catch (InvalidOperationException fehler)
        {
            // "Laterne n: kein freier Platz an ihrer Strasse"
            var nr = fehler.Message.Split(' ', ':')[1];
            var (x, z, _) = int.TryParse(nr, out var n) && n >= 1 && n <= szene.LaternenSkizze.Count ? szene.LaternenSkizze[n - 1] : (0f, 0f, false);
            if (!funde.Any(f => f.Text.StartsWith($"Laterne Nr. {nr} ", StringComparison.Ordinal)))
            {
                funde.Add(new StadtbauFund($"Laterne Nr. {nr} findet an ihrer Straße keinen freien Platz{(spaet ? ", sobald alle Orte zu sehen sind" : "")}.",
                    "Laterne an eine freie Stelle der Straße schieben.", true, x, z));
            }
            return;
        }
        foreach (var l in laternen)
        {
            if (l.Verschoben > LaterneVerschoben && !funde.Any(f => f.Text.StartsWith($"Laterne Nr. {l.Nr} ", StringComparison.Ordinal)))
            {
                funde.Add(new StadtbauFund(spaet
                        ? $"Laterne Nr. {l.Nr} muss um {Zf(l.Verschoben)} verschoben werden, sobald alle Orte zu sehen sind (erlaubt {Zf(0.2)})."
                        : $"Laterne Nr. {l.Nr} muss um {Zf(l.Verschoben)} verschoben werden, damit sie frei steht (erlaubt {Zf(0.2)}).",
                    "Laterne an eine freie Stelle neben der Straße schieben.", true, l.Ziel.X, l.Ziel.Y));
            }
            if (szene.Gleise.Any(g => Kurve.Abstand(l.Ort, g) < Bahnuebergang.LichtraumHalb + Nachtlicht.AbstandModell))
            {
                funde.Add(new StadtbauFund($"Laterne Nr. {l.Nr} steht im Lichtraum der Bahn.", "Laterne weiter weg vom Gleis setzen.", true, l.Ort.X, l.Ort.Y));
            }
        }
    }

    /// <summary>
    /// Lichtraum der Gleise (<see cref="Bahnuebergang.LichtraumHalb"/> von der Gleismitte): die Ausstattung der
    /// Bahnuebergaenge (wie <c>StadtDarstellungTests</c>), Stamm eines Baums und Beete bleiben draussen; kein Haus steht auf
    /// dem Gleis (Bahnhoefe stehen dicht daneben, das ist erlaubt).
    /// </summary>
    private static void Lichtraum(IStadtSicht stadt, ISpielSicht stand, StadtSzene szene, StadtFassung fassung, List<StadtbauFund> funde)
    {
        if (szene.Gleise.Count == 0)
        {
            return;
        }
        // V3 (Weisung P12-460): nur die Gleise in der Naehe (gleiches Ergebnis, Gegenprobe Linienraster.AusFuerTests)
        var gleisRaster = GleisRaster(szene, Bahnuebergang.LichtraumHalb);
        bool Drin(Vector2 p) => gleisRaster.Naeher(p, Bahnuebergang.LichtraumHalb);
        foreach (var k in szene.Andreaskreuze)
        {
            foreach (var p in Bahnuebergang.Grundpunkte(k).Where(Drin).Take(1))
            {
                funde.Add(new StadtbauFund("Ein Andreaskreuz am Bahnübergang steht im Lichtraum des Zugs.", "Straße am Bahnübergang verschieben.", true, p.X, p.Y));
            }
        }
        foreach (var (m, _) in szene.Baeume)
        {
            if (Drin(m))
            {
                funde.Add(new StadtbauFund("Ein Baum steht im Lichtraum der Bahn.", "Baum weiter weg vom Gleis setzen.", true, m.X, m.Y));
            }
        }
        foreach (var b in fassung.Beete)
        {
            if (Drin(b))
            {
                funde.Add(new StadtbauFund("Ein Beet liegt im Lichtraum der Bahn.", "Beet weiter weg vom Gleis setzen.", true, b.X, b.Y));
            }
        }
        // Bloecke (Gebaeude) der Haeuser, nicht der ganze Umriss: Bahnhoefe haben ihre Bahnsteige am Gleis
        var modelle = StadtModelle.Modelle(stadt.Inhalt, stadt.Daten);
        var kontext = StadtModelle.Kontext(stand, stadt.Inhalt);
        var gleis = szene.Gleise.SelectMany(Abgetastet).ToList();
        var gleisPunkte = new Punktraster(gleis);
        var haeuser = stadt.Regeln.Where(r => szene.Ort(Py.Str(r["id"])) is not null).Select(r => (Name: szene.Ort(Py.Str(r["id"]))!.Name, Modell: Py.Str(r["modell"]), X: Py.F(r["x"]), Y: Py.F(r["y"]),
                Dreh: Hausdrehung.VonOrt(stadt.Daten, Py.Str(r["id"])), Grad: Hausdrehung.GradVonOrt(stadt.Daten, Py.Str(r["id"]))))
            .Concat(ListeOderLeer(Objekt(Objekt(stadt.Inhalt["orte"])["welt"]), "landschaft").OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], "gebaeude"))
                .Select(t => (Name: Py.Str(t["modell"]), Modell: Py.Str(t["modell"]), X: Py.F(t["x"]), Y: Py.F(t["y"]), Dreh: Hausdrehung.Von(t), Grad: Hausdrehung.GradVon(t))));
        foreach (var (name, modell, ox, oz, dreh, grad) in haeuser)
        {
            var mitte = new Vector2((float)ox, (float)oz) + Hausdrehung.Mitte(Get(modelle, modell));
            // Welle A 0.70.0: fein gedrehtes Haus: Gleispunkte in den Rahmen des Hauses
            var fein = new Hausdrehung.Feinlage(mitte, grad);
            foreach (var t in StadtModelle.Teile(modelle, modell, kontext).Where(t => Py.Gleich(t.Teil["art"], "block") && StadtSzene.Darstellung(modell, t.Nr) is not null))
            {
                var x = (float)(ox + Py.F(t.Teil["x"]) + StadtSzene.Darstellung(modell, t.Nr)!.Value);
                var z = (float)(oz + Py.F(t.Teil["y"]));
                var (w, tief) = ((float)Py.F(t.Teil["w"]), (float)Py.F(t.Teil["t"]));
                if (dreh != 0)
                {
                    // Welle E: gedrehtes Haus wie im Spiel (Block um die Mitte des Modells gedreht)
                    var (a, b) = (Hausdrehung.Drehen(new Vector2(x, z), mitte, dreh), Hausdrehung.Drehen(new Vector2(x + w, z + tief), mitte, dreh));
                    (x, z, w, tief) = (MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Abs(a.X - b.X), MathF.Abs(a.Y - b.Y));
                }
                // V3: nur Gleispunkte nahe dem Block (fein gedreht: im Kreis um die Mitte, die Drehung haelt Abstaende), der erste
                // nach Index wie bisher
                var nahe = fein.Aktiv
                    ? gleisPunkte.Um(mitte, new[] { new Vector2(x, z), new Vector2(x + w, z), new Vector2(x, z + tief), new Vector2(x + w, z + tief) }.Max(e => Vector2.Distance(e, mitte)) + 0.05f)
                    : gleisPunkte.Im(x, z, x + w, z + tief);
                if (nahe.Select(i => fein.Zurueck(gleis[i])).FirstOrDefault(p => p.X > x + 0.05f && p.X < x + w - 0.05f && p.Y > z + 0.05f && p.Y < z + tief - 0.05f) is var treffer && treffer != default)
                {
                    treffer = fein.Punkt(treffer);
                    funde.Add(new StadtbauFund($"„{name}“ steht auf dem Gleis.", "Haus vom Gleis weg schieben.", true, treffer.X, treffer.Y));
                    break;
                }
            }
        }
    }

    /// <summary>Punkte einer Linie alle 0,05.</summary>
    private static IEnumerable<Vector2> Abgetastet(IReadOnlyList<Vector2> linie)
    {
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            var schritte = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(linie[i], linie[i + 1]) / 0.05f));
            for (var k = 0; k <= schritte; k++)
            {
                yield return Vector2.Lerp(linie[i], linie[i + 1], k / (float)schritte);
            }
        }
    }

    /// <summary>Haeuser ueberschneiden sich nicht, stehen nicht auf Strassen und Gehwegen; nichts steht in einem Haus.</summary>
    /// <summary>So nah darf ein Stueck aus dem Katalog dem Stamm eines Baums oder dem Mast einer Laterne kommen (Sammelliste 223).</summary>
    public const float KatalogStammAbstand = 0.15f;

    /// <summary>
    /// Phase 13 Welle 4a (Sammelliste 223, Fund Chat): ein Stueck aus dem Katalog draussen steht nicht in einem Haus (auch
    /// ein Effekt nicht, er waere nicht zu sehen), und ein Modell steht nicht auf dem Stamm eines Baums, am Mast einer
    /// Laterne oder auf der Fahrbahn (auf dem Gehweg darf es stehen). Texte mit der Kennung "cc0:..." (das Werkzeug setzt
    /// den Anzeigenamen ein).
    /// </summary>
    private static void KatalogDraussen(StadtSzene szene, StadtFassung fassung, List<StadtbauFund> funde)
    {
        List<Katalogstueck.Draussen> stuecke;
        try
        {
            stuecke = Katalogstueck.AusStadtdaten(fassung.Stadtdaten);
        }
        catch (InvalidDataException fehler)
        {
            funde.Add(new StadtbauFund("Ein Stück aus dem Katalog ist falsch gespeichert (" + fehler.Message + ").", "Stück löschen und neu setzen.", true));
            return;
        }
        if (stuecke.Count == 0)
        {
            return;
        }
        static float Abstand((float X1, float Z1, float X2, float Z2) r, Vector2 p)
        {
            var dx = MathF.Max(MathF.Max(r.X1 - p.X, 0), p.X - r.X2);
            var dz = MathF.Max(MathF.Max(r.Z1 - p.Y, 0), p.Y - r.Z2);
            return MathF.Sqrt((dx * dx) + (dz * dz));
        }
        static float AbstandLinie((float X1, float Z1, float X2, float Z2) r, IReadOnlyList<Vector2> linie)
        {
            var best = float.MaxValue;
            for (var i = 0; i + 1 < linie.Count; i++)
            {
                var (a, b) = (linie[i], linie[i + 1]);
                var schritte = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / 0.02f));
                for (var k = 0; k <= schritte; k++)
                {
                    best = MathF.Min(best, Abstand(r, Vector2.Lerp(a, b, (float)k / schritte)));
                }
            }
            return best;
        }
        string HausName(StadtHaus h) => szene.Ort(h.Id)?.Name ?? h.Id.Split('#')[0];
        IReadOnlyList<Nachtlicht.Laterne> laternen;
        try
        {
            laternen = szene.LaternenSkizze.Count == 0 ? [] : szene.Laternen;
        }
        catch (InvalidOperationException)
        {
            laternen = [];   // schon ein Fund der Laternen-Regel
        }
        foreach (var k in stuecke)
        {
            var r = k.Rechteck;
            // Welle A 0.70.0: ein fein gedrehtes Haus mit seiner genauen Grundflaeche
            if (szene.Haeuser.FirstOrDefault(h => h.Fein.Aktiv
                    ? Hausdrehung.Ueberlappung(h.Grundflaeche, Hausdrehung.Rechteck(r.X1, r.Z1, r.X2, r.Z2)) > Toleranz
                    : MathF.Min(r.X2, h.Max.X) - MathF.Max(r.X1, h.Min.X) > Toleranz
                    && MathF.Min(r.Z2, h.Max.Z) - MathF.Max(r.Z1, h.Min.Z) > Toleranz) is { } haus)
            {
                funde.Add(new StadtbauFund($"„{k.Typ}“ steht im Haus „{HausName(haus)}“.", "Stück neben das Haus schieben.", true, k.X, k.Z));
                continue;
            }
            if (k.Effekt)
            {
                continue;
            }
            if (szene.Baeume.Any(b => Abstand(r, b.Mitte) < KatalogStammAbstand))
            {
                funde.Add(new StadtbauFund($"„{k.Typ}“ steht auf einem Baum.", "Stück neben den Baum schieben.", true, k.X, k.Z));
            }
            if (laternen.Any(l => Abstand(r, l.Ort) < KatalogStammAbstand))
            {
                funde.Add(new StadtbauFund($"„{k.Typ}“ steht an einer Laterne.", "Stück neben die Laterne schieben.", true, k.X, k.Z));
            }
            if (szene.Strassen.Any(l => AbstandLinie(r, l) < (StadtSzene.StrassenBreite / 2) - Toleranz))
            {
                funde.Add(new StadtbauFund($"„{k.Typ}“ steht auf der Fahrbahn.", "Stück auf den Gehweg oder neben die Straße schieben.", true, k.X, k.Z));
            }
            if (szene.Gleise.Any(l => AbstandLinie(r, l) < (StadtSzene.GleisBreite / 2) - Toleranz))
            {
                funde.Add(new StadtbauFund($"„{k.Typ}“ steht auf dem Gleis.", "Stück neben das Gleis schieben.", true, k.X, k.Z));
            }
        }
    }

    /// <summary>
    /// Patch S 0.5.1 Nachbesserung (Weisung P12-40 Punkt 3): laengste Strecke von <paramref name="a"/>, auf der sich die
    /// Fahrbahnen beider Strassen ueberdecken (Mitten naeher als eine Strassenbreite). Das Spiel laesst die Striche der
    /// Mittellinie weg, wo eine andere Strasse naeher als die halbe Breite (plus 0,05) liegt (sonst laegen auf einer
    /// Kreuzung zwei Striche als "+" uebereinander); liegen zwei Strassen aufeinander, fehlt sie deshalb auf der ganzen
    /// Strecke. Eine Kreuzung im rechten Winkel ergibt 1,44, eine Einmuendung ebenso, eine Verlaengerung 0,72; ab
    /// <see cref="StrassenAufeinanderAb"/> ist es ein roter Fund.
    /// </summary>
    public static (float Laenge, Vector2 Mitte) StrassenNaehe(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
    {
        const float Schritt = 0.02f;
        var grenze = StadtSzene.StrassenBreite;
        var beste = (Laenge: 0f, Mitte: Vector2.Zero);
        var lauf = 0f;
        var start = Vector2.Zero;
        for (var i = 0; i + 1 < a.Count; i++)
        {
            var laenge = Vector2.Distance(a[i], a[i + 1]);
            var schritte = Math.Max(1, (int)MathF.Ceiling(laenge / Schritt));
            for (var k = i == 0 ? 0 : 1; k <= schritte; k++)
            {
                var q = Vector2.Lerp(a[i], a[i + 1], k / (float)schritte);
                if (Kurve.Abstand(q, b) <= grenze)
                {
                    if (lauf == 0)
                    {
                        start = q;
                    }
                    lauf += k == 0 && i == 0 ? 0 : laenge / schritte;
                    if (lauf > beste.Laenge)
                    {
                        beste = (lauf, (start + q) / 2);
                    }
                }
                else
                {
                    lauf = 0;
                }
            }
        }
        return beste;
    }

    /// <summary>Ab dieser Strecke liegen zwei Strassen aufeinander (dreifache Breite; eine Kreuzung bis 45 Grad bleibt erlaubt).</summary>
    public const float StrassenAufeinanderAb = 3 * StadtSzene.StrassenBreite;

    /// <summary>Zwei Strassen duerfen sich nur kreuzen oder ineinander muenden, nie aufeinander liegen.</summary>
    private static void StrassenAufeinander(StadtFassung fassung, List<StadtbauFund> funde)
    {
        var strassen = ListeOderLeer(Objekt(fassung.Karte["welt"]), "landschaft").OfType<PyObjekt>()
            .Where(l => Py.Gleich(l["typ"], "strasse"))
            .Select(l => ListeOderLeer(l, "punkte").OfType<List<object?>>().Select(p => new Vector2((float)Py.F(p[0]), (float)Py.F(p[1]))).ToList())
            .ToList();
        var rahmen = strassen.Select(Rahmen.Von).ToList();
        for (var i = 0; i < strassen.Count; i++)
        {
            for (var j = i + 1; j < strassen.Count; j++)
            {
                // Welle A 0.83.0: weiter als eine Strassenbreite auseinander = keine Ueberdeckung (StrassenNaehe = 0)
                if (strassen[i].Count < 2 || strassen[j].Count < 2 || rahmen[i].Fern(rahmen[j], StadtSzene.StrassenBreite))
                {
                    continue;
                }
                var ab = StrassenNaehe(strassen[i], strassen[j]);
                var ba = StrassenNaehe(strassen[j], strassen[i]);
                var n = ab.Laenge >= ba.Laenge ? ab : ba;
                if (n.Laenge >= StrassenAufeinanderAb)
                {
                    funde.Add(new StadtbauFund($"Straße Nr. {i + 1} und Straße Nr. {j + 1} liegen auf {Zf(n.Laenge)} Länge übereinander oder dicht nebeneinander, die Fahrbahnen überdecken sich. Dort fehlt im Spiel die Mittellinie.",
                        "Erlaubt sind nur Kreuzungen und Einmündungen: eine der beiden Straßen verschieben, drehen oder kürzen.", true, n.Mitte.X, n.Mitte.Y));
                }
            }
        }
    }

    private static void Ueberschneidung(StadtSzene szene, StadtFassung fassung, List<StadtbauFund> funde)
    {
        string Name(StadtHaus h) => szene.Ort(h.Id)?.Name ?? h.Id.Split('#')[0];
        static bool Drin(Vector2 p, StadtHaus h, float rand = 0f)
        {
            if (h.Fein.Aktiv)
            {
                // Welle A 0.70.0: im Rahmen des fein gedrehten Hauses (offene Grenzen wie bisher)
                var l = h.Fein.Zurueck(p);
                return l.X > h.LokalMin.X - rand && l.X < h.LokalMax.X + rand && l.Y > h.LokalMin.Z - rand && l.Y < h.LokalMax.Z + rand;
            }
            return p.X > h.Min.X - rand && p.X < h.Max.X + rand && p.Y > h.Min.Z - rand && p.Y < h.Max.Z + rand;
        }
        var haeuser = szene.Haeuser;
        for (var i = 0; i < haeuser.Count; i++)
        {
            for (var j = i + 1; j < haeuser.Count; j++)
            {
                var (a, b) = (haeuser[i], haeuser[j]);
                var bx = MathF.Min(a.Max.X, b.Max.X) - MathF.Max(a.Min.X, b.Min.X);
                var bz = MathF.Min(a.Max.Z, b.Max.Z) - MathF.Max(a.Min.Z, b.Min.Z);
                // Welle A 0.70.0: mit einem fein gedrehten Haus die genauen Grundflaechen
                if (a.Fein.Aktiv || b.Fein.Aktiv ? bx > 0.02f && bz > 0.02f && Hausdrehung.Ueberlappung(a.Grundflaeche, b.Grundflaeche) > 0.02f : bx > 0.02f && bz > 0.02f)
                {
                    funde.Add(new StadtbauFund($"„{Name(a)}“ und „{Name(b)}“ stehen ineinander.", "Eines der Häuser verschieben.", true,
                        (MathF.Max(a.Min.X, b.Min.X) + MathF.Min(a.Max.X, b.Max.X)) / 2, (MathF.Max(a.Min.Z, b.Min.Z) + MathF.Min(a.Max.Z, b.Max.Z)) / 2));
                }
            }
        }
        var welt = Objekt(fassung.Karte["welt"]);
        foreach (var l in ListeOderLeer(welt, "landschaft").OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], "strasse")))
        {
            var linie = Linie(l["punkte"]);
            if (linie.Count < 2)
            {
                continue;
            }
            var halb = (StadtSzene.StrassenBreite / 2) + (float)(Py.Hat(l, "gehweg") ? Py.F(l["gehweg"]) : 0) - StrassenSpielraum;
            // V3 (Weisung P12-460): ein nicht gedrehtes Haus, dessen Rahmen weiter als die halbe Breite vom Rahmen der Strasse
            // liegt, wird uebersprungen (gleiche Funde, Gegenprobe RahmenAusFuerTests)
            var sr = Rahmen.Von(linie);
            foreach (var h in haeuser)
            {
                if (!h.Fein.Aktiv && sr.Fern(new Rahmen(new Vector2(h.Min.X, h.Min.Z), new Vector2(h.Max.X, h.Max.Z)), halb))
                {
                    continue;
                }
                if (StreckeImRechteck(linie, h, halb) is { } p)
                {
                    funde.Add(new StadtbauFund($"„{Name(h)}“ steht auf einer Straße oder ihrem Gehweg.", "Haus von der Straße weg schieben oder den Gehweg schmaler machen.", true, p.X, p.Y));
                }
            }
        }
        foreach (var (m, _) in szene.Baeume)
        {
            if (haeuser.FirstOrDefault(h => Drin(m, h)) is { } h)
            {
                funde.Add(new StadtbauFund($"Ein Baum steht im Haus „{Name(h)}“.", "Baum neben das Haus setzen.", true, m.X, m.Y));
            }
        }
        foreach (var b in fassung.Beete)
        {
            if (haeuser.FirstOrDefault(h => Drin(b, h)) is { } h)
            {
                funde.Add(new StadtbauFund($"Ein Beet liegt im Haus „{Name(h)}“.", "Beet neben das Haus setzen.", true, b.X, b.Y));
            }
        }
        var nr = 0;
        foreach (var (x, z, _) in fassung.Laternen)
        {
            nr++;
            if (haeuser.FirstOrDefault(h => Drin(new Vector2(x, z), h)) is { } h)
            {
                funde.Add(new StadtbauFund($"Laterne Nr. {nr} steht im Haus „{Name(h)}“.", "Laterne an die Straße setzen.", true, x, z));
            }
        }
    }

    /// <summary>Erster Punkt einer Strasse (mit halber Breite) im Grundriss eines Hauses, sonst null.</summary>
    private static Vector2? StreckeImRechteck(IReadOnlyList<Vector2> linie, StadtHaus h, float halb)
    {
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            var (a, b) = (linie[i], linie[i + 1]);
            var laenge = Vector2.Distance(a, b);
            var schritte = Math.Max(1, (int)MathF.Ceiling(laenge / 0.05f));
            for (var k = 0; k <= schritte; k++)
            {
                var p = Vector2.Lerp(a, b, k / (float)schritte);
                // naechster Punkt des Hauses zur Mittellinie (Welle A 0.70.0: fein gedreht im Rahmen des Hauses, StadtHaus.Abstand)
                if (h.Fein.Aktiv ? h.Abstand(p) < halb : Vector2.Distance(p, new Vector2(Math.Clamp(p.X, h.Min.X, h.Max.X), Math.Clamp(p.Y, h.Min.Z, h.Max.Z))) < halb)
                {
                    return p;
                }
            }
        }
        return null;
    }

    /// <summary>Paketplatz vor der Wohnung: ausserhalb der Haeuser, neben dem Fussweg, frei von Fest-Deko und Baeumen.</summary>
    private static void Paketplatz(IStadtSicht stadt, StadtSzene szene, List<StadtbauFund> funde)
    {
        if (Lieferpaket.WohnOrt(szene) is not { } wohnort)
        {
            return;
        }
        if (Lieferpaket.Lage(szene, stadt) is not { } lage)
        {
            funde.Add(new StadtbauFund("Die Wohnung hat keine Tür, vor der die Pakete stehen können.", "Haus der Wohnung an eine Straße schieben.", true));
            return;
        }
        var (mitte, aussen) = lage;
        var halb = Lieferpaket.Breite * 1.6f;
        foreach (var haus in szene.Haeuser)
        {
            if (haus.Fein.Aktiv
                ? Hausdrehung.Ueberlappung(haus.Grundflaeche, Hausdrehung.Rechteck(mitte.X - halb, mitte.Y - halb, mitte.X + halb, mitte.Y + halb)) > 0
                : mitte.X + halb > haus.Min.X && mitte.X - halb < haus.Max.X && mitte.Y + halb > haus.Min.Z && mitte.Y - halb < haus.Max.Z)
            {
                funde.Add(new StadtbauFund($"Der Paketplatz liegt im Haus „{szene.Ort(haus.Id)?.Name ?? haus.Id}“.", "Paketplatz weiter vor die Tür schieben.", true, mitte.X, mitte.Y));
            }
        }
        if (stadt.Zugaenge.FirstOrDefault(z => z.Key == wohnort).Value is PyObjekt zugang && Linie(zugang["weg"]) is { Count: > 0 } weg
            && Kurve.Abstand(mitte, weg) < (StadtSzene.WegBreite / 2) + halb - 0.05f)
        {
            funde.Add(new StadtbauFund("Der Paketplatz liegt auf dem Fußweg der Wohnung.", "Paketplatz zur Seite schieben.", true, mitte.X, mitte.Y));
        }
        if (szene.FestPlaetzeAlle.Any(f => Vector2.Distance(f.P, mitte) < f.R + halb) || szene.Baeume.Any(b => Vector2.Distance(b.Mitte, mitte) < b.R + halb))
        {
            funde.Add(new StadtbauFund("Der Paketplatz liegt in einem Baum oder in der Fest-Deko.", "Paketplatz an eine freie Stelle schieben.", true, mitte.X, mitte.Y));
        }
        if (szene.Tueren.FirstOrDefault(t => t.Ort == wohnort) is { } tuer && Vector2.Dot(aussen, mitte - tuer.Mitte) <= 0)
        {
            funde.Add(new StadtbauFund("Der Paketplatz liegt hinter der Haustür.", "Paketplatz vor die Tür schieben.", true, mitte.X, mitte.Y));
        }
    }
}
