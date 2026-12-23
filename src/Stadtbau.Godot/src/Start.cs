using Godot;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Erste Szene. Ohne Angaben oder mit <c>--fenster</c> kommt das ganze Werkzeug (<see cref="Flaeche.Fenster"/>), sonst die 3D-Ansicht
/// allein, wie sie die Proben starten.
/// </summary>
public sealed partial class Start : Node
{
    public override void _Ready()
    {
        var args = Oberflaechenprobe.ProbeArgumente.Lesen();   // EE-W1: Android-Emulator liest die Probe-Schalter aus ee_args
        if (args.Contains(Oberflaechenprobe.Probe.Schalter))
        {
            // Weisung EE-W1: gemeinsame Oberflaechen-Probe (eigener Baukasten gegen echte Godot-Controls), das Werkzeug bleibt unveraendert
            AddChild(new Oberflaechenprobe.Probe(args));
            return;
        }
        AddChild(args.Length == 0 || args.Contains("--fenster") ? new Flaeche.Fenster(args) : GD.Load<PackedScene>("res://Ansicht.tscn").Instantiate());
    }
}
