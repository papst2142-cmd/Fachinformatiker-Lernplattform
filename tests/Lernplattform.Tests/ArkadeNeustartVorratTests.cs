using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>Neustart (ARK-103): Dateien kommen nur ueber den Vorrat, der sie festhaelt; sonst meldet Godot nach einer Bereinigung „Handle is not initialized“.</summary>
public sealed partial class ArkadeNeustartVorratTests
{
    [GeneratedRegex(@"\b(GD\s*\.\s*Load|ResourceLoader\s*\.\s*Load\w*)\b")]
    private static partial Regex Ladestelle();

    [GeneratedRegex(@"\.\s*Dispose\s*\(|\busing\s+(var|\(var)\s+\w+\s*=\s*(Vorrat|GD|ResourceLoader)\b")]
    private static partial Regex Freigabe();

    private static IEnumerable<(string Datei, string Zeile)> Zeilen() =>
        Directory.EnumerateFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "jumprun"), "*.cs", SearchOption.AllDirectories)
            .SelectMany(f => File.ReadLines(f).Where(z => !z.TrimStart().StartsWith("//", StringComparison.Ordinal)).Select(z => (Path.GetFileName(f), z.Trim())));

    [Fact]
    public void Dateien_KommenNurUeberDenVorrat()
    {
        var stellen = Zeilen().Where(z => Ladestelle().IsMatch(z.Zeile)).ToList();
        Assert.Equal(["Vorrat.cs"], stellen.Select(s => s.Datei));
        Assert.True(Zeilen().Count(z => z.Zeile.Contains("Vorrat.Laden<", StringComparison.Ordinal)) >= 10, "Der Waechter findet die Ladestellen des Spiels nicht mehr.");
    }

    [Fact]
    public void GeteilteDateien_WerdenNieVonHandFreigegeben() =>
        Assert.DoesNotContain(Zeilen(), z => Freigabe().IsMatch(z.Zeile));

    [Theory]
    [InlineData("var n = GD.Load<PackedScene>(pfad);", true)]
    [InlineData("var n = ResourceLoader.Load(pfad);", true)]
    [InlineData("ResourceLoader.LoadThreadedRequest(pfad);", true)]
    [InlineData("if (ResourceLoader.Exists(pfad))", false)]
    [InlineData("var n = Vorrat.Laden<PackedScene>(pfad);", false)]
    public void Waechter_ErkenntLadestellen(string zeile, bool gefunden) => Assert.Equal(gefunden, Ladestelle().IsMatch(zeile));
}
