using System.Globalization;
using System.Reflection;
using Godot;
using Lernplattform.Core.Diagnose;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Start;

/// <summary>
/// Eine Engine U1 Schritt 2 (Plan EE-13, Weisung EE-W25): der Teil von Start und Ende, der im Godot-Programm laufen muss, wenn
/// der Starter ohne Fenster (<c>src/Lernplattform.Starter</c>, <c>Lernplattform.exe</c>) es gestartet hat. Der Starter haelt die
/// Sperre gegen Mehrfachstart (<see cref="Einzelstart"/>, <c>laeuft.lock</c>), damit ein zweiter Start nie ein Fenster zeigt; dieser
/// Dienst beantwortet die zweiten Starts (Fenster nach vorn, beim Schliessen "endet"), richtet Fehlerprotokoll und Haenger-Wache
/// ein und gibt der Wache den Herzschlag. Alles aus dem Core, hier nur die Aufrufe.
/// Autoload (eine Zeile in <c>project.godot</c>). Ohne die Umgebung <see cref="UebergabeUmgebung"/> (heutiger Start aus der App,
/// Proben, Editor) entfernt er sich sofort: das Spiel bleibt unveraendert.
/// </summary>
public partial class StarterDienst : Node
{
    /// <summary>Voller Pfad der Uebergabe-Datei im Datenordner, vom Starter gesetzt. Der Dienst legt sie an, sobald er die zweiten
    /// Starts beantwortet; dann hoert der Starter damit auf (vorher beantwortet er sie selbst mit "da").</summary>
    public const string UebergabeUmgebung = "LERNPLATTFORM_STARTER_UEBERGABE";

    private string? _ordner;
    private volatile bool _schliesst;
    private double _seitHerz;
    private double _seitAbfrage;

    public override void _Ready()
    {
        var uebergabe = System.Environment.GetEnvironmentVariable(UebergabeUmgebung);
        if (string.IsNullOrEmpty(uebergabe) || Path.GetDirectoryName(uebergabe) is not { Length: > 0 } ordner)
        {
            SetProcess(false);
            QueueFree();
            return;
        }
        ProcessMode = ProcessModeEnum.Always;
        var version = Version();
        Fehlerprotokoll.Einrichten(version);
        Haenger.Einrichten(version, schliessend: () => _schliesst, zusatz: "Godot-Programm vom Starter");
        _ordner = ordner;
        GodotEnde.VorDemEnde += Schliessen;
        try
        {
            File.WriteAllText(uebergabe, System.Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // ohne Uebergabe beantwortet der Starter weiter selbst mit "da" (ohne Fenster nach vorn), der Start bleibt moeglich
            Fehlerprotokoll.Schreiben("Starter-Dienst: Uebergabe nicht geschrieben: " + e.GetType().Name);
        }
    }

    public override void _Process(double delta)
    {
        if (_ordner is null || _schliesst)
        {
            return;
        }
        _seitHerz += delta * 1000;
        if (_seitHerz >= Haenger.TaktMs)
        {
            _seitHerz = 0;
            // Verspaetung ab 2 s als "blockiert" in die Leistungsmessung (wie _heartbeat der App)
            Lernplattform.Programm.Diagnosedienst.Blockiert(Haenger.Herzschlag());
        }
        _seitAbfrage += delta * 1000;
        if (_seitAbfrage >= Einzelstart.AbfrageMs)
        {
            _seitAbfrage = 0;
            try
            {
                if (Einzelstart.SignaleBeantworten(_ordner, false))
                {
                    NachVorn();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Schliessen();
        }
    }

    public override void _ExitTree() => GodotEnde.VorDemEnde -= Schliessen;

    /// <summary>Ab jetzt jeden zweiten Start mit "endet" beantworten, auf einem eigenen Faden (der Hauptfaden ist beim Ende belegt).
    /// Der zweite Start wartet dann auf die Sperre, die der Starter mit dem Ende dieses Programms frei gibt.</summary>
    private void Schliessen()
    {
        if (_schliesst || _ordner is not { } ordner)
        {
            return;
        }
        _schliesst = true;
        var faden = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    Einzelstart.SignaleBeantworten(ordner, true);
                }
                catch (Exception)
                {
                }
                Thread.Sleep((int)(Einzelstart.SchrittSekunden * 1000));
            }
        }) { IsBackground = true, Name = "Einzelstart endet" };
        faden.Start();
    }

    private static void NachVorn()
    {
        if (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        }
        DisplayServer.WindowMoveToForeground();
    }

    /// <summary>Anzeige wie in der App ("A 1.67.9"; ab 1.0 ohne Stufe), aus den Angaben dieses Programms.</summary>
    private static string Version()
    {
        var a = typeof(StarterDienst).Assembly;
        var stufe = a.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "Stufe")?.Value ?? "";
        var v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";
        return (stufe + " " + v).Trim();
    }
}
