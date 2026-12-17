// A 1.65.0 Teil 5 (Weisung P12-942: Liste bekannt_rot leer; Eintrag "Fremde Farbe im Oberteil mann/frau alltag", Pruefung
// FigurOberteilPruefung): das Unterteil (Jeans unter dem Pullover, Hemd unter der Jacke) sticht in Bewegung durch das Oberteil. Bis hier
// wurde es nur in RUHE hinter das Oberteil geschoben (AlltagSchieben). Hier wird es in genau den Haltungen der Pruefung (alle Bewegungen,
// Anfang und Mitte) und Blickwinkeln (vorn, 40 Grad links/rechts, hinten) gemessen: eine Ecke des Unterteils, die zur Kamera hin frei
// liegt und hinter der knapp (DurchTiefe) das Oberteil liegt, sticht durch. Solche Ecken gehen in Ruhe um die groesste gemessene Tiefe
// plus Luft nach innen (hoechstens MaxSchub), aber nur, wo das Oberteil sie in Ruhe ueberdeckt (nicht im Ausschnitt oder im V des Sakkos).
// Gleiche Lage = gleiche Verschiebung in allen Teilflaechen (Naehte bleiben zu).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurDurch
{
    /// <summary>A 1.66.0 Teil 12: MaxSchub 15 -> 25 mm (Pruefung zj: fremde Farbe im Oberteil Alltag noch in GroundSit_Enter 1,25 s; seit der
    /// Hosenbund unter dem Pullover nicht mehr geschnitten wird (SaumFrei), erreichte der Schub bei Mann Alltag die Grenze 15,0 mm).</summary>
    public const float DurchTiefe = 0.015f, Luft = 0.004f, MaxSchub = 0.025f, Ueber = 0.05f, Sicht = 0.6f;

    /// <summary>A 1.65.0 Teil 6 (Fund Teilpruefung z15: Saum mann alltag Hose 7,5 mm, frau alltag Jeans 2,2 mm): benachbarte Ecken
    /// bekamen sehr verschiedene Schuebe (eine Ecke 15 mm, die naechste 0), am Bund wurde daraus eine Zacke. Jetzt wird der Schub je Teil
    /// GlattRunden mal ueber die Nachbarlagen verteilt (neuer Wert = groesserer von eigenem Wert und Mittel der Nachbarn): der Schub laeuft
    /// zu den Nachbarn hin weich aus. Schalter B2VDURCHGLATT nur fuer Vergleiche (0 = Stand Teil 5).</summary>
    /// <summary>Krawatte wie ein Unterteil behandeln (A 1.65.0 Teil 6). Schalter B2VDURCHKRAWATTE=0 nur fuer Vergleiche.</summary>
    public static readonly bool MitKrawatte = System.Environment.GetEnvironmentVariable("B2VDURCHKRAWATTE") != "0";

    public static readonly int GlattRunden = int.TryParse(System.Environment.GetEnvironmentVariable("B2VDURCHGLATT"), out var gr) ? gr : 4;

    public const int RandRunden = 6;

    /// <summary>Je Rand-Lage (Kante an nur einem Dreieck, ueber alle Teilflaechen) die Nachbarlagen am Rand.</summary>
    public static Dictionary<(long, long, long), List<(long, long, long)>> RandNachbarn(Mesh mesh)
    {
        var kanten = new Dictionary<((long, long, long), (long, long, long)), int>();
        for (var k = 0; k < mesh.GetSurfaceCount(); k++)
        {
            var ar = mesh.SurfaceGetArrays(k);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            for (var i = 0; i + 2 < idx.Length; i += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a = Lage(p[idx[i + j]]);
                    var b = Lage(p[idx[i + ((j + 1) % 3)]]);
                    if (a == b) { continue; }
                    var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                    kanten[key] = kanten.GetValueOrDefault(key) + 1;
                }
            }
        }
        var r = new Dictionary<(long, long, long), List<(long, long, long)>>();
        foreach (var ((a, b), n) in kanten.OrderBy(x => x.Key))
        {
            if (n != 1) { continue; }
            if (!r.TryGetValue(a, out var la)) { r[a] = la = []; }
            if (!r.TryGetValue(b, out var lb)) { r[b] = lb = []; }
            la.Add(b);
            lb.Add(a);
        }
        return r;
    }

    /// <summary>Nachbarlagen je Lage eines Teils (ueber alle Teilflaechen).</summary>
    public static Dictionary<(long, long, long), HashSet<(long, long, long)>> Nachbarn(Mesh mesh)
    {
        var nachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
        for (var k = 0; k < mesh.GetSurfaceCount(); k++)
        {
            var ar = mesh.SurfaceGetArrays(k);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            for (var i = 0; i + 2 < idx.Length; i += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a = Lage(p[idx[i + j]]);
                    var b = Lage(p[idx[i + ((j + 1) % 3)]]);
                    if (a == b) { continue; }
                    if (!nachbarn.TryGetValue(a, out var na)) { nachbarn[a] = na = []; }
                    if (!nachbarn.TryGetValue(b, out var nb)) { nachbarn[b] = nb = []; }
                    na.Add(b);
                    nb.Add(a);
                }
            }
        }
        return nachbarn;
    }

    /// <summary>Schub je Lage weich zu den Nachbarn auslaufen lassen (Runden mal: groesserer von eigenem Wert und Mittel der Nachbarn).</summary>
    public static Dictionary<(long, long, long), float> Verteilen(Dictionary<(long, long, long), float> roh, Dictionary<(long, long, long), HashSet<(long, long, long)>> nachbarn, int runden)
    {
        var s = new Dictionary<(long, long, long), float>(roh);
        for (var r = 0; r < runden; r++)
        {
            var kandidaten = s.Keys.SelectMany(q => nachbarn.GetValueOrDefault(q) ?? []).Concat(s.Keys).Distinct().OrderBy(x => x).ToArray();
            var neu = new Dictionary<(long, long, long), float>();
            foreach (var q in kandidaten)
            {
                var nl = nachbarn.GetValueOrDefault(q);
                var mittel = nl is { Count: > 0 } ? nl.Sum(x => s.GetValueOrDefault(x)) / nl.Count : 0f;
                var w = Math.Max(s.GetValueOrDefault(q), mittel);
                if (w > 1e-5f) { neu[q] = w; }
            }
            s = neu;
        }
        return s;
    }

    /// <summary>Lage wie FigurBau.RandSchluessel (1e-5 m).</summary>
    private static (long, long, long) FeinLage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Lage auf 0,2 mm (wie FigurNetz.Loecher): Ecken, die fast aufeinander liegen, bekommen denselben Schub (Fund volle
    /// Pruefung z2 16.12.: "Durchblick mann alltag 1 Loch", eine von zwei fast gleichen Ecken war verschoben).</summary>
    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X / 0.0002f), (long)Math.Round(q.Y / 0.0002f), (long)Math.Round(q.Z / 0.0002f));

    /// <summary>Rueckgabe (Ecken durch, Lagen verschoben, groesste Tiefe m).</summary>
    public static (int Durch, int Lagen, float Max) Schieben(Skeleton3D sk, AnimationPlayer ap, List<MeshInstance3D> outfit, Dictionary<MeshInstance3D, HashSet<(long, long, long)>>? randVorher = null)
    {
        var innen = new List<(MeshInstance3D M, int K, FigurHaut H)>();
        var aussen = new List<FigurHaut>();
        var krawatte = new HashSet<FigurHaut>();
        var revers = new HashSet<FigurHaut>();
        foreach (var m in outfit)
        {
            var hs = FigurNetz.HautVon(sk, m, null);
            for (var k = 0; k < hs.Count; k++)
            {
                var mat = m.GetActiveMaterial(k)?.ResourceName ?? "";
                if (FigurBau.IstInnen(mat)) { innen.Add((m, k, hs[k])); }
                else if (!FigurBau.IstRadler(mat)) { aussen.Add(hs[k]); }
                // A 1.65.0 Teil 6 (P12-939 Punkt 1): die Krawatte liegt unter Sakko und Revers wie ein Unterteil; fuer das Hemd bleibt sie Oberteil
                if (FigurOberteilPruefung.IstRevers(mat)) { revers.Add(hs[k]); }
                if (MitKrawatte && FigurOberteilPruefung.IstKrawatte(mat)) { innen.Add((m, k, hs[k])); krawatte.Add(hs[k]); }
            }
        }
        if (innen.Count == 0 || aussen.Count == 0 || System.Environment.GetEnvironmentVariable("B2VDURCH") == "0") { return (0, 0, 0f); }
        var tiefe = innen.Select(x => new float[x.H.V.Length]).ToArray();
        var richtungen = FigurOberteilPruefung.Winkel.Select(w => new Vector3(MathF.Sin(Mathf.DegToRad(w)), 0f, MathF.Cos(Mathf.DegToRad(w)))).ToArray();
        foreach (var bn in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var t in new[] { 0.0, a.Length / 2 })
            {
                FigurHaltung.Setzen(sk, a, t);
                var gehaeutet = aussen.ToDictionary(h => h, h => FigurNetz.Gehaeutet(sk, h));
                var da = Dreiecke(aussen.Select(h => (h, gehaeutet[h])));
                var daOhneKrawatte = Dreiecke(aussen.Where(h => !krawatte.Contains(h) && !revers.Contains(h)).Select(h => (h, gehaeutet[h])));
                var alle = Dreiecke(innen.Select(x => (x.H, FigurNetz.Gehaeutet(sk, x.H))).Concat(aussen.Select(h => (h, FigurNetz.Gehaeutet(sk, h)))));
                for (var r = 0; r < innen.Count; r++)
                {
                    var h = innen[r].H;
                    var p = FigurNetz.Gehaeutet(sk, h);
                    foreach (var v in h.Punkte)
                    {
                        foreach (var d in richtungen)
                        {
                            var hinten = Erster(krawatte.Contains(h) ? daOhneKrawatte : da, p[v], -d, DurchTiefe);
                            if (hinten >= DurchTiefe) { continue; }
                            if (Erster(alle, p[v], d, Sicht) < Sicht) { continue; }
                            tiefe[r][v] = Math.Max(tiefe[r][v], hinten);
                        }
                    }
                }
            }
        }
        sk.ResetBonePoses();
        // Ruhe: Schub je Lage (groesste Tiefe dieser Lage), nur unter dem Oberteil
        var daRuhe = Dreiecke(aussen.Select(h => (h, h.V)));
        var daRuheOhneKrawatte = Dreiecke(aussen.Where(h => !krawatte.Contains(h) && !revers.Contains(h)).Select(h => (h, h.V)));
        var schub = new Dictionary<(MeshInstance3D, (long, long, long)), Vector3>();
        var (durch, max) = (0, 0f);
        // je Teil: roher Schub je Lage (groesste Tiefe plus Luft), dann weich zu den Nachbarn verteilen (GlattRunden)
        var sollJeTeil = new Dictionary<MeshInstance3D, Dictionary<(long, long, long), float>>();
        foreach (var m in innen.Select(x => x.M).Distinct())
        {
            var roh = new Dictionary<(long, long, long), float>();
            for (var r = 0; r < innen.Count; r++)
            {
                if (innen[r].M != m) { continue; }
                var h = innen[r].H;
                foreach (var v in h.Punkte)
                {
                    // nur am Rumpf (Fund z2: im Schuh schob es den Jeans-Saum, Saum frau alltag 7,9 mm)
                    if (tiefe[r][v] <= 0f || h.V[v].Y <= FigurBau.AlltagDurchAb) { continue; }
                    durch++;
                    max = Math.Max(max, tiefe[r][v]);
                    var l = Lage(h.V[v]);
                    roh[l] = Math.Max(roh.GetValueOrDefault(l), Math.Min(MaxSchub, tiefe[r][v] + Luft));
                }
            }
            sollJeTeil[m] = GlattRunden > 0 ? Verteilen(roh, Nachbarn(m.Mesh), GlattRunden) : roh;
        }
        for (var r = 0; r < innen.Count; r++)
        {
            var (m, _, h) = innen[r];
            var soll = sollJeTeil[m];
            var nach = new Dictionary<(long, long, long), Vector3>();
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                var n = (h.V[h.Idx[i + 1]] - h.V[h.Idx[i]]).Cross(h.V[h.Idx[i + 2]] - h.V[h.Idx[i]]);
                for (var j = 0; j < 3; j++) { nach[Lage(h.V[h.Idx[i + j]])] = nach.GetValueOrDefault(Lage(h.V[h.Idx[i + j]])) + n; }
            }
            foreach (var v in h.Punkte)
            {
                var s = soll.GetValueOrDefault(Lage(h.V[v]));
                if (s <= 0f) { continue; }
                var n = nach.GetValueOrDefault(Lage(h.V[v]));
                if (n.LengthSquared() < 1e-14f) { continue; }
                n = n.Normalized();
                var rq = new Vector3(h.V[v].X, 0f, h.V[v].Z);
                if (n.Dot(rq) < 0f) { n = -n; }
                if (Erster(krawatte.Contains(h) ? daRuheOhneKrawatte : daRuhe, h.V[v], n, Ueber) >= Ueber) { continue; }
                var key = (m, Lage(h.V[v]));
                if (!schub.TryGetValue(key, out var alt) || alt.Length() < s) { schub[key] = -n * s; }
            }
        }
        // Rand (Bund, Saum): Schub entlang der Randschleife mitteln (RandRunden mal eigener Wert und Mittel der beiden Nachbarn am Rand),
        // sonst bleibt eine einzelne verschobene Rand-Ecke als Zacke (Fund Teilpruefung 16.12.: Jeans-Bund Frau Alltag schon in Ruhe 5,9 mm)
        foreach (var m in innen.Select(x => x.M).Distinct())
        {
            var rand = RandNachbarn(m.Mesh);
            for (var rr = 0; rr < RandRunden; rr++)
            {
                var neu = new Dictionary<(long, long, long), Vector3>();
                foreach (var (l, nb) in rand.OrderBy(x => x.Key))
                {
                    var eigen = schub.GetValueOrDefault((m, l));
                    var mittel = nb.Aggregate(Vector3.Zero, (a, q) => a + schub.GetValueOrDefault((m, q))) / Math.Max(1, nb.Count);
                    var w = (eigen + mittel) / 2f;
                    if (w.LengthSquared() > 1e-12f) { neu[l] = w; }
                }
                foreach (var l in rand.Keys) { schub.Remove((m, l)); }
                foreach (var (l, w) in neu) { schub[(m, l)] = w; }
            }
        }
        foreach (var m in innen.Select(x => x.M).Distinct())
        {
            var neu = new ArrayMesh();
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                for (var v = 0; v < p.Length; v++)
                {
                    if (!schub.TryGetValue((m, Lage(p[v])), out var sv)) { continue; }
                    // Fund 16.12. (Saum frau alltag 7,8 mm): SaumGlaetten erkennt Schnittkanten an den Rand-Lagen von vorher; eine
                    // verschobene Rand-Ecke galt sonst als neue Schnittkante. Die neue Lage kommt zu den alten Rand-Lagen dazu.
                    if (randVorher is not null && randVorher.TryGetValue(m, out var rv) && rv.Contains(FeinLage(p[v]))) { rv.Add(FeinLage(p[v] + sv)); }
                    p[v] += sv;
                }
                ar[(int)Mesh.ArrayType.Vertex] = p;
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            neu.ResourceName = m.Mesh.ResourceName;
            m.Mesh = neu;
        }
        return (durch, schub.Count, max);
    }

    /// <summary>Dreiecke in einem Gitter (Zelle Zelle m), damit ein Strahl nur die Dreiecke seiner Zellen prueft.</summary>
    private sealed class Netz
    {
        public const float Zelle = 0.03f;
        public readonly List<(Vector3 A, Vector3 B, Vector3 C)> D = [];
        public readonly Dictionary<(int, int, int), List<int>> Z = [];
        public static (int, int, int) Z3(Vector3 q) => ((int)MathF.Floor(q.X / Zelle), (int)MathF.Floor(q.Y / Zelle), (int)MathF.Floor(q.Z / Zelle));
        public void Add(Vector3 a, Vector3 b, Vector3 c)
        {
            var i = D.Count;
            D.Add((a, b, c));
            var lo = Z3(new Vector3(MathF.Min(a.X, MathF.Min(b.X, c.X)), MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), MathF.Min(a.Z, MathF.Min(b.Z, c.Z))));
            var hi = Z3(new Vector3(MathF.Max(a.X, MathF.Max(b.X, c.X)), MathF.Max(a.Y, MathF.Max(b.Y, c.Y)), MathF.Max(a.Z, MathF.Max(b.Z, c.Z))));
            for (var x = lo.Item1; x <= hi.Item1; x++)
            {
                for (var y = lo.Item2; y <= hi.Item2; y++)
                {
                    for (var z = lo.Item3; z <= hi.Item3; z++)
                    {
                        if (!Z.TryGetValue((x, y, z), out var l)) { Z[(x, y, z)] = l = []; }
                        l.Add(i);
                    }
                }
            }
        }
    }

    private static Netz Dreiecke(IEnumerable<(FigurHaut H, Vector3[] P)> teile)
    {
        var l = new Netz();
        foreach (var (h, p) in teile)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3) { l.Add(p[h.Idx[i]], p[h.Idx[i + 1]], p[h.Idx[i + 2]]); }
        }
        return l;
    }

    private static float Erster(Netz netz, Vector3 o, Vector3 d, float weit)
    {
        var best = float.MaxValue;
        var kand = new HashSet<int>();
        var schritte = (int)MathF.Ceiling(weit / (Netz.Zelle * 0.5f));
        for (var s = 0; s <= schritte; s++)
        {
            if (netz.Z.TryGetValue(Netz.Z3(o + (d * Math.Min(weit, s * Netz.Zelle * 0.5f))), out var l)) { kand.UnionWith(l); }
        }
        foreach (var di in kand)
        {
            var (a, b, c) = netz.D[di];
            var e1 = b - a;
            var e2 = c - a;
            var pv = d.Cross(e2);
            var det = e1.Dot(pv);
            if (MathF.Abs(det) < 1e-12f) { continue; }
            var inv = 1f / det;
            var tv = o - a;
            var uu = tv.Dot(pv) * inv;
            if (uu < 0f || uu > 1f) { continue; }
            var qv = tv.Cross(e1);
            var vv = d.Dot(qv) * inv;
            if (vv < 0f || uu + vv > 1f) { continue; }
            var t = e2.Dot(qv) * inv;
            if (t > 0.0005f && t < best) { best = t; }
        }
        return best;
    }
}
