using System.Text.RegularExpressions;

namespace Stadtbau.Tests;

/// <summary>
/// Godot baut beim Export die eigene Projektmappe. Jede Bibliothek, die Spiel oder Werkzeug einbinden (auch ueber andere Projekte),
/// muss dort mit eigener Zuordnung stehen: dann baut sie genau einmal in der Einstellung des Exports (ExportRelease optimiert).
/// Fehlt sie, baut sie ohne Optimierung (Debug), vier- bis fuenfmal langsamer (gefunden im Umstieg Godot Teil 22). Der Weg ueber
/// ShouldUnsetParentConfigurationAndPlatform=false baute jede Bibliothek zweimal gleichzeitig in denselben Ordner (Lauf 1720 rot,
/// „Datei belegt“ in drei Jobs); er darf nicht zurueckkommen.
/// </summary>
public partial class ExportOptimierungTests
{
    [Theory]
    [InlineData("src/Lernplattform.Godot/Lernplattform.Godot.csproj", "src/Lernplattform.Godot/Lernplattform.Godot.sln")]
    [InlineData("src/Stadtbau.Godot/Stadtbau.Godot.csproj", "src/Stadtbau.Godot/Stadtbau.Godot.sln")]
    public void Jede_Bibliothek_steht_mit_Zuordnung_in_der_Projektmappe_des_Exports(string projekt, string mappe)
    {
        var text = File.ReadAllText(Path.Combine(Daten.Wurzel, projekt));
        Assert.DoesNotContain("<ShouldUnsetParentConfigurationAndPlatform>", text, StringComparison.Ordinal);
        var sln = File.ReadAllText(Path.Combine(Daten.Wurzel, mappe));
        var alle = Bibliotheken(Path.Combine(Daten.Wurzel, projekt));
        Assert.Contains("Lernplattform.Engine", alle);
        foreach (var name in alle)
        {
            var eintrag = Regex.Match(sln, "Project\\(\"[^\"]+\"\\) = \"" + Regex.Escape(name) + "\", \"[^\"]+\", \"(\\{[0-9A-F-]+\\})\"");
            Assert.True(eintrag.Success, name + " fehlt in " + mappe);
            var g = eintrag.Groups[1].Value;
            foreach (var c in new[] { "Debug", "ExportDebug", "ExportRelease" })
            {
                Assert.Contains(g + "." + c + "|Any CPU.ActiveCfg = " + c + "|Any CPU", sln, StringComparison.Ordinal);
                Assert.Contains(g + "." + c + "|Any CPU.Build.0 = " + c + "|Any CPU", sln, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>Alle Projekte, die <paramref name="projekt"/> einbindet, auch ueber andere Projekte (Name ohne .csproj).</summary>
    private static SortedSet<string> Bibliotheken(string projekt)
    {
        var alle = new SortedSet<string>(StringComparer.Ordinal);
        var offen = new Stack<string>([projekt]);
        while (offen.Count > 0)
        {
            var p = offen.Pop();
            foreach (Match m in Verweis().Matches(File.ReadAllText(p)))
            {
                var ziel = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(p)!, m.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar)));
                if (alle.Add(Path.GetFileNameWithoutExtension(ziel)))
                {
                    offen.Push(ziel);
                }
            }
        }
        return alle;
    }

    [GeneratedRegex("<ProjectReference Include=\"([^\"]+\\.csproj)\"")]
    private static partial Regex Verweis();

    [Fact]
    public void ExportRelease_ist_optimiert()
    {
        var props = System.Xml.Linq.XDocument.Load(Path.Combine(Daten.Wurzel, "Directory.Build.props"));
        var gruppe = props.Descendants("PropertyGroup").Single(g => ((string?)g.Attribute("Condition"))?.Contains("== 'ExportRelease'", StringComparison.Ordinal) == true);
        Assert.Equal("true", (string?)gruppe.Element("Optimize"));
    }
}
