// A 1.62.0 (Weisung P12-861, Schritt E1): Grundrechnungen an den Figurnetzen (Quaternius UBC, Outfits, CC0), uebernommen aus
// den abgenommenen Proben B2P-19..29 (Haut-Schnitt P12-852, Kopfbedeckung P12-855, Kapuzen-Frisur P12-858). Gebraucht vom
// Bau-Werkzeug (FigurBau), von der Pruefung (FigurPruefung) und spaeter von der Spielfigur.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

/// <summary>Eine Flaeche eines gehaeuteten Netzes mit Knochen-Zuordnung (Skin-Bindung -> Knochen des Skeletts).</summary>
public sealed class FigurHaut
{
    public Vector3[] V = [];
    public int[] Bo = [];
    public float[] We = [];
    public int St;
    public int[] Knochen = [];
    public Transform3D[] Bind = [];
    public int[] Idx = [];
    public int[] Punkte = [];
}

public static class FigurNetz
{
    /// <summary>Koerpergruppen nach dem staerksten Knochen einer Ecke (Vorsilbe des Knochennamens).</summary>
    public static readonly (string Gruppe, string[] Vorsilben)[] Gruppen =
    [
        ("hand", ["hand_", "thumb", "index", "middle", "ring", "pinky"]), ("unterarm", ["lowerarm"]), ("oberarm", ["upperarm"]),
        ("fuss", ["foot", "ball"]), ("wade", ["calf"]), ("oberschenkel", ["thigh"]), ("rumpf", ["spine", "pelvis", "clavicle"]),
    ];

    public static string Gruppe(string knochen)
    {
        var kl = knochen.ToLowerInvariant();
        foreach (var (g, vs) in Gruppen)
        {
            foreach (var v in vs)
            {
                if (kl.StartsWith(v, StringComparison.Ordinal)) { return g; }
            }
        }
        return "";
    }

    /// <summary>P12-855: Kopfbedeckung nach ganzen Namensteilen (nicht "Cape" als "cap").</summary>
    public static bool IstKopfbedeckung(string name)
    {
        var teile = name.ToLowerInvariant().Split('_', '-', ' ', '.');
        string[] worte = ["head", "hood", "hat", "cap", "helm", "helmet", "muetze", "hut", "kapuze"];
        return teile.Any(t => worte.Contains(t));
    }

    /// <summary>Koerpernetz der UBC-Datei (Name beginnt mit "SuperHero").</summary>
    public static bool IstKoerper(string name) => name.StartsWith("superhero", StringComparison.OrdinalIgnoreCase);

    public static string KnochenName(Skeleton3D sk, Skin skin, int bind)
    {
        var n = skin.GetBindName(bind).ToString();
        return n != "" ? n : sk.GetBoneName(skin.GetBindBone(bind));
    }

    public static List<FigurHaut> HautVon(Skeleton3D sk, Mesh mesh, Skin skin, string? nurKnochen)
    {
        var r = new List<FigurHaut>();
        for (var k = 0; k < mesh.GetSurfaceCount(); k++)
        {
            var ar = mesh.SurfaceGetArrays(k);
            var h = new FigurHaut
            {
                V = (Vector3[])ar[(int)Mesh.ArrayType.Vertex], Bo = (int[])ar[(int)Mesh.ArrayType.Bones],
                We = (float[])ar[(int)Mesh.ArrayType.Weights], Idx = (int[])ar[(int)Mesh.ArrayType.Index],
            };
            h.St = h.Bo.Length / h.V.Length;
            h.Knochen = new int[skin.GetBindCount()];
            h.Bind = new Transform3D[skin.GetBindCount()];
            for (var i = 0; i < h.Knochen.Length; i++)
            {
                var bn = skin.GetBindName(i).ToString();
                h.Knochen[i] = bn == "" ? skin.GetBindBone(i) : sk.FindBone(bn);
                h.Bind[i] = skin.GetBindPose(i);
            }
            var pk = new SortedSet<int>(h.Idx);
            if (nurKnochen is not null)
            {
                pk.RemoveWhere(v => sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + Staerkster(h, v)]]) != nurKnochen);
            }
            h.Punkte = [.. pk];
            r.Add(h);
        }
        return r;
    }

    public static List<FigurHaut> HautVon(Skeleton3D sk, MeshInstance3D m, string? nurKnochen) => HautVon(sk, m.Mesh, m.Skin, nurKnochen);

    public static int Staerkster(FigurHaut h, int v)
    {
        var best = 0;
        for (var q = 1; q < h.St; q++)
        {
            if (h.We[(v * h.St) + q] > h.We[(v * h.St) + best]) { best = q; }
        }
        return best;
    }

    /// <summary>Ecken in der aktuellen Haltung (Skelettraum), lineare Haeutung wie der Shader.</summary>
    public static Vector3[] Gehaeutet(Skeleton3D sk, FigurHaut h, Func<int, Transform3D>? pose = null)
    {
        var t = new Transform3D[h.Knochen.Length];
        for (var i = 0; i < t.Length; i++) { t[i] = (pose?.Invoke(h.Knochen[i]) ?? sk.GetBoneGlobalPose(h.Knochen[i])) * h.Bind[i]; }
        var o = new Vector3[h.V.Length];
        foreach (var v in h.Punkte)
        {
            var p = Vector3.Zero;
            var sw = 0f;
            for (var q = 0; q < h.St; q++)
            {
                var w = h.We[(v * h.St) + q];
                if (w <= 0f) { continue; }
                p += w * (t[h.Bo[(v * h.St) + q]] * h.V[v]);
                sw += w;
            }
            o[v] = sw > 0f ? p / sw : h.V[v];
        }
        return o;
    }

    public static Transform3D Blend(Transform3D[] t, FigurHaut h, int v)
    {
        var tb = new Basis();
        var to = Vector3.Zero;
        var sw = 0f;
        for (var j = 0; j < h.St; j++)
        {
            var w = h.We[(v * h.St) + j];
            if (w <= 0f) { continue; }
            var tt = t[h.Bo[(v * h.St) + j]];
            tb = new Basis(tb.X + (tt.Basis.X * w), tb.Y + (tt.Basis.Y * w), tb.Z + (tt.Basis.Z * w));
            to += tt.Origin * w;
            sw += w;
        }
        return new Transform3D(new Basis(tb.X / sw, tb.Y / sw, tb.Z / sw), to / sw);
    }

    /// <summary>Format der Flaeche (Zusatzkanaele CUSTOM0-3 mitgeben, sonst liest der Shader falsche Werte; Lehre P12-836).</summary>
    public static Mesh.ArrayFormat Format(Mesh mesh, int k, int st)
    {
        var alt = mesh is ArrayMesh am ? (long)am.SurfaceGetFormat(k) : 0L;
        return (Mesh.ArrayFormat)(alt & (0xFFFL << 13)) | (st == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0);
    }

    /// <summary>
    /// Flaechen-Daten auf die Ecken verkleinern, die <paramref name="idx"/> noch braucht (nach Haut-Schnitt und Fernfassung bleiben
    /// sonst alle Ecken in der Datei). Reihenfolge der Ecken bleibt.
    /// </summary>
    public static void Kompakt(Godot.Collections.Array ar, int[] idx)
    {
        var nv = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
        var neuNr = new int[nv];
        Array.Fill(neuNr, -1);
        var alt = new List<int>();
        foreach (var i in idx.Distinct().Order()) { neuNr[i] = alt.Count; alt.Add(i); }
        T[] Waehle<T>(T[] a)
        {
            var st = a.Length / nv;
            var r = new T[alt.Count * st];
            for (var j = 0; j < alt.Count; j++) { Array.Copy(a, alt[j] * st, r, j * st, st); }
            return r;
        }
        for (var k = 0; k < (int)Mesh.ArrayType.Max; k++)
        {
            if (k == (int)Mesh.ArrayType.Index || ar[k].VariantType == Variant.Type.Nil) { continue; }
            ar[k] = ar[k].VariantType switch
            {
                Variant.Type.PackedVector3Array => Waehle((Vector3[])ar[k]),
                Variant.Type.PackedVector2Array => Waehle((Vector2[])ar[k]),
                Variant.Type.PackedColorArray => Waehle((Color[])ar[k]),
                Variant.Type.PackedFloat32Array => Waehle((float[])ar[k]),
                Variant.Type.PackedInt32Array => Waehle((int[])ar[k]),
                Variant.Type.PackedByteArray => Waehle((byte[])ar[k]),
                _ => throw new InvalidOperationException($"Flaechen-Daten {k}: {ar[k].VariantType}"),
            };
        }
        ar[(int)Mesh.ArrayType.Index] = idx.Select(i => neuNr[i]).ToArray();
    }

    public static int Dreiecke(Mesh m)
    {
        var n = 0;
        for (var k = 0; k < m.GetSurfaceCount(); k++) { n += ((int[])m.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index]).Length / 3; }
        return n;
    }
}

/// <summary>
/// Faecher um die Kapuzenmitte (Kopf-Knochenraum): je Richtung (5 Grad) innerster und aeusserster Radius der Kopfbedeckung.
/// </summary>
public sealed class FigurFaecher
{
    public const int DT = 36, DP = 72;
    public readonly float[] RMax = new float[DT * DP];
    public readonly float[] RMin = Enumerable.Repeat(1e9f, DT * DP).ToArray();
    public readonly bool[] Bed = new bool[DT * DP];
    public readonly Vector3 Mitte;
    public readonly Transform3D Inv;

    public static Vector3 MitteVon(Skeleton3D sk, int kopf, List<FigurHaut> haube, Func<int, Transform3D>? pose = null)
    {
        var hi = (pose?.Invoke(kopf) ?? sk.GetBoneGlobalPose(kopf)).AffineInverse();
        var lo = new Vector3(1e9f, 1e9f, 1e9f);
        var hoch = -lo;
        foreach (var h in haube)
        {
            var g = FigurNetz.Gehaeutet(sk, h, pose);
            foreach (var v in h.Punkte)
            {
                var q = hi * g[v];
                lo = lo.Min(q);
                hoch = hoch.Max(q);
            }
        }
        return (lo + hoch) / 2f;
    }

    public FigurFaecher(Skeleton3D sk, int kopf, List<FigurHaut> haube, Vector3 mitte, Func<int, Transform3D>? pose = null)
    {
        Mitte = mitte;
        Inv = (pose?.Invoke(kopf) ?? sk.GetBoneGlobalPose(kopf)).AffineInverse();
        foreach (var h in haube)
        {
            var g = FigurNetz.Gehaeutet(sk, h, pose);
            for (var t = 0; t < h.Idx.Length; t += 3)
            {
                var a = (Inv * g[h.Idx[t]]) - Mitte;
                var b = (Inv * g[h.Idx[t + 1]]) - Mitte;
                var c = (Inv * g[h.Idx[t + 2]]) - Mitte;
                const int N = 6;
                for (var i = 0; i <= N; i++)
                {
                    for (var j = 0; j <= N - i; j++)
                    {
                        var f = FachLokal(((a * i) + (b * j) + (c * (N - i - j))) / N, out var r);
                        Bed[f] = true;
                        if (r > RMax[f]) { RMax[f] = r; }
                        if (r < RMin[f]) { RMin[f] = r; }
                    }
                }
            }
        }
    }

    public static int FachLokal(Vector3 q, out float r)
    {
        r = q.Length();
        var n = q / Mathf.Max(r, 1e-6f);
        var th = Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f));
        var ph = Mathf.Atan2(n.Z, n.X) + Mathf.Pi;
        return (Math.Min(DT - 1, (int)(th / Mathf.Pi * DT)) * DP) + Math.Min(DP - 1, (int)(ph / Mathf.Tau * DP));
    }

    /// <summary>Ueberstand (m) eines Punkts (Skelettraum) ueber die Kopfbedeckung; NaN, wenn die Richtung nicht rundum bedeckt ist.</summary>
    public float Ueber(Vector3 p)
    {
        var f = FachLokal((Inv * p) - Mitte, out var r);
        var a = f / DP;
        var b = f % DP;
        for (var da = -1; da <= 1; da++)
        {
            for (var db = -1; db <= 1; db++)
            {
                var aa = a + da;
                if (aa < 0 || aa >= DT) { return float.NaN; }
                if (!Bed[(aa * DP) + ((((b + db) % DP) + DP) % DP)]) { return float.NaN; }
            }
        }
        return r - RMax[f];
    }
}
