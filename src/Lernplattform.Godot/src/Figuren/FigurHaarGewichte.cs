// Rock 16 (Nico 19.12.2026 14:53 MEZ, Rock 14: "Hinterkopf sticht beim Kopfbeugen durch die Frisur", Kriechen von hinten,
// Aufstehen vom Boden): die Frisuren der UBC-Quelle ("Rigged to Head Bone") haengen ganz am Knochen Head, die Kopfhaut im Nacken
// darunter aber zum Teil am Hals (Frau, Haut unter dem unteren Haarrand: Head 0,86, neck_01 0,14). Beugt sich der Kopf gegen den
// Hals, wandert die Haut dort anders als das Haar und tritt durch die kurze Frisur (Haar liegt nur 4-8 mm ueber der Haut).
// Abhilfe: jede Haar-Ecke nahe der Kopfhaut bekommt die Gewichte der Haut darunter (Mittel der 4 naechsten Haut-Ecken nach
// Abstand); ab NahAb weich zurueck zu "nur Head", ab WeitAb bleibt sie wie in der Quelle (abstehendes Haar, Zopf, langes Haar).
// Bindungen von Haar und Koerper sind gleich (gleiche Quelle), die Ruhelage aendert sich dadurch nicht.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHaarGewichte
{
    /// <summary>Bis zu diesem Abstand (m) zur naechsten Haut-Ecke folgt eine Haar-Ecke ganz der Haut.</summary>
    public const float NahAb = 0.015f;

    /// <summary>Ab diesem Abstand (m) bleibt eine Haar-Ecke ganz am Kopf (Quelle).</summary>
    public const float WeitAb = 0.03f;

    /// <summary>Haut-Ecken, deren staerkster Knochen einer von diesen ist (Kopf und Hals).</summary>
    private static readonly string[] KopfHals = ["Head", "neck_01"];

    /// <summary>Neues Netz des Haars mit Gewichten der Haut. Rueckgabe: (Netz, Zahl Ecken, die nicht mehr nur am Kopf haengen).</summary>
    public static (ArrayMesh Netz, int Geaendert) VonHaut(Skeleton3D sk, Mesh haar, Skin haarSkin, IEnumerable<MeshInstance3D> koerper)
    {
        sk.ResetBonePoses();
        var kopf = sk.FindBone("Head");
        // Haut-Ecken an Kopf und Hals in Ruhe (Skelettraum) mit ihren Gewichten je Skelett-Knochen
        var hp = new List<Vector3>();
        var hg = new List<(int Knochen, float W)[]>();
        foreach (var h in koerper.SelectMany(m => FigurNetz.HautVon(sk, m, null)))
        {
            var g = FigurNetz.Gehaeutet(sk, h);
            foreach (var v in h.Punkte)
            {
                var st = FigurNetz.Staerkster(h, v);
                if (!KopfHals.Contains(sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + st]]))) { continue; }
                var l = new List<(int, float)>();
                for (var q = 0; q < h.St; q++)
                {
                    var w = h.We[(v * h.St) + q];
                    if (w > 0f) { l.Add((h.Knochen[h.Bo[(v * h.St) + q]], w)); }
                }
                hp.Add(g[v]);
                hg.Add([.. l]);
            }
        }
        if (hp.Count == 0) { throw new InvalidOperationException("Haar-Gewichte: keine Haut an Kopf und Hals"); }
        var neu = new ArrayMesh();
        var geaendert = 0;
        var hs = FigurNetz.HautVon(sk, haar, haarSkin, null);
        for (var k = 0; k < haar.GetSurfaceCount(); k++)
        {
            var ar = haar.SurfaceGetArrays(k);
            var h = hs[k];
            var g = FigurNetz.Gehaeutet(sk, h);
            var bo = (int[])h.Bo.Clone();
            var we = (float[])h.We.Clone();
            // Bindung je Skelett-Knochen (erste passende)
            var bindVon = new Dictionary<int, int>();
            for (var i = 0; i < h.Knochen.Length; i++) { bindVon.TryAdd(h.Knochen[i], i); }
            foreach (var v in h.Punkte)
            {
                // 4 naechste Haut-Ecken
                var best = new (float D, int I)[4];
                for (var i = 0; i < 4; i++) { best[i] = (float.MaxValue, -1); }
                for (var i = 0; i < hp.Count; i++)
                {
                    var d = g[v].DistanceSquaredTo(hp[i]);
                    if (d >= best[3].D) { continue; }
                    var j = 3;
                    while (j > 0 && best[j - 1].D > d) { best[j] = best[j - 1]; j--; }
                    best[j] = (d, i);
                }
                var d0 = MathF.Sqrt(best[0].D);
                var s = Math.Clamp((WeitAb - d0) / (WeitAb - NahAb), 0f, 1f);
                if (s <= 0f) { continue; }
                var sum = new Dictionary<int, float>();
                var iw = best.Select(b => 1f / MathF.Max(MathF.Sqrt(b.D), 1e-4f)).ToArray();
                var iws = iw.Sum();
                for (var i = 0; i < 4; i++)
                {
                    foreach (var (kn, w) in hg[best[i].I]) { sum[kn] = sum.GetValueOrDefault(kn) + (w * iw[i] / iws * s); }
                }
                sum[kopf] = sum.GetValueOrDefault(kopf) + (1f - s);
                var top = sum.Where(x => bindVon.ContainsKey(x.Key)).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(Math.Min(4, h.St)).ToList();
                var ts = top.Sum(x => x.Value);
                for (var q = 0; q < h.St; q++)
                {
                    bo[(v * h.St) + q] = q < top.Count ? bindVon[top[q].Key] : 0;
                    we[(v * h.St) + q] = q < top.Count ? top[q].Value / ts : 0f;
                }
                if (top[0].Key != kopf || top[0].Value / ts < 0.999f) { geaendert++; }
            }
            ar[(int)Mesh.ArrayType.Bones] = bo;
            ar[(int)Mesh.ArrayType.Weights] = we;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(haar, k, h.St));
            neu.SurfaceSetMaterial(k, haar.SurfaceGetMaterial(k));
        }
        neu.ResourceName = haar.ResourceName;
        return (neu, geaendert);
    }
}
