using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Ein einzelnes Modell, gezeichnet wie eine <see cref="Schar"/> mit genau einem Stueck (Godot <see cref="MultiMesh"/>, Farbe Weiss, keine eigene Lage). Bild,
/// Dreiecke und Zeichenaufrufe sind dieselben wie bei <see cref="MeshInstance3D"/>. Der Grund ist Weisung ARK-147: nur fuer Scharen kann Godot das passende
/// Grafik-Programm vorbereiten, ohne schon etwas zu zeichnen (<see cref="Vorboten"/>), und alle Modelle eines Stoffs teilen sich so dasselbe Programm.
/// </summary>
public sealed partial class Einzeln : MultiMeshInstance3D
{
    public Einzeln(Mesh? netz, Material stoff)
    {
        MaterialOverride = stoff;
        Multimesh = ArkadeFesthalten.Halten(new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true });
        Mesh = netz;
    }

    /// <summary>Ohne Netz ist nichts zu sehen. Godot will zu jedem Stueck ein Netz, darum bekommt es sein Stueck erst mit dem ersten Netz.</summary>
    public Mesh? Mesh
    {
        get => Multimesh.VisibleInstanceCount == 0 ? null : Multimesh.Mesh;
        set
        {
            Multimesh.VisibleInstanceCount = value is null ? 0 : -1;
            if (value is null)
            {
                return;
            }
            Multimesh.Mesh = value;
            if (Multimesh.InstanceCount == 0)
            {
                Multimesh.InstanceCount = 1;
                Multimesh.SetInstanceTransform(0, Transform3D.Identity);
                Multimesh.SetInstanceColor(0, Colors.White);
            }
        }
    }
}
