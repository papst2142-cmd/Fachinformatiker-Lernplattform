using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Einfache eigene Formen (Ping, Stromzelle, Schild) als je ein Netz mit Eckenfarben.</summary>
internal static partial class Formen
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
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>
    /// Sammelstuecke (Plan JR-16), 1,3 m breit, Bildschirm nach +Z, Mitte im Ursprung. Geschichte: eckig, dunkles Gehaeuse, tuerkiser Rahmen,
    /// Kopfleiste und vier Textzeilen. Wissen: runde Ecken, helle Schale, gelber Rahmen, Gluehbirne mit Strahlen. Die Rahmen liegen als
    /// vier Leisten vor der Kante, damit sie aus jedem Blickwinkel zu sehen sind (Bildfund Chat zu JR-16: links fehlte der Rand).
    /// </summary>
    public static ArrayMesh Tablet(bool wissen)
    {
        var st = Neu();
        var (b, h, d, rand) = (1.3f, 0.91f, 0.08f, 0.035f);
        var rahmen = Leucht(wissen ? new Color("ffd84a") : Tuerkis);
        if (wissen)
        {
            var schale = new Color("e9e2d2");
            var r = 0.16f;
            Kasten(st, schale, Vector3.Zero, new(b - (2 * r), h, d));
            Kasten(st, schale, Vector3.Zero, new(b, h - (2 * r), d));
            var quer = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
            foreach (var sx in new[] { -1, 1 })
            {
                foreach (var sy in new[] { -1, 1 })
                {
                    var mitte = new Vector3(sx * ((b / 2) - r), sy * ((h / 2) - r), 0);
                    Dazu(st, new CylinderMesh { TopRadius = r, BottomRadius = r, Height = d, RadialSegments = 12, Rings = 0 }, schale, new(quer, mitte));
                    // Rahmen um die Ecke: ein flacher Ring vorn
                    Dazu(st, new CylinderMesh { TopRadius = r + 0.002f, BottomRadius = r + 0.002f, Height = 0.012f, RadialSegments = 12, Rings = 0 }, rahmen, new(quer, mitte + new Vector3(0, 0, d / 2)));
                    Dazu(st, new CylinderMesh { TopRadius = r - rand, BottomRadius = r - rand, Height = 0.016f, RadialSegments = 12, Rings = 0 }, schale, new(quer, mitte + new Vector3(0, 0, d / 2)));
                }
            }
            Leisten(st, rahmen, b, h, d, rand, r);
            Kasten(st, new("161c30"), new(0, 0, (d / 2) + 0.006f), new(b - 0.24f, h - 0.24f, 0.01f));
            var birne = new Vector3(0, 0.06f, (d / 2) + 0.012f);
            Dazu(st, new SphereMesh { Radius = 0.17f, Height = 0.34f, RadialSegments = 16, Rings = 8 }, Leucht(new("ffd84a")), new(Basis.FromScale(new(1, 1, 0.2f)), birne));
            Kasten(st, Leucht(new("c9c2b2")), birne + new Vector3(0, -0.23f, 0), new(0.13f, 0.11f, 0.02f));
            Kasten(st, new("8a8478"), birne + new Vector3(0, -0.3f, 0), new(0.09f, 0.04f, 0.02f));
            foreach (var w in new[] { -60, -30, 0, 30, 60 })
            {
                var dreh = Basis.FromEuler(new(0, 0, Mathf.DegToRad(w)));
                Dazu(st, new BoxMesh { Size = new(0.032f, 0.09f, 0.01f) }, Leucht(new("ffd84a")), new(dreh, birne + (dreh * new Vector3(0, 0.27f, 0))));
            }
        }
        else
        {
            Kasten(st, new("2a3040"), Vector3.Zero, new(b, h, d));
            Leisten(st, rahmen, b, h, d, rand, 0);
            Kasten(st, Leucht(new("0b2a2c")), new(0, 0, (d / 2) + 0.006f), new(b - 0.18f, h - 0.18f, 0.01f));
            Kasten(st, Leucht(Tuerkis), new(0, 0.31f, (d / 2) + 0.012f), new(b - 0.18f, 0.1f, 0.01f));
            var laengen = new[] { 0.94f, 0.83f, 0.91f, 0.55f };
            for (var i = 0; i < laengen.Length; i++)
            {
                Kasten(st, Leucht(new("bff7f1")), new(-0.47f + (laengen[i] / 2), 0.14f - (i * 0.12f), (d / 2) + 0.012f), new(laengen[i], 0.045f, 0.01f));
            }
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Vier leuchtende Leisten vorn auf der Kante, bei runden Ecken nur die geraden Stuecke.</summary>
    private static void Leisten(SurfaceTool st, Color farbe, float b, float h, float d, float rand, float ecke)
    {
        var z = (d / 2) + 0.004f;
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(st, farbe, new(0, s * ((h / 2) - (rand / 2)), z), new(b - (2 * ecke), rand, 0.012f));
            Kasten(st, farbe, new(s * ((b / 2) - (rand / 2)), 0, z), new(rand, h - (2 * ecke), 0.012f));
        }
    }

    /// <summary>Gelbe Stromzelle mit hellen Enden.</summary>
    public static ArrayMesh Zelle()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.14f, Height = 0.36f, RadialSegments = 10, Rings = 1 }, Leucht(Gelb), Transform3D.Identity);
        Dazu(st, new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.08f, Height = 0.5f, RadialSegments = 8, Rings = 1 }, Weiss, Transform3D.Identity);
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Schalter auf dem Ruecken des Riesenkrabblers, Ursprung unten: orange, solange er noch Treffer braucht.</summary>
    public static ArrayMesh Knopf()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.5f, Height = 0.16f, RadialSegments = 16, Rings = 1 }, Dunkel, new(Basis.Identity, new(0, 0.08f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.34f, Height = 0.26f, RadialSegments = 16, Rings = 1 }, Leucht(Orange), new(Basis.Identity, new(0, 0.24f, 0)));
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Kanzel des Wachkolosses, Ursprung = Mitte der Oberkante, vorn = +Z: gepanzerte Kabine mit gluehendem Sehschlitz und Kanone.</summary>
    public static ArrayMesh KolossKanzel()
    {
        var st = Neu();
        var (panzer, kante) = (new Color("5b5560"), new Color("8f8894"));
        Kasten(st, panzer, new(0, -1.15f, -0.1f), new(2.5f, 1.5f, 2.4f));
        Kasten(st, panzer.Darkened(0.25f), new(0, -2, -0.1f), new(1.9f, 0.45f, 1.9f));
        Kasten(st, kante, new(0, -0.32f, -0.1f), new(2.7f, 0.24f, 2.6f));
        // Dach mit Warnring: hier muss man treffen
        Dazu(st, new CylinderMesh { TopRadius = 0.85f, BottomRadius = 1, Height = 0.2f, RadialSegments = 18, Rings = 1 }, Gelb, new(Basis.Identity, new(0, -0.12f, -0.1f)));
        Dazu(st, new CylinderMesh { TopRadius = 0.66f, BottomRadius = 0.66f, Height = 0.05f, RadialSegments = 18, Rings = 1 }, Dunkel, new(Basis.Identity, new(0, -0.01f, -0.1f)));
        // schraege Stirn mit Sehschlitz
        Dazu(st, new BoxMesh { Size = new(2.2f, 1.1f, 0.3f) }, kante.Darkened(0.2f), new(Basis.FromEuler(new(-0.35f, 0, 0)), new(0, -0.95f, 1.15f)));
        Dazu(st, new BoxMesh { Size = new(1.7f, 0.2f, 0.12f) }, Leucht(Orange), new(Basis.FromEuler(new(-0.35f, 0, 0)), new(0, -0.8f, 1.34f)));
        var vor = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        Dazu(st, new CylinderMesh { TopRadius = 0.26f, BottomRadius = 0.36f, Height = 0.9f, RadialSegments = 14, Rings = 1 }, Dunkel, new(vor, new(0, -1.7f, 1.35f)));
        Dazu(st, new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.18f, Height = 0.05f, RadialSegments = 12, Rings = 1 }, Leucht(Orange), new(vor, new(0, -1.7f, 1.81f)));
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(st, kante.Darkened(0.1f), new(s * 1.35f, -1.2f, -0.2f), new(0.3f, 1.1f, 1.6f));
            for (var i = 0; i < 3; i++)
            {
                Dazu(st, new BoxMesh { Size = new(0.05f, 0.9f, 0.22f) }, Gelb.Darkened(0.1f), new(Basis.FromEuler(new(0.5f, 0, 0)), new(s * 1.52f, -1.2f, -0.7f + (i * 0.5f))));
            }
            // Auspuff
            Dazu(st, new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.13f, Height = 0.9f, RadialSegments = 10, Rings = 1 }, Dunkel, new(Basis.Identity, new(s * 0.8f, -0.25f, -1.3f)));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Ein Glied eines Beins oder Arms, einen Meter lang entlang y, Ursprung in der Mitte; wird auf seine Laenge gestreckt.</summary>
    public static ArrayMesh Glied()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.2f, Height = 1, RadialSegments = 10, Rings = 1, CapTop = false, CapBottom = false }, new("4a4552"), Transform3D.Identity);
        Kasten(st, new("8f8894"), new(0, 0.05f, 0.12f), new(0.26f, 0.62f, 0.3f));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Kugelgelenk mit leuchtendem Ring.</summary>
    public static ArrayMesh Gelenk()
    {
        var st = Neu();
        Dazu(st, new SphereMesh { Radius = 0.34f, Height = 0.68f, RadialSegments = 14, Rings = 7 }, new("9a93a2"), Transform3D.Identity);
        Dazu(st, new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.2f, Height = 0.72f, RadialSegments = 12, Rings = 1 }, Leucht(Orange.Darkened(0.2f)), new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), Vector3.Zero));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Fuß des Wachkolosses, Ursprung = Mitte der Sohle.</summary>
    public static ArrayMesh Fuss()
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.62f, Height = 0.34f, RadialSegments = 8, Rings = 1 }, new("5b5560"), new(Basis.Identity, new(0, 0.17f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.64f, BottomRadius = 0.64f, Height = 0.1f, RadialSegments = 8, Rings = 1 }, Gelb, new(Basis.Identity, new(0, 0.05f, 0)));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Der Ring von NULL aus vierzehn Bloecken, Ursprung in der Mitte, vorn = +Z; an drei Stellen sitzen Fassungen fuer die Sicherungen.</summary>
    public static ArrayMesh NullRing(float radius, bool gut)
    {
        var st = Neu();
        const int bloecke = 14;
        for (var i = 0; i < bloecke; i++)
        {
            var w = ((i + 0.5f) * Mathf.Tau / bloecke) + (Mathf.Pi / 2);
            var dreh = Basis.FromEuler(new(0, 0, w));
            Transform3D Lage(float r, float quer, float z) => new(dreh, (dreh * new Vector3(r, quer, 0)) + new Vector3(0, 0, z));
            var lang = radius * Mathf.Tau / bloecke;
            Dazu(st, new BoxMesh { Size = new(1, lang * 0.93f, 1.1f) }, new("454052"), Lage(radius, 0, 0));
            Dazu(st, new BoxMesh { Size = new(0.62f, lang * 0.6f, 0.12f) }, new("2a2632"), Lage(radius - 0.08f, 0, 0.56f));
            Dazu(st, new BoxMesh { Size = new(0.12f, lang * 0.72f, 0.1f) }, Leucht(gut ? Tuerkis : new("ff4a24")), Lage(radius + 0.36f, 0, 0.56f));
            Dazu(st, new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 0.1f, RadialSegments = 8, Rings = 1 }, new("d8d2e0"), new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), (dreh * new Vector3(radius - 0.36f, lang * 0.36f, 0)) + new Vector3(0, 0, 0.58f)));
        }
        // Kabel vom Ring zum Auge
        for (var i = 0; i < 6; i++)
        {
            var w = (i * Mathf.Tau / 6) + 0.4f;
            Vector3 P(float r, float um) => new(MathF.Cos(w + um) * r, MathF.Sin(w + um) * r, -0.1f);
            Vector3[] punkte = [P(radius - 0.4f, 0), P(radius * 0.62f, 0.28f), P(radius * 0.4f, 0.1f), P(0.7f, 0.02f)];
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (punkte[k], punkte[k + 1]);
                var y = (b - a).Normalized();
                var x = y.Cross(Vector3.Back).Normalized();
                Dazu(st, new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.1f, Height = (b - a).Length() + 0.08f, RadialSegments = 7, Rings = 1, CapTop = false, CapBottom = false }, new("17141e"), new(new Basis(x, y, x.Cross(y)), (a + b) / 2));
            }
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Das Auge von NULL, Blick nach +Z: ein leuchtender Strich im Ring; nach dem Neustart tuerkis statt rot.</summary>
    public static ArrayMesh NullAuge(bool gut)
    {
        var st = Neu();
        var (vor, licht) = (Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), gut ? Tuerkis : new Color("ff4a24"));
        Dazu(st, new SphereMesh { Radius = 1, Height = 2, RadialSegments = 26, Rings = 14 }, new("17141e"), Transform3D.Identity);
        Dazu(st, new TorusMesh { InnerRadius = 0.62f, OuterRadius = 0.76f, Rings = 26, RingSegments = 6 }, Leucht(gut ? new Color("c8fff6") : new Color("ffd2c8")), new(vor, new(0, 0, 0.72f)));
        Dazu(st, new CylinderMesh { TopRadius = 0.64f, BottomRadius = 0.64f, Height = 0.3f, RadialSegments = 24, Rings = 1 }, new("08070c"), new(vor, new(0, 0, 0.86f)));
        Dazu(st, new CapsuleMesh { Radius = 0.15f, Height = 0.84f, RadialSegments = 12, Rings = 3 }, Leucht(licht), new(Basis.FromScale(new(1, 1, 0.4f)), new(0, 0, 1.01f)));
        Dazu(st, new CapsuleMesh { Radius = 0.06f, Height = 0.6f, RadialSegments = 8, Rings = 2 }, Leucht(Colors.White), new(Basis.FromScale(new(1, 1, 0.4f)), new(0, 0, 1.06f)));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Greifhand von NULL, Ursprung = Mitte der Unterkante; oben eine flache Platte, auf der man stehen kann.</summary>
    public static ArrayMesh NullHand(float halb, float hoch, bool gut)
    {
        var st = Neu();
        Dazu(st, new CylinderMesh { TopRadius = halb, BottomRadius = halb * 0.8f, Height = 0.3f, RadialSegments = 16, Rings = 1 }, new("8f8894"), new(Basis.Identity, new(0, hoch - 0.15f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = halb + 0.02f, BottomRadius = halb + 0.02f, Height = 0.08f, RadialSegments = 16, Rings = 1 }, Leucht(Tuerkis), new(Basis.Identity, new(0, hoch - 0.12f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.62f, Height = 1.24f, RadialSegments = 16, Rings = 8 }, new("26222e"), new(Basis.Identity, new(0, hoch - 0.85f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.24f, Height = 0.48f, RadialSegments = 10, Rings = 5 }, Leucht(gut ? Tuerkis : new("ff4a24")), new(Basis.Identity, new(0, hoch - 1.25f, 0.42f)));
        for (var i = 0; i < 4; i++)
        {
            var w = (i * Mathf.Pi / 2) + (Mathf.Pi / 4);
            var weg = new Vector3(MathF.Cos(w), 0, MathF.Sin(w));
            var (a, b) = ((weg * 0.62f) + new Vector3(0, 1.1f, 0), (weg * 0.34f));
            var y = (a - b).Normalized();
            var x = y.Cross(Vector3.Back).Normalized();
            Dazu(st, new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.02f, Height = (a - b).Length(), RadialSegments = 6, Rings = 1 }, new("3a3442"), new(new Basis(x, y, x.Cross(y)), (a + b) / 2));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Sicherung von NULL mit Halter zum Ring dahinter: offen, mit Griff zum Herausziehen oder unter einer Haube, die ein Stampfer zerbricht.</summary>
    public static ArrayMesh NullSicherung(bool an, string weg)
    {
        var st = Neu();
        var vor = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        Kasten(st, Dunkel, new(0, -0.1f, -0.95f), new(0.5f, 0.5f, 1.6f));
        Dazu(st, new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.3f, RadialSegments = 18, Rings = 1 }, new("c9c3d2"), new(vor, new(0, 0, -0.2f)));
        if (!an)
        {
            // leere Fassung
            Dazu(st, new CylinderMesh { TopRadius = 0.33f, BottomRadius = 0.33f, Height = 0.06f, RadialSegments = 16, Rings = 1 }, Leucht(Tuerkis), new(vor, new(0, 0, -0.03f)));
            return ArkadeFesthalten.Halten(st.Commit());
        }
        Dazu(st, new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.2f, Height = 0.62f, RadialSegments = 14, Rings = 1 }, Leucht(Gelb), new(Basis.Identity, new(0, 0, 0.12f)));
        foreach (var s in new[] { -1, 1 })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.28f, Height = 0.14f, RadialSegments = 14, Rings = 1 }, new("5d709c"), new(Basis.Identity, new(0, s * 0.34f, 0.12f)));
        }
        if (weg == "ziehen")
        {
            // breiter Griff nach vorn
            Dazu(st, new TorusMesh { InnerRadius = 0.32f, OuterRadius = 0.46f, Rings = 16, RingSegments = 6 }, Leucht(Tuerkis), new(vor, new(0, 0, 0.42f)));
        }
        else if (weg == "stampfen")
        {
            // gelbe Haube mit Druckplatte
            Dazu(st, new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.72f, Height = 0.16f, RadialSegments = 18, Rings = 1 }, Leucht(Gelb.Darkened(0.2f)), new(Basis.Identity, new(0, 0.46f, 0.1f)));
            for (var i = 0; i < 6; i++)
            {
                var w = i * Mathf.Tau / 6;
                Kasten(st, Dunkel, new(0.58f * MathF.Cos(w), 0.02f, 0.1f + (0.58f * MathF.Sin(w))), new(0.08f, 0.8f, 0.08f));
            }
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Ein Truemmerstueck (Farbe je Stueck).</summary>
    public static ArrayMesh Brocken()
    {
        var st = Neu();
        Kasten(st, Colors.White, Vector3.Zero, new(0.26f, 0.2f, 0.24f));
        return ArkadeFesthalten.Halten(st.Commit());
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
        return ArkadeFesthalten.Halten(st.Commit());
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
        var (v, n, idx) = (a.Hole<Vector3[]>(Mesh.ArrayType.Vertex), a.Hole<Vector3[]>(Mesh.ArrayType.Normal), a.Hole<int[]>(Mesh.ArrayType.Index));
        foreach (var i in idx)
        {
            st.SetColor(farbe);
            st.SetNormal((lage.Basis.Inverse().Transposed() * n[i]).Normalized());
            st.AddVertex(lage * v[i]);
        }
    }
}
