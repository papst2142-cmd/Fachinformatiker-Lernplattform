using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Weisung ARK-89: Orte der fuenften Welt, in den Gedanken von NULL. Alle beginnen mit <c>k_</c>.</summary>
internal sealed partial class Station
{
    public static bool Gedanken(string art) => art.StartsWith("k_", StringComparison.Ordinal);

    private void GedankenOrt(Ort o, float von, float bis)
    {
        switch (o.Art)
        {
            case "k_bits":
                Bitspeicher(o, von, bis);
                break;
            case "k_kopie":
                Spiegelsaal(o, von, bis);
                break;
            case "k_strom":
                Datenstrom(o, von, bis);
                break;
            case "k_mauer":
                Brandmauer(o, von, bis);
                break;
            case "k_kopf":
                Kopfstand(o, von, bis);
                break;
            case "k_schleife":
                Schleifenflur(o, von, bis);
                break;
            case "k_start":
                Geburtstag(o, von, bis);
                break;
        }
    }

    /// <summary>Waende voller Nullen und Einsen.</summary>
    private void Bitspeicher(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Rueckwand(o, von, bis, -7, 7, Tiefblau.Lightened(0.12f));
        foreach (var (x, breit, nr) in Felder(von, bis, 1.5f))
        {
            for (var r = 0; r < 8; r++)
            {
                var an = Wuerfel(x, r) > 0.5f;
                Ziffer(an ? 1 : 0, new(x, y + 0.8f + (r * 1.45f), -6.9f), 0.8f, (an ? Bernstein : Cyan).Darkened(0.62f + (0.28f * Wuerfel(r, x))));
            }
        }
    }

    /// <summary>Hohe Spiegel in Rahmen: hier laeuft die Kopie mit.</summary>
    private void Spiegelsaal(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Rueckwand(o, von, bis, -7, 7, new Color("3a2c58"));
        foreach (var (x, breit, nr) in Felder(von, bis, 5))
        {
            // hohe Spiegel in Rahmen
            Quader(new(x - 1.75f, y + 0.4f, -6.6f), new(x + 1.75f, y + 7, -6.3f), Gussstahl.Lightened(0.1f));
            Kasten(Glimmen, new Color("241d48"), new(x - 1.5f, y + 0.65f, -6.3f), new(x + 1.5f, y + 6.75f, -6.26f));
            foreach (var (dx, br) in new[] { (-0.7f, 0.5f), (0.1f, 0.2f) })
            {
                Form(new BoxMesh { Size = new(br, 5.4f, 0.03f) }, new(Basis.FromEuler(new(0, 0, Mathf.DegToRad(-14))), new(x + dx, y + 3.7f, -6.24f)), new("40366e"), Glimmen);
            }
            Kasten(Glimmen, Magenta, new(x - 1.8f, y + 7.1f, -6.5f), new(x + 1.8f, y + 7.2f, -6.25f));
            Roehre(new(x + 2.5f, y + 6, -6.2f), 0.3f, 14, false, Gussstahl);
        }
    }

    /// <summary>Rinnen aus Licht, darin fahren Pakete.</summary>
    private void Datenstrom(Ort o, float von, float bis)
    {
        var y = o.Boden;
        foreach (var (x, _, _) in Felder(von, bis, 14))
        {
            // Weiche: Ring, durch den die Pakete fahren
            Kreis(new(x, y + 7.6f, -4), 1.7f, 2.1f, Stahl, -1, 40);
            Kreis(new(x, y + 7.6f, -3.8f), 1.75f, 1.85f, Bernstein, Glimmen, 40);
        }
        Rueckwand(o, von, bis, -8, 7, new Color("1c3a50"));
        for (var r = 0; r < 5; r++)
        {
            // Datenbahnen: Rinnen mit Licht, darin Pakete
            var (h, z) = (y + 1.6f + (r * 2), -7 + (r % 2 * 1.6f));
            Quader(new(von, h - 0.42f, z - 0.4f), new(bis, h - 0.3f, z + 0.4f), Stahl.Darkened(0.4f));
            Kasten(Glimmen, (r % 2 == 0 ? Cyan : Magenta).Darkened(0.3f), new(von, h - 0.3f, z + 0.3f), new(bis, h - 0.24f, z + 0.42f));
            for (var x = von + (r * 1.1f); x < bis; x += 2.6f + (Wuerfel(r) * 1.5f))
            {
                Paket(new(x, h, z), 0.42f, Wuerfel(x, r) > 0.8f ? new("ff5a48") : r % 2 == 0 ? Cyan : Magenta);
            }
        }
    }

    /// <summary>Ziegel und Glut.</summary>
    private void Brandmauer(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Rueckwand(o, von, bis, -7, 7, new Color("4a2a24"));
        for (var x = von; x < bis; x += 1.7f)
        {
            for (var r = 0; r < 9; r++)
            {
                // Ziegel mit gluehenden Fugen
                var vx = x + (r % 2 * 0.85f);
                Quader(new(vx, y + (r * 0.95f), -6.9f), new(vx + 1.58f, y + (r * 0.95f) + 0.83f, -6.5f + (Wuerfel(vx, r) * 0.2f)), new Color("45211c").Darkened(Wuerfel(r, vx) * 0.35f));
            }
        }
        Kasten(Glimmen, new Color("ff6a1c").Darkened(0.55f), new(von, y, -6.85f), new(bis, y + 8.5f, -6.8f));
        Rohr(von, bis, y + 9.4f, -6, 0.4f, Gussstahl.Lightened(0.1f));
    }

    /// <summary>Buero, das auf dem Kopf steht: Tische an der Decke, Lampen am Boden.</summary>
    private void Kopfstand(Ort o, float von, float bis)
    {
        var y = o.Boden;
        // Buero, das auf dem Kopf steht: Boden oben mit Tischen, Lampen unten
        Rueckwand(o, von, bis, -6, 7, new Color("6a7ea4"));
        // der Teil der Decke hinter dem Weg; den vorderen, an dem man laeuft, geben die Regeln vor (Sperre „decke“ bei 7,2 m)
        Quader(new(von, y + 7.20f, -6), new(bis, y + 7.80f, -2), new("55658c"));
        Kasten(Glimmen, new Color("3a1c26"), new(von, y + 7.16f, -6), new(bis, y + 7.20f, -2));
        foreach (var (x, _, nr) in Felder(von, bis, 6))
        {
            void U(Vector3 a, Vector3 b, Color c, int s = -1) => Kasten(s, c, new(x + a.X, y + 7.16f - b.Y, a.Z), new(x + b.X, y + 7.16f - a.Y, b.Z));
            U(new(-1.5f, 1.0f, -5.2f), new(1.5f, 1.12f, -3.6f), Holzhell);
            foreach (var b in new[] { -1.4f, 1.28f })
            {
                U(new(b, 0, -5.1f), new(b + 0.12f, 1, -3.7f), Stahl);
            }
            U(new(-0.75f, 1.35f, -4.9f), new(0.75f, 2.25f, -4.8f), Dunkel);
            U(new(-0.68f, 1.42f, -4.8f), new(0.68f, 2.18f, -4.77f), nr % 2 == 0 ? Cyan.Darkened(0.4f) : Gruen, Glimmen);
            U(new(-0.1f, 1.12f, -4.9f), new(0.1f, 1.4f, -4.8f), Dunkel);
            U(new(0.95f, 1.12f, -4.4f), new(1.2f, 1.42f, -4.15f), nr % 2 == 0 ? Rot : Weiss);
            // Stuhl
            U(new(-0.45f, 0.55f, -3.2f), new(0.45f, 0.68f, -2.4f), Rot);
            U(new(-0.45f, 0.68f, -2.5f), new(0.45f, 1.5f, -2.4f), Rot);
            U(new(-0.05f, 0.1f, -2.85f), new(0.05f, 0.55f, -2.75f), Dunkel);
            U(new(-0.4f, 0, -2.86f), new(0.4f, 0.1f, -2.74f), Dunkel);
            // Topfpflanze haengt nach unten
            Roehre(new(x + 2.6f, y + 6.80f, -4.6f), 0.34f, 0.72f, true, Rost);
            var bl = new Blattwerk();
            for (var i = 0; i < 9; i++)
            {
                bl.Blatt(new(x + 2.6f, y + 6.40f, -4.5f), new(MathF.Sin((i - 4) * 0.33f) * 1.1f, -1.1f + (Math.Abs(i - 4) * 0.12f), 0.1f), 0.17f, -0.25f, 4);
            }
            Laubwerk(x + 2.6f, bl, nr % 2 == 0 ? Laub : Jung);
            // Bild verkehrt herum, Deckenlampe steht unten
            Quader(new(x - 2.9f, y + 3.6f, -5.95f), new(x - 1.5f, y + 5, -5.8f), Holz);
            Kasten(Glimmen, new Color("7ab0d8"), new(x - 2.8f, y + 3.7f, -5.8f), new(x - 1.6f, y + 4.9f, -5.78f));
            var berg = new Blattwerk();
            berg.Dreieck(new(x - 2.8f, y + 4.9f, -5.76f), new(x - 1.6f, y + 4.9f, -5.76f), new(x - 2.2f, y + 4.1f, -5.76f));
            Laubwerk(x - 2.2f, berg, Laub, Glimmen);
            Roehre(new(x, y + 0.5f, -4.4f), 0.04f, 1, false, Dunkel);
            Form(new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.6f, Height = 0.42f, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.FromEuler(new(Mathf.Pi, 0, 0)), new(x, y + 1.15f, -4.4f)), Gelb);
            Form(new SphereMesh { Radius = 0.2f, Height = 0.4f, RadialSegments = 14, Rings = 7 }, new(Basis.Identity, new(x, y + 1.35f, -4.4f)), new("ffe2a0"), Lampe);
        }
    }

    /// <summary>Derselbe Flur, immer wieder: Tuerrahmen in Tuerrahmen, die Uhr zeigt immer dieselbe Zeit.</summary>
    private void Schleifenflur(Ort o, float von, float bis)
    {
        var y = o.Boden;
        // derselbe Flur, immer wieder: Tuerrahmen in Tuerrahmen
        Rueckwand(o, von, bis, -5.4f, 5, new Color("8a7c62"));
        foreach (var (x, breit, nr) in Felder(von, bis, 9))
        {
            Quader(new(x - 2.3f, y, -5.39f), new(x + 2.3f, y + 5, -5.2f), Dunkel);
            for (var i = 0; i < 7; i++)
            {
                // gemalte Tiefe: jeder Rahmen kleiner und dunkler, alle auf der Wand
                var s = MathF.Pow(0.72f, i);
                var (w, h) = (2.2f * s, 4.8f * s);
                var (cx, cy) = (x + (0.12f * i), y + (1.9f * (1 - s)));
                var z = -5.2f + (i * 0.03f);
                var c = (i % 2 == 0 ? new Color("c8b48c") : new Color("7a6a50")).Darkened(i * 0.08f);
                Kasten(-1, c, new(cx - w, cy, z), new(cx + w, cy + h, z + 0.03f));
                Kasten(Glimmen, new Color("ffcf80").Darkened(0.2f + (i * 0.06f)), new(cx - (w * 0.3f), cy + (h * 0.93f), z + 0.03f), new(cx + (w * 0.3f), cy + (h * 0.96f), z + 0.035f));
            }
            // Schild und Uhr: in jedem Durchgang dieselbe Zeit
            var u = new Vector3(x + 4.4f, y + 4.1f, -5.1f);
            Scheibe(u, 0.72f, 0.16f, Dunkel);
            Scheibe(u + new Vector3(0, 0, 0.09f), 0.62f, 0.04f, Weiss);
            Schraeg(u + new Vector3(0, 0.22f, 0.13f), new(0.06f, 0.44f, 0.03f), 0, 0, Dunkel);
            Schraeg(u + new Vector3(0.16f, 0, 0.13f), new(0.34f, 0.07f, 0.03f), 0, 0, Rot);
            // Blumenkuebel: nur einer hat eine Bluete (Ding „blume“), das ist der richtige Weg; er steht an der Stelle des gewoehnlichen, nicht davor
            if (!_blumen.Any(b => Math.Abs(b - x - 3.4f) < 2))
            {
                Roehre(new(x + 3.4f, y + 0.35f, -4.3f), 0.36f, 0.7f, true, Rost);
                Farn(x + 3.4f, y + 0.6f, -4.2f, 1.3f);
            }
        }
        Quader(new(von, y + 6.6f, -5.3f), new(bis, y + 6.9f, -4.6f), Holz);
        Quader(new(von, y + 0.0f, -5.3f), new(bis, y + 0.3f, -5.1f), Holz);
    }

    /// <summary>NULL als kleiner Ring auf der Werkbank, mit Kuchen und Ballons.</summary>
    private void Geburtstag(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Werkstatt(o, von, bis);
        foreach (var (x, _, nr) in Felder(von, bis, 12))
        {
            // NULL als kleiner Ring auf der Werkbank, Kabel daran, Kuchen mit Kerze
            var m = new Vector3(x + 0.4f, y + 2.35f, -3.9f);
            Kreis(m, 0.75f, 1.05f, Gussstahl.Lightened(0.25f), -1, 36);
            Kreis(m + new Vector3(0, 0, 0.1f), 0.86f, 0.94f, Cyan, Glimmen, 36);
            Form(new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 20, Rings = 10 }, new(Basis.Identity, m), Weiss);
            Form(new SphereMesh { Radius = 0.14f, Height = 0.28f, RadialSegments = 16, Rings = 8 }, new(Basis.Identity, m + new Vector3(0, 0, 0.22f)), Cyan, Glimmen);
            Strang(0.07f, 0.05f, m + new Vector3(1, 0, 0), m + new Vector3(1.8f, -0.8f, 0.1f), m + new Vector3(2.7f, -0.5f, 0), m + new Vector3(3.4f, 1, -0.6f));
            Roehre(new(x - 2.2f, y + 1.32f, -4.2f), 0.45f, 0.4f, true, new("f0d8c0"));
            Roehre(new(x - 2.2f, y + 1.55f, -4.2f), 0.46f, 0.1f, true, Rosa);
            Roehre(new(x - 2.2f, y + 1.8f, -4.2f), 0.04f, 0.4f, true, Weiss);
            Form(new SphereMesh { Radius = 0.08f, Height = 0.24f, RadialSegments = 10, Rings = 5 }, new(Basis.Identity, new(x - 2.2f, y + 2.1f, -4.2f)), new("ffc040"), Lampe);
            for (var i = 0; i < 4; i++)
            {
                var c = new[] { Rot, Gelb, Blau, Gruen }[i].Lightened(0.2f);
                var b = new Vector3(x + 3.4f + (i * 0.55f), y + 5.1f + (i % 2 * 0.6f), -4 + (i * 0.1f));
                Form(new SphereMesh { Radius = 0.42f, Height = 1, RadialSegments = 18, Rings = 10 }, new(Basis.Identity, b), c);
                Stab(b - new Vector3(0, 0.5f, 0), new(x + 4.2f, y + 1.1f, -4.3f), 0.012f, Weiss);
            }
        }
    }

    // ---------- Dinge der Regeln ----------

    private static readonly Color Paketrot = new("ff5a48");

    /// <summary>Farben von Feuertoren, Farbplatten und Schild.</summary>
    public static Color Feuerfarbe(string name) => name switch { "blau" => new("3a90ff"), "gruen" => new("4ee06a"), "gelb" => new("ffc02e"), _ => throw new FormatException("Unbekannte Farbe: " + name) };

    /// <summary>Bodenschalter (blauer und roter Ring: Figur und Kopie) und Farbplatten; ihr Leuchten beim Betreten kommt aus <c>Neustart.Welt4</c>.</summary>
    private void Bodenplatten(Level level)
    {
        foreach (var (k, i) in level.Knoepfe.Select((k, i) => (k, i)))
        {
            Unter(k.X);
            Roehre(new(k.X, k.Y + 0.04f, 0), Knopf.Halb, 0.08f, true, Stahl);
            Form(new TorusMesh { InnerRadius = 0.68f, OuterRadius = 0.86f, Rings = 28, RingSegments = 6 }, new(Basis.Identity, new(k.X, k.Y + 0.08f, 0)), i % 2 == 0 ? new("ff4070") : Cyan, Glimmen);
        }
        foreach (var f in level.Farben)
        {
            Unter(f.X);
            var c = Feuerfarbe(f.Farbe);
            Quader(new(f.X - Farbplatte.Halb, f.Y, -1.2f), new(f.X + Farbplatte.Halb, f.Y + 0.05f, 1.3f), Stahl);
            Kasten(Glimmen, c, new(f.X - Farbplatte.Halb + 0.15f, f.Y + 0.05f, -1), new(f.X + Farbplatte.Halb - 0.15f, f.Y + 0.07f, 1.1f));
            Kasten(Glimmen, c, new(f.X - Farbplatte.Halb, f.Y - 0.02f, 1.3f), new(f.X + Farbplatte.Halb, f.Y + 0.06f, 1.36f));
            // Saeule dahinter mit derselben Farbe, damit man sie von weitem sieht
            Quader(new(f.X - 0.35f, f.Y, -2.1f), new(f.X + 0.35f, f.Y + 1.9f, -1.7f), Gussstahl);
            Kasten(Glimmen, c, new(f.X - 0.22f, f.Y + 0.3f, -1.7f), new(f.X + 0.22f, f.Y + 1.7f, -1.66f));
        }
    }

    /// <summary>Fester Rahmen in der Farbe des Tors, dazwischen die Flammen (eigener Knoten).</summary>
    private MeshInstance3D Feuertor(Sperre s)
    {
        var (mitte, y, h, c) = ((s.Von + s.Bis) / 2, s.Unten, s.Oben - s.Unten, Feuerfarbe(s.Gruppe));
        Unter(mitte);
        foreach (var seite in new[] { -1, 1 })
        {
            Quader(new(mitte + (seite * 0.62f) - 0.2f, y, -1.9f), new(mitte + (seite * 0.62f) + 0.2f, y + h, -1.3f), Gussstahl.Lightened(0.15f));
        }
        Quader(new(mitte - 1.1f, y + h, -2), new(mitte + 1.1f, y + h + 1.3f, 1.6f), Gussstahl.Lightened(0.2f));
        Kasten(Glimmen, c, new(mitte - 0.8f, y + h + 0.3f, 1.6f), new(mitte + 0.8f, y + h + 1, 1.64f));
        Quader(new(mitte - 0.9f, y, -1.9f), new(mitte + 0.9f, y + 0.12f, 1.7f), Gussstahl);
        Kasten(Glimmen, c, new(mitte - 0.5f, y + 0.12f, -1.7f), new(mitte + 0.5f, y + 0.15f, 1.6f));
        var farbe = Shader("feuer");
        farbe.SetShaderParameter("farbe", c);
        var n = new MeshInstance3D { Name = "Feuer", Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = new(1.1f, h) }), MaterialOverride = farbe, Position = new(mitte, y + (h / 2), 0.3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(n);
        return n;
    }

    /// <summary>Decke, an der man in einer Umkehrung laeuft: ein Boden, der auf dem Kopf steht.</summary>
    private void Kopfdecke(Sperre s)
    {
        Unter((s.Von + s.Bis) / 2);
        Quader(new(s.Von, s.Unten, -2), new(s.Bis, s.Unten + 0.6f, 2), new("55658c"));
        Leiste(new(s.Von, s.Unten - 0.01f, 1.9f), new(s.Bis, s.Unten + 0.12f, 2.06f));
        for (var i = 0; i < 4; i++)
        {
            Quader(new(s.Von, s.Unten + 0.6f + i, -2), new(s.Bis, s.Unten + 1.55f + i, 1.9f - (i * 0.02f)), new Color("3c4866").Darkened(i * 0.15f));
        }
    }

    // ---------- Teile ----------

    /// <summary>Ziffer aus Balken, leuchtend: 0 oder 1.</summary>
    private void Ziffer(int z, Vector3 m, float h, Color c, int schicht = Glimmen)
    {
        var d = h * 0.13f;
        if (z == 1)
        {
            Kasten(schicht, c, new(m.X - (d / 2), m.Y - (h / 2), m.Z), new(m.X + (d / 2), m.Y + (h / 2), m.Z + 0.06f));
            Form(new BoxMesh { Size = new(d * 0.9f, h * 0.34f, 0.06f) }, new(Basis.FromEuler(new(0, 0, Mathf.DegToRad(-45))), m + new Vector3(-h * 0.12f, h * 0.37f, 0.03f)), c, schicht);
            return;
        }
        Form(new TorusMesh { InnerRadius = (h / 2) - d, OuterRadius = h / 2, Rings = 28, RingSegments = 5 }, new(Basis.FromScale(new(0.68f, 1, 0.3f)) * Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m), c, schicht);
    }

    private void Rueckwand(Ort o, float von, float bis, float z, int reihen, Color c, float hoehe = 2)
    {
        foreach (var (x, breit, _) in Felder(von, bis, 4))
        {
            for (var i = -1; i < reihen; i++)
            {
                Flaeche(x, o.Boden + (i * hoehe), z, breit, hoehe, c.Darkened((i & 1) * 0.12f));
            }
        }
    }

    /// <summary>Paket mit aufgemaltem Briefumschlag.</summary>
    private void Paket(Vector3 m, float g, Color c)
    {
        Quader(m - new Vector3(g, g * 0.62f, g * 0.6f), m + new Vector3(g, g * 0.62f, g * 0.6f), c.Darkened(0.35f));
        // Briefumschlag vorn
        var z = m.Z + (g * 0.6f);
        foreach (var s in new[] { -1, 1 })
        {
            Stab(new(m.X + (s * g * 0.92f), m.Y + (g * 0.52f), z + 0.02f), new(m.X, m.Y - (g * 0.08f), z + 0.02f), g * 0.06f, c, Glimmen);
            Kasten(Glimmen, c, new(m.X - g, m.Y + (s * g * 0.62f) - (g * 0.05f), z), new(m.X + g, m.Y + (s * g * 0.62f) + (g * 0.05f), z + 0.03f));
            Kasten(Glimmen, c, new(m.X + (s * g) - (g * 0.05f), m.Y - (g * 0.62f), z), new(m.X + (s * g) + (g * 0.05f), m.Y + (g * 0.62f), z + 0.03f));
        }
    }
}
