using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Lauf 1447/1448 (Start-Test Werkzeug Windows, Absturz OverflowException in Gelaende.Hoehenlinien): liegt das Gelaende ganz
/// ausserhalb der Karte, gibt es keine Hoehenlinien statt eines Feldes mit negativer Groesse.
/// </summary>
public class GelaendeHoehenlinienTests
{
    [Fact]
    public void HuegelAusserhalbDerKarte_KeineLinienKeinAbsturz()
    {
        var g = new Gelaende([new Huegel(1, 500f, 500f, 3f, 2f, false, 0f, 0)], []);
        Assert.Empty(g.Hoehenlinien(0.5f, 100f, 100f));
    }

    [Fact]
    public void SenkeAusserhalbDerKarte_KeineLinienKeinAbsturz()
    {
        var g = new Gelaende([], new Dictionary<(int I, int J), float> { [(2000, 2000)] = -1f });
        Assert.Empty(g.Hoehenlinien(0.5f, 100f, 100f));
    }

    [Fact]
    public void HuegelAufDerKarte_HatLinien()
    {
        // Gegenprobe: derselbe Huegel auf der Karte zeichnet Linien
        var g = new Gelaende([new Huegel(1, 50f, 50f, 3f, 2f, false, 0f, 0)], []);
        Assert.NotEmpty(g.Hoehenlinien(0.5f, 100f, 100f));
    }
}
