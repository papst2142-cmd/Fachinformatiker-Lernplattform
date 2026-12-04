using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-594, Entwurf P12-364 a): gebackenes Licht am Boden. Abnahmesatz: jedes Haus wirft am Tag
/// einen weichen Schatten weg von der Sonne auf den Boden, am Hausfuss liegt ein leichter dunkler Saum, weit weg von Haeusern
/// bleibt der Boden unveraendert; innen kein Licht (Shader nur draussen); die Rechnung ist fest (gleiche Stadt = gleiche Karte).
/// </summary>
public class LichtkarteTests
{
    private static Stadt NeueStadt() => new(SpielInhaltTests.Inhalt, SpielStadtTests.Daten.Value);

    private static readonly Lazy<(StadtSzene Szene, Lichtkarte Karte, double Ms)> Stadt1 = new(() =>
    {
        var sz = StadtSzene.Bauen(NeueStadt(), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value);
        var uhr = Stopwatch.StartNew();
        var k = Lichtkarte.Rechnen(sz)!;
        return (sz, k, uhr.Elapsed.TotalMilliseconds);
    });

    /// <summary>Punkt ausserhalb des Kastens eines Hauses: von der Mitte in Richtung <paramref name="r"/> bis zum Rand plus <paramref name="weiter"/>.</summary>
    private static Vector2 Aussen(StadtHaus h, Vector2 r, float weiter)
    {
        var c = new Vector2((h.Min.X + h.Max.X) / 2, (h.Min.Z + h.Max.Z) / 2);
        var halb = new Vector2((h.Max.X - h.Min.X) / 2, (h.Max.Z - h.Min.Z) / 2);
        var t = MathF.Min(halb.X / MathF.Max(1e-6f, MathF.Abs(r.X)), halb.Y / MathF.Max(1e-6f, MathF.Abs(r.Y)));
        return c + (r * (t + weiter));
    }

    [Fact]
    public void Schatten_WegVonDerSonne_UndSaumAmFuss()
    {
        var (sz, k, ms) = Stadt1.Value;
        var sonne = Vector2.Normalize(new Vector2(Lichtkarte.Sonne.X, Lichtkarte.Sonne.Z));
        int schattenHinten = 0, saum = 0, n = 0;
        var ohneSaum = new List<string>();
        foreach (var h in sz.Haeuser)
        {
            n++;
            var hinten = Aussen(h, -sonne, 0.15f);
            if (k.SchattenAn(hinten.X, hinten.Y) < 200)
            {
                schattenHinten++;
            }
            // Saum: auf dem Strahl von der Mitte nach aussen (bis 0,3 hinter den Kasten) liegt ein dunkler Saum am Fuss
            var c = new Vector2((h.Min.X + h.Max.X) / 2, (h.Min.Z + h.Max.Z) / 2);
            var ende = Aussen(h, -sonne, 0.3f);
            var schritte = (int)(Vector2.Distance(c, ende) / 0.02f);
            if (Enumerable.Range(0, schritte + 1).Select(i => Vector2.Lerp(c, ende, i / (float)schritte)).Any(p => k.SaumAn(p.X, p.Y) < 230))
            {
                saum++;
            }
            else
            {
                ohneSaum.Add(h.Id + " min " + Enumerable.Range(0, schritte + 1).Select(i => Vector2.Lerp(c, ende, i / (float)schritte)).Min(p => k.SaumAn(p.X, p.Y)) + " kasten " + h.Min + h.Max);
            }
        }
        Assert.True(n >= 5, "Haeuser: " + n);
        // jedes Haus wirft Schatten weg von der Sonne und hat einen Saum am Fuss
        Assert.True(schattenHinten == n, $"Schatten hinter {schattenHinten} von {n} Haeusern (Rechnung {ms:F0} ms)");
        Assert.True(saum == n, $"Saum an {saum} von {n} Haeusern: " + string.Join("; ", ohneSaum));
        // Gegenprobe: zur Sonne hin liegt vor den meisten Haeusern kein Schatten (nur wo ein Nachbarhaus ihn wirft)
        var vorn = sz.Haeuser.Count(h => Aussen(h, sonne, 0.6f) is var p && k.SchattenAn(p.X, p.Y) == 255);
        Assert.True(vorn * 2 > n, $"vorn ohne Schatten nur {vorn} von {n}");
    }

    [Fact]
    public void WeitWeg_UnveraendertUndAusserhalb255()
    {
        var (_, k, _) = Stadt1.Value;
        Assert.Equal(255, k.SchattenAn(k.X - 1, k.Z - 1));
        Assert.Equal(255, k.SaumAn(k.X + (k.Breite * Lichtkarte.Zelle) + 1, k.Z));
        // am Rand der Karte (4 weiter als jedes Haus) ist nichts dunkel
        for (var i = 0; i < k.Breite; i += 7)
        {
            Assert.Equal(255, k.Rg[i * 2]);
            Assert.Equal(255, k.Rg[(i * 2) + 1]);
        }
    }

    [Fact]
    public async Task Fest_GleicheStadtGleicheKarte_UndSchalterAus()
    {
        var (sz, k, _) = Stadt1.Value;
        var zweite = Lichtkarte.Rechnen(sz)!;
        Assert.Equal(k.Rg, zweite.Rg);
        Assert.Equal((k.Breite, k.Hoehe, k.X, k.Z), (zweite.Breite, zweite.Hoehe, zweite.X, zweite.Z));
        Lichtkarte.AusFuerTests = true;
        try
        {
            Assert.Null(sz.LichtFuerBild());
        }
        finally
        {
            Lichtkarte.AusFuerTests = false;
        }
        Assert.Same(await sz.LichtRechnen(), await sz.LichtRechnen());
    }

    [Fact]
    public void OhneHaeuser_KeineKarte() => Assert.Null(Lichtkarte.Rechnen([]));
}
