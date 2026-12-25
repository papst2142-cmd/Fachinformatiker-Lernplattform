using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Die Orte der zweiten Welt „Gewaechshaus“ (Konzept Kapitel 6: gruen ueberwuchert, Farne, Pilze, Felsen).</summary>
internal sealed partial class Station
{
    private static readonly Color Rahmen = new("a9bfb0"), Wasser = new("2c8fa3");

    /// <summary>Glashaus: Glaswand und Glasdach aus weißen Streben, dahinter das All, davor Hochbeete und Ranken.</summary>
    private void Glashaus(Ort o, float von, float bis)
    {
        const float hoch = 9, hinten = -8.5f;
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            var l = x - (breit / 2);
            Quader(new(l - 0.14f, o.Boden, hinten), new(l + 0.14f, o.Boden + hoch, hinten + 0.35f), Rahmen);
            // Dachstrebe schraeg nach vorn oben
            Schraeg(new(l, o.Boden + hoch + 1.9f, hinten + 3.1f), new(0.26f, 0.26f, 7.4f), -31, 0, Rahmen);
            Quader(new(x - 0.05f, o.Boden + 1.4f, hinten + 0.05f), new(x + 0.05f, o.Boden + hoch, hinten + 0.2f), Rahmen.Darkened(0.2f));
            // Hochbeet mit Erde und Pflanzen
            Quader(new(l + 0.15f, o.Boden, -6.4f), new(l + breit - 0.15f, o.Boden + 1, -4.6f), Rost.Darkened(0.15f));
            Quader(new(l + 0.25f, o.Boden + 1, -6.3f), new(l + breit - 0.25f, o.Boden + 1.08f, -4.7f), Erde);
            for (var i = 0; i < 3; i++)
            {
                var px = l + (breit * (0.2f + (0.3f * i)));
                Staude(px, o.Boden + 1.05f, -5.4f + (0.3f * (i % 2)), 1.1f + (1.6f * Wuerfel(px)), Wuerfel(px, 1) < 0.45f ? Rot : null);
            }
            if (nr % 3 == 1)
            {
                Baum(x + 1, o.Boden, -7.4f, 5.5f + (2 * Wuerfel(x)));
            }
            Ranke(l + 0.3f, o.Boden + hoch + 1.4f, -5.2f, 1.6f + (2.6f * Wuerfel(l, 3)));
            Ranke(l + 2.1f, o.Boden + hoch + 1.9f, -4.6f, 1 + (2 * Wuerfel(l, 4)));
        }
        foreach (var y in new[] { 1.3f, 4.4f, 7.4f, hoch })
        {
            Quader(new(von, o.Boden + y - 0.1f, hinten), new(bis, o.Boden + y + 0.1f, hinten + 0.3f), Rahmen);
        }
        Quader(new(von, o.Boden, hinten), new(bis, o.Boden + 1.3f, hinten + 0.25f), Stein);
        Quader(new(von, o.Boden + hoch + 3.7f, -2.5f), new(bis, o.Boden + hoch + 4, -2.2f), Rahmen);
    }

    /// <summary>Baum mit breiter Krone aus großen Blaettern.</summary>
    private void Baum(float x, float y, float z, float hoch)
    {
        Wurzel(0.34f, new(x, y, z), new(x + 0.3f, y + (hoch * 0.4f), z), new(x - 0.1f, y + (hoch * 0.75f), z), new(x + 0.1f, y + hoch, z));
        var (hell, dunkel) = (new Blattwerk(), new Blattwerk());
        for (var i = 0; i < 16; i++)
        {
            var fuss = new Vector3(x + (0.5f * (Wuerfel(x, i) - 0.5f)), y + (hoch * (0.72f + (0.28f * Wuerfel(x, i + 30)))), z + 0.35f + (0.04f * i));
            (i % 2 == 0 ? hell : dunkel).Blatt(fuss, Strahl(-125 + (16.5f * i), 1.9f + Wuerfel(x, i + 60), 0.2f), 0.42f, 0.8f);
        }
        Laubwerk(x, dunkel, Tief);
        Laubwerk(x, hell, Laub);
    }

    /// <summary>Anzucht: Regale voller Beete, unter jedem Boden rosa Pflanzenlicht.</summary>
    private void Beete(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, o.Boden + (i * 2.2f), -6.8f, breit, 2.2f, _ton.Darkened(0.2f));
            }
            var l = x - (breit / 2);
            Quader(new(l - 0.09f, o.Boden, -6.4f), new(l + 0.09f, o.Boden + 7.6f, -4.5f), Rahmen);
            for (var f = 0; f < 3; f++)
            {
                var y = o.Boden + 0.35f + (f * 2.35f);
                Quader(new(l + 0.09f, y, -6.2f), new(l + breit - 0.09f, y + 0.5f, -4.6f), nr % 2 == 0 ? Rahmen.Darkened(0.35f) : Stahl);
                Quader(new(l + 0.2f, y + 0.5f, -6.1f), new(l + breit - 0.2f, y + 0.54f, -4.7f), Erde);
                Kasten(Lampe, new("ff8ad0"), new(l + 0.4f, y + 2.1f, -5.3f), new(l + breit - 0.4f, y + 2.17f, -4.9f));
                for (var i = 0; i < 4; i++)
                {
                    var px = l + 0.55f + (i * (breit - 1.1f) / 3);
                    if ((nr + f) % 3 == 0)
                    {
                        Gras(px, y + 0.5f, -5, 0.9f);
                    }
                    else if ((nr + f) % 3 == 1)
                    {
                        Staude(px, y + 0.5f, -5, 0.75f + (0.4f * Wuerfel(px, f)), i % 2 == 0 ? Rot : null);
                    }
                    else
                    {
                        Blume(px, y + 0.5f, -5, 0.7f + (0.5f * Wuerfel(px, f)), i % 2 == 0 ? Rosa : new("f2c14e"));
                    }
                }
            }
            if (nr % 2 == 1)
            {
                Ranke(l, o.Boden + 7.6f, -4.4f, 2 + (2 * Wuerfel(l, 2)));
            }
        }
    }

    /// <summary>Wurzelkeller: Rohre und Platten, durch die sich dicke Wurzeln gedrueckt haben.</summary>
    private void Wurzelkeller(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, o.Boden + (i * 2), -4.6f, breit, 2, _ton.Darkened(0.15f));
            }
            var w = Wuerfel(x);
            // jede zweite gespiegelt und verschieden dick, sonst sieht man die Wiederholung
            var (seite, dick) = (nr % 2 == 0 ? 1 : -1, 0.28f + (0.24f * Wuerfel(x, 5)));
            Vector3 P(float px, float py, float pz) => new(x + (seite * px), o.Boden + py, pz);
            Wurzel(dick, P(-2.2f + w, 8.4f, -4.4f), P(-1 + w, 5.6f + w, -4), P(-1.8f + (2 * w), 3.2f, -3.7f), P((2 * w) - 0.6f, 1.3f, -3.6f), P(0.7f + w, -0.1f, -3.2f));
            Wurzel(dick * 0.55f, P(-1 + w, 5.6f + w, -4), P(0.6f + w, 4.4f, -3.8f), P(1.5f, 2.2f + w, -3.8f), P(1.2f + w, 0.6f, -3.6f));
            if (nr % 2 == 0)
            {
                Pilz(x + 1.6f, o.Boden, -3.1f, 0.5f + (0.4f * w), 0.4f, Pilzrot);
                Pilz(x + 2.2f, o.Boden, -3.3f, 0.3f, 0.26f, Rosa.Darkened(0.2f));
            }
            Ranke(x - 0.6f, o.Boden + 8, -3.3f, 1.2f + (2.4f * Wuerfel(x, 8)));
        }
        Rohr(von, bis, o.Boden + 6.8f, -3.9f, 0.3f, Rost);
        Rohr(von, bis, o.Boden + 2, -4.2f, 0.2f, Gruen);
    }

    /// <summary>Wasserspeicher: hohe Behaelter mit erleuchteten Fenstern, unten steht das Wasser.</summary>
    private void Speicher(Ort o, float von, float bis)
    {
        Hinten(o, von, bis, true);
        foreach (var (x, _, nr) in Felder(von, bis, 7))
        {
            Roehre(new(x, o.Boden + 4.4f, -9), 2.3f, 9.6f, true, nr % 2 == 0 ? Hell : Gruen.Lightened(0.2f));
            foreach (var y in new[] { 1.2f, 8.2f })
            {
                Roehre(new(x, o.Boden + y, -9), 2.42f, 0.35f, true, Stahl);
            }
            // Wasserstand hinter dickem Glas
            Quader(new(x - 0.62f, o.Boden + 1.9f, -6.85f), new(x + 0.62f, o.Boden + 7.5f, -6.7f), Dunkel);
            var voll = 2.4f + (3 * Wuerfel(x));
            Kasten(Lampe, new("3fb9d6"), new(x - 0.45f, o.Boden + 2.1f, -6.7f), new(x + 0.45f, o.Boden + 2.1f + voll, -6.62f));
            Kasten(Lampe, new("bff2ff"), new(x - 0.45f, o.Boden + 2.1f + voll, -6.7f), new(x + 0.45f, o.Boden + 2.2f + voll, -6.6f));
            Ranke(x + 1.7f, o.Boden + 9.2f, -6.6f, 3 + (3 * Wuerfel(x, 2)));
            Ranke(x - 1.5f, o.Boden + 9.2f, -6.7f, 1.5f + (2 * Wuerfel(x, 3)));
        }
        Rohr(von, bis, o.Boden + 10.2f, -7, 0.4f, Blau);
        Quader(new(von, o.Boden - 6.6f, -13), new(bis, o.Boden - 6.4f, 1.9f), Wasser);
        Kasten(-2, Colors.White, new(von, o.Boden - 6.42f, 1.86f), new(bis, o.Boden - 6.34f, 1.95f));
    }

    /// <summary>Nebelhaus: Felsen, Farne und Pilze, groeßer als ein Mensch; oben die Bewaesserung.</summary>
    private void Nebelhaus(Ort o, float von, float bis)
    {
        foreach (var (x, breit, _) in Felder(von, bis, 6))
        {
            for (var i = 0; i < 11; i++)
            {
                Flaeche(x, o.Boden - 1 + (i * 2), -13, breit, 2, _ton);
            }
            // zwei Reihen hintereinander, die hintere steht tief im Nebel
            Fels(x - 1.5f, o.Boden, -10.5f, 2.2f + Wuerfel(x));
            Pilz(x + 1.6f, o.Boden, -9.5f, 4.6f + (3 * Wuerfel(x, 1)), 2.4f, Wuerfel(x, 2) < 0.5f ? Rosa.Darkened(0.2f) : Pilzrot);
            Farn(x - 0.6f, o.Boden, -7.4f, 3.4f + Wuerfel(x, 3));
            Pilz(x - 2.3f, o.Boden, -6, 2.2f + (1.6f * Wuerfel(x, 4)), 1.2f, Wuerfel(x, 5) < 0.6f ? Pilzrot : new("8a6fd0"));
            Fels(x + 2.3f, o.Boden, -5.2f, 0.8f + (0.5f * Wuerfel(x, 6)));
            Farn(x + 0.8f, o.Boden, -4.4f, 1.9f + (0.8f * Wuerfel(x, 7)));
        }
        Quader(new(von, o.Boden - 0.3f, -13), new(bis, o.Boden - 0.04f, -3.9f), Erde.Lightened(0.05f));
        Rohr(von, bis, o.Boden + 9.6f, -4.2f, 0.2f, Hell);
        foreach (var (x, _, _) in Felder(von, bis, 3))
        {
            Roehre(new(x, o.Boden + 9.2f, -4.2f), 0.07f, 0.5f, false, Hell);
            Form(new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.24f, Height = 0.18f, RadialSegments = 10, Rings = 1 }, new(Basis.Identity, new(x, o.Boden + 8.9f, -4.2f)), Gelb);
        }
    }

    /// <summary>Windkanal: man laeuft durch eine riesige Roehre aus Ringen; in der Wand drehen Ventilatoren, Ranken wehen im Wind.</summary>
    private void Windroehre(Ort o, float von, float bis)
    {
        // Querschnitt: Kreis um die Laufebene, nur die hintere Haelfte ist zu sehen
        const float radius = 6.6f, mitte = 4.2f;
        Vector3 P(float x, float grad, float r) => new(x, o.Boden + mitte + (MathF.Sin(Mathf.DegToRad(grad)) * r), 0.4f - (MathF.Cos(Mathf.DegToRad(grad)) * r));
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var g = -45; g <= 75; g += 20)
            {
                Schraeg(P(x, g, radius), new(breit - 0.06f, 2.36f, 0.12f), g, 0, _ton.Darkened(g % 40 == 15 ? 0.12f : 0.25f));
                Schraeg(P(x - (breit / 2), g, radius - 0.2f), new(0.45f, 2.3f, 0.4f), g, 0, nr % 3 == 0 ? Gelb : Hell);
            }
            if (nr % 3 == 1)
            {
                Ventilator(P(x, 12, radius - 0.35f), 1.75f, nr);
            }
            else
            {
                Leiste(P(x - (breit / 2) + 0.3f, 13, radius - 0.12f) - new Vector3(0, 0.05f, 0), P(x + (breit / 2) - 0.3f, 13, radius - 0.12f) + new Vector3(0, 0.05f, 0.06f));
            }
            Ranke(x + 1.2f, o.Boden + 9.2f, -2.8f, 1.6f + (1.6f * Wuerfel(x)), 0.3f);
        }
        // hinter den Ringen soll man nirgends ins All sehen
        Quader(new(von, o.Boden - 2, -7.4f), new(bis, o.Boden + 16, -7.2f), Dunkel);
    }

    /// <summary>Ventilator in der Wand: Ring, dunkler Grund, schraege Blaetter.</summary>
    private void Ventilator(Vector3 m, float radius, int nr)
    {
        var flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        Form(new TorusMesh { InnerRadius = radius * 0.8f, OuterRadius = radius * 1.03f, Rings = 20, RingSegments = 6 }, new(flach, m), Hell);
        Form(new CylinderMesh { TopRadius = radius * 0.82f, BottomRadius = radius * 0.82f, Height = 0.05f, RadialSegments = 20, Rings = 1 }, new(flach, m + new Vector3(0, 0, -0.12f)), Dunkel);
        for (var b = 0; b < 5; b++)
        {
            var w = (b * Mathf.Tau / 5) + nr;
            Schraeg(m + (new Vector3(MathF.Cos(w), MathF.Sin(w), 0.1f) * radius * 0.43f), new(radius * 0.65f, radius * 0.25f, 0.06f), 0, Mathf.RadToDeg(w), Stahl);
        }
        Form(new SphereMesh { Radius = radius * 0.17f, Height = radius * 0.34f, RadialSegments = 10, Rings = 4 }, new(Basis.Identity, m), Gelb);
    }

    /// <summary>Herzbeet: Kuppel aus Rippen, in der Mitte die große Pflanze, von der die ganze Station atmet.</summary>
    private void Kuppel(Ort o, float von, float bis)
    {
        var mitte = (o.Von + o.Bis) / 2;
        const float weit = 17, hinten = -12;
        // Rippen laufen von der Rueckwand zum Scheitel zusammen
        for (var i = -4; i <= 4; i++)
        {
            Vector3 P(float t) => new(mitte + (i * weit / 4 * MathF.Cos(t * Mathf.Pi / 2)), o.Boden + 1.2f + (16 * MathF.Sin(t * Mathf.Pi / 2)), hinten + (4 * t));
            for (var s = 0; s < 7; s++)
            {
                var (a, b) = (P(s / 7f), P((s + 1) / 7f));
                var d = b - a;
                Schraeg((a + b) / 2, new(0.5f, d.Length() + 0.2f, 0.4f), 0, -Mathf.RadToDeg(MathF.Atan2(d.X, d.Y)), Rahmen);
            }
        }
        foreach (var y in new[] { 1.2f, 5.2f, 9.2f })
        {
            Quader(new(von, o.Boden + y - 0.15f, hinten - 0.1f), new(bis, o.Boden + y + 0.15f, hinten + 0.2f), Rahmen);
        }
        Quader(new(von, o.Boden - 0.4f, hinten), new(bis, o.Boden + 1.2f, hinten + 0.3f), Stein);
        Quader(new(von, o.Boden - 0.3f, hinten), new(bis, o.Boden - 0.04f, -3.9f), Erde);
        // die große Pflanze: verschlungener Stamm, breite Blaetter, glimmende Blueten
        Roehre(new(mitte, o.Boden + 0.4f, -8.6f), 5, 0.9f, true, Rost.Darkened(0.2f));
        // drei Straenge winden sich umeinander nach oben, unten laufen sie in Wurzeln aus, oben in Aeste
        for (var i = 0; i < 3; i++)
        {
            Vector3 P(int t) => new(mitte + (MathF.Sin((i * Mathf.Tau / 3) + (t * 0.55f)) * (0.95f - (0.05f * t))), o.Boden + 0.4f + (t * 1.05f), -8.5f + (MathF.Cos((i * Mathf.Tau / 3) + (t * 0.55f)) * 0.6f));
            Strang(1.05f, 0.62f, [.. Enumerable.Range(0, 9).Select(P)]);
            Strang(0.6f, 0.2f, P(8), P(8) + new Vector3((i - 1) * 1.5f, 1.3f, 0), P(8) + new Vector3((i - 1) * 3.2f, 2, 0));
        }
        foreach (var lang in new[] { -4.2f, -2.4f, 2.6f, 4 })
        {
            Strang(0.7f, 0.16f, new(mitte + (lang * 0.15f), o.Boden + 2.6f, -8), new(mitte + (lang * 0.45f), o.Boden + 1.4f, -7.3f), new(mitte + lang, o.Boden + 0.8f, -6.8f));
        }
        var (hell, dunkel) = (new Blattwerk(), new Blattwerk());
        for (var i = 0; i < 26; i++)
        {
            var fuss = new Vector3(mitte + (5.6f * (Wuerfel(i, 1) - 0.5f)), o.Boden + 7 + (4.4f * Wuerfel(i, 2)), -8 + (0.05f * i));
            (i % 2 == 0 ? hell : dunkel).Blatt(fuss, Strahl(-130 + (10.4f * i), 3.8f + (1.8f * Wuerfel(i, 3)), 0.4f), 0.75f, 1.7f, 4);
        }
        Laubwerk(mitte, dunkel, Tief);
        Laubwerk(mitte, hell, Laub);
        for (var i = 0; i < 6; i++)
        {
            Blume(mitte - 5 + (2 * i), o.Boden + 5 + (3.4f * Wuerfel(i, 5)), -6.5f, 2.2f, i % 2 == 0 ? Rosa : new("f2c14e"));
        }
        foreach (var (x, _, nr) in Felder(von, bis, 4.5f))
        {
            if (Math.Abs(x - mitte) > 5)
            {
                Farn(x, o.Boden, -6, 2.6f + Wuerfel(x));
                Fels(x + 1.6f, o.Boden, -7.4f, 1 + Wuerfel(x, 1));
            }
            if (nr % 2 == 0)
            {
                Pilz(x + 1.8f, o.Boden, -4.6f, 0.8f + Wuerfel(x, 2), 0.6f, Pilzrot);
            }
        }
    }

    /// <summary>
    /// Zeichen der Station an einem niedrigen Durchlass: eine Figur, die darunter hindurchrutscht, und ein Pfeil. Keine Schrift und keine Taste (Nico 24.12.2026).
    /// </summary>
    private void Rutschzeichen(Sperre s, float z)
    {
        var (x, y) = (s.Von + Math.Min(0.95f, (s.Bis - s.Von) / 2), s.Unten + 1.05f);
        Quader(new(x - 0.7f, y - 0.55f, z - 0.08f), new(x + 0.7f, y + 0.55f, z), Gelb);
        void Strich(float ax, float ay, float bx, float by, float dick)
        {
            var (a, b) = (new Vector3(x + ax, y + ay, z + 0.02f), new Vector3(x + bx, y + by, z + 0.02f));
            var d = b - a;
            Schraeg((a + b) / 2, new(d.Length(), dick, 0.03f), 0, Mathf.RadToDeg(MathF.Atan2(d.Y, d.X)), Dunkel);
        }
        Form(new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.11f, Height = 0.03f, RadialSegments = 12, Rings = 1 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), new(x - 0.4f, y + 0.1f, z + 0.02f)), Dunkel);
        Strich(-0.36f, -0.05f, -0.05f, -0.24f, 0.15f);
        Strich(-0.05f, -0.24f, 0.42f, -0.26f, 0.11f);
        Strich(-0.05f, -0.24f, 0.16f, -0.08f, 0.1f);
        Strich(0.16f, -0.08f, 0.3f, -0.26f, 0.09f);
        // der Balken darueber
        Strich(-0.55f, 0.36f, 0.55f, 0.36f, 0.14f);
    }
}
