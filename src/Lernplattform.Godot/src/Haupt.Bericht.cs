using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GP-50 Fund 4 und 6: Werte des Godot-Teils fuer "Bericht senden" der App. Nur mit Austausch (aus der App gestartet):
/// <list type="bullet">
/// <item><see cref="GodotBildLog.DateiName"/>: Bildzeiten wie spiel_bilder.log, alle 10 s und beim Ende neu geschrieben
/// (Kopf: Godot-Version, Grafikweg, Fensterart, Stufe).</item>
/// <item><see cref="GodotStartLog.DateiName"/>: je Prozess eine Zeile mit Plan und Zeiten je Abschnitt ab Prozessstart.</item>
/// </list>
/// Je Bild nur Zahlen; geschrieben wird hoechstens einmal je 10 s.
/// </summary>
public partial class Haupt
{
    private readonly GodotBildLog _bildLog = new();

    /// <summary>Patch 2 Teil 1 (Weisung GU-45au): Godot-Monitore, gelesen nur alle 10 s beim Schreiben des Berichts (nie je Bild).</summary>
    private readonly MonitorVerlauf _monitore = new();
    private readonly StartZeiten _startZeiten = new();
    private string _startPlan = "";
    private bool _startGeschrieben;
    private double _bildLogAb = -1, _bildLogGeschrieben;
    private int _gc0Vorher = -1, _gc1Vorher, _gc2Vorher;
    private long _bytesVorher;

    private bool _ereignisIch, _ereignisDurchsicht, _ereignisInnen;

    /// <summary>A 1.63.0 (P12-902 Punkt 3b): Ereignis mit der Zeit der Bildzeiten in den Bericht (vor dem ersten Bild: 0).</summary>
    private void BerichtEreignis(string text) =>
        _bildLog.Ereignis(_bildLogAb >= 0 ? (_uhr.Elapsed.TotalMilliseconds - _bildLogAb) / 1000.0 : 0, text);

    /// <summary>Je Bild: Wechsel von Ich-Sicht, Durchsicht und Innenraum als Ereignis.</summary>
    private void BerichtZustandEreignisse()
    {
        var ich = IchFigurNah() is not null;
        if (ich != _ereignisIch) { _ereignisIch = ich; BerichtEreignis(ich ? "Ich-Sicht an" : "Ich-Sicht aus"); }
        var durch = DurchsichtZahl > 0;
        if (durch != _ereignisDurchsicht) { _ereignisDurchsicht = durch; BerichtEreignis(durch ? "Durchsicht an" : "Durchsicht aus"); }
        var innen = _kern?.Spiel?.ImInnenraum == true;
        if (innen != _ereignisInnen) { _ereignisInnen = innen; BerichtEreignis(innen ? "Innenraum betreten" : "Innenraum verlassen"); }
    }

    /// <summary>Abschnitt mit Zeit ab Prozessstart merken (erstes Mal zaehlt).</summary>
    private void StartAbschnitt(string name) => _startZeiten.Merken(name, Time.GetTicksMsec());

    /// <summary>
    /// Je Bild (nach dem Aufbau): Bild in das Bildzeiten-Protokoll; alle 10 s die Datei schreiben. CPU- und GPU-Zeit wie die
    /// Mess-Tafel (RenderingServer je Viewport). A 1.58.1 (P12-814 Punkt 1 (1)): die CPU-Zeit des Zeichnens steht in der Spalte
    /// "CPU Zeichnen" (bis A 1.58.0 unter "Logik"), "Logik" ist die Rechenzeit von _Process bis hierher (<paramref name="logikMs"/>).
    /// </summary>
    private void BildLogSchritt(double jetztMs, double abstandMs, double logikMs, double cpuMs, double gpuMs)
    {
        if (AustauschOrdner() is not { } ordner || abstandMs <= 0)
        {
            return;
        }
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        if (_gc0Vorher < 0)
        {
            (_gc0Vorher, _gc1Vorher, _gc2Vorher, _bytesVorher) = (g0, g1, g2, bytes);
            _bildLogAb = jetztMs;
            _bildLogGeschrieben = jetztMs;
            return;
        }
        BerichtZustandEreignisse();
        var hz = DisplayServer.ScreenGetRefreshRate();
        var takt = hz is > 1 and < 1000 ? 1000.0 / hz : 1000.0 / 60.0;
        _bildLog.Aufnehmen((jetztMs - _bildLogAb) / 1000.0, abstandMs, logikMs, cpuMs, gpuMs,
            g0 - _gc0Vorher, g1 - _gc1Vorher, g2 - _gc2Vorher, Math.Max(0, bytes - _bytesVorher), takt);
        (_gc0Vorher, _gc1Vorher, _gc2Vorher, _bytesVorher) = (g0, g1, g2, bytes);
        // A 1.59.1 (Sammelliste 579): GPU-Zeit mit und ohne durchsichtiges Haus, am Geraet gemessen
        _bildLog.Durchsicht.Aufnehmen(DurchsichtZahl > 0, gpuMs);
        // A 1.63.0 (P12-900 Punkt 1b): je 10 s Anteil, Hausteile/Dreiecke und B/s mit und ohne Durchsicht
        // A 1.67.0 (Weisung GU-45a): dazu GPU-Zeit und Bildanteil der Durchsicht (Ursache des Einbruchs beim Heranzoomen am Geraet belegen)
        _bildLog.DurchsichtJe10s.Aufnehmen((jetztMs - _bildLogAb) / 1000.0, abstandMs, DurchsichtZahl > 0 ? Math.Max(1, _durchTeile) : 0, _durchDreiecke,
            gpuMs, DurchBildAnteil());
        if (jetztMs - _bildLogGeschrieben >= 10_000)
        {
            _bildLogGeschrieben = jetztMs;
            BildLogSchreiben(ordner);
        }
    }

    private void BildLogSchreiben(string ordner)
    {
        if (_bildLog.Kopf.Count == 0)
        {
            var info = Engine.GetVersionInfo();
            _bildLog.Kopf.Add(string.Create(CultureInfo.InvariantCulture,
                $"Godot {info["string"]} ({BauArt()}) | {Renderer()} | {RenderingServer.GetVideoAdapterVendor()} {RenderingServer.GetVideoAdapterName()} | Treiber {RenderingServer.GetVideoAdapterApiVersion()}"));
            _bildLog.Kopf.Add("Fenster: " + FensterText() + " | Stufe " + (_uebergabe?.Stufe ?? "Vorgabe") + " | App " + AppVersion(_uebergabe) + " | " + SystemStand());
            _bildLog.Kopf.Add(_grafikwegZeile.Length > 0 ? _grafikwegZeile : "Grafikweg: " + (_grafikweg?.Zeile() ?? "unbekannt"));
        }
        // Welle A 1.58.0 (P12-776 Frage 2 = a): "Bewegtes ms" der ganzen Runde (bleibt stehen, wenn das Spiel endet)
        if (Bewegt is { Gemessen: > 0 } b)
        {
            var (mitte, p95) = b.Messwerte();
            _bildLog.Bewegtes = GodotBildLog.BewegtesZeile(mitte, p95, b.Gemessen);
        }
        // A 1.67.8 (Weisung GU-45bo): Zeile der GPU-Uhr unter OpenGL ES dazu (Haupt.GpuUhr.cs)
        _bildLog.DurchWegeZeilen = GpuUhrZeile() is { Length: > 0 } uhr ? [.. _durchWege?.Zeilen() ?? [], uhr] : _durchWege?.Zeilen() ?? [];
        _bildLog.ZeitbuchZeilen = _zeitbuchStart.Zeilen();
        _bildLog.EingabeZeilen = _eingabe.Zeilen(VerloreneLoslassenGesamt);
        _monitore.Aufnehmen((_uhr.Elapsed.TotalMilliseconds - _bildLogAb) / 1000.0, Monitore.Lesen());
        _bildLog.MonitorZeilen = _monitore.Zeilen();
        try
        {
            Austausch.Schreiben(Path.Combine(ordner, GodotBildLog.DateiName), _bildLog.Text());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("BERICHT godot_bilder.log: " + e.Message);
        }
    }

    /// <summary>Fensterart fuer den Bericht, z. B. "Vollbild auf Bildschirm 2 von 3, 1920x1080, 144 Hz".</summary>
    private static string FensterText()
    {
        var modus = DisplayServer.WindowGetMode() switch
        {
            DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen => "Vollbild",
            DisplayServer.WindowMode.Maximized => "maximiert",
            _ => "Fenster",
        };
        var b = DisplayServer.WindowGetCurrentScreen();
        var g = DisplayServer.WindowGetSize();
        return string.Create(CultureInfo.InvariantCulture,
            $"{modus} auf Bildschirm {b + 1} von {DisplayServer.GetScreenCount()}, {g.X}x{g.Y}, {(DisplayServer.ScreenGetRefreshRate(b) is var hz and > 1 and < 1000 ? hz.ToString("0.#", CultureInfo.InvariantCulture) + " Hz" : "Bildfrequenz unbekannt")}");
    }

    /// <summary>Beim Ende dieses Prozesses (Zurueck, Fenster zu oder Neustart fuer die Messung): Startzeile und Bildzeiten.</summary>
    private void BerichtAbschluss(string grund)
    {
        if (_startGeschrieben || AustauschOrdner() is not { } ordner)
        {
            return;
        }
        _startGeschrieben = true;
        StartAbschnitt("Ende");
        try
        {
            GodotStartLog.Anhaengen(ordner, string.Create(CultureInfo.InvariantCulture,
                $"{DateTime.Now:dd.MM.yyyy HH:mm:ss} {Renderer()}, Bau {BauArt()}, {_startPlan}: {_startZeiten.Zeile()}; Ende: {grund}"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("BERICHT godot_start.log: " + e.Message);
        }
        if (_bildLog.Kopf.Count > 0 || _gc0Vorher >= 0)
        {
            BildLogSchreiben(ordner);
        }
    }
}
