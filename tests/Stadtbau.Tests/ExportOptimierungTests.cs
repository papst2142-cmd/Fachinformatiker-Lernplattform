namespace Stadtbau.Tests;

/// <summary>
/// Engine und Core stehen nicht in der Projektmappe, die Godot beim Export baut. Ohne diese zwei Einstellungen landen sie ohne
/// Optimierung (Debug) im Spiel und im Werkzeug, vier- bis fuenfmal langsamer (gefunden im Umstieg Godot Teil 22).
/// </summary>
public class ExportOptimierungTests
{
    [Theory]
    [InlineData("src/Lernplattform.Godot/Lernplattform.Godot.csproj")]
    [InlineData("src/Stadtbau.Godot/Stadtbau.Godot.csproj")]
    public void Engine_und_Core_bauen_in_der_Einstellung_des_Exports(string projekt) =>
        Assert.Contains("<ShouldUnsetParentConfigurationAndPlatform>false</ShouldUnsetParentConfigurationAndPlatform>",
            File.ReadAllText(Path.Combine(Daten.Wurzel, projekt)), StringComparison.Ordinal);

    [Fact]
    public void ExportRelease_ist_optimiert()
    {
        var props = System.Xml.Linq.XDocument.Load(Path.Combine(Daten.Wurzel, "Directory.Build.props"));
        var gruppe = props.Descendants("PropertyGroup").Single(g => ((string?)g.Attribute("Condition"))?.Contains("== 'ExportRelease'", StringComparison.Ordinal) == true);
        Assert.Equal("true", (string?)gruppe.Element("Optimize"));
    }
}
