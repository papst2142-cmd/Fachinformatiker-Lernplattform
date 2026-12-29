#if UPDATEPROBE
using System.Reflection;
using Godot;
using Lernplattform.Core.Update;
using Aktuell = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.Programm;

/// <summary>
/// Eine Engine U6 (EE-W34, Update-Probe Android): Emulator-Probe der CI fuer die eine Godot-APK, NUR mit der Umgebungsvariable
/// <c>UpdateProbe=true</c> beim Export gebaut (MSBuild liest sie als Eigenschaft), nie ausgeliefert. Gleicher Ablauf wie
/// <c>Lernplattform.Android.UpdateProbe</c> der App: beim Start update.log ins Protokoll, Sicherheitskopien nennen, ueber den
/// Testserver suchen und mit dem echten Ablauf (<see cref="UpdateDienst.AktualisierenAsync"/>: Laden, Pruefen, Kopie, Merker,
/// PackageInstaller-Sitzung ueber das Plugin) aktualisieren. Jede Zeile steht mit Kennung UPDATEPROBE im Android-Protokoll
/// (logcat), <c>werkzeuge/godot/update_probe_godot.sh</c> liest sie. Vollbild und Inhaltspakete prueft diese Probe nicht.
/// </summary>
internal static class UpdateProbe
{
    private static int _gestartet;
    private static HandyGeraet? _geraet;

    public static (string Url, string Fingerabdruck) Ziel()
    {
        string Wert(string schluessel) => typeof(UpdateProbe).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == schluessel)?.Value ?? "";
        return (Wert("UpdateProbeUrl"), Wert("UpdateProbeFingerabdruck"));
    }

    public static void Log(string text) => _geraet?.Protokoll("UPDATEPROBE", "UPDATEPROBE: " + text);

    /// <summary>Ergebnis der Installation (Signal "ergebnis") zusaetzlich ins Protokoll.</summary>
    public static void Status(int status, string? meldung) => Log("STATUS " + status + " " + HandyPruefung.StatusName(status) + " " + (meldung ?? ""));

    public static void Starten(HandyGeraet geraet)
    {
        if (Interlocked.Exchange(ref _gestartet, 1) == 1)
        {
            return;
        }
        _geraet = geraet;
        _ = StartenAsync(geraet);
    }

    private static async Task StartenAsync(HandyGeraet geraet)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(12));   // weiter im Faden der Oberflaeche (Godot-SynchronizationContext)
            Log("START Version " + Aktuell.Anzeige + ", Versionscode " + geraet.EigenerVersionscode + ", darf installieren "
                + geraet.DarfInstallieren + ", WLAN " + (geraet.ImWlan?.ToString() ?? "unbekannt"));
            var log = Updateprotokoll.Pfad();
            if (File.Exists(log))
            {
                foreach (var zeile in await File.ReadAllLinesAsync(log))
                {
                    Log("LOG " + zeile);
                }
            }
            var ordner = Path.Combine(Core.Daten.Ablage.Datenordner(), Core.Daten.Uebernahme.SicherungsOrdner);
            Log("KOPIEN " + (Directory.Exists(ordner) ? string.Join(",", Directory.GetFiles(ordner).Select(Path.GetFileName)) : "-"));
            var angebot = await UpdateAblauf.SuchenAsync(Aktuell.Quelle!());
            if (angebot is null)
            {
                Log("KEIN ANGEBOT");
                return;
            }
            Log("ANGEBOT " + angebot.Version + " " + angebot.DateiName + " " + angebot.Groesse);
            var text = await UpdateDienst.AktualisierenAsync(angebot, (_, _) => { }, () => { });
            Log("UEBERGEBEN " + text);
        }
        catch (Exception e)
        {
            Log("FEHLER " + e.GetType().Name + ": " + e.Message);
        }
    }
}
#endif
