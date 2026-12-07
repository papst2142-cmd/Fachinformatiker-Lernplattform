using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Daten;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisungen P12-677 Punkt 3/4, P12-682): das Werkzeug ruft dieselbe Baupruefung wie das Spiel (StadtbauPruefung.Aussen).
/// Stadt 1: kein roter Fund der Baupruefung; Gegenprobe: Probehaus (<see cref="StadtSzene.ProbehausFuerTests"/>) macht die Fundliste rot.
/// </summary>
[Collection("Baupruefung allein")]
public class Baupruefung677WerkzeugTests
{
    // Nicos Stadt 1 (aktive Fassung wie im Spiel)
    private static readonly Lazy<Spieldaten> Aktiv = new(() => Spieldaten.Laden(Daten.Lesen));
    private static Projekt Stadt1(string name) => Projekt.Neu(name, Aktiv.Value, Daten.NeueAblage());

    [Fact]
    public void Werkzeug_Stadt1_OhneRotenFund_GegenprobeProbehausRot()
    {
        var p = Stadt1("Bau677");
        var funde = p.PruefenAussen();
        Assert.DoesNotContain(funde, f => f.Rot && f.Text.StartsWith("Bauprüfung", StringComparison.Ordinal));
        StadtSzene.ProbehausFuerTests = new System.Numerics.Vector2(10, 10);
        try
        {
            var kaputt = p.PruefenAussen();
            Assert.Contains(kaputt, f => f.Rot && f.Text.StartsWith("Bauprüfung g, „Probehaus", StringComparison.Ordinal) && f.X is not null);
            Assert.Contains(kaputt, f => !f.Rot && f.Text.StartsWith("Bauprüfung f, „Probehaus", StringComparison.Ordinal));
            // Einbau ins Spiel (Export) ist bei rotem Fund gesperrt: RoteFunde nach einer Aenderung draussen
            p.AussenAendern("Baum", a => AussenBearbeitung.Setzen(a, AussenArt.Baum, 2.2, 2.2));
            Assert.True(p.AussenGeaendert);
            Assert.Contains(p.RoteFunde(), r => r.Fund.Text.StartsWith("Bauprüfung g, „Probehaus", StringComparison.Ordinal));
            StadtSzene.ProbehausFuerTests = null;
            Assert.DoesNotContain(p.RoteFunde(), r => r.Fund.Text.StartsWith("Bauprüfung", StringComparison.Ordinal));
        }
        finally
        {
            StadtSzene.ProbehausFuerTests = null;
        }
    }
}
