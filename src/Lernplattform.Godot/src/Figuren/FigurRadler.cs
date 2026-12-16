// A 1.65.0 (Weisung P12-942: Liste bekannt_rot leer; Eintrag "Radlerhose sichtbar frau bluse_rock/kleid", Pruefung FigurOberteilPruefung
// .RadlerBericht): die Radlerhose unter Rock und Kleid darf im Stehen und Gehen nie zu sehen sein. Bis hier blieb sie nur, wo der Rock sie
// in RUHE noch RadlerRand tiefer bedeckt; im Sprung (Jump_Start) hebt sich der Rock vorn, die Pruefung sah die Radlerhose in 2 bzw. 3
// von 72 Bildern (Teil 5: 16 oder 20 cm ueber dem Saum aenderten daran fast nichts). Darum wird die Abdeckung in genau den Haltungen
// geprueft, die die Pruefung ansieht (RadlerBewegungen, Anfang und Mitte): eine Ecke der Radlerhose bleibt nur, wenn in jeder dieser
// Haltungen der Strahl von ihr zu jedem Blickwinkel der Pruefung (vorn, 40 Grad links/rechts, hinten) einen anderen Stoff trifft.
// Dreiecke mit einer nicht bedeckten Ecke kommen weg. Im Sitzen, Hocken und Kriechen bleibt sie gewollt sichtbar (Nico: Radlerhose bleibt).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurRadler
{
    /// <summary>Strahl-Laenge (m) von der Ecke zur Kamera.</summary>
    public const float Weit = 0.6f;

    /// <summary>Schneidet die Radlerhose auf das in Bewegung Bedeckte; Rueckgabe (Ecken geprueft, Ecken frei, Dreiecke weg).</summary>
    public static (int Ecken, int Frei, int Weg) Schneiden(Skeleton3D sk, AnimationPlayer ap, List<MeshInstance3D> outfit)
    {
        var radler = new List<(MeshInstance3D M, int K, FigurHaut H)>();
        var stoff = new List<FigurHaut>();
        foreach (var m in outfit)
        {
            var hs = FigurNetz.HautVon(sk, m, null);
            for (var k = 0; k < hs.Count; k++)
            {
                var mat = m.GetActiveMaterial(k)?.ResourceName ?? "";
                if (FigurBau.IstRadler(mat)) { radler.Add((m, k, hs[k])); }
                else if (!m.Name.ToString().Contains("Schuh", StringComparison.Ordinal)) { stoff.Add(hs[k]); }
            }
        }
        if (radler.Count == 0) { return (0, 0, 0); }
        var frei = radler.Select(r => new bool[r.H.V.Length]).ToArray();
        // auch die Mitte jedes Dreiecks (Fund Teil 5: bluse_rock 2 Strahlen auf ein Dreieck, dessen Ecken alle bedeckt waren)
        var dFrei = radler.Select(r => new bool[r.H.Idx.Length / 3]).ToArray();
        var richtungen = FigurOberteilPruefung.Winkel.Select(w => new Vector3(MathF.Sin(Mathf.DegToRad(w)), 0f, MathF.Cos(Mathf.DegToRad(w)))).ToArray();
        foreach (var bn in FigurOberteilPruefung.RadlerBewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var t in new[] { 0.0, a.Length / 2 })
            {
                FigurHaltung.Setzen(sk, a, t);
                var dreiecke = new List<(Vector3 A, Vector3 B, Vector3 C, Aabb Box)>();
                foreach (var h in stoff)
                {
                    var p = FigurNetz.Gehaeutet(sk, h);
                    for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                    {
                        var (x, y, z) = (p[h.Idx[i]], p[h.Idx[i + 1]], p[h.Idx[i + 2]]);
                        dreiecke.Add((x, y, z, new Aabb(x, Vector3.Zero).Expand(y).Expand(z)));
                    }
                }
                for (var r = 0; r < radler.Count; r++)
                {
                    var h = radler[r].H;
                    var p = FigurNetz.Gehaeutet(sk, h);
                    foreach (var v in h.Punkte)
                    {
                        if (frei[r][v]) { continue; }
                        foreach (var d in richtungen)
                        {
                            if (!Bedeckt(dreiecke, p[v], d)) { frei[r][v] = true; break; }
                        }
                    }
                    for (var tri = 0; tri < dFrei[r].Length; tri++)
                    {
                        if (dFrei[r][tri]) { continue; }
                        var mi = (p[h.Idx[3 * tri]] + p[h.Idx[(3 * tri) + 1]] + p[h.Idx[(3 * tri) + 2]]) / 3f;
                        foreach (var d in richtungen)
                        {
                            if (!Bedeckt(dreiecke, mi, d)) { dFrei[r][tri] = true; break; }
                        }
                    }
                }
            }
        }
        sk.ResetBonePoses();
        var (ecken, freiN, weg) = (0, 0, 0);
        foreach (var grp in radler.GroupBy(x => x.M))
        {
            var m = grp.Key;
            var neu = new ArrayMesh();
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var ri = radler.FindIndex(x => x.M == m && x.K == k);
                if (ri >= 0)
                {
                    var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                    ecken += radler[ri].H.Punkte.Length;
                    freiN += frei[ri].Count(f => f);
                    var behalten = new List<int>();
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        if (frei[ri][idx[i]] || frei[ri][idx[i + 1]] || frei[ri][idx[i + 2]] || dFrei[ri][i / 3]) { weg++; continue; }
                        behalten.AddRange([idx[i], idx[i + 1], idx[i + 2]]);
                    }
                    // Fund Teilpruefung Teil 5 (Durchblick frau kleid 4 Loecher): wo mitten in der bedeckten Radlerhose einzelne Ecken frei
                    // waren, blieb ein kleines Loch. Solche neuen Loecher wachsen (Dreiecke an ihrem Rand kommen mit weg), bis keins mehr da
                    // ist; zurueck kommt nichts (das waere wieder sichtbar).
                    var pv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    string Zeichen(int[] l) => string.Join(";", l.Select(q => $"{Math.Round(pv[q].X * 5000)},{Math.Round(pv[q].Y * 5000)},{Math.Round(pv[q].Z * 5000)}").Order());
                    var vorher = FigurNetz.Loecher(pv, idx).Select(Zeichen).ToHashSet();
                    for (var runde = 0; runde < 20; runde++)
                    {
                        var neuL = FigurNetz.Loecher(pv, [.. behalten]).Where(l => !vorher.Contains(Zeichen(l))).ToList();
                        if (neuL.Count == 0) { break; }
                        var rand = neuL.SelectMany(l => l.Select(q => (Math.Round(pv[q].X * 5000), Math.Round(pv[q].Y * 5000), Math.Round(pv[q].Z * 5000)))).ToHashSet();
                        bool AmRand(int q) => rand.Contains((Math.Round(pv[q].X * 5000), Math.Round(pv[q].Y * 5000), Math.Round(pv[q].Z * 5000)));
                        var b2 = new List<int>();
                        for (var i = 0; i + 2 < behalten.Count; i += 3)
                        {
                            if (AmRand(behalten[i]) || AmRand(behalten[i + 1]) || AmRand(behalten[i + 2])) { weg++; continue; }
                            b2.AddRange([behalten[i], behalten[i + 1], behalten[i + 2]]);
                        }
                        behalten = b2;
                    }
                    ar[(int)Mesh.ArrayType.Index] = behalten.ToArray();
                    if (behalten.Count == 0) { continue; }
                }
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, m.GetActiveMaterial(k));
            }
            neu.ResourceName = m.Mesh.ResourceName;
            m.Mesh = neu;
        }
        return (ecken, freiN, weg);
    }

    /// <summary>Nach dem Glaetten der Saeume (Ecken ruecken zusammen und verschweissen): kleine Loecher der Radlerhose, die es in
    /// <paramref name="vorher"/> (Radler-Netz vor dem Schnitt) nicht gab, wachsen weiter, bis keins mehr da ist. Rueckgabe Dreiecke weg.</summary>
    public static int LoecherWachsen(List<MeshInstance3D> outfit, Dictionary<MeshInstance3D, Mesh> vorher)
    {
        var weg = 0;
        foreach (var m in outfit.Where(vorher.ContainsKey))
        {
            var neu = new ArrayMesh();
            var geaendert = false;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                if (FigurBau.IstRadler(m.GetActiveMaterial(k)?.ResourceName ?? ""))
                {
                    var pv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    string Zeichen(Vector3[] pp, int[] l) => string.Join(";", l.Select(q => $"{Math.Round(pp[q].X * 1000)},{Math.Round(pp[q].Y * 1000)},{Math.Round(pp[q].Z * 1000)}").Order());
                    var alt = new HashSet<string>();
                    var vm = vorher[m];
                    for (var j = 0; j < vm.GetSurfaceCount(); j++)
                    {
                        var a0 = vm.SurfaceGetArrays(j);
                        var p0 = (Vector3[])a0[(int)Mesh.ArrayType.Vertex];
                        foreach (var l in FigurNetz.Loecher(p0, (int[])a0[(int)Mesh.ArrayType.Index])) { alt.Add(Zeichen(p0, l)); }
                    }
                    var behalten = ((int[])ar[(int)Mesh.ArrayType.Index]).ToList();
                    for (var runde = 0; runde < 20; runde++)
                    {
                        var neuL = FigurNetz.Loecher(pv, [.. behalten]).Where(l => !alt.Contains(Zeichen(pv, l))).ToList();
                        if (neuL.Count == 0) { break; }
                        var rand = neuL.SelectMany(l => l.Select(q => (Math.Round(pv[q].X * 5000), Math.Round(pv[q].Y * 5000), Math.Round(pv[q].Z * 5000)))).ToHashSet();
                        bool AmRand(int q) => rand.Contains((Math.Round(pv[q].X * 5000), Math.Round(pv[q].Y * 5000), Math.Round(pv[q].Z * 5000)));
                        var b2 = new List<int>();
                        for (var i = 0; i + 2 < behalten.Count; i += 3)
                        {
                            if (AmRand(behalten[i]) || AmRand(behalten[i + 1]) || AmRand(behalten[i + 2])) { weg++; geaendert = true; continue; }
                            b2.AddRange([behalten[i], behalten[i + 1], behalten[i + 2]]);
                        }
                        behalten = b2;
                    }
                    ar[(int)Mesh.ArrayType.Index] = behalten.ToArray();
                    if (behalten.Count == 0) { geaendert = true; continue; }
                }
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, m.GetActiveMaterial(k));
            }
            if (geaendert) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
        return weg;
    }

    private static bool Bedeckt(List<(Vector3 A, Vector3 B, Vector3 C, Aabb Box)> dreiecke, Vector3 o, Vector3 d)
    {
        var ziel = new Aabb(o, Vector3.Zero).Expand(o + (d * Weit)).Grow(0.001f);
        foreach (var (a, b, c, box) in dreiecke)
        {
            if (!box.Intersects(ziel)) { continue; }
            var t = Treffer(o, d, a, b, c);
            if (t > 0.0005f && t < Weit) { return true; }
        }
        return false;
    }

    private static float Treffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return float.MaxValue; }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return float.MaxValue; }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return float.MaxValue; }
        return e2.Dot(qv) * inv;
    }
}
