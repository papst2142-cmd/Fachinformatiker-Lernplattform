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

    public static Uebergabe UebergabeFuer(JsonObject werte, bool handy, string appVersion) =>
        new(Stufe(werte), Festzeit.Datum().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), handy ? "Handy" : "PC", appVersion);

    /// <summary>Zeile "Zurzeit: …" der Optionen aus grafikweg.json (nur lesen; schreiben tut nur Godot).</summary>
    public static string Zurzeit(string datenordner) =>
        "Zurzeit: " + (GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei))) ?? new GrafikwegStand()).Zeile();

    /// <summary>
    /// Eine Runde: Uebergabe schreiben, alte Rueckgabe/Ende/Waechter-Dateien loeschen, starten, warten, Rueckgabe lesen. Hat der
    /// <see cref="Waechter"/> den Godot-Teil waehrend einer Grafikweg-Messung beendet (GP-36 Punkt 4), startet die Runde ihn
    /// genau einmal neu: er traegt den haengenden Weg als "nicht verfuegbar" ein und spielt mit OpenGL weiter.
    /// </summary>
    public static async Task<Rueckgabe?> Runde(string datenordner, Uebergabe uebergabe)
    {
        var starter = Starter ?? throw new InvalidOperationException("Godot-Teil auf diesem System nicht verfuegbar");
        var ordner = Austausch.Ordner(datenordner);
        Directory.CreateDirectory(ordner);
        File.Delete(Path.Combine(ordner, Austausch.RueckgabeDatei));
        File.Delete(Path.Combine(ordner, Austausch.EndeDatei));
        File.Delete(Path.Combine(ordner, Austausch.WaechterDatei));
        File.Delete(Path.Combine(ordner, Austausch.LebtDatei));
        Austausch.Schreiben(Path.Combine(ordner, Austausch.UebergabeDatei), uebergabe.Json());
        await starter(ordner).ConfigureAwait(false);
        if (!File.Exists(Path.Combine(ordner, Austausch.EndeDatei)) && File.Exists(Path.Combine(ordner, Austausch.WaechterDatei)))
        {
            await starter(ordner).ConfigureAwait(false);
        }
        return Rueckgabe.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.RueckgabeDatei)));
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
    public static Task<Rueckgabe?> RundeImHintergrund(string datenordner, Uebergabe uebergabe) =>
        Task.Run(async () =>
        {
            Spielschlange.AlleLeeren();
            using (Core.Daten.Vorgaenge.Sperren())
            {
                return await Runde(datenordner, uebergabe).ConfigureAwait(false);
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
            .. GodotBerichtTeil.Zeilen(Austausch.Ordner(datenordner), BerichtZeile(datenordner))];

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
            + (r is null ? "" : $"; letzte Runde {GrafikwegStand.Name(r.Weg)}, Laden {Rueckgabe.Zahl(r.LadenMs)} ms, {Rueckgabe.Zahl(r.BilderJeS)} Bilder/s (Mitte {Rueckgabe.Zahl(r.Mitte)} ms, 95 % {Rueckgabe.Zahl(r.P95)} ms)");
    }
}
