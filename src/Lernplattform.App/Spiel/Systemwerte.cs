namespace Lernplattform.Spiel;

/// <summary>
/// Werte des Betriebssystems, von der Plattform gesetzt (Android: MainActivity); am PC bleiben sie leer. Die Messwerte fuer langsame
/// Bilder der alten 3D-Darstellung (Takt, Finger, Waerme) sind mit ihr weggefallen (A 1.67.1); das Godot-Spiel misst selbst.
/// </summary>
public static class Systemwerte
{
    /// <summary>
    /// Patch A 1.20.1 (Weisung P12-449 Punkt 1): Takt des Bildschirms in Hz (Android: Bildwiederholrate der Anzeige), 0 = unbekannt (PC).
    /// </summary>
    public static double Bildwiederholrate { get; set; }
}
