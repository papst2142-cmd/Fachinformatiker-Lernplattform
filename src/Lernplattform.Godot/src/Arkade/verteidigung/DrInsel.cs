using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Ein Punkt der Missionskarte; <paramref name="Mission"/> leer = kommt spaeter.</summary>
public sealed record DrPunkt(string Gebiet, int Nr, Vector3 Ort, string Mission);

/// <summary>Die Insel Aeterna als Missionskarte (Spielbild AEB-6 Nr. 4): neun Gebiete, 41 Missionen, ueber der gewaehlten schwebt der Drache.</summary>
public sealed partial class DrInsel : Node3D
{
    private static readonly Color Geschafft = new(1, 0.78f, 0.3f), Offen = new(0.35f, 1, 0.4f), Zu = new(0.42f, 0.4f, 0.4f);

    private readonly MultiMesh _scheiben;
    private readonly System.Collections.Generic.Dictionary<string, Mesh> _modelle = DrBild.Modelle();
    private DrDrache? _drache;

    public DrInsel(DrWerte werte, ArkadeGrafik grafik)
    {
        Name = "Insel";
        var d = DrBild.Lesen("weltkarte.json");
        Punkte = [.. d["punkte"].AsGodotArray().Select(v => v.AsGodotArray()).Select(p =>
        {
            var (gebiet, nr) = ((string)p[0], (int)p[1]);
            var kennung = gebiet == "prolog" ? gebiet : $"{gebiet}_{nr}";
            return new DrPunkt(gebiet, nr, new Vector3((float)p[2], (float)p[3], (float)p[4]), werte.Missionen.ContainsKey(kennung) ? kennung : "");
        })];
        Namen = d["namen"].AsGodotDictionary<string, float[]>().ToDictionary(n => n.Key, n => new Vector3(n.Value[0], n.Value[1], n.Value[2]));
        AddChild(DrBild.Netz(_modelle["weltkarte"], DrBild.Welt(2.2f), schatten: false));
        AddChild(DrBild.Schatten(_modelle["weltkarte_schatten"]));
        AddChild(DrBild.Netz(_modelle["weltkarte_boden"], DrBild.Bemalt("insel", ("bild", "insel.png"), ("stoffe", "stoffe.png")), schatten: true));
        var meer = DrBild.Netz(new PlaneMesh { Size = new Vector2(500, 400) }, DrBild.Bemalt("meer", ("wellen", "wellen.png"), ("kueste", "kueste.png")), schatten: false);
        meer.Position = new Vector3(0, -0.15f, 0);
        AddChild(meer);
        _scheiben = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new CylinderMesh { TopRadius = 0.72f, BottomRadius = 0.72f, Height = 0.16f, RadialSegments = 12, Rings = 1 },
            InstanceCount = Punkte.Count,
        };
        for (var i = 0; i < Punkte.Count; i++)
        {
            _scheiben.SetInstanceTransform(i, new Transform3D(Basis.Identity, Punkte[i].Ort));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = _scheiben, MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        DrBild.Himmel(this, d["licht"].AsGodotDictionary(), grafik, 130);
    }

    public IReadOnlyList<DrPunkt> Punkte { get; }

    /// <summary>Wo der Name eines Gebiets steht.</summary>
    public IReadOnlyDictionary<string, Vector3> Namen { get; }

    public void Zeigen(DrStand stand, DrPunkt gewaehlt, string drache, float dauer)
    {
        for (var i = 0; i < Punkte.Count; i++)
        {
            var p = Punkte[i];
            _scheiben.SetInstanceColor(i, p.Mission.Length == 0 || !stand.Frei(p.Mission) ? Zu : stand.Sterne(p.Mission) > 0 ? Geschafft : Offen);
        }
        if (_drache?.Name != drache)
        {
            _drache?.QueueFree();
            AddChild(_drache = new DrDrache(drache) { Name = drache });
        }
        _drache.Transform = new Transform3D(new Basis(Vector3.Up, 0.8f).Scaled(Vector3.One * 0.95f), gewaehlt.Ort + new Vector3(0, 2.6f, 0));
        _drache.Zeigen(1, false, dauer);
    }
}
