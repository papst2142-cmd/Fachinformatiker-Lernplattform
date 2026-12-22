using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>S 0.84.0: der Umbau der Stadt geht vor dem Zeichnen des alten Bildes, aber nur auf schwachen Geraeten und nie ganz.</summary>
public class UmbauVorrangTests
{
    [Fact]
    public void SchwachesGeraet_ZeichnetHoechstensEinFuenftelDerZeit()
    {
        const double bild = 50;
        double zeit = 0, gezeichnet = 0, ende = 0;
        var bilder = 0;
        while (zeit < 5000)
        {
            if (UmbauVorrang.Auslassen(true, bild, zeit - ende))
            {
                zeit += 4;
                continue;
            }
            zeit += bild;
            gezeichnet += bild;
            ende = zeit;
            bilder++;
        }
        Assert.InRange(gezeichnet / zeit, 0.15, 0.21);
        // das Fenster steht nie still
        Assert.True(bilder >= 15, bilder + " Bilder in 5 s");
    }

    [Fact]
    public void MitGrafikchip_UndOhneUmbau_WirdJedesBildGezeichnet()
    {
        Assert.False(UmbauVorrang.Auslassen(true, 16.7, 0));
        Assert.False(UmbauVorrang.Auslassen(false, 200, 0));
        Assert.False(UmbauVorrang.Auslassen(true, 200, UmbauVorrang.HoechstensMs));
        // Gegenprobe
        Assert.True(UmbauVorrang.Auslassen(true, 200, 0));
    }

    [Fact]
    public void Fenster_FragtDieRegel_JedesBild()
    {
        var ordner = Path.Combine(Daten.Wurzel, "src", "Stadtbau.Godot", "src");
        Assert.Contains("Stadtbau.Core.UmbauVorrang.Auslassen(_neubau is { IsCompleted: false }", File.ReadAllText(Path.Combine(ordner, "Ansicht.Bauen.cs")), StringComparison.Ordinal);
        Assert.Contains("        UmbauVorrang();\n        NeubauPruefen();", File.ReadAllText(Path.Combine(ordner, "Ansicht.cs")).ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }
}
