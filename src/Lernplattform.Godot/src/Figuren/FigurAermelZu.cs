// A 1.65.0 (Weisung P12-940 Punkt 1, Pruefszene "Aermel hohl", Weg c vom Haupt-Thread "A 1.65.0 Teil 5" am 15.12.2026): Abschluss im
// Aermel. Seit A 1.63.0 sah man beim Joggen (Arm angewinkelt, Blick in die Aermeloeffnung) hinter der Hand tief in den Aermel: die Aermel
// sind viel weiter als der Arm (Mann bis 4,2 cm), auch mit ganzem Unterarm (FigurBau.Aermeltiefe) bleibt zwischen Arm und Aermel ein
// tiefer Spalt. Je langem Aermel (Kleidung am Unterarm bis ueber die Haelfte der Unterarm-Achse) kommt ein Ring aus dem Stoff des Aermels
// Tiefe hinter dem Buendchen dazu: aussen knapp innerhalb des Aermels, innen knapp unter der Haut des Unterarms, Vorderseite zur Hand.
// Von aussen sieht man ihn nie; beim Blick in den Aermel sieht man Stoff statt eines leeren Schlauchs. Der Ring ist ein eigenes Teil
// "<Grund>_AermelZu" mit den Gewichten des Aermels (bewegt sich mit ihm); Pruefungen, die den Aermel vermessen (Durchstich Arm, Saum),
// lassen ihn aus (IstRing). Laeuft nur beim Bau (FigurBau), nie im Spiel.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurAermelZu
{
    /// <summary>Namensendung des Rings (auch in der Fernfassung "..._AermelZu_fern").</summary>
    public const string Endung = "_AermelZu";

    /// <summary>So weit (m) hinter dem Buendchen (Richtung Ellbogen) sitzt der Ring.</summary>
    public const float Tiefe = 0.025f;

    /// <summary>So weit (m) innerhalb des Aermels liegt der aeussere Rand.</summary>
    public const float AussenZugabe = 0.0015f;

    /// <summary>So weit (m) unter der Haut liegt der innere Rand.</summary>
    public const float InnenZugabe = 0.003f;

    /// <summary>Laengs der Achse zaehlen Ecken bis so weit (m) vor und hinter dem Ring.</summary>
    public const float Band = 0.015f;

    /// <summary>Ecken je Rand.</summary>
    public const int Teile = 24;

    public static bool IstRing(string name) => name.Contains(Endung, StringComparison.Ordinal) || FigurFutterDeckel.IstDeckel(name);

    /// <summary>Weisung P12-941/946: Ring c nur als Schalter B2VAERMELZU=an (nicht gewaehlt).</summary>
    public static readonly bool RingAn = System.Environment.GetEnvironmentVariable("B2VAERMELZU") == "an";

    /// <summary>Weisung P12-946: Weg a "Buendchen enger" fest; B2VBUENDCHEN=aus nur zum Vergleich (Versuch 1).</summary>
    public static readonly bool EngAn = System.Environment.GetEnvironmentVariable("B2VBUENDCHEN") != "aus";

    /// <summary>Probe a: so lang (m) ist das Stueck vor dem Buendchen, das zum Handgelenk gezogen wird.</summary>
    public const float EngLaenge = 0.03f;

    /// <summary>Probe a: so weit (m) bleibt der innerste Stoff ueber der Haut (wie der kleinste Mindestabstand des Anpassers).</summary>
    public const float EngAbstand = 0.003f;

    /// <summary>Probe a: Uebergang (m) vor dem engen Stueck vom alten Aermel zum Buendchen.</summary>
    public const float EngUebergang = 0.03f;

    /// <summary>Probe a: aeussere Lagen behalten diesen Anteil ihres Abstands zur innersten Lage.</summary>
    public const float EngLage = 0.3f;

    /// <summary>Probe a: das Buendchen nimmt die Gewichte der Haut am Handgelenk mit (Schalter B2VBUENDCHENGEW, Vorgabe an; "aus" zum Vergleich).</summary>
    /// <summary>Probe a: Breite (m) des Rings laengs der Achse, ueber den die Haut-Gewichte gemittelt werden.</summary>
    public const float RingBreite = 0.01f;

    /// <summary>Probe a: Runden, in denen der Buendchenrand laengs der Achse geglaettet wird.</summary>
    public const int KanteRunden = 3;

    public static readonly bool EngAlt = System.Environment.GetEnvironmentVariable("B2VBUENDCHENALT") == "an";

    public static readonly bool EngGewichte = System.Environment.GetEnvironmentVariable("B2VBUENDCHENGEW") != "aus";

    /// <summary>
    /// Buendchen je Arm (Ruhelage): Achse ab dem Ellbogen (lowerarm) zur Hand und Lage B laengs der Achse = 98 %-Punkt der Kleidungs-Ecken
    /// am Unterarm dieser Seite; nur wenn der Aermel mindestens den halben Unterarm deckt (langer Aermel).
    /// </summary>
    public static Dictionary<string, (Vector3 E, Vector3 D, float B)> Buendchen(Skeleton3D sk, List<MeshInstance3D> kleidung)
    {
        var achse = new Dictionary<string, (Vector3 E, Vector3 D, float B)>();
        var ruhe = kleidung.Where(o => !IstRing(o.Name)).Select(o => (O: o, H: FigurNetz.HautVon(sk, o, null))).Select(x => (x.O, x.H, P: x.H.Select(h => FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest)).ToList())).ToList();
        foreach (var seite in new[] { "l", "r" })
        {
            var e = sk.GetBoneGlobalRest(sk.FindBone($"lowerarm_{seite}")).Origin;
            var dv = sk.GetBoneGlobalRest(sk.FindBone($"hand_{seite}")).Origin - e;
            var d = dv.Normalized();
            var ts = new List<float>();
            foreach (var (_, hs, ps) in ruhe)
            {
                for (var k = 0; k < hs.Count; k++)
                {
                    foreach (var v in hs[k].Punkte)
                    {
                        var bn = sk.GetBoneName(hs[k].Knochen[hs[k].Bo[(v * hs[k].St) + FigurNetz.Staerkster(hs[k], v)]]);
                        if (FigurNetz.Gruppe(bn) == "unterarm" && bn.EndsWith("_" + seite, StringComparison.Ordinal)) { ts.Add((ps[k][v] - e).Dot(d)); }
                    }
                }
            }
            if (ts.Count < 20) { continue; }
            ts.Sort();
            var b = ts[(int)Math.Floor((ts.Count - 1) * 0.98)];
            if (b >= 0.5f * dv.Length()) { achse[seite] = (e, d, b); }
        }
        return achse;
    }

    /// <summary>
    /// Probe a (P12-941 Punkt 2, Buendchen enger): jede Ecke der Kleidung an Unterarm oder Hand einer Seite, die laengs der Unterarm-Achse
    /// in den letzten EngLaenge vor dem Buendchen liegt, wird radial zur Achse gezogen: Ziel = Haut (Strahl von der Achse) + EngAbstand,
    /// aeussere Lagen (Sakko ueber dem Hemd) + EngLage ihres Abstands zur innersten Lage; gleitend von 0 (EngLaenge vor dem Buendchen)
    /// bis ganz (am Buendchen). Nur enger, nie weiter. Ecken an Naehten (gleiche Lage) bekommen dieselbe Verschiebung.
    /// </summary>
    public static void Enger(Skeleton3D sk, List<MeshInstance3D> outfit, Mesh haut, Skin hautSkin, string kleidung, Action<string> melde)
    {
        var teile = outfit.Where(o => !IstRing(o.Name)).ToList();
        if (teile.Count == 0) { return; }
        var ruhe = teile.Select(o => (O: o, H: FigurNetz.HautVon(sk, o, null))).Select(x => (x.O, x.H, P: x.H.Select(h => FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest)).ToList())).ToList();
        var achse = Buendchen(sk, teile);
        var bewegt = 0;
        var zacken = 0;
        var gewichte = 0;
        var kante = 0;
        var maxMm = 0f;
        // je Seite, Scheibe laengs (5 mm) und Richtung (Teile): Haut (groesster Abstand zur Achse) und innerster Stoff
        var hautR = new Dictionary<(string, int, int), float>();
        var stoffR = new Dictionary<(string, int, int), float>();
        (string S, int Z, int F, float R)? Ort(string seite, Vector3 p)
        {
            if (!achse.TryGetValue(seite, out var ax)) { return null; }
            var q = p - ax.E;
            var tt = q.Dot(ax.D);
            if (tt < ax.B - EngLaenge - EngUebergang - 0.01f || tt > ax.B + 0.03f) { return null; }
            var e1 = ax.D.Cross(Math.Abs(ax.D.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
            var e2 = ax.D.Cross(e1).Normalized();
            var rad = q - (ax.D * tt);
            var w = Mathf.Atan2(rad.Dot(e2), rad.Dot(e1));
            return (seite, (int)Mathf.Floor(tt / 0.005f), ((int)Mathf.Floor((w < 0f ? w + Mathf.Tau : w) / Mathf.Tau * Teile)) % Teile, rad.Length());
        }
        string? SeiteVon(string bn, params string[] gruppen) => gruppen.Contains(FigurNetz.Gruppe(bn)) ? (bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : bn.EndsWith("_r", StringComparison.Ordinal) ? "r" : null) : null;
        var hautGew = new List<(string S, Vector3 P, Dictionary<string, float> G)>();
        foreach (var h in FigurNetz.HautVon(sk, haut, hautSkin, null))
        {
            var hp = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
            foreach (var v in h.Punkte)
            {
                // nur Unterarm-Haut: die Hand (Daumenballen) steht am Handgelenk weit von der Achse ab und liess dort Ecken stehen (Zacken)
                var hbn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                if (SeiteVon(hbn, "unterarm", "hand") is { } sg && Ort(sg, hp[v]) is not null)
                {
                    // Gewichte der Haut am Handgelenk (Finger und Daumen zaehlen zur Hand), fuer das Mitnehmen des Buendchens
                    var gw = new Dictionary<string, float>();
                    for (var q = 0; q < h.St; q++)
                    {
                        var w = h.We[(v * h.St) + q];
                        if (w <= 0f) { continue; }
                        var nm = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + q]]);
                        if (FigurNetz.Gruppe(nm) == "hand") { nm = $"hand_{sg}"; }
                        gw[nm] = gw.GetValueOrDefault(nm) + w;
                    }
                    hautGew.Add((sg, hp[v], gw));
                }
                if ((EngAlt ? SeiteVon(hbn, "unterarm", "hand") : SeiteVon(hbn, "unterarm")) is not { } se || Ort(se, hp[v]) is not { } o) { continue; }
                hautR[(o.S, o.Z, o.F)] = Math.Max(hautR.GetValueOrDefault((o.S, o.Z, o.F)), o.R);
            }
        }
        foreach (var (_, hs, ps) in ruhe)
        {
            for (var k = 0; k < hs.Count; k++)
            {
                foreach (var v in hs[k].Punkte)
                {
                    if (SeiteVon(sk.GetBoneName(hs[k].Knochen[hs[k].Bo[(v * hs[k].St) + FigurNetz.Staerkster(hs[k], v)]]), "unterarm", "hand") is not { } se || Ort(se, ps[k][v]) is not { } o) { continue; }
                    stoffR[(o.S, o.Z, o.F)] = Math.Min(stoffR.GetValueOrDefault((o.S, o.Z, o.F), float.MaxValue), o.R);
                }
            }
        }
        // geglaettet: Haut = groesster, Stoff = kleinster Wert im Fenster (Scheibe +-w, Richtung +-1), w waechst bis ein Wert da ist
        // (jenseits des Handgelenks gilt die letzte Unterarm-Scheibe); so bekommen Nachbar-Ecken fast dieselbe Verschiebung
        float? Nachbar(Dictionary<(string, int, int), float> t, (string S, int Z, int F) o, bool groesster)
        {
            if (EngAlt)
            {
                // Stand der Probe a aus B2P-50a (d2ea765): erster Treffer ohne Glaetten (Gegenprobe Zacke)
                for (var dz = 0; dz <= 2; dz++)
                {
                    foreach (var (z, f) in new[] { (o.Z, o.F), (o.Z, (o.F + 1) % Teile), (o.Z, (o.F + Teile - 1) % Teile), (o.Z - dz, o.F), (o.Z + dz, o.F) })
                    {
                        if (t.TryGetValue((o.S, z, f), out var r)) { return r; }
                    }
                }
                return null;
            }
            for (var w = 1; w <= 8; w++)
            {
                float? best = null;
                for (var z = o.Z - w; z <= o.Z + w; z++)
                {
                    for (var df = -1; df <= 1; df++)
                    {
                        if (t.TryGetValue((o.S, z, (o.F + df + Teile) % Teile), out var r)) { best = best is not { } b0 ? r : groesster ? Math.Max(b0, r) : Math.Min(b0, r); }
                    }
                }
                if (best is not null) { return best; }
            }
            return null;
        }
        foreach (var (o, hs, ps) in ruhe)
        {
            var neu = new ArrayMesh();
            var geaendert = false;
            var flaechen = new List<(int K, Godot.Collections.Array Ar, Vector3[] Vv, Vector3[] Wege, Transform3D[] T, FigurHaut H, bool MitGew, int[] Bo, float[] We)>();
            for (var k = 0; k < hs.Count; k++)
            {
                var h = hs[k];
                var ar = o.Mesh.SurfaceGetArrays(k);
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var t = new Transform3D[h.Knochen.Length];
                for (var j = 0; j < t.Length; j++) { t[j] = sk.GetBoneGlobalRest(h.Knochen[j]) * h.Bind[j]; }
                var wege = new Vector3[vv.Length];
                var mitGew = ar[(int)Mesh.ArrayType.Bones].VariantType != Variant.Type.Nil;
                var bo = mitGew ? (int[])ar[(int)Mesh.ArrayType.Bones] : [];
                var we = mitGew ? (float[])ar[(int)Mesh.ArrayType.Weights] : [];
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    var g = FigurNetz.Gruppe(bn);
                    if (g is not ("unterarm" or "hand") || !achse.TryGetValue(bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r", out var ax)) { continue; }
                    var p = ps[k][v];
                    var tt = (p - ax.E).Dot(ax.D);
                    // ganz enger auf den letzten EngLaenge, davor Uebergang ueber EngUebergang (das Buendchen wird als Ganzes gezogen;
                    // an groben Aermeln liegt sonst die naechste Ecken-Reihe ungezogen 3 cm dahinter und man sieht in den Trichter)
                    var f = EngAlt ? Mathf.Clamp(1f - ((ax.B - tt) / EngLaenge), 0f, 1f) : Mathf.Clamp(1f - ((ax.B - EngLaenge - tt) / EngUebergang), 0f, 1f);
                    if (f <= 0f) { continue; }
                    var weg = Vector3.Zero;
                    if (Ort(bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r", p) is { } ort && Nachbar(hautR, (ort.S, ort.Z, ort.F), true) is { } rh && Nachbar(stoffR, (ort.S, ort.Z, ort.F), false) is { } ri)
                    {
                        var ziel = rh + EngAbstand + (Math.Max(0f, ort.R - ri) * EngLage);
                        var c = ax.E + (ax.D * tt);
                        var rad = p - c;
                        if (ort.R > ziel && rad.Length() > 1e-4f) { weg = -rad.Normalized() * ((ort.R - ziel) * f); }
                    }
                    var seite = bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r";
                    if (EngGewichte && !EngAlt && bo.Length > 0 && Mitnehmen(sk, h, bo, we, v, f, (p - ax.E).Dot(ax.D), seite, ax, hautGew))
                    {
                        // Ruhelage bleibt: Rohecke aus der neuen Mischung zurueckrechnen
                        h.Bo = bo; h.We = we;
                        vv[v] = FigurNetz.Blend(t, h, v).AffineInverse() * (p + weg);
                        gewichte++;
                        geaendert = true;
                        if (weg == Vector3.Zero) { continue; }
                    }
                    else
                    {
                        if (weg == Vector3.Zero) { continue; }
                        vv[v] += FigurNetz.Blend(t, h, v).Basis.Inverse() * weg;
                    }
                    wege[v] = weg;
                    bewegt++;
                    geaendert = true;
                    maxMm = Math.Max(maxMm, weg.Length() * 1000f);
                }
                flaechen.Add((k, ar, vv, wege, t, h, mitGew, bo, we));
            }
            // Buendchenrand als Ganzes (P12-946 Punkt 1): die Rand-Ecken im ganz engen Stueck laengs der Achse glaetten. Ein
            // gewellter Rand der Quelle (einzelne Ecke bis 9 mm weiter zur Hand) wird nach dem Einziehen in Bewegung zum Stachel
            // (Pruefung Zacke am Buendchen, Mann Alltag Sitting_Exit 9,8 mm). Ueber ALLE Teilflaechen des Kleidungsteils zusammen:
            // je Teilflaeche ist eine Naht (Pullover_0/_1 am Buendchen) ein eigener Rand und wurde verschieden verschoben, die Naht
            // riss bis 3,7 mm auf (Fund Haupt-Thread 16.12., Naht-Pruefung "nach arm"; gleiche Fehlerart wie SaumGlaetten 14.12.)
            if (!EngAlt)
            {
                var off = new int[flaechen.Count];
                var alle = new List<Vector3>();
                var ixAlle = new List<int>();
                var wo = new List<(int F, int V)>();
                for (var fi = 0; fi < flaechen.Count; fi++)
                {
                    var (k, ar, vv, _, _, _, _, _, _) = flaechen[fi];
                    off[fi] = alle.Count;
                    alle.AddRange(ps[k]);
                    for (var v = 0; v < vv.Length; v++) { wo.Add((fi, v)); }
                    if (ar[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil && (int[])ar[(int)Mesh.ArrayType.Index] is { Length: > 0 } ixr)
                    {
                        ixAlle.AddRange(ixr.Select(x => x + off[fi]));
                    }
                }
                var (schleifen, rep) = FigurSaum.Schleifen([.. alle], [.. ixAlle]);
                var glieder = new Dictionary<int, List<int>>();
                for (var i = 0; i < rep.Length; i++) { (glieder.TryGetValue(rep[i], out var gl) ? gl : glieder[rep[i]] = []).Add(i); }
                foreach (var s in schleifen)
                {
                    var n = s.Count;
                    var tt = new float[n];
                    var an = new bool[n];
                    var axe = new (Vector3 E, Vector3 D, float B)[n];
                    for (var i = 0; i < n; i++)
                    {
                        var (fi, v) = wo[s[i]];
                        var (k, _, _, wege, _, h, _, _, _) = flaechen[fi];
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                        if (FigurNetz.Gruppe(bn) is not ("unterarm" or "hand") || !achse.TryGetValue(bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r", out var ax)) { continue; }
                        tt[i] = (ps[k][v] + wege[v] - ax.E).Dot(ax.D);
                        an[i] = tt[i] >= ax.B - EngLaenge;
                        axe[i] = ax;
                    }
                    if (an.Count(x => x) < 3) { continue; }
                    var neuT = (float[])tt.Clone();
                    for (var runde = 0; runde < KanteRunden; runde++)
                    {
                        var alt = (float[])neuT.Clone();
                        for (var i = 0; i < n; i++)
                        {
                            if (!an[i] || !an[(i + n - 1) % n] || !an[(i + 1) % n]) { continue; }
                            neuT[i] = (alt[(i + n - 1) % n] + (2f * alt[i]) + alt[(i + 1) % n]) / 4f;
                        }
                    }
                    for (var i = 0; i < n; i++)
                    {
                        if (!an[i] || Math.Abs(neuT[i] - tt[i]) < 1e-5f) { continue; }
                        var d = axe[i].D * (neuT[i] - tt[i]);
                        foreach (var g in glieder[s[i]])
                        {
                            var (fg, vg) = wo[g];
                            var (_, _, vv, wege, t, h, _, _, _) = flaechen[fg];
                            vv[vg] += FigurNetz.Blend(t, h, vg).Basis.Inverse() * d;
                            wege[vg] += d;
                        }
                        kante++;
                        geaendert = true;
                    }
                }
            }
            foreach (var (k, ar, vv, wege, _, h, mitGew, bo, we) in flaechen)
            {
                // Zacken-Mass: Kanten, deren Enden sich um mehr als die Kantenlaenge verschieden bewegen
                if (ar[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil && (int[])ar[(int)Mesh.ArrayType.Index] is { Length: > 0 } ix)
                {
                    for (var i = 0; i + 2 < ix.Length; i += 3)
                    {
                        foreach (var (u, w2) in new[] { (ix[i], ix[i + 1]), (ix[i + 1], ix[i + 2]), (ix[i + 2], ix[i]) })
                        {
                            if ((wege[u] != Vector3.Zero || wege[w2] != Vector3.Zero) && (wege[u] - wege[w2]).Length() > Math.Max(1e-4f, (ps[k][u] - ps[k][w2]).Length())) { zacken++; }
                        }
                    }
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                if (mitGew) { ar[(int)Mesh.ArrayType.Bones] = bo; ar[(int)Mesh.ArrayType.Weights] = we; }
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(o.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, o.GetActiveMaterial(k));
            }
            if (geaendert) { neu.ResourceName = o.Mesh.ResourceName; o.Mesh = neu; }
        }
        melde(string.Create(CultureInfo.InvariantCulture, $"  buendchen enger {kleidung}: ecken {bewegt}, hoechstens {maxMm:0.0} mm, zacken-kanten {zacken}, gewichte von der haut {gewichte}, rand geglaettet {kante}, buendchen {string.Join(" ", achse.Select(x => $"{x.Key}={x.Value.B * 100f:0.0} cm"))}"));
    }

    /// <summary>
    /// Probe a, Teil Gewichte (Kleidungs-Anpasser Schritt 1 nur am Buendchen): die Ecke uebernimmt mit Anteil f das Mittel der Knochen-Gewichte im
    /// Haut-Ring gleicher Lage (Unterarm/Hand derselben Seite), damit das enge Buendchen in Bewegung dem Handgelenk folgt. Knochen, die die
    /// Kleidung nicht kennt, fallen weg. false: nichts geaendert.
    /// </summary>
    private static bool Mitnehmen(Skeleton3D sk, FigurHaut h, int[] bo, float[] we, int v, float f, float tt, string seite, (Vector3 E, Vector3 D, float B) ax, List<(string S, Vector3 P, Dictionary<string, float> G)> haut)
    {
        // Mittel der Haut-Gewichte im Ring um die Achse (gleiche Lage laengs, alle Richtungen): alle Ecken eines Rings bekommen dieselben
        // Gewichte und bewegen sich darum gemeinsam (Gewichte je naechster Haut-Ecke liessen einzelne Rand-Ecken in Bewegung abstehen)
        var naechst = float.MaxValue;
        foreach (var x in haut)
        {
            if (x.S == seite) { naechst = Math.Min(naechst, Math.Abs((x.P - ax.E).Dot(ax.D) - tt)); }
        }
        if (naechst == float.MaxValue) { return false; }
        var ring = new Dictionary<string, float>();
        var anzahl = 0;
        foreach (var x in haut)
        {
            if (x.S != seite || Math.Abs((x.P - ax.E).Dot(ax.D) - tt) > naechst + RingBreite) { continue; }
            foreach (var (nm, w) in x.G) { ring[nm] = ring.GetValueOrDefault(nm) + w; }
            anzahl++;
        }
        if (anzahl == 0) { return false; }
        var neu = new Dictionary<int, float>();
        for (var q = 0; q < h.St; q++)
        {
            var w = we[(v * h.St) + q];
            if (w > 0f) { neu[bo[(v * h.St) + q]] = neu.GetValueOrDefault(bo[(v * h.St) + q]) + ((1f - f) * w); }
        }
        var bekannt = 0f;
        foreach (var (nm, w0) in ring)
        {
            var w = w0 / anzahl;
            var j = Array.IndexOf(h.Knochen, sk.FindBone(nm));
            if (j < 0) { continue; }
            neu[j] = neu.GetValueOrDefault(j) + (f * w);
            bekannt += w;
        }
        if (bekannt <= 0f) { return false; }
        var oben = neu.Where(x => x.Value > 0f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(h.St).ToArray();
        var s = oben.Sum(x => x.Value);
        for (var q = 0; q < h.St; q++)
        {
            bo[(v * h.St) + q] = q < oben.Length ? oben[q].Key : 0;
            we[(v * h.St) + q] = q < oben.Length ? oben[q].Value / s : 0f;
        }
        return true;
    }

    /// <summary>Ring je langem Aermel als neues Teil (null: kein langer Aermel). <paramref name="haut"/> = Haut dieser Kleidung (Ruhe).</summary>
    public static MeshInstance3D? Bauen(Skeleton3D sk, List<MeshInstance3D> outfit, Mesh haut, Skin hautSkin, string kleidung, Action<string> melde)
    {
        var teile = outfit.Where(o => !IstRing(o.Name)).ToList();
        if (teile.Count == 0) { return null; }
        // Ecken der Kleidung in Ruhe (gehaeutet), je Teil und Flaeche
        var ruhe = teile.Select(o => (O: o, H: FigurNetz.HautVon(sk, o, null))).Select(x => (x.O, x.H, P: x.H.Select(h => FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest)).ToList())).ToList();
        var ringe = new List<(MeshInstance3D Wirt, int Flaeche, List<(int V, Vector3 Aussen, Vector3 Innen)> Rand, Vector3 D)>();
        foreach (var seite in new[] { "l", "r" })
        {
            var e = sk.GetBoneGlobalRest(sk.FindBone($"lowerarm_{seite}")).Origin;
            var dv = sk.GetBoneGlobalRest(sk.FindBone($"hand_{seite}")).Origin - e;
            var d = dv.Normalized();
            var ts = new List<float>();
            foreach (var (_, hs, ps) in ruhe)
            {
                for (var k = 0; k < hs.Count; k++)
                {
                    var h = hs[k];
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                        if (FigurNetz.Gruppe(bn) == "unterarm" && bn.EndsWith("_" + seite, StringComparison.Ordinal)) { ts.Add((ps[k][v] - e).Dot(d)); }
                    }
                }
            }
            if (ts.Count < 20) { melde($"  aermel zu {kleidung} {seite}: kein Aermel am Unterarm"); continue; }
            ts.Sort();
            var buendchen = ts[(int)Math.Floor((ts.Count - 1) * 0.98)];
            if (buendchen < 0.5f * dv.Length()) { melde(string.Create(CultureInfo.InvariantCulture, $"  aermel zu {kleidung} {seite}: kurzer Aermel (bis {buendchen * 100f:0.0} cm)")); continue; }
            var c = e + (d * (buendchen - Tiefe));
            var e1 = d.Cross(Math.Abs(d.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
            var e2 = d.Cross(e1).Normalized();
            var aussen = Enumerable.Repeat(float.MaxValue, Teile).ToArray();
            var innenL = Enumerable.Range(0, Teile).Select(_ => new List<float>()).ToArray();
            var wirtJe = new string[Teile];
            int Fach(Vector3 p)
            {
                var q = p - c;
                var w = Mathf.Atan2(q.Dot(e2), q.Dot(e1));
                return ((int)Mathf.Floor((w < 0f ? w + Mathf.Tau : w) / Mathf.Tau * Teile)) % Teile;
            }
            float Radial(Vector3 p) { var q = p - c; return (q - (d * q.Dot(d))).Length(); }
            // aussen: innerste Ecke des Aermels je Richtung (Ecken an Unterarm oder Hand dieser Seite, laengs bis Band um den Ring)
            foreach (var (o, hs, ps) in ruhe)
            {
                for (var k = 0; k < hs.Count; k++)
                {
                    var h = hs[k];
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                        if (FigurNetz.Gruppe(bn) is not ("unterarm" or "hand") || !bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                        if (Math.Abs((ps[k][v] - c).Dot(d)) > Band) { continue; }
                        var f = Fach(ps[k][v]);
                        var r = Radial(ps[k][v]);
                        if (r < aussen[f]) { aussen[f] = r; wirtJe[f] = o.Name.ToString(); }
                    }
                }
            }
            // innen: Haut des Unterarms dieser Seite je Richtung (Mittel), ebenso im Band
            foreach (var h in FigurNetz.HautVon(sk, haut, hautSkin, null))
            {
                var hp = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    if (FigurNetz.Gruppe(bn) != "unterarm" || !bn.EndsWith("_" + seite, StringComparison.Ordinal) || Math.Abs((hp[v] - c).Dot(d)) > Band) { continue; }
                    innenL[Fach(hp[v])].Add(Radial(hp[v]));
                }
            }
            var innen = new float[Teile];
            var fehlt = 0;
            var ohne = new List<string>();
            var wirtZahl = new Dictionary<string, int>();
            for (var i = 0; i < Teile; i++)
            {
                var hatS = aussen[i] < float.MaxValue;
                var hatH = innenL[i].Count > 0;
                if (!hatS || !hatH) { ohne.Add($"{i}{(hatS ? "" : "s")}{(hatH ? "" : "h")}"); fehlt++; }
                aussen[i] = hatS ? aussen[i] - AussenZugabe : float.NaN;
                innen[i] = hatH ? innenL[i].Max() - InnenZugabe : float.NaN;
                if (hatS) { wirtZahl[wirtJe[i]] = wirtZahl.GetValueOrDefault(wirtJe[i]) + 1; }
            }
            if (aussen.Count(float.IsNaN) > Teile / 2 || innen.Count(float.IsNaN) > Teile / 2) { melde($"  aermel zu {kleidung} {seite}: zu wenig Ecken im Band ({string.Join(" ", ohne)}), kein Ring"); continue; }
            Fuellen(aussen);
            Fuellen(innen);
            for (var i = 0; i < Teile; i++) { innen[i] = Math.Min(innen[i], aussen[i]); }
            var wirtName = wirtZahl.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).First().Key;
            var (wirt, whs, wps) = ruhe.First(x => x.O.Name.ToString() == wirtName);
            // Flaeche des Wirts mit den meisten naechsten Ecken; je Randpunkt die naechste Ecke dieser Flaeche (Gewichte, UV)
            var punkte = Enumerable.Range(0, Teile).Select(i =>
            {
                var w = Mathf.Tau * i / Teile;
                var r = (e1 * Mathf.Cos(w)) + (e2 * Mathf.Sin(w));
                return (A: c + (r * aussen[i]), I: c + (r * innen[i]));
            }).ToList();
            (int K, int V) Naechste(Vector3 p, int? nurK)
            {
                var best = (-1, -1);
                var bd = float.MaxValue;
                for (var k = 0; k < whs.Count; k++)
                {
                    if (nurK is { } nk && nk != k) { continue; }
                    foreach (var v in whs[k].Punkte)
                    {
                        var dd = (wps[k][v] - p).LengthSquared();
                        if (dd < bd) { bd = dd; best = (k, v); }
                    }
                }
                return best;
            }
            var flaeche = punkte.Select(p => Naechste(p.A, null).K).GroupBy(x => x).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
            ringe.Add((wirt, flaeche, punkte.Select(p => (Naechste(p.A, flaeche).V, p.A, p.I)).ToList(), d));
            melde(string.Create(CultureInfo.InvariantCulture, $"  aermel zu {kleidung} {seite}: buendchen {buendchen * 100f:0.0} cm, ring bei {(buendchen - Tiefe) * 100f:0.0} cm, aussen {aussen.Min() * 1000f:0}-{aussen.Max() * 1000f:0} mm, innen {innen.Min() * 1000f:0}-{innen.Max() * 1000f:0} mm, wirt {wirtName} flaeche {flaeche}, ohne treffer {fehlt}"));
        }
        if (ringe.Count == 0) { return null; }
        // ein Teil mit einer Flaeche je Wirt-Flaeche (Material und Bindung des Wirts); beide Seiten im selben Teil, wenn gleicher Wirt
        var wirt0 = ringe[0].Wirt;
        var mesh = new ArrayMesh();
        foreach (var gruppe in ringe.GroupBy(x => (x.Wirt, x.Flaeche)))
        {
            if (gruppe.Key.Wirt != wirt0) { continue; }
            var k = gruppe.Key.Flaeche;
            var ar = wirt0.Mesh.SurfaceGetArrays(k);
            var h = FigurNetz.HautVon(sk, wirt0, null)[k];
            var t = new Transform3D[h.Knochen.Length];
            for (var j = 0; j < t.Length; j++) { t[j] = sk.GetBoneGlobalRest(h.Knochen[j]) * h.Bind[j]; }
            // Windungssinn wie die Dreiecke des Wirts (Kreuzprodukt gegen die Normale)
            var vq = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var nq = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            var sinn = 0f;
            for (var i = 0; i + 2 < h.Idx.Length && i < 3000; i += 3)
            {
                var (a, b, cc) = (vq[h.Idx[i]], vq[h.Idx[i + 1]], vq[h.Idx[i + 2]]);
                sinn += Math.Sign((b - a).Cross(cc - a).Dot(nq[h.Idx[i]] + nq[h.Idx[i + 1]] + nq[h.Idx[i + 2]]));
            }
            var quelle = new List<int>();
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var idx = new List<int>();
            foreach (var (_, _, rand, d) in gruppe)
            {
                var b0 = pos.Count;
                foreach (var (v, a, i) in rand)
                {
                    var inv = FigurNetz.Blend(t, h, v).AffineInverse();
                    var n = (inv.Basis * d).Normalized();
                    quelle.Add(v); pos.Add(inv * a); nor.Add(n);
                    quelle.Add(v); pos.Add(inv * i); nor.Add(n);
                }
                for (var i = 0; i < Teile; i++)
                {
                    var j = (i + 1) % Teile;
                    int oa = b0 + (2 * i), ia = oa + 1, ob = b0 + (2 * j), ib = ob + 1;
                    // Vorderseite zur Hand (+d): Ruhe-Punkte gegen d pruefen
                    var ra = rand[i].Aussen; var rb = rand[j].Aussen; var ri = rand[i].Innen;
                    var vorn = (rb - ra).Cross(ri - ra).Dot(d) > 0f;
                    if (vorn == (sinn >= 0f)) { idx.AddRange([oa, ob, ia, ia, ob, ib]); }
                    else { idx.AddRange([oa, ia, ob, ia, ib, ob]); }
                }
            }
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
                    // Zusatzkanaele (CUSTOM0-3): je Ecke gleich viele Werte, von der Quell-Ecke uebernehmen
                    _ when x.VariantType == Variant.Type.PackedByteArray => Je(quelle, (byte[])x, vq.Length),
                    _ when x.VariantType == Variant.Type.PackedFloat32Array => Je(quelle, (float[])x, vq.Length),
                    _ => throw new InvalidOperationException($"Aermel zu {kleidung}: Wirt {wirt0.Name} hat Kanal {a} vom Typ {x.VariantType}"),
                };
            }
            neu[(int)Mesh.ArrayType.Index] = idx.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, neu, null, null, FigurNetz.Format(wirt0.Mesh, k, h.St));
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, wirt0.GetActiveMaterial(k));
        }
        if (ringe.Any(x => x.Wirt != wirt0)) { melde($"  aermel zu {kleidung}: zweiter Wirt ausgelassen ({string.Join(",", ringe.Where(x => x.Wirt != wirt0).Select(x => x.Wirt.Name))})"); }
        var grund = wirt0.Name.ToString();
        var us = grund.LastIndexOf('_');
        var name = (us > 0 ? grund[..us] : grund) + Endung;
        return new MeshInstance3D { Name = name, Mesh = mesh, Skin = wirt0.Skin, Skeleton = wirt0.Skeleton };
    }

    private static byte[] Je(List<int> quelle, byte[] x, int ecken) => [.. quelle.SelectMany(v => x.Skip(v * (x.Length / ecken)).Take(x.Length / ecken))];

    private static float[] Je(List<int> quelle, float[] x, int ecken) => [.. quelle.SelectMany(v => x.Skip(v * (x.Length / ecken)).Take(x.Length / ecken))];

    /// <summary>Luecken (NaN) aus den Nachbarn im Kreis fuellen.</summary>
    private static void Fuellen(float[] r)
    {
        for (var runde = 0; runde < r.Length && r.Any(float.IsNaN); runde++)
        {
            var alt = (float[])r.Clone();
            for (var i = 0; i < r.Length; i++)
            {
                if (!float.IsNaN(alt[i])) { continue; }
                var n = new[] { alt[(i + r.Length - 1) % r.Length], alt[(i + 1) % r.Length] }.Where(x => !float.IsNaN(x)).ToArray();
                if (n.Length > 0) { r[i] = n.Average(); }
            }
        }
    }
}
