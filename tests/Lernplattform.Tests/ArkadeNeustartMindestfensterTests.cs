namespace Lernplattform.Tests;

/// <summary>Nur Neustart (ARK-127a, aus <c>ArkadeMindestfensterTests</c> herausgenommen): Neustart hat keine eigene Mindestgroesse, es gilt der Standard.</summary>
public sealed class ArkadeNeustartMindestfensterTests
{
    [Fact]
    public void Neustart_HatKeineEigeneAngabe_StandardGilt() =>
        Assert.DoesNotContain("min_fenster", File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart", "arkade.json")), StringComparison.Ordinal);
}
