namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.3, Sammelliste 582 (Lenovo: Optionen &gt; Diagnose ein Bild 382 ms Layout): der Problembericht steht nicht mehr als ganzer
/// Text in einem Feld (das erste Layout legte bis etwa 140 000 Zeichen mit Umbruch aus), sondern Zeile fuer Zeile in einer Liste,
/// die nur die sichtbaren Zeilen auslegt. Messung vorher/nachher in der Meldung (Oeffnen 567 gegen 94 ms im Container).
/// </summary>
public sealed class BerichtAnzeigeTests
{
    private static string Lies(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", datei));

    [Fact]
    public void Diagnose_ZeigtBerichtAlsZeilenliste_OhneTextfeld()
    {
        var diagnose = Lies("DiagnoseTeil.cs");
        Assert.Contains("private readonly BerichtAnzeige _bericht;", diagnose, StringComparison.Ordinal);
        Assert.DoesNotContain("new TextBox", diagnose, StringComparison.Ordinal);
        var anzeige = Lies("BerichtAnzeige.cs");
        Assert.Contains("new VirtualizingStackPanel()", anzeige, StringComparison.Ordinal);
        Assert.Contains("MaxHeight = 320", anzeige, StringComparison.Ordinal);
        Assert.DoesNotContain("TextBox", anzeige.Replace("TextControl", "", StringComparison.Ordinal), StringComparison.Ordinal);
        // der Start-Test vergleicht die wachsenden Zeilen nicht (wie frueher den ganzen Bericht)
        Assert.Contains("c.Classes.Contains(BerichtAnzeige.ZeilenKlasse)",
            File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Messung", "AutoMessung.Layout364.cs")), StringComparison.Ordinal);
    }

    /// <summary>Start-Test (Namenspruefung): nur Zeilen mit Buchstaben oder Ziffern sind fokussierbar (ihr Text ist der Name
    /// fuer den Screenreader), leere Zeilen und Strich-Zeilen nicht; keine Zeile ist ein Tab-Halt.</summary>
    [Fact]
    public void Zeilen_HabenNamenFuerScreenreader_OhneTabHalt()
    {
        var anzeige = Lies("BerichtAnzeige.cs");
        Assert.Contains("t.Focusable = zeile is not null && zeile.Any(char.IsLetterOrDigit);", anzeige, StringComparison.Ordinal);
        Assert.DoesNotContain("AutomationProperties.SetName", anzeige, StringComparison.Ordinal);
        Assert.Contains("IsTabStop = false", anzeige, StringComparison.Ordinal);
    }
}
