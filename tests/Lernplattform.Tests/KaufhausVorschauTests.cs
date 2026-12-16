using Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.65.0 (Weisung P12-937 F2): die Vorschau „Ansehen“ im Kaufhaus zeigt die Vorderseite. Die Figur pendelt um das Gesicht
/// (0 Grad = Gesicht zur Kamera) statt sich rundum zu drehen; die Figurpruefung (FigurVorschauPruefung) misst es zusaetzlich an der
/// echten Figur je Koerper und Outfit. Gegenprobe: die Drehung rundum (Stand bis A 1.64.0) zeigt den Ruecken.
/// </summary>
public class KaufhausVorschauTests
{
    [Fact]
    public void Kaufhaus_Pendelt_UmDieVorderseite()
    {
        var max = 0f;
        for (var t = 0.0; t <= 120.0; t += 0.05)
        {
            var r = FigurDreh.Richtung(true, t);
            max = Math.Max(max, Math.Abs((((r % 360f) + 540f) % 360f) - 180f));
        }
        Assert.True(max <= 45f, $"bis {max} Grad");
        Assert.True(max >= 30f, "pendelt sichtbar");
        Assert.Equal(0f, FigurDreh.Richtung(true, 0));
        // Gegenprobe: rundum zeigt den Ruecken (180 Grad) innerhalb einer Umdrehung
        Assert.Contains(Enumerable.Range(0, 240).Select(i => FigurDreh.Richtung(false, i * 0.05)), r => Math.Abs(r - 180f) < 3f);
        // das Kaufhaus nutzt das Pendeln, Figur-Anlage und Schrank drehen weiter rundum (Vorgabe)
        Assert.True(new FigurDreh(null, vornPendeln: true).VornPendeln);
        Assert.False(new FigurDreh(null).VornPendeln);
    }
}
