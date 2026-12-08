using System.Diagnostics;
using Lernplattform.GodotTeil;

namespace Lernplattform.Desktop;

/// <summary>
/// Phase 1 (GP-31 B, Plan GP-14 Abschnitt 2): der Godot-Teil liegt im selben Velopack-Paket im Unterordner <c>spiel/</c>
/// (ein Symbol, ein Update). Die App startet ihn mit <c>-- --austausch &lt;ordner&gt;</c> und wartet auf sein Ende. Erprobt in
/// der Wechselprobe Windows der Godot-Probe. Ein Update beendet ihn vorher (<see cref="Beenden"/>).
/// </summary>
internal static class GodotProzess
{
    public const string Ordner = "spiel";
    public const string Datei = "Spiel.exe";

    /// <summary>Pfad des Godot-Teils im Programmordner oder null, wenn er fehlt (dann keine Wahl "Godot (Test)").</summary>
    public static string? Programm()
    {
        var p = Path.Combine(AppContext.BaseDirectory, Ordner, Datei);
        return File.Exists(p) ? p : null;
    }

    public static async Task Starten(string programm, string austausch)
    {
        var info = new ProcessStartInfo(programm) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programm)! };
        info.ArgumentList.Add("--");
        info.ArgumentList.Add(Austausch.Schalter);
        info.ArgumentList.Add(austausch);
        var uhr = Stopwatch.StartNew();
        var waechter = new Waechter();
        using (var p = Process.Start(info) ?? throw new InvalidOperationException("Godot-Teil startet nicht: " + programm))
        {
            while (!p.HasExited)
            {
                WaechterSchritt(waechter, programm, austausch, uhr.Elapsed);
                await Task.Delay(250).ConfigureAwait(false);
            }
        }
        // Godot startet sich fuer die Grafikweg-Messung selbst neu (neuer Prozess): bis ende.txt da ist oder kein Godot-Teil
        // mehr laeuft weiter warten; nach jedem Ende bis zu 5 s auf den Neustart warten
        var ende = Path.Combine(austausch, Austausch.EndeDatei);
        var zuletzt = Stopwatch.StartNew();
        while (!File.Exists(ende) && zuletzt.Elapsed < TimeSpan.FromSeconds(5))
        {
            if (Laeuft(programm))
            {
                zuletzt.Restart();
            }
            WaechterSchritt(waechter, programm, austausch, uhr.Elapsed);
            await Task.Delay(250).ConfigureAwait(false);
        }
    }

    /// <summary>GP-36 Punkt 4: haengt eine Grafikweg-Messung 20 s ohne Fortschritt, den Godot-Teil beenden (Runde startet neu).</summary>
    private static void WaechterSchritt(Waechter waechter, string programm, string austausch, TimeSpan jetzt)
    {
        if (Lernplattform.Spiel.Godot.GodotStart.WaechterSchritt(waechter, austausch, jetzt))
        {
            Beenden(programm);
        }
    }

    private static bool SelberOrt(Process p, string programm)
    {
        try
        {
            return string.Equals(p.MainModule?.FileName, programm, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private static bool Laeuft(string programm)
    {
        var alle = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Datei));
        try
        {
            return alle.Any(x => SelberOrt(x, programm));
        }
        finally
        {
            foreach (var x in alle)
            {
                x.Dispose();
            }
        }
    }

    /// <summary>Vor einem Update: laufenden Godot-Teil beenden (Velopack ersetzt den ganzen Ordner).</summary>
    public static void Beenden()
    {
        if (Programm() is { } eigen)
        {
            Beenden(eigen);
        }
    }

    private static void Beenden(string eigen)
    {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Datei)))
        {
            using (p)
            {
                if (SelberOrt(p, eigen))
                {
                    p.Kill(true);
                }
            }
        }
    }
}
