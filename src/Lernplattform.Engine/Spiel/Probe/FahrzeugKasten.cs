using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 2 und P12-815, Sammelliste 575, Nico: „Kamera darf nie in Fahrzeuge“): umschliessender Kasten
/// eines Fahrzeugs (Zugwagen, Bus, Auto) im Raum seines Modells. Liegt das Auge der Ich-Sicht darin (nach der Lage des Fahrzeugs in
/// der Welt), sperrt die Spielflaeche die Ich-Sicht fuer dieses Bild (<see cref="Kamera.IchGesperrt"/>): die Kamera zeigt dann die
/// normale Sicht hinter der Figur. Gerechnet je Bild ohne neue Objekte; App und Godot-Teil nehmen dieselbe Regel.
/// </summary>
public readonly record struct FahrzeugKasten(Vector3 Min, Vector3 Max)
{
    /// <summary>
    /// Zugabe rund um den Kasten (Welt-Einheiten): das Auge darf auch nicht so nah an
    /// der Wand stehen, dass die naechste Ebene der Ich-Sicht (<see cref="Kamera.IchNah"/>) in das Fahrzeug ragt.
    /// </summary>
    public const float Rand = 2 * Kamera.IchNah;

    /// <summary>Ein Kasten, in dem nichts liegt (kein Fahrzeug, z. B. wartende Figuren).</summary>
    public static readonly FahrzeugKasten Leer = new(new Vector3(float.MaxValue), new Vector3(float.MinValue));

    /// <summary>Kasten um alle Ecken eines Netzes (leeres Netz: <see cref="Leer"/>).</summary>
    public static FahrzeugKasten Von(Netz netz)
    {
        if (netz.AnzahlEcken == 0)
        {
            return Leer;
        }
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var e = 0; e < netz.AnzahlEcken; e++)
        {
            var p = netz.Ort(e);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        return new FahrzeugKasten(min, max);
    }

    /// <summary>
    /// Liegt <paramref name="punkt"/> (Welt) im Kasten, wenn das Fahrzeug mit <paramref name="lage"/> (Modell nach Welt, wie die
    /// Lagen der Instanzen) steht? Die Zugabe <see cref="Rand"/> gilt in der Welt (auch bei skalierten Modellen).
    /// </summary>
    public bool Drin(Vector3 punkt, in Matrix4x4 lage)
    {
        if (!Matrix4x4.Invert(lage, out var zurueck))
        {
            return false;
        }
        var p = Vector3.Transform(punkt, zurueck);
        // Zugabe in den Raum des Modells: je Achse durch die Laenge der Achse der Lage teilen
        var rx = Rand / Math.Max(1e-6f, new Vector3(lage.M11, lage.M12, lage.M13).Length());
        var ry = Rand / Math.Max(1e-6f, new Vector3(lage.M21, lage.M22, lage.M23).Length());
        var rz = Rand / Math.Max(1e-6f, new Vector3(lage.M31, lage.M32, lage.M33).Length());
        return p.X >= Min.X - rx && p.X <= Max.X + rx && p.Y >= Min.Y - ry && p.Y <= Max.Y + ry && p.Z >= Min.Z - rz && p.Z <= Max.Z + rz;
    }
}
