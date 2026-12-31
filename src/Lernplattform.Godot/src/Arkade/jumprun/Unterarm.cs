using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// ARK-151: beim Menschen dreht sich mit der Hand der ganze Unterarm (Elle und Speiche), das Handgelenk selbst dreht sich fast nicht. Das Skelett hat dafuer
/// keinen eigenen Knochen: drehte sich nur die Hand, schnuerte sich die Haut am Handgelenk zusammen wie ein Bonbonpapier. Darum nimmt der Unterarm den Anteil <see cref="Anteil"/>
/// der Drehung mit; laeuft nach der Armbeuge und vor der Hand.
/// </summary>
internal sealed partial class Unterarm : SkeletonModifier3D
{
    private const float Anteil = 0.6f;

    private readonly int _arm, _hand;
    private readonly Node3D? _ziel;
    private readonly bool _links;
    private readonly Quaternion _ruhe;

    public Unterarm()
    {
    }

    public Unterarm(Skeleton3D skelett, string seite, Node3D ziel)
    {
        (_arm, _hand, _ziel, _links) = (skelett.FindBone("lowerarm_" + seite), skelett.FindBone("hand_" + seite), ziel, seite == "l");
        _ruhe = skelett.GetBoneRest(_hand).Basis.GetRotationQuaternion();
    }

    /// <summary>Um so viel (Grad, gezaehlt wie <see cref="Figur.Handgelenk"/>) hat der Unterarm die Hand zuletzt mitgedreht.</summary>
    public float Mitgedreht { get; private set; }

    /// <summary>Gegenprobe: der Unterarm bleibt stehen, wie bis JR-46.</summary>
    public bool Aus { get; set; }

    /// <summary>
    /// 0 bis 1: so weit ist die Hand noch frei unterwegs zur Waffe. Dann dreht sie sich hoechstens so weit, wie ein Handgelenk mit Unterarm kann, und erst beim
    /// Zugreifen ganz auf ihren Griff; sonst schoss sie im ersten Bild des Hebens bis 8 Grad darueber hinaus.
    /// </summary>
    public float Frei { get; set; }

    private const float FreiVon = -150, FreiBis = 10;

    /// <summary>Drehung (Grad) der Hand gegen den Unterarm um dessen Laengsachse, von -270 bis 90, links gezaehlt; rechts gespiegelt.</summary>
    public static float Drehung(Quaternion ruhe, Quaternion arm, Quaternion hand, bool links)
    {
        var q = ruhe.Inverse() * (arm.Inverse() * hand);
        return Mathf.PosMod((Mathf.RadToDeg(2 * MathF.Atan2(q.Y, q.W)) * (links ? 1 : -1)) + 270, 360) - 270;
    }

    public override void _ProcessModificationWithDelta(double delta)
    {
        Mitgedreht = 0;
        if (Aus || _ziel is null || GetSkeleton() is not { } skelett)
        {
            return;
        }
        var arm = skelett.GetBoneGlobalPose(_arm).Basis.GetRotationQuaternion();
        var hand = (skelett.GlobalBasis.Orthonormalized().Inverse() * _ziel.GlobalBasis.Orthonormalized()).GetRotationQuaternion();
        if (Frei > 0)
        {
            var weit = Drehung(_ruhe, arm, hand, _links);
            var zuViel = (weit - Math.Clamp(weit, FreiVon, FreiBis)) * Frei * (_links ? -1 : 1);
            if (zuViel != 0)
            {
                hand = (new Quaternion(arm * Vector3.Up, Mathf.DegToRad(zuViel)) * hand).Normalized();
                _ziel.GlobalBasis = skelett.GlobalBasis.Orthonormalized() * new Basis(hand);
            }
        }
        Mitgedreht = Drehung(_ruhe, arm, hand, _links) * Anteil;
        skelett.SetBonePoseRotation(_arm, (skelett.GetBonePoseRotation(_arm) * new Quaternion(Vector3.Up, Mathf.DegToRad(Mitgedreht) * (_links ? 1 : -1))).Normalized());
    }
}
