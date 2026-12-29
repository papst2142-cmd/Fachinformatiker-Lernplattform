namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-122: die gemeinsame <c>ArkadeEingabe.cs</c> hat wieder <c>Belegen(aufgabe, womit)</c> (unveraendert aus Laternenwacht f065355): legt die
/// Tasten und Maustasten einer Aufgabe beiseite und setzt die neue, Controller-Knoepfe bleiben; <c>Aufraeumen</c> legt alles zurueck. Das Verhalten prueft die
/// Probe des Wirts <c>--belegenprobe</c> in Godot; dieser Test haelt Quelltext, Probe und Liste der gemeinsamen Dateien fest.
/// </summary>
public sealed class ArkadeBelegenTests
{
    private static string Eingabe() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "ArkadeEingabe.cs"));

    private static string Wirt() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"));

    /// <summary>Hat Belegen den Rumpf aus Laternenwacht: Tasten und Maustasten beiseite, Maustaste nach Namen, sonst Taste?</summary>
    internal static bool BelegtUm(string eingabe)
    {
        var i = eingabe.IndexOf("public static void Belegen(string aufgabe, string womit)", StringComparison.Ordinal);
        if (i < 0)
        {
            return false;
        }
        var rumpf = eingabe[i..eingabe.IndexOf("\n    }", i, StringComparison.Ordinal)];
        return rumpf.Contains("BeiseiteLegen(aufgabe, e => e is InputEventKey or InputEventMouseButton);", StringComparison.Ordinal)
            && rumpf.Contains("\"Maus links\" => MouseButton.Left, \"Maus rechts\" => MouseButton.Right, \"Maus Mitte\" => MouseButton.Middle", StringComparison.Ordinal)
            && rumpf.Contains("MausTaste(aufgabe, m);", StringComparison.Ordinal) && rumpf.Contains("TasteDazu(aufgabe, womit);", StringComparison.Ordinal);
    }

    [Fact]
    public void Eingabe_HatBelegen() => Assert.True(BelegtUm(Eingabe()));

    [Fact]
    public void Gegenprobe_OhneBeiseiteLegen() =>
        Assert.False(BelegtUm(Eingabe().Replace("BeiseiteLegen(aufgabe, e => e is InputEventKey or InputEventMouseButton);", "", StringComparison.Ordinal)));

    [Fact]
    public void Gegenprobe_OhneBelegen() =>
        Assert.False(BelegtUm(Eingabe().Replace("public static void Belegen(", "public static void BelegenAlt(", StringComparison.Ordinal)));

    /// <summary>Die Probe des Wirts legt um, prueft und raeumt auf; ihre Gegenprobe nimmt Taste statt Belegen.</summary>
    [Fact]
    public void Wirt_HatDieBelegenprobe()
    {
        var w = Wirt();
        Assert.Contains("ArkadeEingabe.Belegen(schiessen, \"Maus rechts\");", w, StringComparison.Ordinal);
        Assert.Contains("ArkadeEingabe.Taste(schiessen, \"Maus rechts\");", w, StringComparison.Ordinal);
        Assert.Contains("ArkadeEingabe.Aufraeumen();", w, StringComparison.Ordinal);
        Assert.Contains("BELEGENPROBE fertig", w, StringComparison.Ordinal);
    }

    /// <summary>ArkadeBelegung.cs steht fest in der Liste der gemeinsamen Dateien, und jede Datei der Liste gibt es.</summary>
    [Fact]
    public void Liste_DerGemeinsamenDateien_MitBelegung()
    {
        var liesmich = File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "LIESMICH.md"));
        var i = liesmich.IndexOf("Gemeinsame Grundlage, die jedes Spiel bytegleich übernimmt", StringComparison.Ordinal);
        Assert.True(i >= 0);
        var liste = liesmich[i..liesmich.IndexOf("\n\n", i, StringComparison.Ordinal)];
        Assert.Contains("`ArkadeBelegung.cs`", liste, StringComparison.Ordinal);
        var arkade = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade");
        foreach (var datei in new[] { "ArkadeEingabe.cs", "ArkadeSpiel.cs", "ArkadeKontext.cs", "ArkadeLader.cs", "ArkadeEnde.cs", "ArkadeFenster.cs", "ArkadeFlaeche.cs",
            "ArkadeSchild.cs", "ArkadeFesthalten.cs", "ArkadeFadenkreuz.cs", "ArkadeTouchKnoepfe.cs", "ArkadeTouchSticks.cs" })
        {
            Assert.Contains($"`{datei}`", liste, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(arkade, datei)), datei);
        }
        Assert.True(File.Exists(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Logik", "ArkadeBelegung.cs")));
    }
}
