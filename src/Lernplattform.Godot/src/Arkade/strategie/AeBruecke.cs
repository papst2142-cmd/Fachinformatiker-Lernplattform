using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Holzbruecke ueber die Schlucht (Form wie in Spielbild 2 aus AEA-6): zwei Pfeilerpaare im Fluss, zwei Laengsbalken, Bohlen, Gelaender.
/// Hier statt im gebackenen Modell, weil die Enden von der echten Uferhoehe abhaengen. <c>anteil</c> 0..1 = so viel ist gebaut.
/// </summary>
public static class AeBruecke
{
    private static readonly Color HolzH = new Color(0.55f, 0.38f, 0.22f, AeKulisse.Holz / 32f).SrgbToLinear();
    private static readonly Color HolzD = new Color(0.36f, 0.24f, 0.14f, AeKulisse.Holz / 32f).SrgbToLinear();
    private static readonly Color Seil = new Color(0.75f, 0.62f, 0.4f).SrgbToLinear();

    public static ArrayMesh Netz(Vector3 a, Vector3 e, float tief, float anteil)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (var k = 0; k < 2; k++)
        {
            if (anteil <= 0.15f + (0.15f * k))
            {
                continue;
            }
            var m = a.Lerp(e, 0.33f + (0.34f * k));
            foreach (var s in new[] { -1f, 1f })
            {
                Balken(st, new Vector3(s * 1.1f, tief, m.Z), new Vector3(s * 1.1f, m.Y - 0.2f, m.Z), 0.21f, HolzD);
            }
            Balken(st, new Vector3(-1.4f, m.Y - 0.3f, m.Z), new Vector3(1.4f, m.Y - 0.3f, m.Z), 0.17f, HolzD);
            Balken(st, new Vector3(-1.1f, tief + 0.8f, m.Z), new Vector3(1.1f, m.Y - 0.6f, m.Z), 0.09f, HolzD);
        }
        var balken = Mathf.Clamp((anteil - 0.3f) / 0.3f, 0, 1);
        if (balken > 0)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                var p0 = a + new Vector3(s * 0.9f, -0.15f, 0);
                var p1 = e + new Vector3(s * 0.9f, -0.15f, 0);
                Balken(st, p0, p0.Lerp(p1, balken), 0.16f, HolzH.Darkened(0.15f));
            }
        }
        var belag = Mathf.Clamp((anteil - 0.5f) / 0.45f, 0, 1);
        const int N = 22;
        for (var k = 0; k < N; k++)
        {
            var t = (k + 0.5f) / N;
            if (t > belag)
            {
                break;
            }
            var p = a.Lerp(e, t);
            Kasten(st, p, new Vector3(1.2f, 0.05f, (e - a).Length() / N * 0.46f), HolzH.Darkened(0.08f * (k % 3)));
        }
        if (anteil >= 1)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                for (var k = 0; k < 6; k++)
                {
                    var p = a.Lerp(e, k / 5f) + new Vector3(s * 1.15f, 0, 0);
                    Balken(st, p, p + new Vector3(0, 1, 0), 0.055f, HolzD);
                }
                Balken(st, a + new Vector3(s * 1.15f, 0.95f, 0), e + new Vector3(s * 1.15f, 0.95f, 0), 0.035f, Seil);
            }
        }
        st.GenerateNormals();
        var netz = st.Commit();
        if (netz.GetSurfaceCount() == 0)
        {
            return new ArrayMesh();
        }
        // gleiche Ablage wie die gebackenen Modelle (Farbe, Leuchten in UV2)
        var arr = netz.SurfaceGetArrays(0);
        var v = arr.Hole<Vector3[]>(Mesh.ArrayType.Vertex);
        arr.Eintragen(Mesh.ArrayType.TexUV2, new Vector2[v.Length]);
        arr.Eintragen(Mesh.ArrayType.Custom0, Bildlage(v));
        arr.Eintragen(Mesh.ArrayType.Index, default);
        var m2 = new ArrayMesh();
        NetzFelder.Flaeche(m2, Mesh.PrimitiveType.Triangles, arr, AeBild.LageFormat);
        return m2;
    }

    /// <summary>Bildlage je Ecke, die Faser laeuft laengs (gleiche Regel wie mit_stoff in backen.gd).</summary>
    private static float[] Bildlage(Vector3[] v)
    {
        const float Weite = 1.1f;
        var l = new float[v.Length * 2];
        for (var d = 0; d + 2 < v.Length; d += 3)
        {
            Vector3[] kanten = [v[d + 1] - v[d], v[d + 2] - v[d + 1], v[d] - v[d + 2]];
            Array.Sort(kanten, (a, b) => b.LengthSquared().CompareTo(a.LengthSquared()));
            var laengs = Richtung(kanten[1].Normalized());
            var quer = Richtung(laengs.Cross((v[d + 1] - v[d]).Cross(v[d + 2] - v[d]).Normalized()).Normalized());
            for (var k = 0; k < 3; k++)
            {
                l[(d + k) * 2] = v[d + k].Dot(quer) / Weite;
                l[((d + k) * 2) + 1] = -v[d + k].Dot(laengs) / Weite;
            }
        }
        return l;
        static Vector3 Richtung(Vector3 a) => a.X + (a.Y * 0.37f) + (a.Z * 0.71f) < 0 ? -a : a;
    }

    private static void Dreieck(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Color f)
    {
        st.SetColor(f);
        st.AddVertex(a);
        st.AddVertex(b);
        st.AddVertex(c);
    }

    private static void Viereck(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color f)
    {
        Dreieck(st, a, b, c, f);
        Dreieck(st, a, c, d, f);
    }

    private static void Kasten(SurfaceTool st, Vector3 m, Vector3 h, Color f)
    {
        Vector3 P(int i) => m + new Vector3((i & 1) != 0 ? h.X : -h.X, (i & 2) != 0 ? h.Y : -h.Y, (i & 4) != 0 ? h.Z : -h.Z);
        int[][] seiten = [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]];
        foreach (var s in seiten)
        {
            Viereck(st, P(s[0]), P(s[1]), P(s[2]), P(s[3]), f);
        }
    }

    /// <summary>Vierkant-Balken von a nach b.</summary>
    private static void Balken(SurfaceTool st, Vector3 a, Vector3 b, float r, Color f)
    {
        var d = (b - a).Normalized();
        var x = Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up.Cross(d).Normalized();
        var y = d.Cross(x).Normalized();
        x *= r;
        y *= r;
        Vector3[] u = [a - x - y, a + x - y, a + x + y, a - x + y];
        Vector3[] o = [b - x - y, b + x - y, b + x + y, b - x + y];
        for (var i = 0; i < 4; i++)
        {
            var j = (i + 1) % 4;
            Viereck(st, u[i], u[j], o[j], o[i], f);
        }
        Viereck(st, o[0], o[1], o[2], o[3], f);
    }
}
