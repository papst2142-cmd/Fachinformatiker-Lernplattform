using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Wohnquartier (Level 1-3, Weisungen ARK-25a und ARK-27, Nico „Dinge, die erzaehlt werden, auch erlebbar“): Kantine, die Zimmer der Besatzung, die
/// Kapselhalle und der Leitstand mit dem leeren Pult. Wie alle Orte fest und in denselben Netzen, ein Ort kostet keinen Zeichenaufruf.
/// </summary>
internal sealed partial class Station
{
    private static readonly Color Holzhell = new("b08a5e"), Weiss = new("e4e8ee"), Kaffee = new("4a2c1a"), Decken = new("6b5b8a");

    /// <summary>Farbe an Tuer und Bettdecke: so erkennt man, wem das Zimmer gehoert (wie die Namen auf den Tablets).</summary>
    private static Color Bewohner(string art) => art switch
    {
        "zimmer_falk" => Blau,
        "zimmer_tarek" => new("d07a2c"),
        "zimmer_mira" => Gruen,
        _ => new("5b4a78"),
    };

    /// <summary>Kantine: Essensausgabe am Anfang, lange Tische mit Baenken, stehengelassenes Geschirr, Tareks Kaffeebecher, runde Fenster zum All.</summary>
    private void Kantine(Ort o, float von, float bis)
    {
        var y = o.Boden;
        // Fussboden bis an die Rueckwand, sonst sieht man unten das All durch
        Quader(new(von, y - 0.3f, -7), new(bis, y - 0.02f, -2), Holzhell.Darkened(0.45f));
        foreach (var (x, breit, nr) in Felder(von, bis, 6))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, y + (i * 2), -7, breit, 2, i == 0 ? _ton.Darkened(0.25f) : _ton);
            }
            Quader(new(x - (breit / 2) - 0.15f, y, -6.9f), new(x - (breit / 2) + 0.15f, y + 8, -6.5f), Holzhell.Darkened(0.2f));
            if (nr % 2 == 1 && x > von + 13)
            {
                // rundes Fenster: Ring aus zwoelf Stuecken, dahinter das All
                var m = new Vector3(x, y + 4.6f, -6.4f);
                for (var i = 0; i < 12; i++)
                {
                    var w = i * 30;
                    Schraeg(m + new Vector3(MathF.Cos(Mathf.DegToRad(w)) * 1.5f, MathF.Sin(Mathf.DegToRad(w)) * 1.5f, 0), new(0.4f, 0.85f, 0.4f), 0, w, Hell);
                }
                Quader(m - new Vector3(1.3f, 1.3f, 0.65f), m + new Vector3(1.3f, 1.3f, -0.5f), new("0a1022"));
                for (var s = 0; s < 5; s++)
                {
                    Quader(m + new Vector3((Wuerfel(x, s) * 2) - 1, (Wuerfel(x, s + 3) * 2) - 1, -0.48f), m + new Vector3((Wuerfel(x, s) * 2) - 0.94f, (Wuerfel(x, s + 3) * 2) - 0.94f, -0.46f), Colors.White);
                }
            }
        }
        // Essensausgabe: Theke mit Glas, Toepfe, Tablettstapel, die Kaffeemaschine, darueber die Tafel mit dem Speiseplan
        var a = von + 2;
        Quader(new(a, y, -5.4f), new(a + 9, y + 1.15f, -4.2f), Stahl);
        Quader(new(a - 0.1f, y + 1.15f, -5.5f), new(a + 9.1f, y + 1.3f, -4.1f), Hell);
        Leiste(new(a, y + 1.95f, -4.25f), new(a + 9, y + 2.05f, -4.15f));
        for (var i = 0; i < 4; i++)
        {
            Roehre(new(a + 1.2f + (i * 1.6f), y + 1.6f, -4.9f), 0.45f, 0.6f, true, i % 2 == 0 ? Hell : Stahl.Lightened(0.2f));
        }
        for (var i = 0; i < 6; i++)
        {
            Quader(new(a + 7.4f, y + 1.3f + (i * 0.07f), -5.2f), new(a + 8.6f, y + 1.35f + (i * 0.07f), -4.4f), i % 2 == 0 ? Rot : Rot.Darkened(0.2f));
        }
        Quader(new(a + 1, y + 3.1f, -6.45f), new(a + 8, y + 5.3f, -6.35f), new("1c2a24"));
        for (var z = 0; z < 4; z++)
        {
            Quader(new(a + 1.5f, y + 4.8f - (z * 0.45f), -6.35f), new(a + 2.8f + (3.6f * Wuerfel(a, z)), y + 4.95f - (z * 0.45f), -6.3f), z == 0 ? Gelb : Weiss);
        }
        Quader(new(a + 9.6f, y, -5.6f), new(a + 11, y + 1.9f, -4.6f), Stahl.Darkened(0.2f));
        Kasten(Lampe, new("ff4a3a"), new(a + 9.8f, y + 1.5f, -4.62f), new(a + 10, y + 1.65f, -4.58f));
        // Tische mit Baenken; an jedem steht noch etwas, die Besatzung ist mitten im Fruehstueck aufgestanden
        var tisch = 0;
        foreach (var (x, _, nr) in Felder(a + 14, bis - 2, 8))
        {
            Quader(new(x - 2.6f, y + 0.95f, -5.6f), new(x + 2.6f, y + 1.1f, -3.4f), Holzhell);
            foreach (var s in new[] { -2.2f, 2.1f })
            {
                Quader(new(x + s, y, -4.6f), new(x + s + 0.12f, y + 0.95f, -4.4f), Dunkel);
            }
            Quader(new(x - 2.4f, y + 0.5f, -6.4f), new(x + 2.4f, y + 0.62f, -5.8f), Holzhell.Darkened(0.25f));
            // vor dem Tisch ein umgestossener Stuhl: wer weglaeuft, raeumt nicht auf
            if (nr % 2 == 1)
            {
                Schraeg(new(x + 1.4f, y + 0.25f, -3.1f), new(0.7f, 0.08f, 0.7f), 0, 80, Holzhell.Darkened(0.3f));
                Schraeg(new(x + 1.9f, y + 0.05f, -3.1f), new(0.8f, 0.08f, 0.7f), 0, 10, Holzhell.Darkened(0.3f));
            }
            for (var i = 0; i < 4; i++)
            {
                var px = x - 1.9f + (i * 1.25f) + (0.3f * Wuerfel(x, i));
                Form(new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.24f, Height = 0.06f, RadialSegments = 12, Rings = 1 }, new(Basis.Identity, new(px, y + 1.14f, -4.9f + (0.9f * Wuerfel(x, i + 4)))), Weiss);
            }
            if (tisch++ == 1)
            {
                // Tareks Becher: weiss mit oranger Linie, der Kaffee ist noch halb voll (Tablet in 1-1)
                var b = new Vector3(x + 1.2f, y + 1.3f, -3.9f);
                Roehre(b, 0.17f, 0.4f, false, Weiss);
                Form(new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.15f, Height = 0.02f, RadialSegments = 10, Rings = 1 }, new(Basis.Identity, b + new Vector3(0, 0.05f, 0)), Kaffee);
                Quader(b + new Vector3(-0.18f, -0.05f, -0.18f), b + new Vector3(0.18f, 0.02f, 0.18f), Bewohner("zimmer_tarek"));
                Quader(b + new Vector3(0.17f, -0.1f, -0.03f), b + new Vector3(0.28f, 0.12f, 0.03f), Weiss);
            }
        }
        // am letzten Tisch ein abgedeckter Teller vor einem freien Platz: der Teller, den Mira ihm jeden Abend hinstellt (Tablet in 3-1)
        var ende = Felder(a + 14, bis - 2, 8).Last().X;
        Form(new SphereMesh { Radius = 0.45f, Height = 0.45f, IsHemisphere = true, RadialSegments = 12, Rings = 4 }, new(Basis.Identity, new(ende + 2.1f, y + 1.12f, -4.4f)), Hell);
    }

    /// <summary>Zimmer der Besatzung, aufgeschnitten wie ein Puppenhaus: Bett, Schreibtisch, Regal und was zu dem Menschen gehoert.</summary>
    private void Zimmer(Ort o, float von, float bis)
    {
        var (y, farbe) = (o.Boden, Bewohner(o.Art));
        Quader(new(von, y - 0.3f, -7), new(bis, y - 0.02f, -2), Stahl.Darkened(0.35f));
        foreach (var (x, breit, _) in Felder(von, bis, 5))
        {
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, y + (i * 2), -7, breit, 2, i == 3 ? _ton.Darkened(0.3f) : _ton);
            }
        }
        // Trennwaende links und rechts, an der Tuerseite das Namensschild in der Farbe des Bewohners
        foreach (var w in new[] { o.Von, o.Bis })
        {
            Quader(new(w - 0.25f, y, -7), new(w + 0.25f, y + 7, -2.2f), Hell.Darkened(0.15f));
        }
        Quader(new(o.Von + 0.3f, y + 3.6f, -6.9f), new(o.Von + 2.2f, y + 4.2f, -6.8f), farbe);
        Leiste(new(o.Von + 0.3f, y + 3.5f, -6.82f), new(o.Von + 2.2f, y + 3.56f, -6.78f));
        if (o.Art == "zimmer_n")
        {
            NachtweihsTuer(o, y);
            return;
        }
        // Bett an der Rueckwand
        var bx = o.Von + 2.4f;
        Quader(new(bx, y, -6.8f), new(bx + 4.4f, y + 0.6f, -4.6f), Holzhell.Darkened(0.2f));
        Quader(new(bx + 0.1f, y + 0.6f, -6.7f), new(bx + 4.3f, y + 0.9f, -4.7f), Weiss);
        Quader(new(bx + 1.4f, y + 0.9f, -6.72f), new(bx + 4.32f, y + 1.02f, -4.66f), farbe);
        Quader(new(bx + 0.2f, y + 0.9f, -6.6f), new(bx + 1.2f, y + 1.15f, -5.2f), Weiss.Darkened(0.05f));
        // Schreibtisch mit Rechner
        var t = o.Bis - 6.2f;
        Quader(new(t, y + 1.1f, -6.6f), new(t + 3.2f, y + 1.25f, -5.2f), Holzhell);
        foreach (var s in new[] { 0.1f, 2.95f })
        {
            Quader(new(t + s, y, -6.4f), new(t + s + 0.15f, y + 1.1f, -5.4f), Dunkel);
        }
        Teil("Prop_Computer", t + 1.6f, y + 1.25f, -5.9f, 0, 0.8f, 0.8f, Colors.White);
        switch (o.Art)
        {
            case "zimmer_falk":
                // Leitung: Pinnwand voller Zettel, Dienstplan, Uhr, die Jacke haengt am Haken
                Quader(new(bx + 0.4f, y + 2.6f, -6.9f), new(bx + 4.6f, y + 5, -6.82f), Rost.Darkened(0.35f));
                for (var i = 0; i < 9; i++)
                {
                    var (zx, zy) = (bx + 0.6f + ((i % 5) * 0.8f) + (0.2f * Wuerfel(bx, i)), y + 3 + ((i / 5) * 1) + (0.3f * Wuerfel(bx, i + 9)));
                    Quader(new(zx, zy, -6.82f), new(zx + 0.6f, zy + 0.7f, -6.78f), i == 4 ? Gelb : Weiss);
                }
                Quader(new(t - 0.2f, y + 2.4f, -6.9f), new(t + 3.4f, y + 4.6f, -6.82f), Weiss.Darkened(0.1f));
                for (var r = 0; r < 4; r++)
                {
                    for (var s = 0; s < 6; s++)
                    {
                        Quader(new(t + (s * 0.55f), y + 2.6f + (r * 0.48f), -6.82f), new(t + (s * 0.55f) + 0.45f, y + 2.98f + (r * 0.48f), -6.79f), Wuerfel(s, r) < 0.35f ? Blau.Lightened(0.3f) : Weiss);
                    }
                }
                Form(new CylinderMesh { TopRadius = 0.45f, BottomRadius = 0.45f, Height = 0.08f, RadialSegments = 16, Rings = 1 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), new(t + 1.6f, y + 5.4f, -6.82f)), Weiss);
                Quader(new(t + 1.57f, y + 5.4f, -6.76f), new(t + 1.63f, y + 5.75f, -6.74f), Dunkel);
                Quader(new(t + 1.6f, y + 5.37f, -6.76f), new(t + 1.85f, y + 5.43f, -6.74f), Dunkel);
                Quader(new(o.Bis - 1.4f, y + 2.2f, -6.6f), new(o.Bis - 0.6f, y + 3.9f, -6.2f), Blau);
                break;
            case "zimmer_tarek":
                // Technik: Werkzeug an der Wand, Kabel, auf dem Tisch ein halb gebauter Roboterkopf, die Lampe, die Ping ihm gehalten hat
                Quader(new(bx + 0.4f, y + 2.6f, -6.9f), new(bx + 4.4f, y + 4.4f, -6.82f), Gruen.Darkened(0.35f));
                for (var i = 0; i < 8; i++)
                {
                    var lang = 0.35f + (0.7f * Wuerfel(bx, i));
                    Quader(new(bx + 0.7f + (i * 0.45f), y + 4.2f - lang, -6.82f), new(bx + 0.82f + (i * 0.45f), y + 4.2f, -6.76f), i % 2 == 0 ? Hell : Gelb);
                }
                var kopf = new Vector3(t + 0.6f, y + 1.62f, -5.5f);
                Form(new SphereMesh { Radius = 0.36f, Height = 0.72f, RadialSegments = 12, Rings = 6 }, new(Basis.Identity, kopf), Weiss);
                foreach (var s in new[] { -0.13f, 0.13f })
                {
                    Kasten(Lampe, new("2fd6c8"), kopf + new Vector3(s - 0.07f, 0, 0.32f), kopf + new Vector3(s + 0.07f, 0.12f, 0.36f));
                }
                Roehre(new(t + 2.8f, y + 1.7f, -5.6f), 0.05f, 0.9f, true, Dunkel);
                Schraeg(new(t + 2.6f, y + 2.2f, -5.6f), new(0.5f, 0.25f, 0.3f), 0, 30, Bewohner("zimmer_tarek"));
                for (var i = 0; i < 3; i++)
                {
                    Rohr(bx + 0.3f, o.Bis - 0.5f, y + 6.2f - (i * 0.25f), -6.6f + (i * 0.1f), 0.05f, i == 1 ? Rot : Dunkel);
                }
                Quader(new(o.Bis - 1.6f, y, -6.4f), new(o.Bis - 0.6f, y + 0.7f, -5.6f), Rot);
                break;
            case "zimmer_mira":
                // Gaertnerei: Regal voller Toepfe unter einer Pflanzenlampe, Giesskanne, an der Wand die Gitarre (abends wurde gesungen)
                for (var r = 0; r < 2; r++)
                {
                    var ry = y + 2.4f + (r * 1.6f);
                    Quader(new(bx, ry, -6.8f), new(bx + 4.6f, ry + 0.12f, -6.1f), Holzhell);
                    for (var i = 0; i < 4; i++)
                    {
                        var px = bx + 0.5f + (i * 1.15f);
                        Roehre(new(px, ry + 0.32f, -6.45f), 0.25f, 0.42f, true, Rost);
                        if ((i + r) % 2 == 0)
                        {
                            Staude(px, ry + 0.5f, -6.4f, 1.1f, i == 0 ? Rot : null);
                        }
                        else
                        {
                            Blume(px, ry + 0.5f, -6.4f, 0.9f, i % 3 == 0 ? Rosa : Gelb);
                        }
                    }
                    Kasten(Lampe, new("c070ff"), new(bx, ry + 1.35f, -6.6f), new(bx + 4.6f, ry + 1.45f, -6.2f));
                }
                Farn(t - 0.8f, y, -5.8f, 1.8f);
                Roehre(new(o.Bis - 1.2f, y + 0.35f, -4.8f), 0.3f, 0.7f, true, Gruen.Lightened(0.2f));
                Schraeg(new(o.Bis - 0.75f, y + 0.6f, -4.8f), new(0.6f, 0.08f, 0.08f), 0, 35, Gruen.Lightened(0.2f));
                // Gitarre: zwei Kreise und ein Hals
                var g = new Vector3(t + 1.6f, y + 3.4f, -6.75f);
                var steh = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
                Form(new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.12f, RadialSegments = 14, Rings = 1 }, new(steh, g), Holzhell.Darkened(0.1f));
                Form(new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.38f, Height = 0.12f, RadialSegments = 14, Rings = 1 }, new(steh, g + new Vector3(0, 0.65f, 0)), Holzhell.Darkened(0.1f));
                Quader(g + new Vector3(-0.07f, 0.6f, 0), g + new Vector3(0.07f, 1.9f, 0.08f), Kaffee);
                break;
        }
    }

    /// <summary>Nachtweihs Zimmer bleibt zu: nur die Tuer mit kleinem dunklem Fenster und sein Schild, keine Hinweise von innen (so spaet wie moeglich).</summary>
    private void NachtweihsTuer(Ort o, float y)
    {
        Quader(new(o.Von + 0.25f, y, -3.2f), new(o.Bis - 0.25f, y + 7, -2.9f), Stahl.Darkened(0.25f));
        var m = (o.Von + o.Bis) / 2;
        Quader(new(m - 1.1f, y, -2.95f), new(m + 1.1f, y + 3.6f, -2.75f), Stahl);
        Quader(new(m - 0.4f, y + 2.3f, -2.78f), new(m + 0.4f, y + 3, -2.7f), new("0a1022"));
        Kasten(Lampe, new("ff4a3a"), new(m + 0.7f, y + 1.6f, -2.76f), new(m + 0.85f, y + 1.8f, -2.7f));
        Quader(new(m - 0.8f, y + 3.9f, -2.9f), new(m + 0.8f, y + 4.4f, -2.8f), Bewohner(o.Art));
    }

    /// <summary>Kapselhalle: fuenf runde Startrohre an der Rueckwand, vier leer mit offener Klappe, in einem haengt noch eine Kapsel (die fuer den, der geblieben ist).</summary>
    private void Kapselhalle(Ort o, float von, float bis)
    {
        var y = o.Boden;
        Hinten(o, von, bis, false);
        var felder = Felder(o.Von + 2, o.Bis - 2, 8).ToList();
        foreach (var (x, _, nr) in felder)
        {
            var m = new Vector3(x, y + 4.2f, -9.6f);
            for (var i = 0; i < 12; i++)
            {
                var w = i * 30;
                Schraeg(m + new Vector3(MathF.Cos(Mathf.DegToRad(w)) * 2.4f, MathF.Sin(Mathf.DegToRad(w)) * 2.4f, 0), new(0.6f, 1.35f, 1.4f), 0, w, i % 3 == 0 ? Gelb : Hell);
            }
            Quader(m - new Vector3(2.1f, 2.1f, 0.7f), m + new Vector3(2.1f, 2.1f, -0.6f), new("0c1226"));
            if (nr == felder.Count - 2)
            {
                // die letzte Kapsel: weiss mit oranger Binde
                Form(new CapsuleMesh { Radius = 1.5f, Height = 4.2f, RadialSegments = 16, Rings = 4 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m + new Vector3(0, 0, 1.2f)), Weiss);
                Form(new CylinderMesh { TopRadius = 1.53f, BottomRadius = 1.53f, Height = 0.4f, RadialSegments = 16, Rings = 1 }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), m + new Vector3(0, 0, 1.6f)), new("e0702a"));
                Kasten(Lampe, new("2fd6c8"), m + new Vector3(-0.5f, -0.3f, 3.25f), m + new Vector3(0.5f, 0.3f, 3.3f));
            }
            else
            {
                // offene Klappe nach unten geklappt, rote Lampe: leer, abgeflogen
                Schraeg(m + new Vector3(0, -2.9f, 1.4f), new(3.4f, 0.2f, 2.6f), 0, 0, Hell.Darkened(0.2f));
                Kasten(Notlicht, Colors.White, m + new Vector3(-0.3f, 2.8f, 0.6f), m + new Vector3(0.3f, 3.1f, 0.8f));
            }
            Quader(new(x - 2.6f, y, -9.4f), new(x + 2.6f, y + 0.4f, -6), Stahl.Darkened(0.3f));
            Quader(new(x - 2.6f, y + 0.4f, -6.2f), new(x + 2.6f, y + 0.55f, -6), Gelb);
        }
        Rohr(von, bis, y + 9.4f, -8, 0.4f, Stahl);
    }

    /// <summary>
    /// Leitstand: das Pult, an dem bei der dritten Stoerung niemand sass (Tablets in 2-2 und 2-3). Der Stuhl steht leer und weggedreht, die Bildschirme sind rot,
    /// darueber die grosse Uhr: Punkt drei.
    /// </summary>
    private void Leitstand(Ort o, float von, float bis)
    {
        var y = o.Boden;
        foreach (var (x, breit, nr) in Felder(von, bis))
        {
            Flaeche(x, y - 1, -6.4f, breit, 2, _ton);
            // geschlossene Wand: ein Leitstand hat kein Fenster wie die Kanzel, die Uhr haengt an der Wand
            for (var i = 0; i < 4; i++)
            {
                Flaeche(x, y + 1 + (i * 2), -6.4f, breit, 2, _ton.Darkened(i == 0 ? 0.1f : 0.2f));
            }
            Flaeche(x, y + 9.4f, -6.4f, breit, 3, _ton);
            Quader(new(x - (breit / 2), y + 0.9f, -6.5f), new(x + (breit / 2), y + 1.1f, -5.8f), Hell);
            if (nr % 2 == 0)
            {
                Schraeg(new(x - (breit / 2), y + 4.4f, -6.2f), new(0.28f, 7, 0.4f), 0, 12, Hell);
            }
        }
        // das grosse Pult in der Mitte, fuenf Bildschirme mit rotem Bild
        var m = ((o.Von + o.Bis) / 2) - 4;
        Quader(new(m - 4, y, -5.6f), new(m + 4, y + 0.95f, -4.4f), Stahl);
        Schraeg(new(m, y + 1.05f, -5), new(8.1f, 0.1f, 1.2f), 22, 0, Hell);
        for (var i = -2; i <= 2; i++)
        {
            Quader(new(m + (i * 1.55f) - 0.7f, y + 1.3f, -5.75f), new(m + (i * 1.55f) + 0.7f, y + 2.3f, -5.65f), Dunkel);
            Kasten(Lampe, new("e0403a"), new(m + (i * 1.55f) - 0.6f, y + 1.4f, -5.66f), new(m + (i * 1.55f) + 0.6f, y + 2.2f, -5.6f));
        }
        // der leere Stuhl, vom Pult weggedreht
        var st = new Vector3(m + 1.2f, y, -3.6f);
        Roehre(st + new Vector3(0, 0.3f, 0), 0.06f, 0.6f, true, Dunkel);
        Quader(st + new Vector3(-0.45f, 0.05f, -0.45f), st + new Vector3(0.45f, 0.12f, 0.45f), Dunkel);
        Schraeg(st + new Vector3(0, 0.66f, 0), new(0.9f, 0.14f, 0.85f), 0, 0, Blau.Darkened(0.2f));
        Schraeg(st + new Vector3(0.48f, 1.2f, 0), new(0.14f, 1.0f, 0.85f), 0, -12, Blau.Darkened(0.2f));
        // die Uhr: weisses Zifferblatt, zwoelf Striche, Stundenzeiger auf drei, Minutenzeiger auf zwoelf
        var u = new Vector3(m, y + 5.8f, -6.3f);
        var steh = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
        Form(new CylinderMesh { TopRadius = 1.25f, BottomRadius = 1.25f, Height = 0.12f, RadialSegments = 24, Rings = 1 }, new(steh, u), Weiss);
        Form(new CylinderMesh { TopRadius = 1.38f, BottomRadius = 1.38f, Height = 0.1f, RadialSegments = 24, Rings = 1 }, new(steh, u - new Vector3(0, 0, 0.04f)), Stahl);
        for (var i = 0; i < 12; i++)
        {
            var w = i * Mathf.Tau / 12;
            Schraeg(u + new Vector3(MathF.Sin(w) * 1.05f, MathF.Cos(w) * 1.05f, 0.08f), new(0.07f, i % 3 == 0 ? 0.28f : 0.16f, 0.04f), 0, -Mathf.RadToDeg(w), Dunkel);
        }
        Quader(u + new Vector3(-0.05f, -0.05f, 0.07f), u + new Vector3(0.62f, 0.05f, 0.1f), Dunkel);
        Quader(u + new Vector3(-0.035f, -0.05f, 0.1f), u + new Vector3(0.035f, 0.95f, 0.12f), Dunkel);
        Form(new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.09f, Height = 0.08f, RadialSegments = 10, Rings = 1 }, new(steh, u + new Vector3(0, 0, 0.13f)), Rot);
        Quader(new(von, y + 7.6f, -6.5f), new(bis, y + 8, -5.6f), Hell);
    }
}
