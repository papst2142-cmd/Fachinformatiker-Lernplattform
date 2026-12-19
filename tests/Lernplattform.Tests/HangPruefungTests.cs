using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-1041 B / P12-1042 Punkt 2 (Nico 19.12.2026: Baeume duerfen am Hang und tief im Hang stehen): Pruefung
/// "Rein-und-wieder-raus" (<see cref="HangPruefung"/>). Rot nur, wenn eine Kante in den Hang hineingeht und an anderer Stelle
/// wieder herauskommt. Gegenproben: eine durch den Huegel geschobene Tanne ist rot, eine Tanne mitten am Hang mit dem Fuss halb
/// im Hang und eine tief im Hang steckende Tanne sind gruen.
/// </summary>
public sealed class HangPruefungTests
{
    private const int Z = Netz.Zahlen;

    /// <summary>Kuppe um (10, 10), Radius 3, Hoehe 1 (gemalt, Raster 0,5).</summary>
    private static Gelaende Kuppe()
    {
        var gemalt = new Dictionary<(int I, int J), float>();
        for (var i = 0; i <= 40; i++)
        {
            for (var j = 0; j <= 40; j++)
            {
                var r2 = Vector2.DistanceSquared(new Vector2(i * 0.5f, j * 0.5f), new Vector2(10f, 10f));
                if (r2 < 9f)
                {
                    gemalt[(i, j)] = 1f - (r2 / 9f);
                }
            }
        }
        return new Gelaende([], gemalt);
    }

    /// <summary>Einfache Tanne: Kegel aus <paramref name="seiten"/> Dreiecken (Spitze oben, Rand unten), Fuss bei <paramref name="fuss"/>.</summary>
    private static (float[] Ecken, int[] Indizes) Tanne(Vector3 fuss, float radius = 0.5f, float hoehe = 1.6f, int seiten = 8)
    {
        var ecken = new List<float>();
        void Ecke(Vector3 p) => ecken.AddRange([p.X, p.Y, p.Z, 0f, 1f, 0f, 0.2f, 0.5f, 0.2f]);
        Ecke(fuss + new Vector3(0f, hoehe, 0f));
        for (var k = 0; k < seiten; k++)
        {
            var w = k * MathF.Tau / seiten;
            Ecke(fuss + new Vector3(radius * MathF.Cos(w), 0.2f, radius * MathF.Sin(w)));
        }
        var ix = new List<int>();
        for (var k = 0; k < seiten; k++)
        {
            ix.AddRange([0, 1 + k, 1 + ((k + 1) % seiten)]);
        }
        Assert.Equal(Z, 9);
        return ([.. ecken], [.. ix]);
    }

    private static float Boden(Gelaende g, float x, float z) => HangPruefung.NetzHoehe(g, x, z) ?? 0f;

    [Fact]
    public void Gegenprobe_DurchDenHuegelGeschobeneTanne_IstRot()
    {
        var g = Kuppe();
        // Fuss neben der Kuppe auf Bodenhoehe, so weit hinein, dass die unteren Zweige durch die Kuppe gehen und auf der anderen
        // Seite des Gipfels wieder herauskommen (Radius der Zweige 2,5 um den Gipfel)
        // grob: drei Zweige (Rand ein Dreieck), Radius 3,5 um den Gipfel, Rand 0,5 hoch: die Zweigenden liegen ausserhalb der Kuppe,
        // die Kanten dazwischen laufen durch die Kuppe (dort ist sie hoeher als 0,5)
        var e = HangPruefung.Pruefen(g, [Tanne(new Vector3(10f, 0.3f, 10f), radius: 3.5f, seiten: 3)]);
        Assert.True(e.KantenReinRaus > 0, $"rein und wieder raus {e.KantenReinRaus}");
        Assert.NotEmpty(e.Beispiele);
    }

    [Fact]
    public void TanneMittenAmHang_FussHalbImHang_IstGruen()
    {
        var g = Kuppe();
        // am Hang (Abstand 2 vom Gipfel), Fuss auf der Hoehe der Hangmitte: die bergseitigen Zweige stecken im Hang
        var x = 12f;
        var fuss = new Vector3(x, Boden(g, x, 10f) - 0.2f, 10f);
        var e = HangPruefung.Pruefen(g, [Tanne(fuss)]);
        Assert.True(e.KantenImHang > 0, $"im Hang {e.KantenImHang}");
        Assert.Equal(0, e.KantenReinRaus);
    }

    [Fact]
    public void TanneTiefImHang_IstGruen()
    {
        var g = Kuppe();
        var x = 11.5f;
        var fuss = new Vector3(x, Boden(g, x, 10f) - 0.8f, 10f);
        var e = HangPruefung.Pruefen(g, [Tanne(fuss)]);
        Assert.True(e.KantenImHang > 0);
        Assert.Equal(0, e.KantenReinRaus);
    }

    [Fact]
    public void TanneAufFlachemBoden_NichtAmGelaende()
    {
        var e = HangPruefung.Pruefen(Kuppe(), [Tanne(new Vector3(18f, 0.001f, 18f))]);
        Assert.Equal(0, e.KantenAmGelaende);
    }

    [Fact]
    public void NetzHoehe_AnDenRasterpunkten_WieGelaendeNetz()
    {
        // wie Gelaende.Hinzu: Ecke = Hoehe + Ueber; ausserhalb der Zellen kein Gelaende
        var g = Kuppe();
        for (var i = 10; i <= 30; i++)
        {
            var h = HangPruefung.NetzHoehe(g, (i * 0.5f) + 1e-4f, 10f + 1e-4f);
            if (g.Hoehe(i * 0.5f, 10f) != 0f)
            {
                Assert.Equal(g.Hoehe(i * 0.5f, 10f) + Gelaende.Ueber, h!.Value, 2);
            }
        }
        Assert.Null(HangPruefung.NetzHoehe(g, 1f, 1f));
    }

    /// <summary>Stadt 1 (aktive Fassung, Netz der Engine): alle Baeume und Dinge am Gelaende ohne Kante rein und wieder raus.</summary>
    [Fact]
    public void Stadt1_KeineKanteReinUndWiederRaus()
    {
        var szene = ParkEbenTests.SzeneFuerTests();
        Assert.NotNull(szene.Gelaende);
        // ohne Instanzen: alle Baeume und Dinge im Netz
        var netz = szene.NetzBauen(false, null);
        var e = HangPruefung.Pruefen(szene.Gelaende!, [([.. netz.Ecken], [.. netz.Indizes.Select(i => (int)i)])]);
        Assert.True(e.KantenAmGelaende > 0);
        // die Tanne am Hang (WG-28a, Tanne 14) steckt mit den untersten Zweigen im Hang: erlaubt, aber da
        Assert.True(e.KantenImHang > 0, $"im Hang {e.KantenImHang}");
        Assert.True(e.KantenReinRaus == 0, $"rein und wieder raus {e.KantenReinRaus}: " + string.Join("; ", e.Beispiele));
    }
}
