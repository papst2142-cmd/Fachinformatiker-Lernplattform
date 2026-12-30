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

    private static List<string> Frische(string text) => [.. text.Split('\n')
        .Select(z => Regex.Replace(z, @"//.*$", ""))
        .Where(z => Regex.IsMatch(z, @"\bInput\.ParseInputEvent\(|\.PushInput\(|\b(Shader|Mesh|Material|MaterialOverride|Texture|Skin|Sky) = new[ (]|(AppendFrom|Override|Stylebox|SetShaderParameter|SurfaceSetMaterial|CreateFromImage)\((""\w+"", )?new [A-Z](?!ector|ect|olor)|return st\.Commit\(\)|= st\.Commit\(\)"))
        .Select(z => z.Trim())];

    /// <summary>Frisch angelegte Ereignisse, Netze und Stoffe gehen nur ueber <c>ArkadeFesthalten</c> an Godot (Fund JR-35a: seltener Absturz mitten im Aufruf).</summary>
    [Fact]
    public void Frisches_GehtNurFestgehaltenAnGodot()
    {
        var arkade = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade");
        var dateien = new[] { "Wacht", "Rpg" }.SelectMany(o => Directory.GetFiles(Path.Combine(arkade, o), "*.cs", SearchOption.AllDirectories)).ToList();
        Assert.True(dateien.Count > 40, $"nur {dateien.Count} Dateien gefunden");
        Assert.Empty(dateien.SelectMany(d => Frische(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")));
    }

    [Theory]
    [InlineData("        Input.ParseInputEvent(new InputEventKey());", 1)]
    [InlineData("AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = x } });", 1)]
    [InlineData("        ArkadeFesthalten.Senden(new InputEventKey());", 0)]
    [InlineData("AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = x }) });", 0)]
    public void Gegenprobe_Frisches(string zeile, int anzahl) => Assert.Equal(anzahl, Frische(zeile).Count);

    /// <summary>Was keine unserer drei Schriften hat, holt Godot aus einer Schrift des Geraets: am Tablet kann es fehlen, und jedes solche Zeichen kostet zwei
    /// Zeichenaufrufe mehr (der Pfeil in „3→1“ kostete in der Tasche fuenf).</summary>
    [Fact]
    public void Texte_NurZeichenUnsererSchriften()
    {
        const string Vorhanden = "äöüÄÖÜß„“”‚‘’–—…·×›»«°é−";
        static IEnumerable<string> Fremd(string text) => text.Where(z => z > 126 && !Vorhanden.Contains(z)).Select(z => $"{z} (U+{(int)z:X4})").Distinct();
        var daten = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten"), "*.json").Select(d => (d, Text: File.ReadAllText(d)));
        var quellen = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht"), "*.cs")
            .Select(d => (d, Text: string.Join('\n', File.ReadLines(d).Select(z => Regex.Replace(z, @"//.*$", "")))));
        Assert.Empty(daten.Concat(quellen).SelectMany(q => Fremd(q.Text).Select(f => $"{Path.GetFileName(q.d)}: {f}")));
        Assert.Equal(["→ (U+2192)"], Fremd("3→1"));
    }
}
