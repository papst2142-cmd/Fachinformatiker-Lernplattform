using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung B-08 Punkt 3 (Lenovo-Bericht A 1.53.1, 07.12.2026): in den Optionen war OpenGL gewaehlt, die Zeile „Grafikweg“ sagte aber
/// „Vulkan wird jetzt gemessen“. Abnahmesatz: steht OpenGL in den Optionen, nennt die Zeile, dass der Vergleich ruht; mit
/// „Automatisch“ bleibt sie wie bisher (Gegenprobe).
/// </summary>
public sealed class GrafikwegOptionTests
{
    private static readonly GrafikwegWahl Messen = new(GrafikwegArt.Vulkan, "Vulkan-Probe ja, Vergleich: Vulkan wird jetzt gemessen (Vulkan noch nicht, OpenGL 51.2 ms)");

    [Fact]
    public void OpenGlGewaehlt_ZeileNenntRuhe()
    {
        var w = Grafikweg.MitOption(Messen, openGlGewaehlt: true);
        Assert.Equal(GrafikwegArt.Vulkan, w.Weg);
        Assert.EndsWith("; " + Grafikweg.RuhtWeilOpenGl + ")", w.Zeile, StringComparison.Ordinal);
        Assert.Contains("OpenGL gewählt", w.Zeile, StringComparison.Ordinal);
    }

    [Fact]
    public void Automatisch_ZeileUnveraendert()
    {
        Assert.Same(Messen, Grafikweg.MitOption(Messen, openGlGewaehlt: false));
        Assert.DoesNotContain("ruht", Messen.Zeile, StringComparison.Ordinal);
    }

    [Fact]
    public void Bericht_LiestDieOption()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "VulkanMessung.cs"));
        Assert.Contains("Grafikweg.MitOption(Vulkan.ZeichenwegJetzt.Automatik(), Vulkan.ZeichenwegJetzt.Option == ZeichenwegOption.OpenGl)", quelle, StringComparison.Ordinal);
    }
}
