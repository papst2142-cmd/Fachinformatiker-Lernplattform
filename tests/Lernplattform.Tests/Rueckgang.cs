using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.3 (Weisung P12-454 Punkt 3): Regel der Messung „zurueck gegen die Gehrichtung“ (Bericht <c>spiel_bilder.log</c>). Je Teil
/// eines Bilds wird die Lage von Figur und Kamera vorher und nachher verglichen. Die Figur geht zurueck, wenn sie gegen die Gehrichtung
/// (Richtung der Figur im Bild davor) geht. Die Kamera geht zurueck, wenn sie sich von der Figur entfernt: das weiche Folgen
/// (<see cref="Kamera.Folgen"/>) geht immer auf die Figur zu, auch wenn die Figur gerade umgekehrt ist und die Kamera darum gegen
/// die neue Gehrichtung aufholt (bis A 1.20.2 zaehlte das als „Kamera zurueck“, die abklingenden Reihen im Bericht von Nico vom
/// 28.11.2026). Steht die Kamera fast auf der Figur (Ich-Sicht), gilt fuer sie dieselbe Regel wie fuer die Figur. Nur Messung;
/// seit A 1.67.1 (altes 3D entfernt) nur noch Pruefregel der Tests <see cref="SpielRueckgangTests"/>.
/// </summary>
internal static class Rueckgang
{
    /// <summary>Ab so viel (Welt-Einheiten) gegen die Richtung zaehlt es als „zurueck“.</summary>
    public const float Ab = 0.002f;

    /// <summary>Naeher als dies an der Figur (Ich-Sicht): die Kamera wird wie die Figur gegen die Gehrichtung gemessen.</summary>
    public const float Nah = 0.05f;

    /// <summary>Lage von Figur und Kamera (Kamera = der Punkt, dem sie folgt; in der Ich-Sicht das Auge).</summary>
    public readonly record struct Lage(float FigurX, float FigurZ, float KameraX, float KameraZ);

    /// <summary>Anteile in Richtung (negativ = zurueck): Figur gegen die Gehrichtung, Kamera von der Figur weg.</summary>
    public readonly record struct Ergebnis(float Figur, float Kamera)
    {
        public bool FigurZurueck => Figur < -Ab;

        public bool KameraZurueck => Kamera < -Ab;
    }

    private static readonly AsyncLocal<bool> Alt = new();

    /// <summary>Nur Gegenprobe: Regel wie bis A 1.20.2 (die Kamera zaehlt gegen die Gehrichtung, auch beim Aufholen).</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }

    /// <summary>Teil eines Bilds von <paramref name="von"/> nach <paramref name="bis"/> bei Gehrichtung <paramref name="richtung"/> (Laenge 1).</summary>
    public static Ergebnis Pruefen(Lage von, Lage bis, (float X, float Z) richtung)
    {
        var (rx, rz) = richtung;
        var figur = ((bis.FigurX - von.FigurX) * rx) + ((bis.FigurZ - von.FigurZ) * rz);
        var (kx, kz) = (bis.KameraX - von.KameraX, bis.KameraZ - von.KameraZ);
        var gegen = (kx * rx) + (kz * rz);
        if (Alt.Value)
        {
            return new(figur, gegen);
        }
        var (ux, uz) = (bis.FigurX - von.KameraX, bis.FigurZ - von.KameraZ);
        var laenge = MathF.Sqrt((ux * ux) + (uz * uz));
        return new(figur, laenge < Nah ? gegen : ((kx * ux) + (kz * uz)) / laenge);
    }
}
