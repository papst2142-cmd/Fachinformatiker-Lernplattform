// A 1.68.0 Teil 17 (Nico 17.12.2026 22:25 MEZ mit zwei Bildern, Pruefbilder 4 "6_bauch_spalt": beim Liegen sieht man durch den Spalt
// zwischen Blazer-Saum und Hose hautfarbene Flecken; Ursache: der Rumpf unter dem Oberteil ist hohl (Haut-Schnitt), der Blick laeuft
// vom Saum bis zum Hals, dort sieht man die Haut von innen): "Futter-Deckel". Je Oberteil, dessen Saum ueber der Huefte liegt, kommt
// eine Scheibe aus dem Stoff des Oberteils Hoehe ueber dem Saum dazu (Rand je Richtung knapp innerhalb des Oberteils, Mitte auf der
// Koerperachse). Von aussen sieht man sie nie; beim Blick unter den Saum sieht man Stoff statt des hohlen Rumpfs. Die Scheibe ist ein
// eigenes Teil "<Grund>_FutterDeckel" mit den Gewichten des Oberteils (bewegt sich mit ihm); Pruefungen, die Kleidung vermessen, lassen
// sie aus wie den Aermel-Ring (FigurAermelZu.IstRing). Laeuft nur beim Bau (FigurBau), nie im Spiel. Schalter B2FUTTERDECKEL=aus = Stand
// vor Teil 17 (Gegenprobe).
// Pruefung "blick-saum" (Zeile im Baubericht, liest FigurBlickSaumPruefung): je Richtung ein senkrechter Strahl knapp unter dem Saum
// auf halbem Weg zwischen Achse und Saum nach oben; erstes Dreieck (Haut oder Kleidung) weiter als Frei = rot. Trifft der Strahl zuerst
// die Haut von innen (Rumpf dort voll), zaehlt die Richtung als zu.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurFutterDeckel
{
    public const string Endung = "_FutterDeckel";

    /// <summary>So hoch (m) ueber dem Saum des Oberteils liegt der Rand der Scheibe.</summary>
    public const float Hoehe = 0.10f;

    /// <summary>So weit (m) innerhalb des Oberteils liegt der Rand (Fund Pruefbilder 4 mit 4 mm: im Stehen und Sitzen ragte der Rand seitlich
    /// an der Huefte bis 122 Bildpunkte aus dem Blazer, dort bewegt sich der Stoff mit den Armen).</summary>
    public const float Einzug = 0.015f;

    /// <summary>Pruefung: so weit (m) darf der Blick unter den Saum hoechstens frei sein.</summary>
    public const float Frei = 0.20f;

    /// <summary>Richtungen um die Achse (wie FigurBau.SaumSektoren).</summary>
    public const int Teile = FigurBau.SaumSektoren;

    public static bool An => System.Environment.GetEnvironmentVariable("B2FUTTERDECKEL") != "aus";

    public static bool IstDeckel(string name) => name.Contains(Endung, StringComparison.Ordinal);

    private static int Sektor(Vector3 q) => (int)MathF.Floor(((MathF.Atan2(q.Z, q.X) / MathF.Tau) + 1f) * Teile) % Teile;

    private static Vector3 Richtung(int s)
    {
        var w = (s + 0.5f) / Teile * MathF.Tau;
        return new Vector3(MathF.Cos(w), 0f, MathF.Sin(w));
    }

    /// <summary>Teile, die als Oberteil zaehlen (nicht Hose/Jeans/Rock/Radler, Schuh, Kopfbedeckung, Ring, Deckel).</summary>
    private static List<MeshInstance3D> Oberteile(List<MeshInstance3D> outfit) => outfit.Where(o =>
    {
        var n = o.Name.ToString();
        return !FigurAermelZu.IstRing(n) && !IstDeckel(n) && !FigurNetz.IstKopfbedeckung(n) && FigurMischung.Stelle("", n) == "oberteil";
    }).ToList();

    /// <summary>Stoff-Dreiecke der Oberteile in Ruhe (ohne Innenstoffe und Radler), nur Rumpf-Naehe.</summary>
    private static List<(Vector3 A, Vector3 B, Vector3 C)> StoffRuhe(Skeleton3D sk, List<MeshInstance3D> teile)
    {
        var r = new List<(Vector3, Vector3, Vector3)>();
        foreach (var o in teile)
        {
            var hs = FigurNetz.HautVon(sk, o, null);
            for (var k = 0; k < hs.Count; k++)
            {
                var mn = o.GetActiveMaterial(k)?.ResourceName ?? "";
                if (FigurBau.IstInnen(mn) || FigurBau.IstRadler(mn)) { continue; }
                var p = FigurNetz.Gehaeutet(sk, hs[k], sk.GetBoneGlobalRest);
                var ix = hs[k].Idx;
                for (var t = 0; t + 2 < ix.Length; t += 3)
                {
                    var (a, b, c) = (p[ix[t]], p[ix[t + 1]], p[ix[t + 2]]);
                    if (new Vector2(a.X, a.Z).Length() > FigurBau.SaumRumpf) { continue; }
                    r.Add((a, b, c));
                }
            }
        }
        return r;
    }

    /// <summary>Saum je Richtung (tiefste Ecke des Oberteil-Stoffs in Ruhe) und Abstand dieser Ecke zur Achse; ohne Stoff +unendlich.</summary>
    private static (float[] Y, float[] R) Saum(List<(Vector3 A, Vector3 B, Vector3 C)> stoff)
    {
        var y = Enumerable.Repeat(float.PositiveInfinity, Teile).ToArray();
        var r = new float[Teile];
        foreach (var (a, b, c) in stoff)
        {
            foreach (var q in new[] { a, b, c })
            {
                var s = Sektor(q);
                if (q.Y < y[s]) { y[s] = q.Y; r[s] = new Vector2(q.X, q.Z).Length(); }
            }
        }
        return (y, r);
    }

    /// <summary>Strahl-Dreieck (Moeller-Trumbore), Abstand oder +unendlich.</summary>
    public static float Treffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a; var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-10f) { return float.PositiveInfinity; }
        var tv = o - a;
        var u = tv.Dot(pv) / det;
        if (u < 0f || u > 1f) { return float.PositiveInfinity; }
        var qv = tv.Cross(e1);
        var w = d.Dot(qv) / det;
        if (w < 0f || u + w > 1f) { return float.PositiveInfinity; }
        var t = e2.Dot(qv) / det;
        return t > 1e-5f ? t : float.PositiveInfinity;
    }

    /// <summary>Der Saum liegt ueber der Huefte (Kleid: Saum am Knie, dort keine Scheibe zwischen den Beinen).</summary>
    private static bool UeberHuefte(Skeleton3D sk, float[] saumY)
    {
        var becken = sk.GetBoneGlobalRest(sk.FindBone("pelvis")).Origin.Y;
        var fin = saumY.Where(float.IsFinite).OrderBy(x => x).ToList();
        return fin.Count >= Teile / 2 && fin[fin.Count / 2] > becken - 0.05f;
    }

    public static MeshInstance3D? Bauen(Skeleton3D sk, List<MeshInstance3D> outfit, string kleidung, Action<string> melde)
    {
        if (!An) { return null; }
        var teile = Oberteile(outfit);
        if (teile.Count == 0) { melde($"  futter-deckel {kleidung}: kein Oberteil"); return null; }
        var stoff = StoffRuhe(sk, teile);
        var (saumY, _) = Saum(stoff);
        if (!UeberHuefte(sk, saumY)) { melde($"  futter-deckel {kleidung}: Saum nicht ueber der Huefte, kein Deckel"); return null; }
        // Rand je Richtung: waagerechter Strahl von der Achse in Hoehe Saum + Hoehe, erster Stoff-Treffer minus Einzug
        var rand = new float[Teile];
        var hoeheJe = new float[Teile];
        var ohne = 0;
        for (var s = 0; s < Teile; s++)
        {
            rand[s] = float.NaN;
            if (!float.IsFinite(saumY[s])) { ohne++; continue; }
            hoeheJe[s] = saumY[s] + Hoehe;
            var o = new Vector3(0f, hoeheJe[s], 0f);
            var d = Richtung(s);
            var best = float.PositiveInfinity;
            foreach (var (a, b, c) in stoff) { best = MathF.Min(best, Treffer(o, d, a, b, c)); }
            if (float.IsFinite(best) && best > Einzug * 2f) { rand[s] = best - Einzug; } else { ohne++; }
        }
        if (ohne > Teile / 4) { melde($"  futter-deckel {kleidung}: {ohne} von {Teile} Richtungen ohne Stoff, kein Deckel"); return null; }
        // Luecken (vorn offen, kein Treffer) aus den Nachbarn: kleinster Rand der naechsten Richtungen mit Treffer
        for (var s = 0; s < Teile; s++)
        {
            if (!float.IsNaN(rand[s])) { continue; }
            for (var w = 1; w < Teile; w++)
            {
                var a = rand[(s + w) % Teile]; var b = rand[((s - w) % Teile + Teile) % Teile];
                if (!float.IsNaN(a) || !float.IsNaN(b))
                {
                    rand[s] = MathF.Min(float.IsNaN(a) ? float.MaxValue : a, float.IsNaN(b) ? float.MaxValue : b);
                    hoeheJe[s] = !float.IsNaN(a) ? hoeheJe[(s + w) % Teile] : hoeheJe[((s - w) % Teile + Teile) % Teile];
                    if (!float.IsFinite(saumY[s])) { } else { hoeheJe[s] = saumY[s] + Hoehe; }
                    break;
                }
            }
        }
        var punkte = Enumerable.Range(0, Teile).Select(s => (Richtung(s) * rand[s]) + new Vector3(0f, hoeheJe[s], 0f)).ToList();
        var mitte = new Vector3(0f, punkte.Average(p => p.Y), 0f);
        // Wirt: Oberteil-Flaeche (kein Innenstoff) mit den meisten naechsten Ecken zu den Randpunkten; Gewichte/UV je Randpunkt von dort
        var ruhe = teile.Select(o => (O: o, H: FigurNetz.HautVon(sk, o, null))).Select(x => (x.O, x.H, P: x.H.Select(h => FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest)).ToList())).ToList();
        (int T, int K, int V) Naechste(Vector3 p, (int T, int K)? nur)
        {
            var best = (-1, -1, -1);
            var bd = float.MaxValue;
            for (var t = 0; t < ruhe.Count; t++)
            {
                for (var k = 0; k < ruhe[t].H.Count; k++)
                {
                    if (nur is { } n && (n.T != t || n.K != k)) { continue; }
                    var mn = ruhe[t].O.GetActiveMaterial(k)?.ResourceName ?? "";
                    if (FigurBau.IstInnen(mn) || FigurBau.IstRadler(mn)) { continue; }
                    foreach (var v in ruhe[t].H[k].Punkte)
                    {
                        var dd = (ruhe[t].P[k][v] - p).LengthSquared();
                        if (dd < bd) { bd = dd; best = (t, k, v); }
                    }
                }
            }
            return best;
        }
        var wahl = punkte.Select(p => Naechste(p, null)).Where(x => x.T >= 0).GroupBy(x => (x.T, x.K)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
        var (wirt, whs, _) = ruhe[wahl.T];
        var kw = wahl.K;
        var h = whs[kw];
        var ar = wirt.Mesh.SurfaceGetArrays(kw);
        var tt = new Transform3D[h.Knochen.Length];
        for (var j = 0; j < tt.Length; j++) { tt[j] = sk.GetBoneGlobalRest(h.Knochen[j]) * h.Bind[j]; }
        var quelle = new List<int>();
        var pos = new List<Vector3>();
        var nor = new List<Vector3>();
        foreach (var p in punkte.Append(mitte))
        {
            var v = Naechste(p, wahl).V;
            var inv = FigurNetz.Blend(tt, h, v).AffineInverse();
            quelle.Add(v); pos.Add(inv * p); nor.Add((inv.Basis * Vector3.Down).Normalized());
        }
        var m = Teile;
        var idx = new List<int>();
        for (var i = 0; i < Teile; i++) { idx.AddRange([m, i, (i + 1) % Teile]); }
        var vq = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
        var neu = new Godot.Collections.Array();
        neu.Resize((int)Mesh.ArrayType.Max);
        for (var a = 0; a < (int)Mesh.ArrayType.Max; a++)
        {
            var x = ar[a];
            if (x.VariantType == Variant.Type.Nil || a == (int)Mesh.ArrayType.Index) { continue; }
            neu[a] = a switch
            {
                (int)Mesh.ArrayType.Vertex => pos.ToArray(),
                (int)Mesh.ArrayType.Normal => nor.ToArray(),
                (int)Mesh.ArrayType.Tangent => quelle.SelectMany(v => ((float[])x).Skip(v * 4).Take(4)).ToArray(),
                (int)Mesh.ArrayType.Color => quelle.Select(v => ((Color[])x)[v]).ToArray(),
                (int)Mesh.ArrayType.TexUV or (int)Mesh.ArrayType.TexUV2 => quelle.Select(v => ((Vector2[])x)[v]).ToArray(),
                (int)Mesh.ArrayType.Bones => quelle.SelectMany(v => ((int[])x).Skip(v * h.St).Take(h.St)).ToArray(),
                (int)Mesh.ArrayType.Weights => quelle.SelectMany(v => ((float[])x).Skip(v * h.St).Take(h.St)).ToArray(),
                _ when x.VariantType == Variant.Type.PackedByteArray => Je(quelle, (byte[])x, vq.Length),
                _ when x.VariantType == Variant.Type.PackedFloat32Array => Je(quelle, (float[])x, vq.Length),
                _ => throw new InvalidOperationException($"Futter-Deckel {kleidung}: Wirt {wirt.Name} hat Kanal {a} vom Typ {x.VariantType}"),
            };
        }
        neu[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, neu, null, null, FigurNetz.Format(wirt.Mesh, kw, h.St));
        mesh.SurfaceSetMaterial(0, wirt.GetActiveMaterial(kw));
        var grund = wirt.Name.ToString();
        var us = grund.LastIndexOf('_');
        var name = (us > 0 ? grund[..us] : grund) + Endung;
        melde(string.Create(CultureInfo.InvariantCulture, $"  futter-deckel {kleidung}: wirt {wirt.Name} flaeche {kw}, hoehe {mitte.Y:0.000} m, rand {rand.Min() * 1000f:0}-{rand.Max() * 1000f:0} mm, ohne treffer {ohne}"));
        return new MeshInstance3D { Name = name, Mesh = mesh, Skin = wirt.Skin, Skeleton = wirt.Skeleton };
    }

    private static byte[] Je(List<int> quelle, byte[] x, int ecken) => [.. quelle.SelectMany(v => x.Skip(v * (x.Length / ecken)).Take(x.Length / ecken))];

    private static float[] Je(List<int> quelle, float[] x, int ecken) => [.. quelle.SelectMany(v => x.Skip(v * (x.Length / ecken)).Take(x.Length / ecken))];

    /// <summary>Pruefung "Blick unter den Saum" in Ruhe: (gemessene Richtungen, rote Richtungen, groesste freie Laenge m, Richtungen voll).</summary>
    public static (int Gemessen, int Rot, float Max, int Voll) Pruefen(Skeleton3D sk, List<MeshInstance3D> outfit, Mesh haut, Skin hautSkin, bool mitDeckel)
    {
        var teile = Oberteile(outfit);
        if (teile.Count == 0) { return (0, 0, 0f, 0); }
        var (saumY, saumR) = Saum(StoffRuhe(sk, teile));
        if (!UeberHuefte(sk, saumY)) { return (0, 0, 0f, 0); }
        // alle Dreiecke in Ruhe: Kleidung (ohne Deckel, wenn mitDeckel falsch) und Haut (mit Normale, fuer "von innen")
        var alle = new List<(Vector3 A, Vector3 B, Vector3 C, Vector3 N, bool Haut)>();
        foreach (var o in outfit.Where(o => mitDeckel || !IstDeckel(o.Name.ToString())))
        {
            foreach (var hh in FigurNetz.HautVon(sk, o, null))
            {
                var p = FigurNetz.Gehaeutet(sk, hh, sk.GetBoneGlobalRest);
                for (var t = 0; t + 2 < hh.Idx.Length; t += 3) { alle.Add((p[hh.Idx[t]], p[hh.Idx[t + 1]], p[hh.Idx[t + 2]], Vector3.Zero, false)); }
            }
        }
        var hautH = FigurNetz.HautVon(sk, haut, hautSkin, null);
        for (var k = 0; k < hautH.Count; k++)
        {
            var hh = hautH[k];
            var p = FigurNetz.Gehaeutet(sk, hh, sk.GetBoneGlobalRest);
            var nn = haut.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Normal];
            var n = nn.VariantType == Variant.Type.Nil ? null : (Vector3[])nn;
            for (var t = 0; t + 2 < hh.Idx.Length; t += 3)
            {
                var (a, b, c) = (hh.Idx[t], hh.Idx[t + 1], hh.Idx[t + 2]);
                alle.Add((p[a], p[b], p[c], n is null ? Vector3.Zero : n[a] + n[b] + n[c], true));
            }
        }
        int gem = 0, rot = 0, voll = 0;
        var max = 0f;
        for (var s = 0; s < Teile; s++)
        {
            if (!float.IsFinite(saumY[s])) { continue; }
            var o = (Richtung(s) * (0.5f * saumR[s])) + new Vector3(0f, saumY[s] - 0.005f, 0f);
            var best = float.PositiveInfinity;
            var bestHautInnen = false;
            foreach (var (a, b, c, n, istHaut) in alle)
            {
                var t = Treffer(o, Vector3.Up, a, b, c);
                if (t < best) { best = t; bestHautInnen = istHaut && n.Y > 0f; }
            }
            gem++;
            if (bestHautInnen) { voll++; continue; }
            var frei = float.IsFinite(best) ? best : 9.99f;
            max = MathF.Max(max, frei);
            if (frei > Frei) { rot++; }
        }
        return (gem, rot, max, voll);
    }

    public static string Zeile(string k, string kleidung, (int Gemessen, int Rot, float Max, int Voll) mit, (int Gemessen, int Rot, float Max, int Voll) ohne) =>
        string.Create(CultureInfo.InvariantCulture, $"blick-saum {k} {kleidung}: richtungen {mit.Gemessen} voll {mit.Voll} rot {mit.Rot} max {mit.Max * 100f:0.0} cm gegenprobe rot {ohne.Rot} max {ohne.Max * 100f:0.0} cm {(mit.Rot == 0 ? "ok" : "ROT")}");
}
