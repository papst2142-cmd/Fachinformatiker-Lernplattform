using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-621 (A 1.50.0): der Android-Bau packt die Texturen mit astcenc (werkzeuge/texturen/Texturen.targets). Jeder
/// Workflow-Job, der fuer Android baut (ci.yml, release.yml, stadtbau_release.yml und jeder kuenftige), muss astcenc vorher
/// installieren, sonst wird der Release-Lauf erst nach dem Merge rot. Gegenprobe: release.yml ohne den Schritt ist rot.
/// </summary>
public partial class AstcencWorkflowTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, ".github", "workflows");

    [GeneratedRegex(@"^  ([A-Za-z0-9_-]+):\s*$")]
    private static partial Regex JobKopf();

    [GeneratedRegex(@"\b(Lernplattform|Stadtbau)\.Android\b|\.sh\s+android\b|update_probe\.sh")]
    private static partial Regex AndroidBau();

    [GeneratedRegex(@"workload\s+install\s+android")]
    private static partial Regex AndroidWorkload();

    [GeneratedRegex(@"apt-get\s+install\b[^\n]*\bastcenc\b")]
    private static partial Regex AstcencInstall();

    /// <summary>Jobs (Name, Zeilen) des Abschnitts <c>jobs:</c> einer Workflow-Datei.</summary>
    private static List<(string Name, string[] Zeilen)> Jobs(string text)
    {
        var jobs = new List<(string, string[])>();
        var zeilen = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var start = Array.FindIndex(zeilen, z => z.TrimEnd() == "jobs:");
        Assert.True(start >= 0, "kein Abschnitt jobs:");
        string? name = null;
        var teil = new List<string>();
        foreach (var z in zeilen.Skip(start + 1))
        {
            if (z.Length > 0 && !z.StartsWith(' ') && !z.StartsWith('#'))
            {
                break;
            }
            if (JobKopf().Match(z) is { Success: true } m)
            {
                if (name is not null)
                {
                    jobs.Add((name, teil.ToArray()));
                }
                (name, teil) = (m.Groups[1].Value, []);
                continue;
            }
            teil.Add(z);
        }
        if (name is not null)
        {
            jobs.Add((name, teil.ToArray()));
        }
        return jobs;
    }

    /// <summary>Funde: Jobs mit Android-Bau ohne astcenc-Installation davor (Kommentarzeilen zaehlen nicht).</summary>
    internal static List<string> Funde(string datei, string text)
    {
        var funde = new List<string>();
        foreach (var (name, zeilen) in Jobs(text))
        {
            var code = zeilen.Where(z => !z.TrimStart().StartsWith('#')).ToArray();
            var bau = Array.FindIndex(code, z => AndroidBau().IsMatch(z) && !z.TrimStart().StartsWith("name:", StringComparison.Ordinal));
            var workload = code.Any(z => AndroidWorkload().IsMatch(z));
            if (bau < 0 && !workload)
            {
                continue;
            }
            // ein Job mit Android-Workload baut fuer Android: astcenc muss da sein, und zwar vor dem ersten Bau
            var astc = Array.FindIndex(code, z => AstcencInstall().IsMatch(z));
            if (astc < 0 || (bau >= 0 && astc > bau))
            {
                funde.Add(datei + " Job " + name + ": Android-Bau ohne astcenc davor");
            }
        }
        return funde;
    }

    [Fact]
    public void AndroidBau_HatAstcencDavor_InAllenWorkflows()
    {
        var dateien = Directory.GetFiles(Ordner, "*.yml").OrderBy(d => d, StringComparer.Ordinal).ToArray();
        Assert.Contains(dateien, d => Path.GetFileName(d) == "release.yml");
        Assert.Contains(dateien, d => Path.GetFileName(d) == "stadtbau_release.yml");
        var funde = dateien.SelectMany(d => Funde(Path.GetFileName(d), File.ReadAllText(d))).ToList();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // die drei bekannten Android-Jobs werden wirklich erkannt (sonst prueft der Test nichts)
        string[] mitAndroid = [.. dateien.SelectMany(d => Jobs(File.ReadAllText(d))
            .Where(j => j.Zeilen.Any(z => AndroidBau().IsMatch(z) || AndroidWorkload().IsMatch(z))).Select(j => Path.GetFileName(d) + ":" + j.Name))];
        Assert.Contains("ci.yml:android", mitAndroid);
        Assert.Contains("release.yml:android", mitAndroid);
        Assert.Contains("stadtbau_release.yml:android", mitAndroid);
    }

    /// <summary>Gegenprobe: release.yml und stadtbau_release.yml wie vor P12-621 (ohne Schritt) sind rot, ein Schritt hinter dem Bau auch.</summary>
    [Theory]
    [InlineData("release.yml")]
    [InlineData("stadtbau_release.yml")]
    [InlineData("ci.yml")]
    public void Gegenprobe_OhneAstcenc_Rot(string datei)
    {
        var text = File.ReadAllText(Path.Combine(Ordner, datei)).Replace("\r\n", "\n", StringComparison.Ordinal);
        var ohne = string.Join('\n', text.Split('\n').Where(z => !AstcencInstall().IsMatch(z)));
        Assert.Contains(Funde(datei, ohne), f => f.Contains("Job android", StringComparison.Ordinal));
    }

    /// <summary>Gegenprobe der Reihenfolge: ein astcenc-Schritt erst hinter dem Bau zaehlt nicht, davor ist gruen.</summary>
    [Fact]
    public void Gegenprobe_AstcencHinterDemBau_Rot()
    {
        const string Kopf = "name: X\non: push\njobs:\n  android:\n    runs-on: ubuntu-latest\n    steps:\n";
        const string Astc = "      - name: astcenc\n        run: sudo apt-get install -y -q astcenc\n";
        const string Bau = "      - name: bauen\n        run: bash werkzeuge/release/baue_release.sh android release\n";
        Assert.NotEmpty(Funde("x.yml", Kopf + Bau + Astc));
        Assert.Empty(Funde("x.yml", Kopf + Astc + Bau));
        Assert.Empty(Funde("x.yml", Kopf + "      - run: echo ohne Android\n"));
    }
}
