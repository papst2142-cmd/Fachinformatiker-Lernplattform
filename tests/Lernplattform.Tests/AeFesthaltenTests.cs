using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Frisch angelegte Ereignisse und Rahmen gehen in Aeterna nur ueber <c>ArkadeFesthalten</c> und <c>AeFesthalten</c> an Godot. Sonst darf die Speicherbereinigung
/// sie mitten im Aufruf wegraeumen (Absturz vom 28.12.2026). Einzige Ausnahme: die Gegenprobe der Belastungsprobe <c>speicher_eingaben</c>,
/// die den alten Weg absichtlich zeigt.
/// </summary>
public sealed class AeFesthaltenTests
{
    private static List<string> Funde(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, @"//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\.PushInput\(|\.AddThemeStyleboxOverride\(|\.SetStylebox\(|\b(Shader|Mesh|MaterialOverride|Sky) = new [A-Z]"))
        .Select(z => z.Trim())];

    [Fact]
    public void Aeterna_UebergibtNurFestgehaltenes()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "strategie");
        var funde = Directory.GetFiles(ordner, "*.cs", SearchOption.AllDirectories)
            .Where(d => Path.GetFileName(d) != "AeFesthalten.cs")
            .SelectMany(d => Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")).ToList();
        Assert.Equal(["AeSpielprobe.cs: Input.ParseInputEvent(new InputEventMouseMotion { Position = ort, GlobalPosition = ort });"], funde);
    }

    [Theory]
    [InlineData("        Input.ParseInputEvent(new InputEventKey());", 1)]
    [InlineData("        GetViewport().PushInput(e, inLocalCoords: true);", 1)]
    [InlineData("var m = new ShaderMaterial { Shader = new Shader { Code = code } };", 1)]
    [InlineData("        ArkadeFesthalten.Senden(new InputEventKey());", 0)]
    [InlineData("    /// ueber <c>Input.ParseInputEvent(e)</c>", 0)]
    public void Gegenprobe(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);
}
