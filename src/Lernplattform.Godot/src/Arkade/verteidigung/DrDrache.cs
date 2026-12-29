using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Der Kommandant als bewegte Figur aus Blender (<c>drache_aris.glb</c>, gebaut von <c>werkzeuge/arkade/aeterna_b/drache.py</c>). Godots AnimationTree
/// mischt die vier Bewegungen: sitzen und in der Luft, dort schweben und fliegen, dazu fauchen (nur Hals, Kopf und Kiefer).
/// </summary>
public sealed partial class DrDrache : Node3D
{
    private const float FauchenDauer = 0.45f;

    private readonly AnimationTree _baum;
    private readonly Skeleton3D _skelett;
    private readonly Transform3D _zuMir = Transform3D.Identity;   // vom Skelett zu dieser Figur
    private readonly int _kiefer;
    private float _fauchen;
    private float _tempo;

    public DrDrache(string drache)
    {
        var figur = GD.Load<PackedScene>($"{DrBild.Ordner}drache_{drache}.glb").Instantiate<Node3D>();
        AddChild(figur);
        figur.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>().Single().MaterialOverride = DrBild.Shader("drache");
        _skelett = figur.FindChildren("*", nameof(Skeleton3D), owned: false).Cast<Skeleton3D>().Single();
        _kiefer = _skelett.FindBone("kiefer");
        for (Node3D n = _skelett; n != this; n = n.GetParent<Node3D>())
        {
            _zuMir = n.Transform * _zuMir;
        }
        var spieler = figur.FindChildren("*", nameof(AnimationPlayer), owned: false).Cast<AnimationPlayer>().Single();
        AddChild(_baum = new AnimationTree
        {
            TreeRoot = Mischung(spieler),
            AnimPlayer = new NodePath("../" + GetPathTo(spieler)),
            CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual,
            Active = true,
        });
    }

    /// <summary>Von hier kommt der Atem, in der Lage dieser Figur.</summary>
    public Vector3 Maul => _zuMir * _skelett.GetBoneGlobalPose(_kiefer).Origin;

    public void Fauchen() => _fauchen = FauchenDauer;

    /// <summary><paramref name="luft"/> 0 = sitzt, 1 = in der Luft; <paramref name="vor"/> 0 = steht in der Luft, 1 = fliegt voran; <paramref name="dauer"/> = Spielsekunden seit dem letzten Bild.</summary>
    public void Zeigen(float luft, bool vor, float dauer)
    {
        _fauchen = Math.Max(0, _fauchen - dauer);
        _tempo = Mathf.MoveToward(_tempo, vor ? 1 : 0, dauer * 4);
        _baum.Set("parameters/luft/blend_amount", Mathf.SmoothStep(0, 1, luft));
        _baum.Set("parameters/vor/blend_amount", Mathf.SmoothStep(0, 1, _tempo));
        _baum.Set("parameters/fauchen/blend_amount", Mathf.Sin(Mathf.Pi * Mathf.Sqrt(_fauchen / FauchenDauer)));
        _baum.Advance(dauer);
    }

    private static AnimationNodeBlendTree Mischung(AnimationPlayer spieler)
    {
        var b = new AnimationNodeBlendTree();
        foreach (var name in new[] { "sitzen", "schweben", "fliegen", "fauchen" })
        {
            b.AddNode("nur_" + name, ArkadeFesthalten.Halten(new AnimationNodeAnimation { Animation = name }));
        }
        // im Gleichtakt, damit die Fluegel beim Wechsel zwischen Schweben und Fliegen nicht gegeneinander schlagen
        b.AddNode("vor", ArkadeFesthalten.Halten(new AnimationNodeBlend2 { Sync = true }));
        b.AddNode("luft", ArkadeFesthalten.Halten(new AnimationNodeBlend2 { Sync = true }));
        var kopf = new AnimationNodeBlend2 { FilterEnabled = true };
        var a = spieler.GetAnimation("fauchen");
        for (var i = 0; i < a.GetTrackCount(); i++)
        {
            var spur = a.TrackGetPath(i);
            var knochen = spur.GetConcatenatedSubNames();
            kopf.SetFilterPath(spur, knochen.StartsWith("hals", StringComparison.Ordinal) || knochen is "kopf" or "kiefer");
        }
        b.AddNode("fauchen", ArkadeFesthalten.Halten(kopf));
        b.ConnectNode("vor", 0, "nur_schweben");
        b.ConnectNode("vor", 1, "nur_fliegen");
        b.ConnectNode("luft", 0, "nur_sitzen");
        b.ConnectNode("luft", 1, "vor");
        b.ConnectNode("fauchen", 0, "luft");
        b.ConnectNode("fauchen", 1, "nur_fauchen");
        b.ConnectNode("output", 0, "fauchen");
        return ArkadeFesthalten.Halten(b);
    }
}
