using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-628, MacBook A 1.50.0: macOS-Absturzmeldung durch die Vulkan-Probe, Rueckgabe 134). Abnahmesaetze:
/// (1) die Probe laeuft auch am Mac (Nico 04.12.2026 07:12 MEZ); stuerzt sie im Treiber ab, endet ihr Prozess ohne Systemmeldung
/// (Absturz-Fang, Rueckgabe 6) und der Bericht sagt ehrlich „nein … Absturz im Treiber“ mit dem letzten Schritt und Fehlertext;
/// (2) Gegenprobe: ohne Fang endet derselbe Absturz durch das Signal (Rueckgabe 134, macOS-Meldung);
/// (3) die Probe startet nie bei offenem Spiel und erst <see cref="VulkanRegeln.Ruhe"/> nach dem Verlassen. Dazu prueft der Test
/// am Quelltext, dass das Programm diese Regeln nutzt (die Oberflaeche ist kein Teil der Unit-Tests).
/// </summary>
public class VulkanMessungTests
{
    private static string Quelle(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", pfad));

    /// <summary>Nico 04.12.2026 07:12 MEZ: „Der Vulkan Test soll am Mac gemacht werden“: die Probe laeuft auch am Mac.</summary>
    [Fact]
    public void AmMac_ProbeLaeuft()
    {
        Assert.Equal(["Vulkan-Probe"], VulkanRegeln.Plan(fenster: false));
        var quelle = Quelle("Spiel/VulkanMessung.cs");
        Assert.Contains("VulkanRegeln.Plan(OperatingSystem.IsWindows() || OperatingSystem.IsLinux())", quelle, StringComparison.Ordinal);
        Assert.DoesNotContain("AmMacAus", quelle, StringComparison.Ordinal);
    }

    /// <summary>Gegenprobe: an Windows/Linux kommt die Fenster-Probe dazu wie bisher.</summary>
    [Fact]
    public void Gegenprobe_MitFenster_ZweiProzesse()
    {
        Assert.Equal(["Vulkan-Probe", "Vulkan-Fenster"], VulkanRegeln.Plan(fenster: true));
    }

    /// <summary>
    /// Ein echter Prozess stuerzt mit abort() ab (wie die Probe am MacBook unter A 1.50.0, Rueckgabe 134). Mit dem Absturz-Fang endet
    /// er regulaer mit Rueckgabe 6 (kein Ende durch ein Signal, also keine macOS-Meldung „unerwartet beendet“); der Bericht sagt
    /// ehrlich „nein … Absturz im Treiber, ohne Systemmeldung abgefangen“ mit dem letzten Schritt. Gegenprobe ohne Fang: 134.
    /// </summary>
    [Fact]
    public void AbsturzMitFang_OhneSystemmeldung_BerichtEhrlich()
    {
        if (OperatingSystem.IsWindows())
        {
            return;   // Signale gibt es nur unter macOS/Linux; Windows schaltet das Fehlerfenster ueber SetErrorMode ab
        }
        Assert.Equal(AbsturzFang.Rueckgabe, VulkanAbsturzKind.Starten(mitFang: true));
        var zeile = VulkanRegeln.OhneErgebnis("Vulkan-Probe", AbsturzFang.Rueckgabe, "Shader und Pipeline anlegen", "[mvk-error] Fehler");
        Assert.Equal("Vulkan-Probe: nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe 6; Absturz im Treiber, ohne Systemmeldung "
            + "abgefangen; letzter Schritt: Shader und Pipeline anlegen)\n  Fehlertext: [mvk-error] Fehler\n", zeile);
        Assert.Matches(@"^Vulkan-Probe: nein \(", zeile);
        var quelle = Quelle("Spiel/VulkanMessung.cs");
        Assert.Contains("AbsturzFang.Einrichten();", quelle, StringComparison.Ordinal);
        Assert.Contains("return VulkanRegeln.OhneErgebnis(titel, p.ExitCode, schritt, fehlertext);", quelle, StringComparison.Ordinal);
        // jeder Abschnitt der Probe meldet seinen Schritt vorher
        Assert.True(Quelle("Spiel/VulkanProbe.cs").Split("Melde(").Length - 1 >= 12);
    }

    /// <summary>Gegenprobe: derselbe Absturz ohne Fang endet durch das Signal (Rueckgabe 134 wie am MacBook unter A 1.50.0).</summary>
    [Fact]
    public void Gegenprobe_AbsturzOhneFang_Rueckgabe134()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        Assert.Equal(134, VulkanAbsturzKind.Starten(mitFang: false));
        Assert.Contains("vermutlich Absturz im Treiber", VulkanRegeln.OhneErgebnis("Vulkan-Probe", 134), StringComparison.Ordinal);
    }

    /// <summary>
    /// Weisung P12-632: stuerzt die Probe am Mac ab, folgt ein zweiter Versuch mit schonenden MoltenVK-Einstellungen (alle Namen
    /// gibt es in MoltenVK 1.4.0 als MVK_CONFIG_*). Gegenprobe: nach einem Ergebnis und an anderen Systemen kein zweiter Versuch.
    /// </summary>
    [Fact]
    public void AmMac_NachAbsturz_ZweiterVersuchSchonend_Gegenprobe()
    {
        var absturz = VulkanRegeln.OhneErgebnis("Vulkan-Probe", AbsturzFang.Rueckgabe, "Geraet anlegen");
        Assert.True(VulkanRegeln.ZweiterVersuch(mac: true, absturz));
        Assert.False(VulkanRegeln.ZweiterVersuch(mac: false, absturz));
        Assert.False(VulkanRegeln.ZweiterVersuch(mac: true, "Vulkan-Probe: ja (Vulkan 1.1.323 zeichnet richtig)\n"));
        Assert.False(VulkanRegeln.ZweiterVersuch(mac: true, "Vulkan-Probe: nein (kein Grafikspeicher (vkAllocateMemory = -2))\n"));
        Assert.Equal("0", VulkanRegeln.Schonend["MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS"]);
        Assert.Equal("0", VulkanRegeln.Schonend["MVK_CONFIG_USE_MTLHEAP"]);
        Assert.All(VulkanRegeln.Schonend.Keys, k => Assert.StartsWith("MVK_CONFIG_", k, StringComparison.Ordinal));
        Assert.Contains("VulkanRegeln.ZweiterVersuch(OperatingSystem.IsMacOS(), teil)", Quelle("Spiel/VulkanMessung.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Fehlertext_LetzteDreiZeilen_Gekuerzt()
    {
        Assert.Equal("", VulkanRegeln.Fehlertext(null));
        Assert.Equal("b | c | d", VulkanRegeln.Fehlertext("a\nb\n\n c \nd\n"));
        Assert.Equal(400, VulkanRegeln.Fehlertext(new string('x', 1000)).Length);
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
        var seite = AltesSpiel.Lesen("SpielSeite.cs");   // A 1.67.0: Kopie des geloeschten alten Spiels (Stand A 1.66.3)
        Assert.Contains("VulkanMessung.SpielBetreten();", seite, StringComparison.Ordinal);
        Assert.Contains("VulkanMessung.SpielVerlassen();", seite, StringComparison.Ordinal);
        // A 1.53.0 (P12-694): ausser ein Betreten wartet auf die erste Probe dieser Version (VulkanProbeZeitpunktTests)
        Assert.Contains("while (!SpielWartet && !Darf(Stopwatch.GetTimestamp()))", Quelle("Spiel/VulkanMessung.cs"), StringComparison.Ordinal);
    }
}

/// <summary>Kind-Prozess fuer <see cref="VulkanMessungTests"/>: richtet (oder nicht) den Absturz-Fang ein und ruft abort().</summary>
internal static class VulkanAbsturzKind
{
    private const string Variable = "LERNPLATTFORM_TEST_VULKAN_ABSTURZ";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void Abbruch();

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Kind()
    {
        var art = Environment.GetEnvironmentVariable(Variable);
        if (string.IsNullOrEmpty(art))
        {
            return;
        }
        if (art == "fang")
        {
            AbsturzFang.Einrichten();
        }
        var bib = NativeLibrary.Load(OperatingSystem.IsMacOS() ? "/usr/lib/libSystem.B.dylib" : "libc.so.6");
        Marshal.GetDelegateForFunctionPointer<Abbruch>(NativeLibrary.GetExport(bib, "abort"))();
        Environment.Exit(99);
    }

    /// <summary>Startet das Kind und gibt seine Rueckgabe.</summary>
    public static int Starten(bool mitFang)
    {
        var programm = Environment.ProcessPath!;
        var start = new ProcessStartInfo(programm) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(programm).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(typeof(VulkanAbsturzKind).Assembly.Location);
        }
        start.Environment[Variable] = mitFang ? "fang" : "ohne";
        // kein Speicherabbild der Laufzeit beim Absturz (Gegenprobe)
        start.Environment["DOTNET_DbgEnableMiniDump"] = "0";
        using var p = Process.Start(start)!;
        _ = p.StandardOutput.ReadToEndAsync();
        _ = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(TimeSpan.FromSeconds(60)))
        {
            p.Kill(true);
            throw new InvalidOperationException("Absturz-Kind haengt");
        }
        return p.ExitCode;
    }
}
