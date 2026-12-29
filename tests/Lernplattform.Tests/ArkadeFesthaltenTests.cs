using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Gemeinsame Arkade-Grundlage (auch <c>Logik/Arkade*.cs</c>) und der Wirt uebergeben frisch angelegte Ereignisse, Netze, Stoffe und Rahmen nur ueber <c>ArkadeFesthalten</c>
/// an Godot: sonst darf die Speicherbereinigung sie mitten im Aufruf wegraeumen (Absturzfund von Aeterna Teil A, 28.12.2026). Gemeinsamer Test: prueft nur
/// gemeinsame Dateien (ARK-127a); jedes Spiel prueft seinen Ordner mit <see cref="Funde"/> in einem eigenen Test (Neustart: <c>ArkadeNeustartFesthaltenTests</c>).
/// </summary>
public sealed class ArkadeFesthaltenTests
{
    internal static List<string> Funde(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, @"//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\bActionAddEvent\([^,]+, new |\.PushInput\(|\b(Shader|Mesh|Material|MaterialOverride|Texture|Skin|Sky) = new[ (]|(AppendFrom|Override|Stylebox|SetShaderParameter|SurfaceSetMaterial|CreateFromImage)\((""\w+"", )?new [A-Z](?!ector|ect|olor)|return st\.Commit\(\)|= st\.Commit\(\)") || OhneHaltenGemalt(z))
        .Select(z => z.Trim())];

    /// <summary>
    /// Weisung ARK-126: ein aus einem Bild gemachtes Bild (<c>ImageTexture.CreateFromImage</c>) nur in der Form
    /// <c>ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(bild)))</c>: sonst darf C# das Bild oder die neue Textur mitten im
    /// Aufruf wegraeumen.
    /// </summary>
    private static bool OhneHaltenGemalt(string zeile) =>
        zeile.Contains("CreateFromImage(", StringComparison.Ordinal)
        && !zeile.Contains("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", StringComparison.Ordinal);

    /// <summary>Alle gemeinsamen Arkade-Dateien (Grundlage, Logik, Wirt), kein Spielordner.</summary>
    private static IEnumerable<string> Dateien()
    {
        var src = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src");
        var arkade = Path.Combine(src, "Arkade");
        return Directory.GetFiles(arkade, "*.cs").Concat(Directory.GetFiles(Path.Combine(src, "Logik"), "Arkade*.cs"))
            .Append(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"))
            .Where(d => Path.GetFileName(d) != "ArkadeFesthalten.cs");
    }

    [Fact]
    public void Grundlage_UndWirt_UebergebenNurFestgehaltenes()
    {
        var funde = Dateien()
            .SelectMany(d => Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")).ToList();
        Assert.Empty(funde);
    }

    /// <summary>Dateien laedt die Grundlage nur ueber <c>ArkadeFesthalten.Laden</c> (ARK-137): fallen lassen und neu laden trifft die Speicherbereinigung im anderen Strang.</summary>
    [Fact]
    public void Grundlage_UndWirt_LadenNurUeberDenVorrat() =>
        Assert.Empty(Dateien().Where(d => LaedtSelbst(File.ReadAllText(d))).Select(Path.GetFileName));

    internal static bool LaedtSelbst(string text) =>
        text.Split('\n').Any(z => Regex.IsMatch(Regex.Replace(z, @"//.*$", ""), @"\bGD\.Load\b|\bResourceLoader\.Load\b"));

    [Theory]
    [InlineData("        var a = GD.Load<PackedScene>(pfad);", true)]
    [InlineData("        var a = ResourceLoader.Load(pfad);", true)]
    [InlineData("        var a = ArkadeFesthalten.Laden<PackedScene>(pfad);", false)]
    [InlineData("        /// GD.Load nur ueber den Vorrat", false)]
    [InlineData("        if (ResourceLoader.Exists(pfad))", false)]
    public void Gegenprobe_Laden(string zeile, bool rot) => Assert.Equal(rot, LaedtSelbst(zeile));

    /// <summary>Gegenprobe ARK-127a: der gemeinsame Test liest keinen Spielordner (sonst waere er auf den Zweigen der anderen Spiele rot).</summary>
    [Fact]
    public void Gemeinsam_LiestKeinenSpielordner() =>
        Assert.All(Dateien(), d => Assert.True(Path.GetFileName(Path.GetDirectoryName(d)) is "Arkade" or "Logik" or "wirt", d));

    [Theory]
    [InlineData("                _bild.AlbedoTexture = ImageTexture.CreateFromImage(b);", 1)]
    [InlineData("                _bild.AlbedoTexture = ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b));", 1)]
    [InlineData("                _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(b));", 1)]
    [InlineData("                _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)));", 0)]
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
