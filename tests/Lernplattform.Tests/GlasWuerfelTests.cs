using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// S 0.83.0 (Weisungen P12-1022/P12-1023, Nico 18.12.2026 „Ja, jedes Haus wuerfelt selbst“): der Leucht-Wuerfel der Glasscheiben
/// rechnet je Haus (Name des Hauses und Nummer des Stuecks im Haus). Die Abwechslung je Haus bleibt (Dauerregel Nico 07.12.2026):
/// dasselbe Modell an zwei Haeusern leuchtet verschieden. Gegenprobe ohne Namen des Hauses: gleiche Muster.
/// </summary>
public class GlasWuerfelTests
{
    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    /// <summary>Leuchtende Ecken des Modells nach dem Wuerfel mit der Saat des Hauses (Stueck an erster Stelle des Hauses).</summary>
    private static int[] Muster(GrafikModell m, StadtHaus haus)
    {
        var netz = new Netz();
        var flaechen = new List<Vector3>();
        netz.Hinzu(m, Matrix4x4.Identity, null, flaechen);
        Nachtlicht.GlasMarkieren(netz, 0, StadtSzene.GlasSaat(haus, haus.StueckeVon), flaechen);
        return [.. Enumerable.Range(0, netz.AnzahlEcken).Where(e => Nachtlicht.Leuchtet(netz.FarbeAn(e)))];
    }

    /// <summary>Modelle mit mindestens 6 Scheiben, die je nach Saat leuchten koennen.</summary>
    private static List<GrafikModell> ModelleMitGlas() => [.. Grafik.Modelle.OrderBy(m => m.Name, StringComparer.Ordinal).Where(m =>
    {
        var netz = new Netz();
        var flaechen = new List<Vector3>();
        netz.Hinzu(m, Matrix4x4.Identity, null, flaechen);
        return Enumerable.Range(0, 8).Sum(n => Nachtlicht.GlasMarkieren(netz, 0, "zaehlen" + n.ToString(CultureInfo.InvariantCulture), flaechen)) >= 6 * 8 / 3;
    })];

    [Fact]
    public void GlasWuerfel_JedesHausWuerfeltSelbst()
    {
        // zwei Haeuser an verschiedenen Orten mit demselben Modell an gleicher Stelle im Haus (ganz andere Stelle in der Stadt)
        var a = new StadtHaus("bitweiche#0", 0, 0, 12, 13, Vector3.Zero, Vector3.One);
        var b = new StadtHaus("kaufhaus#0", 40, 40, 87, 88, Vector3.Zero, Vector3.One);
        var modelle = ModelleMitGlas();
        Assert.True(modelle.Count >= 3, $"Modelle mit Glas {modelle.Count}");
        var verschieden = modelle.Count(m => !Muster(m, a).SequenceEqual(Muster(m, b)));
        Assert.True(verschieden == modelle.Count, $"verschieden {verschieden} von {modelle.Count}");
        // dasselbe Haus an anderer Stelle der Liste der Stadt (ein Baum davor mehr): gleiches Muster
        var aWeiter = a with { TeileVon = 3, TeileBis = 3, StueckeVon = 15, StueckeBis = 16 };
        Assert.All(modelle, m => Assert.Equal(Muster(m, a), Muster(m, aWeiter)));
    }

    [Fact]
    public void Gegenprobe_SaatOhneHaus_GleicheMuster()
    {
        var a = new StadtHaus("bitweiche#0", 0, 0, 12, 13, Vector3.Zero, Vector3.One);
        var b = new StadtHaus("kaufhaus#0", 40, 40, 87, 88, Vector3.Zero, Vector3.One);
        StadtSzene.GlasOhneHausFuerTests = true;
        try
        {
            Assert.All(ModelleMitGlas(), m => Assert.Equal(Muster(m, a), Muster(m, b)));
        }
        finally
        {
            StadtSzene.GlasOhneHausFuerTests = false;
        }
    }

    [Fact]
    public void Gegenprobe_WieBisher_HausWeiterInDerListe_AnderesMuster()
    {
        // so war es bis S 0.82.0: ein Baum mehr vor dem Haus aenderte, welche Scheiben leuchten
        var a = new StadtHaus("bitweiche#0", 0, 0, 12, 13, Vector3.Zero, Vector3.One);
        var aWeiter = a with { StueckeVon = 15, StueckeBis = 16 };
        StadtSzene.GlasWieBisherFuerTests = true;
        try
        {
            var modelle = ModelleMitGlas();
            Assert.True(modelle.Count(m => !Muster(m, a).SequenceEqual(Muster(m, aWeiter))) > 0);
        }
        finally
        {
            StadtSzene.GlasWieBisherFuerTests = false;
        }
    }
}
