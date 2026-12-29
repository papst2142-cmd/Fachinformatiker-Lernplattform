using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Gemeinsame Arkade-Grundlage, Neustart und der Wirt uebergeben frisch angelegte Ereignisse, Netze, Stoffe und Rahmen nur ueber <c>ArkadeFesthalten</c>
/// an Godot: sonst darf die Speicherbereinigung sie mitten im Aufruf wegraeumen (Absturzfund von Aeterna Teil A, 28.12.2026).
/// </summary>
public sealed class ArkadeFesthaltenTests
{
    private static List<string> Funde(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, @"//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\bActionAddEvent\([^,]+, new |\.PushInput\(|\b(Shader|Mesh|Material|MaterialOverride|Texture|Skin|Sky) = new[ (]|(AppendFrom|Override|Stylebox|SetShaderParameter|SurfaceSetMaterial|CreateFromImage)\((""\w+"", )?new [A-Z](?!ector|ect|olor)|return st\.Commit\(\)|= st\.Commit\(\)"))
        .Select(z => z.Trim())];

    [Fact]
    public void Grundlage_UndNeustart_UebergebenNurFestgehaltenes()
    {
        var arkade = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade");
        var funde = Directory.GetFiles(arkade, "*.cs").Concat(Directory.GetFiles(Path.Combine(arkade, "jumprun"), "*.cs", SearchOption.AllDirectories))
            .Append(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"))
            .Where(d => Path.GetFileName(d) != "ArkadeFesthalten.cs")
            .SelectMany(d => Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")).ToList();
        Assert.Empty(funde);
    }

    [Theory]
    [InlineData("        Input.ParseInputEvent(new InputEventKey());", 1)]
    [InlineData("        GetViewport().PushInput(new InputEventKey(), true);", 1)]
    [InlineData("AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = x } });", 1)]
    [InlineData("        b.AddThemeStyleboxOverride(\"panel\", new StyleBoxFlat());", 1)]
    [InlineData("        return st.Commit();", 1)]
    [InlineData("        InputMap.ActionAddEvent(\"ui_accept\", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 });", 1)]
    [InlineData("        InputMap.ActionAddEvent(\"ui_accept\", ArkadeFesthalten.Halten(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 }));", 0)]
    [InlineData("            InputMap.ActionAddEvent(id, e);", 0)]
    [InlineData("        ArkadeFesthalten.Senden(new InputEventKey());", 0)]
    [InlineData("AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = x }) });", 0)]
    public void Gegenprobe(string zeile, int anzahl) => Assert.Equal(anzahl, Funde(zeile).Count);
}
