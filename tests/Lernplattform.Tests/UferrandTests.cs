using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-597 Punkt „Uferrand b“): ein weicher Rand vom Ufer zur Wiese an jedem Teich und an beiden
/// Seiten des Flusses, nur im Netz der Stadt und nur mit Texturen. Jedes Viereck des Rands sind 6 Ecken; jede Ecke traegt die
/// zweite Marke auf dem Blauanteil (Textur aussen + 8 * Anteil). Ohne Texturen ist das Netz wie bis A 1.49.0 (kein Rand).
/// </summary>
public sealed class UferrandTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<StadtFassung> Fassung = new(() => AktiveFassung.Laden(Lesen));

    private static StadtSzene Szene(Jahreszeit j)
    {
        var f = Fassung.Value;
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value, j);
    }

    private static int BlauMarken(Netz n)
    {
        var e = n.EckenFeld;
        var zahl = 0;
        for (var i = 0; i + Netz.Zahlen <= e.Length; i += Netz.Zahlen)
        {
            zahl += e[i + 8] > 15.5f ? 1 : 0;
        }
        return zahl;
    }

    private static Netz Ohne(StadtSzene sz, bool texturenAus)
    {
        if (texturenAus)
        {
            StadtSzene.TexturenAusFuerTests = true;
        }
        else
        {
            StadtSzene.UferrandAusFuerTests = true;
        }
        try
        {
            return sz.NetzBauen();
        }
        finally
        {
            StadtSzene.TexturenAusFuerTests = false;
            StadtSzene.UferrandAusFuerTests = false;
        }
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void Rand_GenauDieVierecke_MitZweiterMarke(Jahreszeit j)
    {
        var sz = Szene(j);
        Assert.NotEmpty(sz.Uferraender);
        var vierecke = sz.Uferraender.Sum(r =>
        {
            var n = Math.Min(r.Innen.Count, r.Aussen.Count);
            return n < 2 ? 0 : r.Geschlossen ? n : n - 1;
        });
        Assert.True(vierecke > 100, "zu wenige Vierecke: " + vierecke);
        var mit = sz.NetzBauen();
        var ohneRand = Ohne(sz, texturenAus: false);
        Assert.Equal(ohneRand.AnzahlEcken + (6 * vierecke), mit.AnzahlEcken);
        Assert.Equal(ohneRand.IndizesFeld.Length + (6 * vierecke), mit.IndizesFeld.Length);
        // ohne Rand traegt keine Ecke eine Marke auf dem Blauanteil (Gegenprobe); mit Rand im Sommer jede Ecke des Rands
        Assert.Equal(0, BlauMarken(ohneRand));
        if (j == Jahreszeit.Sommer)
        {
            Assert.Equal(6 * vierecke, BlauMarken(mit));
        }
        else
        {
            Assert.InRange(BlauMarken(mit), 0, 6 * vierecke);
        }
        // ohne Texturen: kein Rand, gleich viele Ecken wie ohne Rand
        var ohneTexturen = Ohne(sz, texturenAus: true);
        Assert.Equal(ohneRand.AnzahlEcken, ohneTexturen.AnzahlEcken);
        Assert.Equal(0, BlauMarken(ohneTexturen));
    }

    /// <summary>Der Rand liegt flach auf Ufer-Hoehe; die Ecken innen am Ufer, aussen 0,12 weiter (Wasser.UferRand).</summary>
    [Fact]
    public void Rand_FlachUndGleichBreit()
    {
        var sz = Szene(Jahreszeit.Sommer);
        foreach (var r in sz.Uferraender)
        {
            var n = Math.Min(r.Innen.Count, r.Aussen.Count);
            for (var i = 0; i < n; i++)
            {
                var d = (r.Aussen[i] - r.Innen[i]).Length();
                Assert.InRange(d, Wasser.UferRand - 0.02f, (Wasser.UferRand * 2.5f) + 0.02f);
            }
        }
    }
}
