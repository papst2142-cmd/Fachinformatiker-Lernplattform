namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 2, Nico am Lenovo: "Er soll zuerst komplett fertig laden, bis zu dem Menue, wo ich meinen
/// Spielstand auswaehle, und dann erst das Spiel anzeigen."): wann der Godot-Teil das Startbild wegnehmen und Eingaben ins
/// Spiel annehmen darf. Bis A 1.58.3 ging das Startbild weg, sobald die Stadt gebaut war; der Spielstand wurde erst danach
/// geoeffnet, dazwischen stand die Ansicht der alten Probe ohne Knoepfe und die Figur liess sich schon bewegen.
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests, Gegenprobe <see cref="AlterWeg"/>).
/// </summary>
public static class LadeFolge
{
    /// <summary>Zustand eines Bilds waehrend des Ladens.</summary>
    /// <param name="StadtDa">Stadt gebaut (Szene steht).</param>
    /// <param name="Vorgewaermt">Shader vorgewaermt (die Vorwaerm-Bilder zeigen die Stadt von oben).</param>
    /// <param name="MessungLaeuft">Grafikweg-Messung der ersten Einrichtung laeuft (eigene Tafel, eigene Regeln).</param>
    /// <param name="KernErwartet">Der Spielstand wird geoeffnet (aus der App, nicht im Messlauf).</param>
    /// <param name="KernDa">Spielstand uebernommen (oder sein Oeffnen ist gescheitert).</param>
    /// <param name="ErstesBildDa">Menue (Spielstand-Wahl, Figur-Anlage) bzw. Spiel mit Kopfzeile ist zum ersten Mal gezeichnet.</param>
    /// <param name="HandyBereit">A 1.67.10 (Weisung GU-45bv Punkt 9): das Spiel-Handy ist fuer den Spielstand vorgebaut (oder es gibt keins).</param>
    public readonly record struct Zustand(bool StadtDa, bool Vorgewaermt, bool MessungLaeuft, bool KernErwartet, bool KernDa, bool ErstesBildDa,
        bool HandyBereit = true);

    /// <summary>true = fertig geladen: Startbild darf ausblenden, Eingaben gehen ins Spiel.</summary>
    public static bool Fertig(Zustand z) =>
        z.StadtDa && z.Vorgewaermt && !z.MessungLaeuft && (!z.KernErwartet || (z.KernDa && z.ErstesBildDa && z.HandyBereit));

    /// <summary>Nur Gegenprobe im Test: der Weg bis A 1.58.3 (fertig, sobald die Stadt gebaut ist).</summary>
    public static bool AlterWeg(Zustand z) => z.StadtDa && !z.MessungLaeuft;

    /// <summary>Name des Zustands fuer die Protokollzeile <c>LADEFOLGE</c> (Beleg der Emulator-Probe).</summary>
    public static string Name(Zustand z) =>
        !z.StadtDa ? "stadt" : !z.Vorgewaermt ? "vorwaermen" : z.MessungLaeuft ? "messung"
        : z.KernErwartet && !z.KernDa ? "spielstand" : z.KernErwartet && !z.ErstesBildDa ? "menue"
        : z.KernErwartet && !z.HandyBereit ? "handy" : "fertig";
}
