using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 491 (Weisungen P12-515/P12-516): „Spiel betreten“ dauert auf Tablets 2 bis 6 s. Damit der naechste Testbericht
/// zeigt, welcher Teil die Zeit braucht, steht im Kopf von spiel_bilder.log eine Zeile mit Teilzeiten (nur Angabe).
/// </summary>
public class SpielBetretenTeileTests
{
    [Fact]
    public void Zeile_MitAllenTeilen()
    {
        Assert.Equal("Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster 12, OpenGL-Start 40 bis 261 (Shader und Grundnetze 221), Spielstand da 1800, erstes Bild 300",
            Messpunkte.BetretenTeile(12.2, 40.4, 220.6, 1800, 299.6));
    }

    [Fact]
    public void Zeile_FehlendeTeile_MitGegenprobe()
    {
        // Spielstand noch nicht da, OpenGL unbekannt: die Zeile sagt es, statt eine Zahl zu erfinden
        Assert.Equal("Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster ?, OpenGL-Start ? bis ? (Shader und Grundnetze ?), Spielstand da noch nicht, erstes Bild 5969",
            Messpunkte.BetretenTeile(null, null, null, null, 5969));
        Assert.Contains("erstes Bild ?", Messpunkte.BetretenTeile(1, 2, 3, 4, double.NaN), StringComparison.Ordinal);
        Assert.Contains("am Fenster ?", Messpunkte.BetretenTeile(-1, 2, 3, 4, 5), StringComparison.Ordinal);
    }

    [Fact]
    public void Spielseite_SchreibtDieZeileBeimErstenBild()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var seite = File.ReadAllText(Path.Combine(ordner!.FullName, "src", "Lernplattform.App", "Spiel", "SpielSeite.cs"));
        var messpunkt = seite.IndexOf("Punkt.SpielBetreten, ErstesBildMs.Value);", StringComparison.Ordinal);
        var teile = seite.IndexOf("Messpunkte.BetretenTeile(", StringComparison.Ordinal);
        Assert.True(messpunkt > 0 && teile > messpunkt && teile - messpunkt < 600, "Teilzeiten direkt nach dem Messpunkt");
        Assert.Contains("_spielDa = Stopwatch.GetTimestamp();", seite, StringComparison.Ordinal);
    }
}
