// A 1.65.0 (Weisung P12-933, B2P-44 Baustein 8, Nico 14.12.2026 20:02: "Ja, mit in A 1.65.0"): Naht-Pruefung im Figurbau.
// Fehlerart (Fund 14.12.): das Saum-Glaetten je Teilflaeche riss die Naht am Aermelbuendchen Mann Alltag bis 18,5 mm auf (beide
// Seiten einer Naht sind in jeder Teilflaeche ein Rand und wurden verschieden verschoben).
// Pruefung: beim Laden der Quelle werden je Kleidungsteil alle Naehte erfasst (Ecken an derselben Lage, 0,01 mm, in verschiedenen
// Teilflaechen oder als UV-Naht in derselben). Nach JEDEM Bauschritt muessen die Ecken jeder Naht noch deckungsgleich liegen
// (hoechstens NahtMm) und, wo sie in der Quelle gleiche Knochen-Gewichte hatten, gleiche Gewichte haben (hoechstens GewichtAbweichung);
// gleiche Lage und gleiche Gewichte heisst: die Naht bleibt in jeder Bewegung zu. Der Bau schreibt je Kleidung und Schritt eine Zeile
// "naht ..." in bau_bericht.txt, die Figurpruefung liest sie (FigurPruefung, Abschnitt "naht").
// Gegenprobe: --gegenprobe naht-je-flaeche glaettet den Saum wie bis zum Fund je Teilflaeche; die Naht-Zeilen muessen dann rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed class FigurNaht
{
    /// <summary>Groesster Abstand (mm) der Ecken einer Naht nach einem Bauschritt.</summary>
    public const float NahtMm = 0.1f;

    /// <summary>Groesste Abweichung eines Knochen-Gewichts zwischen den Ecken einer Naht (wo die Quelle gleiche Gewichte hatte).</summary>
    public const float GewichtAbweichung = 0.002f;

    /// <summary>Ecken an derselben Lage (Raster 0,01 mm).</summary>
    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Je Kleidungsteil (Name) die Naehte: Gruppen von (Teilflaeche, Ecke), dazu ob die Quelle gleiche Gewichte hatte.</summary>
    private readonly Dictionary<string, List<((int F, int I)[] Ecken, bool GleicheGewichte)>> _naehte = new(StringComparer.Ordinal);

    public int Anzahl => _naehte.Values.Sum(l => l.Count);

    /// <summary>Naehte der Quelle erfassen (direkt nach dem Laden, vor jedem Bauschritt).</summary>
    public static FigurNaht Erfassen(IEnumerable<MeshInstance3D> outfit)
    {
        var n = new FigurNaht();
        foreach (var m in outfit)
        {
            var je = new Dictionary<(long, long, long), List<(int, int)>>();
            for (var f = 0; f < m.Mesh.GetSurfaceCount(); f++)
            {
                var p = (Vector3[])m.Mesh.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex];
                for (var i = 0; i < p.Length; i++)
                {
                    var key = Lage(p[i]);
                    if (!je.TryGetValue(key, out var l)) { je[key] = l = []; }
                    l.Add((f, i));
                }
            }
            var gruppen = new List<((int, int)[], bool)>();
            foreach (var l in je.Values.Where(l => l.Count > 1))
            {
                var e = l.ToArray();
                gruppen.Add((e, GewichtUnterschied(m.Mesh, e) <= GewichtAbweichung));
            }
            n._naehte[m.Name.ToString()] = gruppen;
        }
        return n;
    }

    /// <summary>Groesster Unterschied eines Knochen-Gewichts zwischen den Ecken (Knochen ohne Gewicht zaehlen als 0).</summary>
    private static float GewichtUnterschied(Mesh netz, (int F, int I)[] ecken)
    {
        var je = new List<Dictionary<int, float>>();
        foreach (var (f, i) in ecken)
        {
            // Teilflaeche ganz weggeschnitten (Messen zaehlt die Naht dann schon ueber die fehlende Lage als offen)
            if (f >= netz.GetSurfaceCount()) { return 0f; }
            var ar = netz.SurfaceGetArrays(f);
            if (ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil) { return 0f; }
            var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
            var we = (float[])ar[(int)Mesh.ArrayType.Weights];
            var st = bo.Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
            var d = new Dictionary<int, float>();
            for (var j = 0; j < st; j++)
            {
                if (we[(i * st) + j] > 0f) { d[bo[(i * st) + j]] = d.GetValueOrDefault(bo[(i * st) + j]) + we[(i * st) + j]; }
            }
            je.Add(d);
        }
        var max = 0f;
        foreach (var k in je.SelectMany(d => d.Keys).Distinct())
        {
            var w = je.Select(d => d.GetValueOrDefault(k)).ToArray();
            max = Math.Max(max, w.Max() - w.Min());
        }
        return max;
    }

    /// <summary>Naehte nach einem Bauschritt messen: groesster Abstand (mm), groesste Gewicht-Abweichung, Zahl offener Naehte, Ort der groessten.</summary>
    public (float MaxMm, float MaxGewicht, int Offen, string Wo) Messen(IEnumerable<MeshInstance3D> outfit)
    {
        float maxMm = 0f, maxW = 0f;
        var offen = 0;
        var wo = "-";
        foreach (var m in outfit)
        {
            if (!_naehte.TryGetValue(m.Name.ToString(), out var gruppen)) { continue; }
            var lagen = Enumerable.Range(0, m.Mesh.GetSurfaceCount()).Select(f => (Vector3[])m.Mesh.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex]).ToArray();
            foreach (var (ecken, gleich) in gruppen)
            {
                var punkte = ecken.Select(e => e.F < lagen.Length && e.I < lagen[e.F].Length ? lagen[e.F][e.I] : new Vector3(float.NaN, 0f, 0f)).ToArray();
                var d = 0f;
                for (var a = 1; a < punkte.Length; a++) { d = Math.Max(d, punkte[0].DistanceTo(punkte[a])); }
                if (float.IsNaN(d)) { d = float.MaxValue; }
                var w = gleich ? GewichtUnterschied(m.Mesh, ecken) : 0f;
                var mm = d * 1000f;
                if (mm > NahtMm || w > GewichtAbweichung)
                {
                    offen++;
                    if (mm > maxMm || (mm <= NahtMm && w > maxW)) { wo = string.Create(CultureInfo.InvariantCulture, $"{m.Name} ({punkte[0].X:0.000},{punkte[0].Y:0.000},{punkte[0].Z:0.000})"); }
                }
                maxMm = Math.Max(maxMm, mm);
                maxW = Math.Max(maxW, w);
            }
        }
        return (maxMm, maxW, offen, wo);
    }
}
