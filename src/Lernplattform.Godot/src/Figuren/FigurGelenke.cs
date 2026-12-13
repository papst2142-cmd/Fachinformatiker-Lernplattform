// A 1.62.0 (Weisung P12-861 Schritt E2): Haltung einer Figur ohne AnimationTree. Die Bewegungen aus bewegungen.glb (UAL1,
// unveraendert) werden je Knochen abgetastet, zwei Haltungen lassen sich mischen (Gehen und Joggen, Uebergaenge), die Lagen der
// Knochen werden ohne Szenenbaum gerechnet (Fuss-Halt, Fusshoehe) und erst am Ende ins Skelett geschrieben.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

/// <summary>Die Bewegungen des Spiels aus <c>bewegungen.glb</c> (einmal geladen).</summary>
public static class FigurBewegungen
{
    private static Dictionary<string, Animation>? _alle;

    public static Animation Hole(string name)
    {
        if (_alle is null)
        {
            var n = GD.Load<PackedScene>($"res://{FigurTabelle.Ordner}/bewegungen.glb").Instantiate<Node3D>();
            var ap = n.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
            _alle = ap.GetAnimationList().ToDictionary(x => x.ToString(), x => ap.GetAnimation(x), StringComparer.Ordinal);
            n.Free();
        }
        return _alle.TryGetValue(name, out var a) ? a : throw new InvalidOperationException("Bewegung fehlt: " + name);
    }
}

/// <summary>Eine Haltung: Lage, Drehung und Groesse je Knochen (lokal zum Elternknochen).</summary>
public sealed class Haltung
{
    public readonly Vector3[] P;
    public readonly Quaternion[] R;
    public readonly Vector3[] S;

    public Haltung(int n)
    {
        P = new Vector3[n];
        R = new Quaternion[n];
        S = new Vector3[n];
    }

    public void Von(Haltung h)
    {
        Array.Copy(h.P, P, P.Length);
        Array.Copy(h.R, R, R.Length);
        Array.Copy(h.S, S, S.Length);
    }
}

public sealed class FigurGelenke
{
    private readonly Skeleton3D _sk;
    private readonly int[] _eltern;
    private readonly int[] _reihe;
    private readonly Transform3D[] _rest;
    private readonly Dictionary<Animation, (int Spur, int Knochen, Animation.TrackType Art)[]> _spuren = [];

    public FigurGelenke(Skeleton3D sk)
    {
        _sk = sk;
        Anzahl = sk.GetBoneCount();
        _eltern = new int[Anzahl];
        _rest = new Transform3D[Anzahl];
        for (var i = 0; i < Anzahl; i++)
        {
            _eltern[i] = sk.GetBoneParent(i);
            _rest[i] = sk.GetBoneRest(i);
        }
        // Eltern immer vor den Kindern rechnen
        var reihe = new List<int>();
        var fertig = new bool[Anzahl];
        void Rein(int i)
        {
            if (fertig[i]) { return; }
            if (_eltern[i] >= 0) { Rein(_eltern[i]); }
            fertig[i] = true;
            reihe.Add(i);
        }
        for (var i = 0; i < Anzahl; i++) { Rein(i); }
        _reihe = [.. reihe];
    }

    public int Anzahl { get; }

    public int Knochen(string name) => _sk.FindBone(name) is var b and >= 0 ? b : throw new InvalidOperationException("Knochen fehlt: " + name);

    public Haltung Neu() => new(Anzahl);

    /// <summary>Knochen <paramref name="i"/> in die Ruhelage des Skeletts setzen (P12-873: gerade Beine beim Liegen).</summary>
    public void Ruhe(Haltung h, int i)
    {
        var r = _sk.GetBoneRest(i);
        h.P[i] = r.Origin;
        h.R[i] = r.Basis.GetRotationQuaternion();
        h.S[i] = r.Basis.Scale;
    }

    private (int Spur, int Knochen, Animation.TrackType Art)[] Spuren(Animation a)
    {
        if (!_spuren.TryGetValue(a, out var s))
        {
            var l = new List<(int, int, Animation.TrackType)>();
            for (var i = 0; i < a.GetTrackCount(); i++)
            {
                var bn = FigurHaltung.Knochen(a.TrackGetPath(i).ToString());
                var b = _sk.FindBone(bn);
                var art = a.TrackGetType(i);
                // Wurzelspur der Datei nie auf die Figur (der Kern fuehrt sie), wie FigurHaltung.Setzen
                if (b < 0 || (art == Animation.TrackType.Position3D && bn == FigurTabelle.Wurzel)) { continue; }
                if (art is Animation.TrackType.Position3D or Animation.TrackType.Rotation3D or Animation.TrackType.Scale3D) { l.Add((i, b, art)); }
            }
            if (l.Count == 0) { throw new InvalidOperationException("Bewegung passt nicht zum Skelett: " + a.ResourceName); }
            s = [.. l];
            _spuren[a] = s;
        }
        return s;
    }

    /// <summary>Haltung der Bewegung <paramref name="a"/> zur Zeit <paramref name="t"/> (Schleife: Zeit im Umlauf).</summary>
    public void Abtasten(Animation a, double t, Haltung h)
    {
        for (var i = 0; i < Anzahl; i++)
        {
            h.P[i] = _rest[i].Origin;
            h.R[i] = _rest[i].Basis.GetRotationQuaternion();
            h.S[i] = _rest[i].Basis.Scale;
        }
        var zeit = Math.Clamp(t, 0, a.Length);
        foreach (var (spur, b, art) in Spuren(a))
        {
            switch (art)
            {
                case Animation.TrackType.Position3D: h.P[b] = a.PositionTrackInterpolate(spur, zeit); break;
                case Animation.TrackType.Rotation3D: h.R[b] = a.RotationTrackInterpolate(spur, zeit); break;
                default: h.S[b] = a.ScaleTrackInterpolate(spur, zeit); break;
            }
        }
    }

    /// <summary>Mischung: <paramref name="w"/> = 0 ist <paramref name="a"/>, 1 ist <paramref name="b"/>.</summary>
    public static void Mischen(Haltung a, Haltung b, float w, Haltung ziel)
    {
        if (w <= 0f) { ziel.Von(a); return; }
        if (w >= 1f) { ziel.Von(b); return; }
        for (var i = 0; i < ziel.P.Length; i++)
        {
            ziel.P[i] = a.P[i].Lerp(b.P[i], w);
            ziel.R[i] = a.R[i].Normalized().Slerp(b.R[i].Normalized(), w);
            ziel.S[i] = a.S[i].Lerp(b.S[i], w);
        }
    }

    public static Transform3D Lokal(Haltung h, int i) => new(new Basis(h.R[i].Normalized()).Scaled(h.S[i]), h.P[i]);

    /// <summary>Lagen aller Knochen im Raum des Skeletts.</summary>
    public void Global(Haltung h, Transform3D[] g)
    {
        foreach (var i in _reihe)
        {
            g[i] = _eltern[i] < 0 ? Lokal(h, i) : g[_eltern[i]] * Lokal(h, i);
        }
    }

    public int Eltern(int i) => _eltern[i];

    /// <summary>Haltung ins Skelett schreiben.</summary>
    public void Anwenden(Haltung h)
    {
        for (var i = 0; i < Anzahl; i++)
        {
            _sk.SetBonePosePosition(i, h.P[i]);
            _sk.SetBonePoseRotation(i, h.R[i].Normalized());
            _sk.SetBonePoseScale(i, h.S[i]);
        }
    }

    /// <summary>
    /// Zwei-Knochen-Fuss-Halt (Oberschenkel, Unterschenkel): Knoechel um <paramref name="verschub"/> (Skelettraum) versetzen, das
    /// Knie bleibt in seiner Ebene, der Fuss behaelt seine Drehung im Raum. <paramref name="g"/> muss zu <paramref name="h"/> passen.
    /// </summary>
    public void BeinHalt(Haltung h, Transform3D[] g, int oben, int knie, int fuss, Vector3 verschub)
    {
        var a = g[oben].Origin;
        var b = g[knie].Origin;
        var c = g[fuss].Origin;
        var ziel = c + verschub;
        var l1 = (b - a).Length();
        var l2 = (c - b).Length();
        var d = Math.Clamp((ziel - a).Length(), Math.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
        var n = (ziel - a).Normalized();
        var biege = (b - a) - (n * (b - a).Dot(n));
        if (biege.LengthSquared() < 1e-10f) { return; }
        biege = biege.Normalized();
        var cosA = Math.Clamp(((l1 * l1) + (d * d) - (l2 * l2)) / (2f * l1 * d), -1f, 1f);
        var sinA = MathF.Sqrt(1f - (cosA * cosA));
        var bNeu = a + (n * (l1 * cosA)) + (biege * (l1 * sinA));
        var cNeu = a + (n * d);
        var q1 = new Quaternion((b - a).Normalized(), (bNeu - a).Normalized());
        var obenG = new Basis(q1) * g[oben].Basis;
        var richtung2 = new Basis(q1) * (c - b);
        var q2 = new Quaternion(richtung2.Normalized(), (cNeu - bNeu).Normalized());
        var knieG = new Basis(q2) * new Basis(q1) * g[knie].Basis;
        var fussG = g[fuss].Basis;
        var elternG = _eltern[oben] >= 0 ? g[_eltern[oben]].Basis : Basis.Identity;
        h.R[oben] = (elternG.Inverse() * obenG).Orthonormalized().GetRotationQuaternion();
        h.R[knie] = (obenG.Inverse() * knieG).Orthonormalized().GetRotationQuaternion();
        h.R[fuss] = (knieG.Inverse() * fussG).Orthonormalized().GetRotationQuaternion();
    }
}
