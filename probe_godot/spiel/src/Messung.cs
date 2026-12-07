using System.Globalization;
using System.Text;
using Godot;

namespace GodotProbe;

/// <summary>
/// Messung wie unser Problembericht: Bildabstand je Bild (Mitte, 95 %, hoechster), Bilder/s, GPU-Zeit je Bild (Godot misst
/// sie mit Zeitstempeln der Grafikkarte, <c>RenderingServer.ViewportGetMeasuredRenderTimeGpu</c>), CPU-Zeit je Bild,
/// Dreiecke und Aufrufe. Ein Abschnitt = eine Ansicht des Messlaufs (z. B. "Tag Blick 1").
/// </summary>
public sealed class Messung
{
    private readonly List<double> _abstand = [];
    private readonly List<double> _gpu = [];
    private readonly List<double> _cpu = [];
    private long _dreiecke, _aufrufe;
    private int _bilder;

    public sealed record Ergebnis(string Name, int Bilder, double BilderJeS, double Mitte, double P95, double Hoechst, double GpuMitte, double GpuP95, double CpuMitte, long Dreiecke, long Aufrufe, int Halbtakt);

    public void Bild(double abstandMs, double gpuMs, double cpuMs, long dreiecke, long aufrufe)
    {
        _abstand.Add(abstandMs);
        if (gpuMs > 0)
        {
            _gpu.Add(gpuMs);
        }
        _cpu.Add(cpuMs);
        _dreiecke = Math.Max(_dreiecke, dreiecke);
        _aufrufe = Math.Max(_aufrufe, aufrufe);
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
            Q(g, 0.5), Q(g, 0.95), Q(c, 0.5), _dreiecke, _aufrufe, halb);
    }

    private static double Q(List<double> s, double q) => s.Count == 0 ? 0 : s[Math.Clamp((int)Math.Ceiling(q * s.Count) - 1, 0, s.Count - 1)];

    public static string Zeile(Ergebnis e) => string.Create(CultureInfo.InvariantCulture,
        $"{e.Name}: {e.BilderJeS:0.0} Bilder/s ({e.Bilder} Bilder; aus Mitte {(e.Mitte > 0 ? 1000 / e.Mitte : 0):0.0}, aus 95 % {(e.P95 > 0 ? 1000 / e.P95 : 0):0.0} Bilder/s), Bildabstand Mitte {e.Mitte:0.0} ms, 95 % {e.P95:0.0} ms, hoechster {e.Hoechst:0.0} ms, Halbtakt-Bilder {e.Halbtakt}; GPU je Bild Mitte {e.GpuMitte:0.00} ms, 95 % {e.GpuP95:0.00} ms; CPU je Bild Mitte {e.CpuMitte:0.00} ms; Dreiecke {e.Dreiecke}, Aufrufe {e.Aufrufe}");
}
