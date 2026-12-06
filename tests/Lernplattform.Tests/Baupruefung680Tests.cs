using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-680, Pruefung Entwurf 3, Frage C1 = a). Abnahmesatz: die Baupruefung findet jeden der Funde 1 bis 8 im Stand
/// von Entwurf 3 (Gegenprobe rot) und meldet nach dem Fix in Stadt 1 0 Fehler (Test Stadt1_AlleGebaeude_SommerUndWinter_KeinFehler).
/// Fehlerarten: k Flaeche des Modells geteilt (Funde 1 bis 8, Fix A1), p kleine waagrechte Flaeche in roher Modellfarbe (Fix A5),
/// w Kante eines Fensterkastens mit Wandtextur (Fix B10), v Farbverlauf unter getoenter Textur (Fund 1/2, schraege Naht), r Rand zweifarbig (Entwurf 4, runde Tafel Bitweiche, Dachluefter).
/// </summary>
public sealed class Baupruefung680Tests
{
    private static List<(string Stand, BauFund Fund)> Ohne(string ohne) => Baupruefung677Tests.Ohne(ohne, Baupruefung677Tests.Stadt1);

    private static int Anzahl(List<(string Stand, BauFund Fund)> funde, char art, string haus) => funde.Count(f => f.Fund.Art == art && f.Fund.Haus == haus);

    [Fact]
    public void Gegenprobe_k_Entwurf3_FindetFunde1Bis8()
    {
        var funde = Ohne("P680K");
        // Fund 1/3 Bitweiche, 2 Gewerbehof, 4/8 Filiale, 5/6 Kaufhaus, 7 Zuhause (Winter)
        foreach (var haus in (string[])["bitweiche", "gewerbehof", "filiale", "kaufhaus", "zuhause"])
        {
            Assert.True(Anzahl(funde, 'k', haus) > 0, "k fehlt an " + haus);
        }
        // Fund 6: Kaufhaus-Dach mit Streifen ohne Belag (schon A 1.51.0)
        Assert.Contains(funde, f => f.Fund.Art == 'k' && f.Fund.Haus == "kaufhaus" && f.Fund.Text.Contains("ph_bitumen", StringComparison.Ordinal) && f.Fund.Text.Contains("ohne", StringComparison.Ordinal));
        // Fund 7 nur im Winter: Pflanzkasten am Zuhause
        Assert.Contains(funde, f => f.Fund.Art == 'k' && f.Fund.Haus == "zuhause");
    }

    [Fact]
    public void Gegenprobe_A1_OhneBandregel_k_AnDerFiliale()
    {
        var ohne = Ohne("P680K");
        var mitU = Ohne("P680K,u");
        Assert.True(Anzahl(mitU, 'k', "filiale") > Anzahl(ohne, 'k', "filiale"));
    }

    [Fact]
    public void Gegenprobe_p_A5_LoftDeckelInRoherFarbe()
    {
        var funde = Ohne("p");
        Assert.Contains(funde, f => f.Fund.Art == 'p' && f.Fund.Haus == "zuhause" && f.Stand.Contains("loft", StringComparison.Ordinal));
    }

    [Fact]
    public void Gegenprobe_w_B10_TorMitWandtextur()
    {
        var funde = Ohne("w");
        Assert.Contains(funde, f => f.Fund.Art == 'w' && f.Fund.Haus == "lokschuppen");
    }

    [Fact]
    public void Gegenprobe_v_Fund1_VerlaufUnterTextur()
    {
        var funde = Ohne("P680V");
        Assert.Contains(funde, f => f.Fund.Art == 'v' && f.Fund.Haus == "bitweiche");
        Assert.Contains(funde, f => f.Fund.Art == 'v' && f.Fund.Haus == "gewerbehof");
    }

    [Fact]
    public void Gegenprobe_r_Entwurf4_RandDerRundenTafelZweifarbig()
    {
        // P12-684: der Saum-Fix P684R (Rundbogen-Laibung) faerbt denselben Rand mit; fuer den Rueckfall Entwurf 4 beide aus
        var funde = Ohne("P680R,P684R");
        Assert.Contains(funde, f => f.Fund.Art == 'r' && f.Fund.Haus == "bitweiche");
        Assert.Contains(funde, f => f.Fund.Art == 'r' && f.Fund.Haus == "filiale");
    }
}
