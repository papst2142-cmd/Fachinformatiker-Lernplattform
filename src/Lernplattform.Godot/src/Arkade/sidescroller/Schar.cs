using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Viele gleiche Modelle in einem Zeichenaufruf (Godot <see cref="MultiMesh"/>); jedes Bild neu gefuellt.</summary>
public sealed partial class Schar : MultiMeshInstance3D
{
    private readonly int _hoechstens;
    private int _zahl;

    public Schar(Mesh netz, Material stoff, int hoechstens, bool mitForm = false)
    {
        _hoechstens = hoechstens;
        MaterialOverride = stoff;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = mitForm, Mesh = netz, InstanceCount = hoechstens, VisibleInstanceCount = 0 };
        // die Stuecke wandern mit der Kamera: nie nach dem Kasten des ersten Bildes wegblenden
        CustomAabb = new Aabb(new Vector3(-1e5f, -100, -100), new Vector3(2e5f, 200, 200));
        Visible = false;
    }

    public void Leeren() => _zahl = 0;

    /// <summary><paramref name="form"/> kommt im Stoff als INSTANCE_CUSTOM an (nur mit <c>mitForm</c>).</summary>
    public void Dazu(Transform3D ort, Color farbe, Color form = default)
    {
        if (_zahl < _hoechstens)
        {
            Multimesh.SetInstanceTransform(_zahl, ort);
            if (Multimesh.UseCustomData)
            {
                Multimesh.SetInstanceCustomData(_zahl, form);
            }
            Multimesh.SetInstanceColor(_zahl++, farbe);
        }
    }

    public void Fertig()
    {
        Multimesh.VisibleInstanceCount = _zahl;
        Visible = _zahl > 0;
    }
}
