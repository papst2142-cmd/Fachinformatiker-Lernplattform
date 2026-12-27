using System.Text.RegularExpressions;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.9 (Weisung GU-45br, Nico 25.12.2026 20:53 MEZ "im Kern beheben"; ersetzt die Rang-Tests von A 1.59.1). Abnahmesatz: die
/// Durchsicht kommt ohne discard aus (Godots eigener Durchgang fuer Durchsichtiges mit ALPHA 0/1), mit denselben Feldern wie bis
/// A 1.67.8, die Tiefe schreibt das Haus sofort, in den freien Feldern rechnet das Programm nichts; ein fester Weg, keine
/// Mess-Fassung mehr. Gleiches Bild belegt <c>bilderprobe.sh durchsicht</c> (Godot), hier die Text-Regel und die Gegenproben.
/// </summary>
public sealed partial class GodotDurchsichtOhneDiscardTests
{
    private static string Quelle(string datei) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)).Replace("\r", "", StringComparison.Ordinal);

    private const string Haus =
        "shader_type spatial;\nrender_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;\nuniform float uDurch;\n" +
        "float f(float x) { if (x > 1.0) { return 1.0; } return x; }\n" +
        "void fragment() {\n" + DurchRaster.AlterBlock +
        "    // Kommentar mit Klammer }\n    vec3 a = vec3(f(1.0));\n    if (a.x > 0.5) { a = vec3(0.5); }\n    ALBEDO = a;\n}\n" +
        "void vertex() {\n    VERTEX = VERTEX;\n}\n";

    [Fact]
    public void OhneDiscard_AlphaBlock_RumpfImElse_TiefeImmer()
    {
        var neu = DurchRaster.OhneDiscard(Haus);
        Assert.DoesNotContain("discard", neu, StringComparison.Ordinal);
        Assert.Contains("void fragment() {\n" + DurchRaster.AlphaBlock + "    // Kommentar mit Klammer }\n", neu, StringComparison.Ordinal);
        Assert.Contains("    ALBEDO = a;\n" + DurchRaster.AlphaEnde + "}\nvoid vertex() {\n    VERTEX = VERTEX;\n}\n", neu, StringComparison.Ordinal);
        Assert.Contains("render_mode unshaded, cull_disabled, fog_disabled, depth_draw_always;", neu, StringComparison.Ordinal);
        Assert.DoesNotContain("depth_draw_opaque", neu, StringComparison.Ordinal);
        // gleiche Felder wie der Block mit discard (DurchRaster.Weg)
        Assert.Contains("mod(floor(FRAGCOORD.x * 0.25) + floor(FRAGCOORD.y * 0.25), 2.0) < 0.5", DurchRaster.AlphaBlock, StringComparison.Ordinal);
        Assert.Contains("mod(floor(FRAGCOORD.x * 0.25) + floor(FRAGCOORD.y * 0.25), 2.0) < 0.5", DurchRaster.Block, StringComparison.Ordinal);
        // einmal reicht, auch mit Windows-Zeilenenden; ohne Block (Festwerte mit uDurch 0) kommt er an den Anfang
        Assert.Equal(neu, DurchRaster.OhneDiscard(neu));
        Assert.Equal(neu, DurchRaster.OhneDiscard(Haus.Replace("\n", "\r\n", StringComparison.Ordinal)));
        Assert.Equal(neu, DurchRaster.OhneDiscard(Haus.Replace(DurchRaster.AlterBlock, "", StringComparison.Ordinal)));
        Assert.Equal(neu, DurchRaster.OhneDiscard(DurchRaster.Einsetzen(Haus)));
    }

    [Fact]
    public void OhneDiscard_Gegenproben()
    {
        // ohne fragment() oder mit unpaarigen Klammern unveraendert (nie ein halber Umbau)
        const string OhneFragment = "shader_type spatial;\nvoid vertex() {\n}\n";
        Assert.Equal(OhneFragment, DurchRaster.OhneDiscard(OhneFragment));
        var kaputt = Haus.Replace("    ALBEDO = a;\n}\n", "    ALBEDO = a;\n", StringComparison.Ordinal).Replace("void vertex() {\n    VERTEX = VERTEX;\n}\n", "", StringComparison.Ordinal);
        Assert.Equal(kaputt.Replace("\r", "", StringComparison.Ordinal).Replace(DurchRaster.AlterBlock, "", StringComparison.Ordinal), DurchRaster.OhneDiscard(kaputt));
        // ohne depth_draw in render_mode: kommt dazu
        Assert.Contains("render_mode unshaded, depth_draw_always;", DurchRaster.OhneDiscard(Haus.Replace("unshaded, cull_disabled, fog_disabled, depth_draw_opaque", "unshaded", StringComparison.Ordinal)), StringComparison.Ordinal);
        // der Weg bis A 1.67.8 hat discard (Gegenprobe --durch-discard)
        Assert.Contains("discard", DurchRaster.Einsetzen(Haus), StringComparison.Ordinal);
    }

    [GeneratedRegex(@"private ShaderMaterial\? DurchFuer\(Material\? vorher\)\s*\{(?<k>.*?)\n    \}\n", RegexOptions.Singleline)]
    private static partial Regex DurchFuerRumpf();

    [Fact]
    public void Spiel_EinFesterWeg_OhneMessFassung()
    {
        var d = Quelle("Haupt.Durchsicht.cs");
        Assert.Contains("code = DurchDiscard ? DurchRaster.Einsetzen(code) : DurchRaster.OhneDiscard(code);", d, StringComparison.Ordinal);
        Assert.Contains("private bool DurchDiscard => _durchDiscard ??= Arg(\"--durch-discard\");", d, StringComparison.Ordinal);
        Assert.Contains("private int DurchRang => DurchDiscard ? DurchRaster.Rang : 0;", d, StringComparison.Ordinal);
        Assert.Contains("d.RenderPriority = DurchRang;", DurchFuerRumpf().Match(d).Groups["k"].Value, StringComparison.Ordinal);
        foreach (var weg in new[] { "DurchWege", "Vorpass", "LochSetzen", "DurchBildAnteil" })
        {
            Assert.DoesNotContain(weg + "(", d, StringComparison.Ordinal);
        }
        // Messeinrichtungen raus (Nico 25.12.2026 20:53 MEZ): keine Dateien, keine Aufrufe
        foreach (var datei in new[] { "Haupt.GpuUhr.cs", "Haupt.DurchAnzeige.cs", "Haupt.GucklochProbe.cs", "Logik/DurchWege.cs" })
        {
            Assert.False(File.Exists(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)), datei);
        }
        Assert.False(File.Exists(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine", "GpuUhrGl.cs")));
        var haupt = Quelle("Haupt.cs") + Quelle("Haupt.Bericht.cs") + Quelle("Haupt.Spiel.cs");
        foreach (var aufruf in new[] { "GpuUhrStarten", "DurchWegTakt", "GucklochProbeTakt", "_bildLog.Durchsicht", "DurchWegeZeilen" })
        {
            Assert.DoesNotContain(aufruf, haupt, StringComparison.Ordinal);
        }
    }

    /// <summary>Bericht: keine eigenen Durchsicht-Zeilen mehr (GPU mit/ohne, je 10 s, Wege); das Ereignis "Durchsicht an/aus" bleibt.</summary>
    [Fact]
    public void Bericht_OhneDurchsichtZeilen()
    {
        var b = new GodotBildLog();
        b.Aufnehmen(1, 20, 1, 5, 18, 0, 0, 0, 0, 16.7);
        b.Ereignis(1, "Durchsicht an");
        var text = b.Text();
        Assert.DoesNotContain("Durchsicht GPU", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Durchsicht je 10 s", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Durchsicht-Wege", text, StringComparison.Ordinal);
        Assert.Contains("BerichtEreignis(durch ? \"Durchsicht an\" : \"Durchsicht aus\")", Quelle("Haupt.Bericht.cs"), StringComparison.Ordinal);
    }
}
