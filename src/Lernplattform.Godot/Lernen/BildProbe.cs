using System.Globalization;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine, U1 erster Start (Weisung EE-W27, Plan EE-18 Abschnitt 2): Probezeile beim ersten gezeichneten Bild des
/// Startbildschirms. Von aussen (Bild des Fensters) taugt der Messweg fuer Godot nicht, weil die Stadt sich dauernd bewegt.
/// Ohne die Umgebung <c>LERNPLATTFORM_BILD_PROBE</c> tut die Probe nichts (Programm unveraendert). Mit ihr oeffnet das
/// Programm den Startbildschirm "Lernen | Spielen" (wie spaeter die eine App) und schreibt beim ersten fertigen Bild eine Zeile
/// <c>BILD godot_ms=… epoch=…</c> in die genannte Datei (vollstaendiger Pfad): Zeit seit Start des Godot-Prozesses und die
/// Uhrzeit in Millisekunden seit 1970 (UTC), damit die Probe die Zeit seit dem Start des Starters ausrechnen kann.
/// </summary>
internal static class BildProbe
{
    public const string Umgebung = "LERNPLATTFORM_BILD_PROBE";

    public static bool Aktiv => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(Umgebung));

    /// <summary>EE-W28 Punkt 3: Zeile <c>BEREIT epoch=…</c> zu Beginn des Startbildschirms (Godot und .NET sind da, die Szene
    /// beginnt), damit die Probe die Zeit bis zum ersten Bild in Abschnitte teilen kann.</summary>
    public static void Bereit() => Anhaengen("BEREIT");

    public static void Schreiben(double godotMs) => Anhaengen("BILD godot_ms=" + godotMs.ToString("0", CultureInfo.InvariantCulture));

    private static void Anhaengen(string text)
    {
        var datei = System.Environment.GetEnvironmentVariable(Umgebung);
        if (string.IsNullOrEmpty(datei))
        {
            return;
        }
        try
        {
            File.AppendAllText(datei, text + " epoch=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture) + "\n");
        }
        catch (IOException)
        {
            // nur Probe: eine nicht schreibbare Datei aendert am Programm nichts
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
