using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 2, Meldung GU-104). Abnahmesatz: die runden Knoepfe des Spiels kosten je Bild nur noch einen
/// Aufruf an die Grafikkarte (vorher je Knopf 7 bis 94, zusammen rund 320 von 345 2D-Aufrufen) und sehen gleich aus wie bis A 1.67.9.
/// Der Knopf zeichnet dieselben Linien (<c>HudRund.Malen</c>) nur bei einer Aenderung in ein eigenes Bild. Hier: das Bild fasst alles,
/// was der Knopf zeichnet, es liegt Bildpunkt auf Bildpunkt wie Godot die Oberflaeche legt, und der Weg im Quelltext (ein Bild,
/// vormultipliziert, Gegenprobe direkt). Pixelvergleich und Zaehler belegt die Messung in GU-104 (Godot).
/// </summary>
public sealed class GodotKnopfBildTests
{
    private static string Quelle(string datei) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)).Replace("\r", "", StringComparison.Ordinal);

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.37)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(3.0)]
    public void Rand_FasstDenScheinGanz(double m)
    {
        // Schein wie HudRund.Malen: Ringe 1 Bildpunkt dick bei Halbmesser + 2 Punkte + x + 0,5, x von -2 Punkten bis unter 3 Sigma
        var sigma = 7 * m;
        var weitester = 0.0;
        for (var x = -2 * m; x < 3 * sigma; x += 1)
        {
            weitester = Math.Max(weitester, (2 * m) + x + 0.5 + 0.5);
        }
        var rand = KnopfBild.Rand(true, m);
        // dazu mindestens 1 Bildpunkt Glaettung
        Assert.True(rand >= weitester + 1, $"Massstab {m}: Rand {rand}, Schein reicht {weitester:0.00} hinaus");
        // nicht leuchtend: nur die Glaettung der Kanten
        Assert.Equal(2, KnopfBild.Rand(false, m));
    }

    [Fact]
    public void Groesse_KnopfRandUndBruchteil()
    {
        Assert.Equal((61, 61), KnopfBild.Groesse(56, 56, 2));
        Assert.Equal((84, 85), KnopfBild.Groesse(76.72, 77.2, 3));
        // Bild nie kleiner als Knopf + 2 Raender + 1 Bildpunkt fuer den Bruchteil
        foreach (var b in new[] { 10.0, 10.01, 10.99, 56, 76.72 })
        {
            var (w, _) = KnopfBild.Groesse(b, b, 4);
            Assert.True(w >= b + 9 && w < b + 10, $"{b} -> {w}");
        }
    }

    [Fact]
    public void Bruch_WieGodotDieOberflaecheLegt()
    {
        // Godot rundet jede Stufe zum Eltern-Teil (snap controls to pixels): 10,4 -> 10, 10,5 -> 11, 20,6 -> 21
        Assert.Equal(10, KnopfBild.Gelegt(10.4, true));
        Assert.Equal(11, KnopfBild.Gelegt(10.5, true));
        Assert.Equal(-3, KnopfBild.Gelegt(-3.5, true));
        Assert.Equal(10.4, KnopfBild.Gelegt(10.4, false));
        // gerundet liegt der Knopf immer auf ganzen Bildpunkten, auch wenn die ungerundete Summe einen Bruchteil hat (Fund GU-104:
        // mit der ungerundeten Lage lag das Bild bis zu einem halben Bildpunkt neben dem direkten Zeichnen, Abweichung bis 208 von 255)
        Assert.Equal(0, KnopfBild.Bruch([30.39, 20.11, 0.4], 0, true), 9);
        Assert.Equal(0.9, KnopfBild.Bruch([30.39, 20.11, 0.4], 0, false), 9);
        // eine Ebene mit Bruchteil verschiebt alles
        Assert.Equal(0.25, KnopfBild.Bruch([30.39], 100.25, true), 9);
    }

    [Fact]
    public void Quelltext_EinBildVormultipliziertMitGegenprobe()
    {
        var bild = Quelle("Haupt.HudBild.cs");
        var rund = Quelle("Haupt.HudRundBild.cs");
        var hud = Quelle("Haupt.SpielHud.cs");
        // im Spiel genau ein Aufruf: das Bild des Teils, mit der Mischung fuer vormultiplizierte Farben, ohne Glaettung beim Auflegen
        Assert.Contains("besitzer.DrawTextureRect(_brett.GetTexture()", bild, StringComparison.Ordinal);
        Assert.Contains("BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha", bild, StringComparison.Ordinal);
        Assert.Contains("besitzer.TextureFilter = CanvasItem.TextureFilterEnum.Nearest", bild, StringComparison.Ordinal);
        // das Bild entsteht nur bei einer Aenderung (Godot zeichnet es einmal: UpdateMode.Once), sonst ist es aus
        Assert.Contains("RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled", bild, StringComparison.Ordinal);
        Assert.Contains("if (voll != _stand)", bild, StringComparison.Ordinal);
        Assert.Contains("_brett.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;", bild, StringComparison.Ordinal);
        Assert.Contains("TransparentBg = true", bild, StringComparison.Ordinal);
        Assert.Contains("Malen?.Invoke(this);", bild, StringComparison.Ordinal);
        // dieselben Linien wie bis A 1.67.9: Malen zeichnet in das Bild oder (Gegenprobe, gedreht) direkt
        Assert.Contains("if (!AlsBild || Direkt)", rund, StringComparison.Ordinal);
        Assert.Contains("if (!_bild.Zeichnen(this, new Rect2(-rand, -rand, Size.X + (2 * rand), Size.Y + (2 * rand)), stand))", rund, StringComparison.Ordinal);
        // GU-105: Sticks (Ring immer, Knopf nur in Ruhe) ueber dasselbe Bild, Gegenprobe gilt mit
        Assert.Contains("if (!AlsBild || HudRund.Direkt)", hud, StringComparison.Ordinal);
        Assert.Contains("if (!ruhe || HudRund.Direkt)", hud, StringComparison.Ordinal);
        Assert.Contains("b.KnopfX == b.X && b.KnopfY == b.Y);", hud, StringComparison.Ordinal);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(hud + rund, "_bild \\?\\?= new HudBild\\(Malen\\);").Count);
        Assert.Contains("internal void Malen(CanvasItem c)", hud, StringComparison.Ordinal);
        Assert.DoesNotContain("public override void _Draw()\n    {\n        var d = Math.Min(Size.X, Size.Y);", hud, StringComparison.Ordinal);
        // Gegenprobe und Anordnen (Knoepfe werden um Bruchteile gezogen) direkt
        Assert.Contains("HudRund.Direkt = Arg(\"--hud-knoepfe-direkt\");", hud, StringComparison.Ordinal);
        Assert.Contains("AlsBild = false", Quelle("Haupt.Anordnen.cs"), StringComparison.Ordinal);
    }
}
