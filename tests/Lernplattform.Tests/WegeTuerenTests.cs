using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-627, Nicos Funde 04.12.2026 an Wegen und Tueren). Abnahmesaetze in eigenen Worten:
/// (1) jeder Weg endet buendig an seinem Ziel (Steg, Tuer), Luecke hoechstens 0,02;
/// (2) kein Weg hat eine Ausbuchtung oder ueberlappt sich selbst (zwei Flaechen eines Wegs auf gleicher Hoehe an derselben Stelle
///     flackern: Nicos Bild 2 und 3 am Moebelhaus), und er ist ueberall gleich breit;
/// (3) das gilt in jeder Jahreszeit. Gemessen an den gebauten Baendern der Szene (Stadt 1 aktiv, Spielstand mit allen Orten).
/// </summary>
public class WegeTuerenTests
{
    private const float Luecke = 0.02f;

    /// <summary>Ueberlappung zweier Stuecke eines Wegs, die als Rechenrest gilt (eine Innenkante, die in einem Bogen mit dem Radius der
    /// halben Breite auf einen Punkt faellt, ergibt bis 0,0002); die Ausbuchtung am Moebelhaus bis A 1.50.0 hatte weit mehr.</summary>
    private const float UeberlappungHoechstens = 0.001f;
    private const float Halb = StadtSzene.WegBreite / 2;

    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    private static readonly Lazy<StadtFassung> Aktiv = new(() => AktiveFassung.Laden(Lesen));

    private static Stadt NeueStadt() => Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));

    private static Spielstand AlleOrte()
    {
        var ablauf = new Spielablauf(SpielInhaltTests.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var stand = ablauf.Stand;
        stand.TageFertig = 200;
        stand.Firma = new PyObjekt { { "stufe", 5L }, { "name", "Probe" }, { "tag", 1L } };
        stand.Zweigstelle = new PyObjekt { { "stufe", 1L } };
        return stand;
    }

    private static StadtSzene Szene(Jahreszeit j = Jahreszeit.Sommer) => StadtSzene.Bauen(NeueStadt(), AlleOrte(), Grafik, jahreszeit: j);

    /// <summary>Die Baender der Wege (Breite = Wegbreite) mit linker und rechter Kante wie <see cref="Szene.Hinzu(Streifen)"/>.</summary>
    private static List<(Streifen S, List<Vector2> Links, List<Vector2> Rechts)> Wege(StadtSzene szene)
    {
        var liste = new List<(Streifen, List<Vector2>, List<Vector2>)>();
        foreach (var s in szene.Streifen.Where(s => MathF.Abs(s.Breite - StadtSzene.WegBreite) < 1e-5f && s.Punkte.Count >= 2))
        {
            var n = Kurve.Normalen(s.Punkte);
            var links = new List<Vector2>();
            var rechts = new List<Vector2>();
            for (var i = 0; i < s.Punkte.Count; i++)
            {
                var q = n[i].Quer * (Halb * n[i].Faktor);
                links.Add(s.Punkte[i] + q);
                rechts.Add(s.Punkte[i] - q);
            }
            liste.Add((s, links, rechts));
        }
        return liste;
    }

    /// <summary>Stellen, an denen ein Weg sich selbst ueberlappt (Flaeche ueber <see cref="UeberlappungHoechstens"/>), eine Ausbuchtung hat oder schmaler wird als die Wegbreite.</summary>
    public static List<string> Funde(StadtSzene szene)
    {
        var funde = new List<string>();
        foreach (var (s, links, rechts) in Wege(szene))
        {
            var vier = new List<Vector2[]>();
            for (var i = 0; i + 1 < s.Punkte.Count; i++)
            {
                vier.Add([rechts[i], rechts[i + 1], links[i + 1], links[i]]);
            }
            for (var i = 0; i < vier.Count; i++)
            {
                for (var j = i + 2; j < vier.Count; j++)
                {
                    var f = Ueberlappung(vier[i], vier[j]);
                    if (f > UeberlappungHoechstens)
                    {
                        funde.Add($"Weg bei ({s.Punkte[i].X:F2}, {s.Punkte[i].Y:F2}): Stueck {i} und {j} ueberlappen {f:F4}");
                    }
                }
            }
            // keine Ausbuchtung: zwei Boegen in entgegengesetzter Richtung (je ab 60 Grad) folgen nie naeher als eine Wegbreite
            // aufeinander (Versatz mit zwei engen Boegen, Nicos Bild 3 am Moebelhaus)
            var boegen = new List<(float Winkel, float Von, float Bis)>();
            var weg = 0f;
            for (var i = 1; i + 1 < s.Punkte.Count; i++)
            {
                weg += Vector2.Distance(s.Punkte[i - 1], s.Punkte[i]);
                var (r, a) = (Vector2.Normalize(s.Punkte[i] - s.Punkte[i - 1]), Vector2.Normalize(s.Punkte[i + 1] - s.Punkte[i]));
                var w = MathF.Atan2(Kreuz(r, a), Vector2.Dot(r, a)) * 180 / MathF.PI;
                if (MathF.Abs(w) < 0.01f)
                {
                    continue;
                }
                if (boegen.Count > 0 && MathF.Sign(boegen[^1].Winkel) == MathF.Sign(w) && weg - boegen[^1].Bis < 0.05f)
                {
                    boegen[^1] = (boegen[^1].Winkel + w, boegen[^1].Von, weg);
                }
                else
                {
                    boegen.Add((w, weg, weg));
                }
            }
            for (var k = 0; k + 1 < boegen.Count; k++)
            {
                var (b1, b2) = (boegen[k], boegen[k + 1]);
                if (MathF.Sign(b1.Winkel) != MathF.Sign(b2.Winkel) && MathF.Abs(b1.Winkel) >= 60 && MathF.Abs(b2.Winkel) >= 60 && b2.Von - b1.Bis < StadtSzene.WegBreite)
                {
                    funde.Add($"Weg bei ({s.Punkte[0].X:F2}, {s.Punkte[0].Y:F2}): Ausbuchtung (Boegen {b1.Winkel:F0} und {b2.Winkel:F0} Grad, {b2.Von - b1.Bis:F2} auseinander)");
                }
            }
            // gleich breit: jede Kante hat ueberall mindestens die halbe Wegbreite Abstand zur Mittellinie
            foreach (var e in links.Concat(rechts))
            {
                var d = Kurve.Abstand(e, s.Punkte);
                if (d < Halb - Luecke)
                {
                    funde.Add($"Weg bei ({e.X:F2}, {e.Y:F2}): Kante nur {d:F3} von der Mitte");
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Stellen, an denen zwei verschiedene Wege auf fast gleicher Hoehe (Abstand unter <see cref="StadtSzene.Hoehe"/>-Schicht 0,012)
    /// uebereinander liegen: dort kaempfen zwei Flaechen im Tiefenpuffer um dasselbe Bildpixel (Flackern, Nicos Bild 2).
    /// </summary>
    public static List<string> Doppelt(StadtSzene szene)
    {
        var funde = new List<string>();
        var wege = Wege(szene);
        var vier = wege.Select(w => Enumerable.Range(0, w.S.Punkte.Count - 1).Select(i => (
            Q: new[] { w.Rechts[i], w.Rechts[i + 1], w.Links[i + 1], w.Links[i] },
            H0: w.S.Hoehen?[i] ?? w.S.Oben, H1: w.S.Hoehen?[i + 1] ?? w.S.Oben)).ToList()).ToList();
        for (var a = 0; a < vier.Count; a++)
        {
            for (var b = a + 1; b < vier.Count; b++)
            {
                var flaeche = 0f;
                var mitte = Vector2.Zero;
                foreach (var x in vier[a])
                {
                    foreach (var y in vier[b])
                    {
                        if (MathF.Abs(((x.H0 + x.H1) / 2) - ((y.H0 + y.H1) / 2)) >= 0.012f)
                        {
                            continue;
                        }
                        var f = Ueberlappung(x.Q, y.Q);
                        if (f > 0)
                        {
                            flaeche += f;
                            mitte = x.Q[0];
                        }
                    }
                }
                if (flaeche > UeberlappungHoechstens)
                {
                    funde.Add($"Wege {a} und {b} bei ({mitte.X:F2}, {mitte.Y:F2}): {flaeche:F4} uebereinander");
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Stellen, an denen ein Weg weniger als eine Schicht (0,012) ueber dem Boden oder ueber einem Park liegt, den er ueberdeckt
    /// (<paramref name="tuerHoehe"/> = Hoehe an der Tuer; die Gegenprobe rechnet mit der Hoehe bis A 1.50.0).
    /// </summary>
    public static List<string> ZuNahAmBoden(StadtSzene szene, float tuerHoehe)
    {
        var funde = new List<string>();
        var parks = szene.Teile.Where(t => t.Farbe == Netz.Farbe("#7FB069") && MathF.Abs(t.Y2 - StadtSzene.Hoehe.Park) < 1e-5f)
            .Select(t => new[] { new Vector2(t.X1, t.Z1), new Vector2(t.X2, t.Z1), new Vector2(t.X2, t.Z2), new Vector2(t.X1, t.Z2) }).ToList();
        foreach (var (s, links, rechts) in Wege(szene))
        {
            for (var i = 0; i + 1 < s.Punkte.Count; i++)
            {
                // Hoehe wie gezeichnet, an der Tuer mit tuerHoehe statt Hoehe.WegTuer
                float H(int k) => s.Hoehen is { } h && MathF.Abs(h[k] - StadtSzene.Hoehe.WegTuer) < 1e-6f ? tuerHoehe : s.Hoehen?[k] ?? s.Oben;
                var tief = MathF.Min(H(i), H(i + 1));
                if (tief - StadtSzene.Hoehe.Boden < StadtSzene.Hoehe.Schicht - 1e-5f)
                {
                    funde.Add($"Weg bei ({s.Punkte[i].X:F2}, {s.Punkte[i].Y:F2}): {tief - StadtSzene.Hoehe.Boden:F3} ueber dem Boden");
                }
                var q = new[] { rechts[i], rechts[i + 1], links[i + 1], links[i] };
                if (parks.Any(p => Ueberlappung(q, p) > UeberlappungHoechstens) && MathF.Abs(tief - StadtSzene.Hoehe.Park) < StadtSzene.Hoehe.Schicht - 1e-5f)
                {
                    funde.Add($"Weg bei ({s.Punkte[i].X:F2}, {s.Punkte[i].Y:F2}): {tief:F3} ueber einem Park");
                }
            }
        }
        return funde;
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void WegAnDerTuer_FlackertNicht(Jahreszeit j)
    {
        var szene = Szene(j);
        Assert.Contains(Wege(szene), w => w.S.Hoehen is not null);
        Assert.Empty(ZuNahAmBoden(szene, StadtSzene.Hoehe.WegTuer));
    }

    /// <summary>Gegenprobe: mit der Hoehe an der Tuer bis A 1.50.0 (0,004) findet die Messung jeden Weg an einer Tuer zu nah am Boden.</summary>
    [Fact]
    public void Gegenprobe_TuerHoeheWieBisher_ZuNahAmBoden()
    {
        var funde = ZuNahAmBoden(Szene(Jahreszeit.Winter), 0.004f);
        Assert.True(funde.Count >= 14, $"nur {funde.Count} Funde");
    }

    [Fact]
    public void ZweiWege_LiegenNieAufGleicherHoeheUebereinander()
    {
        var funde = Doppelt(Szene());
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_WEGFUNDE") is { Length: > 0 } datei)
        {
            File.WriteAllLines(datei + ".doppelt", funde);
        }
        Assert.Empty(funde);
    }

    /// <summary>Luecken zwischen einem Fussweg und dem Steg, an dem er endet (Punkte der Landkante des Stegs ausserhalb des Wegs).</summary>
    public static List<string> StegLuecken(StadtSzene szene, out int stegEnden)
    {
        var funde = new List<string>();
        stegEnden = 0;
        var wege = Wege(szene);
        foreach (var steg in szene.Stege)
        {
            foreach (var ende in (Vector2[])[steg.Enden.A, steg.Enden.B])
            {
                var raus = Vector2.Normalize(ende - new Vector2(steg.X, steg.Z));
                var quer = new Vector2(-raus.Y, raus.X);
                var nah = wege.Where(w => w.S.Punkte.Any(p => Vector2.Distance(p, ende) <= Fusswege.StegNaehe + Halb)).ToList();
                if (nah.Count == 0)
                {
                    continue;
                }
                stegEnden++;
                for (var k = 0; k <= 10; k++)
                {
                    // Landkante des Stegs, so breit wie der schmalere von Steg und Weg
                    var b = MathF.Min(steg.T, StadtSzene.WegBreite) / 2;
                    var p = ende + (quer * (-b + (2 * b * k / 10f)));
                    var d = nah.Min(w => AbstandZumBand(p, w.Links, w.Rechts));
                    if (d > Luecke)
                    {
                        funde.Add($"Steg ({steg.X}, {steg.Z}): Kante bei ({p.X:F2}, {p.Y:F2}) {d:F3} neben dem Weg");
                    }
                }
            }
        }
        return funde;
    }

    [Theory]
    [InlineData(Jahreszeit.Fruehling)]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Herbst)]
    [InlineData(Jahreszeit.Winter)]
    public void KeinWegUeberlapptSich_UeberallGleichBreit(Jahreszeit j)
    {
        var szene = Szene(j);
        Assert.True(Wege(szene).Count >= 15, $"nur {Wege(szene).Count} Wege");
        var funde = Funde(szene);
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_WEGFUNDE") is { Length: > 0 } datei)
        {
            File.WriteAllLines(datei, funde);
        }
        Assert.Empty(funde);
    }

    [Fact]
    public void WegZumSteg_SchliesstBuendigAn()
    {
        var funde = StegLuecken(Szene(), out var enden);
        Assert.True(enden >= 1, "kein Steg mit Weg in Stadt 1");
        Assert.Empty(funde);
    }

    /// <summary>Gegenprobe: mit dem Versatz wie bis A 1.50.0 findet die Messung die Ausbuchtung am Moebelhaus (17,2 / 8,59).</summary>
    [Fact]
    public void Gegenprobe_VersatzWieBisher_Ueberlappt()
    {
        StadtTuerweg.VersatzAltFuerTests = true;
        // A 1.51.0 (P12-645): Anschluss an die Tuer wie bis P12-640 (der glatte Bogen ersetzt sonst das Stueck mit dem Versatz)
        StadtSzene.WegGlattAltFuerTests = true;
        try
        {
            var funde = Funde(Szene());
            if (Environment.GetEnvironmentVariable("LERNPLATTFORM_WEGFUNDE") is { Length: > 0 } datei)
            {
                File.WriteAllLines(datei + ".alt", funde);
            }
            Assert.Contains(funde, f => f.Contains("Ausbuchtung", StringComparison.Ordinal));
        }
        finally
        {
            StadtSzene.WegGlattAltFuerTests = false;
            StadtTuerweg.VersatzAltFuerTests = false;
        }
    }

    /// <summary>Gegenprobe: mit den Fusswegen wie bis A 1.50.0 findet die Messung die Luecke am Steg.</summary>
    [Fact]
    public void Gegenprobe_StegWieBisher_Luecke()
    {
        Fusswege.GezeichnetAltFuerTests = true;
        try
        {
            Assert.NotEmpty(StegLuecken(Szene(), out _));
        }
        finally
        {
            Fusswege.GezeichnetAltFuerTests = false;
        }
    }

    [Fact]
    public void VersatzGlaetten_MachtAusDemVersatzEinSchraegesStueck()
    {
        // Moebelhaus (Fassung 3): Stueck an der Tuer bleibt gerade, die Ecke am langen Stueck rueckt um den Versatz (0,5) weiter
        var (p, r) = StadtTuerweg.VersatzGlaetten([new(17.2f, 8.59f), new(16.7f, 8.59f), new(16.7f, 9.09f), new(14.5f, 9.09f)], [0, 0.5f, 0.5f, 0], StadtSzene.WegBreite);
        Gleich([new(17.2f, 8.59f), new(16.7f, 8.59f), new(16.2f, 9.09f), new(14.5f, 9.09f)], p);
        Assert.Equal([0, 0.5f, 0.5f, 0], r);
        // langes Stueck vorn: die Ecke davor rueckt zurueck
        Gleich([new(0, 0), new(0.6f, 0), new(1, 0.4f), new(1.5f, 0.4f)], StadtTuerweg.VersatzGlaetten([new(0, 0), new(1, 0), new(1, 0.4f), new(1.5f, 0.4f)], [0, 1, 1, 0], 0.5f).Punkte);
        // kein Platz: eine Ecke in der Mitte des Versatzes
        Gleich([new(0, 0), new(0.5f, 0.2f), new(0.9f, 0.4f)], StadtTuerweg.VersatzGlaetten([new(0, 0), new(0.5f, 0), new(0.5f, 0.4f), new(0.9f, 0.4f)], [0, 1, 1, 0], 0.5f).Punkte);
        // gleiche Richtung (U-Form) und lange Zwischenstuecke bleiben
        Assert.Equal(4, StadtTuerweg.VersatzGlaetten([new(0, 0), new(1, 0), new(1, 0.4f), new(0, 0.4f)], [0, 1, 1, 0], 0.5f).Punkte.Count);
        Gleich([new(0, 0), new(1, 0), new(1, 0.6f), new(2, 0.6f)], StadtTuerweg.VersatzGlaetten([new(0, 0), new(1, 0), new(1, 0.6f), new(2, 0.6f)], [0, 1, 1, 0], 0.5f).Punkte);
    }

    private static void Gleich(Vector2[] soll, List<Vector2> ist)
    {
        Assert.Equal(soll.Length, ist.Count);
        Assert.All(soll.Zip(ist), z => Assert.True(Vector2.Distance(z.First, z.Second) < 1e-4f, $"{z.Second} statt {z.First}"));
    }

    /// <summary>Abstand eines Punkts zum Band (0 = auf dem Band), aus den Vierecken zwischen linker und rechter Kante.</summary>
    private static float AbstandZumBand(Vector2 p, List<Vector2> links, List<Vector2> rechts)
    {
        var best = float.MaxValue;
        for (var i = 0; i + 1 < links.Count; i++)
        {
            var h = GegenUhr(Huelle([rechts[i], rechts[i + 1], links[i + 1], links[i]]));
            if (h.Count < 3)
            {
                continue;
            }
            var innen = true;
            var d = float.MaxValue;
            for (var k = 0; k < h.Count; k++)
            {
                var (a, b) = (h[k], h[(k + 1) % h.Count]);
                innen &= Kreuz(b - a, p - a) >= -1e-7f;
                d = MathF.Min(d, Kurve.AbstandStrecke(p, a, b));
            }
            best = MathF.Min(best, innen ? 0 : d);
        }
        return best;
    }

    /// <summary>Ueberlappende Flaeche zweier Vierecke (Sutherland-Hodgman; ein nicht konvexes Viereck zaehlt mit seiner Huelle).</summary>
    private static float Ueberlappung(Vector2[] a, Vector2[] b)
    {
        var minA = new Vector2(a.Min(p => p.X), a.Min(p => p.Y));
        var maxA = new Vector2(a.Max(p => p.X), a.Max(p => p.Y));
        var minB = new Vector2(b.Min(p => p.X), b.Min(p => p.Y));
        var maxB = new Vector2(b.Max(p => p.X), b.Max(p => p.Y));
        if (maxA.X < minB.X || maxB.X < minA.X || maxA.Y < minB.Y || maxB.Y < minA.Y)
        {
            return 0;
        }
        var ergebnis = GegenUhr(Huelle(a));
        var schnitt = GegenUhr(Huelle(b));
        for (var i = 0; i < schnitt.Count && ergebnis.Count > 0; i++)
        {
            var (p, q) = (schnitt[i], schnitt[(i + 1) % schnitt.Count]);
            var ein = ergebnis;
            ergebnis = [];
            for (var k = 0; k < ein.Count; k++)
            {
                var (c, d) = (ein[k], ein[(k + 1) % ein.Count]);
                var cin = Kreuz(q - p, c - p) >= 0;
                var din = Kreuz(q - p, d - p) >= 0;
                if (cin)
                {
                    ergebnis.Add(c);
                }
                if (cin != din)
                {
                    var t = Kreuz(q - p, p - c) / Kreuz(q - p, d - c);
                    ergebnis.Add(c + ((d - c) * t));
                }
            }
        }
        return MathF.Abs(Flaeche(ergebnis));
    }

    private static float Kreuz(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    private static float Flaeche(List<Vector2> p)
    {
        var s = 0f;
        for (var i = 0; i < p.Count; i++)
        {
            s += Kreuz(p[i], p[(i + 1) % p.Count]);
        }
        return s / 2;
    }

    private static List<Vector2> GegenUhr(List<Vector2> p) => Flaeche(p) < 0 ? [.. Enumerable.Reverse(p)] : p;

    private static List<Vector2> Huelle(Vector2[] punkte)
    {
        var p = punkte.Distinct().OrderBy(q => q.X).ThenBy(q => q.Y).ToList();
        if (p.Count < 3)
        {
            return p;
        }
        var h = new List<Vector2>();
        foreach (var durchgang in (int[])[0, 1])
        {
            var start = h.Count;
            foreach (var q in durchgang == 0 ? p : Enumerable.Reverse(p))
            {
                while (h.Count >= start + 2 && Kreuz(h[^1] - h[^2], q - h[^2]) <= 0)
                {
                    h.RemoveAt(h.Count - 1);
                }
                h.Add(q);
            }
            h.RemoveAt(h.Count - 1);
        }
        return h;
    }
}
