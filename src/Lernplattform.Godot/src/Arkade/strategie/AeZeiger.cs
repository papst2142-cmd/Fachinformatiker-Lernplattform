using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>Sichtbarer Zeiger des Controllers (Weisung ARK-86; in TP1 war er unsichtbar). Solange er da ist, ist der Mauszeiger aus.</summary>
public sealed partial class AeZeiger : Control
{
    private Texture2D? _bild;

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
        // aus dem gemeinsamen Bild der Oberflaeche (AeRahmen); die Spitze liegt im Feld bei (3, 3)
        _bild ??= GD.Load<Texture2D>("res://arkade/arkade_aeterna_a/grafik/oberflaeche.png");
        DrawTextureRectRegion(_bild, new Rect2(-3, -3, 64, 64), AeRahmen.Ausschnitt(AeRahmen.Feld.Zeiger));
    }

    public override void _ExitTree()
    {
        if (Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }
}
