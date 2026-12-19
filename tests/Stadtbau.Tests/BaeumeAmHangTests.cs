using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Tests;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 (Weisung P12-1044, Nico 19.12.2026 11:31 "Noch in S 0.83.0", Sammelliste 609): Baeume am Hang setzen. Regel 7
/// "Baum zu schief am Hang" ist ersetzt durch die Pruefung "Rein-und-wieder-raus" (tief im Hang erlaubt); der Fuss steht am
/// tiefsten Punkt des Stammrands (der Stamm schwebt talseitig nie). Gemalte Rampe mit 30 bzw. 45 Grad. Gegenproben: alte Regel
/// rot, alter Fuss schwebt, ein durch einen Kamm geschobener Baum ist rot.
/// </summary>
public class BaeumeAmHangTests
{
    private static Spieldaten D => Daten.Spiel;

    private static List<object?> P(double x, double y) => [x, y];

    /// <summary>Leere Stadt 30 x 20 mit Strasse unten; gemalte Rampe von x 10 mit <paramref name="grad"/> Grad hinauf bis 1,5,
    /// oben eben bis x 18, z 8 bis 16.</summary>
    private static PyObjekt Rampe(double grad)
    {
        var a = Aussen.Aus(Aussen.Leer(D.Fassung, "neu_hang", 30, 20));
        Aussen.Landschaft(a).Add(new PyObjekt { { "typ", "strasse" }, { "punkte", new List<object?> { P(2, 3), P(28, 3) } }, { "gehweg", 0.35 } });
        var t = Math.Tan(grad * Math.PI / 180);
        var gemalt = new List<object?>();
        for (var i = 20; i <= 36; i++)
        {
            for (var j = 16; j <= 32; j++)
            {
                var h = (long)Math.Round(Math.Min(1.5, ((i * 0.5) - 10) * t) * 100);
                if (h > 0)
                {
                    gemalt.Add(new List<object?> { (long)i, (long)j, h });
                }
            }
        }
        Py.Setzen(Aussen.Stadtdaten(a), Gelaende.Abschnitt, new PyObjekt { { "gemalt", gemalt } });
        return a;
    }

    private static StadtFassung F(PyObjekt a) => Aussen.Fassung(a, D.Fassung, new PyObjekt(), 1, null, "t", "", "");

    private static List<StadtbauFund> Pruefen(PyObjekt a) => StadtbauPruefung.Aussen(F(a), D.Inhalt, D.Grafik);

    private static StadtSzene Szene(PyObjekt a) => Ansicht3D.Bauen(F(a), D, Ansicht3D.Einstellung.Standard).Szene;

    private static string Text(List<StadtbauFund> f) => string.Join(" | ", f.Where(x => x.Rot).Select(x => x.Text));

    private const string ReinRaus = "Baum geht in den Hang hinein";
    private const string Schief = "Baum steht zu schief";

    /// <summary>Groesster Abstand des Stammfusses ueber dem Gelaende am Stammrand (positiv = schwebt), dazu der Fuss.</summary>
    private static (float Schwebt, float Fuss) StammRand(StadtSzene s)
    {
        var (i, mitte) = Assert.Single(s.BaumStuecke);
        var n = new Netz();
        n.Hinzu(s.ZeichenAn(i)!, s.Stuecke[i].Lage);
        var e = n.EckenFeld;
        var fuss = float.MaxValue;
        for (var k = 0; k + 2 < e.Length; k += Netz.Zahlen)
        {
            fuss = MathF.Min(fuss, e[k + 1]);
        }
        var g = s.Gelaende!;
        var schwebt = float.MinValue;
        for (var k = 0; k < 64; k++)
        {
            var w = k * MathF.Tau / 64;
            schwebt = MathF.Max(schwebt, fuss - g.Boden(mitte.X + (Gelaende.StammRand * MathF.Cos(w)), mitte.Y + (Gelaende.StammRand * MathF.Sin(w))));
        }
        return (schwebt, fuss);
    }

    [Theory]
    [InlineData(30.0, 11.3)]
    [InlineData(45.0, 10.75)]
    public void BaumAmHang_Setzbar_Gruen_StammNieSchwebend_Gegenproben(double grad, double x)
    {
        var a = Rampe(grad);
        Assert.NotNull(AussenBearbeitung.Setzen(a, AussenArt.Baum, x, 12, raster: false));
        var f = Pruefen(a);
        Assert.True(!f.Any(z => z.Rot && (z.Text.Contains(ReinRaus, StringComparison.Ordinal) || z.Text.Contains(Schief, StringComparison.Ordinal))), Text(f));
        var s = Szene(a);
        var mitte = Assert.Single(s.BaumStuecke).Value;
        Assert.True(s.Gelaende!.Hoehe(mitte.X, mitte.Y) > 0.3f, "Baum steht nicht am Hang");
        Assert.False(s.Gelaende.Flach(mitte.X, mitte.Y, Gelaende.StammRand));
        var (schwebt, _) = StammRand(s);
        Assert.True(schwebt <= 1e-4f, string.Create(CultureInfo.InvariantCulture, $"Stamm schwebt {schwebt:F4}"));

        // Gegenprobe 1: die alte Regel 7 meldet denselben Baum rot
        StadtbauPruefung.BaumRegelAltFuerTests = true;
        try
        {
            Assert.Contains(Pruefen(a), z => z.Rot && z.Text.Contains(Schief, StringComparison.Ordinal));
        }
        finally
        {
            StadtbauPruefung.BaumRegelAltFuerTests = false;
        }
        // Gegenprobe 2: der alte Fuss (Hoehe an der Mitte des Stuecks) schwebt talseitig
        StadtSzene.BaumFussAltFuerTests = true;
        try
        {
            var (alt, _) = StammRand(Szene(a));
            Assert.True(alt > 0.01f, string.Create(CultureInfo.InvariantCulture, $"alter Fuss schwebt nur {alt:F4}"));
        }
        finally
        {
            StadtSzene.BaumFussAltFuerTests = false;
        }
    }

    [Fact]
    public void BaumAmFussDerRampe_KroneRagtInDenHang_Gruen()
    {
        var a = Rampe(45);
        // am Fuss der Rampe: die Krone ragt bergseitig in den Hang und bleibt darin (erlaubt, Nico P12-1042 Punkt 2)
        Assert.NotNull(AussenBearbeitung.Setzen(a, AussenArt.Baum, 10.1, 12, raster: false));
        var f = Pruefen(a);
        Assert.DoesNotContain(f, z => z.Rot && z.Text.Contains(ReinRaus, StringComparison.Ordinal));
        Assert.True(StammRand(Szene(a)).Schwebt <= 1e-4f);
    }

    [Fact]
    public void BaumAnDerKante_KroneKommtWiederHeraus_Rot()
    {
        var a = Rampe(45);
        // oben an der Kante der Ebene: die Krone geht in die Kante hinein und kommt am Hang darunter wieder heraus
        Assert.NotNull(AussenBearbeitung.Setzen(a, AussenArt.Baum, 11.4, 12, raster: false));
        Assert.Contains(Pruefen(a), z => z.Rot && z.Text.Contains(ReinRaus, StringComparison.Ordinal));
    }

    [Fact]
    public void BaumDurchDenKamm_Rot()
    {
        // erst die Krone ausmessen: Baum auf flachem Boden
        var flach = Rampe(45);
        Py.Setzen(Aussen.Stadtdaten(flach), Gelaende.Abschnitt, new PyObjekt { { "gemalt", new List<object?> { new List<object?> { 2L, 30L, 1L } } } });
        Assert.NotNull(AussenBearbeitung.Setzen(flach, AussenArt.Baum, 6.2, 12, raster: false));
        var s0 = Szene(flach);
        var (i0, m0) = Assert.Single(s0.BaumStuecke);
        var n = new Netz();
        n.Hinzu(s0.ZeichenAn(i0)!, s0.Stuecke[i0].Lage);
        var e = n.EckenFeld;
        // die Ecke der Krone (hoeher als 0,4) am weitesten in +x und ihre Hoehe
        var (xWeit, yWeit) = (float.MinValue, 0f);
        for (var k = 0; k + 2 < e.Length; k += Netz.Zahlen)
        {
            if (e[k + 1] > 0.4f && e[k] > xWeit)
            {
                (xWeit, yWeit) = (e[k], e[k + 1]);
            }
        }
        // ein schmaler Kamm (gemalte Zeile, Spitze knapp ueber dieser Ecke) quer durch die Krone, nicht am Stamm: die Krone geht
        // in den Kamm hinein und kommt dahinter wieder heraus
        var ki = (long)MathF.Floor((xWeit - 0.03f) / Gelaende.Raster);
        Assert.True((ki * Gelaende.Raster) - m0.X > 0.15f, "Kamm zu nah am Stamm");
        var hoehe = (long)MathF.Ceiling((yWeit + 0.03f) * 100);
        Assert.InRange(hoehe, 20L, 150L);
        var gemalt = new List<object?>();
        for (var j = (long)((m0.Y - 3) / Gelaende.Raster); j <= (long)((m0.Y + 3) / Gelaende.Raster); j++)
        {
            gemalt.Add(new List<object?> { ki, j, hoehe });
        }
        var a = Rampe(45);
        Py.Setzen(Aussen.Stadtdaten(a), Gelaende.Abschnitt, new PyObjekt { { "gemalt", gemalt } });
        Assert.NotNull(AussenBearbeitung.Setzen(a, AussenArt.Baum, 6.2, 12, raster: false));
        var f = Pruefen(a);
        Assert.Contains(f, z => z.Rot && z.Text.Contains(ReinRaus, StringComparison.Ordinal));
        // Gegenprobe: ohne Kamm gruen
        Assert.DoesNotContain(Pruefen(flach), z => z.Rot && z.Text.Contains(ReinRaus, StringComparison.Ordinal));
    }
}
