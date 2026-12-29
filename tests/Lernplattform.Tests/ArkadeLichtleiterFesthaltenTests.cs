using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// „Lichtleiter“ gibt frisch angelegte Ereignisse, Netze, Stoffe und Bilder nur ueber <c>ArkadeFesthalten</c> an Godot: sonst darf die Speicherbereinigung
/// sie mitten im Aufruf wegraeumen (Absturzfund von Aeterna Teil A, 28.12.2026, Meldung JR-35a Abschnitt 4).
/// </summary>
public sealed class ArkadeLichtleiterFesthaltenTests
{
    private static List<string> Funde(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, "//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\.PushInput\(|(?<!Halten\()(\bGD\.Load<|\bnew (\w+Mesh|\w+Material|StyleBox\w+|\w*Texture) [{(]|\bImageTexture\.CreateFromImage\(|\b\w+\.Commit\(\)|\(ShaderMaterial\)[^;]*\.Duplicate\(\))"))
        .Concat(OhneHaltenGemalt(text))
        .Select(z => z.Trim())];

    /// <summary>
    /// Weisung ARK-127: ein aus einem Bild gemachtes Bild nur in der Form <c>ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild)))</c>,
    /// also Bild UND neue Textur festgehalten (wie der gemeinsame Waechter der Grundlage 1421e45).
    /// </summary>
    private static IEnumerable<string> OhneHaltenGemalt(string text) => text.Split('\n')
        .Select(z => Regex.Replace(z, "//.*$", ""))
        .Where(z => z.Contains("CreateFromImage(", StringComparison.Ordinal)
            && !z.Contains("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", StringComparison.Ordinal)
            && Regex.IsMatch(z, @"(?<!Halten\()\bImageTexture\.CreateFromImage\(") is false);

    /// <summary>
    /// Eigener Waechter fuer die gemeinsamen Arkade-Dateien, bis der gemeinsame Test getrennt ist (Weisung ARK-127a): kein
    /// <c>CreateFromImage</c> ohne festgehaltenes Bild und festgehaltene Textur.
    /// </summary>
    [Fact]
    public void GemeinsameDateien_MalenNurFestgehalten()
    {
        var src = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src");
        var dateien = Directory.GetFiles(Path.Combine(src, "Arkade"), "*.cs").Concat(Directory.GetFiles(Path.Combine(src, "Logik"), "Arkade*.cs"))
            .Append(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs")).ToList();
        Assert.Contains(dateien, d => Path.GetFileName(d) == "ArkadeSchild.cs");
        Assert.Empty(dateien.SelectMany(d => File.ReadAllText(d).Split('\n')
            .Select(z => Regex.Replace(z, "//.*$", ""))
            .Where(z => z.Contains("CreateFromImage(", StringComparison.Ordinal)
                && !z.Contains("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", StringComparison.Ordinal))
            .Select(z => $"{Path.GetFileName(d)}: {z.Trim()}")));
    }

    /// <summary>Gegenprobe: Anzeige.cs mit der alten Zeile (ohne festgehaltenes Bild, Stand vor 3bd83e7) und ArkadeSchild mit der alten Zeile (cf6da38) sind rot.</summary>
    [Fact]
    public void Gegenprobe_AlteFassungenRot()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade");
        var anzeige = File.ReadAllText(Path.Combine(ordner, "sidescroller", "Anzeige.cs"));
        Assert.Empty(Funde(anzeige));
        var anzeigeAlt = anzeige.Replace("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild)))", "ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(bild))", StringComparison.Ordinal);
        Assert.Equal(2, Funde(anzeigeAlt).Count);
        var schild = File.ReadAllText(Path.Combine(ordner, "ArkadeSchild.cs"));
        Assert.Empty(OhneHaltenGemalt(schild));
        var schildAlt = schild.Replace("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)))", "ImageTexture.CreateFromImage(b)", StringComparison.Ordinal);
        Assert.Single(Funde(schildAlt));
    }

    [Fact]
    public void Lichtleiter_UebergibtNurFestgehaltenes()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller");
        var dateien = Directory.GetFiles(ordner, "*.cs");
        Assert.NotEmpty(dateien);
        Assert.Empty(dateien.SelectMany(d => Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")));
    }

    [Theory]
    [InlineData("        Input.ParseInputEvent(e);", 1)]
    [InlineData("        return st.Commit();", 1)]
    [InlineData("        x.Mesh = GD.Load<Mesh>(pfad);", 1)]
    [InlineData("        x.Mesh = new QuadMesh { Size = y };", 1)]
    [InlineData("        ArkadeFesthalten.Senden(e);", 0)]
    [InlineData("        x.Mesh = ArkadeFesthalten.Halten(GD.Load<Mesh>(pfad));", 0)]
    [InlineData("        _bild.AlbedoTexture = ImageTexture.CreateFromImage(b);", 1)]
    [InlineData("        _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(b));", 1)]
    [InlineData("        _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)));", 0)]
    public void Gegenprobe(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);
}
