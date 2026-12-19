using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisung P12-1041 B / P12-1042 Punkt 2 (Nico 19.12.2026: "Ich möchte Bäume auch am Hang setzen ... dann glitscht ja noch ein
/// größerer Teil rein in den Hang. Und das ist dann ja kein Fehler"): Pruefung "Rein-und-wieder-raus" fuer Baeume und Dinge am
/// Gelaende. Tief im Hang stecken ist erlaubt. Ein Fehler ist nur eine Kante eines Netzes, deren beide Enden ueber dem Gelaende
/// liegen, die dazwischen aber unter dem Gelaende verlaeuft (ein Teil geht in den Hang hinein und kommt an anderer Stelle sichtbar
/// wieder heraus). Das Gelaende wird wie im Netz gerechnet (<see cref="Gelaende.Hinzu(Netz, float, float, bool, bool)"/>: Raster
/// 0,5, je Zelle die Dreiecke a-c-b und b-c-d, Hoehe + <see cref="Gelaende.Ueber"/>). Ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class HangPruefung
{
    /// <summary>Stichproben je Kante (gleichmaessig, Enden mitgezaehlt).</summary>
    public const int Schritte = 32;

    /// <summary>So weit muss ein Punkt unter dem Gelaende liegen, damit er als "im Hang" zaehlt (0,1 mm).</summary>
    public const float Toleranz = 1e-4f;

    /// <summary>Ergebnis: Kanten ueber dem Gelaende (mindestens eine Stichprobe ueber einer Zelle), davon Kanten mit einem Teil im
    /// Hang (erlaubt) und Kanten rein und wieder raus (Fehler), dazu bis zu 6 Beispiele (Mitte der Kante).</summary>
    public sealed record Ergebnis(long KantenAmGelaende, long KantenImHang, long KantenReinRaus, IReadOnlyList<Vector3> Beispiele);

    /// <summary>Hoehe des Gelaende-Netzes an (x, z) oder null, wenn dort keine Zelle des Gelaendes liegt (flacher Boden).</summary>
    public static float? NetzHoehe(Gelaende g, float x, float z)
    {
        const float r = Gelaende.Raster;
        var s = (int)MathF.Floor(x / r);
        var t = (int)MathF.Floor(z / r);
        float ha = g.Hoehe(s * r, t * r), hb = g.Hoehe((s + 1) * r, t * r), hc = g.Hoehe(s * r, (t + 1) * r), hd = g.Hoehe((s + 1) * r, (t + 1) * r);
        if (ha == 0f && hb == 0f && hc == 0f && hd == 0f)
        {
            return null;
        }
        var u = (x / r) - s;
        var v = (z / r) - t;
        var h = u + v <= 1f ? ha + ((hb - ha) * u) + ((hc - ha) * v) : hd + ((hc - hd) * (1f - u)) + ((hb - hd) * (1f - v));
        return h + Gelaende.Ueber;
    }

    /// <summary>Alle Kanten der Netze (Ecken im Format von <see cref="Netz.Zahlen"/>, Indizes je drei) gegen das Gelaende pruefen.
    /// Kanten, die zwei Dreiecke teilen, zaehlen einmal; Kanten ganz auf oder unter dem Boden (Bodenplatten) zaehlen nicht.</summary>
    public static Ergebnis Pruefen(Gelaende g, IEnumerable<(float[] Ecken, int[] Indizes)> netze)
    {
        const int Z = Netz.Zahlen;
        long amGelaende = 0, imHang = 0, reinRaus = 0;
        var beispiele = new List<Vector3>();
        foreach (var (e, ix) in netze)
        {
            var gesehen = new HashSet<(int, int)>();
            for (var t = 0; t + 2 < ix.Length; t += 3)
            {
                for (var k = 0; k < 3; k++)
                {
                    int a = ix[t + k], b = ix[t + ((k + 1) % 3)];
                    if (!gesehen.Add(a < b ? (a, b) : (b, a)))
                    {
                        continue;
                    }
                    var pa = new Vector3(e[a * Z], e[(a * Z) + 1], e[(a * Z) + 2]);
                    var pb = new Vector3(e[b * Z], e[(b * Z) + 1], e[(b * Z) + 2]);
                    if (MathF.Max(pa.Y, pb.Y) <= StadtSzene.Hoehe.Boden + 0.0005f)
                    {
                        // Bodenplatten (und das Wasser einer Senke) liegen ganz auf oder unter dem Boden: sie laufen gewollt unter dem Gelaende
                        continue;
                    }
                    var art = Kante(g, pa, pb);
                    if (art == 0)
                    {
                        continue;
                    }
                    amGelaende++;
                    if (art >= 2)
                    {
                        imHang++;
                    }
                    if (art == 3)
                    {
                        reinRaus++;
                        if (beispiele.Count < 6)
                        {
                            beispiele.Add((pa + pb) / 2f);
                        }
                    }
                }
            }
        }
        return new Ergebnis(amGelaende, imHang, reinRaus, beispiele);
    }

    /// <summary>0 = nicht ueber dem Gelaende, 1 = ganz draussen, 2 = ein Teil im Hang (erlaubt), 3 = rein und wieder raus (Fehler:
    /// beide Enden draussen, dazwischen im Hang).</summary>
    public static int Kante(Gelaende g, Vector3 a, Vector3 b)
    {
        var ueber = false;
        var drin = new bool[Schritte + 1];
        for (var s = 0; s <= Schritte; s++)
        {
            var p = Vector3.Lerp(a, b, s / (float)Schritte);
            if (NetzHoehe(g, p.X, p.Z) is { } h)
            {
                ueber = true;
                drin[s] = p.Y < h - Toleranz;
            }
        }
        if (!ueber)
        {
            return 0;
        }
        if (!drin.Any(x => x))
        {
            return 1;
        }
        return !drin[0] && !drin[Schritte] ? 3 : 2;
    }
}
