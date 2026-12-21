using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// Phase 1 (Weisungen GP-31 B, GP-32; Plan GP-14 Schritte 3-5): Start des Godot-Teils aus der App. Schreibt die Uebergabe
/// (Grafikstufe, Datum aus <see cref="Festzeit"/>, Geraet, App-Version) nach <c>&lt;Datenordner&gt;/godot/</c>, loescht die
/// Rueckgabe der vorigen Runde und startet den Godot-Teil ueber <see cref="Starter"/> (je System: Windows Prozess
/// <c>spiel/Spiel.exe</c>, Linux <c>spiel/Spiel</c>, Mac <c>spiel/Spiel.app</c>, Android Activity "Spiel" im Prozess ":spiel"). Phase 1 schrieb nichts in lernplattform.db; seit Phase 2 spielt der Godot-Teil dort weiter (<see cref="RundeImHintergrund"/>).
/// Schalter in den Optionen: <c>OptionenSeite.Grafik.cs</c> (Nico Bild-OK GP-38); Abzweig am Spiel-Knopf: <c>MainView.Godot.cs</c>.
/// </summary>
public static class GodotStart
{
    /// <summary>Merker in einstellungen.json: "godot" = Spiel in der neuen Darstellung (Test); fehlt = "bisher" (Vorgabe).</summary>
    public const string Schluessel = "spiel_godot";

    /// <summary>Startet den Godot-Teil mit dem Austausch-Ordner und wartet, bis er endet. null = auf diesem System nicht
    /// verfuegbar (Godot-Teil fehlt im Paket, z. B. Entwicklerbau: Wahl ausgegraut, kein toter Knopf). Seit Welle 2 (GP-58)
    /// gibt es ihn unter Windows, Linux, Mac und Android.</summary>
    public static Func<string, Task>? Starter { get; set; }

    public static bool Verfuegbar => Starter is not null;

    public static bool Gewaehlt(JsonObject werte) => werte[Schluessel] is JsonValue v && v.TryGetValue<string>(out var s) && s == "godot";

    /// <summary>Abzweig am Spiel-Knopf: true = der Godot-Teil startet statt der bisherigen Spielseite (gewaehlt und vorhanden).</summary>
    public static bool StattSpielseite(JsonObject werte) => Verfuegbar && Gewaehlt(werte);

    public static void Waehlen(JsonObject werte, bool godot)
    {
        if (godot)
        {
            werte[Schluessel] = "godot";
        }
        else
        {
            werte.Remove(Schluessel);
        }
    }

    /// <summary>Stufe der App fuer den Godot-Teil ("eigene" und ohne Merker: mittel).</summary>
    public static string Stufe(JsonObject werte) => Grafikstufen.Lesen(werte) switch
    {
        Grafikstufe.Niedrig => "niedrig",
        Grafikstufe.Hoch => "hoch",
        _ => "mittel",
    };

    /// <summary>
    /// Uebergabe an den Godot-Teil. A 1.67.0 (Weisung GU-45b Punkt 3 = a, Nico: die Wahl wirkt): bei der Stufe „Eigene“ gehen die
    /// Einzelwerte mit (<see cref="Uebergabe.Werte"/>); feste Stufen geben nur ihren Namen (das Godot-Spiel zeichnet sie wie bisher).
    /// </summary>
    public static Uebergabe UebergabeFuer(JsonObject werte, bool handy, string appVersion) =>
        new(Stufe(werte), Festzeit.Datum().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), handy ? "Handy" : "PC", appVersion)
        {
            Werte = Grafikstufen.Lesen(werte) == Grafikstufe.Eigene ? Grafikstufen.EigeneLesen(werte) : null,
        };

    /// <summary>Zeile "Zurzeit: …" der Optionen aus grafikweg.json (nur lesen; schreiben tut nur Godot).</summary>
    public static string Zurzeit(string datenordner) =>
        "Zurzeit: " + (GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei))) ?? new GrafikwegStand()).Zeile();

    /// <summary>
    /// Eine Runde: Uebergabe schreiben, alte Rueckgabe/Ende/Waechter-Dateien loeschen, starten, warten, Rueckgabe lesen. Hat der
    /// <see cref="Waechter"/> den Godot-Teil waehrend einer Grafikweg-Messung beendet (GP-36 Punkt 4), startet die Runde ihn
    /// genau einmal neu: er traegt den haengenden Weg als "nicht verfuegbar" ein und spielt mit OpenGL weiter.
    /// A 1.66.2 (Weisung GU-39 Frage 2 = a): stirbt der Godot-Teil beim Start, bevor er irgendetwas in den Austausch-Ordner
    /// schreibt (Intel-Mac: Vulkan bricht beim Anlegen der Grafik ab), schreibt die Runde <see cref="Startweg"/> (OpenGL, diese
    /// App-Version, Grund) und startet ihn genau einmal neu; der Starter gibt dann die OpenGL-Argumente mit (nur wo
    /// <see cref="StartwegMoeglich"/>). Steht der Startweg schon, gibt es keinen zweiten Neustart (nie eine Schleife).
    /// </summary>
    public static async Task<Rueckgabe?> Runde(string datenordner, Uebergabe uebergabe) => (await RundeMitStart(datenordner, uebergabe).ConfigureAwait(false)).Rueckgabe;

    /// <summary>
    /// Wie <see cref="Runde"/>, dazu ob der Godot-Teil ueberhaupt anlief. A 1.67.0 (Weisung GU-45b Punkt 2 = a): <c>Gestartet</c> =
    /// false heisst, er schrieb nach dem letzten Start nichts in den Austausch-Ordner und kam nicht ans Ende (auch nicht nach dem
    /// Neustart mit OpenGL): er kam nicht bis zum ersten Bild, auf diesem Geraet fehlt die 3D-Grafik. Dann zeigt die App den
    /// Hinweis <see cref="Core.Texte.SpielProbeTexte.Braucht3D"/>; ein Absturz spaeter im Spiel zaehlt nicht dazu.
    /// </summary>
    public static async Task<(Rueckgabe? Rueckgabe, bool Gestartet)> RundeMitStart(string datenordner, Uebergabe uebergabe)
    {
        var starter = Starter ?? throw new InvalidOperationException("Godot-Teil auf diesem System nicht verfuegbar");
        var ordner = Austausch.Ordner(datenordner);
        Directory.CreateDirectory(ordner);
        File.Delete(Path.Combine(ordner, Austausch.RueckgabeDatei));
        File.Delete(Path.Combine(ordner, Austausch.EndeDatei));
        File.Delete(Path.Combine(ordner, Austausch.WaechterDatei));
        File.Delete(Path.Combine(ordner, Austausch.LebtDatei));
        Austausch.Schreiben(Path.Combine(ordner, Austausch.UebergabeDatei), uebergabe.Json());
        var vorher = Schnappschuss(ordner);
        await starter(ordner).ConfigureAwait(false);
        if (!File.Exists(Path.Combine(ordner, Austausch.EndeDatei)) && File.Exists(Path.Combine(ordner, Austausch.WaechterDatei)))
        {
            vorher = Schnappschuss(ordner);
            await starter(ordner).ConfigureAwait(false);
        }
        else if (StartwegNoetig(ordner, vorher, uebergabe.AppVersion) is { } weg)
        {
            Austausch.Schreiben(Path.Combine(ordner, Austausch.StartwegDatei), new Startweg(GrafikwegStand.OpenGl, uebergabe.AppVersion, Startweg.GrundFuer(weg)).Json());
            await starter(ordner).ConfigureAwait(false);
        }
        var gestartet = File.Exists(Path.Combine(ordner, Austausch.EndeDatei)) || !Gleich(vorher, Schnappschuss(ordner));
        return (Rueckgabe.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.RueckgabeDatei))), gestartet);
    }

    private static bool Gleich(Dictionary<string, (DateTime, long)> a, Dictionary<string, (DateTime, long)> b) =>
        a.Count == b.Count && b.All(e => a.TryGetValue(e.Key, out var v) && v == e.Value);

    /// <summary>GU-39 Frage 2a: nur wo der Starter die Argumente aus startweg.txt mitgibt (Desktop: Windows, Linux, Mac).</summary>
    public static bool StartwegMoeglich { get; set; }

    private static readonly AsyncLocal<bool> OhneStartwegRegel = new();

    /// <summary>Nur fuer die Gegenprobe der Tests: Runde ohne die Regel "einmal mit OpenGL neu starten" (AsyncLocal, SL 307).</summary>
    public static bool OhneStartwegRegelFuerTests { get => OhneStartwegRegel.Value; set => OhneStartwegRegel.Value = value; }

    /// <summary>Alle Dateien des Austausch-Ordners mit Zeit und Groesse, ausser denen, die nur die App schreibt.</summary>
    private static Dictionary<string, (DateTime, long)> Schnappschuss(string ordner)
    {
        var d = new Dictionary<string, (DateTime, long)>(StringComparer.Ordinal);
        foreach (var f in Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories))
        {
            var n = Path.GetRelativePath(ordner, f);
            if (n is Austausch.UebergabeDatei or Austausch.StartwegDatei)
            {
                continue;
            }
            var i = new FileInfo(f);
            d[n] = (i.LastWriteTimeUtc, i.Length);
        }
        return d;
    }

    /// <summary>Weg, mit dem der Godot-Teil beim Start abstuerzte, wenn die Runde ihn einmal mit OpenGL neu starten soll;
    /// sonst null (er schrieb etwas, kam ans Ende, lief schon mit OpenGL oder der Startweg steht schon).</summary>
    private static string? StartwegNoetig(string ordner, Dictionary<string, (DateTime, long)> vorher, string appVersion)
    {
        if (!StartwegMoeglich || OhneStartwegRegelFuerTests || File.Exists(Path.Combine(ordner, Austausch.EndeDatei))
            || Startweg.Gueltig(Startweg.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.StartwegDatei))), appVersion) is not null)
        {
            return null;
        }
        if (!Gleich(vorher, Schnappschuss(ordner)))
        {
            return null;
        }
        var weg = Startweg.AbsturzWeg(GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.GrafikwegDatei))));
        return weg == GrafikwegStand.OpenGl ? null : weg;
    }

    /// <summary>
    /// GP-50 Fund 5: vor dem Start des Godot-Teils einmal ganz aufraeumen (alle Generationen, Bereich grosser Felder
    /// verdichtet, freie Seiten ans System zurueck), damit die App im Hintergrund wenig Speicher belegt.
    /// Android (Mono) kennt die Art "Aggressive" und das Verdichten grosser Felder nicht (Lauf 48238427878: die Emulator-Probe
    /// blieb ohne eine Zeile stehen); dort einfache volle Bereinigung. Ein Fehler hier darf den Start nie verhindern.
    /// </summary>
    public static void SpeicherFreigeben()
    {
        try
        {
            if (OperatingSystem.IsAndroid())
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                return;
            }
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }
        catch (Exception e) when (e is NotSupportedException or PlatformNotSupportedException or ArgumentException or InvalidOperationException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Speicher freigeben vor dem Godot-Start: " + e.Message);
        }
    }

    /// <summary>
    /// GP-50 Fund 3 (Nico PC 09.12.2026 05:33: Hauptfaden 27,4 s still auf der Seite Optionen): der Start des Godot-Teils und
    /// alles Warten darauf laufen nie im Oberflaechen-Faden. Unter Windows kehrt <c>Process.Start</c> erst zurueck, wenn das
    /// System das neue Programm geprueft hat (beim ersten Start nach einem Update prueft der Virenschutz <c>spiel/Spiel.exe</c>);
    /// das hielt die App an. Darum laeuft die ganze <see cref="Runde"/> auf einem Faden des Pools; die App bleibt bedienbar.
    /// </summary>
    /// <remarks>Phase 2 Welle 1 (Kurzplan GP-44 A3, nie zwei Schreiber): seit Phase 2 schreibt der Godot-Teil den Spielstand in
    /// lernplattform.db. Vorher schreibt die App alle offenen Spielschritte (<see cref="Spielschlange.AlleLeeren"/>) und haelt
    /// waehrend der ganzen Runde die Vorgangssperre (<see cref="Core.Daten.Vorgaenge"/>): Abgleich, Uebernahme, Sicherung und
    /// Loeschen warten, bis der Godot-Teil endet. Danach liest die App den Spielstand neu (<c>MainView.Godot.cs</c>).</remarks>
    public static Task<(Rueckgabe? Rueckgabe, bool Gestartet)> RundeImHintergrund(string datenordner, Uebergabe uebergabe) =>
        Task.Run(async () =>
        {
            Spielschlange.AlleLeeren();
            using (Core.Daten.Vorgaenge.Sperren())
            {
                return await RundeMitStart(datenordner, uebergabe).ConfigureAwait(false);
            }
        });

    /// <summary>
    /// Ein Blick des Waechters (GP-36 Punkt 4) fuer die Starter der Systeme: liest grafikweg.json und lebt.txt; bei einem
    /// Haenger schreibt er den Grund nach waechter.txt und gibt true zurueck (dann den Godot-Teil beenden). Schreibt waechter.txt
    /// nur einmal je Runde (danach false), damit derselbe Weg nie zweimal beendet wird.
    /// </summary>
    public static bool WaechterSchritt(Waechter waechter, string ordner, TimeSpan jetzt)
    {
        var datei = Path.Combine(ordner, Austausch.WaechterDatei);
        if (File.Exists(datei)
            || !waechter.Pruefen(Austausch.Lesen(Path.Combine(ordner, Austausch.GrafikwegDatei)), Austausch.Lesen(Path.Combine(ordner, Austausch.LebtDatei)), jetzt))
        {
            return false;
        }
        Austausch.Schreiben(datei, Waechter.Grund(waechter.HaengenderWeg));
        return true;
    }

    /// <summary>GP-50 Fund 4: Abschnitt "Godot-Teil" im Problembericht: Wahl, Grafikweg und letzte Runde, Starts mit Zeiten
    /// je Abschnitt, Bildzeiten des Godot-Teils (Format wie spiel_bilder.log).</summary>
    public static IReadOnlyList<string> BerichtZeilen(string datenordner, bool gewaehlt) =>
        [$"Wahl in den Optionen: {(gewaehlt ? GodotOptionen.NameGodot : GodotOptionen.NameGewohnt)}",
            .. GodotBerichtTeil.Zeilen(Austausch.Ordner(datenordner), BerichtZeile(datenordner)), .. ProzessEndenZeilen(datenordner)];

    /// <summary>
    /// A 1.66.3 (Weisung GU-41 Punkt 1, Lenovo 21.12.2026: der erste Spielstart nach dem Update endete ohne Meldung und ohne
    /// eine Zeile im Start-Log): letzte Enden der Prozesse dieser App, wie das System sie aufzeichnet (Android ab 11:
    /// <c>ApplicationExitInfo</c>; Grund, Zeit, Speicher beim Ende). Belegt, ob der Godot-Teil abstuerzte (Absturz im
    /// Programmcode), vom System wegen Speichermangel beendet wurde oder sich selbst beendete. null = auf diesem System nicht
    /// verfuegbar (Windows, Linux, Mac). Gesetzt von der Android-App (<c>GodotSpielStart.Einrichten</c>).
    /// </summary>
    public static Func<IReadOnlyList<string>>? ProzessEnden { get; set; }

    private static IReadOnlyList<string> ProzessEndenZeilen(string datenordner)
    {
        if (ProzessEnden is null)
        {
            return [];
        }
        try
        {
            var z = ProzessEndenMerken(datenordner);
            return z.Count == 0 ? ["Prozess-Enden (System und gemerkt): keine aufgezeichnet"]
                : ["Prozess-Enden (System und gemerkt, neueste zuerst):", .. z.Select(e => "  " + e)];
        }
        catch (Exception e)
        {
            // jeder Lesefehler: der Bericht geht trotzdem
            return ["Prozess-Enden (System und gemerkt): nicht lesbar (" + e.GetType().Name + ")"];
        }
    }

    /// <summary>A 1.67.0 (Weisung GU-45 Teil 4): Datei im Austausch-Ordner, in der sich die App jedes Prozess-Ende merkt.</summary>
    public const string ProzessEndenDatei = "prozess_enden.txt";

    /// <summary>
    /// A 1.67.0 (GU-45 Teil 4): so viele Enden behaelt die Datei hoechstens (die neuesten). Ein Start mit Godot-Runde erzeugt bis
    /// zu drei Enden (Hauptprozess, ":spiel", ":phoenix"); 48 reichen fuer gut 15 Starts, also mehrere Tage normales Spielen.
    /// </summary>
    public const int ProzessEndenHoechstens = 48;

    /// <summary>
    /// A 1.67.0 (GU-45 Teil 4): Abstuerze, Speichermangel und Haenger (Grund 3 bis 6) bleiben zusaetzlich erhalten, bis es
    /// 16 davon gibt, auch wenn sie aelter als die 48 neuesten Enden sind. Mit Spur je hoechstens 24 Zeilen zu 200 Zeichen
    /// bleibt die Datei unter etwa 100 KB (begrenzte Groesse); gelesen wird sie nur beim Start und beim Bericht.
    /// </summary>
    public const int AbstuerzeHoechstens = 16;

    private static readonly object ProzessEndenSperre = new();

    /// <summary>
    /// A 1.67.0 (Weisung GU-45 Teil 4, Nicos "B"): Android hebt nur wenige Prozess-Enden auf; nach vielen Neustarts verdraengen
    /// neue Enden einen Absturz (Lenovo 21.12.2026: das Ende um 09:22 fehlte am Nachmittag im Bericht). Darum liest die App die
    /// Enden des Systems (<see cref="ProzessEnden"/>) beim Start und beim Bericht und merkt sie dauerhaft in
    /// <see cref="ProzessEndenDatei"/>: gleiche Enden (gleiche Kopfzeile) nur einmal, mit Spur, wenn eine Fassung sie hat.
    /// Gibt alle gemerkten Enden zurueck, neueste zuerst (Kopfzeile, danach ihre Zeilen "    Spur: …"). Ohne Quelle: leer.
    /// </summary>
    public static IReadOnlyList<string> ProzessEndenMerken(string datenordner)
    {
        if (ProzessEnden is not { } lesen)
        {
            return [];
        }
        var system = lesen();
        lock (ProzessEndenSperre)
        {
            var pfad = Path.Combine(Austausch.Ordner(datenordner), ProzessEndenDatei);
            var altText = Austausch.Lesen(pfad);
            var alt = altText is null ? [] : altText.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(z => z.TrimEnd('\r')).ToList();
            var zeilen = ProzessEndenVereinen(alt, system);
            var neuText = string.Join("\n", zeilen) + (zeilen.Count > 0 ? "\n" : "");
            if (neuText != (altText ?? ""))
            {
                Austausch.Schreiben(pfad, neuText);
            }
            return zeilen;
        }
    }

    /// <summary>
    /// A 1.67.0 (GU-45 Teil 4): gemerkte und neu gelesene Enden vereinen (je Ende Kopfzeile plus Spur-Zeilen). Gleiche Kopfzeile
    /// = dasselbe Ende (Zeit auf die Sekunde, Prozess, Grund, Status, Speicher); behalten wird die Fassung mit mehr Spur. Sortiert
    /// nach Zeit, neueste zuerst; gekuerzt auf <see cref="ProzessEndenHoechstens"/> plus aeltere Abstuerze bis
    /// <see cref="AbstuerzeHoechstens"/>.
    /// </summary>
    public static List<string> ProzessEndenVereinen(IReadOnlyList<string> gemerkt, IReadOnlyList<string> system)
    {
        var enden = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var reihe = new List<string>();
        void Aufnehmen(IReadOnlyList<string> zeilen)
        {
            var stuecke = new List<List<string>>();
            foreach (var z in zeilen)
            {
                if (z.Length == 0)
                {
                    continue;
                }
                if (char.IsWhiteSpace(z[0]))
                {
                    // Spur-Zeile gehoert zum Ende davor (ohne Kopfzeile davor: verworfen)
                    if (stuecke.Count > 0)
                    {
                        stuecke[^1].Add(z);
                    }
                    continue;
                }
                stuecke.Add([z]);
            }
            foreach (var ende in stuecke)
            {
                if (!enden.TryGetValue(ende[0], out var schon))
                {
                    enden[ende[0]] = ende;
                    reihe.Add(ende[0]);
                }
                else if (ende.Count > schon.Count)
                {
                    enden[ende[0]] = ende;
                }
            }
        }
        Aufnehmen(gemerkt);
        Aufnehmen(system);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        DateTime Zeit(string kopf) => kopf.Length >= 19 && DateTime.TryParseExact(kopf[..19], "dd.MM.yyyy HH:mm:ss", inv,
            System.Globalization.DateTimeStyles.None, out var d) ? d : DateTime.MinValue;
        static bool Absturz(string kopf) => kopf.Contains("(Grund 3,", StringComparison.Ordinal) || kopf.Contains("(Grund 4,", StringComparison.Ordinal)
            || kopf.Contains("(Grund 5,", StringComparison.Ordinal) || kopf.Contains("(Grund 6,", StringComparison.Ordinal);
        var sortiert = reihe.Select((k, i) => (k, i)).OrderByDescending(x => Zeit(x.k)).ThenBy(x => x.i).Select(x => x.k).ToList();
        var behalten = sortiert.Take(ProzessEndenHoechstens).ToList();
        var abstuerze = behalten.Count(Absturz);
        foreach (var k in sortiert.Skip(ProzessEndenHoechstens))
        {
            if (abstuerze >= AbstuerzeHoechstens)
            {
                break;
            }
            if (Absturz(k))
            {
                behalten.Add(k);
                abstuerze++;
            }
        }
        return [.. behalten.SelectMany(k => enden[k])];
    }

    /// <summary>Gruende von Android (<c>ApplicationExitInfo.REASON_*</c>, Zahlen fest im System) in Worten.</summary>
    public static string ProzessEndeGrund(int grund) => grund switch
    {
        1 => "selbst beendet",
        2 => "durch ein Signal beendet",
        3 => "vom System wegen Speichermangel beendet",
        4 => "Absturz (Java)",
        5 => "Absturz im Programmcode (nativ)",
        6 => "reagierte nicht (ANR)",
        7 => "Start fehlgeschlagen",
        8 => "Berechtigung geaendert",
        9 => "zu viel Rechenzeit oder Speicher",
        10 => "auf Wunsch des Nutzers beendet",
        11 => "vom Nutzer gestoppt",
        12 => "abhaengiger Prozess endete",
        13 => "anderer Grund des Systems",
        14 => "eingefroren",
        15 => "Paketzustand geaendert",
        16 => "Update der App",
        _ => "unbekannt",
    };

    /// <summary>Eine Zeile je Prozessende, z. B. "21.12.2026 09:22:47 :spiel: vom System wegen Speichermangel beendet (Grund 3,
    /// Status 0, Speicher PSS 812 MB, RSS 905 MB; lmk)".</summary>
    public static string ProzessEndeZeile(string prozess, DateTime zeit, int grund, int status, string? beschreibung, long pssKb, long rssKb)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var name = prozess.LastIndexOf(':') is var i and >= 0 ? prozess[i..] : "Hauptprozess";
        var text = string.IsNullOrWhiteSpace(beschreibung) ? "" : "; " + beschreibung.ReplaceLineEndings(" ").Trim();
        return string.Create(inv, $"{zeit:dd.MM.yyyy HH:mm:ss} {name}: {ProzessEndeGrund(grund)} (Grund {grund}, Status {status}, Speicher PSS {pssKb / 1024} MB, RSS {rssKb / 1024} MB{text})");
    }

    /// <summary>
    /// A 1.66.3 (GU-41/GU-41b: Ursache belegen statt raten): Auszug aus der Absturz-Spur, die Android zu einem Absturz im
    /// Programmcode (Grund 5, "Tombstone") oder einem Haenger (Grund 6, ANR) aufbewahrt (<c>ApplicationExitInfo.getTraceInputStream</c>).
    /// Ab Android 12 ist die Spur binaer (Protobuf); lesbar sind darin die Zeichenketten: Signal, Abbruch-Text, Bibliotheken und
    /// Funktionsnamen der Aufrufkette. Genommen werden zusammenhaengende druckbare Stuecke ab 4 Zeichen, die nach Signal, Abbruch,
    /// Bibliothek (.so, .apk, .dll) oder Funktion aussehen, ohne direkte Wiederholung, hoechstens <paramref name="hoechstens"/>.
    /// </summary>
    public static IReadOnlyList<string> AbsturzSpur(ReadOnlySpan<byte> daten, int hoechstens = 24)
    {
        var aus = new List<string>();
        var sb = new System.Text.StringBuilder();
        void Stueck()
        {
            var s = sb.ToString().Trim();
            sb.Clear();
            if (s.Length < 4 || aus.Count >= hoechstens || (aus.Count > 0 && aus[^1] == s))
            {
                return;
            }
            if (s.Contains("SIG", StringComparison.Ordinal) || s.Contains("SEGV", StringComparison.Ordinal) || s.Contains("Abort", StringComparison.OrdinalIgnoreCase)
                || s.Contains("signal", StringComparison.OrdinalIgnoreCase) || s.StartsWith("_Z", StringComparison.Ordinal)
                || s.StartsWith("#", StringComparison.Ordinal) || s.Contains(" pc ", StringComparison.Ordinal)
                || s.EndsWith(".so", StringComparison.Ordinal) || s.Contains(".so ", StringComparison.Ordinal) || s.Contains(".so!", StringComparison.Ordinal)
                || s.EndsWith(".apk", StringComparison.Ordinal) || s.EndsWith(".dll", StringComparison.Ordinal)
                || s.StartsWith("\"", StringComparison.Ordinal) || s.StartsWith("at ", StringComparison.Ordinal))
            {
                aus.Add(s.Length > 200 ? s[..200] : s);
            }
        }
        foreach (var b in daten)
        {
            if (b is >= 0x20 and < 0x7F)
            {
                sb.Append((char)b);
            }
            else
            {
                Stueck();
            }
        }
        Stueck();
        return aus;
    }

    /// <summary>Fuer "Bericht senden": Grafikweg und letzte Rueckgabe in einer Zeile (beide Werte und die Wahl).</summary>
    public static string BerichtZeile(string datenordner)
    {
        var ordner = Austausch.Ordner(datenordner);
        if (!Directory.Exists(ordner))
        {
            return "Godot-Teil: nie gestartet";
        }
        var r = Rueckgabe.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.RueckgabeDatei)));
        return "Godot-Teil: Grafikweg " + (GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.GrafikwegDatei))) ?? new GrafikwegStand()).BerichtZeile()
            + (Startweg.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.StartwegDatei))) is { Weg: GrafikwegStand.OpenGl } sw
                ? $"; Start mit OpenGL erzwungen (App {sw.AppVersion}): {sw.Grund}" : "")
            + (r is null ? "" : $"; letzte Runde {GrafikwegStand.Name(r.Weg)}, Laden {Rueckgabe.Zahl(r.LadenMs)} ms, {Rueckgabe.Zahl(r.BilderJeS)} Bilder/s (Mitte {Rueckgabe.Zahl(r.Mitte)} ms, 95 % {Rueckgabe.Zahl(r.P95)} ms)");
    }
}
