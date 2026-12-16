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

    /// <summary>Loch = Randschleife mit hoechstens so vielen Ecken und so grosser Ausdehnung (P12-873 Fund 1: Peasant-Hose
    /// Mann hinten Mitte 4 Ecken, 4,1 x 2,4 cm). Echte Oeffnungen (Bund, Saum, Aermel, Hals) haben 12 Ecken und mehr.</summary>
    public const int LochEcken = 8;
    public const float LochGroesse = 0.06f;

    /// <summary>
    /// Kleine Randschleifen (Loecher) einer Flaeche: Ecken nach Lage verschweisst (0,2 mm), Rand = Kante mit nur einem Dreieck.
    /// Jede Schleife in Fuellrichtung (Gegenrichtung der vorhandenen Randkanten), Ecken als Nummern der Flaeche.
    /// Steckt Haut in der Oeffnung (eine Ecke von <paramref name="haut"/> naeher an der Mitte als die halbe Ausdehnung, mindestens
    /// 1 cm; z. B. Finger in einem offenen Handschuh), ist es kein Loch: dort sieht man die Haut, nicht hindurch.
    /// </summary>
    public static List<int[]> Loecher(Vector3[] p, int[] idx, Vector3[]? haut = null, int maxEcken = LochEcken, float maxGroesse = LochGroesse)
    {
        var rep = new Dictionary<(long, long, long), int>();
        var w = new int[p.Length];
        for (var i = 0; i < p.Length; i++)
        {
            var key = ((long)Math.Round(p[i].X / 0.0002f), (long)Math.Round(p[i].Y / 0.0002f), (long)Math.Round(p[i].Z / 0.0002f));
            if (!rep.TryGetValue(key, out var r)) { r = i; rep[key] = i; }
            w[i] = r;
        }
        var kanten = new Dictionary<(int, int), int>();
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            for (var e = 0; e < 3; e++)
            {
                var a = w[idx[t + e]]; var b = w[idx[t + (e + 1) % 3]];
                if (a == b) { continue; }
                var k = (Math.Min(a, b), Math.Max(a, b));
                kanten[k] = kanten.GetValueOrDefault(k) + 1;
            }
        }
        // Fuellrichtung: zu jeder Randkante a->b (wie im Dreieck) laeuft die Fuellung b->a
        var nach = new Dictionary<int, int>();
        var doppelt = new HashSet<int>();
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            for (var e = 0; e < 3; e++)
            {
                var a = w[idx[t + e]]; var b = w[idx[t + (e + 1) % 3]];
                if (a == b || kanten[(Math.Min(a, b), Math.Max(a, b))] != 1) { continue; }
                if (!nach.TryAdd(b, a)) { doppelt.Add(b); }
            }
        }
        var r2 = new List<int[]>();
        var gesehen = new HashSet<int>();
        foreach (var s in nach.Keys.Order())
        {
            if (gesehen.Contains(s)) { continue; }
            var schleife = new List<int>();
            var v = s;
            while (gesehen.Add(v) && nach.TryGetValue(v, out var n) && schleife.Count <= maxEcken)
            {
                schleife.Add(v);
                v = n;
            }
            if (v != s || schleife.Count < 3 || schleife.Count > maxEcken || schleife.Any(doppelt.Contains)) { continue; }
            var box = new Aabb(p[schleife[0]], Vector3.Zero);
            foreach (var q in schleife) { box = box.Expand(p[q]); }
            var gross = box.Size[(int)box.GetLongestAxisIndex()];
            if (gross > maxGroesse) { continue; }
            var mitte = box.GetCenter();
            var rr = Math.Max(0.01f, gross / 2f);
            if (haut is not null && haut.Any(h => h.DistanceSquaredTo(mitte) < rr * rr)) { continue; }
            r2.Add([.. schleife]);
        }
        return r2;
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
