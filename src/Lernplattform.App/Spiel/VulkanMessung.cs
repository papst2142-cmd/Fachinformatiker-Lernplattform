using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Weisungen P12-580/588/589: Vulkan-Probe, nur Messung, im Auslieferzustand nichts Sichtbares):
/// wann und wo die <see cref="VulkanProbe"/> laeuft.
/// <list type="bullet">
/// <item>Im Programm einmal je Version und Geraet, 20 s nach dem Start im Hintergrund. Am PC in einem eigenen Prozess ohne
/// Fenster (dasselbe Programm mit dem Schalter <see cref="Schalter"/>), damit ein Treiberfehler nie das Programm beendet; am
/// Handy im Programm, mit Merker davor: stuerzte die Probe ab, laeuft sie fuer diese Version nie wieder und der Bericht nennt
/// das (auch das ist ein Ergebnis fuer G4b).</item>
/// <item>Das Ergebnis steht in <c>vulkan_probe.txt</c> im Datenordner und in jedem spiel_bilder.log (also im Problembericht).</item>
/// <item>Im Start-Test (Schalter LERNPLATTFORM_MESSUNG_AUTO) misst der Start-Test selbst (Messpunkt „Vulkan-Probe“, nur Info).</item>
/// </list>
/// Nichts davon ist zu sehen; kein Fehler wird gezeigt.
/// </summary>
public static class VulkanMessung
{
    /// <summary>Umgebungsschalter des Kind-Prozesses: Wert = Datei fuer das Ergebnis.</summary>
    public const string Schalter = "LERNPLATTFORM_VULKAN_PROBE";

    /// <summary>Datei im Datenordner.</summary>
    public const string DateiName = "vulkan_probe.txt";

    /// <summary>So lange nach dem Start wartet die Probe im Programm.</summary>
    public static readonly TimeSpan Verzoegerung = TimeSpan.FromSeconds(20);

    /// <summary>Hoechstens so lange darf der Kind-Prozess laufen.</summary>
    public static readonly TimeSpan KindGrenze = TimeSpan.FromSeconds(60);

    private const string Begonnen = "begonnen";
    private const string Fertig = "fertig";

    private static volatile string[] _zeilen = [];

    /// <summary>Zeilen fuer spiel_bilder.log (leer, solange es kein Ergebnis gibt).</summary>
    public static IReadOnlyList<string> Zeilen => _zeilen;

    /// <summary>Kind-Prozess: Probe messen, Ergebnis in <paramref name="datei"/> schreiben. Rueckgabe immer 0 (Ergebnis steht in der Datei).</summary>
    public static int KindLauf(string datei)
    {
        var e = VulkanProbe.Messen();
        var text = Text(e);
        Console.Write(text);
        try
        {
            File.WriteAllText(datei, text, new UTF8Encoding(false));
        }
        catch (IOException)
        {
            return 1;
        }
        catch (UnauthorizedAccessException)
        {
            return 1;
        }
        return 0;
    }

    /// <summary>Das Ergebnis als Text: erste Zeile „Vulkan-Probe: ja/nein (Grund)“, dann die Zeilen eingerueckt.</summary>
    public static string Text(VulkanErgebnis e)
    {
        var sb = new StringBuilder();
        sb.Append("Vulkan-Probe: ").Append(e.Ja ? "ja" : "nein").Append(" (").Append(e.Grund).Append(")\n");
        foreach (var z in e.Zeilen)
        {
            sb.Append("  ").Append(z).Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>
    /// Die Probe so, wie sie das Programm nutzt: am PC in eigenen Prozessen (Programm selbst mit <see cref="Schalter"/>, danach
    /// unter Windows und Linux die Fenster-Probe ausserhalb des Bildschirms, <see cref="VulkanFensterProbe"/>), am Handy im
    /// Programm. Gibt den Text (erste Zeile „Vulkan-Probe: …“).
    /// </summary>
    public static string Messen()
    {
        if (OperatingSystem.IsAndroid())
        {
            return Text(VulkanProbe.Messen());
        }
        var text = Kind("Vulkan-Probe", new Dictionary<string, string> { [Schalter] = "" });
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            text += Kind("Vulkan-Fenster", new Dictionary<string, string> { [VulkanFensterProbe.Schalter] = "", [VulkanFensterProbe.Versteckt] = "1" });
        }
        return text;
    }

    /// <summary>Ein Kind-Prozess; der Schalter mit leerem Wert bekommt die Datei fuer das Ergebnis.</summary>
    private static string Kind(string titel, Dictionary<string, string> umgebung)
    {
        var datei = Path.Combine(Path.GetTempPath(), "lernplattform_vulkan_" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + ".txt");
        try
        {
            File.Delete(datei);
            var start = Startinfo();
            if (start is null)
            {
                return titel + ": nein (Programmdatei fuer den eigenen Prozess nicht gefunden)\n";
            }
            foreach (var (name, wert) in umgebung)
            {
                start.Environment[name] = wert.Length == 0 ? datei : wert;
            }
            start.Environment.Remove("LERNPLATTFORM_MESSUNG_AUTO");
            using var p = Process.Start(start);
            if (p is null)
            {
                return titel + ": nein (eigener Prozess startet nicht)\n";
            }
            _ = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(KindGrenze))
            {
                try
                {
                    p.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    // schon beendet
                }
                return titel + ": nein (eigener Prozess nach " + KindGrenze.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s abgebrochen)\n";
            }
            if (!File.Exists(datei))
            {
                return titel + ": nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe " + p.ExitCode.ToString(CultureInfo.InvariantCulture)
                    + "; vermutlich Absturz im Treiber)\n";
            }
            return File.ReadAllText(datei);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return titel + ": nein (eigener Prozess: " + ex.GetType().Name + ")\n";
        }
        finally
        {
            try
            {
                File.Delete(datei);
            }
            catch (IOException)
            {
                // bleibt im Temp-Ordner
            }
            catch (UnauthorizedAccessException)
            {
                // bleibt im Temp-Ordner
            }
        }
    }

    /// <summary>Start des eigenen Programms (Programmdatei, oder dotnet mit der Dll beim Start ueber dotnet).</summary>
    private static ProcessStartInfo? Startinfo()
    {
        var pfad = Environment.ProcessPath;
        if (string.IsNullOrEmpty(pfad))
        {
            return null;
        }
        var start = new ProcessStartInfo(pfad) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        var name = Path.GetFileNameWithoutExtension(pfad);
        if (string.Equals(name, "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            var dll = Environment.GetCommandLineArgs().FirstOrDefault();
            if (dll is null || !dll.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            start.ArgumentList.Add(dll);
        }
        return start;
    }

    /// <summary>
    /// Einmal je Version und Geraet im Hintergrund (nach <see cref="Verzoegerung"/>). Liegt fuer diese Version schon ein Ergebnis
    /// vor, wird es nur fuer spiel_bilder.log gelesen. Am Handy (Probe im Programm) steht direkt vor dem Messen der Merker
    /// „begonnen“: fehlt danach „fertig“, stuerzte die Probe ab; sie laeuft fuer diese Version nie wieder und der Bericht nennt das.
    /// Am Android-Geraet stehen die Zeilen zusaetzlich mit „VULKANPROBE:“ im Systemprotokoll (<see cref="Protokoll"/>, Emulator-Probe der CI).
    /// </summary>
    public static void ImHintergrund(string ordner, string version)
    {
        var datei = Path.Combine(ordner, DateiName);
        string[] alt;
        try
        {
            alt = File.Exists(datei) ? File.ReadAllLines(datei) : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
        var kopf = "Version " + version;
        if (alt.Length >= 2 && alt[0] == kopf)
        {
            Setzen(alt[1] == Fertig
                ? [.. alt.Skip(2)]
                : ["Vulkan-Probe: nein (beim letzten Start dieser Version nicht fertig geworden, vermutlich Absturz; nicht wiederholt)"]);
            return;
        }
        var faden = new Thread(() =>
        {
            Thread.Sleep(Verzoegerung);
            if (OperatingSystem.IsAndroid() && !Schreiben(datei, kopf + "\n" + Begonnen + "\n"))
            {
                return;
            }
            var text = Messen();
            Setzen(text.TrimEnd('\n').Split('\n'));
            Schreiben(datei, kopf + "\n" + Fertig + "\n" + text);
        })
        { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Vulkan-Probe" };
        faden.Start();
    }

    /// <summary>Weitere Ausgabe jeder Ergebniszeile (Android: Systemprotokoll, setzt Lernplattform.Android); sonst null.</summary>
    public static Action<string>? Protokoll { get; set; }

    private static void Setzen(string[] zeilen)
    {
        _zeilen = zeilen;
        foreach (var z in zeilen)
        {
            Protokoll?.Invoke(z);
        }
    }

    private static bool Schreiben(string datei, string text)
    {
        try
        {
            File.WriteAllText(datei, text, new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
