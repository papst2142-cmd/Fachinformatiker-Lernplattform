using System.Text.RegularExpressions;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.67.7 / Werkzeug (Weisung GU-45bh, Meldung GU-90): das Godot-Werkzeug beendet Godot nur ueber <c>GodotEnde.Beenden</c> aus der
/// gemeinsamen Engine (Schlange der Hilfsarbeiter leeren, sonst kann Godot 4.8 unter Vulkan beim Beenden haengen). Gegenliste: kein
/// <c>Quit(</c> in <c>src/Stadtbau.Godot</c>; beide Wurzeln (3D-Ansicht und Fenster) beenden beim Fenster-X nicht selbst
/// (<c>AutoAcceptQuit = false</c>). Den Spiel-Teil prueft <c>Lernplattform.Tests.GodotEndeTests</c>.
/// </summary>
public class GodotEndeTests
{
    private static readonly Regex QuitAufruf = new(@"\.Quit\s*\(", RegexOptions.Compiled);

    /// <summary>Zeilen mit direktem <c>Quit(</c> oder <c>AutoAcceptQuit = true</c> (Kommentare zaehlen nicht).</summary>
    public static List<string> Funde(IReadOnlyDictionary<string, string> quellen)
    {
        var funde = new List<string>();
        foreach (var (pfad, code) in quellen.OrderBy(q => q.Key, StringComparer.Ordinal))
        {
            var zeilen = code.Split('\n');
            for (var i = 0; i < zeilen.Length; i++)
            {
                var z = zeilen[i].TrimStart();
                if (z.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }
                if (QuitAufruf.IsMatch(z) || Regex.IsMatch(z, @"AutoAcceptQuit\s*=\s*true"))
                {
                    funde.Add($"{pfad}:{i + 1}: {z.Trim()} (bitte GodotEnde.Beenden(GetTree(), code))");
                }
            }
        }
        return funde;
    }

    [Fact]
    public void Werkzeug_BeendetNurUeberGodotEnde()
    {
        var o = Path.Combine(Daten.Wurzel, "src/Stadtbau.Godot");
        var q = Directory.EnumerateFiles(o, "*.cs", SearchOption.AllDirectories)
            .Select(f => (Rel: Path.GetRelativePath(o, f).Replace('\\', '/'), Datei: f))
            .Where(x => !x.Rel.StartsWith("obj/", StringComparison.Ordinal) && !x.Rel.StartsWith("bin/", StringComparison.Ordinal) && !x.Rel.StartsWith(".godot/", StringComparison.Ordinal))
            .ToDictionary(x => x.Rel, x => File.ReadAllText(x.Datei), StringComparer.Ordinal);
        Assert.True(q.Count > 10, "Quelltexte von src/Stadtbau.Godot nicht gefunden");
        var funde = Funde(q);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.Contains(q.Values, c => c.Contains("GodotEnde.Beenden(", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("src/Stadtbau.Godot/src/Ansicht.cs")]
    [InlineData("src/Stadtbau.Godot/src/Flaeche/Fenster.cs")]
    public void Werkzeug_FensterX_BeendetNichtSelbst(string datei) =>
        Assert.Contains("GetTree().AutoAcceptQuit = false;", File.ReadAllText(Path.Combine(Daten.Wurzel, datei)), StringComparison.Ordinal);

    [Fact]
    public void Gegenprobe_FindetDirektesQuit()
    {
        var funde = Funde(new Dictionary<string, string>
        {
            ["a.cs"] = "x\n    GetTree().Quit(0);\n    // GetTree().Quit();",
            ["b.cs"] = "GetTree().AutoAcceptQuit = true;",
            ["c.cs"] = "GodotEnde.Beenden(GetTree(), 0);",
        });
        Assert.Equal(["a.cs:2", "b.cs:1"], funde.Select(f => f[..f.IndexOf(": ", StringComparison.Ordinal)]).ToArray());
    }
}
