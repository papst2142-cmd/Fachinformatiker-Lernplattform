// A 1.63.0 (Weisung P12-879/P12-895, Kleidung ins Spiel): Haut-Regel der Kleidungswelle (KW-02..KW-04, Hautregel v8 der
// abgenommenen KW-Proben, Blender-Werkzeug probe.py) fuer die Bau-Werkzeug-Kleidung "kw" (Anzug, Hemd, Jacke, Bluse mit Rock,
// Hosenanzug, Kleid). Laeuft nur beim Bau (FigurBau), nie im Spiel. Feste Werte wie die KW-Pruefung (alle3.sh):
//  a) STRAHL: eine Haut-Ecke (alle Knochen ausser Head) gilt als bedeckt, wenn ein Strahl in Normalenrichtung (Start 2 mm innen)
//     bis 7 cm Stoff trifft; am Hals (neck_01) nur bis 8 mm (HALSLANG, A 1.63.0 P12-897: sonst fiel der Nacken bis weit ueber dem
//     Kragen weg und hinten ueber dem Kragen entstand ein dunkles Band)
//  c) ROCKROHR: Ecken an Oberschenkel/Becken (ohne Rock auch Wade, A 1.65.0 P12-957), deren Strahl waagrecht von der Koerperachse bis 20 cm Stoff trifft, sind bedeckt;
//     unter dem Rock (bis 14 cm ueber seinem tiefsten Saum) wird die Haut von Oberschenkel und Wade nie geschnitten, sondern
//     bis 3 cm eingezogen (je nach Rocktiefe darunter)
//  b) INSEL: freie Haut-Inseln am Rumpf unter 400 Ecken und an den Beinen unter 20 Ecken gelten als bedeckt
//  d) HAUTRAND: bedeckte Haut naeher als 6 cm an freier Haut bleibt (Hals 1,5 cm, Oberschenkel bei Rock/Kleid 18 cm) und wird
//     bis 6 mm nach innen gezogen
//  e) UNTERARM (A 1.65.0, P12-940 Punkt 1): bedeckter Unterarm bleibt ganz (bis zum Ellbogen) und wird RandZug nach innen gezogen
// Ein Dreieck bleibt nur, wenn alle drei Ecken bleiben (wie der Haut-Schnitt der anderen Kleidung).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHautKw
{
    public const float Strahl = 0.07f, HalsLang = 0.008f, Rohr = 0.2f, RksBis = 0.14f, Einzug = 0.03f;
    public const float HautRand = 0.06f, HalsRand = 0.015f, HautRandBeinRock = 0.18f, RandZug = 0.006f;
    public const int Insel = 400, InselBein = 20;

    /// <summary>A 1.68.0 (Nico 19.12., Haut am Revers beim Rennen): beim Hosenanzug sah man im Schlitz zwischen Top und Revers
    /// Hautspitzen der Schulter (clavicle/spine_03, Hautrand 6 cm blieb stehen). Dort Hautrand nur 2 cm. Nur Hosenanzug (andere Outfits
    /// nicht geprueft). Schalter B2VRANDSCHULTER=alt = 6 cm (Gegenprobe).</summary>
    public const float HautRandSchulterHosenanzug = 0.02f;

    public static bool RandSchulterAlt => System.Environment.GetEnvironmentVariable("B2VRANDSCHULTER") == "alt";

    /// <summary>Nur fuer Vergleich/Gegenprobe (Schalter B2VHOSENROHR=aus): Rohr ohne Wade (Stand vor P12-957).</summary>
    public static bool HosenRohrAus => System.Environment.GetEnvironmentVariable("B2VHOSENROHR") == "aus";

    /// <summary>Stoff der Kleidung als Dreiecke in Ruhe (mit Gitter fuer Strahlen).</summary>
    public sealed class Stoff
    {
        private const float Z = 0.04f;
        private readonly List<(Vector3 A, Vector3 B, Vector3 C)> _d = [];
        public readonly List<string> Teil = [];
        public float RockMinY = float.PositiveInfinity;

        /// <summary>Tiefste Stelle der Kleidung ohne Schuhe und Rock (Hosensaum bei langer Hose).</summary>
        public float SaumMinY = float.PositiveInfinity;
        private readonly Dictionary<(int, int, int), List<int>> _g = [];

        public Stoff(Skeleton3D sk, IEnumerable<MeshInstance3D> outfit)
        {
            foreach (var o in outfit)
            {
                foreach (var h in FigurNetz.HautVon(sk, o, null))
                {
                    var v = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                    for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                    {
                        var (a, b, c) = (v[h.Idx[i]], v[h.Idx[i + 1]], v[h.Idx[i + 2]]);
                        var n = _d.Count;
                        _d.Add((a, b, c));
                        Teil.Add(o.Name.ToString());
                        if (o.Name.ToString().EndsWith("_Rock", StringComparison.Ordinal)) { RockMinY = Math.Min(RockMinY, Math.Min(a.Y, Math.Min(b.Y, c.Y))); }
                        else if (!o.Name.ToString().EndsWith("_Schuhe", StringComparison.Ordinal)) { SaumMinY = Math.Min(SaumMinY, Math.Min(a.Y, Math.Min(b.Y, c.Y))); }
                        var lo = a.Min(b).Min(c);
                        var hi = a.Max(b).Max(c);
                        for (var x = Zelle(lo.X); x <= Zelle(hi.X); x++)
                        {
                            for (var y = Zelle(lo.Y); y <= Zelle(hi.Y); y++)
                            {
                                for (var z = Zelle(lo.Z); z <= Zelle(hi.Z); z++)
                                {
                                    if (!_g.TryGetValue((x, y, z), out var l)) { _g[(x, y, z)] = l = []; }
                                    l.Add(n);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static int Zelle(float f) => (int)Mathf.Floor(f / Z);

        public int Dreiecke => _d.Count;

        public bool Trifft(Vector3 p, Vector3 r, float len) => Treffer(p, r, len) >= 0;

        /// <summary>Naechster Treffer des Strahls p + t*r (0 &lt;= t &lt;= len), beide Seiten der Dreiecke, sonst -1.</summary>
        public int Treffer(Vector3 p, Vector3 r, float len) => Treffer(p, r, len, out _);

        /// <summary>Wie <see cref="Treffer(Vector3, Vector3, float)"/>, dazu der Abstand zum Treffer (A 1.65.0, Unterarm im Aermel fuellen).</summary>
        public int Treffer(Vector3 p, Vector3 r, float len, out float bestT)
        {
            bestT = float.PositiveInfinity;
            var best = -1;
            var e = p + (r * len);
            var lo = p.Min(e);
            var hi = p.Max(e);
            var gesehen = new HashSet<int>();
            for (var x = Zelle(lo.X); x <= Zelle(hi.X); x++)
            {
                for (var y = Zelle(lo.Y); y <= Zelle(hi.Y); y++)
                {
                    for (var z = Zelle(lo.Z); z <= Zelle(hi.Z); z++)
                    {
                        if (!_g.TryGetValue((x, y, z), out var l)) { continue; }
                        foreach (var n in l)
                        {
                            if (!gesehen.Add(n)) { continue; }
                            var (a, b, c) = _d[n];
                            var e1 = b - a;
                            var e2 = c - a;
                            var h = r.Cross(e2);
                            var det = e1.Dot(h);
                            if (Math.Abs(det) < 1e-12f) { continue; }
                            var f = 1f / det;
                            var s = p - a;
                            var u = f * s.Dot(h);
                            if (u < 0f || u > 1f) { continue; }
                            var q = s.Cross(e1);
                            var w = f * r.Dot(q);
                            if (w < 0f || u + w > 1f) { continue; }
                            var t = f * e2.Dot(q);
                            if (t >= 0f && t <= len && t < bestT) { bestT = t; best = n; }
                        }
                    }
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Haut einer KW-Kleidung: <paramref name="m"/> Koerpernetz (Ruhe), <paramref name="mitRock"/> = Rock oder Kleid (Oberschenkel-Rand
    /// 18 cm). Rueckgabe: neues Netz (nur die bleibenden Dreiecke, eingezogene Ecken verschoben) und Zahlen fuer den Bericht.
    /// </summary>
    public static (ArrayMesh Netz, string Bericht) Schneiden(Skeleton3D sk, MeshInstance3D m, Stoff stoff, bool mitRock, bool strumpf = false)
    {
        var neu = new ArrayMesh();
        var bericht = new List<string>();
        var hk = FigurNetz.HautVon(sk, m, null);
        var schulterEng = !RandSchulterAlt && stoff.Teil.Any(t => t.Contains("_Hosenanzug_", StringComparison.Ordinal));
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            var h = hk[k];
            var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var nn = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            var n = vv.Length;
            var bn = new string[n];
            for (var v = 0; v < n; v++) { bn[v] = h.St == 0 ? "" : sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]); }
            var bedeckt = new bool[n];
            var einz = new Dictionary<int, float>();
            int a = 0, c = 0, ce = 0, b = 0, d = 0;
            // a) Strahl
            for (var v = 0; v < n; v++)
            {
                if (bn[v] == "Head") { continue; }
                var nr = nn[v].Normalized();
                bedeckt[v] = stoff.Trifft(vv[v] - (nr * 0.002f), nr, bn[v] == "neck_01" ? HalsLang : Strahl);
                if (bedeckt[v]) { a++; }
            }
            // c) Rockrohr mit Einzug unter dem Rock
            var rksY = (float.IsPositiveInfinity(stoff.RockMinY) ? 0f : stoff.RockMinY) + RksBis;
            for (var v = 0; v < n; v++)
            {
                var b0 = bn[v];
                var bein = b0.StartsWith("thigh", StringComparison.Ordinal) || b0.StartsWith("calf", StringComparison.Ordinal);
                if (bedeckt[v] && !(bein && vv[v].Y < rksY)) { continue; }
                // A 1.65.0 (Weisung P12-957 N2/N3): ohne Rock auch die Wade; weite lange Hosen (Frau Hosenanzug/Jacke) liegen weiter als
                // der Strahl (7 cm) von der Wade weg, die Haut darunter blieb ganz stehen und stach beim Kriechen/Knien durch die Hose
                // die untersten 2 x HautRand ueber dem Saum bleiben frei (Strumpf am Knoechel, FigurStrumpf, haelt ueber den Hautrand die Haut
                // am Fuss; voller Bau 16.12.: bei Frau Jacke fiel sonst die ganze Wade weg)
                var wade = !mitRock && b0.StartsWith("calf", StringComparison.Ordinal) && !HosenRohrAus && vv[v].Y > stoff.SaumMinY + (2f * HautRand);
                if (!(wade || b0.StartsWith("thigh", StringComparison.Ordinal) || b0.StartsWith("pelvis", StringComparison.Ordinal))) { continue; }
                var hz = new Vector3(vv[v].X, 0f, vv[v].Z);
                if (hz.LengthSquared() < 1e-8f) { continue; }
                var rr = hz.Normalized();
                var t = stoff.Treffer(vv[v], rr, Rohr);
                if (t < 0 || (wade && stoff.Teil[t].EndsWith("_Schuhe", StringComparison.Ordinal))) { continue; }
                if (bein && stoff.Teil[t].EndsWith("_Rock", StringComparison.Ordinal))
                {
                    var z = 0;
                    while (z < 8 && stoff.Trifft(vv[v] - new Vector3(0f, 0.01f * (z + 1), 0f), rr, Rohr)) { z++; }
                    einz[v] = z / 8f;
                    bedeckt[v] = false;
                    ce++;
                }
                else { bedeckt[v] = true; c++; }
            }
            // A 1.65.0 (P12-957 N2/N3): mit Strumpf (FigurStrumpf.Traegt) bleibt die Wade bis 2 x HautRand ueber dem tiefsten Saum immer stehen (Strumpf am
            // Knoechel, FigurStrumpf); dort darf in Bewegung zwischen Hose und Schuh nichts offen sein (Bau 16.12.: bei Frau Jacke war die
            // Wade ganz bedeckt und fiel samt Fuss weg)
            if (strumpf && !mitRock && !HosenRohrAus)
            {
                for (var v = 0; v < n; v++)
                {
                    if (bn[v].StartsWith("calf", StringComparison.Ordinal) && vv[v].Y <= stoff.SaumMinY + (2f * HautRand)) { bedeckt[v] = false; }
                }
            }
            // b) Inseln (Kanten und Naht-Doppelecken verbinden)
            var nb = new List<int>[n];
            for (var v = 0; v < n; v++) { nb[v] = []; }
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                for (var e = 0; e < 3; e++)
                {
                    var x = h.Idx[i + e];
                    var y = h.Idx[i + ((e + 1) % 3)];
                    nb[x].Add(y);
                    nb[y].Add(x);
                }
            }
            var dup = new Dictionary<(long, long, long), List<int>>();
            for (var v = 0; v < n; v++)
            {
                var key = ((long)Math.Round(vv[v].X * 1e5), (long)Math.Round(vv[v].Y * 1e5), (long)Math.Round(vv[v].Z * 1e5));
                if (!dup.TryGetValue(key, out var l)) { dup[key] = l = []; }
                l.Add(v);
            }
            foreach (var g in dup.Values)
            {
                for (var j = 1; j < g.Count; j++) { nb[g[0]].Add(g[j]); nb[g[j]].Add(g[0]); }
            }
            var ges = new bool[n];
            for (var s0 = 0; s0 < n; s0++)
            {
                if (bedeckt[s0] || ges[s0]) { continue; }
                var st = new Stack<int>();
                st.Push(s0);
                ges[s0] = true;
                var komp = new List<int>();
                while (st.Count > 0)
                {
                    var u = st.Pop();
                    komp.Add(u);
                    foreach (var w in nb[u])
                    {
                        if (!bedeckt[w] && !ges[w]) { ges[w] = true; st.Push(w); }
                    }
                }
                var rumpf = komp.Count(u => bn[u].StartsWith("spine", StringComparison.Ordinal) || bn[u].StartsWith("clavicle", StringComparison.Ordinal) || bn[u].StartsWith("upperarm", StringComparison.Ordinal) || bn[u].StartsWith("pelvis", StringComparison.Ordinal)) > komp.Count / 2f;
                var beinK = komp.Count(u => bn[u].StartsWith("thigh", StringComparison.Ordinal) || bn[u].StartsWith("calf", StringComparison.Ordinal)) > komp.Count / 2f;
                if ((rumpf && komp.Count < Insel) || (beinK && komp.Count < InselBein))
                {
                    foreach (var u in komp) { bedeckt[u] = true; }
                    b += komp.Count;
                }
            }
            // d) Hautrand mit Randzug
            var zug = new Dictionary<int, float>();
            var frei = Enumerable.Range(0, n).Where(v => !bedeckt[v]).ToList();
            const float Gz = 0.06f;
            var gitter = new Dictionary<(int, int, int), List<int>>();
            (int, int, int) Kz(Vector3 p) => ((int)Mathf.Floor(p.X / Gz), (int)Mathf.Floor(p.Y / Gz), (int)Mathf.Floor(p.Z / Gz));
            foreach (var v in frei)
            {
                var kk = Kz(vv[v]);
                if (!gitter.TryGetValue(kk, out var l)) { gitter[kk] = l = []; }
                l.Add(v);
            }
            float Naechste(Vector3 p, float bis)
            {
                var best = float.PositiveInfinity;
                var r = (int)Math.Ceiling(bis / Gz);
                var (x, y, z) = Kz(p);
                for (var i = -r; i <= r; i++)
                {
                    for (var j = -r; j <= r; j++)
                    {
                        for (var q = -r; q <= r; q++)
                        {
                            if (!gitter.TryGetValue((x + i, y + j, z + q), out var l)) { continue; }
                            foreach (var w in l) { best = Math.Min(best, (vv[w] - p).Length()); }
                        }
                    }
                }
                return best;
            }
            var neuB = (bool[])bedeckt.Clone();
            for (var v = 0; v < n && frei.Count > 0; v++)
            {
                if (!bedeckt[v]) { continue; }
                var hri = bn[v] == "neck_01" ? HalsRand : mitRock && bn[v].StartsWith("thigh", StringComparison.Ordinal) ? HautRandBeinRock : (schulterEng && (bn[v].StartsWith("clavicle", StringComparison.Ordinal) || bn[v] == "spine_03")) ? HautRandSchulterHosenanzug : HautRand;
                var best = Naechste(vv[v], hri);
                if (best < hri)
                {
                    neuB[v] = false;
                    d++;
                    zug[v] = RandZug * Math.Min(1f, best / hri);
                }
            }
            bedeckt = neuB;
            // A 1.65.0 (Weisung P12-940 Punkt 1, Pruefszene "Aermel hohl"): der Unterarm bleibt unter dem Aermel ganz (bis zum
            // Ellbogen) und wird wie der Hautrand RandZug nach innen gezogen. Bis dahin blieb nur der Rand bis HautRand (6 cm) hinter der
            // Hand; beim Joggen sah man hinter der Hand in einen leeren Aermel
            for (var v = 0; v < n; v++)
            {
                if (!bedeckt[v] || !bn[v].StartsWith("lowerarm", StringComparison.Ordinal)) { continue; }
                bedeckt[v] = false;
                zug[v] = RandZug;
                d++;
            }
            // Verschieben (Normalen bleiben): Einzug unter dem Rock, dann Randzug
            var vneu = (Vector3[])vv.Clone();
            foreach (var (v, f) in einz) { vneu[v] -= nn[v].Normalized() * Einzug * f; }
            foreach (var (v, z) in zug) { vneu[v] -= nn[v].Normalized() * z; }
            ar[(int)Mesh.ArrayType.Vertex] = vneu;
            var li = new List<int>();
            for (var t = 0; t + 2 < h.Idx.Length; t += 3)
            {
                if (!bedeckt[h.Idx[t]] && !bedeckt[h.Idx[t + 1]] && !bedeckt[h.Idx[t + 2]]) { li.Add(h.Idx[t]); li.Add(h.Idx[t + 1]); li.Add(h.Idx[t + 2]); }
            }
            FigurNetz.Kompakt(ar, [.. li]);
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
            neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            bericht.Add($"ecken {n} a-strahl {a} c-rohr {c} c-einzug {ce} b-insel {b} d-rand {d} randzug {zug.Count} dreiecke {h.Idx.Length / 3} -> {li.Count / 3}");
        }
        return (neu, string.Join("; ", bericht));
    }
}
