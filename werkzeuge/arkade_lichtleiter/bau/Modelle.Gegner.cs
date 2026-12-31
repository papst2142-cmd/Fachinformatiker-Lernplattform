using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Die 15 Tiere (Plan SS-18, gebaut nach ARK-62): je Gebiet drei. Alle schauen nach links (-x, dem Boot entgegen), die Seite zur Kamera ist +z.
/// Farbregel: Orange/Rot = Gefahr, Gelb = Schallziel, gelber Griffring = greifen. Tiere werden nur vertrieben, nie verletzt.
/// </summary>
public static partial class Modelle
{
    public static IEnumerable<(string Name, Netz Netz)> Gegner()
    {
        // Kuestenmeer (1 bis 10)
        yield return ("g_muraene", MuraeneFein());
        yield return ("g_muraenenfels", Muraenenfels());
        yield return ("g_kugelfisch", Kugelfisch());
        yield return ("g_barrakuda", BarrakudaFein());
        // Nordmeer (11 bis 15)
        yield return ("g_robbe", RobbeFein());
        yield return ("g_hai", Hai());
        yield return ("g_maehne", Maehne());
        yield return ("g_maehne_faeden", MaehneFaeden());
        // Feuergrund (16 bis 20)
        yield return ("g_glutaal", Glutaal());
        yield return ("g_eisenschnecke", Eisenschnecke());
        yield return ("g_spuckfisch", SpuckfischFein());
        yield return ("g_glutblase", new Netz().Mit("#ff7a2a", 1f).Kugel(0.22f, 1, 0.1f, 6));
        // Abgrund (21 bis 25)
        yield return ("g_viperfisch", Viperfisch());
        yield return ("g_schleimaal", Schleimaal());
        yield return ("g_schleim", new Netz().Mit("#e8efe4", 0.15f).Kugel(1f, 1, 0.3f, 9));
        yield return ("g_staatsglied", Staatsglied());
        // Heimathafen (26 bis 30)
        yield return ("g_muell", Muellknaeuel());
        yield return ("g_kormoran", Kormoran());
        yield return ("g_blase", new Netz().Mit("#e6f6ff", 0.3f).Kugel(0.12f, 0));
        yield return ("g_wollkrabbe", Wollkrabbe());
    }

    /// <summary>Glatter Aalleib als Schlauch (Haut ueber Ringe) entlang einer Welle, vorn dick, hinten spitz; keine Perlenkette aus Kugeln.</summary>
    private static Netz Aalkoerper(Netz n, string farbe, int glieder, float laenge, float dick, float welle, float leuchtet = 0f)
    {
        const int seiten = 7;
        var ringe = new List<Vector3[]>();
        var stufen = (glieder * 2) + 1;
        for (var k = 0; k <= stufen; k++)
        {
            var t = k / (float)stufen;
            var mitte = new Vector3(t * laenge, Mathf.Sin(t * 5f) * welle, 0);
            var richtung = new Vector3(laenge, Mathf.Cos(t * 5f) * 5f * welle, 0).Normalized();
            var quer = new Vector3(-richtung.Y, richtung.X, 0);
            // Kopf rund, Schwanz spitz zulaufend
            var d = k == 0 ? dick * 0.55f : k == stufen ? 0.01f : dick * (1f - (0.75f * t)) * (t < 0.06f ? 0.85f : 1f);
            var ring = new Vector3[seiten];
            for (var i = 0; i < seiten; i++)
            {
                var w = Mathf.Tau * (i + (k % 2 * 0.5f)) / seiten;
                ring[i] = mitte + (quer * Mathf.Cos(w) * d) + (Vector3.Back * Mathf.Sin(w) * d * 0.9f);
            }
            ringe.Add(ring);
        }
        n.Mit(farbe, leuchtet).Haut(ringe);
        var vorn = ringe[0];
        for (var i = 0; i < seiten; i++)
        {
            n.Dreieck(new Vector3(-dick * 0.35f, 0, 0), vorn[i], vorn[(i + 1) % seiten], Netz.Mitte(ringe[1]));
        }
        return n;
    }

    /// <summary>
    /// Fels mit Hoehle fuer die Muraene: ein Felsrohr ragt schraeg nach vorn links aus dem Stein; innen dunkle Wand und hinten schwarz, so sieht man
    /// in ein echtes Loch hinein (keine flache Scheibe davor).
    /// </summary>
    private static Netz Muraenenfels()
    {
        var n = new Netz();
        n.Mit("#4a4f4a").Ort(0.25f, 0, -0.1f, gx: 1.4f, gy: 1.1f, gz: 1.0f).Kugel(1f, 1, 0.25f, 41);
        // Felsrand der Hoehle (Rohr um x, gedreht: oeffnet nach vorn links)
        n.Mit("#565c56").Ort(-0.85f, 0.2f, 0.55f, ry: 55).Rohr(9, 0.5f, 0.36f, 0.32f);
        // Innenwand dunkel, ganz hinten schwarz
        n.Mit("#1a1d1a").Ort(-0.74f, 0.2f, 0.39f, ry: 55).Rohr(9, 0.37f, 0.33f, 0.36f);
        n.Mit("#030404").Ort(-0.59f, 0.2f, 0.18f, ry: 55, gx: 0.06f, gy: 0.34f, gz: 0.34f).Kugel(1f, 1);
        return n;
    }

    /// <summary>Muraene, 2,6 m, Kopf links mit offenem Maul, gelben Augen.</summary>
    private static Netz Muraene()
    {
        var n = new Netz();
        Aalkoerper(n, "#5d6a2e", 8, 2.6f, 0.32f, 0.12f);
        n.Mit("#6e7d36").Ort(-0.15f, 0.05f, 0, gx: 0.5f, gy: 0.34f, gz: 0.3f).Kugel(1f, 1);
        n.Mit("#8c2a20").Ort(-0.5f, -0.06f, 0, rz: -18, gx: 0.3f, gy: 0.08f, gz: 0.22f).Kugel(1f, 0);
        n.Mit("#ffd23a", 1f).Ort(-0.3f, 0.2f, 0.24f).Kugel(0.08f, 0);
        n.Mit("#e4e6e4").Ort().Stange(new(-0.55f, -0.02f, 0.1f), new(-0.6f, -0.14f, 0.1f), 0.025f, 0.005f, 4);
        n.Stange(new(-0.45f, -0.02f, 0.12f), new(-0.48f, -0.13f, 0.12f), 0.025f, 0.005f, 4);
        return n;
    }

    /// <summary>Kugelfisch aufgeblaeht: hellbraune Kugel, rundum orange Stacheln (Gefahr), kleine Flossen, grosse Augen.</summary>
    private static Netz Kugelfisch()
    {
        var n = new Netz();
        n.Mit("#c8a870").Kugel(0.8f, 2, 0.02f, 3);
        n.Mit("#f0e6cc").Ort(0, -0.3f, 0.2f, gx: 0.7f, gy: 0.5f, gz: 0.65f).Kugel(1f, 1);
        n.Mit("#ff7a2a", 0.4f);
        var z = new Random(12);
        for (var i = 0; i < 40; i++)
        {
            var v = new Vector3(z.NextSingle() - 0.5f, z.NextSingle() - 0.5f, z.NextSingle() - 0.5f).Normalized();
            n.Ort().Stange(v * 0.75f, v * 1.12f, 0.05f, 0.005f, 3);
        }
        n.Mit("#101010").Ort(-0.55f, 0.25f, 0.45f).Kugel(0.13f, 0);
        n.Mit("#a88850").Ort(0.75f, 0, 0, rz: 90, gx: 0.3f, gy: 0.05f, gz: 0.25f).Kugel(1f, 0);
        return n;
    }

    /// <summary>Barrakuda, 1,6 m: schlank, silbern, dunkle Streifen, vorgeschobener Unterkiefer.</summary>
    private static Netz Barrakuda()
    {
        var n = new Netz();
        n.Mit("#c8d0d6", 0.1f).Ort(gx: 0.85f, gy: 0.16f, gz: 0.14f).Kugel(1f, 2);
        n.Mit("#3a4650");
        for (var i = 0; i < 4; i++)
        {
            n.Ort(-0.3f + (i * 0.25f), 0.06f, 0.1f, gx: 0.04f, gy: 0.1f, gz: 0.05f).Kugel(1f, 0);
        }
        n.Ort(0.95f, 0, 0, gx: 0.05f, gy: 0.22f, gz: 0.03f).Kugel(1f, 0);
        n.Mit("#a8b0b6").Ort(-0.82f, -0.04f, 0, rz: 8, gx: 0.2f, gy: 0.05f, gz: 0.08f).Kugel(1f, 0);
        n.Mit("#101010").Ort(-0.62f, 0.05f, 0.1f).Kugel(0.035f, 0);
        return n;
    }

    /// <summary>Robbe, 1,8 m: grau gefleckt, runder Kopf mit Barthaaren, Vorder- und Hinterflossen.</summary>
    private static Netz Robbe()
    {
        var n = new Netz();
        n.Mit("#8a8e90").Ort(0.2f, 0, 0, gx: 0.9f, gy: 0.42f, gz: 0.42f).Kugel(1f, 2, 0.02f, 5);
        n.Ort(-0.62f, 0.12f, 0, gx: 0.34f, gy: 0.3f, gz: 0.3f).Kugel(1f, 1);
        n.Mit("#5e6264");
        foreach (var (x, y) in new[] { (0.1f, 0.25f), (0.5f, 0.2f), (-0.2f, 0.3f), (0.7f, -0.1f) })
        {
            n.Ort(x, y, 0.32f, gx: 0.08f, gy: 0.06f, gz: 0.05f).Kugel(1f, 0);
        }
        n.Ort(1.15f, 0, 0, gx: 0.3f, gy: 0.06f, gz: 0.25f).Kugel(1f, 0);
        n.Ort(-0.1f, -0.38f, 0.25f, rz: 30, gx: 0.26f, gy: 0.06f, gz: 0.12f).Kugel(1f, 0);
        n.Mit("#101010").Ort(-0.78f, 0.22f, 0.2f).Kugel(0.06f, 0);
        n.Ort(-0.94f, 0.12f, 0.08f).Kugel(0.05f, 0);
        n.Mit("#d8d8d0").Ort();
        foreach (var w in new[] { -0.08f, 0f, 0.08f })
        {
            n.Stange(new(-0.9f, 0.08f, 0.15f), new(-1.15f, 0.08f + w, 0.25f), 0.008f, 0.004f, 3);
        }
        return n;
    }

    /// <summary>Groenlandhai, 6 m: plumper, spindelfoermiger Koerper mit stumpfer Schnauze, hellerer Bauch, Maul-Linie, Kiemenspalten,
    /// spitze Rueckenflossen, Brustflossen und Sichelschwanz; blasse, leicht schimmernde Augen (man sieht ihn im Dunkeln zuerst an den Augen).
    /// Kopf bei -x.</summary>
    private static Netz Hai()
    {
        var n = new Netz();
        (float, float)[] form = [(-3.0f, 0f), (-2.9f, 0.32f), (-2.55f, 0.62f), (-1.6f, 0.86f), (-0.2f, 0.92f), (1.2f, 0.7f), (2.3f, 0.36f), (2.95f, 0.15f), (3.05f, 0f)];
        n.Mit("#5f676e").Ort(gy: 0.92f, gz: 0.82f).Gedreht(10, form);
        n.Mit("#a3abb0").Ort(0.1f, -0.26f, 0, gx: 0.92f, gy: 0.66f, gz: 0.74f).Gedreht(10, form);
        // Flossen: flache, spitz zulaufende Blaetter
        n.Mit("#525a61");
        n.Ort(gz: 0.16f).Stange(new(-0.4f, 0.62f, 0), new(0.45f, 1.75f, 0), 0.5f, 0.03f, 4);
        n.Ort(gz: 0.16f).Stange(new(1.3f, 0.45f, 0), new(1.75f, 1.0f, 0), 0.24f, 0.02f, 4);
        n.Ort(gz: 0.16f).Stange(new(2.75f, 0.05f, 0), new(3.75f, 1.15f, 0), 0.3f, 0.03f, 4);
        n.Ort(gz: 0.16f).Stange(new(2.75f, -0.05f, 0), new(3.45f, -0.8f, 0), 0.24f, 0.03f, 4);
        n.Ort(0, 0, 0.62f, gz: 0.16f).Stange(new(-1.35f, -0.45f, 0), new(-0.35f, -1.35f, 0), 0.38f, 0.03f, 4);
        n.Ort(0, 0, 0.3f, gz: 0.16f).Stange(new(0.9f, -0.5f, 0), new(1.35f, -0.95f, 0), 0.16f, 0.02f, 4);
        // Maul-Linie unter der Schnauze, Kiemenspalten
        n.Mit("#1a1c1e");
        n.Ort(-2.45f, -0.36f, 0.44f, rz: 12, gx: 0.42f, gy: 0.045f, gz: 0.16f).Kugel(1f, 0);
        for (var i = 0; i < 4; i++)
        {
            n.Ort(-1.85f + (i * 0.16f), -0.02f, 0.7f, rz: 8, gx: 0.035f, gy: 0.3f, gz: 0.05f).Kugel(1f, 0);
        }
        // Auge: blasser, schimmernder Ring mit dunkler Pupille
        n.Mit("#d8f0e8", 0.7f).Ort(-2.25f, 0.2f, 0.42f, gx: 0.17f, gy: 0.15f, gz: 0.1f).Kugel(1f, 1);
        n.Mit("#101214").Ort(-2.28f, 0.2f, 0.5f).Kugel(0.075f, 0);
        return n;
    }

    /// <summary>Loewenmaehnenqualle: rot-oranger Schirm 1,4 m (der Vorhang aus Nesselfaeden ist ein eigenes Modell, damit er wachsen kann).</summary>
    private static Netz Maehne()
    {
        var n = new Netz();
        n.Mit("#c8502a", 0.35f).Ort(gx: 1.4f, gy: 0.8f, gz: 1.4f).Kugel(1f, 2, nur: p => p.Y > 0.02f);
        n.Mit("#e8a050", 0.3f).Ort(0, -0.05f, 0, gx: 1.1f, gy: 0.35f, gz: 1.1f).Kugel(1f, 1);
        return n;
    }

    /// <summary>
    /// Vorhang aus 26 Nesselfaeden unter dem Schirm (Gefahr, orange leuchtend), oben bei y 0, unten zwischen 0,7 und 1 (lang = 1): die Anzeige streckt
    /// ihn in y so weit, wie die Faeden gerade herabhaengen (<c>MaehneSpitze</c>), die Dicke bleibt dabei gleich.
    /// </summary>
    private static Netz MaehneFaeden()
    {
        var n = new Netz();
        n.Mit("#ff7a3a", 0.6f).Ort();
        var z = new Random(21);
        for (var i = 0; i < 26; i++)
        {
            var x = -1.3f + (i * 0.1f);
            var t = (z.NextSingle() - 0.5f) * 0.6f;
            var tief = 0.7f + (z.NextSingle() * 0.3f);
            n.Stange(new(x, 0f, t), new(x + ((z.NextSingle() - 0.5f) * 0.6f), -tief, t), 0.025f, 0.008f, 3);
        }
        return n;
    }

    /// <summary>
    /// Glutaal, 2,4 m: gluehend wie Lava (oranger, leuchtender Leib), darueber dunkle Krustenplatten auf dem Ruecken, zwischen denen die Glut
    /// durchscheint; heller Kopf mit gelbem Auge. Schlaengelt sich aus der heissen Spalte.
    /// </summary>
    private static Netz Glutaal()
    {
        var n = new Netz();
        Aalkoerper(n, "#ff6a1a", 9, 2.4f, 0.24f, 0.18f, 0.85f);
        // Krustenplatten oben auf dem Ruecken, mit Luecken: dort glueht es durch
        n.Mit("#3a1c14");
        for (var i = 1; i < 9; i++)
        {
            var t = (i + 0.2f) / 9.5f;
            var d = 0.24f * (1f - (0.75f * t));
            n.Ort(t * 2.4f, (Mathf.Sin(t * 5f) * 0.18f) + (d * 0.55f), -0.02f, rz: -Mathf.Cos(t * 5f) * 20f, gx: 0.13f, gy: d * 0.55f, gz: d * 0.85f).Kugel(1f, 0, 0.15f, i);
        }
        // Kopf heller, Maul dunkel, gelbes Auge
        n.Mit("#ffb03a", 1f).Ort(0.02f, 0.02f, 0, gx: 0.2f, gy: 0.15f, gz: 0.17f).Kugel(1f, 1);
        n.Mit("#2a0e08").Ort(-0.12f, -0.06f, 0.05f, gx: 0.1f, gy: 0.025f, gz: 0.1f).Kugel(1f, 0);
        n.Mit("#ffe680", 1f).Ort(0.02f, 0.08f, 0.15f).Kugel(0.04f, 0);
        return n;
    }

    /// <summary>Schuppenfuss-Schnecke mit Eisenpanzer, 0,9 m: schwarzes Gehaeuse, gelber Rand am Gehaeuse = man kann sie greifen.</summary>
    private static Netz Eisenschnecke()
    {
        var n = new Netz();
        n.Mit("#1a1c20").Ort(0, 0.45f, 0, gx: 0.55f, gy: 0.5f, gz: 0.45f).Kugel(1f, 2, 0.04f, 4);
        n.Mit("#2a2c30").Ort(0.1f, 0.55f, 0.3f, gx: 0.3f, gy: 0.3f, gz: 0.2f).Kugel(1f, 1);
        n.Mit("#3a3c40").Ort(0.12f, 0.58f, 0.44f).Kugel(0.12f, 0);
        n.Mit("#ffd23a", 0.5f).Ort(0, 0.45f, 0, rx: 90).Reif(0.5f, 0.05f, 14, 4);
        n.Mit("#4a3a30").Ort(-0.2f, 0.08f, 0, gx: 0.65f, gy: 0.12f, gz: 0.3f).Kugel(1f, 1);
        n.Mit("#20222a");
        for (var i = 0; i < 6; i++)
        {
            n.Ort(-0.6f + (i * 0.16f), 0.07f, 0.28f, gx: 0.06f, gy: 0.05f, gz: 0.04f).Kugel(1f, 0);
        }
        return n;
    }

    /// <summary>Spuckfisch, 1,2 m: dicker Kopf, grosses Maul, glimmende orange Backen (dort holt er die Glutblasen her).</summary>
    private static Netz Spuckfisch()
    {
        var n = new Netz();
        n.Mit("#4a3a40").Ort(0.1f, 0, 0, gx: 0.65f, gy: 0.42f, gz: 0.35f).Kugel(1f, 2, 0.03f, 2);
        n.Ort(0.85f, 0, 0, gx: 0.1f, gy: 0.35f, gz: 0.04f).Kugel(1f, 0);
        n.Mit("#ff7a2a", 0.9f).Ort(-0.3f, -0.08f, 0.28f, gx: 0.2f, gy: 0.15f, gz: 0.1f).Kugel(1f, 1);
        n.Mit("#1a1012").Ort(-0.62f, 0.02f, 0, gx: 0.12f, gy: 0.16f, gz: 0.2f).Kugel(1f, 1);
        n.Mit("#ffd23a", 1f).Ort(-0.35f, 0.2f, 0.26f).Kugel(0.06f, 0);
        n.Mit("#5a4a50").Ort(0.1f, 0.42f, 0, rz: -20, gx: 0.35f, gy: 0.15f, gz: 0.03f).Kugel(1f, 0);
        return n;
    }

    /// <summary>Viperfisch, 1,3 m: schwarz, riesige Zaehne, rotes Auge; nur im Bootslicht gut zu sehen.</summary>
    private static Netz Viperfisch()
    {
        var n = new Netz();
        n.Mit("#14161c").Ort(0.2f, 0, 0, gx: 0.75f, gy: 0.2f, gz: 0.14f).Kugel(1f, 2);
        n.Ort(-0.42f, 0.02f, 0, gx: 0.25f, gy: 0.24f, gz: 0.16f).Kugel(1f, 1);
        n.Mit("#ff3a2a", 1f).Ort(-0.45f, 0.1f, 0.14f).Kugel(0.06f, 0);
        n.Mit("#f0f0e8", 0.5f).Ort();
        foreach (var (x, oben) in new[] { (-0.6f, true), (-0.5f, true), (-0.62f, false), (-0.52f, false), (-0.42f, false) })
        {
            n.Stange(new(x, oben ? 0.02f : -0.1f, 0.08f), new(x - 0.04f, oben ? -0.3f : 0.18f, 0.1f), 0.022f, 0.004f, 3);
        }
        n.Mit("#9a7aff", 1f);
        for (var i = 0; i < 6; i++)
        {
            n.Ort(-0.2f + (i * 0.17f), -0.14f, 0.1f).Kugel(0.025f, 0);
        }
        return n;
    }

    /// <summary>Schleimaal (Inger), 1,4 m, blass rosa-grau, ohne Augen; haengt sich ans Kabel.</summary>
    private static Netz Schleimaal()
    {
        var n = new Netz();
        Aalkoerper(n, "#e0b0b8", 7, 1.4f, 0.15f, 0.08f);
        n.Mit("#d8b8b8");
        foreach (var w in new[] { -0.06f, 0.06f })
        {
            n.Ort().Stange(new(-0.1f, 0, w), new(-0.24f, -0.06f + w, w), 0.012f, 0.004f, 3);
        }
        return n;
    }

    /// <summary>Ein Glied der Staatsqualle: durchscheinende Glocke mit roten Nesselknoten (eine Kette aus 20 Gliedern ist die Wand mit Luecken).</summary>
    private static Netz Staatsglied()
    {
        var n = new Netz();
        n.Mit("#d8f0ff", 0.25f).Ort(gx: 0.28f, gy: 0.22f, gz: 0.28f).Kugel(1f, 1);
        n.Mit("#ff4a2a", 0.8f);
        n.Ort(0, -0.3f, 0).Kugel(0.07f, 0);
        n.Ort(0.1f, -0.45f, 0.05f).Kugel(0.05f, 0);
        n.Mit("#ff8a6a", 0.5f).Ort().Stange(new(0, -0.2f, 0), new(0.05f, -0.6f, 0.05f), 0.015f, 0.006f, 3);
        return n;
    }

    /// <summary>
    /// Muellknaeuel: eine weisse Plastiktuete mit zwei Henkeln, eine gruene Flasche mit blauem Deckel und Etikett, eine rote Getraenkedose mit
    /// Silberrand, alles in einer alten Leine verheddert, oben eine gelbe Schwimmerkugel mit Ring (greifen und mitnehmen).
    /// </summary>
    private static Netz Muellknaeuel()
    {
        var n = new Netz();
        // Tuete: flacher, zerknitterter Beutel, oben zusammengerafft, zwei grosse Henkel (zum Betrachter hin)
        n.Mit("#eef2f2", 0.1f).Ort(-0.35f, 0.05f, 0, rz: 8, gx: 0.38f, gy: 0.48f, gz: 0.2f).Kugel(1f, 1, 0.1f, 13);
        n.Ort(-0.39f, 0.52f, 0, rz: 8, gx: 0.26f, gy: 0.08f, gz: 0.14f).Kugel(1f, 0, 0.1f, 14);
        n.Mit("#e2e8e8");
        foreach (var x in new[] { -0.5f, -0.27f })
        {
            n.Ort(x, 0.56f, 0, ry: 90).Reif(0.13f, 0.024f, 10, 4, -90, 90);
        }
        // Flasche: Bauch, Schulter, Hals, blauer Deckel, weisses Etikett
        n.Mit("#2f9a52").Ort(0.42f, -0.12f, 0.1f, rz: -62).Gedreht(8, (-0.42f, 0f), (-0.4f, 0.13f), (0.12f, 0.13f), (0.24f, 0.07f), (0.36f, 0.05f), (0.37f, 0f));
        n.Mit("#f2f2f2").Ort(0.42f, -0.12f, 0.1f, rz: -62).Gedreht(8, (-0.22f, 0.137f), (0.0f, 0.137f));
        n.Mit("#2a5ad8").Ort(0.42f, -0.12f, 0.1f, rz: -62).Gedreht(8, (0.36f, 0.06f), (0.44f, 0.06f), (0.45f, 0f));
        // Dose: rot, oben und unten Silberrand
        n.Mit("#d0282a").Ort(0.0f, -0.42f, 0.25f, rx: 90, rz: 20).Saeule(10, 0.12f, 0.12f, 0.34f);
        n.Mit("#c8ccd0").Ort(0.0f, -0.42f, 0.25f, rx: 90, rz: 20).Saeule(10, 0.115f, 0.115f, 0.02f);
        n.Ort(0.0f, -0.42f, 0.59f, rx: 90, rz: 20).Saeule(10, 0.115f, 0.1f, 0.02f);
        n.Mit("#f2f2f2").Ort(0.0f, -0.42f, 0.25f, rx: 90, rz: 20).Saeule(10, 0.122f, 0.122f, 0.05f);
        // alte Leine, quer durch alles
        n.Mit("#7a6a3a").Ort();
        n.Stange(new(-0.75f, 0.35f, 0.2f), new(0.7f, -0.35f, 0.3f), 0.022f, 0.022f, 4);
        n.Stange(new(-0.6f, -0.35f, 0.3f), new(0.6f, 0.35f, 0.2f), 0.022f, 0.022f, 4);
        n.Stange(new(0f, 0.25f, 0.1f), new(0f, 0.75f, 0f), 0.02f, 0.02f, 4);
        n.Mit("#ffd23a", 0.4f).Ort(0, 0.85f, 0).Kugel(0.16f, 1);
        n.Ort(0, 1.06f, 0, rx: 90).Reif(0.1f, 0.025f, 12, 4);
        return n;
    }

    /// <summary>Kormoran im Tauchstoss, 0,9 m: schwarz, Fluegel angelegt, Kopf voraus nach unten, oranger Schnabelgrund.</summary>
    private static Netz Kormoran()
    {
        var n = new Netz();
        n.Mit("#16181c").Ort(gx: 0.45f, gy: 0.14f, gz: 0.16f).Kugel(1f, 2);
        n.Ort(-0.52f, 0, 0, gx: 0.14f, gy: 0.08f, gz: 0.08f).Kugel(1f, 1);
        n.Mit("#20242a").Ort(0.1f, 0.08f, 0.12f, rz: 8, gx: 0.42f, gy: 0.05f, gz: 0.12f).Kugel(1f, 0);
        n.Mit("#e08a2a").Ort(-0.62f, -0.01f, 0, gx: 0.06f, gy: 0.05f, gz: 0.05f).Kugel(1f, 0);
        n.Mit("#3a3a30").Ort(-0.78f, -0.02f, 0, gx: 0.14f, gy: 0.025f, gz: 0.025f).Kugel(1f, 0);
        n.Mit("#3aa04a", 0.6f).Ort(-0.55f, 0.04f, 0.07f).Kugel(0.02f, 0);
        n.Mit("#16181c").Ort(0.5f, 0, 0, gx: 0.2f, gy: 0.03f, gz: 0.12f).Kugel(1f, 0);
        return n;
    }

    /// <summary>Wollhandkrabbe, 0,7 m: braun-oliv, Scheren mit hellem, pelzigem Besatz.</summary>
    private static Netz Wollkrabbe()
    {
        var n = new Netz();
        n.Mit("#6a5a36").Ort(0, 0.3f, 0, gx: 0.38f, gy: 0.18f, gz: 0.32f).Kugel(1f, 1, 0.05f, 6);
        n.Mit("#1a1a14").Ort(-0.3f, 0.42f, 0.12f).Kugel(0.04f, 0);
        n.Ort(-0.3f, 0.42f, -0.12f).Kugel(0.04f, 0);
        n.Mit("#7a6a40").Ort();
        foreach (var s in new[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
            {
                var z = s * (0.2f + (i * 0.08f));
                n.Stange(new(0.05f - (i * 0.12f), 0.28f, z * 0.6f), new(0.15f - (i * 0.15f), 0.4f, z * 1.4f), 0.03f, 0.03f, 3);
                n.Stange(new(0.15f - (i * 0.15f), 0.4f, z * 1.4f), new(0.2f - (i * 0.15f), 0f, z * 1.6f), 0.03f, 0.012f, 3);
            }
            n.Mit("#7a6a40").Ort().Stange(new(-0.25f, 0.3f, s * 0.2f), new(-0.5f, 0.3f, s * 0.3f), 0.04f, 0.04f, 3);
            // Schere als grobe Kugel (20 statt 80 Dreiecke, ARK-68: Krake mit Finger auf dem breiten Handy lag bei 40 222)
            n.Mit("#d8ccb0").Ort(-0.58f, 0.3f, s * 0.32f, gx: 0.12f, gy: 0.1f, gz: 0.1f).Kugel(1f, 0, 0.3f, 3);
            n.Mit("#5a4a2a").Ort(-0.72f, 0.32f, s * 0.32f, gx: 0.08f, gy: 0.04f, gz: 0.05f).Kugel(1f, 0);
            n.Mit("#7a6a40").Ort();
        }
        return n;
    }
}
