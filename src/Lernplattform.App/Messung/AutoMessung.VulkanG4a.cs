using Lernplattform.Spiel;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Weisungen P12-580/588/589): Vulkan-Probe im Start-Test, nur Messung. Laeuft wie im Programm
/// (<see cref="VulkanMessung.Messen"/>: eigener Prozess ohne Fenster, dann Fenster-Probe ausserhalb des Bildschirms) und
/// schreibt alle Zeilen als Info. Ob dieses System Vulkan hat, ist nie ein Fund (die CI-Rechner haben meist keinen Treiber);
/// rot wird nur, wenn die Probe selbst kaputt ist: keine Zeile „Vulkan-Probe: ja|nein“, am PC unter Windows/Linux keine Zeile
/// „Vulkan-Fenster: ja|nein“, ein „ja“ ohne richtig gezeichnetes Dreieck, oder ein Absturz/Abbruch des eigenen Prozesses.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> VulkanG4aAsync()
    {
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("  FEHLER: Vulkan-Probe " + text);
            funde++;
        }
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var text = await Task.Run(VulkanMessung.Messen);
        foreach (var zeile in text.TrimEnd('\n').Split('\n'))
        {
            Messwerte.Notiere("Vulkan: " + zeile);
        }
        Messwerte.Notiere("Vulkan: Dauer beider Proben " + uhr.ElapsedMilliseconds + " ms (Info)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(text, @"^Vulkan-Probe: (ja|nein) \(", System.Text.RegularExpressions.RegexOptions.Multiline))
        {
            Fund("ohne Ergebniszeile");
        }
        if ((OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
            && !System.Text.RegularExpressions.Regex.IsMatch(text, @"^Vulkan-Fenster: (ja|nein) \(", System.Text.RegularExpressions.RegexOptions.Multiline))
        {
            Fund("Fenster ohne Ergebniszeile");
        }
        if (text.Contains("Vulkan-Probe: ja", StringComparison.Ordinal) && !text.Contains("-> richtig", StringComparison.Ordinal))
        {
            Fund("ja ohne richtiges Dreieck");
        }
        foreach (var kaputt in (string[])["abgebrochen)", "ohne Ergebnis beendet", "Ausnahme"])
        {
            if (text.Contains(kaputt, StringComparison.Ordinal))
            {
                Fund("eigener Prozess: " + kaputt);
            }
        }
        return funde;
    }
}
