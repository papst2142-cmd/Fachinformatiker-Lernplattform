using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Weisung ARK-89: bewegliche Dinge der vierten und fuenften Welt, je ein Netz mit Eckenfarben fuer den Shader <c>form</c> (Alpha 0 = leuchtet).</summary>
internal static partial class Formen
{
    private static readonly Basis Flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));

    /// <summary>Rundstab zwischen zwei Punkten.</summary>
    private static void Rund(SurfaceTool st, Vector3 a, Vector3 b, float unten, float oben, Color farbe, int seiten = 10)
    {
        var y = (b - a).Normalized();
        var x = Math.Abs(y.Y) > 0.99f ? Vector3.Right : y.Cross(Vector3.Up).Normalized();
        Dazu(st, new CylinderMesh { TopRadius = oben, BottomRadius = unten, Height = (b - a).Length(), RadialSegments = seiten, Rings = 1 }, farbe, new(new Basis(x, y, x.Cross(y)), (a + b) / 2));
    }

    /// <summary>Wartungswagen auf Schienen, Ursprung = Mitte der Ladeflaeche; vorn (rechts) eine Lampe, hinten an der Seite eine Bordwand.</summary>
    public static ArrayMesh Wagen(float breit)
    {
        var st = Neu();
        var h = breit / 2;
        Kasten(st, Gelb.Darkened(0.12f), new(0, -0.21f, 0), new(breit, 0.42f, 2.6f));
        Kasten(st, new("8a93a8"), new(0, -0.02f, 0), new(breit - 0.2f, 0.05f, 2.4f));
        var streifen = (int)(breit / 0.57f);
        for (var i = 0; i < streifen; i++)
        {
            Dazu(st, new BoxMesh { Size = new(0.2f, 0.4f, 0.02f) }, Dunkel, new(Basis.FromEuler(new(0, 0, Mathf.DegToRad(-30))), new(((i + 0.5f) * (breit - 0.4f) / streifen) - h + 0.2f, -0.21f, 1.31f)));
        }
        Kasten(st, Gelb.Darkened(0.25f), new(0, 0.45f, -1.22f), new(breit, 0.9f, 0.14f));
        Kasten(st, Gelb.Darkened(0.4f), new(0, 0.92f, -1.22f), new(breit + 0.06f, 0.08f, 0.22f));
        Dazu(st, new SphereMesh { Radius = 0.2f, Height = 0.4f, RadialSegments = 12, Rings = 6 }, Leucht(new("fff0c0")), new(Basis.Identity, new(h, -0.2f, 0.7f)));
        foreach (var x in new[] { -0.33f, -0.14f, 0.14f, 0.33f })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.3f, Height = 0.2f, RadialSegments = 14, Rings = 1 }, Dunkel, new(Flach, new(x * breit, -0.55f, 1.05f)));
            Dazu(st, new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.14f, Height = 0.06f, RadialSegments = 10, Rings = 1 }, new("aab6d2"), new(Flach, new(x * breit, -0.55f, 1.18f)));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Hoehe eines Pakets.</summary>
    public const float PaketHoch = Umriss.PaketUnten;

    /// <summary>Paket im Datenstrom, Ursprung = Mitte der Oberkante; vorn ein leuchtender Briefumschlag. Rot = zerfaellt, sobald man darauf steht.</summary>
    public static ArrayMesh Paket(float breit, Color farbe)
    {
        var st = Neu();
        var (h, licht) = (breit / 2, Leucht(farbe));
        Kasten(st, farbe.Darkened(0.45f), new(0, -PaketHoch / 2, 0), new(breit, PaketHoch, 2.2f));
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(st, licht, new(0, (-PaketHoch / 2) + (s * ((PaketHoch / 2) - 0.05f)), 1.12f), new(breit, 0.09f, 0.06f));
            Kasten(st, licht, new(s * (h - 0.05f), -PaketHoch / 2, 1.12f), new(0.09f, PaketHoch, 0.06f));
            Rund(st, new(s * (h - 0.1f), -0.12f, 1.13f), new(0, -PaketHoch * 0.58f, 1.13f), 0.045f, 0.045f, licht, 6);
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Block aus einer Eins (fest, orange) oder Null (durchsichtig, blau), 2,2 m breit, Ursprung = Mitte der Oberkante. Fuer den Shader <c>glas</c> steht im Alpha der Null die Deckkraft.</summary>
    public static ArrayMesh Bit(bool eins)
    {
        var st = Neu();
        const float d = Umriss.BitDick, b = 2.2f;
        var rand = eins ? Leucht(new("ffb040")) : new Color(0.3f, 0.9f, 1, 0.7f);
        if (eins)
        {
            Kasten(st, new("c8621c"), new(0, -d / 2, 0), new(b, d, 2.2f));
        }
        else
        {
            // nur Vorderseite und Oberseite: durchsichtig, ohne dass sich Flaechen dahinter aufsummieren
            Kasten(st, new Color(0.1f, 0.6f, 0.85f, 0.2f), new(0, -d / 2, 1.05f), new(b, d, 0.02f));
            Kasten(st, new Color(0.1f, 0.6f, 0.85f, 0.14f), new(0, -0.02f, 0), new(b, 0.02f, 2.1f));
        }
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(st, rand, new(0, (-d / 2) + (s * ((d / 2) - 0.05f)), 1.1f), new(b, 0.1f, 0.08f));
            Kasten(st, rand, new(s * ((b / 2) - 0.05f), -d / 2, 1.1f), new(0.1f, d - 0.2f, 0.08f));
        }
        if (eins)
        {
            Kasten(st, Leucht(new("fff0c8")), new(0.03f, -d / 2, 1.13f), new(0.11f, 0.68f, 0.06f));
            Dazu(st, new BoxMesh { Size = new(0.1f, 0.26f, 0.06f) }, Leucht(new("fff0c8")), new(Basis.FromEuler(new(0, 0, Mathf.DegToRad(-45))), new(-0.07f, (-d / 2) + 0.24f, 1.13f)));
        }
        else
        {
            Dazu(st, new TorusMesh { InnerRadius = 0.24f, OuterRadius = 0.34f, Rings = 20, RingSegments = 4 }, rand, new(Basis.FromScale(new(0.68f, 1, 0.3f)) * Flach, new(0, -d / 2, 1.1f)));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    public const float MeteoritHalb = 0.8f;

    /// <summary>Gesteinsbrocken mit gluehenden Kanten unten links (dorthin faellt er), Halbmesser etwa <see cref="MeteoritHalb"/>.</summary>
    public static ArrayMesh Meteorit()
    {
        var st = Neu();
        const int n = 9, k = 6;
        Vector3 P(int i, int j)
        {
            i %= n;
            var (a, b) = (i * Mathf.Tau / n, (j * Mathf.Pi / k) - (Mathf.Pi / 2));
            var w = j is 0 or k ? 0.5f : MathF.Abs(MathF.Sin((i * 17.1f) + (j * 9.7f)) * 43.7f) % 1;
            return new Vector3(MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)) * MeteoritHalb * (0.78f + (0.34f * w));
        }
        void Dreieck(Vector3 a, Vector3 b, Vector3 c)
        {
            var (mitte, nor) = ((a + b + c) / 3, (c - a).Cross(b - a).Normalized());
            if (nor.Dot(mitte) < 0)
            {
                (b, c, nor) = (c, b, -nor);
            }
            var heiss = mitte.Normalized().Dot(new Vector3(-0.45f, -0.89f, 0)) > 0.55f;
            foreach (var p in new[] { a, b, c })
            {
                st.SetColor(heiss ? Leucht(new("ff7a28")) : new("5a4a44"));
                st.SetNormal(nor);
                st.AddVertex(p);
            }
        }
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < k; j++)
            {
                if (j > 0)
                {
                    Dreieck(P(i, j), P(i + 1, j), P(i + 1, j + 1));
                }
                if (j < k - 1 || j == 0)
                {
                    Dreieck(P(i, j), P(i + 1, j + 1), P(i, j + 1));
                }
            }
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Tor, das zwei Bodenschalter zugleich braucht: Gussstahl mit einem blauen und einem roten Licht (Figur und Kopie).</summary>
    public static ArrayMesh Schleusentor(float breit, float hoch)
    {
        var st = Neu();
        Color guss = new("463f4c");
        Kasten(st, guss, new(0, hoch / 2, -0.1f), new(breit, hoch, 2.8f));
        foreach (var y in new[] { 0.25f, hoch * 0.5f, hoch - 0.25f })
        {
            Kasten(st, guss.Lightened(0.18f), new(0, y, -0.1f), new(breit + 0.2f, 0.5f, 2.95f));
        }
        for (var i = 0; i < 4; i++)
        {
            Dazu(st, new BoxMesh { Size = new(0.1f, 0.48f, 0.02f) }, Gelb, new(Basis.FromEuler(new(0, 0, Mathf.DegToRad(-30))), new((i - 1.5f) * breit * 0.24f, hoch * 0.5f, 1.39f)));
        }
        Kasten(st, Leucht(new("38d8f0")), new(0, hoch * 0.8f, 1.32f), new(breit * 0.6f, 0.6f, 0.06f));
        Kasten(st, Leucht(new("ff4070")), new(0, hoch * 0.66f, 1.32f), new(breit * 0.6f, 0.6f, 0.06f));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Hand des großen Greifarms, Ursprung = Mitte der Unterkante (Fingerspitzen), oben eine flache Platte wie bei der Hand von NULL. Das Auge ist ein eigenes Netz.</summary>
    public static ArrayMesh GreiferHand(float halb, float hoch)
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = halb, BottomRadius = halb * 0.85f, Height = 0.3f, RadialSegments = 18, Rings = 1 }, new("98a5bc"), new(Basis.Identity, new(0, hoch - 0.15f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = halb + 0.02f, BottomRadius = halb + 0.02f, Height = 0.1f, RadialSegments = 18, Rings = 1 }, Gelb, new(Basis.Identity, new(0, hoch - 0.14f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.72f, Height = 1.3f, RadialSegments = 18, Rings = 9 }, new("98a5bc"), new(Basis.Identity, new(0, hoch - 0.8f, 0)));
        for (var i = 0; i < 3; i++)
        {
            var w = (i * Mathf.Tau / 3) + (Mathf.Pi / 2);
            var weg = new Vector3(MathF.Cos(w), 0, -MathF.Sin(w));
            var (a, b, c) = ((weg * 0.5f) + new Vector3(0, hoch - 0.9f, 0), (weg * 0.92f) + new Vector3(0, 0.85f, 0), (weg * 0.42f) + new Vector3(0, 0, 0));
            Rund(st, a, b, 0.2f, 0.17f, new("5a6684"));
            Dazu(st, new SphereMesh { Radius = 0.25f, Height = 0.5f, RadialSegments = 12, Rings = 6 }, Gelb, new(Basis.Identity, b));
            Rund(st, c, b, 0.04f, 0.2f, new("aab6d2"));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Auge in der Hand des Greifarms, Blick nach +Z.</summary>
    public static ArrayMesh GreiferAuge()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.44f, BottomRadius = 0.5f, Height = 0.24f, RadialSegments = 20, Rings = 1 }, Dunkel, new(Flach, new(0, 0, 0.6f)));
        Dazu(st, new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 16, Rings = 8 }, Leucht(new("ff3a24")), new(Basis.Identity, new(0, 0, 0.62f)));
        Dazu(st, new SphereMesh { Radius = 0.1f, Height = 0.2f, RadialSegments = 10, Rings = 5 }, Leucht(new("ffe0c0")), new(Basis.Identity, new(0, 0.04f, 0.88f)));
        return ArkadeFesthalten.Halten(st.Commit());
    }
}
