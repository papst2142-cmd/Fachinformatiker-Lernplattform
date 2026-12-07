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
    private static bool _gemessenVulkan;
    private static bool _gemessenOpenGl;

    /// <summary>Einstellungen (Lernplattform: Programm.Zustand.Werte; Werkzeug: keine, dann Automatisch).</summary>
    public static Func<JsonObject>? Werte { get; set; }

    /// <summary>Datenordner (Merker, Vergleich); null = keine Dateien (Werkzeug-Tests).</summary>
    public static string? Ordner { get; set; }

    /// <summary>Version fuer den Vergleich (je Version neu gemessen).</summary>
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

    /// <summary>Wahl fuer dieses Betreten (Automatik ueber die Vulkan-Probe und den Vergleich mit OpenGL); setzt die Zeile bei OpenGL.</summary>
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

    private static ZeichenwegWahl Berechnen() =>
        Zeichenweg.Waehlen(Option, Environment.GetEnvironmentVariable(Zeichenweg.Notschalter), SitzungsFehler,
            MerkerFuerTests ?? MerkerLesen(), Automatik());

    /// <summary>
    /// Wahl der Automatik (Vulkan-Probe und Vergleich mit OpenGL), auch fuer die Zeile „Grafikweg: …“ im Bericht. A 1.53.1 (Weisung
    /// P12-702 Punkt 2/3): der Vergleich gilt auf allen Geraeten (vorher nur am Mac); der Grund nennt beide Zeiten, soweit gemessen.
    /// </summary>
    public static GrafikwegWahl Automatik()
    {
        var gelesen = VergleichLesen();
        var (vergleich, vulkanMessen) = Zeichenweg.Vergleich(gelesen);
        var automatik = Grafikweg.Waehlen(OperatingSystem.IsMacOS(), Environment.GetEnvironmentVariable(Grafikweg.MacNotschalter) == "1",
            Grafikweg.ZeichnenEingebaut, VulkanMessung.Zeilen, vergleich);
        if (automatik.Weg == GrafikwegArt.OpenGl && automatik.Grund.Contains("noch nicht gemessen", StringComparison.Ordinal))
        {
            if (vulkanMessen && VulkanMessung.Zeilen.FirstOrDefault()?.StartsWith("Vulkan-Probe: ja", StringComparison.Ordinal) == true)
            {
                // OpenGL ist gemessen, Vulkan noch nicht: einmal mit Vulkan zeichnen und messen (Weisung P12-679/702)
                return new(GrafikwegArt.Vulkan, "Vulkan-Probe ja, Vergleich: Vulkan wird jetzt gemessen (" + Zeichenweg.VergleichStand(gelesen) + ")");
            }
            return automatik with { Grund = automatik.Grund + " (" + Zeichenweg.VergleichStand(gelesen) + ")" };
        }
        return automatik;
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
            _gemessenVulkan = false;
            _gemessenOpenGl = false;
        }
    }

    // ---- Vergleich Vulkan/OpenGL (alle Geraete seit A 1.53.1) ----------------------------------------------------------------------------------------------------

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

    /// <summary>
    /// Abstand eines gezeichneten Spielbilds draussen (ms) sammeln; nach <see cref="Zeichenweg.VergleichBilder"/> Bildern je Weg einmal
    /// je Sitzung speichern. A 1.53.1 (Weisung P12-702 Punkt 2): auf allen Geraeten (vorher nur am Mac), gemessen wird der Abstand
    /// der Bilder (das, was man sieht: Nicos S24 mit Vulkan 16-17 ms statt 8,3 ms mit OpenGL), nicht nur die Zeit des Zeichnens.
    /// </summary>
    /// <remarks>
    /// A 1.53.2 (Weisung P12-710): Rueckgabe true = Vulkan ist gerade fertig gemessen und langsamer als OpenGL; dann wechselt die
    /// Flaeche sofort auf OpenGL (<see cref="Zeichenweg.SofortAufOpenGl"/>), nicht erst beim naechsten Betreten.
    /// </remarks>
    public static bool BildZeit(double ms, bool vulkan)
    {
        double? wert;
        lock (Sperre)
        {
            if (vulkan ? _gemessenVulkan : _gemessenOpenGl)
            {
                return false;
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
                return false;
            }
            Zeiten.Clear();
            if (vulkan)
            {
                _gemessenVulkan = true;
            }
            else
            {
                _gemessenOpenGl = true;
            }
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
        Messwerte.Notiere("Zeichenweg-Vergleich: " + (vulkan ? "Vulkan" : "OpenGL") + " gemessen " + wert.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            + " ms = " + Zeichenweg.BilderJeSekunde(wert.Value));
        if (!Zeichenweg.SofortAufOpenGl(vulkan, wert, o))
        {
            return false;
        }
        Setzen(Zeichenweg.Zeile(false, "Vulkan langsamer gemessen: Vulkan " + wert.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            + " ms = " + Zeichenweg.BilderJeSekunde(wert.Value) + " gegen OpenGL " + o!.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            + " ms = " + Zeichenweg.BilderJeSekunde(o.Value) + ", sofort umgeschaltet"));
        Messwerte.Notiere(Zeile);
        return true;
    }
}
