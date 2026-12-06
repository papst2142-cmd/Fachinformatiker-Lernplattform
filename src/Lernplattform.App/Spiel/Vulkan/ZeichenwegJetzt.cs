using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Messung;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b (A 1.52.0): Zustand des Zeichenwegs in dieser Sitzung (Wahl je Betreten, Vulkan-Fehler, Absturz-Merker,
/// Mac-Vergleich, Bericht-Zeile). Regeln in <see cref="Zeichenweg"/> (Engine, getestet).
/// </summary>
public static class ZeichenwegJetzt
{
    private static readonly object Sperre = new();
    private static string? _sitzungsFehler;
    private static string _zeile = Zeichenweg.Zeile(false, "3D noch nicht gezeichnet");
    private static readonly List<double> Zeiten = [];
    private static bool _zeitenVulkan;
    private static bool _gemessen;

    /// <summary>Einstellungen (Lernplattform: Programm.Zustand.Werte; Werkzeug: keine, dann Automatisch).</summary>
    public static Func<JsonObject>? Werte { get; set; }

    /// <summary>Datenordner (Merker, Mac-Vergleich); null = keine Dateien (Werkzeug-Tests).</summary>
    public static string? Ordner { get; set; }

    /// <summary>Version fuer den Mac-Vergleich.</summary>
    public static string Version { get; set; } = "";

    /// <summary>Test-Schalter: Absturz-Merker und Vergleichsdatei nicht im Datenordner (Gegenproben).</summary>
    internal static string? MerkerFuerTests { get; set; }

    /// <summary>Zeile fuer Bericht und spiel_bilder.log: „Zeichenweg: Vulkan (…)“ oder „Zeichenweg: OpenGL (Grund)“.</summary>
    public static string Zeile
    {
        get
        {
            lock (Sperre)
            {
                return _zeile;
            }
        }
    }

    /// <summary>Vulkan-Fehler dieser Sitzung (null = keiner).</summary>
    public static string? SitzungsFehler
    {
        get
        {
            lock (Sperre)
            {
                return _sitzungsFehler;
            }
        }
    }

    /// <summary>Wahl in den Optionen.</summary>
    public static ZeichenwegOption Option => Werte?.Invoke() is { } w ? Zeichenweg.OptionLesen(w) : ZeichenwegOption.Automatisch;

    private static string? Datei(string name) => Ordner is { } o ? Path.Combine(o, name) : null;

    /// <summary>Datei im Datenordner: Absturz mit Vulkan in dieser Version (dann OpenGL bis zur naechsten Version).</summary>
    public const string AbsturzDatei = "vulkan_absturz.txt";

    /// <summary>
    /// Absturz-Merker: steht der Merker beim Betreten noch da, endete der letzte Start mit Vulkan ohne sauberes Ende (Absturz).
    /// Dann gilt fuer diese Version OpenGL (Datei <see cref="AbsturzDatei"/>, wie die Vulkan-Probe „nicht wiederholt“); erst die
    /// naechste Version versucht Vulkan wieder.
    /// </summary>
    private static string? MerkerLesen()
    {
        try
        {
            var absturz = Datei(AbsturzDatei);
            // nur ein Merker vom letzten Programmstart zaehlt (der eigene dieser Sitzung steht bis zum 120. Bild)
            var ersterBlick = !_merkerGeprueft;
            _merkerGeprueft = true;
            if (ersterBlick && Datei(Zeichenweg.MerkerDatei) is { } d && File.Exists(d) && absturz is not null)
            {
                File.WriteAllText(absturz, "Version " + Version + "\n" + File.ReadAllText(d).Trim());
                File.Delete(d);
            }
            if (absturz is not null && File.Exists(absturz) && File.ReadAllLines(absturz) is { Length: >= 2 } z && z[0] == "Version " + Version)
            {
                return z[1];
            }
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Wahl fuer dieses Betreten (Automatik ueber die Vulkan-Probe, am Mac mit Vergleich); setzt die Zeile bei OpenGL.</summary>
    public static ZeichenwegWahl Wahl()
    {
        var wahl = Berechnen();
        if (!wahl.Vulkan)
        {
            Setzen(Zeichenweg.Zeile(false, wahl.Grund));
        }
        return wahl;
    }

    private static volatile string? _nurProzessor;
    private static bool _ende;
    private static bool _merkerGeprueft;

    private static ZeichenwegWahl Berechnen()
    {
        var mac = OperatingSystem.IsMacOS();
        var (vergleich, macMessen) = mac ? Zeichenweg.MacVergleich(VergleichLesen()) : (null, false);
        var automatik = Grafikweg.Waehlen(mac, Environment.GetEnvironmentVariable(Grafikweg.MacNotschalter) == "1", Grafikweg.ZeichnenEingebaut,
            VulkanMessung.Zeilen, vergleich);
        if (mac && macMessen && automatik.Weg == GrafikwegArt.OpenGl && automatik.Grund.Contains("noch nicht gemessen", StringComparison.Ordinal)
            && VulkanMessung.Zeilen.FirstOrDefault()?.StartsWith("Vulkan-Probe: ja", StringComparison.Ordinal) == true)
        {
            // Mac: OpenGL ist gemessen, Vulkan noch nicht: einmal mit Vulkan zeichnen und messen (Weisung P12-679)
            automatik = new(GrafikwegArt.Vulkan, "Mac: Vulkan-Probe ja, Vergleich: Vulkan wird jetzt gemessen");
        }
        return Zeichenweg.Waehlen(Option, Environment.GetEnvironmentVariable(Zeichenweg.Notschalter), SitzungsFehler,
            MerkerFuerTests ?? MerkerLesen(), automatik);
    }

    /// <summary>Zeile „Zurzeit: …“ fuer die Optionen (Wahl fuer das naechste Betreten, ohne Wirkung auf den Bericht).</summary>
    public static string Zurzeit()
    {
        var wahl = Berechnen();
        // Vulkan gibt es hier nur auf dem Prozessor: dann zeichnet die Flaeche mit OpenGL (kein Fehler)
        return wahl.Vulkan && !wahl.Prozessor && _nurProzessor is not null ? Zeichenweg.ZurzeitOpenGlAutomatik : wahl.Zurzeit;
    }

    private static void Setzen(string zeile)
    {
        lock (Sperre)
        {
            _zeile = zeile;
        }
    }

    /// <summary>OpenGL ohne Fehler (z. B. Vulkan nur auf dem Prozessor): Grund in die Zeile.</summary>
    public static void OpenGlGrund(string grund)
    {
        _nurProzessor = grund;
        Setzen(Zeichenweg.Zeile(false, grund));
        Messwerte.Notiere(Zeile);
    }

    /// <summary>Vulkan zeichnet (Geraet und Weg).</summary>
    public static void VulkanLaeuft(string text)
    {
        Setzen(Zeichenweg.Zeile(true, text));
        Messwerte.Notiere(Zeile);
    }

    /// <summary>Vulkan-Fehler: fuer die Sitzung OpenGL (Merker weg: der Fehler ist gefangen, kein Absturz).</summary>
    public static void Fehler(string grund)
    {
        lock (Sperre)
        {
            _sitzungsFehler ??= grund;
        }
        Setzen(Zeichenweg.Zeile(false, "Vulkan-Fehler: " + grund));
        Messwerte.Notiere(Zeile);
        MerkerWeg();
    }

    /// <summary>Vor dem Anlegen von Vulkan: Merker setzen (stuerzt das Programm ab, waehlt der naechste Start OpenGL).</summary>
    public static void MerkerSetzen(string text)
    {
        if (!_ende)
        {
            // sauberes Programmende ist kein Absturz
            _ende = true;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => MerkerWeg();
        }
        try
        {
            if (Datei(Zeichenweg.MerkerDatei) is { } d)
            {
                File.WriteAllText(d, text);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Genug Bilder mit Vulkan gelungen (oder Fehler gefangen): Merker weg.</summary>
    public static void MerkerWeg()
    {
        try
        {
            if (Datei(Zeichenweg.MerkerDatei) is { } d && File.Exists(d))
            {
                File.Delete(d);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Nur Start-Test (Gegenprobe): der Merker gilt wieder als vom letzten Programmstart.</summary>
    internal static void MerkerWieNeuerStartFuerTests() => _merkerGeprueft = false;

    /// <summary>Test-Schalter: Merker und Sitzungsfehler zuruecksetzen.</summary>
    internal static void ZuruecksetzenFuerTests()
    {
        lock (Sperre)
        {
            _sitzungsFehler = null;
            if (Datei(AbsturzDatei) is { } a && File.Exists(a))
            {
                File.Delete(a);
            }
            _zeile = Zeichenweg.Zeile(false, "3D noch nicht gezeichnet");
            Zeiten.Clear();
            _gemessen = false;
        }
    }

    // ---- Mac: Vergleich ----------------------------------------------------------------------------------------------------

    private static (double? VulkanMs, double? OpenGlMs) VergleichLesen()
    {
        try
        {
            return Datei(Zeichenweg.VergleichDatei) is { } d && File.Exists(d)
                ? Zeichenweg.VergleichLesen(File.ReadAllLines(d), Version)
                : (null, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, null);
        }
    }

    /// <summary>Mac: Zeit eines gezeichneten Spielbilds (ms) sammeln; nach <see cref="Zeichenweg.VergleichBilder"/> Bildern speichern.</summary>
    public static void BildZeit(double ms, bool vulkan)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }
        double? wert;
        lock (Sperre)
        {
            if (_gemessen)
            {
                return;
            }
            if (_zeitenVulkan != vulkan)
            {
                Zeiten.Clear();
                _zeitenVulkan = vulkan;
            }
            Zeiten.Add(ms);
            wert = Zeichenweg.Messwert(Zeiten);
            if (wert is null)
            {
                return;
            }
            _gemessen = true;
        }
        var (v, o) = VergleichLesen();
        var zeilen = vulkan ? Zeichenweg.VergleichSchreiben(Version, wert, o) : Zeichenweg.VergleichSchreiben(Version, v, wert);
        try
        {
            if (Datei(Zeichenweg.VergleichDatei) is { } d)
            {
                File.WriteAllLines(d, zeilen);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
