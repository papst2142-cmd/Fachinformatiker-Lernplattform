using System.Diagnostics;
using Stadtbau.Core;

namespace Stadtbau.Desktop;

/// <summary>
/// Das Fenster des Werkzeugs in Godot liegt im Velopack-Paket im Unterordner <c>ansicht/</c> (<c>Ansicht.exe</c>; ein Linux-Pruefbau
/// <c>Ansicht</c> nur in CI und Container, nie ausgeliefert).
/// </summary>
internal static class AnsichtProzess
{
    /// <summary>Pfad des Godot-Werkzeugs im Programmordner oder null.</summary>
    public static string? Programm()
    {
        var p = Path.Combine(AppContext.BaseDirectory, GodotAnsicht.Ordner, OperatingSystem.IsWindows() ? GodotAnsicht.Datei : GodotAnsicht.DateiLinux);
        if (!File.Exists(p))
        {
            return null;
        }
        return OperatingSystem.IsWindows() || (!OperatingSystem.IsMacOS() && (File.GetUnixFileMode(p) & UnixFileMode.UserExecute) != 0) ? p : null;
    }

    public static Process Starten(string programm, IEnumerable<string> argumente)
    {
        var info = new ProcessStartInfo(programm) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programm)! };
        foreach (var a in argumente)
        {
            info.ArgumentList.Add(a);
        }
        return Process.Start(info) ?? throw new InvalidOperationException("Das Fenster startet nicht: " + programm);
    }
}
