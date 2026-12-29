using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.68.2 (Weisung EE-W46 b, Nico 29.12.2026 10:22 "Am Handy sind die Auswahlsymbole sehr klein"): Skala der Lernseiten des einen
/// Programms. Ursache: seit A 1.68.0 rechnete das Programm ohne Uebergabe der alten App immer mit Skala 1. Am Handy (Dichte rund
/// 2,6) war ein logischer Punkt damit ein Bildpunkt: der Startbildschirm hatte rund 1080 Punkte Breite, die Karten (Mindestbreite 240)
/// standen zu dritt nebeneinander und alles war rund ein Drittel so gross wie in der alten App. Die alte App (Avalonia) und die
/// Lern-Probe aus ihr rechneten auf Android mit der Dichte (dpi / 160); jetzt auch das Programm. Dann hat das Handy hochkant rund
/// 400 Punkte Breite, und die Karten stehen von selbst untereinander, ueber die ganze Breite (wie die schmale Ansicht der App).
/// <para>Am PC bleibt die Skala 1 (Weisung: PC unveraendert), ausser mit dem Probe-Schalter <c>--skala</c>. Die Stadt und die
/// Arkade-Spiele laufen weiter mit Skala 1 wie bisher (sie haben eigene Groessen), siehe <c>LernStart.SkalaFuer</c>.</para>
/// Reines C#, damit die Tests es pruefen.
/// </summary>
public static class LernSkala
{
    /// <summary>Skala wie die App: Android rechnet mit der Dichte (dpi / 160, wie Avalonia), am PC dpi / 96 in Vierteln, mindestens 1.</summary>
    public static double AusDpi(string system, int dpi)
    {
        if (system == "Android")
        {
            return dpi > 0 ? dpi / 160.0 : 1;
        }
        return Math.Max(1, Math.Round(dpi / 96.0 * 4) / 4);
    }

    /// <summary>
    /// Skala der Lernseiten: Lern-Probe aus der alten App = Geraet (wie seit A 1.67.4); sonst der Schalter <c>--skala</c>, wenn
    /// gesetzt; sonst Android = Geraet (seit A 1.68.2), PC = 1.
    /// </summary>
    public static double Waehlen(bool ausApp, string system, int dpi, string? schalter)
    {
        if (ausApp)
        {
            return AusDpi(system, dpi);
        }
        if (schalter is not null)
        {
            return double.Parse(schalter, CultureInfo.InvariantCulture);
        }
        return system == "Android" ? AusDpi(system, dpi) : 1;
    }
}
