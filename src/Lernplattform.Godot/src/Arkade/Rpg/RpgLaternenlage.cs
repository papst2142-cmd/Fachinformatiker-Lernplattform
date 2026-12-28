using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Haelt die Handlaterne vom Koerper weg: sie pendelt um die Stange in der Faust so weit zur Seite, wie noetig ist, damit sie nicht in Hose,
/// Stiefel oder Rock steckt. Wie dick die sind, misst sie beim Aufbauen an der Kleidung selbst (je Knochen in Abschnitten und Richtungen),
/// denn eine weite Hose braucht mehr Platz als eine enge.
/// </summary>
public sealed class RpgLaternenlage
{
    private const int Abschnitte = 10, Richtungen = 16;

    /// <summary>Halbe Breite der Laterne samt etwas Luft, und in welchen Tiefen unter der Stange ihr Koerper liegt (erzeuge_ruine.py, laterne).</summary>
    private const float Halb = 0.08f, Luft = 0.012f, Oben = 0.14f, Unten = 0.39f;

    /// <summary>Groesster Winkel, um den die Laterne ausweicht.</summary>
    private const float Weitester = 1.5f, Schritt = 0.05f;

    private sealed record Huelle(int Knochen, Vector3 Bis, Vector3 Quer, Vector3 Hoch, float[,] Dicke);

    /// <summary>Nur zum Pruefen (Gegenprobe): Laterne haengt gerade herunter, ohne auszuweichen.</summary>
    public static bool Aus { get; set; }

    private readonly Skeleton3D _skelett;
    private readonly List<Huelle> _huellen = [];
    private float _pendel;

    /// <summary>Wie weit sie gerade zur Seite ausweicht (Grad); nur zum Messen.</summary>
    public float Pendel => Mathf.RadToDeg(_pendel);

    public RpgLaternenlage(Skeleton3D sk)
    {
        _skelett = sk;
        var ecken = Ecken(sk).ToList();
        foreach (var (von, bis) in new[] { ("pelvis", "spine_01"), ("thigh_l", "calf_l"), ("calf_l", "foot_l"), ("thigh_r", "calf_r"), ("calf_r", "foot_r") })
        {
            var (k, ende) = (sk.FindBone(von), sk.FindBone(bis));
            if (k < 0 || ende < 0) { continue; }
            var b = sk.GetBoneRest(ende).Origin;
            var quer = b.Cross(MathF.Abs(b.Normalized().X) < 0.9f ? Vector3.Right : Vector3.Up).Normalized();
            var h = new Huelle(k, b, quer, b.Cross(quer).Normalized(), new float[Abschnitte, Richtungen]);
            foreach (var e in ecken.Where(e => e.Haupt == k))
            {
                var (a, r, weit) = Lage(h, e.ImKnochen);
                h.Dicke[a, r] = MathF.Max(h.Dicke[a, r], weit);
            }
            _huellen.Add(h);
        }
    }

    /// <summary>Abschnitt, Richtung und Abstand eines Punktes zur Knochenachse; ueber die Enden hinaus zaehlt der letzte Abschnitt.</summary>
    private static (int Abschnitt, int Richtung, float Weit) Lage(Huelle h, Vector3 p)
    {
        var t = Math.Clamp(p.Dot(h.Bis) / h.Bis.LengthSquared(), 0f, 0.999f);
        var ab = p - (h.Bis * t);
        var w = MathF.Atan2(ab.Dot(h.Hoch), ab.Dot(h.Quer)) / MathF.Tau;
        return ((int)(t * Abschnitte), (int)MathF.Floor((w + 1f) * Richtungen) % Richtungen, ab.Length());
    }

    /// <summary>Lage der Laterne unter der Stange. <paramref name="lage"/> = Skelett in der Figur.</summary>
    public Transform3D Haengen(Vector3 griff, Vector3 achse, Transform3D lage, float zeit, float wiegen)
    {
        // Buegel laengs in der Faust, die Laterne haengt darunter und pendelt nur um den Buegel
        var tief = (Vector3.Down - (achse * Vector3.Down.Dot(achse))).Normalized();
        var ruhe = new Basis(achse, -tief, achse.Cross(-tief));
        var knochen = _huellen.ConvertAll(h => (lage * _skelett.GetBoneGlobalPose(h.Knochen)).AffineInverse());
        float Frei(float winkel)
        {
            var hin = ruhe * new Basis(Vector3.Right, winkel) * Vector3.Down;
            var frei = float.MaxValue;
            for (var i = 0; i <= 5; i++)
            {
                var ort = griff + (hin * Mathf.Lerp(Oben, Unten, i / 5f));
                for (var k = 0; k < _huellen.Count; k++)
                {
                    var (a, r, weit) = Lage(_huellen[k], knochen[k] * ort);
                    var dick = 0f;
                    for (var x = Math.Max(0, a - 1); x <= Math.Min(Abschnitte - 1, a + 1); x++)
                    {
                        for (var y = -2; y <= 2; y++) { dick = MathF.Max(dick, _huellen[k].Dicke[x, (r + y + Richtungen) % Richtungen]); }
                    }
                    frei = MathF.Min(frei, weit - dick - Halb);
                }
            }
            return frei;
        }
        // der kleinste Winkel, bei dem sie frei haengt, sonst der mit dem meisten Platz
        var (ziel, platz) = (0f, Frei(0f));
        for (var i = 1; i * Schritt <= Weitester && platz < Luft; i++)
        {
            foreach (var w in new[] { i * Schritt, -i * Schritt }) { if (Frei(w) is var f && f > platz) { (ziel, platz) = (w, f); } }
        }
        // weich dorthin, aber nie so langsam, dass das Bein in sie hineinschwingt
        var neu = Mathf.Lerp(_pendel, ziel + (platz > Luft ? wiegen : 0f), 1f - MathF.Exp(-18f * zeit));
        for (var i = 0; i < 60 && Frei(neu) < MathF.Min(platz, Luft * 0.5f); i++) { neu = Mathf.MoveToward(neu, ziel, 0.05f); }
        _pendel = Aus ? 0f : neu;
        return new Transform3D(ruhe * new Basis(Vector3.Right, _pendel), griff);
    }

    /// <summary>Nur zum Pruefen: wie tief steckt der Koerper in der Laterne (Meter, 0 = gar nicht)? Rechnet mit den Ecken der Kleidung.</summary>
    public float Messen(Transform3D laterne, Transform3D lage)
    {
        _alle ??= [.. Ecken(_skelett).Where(e => !e.Arm)];
        var her = laterne.AffineInverse() * lage;
        var knochen = Enumerable.Range(0, _skelett.GetBoneCount()).Select(i => her * _skelett.GetBoneGlobalPose(i)).ToArray();
        var tief = 0f;
        foreach (var e in _alle)
        {
            var p = Vector3.Zero;
            foreach (var (k, ort, g) in e.Teile) { p += knochen[k] * ort * g; }
            if (p.Y > -Oben || p.Y < -Unten) { continue; }
            // Sechseck: Ecken bei 7,5 cm, Seiten bei 6,5 cm
            tief = MathF.Max(tief, MathF.Min(0.07f - new Vector2(p.X, p.Z).Length(), MathF.Min(-Oben - p.Y, p.Y + Unten)));
        }
        return tief;
    }

    private List<Ecke>? _alle;

    private sealed record Ecke(int Haupt, Vector3 ImKnochen, bool Arm, (int Knochen, Vector3 Ort, float Gewicht)[] Teile);

    private static IEnumerable<Ecke> Ecken(Skeleton3D sk)
    {
        var arm = Enumerable.Range(0, sk.GetBoneCount()).Select(i =>
        {
            for (var k = i; k >= 0; k = sk.GetBoneParent(k)) { if (sk.GetBoneName(k) is "clavicle_l" or "clavicle_r") { return true; } }
            return false;
        }).ToArray();
        foreach (var n in sk.GetChildren().OfType<MeshInstance3D>().Where(n => n.Skin is not null))
        {
            var (netz, haut) = (n.Mesh, n.Skin);
            var bind = Enumerable.Range(0, haut.GetBindCount()).Select(i => (Knochen: haut.GetBindName(i) is var name && !name.IsEmpty ? sk.FindBone(name) : haut.GetBindBone(i), Lage: haut.GetBindPose(i))).ToArray();
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
            {
                using var a = netz.SurfaceGetArrays(f);
                var (ecken, knochen, gewichte) = (RpgFelder.Lesen(a, Mesh.ArrayType.Vertex, v => v.AsVector3Array()), RpgFelder.Lesen(a, Mesh.ArrayType.Bones, v => v.AsInt32Array()), RpgFelder.Lesen(a, Mesh.ArrayType.Weights, v => v.AsFloat32Array()));
                var je = knochen.Length / ecken.Length;
                for (var i = 0; i < ecken.Length; i++)
                {
                    var teile = Enumerable.Range(i * je, je).Where(j => gewichte[j] > 0.001f).Select(j => (bind[knochen[j]].Knochen, bind[knochen[j]].Lage * ecken[i], gewichte[j])).ToArray();
                    if (teile.Length == 0) { continue; }
                    var haupt = teile.MaxBy(t => t.Item3);
                    yield return new Ecke(haupt.Item1, haupt.Item2, arm[haupt.Item1], teile);
                }
            }
        }
    }
}
