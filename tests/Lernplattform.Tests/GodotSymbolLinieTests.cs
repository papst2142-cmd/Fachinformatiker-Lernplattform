using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GU-13 Fund F1 (Bild 08/12: Ich-Sicht auf 50 % im Godot-Spiel nur ein heller Fleck): der Grund des Knopfs ist in App und
/// Godot gleich (Kartenfarbe 50 %, Rand Textfarbe 55 %, je unabhaengig von der Groesse), aber Godot zeichnete die Linien kleiner
/// Symbole bis doppelt so dick wie die App (mindestens 1 Bildpunkt Kern + 1 Saum + runde Kappen), das Auge lief zu. Abnahmesatz:
/// jede Symbol-Linie ist in Godot so dick wie in der App (Abweichung hoechstens 0,5 Bildpunkte, unter 1 Bildpunkt 1 Bildpunkt),
/// bei jeder Knopfgroesse; ab 2 Bildpunkten echter Dicke bleibt alles wie bisher (abgenommene Bilder GP-64).
/// </summary>
public sealed class GodotSymbolLinieTests
{
    /// <summary>Alte Regel bis GU-13 (Gegenprobe).</summary>
    private static (float Breite, bool Kappen) Alt(double dicke, double k) => ((float)Math.Max(1, (dicke * k) - 1), true);

    // Massstab k = Symbolgroesse / 24, Symbol = Knopf - 12 (wie die App: Viewbox mit Rand 6); Knoepfe 23 (Ich 50 %) bis 84 Punkte
    private static IEnumerable<double> Massstaebe() => Enumerable.Range(23, 62).Select(d => (d - 12) / 24.0);

    private static readonly double[] Dicken = [1.4, 1.6, 1.99, 2, 2.2, 2.4, 7.5 * 0.24, 7.5 * 0.24 * 1.3];

    [Fact]
    public void JedeLinie_SoDickWieInDerApp()
    {
        foreach (var k in Massstaebe())
        {
            foreach (var dicke in Dicken)
            {
                var echt = dicke * k;
                var sichtbar = SpielHudSymbole.Sichtbar(SpielHudSymbole.Linie(dicke, k));
                var soll = Math.Max(1, echt);
                Assert.True(Math.Abs(sichtbar - soll) <= 0.5 + 1e-9, $"Dicke {dicke} k {k:0.###}: sichtbar {sichtbar:0.##} statt {soll:0.##}");
            }
        }
    }

    [Fact]
    public void AbZweiBildpunkten_WieBisher()
    {
        foreach (var k in Massstaebe())
        {
            foreach (var dicke in Dicken.Where(d => d * k >= 2))
            {
                Assert.Equal(Alt(dicke, k), SpielHudSymbole.Linie(dicke, k));
            }
        }
        // Standardknopf 46 Punkte (Ich-Sicht 100 %): Auge unveraendert
        Assert.Equal(Alt(2.2, 34 / 24.0), SpielHudSymbole.Linie(2.2, 34 / 24.0));
    }

    [Fact]
    public void IchSicht50_AugeOffen_Gegenprobe()
    {
        // Ich-Sicht 50 %: Knopf 23, Symbol 11, Umriss 2,2 -> echt 1,01 Bildpunkte (App)
        const double k = 11 / 24.0;
        var neu = SpielHudSymbole.Linie(2.2, k);
        Assert.Equal((-1f, false), neu);
        Assert.Equal(1, SpielHudSymbole.Sichtbar(neu));
        // Gegenprobe: die alte Regel zeichnet 1 + Saum + Kappen = 2 Bildpunkte, fast doppelt so dick wie die App (Fleck)
        var alt = Alt(2.2, k);
        Assert.True(SpielHudSymbole.Sichtbar(alt) - (2.2 * k) > 0.5, "Gegenprobe muesste zu dick sein");
        Assert.True(alt.Kappen);
    }
}
