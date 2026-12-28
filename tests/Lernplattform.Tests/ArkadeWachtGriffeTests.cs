using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Waechter fuer "Handle is not initialized" (Weisung ARK-103): Godot hat je geteiltem Teil genau einen C#-Griff. Wer ihn mit <c>using</c> loslaesst oder ein
/// ungehaltenes Teil immer wieder ueber eine Eigenschaft holt, trifft frueher oder spaeter auf einen halb abgeraeumten Griff. Regeln: <c>RpgHalten</c>.
/// </summary>
public sealed class ArkadeWachtGriffeTests
{
    private static readonly (Regex Muster, string Grund)[] Verboten =
    [
        (new(@"using\s*\(?\s*var\s+\w+\s*=\s*[^;]*(\.Mesh|\.Skin|\.Multimesh|\.TreeRoot|\.MaterialOverride|GetMesh\(\)|(SurfaceGet|GetActive)Material\([^;]*\))\s*(;|\)\s*\{)"), "geteiltes Teil mit using losgelassen"),
        (new(@"\.Multimesh\s*\."), "Liste ueber die Eigenschaft geholt statt als Feld gehalten"),
        (new(@"\.TreeRoot\s*\)"), "Bewegungsbaum ueber die Eigenschaft geholt statt als Feld gehalten"),
    ];

    private static IEnumerable<string> Funde(string text) =>
        Verboten.SelectMany(v => v.Muster.Matches(text).Select(m => $"Zeile {text.AsSpan(0, m.Index).Count('\n') + 1}: {v.Grund}: {m.Value}"));

    /// <summary>Alle Quelldateien der Laternenwacht. Nur die Griffprobe holt mit Absicht ungehaltene Teile.</summary>
    [Fact]
    public void GeteilteTeile_WerdenGehalten_NieLosgelassen()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht");
        var dateien = Directory.GetFiles(ordner, "*.cs").Where(d => !d.EndsWith("Griffprobe.cs", StringComparison.Ordinal)).ToList();
        Assert.True(dateien.Count > 20, $"nur {dateien.Count} Dateien gefunden");
        var funde = dateien.SelectMany(d => Funde(File.ReadAllText(d)).Select(f => Path.GetFileName(d) + ", " + f)).ToList();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    /// <summary>Jede Stelle, die Figuren aus einer Datei aufstellt, haelt deren Teile fest.</summary>
    [Theory]
    [InlineData("WachtFiguren.cs", 2)]
    [InlineData("WachtFigur.cs", 1)]
    public void JedeFigur_HaeltIhreTeile(string datei, int stellen)
    {
        var text = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", datei));
        Assert.Equal(stellen, Regex.Count(text, @"RpgHalten\.Alles\("));
        Assert.True(Regex.Count(text, @"\.Instantiate") <= stellen, "eine Figur wird aufgestellt, ohne ihre Teile festzuhalten");
    }

    /// <summary>Gegenprobe: die Schreibweisen aus Testprogramm 8 faellt der Waechter an, die heutigen nicht.</summary>
    [Fact]
    public void Gegenprobe_AlteSchreibweisenFallenAuf()
    {
        Assert.Single(Funde("using var netz = teil.Mesh;"));
        Assert.Single(Funde("using var stoff = netz.SurfaceGetMaterial(0);"));
        Assert.Single(Funde("_liste.Multimesh.SetInstanceTransform(0, lage);"));
        Assert.Single(Funde("((AnimationNodeBlendTree)_baum.TreeRoot).GetNode(\"lauf\")"));
        Assert.Empty(Funde("using var felder = ((ArrayMesh)netz.Mesh).SurfaceGetArrays(0);"));
        Assert.Empty(Funde("_baum = new AnimationTree { TreeRoot = b, Multimesh = _effekte };"));
    }
}
