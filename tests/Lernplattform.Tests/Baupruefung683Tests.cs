using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-683, Chat-Funde M1 bis M4; Regel P12-678: jeder Fix mit Fehlerart und Gegenprobe). Abnahmesatz: mit allen
/// Fixen meldet die Bauprüfung in Stadt 1 keinen Fehler (<see cref="Baupruefung677Tests.Stadt1_AlleGebaeude_SommerUndWinter_KeinFehler"/>);
/// ohne einen Fix findet sie seine Fehlerart an den Haeusern der Funde. Fehlerarten: n auch die Oberseite der Tuerplatte von oben
/// beleuchtet (M2 Loft), x Dachfenster unter Schnee mit freien Innenseiten des Rahmens (M4 Gewerbehof), y Leiste oder Schwelle in
/// der Wand heller als ihre Vorderseite (M1 Zuhause, Schwelle der Nische links der Tuer; Ursache war der Fix l, P682L).
/// </summary>
public sealed class Baupruefung683Tests
{
    private static List<(string Stand, BauFund Fund)> Ohne(string ohne) => Baupruefung677Tests.Ohne(ohne, Baupruefung677Tests.Stadt1);

    [Fact]
    public void Gegenprobe_n_M2_OberseiteDerTuerplatte() =>
        Assert.Contains(Ohne("P683M2"), f => f.Fund.Art == 'n' && f.Fund.Haus == "zuhause" && f.Stand.Contains("loft", StringComparison.Ordinal)
            && f.Fund.Text.StartsWith("Oberseite", StringComparison.Ordinal));

    [Fact]
    public void Gegenprobe_x_M4_DachfensterUnterSchnee() =>
        Assert.Contains(Ohne("P683M4"), f => f.Fund.Art == 'x' && f.Fund.Haus == "gewerbehof" && !f.Fund.Modell);

    /// <summary>
    /// M1 ist in A 1.52.0 NICHT behoben (Sammelliste 518): die Schwelle der Zuhause-Nische liegt 0,65 m hoch. Leisten ueber 0,3 m tragen
    /// im Winter Schnee; ein Glaetten nur ohne Schnee aendert die Ecken je Jahreszeit (SpielJahreszeitFarbenTests.NurFarbenAnders,
    /// DaecherTests), ein Glaetten auch unter Schnee gaebe Schnee mit Wand-Normale (WaendeUndStrassenBleiben). Darum prueft und glaettet
    /// y nur bis 0,3 m. Dieser Test haelt den offenen Fund fest: ohne die Grenze (P684H) findet die Pruefung ihn. Nach dem Fix in A 1.53.0
    /// wird er zur Pruefung "kein y in jeder Hoehe".
    /// </summary>
    [Fact]
    public void OffenerFund_M1_SchwelleZuhause_Sammelliste518() =>
        Assert.Contains(Ohne("P684H"), f => f.Fund.Art == 'y' && f.Fund.Haus == "zuhause" && !f.Fund.Modell && f.Fund.Ort.Y > Jahreszeitfarben.DachAb);

    /// <summary>M1: Ursache ist der Fix l (Leisten im Aussehen der Vorderseite); ohne ihn bleibt die Schwelle dunkel wie im Entwurf 4.</summary>
    [Fact]
    public void Gegenprobe_M1_OhneFixL_KeinY() =>
        Assert.DoesNotContain(Ohne("P683M1,P682L,P684H"), f => f.Fund.Art == 'y' && f.Fund.Haus == "zuhause");
}
