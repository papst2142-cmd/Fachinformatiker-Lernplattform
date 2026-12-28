using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Truemmer und Bewuchs in leeren Raeumen (Nico 28.12., Weisung ARK-91). Nur Bild: keine Regel, kein Weg und kein Gegner aendert sich, alles
/// Hohe steht dort, wo der Held nie hinkommt (an der Mauer, am Saeulenfuss). Es liegt im Netz der Halle, kostet also keinen Aufruf mehr, und nimmt nur
/// Dreiecke, die nach der Vorhersage des Raums bis zu Nicos Grenze frei sind.
/// </summary>
public static class WachtBewuchs
{
    /// <summary>Hoechstens so viele Dreiecke je Raum, auch wenn mehr frei waere.</summary>
    public const int Hoechstens = 9000;

    /// <summary>Nicos Grenze (ARK-77).</summary>
    private const int Grenze = 125_000;

    /// <summary>Nur zum Pruefen: <c>--wacht-ohne-bewuchs</c> zeigt den Stand davor.</summary>
    private static readonly bool Aus = OS.GetCmdlineUserArgs().Contains("--wacht-ohne-bewuchs");

    public static void Dazu(WachtNetz n, WachtRaum r)
    {
        if (Aus) { return; }
        var p = r.Plan!;
        const float Z = WachtPlan.Zelle;
        var anfang = n.Ecken.Count;
        var frei = Math.Clamp(Grenze - p.Kosten.Dreiecke, 0, Hoechstens);
        var art = p.Abschnitt;
        var plaetze = new List<(int Reihe, Action Bauen)>();
        var w = new Random((p.Breite * 7919) + (p.Tiefe * 104729) + (p.Stufe * 31) + p.Dinge.Count);
        void Platz(Action<Random> bauen) { var same = w.Next(); plaetze.Add((w.Next(), () => bauen(new Random(same)))); }
        for (var i = 0; i < p.Breite; i++)
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                if (!p.Innen(i, j) || p.Grube.Contains((i, j)) || p.Treppe.Contains((i, j)) || p.Innenwand.Contains((i, j))) { continue; }
                if (p.Tueren.Any(t => t.I == i && t.J == j) || p.Dinge.Any(d => d.I == i && d.J == j && d.Art is not ("aschling" or "fresser" or "boss"))) { continue; }
                var h = p.Hoch.Contains((i, j)) ? WachtRaum.Podest : 0;
                var (x, z) = (i * Z, j * Z);
                if (p.Saeulen.FindIndex(s => s.I == i && s.J == j) is >= 0 and var nr)
                {
                    var kaputt = p.Saeulen[nr].Kaputt;
                    Platz(g => Saeulenfuss(n, g, new Vector3(x + (Z / 2), h, z + (Z / 2)), kaputt, art));
                    continue;
                }
                // hohe Mauern: Norden (sieht nach +z) und Westen (sieht nach +x)
                foreach (var (offen, eck, laengs, vorn) in new[] { (!p.Innen(i, j - 1), new Vector3(x, h, z), Vector3.Right, Vector3.Back), (!p.Innen(i - 1, j), new Vector3(x, h, z), Vector3.Back, Vector3.Right) })
                {
                    if (!offen) { continue; }
                    if (w.NextSingle() < 0.55f) { Platz(g => Ranke(n, g, eck, laengs, vorn, 3.15f - h, art)); }
                    if (w.NextSingle() < 0.40f) { Platz(g => Haufen(n, g, eck + (laengs * (0.5f + g.NextSingle())), laengs, vorn, art)); }
                    if (w.NextSingle() < 0.65f) { Platz(g => Saum(n, g, eck, laengs, vorn, art)); }
                }
                // niedrige Bruestung: Sueden und Osten
                foreach (var (offen, eck, laengs, vorn) in new[] { (!p.Innen(i, j + 1), new Vector3(x, h, z + Z), Vector3.Right, Vector3.Forward), (!p.Innen(i + 1, j), new Vector3(x + Z, h, z), Vector3.Back, Vector3.Left) })
                {
                    if (offen && w.NextSingle() < 0.5f) { Platz(g => Saum(n, g, eck, laengs, vorn, art)); }
                }
                // mitten im Raum nur Flaches: Kiesel und kurzes Gras in den Fugen
                if (w.NextSingle() < 0.30f) { Platz(g => Streuung(n, g, new Vector3(x + 0.3f + (1.4f * g.NextSingle()), h, z + 0.3f + (1.4f * g.NextSingle())), art)); }
            }
        }
        foreach (var (_, bauen) in plaetze.OrderBy(q => q.Reihe))
        {
            var vorher = n.Ecken.Count;
            bauen();
            // gezaehlt wird, was wirklich gebaut ist: das erste Stueck, das nicht mehr hineinpasst, kommt wieder heraus
            if ((n.Ecken.Count - anfang) / 3 > frei) { n.Kuerzen(vorher); break; }
        }
    }

    private static Color L(float r, float g, float b, float leuchtet = 0) => new Color(r, g, b).SrgbToLinear() with { A = leuchtet };

    private static Color Mal(Color c, float hell) => new(c.R * hell, c.G * hell, c.B * hell, c.A);

    private static Color Steinfarbe(int art) => art switch { 0 => L(0.56f, 0.50f, 0.44f), 1 => L(0.42f, 0.47f, 0.45f), _ => L(0.46f, 0.40f, 0.37f) };

    /// <summary>Kantiger Stein: verschobener Wuerfel ohne Unterseite (10 Dreiecke); unten dunkler, damit er am Boden haftet.</summary>
    private static void Stein(WachtNetz n, Random g, Vector3 o, Vector3 halb, int art)
    {
        var dreh = new Basis(new Vector3((g.NextSingle() - 0.5f) * 0.5f, 1, (g.NextSingle() - 0.5f) * 0.5f).Normalized(), g.NextSingle() * MathF.Tau);
        var ton = Mal(Steinfarbe(art), 0.75f + (0.5f * g.NextSingle()));
        var fuss = Mal(ton, 0.30f);
        var e = new Vector3[8];
        for (var k = 0; k < 8; k++)
        {
            var (x, y, z) = ((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f);
            var schmal = y > 0 ? 0.78f : 1f;
            Vector3 q = new(((x * schmal) + ((g.NextSingle() - 0.5f) * 0.5f)) * halb.X, (y + ((g.NextSingle() - 0.5f) * 0.45f)) * halb.Y, ((z * schmal) + ((g.NextSingle() - 0.5f) * 0.5f)) * halb.Z);
            e[k] = o + (dreh * q) + new Vector3(0, halb.Y * 0.72f, 0);
        }
        int[][] seiten = [[0, 1, 3, 2], [4, 6, 7, 5], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]];
        var mitte = e.Aggregate((a, b) => a + b) / 8;
        foreach (var s in seiten)
        {
            void D(int a, int b, int c)
            {
                var norm = (e[b] - e[a]).Cross(e[c] - e[a]).Normalized();
                if (norm.Dot(((e[a] + e[b] + e[c]) / 3) - mitte) < 0) { norm = -norm; }
                Color F(int k) => (k & 2) == 0 ? fuss : ton;
                n.Dreieck(e[a], e[b], e[c], norm, WachtNetz.Farbig, F(a), F(b), F(c));
            }
            D(s[0], s[1], s[2]);
            D(s[0], s[2], s[3]);
        }
    }

    /// <summary>Haufen aus herabgefallenen Mauersteinen: gross an der Mauer, nach vorn kleiner; ragt hoechstens 0,45 m in den Raum.</summary>
    private static void Haufen(WachtNetz n, Random g, Vector3 fuss, Vector3 laengs, Vector3 vorn, int art)
    {
        for (var k = 0; k < 3; k++) { Stein(n, g, fuss + (laengs * ((k - 1) * 0.30f + (0.1f * g.NextSingle()))) + (vorn * (0.16f + (0.05f * g.NextSingle()))), new Vector3(0.17f, 0.11f, 0.13f) * (0.8f + (0.4f * g.NextSingle())), art); }
        Stein(n, g, fuss + (laengs * (0.2f * (g.NextSingle() - 0.5f))) + (vorn * 0.14f) + new Vector3(0, 0.17f, 0), new Vector3(0.15f, 0.09f, 0.11f), art);
        for (var k = 0; k < 8; k++)
        {
            var gr = 0.03f + (0.05f * g.NextSingle());
            Stein(n, g, fuss + (laengs * (1.3f * (g.NextSingle() - 0.5f))) + (vorn * (0.25f + (0.40f * g.NextSingle()))), new Vector3(gr, gr * 0.7f, gr * 0.85f), art);
        }
        if (art == 0) { Halme(n, g, fuss + (laengs * 0.45f) + (vorn * 0.2f), 7, 0.30f, art); }
    }

    private static void Saeulenfuss(WachtNetz n, Random g, Vector3 o, bool kaputt, int art)
    {
        var start = g.NextSingle() * MathF.Tau;
        for (var k = 0; k < (kaputt ? 14 : 5); k++)
        {
            var a = start + (k * 2.4f);
            var gr = kaputt && k < 5 ? 0.11f + (0.05f * g.NextSingle()) : 0.03f + (0.04f * g.NextSingle());
            Stein(n, g, o + (new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (0.60f + (0.20f * g.NextSingle()))), new Vector3(gr, gr * 0.75f, gr * 0.85f), art);
        }
        for (var k = 0; k < 3; k++)
        {
            var a = start + 1 + (k * 2.1f);
            var ort = o + (new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.58f);
            if (art == 1) { Pilze(n, g, ort); } else if (art == 0) { Halme(n, g, ort, 8, 0.34f, art); }
        }
    }

    /// <summary>Am Fuss der Mauer: Gras (Kloster), Pilze (Gruft), Schlacke (Glutschlund).</summary>
    private static void Saum(WachtNetz n, Random g, Vector3 eck, Vector3 laengs, Vector3 vorn, int art)
    {
        var zahl = art == 2 ? 5 : 4;
        for (var k = 0; k < zahl; k++)
        {
            var o = eck + (laengs * (0.15f + (1.7f * (k + g.NextSingle()) / zahl))) + (vorn * (0.07f + (0.16f * g.NextSingle())));
            if (art == 0) { Halme(n, g, o, 9, 0.22f + (0.26f * g.NextSingle()), art); }
            else if (art == 1) { Pilze(n, g, o); }
            else { var gr = 0.05f + (0.08f * g.NextSingle()); Stein(n, g, o, new Vector3(gr, gr * 1.1f, gr), art); }
        }
    }

    private static void Streuung(WachtNetz n, Random g, Vector3 o, int art)
    {
        for (var k = 0; k < 5; k++)
        {
            var gr = 0.028f + (0.035f * g.NextSingle());
            Stein(n, g, o + new Vector3(0.7f * (g.NextSingle() - 0.5f), 0, 0.7f * (g.NextSingle() - 0.5f)), new Vector3(gr, gr * 0.6f, gr * 0.85f), art);
        }
        if (art == 0) { Halme(n, g, o, 11, 0.21f, art); Halme(n, g, o + new Vector3(0.24f, 0, -0.12f), 7, 0.15f, art); }
    }

    /// <summary>Grasbueschel: gebogene Halme (je 3 Dreiecke), zur festen Spielkamera (von Suedosten oben) gedreht.</summary>
    private static void Halme(WachtNetz n, Random g, Vector3 o, int zahl, float hoch, int art)
    {
        var zur = new Vector3(1, 0, 1).Normalized();
        var quer = new Vector3(1, 0, -1).Normalized();
        for (var k = 0; k < zahl; k++)
        {
            var neig = (g.NextSingle() - 0.5f) * 1.3f;
            var fuss = o + (quer * (neig * 0.10f)) + (zur * (0.08f * (g.NextSingle() - 0.5f)));
            var h = hoch * (0.6f + (0.6f * g.NextSingle()));
            var hin = (quer * neig) + (zur * ((g.NextSingle() - 0.35f) * 0.5f));
            var (m, s) = (fuss + new Vector3(0, h * 0.6f, 0) + (hin * h * 0.35f), fuss + new Vector3(0, h * 0.92f, 0) + (hin * h * 0.95f));
            var breit = quer * (0.013f + (0.010f * g.NextSingle()));
            var trocken = g.NextSingle();
            var spitze = trocken < 0.3f ? L(0.68f, 0.60f, 0.32f) : L(0.36f + (0.14f * trocken), 0.56f, 0.24f);
            var (unten, mitte) = (Mal(spitze, 0.45f), Mal(spitze, 0.85f));
            // Licht wie ein liegendes Buendel: die Flaeche schaut nach oben zur Kamera
            var norm = (zur + (Vector3.Up * 0.65f) + (quer * neig * 0.4f)).Normalized();
            n.Viereck(fuss - breit, fuss + breit, m + (breit * 0.8f), m - (breit * 0.8f), norm, WachtNetz.Farbig, unten, unten, mitte, mitte);
            n.Dreieck(m - (breit * 0.8f), m + (breit * 0.8f), s, norm, WachtNetz.Farbig, mitte, mitte, spitze);
        }
    }

    /// <summary>Blasse Pilze der Gruft: Stiel (3 Seiten) und Hut (6 Seiten, zwei Ringe).</summary>
    private static void Pilze(WachtNetz n, Random g, Vector3 o)
    {
        for (var k = 0; k < 3; k++)
        {
            var f = o + new Vector3(0.14f * (g.NextSingle() - 0.5f), 0, 0.14f * (g.NextSingle() - 0.5f));
            var h = 0.05f + (0.09f * g.NextSingle());
            var r = 0.025f + (0.035f * g.NextSingle());
            var (hut, stiel) = (Mal(L(0.62f, 0.72f, 0.62f), 0.8f + (0.3f * g.NextSingle())), L(0.50f, 0.50f, 0.42f));
            Vector3 P(int i, int seiten, float rad, float y) => f + new Vector3(MathF.Cos(i * MathF.Tau / seiten) * rad, y, MathF.Sin(i * MathF.Tau / seiten) * rad);
            for (var i = 0; i < 3; i++)
            {
                var norm = P(i, 3, 1, 0) + P(i + 1, 3, 1, 0) - (2 * f);
                n.Viereck(P(i, 3, r * 0.3f, 0), P(i + 1, 3, r * 0.3f, 0), P(i + 1, 3, r * 0.25f, h), P(i, 3, r * 0.25f, h), norm.Normalized(), WachtNetz.Farbig, Mal(stiel, 0.3f), Mal(stiel, 0.3f), stiel, stiel);
            }
            for (var i = 0; i < 6; i++)
            {
                var seite = ((P(i, 6, 1, 0) + P(i + 1, 6, 1, 0) - (2 * f)).Normalized() + (Vector3.Up * 0.7f)).Normalized();
                n.Viereck(P(i, 6, r, h), P(i + 1, 6, r, h), P(i + 1, 6, r * 0.6f, h + (r * 0.55f)), P(i, 6, r * 0.6f, h + (r * 0.55f)), seite, WachtNetz.Farbig, Mal(hut, 0.55f), Mal(hut, 0.55f), hut, hut);
                n.Dreieck(P(i, 6, r * 0.6f, h + (r * 0.55f)), P(i + 1, 6, r * 0.6f, h + (r * 0.55f)), f + new Vector3(0, h + (r * 0.75f), 0), Vector3.Up, WachtNetz.Farbig, hut, hut, hut);
            }
        }
    }

    /// <summary>An der hohen Mauer herab: Efeu (Kloster), Wurzeln mit wenig Laub (Gruft), verbrannte Dornen, von Asche grau (Glutschlund).</summary>
    private static void Ranke(WachtNetz n, Random g, Vector3 eck, Vector3 laengs, Vector3 vorn, float hoch, int art)
    {
        var holz = art switch { 0 => L(0.24f, 0.18f, 0.11f), 1 => L(0.50f, 0.42f, 0.30f), _ => L(0.40f, 0.33f, 0.29f) };
        var straenge = art == 0 ? 6 : 7;
        var mitte = 0.55f + (0.9f * g.NextSingle());
        for (var s = 0; s < straenge; s++)
        {
            var u = Math.Clamp(mitte + ((s - ((straenge - 1) / 2f)) * 0.17f) + (0.08f * (g.NextSingle() - 0.5f)), 0.12f, 1.88f);
            var v = hoch - (0.12f * g.NextSingle());
            var lang = hoch * (art == 0 ? 0.35f + (0.55f * g.NextSingle()) : 0.25f + (0.45f * g.NextSingle()));
            var glieder = art == 0 ? 8 : 6;
            var dick = art switch { 0 => 0.010f, 1 => 0.034f, _ => 0.022f };
            Vector3 O(float a, float b, float t) => eck + (laengs * a) + (Vector3.Up * b) + (vorn * t);
            for (var k = 0; k < glieder; k++)
            {
                var (u1, v1) = (Math.Clamp(u + (0.16f * (g.NextSingle() - 0.5f)), 0.08f, 1.92f), v - (lang / glieder));
                var (d0, d1) = (dick * (1 - (0.8f * k / glieder)), dick * (1 - (0.8f * (k + 1) / glieder)));
                var ende = holz;
                n.Viereck(O(u - d0, v, 0.03f), O(u + d0, v, 0.03f), O(u1 + d1, v1, 0.03f), O(u1 - d1, v1, 0.03f), vorn, WachtNetz.Farbig, holz, holz, ende, ende);
                var blaetter = art switch { 0 => k < 2 ? 6 : 5 - (k / 3), _ => 0 };
                for (var b = 0; b < blaetter; b++)
                {
                    var t = g.NextSingle();
                    Blatt(n, g, O(Mathf.Lerp(u, u1, t) + (0.17f * (g.NextSingle() - 0.5f)), Mathf.Lerp(v, v1, t), 0.035f + (0.05f * g.NextSingle())), laengs, vorn, art);
                }
                if (art == 2)
                {
                    // Dorn
                    var seite = k % 2 == 0 ? 1 : -1;
                    n.Dreieck(O(u, v + 0.012f, 0.032f), O(u, v - 0.012f, 0.032f), O(u + (seite * 0.09f), v + 0.05f, 0.05f), vorn, WachtNetz.Farbig, holz, holz, holz);
                }
                (u, v) = (u1, v1);
            }
        }
    }

    /// <summary>Efeublatt: zwei gegeneinander geknickte Haelften (je 1 Dreieck) und eine breite Schulter (2 Dreiecke).</summary>
    private static void Blatt(WachtNetz n, Random g, Vector3 o, Vector3 laengs, Vector3 vorn, int art)
    {
        var gr = 0.055f + (0.045f * g.NextSingle());
        var w = (g.NextSingle() - 0.5f) * 1.6f;
        var ab = (Vector3.Down * MathF.Cos(w)) + (laengs * MathF.Sin(w));
        var quer = vorn.Cross(ab).Normalized();
        var ton = art == 0 ? L(0.16f + (0.14f * g.NextSingle()), 0.33f + (0.14f * g.NextSingle()), 0.13f) : L(0.22f, 0.32f, 0.24f);
        var rand = Mal(ton, 0.55f);
        var spitze = o + (ab * gr * 1.25f) + (vorn * gr * 0.25f);
        foreach (var s in new[] { 1f, -1f })
        {
            var schulter = o + (quer * (s * gr * 0.75f)) + (ab * gr * 0.25f) - (vorn * gr * 0.18f);
            var ecke = o + (quer * (s * gr * 0.35f)) - (ab * gr * 0.28f);
            var norm = (vorn + (quer * (s * 0.35f)) + (Vector3.Up * 0.45f)).Normalized();
            n.Dreieck(o, schulter, spitze, norm, WachtNetz.Farbig, ton, rand, ton);
            n.Dreieck(o, ecke, schulter, norm, WachtNetz.Farbig, ton, rand, rand);
        }
    }
}
