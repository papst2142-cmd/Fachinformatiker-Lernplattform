using System.Globalization;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine, U1 erster Start (Weisung EE-W27, Plan EE-18 Abschnitt 2): Probezeilen am Startbildschirm, geschrieben ueber
/// <see cref="Core.Diagnose.BildProbe"/> (dieselbe Zeile wie in der heutigen App). Von aussen (Bild des Fensters) taugte der
/// Messweg fuer Godot nicht, weil die Stadt sich dauernd bewegt. Nur mit der Umgebung <c>LERNPLATTFORM_BILD_PROBE</c> oeffnet
/// das Programm den Startbildschirm "Lernen | Spielen" (wie spaeter die eine App) und schreibt <c>BEREIT</c> beim Beginn und
/// <c>BILD godot_ms=…</c> beim ersten fertigen Bild (Zeit seit Start des Godot-Prozesses); ohne sie ist es unveraendert.
/// </summary>
internal static class BildProbe
{
    public static bool Aktiv => Core.Diagnose.BildProbe.Aktiv;

    /// <summary>EE-W28 Punkt 3: Beginn des Startbildschirms (Godot und .NET sind da), um die Zeit bis zum Bild zu teilen.</summary>
    public static void Bereit() => Core.Diagnose.BildProbe.Zeile("BEREIT");

    public static void Schreiben(double godotMs) => Core.Diagnose.BildProbe.Zeile("BILD godot_ms=" + godotMs.ToString("0", CultureInfo.InvariantCulture));
}
