using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// ENTWURF (Weisung P12-643), nur fuer die Bilder, nicht im Spiel: Ersatzmodelle fuer die Laubbaeume der Stadt 1
/// (<c>wd-tree_1_a</c> Rundkrone, <c>wd-tree_3_a</c> Schirmkrone), nahe der Realitaet. Ohne Schalter
/// (<c>LERNPLATTFORM_LAUB</c> leer) ist alles wie heute.
/// <list type="bullet">
/// <item>Jeder Baum hat einen Stamm mit Aesten und eine unregelmaessige, volle Krone aus vielen Blattbueschel-Lagen (je
/// Bueschel ein gewoelbter Fächer mit gezacktem Rand, kein Kugel-Netz), dazu ein dunkler Kern gegen Durchblick.</item>
/// <item>Jeder Ersatz hat hoechstens so viele Dreiecke wie das heutige Modell (Nico "Nie mehr!"): die Zahl der Bueschel folgt
/// aus den Dreiecken des Originals, mehr wirft einen Fehler.</item>
/// <item>L1 Linde (rund, fein), L2 Ahorn (rund, grosse Bueschel), L3 Hainbuche (hochoval), L4 Eiche (breite Schirmkrone,
/// kraeftige Aeste), L5 Birke (schmal, weisser Stamm, haengende Bueschel, Fransen), L6 Kastanie (mehrteilige Krone aus
/// drei Lappen, Fransen).</item>
/// </list>
/// Farbe: Marke <see cref="Blatt"/> + Ton (0..7) auf dem Gruen, Rot/Blau = Richtung der glatten Kronen-Normale, Gruen nach
/// der Marke = 0,5 + 12 a (a = 0 Mitte und Kern .. 1 aeusserster Rand des Bueschels; zum Rand faellt im Shader immer mehr
/// Blattwerk weg, so entsteht ein blattartiger Umriss), Blau + 2 = Bueschel zeigt nach unten. Marke
/// <see cref="Rinde"/> + Ton fuer Stamm und Aeste (Farbe direkt), <see cref="BlattFransen"/> + Ton fuer Blaetter mit weichem
/// Rand. Der Ton je Baum (Herbstfarbe, Bluete, leichter Unterschied im Gruen) kommt fest aus der Lage (<see cref="Ton"/>);
/// im Instancing setzt ihn der Shader aus der Lage (gleiche Rechnung), damit die Saetze gleich bleiben.
/// </summary>
public static class LaubEntwurf
{
    /// <summary>Marke Blattflaeche (+ Ton 0..7).</summary>
    public const int Blatt = 48;

    /// <summary>Marke Rinde (+ Ton 0..7).</summary>
    public const int Rinde = 56;

    /// <summary>Marke Blattflaeche mit weichem Rand (+ Ton 0..7).</summary>
    public const int BlattFransen = 64;

    /// <summary>Saat der festen Wahl je Baum (Spiel, Werkzeug und Shader gleich).</summary>
    public const uint Saat = 643u;

    /// <summary>0 = heute; 1..6 = L1..L6.</summary>
    public static int Variante { get; set; } = Lesen(Environment.GetEnvironmentVariable("LERNPLATTFORM_LAUB"));

    /// <summary>"L1".."L6" -> 1..6, sonst 0.</summary>
    public static int Lesen(string? wert) => wert is { Length: 2 } v && v[0] == 'L' && v[1] >= '1' && v[1] <= '6' ? v[1] - '0' : 0;

    /// <summary>Name der Variante fuer Bilder und Meldung.</summary>
    public static string Name(int variante) => variante == 0 ? "heute" : "L" + variante.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Laubbaum-Modelle der Stadt 1 (Gruen.Baeume ohne Nadelbaeume).</summary>
    public static bool IstLaub(string name) => name is "wd-tree_1_a" or "wd-tree_3_a";

    /// <summary>Wird das Modell im Entwurf ersetzt?</summary>
    public static bool Ersetzt(string name) => Variante > 0 && IstLaub(name);

    /// <summary>Feste Zahl aus der Lage (ganze Achtel), gleich im Shader (<c>StadtFlaeche.Instanzen</c>).</summary>
    public static uint LageHash(float x, float z)
    {
        var qx = (int)MathF.Floor((x * 8f) + 0.5f);
        var qz = (int)MathF.Floor((z * 8f) + 0.5f);
        var h = unchecked(((uint)qx * 73856093u) ^ ((uint)qz * 19349663u));
        return unchecked((h + Saat) * 2654435761u);
    }

    /// <summary>Ton eines Baums 0..7 (Herbstfarbe, Bluete im Fruehling, Unterschied im Gruen), fest aus der Lage.</summary>
    public static int Ton(float x, float z) => (int)((LageHash(x, z) >> 16) & 7u);

    private static readonly Dictionary<(string, int), GrafikModell> Vorrat = [];
    private static readonly HashSet<GrafikModell> Eigen = [];
    private static readonly Dictionary<GrafikModell, GrafikModell> Original = [];

    /// <summary>Ersatz fuer <paramref name="original"/> in der Variante.</summary>
    public static GrafikModell Ersatz(GrafikModell original)
    {
        lock (Vorrat)
        {
            if (!Vorrat.TryGetValue((original.Name, Variante), out var m))
            {
                m = Bauen(original, Variante);
                if (m.Dreiecke > original.Dreiecke)
                {
                    throw new InvalidOperationException($"Laub-Entwurf {Name(Variante)} {original.Name}: {m.Dreiecke} > {original.Dreiecke} Dreiecke");
                }
                Vorrat[(original.Name, Variante)] = m;
                Eigen.Add(m);
                Original[m] = original;
            }
            return m;
        }
    }

    /// <summary>Fernform-Quelle: fuer ein Ersatzmodell das Original (Fernform und Gesamtansicht wie heute), sonst das Modell.</summary>
    public static GrafikModell FuerFernform(GrafikModell m)
    {
        lock (Vorrat)
        {
            return Original.GetValueOrDefault(m, m);
        }
    }

    /// <summary>
    /// Faerbung eines Laubbaums (alle Jahreszeiten; den Ton der Jahreszeit macht der Shader). <paramref name="instanz"/>: fuer
    /// das Instancing ohne Ton (der Shader setzt ihn je Baum), sonst mit dem Ton der Lage. Fernform des Originals: Blaetter
    /// mit Marke und Normale nach oben, Stamm Rinde.
    /// </summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Matrix4x4 lage, bool instanz)
    {
        bool eigen;
        lock (Vorrat)
        {
            eigen = Eigen.Contains(m);
        }
        var ton = instanz ? 0 : Ton(lage.M41, lage.M43);
        var fransen = Variante is 5 or 6;
        var blatt = Texturen.Marke((fransen ? BlattFransen : Blatt) + ton);
        var rinde = Texturen.Marke(Rinde + ton);
        var stamm = new bool[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke && !eigen; d++)
        {
            stamm[d] = m.Farben[(d * 3) + 1] <= m.Farben[d * 3];
        }
        return (d, grund, oben, hoehe) =>
        {
            if (!eigen)
            {
                return stamm[d] ? new Vector3(0.40f, rinde + 0.27f, 0.17f) : new Vector3(0.5f, blatt + 0.5f + (12f * 0.4f), 0.5f);
            }
            var g = grund.Y * 255f;
            if (g < 100f)
            {
                // Rinde: Farbe aus der Tabelle (Rot = Nummer)
                var f = Rindenfarben[Math.Clamp((int)MathF.Round(grund.X * 255f), 0, Rindenfarben.Length - 1)];
                return new Vector3(f.X, rinde + f.Y, f.Z);
            }
            var unten = g >= 200f;
            var a = Math.Clamp((g - (unten ? 200f : 100f)) / 50f, 0f, 1f);
            return new Vector3(grund.X, blatt + 0.5f + (12f * a), grund.Z + (unten ? 2f : 0f));
        };
    }

    /// <summary>Rindenfarben: 0 braungrau, 1 dunkel (Eiche, Kastanie), 2 Birke (weiss, Flecken macht der Shader).</summary>
    private static readonly Vector3[] Rindenfarben = [new(0.36f, 0.29f, 0.22f), new(0.27f, 0.22f, 0.17f), new(0.86f, 0.85f, 0.80f)];

    // ---------------- Netz ----------------

    private sealed class Bau
    {
        public readonly List<float> Ecken = [];
        public readonly List<byte> Farben = [];
        public readonly List<byte> EckFarben = [];

        public int Dreiecke => Farben.Count / 3;

        public void Dreieck(Vector3 a, Vector3 b, Vector3 c, (byte R, byte G, byte B) fa, (byte R, byte G, byte B) fb, (byte R, byte G, byte B) fc)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Ecken.Add(p.X);
                Ecken.Add(p.Y);
                Ecken.Add(p.Z);
            }
            // Flaechenfarbe: Blatt gruen, Rinde braun (nur fuer Werkzeuge, die die Flaechenfarbe lesen)
            var rinde = fa.G < 100;
            Farben.AddRange(rinde ? [92, 74, 56] : [64, 120, 40]);
            EckFarben.AddRange([fa.R, fa.G, fa.B, fb.R, fb.G, fb.B, fc.R, fc.G, fc.B]);
        }

        public GrafikModell Fertig(string name) => new(name, [.. Ecken], [.. Farben], [.. EckFarben]);
    }

    /// <summary>Eckfarbe Blatt: Rot/Blau = Normale x/z, Gruen 100 + 50 a (unten: 200 + 50 a).</summary>
    private static (byte, byte, byte) B(Vector3 normale, float a, bool? unten = null)
    {
        var n = normale.LengthSquared() > 1e-10f ? Vector3.Normalize(normale) : Vector3.UnitY;
        return ((byte)Math.Clamp(MathF.Round(((n.X * 0.5f) + 0.5f) * 255), 0, 255),
            (byte)((unten ?? n.Y < 0 ? 200 : 100) + Math.Clamp(MathF.Round(a * 50), 0, 50)),
            (byte)Math.Clamp(MathF.Round(((n.Z * 0.5f) + 0.5f) * 255), 0, 255));
    }

    /// <summary>Eckfarbe Rinde (Nummer der Farbe im Rot).</summary>
    private static (byte, byte, byte) R(int farbe) => ((byte)farbe, 40, 0);

    /// <summary>Eine Kronenform.</summary>
    private sealed record Form(
        float Breite, float KroneUnten, int Zacken, float Tief, float Groesse, float Haengen, float Rauh, int Aeste,
        float Stamm, int Rinde, int Lappen, float Oben, float Unten, float Ei, float AstHoehe);

    private static Form FormVon(int variante) => variante switch
    {
        // Linde: runde, volle Krone, feine Bueschel
        1 => new(0.94f, 0.24f, 6, 0.74f, 1.20f, 0.10f, 0.10f, 4, 0.040f, 0, 1, 1.0f, 0.80f, 0.10f, 0.45f),
        // Ahorn: runde Krone aus wenigen grossen, tief gezackten Bueschel-Lagen (klumpig, unregelmaessig)
        2 => new(1.0f, 0.24f, 10, 0.52f, 1.30f, 0.12f, 0.20f, 4, 0.042f, 0, 1, 1.0f, 0.75f, 0.0f, 0.45f),
        // Hainbuche: hochovale, schmalere Krone, unten am breitesten
        3 => new(0.72f, 0.16f, 6, 0.72f, 1.20f, 0.08f, 0.10f, 3, 0.036f, 0, 1, 1.0f, 0.85f, 0.30f, 0.40f),
        // Eiche: breite Schirmkrone, oben flacher, flache Unterseite, kraeftiger dunkler Stamm mit langen Aesten
        4 => new(1.0f, 0.36f, 8, 0.66f, 1.20f, 0.06f, 0.16f, 5, 0.055f, 1, 1, 0.80f, 0.42f, -0.10f, 0.55f),
        // Birke: schmal, oben spitzer, weisser Stamm, haengende kleine Bueschel, weicher Rand
        5 => new(0.62f, 0.26f, 6, 0.70f, 1.15f, 0.45f, 0.12f, 3, 0.028f, 2, 1, 1.0f, 0.85f, 0.35f, 0.40f),
        // Kastanie: mehrteilige Krone aus drei Lappen, weicher Rand
        _ => new(1.0f, 0.24f, 8, 0.66f, 1.15f, 0.12f, 0.12f, 3, 0.045f, 1, 3, 1.0f, 0.80f, 0.0f, 0.45f),
    };

    private static GrafikModell Bauen(GrafikModell o, int variante)
    {
        var f = FormVon(variante);
        // L1: ein Bueschel Abstand zum Original (Messung 04.12.: sonst Nahansicht +30 ueber heute)
        var budget = o.Dreiecke - (variante == 1 ? 12 : 0);
        var hoehe = o.Max.Y;
        var radius = ((o.Max.X - o.Min.X) + (o.Max.Z - o.Min.Z)) / 4f * f.Breite;
        var b = new Bau();
        var yb = hoehe * f.KroneUnten;
        // Krone: Mitte und Halbachsen (Lappen: drei Teil-Kronen um die Mitte)
        var ky = (yb + hoehe) / 2f;
        var kb = (hoehe - yb) / 2f;
        var lappen = new List<(Vector3 Mitte, float A, float B)>();
        if (f.Lappen == 1)
        {
            lappen.Add((new Vector3(0, ky, 0), radius, kb));
        }
        else
        {
            for (var l = 0; l < f.Lappen; l++)
            {
                var w = (l * MathF.Tau / f.Lappen) + 0.4f;
                var hl = l == 0 ? 0.10f : l == 1 ? -0.05f : -0.12f;
                lappen.Add((new Vector3(MathF.Cos(w) * radius * 0.38f, ky + (kb * hl), MathF.Sin(w) * radius * 0.38f), radius * 0.64f, kb * (l == 0 ? 0.82f : 0.70f)));
            }
        }
        // Stamm: 6 Seiten, 2 Stuecke, leicht geneigt; reicht bis in die Krone
        var rs = hoehe * f.Stamm;
        var stammOben = yb + ((hoehe - yb) * 0.35f);
        var neig = new Vector3(Hash(variante, 1) - 0.5f, 0, Hash(variante, 2) - 0.5f) * (radius * 0.10f);
        Vector3 Achse(float y) => neig * MathF.Pow(Math.Clamp(y / stammOben, 0, 1), 2) + new Vector3(0, y, 0);
        Rohr(b, Achse(-0.05f), Achse(yb * 0.55f), rs * 1.08f, rs * 0.92f, 6, f.Rinde);
        Rohr(b, Achse(yb * 0.55f), Achse(stammOben), rs * 0.92f, rs * 0.45f, 6, f.Rinde);
        // Aeste: vom Stamm schraeg nach oben-aussen bis etwa 60 % der Krone
        for (var a = 0; a < f.Aeste; a++)
        {
            var w = (a * MathF.Tau / f.Aeste) + (Hash(a, 7) * 0.6f);
            var y0 = yb + ((hoehe - yb) * (f.AstHoehe * (0.35f + (0.25f * a / Math.Max(1, f.Aeste - 1)))));
            y0 = MathF.Min(y0, stammOben - 0.05f);
            var lp = lappen[a % lappen.Count];
            var ziel = lp.Mitte + new Vector3(MathF.Cos(w) * lp.A * 0.62f, lp.B * (0.10f + (0.25f * Hash(a, 9))), MathF.Sin(w) * lp.A * 0.62f);
            Rohr(b, Achse(y0), ziel, rs * 0.55f, rs * 0.12f, 4, f.Rinde);
        }
        // Kern gegen Durchblick (dunkel innen): flacher Achtflaechner je Lappen
        foreach (var lp in lappen)
        {
            Kern(b, lp.Mitte, lp.A * 0.55f, lp.B * 0.55f);
        }
        // Bueschel: so viele, wie das Budget erlaubt (2 x Zacken Dreiecke je Bueschel)
        var jeBueschel = 2 * f.Zacken;
        var zahl = (budget - b.Dreiecke) / jeBueschel;
        if (zahl < 4)
        {
            throw new InvalidOperationException($"Laub-Entwurf {Name(variante)} {o.Name}: Budget {budget} zu klein");
        }
        // Flaeche der Kronen (Ellipsoid, Naeherung) -> Groesse eines Bueschels
        var flaeche = lappen.Sum(lp => 4f * MathF.PI * MathF.Pow(lp.A * lp.A * lp.B, 2f / 3f));
        var s0 = MathF.Sqrt(flaeche / zahl / MathF.PI) * f.Groesse;
        var gold = 2.39996f;
        for (var i = 0; i < zahl; i++)
        {
            var lp = lappen[i % lappen.Count];
            var k = i / lappen.Count;
            var nl = (zahl + lappen.Count - 1 - (i % lappen.Count)) / lappen.Count;
            // Richtung auf der Kugel (goldener Winkel), unterster Teil frei (dort Kern und Aeste)
            var y = 1f - (2f * (k + 0.5f) / nl * 0.80f);
            var r = MathF.Sqrt(MathF.Max(0, 1 - (y * y)));
            var phi = (k * gold) + (i % lappen.Count * 1.3f);
            var d = new Vector3(MathF.Cos(phi) * r, y, MathF.Sin(phi) * r);
            // Umriss der Krone: oben/unten gestaucht, Ei-Form, Rauheit
            var ys = d.Y >= 0 ? f.Oben : f.Unten;
            var breiteAnHoehe = 1f - (f.Ei * d.Y);
            var rauh = 1f + (f.Rauh * ((Hash(i, 31) * 2f) - 1f));
            var tiefe = 0.86f + (0.14f * Hash(i, 37));
            var p = lp.Mitte + new Vector3(d.X * lp.A * breiteAnHoehe, d.Y * lp.B * ys, d.Z * lp.A * breiteAnHoehe) * (rauh * tiefe);
            var n = Vector3.Normalize(new Vector3(d.X / (lp.A * breiteAnHoehe), d.Y / (lp.B * ys), d.Z / (lp.A * breiteAnHoehe)));
            n = Vector3.Normalize(n + new Vector3(0, 0.25f, 0));
            var s = s0 * (0.80f + (0.40f * Hash(i, 41)));
            // weiter aussen = heller (a), unten dunkler
            var aussen = Math.Clamp(0.55f + (0.45f * ((d.Y * 0.5f) + 0.5f)), 0, 1) * tiefe;
            Bueschel(b, p, n, s, f, i, aussen);
        }
        if (b.Dreiecke > budget)
        {
            throw new InvalidOperationException($"Laub-Entwurf {Name(variante)} {o.Name}: {b.Dreiecke} > {budget}");
        }
        return b.Fertig(o.Name);
    }

    /// <summary>Ein Blattbueschel: gewoelbter Faecher mit gezacktem Rand (Zacken + Zacken/2 + Zacken/2 Dreiecke).</summary>
    private static void Bueschel(Bau b, Vector3 mitte, Vector3 n, float s, Form f, int nr, float aussen)
    {
        var z = f.Zacken;
        var t1 = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, n));
        var t2 = Vector3.Cross(n, t1);
        var drehen = Hash(nr, 3) * MathF.Tau;
        var haengen = new Vector3(0, -f.Haengen * s, 0);
        var rand = new Vector3[z];
        var ra = new float[z];
        for (var k = 0; k < z; k++)
        {
            var spitz = k % 2 == 0;
            var w = drehen + ((k + ((Hash(nr, k + 50) - 0.5f) * 0.4f)) * MathF.Tau / z);
            var r = s * (spitz ? 1f : f.Tief) * (0.88f + (0.2f * Hash(k + 11, nr)));
            var richtung = (t1 * MathF.Cos(w)) + (t2 * MathF.Sin(w));
            // Rand nach hinten gebogen (gewoelbt), haengende Bueschel tiefer
            rand[k] = mitte + (richtung * r) - (n * s * 0.45f) + (haengen * (spitz ? 1f : 0.6f));
            ra[k] = spitz ? 1f : 0.85f;
        }
        var innen = z / 2;
        var ring = new Vector3[innen];
        for (var j = 0; j < innen; j++)
        {
            var w = drehen + (((2 * j) + 0.5f) * MathF.Tau / z);
            ring[j] = mitte + (((t1 * MathF.Cos(w)) + (t2 * MathF.Sin(w))) * s * 0.52f) + (n * s * 0.10f) + (haengen * 0.3f);
        }
        var spitze = mitte + (n * s * 0.30f);
        // Normale je Ecke: halb Kronen-Normale, halb Richtung vom Bueschel-Mittelpunkt (weich gewoelbt)
        var nachUnten = n.Y < 0;
        (byte, byte, byte) E(Vector3 p, float a) => B((n * 0.8f) + Vector3.Normalize(p - mitte + (n * s * 0.1f)), a, nachUnten);
        var rf = new (byte, byte, byte)[z];
        for (var k = 0; k < z; k++)
        {
            rf[k] = E(rand[k], ra[k]);
        }
        var of = new (byte, byte, byte)[innen];
        for (var j = 0; j < innen; j++)
        {
            of[j] = E(ring[j], 0.45f);
        }
        var sf = B(n, 0.3f, nachUnten);
        for (var j = 0; j < innen; j++)
        {
            var k0 = 2 * j;
            var k1 = k0 + 1;
            var k2 = (k0 + 2) % z;
            var j1 = (j + 1) % innen;
            b.Dreieck(rand[k0], rand[k1], ring[j], rf[k0], rf[k1], of[j]);
            b.Dreieck(rand[k1], rand[k2], ring[j1], rf[k1], rf[k2], of[j1]);
            b.Dreieck(rand[k1], ring[j1], ring[j], rf[k1], of[j1], of[j]);
            b.Dreieck(ring[j], ring[j1], spitze, of[j], of[j1], sf);
        }
    }

    /// <summary>Kern: flacher Achtflaechner (8 Dreiecke), dunkel.</summary>
    private static void Kern(Bau b, Vector3 m, float a, float h)
    {
        Vector3[] ring = [m + new Vector3(a, 0, 0), m + new Vector3(0, 0, a), m + new Vector3(-a, 0, 0), m + new Vector3(0, 0, -a)];
        var oben = m + new Vector3(0, h, 0);
        var unten = m + new Vector3(0, -h * 0.7f, 0);
        for (var i = 0; i < 4; i++)
        {
            var p0 = ring[i];
            var p1 = ring[(i + 1) % 4];
            b.Dreieck(p0, oben, p1, B(p0 - m with { Y = 0.01f }, 0f), B(Vector3.UnitY, 0f), B(p1 - m with { Y = 0.01f }, 0f));
            b.Dreieck(p1, unten, p0, B(p1 - m with { Y = 0.01f }, 0f), B(Vector3.UnitY, 0f), B(p0 - m with { Y = 0.01f }, 0f));
        }
    }

    /// <summary>Kegelstumpf ohne Deckel von <paramref name="von"/> nach <paramref name="nach"/> (2 x Seiten Dreiecke).</summary>
    private static void Rohr(Bau b, Vector3 von, Vector3 nach, float r0, float r1, int seiten, int farbe)
    {
        var ach = Vector3.Normalize(nach - von);
        var t1 = Vector3.Normalize(Vector3.Cross(MathF.Abs(ach.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, ach));
        var t2 = Vector3.Cross(ach, t1);
        var c = R(farbe);
        for (var s = 0; s < seiten; s++)
        {
            var a0 = s * MathF.Tau / seiten;
            var a1 = (s + 1) * MathF.Tau / seiten;
            var d0 = (t1 * MathF.Cos(a0)) + (t2 * MathF.Sin(a0));
            var d1 = (t1 * MathF.Cos(a1)) + (t2 * MathF.Sin(a1));
            var u0 = von + (d0 * r0);
            var u1 = von + (d1 * r0);
            var o0 = nach + (d0 * r1);
            var o1 = nach + (d1 * r1);
            b.Dreieck(u0, o1, u1, c, c, c);
            b.Dreieck(u0, o0, o1, c, c, c);
        }
    }

    private static float Hash(int a, int b)
    {
        var h = (uint)((a * 73856093) ^ (b * 19349663)) * 2654435761u;
        return ((h >> 8) & 0xFFFF) / 65535f;
    }
}
