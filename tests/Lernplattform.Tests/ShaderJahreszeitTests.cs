using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.53.1 (Weisungen P12-695, P12-697, Lenovo TB311FU: 40-48 ms Grafikkarte je Bild): B1 = die Jahreszeit steht fest im
/// Pixel-Shader (je Jahreszeit ein Programm, kein Uniform uJz mehr, der Uebersetzer laesst den Code der anderen Jahreszeiten weg);
/// B2 = draussen zeichnet das Bild die Haeuser vor Boden, Kacheln und Gruen (der Tiefentest verwirft die verdeckten Bildpunkte vor
/// dem Pixel-Shader). Beides aendert kein Bild (Pixelvergleich alt gegen neu, OpenGL und Vulkan, vier Jahreszeiten, Tag und Nacht:
/// 30 von 30 gleich, Meldung P12-411). Die Tests lesen den Quelltext; je Regel eine Gegenprobe mit dem alten Stueck.
/// </summary>
public class ShaderJahreszeitTests
{
    private static string Spielordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");

    private static string Lies(string datei) => File.ReadAllText(Path.Combine(Spielordner, datei));

    /// <summary>Stellen, an denen die Jahreszeit erst beim Zeichnen aus einem Uniform kommt.</summary>
    private static List<string> JahreszeitAlsUniform(string quelle) =>
        [.. Regex.Matches(quelle, @"uniform\s+float\s+uJz\b|int\s+jz\s*=\s*int\(uJz|""uJz""").Select(m => m.Value)];

    [Fact]
    public void B1_JahreszeitFestImShader_KeinUniform()
    {
        // Umstieg Godot (GU-02): die Shader-Quellen liegen in der Engine (StadtShaderQuellen.cs)
        var engineQuelle = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs");
        var shader = File.ReadAllText(engineQuelle);
        Assert.Contains("const int jz = JZ;", shader, StringComparison.Ordinal);
        Assert.Contains("\"#define JZ \"", shader, StringComparison.Ordinal);
        foreach (var datei in Directory.GetFiles(Spielordner, "*.cs", SearchOption.AllDirectories).Append(engineQuelle))
        {
            var stellen = JahreszeitAlsUniform(File.ReadAllText(datei));
            Assert.True(stellen.Count == 0, Path.GetFileName(datei) + ": " + string.Join(", ", stellen));
        }
        // Gegenprobe: so stand es bis A 1.52.0 im Shader und beim Binden der Jahreszeit
        Assert.Equal(3, JahreszeitAlsUniform("uniform float uJz;\nint jz = int(uJz + 0.5);\ngl.Uniform1f(gl.GetUniformLocationString(p, \"uJz\"), jz);").Count);
    }

    /// <summary>Vulkan: zu jeder Art (Stadt, Autos, Saetze; mit und ohne Texturen) je Jahreszeit ein eingebautes SPIR-V (24), dazu seit B3 je Jahreszeit die Teilprogramme Boden/Haus/Baum fuer Stadt und Saetze (24).</summary>
    [Fact]
    public void B1_SpirvJeJahreszeit()
    {
        var quellen = Lies(Path.Combine("Vulkan", "VulkanShaderQuellen.cs"));
        Assert.Contains("for (var jz = 0; jz < 4; jz++)", quellen, StringComparison.Ordinal);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner, "Vulkan", "spirv", "programme.json")));
        var programme = json.RootElement.GetProperty("programme").EnumerateObject().ToList();
        Assert.Equal(48, programme.Count);
        // je Ecken-Shader acht Pixel-Shader (vier Jahreszeiten mit und ohne Texturen); Stadt und Saetze je Jahreszeit
        // zusaetzlich die drei Teilprogramme (B3), Autos nicht
        Assert.Equal([8, 20, 20], programme.GroupBy(p => p.Value.GetProperty("ecke").GetString()).Select(g => g.Count()).Order().ToArray());
        // Gegenprobe: ein Programm je Art wie bis A 1.52.0 waeren 6
        Assert.NotEqual(6, programme.Count);
    }

    /// <summary>Reihenfolge im Bild draussen: Haeuser vor Kacheln, fester Flaeche und Gruen.</summary>
    internal static bool HaeuserZuerst(string bildZeichnen)
    {
        var teil = bildZeichnen[bildZeichnen.IndexOf("private static void SzeneZeichnen", StringComparison.Ordinal)..];
        var haeuser = teil.IndexOf("s.Haeuser(", StringComparison.Ordinal);
        return haeuser >= 0 && new[] { "s.KachelnZeichnen(", "s.Fest(l.Flaeche!", "s.Fest(gruen" }
            .All(t => teil.IndexOf(t, StringComparison.Ordinal) is var i && i > haeuser);
    }

    [Fact]
    public void B2_HaeuserVorDemBoden()
    {
        var quelle = Lies("StadtFlaeche.BildZeichnen.cs");
        Assert.True(HaeuserZuerst(quelle), "Haeuser kommen nicht vor dem Boden");
        Assert.Contains("Gegenprobe.Ohne(\"P695B2\")", quelle, StringComparison.Ordinal);
        // Gegenprobe: Reihenfolge bis A 1.52.0 (Haeuser zuletzt)
        Assert.False(HaeuserZuerst("private static void SzeneZeichnen(IZeichenSchicht s, BildLage l)\n{\n s.KachelnZeichnen(sichtProj);\n s.Fest(gruen, sichtProj);\n s.Haeuser(l.FernBild, sichtProj);\n}"));
    }
}
