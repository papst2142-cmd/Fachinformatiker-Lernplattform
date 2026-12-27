using System.Diagnostics;
using Godot;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Patch 2 Teil 1, Weisung GU-45av Frage 2 (folgt GU-45ak: Systeme fuer Werkzeug UND Spiel): die Godot-Monitore auch im Werkzeug,
/// ueber dieselbe Lesestelle wie das Spiel (<see cref="Monitore"/>). Gelesen beim Start, dann hoechstens alle 10 s, nie je Bild;
/// beim Ende der 3D-Ansicht (jede Probe endet mit Quit) stehen im Protokoll die Zeile "MONITORE ..." (Anfang -> Ende) und der Verlauf.
/// <c>werkzeug_messpunkte.sh</c> zeigt sie. Nur Angabe: keine Grenze, aendert gruen/rot nicht.
/// </summary>
public partial class Ansicht
{
    private readonly MonitorVerlauf _monitore = new();
    private readonly Stopwatch _monitorUhr = Stopwatch.StartNew();
    private double _monitorZuletztS = double.NegativeInfinity;

    /// <summary>Am Anfang jedes Bildes: nur eine Zeitabfrage, gelesen wird hoechstens alle 10 s.</summary>
    private void MonitoreSchritt()
    {
        var jetzt = _monitorUhr.Elapsed.TotalSeconds;
        if (jetzt - _monitorZuletztS >= 10)
        {
            _monitorZuletztS = jetzt;
            _monitore.Aufnehmen(jetzt, Monitore.Lesen());
        }
    }

    public override void _ExitTree()
    {
        _monitore.Aufnehmen(_monitorUhr.Elapsed.TotalSeconds, Monitore.Lesen());
        if (_monitore.StartTestZeile() is { } zeile)
        {
            GD.Print(zeile);
        }
        foreach (var z in _monitore.Zeilen())
        {
            GD.Print(z);
        }
    }
}
