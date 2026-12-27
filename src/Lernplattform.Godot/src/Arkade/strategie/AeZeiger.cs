using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>Sichtbarer Zeiger des Controllers (Weisung ARK-86; in TP1 war er unsichtbar). Solange er da ist, ist der Mauszeiger aus.</summary>
public sealed partial class AeZeiger : Control
{
    private static readonly Vector2[] Pfeil = [new(0, 0), new(0, 27), new(6.5f, 21), new(11, 31), new(16, 28.5f), new(11.5f, 19), new(20, 18.5f)];

    public AeZeiger()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(22, 33);
        Visible = false;
    }

    public void Zeigen(bool an, Vector2 ort)
    {
        Position = ort;
        if (an != Visible)
        {
            Visible = an;
            Input.MouseMode = an ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        }
    }

    public override void _Draw()
    {
        DrawColoredPolygon(Pfeil, new Color(1, 0.86f, 0.45f));
        DrawPolyline([.. Pfeil, Pfeil[0]], new Color(0.08f, 0.06f, 0.03f), 2, true);
    }

    public override void _ExitTree()
    {
        if (Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }
}
