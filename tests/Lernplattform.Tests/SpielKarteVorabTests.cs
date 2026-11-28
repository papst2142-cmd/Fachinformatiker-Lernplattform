using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 5): beim Druecken auf einen Ort der Karte im Spiel-Handy rechnet das Spiel den Weg schon im
/// Hintergrund (<see cref="StadtSpiel.WegVorbereiten"/>), beim Loslassen nimmt <see cref="StadtSpiel.GeheZu"/> ihn (am Tab A8 kostete die
/// Wegsuche im Finger-Bild 22 bis 49 ms). Spielereignisse und Lage der Figur in jedem Bild sind genau dieselben wie bei der Gegenprobe
/// ohne Vorab-Weg (wie bis A 1.20.3), von Ort zu Ort (Figur am Ort) und vom freien Gehen aus.
/// </summary>
public sealed class SpielKarteVorabTests
{
    private const double Bild = 1.0 / 30;

    private static (List<string> Spur, int Vorab, int Wege) Gehen(bool alt)
    {
        var spiel = SpielBusfahrtTests.Spiel();
        StadtSpiel.KarteVorabAltFuerTests = alt;
        var spur = new List<string>();
        var wege = 0;
        try
        {
            var orte = spiel.Szene.Orte.Take(8).ToList();
            var erster = orte[0];
            spiel.StelleFuerTests(erster.StehX + 0.3, erster.StehZ);
            foreach (var ort in orte.Skip(1).Append(erster))
            {
                spiel.WegVorbereiten(ort.Id);
                var grund = spiel.GeheZu(ort.Id);
                spur.Add(ort.Id + " " + grund);
                wege += grund == StadtGrund.Ok ? 1 : 0;
                for (var i = 0; i < 3000 && spiel.Geht; i++)
                {
                    spiel.Fortschreiten(Bild);
                    spur.Add(spiel.FigurX.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + " "
                        + spiel.FigurZ.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }
        finally
        {
            StadtSpiel.KarteVorabAltFuerTests = false;
        }
        spur.AddRange(spiel.Ablauf.Stand.Verlauf.Select(e => PythonJson.Standard(e.Zeit) + " " + e.Art + " " + PythonJson.Standard(e.Daten)));
        return (spur, spiel.VorabGenommen, wege);
    }

    [Fact]
    public void KarteGedrueckt_WegVorab_GleicheSpur_GegenprobeOhneVorab()
    {
        var neu = Gehen(alt: false);
        var alt = Gehen(alt: true);
        Assert.True(neu.Wege >= 6, $"nur {neu.Wege} Wege");
        Assert.Equal(neu.Wege, neu.Vorab);
        Assert.Equal(0, alt.Vorab);
        Assert.Equal(alt.Spur, neu.Spur);
    }
}
