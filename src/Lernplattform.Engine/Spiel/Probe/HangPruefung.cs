using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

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
    public static float? NetzHoehe(Gelaende g, float x, float z) => g.NetzHoehe(x, z);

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

    /// <summary>
    /// S 0.83.0 (Weisung P12-1044, Baeume am Hang): Strahlen von der Achse eines Baums (Mitte <paramref name="achse"/>, je Ecke auf
    /// deren Hoehe) waagrecht zu jeder Ecke des Netzes. Ein Strahl, der draussen beginnt, in den Hang geht und an der Ecke wieder
    /// draussen ist, heisst: der Baum steckt dort in einem Huegel und kommt dahinter sichtbar wieder heraus (z. B. Krone durch einen
    /// Kamm). Das fangen die Kanten allein nicht, weil die Dreiecke eines Baums kurz sind. Zaehlt solche Ecken.
    /// </summary>
    public static long StrahlenReinRaus(Gelaende g, float[] e, Vector2 achse)
    {
        const int Z = Netz.Zahlen;
        long n = 0;
        for (var k = 0; k + 2 < e.Length; k += Z)
        {
            var v = new Vector3(e[k], e[k + 1], e[k + 2]);
            if (v.Y > StadtSzene.Hoehe.Boden + 0.0005f && Kante(g, new Vector3(achse.X, v.Y, achse.Y), v) == 3)
            {
                n++;
            }
        }
        return n;
    }

    /// <summary>0 = nicht ueber dem Gelaende, 1 = ganz draussen, 2 = ein Teil im Hang (erlaubt), 3 = rein und wieder raus (Fehler:
    /// beide Enden draussen, dazwischen im Hang).</summary>
    public static int Kante(Gelaende g, Vector3 a, Vector3 b)
    {
        // S 0.84.0 (Emulator-Lauf 1714: 47 s, bevor die Stadt zu sehen war): liegt unter dem ganzen Kasten der Kante kein Gelaende,
        // ist das Ergebnis ohne Stichproben klar. Der Rand deckt die Rundung der Stichproben, das Ergebnis bleibt genau gleich.
        const float rand = 1e-3f;
        if (g.NetzFrei(MathF.Min(a.X, b.X) - rand, MathF.Min(a.Z, b.Z) - rand, MathF.Max(a.X, b.X) + rand, MathF.Max(a.Z, b.Z) + rand, Schritte))
        {
            return 0;
        }
        bool ueber = false, irgendwoDrin = false, erste = false, letzte = false;
        for (var s = 0; s <= Schritte; s++)
        {
            var p = Vector3.Lerp(a, b, s / (float)Schritte);
            if (NetzHoehe(g, p.X, p.Z) is { } h)
            {
                ueber = true;
                letzte = p.Y < h - Toleranz;
                irgendwoDrin |= letzte;
                erste |= s == 0 && letzte;
            }
            else
            {
                letzte = false;
            }
        }
        if (!ueber)
        {
            return 0;
        }
        if (!irgendwoDrin)
        {
            return 1;
        }
        return !erste && !letzte ? 3 : 2;
    }
}
