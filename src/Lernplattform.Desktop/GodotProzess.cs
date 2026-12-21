using System.Diagnostics;
using Lernplattform.GodotTeil;

namespace Lernplattform.Desktop;

/// <summary>
/// Phase 1 (GP-31 B, Plan GP-14 Abschnitt 2): der Godot-Teil liegt im selben Velopack-Paket im Unterordner <c>spiel/</c>
/// (ein Symbol, ein Update). Die App startet ihn mit <c>-- --austausch &lt;ordner&gt;</c> und wartet auf sein Ende. Erprobt in
/// der Wechselprobe Windows der Godot-Probe. Ein Update beendet ihn vorher (<see cref="Beenden"/>).
/// Welle 2 (Weisung GP-58): Linux <c>spiel/Spiel</c> (im AppImage), Mac <c>spiel/Spiel.app</c> (Programm in
/// <c>Contents/MacOS/</c>, Name aus dem Godot-Export); <see cref="Datei"/> ist der Name unter Windows.
/// </summary>
internal static class GodotProzess
{
    public const string Ordner = "spiel";
    public const string Datei = "Spiel.exe";
    public const string DateiLinux = "Spiel";
    public const string BuendelMac = "Spiel.app";

    /// <summary>Pfad des Godot-Teils im Programmordner oder null, wenn er fehlt (dann keine Wahl "Godot (Test)").</summary>
    public static string? Programm() => Programm(AppContext.BaseDirectory, OperatingSystem.IsWindows(), OperatingSystem.IsMacOS());

    /// <summary>Pfad je System (Windows, Linux, Mac) unter <paramref name="basis"/>; null = kein (ausfuehrbarer) Godot-Teil.</summary>
    internal static string? Programm(string basis, bool windows, bool mac)
    {
        var ordner = Path.Combine(basis, Ordner);
        if (windows)
        {
            var p = Path.Combine(ordner, Datei);
            return File.Exists(p) ? p : null;
        }
        if (mac)
        {
            // der Godot-Export nennt das Programm nach dem Projekt ("Fachinformatiker Lernplattform Spiel"); genau eine Datei
            var macos = Path.Combine(ordner, BuendelMac, "Contents", "MacOS");
            var dateien = Directory.Exists(macos) ? Directory.GetFiles(macos) : [];
            return dateien.Length == 1 && Ausfuehrbar(dateien[0]) ? dateien[0] : null;
        }
        var l = Path.Combine(ordner, DateiLinux);
        return File.Exists(l) && Ausfuehrbar(l) ? l : null;
    }

    /// <summary>Linux/Mac: nur mit Ausfuehrungsrecht (sonst kein toter Knopf, Wahl bleibt ausgegraut).</summary>
    private static bool Ausfuehrbar(string pfad) =>
        OperatingSystem.IsWindows() || (File.GetUnixFileMode(pfad) & UnixFileMode.UserExecute) != 0;

    /// <summary>
    /// Prozessname des Godot-Teils zum Suchen: Dateiname ohne ".exe". Linux kuerzt den Namen eines Prozesses auf 15 Zeichen
    /// (Mac auf bis zu 32); ein laengerer Name wird darum ueber seinen Anfang gesucht und am vollen Pfad erkannt.
    /// </summary>
    internal static string Name(string programm) => Path.GetFileName(programm) is var d && d.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? d[..^4] : d;

    private static Process[] Kandidaten(string programm)
    {
        var name = Name(programm);
        if (name.Length <= 15)
        {
            return Process.GetProcessesByName(name);
        }
        var alle = Process.GetProcesses();
        var treffer = new List<Process>();
        foreach (var p in alle)
        {
            string pn;
            try
            {
                pn = p.ProcessName;
            }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                pn = "";
            }
            if (pn.Length >= 15 && name.StartsWith(pn, StringComparison.Ordinal))
            {
                treffer.Add(p);
            }
            else
            {
                p.Dispose();
            }
        }
        return [.. treffer];
    }

    /// <summary>So lange ohne laufenden Godot-Teil gilt die Runde als beendet (wie Android: 20 s).</summary>
    internal static readonly TimeSpan NeustartWarten = TimeSpan.FromSeconds(20);

    public static async Task Starten(string programm, string austausch)
    {
        var info = new ProcessStartInfo(programm) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programm)! };
        // GP-50 Fund 1: Vollbild bzw. Fenster wie die App gleich beim ersten Bild (Godot uebernimmt die Argumente auch beim
        // Neustart fuer die Messung)
        var uebergabe = Uebergabe.Lesen(Austausch.Lesen(Path.Combine(austausch, Austausch.UebergabeDatei)));
        foreach (var a in FensterLage.Startargumente(uebergabe))
        {
            info.ArgumentList.Add(a);
        }
        // A 1.66.2 (GU-39 Frage 2a): nach einem Absturz beim Start mit OpenGL (startweg.txt, schreibt GodotStart.Runde)
        foreach (var a in Startweg.Argumente(Startweg.Lesen(Austausch.Lesen(Path.Combine(austausch, Austausch.StartwegDatei))), uebergabe?.AppVersion ?? ""))
        {
            info.ArgumentList.Add(a);
        }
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
        // mehr laeuft weiter warten; nach jedem Ende bis zu 20 s auf den Neustart warten (GP-50 Fund 2: beim ersten Start nach
        // einem Update prueft der Virenschutz das Programm, der Neustart erschien spaeter als 5 s; die Runde galt als beendet und
        // ein zweiter Druck startete einen zweiten Godot-Teil. Gleiche Grenze wie Android, GodotSpielStart)
        var ende = Path.Combine(austausch, Austausch.EndeDatei);
        var zuletzt = Stopwatch.StartNew();
        while (!File.Exists(ende) && zuletzt.Elapsed < NeustartWarten)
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
        var alle = Kandidaten(programm);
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
        foreach (var p in Kandidaten(eigen))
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
