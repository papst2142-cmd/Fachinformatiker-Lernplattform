using System.Globalization;
using Lernplattform.GodotTeil;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// A 1.67.0 (Liste GU-46 A2): die Wahl „Gewohnte Darstellung / Godot (Test)“ ist weg, es bleibt die Zeile „Neue Darstellung
/// nutzt: …“ unter „Zeichenweg“. Frueher: Phase 1 (Weisungen GP-38, GP-39, Auftrag GP3-O): Texte des Optionen-Abschnitts „Spiel: neue Darstellung (Test)“ unter
/// „Zeichenweg“ in Optionen &gt; Grafik, woertlich nach den Entwurfsbildern v2 (Meldung GP-18 Abschnitt 2, Texte GP-16
/// Abschnitt 2 mit F1-F3 aus GP-35; Nico Bild-OK 08.12.2026 18:04 MEZ). „Zurzeit:“ steht nur beim Zeichenweg; die Zeile
/// der neuen Darstellung beginnt mit <see cref="ZeilenAnfang"/> (GP-35 F1).
/// </summary>
public static class GodotOptionen
{
    /// <summary>Ueberschrift ueber der Zeile (Nico Bild-OK 08.12.2026).</summary>
    public const string Titel = "Zeichenweg";

    public const string ZeilenAnfang = "Neue Darstellung nutzt: ";

    private const string BilderJeSekunde = "Bilder je Sekunde";

    /// <summary>A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Eingang zur Probe "Lernen in Godot" (nur Messung, App bleibt Standard).</summary>
    public const string LernProbeTitel = "Probe: Lernen in Godot (Messung)";

    public const string LernProbeKnopf = "Probe starten";

    /// <summary>A 1.67.6 (Weisung EE-W8 A6): weist auf den Knopf „Zurück zur App“ hin (vorher: „Mit der Zurück-Taste endest du die Probe“).</summary>
    public const string LernProbeSatz = "Zeigt den Lernteil, wie er künftig in Godot aussieht (nur zur Messung). Dein Lernstand wird nur gelesen, "
        + "nichts wird gespeichert. Oben rechts bringt dich der Knopf „" + GodotTeil.LernProbeTexte.ZurueckZurApp + "“ jederzeit zurück; "
        + "die Zeiten stehen danach im Bericht.";

    /// <summary>Weisung EE-W14 (frueher Arkade-Zugang zum Lenovo-Test): Eingang zur Arkade-Liste im Godot-Teil, solange
    /// <c>ArkadeListe.ImStartbildschirm</c> gilt (eine Stelle, faellt mit Stadt 3 weg).</summary>
    public const string ArkadeTitel = "Arkade";

    public const string ArkadeKnopf = "Arkade öffnen";

    public const string ArkadeSatz = "Fertige Arkade-Spiele (Neustart, Lichtleiter); jedes füllt den Bildschirm. Nach einem Spiel kommst du "
        + "zur Liste zurück, „Zurück“ dort bringt dich wieder in die App. Dein Lernstand bleibt unberührt.";

    public const string NochNichtGemessen = "noch nicht gemessen (misst beim ersten Start der neuen Darstellung)";

    /// <summary>
    /// Zeile unter der Wahl aus <c>grafikweg.json</c> (nur lesen; schreiben tut nur der Godot-Teil), z. B. „Neue Darstellung
    /// nutzt: OpenGL (gemessen am 08.12.2026: OpenGL 55, Vulkan 31 Bilder je Sekunde)“. Bilder je Sekunde ganzzahlig wie im
    /// Entwurf v2; ein Weg, der nicht lief: „Vulkan: nicht verfügbar“ (GP-16 Abschnitt 2), dann „(gemessen am …: OpenGL 55 Bilder
    /// je Sekunde, Vulkan: nicht verfügbar)“.
    /// </summary>
    public static string Zeile(GrafikwegStand? stand)
    {
        if (stand is null || stand.Weg.Length == 0)
        {
            return ZeilenAnfang + NochNichtGemessen;
        }
        var de = CultureInfo.GetCultureInfo("de-DE");
        static bool Zahl(WegWert? w) => w is { NichtVerfuegbar: false };
        string W(string name, WegWert? w) => w is null ? name + ": nicht gemessen"
            : w.NichtVerfuegbar ? name + ": nicht verfügbar"
            : name + " " + Math.Round(w.BilderJeS, MidpointRounding.AwayFromZero).ToString("0", de);
        var werte = Zahl(stand.WertOpenGl) && Zahl(stand.WertVulkan)
            ? $"{W("OpenGL", stand.WertOpenGl)}, {W("Vulkan", stand.WertVulkan)} {BilderJeSekunde}"
            : string.Join(", ", new[] { ("OpenGL", stand.WertOpenGl), ("Vulkan", stand.WertVulkan) }
                .Select(x => W(x.Item1, x.Item2) + (Zahl(x.Item2) ? " " + BilderJeSekunde : "")));
        return $"{ZeilenAnfang}{GrafikwegStand.Name(stand.Weg)} (gemessen am {stand.Datum}: {werte})";
    }

    /// <summary>
    /// Sammelliste 549 (Weisung GP-60): Stand von <c>grafikweg.json</c> (Zeit der letzten Aenderung, ohne Datei
    /// <see cref="DateTime.MinValue"/>). Die Seite Optionen &gt; Grafik bleibt sichtbar, waehrend der Godot-Teil laeuft und misst;
    /// sie liest die Zeile neu, sobald sich dieser Stand aendert (Blick einmal je Sekunde, ohne die Datei zu lesen).
    /// </summary>
    public static DateTime Stand(string datenordner)
    {
        var datei = Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei);
        return File.Exists(datei) ? File.GetLastWriteTimeUtc(datei) : DateTime.MinValue;
    }

    /// <summary>Zeile aus dem Datenordner (<c>&lt;Datenordner&gt;/godot/grafikweg.json</c>).</summary>
    public static string Zeile(string datenordner) =>
        Zeile(GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei))));
}
