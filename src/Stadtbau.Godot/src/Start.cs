using Godot;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Erste Szene. Mit <c>--fenster</c> kommt das ganze Werkzeug (<see cref="Flaeche.Fenster"/>), sonst die 3D-Ansicht allein, wie sie
/// das bisherige Fenster und die Proben starten.
/// </summary>
public sealed partial class Start : Node
{
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        AddChild(args.Contains("--fenster") ? new Flaeche.Fenster(args) : GD.Load<PackedScene>("res://Ansicht.tscn").Instantiate());
    }
}
