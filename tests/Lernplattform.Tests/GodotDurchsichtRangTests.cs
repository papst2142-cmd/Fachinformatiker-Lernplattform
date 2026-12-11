using System.Text.RegularExpressions;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.59.1 (Weisung P12-863 Punkt 1, Sammelliste 579, Lenovo 26 B/s mit Durchsicht). Abnahmesatz: ein durchsichtiges Haus kostet am
/// Lenovo keinen spuerbaren Einbruch gegen dieselbe Stelle ohne; das Bild bleibt gleich. Hier pruefbar: die Durchsicht-Variante wird
/// vor allen undurchsichtigen Flaechen gezeichnet (Rang -128, lokal bildgleich gemessen), und das Spiel misst am Geraet die GPU-Zeit mit
/// und ohne Durchsicht fuer den Problembericht (der Container hat keine Mali-Grafikkarte).
/// </summary>
public sealed partial class GodotDurchsichtRangTests
{
    private static string Quelle(string datei) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)).Replace("\r", "", StringComparison.Ordinal);

    [GeneratedRegex(@"private ShaderMaterial\? DurchFuer\(Material\? vorher\)\s*\{(?<k>.*?)\n    \}\n", RegexOptions.Singleline)]
    private static partial Regex DurchFuerRumpf();

    /// <summary>Setzt DurchFuer den Rang an der Variante, bevor sie gemerkt wird?</summary>
    internal static bool RangGesetzt(string durchsicht) =>
        DurchFuerRumpf().Match(durchsicht) is { Success: true } m && m.Groups["k"].Value.Contains("d.RenderPriority = DurchRaster.Rang;", StringComparison.Ordinal);

    [Fact]
    public void DurchsichtVariante_ZuerstGezeichnet()
    {
        Assert.Equal(-128, DurchRaster.Rang);
        Assert.True(RangGesetzt(Quelle("Haupt.Durchsicht.cs")));
    }

    /// <summary>Gegenprobe: DurchFuer wie bis A 1.58.3 (ohne Rang) ist rot.</summary>
    [Fact]
    public void Gegenprobe_OhneRang_Rot()
    {
        const string Alt = "    private ShaderMaterial? DurchFuer(Material? vorher)\n    {\n        d = (ShaderMaterial)quelle.Duplicate();\n        d.SetShaderParameter(\"uDurch\", 1f);\n        return d;\n    }\n";
        Assert.False(RangGesetzt(Alt));
        Assert.True(RangGesetzt(Alt.Replace("d.SetShaderParameter(\"uDurch\", 1f);", "d.SetShaderParameter(\"uDurch\", 1f);\n        d.RenderPriority = DurchRaster.Rang;", StringComparison.Ordinal)));
    }

    /// <summary>Messung am Geraet: jedes Bild geht mit "Durchsicht ja/nein" in den Bericht.</summary>
    [Fact]
    public void Bericht_MisstGpuMitUndOhneDurchsicht()
    {
        Assert.Contains("_bildLog.Durchsicht.Aufnehmen(DurchsichtZahl > 0, gpuMs);", Quelle("Haupt.Bericht.cs"), StringComparison.Ordinal);
        var b = new GodotBildLog();
        Assert.DoesNotContain("Durchsicht GPU", b.Text(), StringComparison.Ordinal);
        for (var i = 0; i < 100; i++)
        {
            b.Durchsicht.Aufnehmen(true, i < 50 ? 30 : 40);
            b.Durchsicht.Aufnehmen(false, 20);
            b.Durchsicht.Aufnehmen(false, -1);
        }
        Assert.Contains("Durchsicht GPU ms: mit Mitte 30.0, 95 % 40.0 (100 Bilder); ohne Mitte 20.0, 95 % 20.0 (100 Bilder)", b.Text(), StringComparison.Ordinal);
    }
}
