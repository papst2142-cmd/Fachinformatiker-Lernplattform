using System.Reflection;
using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.61.0 (P456 Welle 0, Weisung P12-891, Abnahmesatz S3): die Stadt-Darstellung des Godot-Teils
/// (<c>src/Lernplattform.GodotEngine</c>) kennt nur unsere Engine (mit den Grundlagen) und Godot. Damit kann das Werkzeug
/// (ab W1 <c>Stadtbau.Godot</c>) dieselbe Darstellung einbinden, ohne das Spiel mitzunehmen. Zwei Wege, beide rot bei Spiel-Code
/// in der Darstellung: dieser Test (Text der Dateien gegen die Typen und Namensraeume des Spiel-Kerns und Lernteils) und der
/// Pruefbau <c>Pruefbau.csproj</c> (uebersetzt den Ordner nur gegen die Engine, Lauf <c>godot_spiel.yml</c>).
/// </summary>
public sealed class GodotEngineGrenzenTests
{
    private static string Ordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine");

    /// <summary>
    /// Feste, benannte Ausnahmen (Datei, Fund, Grund). Heute leer. Neue Eintraege nur mit Weisung.
    /// </summary>
    internal static readonly (string Datei, string Fund, string Grund)[] Ausnahmen = [];

    /// <summary>Namensraeume, in denen nur Typen von Lernplattform.Core liegen (Spiel-Kern, Lernteil, Daten, Texte ...).</summary>
    private static readonly HashSet<string> NurCore = BerechneNurCore();

    /// <summary>Typnamen aus Lernplattform.Core in Namensraeumen, die Core mit der Engine teilt (z. B. <c>StadtSpiel</c> in
    /// <c>Lernplattform.Core.Spiel.Probe</c>), die es in Engine und Grundlagen nicht gibt.</summary>
    private static readonly HashSet<string> CoreTypenImEngineRaum = BerechneCoreTypen();

    private static IEnumerable<Type> Typen(Assembly a) => a.GetTypes().Where(t => t.Namespace is not null && t.FullName is { } n && !n.Contains('<'));

    private static HashSet<string> BerechneNurCore()
    {
        var engine = Typen(EngineGrenzenTests.EngineDll).Concat(Typen(EngineGrenzenTests.GrundlagenDll)).Select(t => t.Namespace!).ToHashSet(StringComparer.Ordinal);
        return Typen(EngineGrenzenTests.CoreDll).Select(t => t.Namespace!).Where(n => !engine.Contains(n)).ToHashSet(StringComparer.Ordinal);
    }

    private static HashSet<string> BerechneCoreTypen()
    {
        var engine = Typen(EngineGrenzenTests.EngineDll).Concat(Typen(EngineGrenzenTests.GrundlagenDll)).ToList();
        var engineRaeume = engine.Select(t => t.Namespace!).ToHashSet(StringComparer.Ordinal);
        var engineNamen = engine.Select(t => Kurz(t.Name)).ToHashSet(StringComparer.Ordinal);
        return Typen(EngineGrenzenTests.CoreDll).Where(t => t.DeclaringType is null && engineRaeume.Contains(t.Namespace!))
            .Select(t => Kurz(t.Name)).Where(n => !engineNamen.Contains(n)).ToHashSet(StringComparer.Ordinal);
    }

    private static string Kurz(string name) => name.Split('`')[0];

    /// <summary>Funde einer Datei der Darstellung: genutzte Namensraeume des Godot-Spiels, des Werkzeugs, nur von Core, und
    /// Typnamen des Spiel-Kerns (Kommentare zaehlen nicht).</summary>
    internal static List<string> Funde(string text)
    {
        // Kommentare und Zeichenketten zaehlen nicht (Woerter wie "Stadt" oder "Zeilen" in Texten sind kein Spiel-Code)
        var code = string.Join("\n", text.Split('\n').Select(z => Regex.Replace(z, @"//.*$", "")));
        code = Regex.Replace(code, @"@""(?:[^""]|"""")*""|""(?:[^""\\\n]|\\.)*""|'(?:[^'\\\n]|\\.)'", "\"\"");
        var funde = new List<string>();
        foreach (Match m in Regex.Matches(code, @"\bLernplattform\.(GodotSpiel|GodotTeil)\b|\bStadtbau\.[A-Z]\w*"))
        {
            funde.Add("Namensraum " + m.Value);
        }
        foreach (Match m in Regex.Matches(code, @"\bLernplattform\.Core(?:\.[A-Z]\w*)+"))
        {
            // laengster Vorsatz, der ein Namensraum nur von Core ist; sonst ist der letzte Teil vielleicht ein Typ des Spiel-Kerns
            var teile = m.Value.Split('.');
            var gefunden = false;
            for (var i = teile.Length; i >= 2 && !gefunden; i--)
            {
                var ns = string.Join('.', teile.Take(i));
                if (NurCore.Contains(ns))
                {
                    funde.Add("Namensraum " + ns);
                    gefunden = true;
                }
            }
            if (!gefunden && teile.Skip(2).FirstOrDefault(CoreTypenImEngineRaum.Contains) is { } typ)
            {
                funde.Add("Typ " + typ);
            }
        }
        // Typname des Spiel-Kerns als Typ benutzt: vor einem Namen ("Typ name", "Typ? name"), vor ".", "<" oder "[" (statischer
        // Zugriff, Gattung, Feld) oder nach new/typeof/is/as; nicht als Glied "x.Name", Feld- oder Parametername ("int Zeilen;")
        foreach (Match m in Regex.Matches(code, @"(?<![\w.])[A-Z]\w*\b(?=\s*\??\s*[A-Za-z_@]|\s*[.<\[])|(?<=\b(?:new|is|as)\s+|\btypeof\(\s*)[A-Z]\w*\b"))
        {
            if (CoreTypenImEngineRaum.Contains(m.Value))
            {
                funde.Add("Typ " + m.Value);
            }
        }
        return [.. funde.Distinct()];
    }

    [Fact]
    public void Darstellung_KenntNurEngineUndGodot()
    {
        var dateien = Directory.GetFiles(Ordner, "*.cs", SearchOption.AllDirectories)
            .Where(d => !d.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !d.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)).ToList();
        Assert.True(dateien.Count >= 15, $"nur {dateien.Count} Dateien in {Ordner}");
        var alle = dateien.SelectMany(d => Funde(File.ReadAllText(d)).Select(f => (Datei: Path.GetRelativePath(Ordner, d).Replace('\\', '/'), Fund: f)))
            .Where(f => !Ausnahmen.Any(a => a.Datei == f.Datei && a.Fund == f.Fund)).Select(f => $"{f.Datei}: {f.Fund}").ToList();
        Assert.True(alle.Count == 0, "Spiel-Code in der Darstellung:\n" + string.Join("\n", alle));
    }

    /// <summary>Der Pruefbau verweist nur auf die Engine und bindet keine Datei von ausserhalb ein; das Godot-Spiel bindet den
    /// ganzen Ordner ein (gleiche Dateien in beiden Bauten).</summary>
    [Fact]
    public void Pruefbau_NurEngine_UndSpielBindetDenOrdnerEin()
    {
        var pruefbau = File.ReadAllText(Path.Combine(Ordner, "Pruefbau.csproj"));
        Assert.Equal(["Lernplattform.Engine"], EngineGrenzenTests.ProjektVerweise(pruefbau));
        Assert.DoesNotMatch(@"<Compile\s+Include", pruefbau);
        var spiel = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "Lernplattform.Godot.csproj"));
        Assert.Contains(@"<Compile Include=""..\Lernplattform.GodotEngine\**\*.cs""", spiel, StringComparison.Ordinal);
        Assert.Empty(Ausnahmen);
    }

    /// <summary>Gegenprobe: Spiel-Code in einer Datei der Darstellung wird gefunden, Engine-Code nicht.</summary>
    [Fact]
    public void Gegenprobe_SpielCode_WirdGefunden()
    {
        Assert.Equal(["Namensraum Lernplattform.Core.Texte"], Funde("using Lernplattform.Core.Texte;\nclass A { }"));
        Assert.Equal(["Namensraum Lernplattform.GodotSpiel"], Funde("using Lernplattform.GodotSpiel;"));
        Assert.Equal(["Namensraum Stadtbau.Core"], Funde("var x = Stadtbau.Core.Irgendwas.Wert;"));
        Assert.Equal(["Typ StadtSpiel"], Funde("using Lernplattform.Core.Spiel.Probe;\nclass A { StadtSpiel? s; }"));
        Assert.Equal(["Typ Stadt"], Funde("var s = new Lernplattform.Core.Spiel.Stadt();"));
        Assert.Equal(["Typ Spielstand"], Funde("Spielstand? s = null;"));
        Assert.Empty(Funde("var z = new { Zeilen = 2 }; var t = \"Stadt 1\";"));
        Assert.Empty(Funde("using Lernplattform.Core.Spiel.Probe;\nusing Lernplattform.Core.Stadtbau;\nclass A { StadtSzene? s; Kamera? k; }"));
        Assert.Empty(Funde("// StadtSpiel nur im Kommentar\nclass A { }"));
    }
}
