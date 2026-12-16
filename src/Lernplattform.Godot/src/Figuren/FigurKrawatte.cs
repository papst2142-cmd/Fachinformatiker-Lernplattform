// A 1.65.0 Teil 6 (Weisung P12-939 Punkt 1: "Krawatte am Aermel (Blatt 04) gehoert zum Anpasser"): in der Quelle liegt das untere
// Ende der Krawatte (8 cm) VOR dem geschlossenen Sakko, nur 0,5-1,3 cm davor (Messung 16.12. in der Quelle: Krawatte z 0,141-0,148,
// Sakko-Mitte 0,134-0,136). In Bewegung folgt die Krawatte der Brust, das Sakko den Armen und der Huefte: dort stechen beide in roten
// Zacken durcheinander (Pruefung "fremde Farbe im Oberteil", Bild Brust vorn beim Joggen). Wie bei einer Krawatte unter dem geknoepften
// Sakko gehen ihre Kanten hinter Revers und Sakko, wo deren Kanten neben und knapp hinter ihr liegen (das V ist unten schmaler als die
// Krawatte); danach fallen die Dreiecke weg, die ganz unter Sakko
// oder Revers liegen (Strahl nach vorn bis Suche); Rand Ringe Nachbarn bleiben als Uebergang. Erste Versuche (nur wegschneiden, was auf
// dem Sakko liegt; alles unter der Oberkante des Verschlusses) nahmen 12 von 126 Dreiecken weg, die Zacken blieben (Messung 16.12.: der
// Verschluss endet in der Mitte schon bei 1,15 m, die Krawatte bei 1,21 m).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurKrawatte
{
    public const float Suche = 0.05f, Hinter = 0.025f, Luft = 0.006f, Neben = 0.02f;

    /// <summary>So viele Ringe verdeckter Ecken am Rand des Sichtbaren bleiben stehen.</summary>
    public static readonly int Rand = int.TryParse(System.Environment.GetEnvironmentVariable("B2VKRAWATTERAND"), out var r) ? r : 2;

    /// <summary>Schalter B2VKRAWATTE=0 nur fuer Vergleiche (Stand vor Teil 6).</summary>
    public static readonly bool An = System.Environment.GetEnvironmentVariable("B2VKRAWATTE") != "0";

    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Rueckgabe: Dreiecke der Krawatte vorher, weg, Lagen hinter das Sakko geschoben.</summary>
    public static (int Alle, int Weg, int Geschoben) Schneiden(List<MeshInstance3D> outfit)
    {
        var (alle, weg, geschoben) = (0, 0, 0);
        if (!An) { return (0, 0, 0); }
        var hindernis = new List<(Vector3 A, Vector3 B, Vector3 C, bool Revers)>();
        foreach (var m in outfit)
        {
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var mat = m.GetActiveMaterial(k)?.ResourceName ?? "";
                if (FigurOberteilPruefung.IstKrawatte(mat) || FigurBau.IstInnen(mat) || FigurBau.IstRadler(mat)) { continue; }
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                var rv = FigurOberteilPruefung.IstRevers(mat);
                for (var i = 0; i + 2 < idx.Length; i += 3) { hindernis.Add((p[idx[i]], p[idx[i + 1]], p[idx[i + 2]], rv)); }
            }
        }
        bool Verdeckt(Vector3 o, float richtung = 1f, float weit = Suche) => Abstand(o, richtung, weit) < weit;
        float Abstand(Vector3 o, float richtung, float weit)
        {
            var best = float.MaxValue;
            var d = new Vector3(0f, 0f, richtung);
            foreach (var (a, b, c, rv) in hindernis)
            {
                // hinter der Krawatte zaehlt das Revers nicht (es liegt in der Quelle im V unter ihr)
                if (rv && richtung < 0f) { continue; }
                if (MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) < Math.Min(o.Z, o.Z + (richtung * weit)) || MathF.Min(a.Z, MathF.Min(b.Z, c.Z)) > Math.Max(o.Z, o.Z + (richtung * weit))) { continue; }
                if (MathF.Max(a.X, MathF.Max(b.X, c.X)) < o.X || MathF.Min(a.X, MathF.Min(b.X, c.X)) > o.X) { continue; }
                if (MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) < o.Y || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > o.Y) { continue; }
                var t = FigurDurchTreffer(o, d, a, b, c);
                if (t > 0.0002f && t < weit && t < best) { best = t; }
            }
            return best;
        }
        foreach (var m in outfit)
        {
            var krawatte = Enumerable.Range(0, m.Mesh.GetSurfaceCount()).Where(k => FigurOberteilPruefung.IstKrawatte(m.GetActiveMaterial(k)?.ResourceName ?? "")).ToList();
            if (krawatte.Count == 0) { continue; }
            // sichtbare Lagen (nicht verdeckt) und Nachbarn ueber alle Teilflaechen
            var nachbarn = FigurDurch.Nachbarn(m.Mesh);
            // 1. Kanten hinter Revers und Sakko: liegt eine Ecke von Revers oder Sakko waagerecht (x, y) bis Neben neben einer Ecke der
            // Krawatte und in der Tiefe bis Hinter dahinter oder bis Luft davor, geht die Krawatte dort Luft hinter diese Ecke (Messung 16.12.
            // in der Quelle: die Kanten der Krawatte liegen 5-10 mm vor den Kanten von Revers und Sakko, ein Strahl nach hinten trifft sie
            // knapp nicht)
            var ecken = hindernis.SelectMany(x => new[] { x.A, x.B, x.C }).Distinct().ToArray();
            var schub = new Dictionary<(long, long, long), float>();
            foreach (var k in krawatte)
            {
                foreach (var q in (Vector3[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])
                {
                    var l = Lage(q);
                    if (schub.ContainsKey(l)) { continue; }
                    var ziel = ecken.Where(e => (new Vector2(e.X - q.X, e.Y - q.Y)).Length() < Neben && e.Z > q.Z - Hinter && e.Z < q.Z + Luft)
                        .Select(e => e.Z).DefaultIfEmpty(float.PositiveInfinity).Min();
                    schub[l] = float.IsPositiveInfinity(ziel) ? 0f : q.Z - ziel + Luft;
                }
            }
            geschoben += schub.Count(x => x.Value > 0f);
            var verdeckt = new Dictionary<(long, long, long), bool>();
            var arrays = new Dictionary<int, Godot.Collections.Array>();
            foreach (var k in krawatte)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                for (var v = 0; v < p.Length; v++)
                {
                    var l = Lage(p[v]);
                    p[v] -= new Vector3(0f, 0f, schub[l]);
                    if (!verdeckt.ContainsKey(l)) { verdeckt[l] = Verdeckt(p[v]); }
                }
                ar[(int)Mesh.ArrayType.Vertex] = p;
                arrays[k] = ar;
            }
            var frei = verdeckt.Where(x => !x.Value).Select(x => x.Key).ToHashSet();
            for (var rr = 0; rr < Rand; rr++)
            {
                frei.UnionWith(frei.SelectMany(q => nachbarn.GetValueOrDefault(q) ?? []).Where(verdeckt.ContainsKey).ToList());
            }
            var neu = new ArrayMesh();
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = arrays.TryGetValue(k, out var geschobenAr) ? geschobenAr : m.Mesh.SurfaceGetArrays(k);
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                if (krawatte.Contains(k))
                {
                    var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                    var behalten = new List<int>();
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        alle++;
                        if (!frei.Contains(Lage(p[idx[i]])) && !frei.Contains(Lage(p[idx[i + 1]])) && !frei.Contains(Lage(p[idx[i + 2]]))) { weg++; continue; }
                        behalten.AddRange([idx[i], idx[i + 1], idx[i + 2]]);
                    }
                    if (behalten.Count == 0) { throw new InvalidOperationException($"Krawatte {m.Name} waere ganz weg"); }
                    ar[(int)Mesh.ArrayType.Index] = behalten.ToArray();
                }
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            neu.ResourceName = m.Mesh.ResourceName;
            m.Mesh = neu;
        }
        return (alle, weg, geschoben);
    }

    private static float FigurDurchTreffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return float.MaxValue; }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return float.MaxValue; }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return float.MaxValue; }
        return e2.Dot(qv) * inv;
    }
}
