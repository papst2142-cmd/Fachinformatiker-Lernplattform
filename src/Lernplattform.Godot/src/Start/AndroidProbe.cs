using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Lernplattform.Core.Daten;

namespace Lernplattform.GodotSpiel.Start;

/// <summary>
/// Eine Engine, U1 Messung M2 (Plan EE-13, Weisung EE-W24): startet das Godot-Programm als eigene APK (Start-Activity, ohne die
/// .NET-Android-App), welchen Datenordner sieht dann der Core? Nur wenn die Systemeigenschaft <c>debug.lernplattform.u1</c> = 1
/// ist (setzt nur die Emulator-Probe per <c>adb shell setprop</c>), schreibt der Modul-Start eine Zeile ins Systemprotokoll
/// (Kennung <c>LPU1</c>): Datenordner laut <see cref="Ablage"/>, HOME, Prozess und die Datenordner-Probe der App
/// (<c>update_probe.txt</c>). Sonst geschieht nichts.
/// </summary>
internal static class AndroidProbe
{
    public const string Eigenschaft = "debug.lernplattform.u1";

#pragma warning disable CA2255 // Modul-Start ist hier gewollt: frueher als jeder Godot-Knoten
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Frueh()
    {
        if (!OperatingSystem.IsAndroid())
        {
            return;
        }
        try
        {
            if (Lesen(Eigenschaft) != "1")
            {
                return;
            }
            var ordner = Ablage.Datenordner();
            var probe = Path.Combine(ordner, "update_probe.txt");
            var prozess = File.Exists("/proc/self/cmdline") ? File.ReadAllText("/proc/self/cmdline").TrimEnd('\0').Replace('\0', ' ') : "-";
            Schreiben("U1DATEN ordner=" + ordner
                + " vorhanden=" + (Directory.Exists(ordner) ? "ja" : "nein")
                + " home=" + (Environment.GetEnvironmentVariable("HOME") ?? "-")
                + " lad=" + Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                + " prozess=" + prozess
                + " probe=" + (File.Exists(probe) ? File.ReadAllText(probe).Trim() : "fehlt"));
        }
        catch (Exception e)
        {
            Schreiben("U1DATEN FEHLER " + e.GetType().Name + ": " + e.Message);
        }
    }

    private static string Lesen(string name)
    {
        var puffer = new byte[92]; // PROP_VALUE_MAX
        var laenge = __system_property_get(name, puffer);
        return laenge > 0 ? Encoding.UTF8.GetString(puffer, 0, laenge) : "";
    }

    private static void Schreiben(string text) => __android_log_write(4, "LPU1", text);

    [DllImport("libc", CharSet = CharSet.Ansi)]
    private static extern int __system_property_get(string name, byte[] wert);

    [DllImport("log", CharSet = CharSet.Ansi)]
    private static extern int __android_log_write(int prioritaet, string kennung, string text);
}
