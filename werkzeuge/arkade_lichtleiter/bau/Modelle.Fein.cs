using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Behutsam verfeinerte Tiere (Weisung ARK-85, Vorschlag SS-22b): gleiche Farben, gleiche Groesse und gleiche Lage wie die Formen in
/// <c>Modelle.Gegner.cs</c>, aber glatte Haut aus einem Stueck und richtige Flossen. Kopf bei -x, die Seite zur Kamera ist +z.
/// </summary>
public static partial class Modelle
{
    private static Color Ton(string farbe, float hell = 1f) => new(Color.FromHtml(farbe).R * hell, Color.FromHtml(farbe).G * hell, Color.FromHtml(farbe).B * hell);

    private static float Weich(float von, float bis, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp((x - von) / (bis - von), 0f, 1f));

    /// <summary>Auge mit Pupille, auf beiden Seiten.</summary>
    private static void Augen(Netz n, float x, float y, float z, float gross, string farbe, float leuchtet, string pupille = "#101214")
    {
        foreach (var s in new[] { -1f, 1f })
        {
            var ab = n.EckenZahl;
            n.Mit(farbe, leuchtet).Ort(x, y, z * s, gx: gross, gy: gross, gz: gross * 0.6f).Kugel(1f, 1);
            n.Glatt(ab, 90);
            n.Mit(pupille).Ort(x - (gross * 0.12f), y, (z + (gross * 0.42f)) * s, gx: gross * 0.5f, gy: gross * 0.56f, gz: gross * 0.35f).Kugel(1f, 1);
        }
    }

    private static Netz MuraeneFein()
    {
        const string Haut = "#5d6a2e", Kopf = "#6e7d36", Maul = "#8c2a20";
        var n = new Netz();
        float Welle(float x) => Mathf.Sin(Mathf.Max(0f, x) / 2.6f * 5f) * 0.12f;
        // Leib und Oberkopf aus einem Stueck: spitze Schnauze, flache Stirn, kraeftiger Nacken, zum Schwanz hin schmal
        var ab = n.EckenZahl;
        n.Ort().Leib(16, 3,
            (-0.63f, 0.03f, 0.05f, 0.03f, 0.06f), (-0.57f, 0.03f, 0.115f, 0.045f, 0.115f), (-0.4f, 0.05f, 0.18f, 0.06f, 0.165f), (-0.2f, 0.06f, 0.25f, 0.13f, 0.205f),
            (0.02f, 0.04f, 0.31f, 0.26f, 0.235f), (0.3f, Welle(0.3f), 0.29f, 0.29f, 0.235f), (0.8f, Welle(0.8f), 0.26f, 0.26f, 0.21f), (1.4f, Welle(1.4f), 0.2f, 0.2f, 0.16f),
            (2.0f, Welle(2.0f), 0.13f, 0.13f, 0.1f), (2.6f, Welle(2.6f), 0.03f, 0.03f, 0.02f));
        n.Glatt(ab, 75);
        n.Faerben(ab, (e, m) =>
        {
            if (m.X < -0.2f && m.Y < 0.02f && Mathf.Abs(m.Z) < 0.13f)
            {
                return Ton(Maul, 0.8f);
            }
            var c = Ton(Haut).Lerp(Ton(Kopf), 1f - Weich(-0.05f, 0.5f, e.X));
            // Bauch etwas heller, Ruecken etwas dunkler: ruhige, glatte Haut
            var hoch = e.Y - Welle(e.X);
            return c.Lerp(Ton(Kopf, 1.25f), 0.6f * Weich(0.0f, 0.24f, -hoch)).Lerp(Ton(Haut, 0.8f), 0.6f * Weich(0.08f, 0.27f, hoch) * Weich(-0.2f, 0.3f, e.X));
        });
        // Unterkiefer, leicht geoeffnet
        ab = n.EckenZahl;
        n.Ort(-0.06f, -0.09f, 0, rz: 12).Leib(12, 2, (-0.48f, 0.01f, 0.015f, 0.03f, 0.05f), (-0.42f, 0f, 0.02f, 0.07f, 0.1f), (-0.2f, 0f, 0.02f, 0.115f, 0.155f), (0.08f, 0f, 0.06f, 0.13f, 0.17f), (0.24f, 0.02f, 0.03f, 0.05f, 0.1f));
        n.Glatt(ab, 60);
        var kiefer = n.Lage.AffineInverse();
        n.Faerben(ab, (e, m) => (kiefer * m).Y > 0.004f && (kiefer * m).X < 0.02f ? Ton(Maul) : Ton(Kopf, 1.08f));
        // Zaehne: oben und unten je drei auf jeder Seite, nach vorn kleiner
        n.Mit("#e4e6e4");
        foreach (var s in new[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
            {
                var (x, z) = (-0.55f + (i * 0.085f), (0.085f + (i * 0.02f)) * s);
                n.Ort().Stange(new(x, 0.015f, z), new(x + 0.015f, -0.065f, z), 0.016f, 0.002f, 4);
                n.Ort(-0.06f, -0.09f, 0, rz: 12).Stange(new(x + 0.12f, 0.005f, z * 0.85f), new(x + 0.13f, 0.065f, z * 0.85f), 0.014f, 0.002f, 4);
            }
        }
        Augen(n, -0.36f, 0.135f, 0.148f, 0.056f, "#ffd23a", 1f);
        // Flossensaum vom Nacken bis zum Schwanz
        n.Mit("#515d28").Ort();
        const int Stufen = 16;
        for (var i = 0; i < Stufen; i++)
        {
            var (a, b) = (Saum(i), Saum(i + 1));
            n.Flosse(a.Unten, a.Oben, b.Oben, b.Unten);
        }
        return n;

        (Vector3 Unten, Vector3 Oben) Saum(int i)
        {
            var t = i / (float)Stufen;
            var x = 0.12f + (t * 2.46f);
            var rand = Welle(x) + Mathf.Lerp(0.27f, 0.02f, Mathf.Pow(t, 1.15f));
            return (new(x, rand - 0.05f, 0), new(x + 0.05f, rand + (0.12f * Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Min(1f, t + 0.02f), 0.6f))), 0));
        }
    }

    private static Netz BarrakudaFein()
    {
        const string Silber = "#c8d0d6", Streifen = "#3a4650", Kiefer = "#a8b0b6";
        var n = new Netz();
        n.Mit(Silber, 0.1f);
        var ab = n.EckenZahl;
        n.Ort().LeibBei(10, 1, [-0.95f, -0.8f, -0.6f, -0.4f, -0.32f, -0.15f, -0.07f, 0.1f, 0.18f, 0.35f, 0.43f, 0.6f, 0.75f, 0.88f], (-0.95f, 0.01f, 0.015f, 0.01f, 0.015f), (-0.7f, 0.02f, 0.06f, 0.05f, 0.06f), (-0.42f, 0.01f, 0.12f, 0.12f, 0.1f), (0f, 0f, 0.155f, 0.155f, 0.125f),
            (0.42f, 0f, 0.125f, 0.12f, 0.1f), (0.72f, 0f, 0.065f, 0.06f, 0.05f), (0.88f, 0f, 0.05f, 0.05f, 0.025f));
        n.Glatt(ab, 75);
        // Ruecken dunkler, Bauch heller; die vier Streifen von frueher sind jetzt in der Haut
        n.Faerben(ab, (e, m) => m.X is > -0.4f and < 0.43f && m.Y > -0.01f && Mathf.PosMod(m.X + 0.4f, 0.25f) < 0.08f
            ? Ton(Streifen)
            : Ton(Silber, 1.08f).Lerp(Ton(Silber, 0.72f), Weich(-0.02f, 0.13f, e.Y)));
        // vorgeschobener Unterkiefer
        ab = n.EckenZahl;
        n.Mit(Kiefer, 0.1f).Ort(-0.62f, -0.045f, 0, rz: 4).Leib(6, 1, (-0.4f, 0f, 0.01f, 0.015f, 0.018f), (-0.15f, 0f, 0.012f, 0.035f, 0.05f), (0.14f, 0f, 0.01f, 0.03f, 0.06f));
        n.Glatt(ab, 70);
        // Gabelschwanz, zwei Rueckenflossen, After- und Brustflosse
        n.Mit(Streifen).Ort();
        n.Flosse(new(0.84f, 0f, 0), new(0.86f, 0.05f, 0), new(1.12f, 0.24f, 0), new(1.0f, 0.02f, 0), new(1.12f, -0.22f, 0), new(0.86f, -0.05f, 0));
        n.Flosse(new(-0.1f, 0.14f, 0), new(0.02f, 0.25f, 0), new(0.1f, 0.14f, 0));
        n.Flosse(new(0.42f, 0.11f, 0), new(0.56f, 0.22f, 0), new(0.62f, 0.08f, 0));
        n.Flosse(new(0.42f, -0.1f, 0), new(0.56f, -0.21f, 0), new(0.62f, -0.07f, 0));
        n.Mit(Kiefer).Flosse(new(-0.3f, -0.05f, 0.1f), new(-0.1f, -0.13f, 0.17f), new(-0.13f, -0.03f, 0.125f));
        Augen(n, -0.6f, 0.045f, 0.066f, 0.036f, "#e8ecee", 0.1f);
        return n;
    }

    private static Netz RobbeFein()
    {
        const string Fell = "#8a8e90", Dunkler = "#5e6264";
        var n = new Netz();
        var ab = n.EckenZahl;
        // Schnauze, Kopf, Nacken und Leib aus einem Stueck
        n.Ort().Leib(16, 3, (-0.98f, 0.08f, 0.04f, 0.04f, 0.05f), (-0.9f, 0.08f, 0.1f, 0.1f, 0.13f), (-0.68f, 0.12f, 0.25f, 0.21f, 0.24f), (-0.42f, 0.08f, 0.27f, 0.27f, 0.26f), (0f, 0f, 0.38f, 0.38f, 0.38f),
            (0.4f, -0.01f, 0.4f, 0.38f, 0.4f), (0.8f, 0f, 0.27f, 0.25f, 0.27f), (1.1f, 0f, 0.1f, 0.1f, 0.12f), (1.2f, 0f, 0.05f, 0.05f, 0.07f));
        n.Glatt(ab, 75);
        (float X, float Y, float R)[] flecken = [(0.1f, 0.2f, 0.12f), (0.48f, 0.14f, 0.14f), (-0.22f, 0.24f, 0.09f), (0.75f, -0.02f, 0.11f), (0.28f, -0.08f, 0.09f), (0.62f, 0.27f, 0.08f), (-0.1f, 0.02f, 0.07f), (0.27f, 0.27f, 0.07f)];
        n.Faerben(ab, (e, _) =>
        {
            var c = Ton(Fell).Lerp(Ton(Fell, 1.3f), 0.7f * Weich(0.02f, 0.32f, -e.Y));
            return c.Lerp(Ton(Fell, 1.25f), 1f - Weich(-0.92f, -0.78f, e.X));
        });
        var bis = n.EckenZahl;
        n.Mit(Dunkler);
        foreach (var f in flecken)
        {
            n.Fleck(ab, bis, f.X, f.Y, f.R * 0.8f, f.R * 0.6f, 1f).Fleck(ab, bis, f.X, f.Y, f.R * 0.8f, f.R * 0.6f, -1f);
        }
        n.Glatt(bis, 60);
        // Vorderflossen und zwei Hinterflossen
        foreach (var s in new[] { -1f, 1f })
        {
            ab = n.EckenZahl;
            n.Mit(Dunkler).Ort(-0.2f, -0.2f, 0.24f * s, rx: 32 * s, rz: -36).Leib(8, 2, (-0.05f, 0f, 0.04f, 0.04f, 0.05f), (0.18f, 0f, 0.035f, 0.035f, 0.11f), (0.36f, 0f, 0.022f, 0.022f, 0.11f), (0.52f, 0f, 0.008f, 0.008f, 0.03f));
            n.Glatt(ab, 70);
            ab = n.EckenZahl;
            n.Ort(1.04f, 0, 0.035f * s, ry: -16 * s, rz: 6 * s).Leib(8, 2, (0f, 0f, 0.03f, 0.03f, 0.03f), (0.2f, 0f, 0.03f, 0.03f, 0.1f), (0.38f, 0f, 0.015f, 0.015f, 0.13f), (0.46f, 0f, 0.006f, 0.006f, 0.08f));
            n.Glatt(ab, 70);
            n.Mit("#d8d8d0").Ort();
            foreach (var w in new[] { -0.08f, 0f, 0.08f })
            {
                n.Stange(new(-0.9f, 0.06f, 0.11f * s), new(-1.08f, 0.04f + w, 0.27f * s), 0.007f, 0.003f, 3);
            }
        }
        Augen(n, -0.79f, 0.21f, 0.17f, 0.055f, "#101010", 0f, "#101010");
        n.Mit("#d8d8d0").Ort(-0.815f, 0.235f, 0.205f).Kugel(0.013f, 0);
        ab = n.EckenZahl;
        n.Mit("#101010").Ort(-0.99f, 0.11f, 0, gx: 0.035f, gy: 0.035f, gz: 0.05f).Kugel(1f, 1);
        n.Glatt(ab, 90);
        return n;
    }

    private static Netz SpuckfischFein()
    {
        const string Haut = "#4a3a40", Flossen = "#5a4a50", Glut = "#ff7a2a";
        var n = new Netz();
        var ab = n.EckenZahl;
        // dicker Kopf mit ruessligem Maul, schmaler Schwanzstiel: gleich als Fisch zu erkennen
        n.Ort().Leib(16, 3, (-0.7f, 0.02f, 0.12f, 0.12f, 0.12f), (-0.6f, 0.02f, 0.15f, 0.16f, 0.16f), (-0.45f, 0.01f, 0.24f, 0.24f, 0.24f), (-0.12f, 0f, 0.4f, 0.4f, 0.34f), (0.25f, 0f, 0.36f, 0.35f, 0.28f),
            (0.58f, 0.01f, 0.18f, 0.17f, 0.13f), (0.78f, 0.02f, 0.11f, 0.11f, 0.06f), (0.86f, 0.02f, 0.12f, 0.12f, 0.03f));
        n.Glatt(ab, 75);
        n.Faerben(ab, (e, m) => Mathf.Abs(m.X + 0.7f) < 0.012f
            ? Ton("#1a1012")
            : Ton(Haut).Lerp(Ton(Flossen, 1.45f), 0.8f * Weich(0.02f, 0.3f, -e.Y)).Lerp(Ton(Haut, 0.75f), 0.7f * Weich(0.12f, 0.36f, e.Y)));
        // Lippe um das dunkle Maul
        ab = n.EckenZahl;
        n.Mit(Flossen).Ort(-0.69f, 0.02f, 0).Reif(0.12f, 0.035f, 14, 6);
        n.Glatt(ab, 90);
        // Schwanz, Ruecken- und Bauchflosse mit Zacken, Brustflossen
        n.Mit(Flossen).Ort();
        n.Flosse(new(0.8f, 0.02f, 0), new(0.84f, 0.13f, 0), new(1.12f, 0.36f, 0), new(1.06f, 0.18f, 0), new(1.1f, 0.02f, 0), new(1.06f, -0.14f, 0), new(1.12f, -0.32f, 0), new(0.84f, -0.09f, 0));
        for (var i = 0; i < 5; i++)
        {
            var (x, y) = (-0.2f + (i * 0.15f), 0.37f - (i * i * 0.012f));
            n.Flosse(new(x, y - 0.05f, 0), new(x + 0.07f, y + 0.22f - (i * 0.025f), 0), new(x + 0.17f, y - 0.07f - (i * 0.02f), 0));
        }
        n.Flosse(new(0.2f, -0.32f, 0), new(0.42f, -0.52f, 0), new(0.5f, -0.2f, 0));
        foreach (var s in new[] { -1f, 1f })
        {
            n.Mit(Flossen, 0.05f).Ort().Flosse(new(0f, -0.08f, 0.33f * s), new(0.2f, 0.06f, 0.44f * s), new(0.33f, -0.06f, 0.46f * s), new(0.28f, -0.2f, 0.43f * s), new(0.04f, -0.17f, 0.32f * s));
            // glimmende Backen: Gefahr, darum orange wie bisher
            ab = n.EckenZahl;
            n.Mit(Glut, 0.9f).Ort(-0.3f, -0.08f, 0.24f * s, ry: -22 * s, gx: 0.17f, gy: 0.14f, gz: 0.08f).Kugel(1f, 2);
            n.Glatt(ab, 90);
        }
        Augen(n, -0.36f, 0.17f, 0.215f, 0.062f, "#ffd23a", 1f);
        return n;
    }
}
