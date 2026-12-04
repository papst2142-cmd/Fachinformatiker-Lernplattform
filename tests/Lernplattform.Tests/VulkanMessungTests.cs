using System.Diagnostics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-628, MacBook A 1.50.0: macOS-Absturzmeldung durch die Vulkan-Probe, Rueckgabe 134). Abnahmesaetze:
/// (1) am Mac startet die Probe keinen Prozess mehr (also keine Absturzmeldung), der Bericht sagt ehrlich „nein (am Mac aus …)“;
/// (2) endet ein Probe-Prozess woanders mit Rueckgabe 134, steht weiter ehrlich „nein (… Rueckgabe 134 …)“ im Bericht;
/// (3) die Probe startet nie bei offenem Spiel und erst <see cref="VulkanRegeln.Ruhe"/> nach dem Verlassen. Dazu prueft der Test
/// am Quelltext, dass das Programm diese Regeln nutzt (die Oberflaeche ist kein Teil der Unit-Tests).
/// </summary>
public class VulkanMessungTests
{
    private static string Quelle(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", pfad));

    [Fact]
    public void AmMac_KeinProzess_BerichtEhrlich()
    {
        Assert.Empty(VulkanRegeln.Plan(mac: true, fenster: false));
        Assert.StartsWith("Vulkan-Probe: nein (am Mac aus", VulkanRegeln.AmMacAus, StringComparison.Ordinal);
        Assert.Matches(@"^Vulkan-Probe: (ja|nein) \(", VulkanRegeln.AmMacAus);
        Assert.Contains("VulkanRegeln.Plan(OperatingSystem.IsMacOS(),", Quelle("Spiel/VulkanMessung.cs"), StringComparison.Ordinal);
    }

    /// <summary>Gegenprobe: an Windows/Linux startet die Probe ihre Prozesse wie bisher.</summary>
    [Fact]
    public void Gegenprobe_OhneMac_ProbeLaeuft()
    {
        Assert.Equal(["Vulkan-Probe", "Vulkan-Fenster"], VulkanRegeln.Plan(mac: false, fenster: true));
        Assert.Equal(["Vulkan-Probe"], VulkanRegeln.Plan(mac: false, fenster: false));
    }

    /// <summary>Ein echter Prozess endet mit Rueckgabe 134 (wie am MacBook); der Bericht sagt „nein“ mit dieser Rueckgabe.</summary>
    [Fact]
    public void Rueckgabe134_BerichtSagtNein()
    {
        if (OperatingSystem.IsWindows())
        {
            return;   // braucht eine Unix-Shell
        }
        var start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("exit 134");
        using var p = Process.Start(start)!;
        p.WaitForExit();
        Assert.Equal("Vulkan-Probe: nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe 134; vermutlich Absturz im Treiber)\n",
            VulkanRegeln.OhneErgebnis("Vulkan-Probe", p.ExitCode));
        Assert.Contains("return VulkanRegeln.OhneErgebnis(titel, p.ExitCode);", Quelle("Spiel/VulkanMessung.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void NieBeiOffenemSpiel_ErstNachRuhe()
    {
        var jetzt = 1_000_000L;
        Assert.False(VulkanRegeln.Darf(spielOffen: true, ruhigAb: 0, jetzt));
        Assert.False(VulkanRegeln.Darf(spielOffen: false, ruhigAb: jetzt + 1, jetzt));
        // Gegenprobe: Spiel zu und Ruhe vorbei
        Assert.True(VulkanRegeln.Darf(spielOffen: false, ruhigAb: jetzt, jetzt));
        Assert.True(VulkanRegeln.Ruhe >= TimeSpan.FromSeconds(10));
        // die Spielseite meldet Betreten und Verlassen, die Probe wartet darauf
        var seite = Quelle("Spiel/SpielSeite.cs");
        Assert.Contains("VulkanMessung.SpielBetreten();", seite, StringComparison.Ordinal);
        Assert.Contains("VulkanMessung.SpielVerlassen();", seite, StringComparison.Ordinal);
        Assert.Contains("while (!Darf(Stopwatch.GetTimestamp()))", Quelle("Spiel/VulkanMessung.cs"), StringComparison.Ordinal);
    }
}
