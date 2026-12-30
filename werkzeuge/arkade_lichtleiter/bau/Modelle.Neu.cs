using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Modelle der Abschnitte 11 bis 30 (Weisung ARK-23, Plan SS-12 mit SS-12a): neue Gefahren, die vier grossen Gegner, Kulisse der Landschaften Nordmeer,
/// Feuergrund, Abgrund und Heimathafen und die Ziele am Ende jedes Abschnitts. Farbregel 4a: Tuerkis = Strom und Bruch, Gelb = Schallziel, gelber
/// Griffring = greifen, Orange/Rot = Gefahr, Weiss-Hellblau leuchtend = Ziel fuer eine Mine. Weisse Teile bekommen ihre Farbe je Stueck aus der Meereswelt.
/// </summary>
public static partial class Modelle
{
    private const string Eis = "#dff2ff", EisBlau = "#a8d4ee", EisTief = "#7fb2d4", Glut = "#ff7a2a", Stein = "#2c2a2e", Knochen = "#e8e0cc", Haut = "#7a3a4a", Silber = "#c8d0d6";

    public static IEnumerable<(string Name, Netz Netz)> Neu()
    {
        // ---------- Gefahren ----------
        // Eiszapfen: Spitze nach unten, Ursprung oben, 1,6 m lang
        yield return ("zapfen", Zapfen());
        yield return ("kruste", Kruste());
        yield return ("frost", Frost());
        yield return ("kiel", Kiel());
        yield return ("furche", new Netz().Mit("#3a3830").Ort(0, 0.02f, 0, gx: 1f, gy: 0.04f, gz: 0.7f).Kugel(1f, 0, 0.1f, 2));
        yield return ("bims", new Netz().Mit("#b9b4a8").Kugel(1f, 1, 0.22f, 7));
        yield return ("koeder_klein", KoederKlein());
        yield return ("koederlicht", new Netz().Mit("#ffffff", 1f).Kugel(1f, 1));
        yield return ("welle", Welle());
        yield return ("schiffsschraube", Schiffsschraube());
        yield return ("rumpf", Schiffsrumpf());
        yield return ("baggerkopf", Baggerkopf());
        yield return ("schatten", new Netz().Mit("#000000").Ort(gx: 1f, gy: 0.02f, gz: 0.6f).Kugel(1f, 1));
        // ---------- grosse Gegner ----------
        yield return ("eisberg", Eisberg());
        yield return ("riss", Riss());
        yield return ("brocken", new Netz().Mit(EisBlau).Kugel(1f, 0, 0.25f, 4));
        yield return ("feuerberg", Feuerberg());
        yield return ("schlot_gross", SchlotGross());
        yield return ("deckel", Deckel());
        yield return ("deckel_zu", DeckelZu());
        yield return ("lavabombe", new Netz().Mit("#ff6a1a", 1f).Kugel(1f, 1, 0.18f, 3));
        yield return ("faenger", Faenger());
        yield return ("kiefer", Kiefer());
        yield return ("krake", Krake());
        yield return ("tentakel", Tentakel());
        yield return ("saugnapf", new Netz().Mit("#ffd23a", 1f).Ort(gx: 1f, gy: 1f, gz: 0.45f).Kugel(1f, 0));
        yield return ("auge", Auge());
        // ---------- Kulisse ----------
        yield return ("eisfels", new Netz().Mit(EisBlau).Ort(gx: 1f, gy: 0.8f, gz: 0.9f).Kugel(1f, 1, 0.24f, 11));
        yield return ("eisdecke", Eisdecke());
        yield return ("lavastein", Lavastein());
        yield return ("roehrenwurm", Roehrenwurm());
        yield return ("reifen", new Netz().Mit("#1c1e22").Ort(0, 0.25f, 0, rz: 90).Reif(0.5f, 0.2f, 12, 5));
        yield return ("poller", Poller());
        yield return ("walskelett", Walskelett());
        yield return ("spalte", Spalte());
        yield return ("geroell", new Netz().Mit("#6e6860").Kugel(0.9f, 1, 0.3f, 5));
        yield return ("rauch", new Netz().Mit("#3a3636").Kugel(1f, 1, 0.25f, 8));
        // ---------- Ziele am Ende der Abschnitte ----------
        foreach (var z in Ziele())
        {
            yield return z;
        }
        // ---------- Schlussbilder nach 20 und 30 ----------
        yield return ("insel", Insel());
        yield return ("rechenzentrum_land", RechenzentrumLand());
        foreach (var st in Stadt())
        {
            yield return st;
        }
        foreach (var g in Gegner())
        {
            yield return g;
        }
    }

    private static Netz Zapfen()
    {
        var n = new Netz();
        n.Mit(Eis, 0.15f).Ort(0, 0, 0, rx: 180).Saeule(6, 0.24f, 0.01f, 1.6f);
        n.Mit(EisBlau).Ort(0.12f, -0.1f, 0.05f, rx: 180).Saeule(5, 0.11f, 0.005f, 0.8f);
        n.Mit(Eis).Ort(0, 0.05f, 0, gx: 0.45f, gy: 0.12f, gz: 0.4f).Kugel(1f, 0, 0.2f, 3);
        return n;
    }

    /// <summary>Weisse Eiskruste ueber einem Bruch: kein Funke, kein Flackern; ein Schallring sprengt sie.</summary>
    private static Netz Kruste()
    {
        var n = new Netz();
        n.Mit(Eis).Ort(0, 0.05f, 0, gx: 1.05f, gy: 0.55f, gz: 0.6f).Kugel(1f, 1, 0.2f, 6);
        n.Mit(EisBlau);
        foreach (var (x, w) in new[] { (-0.6f, 30f), (-0.2f, -20f), (0.3f, 15f), (0.7f, -35f) })
        {
            n.Ort(x, 0.3f, 0.2f, rz: w).Saeule(4, 0.12f, 0.01f, 0.45f);
        }
        return n;
    }

    /// <summary>
    /// Der wachsende Eiszapfen (ARK-52, ARK-57 Punkt 3) als EIN Netz: Ursprung an der Eisdecke, die Spitze genau bei y = -1; die Meereswelt streckt
    /// ihn in y auf seine Laenge. Der Halbmesser folgt <c>Regeln.ZapfenHalb(u)</c> = 1,1 * (1 - 0,88 * u^1,8) (u = 0 Decke bis 1 Spitze; so weit
    /// macht er lahm) und bleibt immer innerhalb davon: oben breit in der Decke, unten spitz. Waagrechte Wuelste wie bei echtem Eis, oben
    /// blauer und dichter, zur Spitze hin heller und klarer (leicht durchscheinend), ohne starkes Leuchten (Farbregel: leuchtendes Weiss-Hellblau =
    /// Minenziel).
    /// </summary>
    private static Netz Frost()
    {
        var n = new Netz();
        var z = new Random(13);
        const int seiten = 9;
        static float Halb(float u) => 1.1f * (1f - (0.88f * Mathf.Pow(Mathf.Clamp(u, 0f, 1f), 1.8f)));
        // Kragen in der Decke, dann der Zapfen; der letzte Ring sitzt knapp ueber der Spitze
        var stufen = new List<(float Y, float R)> { (0.12f, 1.5f), (0.05f, 1.3f) };
        foreach (var u in new[] { 0f, 0.07f, 0.15f, 0.24f, 0.33f, 0.42f, 0.51f, 0.6f, 0.68f, 0.76f, 0.83f, 0.89f, 0.94f })
        {
            // Wuelste: jeder zweite Ring etwas eingezogen
            var wulst = stufen.Count % 2 == 0 ? 1f : 0.86f;
            stufen.Add((-u, Halb(u) * wulst));
        }
        var ringe = new List<Vector3[]>();
        foreach (var (y, r) in stufen)
        {
            var ring = new Vector3[seiten];
            for (var i = 0; i < seiten; i++)
            {
                var w = Mathf.Tau * (i + (ringe.Count % 2 * 0.5f)) / seiten;
                var rr = r * (0.86f + (z.NextSingle() * 0.12f));
                ring[i] = new Vector3(Mathf.Cos(w) * rr, y, Mathf.Sin(w) * rr);
            }
            ringe.Add(ring);
        }
        for (var k = 0; k + 1 < ringe.Count; k++)
        {
            var (farbe, leuchtet) = k < 4 ? (k % 2 == 0 ? EisBlau : "#bfe0f2", 0f)
                : k < 9 ? (k % 2 == 0 ? Eis : "#c8e6f6", 0.08f)
                : (k % 2 == 0 ? "#f2faff" : "#d6eefa", 0.14f);
            n.Mit(farbe, leuchtet).Haut([ringe[k], ringe[k + 1]], k);
        }
        // oben zu (in der Decke), unten die Spitze
        var oben = ringe[0];
        var unten = ringe[^1];
        n.Mit(EisBlau);
        for (var i = 0; i < seiten; i++)
        {
            n.Dreieck(Netz.Mitte(oben) + new Vector3(0, 0.05f, 0), oben[i], oben[(i + 1) % seiten], Netz.Mitte(oben) - new Vector3(0, 0.3f, 0));
        }
        n.Mit("#f2faff", 0.14f);
        for (var i = 0; i < seiten; i++)
        {
            n.Dreieck(new Vector3(0, -1f, 0), unten[i], unten[(i + 1) % seiten], Netz.Mitte(unten));
        }
        return n;
    }

    /// <summary>Kiel eines Eisbergs: ragt von oben bis zum Grund, Ursprung an der Unterkante.</summary>
    private static Netz Kiel()
    {
        var n = new Netz();
        var ringe = new List<Vector3[]>();
        var z = new Random(21);
        foreach (var (y, r) in new[] { (0f, 0.4f), (1.2f, 1.6f), (3f, 2.4f), (5.5f, 3f), (8f, 3.3f), (10f, 3.7f), (11.2f, 5f), (15f, 6f) })
        {
            var ring = new Vector3[9];
            for (var i = 0; i < ring.Length; i++)
            {
                var w = Mathf.Tau * (i + (ringe.Count % 2 * 0.5f)) / ring.Length;
                var rr = r * (0.8f + (z.NextSingle() * 0.4f));
                ring[i] = new Vector3(Mathf.Cos(w) * rr, y, Mathf.Sin(w) * rr * 0.7f);
            }
            ringe.Add(ring);
        }
        n.Mit(EisBlau).Haut(ringe);
        n.Mit(Eis).Ort(0.8f, 3.6f, 1.6f, gx: 1.1f, gy: 2f, gz: 0.5f).Kugel(1f, 0, 0.3f, 5);
        return n;
    }

    private static Netz KoederKlein()
    {
        var n = new Netz();
        // kleiner, dunkler Anglerfisch; sein Koeder haengt vor ihm an der Angel (Licht kommt aus der Meereswelt)
        n.Mit("#1c2026").Ort(0.5f, 0, 0, gx: 0.75f, gy: 0.5f, gz: 0.4f).Kugel(1f, 1, 0.08f, 2);
        n.Mit("#0c0e12").Ort(1.05f, -0.1f, 0, gx: 0.3f, gy: 0.28f, gz: 0.3f).Kugel(1f, 0);
        n.Mit("#ffd23a", 0.9f).Ort(0.9f, 0.18f, 0.32f).Kugel(0.07f, 0);
        n.Mit("#2a3038").Ort().Stange(new(0.75f, 0.42f, 0), new(-0.1f, 0.9f, 0), 0.04f, 0.015f, 4);
        n.Stange(new(-0.1f, 0.9f, 0), new(-0.45f, 0.35f, 0), 0.015f, 0.01f, 4);
        n.Mit("#1c2026").Ort(-0.35f, 0, 0, rz: 90).Saeule(4, 0.35f, 0.02f, 0.5f);
        return n;
    }

    /// <summary>
    /// Wasseroberflaeche im Sturm von unten (ARK-108): eine ebene, feine Flaeche von vor dem Bild bis an die Fernsicht. Wellen, Farbe und Schaum
    /// macht der Stoff <c>welle.gdshader</c>; vorn, wo man die Wellen gross sieht, sind die Dreiecke kleiner.
    /// </summary>
    private static Netz Welle()
    {
        var n = new Netz();
        n.Ort().Mit("#ffffff");
        float[] tiefen = [22f, 14f, 10f, 7f, 5f, 3f, 1f, -1f, -3f, -5f, -7f, -9.5f, -12f, -15f, -18f, -22f, -26f, -31f, -37f, -43.2f];
        for (var i = 0; i + 1 < tiefen.Length; i++)
        {
            var schritt = tiefen[i] > -12f ? 2f : 4f;
            var weit = tiefen[i] > -12f ? 48f : 84f;
            for (var x = -weit; x < weit; x += schritt)
            {
                n.Viereck(new(x, 0, tiefen[i]), new(x + schritt, 0, tiefen[i]), new(x + schritt, 0, tiefen[i + 1]), new(x, 0, tiefen[i + 1]), new Vector3(x, 20, tiefen[i]));
            }
        }
        return n;
    }

    /// <summary>Schiffsschraube allein (Nabe und vier Fluegel um die x-Achse); die Welle gehoert zum Rumpf <see cref="Schiffsrumpf"/>.</summary>
    private static Netz Schiffsschraube()
    {
        var n = new Netz();
        n.Mit("#a8743a").Gedreht(8, (-0.6f, 0.2f), (0.3f, 0.35f), (0.6f, 0.15f));
        n.Mit("#c08a44");
        for (var i = 0; i < 4; i++)
        {
            var w = (i * 90f) + 20f;
            n.Ort(0, 0, 0, rx: w).Kasten(0.15f, 3.0f, 0.9f, 0.6f);
        }
        return n;
    }

    /// <summary>
    /// Frachtschiff von der Seite unter Wasser, 28 m lang, faehrt nach links (-x): Wulstbug vorn, flacher Boden, hinten hochgezogen.
    /// Ursprung = Mitte der Schraubennabe; Welle, Heckueberhang und Ruder sitzen fest am Rumpf, die Schraube (<see cref="Schiffsschraube"/>)
    /// dreht sich genau im Ursprung. Unter der Wasserlinie (y 1,6) rot, darueber schwarz; der Rumpf reicht bis ueber die Oberflaeche.
    /// </summary>
    private static Netz Schiffsrumpf()
    {
        const float wasserlinie = 1.6f, deck = 3.6f;
        // Spanten: (x, halbe Breite, Boden)
        (float X, float B, float U)[] spanten =
        [
            (-27.6f, 0.12f, 0.9f), (-27.2f, 0.45f, -0.4f), (-26.2f, 0.95f, -1.4f), (-24.2f, 1.25f, -1.75f), (-21f, 1.3f, -1.8f),
            (-8f, 1.3f, -1.8f), (-5.2f, 1.2f, -1.6f), (-3.4f, 0.85f, -0.9f), (-2.2f, 0.45f, -0.2f), (-1.7f, 0.3f, 0.25f),
        ];
        Vector3[] Ring((float X, float B, float U) s, float von, float bis)
        {
            var (mitte, halb) = ((von + bis) / 2, (bis - von) / 2);
            var ring = new Vector3[12];
            for (var i = 0; i < ring.Length; i++)
            {
                var w = Mathf.Tau * (i + 0.5f) / ring.Length;
                var (c, si) = (Mathf.Cos(w), Mathf.Sin(w));
                // kastenfoermiger Querschnitt mit runder Kimm (Superellipse)
                ring[i] = new Vector3(s.X, mitte + (halb * Mathf.Sign(si) * Mathf.Pow(Mathf.Abs(si), 0.35f)), s.B * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.35f));
            }
            return ring;
        }
        var unten = spanten.Select(s => Ring(s, Mathf.Min(s.U, wasserlinie - 0.05f), wasserlinie)).ToList();
        var ueber = spanten.Select(s => Ring(s, wasserlinie, deck)).ToList();
        var n = new Netz();
        n.Mit("#7a2a24").Haut(unten);
        n.Mit("#20262c").Haut(ueber);
        // Heckspiegel: Deckel am letzten Spant (unten rot, oben schwarz)
        n.Mit("#7a2a24");
        Deckel(n, unten[^1], 1);
        n.Mit("#20262c");
        Deckel(n, ueber[^1], 1);
        // Heckueberhang ueber der Schraube bis hinter das Ruder (Fluegelspitzen 1,5 m, Luft 0,3 m)
        n.Mit("#20262c").Ort(0.4f, 2.7f, 0).Kasten(4.4f, 1.8f, 0.7f);
        n.Mit("#7a2a24").Ort(0.1f, 1.95f, 0).Kasten(3.8f, 0.3f, 0.6f);
        // Wulstbug vorn unten
        n.Mit("#7a2a24").Ort(0, -1.05f, 0, gx: 1f, gy: 1f, gz: 0.8f).Gedreht(8, (-28.4f, 0f), (-28f, 0.45f), (-27f, 0.6f), (-25.4f, 0.45f));
        // Stevenrohr und Welle vom Rumpf bis in die Nabe
        n.Mit("#7a2a24").Ort().Gedreht(8, (-2.6f, 0.55f), (-1.6f, 0.38f), (-1.2f, 0.3f));
        n.Mit("#2a2f36").Gedreht(6, (-1.25f, 0.2f), (-0.5f, 0.2f));
        // Ruder hinter der Schraube, oben am Ueberhang
        n.Mit("#6a2420").Ort(1.55f, 0.4f, 0).Kasten(1.1f, 3.0f, 0.22f);
        n.Mit("#2a2f36").Ort(1.55f, -1.15f, 0).Kasten(0.5f, 0.12f, 0.3f);
        // weisse Tiefgangmarken an Bug und Heck, beide Seiten
        n.Mit("#e8e8e0");
        foreach (var (x, b) in new[] { (-26.6f, 0.85f), (-3.9f, 0.98f) })
        {
            for (var k = 0; k < 4; k++)
            {
                foreach (var seite in new[] { -1f, 1f })
                {
                    n.Ort(x, -0.6f + (k * 0.55f), seite * (b + 0.03f)).Kasten(0.5f, 0.12f, 0.04f);
                }
            }
        }
        return n;
    }

    private static void Deckel(Netz n, Vector3[] ring, float innen)
    {
        var mitte = Netz.Mitte(ring);
        for (var i = 0; i < ring.Length; i++)
        {
            n.Dreieck(mitte, ring[i], ring[(i + 1) % ring.Length], mitte + new Vector3(-innen, 0, 0));
        }
    }

    /// <summary>Saugkopf eines Baggers am Rohr: wandert ueber den Grund und zieht Sand und Boot an.</summary>
    private static Netz Baggerkopf()
    {
        var n = new Netz();
        n.Mit("#c89a2a").Ort(0, 0.6f, 0).Kasten(1.8f, 1.1f, 1.3f, 0.7f);
        n.Mit("#1a1d22").Ort(-0.95f, 0.45f, 0).Kasten(0.1f, 0.7f, 1.0f);
        n.Mit("#3a3f46").Ort().Stange(new(0.4f, 1.1f, 0), new(1.6f, 9f, 0), 0.45f, 0.45f, 8);
        n.Mit(Orange, 0.6f).Ort(0.2f, 1.25f, 0.5f).Kasten(0.3f, 0.12f, 0.1f);
        return n;
    }

    // ---------- Eisberg (Abschnitt 15) ----------

    /// <summary>Eisberg von der Oberflaeche bis zum Grund, 9 m breit, 14 m hoch; Ursprung an der Unterkante unter seiner Mitte.</summary>
    private static Netz Eisberg()
    {
        var n = new Netz();
        var z = new Random(15);
        var ringe = new List<Vector3[]>();
        foreach (var (y, r) in new[] { (0f, 1.2f), (1.5f, 3.2f), (4f, 4.6f), (7f, 5f), (10f, 5.2f), (11.6f, 5.6f), (13f, 6.8f), (18f, 7.5f) })
        {
            var ring = new Vector3[12];
            for (var i = 0; i < ring.Length; i++)
            {
                var w = Mathf.Tau * (i + (ringe.Count % 2 * 0.5f)) / ring.Length;
                var rr = r * (0.82f + (z.NextSingle() * 0.32f));
                ring[i] = new Vector3(Mathf.Cos(w) * rr, y + ((z.NextSingle() - 0.5f) * 0.6f), Mathf.Sin(w) * rr * 0.55f);
            }
            ringe.Add(ring);
        }
        n.Mit(EisBlau).Haut(ringe);
        // helle Flaechen und Schichten im Eis
        n.Mit(Eis);
        foreach (var (x, y, g) in new[] { (-2.5f, 9.5f, 1.6f), (1.8f, 11.5f, 2f), (-0.5f, 5.5f, 1.2f), (2.6f, 3.2f, 1f) })
        {
            n.Ort(x, y, 2.2f, gx: g, gy: g * 0.7f, gz: 0.6f).Kugel(1f, 0, 0.25f, (int)(x * 10));
        }
        n.Mit(EisTief).Ort(0, 0.4f, 0, gx: 1.6f, gy: 0.8f, gz: 1.2f).Kugel(1f, 0, 0.3f, 3);
        return n;
    }

    /// <summary>Riss im Eis: gezackte Linie, leuchtet weiss-hellblau, wenn er offen ist (Farbe und Leuchten je Stueck).</summary>
    private static Netz Riss()
    {
        var n = new Netz().Mit("#ffffff", 1f);
        Vector3[] weg = [new(0, -0.9f, 0), new(0.25f, -0.45f, 0), new(-0.15f, 0, 0), new(0.2f, 0.5f, 0), new(-0.1f, 0.95f, 0)];
        for (var i = 0; i + 1 < weg.Length; i++)
        {
            n.Stange(weg[i], weg[i + 1], 0.12f, 0.1f, 4);
        }
        n.Stange(new(-0.15f, 0, 0), new(-0.55f, 0.2f, 0), 0.08f, 0.02f, 4);
        n.Stange(new(0.2f, 0.5f, 0), new(0.55f, 0.65f, 0), 0.08f, 0.02f, 4);
        return n;
    }

    // ---------- Feuerberg (Abschnitt 20) ----------

    /// <summary>Unterwasservulkan als Hintergrund hinter den drei Schloten, 24 m breit.</summary>
    private static Netz Feuerberg()
    {
        var n = new Netz();
        n.Mit("#5a4440").Ort(0, -1, 0, gx: 1f, gy: 1f, gz: 0.5f).Saeule(10, 14f, 5f, 11f);
        n.Mit("#6a4a40").Ort(0, 9.6f, 0, gx: 1f, gy: 1f, gz: 0.5f).Saeule(10, 5.2f, 4.2f, 0.6f);
        n.Mit(Glut, 0.9f);
        foreach (var (x, y, w) in new[] { (-4f, 4f, 20f), (3f, 6f, -15f), (-1f, 7.5f, 5f), (6f, 2.5f, -30f) })
        {
            n.Ort(x, y, 3.2f, rz: w).Kasten(0.18f, 2.6f, 0.1f);
        }
        return n;
    }

    /// <summary>Ein Schlot des Feuerbergs, 3,2 m hoch; das Gluehen der Muendung kommt je Stueck (dunkel, dunkelrot, orange-weiss).</summary>
    private static Netz SchlotGross()
    {
        var n = new Netz();
        n.Mit("#38302e").Saeule(8, 1.6f, 0.75f, 3.2f);
        n.Mit("#1e1412").Ort(0, 3.15f, 0).Saeule(8, 0.7f, 0.55f, 0.12f);
        return n;
    }

    /// <summary>Deckelstein mit gelbem Griffring wie an den Minen.</summary>
    /// <summary>Zugesetzter Deckelstein (ARK-52): ohne Griffring (fertig, nicht mehr greifen), dunkel abgekuehlt, mit grauer Aschekruste am Rand.</summary>
    private static Netz DeckelZu()
    {
        var n = new Netz();
        n.Mit("#3a3634").Ort(0, 0, 0, gx: 1.05f, gy: 0.38f, gz: 0.9f).Kugel(1f, 1, 0.12f, 9);
        n.Mit("#8a8680").Ort(0, -0.12f, 0, gx: 1.18f, gy: 0.16f, gz: 1.02f).Kugel(1f, 1, 0.2f, 12);
        return n;
    }

    private static Netz Deckel()
    {
        var n = new Netz();
        n.Mit("#5a5450").Ort(0, 0, 0, gx: 1.05f, gy: 0.38f, gz: 0.9f).Kugel(1f, 1, 0.12f, 9);
        n.Mit("#ffd23a", 0.8f).Ort(0, 0.5f, 0, ry: 90).Reif(0.28f, 0.07f, 10, 4);
        n.Mit(Dunkel).Ort().Stange(new(0, 0.2f, 0), new(0, 0.3f, 0), 0.06f, 0.06f, 4);
        return n;
    }

    // ---------- Lichtfaenger (Abschnitt 25) ----------

    /// <summary>Riesiger Anglerfisch, 8 m lang, Maul nach links; gelbes Auge = Schallziel. Ursprung in der Koerpermitte.</summary>
    private static Netz Faenger()
    {
        var n = new Netz();
        n.Mit("#3e4b5e").Ort(0.6f, 0, 0, gx: 3.4f, gy: 2.4f, gz: 1.8f).Kugel(1f, 2, 0.06f, 4);
        // Kopf mit Oberkiefer und Zaehnen
        n.Mit("#4a5970").Ort(-2.2f, 0.4f, 0, gx: 1.9f, gy: 1.4f, gz: 1.6f).Kugel(1f, 1, 0.05f, 6);
        n.Mit("#e8e4d8");
        for (var i = 0; i < 7; i++)
        {
            n.Ort(-3.9f + (i * 0.34f), -0.3f, 1.05f - (Mathf.Abs(i - 3) * 0.12f), rx: 180).Saeule(4, 0.1f, 0.01f, 0.45f);
        }
        // Schwanz und Flossen
        n.Mit("#1c222a").Ort(4f, 0, 0, rz: -90).Saeule(6, 1.0f, 0.15f, 1.6f);
        n.Ort(5.6f, 0, 0, gx: 0.3f, gy: 1.6f, gz: 0.2f).Kugel(1f, 0);
        n.Ort(1f, -1.9f, 0.6f, rz: 30, gx: 0.9f, gy: 0.25f, gz: 0.5f).Kugel(1f, 0);
        n.Ort(0.5f, 2.3f, 0, rz: -20, gx: 1.4f, gy: 0.35f, gz: 0.2f).Kugel(1f, 0);
        // Angel nach vorn: Stab ueber dem Maul; der Koeder haengt daran (Licht aus der Meereswelt)
        n.Mit("#38404c").Ort().Stange(new(-1.6f, 1.6f, 0), new(-3.4f, 2.9f, 0), 0.12f, 0.06f, 5);
        n.Stange(new(-3.4f, 2.9f, 0), new(-4.9f, 0.2f, 0), 0.06f, 0.03f, 5);
        // gelbes Auge, glaenzt im Bootslicht
        n.Mit("#ffd23a", 0.85f).Ort(-1.6f, 0.55f, 1.35f).Kugel(0.38f, 1);
        n.Mit("#0a0a0a").Ort(-1.68f, 0.55f, 1.68f).Kugel(0.16f, 0);
        return n;
    }

    /// <summary>Unterkiefer des Lichtfaengers; die Meereswelt klappt ihn auf, wenn er schnappt.</summary>
    private static Netz Kiefer()
    {
        var n = new Netz();
        n.Mit("#3a4658").Ort(-1.1f, -0.2f, 0, gx: 1.5f, gy: 0.55f, gz: 1.45f).Kugel(1f, 1, 0.05f, 7);
        n.Mit("#6a2a32").Ort(-1.1f, 0.15f, 0, gx: 1.2f, gy: 0.2f, gz: 1.1f).Kugel(1f, 0);
        n.Mit("#e8e4d8");
        for (var i = 0; i < 6; i++)
        {
            n.Ort(-2.4f + (i * 0.36f), 0.2f, 1.0f - (Mathf.Abs(i - 2.5f) * 0.1f)).Saeule(4, 0.09f, 0.01f, 0.4f);
        }
        return n;
    }

    // ---------- Krake (Abschnitt 30) ----------

    /// <summary>
    /// Kopf und Mantel der Krake, gut 6 m hoch, von vorn gesehen wie im Konzept (SS-12 Bild 11): aufrechter Mantel, darunter der breite Kopf mit
    /// zwei grossen Augenhoehlen, die zum Boot (+z) schauen, unten der Kranz, aus dem die Arme wachsen. Geschlossene Lider sitzen im Netz;
    /// offen legt die Meereswelt die leuchtenden Augen (Modell <c>auge</c>) davor.
    /// </summary>
    private static Netz Krake()
    {
        var n = new Netz();
        // Mantel: aufrecht, leicht nach hinten geneigt, oben rund
        n.Mit(Haut).Ort(0.25f, 2.2f, -0.5f, rx: -12, rz: -6, gx: 2.2f, gy: 2.7f, gz: 1.9f).Kugel(1f, 2, 0.04f, 30);
        // Kopf mit den Augen, breiter als der Mantel
        n.Ort(0, 0.2f, 0.1f, gx: 2.45f, gy: 1.55f, gz: 1.85f).Kugel(1f, 2, 0.03f, 31);
        // Kranz, aus dem die Arme wachsen (unten 2,0 unter der Mitte, damit er ueber dem Stationsrohr bleibt)
        n.Mit("#6a3040").Ort(0, -1.25f, 0.2f, gx: 2.0f, gy: 0.75f, gz: 1.6f).Kugel(1f, 1, 0.04f, 32);
        // Augen zum Boot hin: dunkler Rand, mattgelber Augapfel ohne Leuchten, darueber das schwere Lid in Hautfarbe (halb geschlossen),
        // darunter ein Stueck des waagrechten Schlitzes; offen legt die Meereswelt das leuchtende Auge davor
        foreach (var x in new[] { -0.95f, 0.95f })
        {
            n.Mit("#5a2836").Ort(x, 0.3f, 1.36f, gx: 0.72f, gy: 0.6f, gz: 0.4f).Kugel(1f, 1);
            n.Mit("#b8a24a").Ort(x, 0.3f, 1.5f, gx: 0.6f, gy: 0.5f, gz: 0.38f).Kugel(1f, 1);
            n.Mit("#1a1214").Ort(x, 0.1f, 1.83f, gx: 0.28f, gy: 0.06f, gz: 0.06f).Kugel(1f, 0);
            n.Mit("#9a5060").Ort(x, 0.47f, 1.53f, gx: 0.66f, gy: 0.42f, gz: 0.4f).Kugel(1f, 1);
        }
        // Wuelste ueber den Augen
        n.Mit("#8c4656");
        foreach (var x in new[] { -1f, 1f })
        {
            n.Ort(x * 0.95f, 0.88f, 1.3f, rz: x * -14f, gx: 0.75f, gy: 0.22f, gz: 0.42f).Kugel(1f, 1);
        }
        return n;
    }

    /// <summary>
    /// Ein Glied eines Fangarms, 1 m lang entlang x, Halbmesser 0,34, mit gerundeten Enden (die Glieder greifen auch in engen Biegungen ohne Luecke
    /// ineinander) und einem hellen Saugnapf-Punkt vorn zum Betrachter (Konzept SS-12 Bild 11). Gelb leuchtende Saugnaepfe (Schallziel) setzt die
    /// Meereswelt nur an Armen, die das Kabel halten.
    /// </summary>
    private static Netz Tentakel()
    {
        var n = new Netz();
        n.Mit(Haut).Gedreht(6, (-0.16f, 0f), (-0.08f, 0.27f), (0.5f, 0.31f), (1.08f, 0.26f), (1.16f, 0f));
        n.Mit("#d6aab2").Ort(0.5f, -0.08f, 0.27f, gx: 0.12f, gy: 0.12f, gz: 0.06f).Kugel(1f, 0);
        return n;
    }

    /// <summary>Auge der Krake, offen: gelb leuchtender Ball (Farbe setzt die Meereswelt) mit waagrechtem, schwarzem Schlitz zum Boot hin.</summary>
    private static Netz Auge()
    {
        var n = new Netz();
        n.Mit("#ffffff", 1f).Ort(gx: 0.6f, gy: 0.5f, gz: 0.4f).Kugel(1f, 1);
        n.Mit("#0a0a0a").Ort(0, 0, 0.36f, gx: 0.36f, gy: 0.09f, gz: 0.08f).Kugel(1f, 0);
        return n;
    }

    // ---------- Kulisse ----------

    /// <summary>
    /// Eisdecke ueber dem Nordmeer von unten gesehen (ARK-108): ein Stueck von 40 m Breite, das links und rechts nahtlos an das naechste passt. Sie
    /// reicht von vor dem Bild bis an die Fernsicht; Buckel und Presseisruecken werden nach hinten tiefer, so endet sie nie in einer geraden Kante.
    /// Ursprung = Unterkante am Kabel: dort liegt die Decke nie hoeher, alles, was am Eis haengt, steckt darin. Duennes Eis laesst Licht durch.
    /// </summary>
    private static Netz Eisdecke()
    {
        const float breit = 40f;
        const int spalten = 16;
        float[] tiefen = [22f, 14f, 9f, 6f, 3.5f, 1.5f, -0.5f, -2.5f, -5f, -7.5f, -10.5f, -13.5f, -17f, -21f, -25.5f, -30.5f, -36f, -43.2f];
        var z = new Random(31);
        var ecken = new Vector3[tiefen.Length, spalten + 1];
        for (var i = 0; i < tiefen.Length; i++)
        {
            for (var k = 0; k < spalten; k++)
            {
                var rand = i == 0 || i == tiefen.Length - 1;
                var x = ((k + (i % 2 * 0.5f) + ((z.NextSingle() - 0.5f) * 0.5f)) * breit / spalten) - (breit / 2);
                var t = tiefen[i] + (rand ? 0f : (z.NextSingle() - 0.5f) * 0.4f * (tiefen[i - 1] - tiefen[i]));
                ecken[i, k] = new Vector3(x, Hoehe(x, t) - (z.NextSingle() * 0.25f * Kraft(t)), t);
            }
            ecken[i, spalten] = ecken[i, 0] + new Vector3(breit, 0, 0);
        }
        var n = new Netz();
        n.Ort().Mit(Eis);
        for (var i = 0; i + 1 < tiefen.Length; i++)
        {
            for (var k = 0; k < spalten; k++)
            {
                var (a, b, c, d) = (ecken[i, k], ecken[i, k + 1], ecken[i + 1, k + 1], ecken[i + 1, k]);
                var innen = ((a + b + c + d) / 4f) + (Vector3.Up * 20f);
                n.Viereck(a, b, c, d, innen);
            }
        }
        var (duenn, dick) = (Color.FromHtml("#d6f0fb"), Color.FromHtml("#6fa9c8"));
        n.Bunt(0, p =>
        {
            var dicke = Mathf.Clamp(-p.Y / (1.6f * Kraft(p.Z)), 0f, 1f);
            return (duenn.Lerp(dick, dicke), 0.3f * (1f - dicke));
        });
        return n;

        // wie weit die Decke dort hoechstens herabreicht: vorn und am Kabel flach, damit nichts vor dem Boot haengt
        static float Kraft(float t) => t > 0 ? 0.28f : 0.28f + (1.15f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp((-t - 2f) / 16f, 0f, 1f)));

        // Presseisruecken laufen schraeg durch die Decke, dazwischen flache Buckel; nur ganze Wellen auf 40 m, sonst passt das Nachbarstueck nicht
        static float Hoehe(float x, float t)
        {
            var w = Mathf.Tau * x / breit;
            var ruecken = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(w + (t * 0.16f) + (0.7f * Mathf.Sin(2f * w)))), 3f) + (0.8f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((1.5f * w) - (t * 0.11f) + 1f + (0.5f * Mathf.Sin(w)))), 3f));
            var buckel = 0.25f + (0.25f * Mathf.Sin((3f * w) + (t * 0.5f)));
            return -Kraft(t) * (buckel + ruecken);
        }
    }

    private static Netz Lavastein()
    {
        var n = new Netz();
        n.Mit(Stein).Ort(gx: 1f, gy: 0.7f, gz: 0.9f).Kugel(1f, 1, 0.22f, 17);
        n.Mit(Glut, 0.95f);
        n.Ort(0.1f, 0.62f, 0.1f, rz: 25).Kasten(0.08f, 0.04f, 1.1f);
        n.Ort(-0.3f, 0.5f, 0.3f, ry: 50).Kasten(0.06f, 0.04f, 0.8f);
        return n;
    }

    /// <summary>Gruppe Roehrenwuermer an den warmen Quellen: weisse Roehren, rote Spitzen.</summary>
    private static Netz Roehrenwurm()
    {
        var n = new Netz();
        var z = new Random(19);
        for (var i = 0; i < 6; i++)
        {
            var (x, t, h) = ((z.NextSingle() - 0.5f) * 0.7f, (z.NextSingle() - 0.5f) * 0.5f, 0.8f + (z.NextSingle() * 0.9f));
            var w = (z.NextSingle() - 0.5f) * 0.3f;
            n.Mit("#e6e2d6", 0, 0.2f).Ort().Stange(new(x, 0, t), new(x + w, h, t), 0.07f, 0.06f, 5);
            n.Mit("#e0303a", 0.25f, 0.2f).Ort(x + w, h + 0.08f, t, gx: 0.12f, gy: 0.2f, gz: 0.12f).Kugel(1f, 0);
        }
        return n;
    }

    private static Netz Poller()
    {
        var n = new Netz();
        n.Mit("#3a3f46").Saeule(8, 0.32f, 0.28f, 0.9f);
        n.Mit("#4a4f56").Ort(0, 0.9f, 0).Saeule(8, 0.42f, 0.42f, 0.14f);
        n.Mit("#c8a030").Ort(0, 0.5f, 0).Saeule(8, 0.33f, 0.33f, 0.12f);
        return n;
    }

    /// <summary>Walskelett am Grund, 16 m lang: Wirbelsaeule, Rippen, Schaedel.</summary>
    private static Netz Walskelett()
    {
        var n = new Netz();
        n.Mit(Knochen).Ort(-7.5f, 0.6f, 0, gx: 1.8f, gy: 0.7f, gz: 1.1f).Kugel(1f, 1, 0.1f, 8);
        n.Ort().Stange(new(-8.6f, 0.4f, 0.5f), new(-5.5f, 0.15f, 1.1f), 0.18f, 0.12f, 5);
        n.Stange(new(-8.6f, 0.4f, -0.5f), new(-5.5f, 0.15f, -1.1f), 0.18f, 0.12f, 5);
        for (var i = 0; i < 18; i++)
        {
            var x = -6f + (i * 0.75f);
            var hoch = 1.4f - (Mathf.Abs(x - 1f) * 0.08f);
            n.Ort(x, hoch, 0, gx: 0.22f, gy: 0.2f, gz: 0.25f).Kugel(1f, 0);
            if (i < 12)
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    n.Ort().Stange(new(x, hoch, 0), new(x + 0.2f, hoch * 0.9f, s * 1.5f), 0.08f, 0.06f, 4);
                    n.Stange(new(x + 0.2f, hoch * 0.9f, s * 1.5f), new(x + 0.3f, 0.05f, s * 1.7f), 0.06f, 0.04f, 4);
                }
            }
        }
        return n;
    }

    /// <summary>Heisse Spalte am Grund (anstelle des Dampfventils): schwarzer Rand, glut-orange Riss.</summary>
    private static Netz Spalte()
    {
        var n = new Netz();
        n.Mit(Stein).Ort(0, 0.15f, 0, gx: 1.4f, gy: 0.35f, gz: 0.9f).Kugel(1f, 1, 0.2f, 23);
        n.Mit("#ffb04a", 1f).Ort(0, 0.42f, 0, ry: 10).Kasten(1.6f, 0.06f, 0.22f);
        n.Mit(Glut, 1f).Ort(0.3f, 0.4f, 0.3f, ry: -40).Kasten(0.7f, 0.05f, 0.12f);
        return n;
    }

    // ---------- Ziele ----------

    private static IEnumerable<(string, Netz)> Ziele()
    {
        // jedes steht wie der Verstaerker auf dem Kabel; Lampen leuchten gruen, wenn das Signal ankommt (Licht aus der Meereswelt)
        yield return ("station", Gebaeude(2.6f, 1.8f, "#c8d4dc", "#e05a3a", fenster: 4, mast: true));
        yield return ("eisbrecher", Eisbrecher());
        yield return ("messboje", Boje("#ffcf3a"));
        yield return ("verstaerker_eis", VerstaerkerEis());
        yield return ("landestation", Landestation());
        yield return ("tauchroboter", Tauchroboter());
        yield return ("messsonde", Messsonde());
        yield return ("kabelbruecke", Kabelbruecke());
        yield return ("kraftwerk", Gebaeude(3.2f, 2.4f, "#8a8f96", "#ff8a2a", fenster: 5, mast: false, schornstein: true));
        yield return ("vulkaninsel", VulkaninselZiel());
        yield return ("messgestell", Messgestell());
        yield return ("verstaerker_rippen", VerstaerkerRippen());
        yield return ("kabelrolle", Kabelrolle());
        yield return ("beobachtung", Beobachtung());
        yield return ("verteiler", Verteiler());
        yield return ("wellenbrecher", Wellenbrecher());
        yield return ("lotsenboje", Boje("#e03a3a"));
        yield return ("pipeline", Pipeline());
        yield return ("kaimauer", Kaimauer());
        yield return ("rechenzentrum", Rechenzentrum());
    }

    private static Netz Gebaeude(float breit, float hoch, string wand, string dach, int fenster, bool mast, bool schornstein = false)
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.15f, 0).Kasten(breit + 0.6f, 0.5f, 2f);
        n.Mit(wand).Ort(0, 0.4f + (hoch / 2), 0).Kasten(breit, hoch, 1.6f);
        n.Mit(dach).Ort(0, 0.45f + hoch, 0).Kasten(breit + 0.2f, 0.18f, 1.8f);
        n.Mit("#8dffb0", 0.9f);
        for (var i = 0; i < fenster; i++)
        {
            n.Ort(((i + 0.5f) / fenster * breit) - (breit / 2), 0.4f + (hoch * 0.6f), 0.82f).Kasten(0.32f, 0.3f, 0.04f);
        }
        if (mast)
        {
            n.Mit(Dunkel).Ort().Stange(new(breit * 0.3f, 0.5f + hoch, 0), new(breit * 0.3f, 2.6f + hoch, 0), 0.06f, 0.04f, 5);
            n.Mit("#8dffb0", 1f).Ort(breit * 0.3f, 2.7f + hoch, 0).Kugel(0.15f, 0);
        }
        if (schornstein)
        {
            n.Mit("#6a6f76").Ort(-breit * 0.3f, 0.5f + hoch, 0).Saeule(8, 0.3f, 0.26f, 1.8f);
            n.Mit(Orange).Ort(-breit * 0.3f, 1.9f + hoch, 0).Saeule(8, 0.27f, 0.27f, 0.2f);
        }
        return n;
    }

    private static Netz Eisbrecher()
    {
        var n = new Netz();
        // Schiff an der Oberflaeche von unten gesehen ist zu weit weg: hier ein Kabelstueck, das an einem Seil vom Eisbrecher herabgelassen wird
        n.Mit("#c8302a").Ort(0, 5.2f, 0, gx: 3.4f, gy: 0.7f, gz: 1.3f).Kugel(1f, 1, 0, 1, p => p.Y > -0.6f);
        n.Mit(Silber).Ort().Stange(new(0, 4.6f, 0), new(0, 1.0f, 0), 0.03f, 0.03f, 4);
        n.Mit("#2a2f36").Ort(0, 0.9f, 0).Kasten(1.6f, 0.3f, 0.5f);
        n.Mit("#8dffb0", 1f).Ort(0, 0.9f, 0.27f).Kasten(1.2f, 0.1f, 0.04f);
        n.Mit("#4a5662").Ort(0, 0.1f, 0).Kasten(2.2f, 0.4f, 1.6f);
        return n;
    }

    private static Netz Boje(string farbe)
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.15f, 0).Kasten(1.4f, 0.4f, 1.4f);
        n.Mit(Silber).Ort().Stange(new(0, 0.3f, 0), new(0, 3.2f, 0), 0.03f, 0.03f, 4);
        n.Mit(farbe).Ort(0, 3.6f, 0).Kugel(0.6f, 1);
        n.Mit("#ffffff").Ort(0, 3.6f, 0).Saeule(10, 0.61f, 0.61f, 0.14f);
        n.Mit("#8dffb0", 1f).Ort(0, 4.25f, 0).Kugel(0.14f, 0);
        return n;
    }

    private static Netz VerstaerkerEis()
    {
        var n = Verstaerker();
        n.Mit(Eis, 0.1f).Ort(0, 0.55f, 0, gx: 1.7f, gy: 0.75f, gz: 1.2f).Kugel(1f, 1, 0.2f, 12, p => p.Y > 0.1f || p.Z > 0.5f);
        return n;
    }

    private static Netz Landestation()
    {
        var n = Gebaeude(2.8f, 1.6f, "#c8d4dc", "#4a5662", fenster: 3, mast: false);
        n.Mit("#e4e6e4");
        foreach (var x in new[] { -0.8f, 0.9f })
        {
            n.Ort().Stange(new(x, 2.1f, 0), new(x, 2.6f, 0), 0.05f, 0.05f, 4);
            n.Ort(x, 3f, 0, rz: -30).Saeule(10, 0.08f, 0.7f, 0.35f);
        }
        return n;
    }

    private static Netz Tauchroboter()
    {
        var n = new Netz();
        n.Mit("#ffcf3a").Ort(0, 1.1f, 0).Kasten(1.8f, 0.9f, 1.2f);
        n.Mit("#2a2f36").Ort(0, 0.55f, 0).Kasten(1.9f, 0.25f, 1.3f);
        n.Mit(Glas, 0.3f).Ort(0.95f, 1.15f, 0, rz: -90).Saeule(8, 0.3f, 0.3f, 0.12f);
        n.Mit("#2a2f36").Ort().Stange(new(0.8f, 0.6f, 0.4f), new(1.4f, 0.1f, 0.6f), 0.06f, 0.05f, 4);
        n.Mit("#8dffb0", 1f).Ort(-0.5f, 1.6f, 0).Kugel(0.12f, 0);
        return n;
    }

    private static Netz Messsonde()
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.15f, 0).Kasten(1.2f, 0.3f, 1.2f);
        n.Mit("#d6dbe0").Ort(0, 0.3f, 0).Saeule(8, 0.3f, 0.22f, 2.4f);
        n.Mit("#e03a3a", 1f).Ort(0, 2.85f, 0).Kugel(0.18f, 0);
        n.Mit("#8dffb0", 0.9f).Ort(0, 1.4f, 0.27f).Kasten(0.2f, 0.4f, 0.04f);
        return n;
    }

    private static Netz Kabelbruecke()
    {
        var n = new Netz();
        n.Mit("#5a6068");
        foreach (var x in new[] { -2.2f, 2.2f })
        {
            n.Ort(x, 0, 0).Kasten(0.3f, 3.2f, 0.3f);
            n.Ort(x, -1.6f, 0).Kasten(0.8f, 0.3f, 0.8f);
        }
        n.Mit("#4a5662").Ort(0, 1.7f, 0).Kasten(5.2f, 0.3f, 1f);
        n.Mit("#8dffb0", 0.9f).Ort(0, 1.88f, 0.52f).Kasten(4f, 0.06f, 0.04f);
        return n;
    }

    private static Netz VulkaninselZiel()
    {
        var n = new Netz();
        n.Mit("#4a4448").Ort(0, -0.2f, 0).Saeule(8, 2.6f, 1.2f, 1.4f);
        n.Mit("#c8d4dc").Ort(0, 1.7f, 0).Kasten(1.6f, 1.0f, 1.2f);
        n.Mit("#8dffb0", 0.9f).Ort(0, 1.75f, 0.62f).Kasten(1f, 0.25f, 0.04f);
        return n;
    }

    private static Netz Messgestell()
    {
        var n = new Netz();
        n.Mit("#c8a030");
        foreach (var (x, z) in new[] { (-1f, -0.7f), (1f, -0.7f), (0f, 0.9f) })
        {
            n.Ort().Stange(new(x, 0, z), new(0, 2.8f, 0), 0.07f, 0.05f, 4);
        }
        n.Mit("#4a5662").Ort(0, 1.3f, 0).Kasten(0.8f, 0.6f, 0.8f);
        n.Mit("#8dffb0", 1f).Ort(0, 3f, 0).Kugel(0.16f, 0);
        return n;
    }

    private static Netz VerstaerkerRippen()
    {
        var n = Verstaerker();
        n.Mit(Knochen);
        foreach (var x in new[] { -1.6f, -0.6f, 0.6f, 1.6f })
        {
            n.Ort().Stange(new(x, 0.2f, -1.4f), new(x + 0.2f, 2.8f, 0), 0.1f, 0.07f, 4);
            n.Stange(new(x + 0.2f, 2.8f, 0), new(x, 0.2f, 1.4f), 0.07f, 0.05f, 4);
        }
        return n;
    }

    private static Netz Kabelrolle()
    {
        var n = new Netz();
        n.Mit(Silber).Ort().Stange(new(0, 9f, 0), new(0, 2.4f, 0), 0.04f, 0.04f, 4);
        n.Mit("#c8302a").Ort(0, 1.6f, 0, ry: 90).Gedreht(12, (-0.6f, 1.3f), (-0.5f, 1.3f));
        n.Ort(0, 1.6f, 0, ry: 90).Gedreht(12, (0.5f, 1.3f), (0.6f, 1.3f));
        n.Mit("#2a2f36").Ort(0, 1.6f, 0, ry: 90).Gedreht(12, (-0.5f, 0.9f), (0.5f, 0.9f));
        n.Mit("#8dffb0", 0.8f).Ort(0, 1.6f, 0, ry: 90).Gedreht(12, (-0.45f, 0.93f), (-0.35f, 0.93f));
        return n;
    }

    private static Netz Beobachtung()
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.2f, 0).Kasten(2.4f, 0.4f, 2f);
        n.Mit(Glas, 0.3f).Ort(0, 0.4f, 0).Kugel(1.2f, 1, 0, 1, p => p.Y > 0);
        n.Mit("#8dffb0", 1f).Ort(0.6f, 0.9f, 0.6f).Kugel(0.12f, 0);
        n.Ort(-0.6f, 0.9f, 0.6f).Kugel(0.12f, 0);
        return n;
    }

    private static Netz Verteiler()
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.4f, 0).Kasten(2f, 0.8f, 2f, 0.85f);
        n.Mit(Dunkel);
        foreach (var w in new[] { 0f, 90f, 180f, 270f })
        {
            n.Ort(0, 0.3f, 0, ry: w).Stange(new(0.9f, 0, 0), new(2.6f, -0.2f, 0), 0.14f, 0.14f, 5);
        }
        n.Mit("#8dffb0", 1f).Ort(0, 0.85f, 0).Saeule(8, 0.4f, 0.3f, 0.25f);
        return n;
    }

    private static Netz Wellenbrecher()
    {
        var n = new Netz();
        var z = new Random(26);
        n.Mit("#7a7a72");
        for (var i = 0; i < 9; i++)
        {
            n.Ort(-2.6f + (i * 0.65f), 0.4f + (z.NextSingle() * 3.4f), (z.NextSingle() - 0.5f) * 1.6f, rx: z.Next(90), ry: z.Next(90)).Kasten(0.9f, 0.9f, 0.9f, 0.6f);
        }
        n.Mit("#e4e6e4").Ort(0, 4.2f, 0).Saeule(8, 0.45f, 0.38f, 3f);
        n.Mit("#c04a3a").Ort(0, 5.2f, 0).Saeule(8, 0.42f, 0.4f, 0.6f);
        n.Mit("#ffe9b0", 1f).Ort(0, 7.25f, 0).Saeule(8, 0.3f, 0.3f, 0.45f);
        return n;
    }

    private static Netz Pipeline()
    {
        var n = new Netz();
        n.Mit("#c8a030").Ort(0, 0.9f, 0, ry: 90).Gedreht(10, (-6f, 0.5f), (6f, 0.5f));
        n.Mit("#4a5662").Ort(0, 1.9f, 0).Kasten(1.2f, 0.25f, 1.6f);
        n.Mit("#5a6068");
        foreach (var x in new[] { -0.5f, 0.5f })
        {
            n.Ort(x, 1f, 0.6f).Kasten(0.15f, 2f, 0.15f);
        }
        n.Mit("#8dffb0", 0.9f).Ort(0, 2.05f, 0.82f).Kasten(0.9f, 0.08f, 0.04f);
        return n;
    }

    private static Netz Kaimauer()
    {
        var n = new Netz();
        n.Mit("#6a6a66").Ort(1.8f, 3.5f, -1.2f).Kasten(3.6f, 8f, 3f);
        n.Mit("#3a3f46").Ort(0, 0.6f, 0).Kasten(1.4f, 1.2f, 1.4f);
        n.Mit("#1a1d22").Ort(0, 1.25f, 0).Kasten(1.0f, 0.1f, 1.0f);
        n.Mit("#8dffb0", 1f).Ort(0, 1.1f, 0.72f).Kasten(0.6f, 0.15f, 0.04f);
        n.Mit("#1c1e22").Ort(0.1f, 2.8f, 0.4f, rz: 90).Reif(0.5f, 0.18f, 12, 5);
        return n;
    }

    private static Netz Rechenzentrum()
    {
        var n = new Netz();
        n.Mit("#4a5662").Ort(0, 0.25f, 0).Kasten(5.2f, 0.5f, 2.6f);
        n.Mit("#c8d0d6").Ort(0, 1.8f, 0).Gedreht(12, (-2.4f, 1.1f), (2.4f, 1.1f));
        n.Mit("#2a2f36");
        foreach (var x in new[] { -2.4f, 2.4f })
        {
            n.Ort(x, 1.8f, 0).Gedreht(12, (-0.12f, 1.2f), (0.12f, 1.2f));
        }
        n.Mit("#8dffb0", 1f);
        for (var i = 0; i < 6; i++)
        {
            n.Ort(-1.8f + (i * 0.72f), 1.8f, 1.08f).Kasten(0.4f, 0.12f, 0.06f);
        }
        return n;
    }

    // ---------- Schlussbilder ----------

    /// <summary>Vulkaninsel fuer das Schlussbild nach 20: Berg mit Krater, Strand, Erdwaerme-Kraftwerk (Haeuser setzt die Kueste dazu).</summary>
    private static Netz Insel()
    {
        var n = new Netz();
        n.Mit("#12365a").Ort(0, -0.1f, 4).Kasten(80, 0.1f, 40);
        // der Berg steht hinter dem Dorf, rechts von der Mitte; Strand und Dorf liegen flach davor (das Kabel kommt bei z 9 aus dem Meer)
        n.Mit("#3a3436").Ort(6, -0.2f, -26).Saeule(10, 16f, 5f, 11f);
        n.Mit("#2a2224").Ort(6, 10.6f, -26).Saeule(10, 5.2f, 4.2f, 0.8f);
        n.Mit("#ff7a2a", 1f).Ort(6, 11.3f, -26).Saeule(10, 3.8f, 3.8f, 0.08f);
        n.Mit("#4a4a3e").Ort(0, -0.05f, -4).Saeule(12, 18f, 16f, 1.1f);
        n.Mit("#8d8468").Ort(0, -0.06f, -3).Saeule(12, 19f, 18f, 0.25f);
        return n;
    }

    /// <summary>Rechenzentrum am Ufer fuer das Schlussbild nach 30.</summary>
    private static Netz RechenzentrumLand()
    {
        var n = new Netz();
        n.Mit("#c8d0d6").Ort(0, 1.6f, 0).Kasten(6f, 3.2f, 3f);
        n.Mit("#4a5662").Ort(0, 3.3f, 0).Kasten(6.3f, 0.2f, 3.3f);
        n.Mit("#2a2f36");
        for (var i = 0; i < 4; i++)
        {
            n.Ort(-2.1f + (i * 1.4f), 3.7f, 0).Kasten(0.9f, 0.6f, 0.9f);
        }
        return n;
    }
}
