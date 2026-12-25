using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Einfache eigene Formen (Ping, Stromzelle, Schild) als je ein Netz mit Eckenfarben.</summary>
internal static class Formen
{
    private static readonly Color Weiss = new("e6ebf2"), Dunkel = new("1c2740"), Tuerkis = new("25e0cf"), Gelb = new("ffb300"), Orange = new("ff6a1a");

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

    /// <summary>Tor zwischen zwei Haelften eines Balkens, Ursprung unten in der Mitte; orange Lampen = Sicherungen halten es zu, sonst (Schott) ohne.</summary>
    public static ArrayMesh Tor(float breit, float hoch, bool gesperrt = true)
    {
        var st = Neu();
        Kasten(st, new("2a3654"), new(0, hoch / 2, 0), new(breit, hoch, 1.6f));
        for (var i = 0; i < 4; i++)
        {
            var y = hoch * (i + 0.5f) / 4;
            Kasten(st, new("465a86"), new(0, y, 0.82f), new(breit * 0.86f, hoch * 0.2f, 0.06f));
            Kasten(st, gesperrt ? Leucht(Orange) : new Color("d8dfec"), new(0, y, 0.86f), new(breit * 0.7f, 0.16f, 0.04f));
        }
        return st.Commit();
    }

    /// <summary>Morsches Mauerwerk aus versetzten Bloecken, dazwischen schimmert es gelb durch. Ursprung unten in der Mitte.</summary>
    public static ArrayMesh Morsch(float breit, float hoch, float tief)
    {
        var st = Neu();
        Kasten(st, Leucht(Gelb.Darkened(0.35f)), new(0, hoch / 2, 0), new(breit * 0.96f, hoch * 0.96f, tief * 0.94f));
        var (spalten, zeilen) = (Math.Max(2, (int)MathF.Round(breit / 0.6f)), Math.Max(1, (int)MathF.Round(hoch / 0.45f)));
        var (b, h) = (breit / spalten, hoch / zeilen);
        for (var z = 0; z < zeilen; z++)
        {
            for (var s = 0; s < spalten; s++)
            {
                // fest gewuerfelt aus der Nummer: jedes Mal dieselbe Wand
                var w = MathF.Abs(MathF.Sin((z * 12.9f) + (s * 78.2f)) * 43.7f) % 1;
                Kasten(st, new Color("8a7f76").Darkened(0.35f * w), new(((s + 0.5f) * b) - (breit / 2), (z + 0.5f) * h, 0), new(b * (0.95f - (0.12f * w)), h * (0.8f + (0.13f * w)), tief * (1 + (0.12f * w))));
            }
        }
        return st.Commit();
    }

    /// <summary>Sicherung eines Tors, Ursprung in der Mitte: orange unter Strom, tuerkis ausgeschaltet.</summary>
    public static ArrayMesh Sicherung(bool an)
    {
        var st = Neu();
        var kern = an ? Orange : Tuerkis;
        foreach (var s in new[] { -1, 1 })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.27f, BottomRadius = 0.27f, Height = 0.16f, RadialSegments = 16, Rings = 1 }, new("5d709c"), new(Basis.Identity, new(0, s * 0.37f, 0)));
            Kasten(st, Dunkel, new(s * 0.22f, 0, -0.1f), new(0.06f, 0.62f, 0.1f));
        }
        Dazu(st, new CylinderMesh { TopRadius = 0.17f, BottomRadius = 0.17f, Height = 0.6f, RadialSegments = 14, Rings = 1 }, Leucht(kern), Transform3D.Identity);
        // Arm zum Balken dahinter
        Kasten(st, Dunkel, new(0.3f, 0.37f, -0.1f), new(0.5f, 0.1f, 0.14f));
        Kasten(st, Dunkel, new(0.3f, -0.37f, -0.1f), new(0.5f, 0.1f, 0.14f));
        return st.Commit();
    }

    /// <summary>Stempel einer Presse, Ursprung = Mitte der Unterkante; gelb und dunkel gestreift.</summary>
    public static ArrayMesh Presse(float breit, float hoch)
    {
        var st = Neu();
        Kasten(st, new("6b7386"), new(0, 0.45f, 0), new(breit, 0.9f, 2.6f));
        const int streifen = 6;
        for (var i = 0; i < streifen; i++)
        {
            Kasten(st, i % 2 == 0 ? new Color("e0a818") : Dunkel, new(((i + 0.5f) * breit / streifen) - (breit / 2), 0.2f, 1.31f), new(breit / streifen, 0.36f, 0.04f));
        }
        Kasten(st, new("9aa3b5"), new(0, (hoch + 0.9f) / 2, 0), new(breit * 0.42f, hoch - 0.9f, 0.9f));
        return st.Commit();
    }

    /// <summary>Bewegliche Platte, Ursprung = Mitte der Oberkante.</summary>
    public static ArrayMesh Platte(float breit)
    {
        var st = Neu();
        Kasten(st, new("55658c"), new(0, -0.15f, 0), new(breit, 0.3f, 2.6f));
        Kasten(st, Leucht(Tuerkis), new(0, -0.08f, 1.32f), new(breit, 0.1f, 0.05f));
        foreach (var s in new[] { -1, 1 })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.18f, Height = 0.3f, RadialSegments = 12, Rings = 1 }, Dunkel, new(Basis.Identity, new(s * breit * 0.3f, -0.44f, 0)));
            Dazu(st, new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.05f, Height = 0.2f, RadialSegments = 12, Rings = 1 }, Leucht(Tuerkis), new(Basis.Identity, new(s * breit * 0.3f, -0.65f, 0)));
        }
        return st.Commit();
    }

    /// <summary>Container am Kran, Ursprung = Mitte der Oberkante; zwei Seile reichen weit nach oben aus dem Bild.</summary>
    public static ArrayMesh Container(float breit)
    {
        var st = Neu();
        const float hoch = 2.2f, tief = 2.4f;
        Kasten(st, new("b8862c"), new(0, -hoch / 2, 0), new(breit - 0.2f, hoch - 0.1f, tief));
        var rippen = (int)(breit / 0.5f);
        for (var i = 0; i < rippen; i++)
        {
            Kasten(st, new("8a6420"), new(((i + 0.5f) * (breit - 0.5f) / rippen) - ((breit - 0.5f) / 2), -hoch / 2, (tief / 2) + 0.03f), new(0.14f, hoch - 0.5f, 0.06f));
        }
        foreach (var y in new[] { -0.1f, -hoch + 0.1f })
        {
            Kasten(st, new("5e4416"), new(0, y, 0), new(breit, 0.2f, tief + 0.16f));
        }
        Kasten(st, Leucht(Tuerkis), new(0, -0.06f, (tief / 2) + 0.1f), new(breit, 0.09f, 0.04f));
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(st, new("5e4416"), new(s * (breit - 0.2f) / 2, -hoch / 2, 0), new(0.2f, hoch, tief + 0.16f));
            Kasten(st, Dunkel, new(s * breit * 0.4f, 12, -0.95f), new(0.07f, 24, 0.07f));
        }
        return st.Commit();
    }

    /// <summary>Schalter auf dem Ruecken des Riesenkrabblers, Ursprung unten: orange, solange er noch Treffer braucht.</summary>
    public static ArrayMesh Knopf()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.5f, Height = 0.16f, RadialSegments = 16, Rings = 1 }, Dunkel, new(Basis.Identity, new(0, 0.08f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.34f, Height = 0.26f, RadialSegments = 16, Rings = 1 }, Leucht(Orange), new(Basis.Identity, new(0, 0.24f, 0)));
        return st.Commit();
    }

    /// <summary>Klappe oben auf dem Riesenauge: Deckel aus Blech mit gluehendem Rand, Ursprung wie beim Schalter.</summary>
    public static ArrayMesh Klappe()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.78f, Height = 0.14f, RadialSegments = 18, Rings = 1 }, Leucht(Orange), new(Basis.Identity, new(0, 0.02f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.62f, Height = 0.62f, IsHemisphere = true, RadialSegments = 18, Rings = 5 }, new("8a93a8"), new(Basis.FromScale(new(1, 0.5f, 1)), new(0, 0.09f, 0)));
        for (var i = 0; i < 4; i++)
        {
            var w = (i * Mathf.Pi / 2) + 0.6f;
            Kasten(st, Dunkel, new(0.5f * MathF.Cos(w), 0.24f, 0.5f * MathF.Sin(w)), new(0.13f, 0.12f, 0.13f));
        }
        return st.Commit();
    }

    /// <summary>Ein Truemmerstueck (Farbe je Stueck).</summary>
    public static ArrayMesh Brocken()
    {
        var st = Neu();
        Kasten(st, Colors.White, Vector3.Zero, new(0.26f, 0.2f, 0.24f));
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

    private static void Kasten(SurfaceTool st, Color farbe, Vector3 ort, Vector3 groesse) => Dazu(st, new BoxMesh { Size = groesse }, farbe, new(Basis.Identity, ort));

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
