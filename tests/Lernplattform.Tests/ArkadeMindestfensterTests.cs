namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-117 (Fund AEA-14): am PC wird das Fenster eines Arkade-Spiels nie kleiner als seine Mindestgroesse (<c>min_fenster</c> in
/// <c>arkade.json</c>, sonst 1280 x 720), Tablet und Handy unveraendert. Wirt.cs haengt an Godot, darum prueft der Test den Quelltext.
/// </summary>
public sealed class ArkadeMindestfensterTests
{
    private static string Wirt() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"));

    /// <summary>Setzt der Wirt die Mindestgroesse beim Start, bevor er das Fenster meldet, mit dem Standard 1280 x 720 und nur am PC mit Bildschirm?</summary>
    internal static bool HaeltMindestgroesse(string wirt)
    {
        var bereit = wirt[wirt.IndexOf("override void _Ready()", StringComparison.Ordinal)..];
        var aufruf = bereit.IndexOf("Mindestgroesse();", StringComparison.Ordinal);
        var meldung = bereit.IndexOf("Protokoll($\"Start ", StringComparison.Ordinal);
        var i = wirt.IndexOf("private void Mindestgroesse()", StringComparison.Ordinal);
        if (aufruf < 0 || meldung < aufruf || i < 0)
        {
            return false;
        }
        var rumpf = wirt[i..wirt.IndexOf("\n    }", i, StringComparison.Ordinal)];
        return rumpf.Contains("OS.HasFeature(\"mobile\")", StringComparison.Ordinal) && rumpf.Contains("DisplayServer.WindowSetMinSize(min);", StringComparison.Ordinal)
            && rumpf.Contains("DisplayServer.WindowSetSize(", StringComparison.Ordinal) && rumpf.Contains("PaketWert(_paket, \"min_fenster\")", StringComparison.Ordinal)
            && wirt.Contains("MindestfensterStandard = new(1280, 720);", StringComparison.Ordinal);
    }

    [Fact]
    public void Wirt_HaeltDieMindestgroesse() => Assert.True(HaeltMindestgroesse(Wirt()));

    [Fact]
    public void Gegenprobe_OhneAufruf() => Assert.False(HaeltMindestgroesse(Wirt().Replace("        Mindestgroesse();\n", "", StringComparison.Ordinal)));

    [Fact]
    public void Gegenprobe_NurMerken_OhneVergroessern() =>
        Assert.False(HaeltMindestgroesse(Wirt().Replace("DisplayServer.WindowSetSize(", "DisplayServer.WindowGetSize(", StringComparison.Ordinal)));

    [Fact]
    public void Neustart_HatKeineEigeneAngabe_StandardGilt() =>
        Assert.DoesNotContain("min_fenster", File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart", "arkade.json")), StringComparison.Ordinal);
}
