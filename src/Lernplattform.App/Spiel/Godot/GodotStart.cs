using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// Phase 1 (Weisungen GP-31 B, GP-32; Plan GP-14 Schritte 3-5): Start des Godot-Teils aus der App. Schreibt die Uebergabe
/// (Grafikstufe, Datum aus <see cref="Festzeit"/>, Geraet, App-Version) nach <c>&lt;Datenordner&gt;/godot/</c>, loescht die
/// Rueckgabe der vorigen Runde und startet den Godot-Teil ueber <see cref="Starter"/> (je System: Windows Prozess
/// <c>spiel/Spiel.exe</c>, Android Activity "Spiel" im Prozess ":spiel"). Phase 1 schreibt nichts in lernplattform.db.
/// Schalter in den Optionen: <c>OptionenSeite.Grafik.cs</c> (Nico Bild-OK GP-38); Abzweig am Spiel-Knopf: <c>MainView.Godot.cs</c>.
/// </summary>
public static class GodotStart
{
    /// <summary>Merker in einstellungen.json: "godot" = Spiel in der neuen Darstellung (Test); fehlt = "bisher" (Vorgabe).</summary>
    public const string Schluessel = "spiel_godot";

    /// <summary>Startet den Godot-Teil mit dem Austausch-Ordner und wartet, bis er endet. null = auf diesem System nicht
    /// verfuegbar (Linux und Mac in Welle 1: Wahl ausgegraut, kein toter Knopf).</summary>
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

    /// <summary>Knopf "Grafikweg neu messen": schreibt nur die Marke (jedes Mal ein neuer Inhalt); Godot misst beim naechsten
    /// Start neu. Kein Zeitstempel: im Spiel liest nur Festzeit das Datum des Geraets (FestzeitTests).</summary>
    public static void NeuMessen(string datenordner) =>
        Austausch.Schreiben(Path.Combine(Austausch.Ordner(datenordner), Austausch.NeuMessenDatei), Guid.NewGuid().ToString("N"));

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
