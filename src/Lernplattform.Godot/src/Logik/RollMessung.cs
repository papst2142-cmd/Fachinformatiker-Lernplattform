using System.Text.Json.Nodes;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.67.6 (Weisung EE-W8 A5, Nico am Lenovo: "Scrollen hakelt sehr"): Bildzeiten waehrend des Bildlaufs, wie die Lernteil-Bilder
/// der App. Ein Bild zaehlt zum Bildlauf, wenn sich die Lage des Bildlaufs seit dem letzten Bild geaendert hat oder die letzte
/// Aenderung hoechstens <see cref="NachlaufS"/> her ist (so zaehlen auch Bilder, in denen der Bildlauf haengen blieb). Gemessen wird
/// nur gelesen (eine Zahl je Bild), die Probe wird dadurch nicht langsamer.
/// </summary>
internal sealed class RollMessung
{
    /// <summary>So lange nach der letzten Bewegung zaehlen Bilder noch zum Bildlauf (Stillstand mitten im Bildlauf).</summary>
    public const double NachlaufS = 0.15;

    /// <summary>Hoechstens so viele Bilder (etwa 5 min Bildlauf bei 60 Bildern je Sekunde).</summary>
    public const int Hoechstens = 20000;

    private readonly List<double> _ms = [];
    private readonly List<double> _cpu = [];
    private readonly List<double> _gpu = [];
    private readonly List<int> _aufrufe = [];
    private int _lage = int.MinValue;
    private double _seitBewegung = double.MaxValue;
    private int _stillstand;
    private long _pxGesamt;
    private int _sprungMax;

    public int Bilder => _ms.Count;

    /// <summary>
    /// Einmal je Bild: <paramref name="lage"/> = ScrollVertical, <paramref name="delta"/> = Zeit seit dem letzten Bild (s); dazu,
    /// was Godot zum letzten Bild weiss: Zeichenaufrufe, Zeichenzeit im Hauptprozessor und auf dem Grafikchip (ms, 0 = unbekannt).
    /// So zeigt die Messzeile, ob ein langes Bild am Grafikchip, am Hauptprozessor oder an der Zahl der Aufrufe liegt.
    /// </summary>
    public void Bild(int lage, double delta, int aufrufe = 0, double cpuMs = 0, double gpuMs = 0)
    {
        if (_lage == int.MinValue)
        {
            _lage = lage;
            return;
        }
        var schritt = Math.Abs(lage - _lage);
        _lage = lage;
        if (schritt > 0)
        {
            _seitBewegung = 0;
        }
        else if (_seitBewegung < double.MaxValue)
        {
            _seitBewegung += delta;
        }
        if (_seitBewegung > NachlaufS || _ms.Count >= Hoechstens)
        {
            return;
        }
        _ms.Add(delta * 1000);
        _aufrufe.Add(aufrufe);
        _cpu.Add(cpuMs);
        _gpu.Add(gpuMs);
        _pxGesamt += schritt;
        _sprungMax = Math.Max(_sprungMax, schritt);
        if (schritt == 0)
        {
            _stillstand++;
        }
    }

    /// <summary>Werte in die Messzeile (nur wenn gerollt wurde).</summary>
    public void Eintragen(JsonObject zeile)
    {
        zeile["rollen_bilder"] = _ms.Count;
        if (_ms.Count == 0)
        {
            return;
        }
        var s = _ms.Order().ToArray();
        zeile["rollen_ms_mittel"] = Math.Round(s.Average(), 1);
        zeile["rollen_ms_median"] = Math.Round(s[s.Length / 2], 1);
        zeile["rollen_ms_p95"] = Math.Round(s[Math.Min(s.Length - 1, (int)Math.Ceiling(s.Length * 0.95) - 1)], 1);
        zeile["rollen_ms_max"] = Math.Round(s[^1], 1);
        zeile["rollen_ueber_25ms"] = s.Count(x => x > 25);
        zeile["rollen_ueber_50ms"] = s.Count(x => x > 50);
        zeile["rollen_stillstand"] = _stillstand;
        zeile["rollen_px"] = _pxGesamt;
        zeile["rollen_sprung_max_px"] = _sprungMax;
        zeile["rollen_aufrufe_mittel"] = Math.Round(_aufrufe.Average(), 1);
        zeile["rollen_aufrufe_max"] = _aufrufe.Max();
        zeile["rollen_cpu_ms_mittel"] = Math.Round(_cpu.Average(), 2);
        zeile["rollen_cpu_ms_max"] = Math.Round(_cpu.Max(), 2);
        zeile["rollen_gpu_ms_mittel"] = Math.Round(_gpu.Average(), 2);
        zeile["rollen_gpu_ms_max"] = Math.Round(_gpu.Max(), 2);
    }
}
