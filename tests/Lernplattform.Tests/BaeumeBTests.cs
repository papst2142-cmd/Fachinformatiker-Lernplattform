using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 Baeume B (Nico 03.12.2026, Meldung P12-367 Frage 3, Weisung P12-619 Punkt 3): nah bleiben die heutigen Baeume
/// unveraendert, im Fernbild zeigt jeder Baum (festes Netz und Instancing) die grobe Fernform (Gitter 1/6). Gegenprobe
/// <see cref="Fernform.BaumAltFuerTests"/>: wie bis A 1.50.0.
/// </summary>
public sealed class BaeumeBTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene(Jahreszeit j)
    {
        var f = AktiveFassung.Laden(Lesen);
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, jahreszeit: j);
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Herbst)]
    [InlineData(Jahreszeit.Winter)]
    public void Nah_Gleich_Fern_Weniger_GegenprobeAlt(Jahreszeit j)
    {
        var sz = Szene(j);
        var plan = sz.InstanzplanBauen();
        var nah = sz.NetzBauen(false, plan).EckenFeld.ToArray();
        var fern = sz.NetzBauen(true, Instanzplan.Leer).Indizes.Count;
        var fernSaetze = plan.Saetze.Where(s => s.Modell.Contains("tree", StringComparison.Ordinal) || s.Modell.Contains("pine", StringComparison.Ordinal))
            .Sum(s => (long)s.DreieckeFern * s.Lagen.Length);
        Fernform.BaumAltFuerTests = true;
        try
        {
            var planAlt = sz.InstanzplanBauen();
            Assert.Equal(sz.NetzBauen(false, planAlt).EckenFeld.ToArray(), nah);
            var fernAlt = sz.NetzBauen(true, Instanzplan.Leer).Indizes.Count;
            var fernSaetzeAlt = planAlt.Saetze.Where(s => s.Modell.Contains("tree", StringComparison.Ordinal) || s.Modell.Contains("pine", StringComparison.Ordinal))
                .Sum(s => (long)s.DreieckeFern * s.Lagen.Length);
            TestContext.Current.SendDiagnosticMessage($"{j}: Fernbild Stadt {fernAlt / 3} -> {fern / 3} Dreiecke, Baum-Instanzen fern {fernSaetzeAlt} -> {fernSaetze}");
            Assert.True(fern <= fernAlt - (3 * 10000), $"{j}: fern {fern / 3}, vorher {fernAlt / 3}");
            Assert.True(fernSaetze * 2 < fernSaetzeAlt, $"{j}: Baum-Instanzen fern {fernSaetze}, vorher {fernSaetzeAlt}");
        }
        finally
        {
            Fernform.BaumAltFuerTests = false;
        }
    }

    /// <summary>Die grobe Form behaelt Umriss und Fuss (Kasten wie das Modell) und hat hoechstens ein Drittel der Dreiecke.</summary>
    [Fact]
    public void GrobeForm_UmrissBleibt_VielWeniger()
    {
        foreach (var name in new[] { "wd-tree_1_a", "wd-tree_3_a", "wd-tree_4_a", "gy-pine", "gy-pine-crooked" })
        {
            var m = SpielGrafikTests.Bibliothek.Value.Modell(name)!;
            var g = Fernform.BaumVon(m, false);
            Assert.Equal(name, g.Name);
            Assert.True(g.Dreiecke * 3 <= m.Dreiecke, $"{name}: {m.Dreiecke} -> {g.Dreiecke}");
            Assert.True(g.Dreiecke > 0);
            Assert.Equal(m.Min.Y, g.Min.Y, 3);
            Assert.Equal(m.Max.Y, g.Max.Y, 3);
            TestContext.Current.SendDiagnosticMessage($"{name}: {m.Dreiecke} -> {g.Dreiecke}");
        }
    }
}
