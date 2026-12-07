using System.Diagnostics;
using System.Globalization;
using System.Text;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Weisungen P12-580/588/589: Vulkan-Probe, nur Messung, im Auslieferzustand nichts Sichtbares):
/// wann und wo die <see cref="VulkanProbe"/> laeuft.
/// <list type="bullet">
/// <item>Im Programm einmal je Version und Geraet, seit A 1.53.0 sofort nach dem Start im Hintergrund (Weisung P12-694, vorher
/// 20 s); die 3D-Flaeche wartet vor der Wahl des Zeichenwegs auf die erste Probe (<see cref="ErgebnisAbwartenAsync"/>). Sonst nie bei
/// offenem Spiel (A 1.51.0, Weisung P12-628: <see cref="SpielBetreten"/>, <see cref="SpielVerlassen"/>); am Mac auch (Nico 04.12.2026), ein Treiberabsturz endet dort ohne Systemmeldung (<see cref="AbsturzFang"/>). Am PC in einem eigenen Prozess ohne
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

    /// <summary>So lange nach dem Start wartet die Probe im Programm (A 1.53.0, Weisung P12-694: sofort; Regeln in <see cref="ProbeWarten"/>).</summary>
    public static readonly TimeSpan Verzoegerung = ProbeWarten.Verzoegerung;

    /// <summary>A 1.53.0 (Weisung P12-694): so lange wartet die 3D-Flaeche hoechstens auf die erste Probe dieser Version.</summary>
    public static readonly TimeSpan WarteGrenze = ProbeWarten.Grenze;

    /// <summary>Hoechstens so lange darf der Kind-Prozess laufen.</summary>
    public static readonly TimeSpan KindGrenze = TimeSpan.FromSeconds(60);

    private const string Begonnen = "begonnen";
    private const string Fertig = "fertig";

    private static volatile string[] _zeilen = [];

    /// <summary>Zeilen fuer spiel_bilder.log (leer, solange es kein Ergebnis gibt).</summary>
    public static IReadOnlyList<string> Zeilen => _zeilen;

    /// <summary>
    /// Weisung P12-679: der Grafikweg dieses Geraets nach dem Ergebnis der Probe (<see cref="Zeilen"/>; Regeln in
    /// <see cref="Core.Spiel.Probe.Grafikweg"/>), seit A 1.53.1 mit dem Vergleich Vulkan/OpenGL auf allen Geraeten (<see cref="Vulkan.ZeichenwegJetzt.Automatik"/>).
    /// </summary>
    // B-08 Punkt 3: mit OpenGL in den Optionen ruht der Vergleich, das sagt die Zeile
    public static GrafikwegWahl Grafikweg() =>
        Core.Spiel.Probe.Grafikweg.MitOption(Vulkan.ZeichenwegJetzt.Automatik(), Vulkan.ZeichenwegJetzt.Option == ZeichenwegOption.OpenGl);

    /// <summary>Kind-Prozess: Probe messen, Ergebnis in <paramref name="datei"/> schreiben. Rueckgabe immer 0 (Ergebnis steht in der Datei).</summary>
    public static int KindLauf(string datei)
    {
        // A 1.51.0 (Nico 04.12.2026 07:12 MEZ, MacBook A 1.50.0 Rueckgabe 134 mit macOS-Meldung): ein Absturz im Treiber beendet
        // diesen Prozess ohne Systemmeldung (Rueckgabe AbsturzFang.Rueckgabe); jeder Schritt steht vorher in datei + SchrittEndung,
        // so nennt der Bericht, wo die Probe abstuerzte
        AbsturzFang.Einrichten();
        var e = VulkanProbe.Messen(schritt: s => SchrittMerken(datei + SchrittEndung, s));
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

    /// <summary>Endung der Datei mit dem zuletzt begonnenen Schritt der Probe (neben der Ergebnisdatei).</summary>
    public const string SchrittEndung = ".schritt";

    private static void SchrittMerken(string datei, string schritt)
    {
        try
        {
            File.WriteAllText(datei, schritt, new UTF8Encoding(false));
        }
        catch (IOException)
        {
            // ohne Schritt weiter
        }
        catch (UnauthorizedAccessException)
        {
            // ohne Schritt weiter
        }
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
    public static string Messen() => MessenOderNull() ?? VulkanRegeln.Abgebrochen;

    /// <summary>
    /// Wie <see cref="Messen"/>, aber null, wenn ein eigener Prozess abgebrochen wurde, weil das Spiel betreten wurde
    /// (<see cref="SpielBetreten"/>; dann folgt ein neuer Versuch, kein Ergebnis wird gemerkt).
    /// </summary>
    private static string? MessenOderNull()
    {
        if (OperatingSystem.IsAndroid())
        {
            return Text(VulkanProbe.Messen());
        }
        var text = "";
        foreach (var kind in VulkanRegeln.Plan(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()))
        {
            var teil = kind == "Vulkan-Probe"
                ? Kind(kind, new Dictionary<string, string> { [Schalter] = "" })
                : Kind(kind, new Dictionary<string, string> { [VulkanFensterProbe.Schalter] = "", [VulkanFensterProbe.Versteckt] = "1" });
            if (teil is null)
            {
                return null;
            }
            text += teil;
            // A 1.51.0 (Weisung P12-632): stuerzte die Probe am Mac ab, zweiter Versuch mit schonenden MoltenVK-Einstellungen
            if (kind == "Vulkan-Probe" && VulkanRegeln.ZweiterVersuch(OperatingSystem.IsMacOS(), teil))
            {
                var umgebung = new Dictionary<string, string>(VulkanRegeln.Schonend) { [Schalter] = "" };
                var zweiter = Kind(VulkanRegeln.SchonendTitel, umgebung);
                if (zweiter is null)
                {
                    return null;
                }
                text += zweiter.StartsWith("Vulkan-Probe: ", StringComparison.Ordinal)
                    ? VulkanRegeln.SchonendTitel + ": " + zweiter["Vulkan-Probe: ".Length..]
                    : zweiter;
            }
        }
        return text;
    }

    // ---- Welle A 1.51.0 (Weisung P12-628 Punkt 2): nie waehrend des Spiels ----------------------------------------------------

    private static int _spielOffen;
    private static long _ruhigAb;

    // A 1.53.0 (Weisung P12-694): die erste Probe dieser Version laeuft; die 3D-Flaeche wartet auf sie, solange nicht aufgegeben
    private static readonly ProbeWarten Erste = new();

    /// <summary>Wartet gerade ein Betreten auf die erste Probe (dann bricht das Betreten sie nicht ab)?</summary>
    private static bool SpielWartet => Erste.SpielWartet;

    /// <summary>
    /// A 1.53.0 (Weisung P12-694): vor der Wahl des Zeichenwegs (3D-Flaeche legt an). Laeuft die erste Probe dieser Version noch,
    /// wartet dies hoechstens <see cref="WarteGrenze"/> auf ihr Ergebnis (die Oberflaeche bleibt bedienbar). Kommt es nicht
    /// rechtzeitig, bricht das wie bisher die Probe ab (<see cref="SpielBetreten"/>), dieses Betreten zeichnet mit OpenGL.
    /// Gibt true, wenn das Ergebnis da ist (oder keine Probe laeuft).
    /// </summary>
    public static async Task<bool> ErgebnisAbwartenAsync()
    {
        if (!SpielWartet)
        {
            return true;
        }
        var (fertig, ms) = await Erste.AbwartenAsync(WarteGrenze).ConfigureAwait(true);
        Messung.Messwerte.Notiere("Vulkan-Probe: Spiel wartete " + ms.ToString(CultureInfo.InvariantCulture)
            + " ms auf das Ergebnis" + (fertig ? "" : " (Grenze, ohne Ergebnis weiter mit OpenGL)"));
        if (!fertig && Volatile.Read(ref _spielOffen) == 1)
        {
            Abbrechen();
        }
        return fertig;
    }
    private static readonly object KindSperre = new();
    private static Process? _kind;
    private static bool _abgebrochen;

    /// <summary>
    /// Das Spiel wird betreten (Spielseite gebaut): solange es offen ist, startet keine Probe; ein laufender eigener Prozess wird
    /// sofort beendet (ohne Ergebnis, neuer Versuch spaeter). So kostet die Probe beim Betreten, beim Hochladen der Texturen, beim
    /// ersten Bild und im Spiel keine Bilder (Mac A 1.50.0: Luecken bis 133 ms ab 12 s im Spiel, die Anpassung an Waerme und Last
    /// stellte darauf bis 47,7 s auf 30 Bilder und 75 % Aufloesung).
    /// </summary>
    public static void SpielBetreten()
    {
        Interlocked.Exchange(ref _spielOffen, 1);
        // A 1.53.0 (Weisung P12-694): die erste Probe dieser Version laeuft weiter, das Betreten wartet auf sie
        if (Erste.BetretenBrichtAb)
        {
            Abbrechen();
        }
    }

    /// <summary>Laufenden eigenen Prozess der Probe beenden (ohne Ergebnis, neuer Versuch nach dem Verlassen).</summary>
    private static void Abbrechen()
    {
        lock (KindSperre)
        {
            if (_kind is { } k)
            {
                _abgebrochen = true;
                try
                {
                    k.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    // schon beendet
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    // nicht beendbar: endet nach KindGrenze von selbst
                }
            }
        }
    }

    /// <summary>Das Spiel wurde verlassen: die Probe darf nach <see cref="VulkanRegeln.Ruhe"/> wieder starten.</summary>
    public static void SpielVerlassen()
    {
        Interlocked.Exchange(ref _ruhigAb, Stopwatch.GetTimestamp() + (long)(VulkanRegeln.Ruhe.TotalSeconds * Stopwatch.Frequency));
        Interlocked.Exchange(ref _spielOffen, 0);
    }

    /// <summary>Darf die Probe jetzt starten (<see cref="VulkanRegeln.Darf"/>)?</summary>
    public static bool Darf(long jetzt) => VulkanRegeln.Darf(Volatile.Read(ref _spielOffen) == 1, Volatile.Read(ref _ruhigAb), jetzt);

    /// <summary>Ein Kind-Prozess; der Schalter mit leerem Wert bekommt die Datei fuer das Ergebnis. Null = abgebrochen (Spiel betreten).</summary>
    private static string? Kind(string titel, Dictionary<string, string> umgebung)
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
            Process? p;
            lock (KindSperre)
            {
                if (Volatile.Read(ref _spielOffen) == 1 && !SpielWartet)
                {
                    return null;
                }
                _abgebrochen = false;
                p = Process.Start(start);
                _kind = p;
            }
            using var prozessFrei = p;
            if (p is null)
            {
                return titel + ": nein (eigener Prozess startet nicht)\n";
            }
            _ = p.StandardOutput.ReadToEndAsync();
            var fehlerAusgabe = p.StandardError.ReadToEndAsync();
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
            lock (KindSperre)
            {
                _kind = null;
                if (_abgebrochen)
                {
                    return null;
                }
            }
            if (!File.Exists(datei))
            {
                // A 1.51.0: letzter erreichter Schritt der Probe und die letzten Fehlerzeilen (z. B. von MoltenVK) in den Bericht
                var schritt = File.Exists(datei + SchrittEndung) ? File.ReadAllText(datei + SchrittEndung).Trim() : "";
                var fehlertext = fehlerAusgabe.Wait(TimeSpan.FromSeconds(2)) ? VulkanRegeln.Fehlertext(fehlerAusgabe.Result) : "";
                return VulkanRegeln.OhneErgebnis(titel, p.ExitCode, schritt, fehlertext);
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
                File.Delete(datei + SchrittEndung);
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
        Erste.Beginnen();
        var faden = new Thread(() =>
        {
            try
            {
                Thread.Sleep(Verzoegerung);
                Lauf();
            }
            finally
            {
                Erste.Fertig();
            }
        })
        { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Vulkan-Probe" };
        faden.Start();

        void Lauf()
        {
            string? text = null;
            // Welle A 1.51.0 (P12-628): nur ausserhalb des Spiels; bricht das Betreten einen Versuch ab, folgt ein neuer (hoechstens 5).
            // A 1.53.0 (P12-694): wartet ein Betreten auf die erste Probe, laeuft sie auch bei offenem Spiel
            for (var versuch = 0; versuch < 5 && text is null; versuch++)
            {
                while (!SpielWartet && !Darf(Stopwatch.GetTimestamp()))
                {
                    Thread.Sleep(1000);
                }
                if (OperatingSystem.IsAndroid() && !Schreiben(datei, kopf + "\n" + Begonnen + "\n"))
                {
                    return;
                }
                text = MessenOderNull();
            }
            if (text is null)
            {
                return;
            }
            Setzen(text.TrimEnd('\n').Split('\n'));
            Schreiben(datei, kopf + "\n" + Fertig + "\n" + text);
        }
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
