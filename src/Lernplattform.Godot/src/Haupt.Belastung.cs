using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 4 = a): die Anzeige „Belastung des Geräts“ in den Optionen der App kommt aus dem Godot-Spiel.
/// Gemessen wird mit derselben Engine-Klasse wie frueher im alten Spiel (<see cref="Belastung"/>): je Bild eine Addition (Bild,
/// Rechenzeit der Grafik auf dem Prozessor, GPU-Zeit aus der Zeitabfrage, die das Spiel ohnehin liest), je Sekunde einmal
/// Arbeitsspeicher und Prozessorzeit des eigenen Prozesses. Nur in der Stadt (drinnen und beim Laden nicht; eine Pause ueber 3 s
/// beginnt neu), nur im echten Spiel aus der App. Die Rueckgabe nennt die Werte des letzten Aufenthalts (<see cref="Belastung.Letzte"/>).
/// </summary>
public partial class Haupt
{
    private readonly Belastung _belastung = new();

    private void BelastungTakt(double jetztMs, double abstandMs, double cpuMs, double gpuMs)
    {
        if (_uebergabe is null || _messlauf || abstandMs <= 0 || _d is null || _kern?.Spiel is not { ImInnenraum: false } || !LadenFertig())
        {
            return;
        }
        _belastung.Bild(jetztMs / 1000.0, cpuMs);
        if (gpuMs > 0)
        {
            _belastung.GpuZeit(gpuMs);
        }
    }
}
