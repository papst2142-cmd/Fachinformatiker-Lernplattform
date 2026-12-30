using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// „Die Drachen“ (Aeterna Teil B), die gemeinsame Arkade-Grundlage und der Wirt uebergeben frisch angelegte Ereignisse, Netze, Stoffe und Rahmen nur ueber
/// <c>ArkadeFesthalten</c> an Godot (Meldung JR-35a Abschnitt 4): sonst darf die Speicherbereinigung sie mitten im Aufruf wegraeumen.
/// Die gemeinsamen Dateien prueft auch der gemeinsame <c>ArkadeFesthaltenTests</c>, Neustart prueft sich auf seinem Zweig.
/// </summary>
public sealed class ArkadeFesthaltenAeternaTests
{
    private static List<string> Funde(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, @"//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\bActionAddEvent\([^,]+, new |\.PushInput\(|\b(Shader|Mesh|Material|MaterialOverride|Texture|Skin|Sky|Environment) = (new[ (]|GD\.Load)|(AppendFrom|Override|Stylebox|SetShaderParameter|SurfaceSetMaterial|CreateFromImage|AddNode)\((""\w+""( \+ \w+)?, )?(new [A-Z](?!ector|ect|olor)|GD\.Load|ImageTexture\.)|(return|=) \w+\.Commit\(\)") || OhneHaltenGemalt(z))
        .Select(z => z.Trim())];

    /// <summary>Weisung ARK-126, gleiche Regel wie im gemeinsamen <c>ArkadeFesthaltenTests</c>: Bild und daraus gemachte Textur beide festhalten.</summary>
    private static bool OhneHaltenGemalt(string zeile) =>
        zeile.Contains("CreateFromImage(", StringComparison.Ordinal)
        && !zeile.Contains("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", StringComparison.Ordinal);

    [Fact]
    public void Drachen_UndGrundlage_UebergebenNurFestgehaltenes()
    {
        var arkade = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade");
        var dateien = Directory.GetFiles(arkade, "*.cs").Concat(Directory.GetFiles(Path.Combine(arkade, "..", "Logik"), "Arkade*.cs")).Concat(Directory.GetFiles(Path.Combine(arkade, "verteidigung"), "*.cs"))
            .Append(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"))
            .Where(d => Path.GetFileName(d) != "ArkadeFesthalten.cs").ToList();
        Assert.True(dateien.Count > 30, $"nur {dateien.Count} Dateien gefunden");
        Assert.Empty(dateien.SelectMany(d => Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")));
    }

    [Theory]
    [InlineData("        Input.ParseInputEvent(new InputEventKey());", 1)]
    [InlineData("        InputMap.ActionAddEvent(\"ui_accept\", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 });", 1)]
    [InlineData("        InputMap.ActionAddEvent(\"ui_accept\", ArkadeFesthalten.Halten(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 }));", 0)]
    [InlineData("            Sky = new Sky { SkyMaterial = himmel },", 1)]
    [InlineData("        b.AddNode(\"nur_\" + name, new AnimationNodeAnimation { Animation = name });", 1)]
    [InlineData("        m.SetShaderParameter(\"rausch\", ImageTexture.CreateFromImage(bild));", 1)]
    [InlineData("        return s.Commit();", 1)]
    [InlineData("        Textur = ImageTexture.CreateFromImage(_bild!);", 1)]
    [InlineData("                _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(b));", 1)]
    [InlineData("                _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)));", 0)]
    [InlineData("        ArkadeFesthalten.Senden(new InputEventKey());", 0)]
    [InlineData("            Sky = ArkadeFesthalten.Halten(new Sky { SkyMaterial = himmel }),", 0)]
    [InlineData("        return ArkadeFesthalten.Halten(s.Commit());", 0)]
    public void Gegenprobe(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);
}
