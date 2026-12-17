using System.Diagnostics;
using Stadtbau.Core;

namespace Stadtbau.Desktop;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1, WG-01 Frage 4a/5a): das Godot-Werkzeug liegt im Velopack-Paket des Werkzeugs im
/// Unterordner <c>ansicht/</c> (<c>Ansicht.exe</c> unter Windows; ein Linux-Pruefbau <c>Ansicht</c> nur in CI und Container, nie
/// ausgeliefert). Fehlt es, bleibt die Wahl "Ansicht" unsichtbar (<see cref="GodotAnsicht.Verfuegbar"/>). Gestartet wird es mit
/// den Argumenten aus <see cref="GodotAnsicht.Argumente"/>; das Werkzeug wartet auf sein Ende.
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

    /// <summary>Starten und auf das Ende warten; Rueckgabe = Exit-Code.</summary>
    public static async Task<int> Starten(string programm, IReadOnlyList<string> argumente)
    {
        var info = new ProcessStartInfo(programm) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programm)! };
        foreach (var a in argumente)
        {
            info.ArgumentList.Add(a);
        }
        using var p = Process.Start(info) ?? throw new InvalidOperationException("Godot-Werkzeug startet nicht: " + programm);
        await p.WaitForExitAsync().ConfigureAwait(false);
        return p.ExitCode;
    }
}
