using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W14 (Fund U1 Schriftgroesse): Knopf "Zurueck zur App" nie am Fensterrand und nie an einem Nachbarn. Abnahmesaetze:
/// (1) der Stand bei Stufe normal (Startseite oben 10, Band 8 darunter; Kopfleiste oben 5) ist frei; (2) die Lagen vor dem Fund
/// (gemessen mit <c>--kopf-alt</c> bei "riesig": oben -13 auf der Startseite, 0 in der Kopfleiste, 3 zum Band) sind Funde;
/// (3) Beruehren und Ueberlappen sind Funde, leere Bausteine zaehlen nicht.
/// </summary>
public sealed class KopfRandTests
{
    private static KopfLage Knopf(float x, float y, float b, float h) => new("Knopf", x, y, b, h);

    [Fact]
    public void StufeNormal_IstFrei()
    {
        // Startseite 1280 x 800: Knopf 1128/10 136x46, Band ab 64 ueber die ganze Breite
        Assert.Empty(KopfRand.Fehler(Knopf(1128, 10, 136, 46), 1280, 800, [new("Band", 16, 64, 1248, 120)]));
        // Kopfleiste 56: Knopf oben 5, Hilfe 8 daneben
        Assert.Empty(KopfRand.Fehler(Knopf(1034, 5, 136, 46), 1280, 800, [new("Hilfe", 1178, 12, 32, 32)]));
    }

    [Fact]
    public void LagenVorDemFund_SindFunde()
    {
        var oben = KopfRand.Fehler(Knopf(1032, -13, 232, 92), 1280, 800, [new("Band", 16, 82, 1248, 120)]);
        Assert.Contains(oben, f => f.Contains("vom Rand oben"));
        Assert.Contains(oben, f => f.Contains("an Band"));
        Assert.Contains(KopfRand.Fehler(Knopf(938, 0, 232, 92), 1280, 800, []), f => f.Contains("vom Rand oben"));
    }

    [Fact]
    public void BeruehrenUndUeberlappen_SindFunde_LeereNicht()
    {
        var k = Knopf(100, 100, 50, 20);
        Assert.Contains(KopfRand.Fehler(k, 800, 600, [new("Band", 0, 120, 800, 10)]), f => f.Contains("0 px an Band"));
        Assert.Contains(KopfRand.Fehler(k, 800, 600, [new("Text", 140, 110, 30, 10)]), f => f.Contains("ueberlappt Text"));
        Assert.Empty(KopfRand.Fehler(k, 800, 600, [new("leer", 110, 105, 0, 0)]));
        Assert.Empty(KopfRand.Fehler(k, 800, 600, [new("weit", 154, 100, 10, 10)]));
        Assert.Contains(KopfRand.Fehler(Knopf(760, 100, 37, 20), 800, 600, []), f => f.Contains("vom Rand rechts"));
    }
}
