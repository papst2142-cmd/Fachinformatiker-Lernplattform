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
        .Select(z => z.Trim())];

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
    public void Gegenprobe(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);
}
