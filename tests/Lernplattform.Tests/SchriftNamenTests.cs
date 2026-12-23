using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 521 (Weisung L-34 Punkt 2): am GitHub-Mac stuerzte der Lernteil ab, weil die Systemschrift "monospace"
/// nicht aufgeloest wurde (<c>Could not create glyphTypeface. Font family: monospace</c>, Laeufe 1462, 1464, 1472, 1474).
/// Die Lernplattform nennt darum keine Systemschrift beim Namen: jede Schrift im Quelltext kommt mitgeliefert aus
/// <c>avares://</c> (Festbreite: <c>Festbreite.Schrift</c>, JetBrains Mono). Gegenprobe: die Pruefung findet einen Systemnamen.
/// </summary>
public partial class SchriftNamenTests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    // new FontFamily("…") bzw. FontFamily.Parse("…") mit festem Text
    [GeneratedRegex("""(?:new\s+FontFamily|FontFamily\.Parse)\s*\(\s*"([^"]*)"\s*\)""")]
    private static partial Regex SchriftText();

    /// <summary>Funde einer Quelltextzeile: jede fest genannte Schrift, die nicht mitgeliefert ist.</summary>
    public static IEnumerable<string> Funde(string zeile) =>
        SchriftText().Matches(zeile).Select(m => m.Groups[1].Value)
            .Where(name => !name.StartsWith("avares://", StringComparison.Ordinal));

    [Fact]
    public void Lernplattform_NenntKeineSystemschrift()
    {
        var funde = new List<string>();
        // Sammelliste 535 (Weisung L-37): auch das Stadtbau-Werkzeug (gleiche Mac-Schriftsuche)
        foreach (var projekt in new[] { "Lernplattform.App", "Lernplattform.Core", "Lernplattform.Engine", "Lernplattform.Desktop", "Lernplattform.Android",
                     "Stadtbau.Flaeche", "Stadtbau.Core", "Stadtbau.Desktop", "Stadtbau.Android", "Stadtbau.Godot" })
        {
            var ordner = Path.Combine(Wurzel(), "src", projekt);
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.*", SearchOption.AllDirectories)
                         .Where(d => d.EndsWith(".cs", StringComparison.Ordinal) || d.EndsWith(".axaml", StringComparison.Ordinal))
                         .Where(d => !d.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                                     && !d.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
            {
                var nr = 0;
                foreach (var zeile in File.ReadLines(datei))
                {
                    nr++;
                    funde.AddRange(Funde(zeile).Select(name => Path.GetRelativePath(Wurzel(), datei) + ":" + nr + " Schrift \"" + name + "\""));
                }
            }
        }
        Assert.True(funde.Count == 0, "Systemschrift beim Namen genannt (am Mac nicht immer vorhanden, Absturz; mitgelieferte Schrift nehmen, z. B. Festbreite.Schrift):\n"
            + string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_FindetSystemnamen()
    {
        Assert.Equal(["monospace"], Funde("            FontFamily = new FontFamily(\"monospace\"),"));
        Assert.Equal(["Cascadia Mono, Consolas, DejaVu Sans Mono, monospace"],
            Funde("feld.FontFamily = new FontFamily(\"Cascadia Mono, Consolas, DejaVu Sans Mono, monospace\");"));
        Assert.Empty(Funde("public static readonly FontFamily Schrift = new(\"avares://Lernplattform.App/Assets/Fonts#JetBrains Mono\");"));
        Assert.Empty(Funde("feld.FontFamily = new FontFamily(\"avares://Lernplattform.App/Assets/Fonts#Roboto\");"));
    }
}
