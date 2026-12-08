using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-688, Fund im Werkzeug-Start-Test "Tuer schraeg"): ein Wohnhaus um 30 Grad gedreht hatte im Winter einen roten
/// Fund der Baupruefung (c: Schnee nur auf einem Teil der Fensterbank, i: Hausteil im Winter umgefaerbt). Ursache: ein im Modell ganz
/// flaches Dreieck bekam durch die Drehung eine winzige Flaeche und lag als Splitter ohne Schnee in der weissen Fensterbank. Pruefung
/// wie im Werkzeug (<see cref="Projekt.PruefenAussen"/>), Gegenprobe P688S (alter Weg) findet den Fehler wieder.
/// </summary>
public class SchraegSchneeTests
{
    private static List<string> RotNach(int grad)
    {
        var d = Daten.Spiel;
        var p = Projekt.Neu("Schraeg Schnee " + grad, d, Daten.NeueAblage(), null, (40, 40));
        var s = p.AussenAendern("Wohnung", a => AussenBearbeitung.Setzen(a, AussenArt.Gebaeude, 20, 15, raster: true, modell: "wohnung")!);
        p.AussenAendern("Drehen", a => AussenBearbeitung.Drehen(a, s, grad));
        return [.. p.PruefenAussen().Where(x => x.Rot).Select(x => x.Text)];
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(90)]
    public void Wohnhaus_Gedreht_OhneRotenFund(int grad)
    {
        var rot = RotNach(grad);
        Assert.True(rot.Count == 0, string.Join(" | ", rot));
    }

    [Fact]
    public void Gegenprobe_P688S_FlachesDreieckAlsSplitter_Rot()
    {
        var vorher = Gegenprobe.OhneFuerTests;
        Gegenprobe.OhneFuerTests = "P688S";
        // A 1.54.0 (H-05 Weg a3): der Splitter entstand aus der Drehung am Ort in der Welt; in Hauskoordinaten (kleine Zahlen) bleibt
        // das flache Dreieck oft flach. Die Gegenprobe baut darum wie bis A 1.53.1 in Weltkoordinaten.
        StadtSzene.WeltKoordinatenFuerTests = true;
        try
        {
            var rot = RotNach(30);
            Assert.Contains(rot, x => x.StartsWith("Bauprüfung c, „wohnung#0“: Schnee nur auf einem Teil einer Fläche", StringComparison.Ordinal));
        }
        finally
        {
            Gegenprobe.OhneFuerTests = vorher;
            StadtSzene.WeltKoordinatenFuerTests = false;
        }
    }
}
