using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Velopack;

namespace Lernplattform.Starter;

/// <summary>
/// Eine Engine U1 (Weisung EE-W25, Antwort 1 = b): Lernplattform.exe ohne Fenster. Velopack ruft bei Installieren, Update und
/// Deinstallieren das Hauptprogramm mit <c>--veloapp-…</c> auf; im Godot-Programm war dabei jedes Mal kurz ein leeres Fenster zu
/// sehen (Meldung EE-14, Lauf eine_engine_u1 Nr. 6), und Godot 4.8 kennt keine Projekt-Einstellung fuer ein unsichtbares
/// Startfenster. Der Starter erledigt diese Schritte ohne Fenster und startet sonst das Godot-Programm mit denselben Argumenten.
/// U1 Schritt 2: der Starter haelt die Sperre gegen Mehrfachstart (<see cref="Einzelstart"/>) bis das Godot-Programm endet, damit ein
/// zweiter Start nie ein Fenster zeigt; die zweiten Starts beantwortet er selbst mit "da", bis der Godot-Dienst
/// (<c>StarterDienst</c>) die Uebergabe-Datei anlegt und das Antworten uebernimmt.
/// Mit <c>LERNPLATTFORM_STARTER_PROBE</c> (voller Pfad einer Datei) schreibt er je Aufruf Zeilen fuer die Probe, sonst nichts.
/// </summary>
internal static class Program
{
    public const string ProbeUmgebung = "LERNPLATTFORM_STARTER_PROBE";

    /// <summary>Nur zusammen mit <see cref="ProbeUmgebung"/>: anderes Programm (Pfad unter dem Starter-Ordner) ohne eigene
    /// Sperre starten (Gegenprobe heutige App ueber den Starter).</summary>
    public const string ZielUmgebung = "LERNPLATTFORM_STARTER_ZIEL";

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
        var version = Version();
        Fehlerprotokoll.Einrichten(version);
        // wie bisher in Lernplattform.Desktop: der Start ohne Bedienung (Start-Test) ist von der Sperre ausgenommen
        var auto = Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_AUTO") == "1";
        // Eine Engine, ein Schritt (Meldung EE-31 Frage 2 a): Update-Probe der CI ohne Oberflaeche (LERNPLATTFORM_UPDATE_AUTO) wie
        // bisher in Lernplattform.Desktop vor der Sperre; das Godot-Programm laeuft dabei ohne Fenster (--headless), der Starter
        // wartet auf sein Ende und gibt dessen Rueckgabe weiter (das Paketskript prueft sie)
        var updateAuto = Environment.GetEnvironmentVariable("LERNPLATTFORM_UPDATE_AUTO") is { Length: > 0 };
        auto |= updateAuto;
        // EE-W29 Punkt 3 (nur Erststart-Probe der CI, Weg "appstarter"): der Starter startet statt Spiel.exe die heutige App
        // (Pfad unter dem Starter-Ordner). Die App nimmt ihre Sperre selbst; der Starter haelt dann keine (sonst endete die
        // App als "zweiter Start"). Ohne gesetzte Probe-Datei wirkt der Schalter nie.
        var ziel = string.IsNullOrEmpty(probe) ? null : Environment.GetEnvironmentVariable(ZielUmgebung);
        if (!auto && string.IsNullOrEmpty(ziel) && Einzelstart.Unterstuetzt())
        {
            // EE-W27 Frage 1 = b: nach "da" sofort enden (das Godot-Programm antwortet beim Schliessen "endet")
            var erster = Einzelstart.Beanspruchen(version: version, nachDaSofortEnden: true);
            // fuer die Probe: welche Antwort ein zweiter Start bekam (da = still enden, endet = auf die Sperre warten)
            Zeile(probe, "STARTER Einzelstart antwort=" + (Einzelstart.LetzteAntwort ?? "frei") + " sperre="
                + (Einzelstart.Gesperrt ? "ja" : "nein"));
            if (!erster)
            {
                Zeile(probe, "STARTER Einzelstart: laeuft schon, nach vorn geholt, endet still");
                return 0;
            }
        }
        var spiel = string.IsNullOrEmpty(ziel) ? StarterRegel.SpielPfad(AppContext.BaseDirectory, OperatingSystem.IsWindows())
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ziel));
        var start = new ProcessStartInfo(spiel) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(spiel)! };
        if (updateAuto)
        {
            start.ArgumentList.Add("--headless");
        }
        // A 1.69.1 (EE-W62j F3 a): unter Linux ohne Tongeraet gleich still starten (sonst ERR_CANT_OPEN im Protokoll)
        if (StarterRegel.StillerTon(OperatingSystem.IsLinux(), TonEintraege(), args))
        {
            start.ArgumentList.Add("--audio-driver");
            start.ArgumentList.Add("Dummy");
            start.Environment[StarterRegel.TonGeraetUmgebung] = StarterRegel.KeinTongeraet;
            Zeile(probe, "STARTER kein Tongeraet: --audio-driver Dummy");
        }
        foreach (var a in args)
        {
            start.ArgumentList.Add(a);
        }
        string? uebergabe = null;
        if (Einzelstart.Gesperrt)
        {
            uebergabe = StarterRegel.UebergabePfad(Einzelstart.Ordner ?? Ablage.Datenordner(), Environment.ProcessId);
            Loeschen(uebergabe);
            start.Environment[StarterRegel.UebergabeUmgebung] = uebergabe;
        }
        Zeile(probe, "STARTER vor Process.Start");
        using var prozess = Process.Start(start);
        Zeile(probe, "STARTER spiel gestartet pid=" + (prozess?.Id.ToString(CultureInfo.InvariantCulture) ?? "-"));
        if (prozess is null)
        {
            return 1;
        }
        if (updateAuto)
        {
            prozess.WaitForExit();
            Zeile(probe, "STARTER update-auto beendet code=" + prozess.ExitCode.ToString(CultureInfo.InvariantCulture));
            return prozess.ExitCode;
        }
        if (uebergabe is null)
        {
            return 0;
        }
        // bis das Godot-Programm endet: Sperre halten; zweite Starts beantworten, bis der Godot-Dienst uebernimmt
        while (!prozess.WaitForExit(StarterRegel.UebergabeAbfrageMs))
        {
            if (File.Exists(uebergabe))
            {
                Einzelstart.Uebernehmen();
                Zeile(probe, "STARTER Uebergabe an das Godot-Programm");
                break;
            }
        }
        prozess.WaitForExit();
        Loeschen(uebergabe);
        Zeile(probe, "STARTER spiel beendet code=" + prozess.ExitCode.ToString(CultureInfo.InvariantCulture));
        return prozess.ExitCode;
    }

    private static void Loeschen(string pfad)
    {
        try
        {
            File.Delete(pfad);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Anzeige wie in der App ("A 1.67.9"; ab 1.0 ohne Stufe).</summary>
    private static string Version()
    {
        var a = typeof(Program).Assembly;
        var stufe = a.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "Stufe")?.Value ?? "";
        var v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";
        return (stufe + " " + v).Trim();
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

    /// <summary>Eintraege in <c>/dev/snd</c> (null, wenn der Ordner fehlt oder nicht lesbar ist).</summary>
    private static List<string>? TonEintraege()
    {
        try
        {
            return Directory.Exists("/dev/snd") ? Directory.EnumerateFileSystemEntries("/dev/snd").ToList() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
