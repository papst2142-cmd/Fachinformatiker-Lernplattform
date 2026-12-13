using System.Globalization;
using System.Text;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Messung wie unser Problembericht: Bildabstand je Bild (Mitte, 95 %, hoechster), Bilder/s, GPU-Zeit je Bild (Godot misst
/// sie mit Zeitstempeln der Grafikkarte, <c>RenderingServer.ViewportGetMeasuredRenderTimeGpu</c>), CPU-Zeit je Bild,
/// Dreiecke und Aufrufe. Ein Abschnitt = eine Ansicht des Messlaufs (z. B. "Tag Blick 1").
/// </summary>
public sealed class Messung
{
    private readonly List<double> _abstand = new(1024);
    private readonly List<double> _gpu = new(1024);
    private readonly List<double> _cpu = new(1024);
    private long _dreiecke, _aufrufe, _aufrufeGesamt, _aufrufeSchatten;
    private int _bilder;

    public sealed record Ergebnis(string Name, int Bilder, double BilderJeS, double Mitte, double P95, double Hoechst, double GpuMitte, double GpuP95, double CpuMitte, long Dreiecke, long Aufrufe, int Halbtakt, long AufrufeGesamt, long AufrufeSchatten);

    /// <summary>Ein Bild. Dreiecke und Aufrufe nur der 3D-Szene (Hauptdurchgang, ohne Bedienelemente, GP-10/11),
    /// dazu Aufrufe gesamt (mit 2D-Anzeigen) und Aufrufe der Schattenkarte getrennt.</summary>
    public void Bild(double abstandMs, double gpuMs, double cpuMs, long dreiecke, long aufrufe, long aufrufeGesamt, long aufrufeSchatten)
    {
        _abstand.Add(abstandMs);
        if (gpuMs > 0)
        {
            _gpu.Add(gpuMs);
        }
        _cpu.Add(cpuMs);
        _dreiecke = Math.Max(_dreiecke, dreiecke);
        _aufrufe = Math.Max(_aufrufe, aufrufe);
        _aufrufeGesamt = Math.Max(_aufrufeGesamt, aufrufeGesamt);
        _aufrufeSchatten = Math.Max(_aufrufeSchatten, aufrufeSchatten);
        _bilder++;
    }

    public int Anzahl => _bilder;

    public Ergebnis Fertig(string name)
    {
        var s = _abstand.OrderBy(x => x).ToList();
        var g = _gpu.OrderBy(x => x).ToList();
        var c = _cpu.OrderBy(x => x).ToList();
        var summe = _abstand.Sum();
        // Halbtakt: Bilder, deren Abstand fast doppelt so lang ist wie die Mitte (ein Bild ausgelassen)
        var mitte = Q(s, 0.5);
        var halb = _abstand.Count(x => mitte > 0 && x > mitte * 1.7);
        return new Ergebnis(name, _bilder, summe > 0 ? _bilder * 1000.0 / summe : 0, mitte, Q(s, 0.95), s.Count > 0 ? s[^1] : 0,
            Q(g, 0.5), Q(g, 0.95), Q(c, 0.5), _dreiecke, _aufrufe, halb, _aufrufeGesamt, _aufrufeSchatten);
    }

    private static double Q(List<double> s, double q) => s.Count == 0 ? 0 : s[Math.Clamp((int)Math.Ceiling(q * s.Count) - 1, 0, s.Count - 1)];

    /// <summary>GPU-Zeit als Text: unter Compatibility liefern manche Geraete (Mali) keine Zeitstempel, dann "nicht
    /// messbar" mit einer Obergrenze aus dem Bildabstand (GP-10 Punkt 3).</summary>
    /// <summary>Meldet der Renderer 0 Aufrufe fuer die 3D-Szene (Compatibility auf Android), ist das kein Messwert.</summary>
    public static string AufrufeText(long aufrufe) =>
        aufrufe > 0 ? $"Aufrufe {aufrufe}" : "Aufrufe nicht messbar (Renderer meldet 0)";

    public static string Gpu(Ergebnis e) => e.GpuMitte > 0
        ? string.Create(CultureInfo.InvariantCulture, $"GPU je Bild Mitte {e.GpuMitte:0.00} ms, 95 % {e.GpuP95:0.00} ms")
        : string.Create(CultureInfo.InvariantCulture, $"GPU je Bild nicht messbar (Renderer liefert keine GPU-Zeit; Obergrenze aus Bildabstand: Mitte {e.Mitte:0.0} ms, 95 % {e.P95:0.0} ms)");

    public static string Zeile(Ergebnis e) => string.Create(CultureInfo.InvariantCulture,
        $"{e.Name}: {e.BilderJeS:0.0} Bilder/s ({e.Bilder} Bilder; aus Mitte {(e.Mitte > 0 ? 1000 / e.Mitte : 0):0.0}, aus 95 % {(e.P95 > 0 ? 1000 / e.P95 : 0):0.0} Bilder/s), Bildabstand Mitte {e.Mitte:0.0} ms, 95 % {e.P95:0.0} ms, hoechster {e.Hoechst:0.0} ms, Halbtakt-Bilder {e.Halbtakt}; {Gpu(e)}; CPU je Bild Mitte {e.CpuMitte:0.00} ms; 3D: Dreiecke {e.Dreiecke}, {AufrufeText(e.Aufrufe)} (dazu Schattenkarte {e.AufrufeSchatten}); Aufrufe gesamt mit Anzeigen {e.AufrufeGesamt}");
}
