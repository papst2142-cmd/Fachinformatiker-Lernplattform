using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Viele gleiche Modelle in einem Zeichenaufruf (Godot <see cref="MultiMesh"/>); jedes Bild neu gefuellt.</summary>
public sealed partial class Schar : MultiMeshInstance3D
{
    /// <summary>So viele Stuecke haben gerade Platz.</summary>
    private int _platz;
    private int _zahl;
    /// <summary>Gehoert diese Schar zu einer <see cref="Gemeinsam">gemeinsamen</see>, landen ihre Stuecke dort und sie selbst zeichnet nichts.</summary>
    private Schar? _gemeinsam;
    private int _nummer;

    public Schar(Mesh netz, Material stoff, int platz, bool mitForm = false)
    {
        _platz = platz;
        MaterialOverride = stoff;
        Multimesh = ArkadeFesthalten.Halten(new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = mitForm, Mesh = netz, InstanceCount = platz, VisibleInstanceCount = 0 });
        // die Stuecke wandern mit der Kamera: nie nach dem Kasten des ersten Bildes wegblenden
        CustomAabb = new Aabb(new Vector3(-1e5f, -100, -100), new Vector3(2e5f, 200, 200));
        Visible = false;
    }

    /// <summary>
    /// Mehrere kleine Modelle mit demselben Stoff in EINEM Zeichenaufruf: ein Netz enthaelt alle, UV2.x sagt je Ecke, zu welchem Modell sie gehoert, und das
    /// Stueck sagt mit INSTANCE_CUSTOM.x, welches es zeigt; der Stoff (Angabe <c>gemeinsam</c>) laesst die anderen verschwinden. Jedes Stueck rechnet die Ecken
    /// aller Modelle mit, darum nur fuer kleine Netze. Zurueck kommt je Modell eine Schar, die genauso gefuellt wird wie jede andere.
    /// </summary>
    public static Schar[] Gemeinsam(Mesh[] netze, ShaderMaterial stoff, int platz)
    {
        stoff.SetShaderParameter("gemeinsam", true);
        var alle = new SurfaceTool();
        alle.Begin(Mesh.PrimitiveType.Triangles);
        for (var n = 0; n < netze.Length; n++)
        {
            using var teil = new MeshDataTool();
            teil.CreateFromSurface((ArrayMesh)netze[n], 0);
            for (var f = 0; f < teil.GetFaceCount(); f++)
            {
                for (var e = 0; e < 3; e++)
                {
                    var ecke = teil.GetFaceVertex(f, e);
                    alle.SetNormal(teil.GetVertexNormal(ecke));
                    alle.SetColor(teil.GetVertexColor(ecke));
                    alle.SetUV(teil.GetVertexUV(ecke));
                    alle.SetUV2(new Vector2(n, 0));
                    alle.AddVertex(teil.GetVertex(ecke));
                }
            }
        }
        alle.Index();
        var sammel = new Schar(ArkadeFesthalten.Halten(alle.Commit()), stoff, platz, mitForm: true);
        return [sammel, .. netze.Select((netz, n) => new Schar(netz, stoff, 0) { _gemeinsam = sammel, _nummer = n })];
    }

    public void Leeren() => _zahl = 0;

    /// <summary><paramref name="form"/> kommt im Stoff als INSTANCE_CUSTOM an (nur mit <c>mitForm</c>).</summary>
    public void Dazu(Transform3D ort, Color farbe, Color form = default)
    {
        if (_gemeinsam is not null)
        {
            _gemeinsam.Dazu(ort, farbe, new Color(_nummer, 0, 0, 0));
            return;
        }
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
