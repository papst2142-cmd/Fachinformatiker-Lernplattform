using System.Diagnostics;
using System.Text.Json.Nodes;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Design;
#if !GODOT
using Lernplattform.Messung;   // im Godot-Teil (U1, EE-W31) steht Messwerte unter Lernplattform.Programm
#endif

namespace Lernplattform.Programm;

/// <summary>
/// Phase 1: gemeinsamer Zustand der Oberflaeche. Liest beim Start einmal die
/// Einstellungen (K3), wendet Darstellung, Farbwelt und Schriftstufe an (K5) und
/// laedt die Lerninhalte im Hintergrund (Weisung P1-2, 3.3: die erste Ansicht
/// wartet nicht darauf).
/// </summary>
public static class Zustand
{
    public static Einstellungen Einstellungen { get; } = new();

    /// <summary>Zuletzt gelesene Einstellungen (mit Vorgaben).</summary>
    public static JsonObject Werte { get; private set; } = [];

    /// <summary>(Titel, Text), wenn einstellungen.json beim Start beschaedigt war (genau einmal).</summary>
    public static (string Titel, string Text)? DefektHinweis { get; private set; }

    /// <summary>
    /// Lerninhalte der gewaehlten Fachrichtung (Phase 9 W2: gemeinsame plus eigene, <see cref="Lerninhalte.Fuer"/>);
    /// laeuft im Hintergrund, null wenn das Laden scheiterte. Das Spiel nimmt davon nur <see cref="Lerninhalte.Bisher"/>.
    /// </summary>
    public static Task<Lerninhalte?> Inhalte { get; private set; } = Task.FromResult<Lerninhalte?>(null);

    /// <summary>Phase 9 W2: alle Inhalte (inhalte und inhalte_csharp/lernen), Grundlage jeder Sicht.</summary>
    public static Task<Lerninhalte?> AlleInhalte { get; private set; } = Task.FromResult<Lerninhalte?>(null);

    /// <summary>Fachrichtung der aktuellen <see cref="Inhalte"/> (si, ae, dpa, dv).</summary>
    public static string Sicht { get; private set; } = Core.Inhalte.Fachrichtungen.Vorgabe;

    /// <summary>Messpunkt "Inhalte laden" (alle Ordner, kalt, einmal je Programmstart); null bis fertig oder bei Fehler.</summary>
    public static double? InhalteLadenMs { get; private set; }

    /// <summary>A 0.94.0: Teilzeiten von "Inhalte laden" (Datei lesen, JSON lesen, Sicht aufbauen), nur Ausgabe; null bis fertig.</summary>
    public static string? InhalteLadenTeile { get; private set; }

    /// <summary>Gesamtzahlen und Zuordnungen fuer das Dashboard, nach den Lerninhalten.</summary>
    public static Task<DashboardInhalte?> DashboardInhalte { get; private set; } = Task.FromResult<DashboardInhalte?>(null);

    private static Lernstand? _lernstand;
    private static LernstandSchreiber? _schreiber;

    /// <summary>Phase 2: gemeinsamer Lernstand (lernplattform.db im Datenordner), beim ersten Gebrauch geoeffnet.</summary>
    public static Lernstand Lernstand => LazyInitializer.EnsureInitialized(ref _lernstand, ref _lernstandSperre,
        () => new Lernstand(null, text => Fehlermeldung?.Invoke(text)));

    private static object? _lernstandSperre;

    /// <summary>Speichert Antworten in den gemeinsamen Lernstand.</summary>
    public static LernstandSchreiber Schreiber => LazyInitializer.EnsureInitialized(ref _schreiber, ref _schreiberSperre,
        () => new LernstandSchreiber(Lernstand));

    private static object? _schreiberSperre;

    /// <summary>Verstaendliche Meldung je Fehlerart des Lernstands (Oberflaeche zeigt "Datenbankfehler").</summary>
    public static Action<string>? Fehlermeldung { get; set; }

    /// <summary>Beim Beenden des Programms (z. B. Aufgedecktes als angesehen speichern, flush_inputs).</summary>
    public static event Action? BeimBeenden;

    /// <summary>
    /// W3: offene Eingaben speichern (flush_inputs(revealed=False)): das Abschlussprojekt vor Sicherung
    /// und Uebernahme (Diff B), beim Verlassen der App am Handy und beim Beenden.
    /// </summary>
    public static event Action? BeiEingabenSpeichern;

    public static void EingabenSpeichern() => BeiEingabenSpeichern?.Invoke();

    public static void Beenden()
    {
        EingabenSpeichern();
        BeimBeenden?.Invoke();
    }

    /// <summary>StatusBook(db): Antworten neu lesen.</summary>
    public static StatusBuch BuchLesen() => new(Antwortbuch.Lesen(Lernstand));

    /// <summary>
    /// Zuordnung zum Rahmenplan (rechnet einige hundert Millisekunden), wie Pythons frp.warm_up
    /// gleich nach den Lerninhalten im Hintergrund vorbereitet; null wenn die Inhalte fehlen.
    /// </summary>
    public static Task<RahmenplanGewicht?> Gewicht { get; private set; } = Task.FromResult<RahmenplanGewicht?>(null);

    /// <summary>fresh_order(quelle): Rahmenplan-Reihenfolge der neuen Inhalte, je Aufruf mit den aktuellen Einstellungen.</summary>
    public static Func<List<string>, List<string>>? NeuReihenfolge(RahmenplanGewicht? gewicht, string quelle) =>
        gewicht?.NeuReihenfolge(quelle, RahmenplanWerte.Aus(Werte, gewicht), DateOnly.FromDateTime(DateTime.Now));

    /// <summary>
    /// Phase 2, L8: Suchtext der Lerninhalte, einmal je Programmlauf im Hintergrund vorbereitet
    /// (content_search_index); null wenn die Inhalte fehlen.
    /// </summary>
    public static Task<Core.Suche.Suchtext?> Suchtext { get; private set; } = Task.FromResult<Core.Suche.Suchtext?>(null);

    public static void Starten()
    {
        // Phase 5 BE2 (remove_stale_temp): Hilfsdatei eines abgebrochenen „Alles ersetzen“ entfernen
        Einstellungen.HilfsdateiEntfernen();
        DefektHinweis = Einstellungen.DefektHinweis();
        Werte = Einstellungen.Laden();
        Core.Daten.Abgleich.GeheimnisseSetzen(Werte);   // A7: Zugangsschluessel nie in die Fehlerdatei
        // Welle A 1.18.0 (L0, Weisung P12-424): eine laufende WiSo-Pruefung mit alten Fragetexten einmal umschreiben
        if (Core.Daten.AlteFragetexte.LaufendeUmschreiben(Werte.DeepClone().AsObject()))
        {
            Aendere(w => Core.Daten.AlteFragetexte.LaufendeUmschreiben(w));
        }
        DesignAnwenden();
        AlleInhalte = Task.Run(InhalteLaden);
        Inhalte = AlleInhalte.ContinueWith(t => !t.IsCompletedSuccessfully || t.Result is not { } alle ? null
            : _ersteSicht is { } erste && erste.Sicht == Sicht ? erste : alle.Fuer(Sicht), TaskScheduler.Default);
        AbgeleiteteStarten();
        // Phase 11 FW5b (Sammelliste 186): alte Fehlbuchungen von FIAE/FIDP/FIDV-Klausuren berichtigen (mit Kopie vorher,
        // unter Vorgaenge); im Hintergrund, nur wenn es solche Zeilen gibt
        Nacharbeit = AlleInhalte.ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is not { } alle)
            {
                return;
            }
            try
            {
                // Welle A 1.18.0 (L0, Weisung P12-424): alte Fragetexte im Lernstand umschreiben (Kopie vorher, nur wenn es welche gibt)
                Core.Daten.AlteFragetexte.Ausfuehren(Lernstand);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
            try
            {
                // Pruefung 2026 (Weisung L-08 Punkt 5 a): ein offener Lauf der entfernten alten Probeklausur wird einmal beendet und
                // als „alte Form – abgebrochen“ gebucht (nur wenn einer offen ist; misslingt es, bleibt er fuer den naechsten Start)
                if (Core.Pruefung.AlteKlausur.Offen(Einstellungen.Laden()))
                {
                    Core.Pruefung.AlteKlausur.Beenden(new Core.Pruefung.KlausurInhalte(alle), Schreiber, Einstellungen.Laden, Aendere,
                        DateTimeOffset.Now, TimeZoneInfo.Local);
                }
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
            try
            {
                // Welle A 1.30.0 (Meldung P12-314, E1): die Bereinigung vergleicht Titel an FISI-Stellen; fehlt lernen_si, laeuft sie
                // nicht (im Zweifel nichts aendern). Bereinigung.cs selbst bleibt unveraendert.
                if (BereinigungMoeglich(Aktuell))
                {
                    Core.Daten.Bereinigung.Ausfuehren(Lernstand, alle);
                }
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
        }, CancellationToken.None, TaskContinuationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <summary>Die Nacharbeit nach dem Laden der Inhalte (alte Fragetexte, alte Klausur, Bereinigung), die in den Lernstand schreiben kann.</summary>
    public static Task Nacharbeit { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// U1 Schritt 3 (EE-W31): Probe "gleicher Lernstand ergibt bytegleiche Sicherung" fuer App und Godot-Teil (beide bauen diese Datei):
    /// nach <see cref="Starten"/> und der <see cref="Nacharbeit"/> eine Sicherung wie "Sicherung erstellen" schreiben, mit festem
    /// Geraet und fester Zeit, damit nur der Lernstand und die Einstellungen zaehlen. Nur fuer die Probe der CI.
    /// </summary>
    public static void SicherungsProbe(string datei)
    {
        var inhalte = Inhalte.GetAwaiter().GetResult();
        Nacharbeit.GetAwaiter().GetResult();
        // dazu die geladenen Inhalte als Zaehlung (gleiche eingebettete Dateien in App und Godot-Teil, sonst verschieden)
        File.WriteAllText(datei + ".inhalte", inhalte is null ? "keine Inhalte\n" : string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"sicht {Sicht} quiz {inhalte.Quizfragen.Count} karten {inhalte.Karteikarten.Count} ap2 {inhalte.Ap2Szenarien.Count} projekte {inhalte.Testprojekte.Count} pakete {Aktuell.Pakete.Count} fragen {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("|", inhalte.Quizfragen.Select(q => q.Frage)) + "#" + string.Join("|", inhalte.Karteikarten.Select(k => k.Frage))))).AsSpan(0, 16)}\n"));
        var bytes = Core.Daten.Ruecksicherung.Erstellen(Lernstand, Einstellungen, Aktualisierung.Aktualisierung.Anzeige, "sicherungsprobe",
            new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Local));
        File.WriteAllBytes(datei, bytes);
    }

    /// <summary>
    /// Welle A 1.30.0 (Meldung P12-314 Frage 1, Empfehlung a): die Vorlagen der Firmenprojekte des Spiels, ganz aus
    /// inhalte/projektarbeiten.json (im Programm als inhalte/spiel_vorlagen/), umgewandelt wie load_content; null bei einem Fehler.
    /// </summary>
    public static IReadOnlyList<System.Text.Json.Nodes.JsonObject>? SpielVorlagen() => _spielVorlagen.Value;

    /// <summary>
    /// Welle A 1.30.0 (Fund Lauf 1351, Frage an Nico, Empfehlung a wie P12-488): das Spiel liest alle bisherigen Inhalte (Wissensstand,
    /// Lern-Links, Pruefungen). Traegt <paramref name="bisher"/> FISI-Platzhalter (Paket lernen_si fehlt), nimmt es die ganze Kopie
    /// aus dem Programm (inhalte/spiel_vorlagen/), sonst <paramref name="bisher"/> selbst; so ist das Spiel in jedem Fall wie heute.
    /// </summary>
    public static Lerninhalte? SpielInhalte(Lerninhalte? bisher) =>
        bisher is null || !bisher.Karteikarten.Any(e => e.ImPaket) && !bisher.Quizfragen.Any(e => e.ImPaket) && !bisher.Ap2Szenarien.Any(e => e.ImPaket)
            && !bisher.Testprojekte.Any(e => e.ImPaket)
            ? bisher
            : _spielInhalte.Value;

    private static readonly Lazy<Lerninhalte?> _spielInhalte = new(() =>
    {
        try
        {
            return Lerninhalte.Laden(n => Ressource("inhalte/spiel_vorlagen/" + n + ".json") ?? Ressource("inhalte/" + n + ".json")
                ?? throw new FileNotFoundException("inhalte/" + n + ".json fehlt im Programm"));
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return null;
        }
    });

    private static readonly Lazy<IReadOnlyList<System.Text.Json.Nodes.JsonObject>?> _spielVorlagen = new(() =>
    {
        try
        {
            return Lerninhalte.LadeListe(Ressource("inhalte/spiel_vorlagen/projektarbeiten.json")
                ?? throw new FileNotFoundException("Spielvorlagen fehlen"), "projektarbeiten");
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return null;
        }
    });

    private static bool? _offen;

    /// <summary>
    /// Welle A 1.30.0 (Sammelliste 484, Nico P12-311 4a): noch keine Fachrichtung gewaehlt („Überspringen“ in dieser Version):
    /// keine Fachrichtung im Lernstand und der Merker <see cref="Core.Hilfe.AusbildungFrage.OffenSchluessel"/>. Nur lesen; neu
    /// bestimmt nach <see cref="OffenNeu"/> (Sicht pruefen). Bei einem Lesefehler false (dann gilt FISI wie bisher).
    /// </summary>
    public static bool FachrichtungOffen
    {
        get
        {
            if (_offen is { } offen)
            {
                return offen;
            }
            try
            {
                _offen = Core.Hilfe.AusbildungFrage.NochOffen(Core.Pruefung.Ausbildung.Gewaehlt(Schreiber), Werte);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                _offen = false;
            }
            return _offen.Value;
        }
    }

    private static bool? _fehltKarte;

    /// <summary>
    /// Welle A 1.30.0 (Weisung P12-489): darf die Startseite die Karte „Für … fehlt“ zeigen (Regel
    /// <see cref="Core.Hilfe.AusbildungFrage.FehltKarteErlaubt"/>)? Vor der Wahl nicht; solange die Frage laeuft, auch nicht (das
    /// prueft der Aufrufer, es wird nicht gemerkt). Nur lesen, neu bestimmt nach <see cref="OffenNeu"/>. Bei einem Lesefehler true
    /// (dann gilt wie bisher).
    /// </summary>
    public static bool FehltKarteErlaubt(bool frageLaeuft)
    {
        if (frageLaeuft)
        {
            return false;
        }
        if (_fehltKarte is { } erlaubt)
        {
            return erlaubt;
        }
        try
        {
            _fehltKarte = Core.Hilfe.AusbildungFrage.FehltKarteErlaubt(Core.Pruefung.Ausbildung.Gewaehlt(Schreiber), Werte, false);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            _fehltKarte = true;
        }
        return _fehltKarte.Value;
    }

    /// <summary>Den Zustand „noch keine Fachrichtung gewählt“ beim naechsten Lesen neu bestimmen.</summary>
    public static void OffenNeu()
    {
        _offen = null;
        _fehltKarte = null;
    }

    /// <summary>Welle A 1.30.0: Bereinigung nur, wenn die FISI-Eintraege da sind (Regel und Test in Core).</summary>
    internal static bool BereinigungMoeglich(LernenOrdner ordner) => Core.Pakete.FachrichtungsPaket.BereinigungMoeglich(ordner);

    /// <summary>
    /// Phase 9 W2: Sicht auf eine andere Fachrichtung umstellen (nach der Wahl in den Optionen, beim Start und
    /// nach Abgleich, Uebernahme oder Ruecksicherung). Nur Anzeige: der Lernstand bleibt, wie er ist.
    /// false: schon diese Sicht.
    /// </summary>
    public static bool SichtSetzen(string fachrichtung)
    {
        if (fachrichtung == Sicht || !Core.Inhalte.Fachrichtungen.Werte.Contains(fachrichtung))
        {
            return false;
        }
        // fertige Sicht merken: ein Wechsel zurueck braucht Inhalte, Rahmenplan-Zuordnung, Suchtext und Dashboard nicht neu
        if (Inhalte.IsCompletedSuccessfully && Inhalte.Result is not null)
        {
            Gemerkt[Sicht] = (Inhalte, Gewicht, Suchtext, DashboardInhalte);
        }
        Sicht = fachrichtung;
        if (Gemerkt.TryGetValue(fachrichtung, out var gemerkt))
        {
            (Inhalte, Gewicht, Suchtext, DashboardInhalte) = gemerkt;
            return true;
        }
        // Phase 10 W1 (Weisung P9-13, Nico 5): neue Inhalte einer noch nicht geladenen Fachrichtung nachladen; die
        // Oberflaeche zeigt solange die Ladeanzeige (LaedtNach), der Lernstand bleibt
        var uhr = Stopwatch.StartNew();
        var nachladen = AlleInhalte.IsCompletedSuccessfully && AlleInhalte.Result is { } geladen && !geladen.HatFachrichtung(fachrichtung)
            || !AlleInhalte.IsCompleted;
        // Weisung L-60 (nur Messung): Zeitanteile des Nachladens mit Namen (Warten auf einen Faden, Nachladen, Sicht, GC-Pause)
        var teile = new NachladenTeileUhr(uhr);
        AlleInhalte = AlleInhalte.ContinueWith(t =>
        {
            teile.Begonnen();
            var ergebnis = t.IsCompletedSuccessfully && t.Result is { } alle ? Nachladen(alle, fachrichtung) : null;
            teile.Nachgeladen();
            return ergebnis;
        }, TaskScheduler.Default);
        Inhalte = AlleInhalte.ContinueWith(t =>
        {
            teile.SichtBegonnen();
            var sicht = t.IsCompletedSuccessfully ? t.Result?.Fuer(fachrichtung) : null;
            if (nachladen && sicht is not null)
            {
                NachladenMs[fachrichtung] = uhr.Elapsed.TotalMilliseconds;
                NachladenTeile[fachrichtung] = teile.Text(uhr.Elapsed.TotalMilliseconds);
                Messpunktdienst.Notieren(Core.Diagnose.Messpunkte.Punkt.FachrichtungWechseln, uhr.Elapsed.TotalMilliseconds, fachrichtung);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Fachrichtung {fachrichtung} nachgeladen (bis die Sicht steht): {uhr.Elapsed.TotalMilliseconds:F0} ms"));
            }
            return sicht;
        }, TaskScheduler.Default);
        NachladenUhr = nachladen ? uhr : null;
        AbgeleiteteStarten();
        return true;
    }

    /// <summary>Phase 10 W1: Messpunkt "Fachrichtung nachladen" je Fachrichtung (Wechsel bis die Sicht steht), ms.</summary>
    public static System.Collections.Concurrent.ConcurrentDictionary<string, double> NachladenMs { get; } = new(StringComparer.Ordinal);

    /// <summary>Weisung L-60 (nur Messung): Zeitanteile je nachgeladener Fachrichtung als Text fuer den Start-Test.</summary>
    public static System.Collections.Concurrent.ConcurrentDictionary<string, string> NachladenTeile { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Weisung L-60 (nur Messung): Zeitpunkte eines Nachladens ab dem Wechsel. "Warten" = bis ein Hintergrund-Faden die Arbeit
    /// beginnt (der Wechsel selbst und alles, was vorher in der Schlange steht), "Nachladen" = Dateien lesen, JSON und Umwandeln,
    /// "bis Sicht" = Warten auf den naechsten Faden, "Sicht" = Sicht der Fachrichtung bilden; GC-Pause = Zeit, in der die
    /// Speicherbereinigung alle Faeden anhielt (ganzer Vorgang).
    /// </summary>
    private sealed class NachladenTeileUhr(Stopwatch uhr)
    {
        private readonly TimeSpan _pause = GC.GetTotalPauseDuration();
        private readonly int _gc0 = GC.CollectionCount(0), _gc1 = GC.CollectionCount(1), _gc2 = GC.CollectionCount(2);
        private readonly int _faeden = System.Threading.ThreadPool.ThreadCount;
        private readonly long _offen = System.Threading.ThreadPool.PendingWorkItemCount;
        private double _begonnen = -1, _nachgeladen = -1, _sicht = -1;

        public void Begonnen() => _begonnen = uhr.Elapsed.TotalMilliseconds;

        public void Nachgeladen() => _nachgeladen = uhr.Elapsed.TotalMilliseconds;

        public void SichtBegonnen() => _sicht = uhr.Elapsed.TotalMilliseconds;

        public string Text(double ende) => string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Teile: Warten {_begonnen:F0} ms, Nachladen {_nachgeladen - _begonnen:F0} ms, bis Sicht {_sicht - _nachgeladen:F0} ms, Sicht {ende - _sicht:F0} ms; GC {GC.CollectionCount(0) - _gc0}/{GC.CollectionCount(1) - _gc1}/{GC.CollectionCount(2) - _gc2}, Pause {(GC.GetTotalPauseDuration() - _pause).TotalMilliseconds:F0} ms; {Environment.ProcessorCount} Kerne, beim Wechsel {_faeden} Faeden und {_offen} wartende Arbeiten");
    }

    /// <summary>Phase 10 W1: Uhr des laufenden Nachladens (null = keins); die Ladeanzeige richtet sich danach.</summary>
    private static Stopwatch? NachladenUhr { get; set; }

    /// <summary>Phase 10 W1: wird gerade eine Fachrichtung nachgeladen, und seit wie vielen Sekunden?</summary>
    public static (bool Laedt, double Sekunden) Nachladestand => NachladenUhr is { } uhr && !Inhalte.IsCompleted
        ? (true, uhr.Elapsed.TotalSeconds) : (false, 0);

    private static Lerninhalte Nachladen(Lerninhalte alle, string fachrichtung)
    {
        try
        {
            return alle.MitFachrichtung(fachrichtung);
        }
        catch (Exception fehler)
        {
            // eine kaputte Datei in inhalte_csharp/lernen nimmt die geladenen Inhalte nie mit (wie beim Start)
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            Messwerte.Notiere("Lerninhalte: FEHLER beim Nachladen " + fehler.GetType().Name + ", Fachrichtung ohne eigene Inhalte");
            return alle;
        }
    }

    private static readonly Dictionary<string, (Task<Lerninhalte?> Inhalte, Task<RahmenplanGewicht?> Gewicht,
        Task<Core.Suche.Suchtext?> Suchtext, Task<DashboardInhalte?> Dashboard)> Gemerkt = new(StringComparer.Ordinal);

    /// <summary>Start-Test: gemerkte Sichten vergessen, damit jede Messung des Wechsels alles neu baut (streng).</summary>
    public static void SichtenVergessen() => Gemerkt.Clear();

    /// <summary>Phase 9 W2: die Fachrichtung wurde gespeichert (Optionen); die Oberflaeche stellt die Sicht um.</summary>
    public static event Action? AusbildungGeaendert;

    public static void AusbildungGespeichert() => AusbildungGeaendert?.Invoke();

    /// <summary>
    /// Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 422 Gruppe 1): die Werte der gewichteten Reihenfolge fuer die
    /// Karteikarten und Pruefungsfragen der Sicht im Hintergrund vorab rechnen (eigener Hintergrund-Schritt, die
    /// Rahmenplan-Zuordnung ist schon fertig). Das erste Oeffnen von Karteikarten und Pruefungstrainer sortiert dann nur noch.
    /// Die Einstellungen werden als Ganzes ersetzt, nie veraendert; hier gilt der Stand von jetzt (andere Werte = neue Rechnung).
    /// </summary>
    private static void ReihenfolgeVorbereiten(RahmenplanGewicht gewicht, Lerninhalte sicht)
    {
        var werte = RahmenplanWerte.Aus(Werte, gewicht);
        if (!werte.Gewichtung)
        {
            return;
        }
        var heute = DateOnly.FromDateTime(DateTime.Now);
        _ = Task.Run(() =>
        {
            try
            {
                var uhr = Stopwatch.StartNew();
                gewicht.Vorbereiten(Quellen.Karte, sicht.Karteikarten.Select(k => k.Frage!), werte, heute);
                gewicht.Vorbereiten(Quellen.Quiz, sicht.Quizfragen.Select(q => q.Frage!), werte, heute);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Reihenfolge der Karten und Fragen im Hintergrund vorbereitet: {uhr.Elapsed.TotalMilliseconds:F0} ms"));
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
        });
    }

    /// <summary>Rahmenplan-Zuordnung, Suchtext und Dashboard-Zahlen zur aktuellen Sicht im Hintergrund.</summary>
    private static void AbgeleiteteStarten()
    {
        Gewicht = Inhalte.ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is null)
            {
                return null;
            }
            try
            {
                var uhr = Stopwatch.StartNew();
                var gewicht = new RahmenplanGewicht(t.Result);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Rahmenplan-Zuordnung im Hintergrund vorbereitet: {uhr.Elapsed.TotalMilliseconds:F0} ms"));
                ReihenfolgeVorbereiten(gewicht, t.Result);
                return gewicht;
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                return null;
            }
        }, TaskScheduler.Default);
        Suchtext = Inhalte.ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is null)
            {
                return null;
            }
            try
            {
                var uhr = Stopwatch.StartNew();
                var text = new Core.Suche.Suchtext(t.Result);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Suchtext im Hintergrund vorbereitet: {uhr.Elapsed.TotalMilliseconds:F0} ms"));
                return text;
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                return null;
            }
        }, TaskScheduler.Default);
        DashboardInhalte = Inhalte.ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is null)
            {
                return null;
            }
            try
            {
                var uhr = Stopwatch.StartNew();
                var uebungen = UebungSicht(t.Result.Sicht ?? Fachrichtungen.Systemintegration);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Uebungsaufgaben der Sicht fuer Dashboard und Fortschritt im Hintergrund: {uebungen.Aufgaben.Count} Aufgaben, {uhr.Elapsed.TotalMilliseconds:F0} ms"));
                return new DashboardInhalte(t.Result, EingebauteDatei("spiel/balancing"), uebungen);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                return null;
            }
        }, TaskScheduler.Default);
    }

    private static Lerninhalte? _ersteSicht;

    private static Lerninhalte? InhalteLaden()
    {
        // Phase 9 W2: erst alle Ordner laden (sofort, wie bisher), danach die gewaehlte Fachrichtung aus dem
        // Lernstand lesen (beim ersten Start legt die Oberflaeche ihn gleichzeitig an) und die Sicht bilden;
        // gemessen wird das Laden und die Sicht, nicht das Lesen der Wahl
        string Wahl()
        {
            try
            {
                return Core.Pruefung.Ausbildung.Aktuell(Schreiber);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                return Fachrichtungen.Vorgabe;
            }
        }
        Core.Diagnose.LadeTeile.Zuruecksetzen();
        var uhr = Stopwatch.StartNew();
        try
        {
            // Phase 10 W1 (Weisung P9-13, Nico 5): erst die bisherigen Inhalte, dann die Wahl, dann aus
            // inhalte_csharp/lernen nur die neuen Inhalte der gewaehlten Fachrichtung (die anderen beim Wechsel)
            var eingebaut = Eingebaut;
            eingebaut.Vorab();     // die Listen aus inhalte_csharp/lernen lesen schon, waehrend die bisherigen laden
            // Welle A 1.5.0 (Weisung P12-358): FIAE, FIDP und FIDV kommen nur noch aus den Paketen im Datenordner. Ihre Pruefung
            // („nur angehaengt“) laeuft auf eigenem Faden schon, waehrend die bisherigen Inhalte laden (vorher danach); die
            // Ladepruefung ihrer Saetze laeuft weiter nebenher, waehrend die Inhalte gebildet werden (siehe unten). Ein Paket, das
            // mit genau dieser App schon ganz gut war, pruefen beide nicht noch einmal (PaketAblage.PruefKennung, Lauf 1193)
            var paketeLesen = Task.Factory.StartNew(PaketeOffenLesen, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            var bisher = Lerninhalte.Laden(n => Core.Diagnose.LadeTeile.Datei(() => EingebauteDatei(n)));
            // Welle A 0.91.0 (Weisung P12-300): gueltige Fachrichtungs-Pakete aus dem Datenordner (geprueft „nur angehaengt“)
            var pakete = paketeLesen.GetAwaiter().GetResult();
            var lernen = MitPaketen(eingebaut, [.. pakete.Select(p => p.Inhalt)]);
            uhr.Stop();
            var wahlUhr = Stopwatch.StartNew();
            Sicht = Wahl();
            Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Fachrichtung aus dem Lernstand gelesen: {wahlUhr.ElapsedMilliseconds} ms"));
            uhr.Start();
            IReadOnlyCollection<string> geladen = Sicht == Fachrichtungen.Systemintegration ? [Sicht] : [Fachrichtungen.Systemintegration, Sicht];
            Lerninhalte Bilden(LernenOrdner ordner) => Lerninhalte.MitLernenSicher(() => bisher, ordner, fehler =>
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                Messwerte.Notiere("Lerninhalte: FEHLER in inhalte_csharp/lernen " + fehler.GetType().Name + ", nur die bisherigen Inhalte");
            }, geladen);
            var inhalte = Bilden(lernen);
            // erst wenn auch die Saetze jedes Pakets die Ladepruefung bestanden haben, gelten seine Inhalte; faellt eines durch
            // (wie bisher: das Paket ist rot und zaehlt nicht), werden die Inhalte ohne es neu gebildet
            var gute = SaetzeGeprueft(pakete);
            if (gute.Count != pakete.Count)
            {
                lernen = MitPaketen(eingebaut, gute);
                inhalte = Bilden(lernen);
            }
            var sichtUhr = Stopwatch.StartNew();
            _ersteSicht = inhalte.Fuer(Sicht);
            InhalteLadenMs = uhr.Elapsed.TotalMilliseconds;
            // A 0.94.0 (Weisung P12-304 Punkt 3): Teilzeiten nur fuer die Ausgabe
            // Welle A 0.97.0 (Weisung P12-312 Punkt 6, E1): zusaetzlich die Zeit im Hauptfaden (nur Ausgabe)
            InhalteLadenTeile = Core.Diagnose.LadeTeile.Text(Core.Diagnose.LadeTeile.DateiMs, Core.Diagnose.LadeTeile.JsonMs,
                sichtUhr.Elapsed.TotalMilliseconds, Core.Diagnose.LadeTeile.DateiHauptMs, Core.Diagnose.LadeTeile.JsonHauptMs);
            Messpunktdienst.Notieren(Core.Diagnose.Messpunkte.Punkt.InhalteLaden, uhr.Elapsed.TotalMilliseconds);
            Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"Lerninhalte im Hintergrund geladen: {uhr.Elapsed.TotalMilliseconds:F0} ms"));
            return inhalte;
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            Messwerte.Notiere("Lerninhalte: FEHLER " + fehler.GetType().Name);
            return null;
        }
    }

    /// <summary>Welle A 0.91.0: die Dateien aus inhalte_csharp/lernen, die die App selbst mitbringt (Grundstand), einmal gelesen.</summary>
    internal static LernenOrdner Eingebaut => LazyInitializer.EnsureInitialized(ref _eingebaut,
        () => new LernenOrdner(n => Core.Diagnose.LadeTeile.Datei(() => LernenDatei(n)),
            n => Core.Diagnose.LadeTeile.Datei(() => Ressource("inhalte_csharp/lernen_teile/" + n)))
        {
            // Welle A 1.30.0 (Sammelliste 484): die bisherigen Dateien mit den Platzhaltern der FISI-Eintraege (fuer lernen_si)
            BisherLesen = n => Ressource("inhalte/" + n + ".json"),
        });

    private static LernenOrdner? _eingebaut;

    /// <summary>Welle A 0.91.0: Ordner der aktuellen Inhalte (Grundstand mit den geladenen Fachrichtungs-Paketen).</summary>
    internal static LernenOrdner Aktuell => _aktuell ?? Eingebaut;

    private static LernenOrdner? _aktuell;

    /// <summary>
    /// Welle A 1.38.0 (Weisung P12-526): der Abschnitt <c>spiel</c> des geladenen Fachrichtungs-Pakets (null = keiner, FISI immer
    /// null). Das Spiel haengt ihn an den Spielinhalt der Spielstaende dieser Fachrichtung (derselbe Leser wie im Werkzeug).
    /// </summary>
    internal static Core.Spiel.FachrichtungsSpiel.Abschnitt? SpielAbschnitt(string fachrichtung) =>
        Aktuell.Pakete.TryGetValue(fachrichtung, out var paket) ? paket.Spiel : null;

    private static LernenOrdner MitPaketen(LernenOrdner eingebaut) => MitPaketen(eingebaut, PaketeLesen());

    /// <summary>Gueltige Fachrichtungs-Pakete aus dem Datenordner (geprueft); nie ein Absturz: bei einem Fehler keine.</summary>
    private static IReadOnlyList<Core.Pakete.FachrichtungsInhalt> PaketeLesen()
    {
        try
        {
            return PaketDienst.Verwaltung.Fachrichtungen();
        }
        catch (Exception fehler)
        {
            // nie ein Absturz: ohne Pakete gilt der Grundstand
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return [];
        }
    }

    /// <summary>
    /// Welle A 1.5.0: wie <see cref="PaketeLesen"/> fuer den Start, die Ladepruefung der Saetze laeuft noch (siehe
    /// <see cref="SaetzeGeprueft"/>); nie ein Absturz: bei einem Fehler keine.
    /// </summary>
    private static IReadOnlyList<(Core.Pakete.FachrichtungsInhalt Inhalt, Task<string?> Saetze)> PaketeOffenLesen()
    {
        try
        {
            return PaketDienst.Verwaltung.FachrichtungenOffen();
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return [];
        }
    }

    /// <summary>
    /// Welle A 1.5.0: wartet die Ladepruefung der Saetze jedes Pakets ab und gibt nur die Pakete zurueck, deren Saetze sie
    /// bestanden haben (gleich dem Ergebnis von <see cref="PaketeLesen"/>). Ein unerwarteter Fehler verwirft das Paket.
    /// </summary>
    private static IReadOnlyList<Core.Pakete.FachrichtungsInhalt> SaetzeGeprueft(IReadOnlyList<(Core.Pakete.FachrichtungsInhalt Inhalt, Task<string?> Saetze)> pakete)
    {
        var gute = new List<Core.Pakete.FachrichtungsInhalt>(pakete.Count);
        foreach (var (inhalt, saetze) in pakete)
        {
            try
            {
                if (saetze.GetAwaiter().GetResult() is { } grund)
                {
                    Messwerte.Notiere("Fachrichtungs-Paket " + inhalt.Fachrichtung + " nicht genommen: " + grund);
                    continue;
                }
                gute.Add(inhalt);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
        }
        return gute;
    }

    private static LernenOrdner MitPaketen(LernenOrdner eingebaut, IReadOnlyList<Core.Pakete.FachrichtungsInhalt> pakete)
    {
        var ordner = pakete.Count == 0 ? eingebaut : eingebaut.MitPaketen(pakete);
        _aktuell = ordner;
        _echt = NeuerBestand();
        _uebung = null;
        _uebungTeile = null;
        return ordner;
    }

    /// <summary>Welle A 0.91.0: Messpunkt „Fachrichtungs-Paket einsetzen &lt;FR&gt;“ (Pruefen bis die Sicht steht), ms.</summary>
    public static System.Collections.Concurrent.ConcurrentDictionary<string, double> EinsetzenMs { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Welle A 0.91.0 (Weisung P12-300): nach Laden oder Entfernen eines Fachrichtungs-Pakets die Inhalte neu bilden (die
    /// bisherigen Inhalte werden nicht neu gelesen, der Lernstand bleibt, wie er ist). <paramref name="uhr"/> laeuft schon seit
    /// dem Pruefen (Messpunkt „Fachrichtungs-Paket einsetzen &lt;FR&gt;“ bis die Sicht steht); null = nicht messen.
    /// </summary>
    public static Task<Lerninhalte?> PaketeNeu(string? fachrichtung, Stopwatch? uhr = null)
    {
        var vorher = AlleInhalte;
        AlleInhalte = vorher.ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is not { } alle)
            {
                return null;
            }
            var ordner = MitPaketen(Eingebaut);
            void Fehler(Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                Messwerte.Notiere("Lerninhalte: FEHLER mit Fachrichtungs-Paket " + fehler.GetType().Name + ", nur die bisherigen Inhalte");
            }
            if (fachrichtung is not null && alle.Alle.Geladen is not null)
            {
                // nur die Eintraege dieser Fachrichtung neu umwandeln, die anderen wiederverwenden (gleiches Ergebnis wie ganz neu)
                try
                {
                    var neu = alle.MitPaketNeu(ordner, fachrichtung);
                    return neu.HatFachrichtung(Sicht) ? neu : neu.MitFachrichtung(Sicht);
                }
                catch (Exception ausnahme) when (ausnahme is not OutOfMemoryException)
                {
                    Fehler(ausnahme);
                }
            }
            return Lerninhalte.MitLernenSicher(() => alle.Bisher, ordner, Fehler, alle.Alle.Geladen is { } g ? [.. g, Sicht] : null);
        }, TaskScheduler.Default);
        Gemerkt.Clear();
        Inhalte = AlleInhalte.ContinueWith(t =>
        {
            var sicht = t.IsCompletedSuccessfully ? t.Result?.Fuer(Sicht) : null;
            if (uhr is not null && sicht is not null && fachrichtung is not null)
            {
                var ms = uhr.Elapsed.TotalMilliseconds;
                EinsetzenMs[fachrichtung] = ms;
                Messpunktdienst.Notieren(Core.Diagnose.Messpunkte.Punkt.FachrichtungsPaketEinsetzen, ms, fachrichtung);
                Messwerte.Notiere(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"Fachrichtungs-Paket {fachrichtung} eingesetzt (Pruefen bis die Sicht steht): {ms:F0} ms"));
            }
            return sicht;
        }, TaskScheduler.Default);
        AbgeleiteteStarten();
        InhalteGeaendert?.Invoke();
        return Inhalte;
    }

    /// <summary>Welle A 0.91.0: die Inhalte wurden nach Laden oder Entfernen eines Fachrichtungs-Pakets neu gebildet.</summary>
    public static event Action? InhalteGeaendert;

    /// <summary>
    /// W3: Fragen fuers Fachgespraech (inhalte/fachgespraech.json, _load_questions); leer bei einem Lesefehler. Welle A 1.30.0
    /// (Sammelliste 484): die FISI-Fragen stehen im Programm als Platzhalter und kommen mit dem Paket lernen_si an derselben
    /// Stelle dazu (gleiche Reihenfolge wie die ganze Datei); je Paket einmal gebildet.
    /// </summary>
    public static IReadOnlyList<Core.Projekt.ProjektFrage> Fachfragen()
    {
        var paket = Aktuell.Pakete.GetValueOrDefault(Core.Pakete.FachrichtungsPaket.BisherFachrichtung);
        var gemerkt = _fachfragen;
        if (gemerkt is not null && ReferenceEquals(gemerkt.Value.Paket, paket))
        {
            return gemerkt.Value.Fragen;
        }
        List<Core.Projekt.ProjektFrage> fragen;
        try
        {
            fragen = Core.Projekt.Fachgespraech.Laden(Core.Pakete.BisherDateien.Fuellen(EingebauteDatei("fachgespraech"),
                Core.Inhalte.Lerninhalte.FachgespraechDatei, paket));
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            fragen = [];
        }
        _fachfragen = (paket, fragen);
        return fragen;
    }

    private static (Core.Pakete.FachrichtungsInhalt? Paket, List<Core.Projekt.ProjektFrage> Fragen)? _fachfragen;

    /// <summary>
    /// Phase 9 W2: Fragen fuers Fachgespraech der aktuellen Sicht (FISI alle, sonst die gemeinsamen nach
    /// einteilung_bisher.json); die Liste liest bei jedem Zugriff die aktuelle Sicht. Phase 10 W2: dahinter die
    /// eigenen neuen Fragen der Fachrichtung aus inhalte_csharp/lernen/fachgespraech.json.
    /// </summary>
    public static IReadOnlyList<Core.Projekt.ProjektFrage> FachfragenSicht { get; } = new Core.Projekt.SichtListe<Core.Projekt.ProjektFrage>(() =>
    {
        var alle = Fachfragen();
        if (Sicht == Core.Inhalte.Fachrichtungen.Systemintegration || !AlleInhalte.IsCompletedSuccessfully || AlleInhalte.Result is not { } inhalte)
        {
            return alle;
        }
        return inhalte.FachgespraechFuer(alle, Sicht);
    });

    /// <summary>A 0.76.0: Pruefungssaetze im echten Format, einmal geladen (Hintergrund ab dem ersten Zugriff), nie ein Absturz.</summary>
    /// <summary>Welle A 0.91.0: mit den Saetzen der geladenen Fachrichtungs-Pakete (neu nach Laden oder Entfernen).</summary>
    private static Lazy<Core.Pruefung.Echt.EchtBestand> _echt = NeuerBestand();

    private static Lazy<Core.Pruefung.Echt.EchtBestand> NeuerBestand()
    {
        var ordner = Aktuell;
        // A 0.94.0: ersetzte Saetze (ausschluss.json eines aelteren Pakets) bleiben fuer offene Laeufe im Bestand, werden aber
        // nicht mehr angeboten; A 1.18.0: geloeschte Saetze (geloescht.json) beenden einen offenen Lauf
        return new(() => Core.Pruefung.Echt.EchtSaetze.Laden(ordner.Saetze(), ordner.AusgeschlosseneSaetze(), ordner.GeloeschteSaetze()));
    }

    public static Core.Pruefung.Echt.EchtBestand EchtBestand => _echt.Value;

    /// <summary>
    /// Pruefung 2026: WiSo-Saetze im Format 2026 (inhalte_csharp/lernen/wiso_2026.json, gilt fuer alle Fachrichtungen), einmal
    /// geladen; die Ladepruefung der Datei sichern die Tests (Wiso2026Tests), im Programm nie ein Absturz.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<Core.Pruefung.Wiso2026.WisoSatz>> _wiso = new(() =>
    {
        try
        {
            return LernenDatei("wiso_2026") is { } bytes ? Core.Pruefung.Wiso2026.WisoLader.Laden(System.Text.Encoding.UTF8.GetString(bytes)) : [];
        }
        catch (Core.Pruefung.Wiso2026.WisoLadefehler)
        {
            return [];
        }
    });

    public static IReadOnlyList<Core.Pruefung.Wiso2026.WisoSatz> WisoSaetze => _wiso.Value;

    /// <summary>
    /// U525 U0: Übungsaufgaben im Format 2026 (inhalte_csharp/lernen/uebungsaufgaben_2026_<teil>.json, je Teil-Thread eine Datei), einmal geladen; die Ladepruefung
    /// meldet jeden Fehler (Tests <c>Uebung2026Tests</c>), im Programm nie ein Absturz. U525 Schritt 2 (Plan U525-11): FIAE, FIDP, FIDV
    /// und FISI nur aus den geladenen Fachrichtungs-Paketen, AP1 aus der App; nach jedem Wechsel der Pakete neu.
    /// </summary>
    private static Core.Pruefung.Echt.UebungBestand? _uebung;

    public static Core.Pruefung.Echt.UebungBestand UebungBestand => UebungProbe ?? LazyInitializer.EnsureInitialized(ref _uebung, () =>
        UebungTeile.Alle(Core.Pruefung.Echt.Uebung2026.Teile));

    /// <summary>
    /// U525 (voller Lauf 1578, macOS „Fortschritt bis Werte und Abdeckung“ 1575-2025 ms): nur die Teile der Sicht
    /// <paramref name="fachrichtung"/> (ihre zwei Bereiche und AP1), gleich voll geprueft wie <see cref="UebungBestand"/>; Dashboard,
    /// Fortschritt und Pruefungsteile warten so nicht auf alle neun Dateien. Jeder Teil wird je Paketstand nur einmal geladen.
    /// </summary>
    public static Core.Pruefung.Echt.UebungBestand UebungSicht(string fachrichtung) => UebungProbe ?? (_uebung is { } alle ? alle
        : UebungTeile.Alle(Core.Pruefung.Echt.Uebung2026.TeileDerSicht(fachrichtung)));

    /// <summary>Geladene Teile der Übungsaufgaben zum Paketstand beim ersten Zugriff (nach jedem Wechsel der Pakete neu).</summary>
    private sealed class UebungTeilVorrat(IReadOnlyDictionary<string, Core.Pakete.FachrichtungsInhalt> pakete)
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Core.Pruefung.Echt.UebungBestand>> _teile =
            new(StringComparer.Ordinal);

        public byte[]? Lesen(string name) => Core.Pruefung.Echt.Uebung2026.DateiAus(name, LernenDatei, pakete);

        public Core.Pruefung.Echt.UebungBestand Teil(string teil) => _teile.GetOrAdd(teil, t => new(() =>
            Core.Pruefung.Echt.Uebung2026.Laden(Lesen(Core.Pruefung.Echt.Uebung2026.DateiName(t)), t))).Value;

        public Core.Pruefung.Echt.UebungBestand Alle(IEnumerable<string> teile) => Core.Pruefung.Echt.Uebung2026.Zusammen(teile, Teil, Lesen);
    }

    private static UebungTeilVorrat? _uebungTeile;

    private static UebungTeilVorrat UebungTeile => LazyInitializer.EnsureInitialized(ref _uebungTeile, () => new(Aktuell.Pakete));

    /// <summary>Nur Start-Test und Fotos: Probe der Übungsaufgaben statt der Datei (null = die Datei); zeigt sie auch neben den alten.</summary>
    internal static Core.Pruefung.Echt.UebungBestand? UebungProbe { get; set; }

    /// <summary>Saetze schon im Hintergrund lesen (die Karte zeigt sie dann ohne Warten).</summary>
    public static void EchtVorab() => _ = Task.Run(() => _echt.Value);

    /// <summary>Nur Start ohne Bedienung: eine eingebaute Datei aus inhalte_csharp/lernen.</summary>

    /// <summary>inhalte_csharp/lernen/&lt;name&gt;.json aus dem Programm selbst, null wenn es die Datei nicht gibt.</summary>
    private static byte[]? LernenDatei(string name) => Ressource("inhalte_csharp/lernen/" + name + ".json");

    /// <summary>Datei aus dem Programm selbst (eingebettet), null wenn es sie nicht gibt.</summary>
    private static byte[]? Ressource(string name)
    {
        using var strom = Strom(name);
        if (strom is null)
        {
            return null;
        }
        using var puffer = new MemoryStream();
        strom.CopyTo(puffer);
        return puffer.ToArray();
    }

    /// <summary>
    /// Eingebettete Datei unter dem Namen der App. Im Godot-Teil (U1, EE-W31) liegen die Lern-Dateien unter lernprobe/ (das Spiel
    /// braucht unter inhalte/ die ungeschnittenen Listen, die die App unter inhalte/spiel_vorlagen/ fuehrt); gleiche Bytes.
    /// </summary>
    private static Stream? Strom(string name)
    {
        var a = typeof(Zustand).Assembly;
#if GODOT
        const string vorlagen = "inhalte/spiel_vorlagen/";
        if (name.StartsWith(vorlagen, StringComparison.Ordinal))
        {
            return a.GetManifestResourceStream("inhalte/" + name[vorlagen.Length..]);
        }
        if (name.StartsWith("inhalte_csharp/lernen/", StringComparison.Ordinal) || name.StartsWith("inhalte_csharp/lernen_teile/", StringComparison.Ordinal))
        {
            return a.GetManifestResourceStream("lernprobe/" + name["inhalte_csharp/".Length..]);
        }
        if (name.StartsWith("inhalte/", StringComparison.Ordinal) && a.GetManifestResourceStream("lernprobe/" + name) is { } geschnitten)
        {
            return geschnitten;
        }
#endif
        return a.GetManifestResourceStream(name);
    }

    /// <summary>inhalte/&lt;name&gt;.json aus dem Programm selbst.</summary>
    private static byte[] EingebauteDatei(string name)
    {
        using var strom = Strom("inhalte/" + name + ".json")
            ?? throw new FileNotFoundException("Eingebaute Inhalte fehlen", name + ".json");
        using var puffer = new MemoryStream();
        strom.CopyTo(puffer);
        return puffer.ToArray();
    }

    /// <summary>Farbwelt (mit eigenen Farben) und Schriftstufe aus den Einstellungen anwenden.</summary>
    public static void DesignAnwenden()
    {
        FarbenAnwenden.Anwenden(Palette(Werte));
        Schrift.Anwenden(SchriftFaktor(Einstellungen.Schriftgroesse(Werte)));
    }

    /// <summary>
    /// Farbwelt der gespeicherten Darstellung; sind fuer diese Darstellung gueltige eigene
    /// Farben gespeichert, gelten sie (am Startwert exakt die Farbwelt, wie values_palette).
    /// </summary>
    public static Palette Palette(JsonObject werte)
    {
        var (d, g, h) = (Einstellungen.Darstellung(werte), Einstellungen.Grundfarbe(werte), Einstellungen.Hintergrund(werte));
        return EigeneFarben.Gespeichert(werte[EigeneFarben.Schluessel]).TryGetValue(d, out var eigene)
            ? EigeneFarben.WertePalette(eigene, d, g, h)
            : Farbwelt.Berechne(d, g, h);
    }

    public static double SchriftFaktor(string id) => id switch
    {
        "gross" => 1.15,
        "sehr_gross" => 1.3,
        "extra_gross" => 1.6,
        "riesig" => 2.0,
        _ => 1.0,
    };

    /// <summary>Einstellungen neu lesen (nach dem Abgleich: sync_last), Geheimnisfilter setzen.</summary>
    public static void EinstellungenNeuLesen()
    {
        Werte = Einstellungen.Laden();
        Core.Daten.Abgleich.GeheimnisseSetzen(Werte);   // A7: Zugangsschluessel nie in die Fehlerdatei
    }

    /// <summary>
    /// Mehrere Werte auf einmal aendern (auch Schluessel entfernen) und speichern.
    /// false: nicht gespeichert, die Datei bleibt unveraendert.
    /// </summary>
    public static bool Aendere(Action<JsonObject> aenderung)
    {
        if (!Einstellungen.Aendern(aenderung))
        {
            return false;
        }
        Werte = Einstellungen.Laden();
        Core.Daten.Abgleich.GeheimnisseSetzen(Werte);   // A7: Zugangsschluessel nie in die Fehlerdatei
        return true;
    }

    /// <summary>
    /// Einen Wert speichern und anwenden. false: nicht gespeichert (z. B. Datei gesperrt,
    /// Weisung P1-2 3.1); die Oberflaeche zeigt dann "Speichern fehlgeschlagen".
    /// </summary>
    public static bool Setze(string schluessel, JsonNode? wert)
    {
        if (!Einstellungen.Setze(schluessel, wert))
        {
            return false;
        }
        Werte = Einstellungen.Laden();
        Core.Daten.Abgleich.GeheimnisseSetzen(Werte);   // A7: Zugangsschluessel nie in die Fehlerdatei
        return true;
    }
}
