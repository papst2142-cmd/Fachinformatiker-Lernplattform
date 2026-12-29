using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Velopack;

namespace Lernplattform.GodotSpiel.Start;

/// <summary>
/// Eine Engine, U1 Messung M1 (Plan EE-13, Weisung EE-W24): der frueheste Punkt im .NET-Teil des Godot-Programms. Der
/// Modul-Start laeuft, bevor Godot den ersten Typ dieses Programms benutzt (Export: Einstieg GodotPlugins.Game.Main). Hier
/// soll spaeter <c>VelopackApp.Run</c> stehen, wie heute ganz oben in <c>Lernplattform.Desktop/Program.Main</c>.
/// Ohne die Umgebung <c>LERNPLATTFORM_HAKEN_PROBE</c> tut der Haken nichts (Programm unveraendert). Mit ihr schreibt er eine
/// Zeile <c>HAKEN ms=… args=… nativ=…</c> in die genannte Datei (vollstaendiger Pfad: Godot wechselt beim Start in den
/// Ordner des Programms): Zeit seit Prozessstart, was .NET als Startargumente sieht und
/// was das System sieht. Mit <c>LERNPLATTFORM_HAKEN_VELOPACK=1</c> ruft er danach Velopack mit den Argumenten des Systems
/// (Installations-Schritte enden dort mit dem Prozess).
/// </summary>
internal static class VelopackHaken
{
    public const string ProbeUmgebung = "LERNPLATTFORM_HAKEN_PROBE";
    public const string VelopackUmgebung = "LERNPLATTFORM_HAKEN_VELOPACK";
    /// <summary>Nur Probe: Ordner eines Velopack-Feeds; ist dort eine neuere Version, laedt der Haken sie und spielt sie ein
    /// (<c>ApplyUpdatesAndExit</c>), wie spaeter "Nach Updates suchen" im Godot-Programm.</summary>
    public const string UpdateUmgebung = "LERNPLATTFORM_HAKEN_UPDATE";
    /// <summary>Nur Probe, Variante B: nach einem Velopack-Schritt endet der Prozess sofort (Linux/Mac <c>_exit</c>, Windows
    /// <c>TerminateProcess</c>), ohne die Aufraeumarbeiten der halb gestarteten Engine. Variante A (ohne): Velopack beendet mit
    /// <c>Environment.Exit</c>, dabei laufen Godots Abbau-Schritte (Lauf eine_engine_u1 Nr. 1: Absturz 139 unter Vulkan).</summary>
    public const string SchnellUmgebung = "LERNPLATTFORM_HAKEN_SCHNELL";

#pragma warning disable CA2255 // Modul-Start ist hier gewollt: frueher als jeder Godot-Knoten
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Frueh()
    {
        var datei = Environment.GetEnvironmentVariable(ProbeUmgebung);
        if (string.IsNullOrEmpty(datei))
        {
            return;
        }
        try
        {
            var ms = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            var nativ = SystemArgumente();
            File.AppendAllText(datei, "HAKEN uhr=" + DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " ms=" + ms.ToString("0", CultureInfo.InvariantCulture)
                + " args=" + string.Join("|", Environment.GetCommandLineArgs())
                + " nativ=" + (nativ is null ? "-" : string.Join("|", nativ))
                + " fenster=" + (OperatingSystem.IsWindows() ? SichtbareFenster().ToString(CultureInfo.InvariantCulture) : "-") + "\n");
            if (Environment.GetEnvironmentVariable(VelopackUmgebung) == "1")
            {
                var app = VelopackApp.Build().SetAutoApplyOnStartup(false);
                // Velopack ruft Installations-, Update- und Deinstallations-Schritte nur unter Windows auf (Linux/Mac: keine)
                if (OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(SchnellUmgebung) == "1")
                {
                    app = app.OnAfterInstallFastCallback(v => SofortEnde(datei, "install " + v))
                        .OnAfterUpdateFastCallback(v => SofortEnde(datei, "updated " + v))
                        .OnBeforeUpdateFastCallback(v => SofortEnde(datei, "obsolete " + v))
                        .OnBeforeUninstallFastCallback(v => SofortEnde(datei, "uninstall " + v));
                }
                if (nativ is { Length: > 1 })
                {
                    app = app.SetArgs(nativ[1..]);
                }
                File.AppendAllText(datei, "VELOPACK vor Run\n");
                app.Run();
                File.AppendAllText(datei, "VELOPACK nach Run (kein Installationsschritt)\n");
                if (Environment.GetEnvironmentVariable(UpdateUmgebung) is { Length: > 0 } feed)
                {
                    Einspielen(datei, feed);
                }
            }
        }
        catch (Exception e)
        {
            // Lauf eine_engine_u1 Nr. 3: eine Ausnahme, die den Modul-Start verlaesst, laesst den ganzen .NET-Teil scheitern ("Failed
            // to get GodotPlugins initialization function pointer", Absturz 139). Darum hier nie weiterwerfen.
            try
            {
                File.AppendAllText(datei, "HAKEN FEHLER " + e.GetType().Name + ": " + e.Message + "\n");
            }
            catch (Exception)
            {
                Console.Error.WriteLine("HAKEN FEHLER " + e.GetType().Name + ": " + e.Message);
            }
        }
    }

    /// <summary>Variante B: Prozess sofort beenden (Rueckgabe 0), ohne Abbau der Engine und ohne atexit.</summary>
    private static void SofortEnde(string datei, string schritt)
    {
        File.AppendAllText(datei, "SOFORTENDE " + schritt + " uhr=" + DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + "\n");
        if (OperatingSystem.IsWindows())
        {
            TerminateProcess(GetCurrentProcess(), 0);
        }
        _exit(0);
    }

    [DllImport("libc", EntryPoint = "_exit")]
    private static extern void _exit(int code);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll")]
    private static extern bool TerminateProcess(IntPtr prozess, uint code);

    private static void Einspielen(string datei, string feed)
    {
        var um = new UpdateManager(new Velopack.Sources.SimpleFileSource(new DirectoryInfo(feed)));
        File.AppendAllText(datei, "UPDATE installiert=" + (um.IsInstalled ? um.CurrentVersion?.ToString() : "nein") + "\n");
        if (!um.IsInstalled)
        {
            return;
        }
        var neu = um.CheckForUpdates();
        File.AppendAllText(datei, "UPDATE angebot=" + (neu?.TargetFullRelease.Version.ToString() ?? "keins") + "\n");
        if (neu is null)
        {
            return;
        }
        um.DownloadUpdates(neu);
        if (Environment.GetEnvironmentVariable(SchnellUmgebung) == "1")
        {
            // Variante B: Velopack wartet auf das Ende dieses Prozesses und spielt dann ein; das Ende kommt sofort (spaeter: GodotEnde)
            File.AppendAllText(datei, "UPDATE geladen, WaitExitThenApplyUpdates\n");
            um.WaitExitThenApplyUpdates(neu.TargetFullRelease, silent: true, restart: false);
            SofortEnde(datei, "nach WaitExitThenApplyUpdates");
        }
        File.AppendAllText(datei, "UPDATE geladen, ApplyUpdatesAndExit\n");
        um.ApplyUpdatesAndExit(neu);
    }

    /// <summary>Windows: sichtbare Fenster dieses Prozesses (0 = noch kein Fenster zu sehen).</summary>
    internal static int SichtbareFenster()
    {
        var eigen = (uint)Environment.ProcessId;
        var zahl = 0;
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var pid);
            if (pid == eigen && IsWindowVisible(h))
            {
                zahl++;
            }
            return true;
        }, IntPtr.Zero);
        return zahl;
    }

    private delegate bool FensterRueckruf(IntPtr fenster, IntPtr wert);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(FensterRueckruf rueckruf, IntPtr wert);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr fenster, out uint pid);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr fenster);

    /// <summary>Startargumente, wie das System sie dem Prozess gab (Linux /proc, Windows GetCommandLineW); sonst null.</summary>
    internal static string[]? SystemArgumente()
    {
        if (OperatingSystem.IsLinux())
        {
            return File.ReadAllText("/proc/self/cmdline").TrimEnd('\0').Split('\0');
        }
        if (OperatingSystem.IsWindows())
        {
            var zeiger = CommandLineToArgvW(GetCommandLineW(), out var anzahl);
            if (zeiger == IntPtr.Zero)
            {
                return null;
            }
            try
            {
                var liste = new string[anzahl];
                for (var i = 0; i < anzahl; i++)
                {
                    liste[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(zeiger, i * IntPtr.Size)) ?? "";
                }
                return liste;
            }
            finally
            {
                LocalFree(zeiger);
            }
        }
        return null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetCommandLineW();

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CommandLineToArgvW(IntPtr zeile, out int anzahl);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr zeiger);
}
