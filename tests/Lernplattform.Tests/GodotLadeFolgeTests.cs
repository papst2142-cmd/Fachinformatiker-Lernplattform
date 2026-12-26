using Lernplattform.GodotTeil;
using Xunit;
using Z = Lernplattform.GodotTeil.LadeFolge.Zustand;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 2, Nico am Lenovo: "Er soll zuerst komplett fertig laden, bis zu dem Menue, wo ich meinen
/// Spielstand auswaehle, und dann erst das Spiel anzeigen."): vom Start bis zum gezeichneten Menue bleibt das Startbild vorn
/// und keine Eingabe geht ins Spiel. Gegenprobe: der Weg bis A 1.58.3 gab das Spiel schon frei, sobald die Stadt da war.
/// </summary>
public sealed class GodotLadeFolgeTests
{
    /// <summary>Ein Start aus der App, Bild fuer Bild wie am Lenovo: Stadt da, vorwaermen (3 Bilder), Spielstand noch im Oeffnen
    /// (mehrere Sekunden), Spielstand da, im naechsten Bild ist das Menue gezeichnet.</summary>
    private static IEnumerable<(Z Zustand, bool MenueSichtbar)> StartAusDerApp()
    {
        for (var i = 0; i < 30; i++)
        {
            yield return (new Z(false, false, false, true, false, false), false);   // Stadt wird gerechnet
        }
        for (var i = 0; i < 3; i++)
        {
            yield return (new Z(true, false, false, true, false, false), false);    // vorwaermen
        }
        for (var i = 0; i < 200; i++)
        {
            yield return (new Z(true, true, false, true, false, false), false);     // Stadt steht, Spielstand oeffnet noch
        }
        yield return (new Z(true, true, false, true, true, false), false);          // Spielstand da, Tafel gebaut, noch nicht gezeichnet
        yield return (new Z(true, true, false, true, true, true), true);            // Menue der Spielstand-Wahl gezeichnet
    }

    /// <summary>Bilder, in denen die Stadt ohne Menue zu sehen waere und Eingaben ins Spiel gingen.</summary>
    private static int SpielVorDemMenue(Func<Z, bool> fertig) =>
        StartAusDerApp().Count(b => fertig(b.Zustand) && !b.MenueSichtbar);

    [Fact]
    public void StartAusDerApp_VorDemMenue_NieSpielSichtbarOderBedienbar()
    {
        Assert.Equal(0, SpielVorDemMenue(LadeFolge.Fertig));
        var (letzter, menue) = StartAusDerApp().Last();
        Assert.True(menue);
        Assert.True(LadeFolge.Fertig(letzter));
    }

    /// <summary>Gegenprobe: der alte Weg zeigte die Stadt (alte Ansicht ohne Knoepfe) in allen 204 Bildern zwischen Stadt und
    /// Menue und liess Eingaben zu (Nicos Fund am Lenovo).</summary>
    [Fact]
    public void Gegenprobe_AlterWeg_ZeigtSpielVorDemMenue()
    {
        Assert.Equal(204, SpielVorDemMenue(LadeFolge.AlterWeg));
    }

    [Fact]
    public void OhneSpielstand_FertigNachDemVorwaermen()
    {
        Assert.False(LadeFolge.Fertig(new Z(true, false, false, false, false, false)));
        Assert.True(LadeFolge.Fertig(new Z(true, true, false, false, false, false)));
    }

    /// <summary>Scheitert das Oeffnen des Spielstands, zaehlt er als "da" (Fehler wird gemeldet): das Startbild steht nie ewig.</summary>
    [Fact]
    public void SpielstandFehler_StartbildBleibtNichtEwig()
    {
        Assert.True(LadeFolge.Fertig(new Z(true, true, false, true, true, true)));
    }

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): das Startbild geht erst weg, wenn das Spiel-Handy fuer den Spielstand vorgebaut ist
    /// (sonst baute das erste Oeffnen im Spiel Fenster, Seiten und Kartenbild). Gegenprobe: ohne die Bedingung waere es schon fertig.
    /// </summary>
    [Fact]
    public void HandyNochNichtVorgebaut_StartbildBleibt()
    {
        var ohne = new Z(true, true, false, true, true, true, HandyBereit: false);
        Assert.False(LadeFolge.Fertig(ohne));
        Assert.Equal("handy", LadeFolge.Name(ohne));
        Assert.True(LadeFolge.Fertig(ohne with { HandyBereit = true }));
        // ohne erwarteten Spielstand (Messlauf, Proben) gibt es kein Handy vorzubauen
        Assert.True(LadeFolge.Fertig(ohne with { KernErwartet = false }));
    }

    [Fact]
    public void WaehrendDerGrafikMessung_NieFertig()
    {
        Assert.False(LadeFolge.Fertig(new Z(true, true, true, true, true, true)));
        Assert.False(LadeFolge.AlterWeg(new Z(true, true, true, true, true, true)));
    }

    [Theory]
    [InlineData(false, false, false, false, "stadt")]
    [InlineData(true, false, false, false, "vorwaermen")]
    [InlineData(true, true, false, false, "spielstand")]
    [InlineData(true, true, true, false, "menue")]
    [InlineData(true, true, true, true, "fertig")]
    public void Name_JeZustand(bool stadt, bool warm, bool kern, bool bild, string name)
    {
        Assert.Equal(name, LadeFolge.Name(new Z(stadt, warm, false, true, kern, bild)));
    }

    /// <summary>Der Godot-Teil haengt Startbild, Gehen und Eingabe an diese Regel (kein zweiter, abweichender Weg) und oeffnet den
    /// Spielstand beim Start, nicht erst nach dem Aufbau der Stadt.</summary>
    [Fact]
    public void GodotTeil_NutztDieRegel()
    {
        string Datei(string n) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", n));
        var tafel = Datei("Haupt.Tafel.cs");
        Assert.Contains("if (!fotoStartbild && (LadenFertig() || Arg(\"--foto\")))", tafel);
        Assert.DoesNotContain("(_d is not null && !MessungLaeuft)", tafel);
        var haupt = Datei("Haupt.cs");
        Assert.Contains("if (LadenFertig())\n        {\n            Bewegen((float)delta);", haupt.Replace("\r\n", "\n"));
        // A 1.67.2 (GU-45al): waehrend des Ladens geht keine Eingabe ins Spiel; nur ein Loslassen wird nachgezogen (kein Finger bleibt)
        Assert.Contains("if (!_ladeFertig)\n        {\n            LadeEingabeGesperrt(e);\n            LoslassenNachziehen(e);\n            return;", haupt.Replace("\r\n", "\n"));
        // A 1.61.0: der Aufbau der Stadt liegt in der Darstellung (StadtBild.Aufbau.cs), das Spiel haengt dort nur die Haken ein
        var aufbauen = haupt[haupt.IndexOf("private bool NochAmRechnen()", StringComparison.Ordinal)..haupt.IndexOf("public override void _Process(", StringComparison.Ordinal)]
            + File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine", "StadtBild.Aufbau.cs"));
        Assert.Contains("private protected override void NachDenSaetzen()", aufbauen);
        Assert.Contains("void Aufbauen(Stadtdaten d, bool tausch = false)", aufbauen);
        Assert.DoesNotContain("SpielKernStarten();", aufbauen);
        var ready = haupt[haupt.IndexOf("public override void _Ready()", StringComparison.Ordinal)..haupt.IndexOf("private void NachDemAufbau()", StringComparison.Ordinal)];
        Assert.Contains("SpielKernStarten();", ready);
        Assert.Contains("LadeFolge.Fertig(z)", Datei("Haupt.LadeFolge.cs"));
    }

    /// <summary>Lokale Bildfolge A 1.58.4: waehrend der Grafikweg-Messung lag das Menue der Spielstand-Wahl (Ebene 6) ueber dem
    /// Startbild (Ebene 4) und liess sich antippen. Jetzt: Startbild ueber allen Ebenen, kein Spielstand waehrend der Messung.</summary>
    [Fact]
    public void Messung_OhneMenue_StartbildUeberAllenEbenen()
    {
        string Datei(string n) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", n));
        // A 1.61.0: dazu die Stadt-Darstellung (src/Lernplattform.GodotEngine), die das Spiel ebenfalls einbindet
        var ebenen = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src"), "*.cs")
            .Concat(Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine"), "*.cs", SearchOption.AllDirectories))
            .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"new CanvasLayer \{ Layer = (\d+)").Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();
        Assert.NotEmpty(ebenen);
        Assert.All(ebenen, e => Assert.True(e < 20, "Ebene " + e + " liegt nicht unter dem Startbild"));
        Assert.Contains("new CanvasLayer { Layer = StartbildEbene }", Datei("Haupt.Tafel.cs"));
        Assert.Contains("public const int StartbildEbene = 20;", Datei("Haupt.Tafel.cs"));
        Assert.Contains("|| Arg(\"--messlauf\") || MessungLaeuft ||", Datei("Haupt.Spiel.cs"));
        Assert.Contains("SpielKernStarten();", Datei("Haupt.Austausch.cs"));
    }
}
