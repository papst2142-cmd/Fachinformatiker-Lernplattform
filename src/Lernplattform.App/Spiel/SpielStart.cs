using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Spiel;

/// <summary>
/// Phase 7, W4: Spielinhalte aus dem Programm selbst laden (inhalte/spiel wie Python 0.63.2 und
/// inhalte_csharp/spiel, PC und Handy gleich) und die Stadt mit einem Spielstand im Arbeitsspeicher
/// starten. W6: <see cref="Laden"/> liefert die Sitzung mit dem Spielstand aus lernplattform.db;
/// <see cref="Neu"/> bleibt die Probe im Arbeitsspeicher (Hintergrund ohne Spielfigur, Start-Test).
/// </summary>
public static class SpielStart
{
    /// <summary>Name der Probe-Figur (wird nirgends gezeigt und nie gespeichert).</summary>
    public const string ProbeName = "Probe";

    private static readonly bool Pc = !OperatingSystem.IsAndroid();

    public static byte[]? Lesen(string pfad)
    {
        using var strom = typeof(SpielStart).Assembly.GetManifestResourceStream(pfad);
        if (strom is null)
        {
            return null;
        }
        using var kopie = new MemoryStream();
        strom.CopyTo(kopie);
        return kopie.ToArray();
    }

    private static byte[] Muss(string pfad) => Lesen(pfad) ?? throw new FileNotFoundException(pfad);

    public static SpielSitzung Laden()
    {
        // Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 10): Teilzeiten fuer den Bericht (Mac 1666 ms, A9+ 1315 ms, PC 246 ms)
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        double Ms() => uhr.Elapsed.TotalMilliseconds;
        double grafikMs = 0;
        // Patch A 1.42.0 (Weisung P12-557 Punkt 2): die Grafik (modelle.bin, Katalog) haengt nicht vom Inhalt ab und laedt auf einem
        // zweiten Kern neben dem Inhalt (vorher nacheinander, lokal 120 bis 130 ms laenger); gleiche Daten, gleiche Fehlerbehandlung
        var grafikAufgabe = Task.Run(() =>
        {
            var g = System.Diagnostics.Stopwatch.StartNew();
            var grafik = GrafikLaden();
            grafikMs = g.Elapsed.TotalMilliseconds;
            return grafik;
        });
        var (inhalt, lernen) = InhaltLaden();
        var inhaltMs = Ms();
        // Phase 13 Welle 1 (Weisung P12-16): Stadt und Innenraeume aus der geltenden Stadt-Fassung (aktiv.json);
        // die Karte (orte) hat schon InhaltLaden aus derselben Fassung genommen
        var fassung = Fassung();
        var stadt = fassung.StadtFuer(inhalt);
        var innenraeume = fassung.Innenraeume;
        var stadtMs = Ms();
        var suche = Programm.Zustand.Suchtext.GetAwaiter().GetResult();
        var sucheMs = Ms();
        // Geraet im Spielprotokoll wie fg.Game(app.db, device="PC"/"Handy") (fisi_game_gui 2863, spiel.py 1801)
        var geraet = Pc ? "PC" : "Handy";
        var geschaefte = Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt;
        var feste = Py.Lesen(Muss("inhalte_csharp/spiel/festzeiten.json")) as PyObjekt;
        var grafik = grafikAufgabe.GetAwaiter().GetResult();
        var grafikWarten = Ms();
        var sitzung = new SpielSitzung(stadt, grafik, innenraeume, lernen, suche, Programm.Zustand.Schreiber, geraet, geschaefte, feste);
        var sitzungMs = Ms();
        // Welle A 0.88.0: Staedte aus Paketen (Datenordner) und der Fahrplan am Bahnhof; Spielstand und Stadt passen sich an
        sitzung.PaketStaedte = () => Programm.PaketDienst.Verwaltung.Staedte();
        sitzung.Fahrplan = () => SpielZug.Fahrplan(sitzung);
        // Welle A 1.31.0 (Entwurf 485 Bild 4): fehlt das Paket der Fachrichtung, der Hinweis ueber der Uebersicht
        sitzung.PaketFehlt = fr => Programm.Zustand.Aktuell.Fehlt(fr);
        sitzung.Abgleichen();
        var ende = Ms();
        LadenTeile = string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Spielstand laden in Teilen (ms): Inhalt {inhaltMs:0}, Stadt-Fassung {stadtMs - inhaltMs:0}, Suchtext {sucheMs - stadtMs:0}, Grafik {grafikMs:0} (daneben, Warten {grafikWarten - sucheMs:0}), Sitzung {sitzungMs - grafikWarten:0}, Abgleich {ende - sitzungMs:0}, zusammen {ende:0}");
        Aktiv = sitzung;
        return sitzung;
    }

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 10): Teilzeiten des letzten <see cref="Laden"/> (Kopf von spiel_bilder.log, Start-Test),
    /// leer vor dem ersten Laden. Nur Zeiten, keine Inhalte.
    /// </summary>
    public static string LadenTeile { get; private set; } = "";

    /// <summary>
    /// Phase 11 W1 (Sammelliste 180): die zuletzt geladene Sitzung der Spielseite (null, solange das Spiel nicht
    /// betreten wurde). Optionen > Loeschen setzt ueber ihre Verwaltung zurueck, damit die Spielseite danach
    /// denselben Stand zeigt (Python nutzt dasselbe Game-Objekt der Spielansicht).
    /// </summary>
    public static SpielSitzung? Aktiv { get; private set; }

    /// <summary>Welle A 1.31.0: die gewaehlte Fachrichtung (ihre Spielstaende zeigen Optionen &gt; Spiel und Loeschen).</summary>
    private static string Fr() => Core.Pruefung.Ausbildung.Aktuell(Programm.Zustand.Schreiber);

    /// <summary>
    /// Phase 11 W1: eine Verwaltung der Spielstaende fuer Optionen > Loeschen, ohne Sitzung eine neue (laeuft im
    /// Hintergrund; danach nur auf dem Oberflaechen-Faden benutzen). null, wenn das Spiel nicht geladen werden kann.
    /// </summary>
    public static Spielverwaltung? LoeschVerwaltung()
    {
        if (Aktiv is { } sitzung)
        {
            // Welle A 1.31.0: nie den Spielstand einer anderen Fachrichtung loeschen oder zuruecksetzen (Plan P12-318 Risiko 4)
            sitzung.FachrichtungFolgen();
            return sitzung.Verwaltung;
        }
        try
        {
            Spielschlange.AlleLeeren();
            _optionenInhalt ??= OptionenInhalt();
            var geraet = Pc ? "PC" : "Handy";
            return new Spielverwaltung(Programm.Zustand.Schreiber, geraet, _optionenInhalt, fachrichtung: Fr(),
                abschnitt: Programm.Zustand.SpielAbschnitt);
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException or SpielFehler or KeyNotFoundException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Optionen > Loeschen: Spiel nicht geladen: " + fehler.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// Phase 11 W1: active_label fuer den Text zu „Spielstand zurücksetzen“ (nach game.reload(), wie _show_difficulty);
    /// "" ohne Platz oder wenn das Spiel nicht geladen werden kann. Laeuft im Hintergrund, ohne die Sitzung anzufassen.
    /// </summary>
    public static string PlatzAnzeige()
    {
        try
        {
            Spielschlange.AlleLeeren();
            _optionenInhalt ??= OptionenInhalt();
            var geraet = Pc ? "PC" : "Handy";
            return new Spielverwaltung(Programm.Zustand.Schreiber, geraet, _optionenInhalt, fachrichtung: Fr(),
                abschnitt: Programm.Zustand.SpielAbschnitt).AktivAnzeige();
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException or SpielFehler or KeyNotFoundException)
        {
            return "";
        }
    }

    /// <summary>
    /// Phase 13 Welle 1 (Weisung P12-16): die geltende Fassung von Stadt 1 (<c>inhalte_csharp/spiel/stadtbau/</c>), einmal je
    /// Programmlauf gelesen und im Aufbau geprueft (<see cref="StadtbauPruefung.Format"/>, Pruefsumme).
    /// </summary>
    public static StadtFassung Fassung()
    {
        lock (FassungSperre)
        {
            // Welle A 1.2.0 (Weisung P12-334): breite Grundrisse in den Innenraeumen der Fassung (z. B. Serverfarm)
            // Welle A 1.10.0: dazu die im Werkzeug geaenderten Raeume des Spiels (Serverfarm in den Innenraeumen; passt ein
            // Stueck nicht, laedt die Fassung nicht: klarer Fehler, nie still)
            return _fassung ??= SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(MitVerbautPruefen(AktiveFassung.Laden(Lesen)), Breit()));
        }
    }

    /// <summary>Welle A 1.2.0 (Weisung P12-334, Nico: Weg B): die breiten Grundrisse als Daten, einmal je Programmlauf gelesen.</summary>
    public static GrundrisseBreit.Daten Breit()
    {
        lock (FassungSperre)
        {
            return _breit ??= GrundrisseBreit.Lesen(Lesen(GrundrisseBreit.Datei));
        }
    }

    /// <summary>
    /// Phase 13 Welle 4a (Weisung P12-28 Punkt 1): jedes Stueck aus dem Katalog, auf das die Fassung verweist, muss
    /// mitgeliefert sein (<see cref="StadtbauPruefung.Verbaut"/>); sonst laedt die Fassung nicht (roter Fund, nie still weg).
    /// </summary>
    private static StadtFassung MitVerbautPruefen(StadtFassung fassung)
    {
        var funde = StadtbauPruefung.Verbaut(fassung, GrafikBibliothek.Aus(KatalogVerbaut()));
        return funde.Count == 0 ? fassung : throw new StadtbauFehler(funde);
    }

    private static readonly Lock FassungSperre = new();

    private static StadtFassung? _fassung;

    private static GrundrisseBreit.Daten? _breit;

    /// <summary>
    /// W4b (Weisung P12-228): Stadt und Innenraeume aus einer bestimmten Fassung von Stadt 1, nur fuer den Start-Test
    /// (Pruefungen mit festen Werten der alten Stadt laufen weiter gegen Fassung 0). Das Spiel nimmt immer <see cref="Fassung"/>.
    /// </summary>
    internal static (Stadt Stadt, PyObjekt Innenraeume) AusFassungFuerTests(long nummer)
    {
        var fassung = SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(MitVerbautPruefen(AktiveFassung.LadenNummer(Lesen, nummer)), Breit()));
        return (fassung.StadtFuer(InhaltLaden(fassung).Inhalt), fassung.Innenraeume);
    }

    /// <summary>
    /// Welle Nachladen A 0.82.0 (Weisung P12-280): Stadt und Innenraeume aus einer Stadt-Datei (Testkarte 256 × 256), nur fuer
    /// Start-Test, Leistungsprobe der Probe-APK und Bilder. Das Spiel nimmt immer <see cref="Fassung"/>.
    /// </summary>
    internal static (Stadt Stadt, PyObjekt Innenraeume) AusDateiFuerTests(byte[] datei)
    {
        // Welle A 1.2.0 (Weisung P12-334): auch Paket-Staedte und Testkarten mit den breiten Grundrissen (greift nur bei alten Raeumen)
        var gelesen = StadtFassung.Lesen(datei);
        if (SpielRaumErsatz.Hat(gelesen.Stadtdaten))
        {
            // Welle A 1.10.0: Raeume des Spiels aendert nur Stadt 1 (eine Paket-Stadt oder Testkarte damit ist ein klarer Fehler)
            throw new StadtbauFehler(["Räume des Spiels lassen sich nur in Stadt 1 ändern."]);
        }
        var fassung = GrundrisseBreit.Fassung(MitVerbautPruefen(gelesen), Breit());
        return (fassung.StadtFuer(InhaltLaden(fassung).Inhalt), fassung.Innenraeume);
    }

    /// <summary>
    /// Welle A 0.88.0 (Inhaltspakete W2): Stadt und Innenraeume aus der Stadt-Datei eines geladenen Pakets, mit derselben Pruefung
    /// wie Stadt 1 (Format, Pruefsumme, verbaute Stuecke); ein Fehler ist eine Ausnahme mit Grund (nie still weg).
    /// </summary>
    internal static (Stadt Stadt, PyObjekt Innenraeume) AusPaketDatei(byte[] datei) => AusDateiFuerTests(datei);

    /// <summary>
    /// Welle A 0.88.0 (Plan P12-175 Abschnitt 5, Nico 5a): Entfernen eines Pakets gesperrt, solange die Figur des aktiven Spielstands
    /// in seiner Stadt ist (Text mit dem Namen), sonst null. Ohne geladene Sitzung liest es den Spielstand aus der Datenbank.
    /// </summary>
    public static string? EntfernenSperre(string kennung)
    {
        if (Aktiv is { } sitzung)
        {
            return sitzung.EntfernenGrund(kennung);
        }
        try
        {
            Spielschlange.AlleLeeren();
            _optionenInhalt ??= OptionenInhalt();
            var geraet = Pc ? "PC" : "Handy";
            var ablauf = new Spielverwaltung(Programm.Zustand.Schreiber, geraet, _optionenInhalt, fachrichtung: Fr(),
                abschnitt: Programm.Zustand.SpielAbschnitt).Ablauf;
            if (ablauf is null || ablauf.Stand.Profil is null)
            {
                return null;
            }
            _sperrStadt ??= Fassung().StadtFuer(_optionenInhalt);
            return Stadt.StadtVon(_sperrStadt.OrtGlobal(ablauf.Stand)) == kennung
                ? Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.EntfernenGesperrt, Stadt.StadtName(ablauf.Stand, kennung))
                : null;
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException or SpielFehler or KeyNotFoundException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Pakete > Entfernen: Spiel nicht gelesen: " + fehler.GetType().Name);
            return null;
        }
    }

    private static Stadt? _sperrStadt;

    /// <summary>
    /// Spielinhalte (inhalte/spiel) und die Lerninhalte, aus denen sie die Testprojekte nehmen (laeuft im Hintergrund).
    /// Phase 13 Welle 1: der Abschnitt "orte" (Karte) kommt aus der geltenden Stadt-Fassung und durchlaeuft dieselbe
    /// Ladepruefung wie vorher orte.json.
    /// </summary>
    /// <summary>
    /// Welle Q2 (Weisung P12-190): Spielinhalte fuer Optionen (Spielstaende, Loeschen) mit der Quest-Ebene der geltenden
    /// Fassung, genau wie im Spiel (sonst kennten sie die neuen Quests eines Spielstands nicht).
    /// </summary>
    private static PyObjekt OptionenInhalt() => Fassung().StadtFuer(InhaltLaden().Inhalt).Inhalt;

    private static (PyObjekt Inhalt, Core.Inhalte.Lerninhalte? Lernen) InhaltLaden(StadtFassung? fassung = null)
    {
        var karte = PythonJson.Utf8(PythonJson.Standard((fassung ?? Fassung()).Karte));
        // PROJEKTARBEITEN aus dem Lernteil wie fisi_core.load_content (laeuft im Hintergrund, Warten ist hier erlaubt)
        // Phase 9 W2 (Nico 5c): das Spiel liest nur die bisherigen Inhalte aus inhalte/, gleich in jeder Fachrichtung
        // Welle A 1.30.0: ohne Paket lernen_si die ganze Kopie der bisherigen Inhalte aus dem Programm (Spiel wie heute)
        var lernen = Programm.Zustand.SpielInhalte(Programm.Zustand.Inhalte.GetAwaiter().GetResult()?.Bisher);
        // Welle A 1.30.0 (Meldung P12-314 Frage 1, Empfehlung a): die Vorlagen der Firmenprojekte kommen ganz aus dem Programm
        // (inhalte/projektarbeiten.json als Spieldaten), auch ohne das Paket lernen_si; gleich wie vorher Bisher.Testprojekte
        var projekte = lernen is null ? null : Programm.Zustand.SpielVorlagen()?.Select(p => Py.AusKnoten(p)).ToList();
        var inhalt = SpielInhalt.Laden(name => name == "orte" ? karte : Lesen("inhalte/spiel/" + name + ".json"), projekte);
        // Phase 12 Welle 1: die Moebel nur der C#-Linie (geschaefte.json moebel_neu, z. B. die vier Kleiderschraenke)
        // Welle A 1.2.0 (Weisung P12-334): breite Grundrisse als Daten, Spiel-Kern und Innenraum lesen genau diese
        var mitMoebeln = Geschaefte.NeueMoebelEinfuegen(inhalt, Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt);
        // Welle A 1.10.0 (Weisungen P12-380 bis P12-382): die im Werkzeug geaenderten Raeume des Spiels nach den breiten Grundrissen
        return (SpielRaumErsatz.Inhalt(GrundrisseBreit.Einsetzen(mitMoebeln, GrundrisseBreit.Inhalt, Breit()), fassung ?? Fassung()), lernen);
    }

    /// <summary>
    /// Phase 9 W4 (Sammelliste 178): Zeile der Karte "Spiel" in den Optionen wie slot_options_text nach game.reload()
    /// ("Platz 1 · Schwierigkeitsgrad: Normal · ändern nur durch „Spielstand zurücksetzen“"). Liest den Spielstand
    /// aus lernplattform.db (vorher werden alle Spielschritte geschrieben), ohne das laufende Spiel anzufassen.
    /// "" wie Python, wenn das Spiel nicht geladen werden kann. Laeuft im Hintergrund.
    /// </summary>
    public static string OptionenZeile()
    {
        try
        {
            Spielschlange.AlleLeeren();
            _optionenInhalt ??= OptionenInhalt();
            var geraet = Pc ? "PC" : "Handy";
            return new Spielverwaltung(Programm.Zustand.Schreiber, geraet, _optionenInhalt, fachrichtung: Fr(),
                abschnitt: Programm.Zustand.SpielAbschnitt).OptionenZeile();
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException or SpielFehler or KeyNotFoundException)
        {
            return "";
        }
    }

    private static PyObjekt? _optionenInhalt;

    /// <summary>balancing.json des Spiels (Kaution in Prozent fuer den Erklaertext der Karte "Spiel").</summary>
    public static PyObjekt Balancing() => Py.Lesen(Muss("inhalte/spiel/balancing.json")) as PyObjekt ?? throw new InvalidDataException("balancing.json ist kein Objekt");

    /// <summary>
    /// CC0-Modelle (inhalte_csharp/grafik, Weisung P7-9 Nachtrag 3/4). Fehlen sie oder stimmt die
    /// Pruefsumme nicht, zeichnet die Stadt eigene Geometrie (das Spiel geht weiter); der Grund steht
    /// in <see cref="GrafikFehler"/> (Start-Test).
    /// </summary>
    public static GrafikBibliothek? GrafikLaden()
    {
        try
        {
            GrafikFehler = null;
            // Phase 13 Welle 4a (Weisung P12-28): dazu die mitgelieferten Stuecke aus dem Katalog des Stadtbau-Werkzeugs
            return GrafikBibliothek.Laden(Muss("inhalte_csharp/grafik/modelle.bin"),
                System.Text.Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/modelle.json")),
                System.Text.Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/zuordnung.json"))).Mit(KatalogVerbaut());
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException or KeyNotFoundException)
        {
            GrafikFehler = e.Message;
            return null;
        }
    }

    /// <summary>
    /// Phase 13 Welle 4a: die mitgelieferten Stuecke aus dem Katalog (<c>inhalte_csharp/grafik/katalog_verbaut.bin</c>, nur
    /// Verbautes, Erzeuger <c>werkzeuge/stadtbau/verbaut.py</c>), Pruefsumme aus <c>katalog_verbaut.json</c>.
    /// </summary>
    public static List<GrafikModell> KatalogVerbaut() =>
        GrafikBibliothek.KatalogLaden(Muss("inhalte_csharp/grafik/katalog_verbaut.bin"),
            System.Text.Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/katalog_verbaut.json")));

    /// <summary>Warum die CC0-Modelle nicht geladen wurden (null = geladen oder noch nicht versucht).</summary>
    public static string? GrafikFehler { get; private set; }

    /// <summary>Neuer Spielstand (nur im Arbeitsspeicher) mit der Probe-Figur, Tag 1 um 07:00 zu Hause.</summary>
    /// <remarks>Phase 8 W6: <paramref name="feste"/> = festzeiten.json, <paramref name="festzeit"/> und (W9) <paramref name="jahreszeit"/> wie bei <see cref="StadtSpiel"/>.</remarks>
    public static StadtSpiel Neu(Stadt stadt, GrafikBibliothek? grafik, PyObjekt? innenraeume, PyObjekt? geschaefte = null,
        PyObjekt? feste = null, Func<string?>? festzeit = null, Func<Jahreszeit>? jahreszeit = null)
    {
        var ablauf = new Spielablauf(stadt.Inhalt);
        ablauf.Profil(ProbeName, new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        return new StadtSpiel(stadt, ablauf, grafik, innenraeume, geschaefte, feste, festzeit, jahreszeit);
    }
}
