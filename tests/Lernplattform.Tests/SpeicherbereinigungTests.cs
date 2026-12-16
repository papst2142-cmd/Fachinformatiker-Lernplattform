using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>Weisung L-60: Zeile und Fund der Start-Test-Pruefung der Speicherbereinigung (mit Gegenprobe).</summary>
public sealed class SpeicherbereinigungTests
{
    private static readonly Dictionary<string, object> Werte = new() { ["GCDynamicAdaptationMode"] = 1L, ["GCHeapCount"] = 3L };

    [Fact]
    public void Server_IstKeinFund()
    {
        var (zeile, fund) = Speicherbereinigung.Pruefen(true, true, Werte, 3);
        Assert.False(fund);
        Assert.Equal("Speicherbereinigung (L-60): alle Kerne (Server), Hintergrund an, DATAS an, Heaps 3, 3 Kerne", zeile);
    }

    [Fact]
    public void Workstation_IstFund_Gegenprobe()
    {
        var (zeile, fund) = Speicherbereinigung.Pruefen(false, true, Werte, 3);
        Assert.True(fund);
        var zeilen = zeile.Split('\n');
        Assert.StartsWith("Speicherbereinigung (L-60): ein Faden (Workstation)", zeilen[0], StringComparison.Ordinal);
        Assert.Contains("DATAS aus", zeilen[0], StringComparison.Ordinal);
        Assert.StartsWith("  FEHLER: ", zeilen[1], StringComparison.Ordinal);
    }
}
