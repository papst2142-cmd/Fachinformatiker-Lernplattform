namespace Lernplattform.Tests;

/// <summary>
/// Nur Neustart (ARK-127a): auch der Ordner <c>jumprun/</c> uebergibt frisch Angelegtes nur ueber <c>ArkadeFesthalten</c>, gleich streng wie die
/// gemeinsame Grundlage (dieselbe Regel <see cref="ArkadeFesthaltenTests.Funde"/>). Eigene Datei, damit der gemeinsame Test auf jedem Spiel-Zweig gilt.
/// </summary>
public sealed class ArkadeNeustartFesthaltenTests
{
    private static string[] Dateien() =>
        Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "jumprun"), "*.cs", SearchOption.AllDirectories);

    [Fact]
    public void Neustart_UebergibtNurFestgehaltenes()
    {
        Assert.NotEmpty(Dateien());
        Assert.Empty(Dateien().SelectMany(d => ArkadeFesthaltenTests.Funde(File.ReadAllText(d)).Select(f => $"{Path.GetFileName(d)}: {f}")));
    }

    /// <summary>Gegenprobe: eine Neustart-Datei mit einer Zeile ohne Halten wird gefunden.</summary>
    [Fact]
    public void Gegenprobe_NeustartDateiOhneHalten()
    {
        var station = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "jumprun", "Station.Feines.cs"));
        var alt = station.Replace("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(", "(ImageTexture.CreateFromImage((", StringComparison.Ordinal);
        Assert.NotEqual(station, alt);
        Assert.Single(ArkadeFesthaltenTests.Funde(alt));
    }
}
