using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Fadenkreuz statt Mauszeiger fuer Spiele, die mit der Maus zielen. Das Spiel haengt es in seine Anzeige und setzt je Bild
/// <see cref="An"/>. Solange es an ist, ist der Zeiger unsichtbar und bleibt im Fenster; danach gilt wieder, was vorher galt.
/// </summary>
public sealed partial class ArkadeFadenkreuz : Control
{
    private Input.MouseModeEnum _vorher;

    public Color Farbe { get; set; } = new("2fe6d6");

    public ArkadeFadenkreuz()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Visible = false;
    }

    public bool An
    {
        get => Visible;
        set
        {
            if (value == Visible)
            {
                return;
            }
            Visible = value;
            if (value)
            {
                _vorher = Input.MouseMode;
                Input.MouseMode = Input.MouseModeEnum.ConfinedHidden;
            }
            else
            {
                Input.MouseMode = _vorher;
            }
        }
    }

    public override void _ExitTree() => An = false;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var m = Math.Max(0.8f, Math.Min(Size.X / 1280, Size.Y / 720));
        var o = GetLocalMousePosition();
        // erst dunkel und breiter, dann hell: auf jedem Hintergrund zu sehen
        foreach (var (farbe, breit) in new[] { (new Color(0, 0, 0, 0.7f), 5 * m), (Farbe, 2.2f * m) })
        {
            DrawArc(o, 13 * m, 0, Mathf.Tau, 32, farbe, breit, true);
            foreach (var r in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
            {
                DrawLine(o + (r * 9 * m), o + (r * 20 * m), farbe, breit, true);
            }
            DrawCircle(o, breit * 0.8f, farbe);
        }
    }
}
