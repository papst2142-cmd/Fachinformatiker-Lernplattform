using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-682, Funde N1 bis N4, Entscheide F01 und F-G1 b; Regel P12-678: jeder Fix mit Fehlerart und Gegenprobe).
/// Abnahmesatz: mit allen Fixen meldet die Bauprüfung in Stadt 1 keinen Fehler (Test
/// <see cref="Baupruefung677Tests.Stadt1_AlleGebaeude_SommerUndWinter_KeinFehler"/>); schaltet ein Test einen Fix ab, findet sie
/// seine Fehlerart wieder an den Haeusern der Funde. Fehlerarten: j Dachrand oder Kasten teils mit Dachbelag (N1 Bitweiche, N3
/// Gewerbehof), t T-Stoss oder offene Stufe in einer Flaeche (N2 Gewerbehof-Hintertuer), z deckungsgleiche Teile in verschiedenem
/// Aussehen (N2), l Ober-/Unterseite einer Leiste in roher Modellfarbe, n Band ueber der Tuerplatte (N4 Loft), s Sockelstufe anders
/// beleuchtet als ihre Vorderseite (N4 Loft), o dunkler Kasten vor einer Glasscheibe (F01 Filiale), q Leiste neben einer
/// Tuerscheibe mit Wandtextur in anderer Farbe als die Wand (F-G1 b Gewerbehof).
/// </summary>
public sealed class Baupruefung682Tests
{
    private static List<(string Stand, BauFund Fund)> Ohne(string ohne) => Baupruefung677Tests.Ohne(ohne, Baupruefung677Tests.Stadt1);

    private static void Findet(List<(string Stand, BauFund Fund)> funde, char art, params string[] haeuser)
    {
        foreach (var haus in haeuser)
        {
            Assert.True(funde.Any(f => f.Fund.Art == art && f.Fund.Haus == haus && !f.Fund.Modell), $"{art} fehlt an {haus}");
        }
    }

    [Fact]
    public void Gegenprobe_j_N1_N3_DachrandMitDachbelag() => Findet(Ohne("P682J"), 'j', "bitweiche", "gewerbehof");

    [Fact]
    public void Gegenprobe_t_N2_TStoesseUndOffeneStufen() => Findet(Ohne("P682T"), 't', "gewerbehof");

    [Fact]
    public void Gegenprobe_z_N2_DeckungsgleicheTeile() => Assert.Contains(Ohne("P682Z"), f => f.Fund.Art == 'z' && !f.Fund.Modell);

    [Fact]
    public void Gegenprobe_l_LeistenOberUndUnterseite() => Assert.Contains(Ohne("P682L"), f => f.Fund.Art == 'l' && !f.Fund.Modell);

    [Fact]
    public void Gegenprobe_n_N4_BandUeberDerTuerplatte() =>
        Assert.Contains(Ohne("P682N4"), f => f.Fund.Art == 'n' && f.Fund.Haus == "zuhause" && f.Stand.Contains("loft", StringComparison.Ordinal));

    [Fact]
    public void Gegenprobe_s_N4_Sockelstufe() =>
        Assert.Contains(Ohne("P682S"), f => f.Fund.Art == 's' && f.Fund.Haus == "zuhause" && f.Stand.Contains("loft", StringComparison.Ordinal));

    [Fact]
    public void Gegenprobe_o_F01_KastenVorDerScheibe() => Findet(Ohne("P682O"), 'o', "filiale", "bitweiche", "gewerbehof");

    [Fact]
    public void Gegenprobe_q_FG1_LeisteNebenDerTuerscheibe() => Findet(Ohne("P682Q"), 'q', "gewerbehof");
}
