using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.0 (Weisung GU-09, Lenovo: ein durchsichtiges Haus halbiert die Bilder/s). Godot (Compatibility) laesst den Tiefen-Vorpass fuer
/// Mali, Adreno, PowerVR und Apple weg und zeichnet ihn nur, wenn eine undurchsichtige Flaeche in den Schablonenpuffer schreibt. Die
/// Durchsicht-Variante bekommt darum genau diese Zeile; geprueft: Zeile direkt nach render_mode, einmal, ohne render_mode unveraendert,
/// das Spiel setzt sie (nur die Gegenprobe --durch-ohne-vorpass laesst sie weg), und der Rang -128 wird je Bild wieder gesetzt
/// (GrafikAnwenden setzt allen Materialien 0). Gegenprobe: Variante wie bis A 1.65.0 (ohne Zeile) ist rot. Seit GU-12 Punkt 2 nur auf den
/// Chips, fuer die Godot den Vorpass abschaltet (Godots Liste zur Laufzeit, <see cref="DurchRaster.VorpassNoetig"/>); am PC bleibt die Variante wie vorher.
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
        // A 1.66.1 (GU-29): Rang je Weg der Mess-Fassung, Weg 1 (ohne Messung) vorn
        Assert.Contains("var rang = weg.RangVorn ? DurchRaster.Rang : 0;", quelle, StringComparison.Ordinal);
        Assert.Contains("if (d.RenderPriority != rang)", quelle, StringComparison.Ordinal);
        Assert.False(Gesetzt(quelle.Replace("code = DurchRaster.MitVorpass(code);", "", StringComparison.Ordinal)));
    }

    private static bool Gesetzt(string quelle) =>
        quelle.Contains("var vorpass = wegVorpass && VorpassFuerDurchsicht();", StringComparison.Ordinal)
        && quelle.Contains("if (vorpass)\n        {\n            code = DurchRaster.MitVorpass(code);", StringComparison.Ordinal);

    /// <summary>Godots Vorgabe fuer <c>rendering/driver/depth_prepass/disable_for_vendors</c> (4.6.3 und 4.8 gleich, servers/rendering/rendering_server.cpp; 4.8: Zeile 3738).</summary>
    private const string GodotListe = "PowerVR,Mali,Adreno,Apple";

    [Theory]
    [InlineData("opengl3_es", "Mali-G57 MC2", true, GodotListe, true)]
    [InlineData("opengl3_es", "Adreno (TM) 610", true, GodotListe, true)]
    [InlineData("opengl3_es", "PowerVR Rogue GE8320", true, GodotListe, true)]
    [InlineData("opengl3", "Apple M1", true, GodotListe, true)]
    [InlineData("opengl3", "mali-g52 (klein geschrieben)", true, GodotListe, true)]
    [InlineData("opengl3", "Mali-G52", true, " Mali , ,", true)]
    [InlineData("opengl3", "llvmpipe (LLVM 19.1.1, 256 bits)", true, GodotListe, false)]
    [InlineData("opengl3", "NVIDIA GeForce RTX 3060/PCIe/SSE2", true, GodotListe, false)]
    [InlineData("opengl3_angle", "ANGLE (Intel, Intel(R) UHD Graphics 620 Direct3D11)", true, GodotListe, false)]
    [InlineData("opengl3", "NVIDIA GeForce RTX 3060", false, GodotListe, true)]
    [InlineData("opengl3", "Mali-G57", true, "", false)]
    [InlineData("vulkan", "Mali-G57 MC2", true, GodotListe, false)]
    [InlineData("metal", "Apple M1", true, GodotListe, false)]
    [InlineData("d3d12", "Adreno X1-85", true, GodotListe, false)]
    public void VorpassNoetig_WieGodot(string treiber, string adapter, bool an, string liste, bool soll) =>
        Assert.Equal(soll, DurchRaster.VorpassNoetig(treiber, adapter, an, liste));

    [Fact]
    public void Liste_AusGodotGelesen_NichtDoppelt_GegenprobeImmer()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.Durchsicht.cs")).Replace("\r", "", StringComparison.Ordinal);
        Assert.Contains("ProjectSettings.GetSetting(\"rendering/driver/depth_prepass/disable_for_vendors\"", quelle, StringComparison.Ordinal);
        Assert.Contains("ProjectSettings.GetSetting(\"rendering/driver/depth_prepass/enable\"", quelle, StringComparison.Ordinal);
        Assert.Contains("RenderingServer.GetVideoAdapterName()", quelle, StringComparison.Ordinal);
        Assert.Contains("RenderingServer.GetCurrentRenderingDriverName()", quelle, StringComparison.Ordinal);
        // die Liste der Chips steht nirgends im eigenen Code (nur Godot pflegt sie)
        foreach (var datei in new[] { quelle, File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine", "Logik", "DurchRaster.cs")) })
        {
            Assert.DoesNotContain("\"Mali", datei, StringComparison.Ordinal);
            Assert.DoesNotContain("\"Adreno", datei, StringComparison.Ordinal);
        }
        Assert.DoesNotContain("disable_for_vendors", File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "project.godot")), StringComparison.Ordinal);
        // Gegenprobe: der Stand GU-09 (Zeile immer, auch am PC) faellt durch
        Assert.False(Gesetzt(quelle.Replace("var vorpass = wegVorpass && VorpassFuerDurchsicht();", "var vorpass = wegVorpass && !Arg(\"--durch-ohne-vorpass\");", StringComparison.Ordinal)));
        Assert.False(DurchRaster.VorpassNoetig("opengl3", "llvmpipe (LLVM 19.1.1, 256 bits)", true, GodotListe));
    }
}
