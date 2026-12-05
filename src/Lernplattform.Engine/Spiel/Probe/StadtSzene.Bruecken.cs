using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.51.0 (Welle G5c, Weisungen P12-597 3b, P12-606 Punkt 1, P12-609, P12-619 Punkt 3; Entwurf Meldungen P12-365/P12-366,
/// Bild V2b): wo eine Strasse ueber eine Senke des Gelaendes laeuft, setzt das Programm von selbst eine Bruecke. Die Strasse
/// bleibt auf ihrer Hoehe; darunter eine duenne Betonplatte, aussen ein offenes Gelaender (Pfosten, Handlauf, Mittelholm,
/// dazwischen frei) und darunter EIN runder, glatter Bogen ueber dem Wasser (V2b: Kreisabschnitt mit weichen Normalen, Beton
/// als Textur, geschlossene Stirnwaende bis unter die Platte). Die Figur geht ueber die Bruecke (<see cref="Gelaende.Decks"/>).
/// Ohne Senke entsteht nichts (Stadt 1 bitgleich).
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>Beton der Bruecke (Platte, Bogen, Stirnwaende).</summary>
    public static readonly Vector3 BrueckeBeton = Netz.Farbe("#A9A49A");

    /// <summary>Gelaender der Bruecke (Pfosten, Handlauf, Mittelholm).</summary>
    public static readonly Vector3 BrueckeGelaender = Netz.Farbe("#5E6066");

    /// <summary>Unterkante der Platte (Oberkante = Gehweg).</summary>
    public const float BrueckePlatteUnten = -0.07f;

    /// <summary>Teilstuecke des Bogens (genug fuer eine runde Silhouette, Weisung P12-606: so wenige wie noetig).</summary>
    public const int BogenStuecke = 20;

    /// <summary>Ein Viereck des Bogens mit Normale je Ecke (weiche Schattierung) und Mitte im Grundriss (fuer die Kacheln).</summary>
    public sealed record BogenViereck(Vector3 A, Vector3 B, Vector3 C, Vector3 D, Vector3 NA, Vector3 NB, Vector3 NC, Vector3 ND, Vector2 Mitte);

    /// <summary>Die Vierecke aller Bruecken-Boegen der Szene (leer ohne Senke).</summary>
    public IReadOnlyList<BogenViereck> Boegen { get; private init; } = [];

    /// <summary>Zahl der Bodenquader am Anfang von <see cref="Teile"/> (2; mit Senke mehr: der Boden hat dort ein Loch).</summary>
    public int BodenTeile { get; private init; } = 2;

    /// <summary>So weit reicht der Boden der Stadt unter das Gelaende einer Senke (keine Fuge am Rand).</summary>
    public const float LochUeberlappung = 0.05f;

    /// <summary>
    /// Boden der Stadt mit einem Loch ueber dem Rechteck der Senken: die zwei Bodenquader werden zu je vier Stuecken um das
    /// Rechteck (das Netz des Gelaendes deckt es ganz). Ohne Senke bleibt alles wie vorher.
    /// </summary>
    private static int BodenMitLoch(Gelaende? gelaende, List<Teil> teile)
    {
        if (gelaende?.Senke is not { } loch)
        {
            return 2;
        }
        // der Boden reicht 0,05 unter das Gelaende der Senke: das Gelaende liegt Gelaende.Ueber hoeher, ohne Ueberlappung bliebe
        // am Rand eine Fuge (dunkle Linie, selbst gefunden an den Bildern der Senke in Stadt 1)
        loch = (loch.X1 + LochUeberlappung, loch.Z1 + LochUeberlappung, loch.X2 - LochUeberlappung, loch.Z2 - LochUeberlappung);
        var zusatz = new List<Teil>();
        for (var b = 0; b < 2; b++)
        {
            var t = teile[b];
            teile[b] = t with { X2 = loch.X1 };
            zusatz.AddRange([t with { X1 = loch.X2 }, t with { X1 = loch.X1, X2 = loch.X2, Z2 = loch.Z1 }, t with { X1 = loch.X1, X2 = loch.X2, Z1 = loch.Z2 }]);
        }
        teile.InsertRange(2, zusatz);
        return 2 + zusatz.Count;
    }

    /// <summary>
    /// Bruecken aller Strassen (Mittellinie, halbe Breite mit Gehweg) ueber den Senken: je Abschnitt, in dem das Gelaende unter
    /// der Mittellinie tiefer als 0,02 liegt, eine Bruecke von zwei Proben davor bis eine danach (gerade Sehne).
    /// </summary>
    private static List<BogenViereck> BrueckenBauen(Gelaende? g, IEnumerable<(List<Vector2> Linie, float Halb)> strassen, List<Teil> teile, List<Streifen> streifen)
    {
        var boegen = new List<BogenViereck>();
        if (g?.Senke is null)
        {
            return boegen;
        }
        foreach (var (linie, halb) in strassen)
        {
            var pts = new List<Vector2>();
            for (var k = 0; k + 1 < linie.Count; k++)
            {
                var n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(linie[k], linie[k + 1]) / 0.25f));
                for (var i = k == 0 ? 0 : 1; i <= n; i++)
                {
                    pts.Add(Vector2.Lerp(linie[k], linie[k + 1], i / (float)n));
                }
            }
            var i0 = -1;
            for (var i = 0; i <= pts.Count; i++)
            {
                var tief = i < pts.Count && g.Hoehe(pts[i].X, pts[i].Y) < -0.02f;
                if (tief && i0 < 0)
                {
                    i0 = i;
                }
                else if (!tief && i0 >= 0)
                {
                    var pa = pts[Math.Max(0, i0 - 2)];
                    var pb = pts[Math.Min(pts.Count - 1, i + 1)];
                    if (Vector2.Distance(pa, pb) > 0.05f)
                    {
                        EineBruecke(g, pa, pb, halb, teile, streifen, boegen);
                    }
                    i0 = -1;
                }
            }
        }
        return boegen;
    }

    private static void EineBruecke(Gelaende g, Vector2 pa, Vector2 pb, float halb, List<Teil> teile, List<Streifen> streifen, List<BogenViereck> boegen)
    {
        var laenge = Vector2.Distance(pa, pb);
        var r = Vector2.Normalize(pb - pa);
        var q = new Vector2(-r.Y, r.X);
        // Platte: duenn, unter Strasse und Gehweg, etwas breiter fuer das Gelaender
        streifen.Add(new Streifen([pa, pb], (2 * halb) + 0.16f, BrueckePlatteUnten, Hoehe.Gehweg - 0.004f, BrueckeBeton));
        foreach (var seite in (ReadOnlySpan<float>)[-1f, 1f])
        {
            // offenes Gelaender ganz aussen: Pfosten (Abstand hoechstens 0,4), Handlauf und Mittelholm, dazwischen frei
            var v = q * (seite * (halb + 0.06f));
            var schritte = Math.Max(1, (int)MathF.Round(laenge / 0.4f));
            for (var k = 0; k <= schritte; k++)
            {
                var c = pa + (r * (laenge * k / schritte)) + v;
                teile.Add(Quader(c.X - 0.022f, Hoehe.Gehweg, c.Y - 0.022f, c.X + 0.022f, Hoehe.Gehweg + 0.19f, c.Y + 0.022f, BrueckeGelaender));
            }
            streifen.Add(new Streifen([pa + v, pb + v], 0.05f, Hoehe.Gehweg + 0.165f, Hoehe.Gehweg + 0.2f, BrueckeGelaender));
            streifen.Add(new Streifen([pa + v, pb + v], 0.03f, Hoehe.Gehweg + 0.075f, Hoehe.Gehweg + 0.095f, BrueckeGelaender));
        }
        Bogen(g, pa, r, q, halb, laenge, boegen);
        g.Decks.Add((pa, pb, halb));
    }

    /// <summary>V2b: ein runder Bogen (Kreisabschnitt) ueber die ganze Breite nur ueber dem Wasser, dazu die Stirnwaende.</summary>
    private static void Bogen(Gelaende g, Vector2 pa, Vector2 r, Vector2 q, float halb, float laenge, List<BogenViereck> boegen)
    {
        const int seitlich = 6;
        const float yd = BrueckePlatteUnten;
        var w = halb + 0.06f;
        var r3 = new Vector3(r.X, 0, r.Y);
        var q3 = new Vector3(q.X, 0, q.Y);
        float Boden(float t)
        {
            var p = pa + (r * (laenge * t));
            return g.Hoehe(p.X, p.Y);
        }
        float ta = -1, tb = -1;
        for (var k = 0; k <= 400; k++)
        {
            var t = k / 400f;
            if (Boden(t) < Gelaende.Wasserspiegel + 0.02f)
            {
                ta = ta < 0 ? t : ta;
                tb = t;
            }
        }
        if (ta < 0)
        {
            // kein Wasser unter der Bruecke (flache Senke): nur Platte und Gelaender
            return;
        }
        ta = MathF.Max(0.02f, ta - 0.01f);
        tb = MathF.Min(0.98f, tb + 0.01f);
        var spann = (tb - ta) * laenge;
        var ys = Gelaende.Wasserspiegel - 0.02f;
        var yk = yd - 0.05f;
        var hoch = yk - ys;
        var radius = ((spann * spann / 4) + (hoch * hoch)) / (2 * hoch);
        var mitteS = (ta + tb) / 2 * laenge;
        var ym = yk - radius;
        float Y(float t)
        {
            var x = (t * laenge) - mitteS;
            return ym + MathF.Sqrt(MathF.Max(0, (radius * radius) - (x * x)));
        }
        Vector3 Innen(float t)
        {
            var x = (t * laenge) - mitteS;
            return Vector3.Normalize((r3 * -x) + (Vector3.UnitY * (ym - Y(t))));
        }
        Vector3 P(float t, float quer, float y)
        {
            var p = pa + (r * (laenge * t)) + (q * quer);
            return new Vector3(p.X, y, p.Y);
        }
        var mitte = pa + (r * (laenge / 2));
        // Laibung (Unterseite des Bogens) ueber die ganze Breite
        for (var k = 0; k < BogenStuecke; k++)
        {
            float t0 = ta + ((tb - ta) * k / BogenStuecke), t1 = ta + ((tb - ta) * (k + 1) / BogenStuecke);
            boegen.Add(new BogenViereck(P(t0, -w, Y(t0)), P(t0, w, Y(t0)), P(t1, w, Y(t1)), P(t1, -w, Y(t1)), Innen(t0), Innen(t0), Innen(t1), Innen(t1),
                pa + (r * (laenge * (t0 + t1) / 2))));
        }
        // Stirnwaende beider Seiten: ueber dem Bogen bis unter die Platte, an den Ufern bis zum Boden (Widerlager)
        var stuecke = new List<(float T0, float T1, float U0, float U1)>();
        for (var k = 0; k < seitlich; k++)
        {
            float t0 = ta * k / seitlich, t1 = ta * (k + 1) / seitlich;
            stuecke.Add((t0, t1, MathF.Max(ys, Boden(t0)) - 0.03f, MathF.Max(ys, Boden(t1)) - 0.03f));
        }
        for (var k = 0; k < BogenStuecke; k++)
        {
            float t0 = ta + ((tb - ta) * k / BogenStuecke), t1 = ta + ((tb - ta) * (k + 1) / BogenStuecke);
            stuecke.Add((t0, t1, Y(t0), Y(t1)));
        }
        for (var k = 0; k < seitlich; k++)
        {
            float t0 = tb + ((1 - tb) * k / seitlich), t1 = tb + ((1 - tb) * (k + 1) / seitlich);
            stuecke.Add((t0, t1, MathF.Max(ys, Boden(t0)) - 0.03f, MathF.Max(ys, Boden(t1)) - 0.03f));
        }
        foreach (var (t0, t1, u0, u1) in stuecke)
        {
            if (MathF.Min(u0, u1) >= yd - 0.001f)
            {
                continue;
            }
            var n = q3;
            boegen.Add(new BogenViereck(P(t0, w, MathF.Min(u0, yd)), P(t0, w, yd), P(t1, w, yd), P(t1, w, MathF.Min(u1, yd)), n, n, n, n, mitte));
            n = -q3;
            boegen.Add(new BogenViereck(P(t0, -w, MathF.Min(u0, yd)), P(t1, -w, MathF.Min(u1, yd)), P(t1, -w, yd), P(t0, -w, yd), n, n, n, n, mitte));
        }
    }

    /// <summary>Die Boegen ins Netz (Beton als Textur, ohne Texturen nur die Farbe; keine Faerbung der Jahreszeit).</summary>
    private void BoegenHinzu(Netz netz, Auswahl? auswahl)
    {
        if (Boegen.Count == 0)
        {
            return;
        }
        var farbe = TexturenAus.Value ? BrueckeBeton : BrueckeBeton + new Vector3(0, Texturen.Marke(Texturen.Schicht("ph_concrete_wall_008")), 0);
        var alt = netz.Faerbung;
        netz.Faerbung = null;
        foreach (var v in Boegen)
        {
            if (Nimmt(auswahl, new Bodenflaeche([v.Mitte, v.Mitte + new Vector2(0.01f, 0), v.Mitte + new Vector2(0, 0.01f)], 0f, BrueckeBeton)))
            {
                netz.HinzuGitter([v.A, v.B, v.C, v.D], [v.NA, v.NB, v.NC, v.ND], farbe, [0, 1, 2, 0, 2, 3]);
            }
        }
        netz.Faerbung = alt;
    }
}
