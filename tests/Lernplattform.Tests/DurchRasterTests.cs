using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.3, Sammelliste 579 (Weisung P12-844, Nico Frage 1 = b): Durchsicht im Godot-Teil mit Raster 4x4 statt Schachbrett 1x1.
/// Geprueft: der Shader-Block ersetzt den alten, die Haelfte der Pixel faellt weg, jedes ausgerichtete 2x2-Feld (kleinster
/// Rechenblock der Grafikkarte) faellt ganz oder gar nicht weg; Gegenprobe: das alte Schachbrett teilt jedes 2x2-Feld.
/// Die App bleibt beim Schachbrett 1x1.
/// </summary>
public sealed class DurchRasterTests
{
    private const string Shader = "shader_type spatial;\nconst float uDurch = 1.0;\nvoid fragment() {\n    ALBEDO = vec3(1.0);\n}\n";

    [Fact]
    public void Einsetzen_ErsetztAltenBlock_UndSetztEinWoKeiner()
    {
        var mitAlt = Shader.Replace("void fragment() {\n", "void fragment() {\n" + DurchRaster.AlterBlock, StringComparison.Ordinal);
        var neu = DurchRaster.Einsetzen(mitAlt);
        Assert.Contains(DurchRaster.Block, neu, StringComparison.Ordinal);
        Assert.DoesNotContain(DurchRaster.AlterBlock, neu, StringComparison.Ordinal);
        Assert.Equal(neu, DurchRaster.Einsetzen(Shader));
        Assert.Equal(neu, DurchRaster.Einsetzen(neu));
        Assert.Equal(neu, DurchRaster.Einsetzen(mitAlt.Replace("\n", "\r\n", StringComparison.Ordinal)));
    }

    [Fact]
    public void Raster_HalbWeg_Bloecke2x2Ganz_GegenprobeSchachbrett()
    {
        Assert.Contains("* 0.25", DurchRaster.Block, StringComparison.Ordinal);
        Assert.Equal(4, DurchRaster.Feld);
        var weg = 0;
        var geteilt = 0;
        var geteiltAlt = 0;
        for (var y = 0; y < 64; y += 2)
        {
            for (var x = 0; x < 64; x += 2)
            {
                var n = 0;
                var nAlt = 0;
                for (var i = 0; i < 4; i++)
                {
                    var (px, py) = (x + (i % 2), y + (i / 2));
                    // gleiche Rechnung wie im Shader-Block: mod(floor(x * 0.25) + floor(y * 0.25), 2.0) < 0.5
                    var shader = (Math.Floor((px + 0.5) * 0.25) + Math.Floor((py + 0.5) * 0.25)) % 2.0 < 0.5;
                    Assert.Equal(shader, DurchRaster.Weg(px, py));
                    n += DurchRaster.Weg(px, py) ? 1 : 0;
                    nAlt += (px + py) % 2 == 0 ? 1 : 0;
                }
                weg += n;
                geteilt += n is 1 or 2 or 3 ? 1 : 0;
                geteiltAlt += nAlt is 1 or 2 or 3 ? 1 : 0;
            }
        }
        Assert.Equal(64 * 64 / 2, weg);
        Assert.Equal(0, geteilt);
        Assert.Equal(32 * 32, geteiltAlt);
    }

    [Fact]
    public void App_BleibtSchachbrett1x1()
    {
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        Assert.Contains("mod(floor(gl_FragCoord.x) + floor(gl_FragCoord.y), 2.0) < 0.5", app, StringComparison.Ordinal);
    }
}
