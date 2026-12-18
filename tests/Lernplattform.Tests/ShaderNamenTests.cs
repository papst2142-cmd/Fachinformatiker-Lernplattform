using System.Text.RegularExpressions;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5b (A 1.50.0), selbst gefunden: der Shader des Uferrands nannte eine Variable <c>mat2</c>; das ist in GLSL ein
/// eingebauter Typ (2x2-Matrix), der Treiber lehnt den ganzen Pixel-Shader ab und das 3D-Bild bleibt leer. Die Unit-Tests
/// uebersetzen keinen Shader, darum prueft dieser Test die Quelltexte: keine Variable traegt einen reservierten Namen von GLSL.
/// </summary>
public sealed partial class ShaderNamenTests
{
    /// <summary>Reservierte Woerter von GLSL 3.30 / ES 3.00, die als Name einer Variablen naheliegen.</summary>
    private static readonly HashSet<string> Reserviert = new(StringComparer.Ordinal)
    {
        "mat2", "mat3", "mat4", "mat2x2", "mat2x3", "mat2x4", "mat3x2", "mat3x3", "mat3x4", "mat4x2", "mat4x3", "mat4x4",
        "vec2", "vec3", "vec4", "ivec2", "ivec3", "ivec4", "bvec2", "bvec3", "bvec4", "uvec2", "uvec3", "uvec4",
        "sampler2D", "sampler3D", "samplerCube", "input", "output", "common", "partition", "active", "filter", "sample",
        "smooth", "flat", "layout", "centroid", "invariant", "precision", "lowp", "mediump", "highp", "uniform", "in", "out",
        "inout", "attribute", "varying", "const", "struct", "switch", "case", "default", "discard", "return", "void", "bool",
        "int", "uint", "float", "double", "true", "false", "long", "short", "half", "fixed", "unsigned", "superp", "inline",
        "noinline", "volatile", "public", "static", "extern", "external", "interface", "namespace", "using", "class", "union",
        "enum", "typedef", "template", "this", "packed", "goto", "asm", "cast", "sizeof", "resource", "row_major", "subroutine",
    };

    [GeneratedRegex(@"\b(?:int|uint|float|bool|vec[234]|ivec[234]|mat[234])\s+([A-Za-z_][A-Za-z0-9_]*)\s*(?:=|;|\[)")]
    private static partial Regex Erklaerung();

    /// <summary>Namen aller in einem Quelltext erklaerten Variablen mit reserviertem Namen.</summary>
    internal static List<string> Funde(string quelle) =>
        [.. Erklaerung().Matches(quelle).Select(m => m.Groups[1].Value).Where(Reserviert.Contains)];

    [Fact]
    public void KeineVariable_MitReserviertemNamen()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");
        // Umstieg Godot (GU-02): die Shader-Quellen der Stadt liegen in der Engine (StadtShaderQuellen.cs)
        var dateien = Directory.GetFiles(ordner, "*.cs").Append(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"))
            .Where(d => File.ReadAllText(d).Contains("\"\"\"", StringComparison.Ordinal)).ToList();
        Assert.Contains(dateien, d => d.EndsWith("StadtShaderQuellen.cs", StringComparison.Ordinal));
        foreach (var d in dateien)
        {
            var funde = Funde(File.ReadAllText(d));
            Assert.True(funde.Count == 0, Path.GetFileName(d) + ": " + string.Join(", ", funde));
        }
    }

    /// <summary>Gegenprobe: die alte Zeile des Uferrands wird erkannt, ein gueltiger Name nicht.</summary>
    [Fact]
    public void Gegenprobe_AlterFundWirdErkannt()
    {
        Assert.Equal(["mat2"], Funde("int mat2 = -1;"));
        Assert.Equal(["sample"], Funde("vec3 sample = vec3(0.0);"));
        Assert.Empty(Funde("int matAussen = -1; float anteil = 0.0;"));
    }
}
