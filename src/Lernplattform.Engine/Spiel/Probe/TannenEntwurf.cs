using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// ENTWURF (Weisung P12-626, Meldung P12-377), nur fuer die Bilder, nicht im Spiel: Tannen mit Nadel-Textur. Ohne Schalter
/// (<c>LERNPLATTFORM_TANNEN</c> leer) ist alles wie heute.
/// <list type="bullet">
/// <item>V1: heutiges Netz (gy-pine-r usw.), alle Nadelflaechen einfarbig mit der Nadel-Textur (Marke <see cref="Nadel"/>),
/// weiches Licht, keine einzeln gefaerbten Dreiecke.</item>
/// <item>V2: neues Netz aus Zweig-Etagen: je Etage Zweig-Karten mit dem Bild eines Tannenzweigs (Alpha-Kante, Marke
/// <see cref="Zweig"/>, u/v im Rot/Blau der Ecke), dazu ein schlanker Kern mit Nadel-Textur.</item>
/// <item>V3: neues Netz aus feinen Kegel-Etagen mit Nadel-Textur, an jedem Etagenrand ein Kranz kurzer Zweig-Karten
/// (gezackter Rand).</item>
/// </list>
/// Faerbung je Jahreszeit macht der Shader (Herbst gleichmaessig waermer, Winter Schnee ueber der Textur).
/// </summary>
public static class TannenEntwurf
{
    /// <summary>Marke Nadelflaeche (Textur nach der Lage in der Welt).</summary>
    public const int Nadel = 44;

    /// <summary>Marke Zweig-Karte (u im Rot, v im Blau).</summary>
    public const int Zweig = 45;

    /// <summary>0 = heute, 1..3 = Entwurf.</summary>
    public static int Variante { get; set; } = Environment.GetEnvironmentVariable("LERNPLATTFORM_TANNEN") is { Length: 2 } v && v[0] == 'V' ? v[1] - '0' : 0;

    /// <summary>Nadelbaum-Modelle der Stadt 1 (Weisung P12-626 und P12-614).</summary>
    public static bool IstTanne(string name) =>
        name.StartsWith("gy-pine", StringComparison.Ordinal) || name.StartsWith("wd-tree_4_a", StringComparison.Ordinal)
        || name == "tree_large" || name == "tree_small";

    /// <summary>Wird das Modell im Entwurf ersetzt (V2, V3)?</summary>
    public static bool Ersetzt(string name) =>
        Variante >= 2 && (name.StartsWith("gy-pine", StringComparison.Ordinal) || name == "wd-tree_4_a");

    private static readonly Dictionary<(string, int), GrafikModell> Vorrat = [];
    private static readonly HashSet<GrafikModell> Eigen = [];
    private static readonly Dictionary<GrafikModell, GrafikModell> Original = [];

    /// <summary>Ersatz fuer <paramref name="original"/> in der Variante (gleiche Grenzen wie das Original, damit Lage und Groesse bleiben).</summary>
    public static GrafikModell Ersatz(GrafikModell original)
    {
        lock (Vorrat)
        {
            if (!Vorrat.TryGetValue((original.Name, Variante), out var m))
            {
                m = Bauen(original, Variante);
                Vorrat[(original.Name, Variante)] = m;
                Eigen.Add(m);
                Original[m] = original;
            }
            return m;
        }
    }

    /// <summary>Fernform-Quelle: fuer ein Ersatzmodell das Original (gleiche Grenzen), sonst das Modell selbst.</summary>
    public static GrafikModell FuerFernform(GrafikModell m)
    {
        lock (Vorrat)
        {
            return Original.GetValueOrDefault(m, m);
        }
    }

    /// <summary>
    /// Faerbung einer Tanne (alle Jahreszeiten): Nadelflaechen und Zweig-Karten bekommen ihre Marke, der Stamm die Faerbung
    /// von heute (<paramref name="heute"/>, null im Sommer).
    /// </summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Modellfaerbung? heute, int samen)
    {
        // je Baum etwas heller oder dunkler (fest nach der Lage), ueber den ganzen Baum gleich
        var ton = 0.46f + (0.08f * ((samen % 1000) / 1000f));
        bool eigen;
        lock (Vorrat)
        {
            eigen = Eigen.Contains(m);
        }
        var art = new byte[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var f = m.Farben.AsSpan(d * 3, 3);
            if (eigen)
            {
                art[d] = f[1] switch { 200 => 2, 100 => 1, _ => 0 };
            }
            else
            {
                // heutige Modelle: gruen = Nadeln; die braunen Unterseiten der Tannen-Stufen auch (P12-614: im Sommer gruen),
                // nur der Stamm bleibt braun
                var stamm = m.Name.StartsWith("gy-pine", StringComparison.Ordinal) ? f[0] == 234 && f[1] == 145 : f[1] <= f[0];
                art[d] = (byte)(stamm ? 0 : 1);
            }
        }
        return (d, grund, oben, hoehe) => art[d] switch
        {
            1 => new Vector3(ton, Texturen.Marke(Nadel) + 0.5f, ton),
            2 => new Vector3(grund.X, Texturen.Marke(Zweig) + 0.5f, grund.Z),
            _ => heute is null ? grund : heute(d, grund, oben, hoehe),
        };
    }

    // ---------------- Netze V2 und V3 ----------------

    private sealed class Bau
    {
        public readonly List<float> Ecken = [];
        public readonly List<byte> Farben = [];
        public readonly List<byte> EckFarben = [];

        public void Dreieck(Vector3 a, Vector3 b, Vector3 c, (byte R, byte G, byte B) fa, (byte R, byte G, byte B) fb, (byte R, byte G, byte B) fc)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Ecken.Add(p.X);
                Ecken.Add(p.Y);
                Ecken.Add(p.Z);
            }
            Farben.AddRange([fa.R, fa.G, fa.B]);
            EckFarben.AddRange([fa.R, fa.G, fa.B, fb.R, fb.G, fb.B, fc.R, fc.G, fc.B]);
        }

        public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, (byte, byte, byte) fa, (byte, byte, byte) fb, (byte, byte, byte) fc, (byte, byte, byte) fd)
        {
            Dreieck(a, b, c, fa, fb, fc);
            Dreieck(a, c, d, fa, fc, fd);
        }

        public GrafikModell Fertig(string name) => new(name, [.. Ecken], [.. Farben], [.. EckFarben]);
    }

    private static readonly (byte, byte, byte) Stammfarbe = (120, 84, 56);
    private static readonly (byte, byte, byte) Flaeche = (60, 100, 60);

    private static (byte, byte, byte) Uv(float u, float v) => ((byte)Math.Clamp(MathF.Round(u * 255), 0, 255), 200, (byte)Math.Clamp(MathF.Round(v * 255), 0, 255));

    private static GrafikModell Bauen(GrafikModell o, int variante)
    {
        var mitte = new Vector3((o.Min.X + o.Max.X) / 2, o.Min.Y, (o.Min.Z + o.Max.Z) / 2);
        var hoehe = o.Max.Y - o.Min.Y;
        var radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2;
        var krumm = o.Name.Contains("crooked", StringComparison.Ordinal);
        var nadelbaum = o.Name.StartsWith("wd-", StringComparison.Ordinal);
        var b = new Bau();
        // Stamm (6 Seiten), unten im Boden beginnend wie das Original
        var stammOben = hoehe * (nadelbaum ? 0.45f : 0.3f);
        var sr = radius * (nadelbaum ? 0.07f : 0.09f);
        Zylinder(b, mitte, sr, sr * 0.55f, stammOben, 6, Stammfarbe);
        var von = hoehe * (nadelbaum ? 0.3f : 0.2f);
        var bis = hoehe;
        // krumme Tanne: Spitze etwas seitlich
        Vector3 Achse(float y) => mitte + new Vector3(krumm ? radius * 0.18f * MathF.Pow(y / hoehe, 2) : 0, y, 0);
        float R(float t) => radius * MathF.Pow(1 - t, 0.95f) * 0.98f;
        if (variante == 2)
        {
            // Kern: schlanker Kegel mit Nadel-Textur (8 Seiten, 3 Ringe), damit man nicht durch den Baum sieht
            Kegel(b, Achse, von, bis, t => R(t) * 0.42f, 8, 3);
            // Zweig-Etagen
            var etagen = nadelbaum ? 10 : 12;
            var gold = 2.39996f;
            var winkel = 0f;
            for (var i = 0; i < etagen; i++)
            {
                var t = (i + 0.15f) / etagen;
                var y = von + ((bis - von) * t * 0.93f);
                var r = R(t) * 1.08f;
                var zahl = Math.Max(5, (int)MathF.Round(9 - (4 * t)));
                for (var k = 0; k < zahl; k++)
                {
                    var a = winkel + (k * MathF.Tau / zahl);
                    var streu = 0.85f + (0.3f * Hash(i, k));
                    Karte(b, Achse(y), a, r * streu, r * streu * 1.05f, -0.12f - (0.3f * t) - (0.15f * Hash(k, i)), 0.2f);
                }
                winkel += gold;
            }
            // Spitze: zwei gekreuzte Karten nach oben
            var spitze = Achse(bis);
            var unten = Achse(bis - (hoehe * 0.16f));
            for (var k = 0; k < 2; k++)
            {
                var q = new Vector3(MathF.Cos(k * MathF.PI / 2), 0, MathF.Sin(k * MathF.PI / 2)) * (hoehe * 0.07f);
                b.Viereck(unten - q, spitze - q, spitze + q, unten + q, Uv(0, 0), Uv(1, 0), Uv(1, 1), Uv(0, 1));
            }
        }
        else
        {
            // V3: feine Kegel-Etagen (14 Seiten) mit Nadel-Textur, am unteren Rand jeder Etage ein Kranz kurzer Zweig-Karten
            var etagen = nadelbaum ? 5 : 6;
            var seiten = 14;
            for (var i = 0; i < etagen; i++)
            {
                var t0 = (float)i / etagen;
                var t1 = (float)(i + 1.35f) / etagen;
                var y0 = von + ((bis - von) * t0);
                var y1 = MathF.Min(bis, von + ((bis - von) * t1));
                var r0 = R(t0) * 0.95f;
                var r1 = i == etagen - 1 ? 0 : R(t1) * 0.35f;
                var drehen = i * 0.37f;
                for (var s = 0; s < seiten; s++)
                {
                    var a0 = drehen + (s * MathF.Tau / seiten);
                    var a1 = drehen + ((s + 1) * MathF.Tau / seiten);
                    Vector3 P(float a, float r, float y) => Achse(y) + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
                    // Mantel
                    var u0 = P(a0, r1, y1);
                    var u1 = P(a1, r1, y1);
                    var l0 = P(a0, r0, y0);
                    var l1 = P(a1, r0, y0);
                    if (r1 > 0)
                    {
                        b.Viereck(l0, l1, u1, u0, Flaeche, Flaeche, Flaeche, Flaeche);
                    }
                    else
                    {
                        b.Dreieck(l0, l1, u1, Flaeche, Flaeche, Flaeche);
                    }
                    // Unterseite (flacher Kegel zum Stamm)
                    b.Dreieck(l1, l0, Achse(y0 + (hoehe * 0.04f)), Flaeche, Flaeche, Flaeche);
                    // Zweig-Karten am Rand, nach aussen und unten, ungleich lang (gezackter Umriss)
                    var am = (a0 + a1) / 2 + ((Hash(i, s) - 0.5f) * 0.3f);
                    var lang = r0 * (1.15f + (0.35f * Hash(s, i)));
                    Karte(b, Achse(y0 + (hoehe * (0.03f + (0.03f * Hash(i + 7, s))))), am, lang, r0 * 0.75f, -0.45f - (0.3f * Hash(s + 3, i)), r0 * 0.5f / lang);
                }
            }
        }
        return b.Fertig(o.Name);
    }

    /// <summary>Zweig-Karte: vom Punkt <paramref name="fuss"/> in Richtung <paramref name="winkel"/>, Laenge, Breite, Neigung (y je Laenge), Anfang ab Anteil.</summary>
    private static void Karte(Bau b, Vector3 fuss, float winkel, float laenge, float breite, float neigung, float ab)
    {
        var d = new Vector3(MathF.Cos(winkel), 0, MathF.Sin(winkel));
        var p = new Vector3(-d.Z, 0, d.X) * (breite / 2);
        // zwei Abschnitte, aussen staerker geneigt (haengender Zweig)
        Vector3 Punkt(float u) => fuss + (d * laenge * u) + new Vector3(0, laenge * ((neigung * u) - (0.35f * u * u * MathF.Abs(neigung + 0.2f))), 0);
        var u0 = ab * 0.6f;
        var stellen = new[] { u0, 0.55f, 1f };
        for (var s = 0; s < 2; s++)
        {
            var ua = stellen[s];
            var ub = stellen[s + 1];
            // Rolle: die Karte ist laengs leicht gewoelbt (Mitte hoeher), sieht von der Seite nicht wie ein Strich aus
            var a = Punkt(ua);
            var c = Punkt(ub);
            b.Viereck(a - p, c - p, c + p, a + p, Uv(ua, 0), Uv(ub, 0), Uv(ub, 1), Uv(ua, 1));
        }
    }

    private static float Hash(int a, int b)
    {
        var h = (uint)((a * 73856093) ^ (b * 19349663)) * 2654435761u;
        return ((h >> 8) & 0xFFFF) / 65535f;
    }

    private static void Kegel(Bau b, Func<float, Vector3> achse, float von, float bis, Func<float, float> r, int seiten, int ringe)
    {
        for (var i = 0; i < ringe; i++)
        {
            var t0 = (float)i / ringe;
            var t1 = (float)(i + 1) / ringe;
            var y0 = von + ((bis - von) * t0);
            var y1 = von + ((bis - von) * t1);
            for (var s = 0; s < seiten; s++)
            {
                var a0 = s * MathF.Tau / seiten;
                var a1 = (s + 1) * MathF.Tau / seiten;
                Vector3 P(float a, float rr, float y) => achse(y) + new Vector3(MathF.Cos(a) * rr, 0, MathF.Sin(a) * rr);
                if (i == ringe - 1)
                {
                    b.Dreieck(P(a0, r(t0), y0), P(a1, r(t0), y0), achse(y1), Flaeche, Flaeche, Flaeche);
                }
                else
                {
                    b.Viereck(P(a0, r(t0), y0), P(a1, r(t0), y0), P(a1, r(t1), y1), P(a0, r(t1), y1), Flaeche, Flaeche, Flaeche, Flaeche);
                }
            }
        }
    }

    private static void Zylinder(Bau b, Vector3 fuss, float r0, float r1, float hoehe, int seiten, (byte, byte, byte) farbe)
    {
        var unten = fuss - new Vector3(0, 0.05f, 0);
        for (var s = 0; s < seiten; s++)
        {
            var a0 = s * MathF.Tau / seiten;
            var a1 = (s + 1) * MathF.Tau / seiten;
            Vector3 P(float a, float r, float y) => unten + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            b.Viereck(P(a0, r0, 0), P(a1, r0, 0), P(a1, r1, hoehe), P(a0, r1, hoehe), farbe, farbe, farbe, farbe);
        }
    }
}
