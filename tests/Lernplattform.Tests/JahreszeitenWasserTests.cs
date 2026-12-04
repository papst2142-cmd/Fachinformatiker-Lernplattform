using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisungen P12-606, P12-609, P12-610, P12-622): Jahreszeiten und Wasser A. Der Boden der Stadt traegt je Jahreszeit
/// die Marken der Wiese (Fruehling Grass008 im Shader, Herbst und Winter die Wiese), das Wasser die Marke <see cref="Texturen.Wasser"/>
/// (im Winter das Eis); die <see cref="Bodenkarte"/> hat Laub nur im Herbst und Tiefe nur im Wasser, fest bei jedem Bau.
/// Keine Dreiecke dazu. Gegenproben: Laub fehlt ausser im Herbst; im Winter prueft der Eis-Test viele Stellen im Wasser.
/// </summary>
public sealed class JahreszeitenWasserTests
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

    /// <summary>Zahl der Ecken je Materialmarke (nur echte Schichten und Sondermarken) eines Netzes.</summary>
    private static Dictionary<int, int> Marken(Netz netz)
    {
        var aus = new Dictionary<int, int>();
        var e = netz.EckenFeld;
        for (var i = 0; i + Netz.Zahlen <= e.Length; i += Netz.Zahlen)
        {
            if (e[i + 7] > 15.5f)
            {
                var m = (int)MathF.Floor(e[i + 7] / 16f) - 1;
                aus[m] = aus.GetValueOrDefault(m) + 1;
            }
        }
        return aus;
    }

    public static TheoryData<Jahreszeit> Alle => new() { Jahreszeit.Fruehling, Jahreszeit.Sommer, Jahreszeit.Herbst, Jahreszeit.Winter };

    [Theory]
    [MemberData(nameof(Alle))]
    public void Boden_WieseUndWasser_JeJahreszeitMarkiert(Jahreszeit j)
    {
        var sz = Szene(j);
        var boden = sz.NetzBauen(false, Instanzplan.Leer);
        var m = Marken(boden);
        var gras = Texturen.Schicht("acg_Grass004");
        // Wiese in jeder Jahreszeit (Fruehling, Herbst und Schnee im Winter haben andere Farben als im Sommer)
        Assert.True(m.GetValueOrDefault(gras) > 500, $"{j}: Wiese nur {m.GetValueOrDefault(gras)} Ecken");
        // Wasser (im Winter Eis) traegt die Marke Wasser
        Assert.True(m.GetValueOrDefault(Texturen.Wasser) > 100, $"{j}: Wasser nur {m.GetValueOrDefault(Texturen.Wasser)} Ecken");
        // keine Dreiecke dazu: gleiche Zahl wie mit den Farben bis A 1.50.0
        var sommer = Szene(Jahreszeit.Sommer).NetzBauen(false, Instanzplan.Leer);
        Assert.Equal(sommer.Indizes.Count, boden.Indizes.Count);
    }

    [Theory]
    [MemberData(nameof(Alle))]
    public void Bodenkarte_LaubNurImHerbst_TiefeNurImWasser_Fest(Jahreszeit j)
    {
        var sz = Szene(j);
        var k = sz.BodenkarteRechnen();
        Assert.NotNull(k);
        var (laub, wasser) = k.Zaehlen();
        Assert.True(wasser > 1000, $"{j}: Wasser {wasser}");
        if (j == Jahreszeit.Herbst)
        {
            Assert.True(laub > 1000, $"Herbst: Laub {laub}");
        }
        else
        {
            Assert.Equal(0, laub);
        }
        // Tiefe: am Ufer flach, zur Mitte voll (es gibt flache und volle Zellen)
        var g = Enumerable.Range(0, k.Breite * k.Hoehe).Select(i => k.Rg[(i * 2) + 1]).Where(v => v > 0).ToList();
        Assert.Contains(g, v => v < 64);
        Assert.Contains(g, v => v == 255);
        // fest: derselbe Bau rechnet dieselbe Karte
        Assert.Equal(k.Rg, Szene(j).BodenkarteRechnen()!.Rg);
    }

    /// <summary>
    /// Selbst gefunden im Start-Test (Speicher V5 S1, Fahrt zur Testkarte: Arbeitsspeicher +10,4 %): die Bodenkarte der Testkarte
    /// hatte 7 900 x 7 900 Zellen (125 MB, als Textur auf vielen Geraeten zu gross). Jetzt hoechstens
    /// <see cref="Bodenkarte.SeiteHoechstens"/> je Seite mit groeberen Zellen; Gegenprobe: Stadt 1 bleibt bei 0,04 (3 101 Zellen).
    /// </summary>
    [Fact]
    public void Bodenkarte_HoechstensSeite_Stadt1Unveraendert()
    {
        var stadt1 = Szene(Jahreszeit.Herbst).BodenkarteRechnen()!;
        Assert.Equal(Bodenkarte.Zelle, stadt1.Groesse);
        Assert.Equal(3101, stadt1.Breite);
        var t = SpielTestkarteTests.Testkarte.Value;
        var gross = StadtSzene.Bauen(t.Stadt, t.Ablauf.Stand, t.Grafik!, null, t.Feste, Jahreszeit.Herbst).BodenkarteRechnen()!;
        Assert.True(gross.Breite <= Bodenkarte.SeiteHoechstens && gross.Hoehe <= Bodenkarte.SeiteHoechstens, $"{gross.Breite} x {gross.Hoehe}");
        Assert.True(gross.Groesse > Bodenkarte.Zelle, "Zelle " + gross.Groesse);
        // die Karte deckt weiter den ganzen Boden: Wasser und Laub sind da
        var (laub, wasser) = gross.Zaehlen();
        Assert.True(laub > 1000 && wasser > 1000, $"Laub {laub}, Wasser {wasser}");
    }

    /// <summary>
    /// Weisung P12-610 „Figur nicht aufs Eis“: im Winter ist der See zugefroren (Marke Wasser, Eis im Shader), die Figur bleibt
    /// trotzdem am Ufer. Jede Stelle eines Teichs (Raster 0,02, ohne Steg) ist im Winter fuer die Figur gesperrt, genau wie im Sommer.
    /// Gegenprobe: es gibt viele solche Stellen (der Test prueft wirklich Wasser).
    /// </summary>
    [Fact]
    public void Winter_FigurNichtAufsEis()
    {
        var sz = Szene(Jahreszeit.Winter);
        var wasser = 0;
        var funde = new List<string>();
        foreach (var t in sz.Teiche)
        {
            for (var x = t.Rund.Min(p => p.X); x <= t.Rund.Max(p => p.X); x += 0.02f)
            {
                for (var z = t.Rund.Min(p => p.Y); z <= t.Rund.Max(p => p.Y); z += 0.02f)
                {
                    if (!SpielStegTests.AufWasser(sz, new System.Numerics.Vector2(x, z)))
                    {
                        continue;
                    }
                    wasser++;
                    if (sz.Laufraster.KannStehen(x, z) && !sz.Laufraster.FeinGesperrt(x, z) && funde.Count < 10)
                    {
                        funde.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Figur auf dem Eis bei {x:F2}/{z:F2}"));
                    }
                }
            }
        }
        Assert.True(wasser > 1000, "zu wenige Stellen im Wasser: " + wasser);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }
}
