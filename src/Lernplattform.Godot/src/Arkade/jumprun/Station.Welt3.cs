using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Die Orte der dritten Welt „Reaktor“ und der Kernraum (Konzept Kapitel 6: dunkel, rotes Notlicht), dazu Dampfventile und Stoersender.</summary>
internal sealed partial class Station
{
    private static readonly Color Glut = new("ff6a2a"), Kaelte = new("5fc8ff"), Gussstahl = new("463f4c");

    /// <summary>Reaktorgang: schwere Platten, dahinter schmale Fenster, durch die es gluet, und dicke Leitungen unter der Decke.</summary>
    private void Reaktorgang(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 4; i++)
            {
                if (i != 1)
                {
                    Flaeche(x, o.Boden + (i * 2), -3.8f, breit, 2, _ton.Darkened(0.1f));
                }
            }
            var l = x - (breit / 2);
            Flaeche(x, o.Boden + 2, -4.6f, breit, 2, Gussstahl);
            // Fensterschlitze zum Reaktor
            for (var i = 0; i < 3; i++)
            {
                var fx = l + (breit * (0.24f + (0.26f * i)));
                Kasten(Glimmen, Glut.Darkened(0.15f * i), new(fx - 0.3f, o.Boden + 2.35f, -4.5f), new(fx + 0.3f, o.Boden + 3.6f, -4.4f));
            }
            Quader(new(l - 0.35f, o.Boden, -4.6f), new(l + 0.35f, o.Boden + 8, -3.2f), Gussstahl);
            Schraeg(new(l, o.Boden + 0.5f, -3.15f), new(0.9f, 1, 0.5f), 20, 0, Gussstahl.Lightened(0.1f));
            if (nr % 2 == 0)
            {
                for (var i = 0; i < 3; i++)
                {
                    Schraeg(new(l, o.Boden + 1.7f + (i * 0.5f), -3.17f), new(0.75f, 0.2f, 0.06f), 0, 30, Gelb);
                }
            }
        }
        Rohr(von, bis, o.Boden + 6.9f, -3.1f, 0.4f, Rot.Darkened(0.2f));
        Rohr(von, bis, o.Boden + 6.1f, -3.2f, 0.22f, Stahl);
        Rohr(von, bis, o.Boden + 5.6f, -3.3f, 0.16f, Gelb.Darkened(0.2f));
    }

    /// <summary>Meilerhalle: hinten stehen die Meiler, hohe Saeulen mit gluehenden Ringen, darueber haengen die Regelstaebe.</summary>
    private void Meilerhalle(Ort o, float von, float bis)
    {
        Hinten(o, von, bis, false);
        foreach (var (x, _, nr) in Felder(von, bis, 9))
        {
            var dick = 1.9f + (0.5f * Wuerfel(x));
            Roehre(new(x, o.Boden + 5.2f, -9), dick, 10.4f, true, Gussstahl);
            for (var i = 0; i < 4; i++)
            {
                var y = o.Boden + 1.8f + (i * 2.1f);
                Form(new CylinderMesh { TopRadius = dick + 0.08f, BottomRadius = dick + 0.08f, Height = 0.3f, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.Identity, new(x, y, -9)), i == (nr % 4) ? new("ffb060") : Glut, Glimmen);
                Roehre(new(x, y + 0.5f, -9), dick + 0.25f, 0.4f, true, Stahl);
            }
            for (var i = -1; i <= 1; i++)
            {
                // Regelstaebe, verschieden tief eingefahren
                Roehre(new(x + (i * 0.9f), o.Boden + 12.4f + Wuerfel(x, i), -9), 0.22f, 4.5f, false, Hell);
            }
            Quader(new(x - 4.6f, o.Boden, -7.4f), new(x - 3.9f, o.Boden + 13, -6.7f), Gussstahl);
            Leiste(new(x - 4.3f, o.Boden + 1.2f, -6.7f), new(x - 4.2f, o.Boden + 6, -6.65f));
        }
        Quader(new(von, o.Boden + 7.4f, -7.2f), new(bis, o.Boden + 7.6f, -5.9f), Stahl);
        Gelaender(von, bis, o.Boden + 7.6f, -6);
        Rohr(von, bis, o.Boden + 11, -7.2f, 0.5f, Rot.Darkened(0.3f));
    }

    /// <summary>Wartungsstollen: roher Fels mit Stuetzen, Kabel haengen durch, an den Waenden Faesser und Warnschilder.</summary>
    private void Stollen(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            var l = x - (breit / 2);
            for (var i = 0; i < 6; i++)
            {
                // Felswand aus versetzten, gekippten Platten
                var w = Wuerfel(x, i);
                Schraeg(new(x + (0.4f * (w - 0.5f)), o.Boden + 0.9f + (i * 2), -5.4f - (0.7f * w)), new(breit + 0.9f, 2.5f, 1.6f), (w * 22) - 11, (Wuerfel(x, i + 9) * 14) - 7, _ton.Darkened(0.35f + (0.25f * w)));
            }
            Quader(new(l - 0.18f, o.Boden, -4.2f), new(l + 0.18f, o.Boden + 8.4f, -3.8f), Rost.Darkened(0.2f));
            Schraeg(new(l + 0.7f, o.Boden + 7.6f, -4), new(0.24f, 2, 0.24f), 0, -45, Rost.Darkened(0.2f));
            Schraeg(new(l - 0.7f, o.Boden + 7.6f, -4), new(0.24f, 2, 0.24f), 0, 45, Rost.Darkened(0.2f));
            Kette(0.07f, 0.07f, Dunkel, new(l, o.Boden + 6.6f, -3.7f), new(x, o.Boden + 5.7f - (0.5f * Wuerfel(x)), -3.7f), new(l + breit, o.Boden + 6.6f, -3.7f));
            if (nr % 3 == 0)
            {
                foreach (var i in new[] { 0, 1 })
                {
                    Roehre(new(x + (i * 0.85f), o.Boden + 0.55f, -3.7f), 0.38f, 1.1f, true, i == 0 ? Gelb : Rot);
                    Roehre(new(x + (i * 0.85f), o.Boden + 0.7f, -3.7f), 0.4f, 0.12f, false, Dunkel);
                }
            }
            else if (nr % 3 == 1)
            {
                // Warnschild: Dreieck
                Form(new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.62f, Height = 0.08f, RadialSegments = 3, Rings = 1 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), new(x, o.Boden + 2.9f, -4)), Gelb);
                Quader(new(x - 0.06f, o.Boden + 2.75f, -3.95f), new(x + 0.06f, o.Boden + 3.25f, -3.9f), Dunkel);
                Quader(new(x - 0.06f, o.Boden + 2.6f, -3.95f), new(x + 0.06f, o.Boden + 2.69f, -3.9f), Dunkel);
            }
        }
        // hinter den Felsplatten soll man nirgends ins All sehen
        Quader(new(von, o.Boden - 2, -8), new(bis, o.Boden + 16, -7.8f), Gussstahl.Darkened(0.55f));
        Quader(new(von, o.Boden - 0.4f, -7.8f), new(bis, o.Boden - 0.04f, -3.9f), _ton.Darkened(0.6f));
        Quader(new(von, o.Boden + 8.4f, -4.4f), new(bis, o.Boden + 8.7f, -3.6f), Rost.Darkened(0.3f));
    }

    /// <summary>Kuehlkreis: riesige bereifte Rohre laufen quer, dazwischen Kuehltuerme mit kaltem Licht.</summary>
    private void Kuehlkreis(Ort o, float von, float bis)
    {
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            for (var i = 0; i < 6; i++)
            {
                Flaeche(x, o.Boden + (i * 2), -8.4f, breit, 2, _ton.Darkened(0.25f));
            }
            var l = x - (breit / 2);
            if (nr % 2 == 0)
            {
                // Halterung der Rohre
                Quader(new(l - 0.2f, o.Boden, -6.9f), new(l + 0.2f, o.Boden + 9.2f, -6.4f), Stahl.Darkened(0.2f));
            }
            else if (nr % 4 == 1)
            {
                Roehre(new(x, o.Boden + 2.3f, -4.9f), 0.95f, 4.6f, true, Hell);
                for (var i = 0; i < 3; i++)
                {
                    Form(new CylinderMesh { TopRadius = 0.98f, BottomRadius = 0.98f, Height = 0.16f, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.Identity, new(x, o.Boden + 1.1f + (i * 1.3f), -4.9f)), Kaelte, Glimmen);
                }
                Zahnrad(new(x, o.Boden + 2.5f, -3.7f), 0.42f, Rot);
            }
        }
        Rohr(von, bis, o.Boden + 8.2f, -5.6f, 0.95f, Hell.Darkened(0.1f));
        Rohr(von, bis, o.Boden + 5.7f, -6, 0.7f, Blau.Lightened(0.15f));
        Rohr(von, bis, o.Boden + 0.8f, -6.2f, 0.6f, Hell.Darkened(0.25f));
        foreach (var (x, _, _) in Felder(von, bis, 2))
        {
            // Eiszapfen
            Form(new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.01f, Height = 0.5f + (0.8f * Wuerfel(x)), RadialSegments = 5, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.Identity, new(x + Wuerfel(x, 1), o.Boden + 7, -5.1f)), new("cfeeff"));
        }
    }

    /// <summary>Torhalle vor dem Reaktor: in der Rueckwand das runde Tor, groeßer als ein Haus, mit Riegeln und gluehender Mitte.</summary>
    private void Torhalle(Ort o, float von, float bis)
    {
        Hinten(o, von, bis, false);
        var mitte = new Vector3((o.Von + o.Bis) / 2, o.Boden + 7, -11.6f);
        var flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        foreach (var (radius, tief, farbe, schicht) in new[] { (7.4f, 1.2f, Gussstahl, -1), (6.5f, 1.6f, Stahl, -1), (4.6f, 1.9f, Gussstahl.Lightened(0.08f), -1), (1.9f, 2.2f, Glut, Glimmen), (1.5f, 2.5f, Gussstahl, -1) })
        {
            Form(new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = tief, RadialSegments = 32, Rings = 1, CapBottom = false }, new(flach, mitte), farbe, schicht);
        }
        for (var i = 0; i < 12; i++)
        {
            var w = i * Mathf.Tau / 12;
            var strahl = new Vector3(MathF.Cos(w), MathF.Sin(w), 0);
            Schraeg(mitte + (strahl * 6.9f) + new Vector3(0, 0, 0.9f), new(1.5f, 0.8f, 0.7f), 0, Mathf.RadToDeg(w), i % 3 == 0 ? Gelb : Hell.Darkened(0.2f));
            if (i % 2 == 0)
            {
                Schraeg(mitte + (strahl * 3.2f) + new Vector3(0, 0, 1.1f), new(2.3f, 0.5f, 0.3f), 0, Mathf.RadToDeg(w), Stahl.Darkened(0.2f));
            }
        }
        foreach (var x in new[] { o.Von + 3.5f, o.Bis - 3.5f })
        {
            Saeule(x, o.Boden, -7, 1.6f, 15);
            Kasten(Glimmen, Glut, new(x - 0.4f, o.Boden + 8, -6.2f), new(x + 0.4f, o.Boden + 8.5f, -6.1f));
        }
        Gelaender(von, bis, o.Boden, -5.4f);
    }

    /// <summary>Kernraum: runde Halle, deren Rippen auf NULL zulaufen; Kabel haengen von der Decke zu ihm hin.</summary>
    private void Kernraum(Ort o, float von, float bis)
    {
        var mitte = (o.Von + o.Bis) / 2;
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            // je weiter außen, desto naeher rueckt die Wand: der Raum ist rund
            var z = -11.5f + (4.2f * MathF.Pow(Math.Min(1, Math.Abs(x - mitte) / 22), 2));
            for (var i = 0; i < 8; i++)
            {
                Flaeche(x, o.Boden + (i * 2), z, breit + 0.1f, 2, _ton.Darkened(i % 2 == 0 ? 0.15f : 0.32f));
            }
            Quader(new(x - (breit / 2) - 0.22f, o.Boden, z), new(x - (breit / 2) + 0.22f, o.Boden + 16, z + 0.7f), Gussstahl);
            if (nr % 2 == 0)
            {
                Kasten(Glimmen, Glut.Darkened(0.35f), new(x - 0.9f, o.Boden + 3.2f, z + 0.05f), new(x + 0.9f, o.Boden + 3.42f, z + 0.12f));
                Kette(0.2f, 0.12f, Dunkel.Lightened(0.08f), new(x, o.Boden + 16, z + 1.2f), new(Mathf.Lerp(x, mitte, 0.35f), o.Boden + 11.4f, z + 2), new(Mathf.Lerp(x, mitte, 0.7f), o.Boden + 11 - (0.05f * Math.Abs(x - mitte)), -4.6f), new(Mathf.Lerp(x, mitte, 0.88f), o.Boden + 8.2f, -3.4f));
            }
        }
        // Sockel unter dem Ring
        Roehre(new(mitte - 2, o.Boden + 0.35f, -5.6f), 3.4f, 0.7f, true, Gussstahl);
        Roehre(new(mitte - 2, o.Boden + 0.9f, -5.6f), 2.4f, 0.5f, true, Stahl.Darkened(0.3f));
        Quader(new(von, o.Boden - 0.3f, -12), new(bis, o.Boden - 0.04f, -3.9f), Gussstahl.Darkened(0.3f));
    }

    /// <summary>Undichtes Ventil im Boden, aus dem der Dampf kommt: gelb-dunkler Ring um das Loch, dahinter das Rohr mit Handrad.</summary>
    private void Ventil(Dampf d)
    {
        Unter(d.X);
        for (var i = 0; i < 8; i++)
        {
            var w = i * Mathf.Tau / 8;
            Quader(new(d.X + (0.52f * MathF.Cos(w)) - 0.15f, d.Y, (0.9f * MathF.Sin(w)) - 0.18f), new(d.X + (0.52f * MathF.Cos(w)) + 0.15f, d.Y + 0.09f, (0.9f * MathF.Sin(w)) + 0.18f), i % 2 == 0 ? Gelb : Dunkel);
        }
        Quader(new(d.X - 0.38f, d.Y, -0.7f), new(d.X + 0.38f, d.Y + 0.03f, 0.7f), new("0c0f18"));
        Roehre(new(d.X, d.Y + 0.7f, -2.5f), 0.26f, 1.4f, true, Hell);
        // Handrad: Reifen mit Kreuz, kein grosses Zahnrad (das sah wie eine Zielscheibe aus)
        var rad = new Vector3(d.X, d.Y + 0.95f, -2.15f);
        Form(new TorusMesh { InnerRadius = 0.15f, OuterRadius = 0.21f, Rings = 14, RingSegments = 5 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), rad), Rot);
        Quader(rad - new Vector3(0.17f, 0.025f, 0.02f), rad + new Vector3(0.17f, 0.025f, 0.02f), Rot);
        Quader(rad - new Vector3(0.025f, 0.17f, 0.02f), rad + new Vector3(0.025f, 0.17f, 0.02f), Rot);
    }

    /// <summary>Sender des Stoersignals an beiden Enden seines Bereichs: Mast mit roten Ringen.</summary>
    private void Sender(float x)
    {
        var o = Unter(x);
        var y = _boeden.Where(b => x >= b.Von && x <= b.Bis).Select(b => b.Y).DefaultIfEmpty(o.Boden).Max();
        Roehre(new(x, y + 2.3f, -2.6f), 0.12f, 4.6f, true, Gussstahl.Lightened(0.15f));
        Quader(new(x - 0.5f, y, -3), new(x + 0.5f, y + 0.35f, -2.2f), Gussstahl);
        for (var i = 0; i < 3; i++)
        {
            Form(new TorusMesh { InnerRadius = 0.36f + (0.14f * i), OuterRadius = 0.5f + (0.14f * i), Rings = 14, RingSegments = 5 }, new(Basis.Identity, new(x, y + 3 + (i * 0.55f), -2.6f)), new("ff2a1e"), Glimmen);
        }
    }
}
