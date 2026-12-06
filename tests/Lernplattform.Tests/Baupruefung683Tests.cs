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

    [Fact]
    public void Gegenprobe_y_M1_SchwelleHellerAlsVorderseite() =>
        Assert.Contains(Ohne("P683M1"), f => f.Fund.Art == 'y' && f.Fund.Haus == "zuhause" && !f.Fund.Modell);

    /// <summary>
    /// M1 (P12-684): der Fix gilt fuer Leisten in jeder Hoehe und in jeder Jahreszeit gleich (Aussehen vor der Jahreszeit). Gegenprobe
    /// P684H = Fix nur bis 0,3 m (Zwischenstand): die Zuhause-Schwelle (0,65 m hoch) ist dann wieder heller als ihre Vorderseite.
    /// </summary>
    [Fact]
    public void Gegenprobe_P684H_FixNurBis30cm_SchwelleZuhauseBleibt() =>
        Assert.Contains(Ohne("P684H"), f => f.Fund.Art == 'y' && f.Fund.Haus == "zuhause" && f.Fund.Ort.Y > Jahreszeitfarben.DachAb);

    /// <summary>M1: Ursache ist der Fix l (Leisten im Aussehen der Vorderseite); ohne ihn bleibt die Schwelle dunkel wie im Entwurf 4.</summary>
    [Fact]
    public void Gegenprobe_M1_OhneFixL_KeinY() =>
        Assert.DoesNotContain(Ohne("P683M1,P682L"), f => f.Fund.Art == 'y' && f.Fund.Haus == "zuhause");
}
