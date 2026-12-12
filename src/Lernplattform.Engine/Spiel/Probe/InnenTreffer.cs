using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.59.1 (Weisung P12-867, Nico am Lenovo: in der eigenen Wohnung liess sich Gesetztes nicht wieder aufheben). Ein Tipp beim
/// Einrichten zaehlte nur ueber den Bodenpunkt unter dem Finger (Hoehe 0): wer auf das sichtbare Stueck tippte (Oberseite, Vorderseite),
/// traf den Boden dahinter, bei 1,2 m Hoehe etwa 1,5 m daneben. Jetzt trifft der Strahl vom Auge zuerst die Quader der aufgestellten
/// Stuecke (Grundflaeche und Hoehe ihrer gezeichneten Teile, <see cref="DekoUmriss.Flaeche"/>); das naechste getroffene zaehlt.
/// </summary>
public static class InnenTreffer
{
    /// <summary>Gegenprobe (AsyncLocal): wie bis A 1.58.3, nur der Bodenpunkt.</summary>
    public static readonly AsyncLocal<bool> NurBodenFuerTests = new();

    /// <summary>
    /// Mitte der Grundflaeche des naechsten aufgestellten Stuecks, das der Strahl trifft (Wohnungs-Koordinaten wie
    /// <see cref="Kamera.Boden(float, float, float, float)"/>), oder null (keins getroffen, Gegenprobe).
    /// </summary>
    public static Vector2? Moebel(Innenraum innen, Vector3 start, Vector3 richtung)
    {
        if (NurBodenFuerTests.Value)
        {
            return null;
        }
        Vector2? beste = null;
        var besteT = float.MaxValue;
        foreach (var u in innen.DekoUmrisse)
        {
            if (u.Teile.Count == 0 || !Py.Hat(u.Deko, "stueck"))
            {
                continue;
            }
            var (x1, z1, x2, z2, oben) = u.Flaeche;
            if (Schnitt(start, richtung, new Vector3(x1, 0f, z1), new Vector3(x2, oben, z2)) is { } t && t < besteT)
            {
                besteT = t;
                beste = new Vector2((x1 + x2) / 2f, (z1 + z2) / 2f);
            }
        }
        return beste;
    }

    /// <summary>Abstand bis zum Eintritt des Strahls in den Quader (min, max) oder null (kein Treffer, Quader hinter dem Auge).</summary>
    public static float? Schnitt(Vector3 start, Vector3 richtung, Vector3 min, Vector3 max)
    {
        var (von, bis) = (0f, float.MaxValue);
        for (var a = 0; a < 3; a++)
        {
            var (s, r, lo, hi) = a switch
            {
                0 => (start.X, richtung.X, min.X, max.X),
                1 => (start.Y, richtung.Y, min.Y, max.Y),
                _ => (start.Z, richtung.Z, min.Z, max.Z),
            };
            if (MathF.Abs(r) < 1e-9f)
            {
                if (s < lo || s > hi)
                {
                    return null;
                }
                continue;
            }
            var (t1, t2) = ((lo - s) / r, (hi - s) / r);
            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
            }
            von = MathF.Max(von, t1);
            bis = MathF.Min(bis, t2);
            if (von > bis)
            {
                return null;
            }
        }
        return von;
    }
}
