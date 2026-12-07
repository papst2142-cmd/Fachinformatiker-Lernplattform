using System.Diagnostics;
using System.Globalization;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;
using Lernplattform.Spiel.Vulkan;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684): Zeichenweg Vulkan im Start-Test.
/// <list type="number">
/// <item>Immer: das eingebaute SPIR-V passt zu den heutigen Shader-Quellen (Gegenprobe: eine geaenderte Quelle hat keins), und
/// die Zeile „Zeichenweg: …“ steht im Bericht.</item>
/// <item>Nur mit <c>LERNPLATTFORM_VULKAN=an</c> (Geraet mit Vulkan, lokal lavapipe): die Flaeche zeichnet ueber Vulkan; Gegenproben
/// Geraet verloren, Erweiterung fehlt, Probe des ersten Bilds ungleich, Notschalter aus und Absturz-Merker schalten je auf
/// OpenGL mit Grund, das Bild laeuft weiter. Ohne Vulkan (CI-Rechner) steht nur eine Info-Zeile da (nie ein Fund).</item>
/// </list>
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> ZeichenwegG4bAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Zeichenweg: " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Zeichenweg " + punkt + ": " + wert);
                funde++;
            }
        }
        Pruefe("SPIR-V passt zur Quelle", VulkanShaderQuellen.SpirvFehlt() is null,
            (VulkanShaderQuellen.SpirvFehlt() ?? "ja") + string.Create(inv, $", {VulkanShaderQuellen.SpirvZahl} Programme"));
        var (ecke, pixel) = VulkanShaderQuellen.Alle().First();
        Pruefe("Gegenprobe geaenderte Quelle ohne SPIR-V", VulkanShaderQuellen.SpirvDa(ecke, pixel) && !VulkanShaderQuellen.SpirvDa(ecke + " ", pixel),
            "Quelle da " + VulkanShaderQuellen.SpirvDa(ecke, pixel) + ", geaendert da " + VulkanShaderQuellen.SpirvDa(ecke + " ", pixel));
        var schalter = Environment.GetEnvironmentVariable(Zeichenweg.Notschalter);
        if (schalter != "an")
        {
            Messwerte.Notiere("Zeichenweg: " + ZeichenwegJetzt.Zeile + " (Info; Gegenproben nur mit " + Zeichenweg.Notschalter + "=an)");
            return funde;
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null || !await GlAbwartenAsync(seite))
        {
            Pruefe("3D da", false, "Spiel oder 3D fehlt");
            return funde;
        }
        var f = seite.Flaeche;
        async Task<bool> Bilder(int n)
        {
            var uhr = Stopwatch.StartNew();
            for (var i = 0; i < n && uhr.Elapsed < TimeSpan.FromSeconds(60); i++)
            {
                f.RequestNextFrameRendering();
                var bild = f.NaechstesBildAsync();
                if (await Task.WhenAny(bild, Task.Delay(8000)) != bild)
                {
                    return false;
                }
            }
            return true;
        }
        async Task<bool> Neu()
        {
            f.ZeichenwegNeuFuerTests();
            var uhr = Stopwatch.StartNew();
            await Task.Delay(100);
            while (!f.GlBereit && uhr.Elapsed < TimeSpan.FromSeconds(30))
            {
                f.RequestNextFrameRendering();
                await Task.Delay(50);
            }
            return f.GlBereit && await Bilder(10);
        }
        await Bilder(10);
        Pruefe("zeichnet ueber Vulkan", f.ZeichnetMitVulkan && ZeichenwegJetzt.Zeile.StartsWith("Zeichenweg: Vulkan (", StringComparison.Ordinal), ZeichenwegJetzt.Zeile);
        Pruefe("Bericht nennt den Zeichenweg", f.Zeiten.Kopf.Contains("Zeichenweg: ", StringComparison.Ordinal) || ZeichenwegJetzt.Zeile.Length > 0, ZeichenwegJetzt.Zeile);
        var merker = ZeichenwegJetzt.Ordner is { } o ? Path.Combine(o, Zeichenweg.MerkerDatei) : null;
        var b0 = f.RingBilder + f.KopieBilder;
        var lief = await Bilder(Zeichenweg.BilderBisSicher + 10);
        Pruefe("Absturz-Merker nach genug Bildern weg", lief && (merker is null || !File.Exists(merker)),
            string.Create(inv, $"Bilder +{f.RingBilder + f.KopieBilder - b0}, Merker da {merker is not null && File.Exists(merker)}"));

        // Weisung B-06 / P12-702 Punkt 1: wo wartet der Vulkan-Weg je Bild? (Info, kein Fund)
        async Task Schrittmessung(string weg)
        {
            var liste = new List<BildZeiten.Bild>();
            var alt = StadtFlaeche.Mitschnitt;
            var ab = VulkanRing.Schritte.Anzahl;
            var sofort = VulkanRing.Schritte.SofortGeschickt;
            StadtFlaeche.Mitschnitt = liste;
            await Bilder(120);
            StadtFlaeche.Mitschnitt = alt;
            double M(Func<BildZeiten.Bild, double> w)
            {
                var l = liste.Skip(20).Select(w).Order().ToList();
                return l.Count == 0 ? double.NaN : l[l.Count / 2];
            }
            var (abg, frei, wart, n) = VulkanRing.Schritte.Mitte(ab + 20);
            Messwerte.Notiere(string.Create(inv,
                $"Zeichenweg Schritte {weg}: {liste.Count} Bilder, Mitte Zeichnen {M(b => b.ZeichnenMs):F2} ms, Danach {M(b => b.DanachMs):F2} ms, Abstand {M(b => b.AbstandMs):F2} ms; Ring {n} Bilder: Abgeben {abg:F2} ms, danach frei bis zum Abschluss {frei:F2} ms, Warten auf die Grafikkarte {wart:F2} ms, sofort geschickt {VulkanRing.Schritte.SofortGeschickt - sofort} (Info)"));
        }
        await Schrittmessung(f.ZeichnetMitVulkan ? "Vulkan" : "OpenGL");

        // Gegenproben: je ein Fehler; danach zeichnet die Flaeche mit OpenGL weiter (Grund im Bericht), dann wieder Vulkan
        async Task Gegenprobe(string name, Action ausloesen, string erwartet, bool neuEinrichten, Action? danach = null, Func<Task>? messen = null)
        {
            ausloesen();
            var weiter = neuEinrichten ? await Neu() : await Bilder(5);
            weiter = weiter && await Bereit() && await Bilder(30);
            if (messen is not null)
            {
                await messen();
            }
            Pruefe("Gegenprobe " + name, weiter && !f.ZeichnetMitVulkan && ZeichenwegJetzt.Zeile.StartsWith("Zeichenweg: OpenGL (", StringComparison.Ordinal)
                && ZeichenwegJetzt.Zeile.Contains(erwartet, StringComparison.Ordinal), ZeichenwegJetzt.Zeile + ", Bilder liefen " + weiter);
            VulkanRing.FehlerFuerTests = null;
            danach?.Invoke();
            ZeichenwegJetzt.ZuruecksetzenFuerTests();
            var zurueck = await Neu();
            Pruefe("nach " + name + " wieder Vulkan", zurueck && f.ZeichnetMitVulkan, ZeichenwegJetzt.Zeile);
        }
        async Task<bool> Bereit()
        {
            var uhr = Stopwatch.StartNew();
            while (!f.GlBereit && uhr.Elapsed < TimeSpan.FromSeconds(30))
            {
                f.RequestNextFrameRendering();
                await Task.Delay(50);
            }
            return f.GlBereit;
        }
        await Gegenprobe("Geraet verloren", () => VulkanRing.FehlerFuerTests = "verloren", "VK_ERROR_DEVICE_LOST", false);
        await Gegenprobe("Erweiterung fehlt", () => VulkanRing.FehlerFuerTests = "anlegen", "Erweiterung fehlt", true);
        await Gegenprobe("Probe des ersten Bilds", () => VulkanRing.FehlerFuerTests = "probe", "Probe des ersten Bilds", true);
        await Gegenprobe("Notschalter aus", () => Environment.SetEnvironmentVariable(Zeichenweg.Notschalter, "aus"), "Notschalter", true,
            () => Environment.SetEnvironmentVariable(Zeichenweg.Notschalter, "an"), () => Schrittmessung("OpenGL"));
        if (merker is not null)
        {
            await Gegenprobe("Absturz-Merker", () => { File.WriteAllText(merker, "Gegenprobe Start-Test"); ZeichenwegJetzt.MerkerWieNeuerStartFuerTests(); }, "Absturz beim letzten Start", true,
                () => File.Delete(merker));
        }
        return funde;
    }
}
