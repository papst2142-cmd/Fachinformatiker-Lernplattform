using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Lernplattform.Android
{
    [Application]
    public class Application : AvaloniaAndroidApplication<App>
    {
        protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        {
            // Welle Grafik G4a (A 1.49.0): Zeilen der Vulkan-Probe auch ins Systemprotokoll (Emulator-Probe der CI liest sie)
            Lernplattform.Spiel.VulkanMessung.Protokoll = z => global::Android.Util.Log.Info("VULKANPROBE", "VULKANPROBE: " + z);
            return base.CustomizeAppBuilder(builder)
            .WithInterFont();
        }
    }
}
