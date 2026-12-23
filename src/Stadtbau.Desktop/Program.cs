using System.Diagnostics;
using System.Runtime.InteropServices;
using Lernplattform.Core.Update;
using Stadtbau.Core;
using Velopack;

namespace Stadtbau.Desktop;

/// <summary>
/// Startprogramm des Werkzeugs (seit S 0.84.0 ohne eigene Oberflaeche): Velopack zuerst (Installation, Update), dann das Fenster in
/// Godot (<see cref="AnsichtProzess"/>). Updates nur aus Releases der Linie vS (<see cref="Updatequelle"/>), nie von allein beim Start;
/// das Fenster fragt ueber <see cref="UpdateBote"/> danach.
/// </summary>
internal static partial class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // S 0.25.1 (Sammelliste 249/250): Datenordner anlegen, damit das Velopack-Protokoll in update.log ankommt
        var ordner = Werkzeugordner.Standard();
        try
        {
            ordner.Anlegen();
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException)
        {
        }
        VelopackApp.Build().SetAutoApplyOnStartup(false).SetLogger(new Updatequelle.Protokoll(ordner.Wurzel)).Run();
        if (OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(Werkzeugordner.Umgebung) is not { Length: > 0 })
        {
            // Sammelliste 250: Daten aus dem alten Ordner (= Installationsordner) einmal herueberkopieren. Wie bis S 0.83.0 gleich nach
            // Velopack und vor jedem anderen Weg (Lauf 1724: hinter der Update-Probe kopierte sie nichts, die Probe sah keine Daten)
            Datenumzug.Windows(ordner);
        }
        if (Environment.GetEnvironmentVariable(UpdateProbe.Umgebung) is { Length: > 0 } probe)
        {
            // nur CI (Weisung P12-107 Punkt 3): Suche gegen das echte GitHub ohne Fenster
            return UpdateProbe.Ausfuehren(probe, ordner.Wurzel);
        }
        string? Wert(string schalter) => Array.IndexOf(args, schalter) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        if (Wert(UpdateBote.Suchen) is { } antwort)
        {
            return Fragen(antwort, () => Suchen(ordner.Wurzel).Ergebnis);
        }
        if (Wert(UpdateBote.Laden) is { } geladen)
        {
            return Laden(geladen, Wert(UpdateBote.Warten), ordner.Wurzel);
        }
        return FensterStarten(args, ordner);
    }

    /// <summary>Das Fenster starten. Geht es in den ersten Sekunden mit einem Fehler zu, steht der Grund in fehler.log und auf dem Bildschirm.</summary>
    private static int FensterStarten(string[] args, Werkzeugordner ordner)
    {
        string fehler;
        try
        {
            var programm = AnsichtProzess.Programm() ?? throw new FileNotFoundException("ansicht fehlt im Programmordner");
            using var p = AnsichtProzess.Starten(programm, args);
            if (!p.WaitForExit(TimeSpan.FromSeconds(20)) || p.ExitCode == 0)
            {
                return 0;
            }
            fehler = "Das Fenster ging mit " + p.ExitCode + " wieder zu.";
        }
        catch (Exception x) when (x is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            fehler = x.Message;
        }
        ordner.Fehler("Start: " + fehler);
        if (OperatingSystem.IsWindows())
        {
            _ = Meldung(0, Texte.StartFehler + "\n\n" + fehler, Werkzeug.Name, 0x10);
        }
        return 1;
    }

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int Meldung(nint fenster, string text, string titel, uint art);

    private static int Fragen(string datei, Func<UpdateErgebnis> was)
    {
        UpdateErgebnis e;
        try
        {
            e = was();
        }
        catch (Exception x) when (x is not OutOfMemoryException)
        {
            e = new UpdateErgebnis(UpdateArt.Fehler, Grund: x.GetType().Name + ": " + x.Message);
        }
        UpdateBote.Antworten(datei, e);
        return e.Art == UpdateArt.Fehler ? 1 : 0;
    }

    /// <summary>
    /// Neue Version der Linie vS suchen. Jeder Schritt steht seit S 0.25.1 in update.log des Datenordners (Sammelliste 249).
    /// </summary>
    private static (UpdateErgebnis Ergebnis, UpdateManager? Manager, UpdateInfo? Neu) Suchen(string log)
    {
        var mgr = Updatequelle.Manager(t => Updateprotokoll.Schreiben(t, log));
        if (!mgr.IsInstalled)
        {
            return (new UpdateErgebnis(UpdateArt.NichtInstalliert), null, null);
        }
        Updateprotokoll.Schreiben("Suche nach Updates (Linie vS, Kanal " + Updatequelle.Kanal + "), installiert: " + mgr.CurrentVersion, log);
        UpdateInfo? neu;
        try
        {
            neu = mgr.CheckForUpdatesAsync().GetAwaiter().GetResult();
        }
        catch (Exception x) when (x is not OutOfMemoryException)
        {
            Updateprotokoll.Schreiben("Suche gescheitert: " + x.GetType().Name + ": " + x.Message, log);
            throw;
        }
        if (neu is null)
        {
            Updateprotokoll.Schreiben("Keine neuere Version gefunden.", log);
            return (new UpdateErgebnis(UpdateArt.Aktuell), mgr, null);
        }
        var version = neu.TargetFullRelease.Version.ToString();
        Updateprotokoll.Schreiben("Neue Version gefunden: " + version, log);
        return (new UpdateErgebnis(UpdateArt.Neu, version), mgr, neu);
    }

    private static int Laden(string datei, string? fenster, string log)
    {
        (UpdateErgebnis Ergebnis, UpdateManager? Manager, UpdateInfo? Neu) fund = default;
        var rc = Fragen(datei, () =>
        {
            fund = Suchen(log);
            if (fund.Neu is { } n)
            {
                try
                {
                    fund.Manager!.DownloadUpdatesAsync(n).GetAwaiter().GetResult();
                }
                catch (Exception x) when (x is not OutOfMemoryException)
                {
                    Updateprotokoll.Schreiben("Laden gescheitert: " + x.GetType().Name + ": " + x.Message, log);
                    fund.Neu = null;
                    throw;
                }
                Updateprotokoll.Schreiben("Version " + fund.Ergebnis.Version + " geladen, wird eingespielt, sobald das Fenster zu ist.", log);
            }
            return fund.Ergebnis;
        });
        if (fund.Neu is not { } neu)
        {
            return rc;
        }
        UpdateBote.AufEndeWarten(fenster);
        try
        {
            fund.Manager!.ApplyUpdatesAndRestart(neu);
        }
        catch (Exception x) when (x is not OutOfMemoryException)
        {
            Updateprotokoll.Schreiben("Einspielen gescheitert: " + x.GetType().Name + ": " + x.Message, log);
            return 1;
        }
        return 0;
    }
}
