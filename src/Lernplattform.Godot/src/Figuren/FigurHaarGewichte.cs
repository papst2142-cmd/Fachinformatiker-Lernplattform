// A 1.68.0 (Nico 18.12.2026 19:26 MEZ, Bild "haare_hinterkopf_rennen": heller Fleck im Haar am Hinterkopf beim Rennen, Frau kurz):
// Ursache: die Frisur haengt nur am Kopfknochen (Gewicht Head 1,0), die Kopfhaut darunter am Hinterkopf und Nacken aber zu 10-13 %
// am Hals (Head 0,9 / neck_01 0,1). In Ruhe liegt das Haar 0,1-1 mm ueber der Haut; neigt sich der Kopf gegen den Hals (Rennen,
// Stehen), wandert die Haut anders als das Haar und sticht bis 3,4 mm durch (gemessen von hinten: 14 000 Bildpunkte Haut vor
// dem Haar). Fix (Uebernehmen): jede Haar-Ecke, die nah an der Kopfhaut liegt (Ruhelage), bekommt die Gewichte der Haut darunter
// (Mittel der naechsten Haut-Ecken nach Abstand), voll bis Voll, keine ab Null Abstand. Nur Haut am Kopf (Head-Gewicht ab
// KopfAb) gibt Gewichte ab, darum bleiben lange Straehnen auf Schulter und Ruecken wie bisher. Gleiche Gewichte = gleiche
// Verformung: der Abstand aus der Ruhe bleibt in jeder Haltung.
// Pruefung (Messen, Zeile "haar-haut" im Baubericht): in jeder Bewegung des Spiels (FigurTabelle.Bewegungen, 30 Bilder je s)
// liegt keine Kopfhaut-Ecke unter anliegendem Haar (Haar-Dreieck ganz hoechstens Voll von der Kopfhaut) mehr als Durch vor dem Haar (Abstand entlang der Hautnormale zum Haar-Dreieck darueber).
// Gegenprobe: dieselbe Messung mit den Gewichten der Quelle (nur Kopfknochen) muss rot sein. Schalter B2VHAARGEW=aus = alt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHaarGewichte
{
    /// <summary>Abstand Haar-Ecke zur Kopfhaut (m): Haut-Gewichte voll bis Voll, keine ab Null.</summary>
    public const float Voll = 0.006f, Null = 0.015f;

    /// <summary>Nur Haut-Ecken mit mindestens diesem Gewicht am Kopfknochen geben ihre Gewichte ab.</summary>
    public const float KopfAb = 0.5f;

    /// <summary>Pruefung nur an der Kopfhaut: Haut-Ecken mit mindestens diesem Gewicht am Kopfknochen (Nacken unter dem Haar 0,87-0,9).</summary>
    public const float PruefKopfAb = 0.8f;

    /// <summary>Naechste Haut-Ecken je Haar-Ecke.</summary>
    public const int Nachbarn = 4;

    /// <summary>Pruefung: Haut-Ecken mit einer Haar-Ecke hoechstens so nah (m) in Ruhe gelten als bedeckt.</summary>
    public const float Bedeckt = 0.006f;

    /// <summary>Pruefung: so weit (m) darf die Haut vor dem Haar liegen.</summary>
    public const float Durch = 0.0005f;

    public static bool Aus => System.Environment.GetEnvironmentVariable("B2VHAARGEW") == "aus";

    private static float Glatt(float x) => Math.Clamp((Null - x) / (Null - Voll), 0f, 1f);

    /// <summary>Haut-Ecken des Koerpers am Kopf (Ruhelage) mit ihren Gewichten.</summary>
    private static (List<Vector3> P, List<Dictionary<int, float>> W) KopfHaut(Skeleton3D sk, MeshInstance3D koerper)
    {
        var kopf = sk.FindBone("Head");
        var p = new List<Vector3>();
        var w = new List<Dictionary<int, float>>();
        foreach (var h in FigurNetz.HautVon(sk, koerper, null))
        {
            foreach (var v in h.Punkte)
            {
                var g = FigurGesaess.Gewichte(h, v);
                if (g.GetValueOrDefault(kopf) < KopfAb) { continue; }
                p.Add(h.V[v]);
                w.Add(g);
            }
        }
        return (p, w);
    }

    /// <summary>
    /// Haar und Koerper haben dieselbe Bindung (Kopf- und Halsknochen, Abweichung hoechstens 1 mm). Die Frisuren Lang und Zopf sind fuer
    /// den Frauen-Koerper gebunden (Kopf 5 cm tiefer); am Mann-Koerper sitzen sie nur ueber den Kopfknochen richtig, dort bleiben die
    /// Gewichte der Quelle (Mischen mit dem Hals der fremden Bindung wuerde das Haar verschieben).
    /// </summary>
    public static bool GleicheBindung(Skeleton3D skel, MeshInstance3D koerper, MeshInstance3D haar)
    {
        Transform3D? Bind(Skin sk, string name)
        {
            for (var i = 0; i < sk.GetBindCount(); i++) { var bn = sk.GetBindName(i).ToString();
                if (bn == "" && sk.GetBindBone(i) >= 0) { bn = skel.GetBoneName(sk.GetBindBone(i)); }
                if (bn == name) { return sk.GetBindPose(i); } }
            return null;
        }
        foreach (var n in new[] { "Head", "neck_01" })
        {
            if (Bind(koerper.Skin, n) is not { } a || Bind(haar.Skin, n) is not { } b) { return false; }
            if (a.Origin.DistanceTo(b.Origin) > 0.001f) { return false; }
        }
        return true;
    }

    /// <summary>Haar-Ecken nah an der Kopfhaut mit den Gewichten der Haut. Rueckgabe: Zahl geaenderter Ecken.</summary>
    public static int Uebernehmen(Skeleton3D sk, MeshInstance3D koerper, MeshInstance3D haar)
    {
        if (Aus) { return 0; }
        var (p, w) = KopfHaut(sk, koerper);
        if (p.Count == 0) { return 0; }
        return FigurGesaess.Uebernehmen(sk, haar, r =>
        {
            var naechste = new List<(float D, int I)>();
            for (var i = 0; i < p.Count; i++)
            {
                var d = p[i].DistanceTo(r);
                if (d >= Null) { continue; }
                naechste.Add((d, i));
            }
            if (naechste.Count == 0) { return (0f, null); }
            var nah = naechste.OrderBy(x => x.D).ThenBy(x => x.I).Take(Nachbarn).ToList();
            var f = Glatt(nah[0].D);
            if (f <= 0f) { return (0f, null); }
            var misch = new Dictionary<int, float>();
            var summe = 0f;
            foreach (var (d, i) in nah)
            {
                var g = 1f / Math.Max(d, 0.0005f);
                summe += g;
                foreach (var (kn, x) in w[i]) { misch[kn] = misch.GetValueOrDefault(kn) + (g * x); }
            }
            foreach (var kn in misch.Keys.ToList()) { misch[kn] /= summe; }
            return (f, misch);
        });
    }

    /// <summary>Normalen je Ecke (Summe der Dreiecksflaechen), nach aussen (weg von <paramref name="mitte"/>).</summary>
    private static Vector3[] Normalen(Vector3[] g, int[] idx, Vector3 mitte)
    {
        var nn = new Vector3[g.Length];
        for (var t = 0; t < idx.Length; t += 3)
        {
            var c = (g[idx[t + 1]] - g[idx[t]]).Cross(g[idx[t + 2]] - g[idx[t]]);
            nn[idx[t]] += c; nn[idx[t + 1]] += c; nn[idx[t + 2]] += c;
        }
        for (var i = 0; i < nn.Length; i++)
        {
            var n = nn[i].Normalized();
            nn[i] = n.Dot(g[i] - mitte) < 0f ? -n : n;
        }
        return nn;
    }

    /// <summary>Schnitt der Geraden o + t d mit dem Dreieck (a, b, c): t (mit Vorzeichen) und Lage (u, v), sonst null.</summary>
    private static (float T, float U, float V)? Schnitt(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var h = d.Cross(e2);
        var det = e1.Dot(h);
        if (Math.Abs(det) < 1e-14f) { return null; }
        var f = 1f / det;
        var sv = o - a;
        var u = f * sv.Dot(h);
        if (u < 0f || u > 1f) { return null; }
        var q = sv.Cross(e1);
        var v = f * d.Dot(q);
        if (v < 0f || u + v > 1f) { return null; }
        return (f * e2.Dot(q), u, v);
    }

    /// <summary>
    /// Pruefung: je Bild jeder Bewegung, wie weit eine bedeckte Kopfhaut-Ecke vor dem Haar liegt. Bedeckt = die Gerade durch die
    /// Haut-Ecke entlang ihrer Normale trifft in Ruhe ein Haar-Dreieck hoechstens Bedeckt weit aussen (Ecken, an denen der Haarrand
    /// schon in Ruhe in die Haut taucht, zaehlen nicht); dieser Punkt des Haars
    /// (feste Lage im Dreieck) wird je Bild mitgehaeutet und der Abstand entlang der Hautnormale des Bilds gemessen (positiv = Haut
    /// vor dem Haar). Rueckgabe: Bilder, rote Bilder (Wert ueber Durch), groesster Wert (m), Stelle, groesster Wert in Ruhe.
    /// </summary>
    public static (int Bilder, int Rot, float Max, string Wo, float Ruhe) Messen(Skeleton3D sk, AnimationPlayer ap, MeshInstance3D koerper, Mesh haarNetz, Skin haarSkin)
    {
        var kopf = sk.FindBone("Head");
        sk.ResetBonePoses();
        var haut = FigurNetz.HautVon(sk, koerper, null);
        var haar = FigurNetz.HautVon(sk, haarNetz, haarSkin, null);
        var mitte0 = sk.GetBoneGlobalPose(kopf).Origin;
        // nur Haar, das auf der Kopfhaut liegt (alle drei Ecken hoechstens Voll von der Kopfhaut); frei haengende Straehnen
        // (Frisur lang) bewegen sich eigenstaendig und zaehlen nicht
        var (kp, _) = KopfHaut(sk, koerper);
        var anliegend = haar.Select(h => h.V.Select(q => kp.Any(x => x.DistanceSquaredTo(q) <= Voll * Voll)).ToArray()).ToArray();
        var paare = new List<(int Netz, int V, int HNetz, int Tri, float U, float W)>();
        var ruhe = float.NegativeInfinity;
        var ruheVor = 0;
        for (var k = 0; k < haut.Count; k++)
        {
            var h = haut[k];
            var n0 = Normalen(h.V, h.Idx, mitte0);
            foreach (var v in h.Punkte)
            {
                if (FigurGesaess.Gewichte(h, v).GetValueOrDefault(kopf) < PruefKopfAb) { continue; }
                var best = (T: float.PositiveInfinity, HN: -1, Tri: -1, U: 0f, W: 0f);
                for (var hk = 0; hk < haar.Count; hk++)
                {
                    var hv = haar[hk].V;
                    var hi = haar[hk].Idx;
                    for (var t = 0; t < hi.Length; t += 3)
                    {
                        var a = hv[hi[t]];
                        if (a.DistanceSquaredTo(h.V[v]) > 0.0009f) { continue; }
                        if (!anliegend[hk][hi[t]] || !anliegend[hk][hi[t + 1]] || !anliegend[hk][hi[t + 2]]) { continue; }
                        if (Schnitt(h.V[v], n0[v], a, hv[hi[t + 1]], hv[hi[t + 2]]) is not { } x) { continue; }
                        if (Math.Abs(x.T) < Math.Abs(best.T)) { best = (x.T, hk, t, x.U, x.V); }
                    }
                }
                if (best.HN < 0 || Math.Abs(best.T) > Bedeckt) { continue; }
                // in Ruhe liegt die Haut hier schon vor dem Haar (Haarrand, der in die Haut taucht): nicht bedeckt
                if (best.T <= 0f) { ruheVor++; continue; }
                paare.Add((k, v, best.HN, best.Tri, best.U, best.W));
                if (-best.T > ruhe) { ruhe = -best.T; }
            }
        }
        int bilder = 0, rot = 0;
        var max = float.NegativeInfinity;
        var wo = "-";
        foreach (var n in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
            for (var i = 0; i <= zahl; i++)
            {
                var zeit = Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS);
                FigurHaltung.Setzen(sk, a, zeit);
                var mitte = sk.GetBoneGlobalPose(kopf).Origin;
                var gh = haut.Select(h => FigurNetz.Gehaeutet(sk, h)).ToArray();
                var nh = gh.Select((g, k) => Normalen(g, haut[k].Idx, mitte)).ToArray();
                var ga = haar.Select(h => FigurNetz.Gehaeutet(sk, h)).ToArray();
                var bildMax = float.NegativeInfinity;
                foreach (var (k, v, hk, t, u, w) in paare)
                {
                    var hi = haar[hk].Idx;
                    var g = ga[hk];
                    var hp = (g[hi[t]] * (1f - u - w)) + (g[hi[t + 1]] * u) + (g[hi[t + 2]] * w);
                    var vor = (gh[k][v] - hp).Dot(nh[k][v]);
                    if (vor > bildMax) { bildMax = vor; }
                    if (vor > max)
                    {
                        max = vor;
                        var s = gh[k][v];
                        wo = string.Create(CultureInfo.InvariantCulture, $"{n} {zeit:0.00} s Ecke {v} ({s.X:0.000} {s.Y:0.000} {s.Z:0.000})");
                    }
                }
                bilder++;
                if (bildMax > Durch) { rot++; }
            }
        }
        sk.ResetBonePoses();
        return (bilder, rot, max, wo + string.Create(CultureInfo.InvariantCulture, $"; bedeckt {paare.Count}, in Ruhe vor dem Haar {ruheVor}"), ruhe);
    }
}
