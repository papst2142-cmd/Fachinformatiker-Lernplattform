using Godot;

namespace Lichtleiter.Bau;

/// <summary>Alle Modelle des Automatenspiels, selbst gebaut nach Skizze 1 des Konzepts (keine fremden Dateien). Masse in Metern.</summary>
public static partial class Modelle
{
    private const string Orange = "#d9822b", Weiss = "#e4e6e4", Dunkel = "#2a2f36", Glas = "#84ecff", Rost = "#8c4030", RostDunkel = "#6d2f26",
        Eisen = "#30353c", Rot = "#ff3b2e", Lila = "#a06bf0";

    public static IEnumerable<(string Name, Netz Netz)> Alle()
    {
        yield return ("boot", Boot());
        yield return ("schraube", Schraube());
        yield return ("arm", Arm());
        yield return ("krabbe", Krabbe());
        yield return ("schere", Schere());
        yield return ("qualle", Qualle());
        yield return ("stromfeld", Stromfeld());
        yield return ("mine", Mine());
        yield return ("kiste", Kiste());
        yield return ("netz", Treibnetz());
        yield return ("anker", Anker());
        // Kettenglied, lange Seite nach oben; Farbe und Leuchten (gelb = schwach) kommen je Stueck aus der Meereswelt
        yield return ("glied", new Netz().Mit("#ffffff", 1f).Ort(ry: 90, gx: 1f, gy: 1.6f, gz: 1f).Reif(0.36f, 0.11f, 10, 5));
        yield return ("glied_auf", new Netz().Mit("#ffffff", 1f).Ort(ry: 90, gx: 1f, gy: 1.6f, gz: 1.25f).Reif(0.36f, 0.11f, 8, 5, 115, 415));
        yield return ("bruch", Bruch());
        // alte und neue Muffe sind dasselbe Netz, Farbe und Leuchten kommen je Stueck aus der Meereswelt
        yield return ("muffe", new Netz().Mit("#ffffff", 1f).Gedreht(6, (-0.42f, 0.36f), (0.42f, 0.36f)));
        yield return ("ring", new Netz().Mit("#a9f4ff", 0.8f).Reif(1f, 0.11f, 18, 5));
        yield return ("verstaerker", Verstaerker());
        yield return ("fels", new Netz().Mit("#66787a").Ort(gx: 1f, gy: 0.72f, gz: 0.9f).Kugel(1f, 1, 0.2f, 3));
        yield return ("saeule", new Netz().Mit("#66787a").Saeule(6, 0.55f, 0.33f, 2.6f));
        yield return ("tang", Tang());
        yield return ("gras", Gras());
        yield return ("fass", Fass());
        yield return ("container", Container());
        yield return ("wrack", Wrack());
        yield return ("panzer", Panzer());
        // Abschnitte 6 bis 10; weisse Teile bekommen ihre Farbe je Stueck aus der Meereswelt
        yield return ("leuchtqualle", Qualle("#ffffff", "#ffffff"));
        yield return ("kristall", Kristall());
        yield return ("rohr", Rohr());
        yield return ("geruest", Geruest());
        yield return ("ventil", Ventil());
        yield return ("schlot", Schlot());
        yield return ("bohrer", Bohrer());
        yield return ("klippe", new Netz().Mit("#5b6878").Saeule(7, 2.3f, 1.5f, 11f));
        yield return ("knaeuel", Knaeuel());
        yield return ("greifer", new Netz().Mit("#b8913a").Ort(0, 0.5f, 0).Kasten(0.42f, 1f, 0.42f, 0.8f));
        yield return ("klaue", Klaue());
        // Schlussbild an der Kueste; das Haus ist einen Meter gross, Farbe und Masse kommen je Stueck aus der Kueste
        yield return ("kueste", Kueste());
        yield return ("haus", Haus());
        // frueherer eigener Fisch und fruehere neue Muffe: das Spiel nimmt sie nicht mehr, liegen nur noch als Vorlage da
        yield return ("fisch", Fisch());
        yield return ("muffe_neu", new Netz().Mit("#bff6ff", 0.55f).Gedreht(6, (-0.42f, 0.38f), (0.42f, 0.38f)));
        yield return ("blase", new Netz().Mit("#eafcff", 0.5f).Kugel(1f, 0));
        yield return ("funke", new Netz().Mit("#ffe04a", 1f).Kasten(1, 1, 1));
        // Abschnitte 11 bis 30 und die Anbauten der Ausbauteile (Weisung ARK-23)
        foreach (var m in Neu().Concat(Anbauten.Alle()))
        {
            yield return m;
        }
    }

    /// <summary>Meer, Strand, Hang in drei Stufen, Landestation des Kabels und Leuchtturm.</summary>
    private static Netz Kueste()
    {
        var n = new Netz();
        var z = new Random(5);
        // Streifen von vorn nach hinten: Meer, nasser und trockener Sand, Uferstrasse, Hang, Huegel am Horizont
        (float Tiefe, float Hoch, float Rau, string Farbe)[] linien =
        [
            (30, -0.1f, 0.14f, "#12365a"), (22, -0.1f, 0.16f, "#12365a"), (15, -0.1f, 0.16f, "#143c62"), (9, -0.08f, 0.14f, "#17456c"), (4.6f, -0.04f, 0.05f, "#1d5478"),
            (3.2f, 0.06f, 0.03f, "#8d8468"), (0.6f, 0.55f, 0.06f, "#b3a57e"), (-1.2f, 0.95f, 0f, "#4a5560"), (-2.9f, 1.05f, 0f, "#4d6a52"),
            (-6.6f, 1.15f, 0.05f, "#476650"), (-7.2f, 2.5f, 0.05f, "#41604c"), (-11.4f, 2.6f, 0.05f, "#3c5a48"), (-12f, 4.1f, 0.05f, "#365344"), (-16.4f, 4.3f, 0.2f, "#2c4a40"), (-27, 7.6f, 1.5f, "#22393a"), (-31, -2, 0, "#22393a"),
        ];
        const int Felder = 26;
        const float Breit = 3.4f;
        var punkte = linien.Select(l => Enumerable.Range(0, Felder + 1).Select(i => new Vector3((i - (Felder / 2f)) * Breit, l.Hoch + ((z.NextSingle() - 0.5f) * 2 * l.Rau), l.Tiefe)).ToArray()).ToArray();
        for (var r = 0; r + 1 < punkte.Length; r++)
        {
            n.Mit(linien[r].Farbe).Ort();
            for (var i = 0; i < Felder; i++)
            {
                var mitte = (punkte[r][i] + punkte[r + 1][i + 1]) / 2 + new Vector3(0, -4, -4);
                n.Viereck(punkte[r][i], punkte[r][i + 1], punkte[r + 1][i + 1], punkte[r + 1][i], mitte);
            }
        }
        // Landestation: hier kommt das Kabel an Land
        n.Mit("#d6dbe0").Ort(0, 1.75f, -2.4f).Kasten(2.3f, 1.5f, 1.7f);
        n.Mit(Orange).Ort(0, 2.6f, -2.4f).Kasten(2.6f, 0.22f, 2f);
        n.Mit(Dunkel).Ort(0, 1.42f, -1.54f).Kasten(0.62f, 0.86f, 0.06f);
        n.Mit(Dunkel).Ort().Stange(new(0.8f, 2.7f, -2.4f), new(0.8f, 4.1f, -2.4f), 0.05f, 0.03f, 5);
        // Leuchtturm auf seinem Felsen
        n.Mit("#4d5a60").Ort(-15.2f, 1.2f, -7, 0, 20, 0, 1, 0.55f, 0.8f).Kugel(3.6f, 1, 0.16f, 9);
        var streifen = new[] { (Hoch: 2.6f, Unten: 1.05f, Oben: 0.95f, Farbe: "#e4e6e4"), (4.1f, 0.95f, 0.85f, "#c04a3a"), (5.6f, 0.85f, 0.76f, "#e4e6e4"), (7.1f, 0.76f, 0.7f, "#c04a3a") };
        foreach (var (hoch, unten, oben, farbe) in streifen)
        {
            n.Mit(farbe).Ort(-15.2f, hoch, -7).Saeule(8, unten, oben, 1.5f);
        }
        n.Mit(Dunkel).Ort(-15.2f, 8.2f, -7).Saeule(8, 1.05f, 1.05f, 0.18f);
        n.Mit("#ffe9b0", 0.5f).Ort(-15.2f, 8.38f, -7).Saeule(8, 0.5f, 0.5f, 0.8f);
        n.Mit("#c04a3a").Ort(-15.2f, 9.18f, -7).Saeule(8, 0.72f, 0.05f, 0.6f);
        return n;
    }

    private static Netz Haus()
    {
        var n = new Netz().Mit("#ffffff").Ort(0, 0.5f, 0).Kasten(1, 1, 1);
        // Satteldach, First quer zum Betrachter
        Vector3 L(float x, float y, float z) => new(x, y, z);
        var innen = L(0, 1.1f, 0);
        n.Mit("#7c4a44").Ort();
        n.Viereck(L(-0.56f, 0.97f, 0.6f), L(0.56f, 0.97f, 0.6f), L(0.56f, 1.42f, 0), L(-0.56f, 1.42f, 0), innen);
        n.Viereck(L(-0.56f, 0.97f, -0.6f), L(0.56f, 0.97f, -0.6f), L(0.56f, 1.42f, 0), L(-0.56f, 1.42f, 0), innen);
        n.Mit("#ffffff");
        foreach (var x in new[] { -0.5f, 0.5f })
        {
            n.Dreieck(L(x, 0.98f, 0.5f), L(x, 0.98f, -0.5f), L(x, 1.38f, 0), innen);
        }
        return n;
    }

    private static Netz Boot()
    {
        var n = new Netz();
        // Rumpf als eine geschlossene Haut: senkrechte Schnitte durch ein Ei. Rahmen und Kuppel sitzen auf dem letzten Schnitt und
        // schauen gerade in Fahrtrichtung, Mitte auf der Rumpfachse; nichts durchdringt sich.
        var ringe = new List<Vector3[]>();
        foreach (var x in new[] { -1.38f, -1.15f, -0.86f, -0.55f, -0.22f, 0.1f, 0.4f, 0.66f, 0.86f })
        {
            ringe.Add(Schnitt(x, ringe.Count % 2 * 0.5f));
        }
        n.Mit(Orange).Haut(ringe[..4]);
        n.Haut([[.. ringe[0].Select(_ => Netz.Mitte(ringe[0]))], ringe[0]], 1);
        n.Mit(Weiss).Haut(ringe[3..5], 3);
        n.Mit(Orange).Haut(ringe[4..], 4);
        // dunkler Rahmen (vier Seiten) und glatte Glaskuppel
        var rand = ringe[^1];
        Vector3[] Rand(float weit, float vor) => [.. rand.Select(p => Netz.Mitte(rand) + ((p - Netz.Mitte(rand)) * weit) + (Vector3.Right * vor))];
        Vector3[][] rahmen = [Rand(1.07f, -0.07f), Rand(1.07f, 0.07f), Rand(0.93f, 0.07f), Rand(0.93f, -0.07f)];
        n.Mit(Dunkel);
        for (var i = 0; i < rand.Length; i++)
        {
            var j = (i + 1) % rand.Length;
            var innen = (rahmen[0][i] + rahmen[2][j]) / 2;
            for (var k = 0; k < 4; k++)
            {
                n.Viereck(rahmen[k][i], rahmen[k][j], rahmen[(k + 1) % 4][j], rahmen[(k + 1) % 4][i], innen);
            }
        }
        n.Mit(Glas, 0.22f).Kuppel(Rand(0.95f, 0.05f), Vector3.Right * 0.58f, 6);
        // Turm, Sehrohr, Flosse
        n.Mit("#c97526").Ort(-0.12f, 1.02f, 0).Kasten(0.95f, 0.5f, 0.62f, 0.94f);
        n.Mit(Dunkel).Ort().Stange(new(-0.25f, 1.2f, 0), new(-0.25f, 1.95f, 0), 0.06f, 0.06f, 6);
        n.Mit(Orange).Ort(-1.2f, 0.72f, 0, 0, 0, -32).Kasten(0.62f, 0.14f, 0.5f);
        n.Mit(Orange).Ort(-1.15f, 0f, 0).Kasten(0.4f, 0.1f, 1.7f);
        // Schutzring der Schraube, offen: man sieht die Fluegel darin
        n.Mit(Dunkel).Ort(-1.66f, 0, 0);
        n.Rohr(12, 0.62f, 0.54f, 0.17f);
        // Kufen und Lampe
        foreach (var z in new[] { -0.5f, 0.5f })
        {
            n.Mit(Dunkel).Ort(-0.05f, -1.0f, z).Gedreht(6, (-0.98f, 0.06f), (-0.86f, 0.13f), (0.86f, 0.13f), (0.98f, 0.06f));
            n.Ort(-0.5f, -0.88f, z * 0.9f).Kasten(0.12f, 0.36f, 0.1f);
            n.Ort(0.45f, -0.88f, z * 0.9f).Kasten(0.12f, 0.36f, 0.1f);
        }
        // die Lampe sitzt aussen vor dem Rumpf, auf der Seite der Kamera: ihr Abstand zur Achse (0,98) laesst Rahmen (0,77) und Kuppel frei
        var lampe = new Vector3(0, -0.57f, 0.8f);
        n.Mit(Dunkel).Ort().Stange(new Vector3(0.5f, 0, 0) + (lampe * 0.78f), new Vector3(0.78f, 0, 0) + lampe, 0.07f, 0.07f, 6);
        n.Ort(0, lampe.Y, lampe.Z).Gedreht(10, (0.66f, 0.09f), (0.78f, 0.16f), (1.02f, 0.17f));
        n.Mit("#ffffff", 1f).Ort(1.02f, lampe.Y, lampe.Z, 0, 0, 0, 0.15f, 0.14f, 0.14f).Kugel(1f, 1);
        return n;

        // Schnitt quer durch das Ei (Halbachsen 1,42 und 0,92 m); teil = Versatz in Teilungen
        static Vector3[] Schnitt(float x, float teil)
        {
            const int punkte = 20;
            const float lang = 1.42f, dick = 0.92f, mitte = -0.02f;
            var radius = dick * Mathf.Sqrt(1 - ((x - mitte) * (x - mitte) / (lang * lang)));
            var ring = new Vector3[punkte];
            for (var i = 0; i < punkte; i++)
            {
                var u = Mathf.Tau * (i + teil) / punkte;
                ring[i] = new Vector3(x, Mathf.Cos(u) * radius, Mathf.Sin(u) * radius);
            }
            return ring;
        }
    }

    private static Netz Schraube()
    {
        var n = new Netz();
        n.Mit("#c9ced2").Gedreht(6, (-0.12f, 0.1f), (0.1f, 0.12f));
        for (var i = 0; i < 4; i++)
        {
            n.Lage = new Transform3D(new Basis(Vector3.Right, Mathf.Tau * i / 4), Vector3.Zero) * new Transform3D(new Basis(Vector3.Up, 0.6f), new Vector3(0, 0.27f, 0));
            n.Kasten(0.05f, 0.42f, 0.2f);
        }
        return n;
    }

    /// <summary>Greifarm nach unten, Laenge 1 (die Anzeige streckt ihn bis zum Ziel).</summary>
    private static Netz Arm()
    {
        var n = new Netz();
        n.Mit(Dunkel).Stange(new(0, 0, 0), new(0.1f, -0.45f, 0), 0.09f, 0.08f);
        n.Mit("#c9ced2").Stange(new(0.1f, -0.42f, 0), new(0, -0.82f, 0), 0.07f, 0.06f);
        n.Mit(Dunkel);
        foreach (var s in new[] { -1f, 1f })
        {
            n.Stange(new(0, -0.8f, 0), new(0.17f * s, -0.9f, 0), 0.05f, 0.05f, 4);
            n.Stange(new(0.17f * s, -0.88f, 0), new(0.05f * s, -1.04f, 0), 0.05f, 0.015f, 4);
        }
        return n;
    }

    private static Netz Krabbe()
    {
        var n = new Netz();
        n.Mit(Rost).Ort(0, 0.55f, 0, gx: 0.95f, gy: 0.42f, gz: 0.62f).Kugel(1f, 1, 0.06f, 2);
        n.Mit(Rot, 1f).Ort(-0.3f, 0.68f, 0.52f).Kugel(0.13f, 0);
        n.Ort(0.22f, 0.68f, 0.52f).Kugel(0.13f, 0);
        n.Mit(Eisen).Ort();
        foreach (var s in new[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
            {
                var z = 0.42f - (i * 0.4f);
                n.Stange(new(0.6f * s, 0.5f, z * 0.7f), new((1.12f + (0.08f * i)) * s, 0.72f, z), 0.07f, 0.07f, 4);
                n.Stange(new((1.12f + (0.08f * i)) * s, 0.72f, z), new((1.4f + (0.1f * i)) * s, 0f, z * 1.3f), 0.07f, 0.03f, 4);
            }
        }
        return n;
    }

    /// <summary>
    /// Panzer der Rostkrabbe: gewoelbte Stahlplatten, die auf ihrem Koerper aufliegen (dieselbe Woelbung, die Unterseite steckt darin), dazu eine
    /// Stirnplatte unter den Augen. Vorn endet der Ruecken bei z = 0,12: die Arme und Scheren bewegen sich nur davor (ab z = 0,16) und gehen nie hindurch.
    /// </summary>
    private static Netz Panzer()
    {
        const string Stahl = "#7d8b99", StahlHell = "#a3b1be", Gelb = "#e3b341";
        var n = new Netz();
        // Ruecken: Winkel quer ueber den Koerper, Anteil laengs (hinten nach vorn)
        n.Mit(Stahl);
        Schale(Ruecken, -0.86f, 0.86f, -0.78f, -0.3f, 1.18f, 6, 2);
        n.Mit(StahlHell);
        Schale(Ruecken, -0.86f, 0.86f, -0.36f, 0.153f, 1.26f, 6, 2);
        n.Mit(Gelb);
        Schale(Ruecken, -0.13f, 0.13f, -0.8f, 0.148f, 1.3f, 1, 4);
        n.Mit("#5b6875");
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var l in new[] { -0.24f, 0.05f })
            {
                var p = Ruecken(0.68f * s, l, 1.26f);
                n.Ort(p.X, p.Y, p.Z).Kugel(0.055f, 0);
            }
        }
        // Stirnplatte mit schraegen Streifen
        n.Mit(Stahl).Ort();
        Schale(Stirn, -0.72f, 0.72f, -0.95f, -0.2f, 1.1f, 5, 2);
        n.Mit(Gelb);
        foreach (var w in new[] { -0.42f, 0f, 0.42f })
        {
            Schale((u, v, r) => Stirn(u + (0.25f * (v + 0.57f)), v, r), w - 0.09f, w + 0.09f, -0.93f, -0.22f, 1.13f, 1, 2);
        }
        return n;

        // beide auf dem Ellipsoid des Koerpers aus Krabbe(): Mitte (0, 0,55, 0), Halbachsen 0,95, 0,42 und 0,62
        static Vector3 Ruecken(float quer, float laengs, float r)
        {
            var w = Mathf.Sqrt(1 - (laengs * laengs));
            return new(0.95f * r * w * Mathf.Sin(quer), 0.55f + (0.42f * r * w * Mathf.Cos(quer)), 0.62f * r * laengs);
        }

        static Vector3 Stirn(float seite, float hoch, float r) =>
            new(0.95f * r * Mathf.Cos(hoch) * Mathf.Sin(seite), 0.55f + (0.42f * r * Mathf.Sin(hoch)), 0.62f * r * Mathf.Cos(hoch) * Mathf.Cos(seite));

        // ein Stueck Platte: aussen gewoelbt, an allen vier Raendern bis in den Koerper hinein geschlossen
        void Schale(Func<float, float, float, Vector3> ort, float u0, float u1, float v0, float v1, float aussen, int teileU, int teileV)
        {
            const float Innen = 0.9f;
            n.Ort();
            float U(int i) => Mathf.Lerp(u0, u1, (float)i / teileU);
            float V(int i) => Mathf.Lerp(v0, v1, (float)i / teileV);
            var mitte = ort((u0 + u1) / 2, (v0 + v1) / 2, 0.98f);
            for (var i = 0; i < teileU; i++)
            {
                for (var k = 0; k < teileV; k++)
                {
                    n.Viereck(ort(U(i), V(k), aussen), ort(U(i + 1), V(k), aussen), ort(U(i + 1), V(k + 1), aussen), ort(U(i), V(k + 1), aussen), ort((U(i) + U(i + 1)) / 2, (V(k) + V(k + 1)) / 2, 0.5f));
                }
                foreach (var v in new[] { v0, v1 })
                {
                    n.Viereck(ort(U(i), v, aussen), ort(U(i + 1), v, aussen), ort(U(i + 1), v, Innen), ort(U(i), v, Innen), mitte);
                }
            }
            for (var k = 0; k < teileV; k++)
            {
                foreach (var u in new[] { u0, u1 })
                {
                    n.Viereck(ort(u, V(k), aussen), ort(u, V(k + 1), aussen), ort(u, V(k + 1), Innen), ort(u, V(k), Innen), mitte);
                }
            }
        }
    }

    /// <summary>Eine Schere mit Arm, Gelenk im Ursprung, zeigt nach oben aussen.</summary>
    private static Netz Schere()
    {
        var n = new Netz();
        n.Mit(Eisen).Stange(new(0, 0, 0), new(0.28f, 0.4f, 0.1f), 0.09f, 0.08f);
        n.Mit(RostDunkel).Ort(0.36f, 0.72f, 0.12f, 0, 90, 0).Reif(0.27f, 0.1f, 8, 5, 40, 345);
        return n;
    }

    private static Netz Qualle(string schirm = Lila, string faeden = "#b48cff")
    {
        var n = new Netz();
        n.Mit(schirm, 0.3f).Ort(gx: 1f, gy: 0.95f, gz: 1f).Kugel(1f, 2, nur: p => p.Y > 0.02f);
        n.Mit(Eisen).Ort(0, -0.02f, 0, 0, 0, 90).Gedreht(12, (-0.1f, 1.0f), (0.08f, 1.02f));
        n.Mit(faeden, 0.5f);
        for (var i = 0; i < 7; i++)
        {
            var w = Mathf.Tau * i / 7;
            for (var j = 0; j < 4; j++)
            {
                n.Ort(Mathf.Cos(w) * 0.62f, -0.36f - (j * 0.38f), Mathf.Sin(w) * 0.62f, gx: 0.12f, gy: 0.17f).Kugel(1f, 0);
            }
        }
        return n;
    }

    /// <summary>Gezackte Blitze auf einer Kugel mit Radius 1.</summary>
    private static Netz Stromfeld()
    {
        var n = new Netz();
        n.Mit("#e9d6ff", 1f);
        var z = new Random(5);
        for (var i = 0; i < 9; i++)
        {
            var (w, h) = (z.NextSingle() * Mathf.Tau, (z.NextSingle() * 1.5f) - 0.75f);
            var vorher = Punkt(w, h);
            for (var j = 0; j < 4; j++)
            {
                (w, h) = (w + 0.22f + (z.NextSingle() * 0.12f), Mathf.Clamp(h + ((j % 2 == 0 ? 1 : -1) * (0.15f + (z.NextSingle() * 0.15f))), -0.95f, 0.95f));
                var p = Punkt(w, h);
                n.Stange(vorher, p, 0.028f, 0.02f, 3);
                vorher = p;
            }
        }
        return n;

        static Vector3 Punkt(float w, float h) => new(Mathf.Cos(w) * Mathf.Sqrt(1 - (h * h)), h, Mathf.Sin(w) * Mathf.Sqrt(1 - (h * h)));
    }

    private static Netz Mine()
    {
        var n = new Netz();
        n.Mit("#343a42").Kugel(0.62f, 1);
        n.Mit("#c9a83a");
        foreach (var p in new Vector3[] { new(0.2f, 1, 0.1f), new(-0.2f, -1, 0.1f), new(1, 0.35f, 0.1f), new(-1, 0.3f, 0.2f), new(0.75f, -0.7f, 0.2f), new(-0.75f, -0.55f, 0.3f), new(-0.65f, 0.8f, 0), new(-0.15f, 0.1f, 1), new(0, 0, -1) })
        {
            n.Stange(p.Normalized() * 0.56f, p.Normalized() * 0.92f, 0.12f, 0.005f, 5);
        }
        n.Mit(Rot, 1f).Ort(0.3f, 0.14f, 0.5f).Kugel(0.15f, 1);
        return n;
    }

    private static Netz Kiste()
    {
        var n = new Netz();
        n.Mit("#2f8f6b").Kasten(1.0f, 0.8f, 0.8f);
        n.Mit("#ffd34a", 0.35f).Kasten(0.22f, 0.86f, 0.86f);
        n.Mit("#ffd34a", 0.8f).Ort(0, 0.05f, 0.45f).Kasten(0.34f, 0.28f, 0.08f);
        n.Mit("#8fd9ff", 0.2f).Ort(0, 0.95f, 0).Kugel(0.42f, 1);
        n.Mit(Weiss).Ort().Stange(new(0, 0.4f, 0), new(0, 0.6f, 0), 0.03f, 0.03f, 4);
        return n;
    }

    /// <summary>Ziel des Abschnitts: ein Verstaerker, wie er bei echten Seekabeln alle paar Dutzend Kilometer im Kabel sitzt.</summary>
    private static Netz Verstaerker()
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, -0.1f, 0).Kasten(2.6f, 0.5f, 1.8f);
        n.Mit("#e4e6e4").Gedreht(10, (-1.5f, 0.32f), (-1.05f, 0.62f), (1.05f, 0.62f), (1.5f, 0.32f));
        n.Mit(Orange).Gedreht(10, (-0.22f, 0.68f), (0.22f, 0.68f));
        n.Mit(Dunkel).Ort().Stange(new(0, 0.6f, 0), new(0, 1.9f, 0), 0.08f, 0.06f, 6);
        n.Mit("#8dffb0", 1f).Ort(0, 2.0f, 0).Kugel(0.2f, 1);
        n.Mit("#8dffb0", 0.8f).Ort(-0.7f, 0.1f, 0.6f).Kasten(0.3f, 0.12f, 0.08f);
        n.Ort(0.7f, 0.1f, 0.6f).Kasten(0.3f, 0.12f, 0.08f);
        return n;
    }

    private static Netz Bruch()
    {
        var n = new Netz();
        n.Mit("#ff5a30", 0.9f).Ort(-0.62f, 0, 0, gx: 0.26f, gy: 0.3f, gz: 0.3f).Kugel(1f, 1, 0.12f, 1);
        n.Ort(0.62f, 0, 0, gx: 0.26f, gy: 0.3f, gz: 0.3f).Kugel(1f, 1, 0.12f, 4);
        n.Mit("#b0703a").Ort().Stange(new(-0.5f, 0.06f, 0.05f), new(-0.22f, 0.2f, 0.12f), 0.035f, 0.02f, 4);
        n.Stange(new(0.5f, 0.02f, 0.05f), new(0.2f, 0.12f, -0.1f), 0.035f, 0.02f, 4);
        return n;
    }

    /// <summary>Schleppanker nach Skizze 5: grauer Schaft und Arme, rostige Querstange, Pflugscharen und Ring. Ursprung unten, Mitte des Rings 4,5 m darueber.</summary>
    private static Netz Anker()
    {
        const string Stahl = "#4a545e", Braun = "#7a4a38", BraunHell = "#8f5a44";
        var n = new Netz();
        n.Mit(Stahl).Ort(0, 2.15f, 0).Kasten(0.78f, 3.7f, 0.6f, 0.68f);
        n.Mit(BraunHell).Ort(0, 3.45f, 0, rz: 4).Kasten(3.3f, 0.42f, 0.42f);
        n.Mit(Braun).Ort(0, 4.5f, 0, ry: 90).Reif(0.56f, 0.17f, 12, 5);
        n.Mit(Stahl).Ort(0, 0.32f, 0).Kasten(1.1f, 0.64f, 0.72f, 0.8f);
        foreach (var s in new[] { -1f, 1f })
        {
            n.Mit(Stahl).Ort().Stange(new(0.2f * s, 0.3f, 0), new(1.35f * s, 0.75f, 0), 0.36f, 0.3f, 6);
            n.Stange(new(1.3f * s, 0.7f, 0), new(1.95f * s, 1.65f, 0), 0.3f, 0.14f, 6);
            n.Mit(Braun).Ort(1.72f * s, 1.6f, 0, rz: -20 * s).Kasten(1.15f, 1.35f, 0.9f, 0.08f);
        }
        return n;
    }

    /// <summary>Tanghalm mit durchgehendem Stiel, jedes Blatt beginnt am Stiel; <c>tang.gdshader</c> biegt ihn. Blaetter sind von beiden Seiten zu sehen.</summary>
    /// <summary>Treibnetz nach Skizze 4: Seile, oben Schwimmer, unten Gewichte; der Bauch zeigt zur Kamera, damit ein Boot darin hinter den Maschen steht.</summary>
    private static Netz Treibnetz()
    {
        const int Breit = 6, Hoch = 5;
        var n = new Netz().Mit("#cfc79c");
        for (var i = 0; i <= Breit; i++)
        {
            for (var j = 0; j <= Hoch; j++)
            {
                if (i < Breit)
                {
                    n.Stange(Knoten(i, j), Knoten(i + 1, j), 0.04f, 0.04f, 3);
                }
                if (j < Hoch)
                {
                    n.Stange(Knoten(i, j), Knoten(i, j + 1), 0.04f, 0.04f, 3);
                }
            }
        }
        for (var i = 0; i <= Breit; i++)
        {
            var (unten, oben) = (Knoten(i, 0), Knoten(i, Hoch));
            n.Mit("#d9702b").Ort(oben.X, oben.Y, oben.Z).Kugel(0.2f, 0);
            n.Mit(Eisen).Ort(unten.X, unten.Y, unten.Z).Kugel(0.14f, 0);
        }
        return n;

        static Vector3 Knoten(int i, int j)
        {
            var (x, y) = ((2f * i / Breit) - 1, (2f * j / Hoch) - 1);
            // oben und unten in der Mitte durchhaengend, rechts etwas hoeher
            return new Vector3((x * 1.9f) - (y * 0.15f) + (0.1f * Mathf.Sin(y * 3f)), (y * 1.95f) + (x * x * 0.36f) - 0.15f + (x * 0.1f), 1.15f - (x * x * 0.9f) - (y * y * 0.2f));
        }
    }

    private static Netz Tang()
    {
        const float Hoehe = 2.2f;
        // eine Stufe: der Stiel ist gerade und gleichmaessig duenner, tang.gdshader neigt den ganzen Halm (vorher sieben Stufen fuer einen
        // Bogen, ARK-68: 36 Dreiecke weniger je Halm, der Tangwald hat bis zu 317 Halme im Bild)
        const int Stufen = 1;
        var n = new Netz();
        n.Mit("#1f6b46");
        for (var i = 0; i < Stufen; i++)
        {
            var (a, b) = (Hoehe * i / Stufen, Hoehe * (i + 1) / Stufen);
            for (var s = 0; s < 3; s++)
            {
                n.Viereck(Stiel(a, s), Stiel(a, s + 1), Stiel(b, s + 1), Stiel(b, s), new Vector3(0, (a + b) / 2, 0));
            }
        }
        string[] farben = ["#2f8a5a", "#369a62", "#2a7d52"];
        for (var i = 0; i < 13; i++)
        {
            // rund um den Stiel, oben kuerzer; das letzte Blatt steht als Spitze
            var spitze = i == 12;
            var gross = spitze ? 0.42f : 0.58f - (i * 0.018f);
            n.Mit(farben[i % 3]).Ort(0, spitze ? Hoehe - 0.05f : 0.12f + (i * 0.165f), 0, 0, i * 137.5f, spitze ? 0 : -48, gross);
            n.Dreieck(Vector3.Zero, new(-0.17f, 0.45f, 0.05f), new(0, 1, 0), new(0, 0.5f, -1));
            n.Dreieck(Vector3.Zero, new(0.17f, 0.45f, 0.05f), new(0, 1, 0), new(0, 0.5f, -1));
        }
        return n;

        static Vector3 Stiel(float y, int s)
        {
            var (w, r) = (Mathf.Tau * s / 3, 0.045f - (0.03f * y / Hoehe));
            return new Vector3(Mathf.Cos(w) * r, y, Mathf.Sin(w) * r);
        }
    }

    private static Netz Gras()
    {
        var n = new Netz();
        n.Mit("#ffffff", 0, 0.12f);
        for (var i = 0; i < 7; i++)
        {
            var w = (i / 6f) - 0.5f;
            n.Stange(new(w * 0.3f, 0, ((i % 3) - 1) * 0.12f), new(w * 1.5f, 1f - (Mathf.Abs(w) * 0.7f), ((i % 3) - 1) * 0.35f), 0.07f, 0.004f, 3);
        }
        return n;
    }

    private static Netz Fass()
    {
        var n = new Netz();
        n.Mit("#ffffff").Saeule(10, 0.42f, 0.42f, 1.05f);
        n.Mit("#9aa3a8").Ort(0, 0.42f, 0).Saeule(10, 0.44f, 0.44f, 0.24f);
        return n;
    }

    /// <summary>
    /// Vorderer Teil eines gesunkenen Frachters, Bug rechts, hinten abgerissen: Rumpf aus Spanten, Deck, Bruecke, Mast. Der Ursprung liegt am
    /// Kiel; die Szene kippt ihn und versenkt ihn im Sand.
    /// </summary>
    private static Netz Wrack()
    {
        const string Rumpf = "#4a5a66", Wasserlinie = "#7a3a30", Deck = "#5c5348", Innen = "#1d252c", Aufbau = "#8b9390", Fenster = "#16202a";
        var n = new Netz();
        // Spanten: x am Deck, x am Kiel, halbe Breite, Hoehe des Decks
        (float Oben, float Unten, float Breit, float Hoch)[] spant =
            [(-7.4f, -5.9f, 2.0f, 3.7f), (-4.5f, -4.0f, 2.1f, 3.7f), (-1.5f, -1.5f, 2.1f, 3.75f), (1.5f, 1.3f, 2.0f, 3.9f), (4.3f, 3.6f, 1.5f, 4.2f), (6.4f, 5.0f, 0.8f, 4.6f), (7.9f, 5.8f, 0.06f, 5.0f)];
        Vector3 P(int i, int k, float s)
        {
            var (o, u, b, h) = spant[i];
            var (t, breit) = k switch { 0 => (0f, 0.25f), 1 => (0.36f, 0.86f), 2 => (0.5f, 0.92f), _ => (1f, 1f) };
            return new Vector3(Mathf.Lerp(u, o, t), h * t, b * breit * s);
        }
        for (var i = 0; i + 1 < spant.Length; i++)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                for (var k = 0; k < 3; k++)
                {
                    // Punkt auf der Mittelebene dahinter: am schraegen Steven laege ein fester Punkt schon vor dem Bug
                    var innen = (P(i, k, s) + P(i + 1, k, s) + P(i + 1, k + 1, s) + P(i, k + 1, s)) / 4 * new Vector3(1, 1, 0);
                    n.Mit(k == 1 ? "#c9c4b4" : k == 0 ? Wasserlinie : Rumpf);
                    if (i == 0 && k == 2)
                    {
                        // abgerissene Kante: hier fehlt eine Ecke der Bordwand
                        n.Dreieck(P(0, k, s), P(1, k, s), P(1, k + 1, s), innen);
                        continue;
                    }
                    n.Viereck(P(i, k, s), P(i + 1, k, s), P(i + 1, k + 1, s), P(i, k + 1, s), innen);
                }
            }
            if (i > 0)
            {
                n.Mit(Deck).Viereck(P(i, 3, -1) + (Vector3.Down * 0.3f), P(i, 3, 1) + (Vector3.Down * 0.3f), P(i + 1, 3, 1) + (Vector3.Down * 0.3f), P(i + 1, 3, -1) + (Vector3.Down * 0.3f), new(spant[i].Unten, 0, 0));
            }
        }
        // Blick in den abgerissenen Rumpf: dunkle Wand mit zwei freien Spanten davor
        n.Mit(Innen).Viereck(P(1, 0, -1), P(1, 0, 1), P(1, 3, 1), P(1, 3, -1), new(0, 1.8f, 0));
        // Kielbalken und freie Spanten, wo die Bordwand fehlt
        n.Mit(Wasserlinie).Stange(new(-4.2f, 0.1f, 0), new(-8.2f, 0.25f, 0), 0.16f, 0.1f, 4);
        foreach (var (x, hoch) in new[] { (-6.3f, 3.3f), (-7.3f, 2.3f) })
        {
            foreach (var s in new[] { -1f, 1f })
            {
                n.Stange(new(x, 0.2f, 0), new(x - 0.1f, 1.1f, 1.55f * s), 0.1f, 0.09f, 4);
                n.Stange(new(x - 0.1f, 1.1f, 1.55f * s), new(x - 0.35f, s > 0 ? hoch : hoch - 0.7f, 1.95f * s), 0.09f, 0.05f, 4);
            }
        }
        // Bruecke mit Fenstern, Schornstein, Mast mit Rah, Anker am Bug
        n.Mit(Aufbau).Ort(-2.4f, 4.5f, 0).Kasten(2.6f, 1.9f, 3.0f, 0.94f);
        n.Mit(Fenster);
        for (var i = 0; i < 4; i++)
        {
            n.Ort(-3.3f + (i * 0.6f), 4.85f, 1.45f, -2).Kasten(0.4f, 0.45f, 0.06f);
        }
        n.Mit(Aufbau).Ort(-2.5f, 5.75f, 0).Kasten(1.7f, 0.7f, 2.0f);
        n.Mit(Wasserlinie).Ort(-3.1f, 5.9f, 0, 0, 0, 6).Saeule(7, 0.38f, 0.34f, 1.5f);
        n.Mit(Innen).Ort().Stange(new(2.3f, 3.6f, 0), new(2.0f, 8.0f, 0), 0.12f, 0.05f, 5);
        n.Stange(new(2.1f, 6.6f, -1.3f), new(2.1f, 6.6f, 1.3f), 0.06f, 0.06f, 4);
        n.Stange(new(2.02f, 7.8f, 0), new(7.6f, 4.9f, 0), 0.025f, 0.025f, 3);
        n.Mit(Innen).Ort(5.2f, 3.3f, 1.15f, 0, -28, 0).Kasten(0.14f, 1.0f, 0.12f);
        n.Ort(5.2f, 2.85f, 1.15f, 0, -28, 0).Kasten(0.8f, 0.16f, 0.12f);
        return n;
    }

    /// <summary>Leuchtender Bueschel des Leuchtgartens: flache Zacken, die von selbst leuchten.</summary>
    private static Netz Kristall()
    {
        var n = new Netz().Mit("#ffffff", 0.62f, 0.05f);
        for (var i = 0; i < 7; i++)
        {
            var w = (i / 6f) - 0.5f;
            var tief = ((i % 3) - 1) * 0.18f;
            n.Stange(new(w * 0.4f, -0.1f, tief), new(w * 1.7f, 1.25f - (Mathf.Abs(w) * 0.9f), tief * 2.2f), 0.13f, 0.01f, 4);
        }
        return n;
    }

    /// <summary>8 m Rohrleitung mit zwei Flanschen und einem Sockel; aneinandergelegt laufen sie durch das ganze Rohrfeld. Ursprung in der Rohrmitte.</summary>
    private static Netz Rohr()
    {
        var n = new Netz();
        n.Mit("#ffffff").Gedreht(10, (-4f, 0.62f), (4f, 0.62f));
        n.Mit("#aeb9c2");
        foreach (var x in new[] { -4f, 0f })
        {
            n.Ort(x, 0, 0).Gedreht(10, (-0.13f, 0.82f), (0.13f, 0.82f));
        }
        n.Mit("#6d7982").Ort(-2f, -1.1f, 0).Kasten(0.5f, 1.4f, 1.1f, 0.8f);
        return n;
    }

    private static Netz Geruest()
    {
        var n = new Netz().Mit("#ffffff");
        foreach (var x in new[] { -1.5f, 1.5f })
        {
            n.Ort(x, 3.4f, 0).Kasten(0.45f, 7.4f, 0.45f);
        }
        foreach (var y in new[] { 1.4f, 4.2f, 6.4f })
        {
            n.Ort(0, y, 0).Kasten(3f, 0.32f, 0.3f);
        }
        n.Ort().Stange(new(-1.5f, 1.4f, 0), new(1.5f, 4.2f, 0), 0.12f, 0.12f, 4);
        return n;
    }

    /// <summary>Dampfventil nach Skizze 8: Stutzen mit Flansch und rotem Handrad. Oeffnung bei 1,5 m.</summary>
    private static Netz Ventil()
    {
        var n = new Netz();
        n.Mit("#7f8c96").Ort(0, -0.4f, 0).Saeule(10, 0.52f, 0.46f, 1.75f);
        n.Mit("#a8562e").Ort(0, 1.28f, 0).Saeule(10, 0.7f, 0.7f, 0.22f);
        n.Mit(Eisen).Ort(0, 1.45f, 0).Saeule(10, 0.4f, 0.42f, 0.08f);
        n.Ort().Stange(new(0, 0.55f, 0.4f), new(0, 0.55f, 0.82f), 0.08f, 0.08f, 5);
        n.Mit("#c8402f", 0.15f).Ort(0, 0.55f, 0.8f, ry: 90).Reif(0.4f, 0.08f, 12, 5);
        n.Ort(0, 0.55f, 0.8f).Kasten(0.72f, 0.09f, 0.07f);
        n.Kasten(0.09f, 0.72f, 0.07f);
        return n;
    }

    /// <summary>Rauchender Schlot im Graben: kantiger Kegel mit gluehendem Rand. Oeffnung bei 1,5 m.</summary>
    private static Netz Schlot()
    {
        var n = new Netz();
        n.Mit("#4b4a50").Ort(0, -0.5f, 0).Saeule(7, 1.35f, 0.42f, 1.9f);
        n.Mit("#ff9a3c", 1f).Ort(0, 1.38f, 0).Saeule(7, 0.4f, 0.3f, 0.1f);
        return n;
    }

    /// <summary>Bohrer nach Skizze 8, Spitze nach links, Laenge 3,2 m, Achse = Flugrichtung.</summary>
    private static Netz Bohrer()
    {
        var n = new Netz();
        n.Mit("#76818b").Gedreht(8, (-1.6f, 0.02f), (-1.05f, 0.26f), (-0.98f, 0.2f), (-0.62f, 0.4f), (-0.55f, 0.33f), (-0.22f, 0.52f));
        // Wendel, damit man das Drehen sieht
        n.Mit("#39424b");
        for (var i = 0; i < 9; i++)
        {
            var (a, b) = (i * 0.9f, (i + 1) * 0.9f);
            n.Stange(P(i, a), P(i + 1, b), 0.055f, 0.055f, 3);
        }
        n.Mit("#d2a02f").Gedreht(8, (-0.22f, 0.5f), (1.1f, 0.5f));
        n.Mit("#8e6a1c").Gedreht(8, (0.3f, 0.54f), (0.46f, 0.54f));
        n.Mit(Eisen).Gedreht(8, (1.1f, 0.42f), (1.3f, 0.34f));
        for (var i = 0; i < 4; i++)
        {
            var w = Mathf.Tau * i / 4;
            n.Stange(new(1.2f, Mathf.Cos(w) * 0.25f, Mathf.Sin(w) * 0.25f), new(1.6f, Mathf.Cos(w) * 0.42f, Mathf.Sin(w) * 0.42f), 0.07f, 0.05f, 4);
        }
        n.Mit(Rot, 1f).Ort(0.1f, 0.42f, 0.3f).Kugel(0.16f, 1);
        return n;

        static Vector3 P(int i, float w)
        {
            var t = i / 9f;
            return new Vector3(-1.5f + (t * 1.25f), Mathf.Cos(w) * ((t * 0.5f) + 0.03f), Mathf.Sin(w) * ((t * 0.5f) + 0.03f));
        }
    }

    /// <summary>Berg aus altem Kabel nach Skizze 10: dicke Kabelschlaufen in Rost und Blaugrau um einen dunklen Kern, zwei rote Lampen als Augen. Mitte im Ursprung.</summary>
    private static Netz Knaeuel()
    {
        var n = new Netz();
        n.Mit("#23282e").Kugel(1.55f, 1, 0.15f, 5);
        string[] farben = ["#a4553e", "#587a90", "#b8624a", "#466276", "#8e4837", "#66889e"];
        var z = new Random(10);
        for (var i = 0; i < 20; i++)
        {
            // jede Schlaufe schief um den Kern, unregelmaessig gross und aus der Mitte geschoben
            var gross = 1.7f + (z.NextSingle() * 0.85f);
            n.Mit(farben[i % farben.Length]).Lage = new Transform3D(
                (new Basis(Vector3.Up, z.NextSingle() * Mathf.Tau) * new Basis(Vector3.Back, z.NextSingle() * Mathf.Tau)).Scaled(new Vector3(1f, 0.94f, 1f)),
                new Vector3((z.NextSingle() - 0.5f) * 1.1f, (z.NextSingle() - 0.5f) * 0.9f, (z.NextSingle() - 0.5f) * 0.9f));
            n.Reif(gross, 0.15f + (z.NextSingle() * 0.06f), 14, 5, 0, 300 + (z.Next(2) * 60));
        }
        n.Mit(Eisen).Ort(-1.15f, 0.55f, 2.05f).Kugel(0.52f, 1);
        n.Ort(0.15f, -0.25f, 2.25f).Kugel(0.38f, 1);
        n.Mit(Rot, 1f).Ort(-1.2f, 0.55f, 2.3f).Kugel(0.38f, 1);
        n.Ort(0.12f, -0.25f, 2.44f).Kugel(0.25f, 1);
        return n;
    }

    /// <summary>Klaue eines Greifarms: Gelenk und drei Finger nach oben (+y).</summary>
    private static Netz Klaue()
    {
        var n = new Netz();
        n.Mit("#3a424b").Kugel(0.4f, 1);
        for (var i = 0; i < 3; i++)
        {
            var w = Mathf.Tau * i / 3;
            var (c, s) = (Mathf.Cos(w), Mathf.Sin(w));
            n.Mit("#59636e").Stange(new(c * 0.2f, 0.2f, s * 0.2f), new(c * 0.55f, 0.65f, s * 0.55f), 0.13f, 0.11f, 4);
            n.Mit("#8d98a2").Stange(new(c * 0.55f, 0.62f, s * 0.55f), new(c * 0.2f, 1.25f, s * 0.2f), 0.12f, 0.02f, 4);
        }
        return n;
    }

    private static Netz Container()
    {
        var n = new Netz();
        n.Mit("#ffffff").Ort(0, 1.25f, 0).Kasten(8, 2.5f, 2.6f);
        n.Mit("#d8d8d8");
        for (var i = 0; i < 9; i++)
        {
            n.Ort(-3.6f + (i * 0.9f), 1.25f, 1.32f).Kasten(0.12f, 2.2f, 0.07f);
        }
        return n;
    }

    private static Netz Fisch()
    {
        var n = new Netz();
        n.Mit("#ffffff").Ort(gx: 1, gy: 1, gz: 0.55f).Gedreht(6, (-0.42f, 0.06f), (-0.05f, 0.22f), (0.25f, 0.18f), (0.48f, 0.02f));
        n.Dreieck(new(-0.4f, 0, 0.04f), new(-0.72f, 0.24f, 0), new(-0.72f, -0.24f, 0), new(-0.5f, 0, -1));
        n.Dreieck(new(-0.4f, 0, -0.04f), new(-0.72f, 0.24f, 0), new(-0.72f, -0.24f, 0), new(-0.5f, 0, 1));
        n.Dreieck(new(-0.1f, 0.18f, 0.02f), new(0.14f, 0.18f, 0.02f), new(-0.12f, 0.36f, 0), new(0, 0.2f, -1));
        n.Mit("#20252b").Ort(0.27f, 0.05f, 0.085f).Kugel(0.03f, 0);
        return n;
    }
}
