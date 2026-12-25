using Lernplattform.Core.Design;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W11, Umbau U1 (Plan GU-79 Abschnitt 6 "Einstellungen"): die Lern-Oberflaeche in Godot liest die Farbwelt selbst.
/// Abnahmesaetze: (1) die Uebergabe der App gilt immer zuerst; (2) die Probe-Schalter bleiben wie bisher; (3) ohne beides gilt die
/// Farbwelt aus <c>einstellungen.json</c> im Datenordner, gleich geprueft wie in der App; (4) ohne Datei, bei defekter Datei oder
/// ungueltigen Werten wie bisher bzw. die Vorgabe der App; (5) die Datei wird nie geschrieben, auch nicht bei Defekt.
/// </summary>
public sealed class LernEinstellungenTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "lern_einst_" + Guid.NewGuid().ToString("N"));

    public LernEinstellungenTests() => Directory.CreateDirectory(_ordner);

    public void Dispose() => Directory.Delete(_ordner, true);

    private string Datei(string inhalt)
    {
        var pfad = Path.Combine(_ordner, "einstellungen.json");
        File.WriteAllText(pfad, inhalt);
        return pfad;
    }

    [Fact]
    public void Uebergabe_GiltZuerst()
    {
        Datei("""{"darstellung": "dunkel"}""");
        var w = LernEinstellungen.Farbwahl(["--dunkel"], $"{Farbwelt.Hell}|{Farbwelt.Grundfarben[1].Id}|{Farbwelt.Hintergruende[1].Id}", _ordner);
        Assert.Equal((Farbwelt.Hell, Farbwelt.Grundfarben[1].Id, Farbwelt.Hintergruende[1].Id, "app"), (w.Darstellung, w.Grundfarbe, w.Hintergrund, w.Quelle));
    }

    [Fact]
    public void Schalter_VorDatei()
    {
        Datei("""{"darstellung": "dunkel"}""");
        Assert.Equal(Farbwelt.Hell, LernEinstellungen.Farbwahl(["--hell"], null, _ordner).Darstellung);
        Assert.Equal(Farbwelt.Dunkel, LernEinstellungen.Farbwahl(["--dunkel"], "", _ordner).Darstellung);
    }

    [Fact]
    public void Datei_WieInDerApp()
    {
        var einst = new Core.Daten.Einstellungen(_ordner);
        // dieselben Schluessel wie die App: ueber die App-Klasse schreiben, dann in Godot lesen
        Assert.True(einst.Aendern(w =>
        {
            w[Core.Daten.Einstellungen.DarstellungSchluessel] = Farbwelt.Dunkel;
            w[Core.Daten.Einstellungen.GrundfarbeSchluessel] = Farbwelt.Grundfarben[^1].Id;
            w[Core.Daten.Einstellungen.HintergrundSchluessel] = Farbwelt.Hintergruende[^1].Id;
        }));
        var gelesen = einst.Laden();
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("datei", w.Quelle);
        Assert.Equal(Core.Daten.Einstellungen.Darstellung(gelesen), w.Darstellung);
        Assert.Equal(Core.Daten.Einstellungen.Grundfarbe(gelesen), w.Grundfarbe);
        Assert.Equal(Core.Daten.Einstellungen.Hintergrund(gelesen), w.Hintergrund);
        Assert.Equal(Farbwelt.Dunkel, w.Darstellung);
    }

    [Fact]
    public void OhneDatei_HellWieBisher()
    {
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal((Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund, "vorgabe"), (w.Darstellung, w.Grundfarbe, w.Hintergrund, w.Quelle));
    }

    [Fact]
    public void DefekteDatei_VorgabeUndNichtsGeschrieben()
    {
        var pfad = Datei("{kaputt");
        var vorher = File.ReadAllBytes(pfad);
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("vorgabe", w.Quelle);
        Assert.Equal(vorher, File.ReadAllBytes(pfad));
        Assert.Equal(["einstellungen.json"], Directory.GetFiles(_ordner).Select(Path.GetFileName));
    }

    [Fact]
    public void UngueltigeWerte_VorgabeDerApp()
    {
        Datei("""{"darstellung": "lila", "grundfarbe": 5}""");
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("datei", w.Quelle);
        Assert.Equal(Farbwelt.Dunkel, w.Darstellung);   // Vorgabe der App (Einstellungen.Darstellung)
        Assert.Equal(Farbwelt.StandardGrundfarbe, w.Grundfarbe);
    }
}
