using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.53.1 (Weisungen P12-695, P12-697, Lenovo TB311FU: 40-48 ms Grafikkarte je Bild): B1 = die Jahreszeit steht fest im
/// Pixel-Shader (je Jahreszeit ein Programm, kein Uniform uJz mehr, der Uebersetzer laesst den Code der anderen Jahreszeiten weg);
/// B2 (Haeuser vor Boden gezeichnet) galt der alten 3D-Darstellung und ist mit ihr weggefallen (A 1.67.1; Godot sortiert selbst). B1 aendert kein Bild (Pixelvergleich alt gegen neu, OpenGL und Vulkan, vier Jahreszeiten, Tag und Nacht:
/// 30 von 30 gleich, Meldung P12-411). Die Tests lesen den Quelltext; je Regel eine Gegenprobe mit dem alten Stueck.
/// </summary>
public class ShaderJahreszeitTests
{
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
        foreach (var datei in new[] { "Lernplattform.GodotEngine", "Lernplattform.Godot/src", "Stadtbau.Godot/src" }
            .SelectMany(o => Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", o), "*.cs", SearchOption.AllDirectories)).Append(engineQuelle))
        {
            var stellen = JahreszeitAlsUniform(File.ReadAllText(datei));
            Assert.True(stellen.Count == 0, Path.GetFileName(datei) + ": " + string.Join(", ", stellen));
        }
        // Gegenprobe: so stand es bis A 1.52.0 im Shader und beim Binden der Jahreszeit
        Assert.Equal(3, JahreszeitAlsUniform("uniform float uJz;\nint jz = int(uJz + 0.5);\ngl.Uniform1f(gl.GetUniformLocationString(p, \"uJz\"), jz);").Count);
    }
}
