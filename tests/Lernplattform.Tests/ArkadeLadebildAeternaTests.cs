namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-122a: ein Arkade-Spiel kann sein erstes fertiges Bild selbst melden; bis dahin laesst der Wirt das Ladebild ueber allem stehen. Vorgabe: fertig
/// sofort nach <c>Beginnen</c>, wie bisher. Haengt an Godot, darum prueft der Test den Quelltext (Verhalten: Neustart mit <c>--bild-spaet</c>, Video erster Start).
/// Gleich wie <c>ArkadeLadebildTests</c> auf dem Zweig von Neustart, nur prueft er statt Neustart unser Spiel (dessen neue Dateien fehlen auf diesem Zweig).
/// </summary>
public sealed class ArkadeLadebildAeternaTests
{
    private static string Spiel() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "ArkadeSpiel.cs"));

    private static string Wirt() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"));

    /// <summary>Meldet ArkadeSpiel ohne eigene Angabe sofort nach Beginnen „fertig“?</summary>
    internal static bool VorgabeSofort(string spiel)
    {
        var i = spiel.IndexOf("public void Starten(ArkadeKontext kontext)", StringComparison.Ordinal);
        if (i < 0)
        {
            return false;
        }
        var rumpf = spiel[i..spiel.IndexOf("\n    }", i, StringComparison.Ordinal)];
        var beginnen = rumpf.IndexOf("Beginnen();", StringComparison.Ordinal);
        var fertig = rumpf.IndexOf("if (!MeldetErstesBild)", StringComparison.Ordinal);
        return beginnen >= 0 && fertig > beginnen && rumpf.Contains("ErstesBildFertig();", StringComparison.Ordinal)
            && spiel.Contains("protected virtual bool MeldetErstesBild => false;", StringComparison.Ordinal);
    }

    /// <summary>Hoert der Wirt vor dem Start auf die Meldung und haelt das Ladebild, solange das Spiel noch nicht fertig ist?</summary>
    internal static bool WirtHaelt(string wirt)
    {
        var i = wirt.IndexOf("private void Starten()", StringComparison.Ordinal);
        var rumpf = wirt[i..wirt.IndexOf("\n    }", i, StringComparison.Ordinal)];
        return rumpf.Contains("s.BildFertig += LadebildWeg;", StringComparison.Ordinal)
            && rumpf.Contains("if (spiel is { ErstesBildDa: false })", StringComparison.Ordinal) && rumpf.Contains("LadebildHalten();", StringComparison.Ordinal)
            && wirt.Contains("new CanvasLayer { Layer = 120, Name = \"Ladebild\" }", StringComparison.Ordinal);
    }

    [Fact]
    public void Spiel_Vorgabe_FertigSofort() => Assert.True(VorgabeSofort(Spiel()));

    [Fact]
    public void Gegenprobe_VorgabeMeldetSelbst() =>
        Assert.False(VorgabeSofort(Spiel().Replace("MeldetErstesBild => false;", "MeldetErstesBild => true;", StringComparison.Ordinal)));

    [Fact]
    public void Wirt_HaeltDasLadebild() => Assert.True(WirtHaelt(Wirt()));

    [Fact]
    public void Gegenprobe_WirtHaeltNicht() =>
        Assert.False(WirtHaelt(Wirt().Replace("            LadebildHalten();\n", "", StringComparison.Ordinal)));

    /// <summary>„Die Drachen“ melden wie bisher sofort (im Video des ersten Starts kein leeres Bild zwischen Ladebild und Spiel).</summary>
    [Fact]
    public void Drachen_NehmenDieVorgabe() =>
        Assert.DoesNotContain(Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "verteidigung"), "*.cs"),
            d => File.ReadAllText(d).Contains("MeldetErstesBild", StringComparison.Ordinal));
}
