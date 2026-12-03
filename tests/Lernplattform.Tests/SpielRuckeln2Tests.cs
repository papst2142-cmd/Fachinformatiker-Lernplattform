using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle Ruckeln 2 (Weisung P12-582 Punkte 4 und 5): Zeiten der Karte im Spiel-Handy im Voraus (Hintergrund) und die erste
/// Wegsuche einer Szene im Hintergrund. Beides ist dieselbe Rechnung wie bisher: gleiche Zeiten, gleiche Spur, gleiche Ereignisse.
/// </summary>
public sealed class SpielRuckeln2Tests
{
    private static List<string> Zeiten(StadtSpiel spiel, bool vorab) =>
        [.. spiel.Szene.Orte.Select(o => o.Id + " " + (vorab ? spiel.BusLohntVorab(o.Id) : spiel.BusLohnt(o.Id)))];

    /// <summary>Stellen: am Startort (nicht frei), dann frei neben den ersten Orten.</summary>
    private static IEnumerable<Action> Stellen(StadtSpiel spiel)
    {
        yield return () => { };
        foreach (var o in spiel.Szene.Orte.Take(6))
        {
            yield return () => spiel.StelleFuerTests(o.StehX + 0.3, o.StehZ);
            yield return () => spiel.StelleFuerTests(o.StehX, o.StehZ + 0.7);
        }
    }

    [Fact]
    public void KarteZeiten_Vorab_GleichWieBisher_GegenprobeOhneVorab()
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var gleich = 0;
        var lohnt = 0;
        foreach (var stelle in Stellen(spiel))
        {
            stelle();
            var bisher = Zeiten(spiel, vorab: false);
            var vorher = spiel.BusVorabGenommen;
            spiel.BusZeitenVorbereiten();
            var neu = Zeiten(spiel, vorab: true);
            Assert.Equal(bisher, neu);
            Assert.Equal(vorher + spiel.Szene.Orte.Count, spiel.BusVorabGenommen);
            gleich++;
            lohnt += neu.Count(z => !z.EndsWith(' '));
        }
        Assert.True(gleich >= 10 && lohnt > 0, $"{gleich} Stellen, {lohnt} lohnende Fahrten");
        // Gegenprobe: Figur weitergesetzt, die alte Rechnung passt nicht mehr: gerechnet wie bisher
        var genommen = spiel.BusVorabGenommen;
        spiel.StelleFuerTests(spiel.FigurX + 1.5, spiel.FigurZ);
        Assert.Equal(Zeiten(spiel, vorab: false), Zeiten(spiel, vorab: true));
        Assert.Equal(genommen, spiel.BusVorabGenommen);
        // Gegenprobe wie bis A 1.47.0: ohne Rechnung im Voraus
        StadtSpiel.BusVorabAltFuerTests = true;
        try
        {
            spiel.BusZeitenVorbereiten();
            Assert.Equal(Zeiten(spiel, vorab: false), Zeiten(spiel, vorab: true));
            Assert.Equal(genommen, spiel.BusVorabGenommen);
        }
        finally
        {
            StadtSpiel.BusVorabAltFuerTests = false;
        }
    }

    [Fact]
    public void KarteZeiten_Vorab_Stadt1_GleichWieBisher()
    {
        var f = StadtbauFassung2Tests.Fassung2.Value;
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        var spiel = new StadtSpiel(f.StadtFuer(inhalt), SpielQuestTests.AllesErledigt(inhalt), null, SpielInnenraumTests.Innenraeume.Value);
        foreach (var stelle in Stellen(spiel))
        {
            stelle();
            var bisher = Zeiten(spiel, vorab: false);
            spiel.BusZeitenVorbereiten();
            Assert.Equal(bisher, Zeiten(spiel, vorab: true));
        }
    }

    [Fact]
    public async Task Anwaermen_EinmalJeSzene_AendertNichts()
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var ereignisse = spiel.Ablauf.Stand.Verlauf.Count;
        var (x, z) = (spiel.FigurX, spiel.FigurZ);
        var aufgabe = Assert.IsType<Task>(spiel.WegsucheAnwaermen(), exactMatch: false);
        await aufgabe;
        Assert.Null(spiel.WegsucheAnwaermen());
        Assert.Equal(ereignisse, spiel.Ablauf.Stand.Verlauf.Count);
        Assert.Equal((x, z), (spiel.FigurX, spiel.FigurZ));
    }

    private static string Quelle(params string[] teile)
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return File.ReadAllText(Path.Combine([ordner!.FullName, .. teile])).ReplaceLineEndings("\n");
    }

    [Fact]
    public void Spielseite_RechnetVorab()
    {
        var handy = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.Questlog.cs");
        var vorab = handy.IndexOf("spiel.BusZeitenVorbereiten();", StringComparison.Ordinal);
        var fuellen = handy.IndexOf("void Fuellen(HandyReiter reiter)", StringComparison.Ordinal);
        Assert.True(vorab > 0 && fuellen > vorab, "Zeiten beim Oeffnen des Handys vorbereiten");
        var karte = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.Karte.cs");
        Assert.Contains("spiel.BusLohntVorab(id) is { } l", karte, StringComparison.Ordinal);
        Assert.DoesNotContain("spiel.BusLohnt(id)", karte, StringComparison.Ordinal);
        var seite = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.cs");
        Assert.Equal(2, seite.Split("spiel.WegsucheAnwaermen();").Length - 1);
    }
    [Fact]
    public void MacAufloesung_NiedrigMittelLogisch_HochVoll_NurMac()
    {
        // Punkt 6 (Nico P12-586 Antwort 1a): MacBook 2880x1800 bei Skalierung 2 zeichnet bei Niedrig/Mittel 1440x900
        Assert.Equal(50, Grafikstufen.MacHoechstens(Grafikstufe.Mittel, 2.0, mac: true));
        Assert.Equal(50, Grafikstufen.MacHoechstens(Grafikstufe.Niedrig, 2.0, mac: true));
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Hoch, 2.0, mac: true));
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Eigene, 2.0, mac: true));
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Mittel, 1.0, mac: true));
        // Gegenproben (Chat E2): nur der Mac; S24 (262 %), A9+ (150 %) und PC mit Skalierung bleiben voll
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Mittel, 2.625, mac: false));
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Niedrig, 1.5, mac: false));
        Assert.Equal(100, Grafikstufen.MacHoechstens(Grafikstufe.Mittel, 2.0, mac: false));
        var grafik = Quelle("src", "Lernplattform.App", "Spiel", "StadtFlaeche.Grafik.cs");
        Assert.Contains("var prozent = Math.Min(_gw.Aufloesung, _aufloesungHoechstens);", grafik, StringComparison.Ordinal);
        Assert.Contains("Grafikstufen.MacHoechstens(stufe, skalierung, OperatingSystem.IsMacOS() || MacFuerTests)", grafik, StringComparison.Ordinal);
        var seite = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.cs");
        Assert.Contains("Flaeche.MacStufe = Core.Spiel.Probe.Grafikstufen.Lesen(", seite, StringComparison.Ordinal);
    }
}
