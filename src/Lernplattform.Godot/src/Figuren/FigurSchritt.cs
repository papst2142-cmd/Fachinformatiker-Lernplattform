// A 1.65.0 (Weisung P12-956 T1-T4, Fotos P12-954 "tiefste Netz-Stellen"): Schritt-Lappen der Hosen.
// Ursache (gemessen am Bau ze, Teil 10): bei mehreren Hosen sind die Beine in der Quelle bis weit unter den Schritt des Koerpers EIN
// Stoffschlauch (der Schnitt quer durch die Hose kreuzt die Mitte vorn und hinten): Mann Alltag bis 0,578 m (Koerper-Schritt 0,896 m,
// also 32 cm tiefer), Mann Hemd/Jacke 0,735, Mann Anzug 0,821, Frau Hosenanzug 0,656, Frau Jacke 0,684 (Koerper-Schritt Frau 0,871).
// Gehen die Beine beim Laufen auseinander, spannt sich dieser Mittelteil als Flaeche zwischen den Beinen (Nicos Foto Sprint/Joggen).
// Fix (Kleidungs-Anpasser, Schritt heben): in Ruhe werden die Hosen-Ecken nahe der Mitte nach oben gezogen, so dass der Stoff die Mitte
// erst ab SchrittLuft unter dem Koerper-Schritt kreuzt; darunter sind beide Beine eigene Schlaeuche. Voll gehoben wird bis KernBreite
// neben der Mitte, bis RandBreite weich auslaufend; ueber dem alten Schritt wird bis Oben ueber dem Hueftgelenk gestaucht, darunter bis
// Unten weich gedehnt. Gleiche Lage = gleiche Verschiebung (die Rechnung haengt nur vom Ort ab, Naehte bleiben zu). Danach folgen die
// Gewichte vom Koerper (FigurGesaess.HoseGewichte) und der Mindestabstand wie bisher.
// Pruefung (Zeile "schritt" im Baubericht, liest FigurSchrittPruefung): in Ruhe kreuzt keine Hose die Mitte mehr als RuheTief unter dem
// Koerper-Schritt; in jeder Bewegung des Spiels (Anfang, 1/4, Mitte, 3/4) schneidet kein Dreieck, das in Ruhe die Mitte kreuzt, die
// Mitte mehr als BewegtTief unter dem Schnitt des Koerper-Schritts mit der Mitte in derselben Haltung (beides im Becken gemessen).
// Danach (MitteGewichte) bekommt die Schritt-Mitte der Hose die Gewichte der naechsten Koerper-Ecke an der Mitte. Gegenprobe je Koerper: dieselbe Messung mit den Netzen der Quelle ist rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSchritt
{
    /// <summary>So weit (m) unter dem Koerper-Schritt darf der Stoff die Mitte kreuzen (Ziel des Hebens).</summary>
    public const float SchrittLuft = 0.01f;

    /// <summary>Voll gehoben bis KernBreite (m) neben der Mitte, weich auslaufend bis RandBreite.</summary>
    public const float KernBreite = 0.03f, RandBreite = 0.07f;

    /// <summary>Gestaucht bis Oben (m) ueber dem Hueftgelenk, gedehnt bis Unten (m) unter dem alten Schritt.</summary>
    public const float Oben = 0.05f, Unten = 0.12f;

    /// <summary>Pruefung: hoechstens so weit (m) unter dem Koerper-Schritt kreuzt eine Hose die Mitte (Ruhe / in Bewegung).</summary>
    public const float RuheTief = 0.02f, BewegtTief = 0.04f;

    /// <summary>Ein Dreieck kreuzt die Mitte, wenn es Ecken weiter als Mitte (m) links und rechts hat.</summary>
    public const float Mitte = 0.002f;

    /// <summary>Abschalter fuer Vorher-Bilder (nur Probe, nie im Spielbau): B2VSCHRITT=aus.</summary>
    public static bool Aus => System.Environment.GetEnvironmentVariable("B2VSCHRITT") == "aus";

    private static float Glatt(float a, float b, float x)
    {
        var t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Hueftgelenk (Mittel l/r, Hoehe) und Koerper-Schritt (tiefste Koerper-Ecke an der Mitte unter dem Gelenk, Ort im Modell,
    /// mit Teilflaeche und Ecke fuer die Messung in Bewegung).</summary>
    public static (float Gelenk, Vector3 Schritt, int Flaeche, int Ecke, List<FigurHaut> Haut) Koerper(Skeleton3D sk, MeshInstance3D koerper, Mesh? netz = null)
    {
        var hs = FigurNetz.HautVon(sk, netz ?? koerper.Mesh, koerper.Skin, null);
        var gy = new[] { "thigh_l", "thigh_r" }.Select(n =>
        {
            var kn = sk.FindBone(n);
            var bi = Array.IndexOf(hs[0].Knochen, kn);
            if (bi < 0) { throw new InvalidOperationException($"Schritt: Koerper ohne {n}"); }
            return hs[0].Bind[bi].AffineInverse().Origin.Y;
        }).Average();
        var (best, bf, bv) = (new Vector3(0f, float.PositiveInfinity, 0f), -1, -1);
        for (var f = 0; f < hs.Count; f++)
        {
            foreach (var v in hs[f].Punkte)
            {
                var p = hs[f].V[v];
                if (Math.Abs(p.X) < 0.004f && p.Y < gy && p.Y < best.Y) { (best, bf, bv) = (p, f, v); }
            }
        }
        if (bf < 0) { throw new InvalidOperationException("Schritt: kein Koerper-Schritt gefunden"); }
        return (gy, best, bf, bv, hs);
    }

    /// <summary>Tiefste Stelle (Hoehe im Modell), an der ein Dreieck der Netze die Mitte kreuzt; +unendlich, wenn keins kreuzt.</summary>
    public static float MitteAb(IEnumerable<Vector3[]> dreiecke)
    {
        var tief = float.PositiveInfinity;
        foreach (var d in dreiecke)
        {
            if (d.Max(q => q.X) > Mitte && d.Min(q => q.X) < -Mitte) { tief = Math.Min(tief, d.Min(q => q.Y)); }
        }
        return tief;
    }

    /// <summary>
    /// A 1.66.0 Teil 11: Schritt-Kern (Ruhe, Ort im Modell), den der Mindestabstand nicht verschiebt: bis KernBreite neben der Mitte,
    /// von 3 cm unter bis 1 cm ueber dem Ziel des Hebens. Fund Frau Jacke (Schritt ruhe 60,6 mm): der Mindestabstand schob die gehobene
    /// Mitte wieder 5 cm nach unten; ein zweites Heben danach hob dafuer den Stoff vorn in der Leiste in den Koerper (Haut Mann Anzug
    /// im Schritt sichtbar, Pruefszene "Durchstich" schon im Stehen).
    /// </summary>
    public static Func<Vector3, bool> Kern(Skeleton3D sk, MeshInstance3D koerper)
    {
        var (_, ks, _, _, _) = Koerper(sk, koerper);
        var ziel = ks.Y - SchrittLuft;
        return p => Math.Abs(p.X) < KernBreite && p.Y > ziel - 0.03f && p.Y < ziel + 0.01f;
    }

    private static IEnumerable<Vector3[]> Dreiecke(List<FigurHaut> hs)
    {
        foreach (var h in hs)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3) { yield return [h.V[h.Idx[i]], h.V[h.Idx[i + 1]], h.V[h.Idx[i + 2]]]; }
        }
    }

    /// <summary>Schritt heben (siehe Kopf). Rueckgabe: alter Schritt (m, Hoehe), neuer Schritt, Ziel, verschobene Ecken.</summary>
    public static (float Vorher, float Nachher, float Ziel, int Ecken) Heben(Skeleton3D sk, MeshInstance3D koerper, List<MeshInstance3D> hosen)
    {
        var (gy, ks, _, _, _) = Koerper(sk, koerper);
        var ziel = ks.Y - SchrittLuft;
        var hs = hosen.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        var y0 = MitteAb(Dreiecke(hs));
        if (hosen.Count == 0 || float.IsPositiveInfinity(y0) || y0 >= ziel || Aus) { return (y0, y0, ziel, 0); }
        var top = gy + Oben;
        var hub = ziel - y0;
        float Hub(Vector3 p)
        {
            if (p.Y < y0 - Unten || p.Y > top) { return 0f; }
            var sx = 1f - Glatt(KernBreite, RandBreite, Math.Abs(p.X));
            var h = p.Y < y0 ? hub * Glatt(y0 - Unten, y0, p.Y) : hub * Math.Clamp((top - p.Y) / (top - y0), 0f, 1f);
            return sx * h;
        }
        var ecken = 0;
        foreach (var m in hosen)
        {
            var tr = m.Transform;
            var inv = tr.AffineInverse();
            var neu = new ArrayMesh();
            var bewegt = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                for (var i = 0; i < v.Length; i++)
                {
                    var p = tr * v[i];
                    var d = Hub(p);
                    if (d <= 0f) { continue; }
                    v[i] = inv * new Vector3(p.X, p.Y + d, p.Z);
                    bewegt++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = v;
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
            }
            if (bewegt > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
            ecken += bewegt;
        }
        var nach = MitteAb(Dreiecke(hosen.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList()));
        return (y0, nach, ziel, ecken);
    }

    /// <summary>
    /// Schritt-Mitte mit den Gewichten der Koerper-Mitte (nach FigurGesaess.HoseGewichte): die Hosen-Ecken an der Mitte (Breite wie
    /// Heben) bekommen die Gewichte der naechsten Koerper-Ecke an der Mitte (|X| unter MitteKoerper). Fund Teilbau 16.12.: die
    /// Mischung aus den 6 naechsten Koerper-Ecken nahm links und rechts die Oberschenkel; bei gespreizten Beinen (Kriechen, Sprung)
    /// sackte die Mitte dann zwischen beiden Beinen bis 45 mm unter den Koerper-Schritt. Rueckgabe: Zahl geaenderter Ecken.
    /// </summary>
    public static int MitteGewichte(Skeleton3D sk, MeshInstance3D koerper, List<MeshInstance3D> hosen)
    {
        if (hosen.Count == 0 || Aus || MitteGewichteAus) { return 0; }
        var (gy, ks, _, _, hk) = Koerper(sk, koerper);
        var top = gy + Oben;
        var kp = new List<(Vector3 P, Dictionary<int, float> W)>();
        foreach (var h in hk)
        {
            foreach (var v in h.Punkte)
            {
                if (Math.Abs(h.V[v].X) < MitteKoerper && h.V[v].Y < top + 0.02f) { kp.Add((h.V[v], FigurGesaess.Gewichte(h, v))); }
            }
        }
        return hosen.Sum(m => FigurGesaess.Uebernehmen(sk, m, p =>
        {
            var f = (1f - Glatt(KernBreite, RandBreite, Math.Abs(p.X))) * Glatt(ks.Y - Unten, ks.Y, p.Y) * (1f - Glatt(gy, top, p.Y));
            if (f <= 0f) { return (0f, null); }
            var best = kp.MinBy(q => new Vector3(0f, q.P.Y - p.Y, q.P.Z - p.Z).LengthSquared());
            return (f, best.W);
        }));
    }

    /// <summary>Koerper-Ecken bis so weit (m) von der Mitte gelten als Mitte (MitteGewichte).</summary>
    public const float MitteKoerper = 0.01f;

    /// <summary>Nur fuer Vergleich (Schalter B2VSCHRITTGEW=aus): Schritt-Mitte behaelt die gemischten Gewichte.</summary>
    public static bool MitteGewichteAus => System.Environment.GetEnvironmentVariable("B2VSCHRITTGEW") == "aus";

    /// <summary>Koerper-Dreiecke bis so weit (m) um den Schritt zaehlen als Schritt des Koerpers (Pruefen).</summary>
    public const float SchrittFenster = 0.06f;

    /// <summary>Tiefster Schnitt (Hoehe im Becken) der Kanten der Dreiecke f mit der Mitte X = 0; +unendlich, wenn keine Kante kreuzt.</summary>
    private static float SchnittMitte(int[] idx, Vector3[] p, Transform3D zurueck, int[] dreiecke)
    {
        var tief = float.PositiveInfinity;
        foreach (var f in dreiecke)
        {
            for (var e = 0; e < 3; e++)
            {
                var a = zurueck * p[idx[(f * 3) + e]];
                var b = zurueck * p[idx[(f * 3) + ((e + 1) % 3)]];
                if ((a.X > 0f) == (b.X > 0f) || Math.Abs(a.X - b.X) < 1e-9f) { continue; }
                var t = a.X / (a.X - b.X);
                tief = Math.Min(tief, a.Y + ((b.Y - a.Y) * t));
            }
        }
        return tief;
    }

    /// <summary>
    /// Pruefung: Ruhe (tiefste Mitte-Kreuzung unter dem Koerper-Schritt) und Bewegung (Dreiecke, die in Ruhe die Mitte kreuzen: tiefste
    /// Stelle im Becken gemessen unter dem Schritt, alle Bewegungen des Spiels). Rueckgabe: Ruhe-Tiefe (m), Bilder, rote Bilder, groesste
    /// Tiefe in Bewegung (m), wo. Netze der Quelle ueber ersatz (Gegenprobe).
    /// </summary>
    public static (float Ruhe, int Bilder, int Rot, float Max, string Wo) Pruefen(Skeleton3D sk, AnimationPlayer ap, MeshInstance3D koerper, List<MeshInstance3D> hosen, Dictionary<MeshInstance3D, Mesh>? ersatz)
    {
        Mesh M(MeshInstance3D m) => ersatz is not null && ersatz.TryGetValue(m, out var e) ? e : m.Mesh;
        var (_, ks, kf, kv, kh) = Koerper(sk, koerper, M(koerper));
        var hs = hosen.SelectMany(m => FigurNetz.HautVon(sk, M(m), m.Skin, null)).ToList();
        var ruhe = MitteAb(Dreiecke(hs));
        var ruheTief = float.IsPositiveInfinity(ruhe) ? 0f : Math.Max(0f, ks.Y - ruhe);
        // Dreiecke, die in Ruhe die Mitte kreuzen (je Teilflaeche)
        var kreuz = hs.Select(h => Enumerable.Range(0, h.Idx.Length / 3).Where(f =>
        {
            var xs = new[] { h.V[h.Idx[f * 3]].X, h.V[h.Idx[(f * 3) + 1]].X, h.V[h.Idx[(f * 3) + 2]].X };
            return xs.Max() > Mitte && xs.Min() < -Mitte;
        }).ToArray()).ToList();
        // Dreiecke des Koerpers am Schritt (in Ruhe kreuzen sie die Mitte, hoechstens SchrittFenster um den Schritt)
        var kreuzK = Enumerable.Range(0, kh[kf].Idx.Length / 3).Where(f =>
        {
            var d = new[] { kh[kf].V[kh[kf].Idx[f * 3]], kh[kf].V[kh[kf].Idx[(f * 3) + 1]], kh[kf].V[kh[kf].Idx[(f * 3) + 2]] };
            return d.Max(q => q.X) > Mitte && d.Min(q => q.X) < -Mitte && d.All(q => q.DistanceTo(ks) < SchrittFenster);
        }).ToArray();
        var becken = sk.FindBone("pelvis");
        var beckenRuhe = sk.GetBoneGlobalRest(becken);
        var (bilder, rot, max, wo) = (0, 0, 0f, "-");
        foreach (var bn in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
            {
                FigurHaltung.Setzen(sk, a, t);
                bilder++;
                var zurueck = beckenRuhe * sk.GetBoneGlobalPose(becken).AffineInverse();
                // Schritt des Koerpers in dieser Haltung (im Becken gemessen, tiefster Schnitt seiner Dreiecke am Schritt mit der Mitte
                // X = 0): die Hose darf an der Mitte nicht tiefer haengen als er. Gemessen wird der Schnitt der Kanten mit der Mitte, nicht
                // die Ecken (eine Ecke weiter aussen folgt zu Recht dem Bein)
                var kp = FigurNetz.Gehaeutet(sk, kh[kf]);
                var schrittY = SchnittMitte(kh[kf].Idx, kp, zurueck, kreuzK);
                if (float.IsPositiveInfinity(schrittY)) { schrittY = (zurueck * kp[kv]).Y; }
                var bildMax = 0f;
                for (var k = 0; k < hs.Count; k++)
                {
                    if (kreuz[k].Length == 0) { continue; }
                    var p = FigurNetz.Gehaeutet(sk, hs[k]);
                    var y = SchnittMitte(hs[k].Idx, p, zurueck, kreuz[k]);
                    if (!float.IsPositiveInfinity(y)) { bildMax = Math.Max(bildMax, schrittY - y); }
                }
                if (bildMax > BewegtTief) { rot++; }
                if (System.Environment.GetEnvironmentVariable("B2SCHRITTDIAG") == "1") { GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHRITTDIAG {bn} {t:0.00} tief {bildMax * 1000:0.0} mm")); }
                if (bildMax > max) { (max, wo) = (bildMax, string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s")); }
            }
        }
        sk.ResetBonePoses();
        return (ruheTief, bilder, rot, max, wo);
    }

    /// <summary>Zeile fuer den Baubericht (liest FigurSchrittPruefung).</summary>
    public static string Zeile(string k, string kleidung, (float Ruhe, int Bilder, int Rot, float Max, string Wo) j, (float Ruhe, int Bilder, int Rot, float Max, string Wo)? g, int hosen)
    {
        var ok = j.Ruhe <= RuheTief && j.Rot == 0;
        var gp = hosen == 0 || g is null ? "-" : string.Create(CultureInfo.InvariantCulture, $"ruhe {g.Value.Ruhe * 1000:0.0} mm rot {g.Value.Rot} max {g.Value.Max * 1000:0.0} mm{(g.Value.Ruhe > RuheTief || g.Value.Rot > 0 ? " ROT" : "")}");
        return string.Create(CultureInfo.InvariantCulture, $"schritt {k} {kleidung}: hosen {hosen} ruhe {j.Ruhe * 1000:0.0} mm bilder {j.Bilder} rot {j.Rot} max {j.Max * 1000:0.0} mm ({j.Wo}) gegenprobe {gp} {(ok ? "ok" : "ROT")}");
    }
}
