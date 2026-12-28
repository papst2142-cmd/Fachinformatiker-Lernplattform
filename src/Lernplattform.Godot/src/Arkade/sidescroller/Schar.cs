using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Viele gleiche Modelle in einem Zeichenaufruf (Godot <see cref="MultiMesh"/>); jedes Bild neu gefuellt.</summary>
public sealed partial class Schar : MultiMeshInstance3D
{
    /// <summary>So viele Stuecke haben gerade Platz.</summary>
    private int _platz;
    private int _zahl;

    public Schar(Mesh netz, Material stoff, int platz, bool mitForm = false)
    {
        _platz = platz;
        MaterialOverride = stoff;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = mitForm, Mesh = netz, InstanceCount = platz, VisibleInstanceCount = 0 };
        // die Stuecke wandern mit der Kamera: nie nach dem Kasten des ersten Bildes wegblenden
        CustomAabb = new Aabb(new Vector3(-1e5f, -100, -100), new Vector3(2e5f, 200, 200));
        Visible = false;
    }

    public void Leeren() => _zahl = 0;

    /// <summary><paramref name="form"/> kommt im Stoff als INSTANCE_CUSTOM an (nur mit <c>mitForm</c>).</summary>
    public void Dazu(Transform3D ort, Color farbe, Color form = default)
    {
        if (_zahl == _platz)
        {
            Wachsen();
        }
        Multimesh.SetInstanceTransform(_zahl, ort);
        if (Multimesh.UseCustomData)
        {
            Multimesh.SetInstanceCustomData(_zahl, form);
        }
        Multimesh.SetInstanceColor(_zahl++, farbe);
    }

    /// <summary>
    /// Mehr Stuecke als gedacht (breites Bild, zwei Zuege Krabben zugleich): der Platz verdoppelt sich, die schon gesetzten Stuecke dieses Bilds bleiben. Ein
    /// Stueck wegzulassen hiesse, dass die Eisdecke im Bild aufhoert oder ein gefaehrliches Tier unsichtbar ist.
    /// </summary>
    private void Wachsen()
    {
        var bisher = Multimesh.Buffer;
        var jeStueck = bisher.Length / _platz;
        _platz *= 2;
        Multimesh.InstanceCount = _platz;
        var neu = new float[jeStueck * _platz];
        bisher.CopyTo(neu, 0);
        Multimesh.Buffer = neu;
    }

    public void Fertig()
    {
        Multimesh.VisibleInstanceCount = _zahl;
        Visible = _zahl > 0;
    }
}
