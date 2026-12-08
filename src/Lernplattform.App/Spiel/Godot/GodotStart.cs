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
/// Der Schalter in den Optionen und der Abzweig am Spiel-Knopf kommen erst nach Nicos Bild-OK (GP-16, REGELN A).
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

    /// <summary>Knopf "Grafikweg neu messen": schreibt nur die Marke (Zeitstempel); Godot misst beim naechsten Start neu.</summary>
    public static void NeuMessen(string datenordner) =>
        Austausch.Schreiben(Path.Combine(Austausch.Ordner(datenordner), Austausch.NeuMessenDatei),
            DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Zeile "Zurzeit: …" der Optionen aus grafikweg.json (nur lesen; schreiben tut nur Godot).</summary>
    public static string Zurzeit(string datenordner) =>
        "Zurzeit: " + (GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei))) ?? new GrafikwegStand()).Zeile();

    /// <summary>Eine Runde: Uebergabe schreiben, alte Rueckgabe/Ende loeschen, starten, warten, Rueckgabe lesen.</summary>
    public static async Task<Rueckgabe?> Runde(string datenordner, Uebergabe uebergabe)
    {
        var starter = Starter ?? throw new InvalidOperationException("Godot-Teil auf diesem System nicht verfuegbar");
        var ordner = Austausch.Ordner(datenordner);
        Directory.CreateDirectory(ordner);
        File.Delete(Path.Combine(ordner, Austausch.RueckgabeDatei));
        File.Delete(Path.Combine(ordner, Austausch.EndeDatei));
        Austausch.Schreiben(Path.Combine(ordner, Austausch.UebergabeDatei), uebergabe.Json());
        await starter(ordner).ConfigureAwait(false);
        return Rueckgabe.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.RueckgabeDatei)));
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
        return "Godot-Teil: Grafikweg " + (GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.GrafikwegDatei))) ?? new GrafikwegStand()).Zeile()
            + (r is null ? "" : $"; letzte Runde {GrafikwegStand.Name(r.Weg)}, Laden {Rueckgabe.Zahl(r.LadenMs)} ms, {Rueckgabe.Zahl(r.BilderJeS)} Bilder/s (Mitte {Rueckgabe.Zahl(r.Mitte)} ms, 95 % {Rueckgabe.Zahl(r.P95)} ms)");
    }
}
