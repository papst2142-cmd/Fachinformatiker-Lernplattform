// A 1.62.0 (Weisung P12-881 Fund 5): im UBC-Koerper liegen Augenbrauen und Wimpern in einem Netz ("Eyebrows") mit dem
// Haar-Material; mit freier Haarfarbe wurden die Wimpern zu einem gruenen oder lila Lidstrich. Hier werden die Wimpern als
// eigene Flaeche mit einem dunklen Material abgetrennt: Haar, Bart und Brauen nehmen die Haarfarbe, die Wimpern bleiben dunkel.
// Wimpern = jede zusammenhaengende Insel des Netzes, die ganz unterhalb der Oberkante der Augen liegt (gemessen: Mann Wimpern
// bis 1,7045, Augen bis 1,7135, Brauen ab 1,7052; Frau Wimpern bis 1,6634, Augen bis 1,6726, Brauen ab 1,6691 Dateimeter).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurWimpern
{
    /// <summary>Farbe der Wimpern: das natuerliche Schwarz der Haarfarben (#2B2233).</summary>
    public const string Farbe = "#2B2233";

    /// <summary>Mittlerer Grauwert der Haar-Texturen (wie <see cref="Spielfigur"/>): Farbe = Ziel / Mittel.</summary>
    private const float HaarMittel = 141f / 255f;

    private static readonly Dictionary<ulong, ArrayMesh> Fertig = [];
    private static readonly Dictionary<string, StandardMaterial3D> Materialien = new(StringComparer.Ordinal);

    /// <summary>Name des Wimpern-Materials zum Haar-Material (enthaelt kein "Hair": wird nicht eingefaerbt).</summary>
    public static string MaterialName(string haar) => haar.Replace("_MI_Hair", "_MI_Wimpern", StringComparison.Ordinal);

    /// <summary>Trennt in jedem Brauen-Netz von <paramref name="n"/> die Wimpern ab (eigene zweite Flaeche, dunkles Material).</summary>
    public static void Abtrennen(Node n, IReadOnlyList<MeshInstance3D> netze)
    {
        foreach (var m in netze)
        {
            var name = m.Name.ToString();
            var fern = FigurModell.IstFern(name);
            if ((fern ? name[..^5] : name) != "Eyebrows" || m.Mesh is null) { continue; }
            var augen = netze.FirstOrDefault(a => a.Name.ToString() == (fern ? "Eyes_fern" : "Eyes"));
            if (augen?.Mesh is null) { continue; }
            var oben = augen.Mesh.GetAabb().End.Y;
            if (!Fertig.TryGetValue(m.Mesh.GetInstanceId(), out var neu))
            {
                neu = Teilen(m.Mesh, oben);
                Fertig[m.Mesh.GetInstanceId()] = neu;
            }
            m.Mesh = neu;
        }
    }

    /// <summary>Anzahl Dreiecke der Wimpern-Flaeche (Flaeche 1), 0 ohne Wimpern (Pruefung).</summary>
    public static int Dreiecke(Mesh mesh) => mesh.GetSurfaceCount() < 2 ? 0 : ((int[])mesh.SurfaceGetArrays(1)[(int)Mesh.ArrayType.Index]).Length / 3;

    private static ArrayMesh Teilen(Mesh alt, float oben)
    {
        var ar = alt.SurfaceGetArrays(0);
        var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
        var idx = (int[])ar[(int)Mesh.ArrayType.Index];
        // Inseln: Ecken ueber Dreiecke und gleiche Lage verbunden
        var par = Enumerable.Range(0, v.Length).ToArray();
        int Wurzel(int a)
        {
            while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; }
            return a;
        }
        void Verbinden(int a, int b) => par[Wurzel(a)] = Wurzel(b);
        var lage = new Dictionary<(int, int, int), int>();
        for (var i = 0; i < v.Length; i++)
        {
            var k = ((int)MathF.Round(v[i].X * 1e5f), (int)MathF.Round(v[i].Y * 1e5f), (int)MathF.Round(v[i].Z * 1e5f));
            if (lage.TryGetValue(k, out var j)) { Verbinden(i, j); } else { lage[k] = i; }
        }
        for (var t = 0; t < idx.Length; t += 3) { Verbinden(idx[t], idx[t + 1]); Verbinden(idx[t], idx[t + 2]); }
        var hoechst = new Dictionary<int, float>();
        for (var i = 0; i < v.Length; i++)
        {
            var w = Wurzel(i);
            hoechst[w] = hoechst.TryGetValue(w, out var h) ? Math.Max(h, v[i].Y) : v[i].Y;
        }
        var brauen = new List<int>();
        var wimpern = new List<int>();
        for (var t = 0; t < idx.Length; t += 3)
        {
            var ziel = hoechst[Wurzel(idx[t])] <= oben ? wimpern : brauen;
            ziel.Add(idx[t]); ziel.Add(idx[t + 1]); ziel.Add(idx[t + 2]);
        }
        var neu = new ArrayMesh();
        var format = alt is ArrayMesh am ? am.SurfaceGetFormat(0) : 0;
        var mat = alt.SurfaceGetMaterial(0);
        var b = (Godot.Collections.Array)ar.Duplicate();
        b[(int)Mesh.ArrayType.Index] = brauen.ToArray();
        neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, b, null, null, format);
        neu.SurfaceSetMaterial(0, mat);
        if (wimpern.Count > 0)
        {
            var w = (Godot.Collections.Array)ar.Duplicate();
            w[(int)Mesh.ArrayType.Index] = wimpern.ToArray();
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, w, null, null, format);
            neu.SurfaceSetMaterial(1, Material(mat));
        }
        return neu;
    }

    private static Material Material(Material? haar)
    {
        if (haar is not StandardMaterial3D h) { throw new InvalidOperationException("Brauen ohne Haar-Material"); }
        var name = MaterialName(h.ResourceName);
        if (!Materialien.TryGetValue(name, out var m))
        {
            m = (StandardMaterial3D)h.Duplicate();
            m.ResourceName = name;
            var z = Color.FromHtml(Farbe);
            m.AlbedoColor = new Color(z.R / HaarMittel, z.G / HaarMittel, z.B / HaarMittel);
            Materialien[name] = m;
        }
        return m;
    }
}
