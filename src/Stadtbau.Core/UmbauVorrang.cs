namespace Stadtbau.Core;

/// <summary>
/// S 0.84.0 (Weisung GU-45m Punkt 2a, „Haus drehen“): waehrend die Stadt nach einer Aenderung neu gerechnet wird, zeichnet das
/// 3D-Fenster das alte Bild weiter. Ohne oder mit schwachem Grafikchip nimmt das dem Umbau die Kerne weg (belegt mit 2 Kernen: 1,8 von
/// 4,1 s Rechenzeit gingen in das alte Bild). Braucht ein Bild laenger als <see cref="SchwachesBildMs"/>, bekommt das Zeichnen
/// waehrend des Umbaus hoechstens ein Fuenftel der Zeit; mit Grafikchip aendert sich nichts, Eingaben laufen immer weiter.
/// </summary>
public static class UmbauVorrang
{
    /// <summary>Ab so vielen ms je Bild gilt das Zeichnen als schwer (unter 30 Bilder je Sekunde).</summary>
    public const double SchwachesBildMs = 33;

    /// <summary>Pause nach einem Bild als Vielfaches seiner Dauer.</summary>
    public const double Pause = 4;

    /// <summary>Laenger als so viele ms steht das alte Bild nie still (Kamera bewegen waehrend des Umbaus).</summary>
    public const double HoechstensMs = 250;

    /// <summary>Dieses Bild auslassen? <paramref name="bildMs"/> = Dauer des letzten gezeichneten Bildes, <paramref name="seitMs"/> = Zeit
    /// seit seinem Ende.</summary>
    public static bool Auslassen(bool umbauLaeuft, double bildMs, double seitMs) =>
        umbauLaeuft && bildMs > SchwachesBildMs && seitMs < Math.Min(Pause * bildMs, HoechstensMs);
}
