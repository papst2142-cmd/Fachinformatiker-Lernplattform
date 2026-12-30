using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Weisungen ARK-38/40/42: Kulissen der acht neuen Level (Entwurf JR-23a, von Chat und Nico abgenommen). Alles fest, kein eigener Zeichenaufruf.</summary>
internal sealed partial class Station
{
    private static readonly Color Pappe = new("b88a52"), Erdreich = new("4a3020"), Wurzelholz = new("6b4a2c"), Eis = new("dfeaf4"), Schwarz = new("15171c");

    private void NeuerOrt(Ort o, float von, float bis)
    {
        var y = o.Boden;
        switch (o.Art)
        {
            case "aufzugschacht":
                // Aufzugschacht: Betonwand mit Stockwerksmarken, gelb-schwarze Fuehrungen, Seile von oben
                foreach (var (x, breit, nr) in Felder(von, bis, 4))
                {
                    for (var i = 0; i < 12; i++)
                    {
                        Flaeche(x, y - 8 + (i * 2), -5.6f, breit, 2, new Color("8a8270"));
                    }
                }
                for (var s = y - 8; s < y + 22; s += 6)
                {
                    Quader(new(von, s, -5.5f), new(bis, s + 0.35f, -5.2f), Gelb);
                    for (var x = von; x < bis; x += 1.2f)
                    {
                        Quader(new(x, s + 0.05f, -5.19f), new(x + 0.5f, s + 0.3f, -5.15f), Schwarz);
                    }
                }
                break;
            case "kabelschacht":
                foreach (var (x, breit, nr) in Felder(von, bis, 3))
                {
                    for (var i = 0; i < 14; i++)
                    {
                        Flaeche(x, y - 8 + (i * 2), -5.6f, breit, 2, new Color("5f6a68"));
                    }
                    // senkrechte Kabelbuendel in vier Farben
                    var farben = new[] { Blau, Gelb, Gruen, new Color("d0682a"), Hell };
                    for (var k = 0; k < 7; k++)
                    {
                        Roehre(new(x - 1.1f + (k * 0.3f), y + 6, -5 + ((k % 2) * 0.12f)), 0.1f, 32, false, farben[(k + nr) % farben.Length]);
                    }
                }
                // Kabelpritschen als Leitern quer
                for (var h = y - 6; h < y + 22; h += 3.2f)
                {
                    Quader(new(von, h, -4.9f), new(bis, h + 0.08f, -4.3f), Stahl);
                    for (var x = von; x < bis; x += 0.6f)
                    {
                        Quader(new(x, h + 0.08f, -4.85f), new(x + 0.07f, h + 0.22f, -4.35f), Stahl.Darkened(0.2f));
                    }
                }
                break;
            case "sortieranlage":
                foreach (var (x, breit, nr) in Felder(von, bis, 4))
                {
                    Teil("WallAstra_Straight", x, y, -4, 90, breit / 4);
                    Flaeche(x, y + 5, -6, breit, 3, _ton);
                    // Regal voller Pakete
                    for (var r = 0; r < 3; r++)
                    {
                        Quader(new(x - (breit / 2), y + 1.2f + (r * 1.4f), -3.9f), new(x + (breit / 2), y + 1.3f + (r * 1.4f), -3.1f), Stahl);
                        for (var p = 0; p < 4; p++)
                        {
                            var w = 0.5f + (Wuerfel(x + p, r) * 0.4f);
                            var px = x - (breit / 2) + 0.2f + (p * breit / 4);
                            Quader(new(px, y + 1.3f + (r * 1.4f), -3.8f), new(px + w, y + 1.3f + (r * 1.4f) + (0.4f + (Wuerfel(p, x) * 0.5f)), -3.2f), Pappe.Darkened(Wuerfel(px, r) * 0.3f));
                        }
                    }
                }
                // Laufband oben mit Paketen
                Quader(new(von, y + 6.4f, -2.8f), new(bis, y + 6.6f, -1.8f), Dunkel);
                for (var x = von + 1; x < bis; x += 2.3f)
                {
                    Quader(new(x, y + 6.6f, -2.6f), new(x + 0.8f, y + 7.15f, -2), Pappe);
                }
                break;
            case "wurzelgrund":
            {
                // Erdtunnel: Erde hinten, Decke aus Erde genau an der Decke der Regeln (ARK-55 Fund 4: vorher fest auf 3,2 m,
                // die Regeln haben sie hoeher, die Schilddrohne steckte im Bild darin). Ohne Decke in den Regeln bleibt
                // die Erde hinter der Spielebene, damit nichts Festes aussieht, was keins ist.
                var d = o.Decke > 0 ? o.Decke : 3.2f;
                var vorn = o.Decke > 0 ? 1.9f : -2.2f;
                Quader(new(von, y - 1, -5.6f), new(bis, y + d, -5.4f), Erdreich);
                for (var x = von; x < bis; x += 0.9f)
                {
                    Schraeg(new(x + 0.4f, y + 0.4f + (Wuerfel(x) * (d - 0.8f)), -5.3f), new(0.5f + (Wuerfel(x, 1) * 0.5f), 0.35f, 0.3f), 0, Wuerfel(x, 2) * 60, Stein.Darkened(0.4f));
                }
                Quader(new(von, y + d, -5.6f), new(bis, y + d + 1.4f, vorn), Erdreich);
                Quader(new(von, y + d + 1.4f, -5.6f), new(bis, y + d + 1.55f, vorn), new Color("2e2014"));
                for (var x = von; x < bis; x += 0.7f)
                {
                    // Wurzeln haengen durch die Decke
                    Schraeg(new(x, y + d - 0.6f + (Wuerfel(x, 3) * 0.3f), -1 - (Wuerfel(x, 4) * 3)), new(0.07f, 1.2f + (Wuerfel(x, 5) * 0.8f), 0.07f), 0, (Wuerfel(x, 6) * 40) - 20, Wurzelholz);
                }
                // Beete obendrauf: Erdkaesten mit Pflanzen
                foreach (var (x, breit, nr) in Felder(von, bis, 3))
                {
                    Quader(new(x - (breit / 2) + 0.1f, y + d + 1.55f, -3), new(x + (breit / 2) - 0.1f, y + d + 2.05f, 0.5f), Holz);
                    for (var p = 0; p < 4; p++)
                    {
                        Schraeg(new(x - 1 + (p * 0.65f), y + d + 2.4f, -1.2f + (Wuerfel(x, p) * 1.2f)), new(0.45f, 0.8f, 0.45f), 0, (Wuerfel(p, x) * 30) - 15, p % 2 == 0 ? Laub : Jung);
                    }
                }
                break;
            }
            case "bewaesserung":
                foreach (var (x, breit, nr) in Felder(von, bis, 4))
                {
                    for (var i = 0; i < 6; i++)
                    {
                        Flaeche(x, y - 1 + (i * 2), -5.6f, breit, 2, _ton);
                    }
                }
                // dicke Leitungen in drei Hoehen, mit Ventilraedern
                foreach (var (h, z, d, f) in new[] { (y + 2.2f, -4.6f, 0.45f, Blau), (y + 5.2f, -4.2f, 0.6f, new Color("2f6f8f")), (y + 8.4f, -4.8f, 0.35f, Blau) })
                {
                    Rohr(von, bis, h, z, d, f);
                }
                foreach (var (x, _, nr) in Felder(von, bis, 6))
                {
                    Zahnrad(new(x, y + 5.2f, -3.45f), 0.45f, Rot);
                    // Wasser faellt aus einem Auslass
                    Kasten(-5, Wasser, new(x + 1.6f, y - 6, -4.1f), new(x + 1.75f, y + 4.9f, -4.0f));
                }
                break;
            case "samenspeicher":
                // Saatgut-Tresor: Wand aus kleinen Schubladen, frostig hell, hinten die runde Tresortuer
                foreach (var (x, breit, nr) in Felder(von, bis, 4))
                {
                    Flaeche(x, y + 5, -6, breit, 3, Eis);
                    for (var r = 0; r < 7; r++)
                    {
                        for (var c = 0; c < 6; c++)
                        {
                            var px = x - (breit / 2) + 0.08f + (c * breit / 6);
                            Quader(new(px, y + 0.3f + (r * 0.7f), -4.2f), new(px + (breit / 6) - 0.1f, y + 0.9f + (r * 0.7f), -3.9f), Eis.Darkened(0.05f + (Wuerfel(px, r) * 0.08f)));
                            Quader(new(px + 0.2f, y + 0.55f + (r * 0.7f), -3.9f), new(px + 0.4f, y + 0.62f + (r * 0.7f), -3.84f), Stahl);
                        }
                    }
                }
                {
                    var m = (von + bis) / 2;
                    var flach = Basis.FromEuler(new(Mathf.Pi / 2, 0, 0));
                    Form(new CylinderMesh { TopRadius = 2.4f, BottomRadius = 2.4f, Height = 0.4f, RadialSegments = 28, Rings = 1 }, new(flach, new(m, y + 3, -3.6f)), Stahl.Lightened(0.2f));
                    Form(new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.7f, RadialSegments = 16, Rings = 1 }, new(flach, new(m, y + 3, -3.3f)), Gelb);
                    for (var i = 0; i < 6; i++)
                    {
                        Schraeg(new(m, y + 3, -3.35f), new(3.8f, 0.14f, 0.12f), 0, i * 30, Stahl.Darkened(0.3f));
                    }
                }
                break;
            case "leitwarte":
                // dunkel, aber als Raum lesbar: Wandfelder mit schwachen Fugen, Bildschirme als schwache Lichtquellen, Pulte davor
                foreach (var (x, breit, nr) in Felder(von, bis, 4))
                {
                    for (var i = 0; i < 5; i++)
                    {
                        Flaeche(x, y - 1 + (i * 2), -5.6f, breit, 2, new Color("4a5470"));
                    }
                    Kasten(-5, new Color("1c2434"), new(x - (breit / 2), y + 5.2f, -5.5f), new(x - (breit / 2) + 0.05f, y + 0.1f + 7, -5.45f));
                    Kasten(-5, new Color("1c2434"), new(von, y + 5.2f, -5.5f), new(bis, y + 5.25f, -5.45f));
                    for (var c = 0; c < 2; c++)
                    {
                        var px = x - (breit / 2) + 0.3f + (c * breit / 2);
                        var w = (breit / 2) - 0.6f;
                        Quader(new(px - 0.1f, y + 2.3f, -5.3f), new(px + w + 0.1f, y + 4.3f, -5.15f), new Color("2a3040"));
                        Kasten(-5, (nr + c) % 2 == 0 ? new Color("0f2e3c") : new Color("0f3326"), new(px, y + 2.4f, -5.15f), new(px + w, y + 4.2f, -5.1f));
                        for (var l = 0; l < 4; l++)
                        {
                            Kasten(-5, new Color("2f8fae"), new(px + 0.15f, y + 2.6f + (l * 0.38f), -5.1f), new(px + 0.15f + (w * (0.3f + (Wuerfel(px, l) * 0.6f))), y + 2.65f + (l * 0.38f), -5.08f));
                        }
                    }
                    // Pult: schraeger Tisch mit leuchtenden Tasten
                    Kasten(-5, new Color("161c2a"), new(x - (breit / 2) + 0.06f, y + 0.6f, -5.58f), new(x + (breit / 2) - 0.06f, y + 6.9f, -5.55f));
                    Kasten(-5, new Color("1e2638"), new(x - (breit / 2) + 0.2f, y, -4.6f), new(x + (breit / 2) - 0.2f, y + 0.95f, -3.6f));
                    Kasten(-5, new Color("3a4a66"), new(x - (breit / 2) + 0.2f, y + 0.95f, -3.62f), new(x + (breit / 2) - 0.2f, y + 1.0f, -3.55f));
                    Schraeg(new(x, y + 1.05f, -3.95f), new(breit - 0.4f, 0.12f, 0.9f), 25, 0, new Color("4a5470"));
                    for (var t = 0; t < 6; t++)
                    {
                        Kasten(-5, t % 3 == 0 ? new Color("c06a20") : new Color("2a9a7a"), new(x - 1.3f + (t * 0.45f), y + 1.08f, -3.75f), new(x - 1.15f + (t * 0.45f), y + 1.13f, -3.6f));
                    }
                    // Stuhl
                    Quader(new(x - 0.3f, y, -3.2f), new(x - 0.25f, y + 0.5f, -3.1f), Stahl.Darkened(0.3f));
                    Kasten(-5, new Color("222a3c"), new(x - 0.55f, y + 0.5f, -3.4f), new(x, y + 0.6f, -2.9f));
                    Kasten(-5, new Color("222a3c"), new(x - 0.55f, y + 0.6f, -2.95f), new(x, y + 1.3f, -2.88f));
                }
                // Boden: schwache Fugen, damit man ihn sieht
                for (var x = von; x < bis; x += 1.2f)
                {
                    if (!Grund(x, y))
                    {
                        continue;
                    }
                    Kasten(-5, new Color("1a2232"), new(x, y + 0.005f, -2.5f), new(x + 0.03f, y + 0.015f, 1.9f));
                }
                break;
            case "rechenkern":
                // Rechenzentrum: Reihen von Serverschraenken, Doppelboden, blauer Kaltgang
                foreach (var (x, breit, nr) in Felder(von, bis, 0.8f))
                {
                    foreach (var z in new[] { -5.4f, -3.2f })
                    {
                        Quader(new(x - 0.33f, y, z), new(x + 0.33f, y + 2.6f, z + 0.9f), new Color("444e62"));
                        Quader(new(x - 0.35f, y + 2.6f, z), new(x + 0.35f, y + 2.72f, z + 0.92f), Hell);
                        Quader(new(x + 0.2f, y + 0.9f, z + 0.9f), new(x + 0.26f, y + 1.6f, z + 0.95f), Hell);
                        for (var l = 0; l < 9; l++)
                        {
                            Kasten(-5, (l + nr) % 3 == 0 ? new Color("3fd07a") : new Color("3f8fd8"), new(x - 0.3f + (Wuerfel(x, l) * 0.4f), y + 0.3f + (l * 0.25f), z + 0.9f), new(x - 0.25f + (Wuerfel(x, l) * 0.4f), y + 0.34f + (l * 0.25f), z + 0.93f));
                        }
                    }
                }
                Kasten(-5, new Color("2a5a9a"), new(von, y - 0.02f, -2.2f), new(bis, y + 0.01f, -1.7f));
                for (var x = von; x < bis; x += 0.6f)
                {
                    // ueber einem Loch keine Fuge: man faellt hindurch
                    if (!Grund(x, y))
                    {
                        continue;
                    }
                    Quader(new(x, y - 0.015f, -2.25f), new(x + 0.03f, y + 0.012f, 1.9f), Dunkel);
                }
                Rohr(von, bis, y + 6.5f, -4, 0.35f, Kaelte);
                break;
        }
    }

    /// <summary>Aufzug: gelbe Fuehrungsschienen links und rechts, oben ein Querbalken mit Seilen bis zur Kabine.</summary>
    private void Fuehrung(Bahn b)
    {
        var (l, r) = (b.X - (b.Breite / 2) - 0.25f, b.X + (b.Breite / 2) + 0.05f);
        foreach (var x in new[] { l, r })
        {
            Quader(new(x, b.Y - 6, -1.2f), new(x + 0.2f, b.Y + b.Dy + 4.2f, -0.8f), Gelb);
            for (var h = b.Y - 6; h < b.Y + b.Dy + 4; h += 1.2f)
            {
                Quader(new(x - 0.01f, h, -0.79f), new(x + 0.21f, h + 0.5f, -0.77f), Schwarz);
            }
        }
        Quader(new(l, b.Y + b.Dy + 4.2f, -1.3f), new(r + 0.2f, b.Y + b.Dy + 4.7f, -0.7f), Stahl.Darkened(0.3f));
        Kasten(-5, new Color("ffb020"), new(b.X - 0.25f, b.Y + b.Dy + 3.95f, -0.75f), new(b.X + 0.25f, b.Y + b.Dy + 4.15f, -0.65f));
    }

    /// <summary>Leitwarte: Kisten als Deckung mit schwach leuchtender Kante, damit man sie im Dunkeln sieht.</summary>
    private void Deckung(Kisten k)
    {
        // eine echte Kiste, im Dunkeln schwach sichtbar: Holzfront mit Latten und Rand
        Kasten(-5, new Color("5a4630"), new(k.X + 0.02f, k.Y, 0.5f), new(k.X + k.Breit - 0.02f, k.Y + k.Hoch, 0.53f));
        for (var l = 0; l <= k.Hoch * 2; l++)
        {
            Quader(new(k.X, k.Y + (l * 0.5f) - 0.05f, 0.53f), new(k.X + k.Breit, k.Y + (l * 0.5f) + 0.05f, 0.56f), new Color("2a2016"));
        }
        Schraeg(new(k.X + (k.Breit / 2), k.Y + (k.Hoch / 2), 0.55f), new(MathF.Sqrt((k.Breit * k.Breit) + (k.Hoch * k.Hoch)), 0.1f, 0.03f), 0, Mathf.RadToDeg(MathF.Atan2(k.Hoch, k.Breit)), new Color("2a2016"));
    }

    /// <summary>Liegt hier ein Boden des Weges in dieser Hoehe?</summary>
    private bool Grund(float x, float y) => _boeden.Any(b => x >= b.Von && x <= b.Bis && Math.Abs(b.Y - y) < 0.1f);

    private void Schrank(Kisten k)
    {
        Quader(new(k.X, k.Y, -0.55f), new(k.X + k.Breit, k.Y + k.Hoch, 0.55f), new Color("3a4252"));
        Quader(new(k.X - 0.02f, k.Y + k.Hoch - 0.08f, -0.57f), new(k.X + k.Breit + 0.02f, k.Y + k.Hoch, 0.6f), Stahl);
        Quader(new(k.X + 0.03f, k.Y, 0.55f), new(k.X + 0.08f, k.Y + k.Hoch - 0.1f, 0.6f), Stahl);
        for (var l = 0; l < k.Hoch * 4; l++)
        {
            Kasten(-5, l % 3 == 0 ? new Color("3fd07a") : new Color("3f8fd8"), new(k.X + 0.15f, k.Y + 0.2f + (l * 0.24f), 0.55f), new(k.X + 0.2f + (Wuerfel(k.X, l) * 0.5f), k.Y + 0.25f + (l * 0.24f), 0.58f));
        }
    }
}
