using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Einfache eigene Formen (Ping, Stromzelle, Schild) als je ein Netz mit Eckenfarben.</summary>
internal static class Formen
{
    private static readonly Color Weiss = new("e6ebf2"), Dunkel = new("1c2740"), Tuerkis = new("25e0cf"), Gelb = new("ffb300");

    /// <summary>Ping, Gesicht nach +Z (Form aus dem Konzept).</summary>
    public static ArrayMesh Ping()
    {
        var st = Neu();
        var kugel = new SphereMesh { Radius = 0.24f, Height = 0.48f, RadialSegments = 24, Rings = 14 };
        Dazu(st, kugel, Weiss, new(Basis.FromScale(new(1.08f, 0.95f, 1)), Vector3.Zero));
        Dazu(st, kugel, Dunkel, new(Basis.FromScale(new(0.86f, 0.72f, 0.62f)), new(0, 0, 0.108f)));
        foreach (var s in new[] { -1, 1 })
        {
            Dazu(st, new CapsuleMesh { Radius = 0.027f, Height = 0.1f, RadialSegments = 8, Rings = 2 }, Leucht(Tuerkis), new(Basis.Identity, new(s * 0.075f, 0.03f, 0.25f)));
            var quer = Basis.FromEuler(new(0, 0, Mathf.Pi / 2));
            Dazu(st, new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.09f, Height = 0.06f, RadialSegments = 16, Rings = 1 }, Dunkel, new(quer, new(s * 0.27f, 0, 0)));
            Dazu(st, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.075f, RadialSegments = 12, Rings = 1 }, Leucht(Tuerkis), new(quer, new(s * 0.275f, 0, 0)));
            Dazu(st, new BoxMesh { Size = new(0.03f, 0.2f, 0.09f) }, Weiss, new(Basis.FromEuler(new(0, 0, -s * 0.45f)), new(s * 0.31f, 0.13f, -0.05f)));
        }
        Dazu(st, new BoxMesh { Size = new(0.07f, 0.014f, 0.02f) }, Leucht(Tuerkis), new(Basis.Identity, new(0, -0.05f, 0.25f)));
        Dazu(st, new CylinderMesh { TopRadius = 0.008f, BottomRadius = 0.008f, Height = 0.12f, RadialSegments = 5, Rings = 1 }, Dunkel, new(Basis.Identity, new(0, 0.28f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.026f, Height = 0.052f, RadialSegments = 8, Rings = 4 }, Leucht(Gelb), new(Basis.Identity, new(0, 0.35f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.005f, Height = 0.2f, RadialSegments = 12, Rings = 1 }, Leucht(Tuerkis.Darkened(0.35f)), new(Basis.Identity, new(0, -0.33f, 0)));
        return st.Commit();
    }

    /// <summary>Gelbe Stromzelle mit hellen Enden.</summary>
    public static ArrayMesh Zelle()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.14f, Height = 0.36f, RadialSegments = 10, Rings = 1 }, Leucht(Gelb), Transform3D.Identity);
        Dazu(st, new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.08f, Height = 0.5f, RadialSegments = 8, Rings = 1 }, Weiss, Transform3D.Identity);
        return st.Commit();
    }

    /// <summary>Pings Schild: Kuppel aus Dreiecken nach +Z, Eckenfarbe = Lage im Dreieck (fuer die Kanten).</summary>
    public static ArrayMesh Schild()
    {
        var st = Neu();
        const int ringe = 4;
        Vector3 Punkt(int ring, float platz)
        {
            var (hoch, um) = (ring * 0.28f, platz / Math.Max(1, ring * 6) * Mathf.Tau);
            return new Vector3(MathF.Cos(um) * MathF.Sin(hoch), MathF.Sin(um) * MathF.Sin(hoch), MathF.Cos(hoch)) * 0.95f;
        }
        void Dreieck(Vector3 a, Vector3 b, Vector3 c)
        {
            foreach (var (p, f) in new[] { (a, Colors.Red), (b, new Color(0, 1, 0)), (c, Colors.Blue) })
            {
                st.SetColor(f);
                st.SetNormal(p.Normalized());
                st.AddVertex(p);
            }
        }
        for (var ring = 1; ring <= ringe; ring++)
        {
            for (var seite = 0; seite < 6; seite++)
            {
                for (var i = 0; i < ring; i++)
                {
                    var (a, b) = (Punkt(ring, (seite * ring) + i), Punkt(ring, (seite * ring) + i + 1));
                    Dreieck(a, b, Punkt(ring - 1, (seite * (ring - 1)) + i));
                    if (i > 0)
                    {
                        Dreieck(a, Punkt(ring - 1, (seite * (ring - 1)) + i), Punkt(ring - 1, (seite * (ring - 1)) + i - 1));
                    }
                }
            }
        }
        return st.Commit();
    }

    private static SurfaceTool Neu()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        return st;
    }

    private static Color Leucht(Color c) => c with { A = 0 };

    private static void Dazu(SurfaceTool st, PrimitiveMesh netz, Color farbe, Transform3D lage)
    {
        var a = netz.GetMeshArrays();
        var (v, n, idx) = ((Vector3[])a[(int)Mesh.ArrayType.Vertex], (Vector3[])a[(int)Mesh.ArrayType.Normal], (int[])a[(int)Mesh.ArrayType.Index]);
        foreach (var i in idx)
        {
            st.SetColor(farbe);
            st.SetNormal((lage.Basis.Inverse().Transposed() * n[i]).Normalized());
            st.AddVertex(lage * v[i]);
        }
    }
}
