using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2, Teil P2-B2 (Weisung GP-59): der Godot-Teil macht genau die Haeuser und Waende durchsichtig, die das bisherige Spiel
/// durchsichtig macht (draussen <see cref="StadtSzene.Verdeckt(System.Numerics.Vector3, float, float, float, ICollection{StadtHaus})"/>,
/// drinnen <see cref="Innenraum.Durchsichtig"/>, in der Ich-Sicht nichts), und findet die Netze jedes Hauses ueber die Netznamen.
/// </summary>
public sealed class GodotP2KameraDurchsichtTests
{
    private static List<string> Namen(IEnumerable<StadtHaus> haeuser) => haeuser.Select(h => h.Id).Order(StringComparer.Ordinal).ToList();

    /// <summary>Draussen in allen Blickrichtungen dieselben Haeuser wie das bisherige Spiel; am Start verdeckt mindestens ein Haus.</summary>
    [Fact]
    public void Haeuser_WieDasBisherigeSpiel()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var f = new KameraFuehrung(spiel);
        var ist = new List<StadtHaus>();
        var verdecktIrgendwo = 0;
        for (var d = 0f; d < 360f; d += 15f)
        {
            var k = f.Aktuell;
            k.Drehung = d;
            KameraDurchsicht.Haeuser(spiel, k, ist);
            var soll = spiel.Szene.Verdeckt(k.Auge, spiel.FigurX, spiel.FigurZ, Figur.StadtHoehe);
            Assert.Equal(Namen(soll), Namen(ist));
            verdecktIrgendwo += ist.Count > 0 ? 1 : 0;
        }
        Assert.True(verdecktIrgendwo > 0, "am Start verdeckt in keiner Blickrichtung ein Haus die Figur");
    }

    /// <summary>In der Ich-Sicht (nah) wird nichts durchsichtig, auch wenn vorher ein Haus durchsichtig war.</summary>
    [Fact]
    public void Haeuser_InDerIchSichtKeine()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var f = new KameraFuehrung(spiel);
        var k = f.Aktuell;
        var ist = new List<StadtHaus>();
        for (var d = 0f; d < 360f && ist.Count == 0; d += 15f)
        {
            k.Drehung = d;
            KameraDurchsicht.Haeuser(spiel, k, ist);
        }
        Assert.NotEmpty(ist);
        k.IchAnteil = 1f;
        KameraDurchsicht.Haeuser(spiel, k, ist);
        Assert.Empty(ist);
    }

    /// <summary>Drinnen keine Haeuser, Waende genau wie das bisherige Spiel, in der Ich-Sicht keine.</summary>
    [Fact]
    public void Waende_DrinnenWieDasBisherigeSpiel()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var grund = spiel.GeheZu("moebelhaus");
        Assert.True(grund is StadtGrund.Ok or StadtGrund.SchonDa, grund.ToString());
        spiel.SofortAnkommen();
        if (!spiel.KannBetreten)
        {
            Assert.Equal(StadtGrund.Ok, spiel.Warten());
        }
        Assert.True(spiel.Betreten());
        var innen = spiel.Innen!;
        var f = new KameraFuehrung(spiel);
        var haeuser = new List<StadtHaus>();
        var ist = new HashSet<InnenWand>();
        var soll = new HashSet<InnenWand>();
        for (var d = 0f; d < 360f; d += 30f)
        {
            var k = f.Aktuell;
            k.Drehung = d;
            KameraDurchsicht.Haeuser(spiel, k, haeuser);
            Assert.Empty(haeuser);
            KameraDurchsicht.Waende(spiel, k, ist);
            innen.Durchsichtig(k.Auge, spiel.FigurX, spiel.FigurZ, Innenraum.FigurHoehe, soll);
            Assert.True(soll.SetEquals(ist), $"Drehung {d}");
        }
        f.Aktuell.IchAnteil = 1f;
        KameraDurchsicht.Waende(spiel, f.Aktuell, ist);
        Assert.Empty(ist);
    }

    [Theory]
    [InlineData("kachel:0,1:haus:bitweiche", "bitweiche")]
    [InlineData("kachel:2,3:haus_ohne:kaufhaus", "kaufhaus")]
    [InlineData("kachel:2,3:haus:kaufhaus:ohne_auflagen", "kaufhaus")]
    [InlineData("kachel:2,3:haus_ohne:kaufhaus:schere", "kaufhaus")]
    [InlineData("kachel:0,0:strasse", null)]
    [InlineData("kachel:0,0:haus:", null)]
    public void HausVon_Netznamen(string name, string? haus) => Assert.Equal(haus, KameraDurchsicht.HausVon(name));

    [Fact]
    public void NetzeJeHaus_SammeltAlleNetzeEinesHauses()
    {
        var netze = KameraDurchsicht.NetzeJeHaus(["kachel:0,0:strasse", "kachel:0,0:haus:a", "kachel:0,1:haus_ohne:a", "kachel:0,1:haus:b",
            "kachel:0,0:haus:a:ohne_auflagen"]);
        Assert.Equal(2, netze.Count);
        Assert.Equal([1, 2, 4], netze["a"]);
        Assert.Equal([3], netze["b"]);
    }
}
