// A 1.65.0 Teil 6 (Weisung P12-939 Punkt 1: "eckiger Rocksaum beim Joggen gehoert zum Anpasser"): die Quelle gibt dem Rock (Bluse mit
// Rock, Kleid) die Gewichte einer kurzen Hose: ab etwa 20 cm unter dem Bund folgt jede Ecke ganz dem Oberschenkel ihrer Seite, darueber
// faellt der Anteil auf 15 cm Hoehe von 1 auf 0,1. Hebt sich beim Joggen ein Bein, knickt der Rock an dieser kurzen Strecke wie eine
// Kiste ab (Blatt 20 der Mindestabstand-Bilder). Hier werden die Gewichte des Rocks ueber die Nachbarecken gemittelt (Runden mal je
// halb eigenes Gewicht, halb Mittel der Nachbarn); der Bund (Bein-Anteil unter BundAnteil) bleibt fest, damit der Rock oben am Koerper
// bleibt. Gleiche Lage = gleiche Gewichte in allen Teilflaechen (Naehte bleiben zu).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurRock
{
    /// <summary>Ecken mit weniger Bein-Anteil (Oberschenkel und Wade) bleiben fest (Bund).</summary>
    public const float BundAnteil = 0.2f;

    /// <summary>Runden des Mittels (0 = Gewichte der Quelle). Schalter B2VROCKGLATT nur fuer Vergleiche.</summary>
    public static readonly int Runden = int.TryParse(System.Environment.GetEnvironmentVariable("B2VROCKGLATT"), out var r) ? r : 0;

    /// <summary>Anteil der Bein-Gewichte, der bleibt (Rest geht an das Becken); 1 = wie die Quelle. Schalter B2VROCKBEIN nur fuer Vergleiche.</summary>
    public static readonly float BeinAnteil = float.TryParse(System.Environment.GetEnvironmentVariable("B2VROCKBEIN"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ba) ? ba : 1f;

    public static bool IstRock(string name) => name.EndsWith("_Rock", StringComparison.Ordinal);

    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Rueckgabe: Zahl der Lagen, deren Gewichte sich geaendert haben.</summary>
    public static int Glaetten(Skeleton3D sk, MeshInstance3D m, int runden)
    {
        if (runden <= 0 && BeinAnteil >= 1f) { return 0; }
        var skin = m.Skin;
        var bein = new bool[skin.GetBindCount()];
        for (var i = 0; i < bein.Length; i++)
        {
            var n = FigurNetz.KnochenName(sk, skin, i);
            bein[i] = n.StartsWith("thigh", StringComparison.Ordinal) || n.StartsWith("calf", StringComparison.Ordinal);
        }
        var gew = new Dictionary<(long, long, long), Dictionary<int, float>>();
        var nachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
        var arrays = new List<Godot.Collections.Array>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            arrays.Add(ar);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
            var we = (float[])ar[(int)Mesh.ArrayType.Weights];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            var st = bo.Length / p.Length;
            for (var v = 0; v < p.Length; v++)
            {
                var l = Lage(p[v]);
                if (gew.ContainsKey(l)) { continue; }
                var d = new Dictionary<int, float>();
                for (var q = 0; q < st; q++)
                {
                    if (we[(v * st) + q] > 0f) { d[bo[(v * st) + q]] = d.GetValueOrDefault(bo[(v * st) + q]) + we[(v * st) + q]; }
                }
                gew[l] = d;
            }
            for (var i = 0; i + 2 < idx.Length; i += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a = Lage(p[idx[i + j]]);
                    var b = Lage(p[idx[i + ((j + 1) % 3)]]);
                    if (a == b) { continue; }
                    if (!nachbarn.TryGetValue(a, out var na)) { nachbarn[a] = na = []; }
                    if (!nachbarn.TryGetValue(b, out var nb)) { nachbarn[b] = nb = []; }
                    na.Add(b);
                    nb.Add(a);
                }
            }
        }
        var becken = Enumerable.Range(0, bein.Length).FirstOrDefault(i => FigurNetz.KnochenName(sk, skin, i) == "pelvis", -1);
        var fest = gew.Where(x => x.Value.Where(w => bein[w.Key]).Sum(w => w.Value) < BundAnteil).Select(x => x.Key).ToHashSet();
        var schluessel = gew.Keys.OrderBy(x => x).ToArray();
        for (var rr = 0; rr < runden; rr++)
        {
            var neu = new Dictionary<(long, long, long), Dictionary<int, float>>();
            foreach (var l in schluessel)
            {
                if (fest.Contains(l) || !nachbarn.TryGetValue(l, out var nl) || nl.Count == 0) { neu[l] = gew[l]; continue; }
                var d = new Dictionary<int, float>();
                foreach (var (b, w) in gew[l]) { d[b] = d.GetValueOrDefault(b) + (0.5f * w); }
                foreach (var n in nl.OrderBy(x => x))
                {
                    foreach (var (b, w) in gew[n]) { d[b] = d.GetValueOrDefault(b) + (0.5f * w / nl.Count); }
                }
                neu[l] = d;
            }
            gew = neu;
        }
        if (BeinAnteil < 1f && becken >= 0)
        {
            foreach (var l in schluessel)
            {
                if (fest.Contains(l)) { continue; }
                var d = new Dictionary<int, float>();
                foreach (var (b, w) in gew[l])
                {
                    if (bein[b]) { d[b] = d.GetValueOrDefault(b) + (BeinAnteil * w); d[becken] = d.GetValueOrDefault(becken) + ((1f - BeinAnteil) * w); }
                    else { d[b] = d.GetValueOrDefault(b) + w; }
                }
                gew[l] = d;
            }
        }
        var geaendert = 0;
        var mesh = new ArrayMesh();
        for (var k = 0; k < arrays.Count; k++)
        {
            var ar = arrays[k];
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var bo = (int[])((int[])ar[(int)Mesh.ArrayType.Bones]).Clone();
            var we = (float[])((float[])ar[(int)Mesh.ArrayType.Weights]).Clone();
            var st = bo.Length / p.Length;
            for (var v = 0; v < p.Length; v++)
            {
                var l = Lage(p[v]);
                if (fest.Contains(l)) { continue; }
                var oben = gew[l].Where(x => x.Value > 1e-4f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(st).ToArray();
                var s = oben.Sum(x => x.Value);
                for (var q = 0; q < st; q++)
                {
                    bo[(v * st) + q] = q < oben.Length ? oben[q].Key : 0;
                    we[(v * st) + q] = q < oben.Length ? oben[q].Value / s : 0f;
                }
                geaendert++;
            }
            ar[(int)Mesh.ArrayType.Bones] = bo;
            ar[(int)Mesh.ArrayType.Weights] = we;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
            mesh.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
        }
        mesh.ResourceName = m.Mesh.ResourceName;
        m.Mesh = mesh;
        return geaendert;
    }
}
