namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-122a/ARK-125a, nur Neustart: Neustart meldet sein erstes Bild wie bisher sofort; nur die Probe <c>--bild-spaet SEKUNDEN</c> meldet spaet
/// (Beleg, dass der Wirt das Ladebild dann stehen laesst). Eigene Datei, damit der gemeinsame <c>ArkadeLadebildTests</c> auf jedem Spiel-Zweig gilt.
/// </summary>
public sealed class ArkadeNeustartLadebildTests
{
    private static string Probe() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "jumprun", "Neustart.Probe.cs"));

    /// <summary>Meldet Neustart nur mit <c>--bild-spaet</c> selbst, und dann ueber einen Zeitgeber, der <c>ErstesBildFertig</c> ruft?</summary>
    internal static bool NurProbeSpaet(string probe) =>
        probe.Contains("protected override bool MeldetErstesBild => _bildSpaet > 0;", StringComparison.Ordinal)
        && probe.Contains("Wert(\"--bild-spaet\")", StringComparison.Ordinal)
        && probe.Contains("GetTree().CreateTimer(_bildSpaet).Timeout += ErstesBildFertig;", StringComparison.Ordinal);

    [Fact]
    public void Neustart_MeldetNurInDerProbeSpaet() => Assert.True(NurProbeSpaet(Probe()));

    [Fact]
    public void Gegenprobe_MeldetImmerSelbst() =>
        Assert.False(NurProbeSpaet(Probe().Replace("MeldetErstesBild => _bildSpaet > 0;", "MeldetErstesBild => true;", StringComparison.Ordinal)));

    [Fact]
    public void Gegenprobe_OhneZeitgeber() =>
        Assert.False(NurProbeSpaet(Probe().Replace("Timeout += ErstesBildFertig;", "Timeout += () => { };", StringComparison.Ordinal)));
}
