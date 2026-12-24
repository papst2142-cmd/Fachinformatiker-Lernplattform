using System;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Linke Hand fest um den Buegel der Laterne. Die Bewegungen halten die Hand nur locker gekruemmt (beim Schuss offen), deshalb setzt
/// diese Klasse die Finger selbst: aus der gestreckten Ruhelage um die Achse der Fingerknoechel eingerollt, der Daumen darueber.
/// Rechnung im Raum des Handknochens: +y zu den Fingern, +z zum Zeigefinger, +x aus der Handflaeche heraus.
/// </summary>
public sealed class RpgFaust
{
    public static readonly string[] Finger = ["index", "middle", "ring", "pinky"];

    /// <summary>Mitte der Stange von der Mitte der Knoechel aus: 21 mm aus der Handflaeche heraus, 14 mm zum Handgelenk hin.</summary>
    private const float Heraus = 0.021f, Zurueck = 0.014f;

    /// <summary>Stange im Raum der Hand: in der Hoehle zwischen Handflaeche und Fingern, laengs der Knoechelreihe.</summary>
    private readonly Vector3 _stange, _achse;

    private static readonly float[] Rollen = [1.31f, 1.48f, 0.87f];

    private readonly int _hand;
    private readonly (int Knochen, Quaternion Drehung)[] _haltung;

    public RpgFaust(Skeleton3D sk)
    {
        _hand = sk.FindBone("hand_l");
        Vector3 Knoechel(string f) => sk.GetBoneRest(sk.FindBone(f + "_01_l")).Origin;
        _achse = Knoechel("index") - Knoechel("pinky");
        _achse = (_achse with { X = 0 }).Normalized();
        var zurueck = Vector3.Right.Cross(_achse).Normalized();
        if (zurueck.Y > 0) { zurueck = -zurueck; }
        _stange = ((Knoechel("index") + Knoechel("pinky")) / 2f) + (Vector3.Right * Heraus) + (zurueck * Zurueck);
        var h = new System.Collections.Generic.List<(int, Quaternion)>();
        foreach (var f in Finger)
        {
            var eltern = Quaternion.Identity;
            for (var i = 0; i < 3; i++)
            {
                var k = sk.FindBone($"{f}_0{i + 1}_l");
                var ruhe = sk.GetBoneRest(k).Basis.GetRotationQuaternion();
                // Achse der Knoechel, ausgedrueckt im Elternknochen des Glieds
                var achse = eltern.Inverse() * -_achse;
                h.Add((k, (new Quaternion(achse, Rollen[i]) * ruhe).Normalized()));
                eltern = (eltern * ruhe).Normalized();
            }
        }
        Vector3[] daumen = [new(0.047f, 0.062f, 0.043f), new(0.070f, 0.102f, 0.036f), new(0.067f, 0.112f, -0.004f)];
        var lage = Transform3D.Identity;
        for (var i = 0; i < 3; i++)
        {
            var k = sk.FindBone($"thumb_0{i + 1}_l");
            lage *= sk.GetBoneRest(k);
            var kind = sk.GetBoneChildren(k);
            var jetzt = (lage.Basis * (kind.Length > 0 ? sk.GetBoneRest(kind[0]).Origin : Vector3.Up)).Normalized();
            var dreh = new Quaternion(jetzt, (daumen[i] - lage.Origin).Normalized());
            var vorher = lage.Basis.GetRotationQuaternion();
            var ruhe = sk.GetBoneRest(k).Basis.GetRotationQuaternion();
            h.Add((k, (ruhe * vorher.Inverse() * dreh * vorher).Normalized()));
            lage.Basis = new Basis(dreh) * lage.Basis;
        }
        _haltung = [.. h];
    }

    /// <summary>Faust schliessen und das Handgelenk so drehen, dass die Stange waagerecht liegt. Rueckgabe: Mitte und Richtung der Stange im Raum des Skeletts.</summary>
    public (Vector3 Mitte, Vector3 Achse) Schliessen(Skeleton3D sk)
    {
        if (Offen) { return Stangenlage(sk); }
        var hand = sk.GetBoneGlobalPose(_hand);
        var hoch = (sk.GlobalBasis.Inverse() * Vector3.Up).Normalized();
        var achse = (hand.Basis * _achse).Normalized();
        var flach = achse - (hoch * achse.Dot(hoch));
        if (flach.Length() > 0.05f)
        {
            var dreh = new Quaternion(achse, flach.Normalized());
            var winkel = MathF.Min(dreh.GetAngle(), 1.05f);
            if (winkel > 0.001f)
            {
                var eltern = sk.GetBoneGlobalPose(sk.GetBoneParent(_hand)).Basis.GetRotationQuaternion();
                sk.SetBonePoseRotation(_hand, (eltern.Inverse() * new Quaternion(dreh.GetAxis().Normalized(), winkel) * hand.Basis.GetRotationQuaternion()).Normalized());
            }
        }
        foreach (var (k, d) in _haltung) { sk.SetBonePoseRotation(k, d); }
        return Stangenlage(sk);
    }

    private (Vector3, Vector3) Stangenlage(Skeleton3D sk)
    {
        var hand = sk.GetBoneGlobalPose(_hand);
        return (hand * _stange, (hand.Basis * _achse).Normalized());
    }

    /// <summary>Gegenprobe zur Messung: Finger so lassen, wie die Bewegung sie haelt.</summary>
    public bool Offen { get; set; }

    /// <summary>
    /// Wie fest sitzt die Stange (Mitte und Richtung im Raum des Skeletts)? Abstand ihrer Mitte zur Handflaeche in Metern, kleinster Winkel,
    /// den ein Finger um sie herumreicht (Grad), groesster Abstand eines Fingers zu ihr und Neigung zur Achse der Faust (Grad).
    /// </summary>
    public (float Handflaeche, float Umschlossen, float Finger, float Schief) Messen(Skeleton3D sk, Vector3 mitte, Vector3 achse)
    {
        var hand = sk.GetBoneGlobalPose(_hand).AffineInverse();
        var (m, a) = (hand * mitte, (hand.Basis * achse).Normalized());
        // Blick laengs der Stange: jeder Finger laeuft als Linienzug um den Nullpunkt
        var (e1, e2) = (Vector3.Right.Cross(a).Normalized(), Vector3.Zero);
        e2 = a.Cross(e1).Normalized();
        var (um, weit) = (360f, 0f);
        foreach (var f in Finger)
        {
            var p = new Vector2[4];
            for (var i = 0; i < 4; i++)
            {
                var g = hand * sk.GetBoneGlobalPose(sk.FindBone($"{f}_0{Math.Min(i + 1, 3)}_l"));
                var o = (i < 3 ? g.Origin : g * new Vector3(0, 0.028f, 0)) - m;
                p[i] = new Vector2(o.Dot(e1), o.Dot(e2));
            }
            var (winkel, nah) = (0f, float.MaxValue);
            for (var i = 0; i < 3; i++)
            {
                winkel += Mathf.RadToDeg(p[i].AngleTo(p[i + 1]));
                nah = MathF.Min(nah, Geometry2D.GetClosestPointToSegment(Vector2.Zero, p[i], p[i + 1]).Length());
            }
            (um, weit) = (MathF.Min(um, MathF.Abs(winkel)), MathF.Max(weit, nah));
        }
        return (m.X, um, weit, Mathf.RadToDeg(MathF.Acos(Math.Clamp(MathF.Abs(a.Dot(_achse)), 0f, 1f))));
    }
}
