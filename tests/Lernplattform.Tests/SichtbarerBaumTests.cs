using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung L-46 Frage 1a (Sammelliste 543): unsichtbare Seiten bleiben im Fenster. Alle Suchen der App im Baum
/// (Start-Test, Layoutpruefung, Rundgang, Knopfsuche, Vorlesen) muessen ueber <c>SichtbarerBaum</c> gehen, das
/// unsichtbare Seiten ueberspringt. Eine neue rohe Avalonia-Suche wuerde sie wieder sehen: dieser Test wird dann rot.
/// Die Laufzeit-Probe (Suche, Tab, Bildschirmleser, mit Gegenprobe) steht im Start-Test (AutoMessung.UnsichtbareSeiten).
/// </summary>
public sealed partial class SichtbarerBaumTests
{
    /// <summary>Nur hier darf roh gesucht werden: der Filter selbst und die Gegenprobe, die zeigt, dass die Seiten da sind.</summary>
    private static readonly string[] Erlaubt =
    [
        "Views/SichtbarerBaum.cs",
        "Messung/AutoMessung.UnsichtbareSeiten.cs",
    ];

    [GeneratedRegex(@"Get(Self(And)?)?(Visual|Logical)Descendants\b")]
    private static partial Regex RoheSuche();

    [Fact]
    public void App_SuchtNurImSichtbarenBaum()
    {
        var app = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App");
        var funde = new List<string>();
        foreach (var datei in Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(app, datei).Replace('\\', '/');
            if (Erlaubt.Contains(name) || name.StartsWith("obj/", StringComparison.Ordinal) || name.StartsWith("bin/", StringComparison.Ordinal))
            {
                continue;
            }
            var zeilen = File.ReadAllLines(datei);
            for (var i = 0; i < zeilen.Length; i++)
            {
                // eigene Hilfsnamen wie "GetVisualDescendantsTexte" zaehlen nicht (Wortgrenze)
                if (RoheSuche().IsMatch(zeilen[i]) && !zeilen[i].TrimStart().StartsWith("///", StringComparison.Ordinal))
                {
                    funde.Add($"{name}:{i + 1}: {zeilen[i].Trim()}");
                }
            }
        }
        Assert.True(funde.Count == 0, "Rohe Baumsuche (sieht unsichtbare Seiten), bitte SichtbarerBaum nutzen:\n" + string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_RoheSucheWirdErkannt()
    {
        Assert.Matches(RoheSuche(), "foreach (var c in ansicht.GetVisualDescendants())");
        Assert.Matches(RoheSuche(), "x.GetSelfAndLogicalDescendants().OfType<Button>()");
        Assert.DoesNotMatch(RoheSuche(), "gruppe.GetVisualDescendantsTexte()");
        Assert.DoesNotMatch(RoheSuche(), "ansicht.Nachfahren().OfType<Button>()");
    }

    [Fact]
    public void Filter_UeberspringtNurUnsichtbareSeiten()
    {
        var text = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "SichtbarerBaum.cs"));
        Assert.Contains("element is Control { IsVisible: false } c && SeitenSicht.IstSeite(c)", text);
    }
}
