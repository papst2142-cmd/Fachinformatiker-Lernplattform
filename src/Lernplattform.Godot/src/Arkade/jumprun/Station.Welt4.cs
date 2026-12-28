using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Weisung ARK-89: Orte der vierten Welt, draussen auf der Huelle der „Morgenrot“. Alle beginnen mit <c>a_</c>; hinter ihnen liegt das Weltall mit der Erde.</summary>
internal sealed partial class Station
{
    private static readonly Color Zelle = new("16357e"), Folie = new("e0b040"), Huelle = new("98a5bc"), Cyan = new("38d8f0"), Magenta = new("d04bd8"), Tiefblau = new("131b34"), Bernstein = new("ffb040");

    private static bool Aussen(string art) => art.StartsWith("a_", StringComparison.Ordinal);

    private void AussenOrt(Ort o, float von, float bis)
    {
        switch (o.Art)
        {
            case "a_schleuse":
                Schleusentor(o, von, bis);
                break;
            case "a_solar":
                Solarfeld(o, von, bis);
                break;
            case "a_antenne":
                Antennenwald(o, von, bis);
                break;
            case "a_kapsel":
                Kapselring(o, von, bis);
                break;
            case "a_bahn":
                Wartungsbahn(o, von, bis);
                break;
            case "a_meteor":
                Meteorfeld(o, von, bis);
                break;
            case "a_arm":
                Werft(o, von, bis);
                break;
            case "a_spazier":
                Spaziergang(o, von, bis);
                break;
        }
    }

    /// <summary>Außenschleuse: rundes Tor mit warmem Licht, dahinter Traeger mit Solartafeln.</summary>
    private void Schleusentor(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 3.4f);
        // offene Schleuse: runder Rahmen, innen warmes Licht, Lukentuer zur Seite geschwenkt
        var m = new Vector3(o.Von + 6, y + 3.1f, -3.4f);
        Scheibe(m - new Vector3(0, 0, 0.3f), 3, 0.2f, Tiefblau);
        Scheibe(m - new Vector3(0, 0, 0.18f), 2.6f, 0.1f, new("c88a40"), Glimmen);
        foreach (var (a, b, c) in new[] { (2.55f, 3.0f, Stahl), (3.0f, 3.55f, Huelle) })
        {
            Kreis(m, a, b, c, -1, 40);
        }
        for (var i = 0; i < 16; i++)
        {
            var g = i * Mathf.Tau / 16;
            Form(new BoxMesh { Size = new(0.34f, 0.5f, 0.2f) }, new(Basis.FromEuler(new(0, 0, g)), m + new Vector3(MathF.Cos(g) * 3.28f, MathF.Sin(g) * 3.28f, 0.28f)), i % 2 == 0 ? Gelb : Dunkel);
        }
        // Innenraum: Regal und Boden im Licht
        Quader(m + new Vector3(-2.2f, -2.3f, -0.1f), m + new Vector3(2.2f, -1.6f, 0.05f), Stahl);
        Quader(m + new Vector3(-1.5f, -1.6f, -0.1f), m + new Vector3(-0.7f, 0.9f, 0), Huelle);
        Quader(m + new Vector3(0.8f, -1.6f, -0.1f), m + new Vector3(1.6f, 0.9f, 0), Huelle);
        var t = m + new Vector3(5.9f, 0, 0.3f);
        Scheibe(t, 2.45f, 0.4f, Huelle.Darkened(0.1f));
        Kreis(t + new Vector3(0, 0, 0.2f), 1.9f, 2.45f, Stahl, -1, 36);
        Kreis(t + new Vector3(0, 0, 0.35f), 0.7f, 0.92f, Rot);
        for (var i = 0; i < 3; i++)
        {
            Schraeg(t + new Vector3(0, 0, 0.36f), new(1.6f, 0.12f, 0.12f), 0, i * 60, Rot);
        }
        Stab(m + new Vector3(3.3f, 1, 0), t + new Vector3(-2.2f, 1, 0), 0.16f, Stahl);
        Stab(m + new Vector3(3.3f, -1, 0), t + new Vector3(-2.2f, -1, 0), 0.16f, Stahl);
        for (var x = o.Von + 22; x < bis - 5; x += 16)
        {
            Traeger(x - 5, x + 5, y + 7.5f, -6, 1.2f, Stahl);
            Solartafel(new(x, y + 10.3f, -6.4f), 8.4f, 3.2f, -18);
        }
    }

    /// <summary>Reihen von Solartafeln vor den Sternen.</summary>
    private void Solarfeld(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 1.9f);
        foreach (var (x, _, nr) in Felder(von, bis, 7.6f))
        {
            Stab(new(x, y - 1, -10.6f), new(x, y + 8.4f, -10.6f), 0.3f, Stahl);
            Solartafel(new(x, y + 4.8f, -8.4f), 6.6f, 4.6f, -24 + (nr % 3 * 6));
            Solartafel(new(x + 2.8f, y + 11.2f, -13), 6.6f, 4, -30);
        }
        Traeger(von, bis, y + 8.5f, -10.4f, 1, Stahl);
    }

    /// <summary>Schuesseln und Masten mit roten Warnlichtern.</summary>
    private void Antennenwald(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 1.9f);
        foreach (var (x, _, nr) in Felder(von, bis, 8.5f))
        {
            var r = 1.7f + (Wuerfel(x) * 1.5f);
            // weit genug hinten, dass Rand und Streben nie so aussehen, als steckte die Figur darin
            Schuessel(new(x, y + 0.5f, -10.5f), 3.9f + (Wuerfel(x, 2) * 2.4f), r * 1.15f, -28 - (nr % 3 * 8), nr % 2 == 0 ? 30 : -34, Huelle.Darkened(0.25f));
            Stab(new(x + 4.1f, y, -8), new(x + 4.1f, y + 10.5f, -8), 0.1f, Stahl);
            for (var i = 0; i < 6; i++)
            {
                Stab(new(x + 4.1f - (1.5f - (i * 0.2f)), y + 5 + i, -8), new(x + 4.1f + (1.5f - (i * 0.2f)), y + 5 + i, -8), 0.045f, Hell);
            }
            Form(new SphereMesh { Radius = 0.18f, Height = 0.36f, RadialSegments = 12, Rings = 6 }, new(Basis.Identity, new(x + 4.1f, y + 10.6f, -8)), new("ff4030"), Glimmen);
        }
    }

    /// <summary>Rettungskapseln, aus deren Fenstern die Besatzung winkt.</summary>
    private void Kapselring(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 2.4f);
        Rohr(von, bis, y + 7.7f, -7.2f, 0.7f, Huelle.Darkened(0.2f));
        foreach (var (x, _, nr) in Felder(von, bis, 6.4f))
        {
            Roehre(new(x, y + 6.6f, -6.7f), 0.75f, 1.6f, false, Stahl);
            Kapsel(new(x, y + 4.2f, -6.2f), 1.95f, nr);
        }
    }

    /// <summary>Schacht mit großen Spanten; unten die Schienen des Wagens.</summary>
    private void Wartungsbahn(Ort o, float von, float bis)
    {
        var y = o.Boden;
        // Schacht aussen an der Huelle: grosse Spanten, durch die der Wagen faehrt
        Aussenhaut(o, von, bis, 3.6f);
        foreach (var (x, _, nr) in Felder(von, bis, 7))
        {
            Schraeg(new(x, y + 4, -4.6f), new(0.7f, 10, 0.7f), 0, 0, Rost);
            Schraeg(new(x, y + 9.4f, -1.6f), new(0.7f, 0.7f, 6.4f), 0, 0, Rost);
            Schraeg(new(x, y + 8.3f, -3.6f), new(0.5f, 0.5f, 3), -45, 0, Rost.Darkened(0.2f));
            Quader(new(x - 0.12f, y + 1.6f, -4.24f), new(x + 0.12f, y + 5.4f, -4.18f), Dunkel);
            Kasten(Glimmen, nr % 2 == 0 ? Bernstein : Cyan, new(x - 0.07f, y + 1.8f, -4.18f), new(x + 0.07f, y + 5.2f, -4.14f));
        }
        Traeger(von, bis, y + 9.4f, 0.9f, 0.9f, Gelb.Darkened(0.2f));
        // Schienen in der Spielebene, darauf der Wagen
        foreach (var z in new[] { -0.9f, 0.9f })
        {
            Quader(new(von, y - 0.9f, z - 0.09f), new(bis, y - 0.72f, z + 0.09f), Hell);
        }
        for (var x = von; x < bis; x += 0.9f)
        {
            // unter jeder Schiene eine kurze Schwelle: wer vom Wagen faellt, faellt zwischen den Schienen hindurch
            Quader(new(x, y - 1.05f, -1.3f), new(x + 0.3f, y - 0.9f, -0.5f), Rost.Darkened(0.35f));
            Quader(new(x, y - 1.05f, 0.5f), new(x + 0.3f, y - 0.9f, 1.3f), Rost.Darkened(0.35f));
        }
        Traeger(von, bis, y - 2.4f, 1.1f, 1.35f, Rost);
    }

    /// <summary>Huelle mit alten Einschlaegen, in der Ferne ziehen Brocken.</summary>
    private void Meteorfeld(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 2.2f);
        foreach (var (x, _, nr) in Felder(von, bis, 16))
        {
            Brocken(new(x - 3, y + 9.5f + (nr % 2 * 2), -16 - (nr % 3)), 1.3f + (0.9f * Wuerfel(x)), nr);
        }
        Traeger(von, bis, y + 5.6f, -9, 1.6f, Stahl);
        foreach (var (x, _, nr) in Felder(von, bis, 9))
        {
            Stab(new(x, y, -9), new(x, y + 5.6f, -9), 0.2f, Stahl);
            // Einschlaege von frueher
            var m = new Vector3(x + 2.5f, y + 1.3f, -4.05f);
            Scheibe(m, 0.62f, 0.12f, Dunkel);
            for (var i = 0; i < 7; i++)
            {
                Schraeg(m + new Vector3(MathF.Cos(i) * 0.7f, MathF.Sin(i) * 0.7f, 0.05f), new(0.4f, 0.16f, 0.1f), 0, i * 57.3f, Huelle.Darkened(0.4f));
            }
        }
    }

    /// <summary>Andockturm mit Kranschienen und Fracht.</summary>
    private void Werft(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 2.6f);
        foreach (var (x, _, nr) in Felder(von, bis, 11))
        {
            // Andockturm: Schienen mit Rollen, an denen der Arm haengt
            Traeger(x - 5.5f, x + 5.5f, y + 10.6f, -8, 1.8f, Gelb.Darkened(0.12f));
            Stab(new(x + 5.4f, y, -8), new(x + 5.4f, y + 11, -8), 0.36f, Stahl);
            Fracht(x - 1.5f, y, -9.6f, 5, Bunt[nr % Bunt.Length].Darkened(0.3f));
            Fracht(x - 0.6f, y + 2.5f, -9.8f, 5, Bunt[(nr + 2) % Bunt.Length].Darkened(0.3f));
        }
    }

    /// <summary>Wimpel und Handabdruecke der Besatzung.</summary>
    private void Spaziergang(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Aussenhaut(o, von, bis, 2.6f);
        foreach (var (x, _, nr) in Felder(von, bis, 10))
        {
            // Wimpelkette und bunte Handabdruecke der Besatzung auf der Huelle
            var (a, b) = (new Vector3(x - 5, y + 7.2f, -5), new Vector3(x + 5, y + 7.2f, -5));
            Stab(new(x + 5, y, -5), new(x + 5, y + 7.4f, -5), 0.1f, Stahl);
            for (var i = 0; i < 12; i++)
            {
                float T(float t) => 1.1f * 4 * t * (1 - t);
                var (t0, t1) = (i / 12f, (i + 1) / 12f);
                var (p, q) = (a.Lerp(b, t0) - new Vector3(0, T(t0), 0), a.Lerp(b, t1) - new Vector3(0, T(t1), 0));
                Stab(p, q, 0.02f, Weiss);
                var bl = new Blattwerk();
                bl.Dreieck(p, q, ((p + q) / 2) - new Vector3(0, 0.75f, 0));
                Laubwerk(p.X, bl, Bunt[(i + nr) % Bunt.Length].Lightened(0.2f));
            }
            for (var h = 0; h < 3; h++)
            {
                var m = new Vector3(x - 3.2f + (h * 1.1f), y + 1.15f + (h % 2 * 0.35f), -3.9f);
                var c = Bunt[(nr + (h * 2)) % Bunt.Length].Lightened(0.25f);
                Scheibe(m, 0.24f, 0.05f, c);
                for (var f = 0; f < 5; f++)
                {
                    var g = Mathf.DegToRad(f == 0 ? 165 : 125 - (f * 22));
                    Stab(m, m + new Vector3(MathF.Cos(g) * 0.5f, MathF.Sin(g) * 0.5f, 0), 0.055f, c);
                }
            }
        }
    }

    // ---------- Dinge der Regeln ----------

    /// <summary>Dach, unter dem man vor Sonne (<c>solar</c>) oder Meteoren (<c>dach</c>) sicher ist und auf dem man stehen kann.</summary>
    private void Vordach(Platte p, Level level)
    {
        Unter(p.X);
        var h = p.Breite / 2;
        var fuss = level.Boeden.Where(b => p.X > b.Von && p.X < b.Bis && b.Y < p.Y).Select(b => b.Y).DefaultIfEmpty(p.Y - 8).Max();
        foreach (var s in new[] { -1, 1 })
        {
            Stab(new(p.X + (s * h * 0.8f), fuss, -1.75f), new(p.X + (s * h * 0.8f), p.Y - 0.2f, -1.2f), 0.13f, Stahl);
        }
        if (p.Art == "solar")
        {
            // fast flach, vorn etwas tiefer: man sieht die blauen Zellen, die Fueße stehen in der Hoehe der Regeln
            Solartafel(new(p.X, p.Y - 0.1f, 0), p.Breite, 2.6f, -82);
            Solartafel(new(p.X, p.Y - 0.42f, 1.32f), p.Breite, 0.6f, -20);
            Quader(new(p.X - h, p.Y - 0.34f, -1.3f), new(p.X + h, p.Y - 0.2f, 0.9f), Dunkel);
            return;
        }
        Quader(new(p.X - h, p.Y - 0.16f, -1.5f), new(p.X + h, p.Y, 1.4f), Huelle);
        Quader(new(p.X - h, p.Y - 0.5f, -1.4f), new(p.X + h, p.Y - 0.16f, 1.3f), Stahl.Darkened(0.2f));
        var n = Math.Max(3, (int)(p.Breite / 0.6f));
        for (var i = 0; i < n; i++)
        {
            Schraeg(new(p.X - h + ((i + 0.5f) * p.Breite / n), p.Y - 0.33f, 1.31f), new(0.2f, 0.34f, 0.03f), 0, -30, i % 2 == 0 ? Gelb : Dunkel);
        }
    }

    /// <summary>Sender im Boden: hier geht der Funkstrahl im Takt nach oben.</summary>
    private void Funksender(Luefter l)
    {
        Unter(l.X);
        Roehre(new(l.X, l.Y + 0.05f, 0), l.Halb, 0.1f, true, Stahl);
        Form(new TorusMesh { InnerRadius = l.Halb * 0.68f, OuterRadius = l.Halb * 0.88f, Rings = 28, RingSegments = 6 }, new(Basis.Identity, new(l.X, l.Y + 0.1f, 0)), Cyan, Glimmen);
    }

    // ---------- Teile ----------

    private void Kreis(Vector3 m, float innen, float aussen, Color c, int schicht = -1, int teile = 28) =>
        Form(new TorusMesh { InnerRadius = innen, OuterRadius = aussen, Rings = teile, RingSegments = 8 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m), c, schicht);

    private void Scheibe(Vector3 m, float r, float dick, Color c, int schicht = -1) =>
        Form(new CylinderMesh { TopRadius = r, BottomRadius = r, Height = dick, RadialSegments = 32, Rings = 1 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m), c, schicht);

    /// <summary>Stab zwischen zwei Punkten.</summary>
    private void Stab(Vector3 a, Vector3 b, float dick, Color c, int schicht = -1)
    {
        var r = (b - a).Normalized();
        var quer = Math.Abs(r.Y) > 0.99f ? Vector3.Right : r.Cross(Vector3.Up).Normalized();
        Form(new CylinderMesh { TopRadius = dick, BottomRadius = dick, Height = (b - a).Length(), RadialSegments = 8, Rings = 1, CapTop = false, CapBottom = false }, new(new Basis(quer, r, quer.Cross(r)), (a + b) / 2), c, schicht);
    }

    /// <summary>Gittertraeger waagerecht.</summary>
    private void Traeger(float von, float bis, float y, float z, float hoch, Color c)
    {
        foreach (var h in new[] { 0, hoch })
        {
            Quader(new(von, y + h - 0.08f, z - 0.08f), new(bis, y + h + 0.08f, z + 0.08f), c);
        }
        foreach (var (x, b, nr) in Felder(von, bis, hoch * 1.1f))
        {
            Stab(new(x - (b / 2), nr % 2 == 0 ? y : y + hoch, z), new(x + (b / 2), nr % 2 == 0 ? y + hoch : y, z), 0.05f, c.Darkened(0.15f));
        }
    }

    private void Aussenhaut(Ort o, float von, float bis, float hoch)
    {
        // Huelle der Station: gewoelbte Platten mit Fugen, Nieten, Haltegriffen und kleinen Fenstern
        foreach (var (x, breit, nr) in Felder(von, bis, 3))
        {
            for (var r = 0; r < 4; r++)
            {
                var (a, b) = (r * 22f, (r + 1) * 22f);
                Vector3 P(float g) => new(x, o.Boden + (hoch * MathF.Sin(Mathf.DegToRad(g))), -7.5f + (3.4f * MathF.Cos(Mathf.DegToRad(g))));
                var (p, q) = (P(a), P(b));
                var lang = (q - p).Length();
                var w = MathF.Atan2(p.Z - q.Z, q.Y - p.Y);
                Form(new BoxMesh { Size = new(breit - 0.07f, lang - 0.07f, 0.12f) }, new(Basis.FromEuler(new(-w, 0, 0)), (p + q) / 2), Huelle.Darkened(0.05f + (Wuerfel(x, r) * 0.22f)));
                if (r == 1 && nr % 3 == 1)
                {
                    var m = ((p + q) / 2) + new Vector3(0, 0, 0.1f);
                    var dreh = Basis.FromEuler(new((Mathf.Pi / 2) - w, 0, 0));
                    Form(new TorusMesh { InnerRadius = 0.42f, OuterRadius = 0.6f, Rings = 24, RingSegments = 8 }, new(dreh, m), Stahl);
                    Form(new CylinderMesh { TopRadius = 0.44f, BottomRadius = 0.44f, Height = 0.06f, RadialSegments = 24, Rings = 1 }, new(dreh, m), Bernstein, Glimmen);
                }
                if (r == 0 && nr % 3 != 1)
                {
                    Stab(new(x - 0.8f, p.Y + 0.9f, p.Z + 0.25f), new(x + 0.8f, p.Y + 0.9f, p.Z + 0.25f), 0.05f, Gelb);
                    Stab(new(x - 0.8f, p.Y + 0.9f, p.Z + 0.25f), new(x - 0.8f, p.Y + 0.9f, p.Z - 0.1f), 0.05f, Gelb);
                    Stab(new(x + 0.8f, p.Y + 0.9f, p.Z + 0.25f), new(x + 0.8f, p.Y + 0.9f, p.Z - 0.1f), 0.05f, Gelb);
                }
            }
        }
        Rohr(von, bis, o.Boden + 0.35f, -3.6f, 0.16f, Folie);
    }

    private void Schuessel(Vector3 fuss, float hoch, float r, float neig, float dreh, Color c)
    {
        Stab(fuss, fuss + new Vector3(0, hoch, 0), 0.14f + (r * 0.04f), Stahl);
        Scheibe(fuss + new Vector3(0, 0.1f, 0), 0.5f, 0.2f, Stahl);
        var lage = Basis.FromEuler(new(Mathf.DegToRad(neig), Mathf.DegToRad(dreh), 0));
        var m = fuss + new Vector3(0, hoch + (r * 0.25f), 0.2f);
        // Schuessel aus Ringen, innen offen zur Kamera
        for (var i = 0; i < 6; i++)
        {
            var (a, b) = (r * i / 6, r * (i + 1) / 6);
            Form(new CylinderMesh { TopRadius = b, BottomRadius = Math.Max(0.01f, a), Height = (b * b - (a * a)) / (r * 2.4f), RadialSegments = 32, Rings = 1, CapTop = false, CapBottom = false }, new(lage * Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)).Scaled(new Vector3(1, 1, 1)), m + (lage * new Vector3(0, 0, ((a * a) + (b * b)) / (r * 4.8f)))), c.Darkened(i % 2 * 0.07f));
            // Rueckseite des Kegelmantels sieht man von innen: dieselbe Flaeche gewendet
            Form(new CylinderMesh { TopRadius = Math.Max(0.01f, a), BottomRadius = b, Height = 0.02f, RadialSegments = 32, Rings = 1, CapBottom = false }, new(lage * Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m + (lage * new Vector3(0, 0, (a * a) / (r * 2.4f)))), c.Darkened(0.25f - (i * 0.04f)));
        }
        Form(new TorusMesh { InnerRadius = r * 0.97f, OuterRadius = r * 1.03f, Rings = 36, RingSegments = 6 }, new(lage * Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m + (lage * new Vector3(0, 0, r / 2.4f))), Hell);
        var spitze = m + (lage * new Vector3(0, 0, r * 0.9f));
        for (var i = 0; i < 3; i++)
        {
            var g = i * Mathf.Tau / 3;
            Stab(m + (lage * new Vector3(MathF.Cos(g) * r * 0.95f, MathF.Sin(g) * r * 0.95f, r / 2.4f)), spitze, 0.03f, Dunkel.Lightened(0.2f));
        }
        Form(new SphereMesh { Radius = 0.09f * r, Height = 0.18f * r, RadialSegments = 12, Rings = 6 }, new(Basis.Identity, spitze), new("ff4030"), Glimmen);
    }

    private void Solartafel(Vector3 m, float b, float h, float neig)
    {
        var lage = Basis.FromEuler(new(Mathf.DegToRad(neig), 0, 0));
        void K(Vector3 ort, Vector3 gr, Color c, int s = -1) => Form(new BoxMesh { Size = gr }, new(lage, m + (lage * ort)), c, s);
        K(Vector3.Zero, new(b, h, 0.1f), Hell);
        var (nx, ny) = ((int)MathF.Round(b / 0.75f), (int)MathF.Round(h / 0.75f));
        for (var i = 0; i < nx * ny; i++)
        {
            var (x, y) = (i % nx, i / nx);
            K(new((x + 0.5f) * b / nx - (b / 2), (y + 0.5f) * h / ny - (h / 2), 0.06f), new((b / nx) - 0.06f, (h / ny) - 0.06f, 0.05f), Zelle.Lightened(0.03f + (0.2f * Wuerfel(m.X + x, y)) + (0.12f * y / ny)));
        }
    }

    private void Kapsel(Vector3 m, float r, int nr)
    {
        var flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        // Kegelstumpf mit Kuppel wie eine Landekapsel, Seite zum Betrachter
        Form(new CylinderMesh { TopRadius = r * 0.62f, BottomRadius = r, Height = r * 1.5f, RadialSegments = 32, Rings = 1 }, new(Basis.Identity, m), Huelle);
        Form(new SphereMesh { Radius = r * 0.62f, Height = r * 1.24f, RadialSegments = 32, Rings = 14 }, new(Basis.FromScale(new(1, 0.55f, 1)), m + new Vector3(0, r * 0.75f, 0)), Huelle.Darkened(0.12f));
        Form(new CylinderMesh { TopRadius = r * 1.03f, BottomRadius = r * 0.9f, Height = r * 0.25f, RadialSegments = 32, Rings = 1 }, new(Basis.Identity, m - new Vector3(0, r * 0.85f, 0)), new("5a4036"));
        Form(new TorusMesh { InnerRadius = r * 0.94f, OuterRadius = r * 1.03f, Rings = 32, RingSegments = 8 }, new(Basis.Identity, m - new Vector3(0, r * 0.7f, 0)), nr % 2 == 0 ? Gelb : Rost);
        // Fenster mit Licht, davor die Leute der Besatzung als Umriss
        var f = m + new Vector3(0, -0.05f * r, r * 0.97f);
        Form(new TorusMesh { InnerRadius = r * 0.42f, OuterRadius = r * 0.56f, Rings = 28, RingSegments = 8 }, new(flach, f), Stahl);
        Form(new CylinderMesh { TopRadius = r * 0.43f, BottomRadius = r * 0.43f, Height = 0.08f, RadialSegments = 28, Rings = 1 }, new(flach, f), Bernstein.Lightened(0.15f), Glimmen);
        var haut = new[] { new Color("c98f68"), new Color("8a5a3c"), new Color("e0b090") }[nr % 3];
        var haar = new[] { new Color("5a3a22"), new Color("1c1614"), new Color("a8482a") }[nr % 3];
        var stoff = new[] { Blau, Rost, Gruen }[nr % 3];
        var k = f + new Vector3(0, -0.02f, 0.09f);
        var g = r * 0.16f;
        Form(new SphereMesh { Radius = g, Height = g * 2, RadialSegments = 16, Rings = 8 }, new(Basis.FromScale(new(0.9f, 1, 0.5f)), k + new Vector3(0, g * 0.35f, 0)), haut);
        Form(new SphereMesh { Radius = g * 1.06f, Height = g * 1.3f, RadialSegments = 16, Rings = 6 }, new(Basis.FromScale(new(0.95f, 1, 0.45f)), k + new Vector3(0, g * 0.85f, 0)), haar);
        Form(new CapsuleMesh { Radius = g * 0.95f, Height = g * 2.6f, RadialSegments = 16, Rings = 4 }, new(new Basis(Vector3.Back, Mathf.Pi / 2) * Basis.FromScale(new(0.8f, 1, 0.4f)), k - new Vector3(0, g * 1.35f, 0)), stoff);
        // winkt
        Stab(k + new Vector3(g * 1.0f, -g * 1.1f, 0.02f), k + new Vector3(g * 1.75f, g * 0.6f, 0.05f), g * 0.24f, stoff);
        Form(new SphereMesh { Radius = g * 0.32f, Height = g * 0.64f, RadialSegments = 10, Rings = 5 }, new(Basis.Identity, k + new Vector3(g * 1.8f, g * 0.85f, 0.06f)), haut);
    }

    /// <summary>Schicht im Shader <c>station</c>: haengt nicht am Strom der Station.</summary>
    private const int Sonne = -6;

    private void Brocken(Vector3 m, float r, float dreh)
    {
        // Gestein: Kugel mit Beulen, flache Flaechen
        var bl = new Blattwerk();
        const int n = 9, k = 6;
        Vector3 P(int i, int j)
        {
            i %= n;
            var (a, b) = ((i * Mathf.Tau / n) + dreh, (j * Mathf.Pi / k) - (Mathf.Pi / 2));
            var q = r * (0.78f + (0.34f * Wuerfel((i * 1.3f) + m.X, j + r)));
            return m + new Vector3(MathF.Cos(a) * MathF.Cos(b) * q, MathF.Sin(b) * q, MathF.Sin(a) * MathF.Cos(b) * q);
        }
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < k; j++)
            {
                if (P(i, j).Z + P(i + 1, j + 1).Z < 2 * m.Z)
                {
                    continue;
                }
                Flach(P(i, j), P(i + 1, j), P(i + 1, j + 1));
                Flach(P(i, j), P(i + 1, j + 1), P(i, j + 1));
            }
        }
        // frei im All: die Sonne scheint darauf, mit und ohne Strom in der Station
        Laubwerk(m.X, bl, new("8a7468"), Sonne);

        void Flach(Vector3 a, Vector3 b, Vector3 c)
        {
            var normale = (c - a).Cross(b - a).Normalized();
            bl.Dreieck(a, b, c, normale.Z < 0 ? -normale : normale);
        }
    }
}
