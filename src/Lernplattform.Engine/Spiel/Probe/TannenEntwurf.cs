using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// ENTWURF (Weisung P12-638 mit Nachtrag), nur fuer die Bilder, nicht im Spiel: Tannen nach Nicos Vorbild (Korea-Tanne:
/// dichter, breiter, geschlossener Kegel, weicher Umriss aus vielen kleinen Lagen, kurze gerade Spitze, sattes Mittelgruen).
/// Ohne Schalter (<c>LERNPLATTFORM_TANNEN</c> leer) ist alles wie heute.
/// <list type="bullet">
/// <item>A1 bis A3: Zweige bis zum Boden, kein Stamm sichtbar. B1 bis B3: gleiche Krone, unten ein kurzes Stueck Stamm.</item>
/// <item>1 "fein": viele flache Lagen (12 Zacken), kleine Bueschel. 2 "Bueschel": weniger Lagen mit 16 tiefen Zacken.
/// 3 "Fransen": wie 1, dazu im Shader ein weicher Rand (Nadeln am Rand jeder Lage durchsichtig, kein Dreieck mehr).</item>
/// <item>Jede Tanne hat hoechstens so viele Dreiecke wie das heutige Modell (Nico "Nie mehr!"): die Zahl der Lagen folgt aus
/// den Dreiecken des Originals.</item>
/// </list>
/// Farbe: Marke <see cref="Nadel"/> mit u (0 tief innen, 1 Spitze des Bueschels) im Rot und Fransen-Schalter im Blau; den Ton
/// (sattes Mittelgruen, helle Spitzen, dunkle Tiefe) und die Jahreszeit macht der Shader. Gleiche Farbe fuer jede Tanne eines
/// Modells, damit das gemeinsame Zeichnen (Instancing) bleibt (Fund P12-377: ein Ton je Baum trennte die Saetze, +4 300).
/// </summary>
public static class TannenEntwurf
{
    /// <summary>Marke Nadelflaeche (Textur nach der Lage in der Welt).</summary>
    public const int Nadel = 44;

    /// <summary>0 = heute; 11..13 = A1..A3, 21..23 = B1..B3.</summary>
    public static int Variante { get; set; } = Lesen(Environment.GetEnvironmentVariable("LERNPLATTFORM_TANNEN"));

    /// <summary>"A1".."B3" -> 11..23, sonst 0.</summary>
    public static int Lesen(string? wert) =>
        wert is { Length: 2 } v && (v[0] == 'A' || v[0] == 'B') && v[1] >= '1' && v[1] <= '3' ? ((v[0] == 'A' ? 10 : 20) + (v[1] - '0')) : 0;

    /// <summary>Name der Variante fuer Bilder und Meldung.</summary>
    public static string Name(int variante) => variante == 0 ? "heute" : (variante / 10 == 1 ? "A" : "B") + (variante % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Nadelbaum-Modelle der Stadt 1 (Weisung P12-626 und P12-614).</summary>
    public static bool IstTanne(string name) =>
        name.StartsWith("gy-pine", StringComparison.Ordinal) || name.StartsWith("wd-tree_4_a", StringComparison.Ordinal)
        || name == "tree_large" || name == "tree_small";

    /// <summary>Wird das Modell im Entwurf ersetzt?</summary>
    public static bool Ersetzt(string name) => Variante > 0 && IstTanne(name);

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
                if (m.Dreiecke > original.Dreiecke)
                {
                    throw new InvalidOperationException($"Tannen-Entwurf {Name(Variante)} {original.Name}: {m.Dreiecke} > {original.Dreiecke} Dreiecke");
                }
                Vorrat[(original.Name, Variante)] = m;
                Eigen.Add(m);
                Original[m] = original;
            }
            return m;
        }
    }

    /// <summary>Fernform-Quelle: fuer ein Ersatzmodell das Original (gleiche Grenzen, Fernform wie heute), sonst das Modell selbst.</summary>
    public static GrafikModell FuerFernform(GrafikModell m)
    {
        lock (Vorrat)
        {
            return Original.GetValueOrDefault(m, m);
        }
    }

    /// <summary>
    /// Faerbung einer Tanne (alle Jahreszeiten): Nadeln bekommen ihre Marke (u und Fransen aus der Eckfarbe), der Stamm des
    /// Entwurfs seine Farbe, ein heutiges Modell die Faerbung von heute (<paramref name="heute"/>). Nie je Baum verschieden.
    /// </summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Modellfaerbung? heute)
    {
        bool eigen;
        lock (Vorrat)
        {
            eigen = Eigen.Contains(m);
        }
        var art = new byte[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var f = m.Farben.AsSpan(d * 3, 3);
            var stamm = eigen ? f[1] != 100 : m.Name.StartsWith("gy-pine", StringComparison.Ordinal) ? f[0] == 234 && f[1] == 145 : f[1] <= f[0];
            art[d] = (byte)(stamm ? 0 : 1);
        }
        return (d, grund, oben, hoehe) => art[d] switch
        {
            1 => eigen ? new Vector3(grund.X, Texturen.Marke(Nadel) + 0.5f, grund.Z) : new Vector3(0.6f, Texturen.Marke(Nadel) + 0.5f, 0f),
            _ => eigen || heute is null ? grund : heute(d, grund, oben, hoehe),
        };
    }

    // ---------------- Netz ----------------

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

        public GrafikModell Fertig(string name) => new(name, [.. Ecken], [.. Farben], [.. EckFarben]);
    }

    private static readonly (byte, byte, byte) Stammfarbe = (96, 66, 44);

    private static (byte, byte, byte) N(float u, bool fransen) => ((byte)Math.Clamp(MathF.Round(u * 255), 0, 255), 100, (byte)(fransen ? 255 : 0));

    private static GrafikModell Bauen(GrafikModell o, int variante)
    {
        var art = variante % 10;
        var stamm = variante / 10 == 2;
        var fransen = art == 3;
        var mitte = new Vector3((o.Min.X + o.Max.X) / 2, o.Min.Y, (o.Min.Z + o.Max.Z) / 2);
        // Vorbild: Breite unten etwa 0,62 der Hoehe. Breite bis 15 % ueber das heutige Modell, sonst die Hoehe kuerzen
        var radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2 * 1.15f;
        var hoehe = MathF.Min(o.Max.Y - o.Min.Y, 2 * radius / 0.62f);
        var krumm = o.Name.Contains("crooked", StringComparison.Ordinal);
        var budget = o.Dreiecke;
        var klein = budget < 100;
        // Zacken am Rand jeder Lage (innen halb so viele Ecken): je Lage 1,5 x Zacken Dreiecke
        var zacken = klein ? 8 : art == 2 ? 16 : 12;
        var tief = art == 2 ? 0.70f : 0.86f;
        var jeLage = zacken + (zacken / 2);
        var stammSeiten = klein ? 3 : 5;
        var stammDreiecke = stamm ? stammSeiten * 2 : 0;
        // Spitze: ein schlanker Kegel ueber der obersten Lage (halb so viele Seiten)
        var spitzeDreiecke = zacken / 2;
        var lagen = Math.Max(2, (budget - stammDreiecke - spitzeDreiecke) / jeLage);
        if (stamm)
        {
            // Gesamtansicht mit Stamm sonst etwas ueber heute (P12-638 Messungen 1 und 2): eine Lage weniger
            lagen--;
        }
        if (art == 2 && !klein)
        {
            lagen = Math.Min(lagen, 11);
        }
        var b = new Bau();
        var kroneUnten = stamm ? hoehe * 0.13f : hoehe * 0.015f;
        var kroneOben = hoehe * 0.90f;
        Vector3 Achse(float y) => mitte + new Vector3(krumm ? radius * 0.16f * MathF.Pow(y / hoehe, 2) : 0, y, 0);
        // Umriss: breit unten, gerade Kegelseiten, kurze Spitze
        float R(float y) => radius * MathF.Pow(Math.Clamp(1 - ((y - kroneUnten) / (hoehe - kroneUnten)), 0, 1), 0.78f);
        if (stamm)
        {
            var sr = radius * (klein ? 0.12f : 0.085f);
            var top = kroneUnten + (hoehe * 0.12f);
            for (var s = 0; s < stammSeiten; s++)
            {
                var a0 = s * MathF.Tau / stammSeiten;
                var a1 = (s + 1) * MathF.Tau / stammSeiten;
                Vector3 P(float a, float r, float y) => mitte + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
                var u0 = P(a0, sr, -0.05f);
                var u1 = P(a1, sr, -0.05f);
                var o0 = P(a0, sr * 0.7f, top);
                var o1 = P(a1, sr * 0.7f, top);
                b.Dreieck(u0, u1, o1, Stammfarbe, Stammfarbe, Stammfarbe);
                b.Dreieck(u0, o1, o0, Stammfarbe, Stammfarbe, Stammfarbe);
            }
        }
        var abstand = (kroneOben - kroneUnten) / lagen;
        var gold = 2.39996f;
        for (var i = 0; i < lagen; i++)
        {
            var yRand = kroneUnten + (abstand * i);
            // Lage reicht weit nach oben in die naechste hinein (geschlossen, keine Luecken)
            var yOben = MathF.Min(kroneOben + (abstand * 0.6f), yRand + (abstand * (art == 2 ? 2.4f : 2.8f)));
            var rRand = R(yRand) * 1.04f;
            var rOben = R(yOben) * 0.45f;
            var drehen = i * gold;
            var rand = new Vector3[zacken];
            var u = new float[zacken];
            for (var k = 0; k < zacken; k++)
            {
                var spitz = k % 2 == 0;
                var h1 = Hash(i, k);
                var h2 = Hash(k + 17, i + 5);
                var a = drehen + ((k + ((h1 - 0.5f) * 0.35f)) * MathF.Tau / zacken);
                var r = rRand * (spitz ? 1.0f : tief) * (0.92f + (0.14f * h2));
                // Bueschel haengen etwas: Spitzen tiefer, Kerben hoeher; unterste Lage bis zum Boden
                var y = yRand + (abstand * (spitz ? -0.35f - (0.25f * h1) : 0.15f));
                y = MathF.Max(y, i == 0 && !stamm ? -0.02f : kroneUnten - (abstand * 0.6f));
                rand[k] = Achse(y) + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
                u[k] = spitz ? 1.0f : 0.7f;
            }
            var innen = zacken / 2;
            var oben = new Vector3[innen];
            for (var j = 0; j < innen; j++)
            {
                var a = drehen + (((2 * j) + 0.5f) * MathF.Tau / zacken);
                oben[j] = Achse(yOben) + new Vector3(MathF.Cos(a) * rOben, 0, MathF.Sin(a) * rOben);
            }
            for (var j = 0; j < innen; j++)
            {
                var k0 = 2 * j;
                var k1 = k0 + 1;
                var k2 = (k0 + 2) % zacken;
                var j1 = (j + 1) % innen;
                b.Dreieck(rand[k0], rand[k1], oben[j], N(u[k0], fransen), N(u[k1], fransen), N(0, fransen));
                b.Dreieck(rand[k1], rand[k2], oben[j1], N(u[k1], fransen), N(u[k2], fransen), N(0, fransen));
                b.Dreieck(rand[k1], oben[j1], oben[j], N(u[k1], fransen), N(0, fransen), N(0, fransen));
            }
        }
        // Spitze: schlank, gerade, kurz
        {
            var seiten = zacken / 2;
            var y0 = kroneOben - (abstand * 0.4f);
            var r0 = R(y0) * 0.75f;
            var spitze = Achse(hoehe);
            for (var s = 0; s < seiten; s++)
            {
                var a0 = s * MathF.Tau / seiten;
                var a1 = (s + 1) * MathF.Tau / seiten;
                var p0 = Achse(y0) + new Vector3(MathF.Cos(a0) * r0, 0, MathF.Sin(a0) * r0);
                var p1 = Achse(y0) + new Vector3(MathF.Cos(a1) * r0, 0, MathF.Sin(a1) * r0);
                b.Dreieck(p0, p1, spitze, N(0.6f, false), N(0.6f, false), N(1, false));
            }
        }
        return b.Fertig(o.Name);
    }

    private static float Hash(int a, int b)
    {
        var h = (uint)((a * 73856093) ^ (b * 19349663)) * 2654435761u;
        return ((h >> 8) & 0xFFFF) / 65535f;
    }
}
