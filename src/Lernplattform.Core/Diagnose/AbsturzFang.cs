using System.Runtime.InteropServices;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Welle A 1.51.0 (Nico 04.12.2026 07:12 MEZ zu Weisung P12-628: „Der Vulkan Test soll am Mac gemacht werden. Du solltest den
/// reparieren, damit der nicht abstuerzt.“): Absturz-Fang fuer einen eigenen Mess-Prozess (Vulkan-Probe).
/// <para>
/// Unter A 1.50.0 endete die Vulkan-Probe am MacBook mit Rueckgabe 134 (= Signal SIGABRT: der Treiber, Metal oder die Laufzeit
/// rief <c>abort()</c>). macOS meldet jedes Ende durch ein solches Signal als „Programm wurde unerwartet beendet“. Nach
/// <see cref="Einrichten"/> beendet SIGABRT den Prozess stattdessen sofort und regulaer mit der Rueckgabe <see cref="Rueckgabe"/>
/// (Signal-Handler ist die Funktion <c>_exit</c> der C-Bibliothek selbst: kein eigener Code im Handler, nichts kann haengen).
/// Damit gibt es keine Systemmeldung, und der aufrufende Prozess erfaehrt trotzdem ehrlich, dass die Probe abgestuerzt ist.
/// Unter Windows schaltet <c>SetErrorMode</c> das Fehlerfenster des Systems fuer diesen Prozess ab.
/// </para>
/// Nur fuer eigene Mess-Prozesse ohne Fenster; nie im Hauptprogramm (dort soll ein Absturz wie bisher gemeldet werden).
/// </summary>
public static class AbsturzFang
{
    /// <summary>Signalnummer von SIGABRT (macOS und Linux gleich) und zugleich die Rueckgabe des abgefangenen Prozesses.</summary>
    public const int Rueckgabe = 6;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint SignalSetzen(int signal, nint handler);

    [DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint modus);

    /// <summary>Richtet den Fang ein; true, wenn er wirkt (macOS, Linux, Windows).</summary>
    public static bool Einrichten()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                // SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX | SEM_NOOPENFILEERRORBOX
                SetErrorMode(0x0001 | 0x0002 | 0x8000);
                return true;
            }
            if (!OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
            {
                return false;
            }
            var name = OperatingSystem.IsMacOS() ? "/usr/lib/libSystem.B.dylib" : "libc.so.6";
            if (!NativeLibrary.TryLoad(name, out var bib)
                || !NativeLibrary.TryGetExport(bib, "_exit", out var ende)
                || !NativeLibrary.TryGetExport(bib, "signal", out var signal))
            {
                return false;
            }
            var setzen = Marshal.GetDelegateForFunctionPointer<SignalSetzen>(signal);
            // SIG_ERR = -1
            return setzen(Rueckgabe, ende) != -1;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return false;
        }
    }
}
