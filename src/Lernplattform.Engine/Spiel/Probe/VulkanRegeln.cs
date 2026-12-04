using System.Globalization;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-628, MacBook A 1.50.0: macOS-Absturzmeldung durch die Vulkan-Probe, Rueckgabe 134, und Ruckeln
/// ab 12 s im Spiel): die Regeln, wann und wo die Vulkan-Probe (Programm: <c>Lernplattform.Spiel.VulkanMessung</c>) laeuft und
/// was der Bericht dann sagt. Nur Messung, nichts davon ist zu sehen.
/// </summary>
public static class VulkanRegeln
{
    /// <summary>
    /// Ergebnis am Mac. Unter A 1.50.0 stuerzte der eigene Prozess am MacBook im Treiber ab (Rueckgabe 134) und macOS zeigte dazu
    /// „Lernplattform wurde unerwartet beendet“; ein abstuerzender Prozess desselben Programms laesst sich am Mac nicht ohne diese
    /// Meldung beenden. Darum startet am Mac keine Probe (der Mac ist bei Vulkan G4b ausgenommen); der Bericht sagt das ehrlich.
    /// </summary>
    public const string AmMacAus = "Vulkan-Probe: nein (am Mac aus: unter A 1.50.0 Absturz im Treiber, macOS meldete ihn als Programmabsturz)\n";

    /// <summary>Welche eigenen Prozesse die Probe startet (am Mac keinen: <see cref="AmMacAus"/>; Fenster-Probe nur Windows/Linux).</summary>
    public static IReadOnlyList<string> Plan(bool mac, bool fenster) => mac ? [] : fenster ? ["Vulkan-Probe", "Vulkan-Fenster"] : ["Vulkan-Probe"];

    /// <summary>So lange nach dem Verlassen des Spiels wartet die Probe noch (Aufraeumen, Lernteil baut auf).</summary>
    public static readonly TimeSpan Ruhe = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Darf die Probe starten? Nie bei offenem Spiel (Betreten, Hochladen der Texturen, erstes Bild, Spielen) und erst
    /// <see cref="Ruhe"/> nach dem Verlassen (<paramref name="ruhigAb"/> und <paramref name="jetzt"/> in Stopwatch-Schritten).
    /// </summary>
    public static bool Darf(bool spielOffen, long ruhigAb, long jetzt) => !spielOffen && jetzt >= ruhigAb;

    /// <summary>Berichtszeile, wenn der eigene Prozess ohne Ergebnisdatei endet (ehrlich mit Rueckgabe, z. B. 134 = Absturz).</summary>
    public static string OhneErgebnis(string titel, int rueckgabe) =>
        titel + ": nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe " + rueckgabe.ToString(CultureInfo.InvariantCulture) + "; vermutlich Absturz im Treiber)\n";

    /// <summary>Berichtszeile, wenn das Betreten des Spiels jeden Versuch abbrach (kein Ergebnis gemerkt).</summary>
    public const string Abgebrochen = "Vulkan-Probe: nein (abgebrochen, das Spiel wurde betreten)\n";
}
