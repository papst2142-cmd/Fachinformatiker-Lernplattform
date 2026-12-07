using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-688, Werkzeug schneller): mit dem Vorrat der Pruefung (<see cref="StadtbauPruefung.MitPruefVorratFuerTests"/>)
/// liefert die Pruefung draussen genau dieselben Funde wie ohne, auch nach einer Aenderung, und prueft nur geaenderte Haeuser neu.
/// Gegenprobe P688V: die Bauprüfung nimmt nichts aus dem Vorrat.
/// </summary>
public class PruefVorratTests
{
    private static List<string> Texte(List<StadtbauFund> f) => [.. f.Select(x => (x.Rot ? "rot " : "gelb ") + x.Text)];

    [Fact]
    public void Stadt1_MitVorrat_GleicheFunde_NurGeaendertesNeu()
    {
        var d = Daten.Spiel;
        var p = Projekt.Neu("Pruefvorrat", d, Daten.NeueAblage());
        var v = new StadtSzene.Vorrat();
        var ohne = Texte(p.PruefenAussen());
        StadtbauPruefung.MitPruefVorratFuerTests = v;
        try
        {
            Assert.Equal(ohne, Texte(p.PruefenAussen()));
            var haeuser = v.PruefungNeu;
            Assert.True(haeuser > 10, "Haeuser geprueft: " + haeuser);
            Assert.Equal(ohne, Texte(p.PruefenAussen()));
            // neu geprueft wird nur das Stellwerk: sein Modell ist umgefaerbt (Gebaeudefarben) und entsteht bei jedem Bau neu, der Vorrat
            // vergleicht Modelle als dieselben Objekte (wie der Teilbau der 3D-Ansicht)
            Assert.Equal(["stellwerk#0"], v.Pruefung.Keys.Where(k => k.StartsWith("stellwerk", StringComparison.Ordinal)).ToList());
            Assert.Equal(haeuser - 1, v.PruefungUebernommen);
            Assert.Equal(1, v.PruefungNeu);

            // ein Haus schraeg drehen: nur dieses Haus neu, Funde wie ohne Vorrat
            var s = new AussenStelle(AussenArt.Haus, -1, 0, "bank");
            p.AussenAendern("Drehen", a => AussenBearbeitung.Drehen(a, s, 30));
            var mit = Texte(p.PruefenAussen());
            // neu: die Bank und Haeuser, deren Eingaben sich mitverschieben (Stellen der Stuecke), nie alle
            Assert.True(v.PruefungNeu >= 1 && v.PruefungNeu < haeuser, $"neu geprueft {v.PruefungNeu} von {haeuser}");
            StadtbauPruefung.MitPruefVorratFuerTests = null;
            Assert.Equal(Texte(p.PruefenAussen()), mit);
        }
        finally
        {
            StadtbauPruefung.MitPruefVorratFuerTests = null;
        }
    }

    [Fact]
    public void Gegenprobe_P688V_NichtsAusDemVorrat()
    {
        var p = Projekt.Neu("Pruefvorrat Gegenprobe", Daten.Spiel, Daten.NeueAblage());
        var v = new StadtSzene.Vorrat();
        StadtbauPruefung.MitPruefVorratFuerTests = v;
        try
        {
            _ = p.PruefenAussen();
            _ = p.PruefenAussen();
            Assert.True(v.PruefungUebernommen > 10);
            Gegenprobe.OhneFuerTests = "P688V";
            v.PruefungUebernommen = -1;
            _ = p.PruefenAussen();
            Assert.Equal(-1, v.PruefungUebernommen);
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
            StadtbauPruefung.MitPruefVorratFuerTests = null;
        }
    }
}
