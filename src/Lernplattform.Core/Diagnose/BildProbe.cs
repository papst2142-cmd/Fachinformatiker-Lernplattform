using System.Globalization;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Eine Engine U1 (Weisungen EE-W27, EE-W28 Punkt 2): Probezeilen fuer die Messung des ersten Bilds, gemeinsam fuer die
/// heutige App (MainView, erstes Bild) und das Godot-Programm (Startbildschirm). Ohne die Umgebung
/// <c>LERNPLATTFORM_BILD_PROBE</c> tut sie nichts (Programm unveraendert). Mit ihr haengt sie eine Zeile
/// <c>&lt;text&gt; epoch=…</c> (Millisekunden seit 1970, UTC) an die genannte Datei; die Erststart-Probe rechnet daraus die
/// Zeit seit dem Start des Programms, das der Benutzer startet. Eine nicht schreibbare Datei aendert am Programm nichts.
/// </summary>
public static class BildProbe
{
    public const string Umgebung = "LERNPLATTFORM_BILD_PROBE";

    public static bool Aktiv => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Umgebung));

    public static void Zeile(string text)
    {
        var datei = Environment.GetEnvironmentVariable(Umgebung);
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
            // nur Probe
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
