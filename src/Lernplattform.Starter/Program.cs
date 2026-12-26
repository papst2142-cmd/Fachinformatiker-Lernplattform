using System.Diagnostics;
using System.Globalization;
using Velopack;

namespace Lernplattform.Starter;

/// <summary>
/// Eine Engine U1 (Weisung EE-W25, Antwort 1 = b): Lernplattform.exe ohne Fenster. Velopack ruft bei Installieren, Update und
/// Deinstallieren das Hauptprogramm mit <c>--veloapp-…</c> auf; im Godot-Programm war dabei jedes Mal kurz ein leeres Fenster zu
/// sehen (Meldung EE-14, Lauf eine_engine_u1 Nr. 6), und Godot 4.8 kennt keine Projekt-Einstellung fuer ein unsichtbares
/// Startfenster. Der Starter erledigt diese Schritte ohne Fenster und startet sonst das Godot-Programm mit denselben Argumenten.
/// Mit <c>LERNPLATTFORM_STARTER_PROBE</c> (voller Pfad einer Datei) schreibt er je Aufruf Zeilen fuer die Probe, sonst nichts.
/// </summary>
internal static class Program
{
    public const string ProbeUmgebung = "LERNPLATTFORM_STARTER_PROBE";

    public static int Main(string[] args)
    {
        var probe = Environment.GetEnvironmentVariable(ProbeUmgebung);
        Zeile(probe, "STARTER args=" + string.Join("|", args));
        // wie bisher in Lernplattform.Desktop: ein geladenes Update nie von allein beim Start einspielen (Phase 5 W3)
        VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
        if (StarterRegel.IstVelopackSchritt(args))
        {
            Zeile(probe, "STARTER Velopack-Schritt ohne Ende durch Velopack, Spiel nicht gestartet");
            return 0;
        }
        var spiel = StarterRegel.SpielPfad(AppContext.BaseDirectory, OperatingSystem.IsWindows());
        var start = new ProcessStartInfo(spiel) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(spiel)! };
        foreach (var a in args)
        {
            start.ArgumentList.Add(a);
        }
        using var prozess = Process.Start(start);
        Zeile(probe, "STARTER spiel gestartet pid=" + (prozess?.Id.ToString(CultureInfo.InvariantCulture) ?? "-"));
        return prozess is null ? 1 : 0;
    }

    private static void Zeile(string? datei, string text)
    {
        if (string.IsNullOrEmpty(datei))
        {
            return;
        }
        try
        {
            var ms = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            File.AppendAllText(datei, text + " uhr=" + DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                + " ms=" + ms.ToString("0", CultureInfo.InvariantCulture) + "\n");
        }
        catch (IOException)
        {
        }
    }
}
