using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.2 (Weisung P12-451 Punkt 4): bleibt die Figur beim freien Gehen vor einer Tuer stehen, rechnet die Wegsuche fuer
/// den Halt schon im Hintergrund, waehrend das Spiel die <see cref="StadtSpiel.HaltNach"/> Sekunden bis zum Halt wartet (nicht mehr
/// in dem Bild, das den Halt schreibt; im Bericht 20,4 ms Wegsuche in einem Bild). Die Spielereignisse sind genau dieselben wie bei
/// der Gegenprobe mit der Wegsuche im Halt (wie bis A 1.20.1), an jedem Ort der Probestadt in vier Richtungen.
/// </summary>
public sealed class SpielHaltVorabTests
{
    private const double Bild = 1.0 / 30;

    private static (List<string> Ereignisse, int Vorab, int Halte) Gehen(bool alt)
    {
        var spiel = SpielBusfahrtTests.Spiel();
        StadtSpiel.HaltWegsucheAltFuerTests = alt;
        var halte = 0;
        try
        {
            foreach (var ort in spiel.Szene.Orte)
            {
                foreach (var (rx, rz) in new[] { (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0) })
                {
                    // vom Stehplatz kurz weg und wieder zurueck, dann stehen bleiben: der Halt liegt vor der Tuer
                    spiel.StelleFuerTests(ort.StehX, ort.StehZ);
                    var zahl = spiel.Ablauf.Stand.Verlauf.Count;
                    foreach (var (richtung, dauer) in new[] { (1.0, 0.1), (-1.0, 0.1), (0.0, StadtSpiel.HaltNach + 0.1) })
                    {
                        for (var t = 0.0; t < dauer; t += Bild)
                        {
                            spiel.FreiGehen(rx * richtung, rz * richtung, Bild);
                            spiel.Fortschreiten(Bild);
                        }
                    }
                    halte += spiel.Ablauf.Stand.Verlauf.Count - zahl;
                }
            }
        }
        finally
        {
            StadtSpiel.HaltWegsucheAltFuerTests = false;
        }
        return ([.. spiel.Ablauf.Stand.Verlauf.Select(e => PythonJson.Standard(e.Zeit) + " " + e.Art + " " + PythonJson.Standard(e.Daten))],
            spiel.VorabGenommen, halte);
    }

    [Fact]
    public void HaltVorTuer_WegVorab_GleicheEreignisse_GegenprobeImHalt()
    {
        var neu = Gehen(alt: false);
        var alt = Gehen(alt: true);
        Assert.True(neu.Halte >= 10, $"nur {neu.Halte} Spielereignisse");
        Assert.True(neu.Vorab >= neu.Halte / 2, $"Weg nur {neu.Vorab}x vorab bei {neu.Halte} Halten");
        Assert.Equal(0, alt.Vorab);
        Assert.Equal(alt.Ereignisse, neu.Ereignisse);
    }
}
