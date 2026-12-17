using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.0 (Weisung GU-09, Lenovo: ein durchsichtiges Haus halbiert die Bilder/s). Godot (Compatibility) laesst den Tiefen-Vorpass fuer
/// Mali, Adreno, PowerVR und Apple weg und zeichnet ihn nur, wenn eine undurchsichtige Flaeche in den Schablonenpuffer schreibt. Die
/// Durchsicht-Variante bekommt darum genau diese Zeile; geprueft: Zeile direkt nach render_mode, einmal, ohne render_mode unveraendert,
/// das Spiel setzt sie (nur die Gegenprobe --durch-ohne-vorpass laesst sie weg), und der Rang -128 wird je Bild wieder gesetzt
/// (GrafikAnwenden setzt allen Materialien 0). Gegenprobe: Variante wie bis A 1.65.0 (ohne Zeile) ist rot.
/// </summary>
public sealed class GodotDurchsichtVorpassTests
{
    private const string Shader = "shader_type spatial;\nrender_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;\nconst float uDurch = 1.0;\nvoid fragment() {\n    ALBEDO = vec3(1.0);\n}\n";

    [Fact]
    public void MitVorpass_NachRenderMode_Einmal()
    {
        var neu = DurchRaster.MitVorpass(Shader);
        Assert.Contains("depth_draw_opaque;\n" + DurchRaster.Vorpass + "const float uDurch", neu, StringComparison.Ordinal);
        Assert.Equal(neu, DurchRaster.MitVorpass(neu));
        Assert.Equal(1, neu.Split(DurchRaster.Vorpass).Length - 1);
        Assert.Equal("shader_type spatial;\nvoid fragment() {}\n", DurchRaster.MitVorpass("shader_type spatial;\nvoid fragment() {}\n"));
        Assert.StartsWith("stencil_mode write", DurchRaster.Vorpass, StringComparison.Ordinal);
    }

    [Fact]
    public void Spiel_SetztVorpass_UndRangJeBild_GegenprobeAlt()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.Durchsicht.cs")).Replace("\r", "", StringComparison.Ordinal);
        Assert.True(Gesetzt(quelle));
        Assert.Contains("if (d.RenderPriority != DurchRaster.Rang)", quelle, StringComparison.Ordinal);
        Assert.False(Gesetzt(quelle.Replace("code = DurchRaster.MitVorpass(code);", "", StringComparison.Ordinal)));
    }

    private static bool Gesetzt(string quelle) =>
        quelle.Contains("if (!Arg(\"--durch-ohne-vorpass\"))\n        {\n            code = DurchRaster.MitVorpass(code);", StringComparison.Ordinal);
}
