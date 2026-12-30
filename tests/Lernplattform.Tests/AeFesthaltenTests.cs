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
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\.PushInput\(|\.AddThemeStyleboxOverride\(|\.SetStylebox\(|\b(Shader|Mesh|MaterialOverride|Sky) = new [A-Z]")
            || BildOhneHalten(z))
        .Select(z => z.Trim())];

    /// <summary>
    /// Weisung AE-74 (Fehlerart ARK-126, Lichtleiter-Absturz in ArkadeSchild.Malen): ein Bild aus einem Bild nur in der Form der Grundlage
    /// <c>ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild)))</c>; ein Bilderstapel (<c>CreateFromImages</c>) nur mit
    /// Bildern, die vorher in eine feste Liste gelegt wurden (Zeile davor <c>RechenzeitBilder.Add(...)</c>).
    /// </summary>
    private static bool BildOhneHalten(string zeile) =>
        (zeile.Contains("CreateFromImage(", StringComparison.Ordinal)
            && !zeile.Contains("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", StringComparison.Ordinal))
        || (zeile.Contains("CreateFromImages(", StringComparison.Ordinal) && !zeile.Contains("CreateFromImages(bilder)", StringComparison.Ordinal));

    /// <summary>Jeder Bilderstapel <c>CreateFromImages(bilder)</c> hat direkt davor <c>RechenzeitBilder.Add(bilder);</c>.</summary>
    private static List<string> StapelOhneHalten(string text)
    {
        var z = text.Split('\n');
        return [.. Enumerable.Range(0, z.Length).Where(i => z[i].Contains("CreateFromImages(bilder)", StringComparison.Ordinal)
            && (i == 0 || z[i - 1].Trim() != "RechenzeitBilder.Add(bilder);")).Select(i => z[i].Trim())];
    }

    private static IEnumerable<string> Dateien() =>
        Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "strategie"), "*.cs", SearchOption.AllDirectories)
            .Where(d => Path.GetFileName(d) != "AeFesthalten.cs");

    /// <summary>AE-74: jede Stelle in Aeterna, die ein Bild aus einem Bild macht, haelt Bild und Textur fest (heute vier Stellen).</summary>
    [Fact]
    public void Aeterna_HaeltBildUndTexturFest()
    {
        var alle = Dateien().Select(d => (Name: Path.GetFileName(d), Text: File.ReadAllText(d))).ToList();
        Assert.Empty(alle.SelectMany(d => StapelOhneHalten(d.Text).Select(f => $"{d.Name}: {f}")));
        Assert.Equal(4, alle.Sum(d => Regex.Matches(d.Text, @"CreateFromImages?\(").Count));
        Assert.Empty(alle.SelectMany(d => ArkadeFesthaltenTests.Funde(d.Text).Where(f => f.Contains("CreateFromImage", StringComparison.Ordinal))
            .Select(f => $"{d.Name}: {f}")));
    }

    /// <summary>Gegenprobe AE-74: die alten Zeilen aus TP2c (7f32aab) sind rot.</summary>
    [Theory]
    [InlineData("        _nebel = ImageTexture.CreateFromImage(_nebelBild);", 1)]
    [InlineData("        _grund = ImageTexture.CreateFromImage(_grundBild);", 1)]
    [InlineData("            return ImageTexture.CreateFromImage(Roh(t2.GetImage()));", 1)]
    [InlineData("        _nebel = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(_nebelBild));", 1)]
    [InlineData("        _nebel = ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(_nebelBild));", 1)]
    [InlineData("        _nebel = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(_nebelBild)));", 0)]
    [InlineData("        neu.CreateFromImages(new Godot.Collections.Array<Image>(liste));", 1)]
    public void Gegenprobe_Bild(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);

    [Fact]
    public void Gegenprobe_StapelOhneListe()
    {
        Assert.Empty(StapelOhneHalten("        RechenzeitBilder.Add(bilder);\n        neu.CreateFromImages(bilder);"));
        Assert.Single(StapelOhneHalten("        var neu = new Texture2DArray();\n        neu.CreateFromImages(bilder);"));
    }

    [Fact]
    public void Aeterna_UebergibtNurFestgehaltenes()
    {
        var funde = Dateien()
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
