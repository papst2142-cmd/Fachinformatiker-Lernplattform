using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Kurzplan P12-343 Abschnitt G4: "Avalonia im Vulkan-Modus, ein Dreieck aus eigenem
/// Vulkan-Bild ueber ICompositionGpuInterop ohne Kopie"): eigenes kleines Programm im Programm, nur fuer den Start-Test und
/// lokale Proben am PC (Umgebungsschalter <see cref="Schalter"/>, startet die Oberflaeche im Vulkan-Modus mit Rueckfall
/// OpenGL/Software). Ein Fenster 300 x 300 zeigt das Dreieck aus <see cref="VulkanProbe.Teilen"/>; die Probe liest das
/// Bild der Oberflaeche zurueck (Ja nur, wenn die Mitte das Dreieck zeigt) und schreibt die Zeilen in die Datei.
/// Im Auslieferzustand startet das nie.
/// </summary>
public sealed class VulkanFensterProbe : Application
{
    /// <summary>Umgebungsschalter: Wert = Datei fuer das Ergebnis.</summary>
    public const string Schalter = "LERNPLATTFORM_VULKAN_FENSTER";

    /// <summary>Umgebungsschalter "1": Fenster ausserhalb des Bildschirms (Probe im Programm am PC).</summary>
    public const string Versteckt = "LERNPLATTFORM_VULKAN_FENSTER_VERSTECKT";

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            var datei = Environment.GetEnvironmentVariable(Schalter) ?? "vulkan_fenster.txt";
            var w = new Window { Width = 300, Height = 300, Title = "Vulkan-Probe", Background = Brushes.Black };
            if (Environment.GetEnvironmentVariable(Versteckt) == "1")
            {
                // im Programm (Kind-Prozess am PC): Fenster weit ausserhalb des Bildschirms, ohne Rahmen, Taskleiste und Fokus
                w.WindowStartupLocation = WindowStartupLocation.Manual;
                w.Position = new PixelPoint(-20000, -20000);
                w.ShowInTaskbar = false;
                w.ShowActivated = false;
                w.WindowDecorations = WindowDecorations.None;
            }
            w.Opened += async (_, _) =>
            {
                string text;
                try
                {
                    text = await PruefenAsync(w);
                }
                catch (Exception e)
                {
                    text = "Vulkan-Fenster: nein (Ausnahme " + e.GetType().Name + ": " + e.Message + ")\n";
                }
                try
                {
                    File.WriteAllText(datei, text, new UTF8Encoding(false));
                }
                catch (IOException)
                {
                    Console.Write(text);
                }
                Console.Write(text);
                d.Shutdown(0);
            };
            d.MainWindow = w;
        }
        base.OnFrameworkInitializationCompleted();
    }

    private static async Task<string> PruefenAsync(Window w)
    {
        var zeilen = new List<string>();
        string Ergebnis(bool ja, string grund) =>
            "Vulkan-Fenster: " + (ja ? "ja" : "nein") + " (" + grund + ")\n" + string.Concat(zeilen.Select(z => "  " + z + "\n"));
        await Task.Delay(300);
        var compositor = ElementComposition.GetElementVisual(w)?.Compositor;
        if (compositor is null)
        {
            return Ergebnis(false, "kein Compositor");
        }
        // AvaloniaLocator.Current ist nicht oeffentlich: ueber Reflexion, nur um den Namen der Grafik zu nennen
        var aufloeser = typeof(AvaloniaLocator).GetProperty("Current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(null);
        var grafik = aufloeser?.GetType().GetMethod("GetService", [typeof(Type)])?.Invoke(aufloeser, [typeof(IPlatformGraphics)]);
        zeilen.Add("Grafik der Oberflaeche: " + (grafik?.GetType().FullName ?? "Software (keine Grafikkarte)"));
        var interop = await compositor.TryGetCompositionGpuInterop();
        if (interop is null)
        {
            var vulkan = grafik?.GetType().FullName?.Contains("Vulkan", StringComparison.Ordinal) == true;
            return Ergebnis(false, vulkan
                ? "Oberflaeche zeichnet mit Vulkan, aber der Treiber kann keine Bilder teilen (Avalonia braucht external_memory und external_semaphore)"
                : "Oberflaeche zeichnet nicht mit Vulkan und teilt keine Bilder");
        }
        zeilen.Add("Oberflaeche teilt: " + interop.GetType().Name + ", Bilder " + string.Join("/", interop.SupportedImageHandleTypes)
            + ", Semaphoren " + string.Join("/", interop.SupportedSemaphoreTypes));
        var windows = OperatingSystem.IsWindows();
        var art = windows ? KnownPlatformGraphicsExternalImageHandleTypes.VulkanOpaqueNtHandle
            : KnownPlatformGraphicsExternalImageHandleTypes.VulkanOpaquePosixFileDescriptor;
        if (!interop.SupportedImageHandleTypes.Contains(art))
        {
            return Ergebnis(false, "Oberflaeche nimmt kein Vulkan-Bild (" + art + "), sie zeichnet nicht mit Vulkan");
        }
        var sync = interop.GetSynchronizationCapabilities(art);
        zeilen.Add("Abgleich: " + sync + ", Kennung " + (interop.DeviceUuid is { } u ? Convert.ToHexString(u) : "keine"));
        var uhr = Stopwatch.StartNew();
        using var bild = VulkanProbe.Teilen(interop.DeviceUuid, windows);
        zeilen.AddRange(bild.Ergebnis.Zeilen);
        if (!bild.Ergebnis.Ja)
        {
            return Ergebnis(false, "eigenes Vulkan-Bild: " + bild.Ergebnis.Grund);
        }
        var eigenschaften = new PlatformGraphicsExternalImageProperties
        {
            Width = VulkanProbe.Seite,
            Height = VulkanProbe.Seite,
            Format = PlatformGraphicsExternalImageFormat.R8G8B8A8UNorm,
            MemorySize = bild.Groesse,
            MemoryOffset = 0,
            TopLeftOrigin = true,
            VulkanProperties = new PlatformGraphicsExternalImageVulkanProperties { Layout = 6 },
        };
        var importiert = interop.ImportImage(new PlatformHandle(bild.Handle, art), eigenschaften);
        await importiert.ImportCompleted;
        zeilen.Add("Bild uebernommen ohne Kopie: " + (importiert.IsLost ? "verloren" : "ja") + " nach " + uhr.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
        var flaeche = compositor.CreateDrawingSurface();
        var sicht = compositor.CreateSurfaceVisual();
        sicht.Surface = flaeche;
        sicht.Size = new Vector(VulkanProbe.Seite, VulkanProbe.Seite);
        ElementComposition.SetElementChildVisual(w, sicht);
        var zeigen = Stopwatch.StartNew();
        if ((sync & CompositionGpuImportedImageSynchronizationCapabilities.Automatic) != 0)
        {
            await flaeche.UpdateAsync(importiert);
        }
        else
        {
            return Ergebnis(false, "Oberflaeche verlangt Semaphoren (" + sync + "); die Probe gibt das Bild ohne Semaphore");
        }
        zeilen.Add("Bild gezeigt nach " + zeigen.Elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture) + " ms");
        await Task.Delay(200);
        using var schnapp = await compositor.CreateCompositionVisualSnapshot(sicht, 1);
        var px = new byte[4];
        var h = GCHandle.Alloc(px, GCHandleType.Pinned);
        try
        {
            schnapp.CopyPixels(new PixelRect(VulkanProbe.Seite / 2, VulkanProbe.Seite / 2, 1, 1), h.AddrOfPinnedObject(), 4, 4);
        }
        finally
        {
            h.Free();
        }
        // Bgra (Skia) oder Rgba: Rot 255, Gruen um 128, Blau 0
        var (rot, gruen, blau) = schnapp.Format == PixelFormat.Rgba8888 ? (px[0], px[1], px[2]) : (px[2], px[1], px[0]);
        var richtig = rot >= 250 && gruen is >= 120 and <= 136 && blau <= 5;
        zeilen.Add($"Oberflaeche zeigt in der Mitte {rot},{gruen},{blau} ({schnapp.Format}) -> {(richtig ? "Dreieck" : "FALSCH")}");
        ElementComposition.SetElementChildVisual(w, null);
        flaeche.Dispose();
        return Ergebnis(richtig, richtig ? "Dreieck aus eigenem Vulkan-Bild ohne Kopie in der Oberflaeche" : "Bild in der Oberflaeche falsch");
    }
}
