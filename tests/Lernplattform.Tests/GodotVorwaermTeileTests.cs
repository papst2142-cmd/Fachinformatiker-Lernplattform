using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// GU-12 Punkt 5 (L11/L12, Intel-Mac-Haenger fenster1): das Vorwaermen zeigte die ganze Stadt (64 Netze, 357 003 Dreiecke) in
/// einem Bild; ohne Grafikchip dauerte dieses Bild ueber 20 s (Waechter). Abnahmesatz: kein Vorwaerm-Bild zeigt mehr als die Grenze
/// (ausser ein einzelnes groesseres Netz), jedes Netz kommt genau einmal vor (jedes Programm wird weiter uebersetzt), Reihenfolge
/// bleibt, Saetze und Fern haben einen eigenen Teil; der Waechter und seine 20 s bleiben (hier nicht beruehrt).
/// </summary>
public sealed class GodotVorwaermTeileTests
{
    // Netze wie Lauf 1656 nachgestellt: 64 Netze, zusammen 357 003 Dreiecke, eines groesser als die Grenze, zwei fehlen
    private static long[] Stadt()
    {
        var r = new Random(1656);
        var d = Enumerable.Range(0, 64).Select(_ => (long)r.Next(500, 7000)).ToArray();
        d[10] = 52_000;
        d[20] = -1;
        d[30] = -1;
        d[63] += 357_003 - d.Where(x => x > 0).Sum();
        return d;
    }

    [Fact]
    public void Teile_UnterDerGrenze_JedesNetzGenauEinmal()
    {
        var d = Stadt();
        Assert.Equal(357_003, d.Where(x => x > 0).Sum());
        var teile = VorwaermTeile.Einteilen(d);
        var alle = teile.SelectMany(t => t).ToList();
        Assert.Equal(Enumerable.Range(0, 64).Where(i => d[i] >= 0), alle);
        foreach (var t in teile)
        {
            var summe = t.Sum(i => d[i]);
            Assert.True(summe <= VorwaermTeile.Grenze || t.Count == 1, $"Teil mit {summe} Dreiecken");
        }
        Assert.Contains(teile, t => t.SequenceEqual([10]));
        Assert.True(teile.Count >= 357_003 / VorwaermTeile.Grenze);
    }

    [Fact]
    public void Gegenprobe_AlterWeg_EinBildMitAllem()
    {
        // bis GU-12: ein Teil mit allen Netzen (Grenze unendlich) -> 357 003 Dreiecke in einem Bild
        var alt = VorwaermTeile.Einteilen(Stadt(), long.MaxValue);
        Assert.Single(alt);
        Assert.True(alt[0].Sum(i => Stadt()[i]) > VorwaermTeile.Grenze);
    }

    [Fact]
    public void Bilder_JederTeilZweiMal_SaetzeZuletzt()
    {
        var n = VorwaermTeile.Einteilen(Stadt()).Count;
        var gesamt = VorwaermTeile.Bilder(n);
        Assert.Equal((n + 1) * VorwaermTeile.BilderJeTeil, gesamt);
        var folge = Enumerable.Range(1, gesamt).Reverse().Select(rest => VorwaermTeile.TeilFuer(rest, n)).ToList();
        Assert.Equal(Enumerable.Range(0, n + 1).SelectMany(t => Enumerable.Repeat(t, VorwaermTeile.BilderJeTeil)), folge);
        Assert.Throws<ArgumentOutOfRangeException>(() => VorwaermTeile.TeilFuer(0, n));
        Assert.Throws<ArgumentOutOfRangeException>(() => VorwaermTeile.TeilFuer(gesamt + 1, n));
    }

    [Fact]
    public void LeereStadt_NurSaetze()
    {
        Assert.Empty(VorwaermTeile.Einteilen([]));
        Assert.Equal(VorwaermTeile.BilderJeTeil, VorwaermTeile.Bilder(0));
    }
}
