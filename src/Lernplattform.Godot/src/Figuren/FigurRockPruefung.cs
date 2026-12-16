// A 1.65.0 Teil 6 (Nico 16.12.2026 05:46 MEZ zu den Rock-Bildern: "Verbessere die Pruefung so, dass das nicht mehr passieren kann ...
// ohne dass irgendwie das Bein durchglitscht"): Bein im Rock. Bei Rock und Kleid ist die Haut des Oberschenkels unter dem Stoff
// weggeschnitten (FigurHautKw, breiter Rand am Bein); bewegt sich der Rock anders als das Bein, kann (a) das Bein vorn durch den Stoff
// stechen (Bild 3 der Rock-Vergleiche) und (b) die Schnittkante der Haut aus dem Rock kommen: das Bein sieht abgeschnitten aus und
// "fliegt vom Koerper weg" (Bilder 2 und 4). Gemessen in allen Bewegungen des Spiels, 30 Bilder je s:
//  (a) Durchstich: jede Ecke von Oberschenkel und Wade der Haut (staerkster Knochen) und jede Ecke der Radlerhose, deren Lot auf ein
//      Dreieck des Rocks (hoechstens Nah entfernt) innerhalb des Dreiecks faellt, liegt hoechstens Grenze AUSSERHALB des Stoffs
//      (aussen = vom Becken weg, waagerecht).
//  (b) Schnittkante: jede Rand-Ecke der Bein-Haut (Kante an nur einem Dreieck, in Ruhe nicht tiefer als der Rock) ist aus keinem der
//      Blickwinkel (vorn, 40 und 90 Grad links und rechts, hinten) zu sehen: ein Strahl von ihr zur Kamera trifft Stoff oder Haut.
// Gegenproben (muessen rot sein): (a) jede Bein-Ecke, die knapp (Unter) unter dem Rock liegt, 1 cm nach aussen; (b) ohne Rock als
// Verdeckung (die Schnittkante liegt frei). FigurBau nutzt dieselbe Messung, um die Rock-Gewichte nur so weit zu glaetten, wie kein Bein
// durchkommt (FigurRock.Anpassen).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurRockPruefung
{
    public const float Grenze = 0.002f, Nah = 0.03f, Sicht = 0.6f, Abstand = 0.0005f, Unter = 0.005f, Probe = 0.01f, Umkreis = 0.05f;

    /// <summary>Saum und Bund des Rocks: so viele Ringe ab der offenen Kante zaehlen nicht fuer den Durchstich.</summary>
    public const int RandRinge = 2;

    /// <summary>Schnittkante wie von der Kamera gesehen: Haut verdeckt sie auch (das eigene Bein, wenn die Kante von der Kamera weg zeigt),
    /// aber erst ab HautAbstand (m) von der Kante, sonst traefe der Strahl die Dreiecke an der Kante selbst.</summary>
    public const float HautAbstand = 0.01f;

    /// <summary>Hoehe der Kamera ueber der Waagerechten (Grad) fuer die Schnittkante.</summary>
    public const float KameraHoehe = 15f;

    public static readonly float[] Blick = [0f, -40f, 40f, -90f, 90f, 180f];

    public static readonly string[] ProbeBewegungen = ["Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop"];

    public sealed record Ergebnis(int Bilder, int Rot, int Durch, int Kante, float MaxCm, string Erstes, int KantenEcken, int BeinEcken);

    private static readonly bool Diag = System.Environment.GetEnvironmentVariable("B2ROCKDIAG") == "1";

    private static int _diagD, _diagGross;

    private const float Zelle = 0.03f;

    private static (int, int, int) Z3(Vector3 q) => ((int)MathF.Floor(q.X / Zelle), (int)MathF.Floor(q.Y / Zelle), (int)MathF.Floor(q.Z / Zelle));

    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    public static bool IstBein(Skeleton3D sk, FigurHaut h, int v) =>
        FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]])) is "oberschenkel" or "wade";

    public static bool HatRock(IEnumerable<MeshInstance3D> kleidung) => kleidung.Any(x => FigurRock.IstRock(x.Name.ToString()));

    /// <summary>
    /// Misst (a) und (b) ueber die Bewegungen. haut: Haut-Netze (Bein-Ecken nach staerkstem Knochen), kleidung: alle Kleidungsnetze
    /// (Rock = Name endet auf _Rock, Radler nach Material). fund(rockTeil, ecke): Ecke des Rocks an einer roten Stelle (fuer den Bau).
    /// </summary>
    public static Ergebnis Messen(Skeleton3D sk, AnimationPlayer ap, IList<MeshInstance3D> haut, IList<MeshInstance3D> kleidung, int bilderJeS, IEnumerable<string>? bewegungen = null, float schubAussen = 0f, bool ohneRock = false, Action<FigurHaut, int>? fund = null, bool melden = false)
    {
        var rock = new List<FigurHaut>();
        var bein = new List<(FigurHaut H, int[] P)>();
        var alle = new List<FigurHaut>();
        var anderer = new List<FigurHaut>();
        var hautAlle = new List<FigurHaut>();
        foreach (var mi in kleidung.Where(x => x.Visible))
        {
            var hs = FigurNetz.HautVon(sk, mi, null);
            var istRock = FigurRock.IstRock(mi.Name.ToString());
            for (var k = 0; k < hs.Count; k++)
            {
                var mat = mi.GetActiveMaterial(k)?.ResourceName ?? "";
                if (istRock) { rock.Add(hs[k]); }
                if (FigurBau.IstRadler(mat)) { bein.Add((hs[k], hs[k].Punkte)); }
                if (!(istRock && ohneRock)) { alle.Add(hs[k]); }
                if (!istRock && !FigurBau.IstRadler(mat)) { anderer.Add(hs[k]); }
            }
        }
        var kante = new List<(FigurHaut H, int V)>();
        var rockMinY = rock.SelectMany(h => h.Punkte.Select(v => h.V[v].Y)).DefaultIfEmpty(float.PositiveInfinity).Min();
        foreach (var mi in haut.Where(x => x.Visible && !x.Name.ToString().Contains("Eye", StringComparison.Ordinal)))
        {
            var hs = FigurNetz.HautVon(sk, mi, null);
            hautAlle.AddRange(hs);
            var zahl = new Dictionary<((long, long, long), (long, long, long)), int>();
            foreach (var h in hs)
            {
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    for (var j = 0; j < 3; j++)
                    {
                        var a = Lage(h.V[h.Idx[i + j]]);
                        var b = Lage(h.V[h.Idx[i + ((j + 1) % 3)]]);
                        if (a == b) { continue; }
                        var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                        zahl[key] = zahl.GetValueOrDefault(key) + 1;
                    }
                }
            }
            var rand = zahl.Where(x => x.Value == 1).SelectMany(x => new[] { x.Key.Item1, x.Key.Item2 }).ToHashSet();
            foreach (var h in hs)
            {
                var b = h.Punkte.Where(v => IstBein(sk, h, v)).ToArray();
                // Durchstich nur am Oberschenkel: die Wade kommt beim Gehen unter dem Saum hinten hoch (kein Durchstich, Fund 16.12.)
                var ob = b.Where(v => FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]])) == "oberschenkel").ToArray();
                if (ob.Length > 0) { bein.Add((h, ob)); }
                var gesehen = new HashSet<(long, long, long)>();
                foreach (var v in b)
                {
                    var l = Lage(h.V[v]);
                    if (rand.Contains(l) && h.V[v].Y >= rockMinY && gesehen.Add(l)) { kante.Add((h, v)); }
                }
            }
        }
        var beinEcken = bein.Sum(x => x.P.Length);
        // Strecken der Schnittkante (Randkanten der Haut, beide Ecken auf der Kante): gegen sie misst das Kamera-Raster den Abstand
        var kantenLagen = kante.Select(x => Lage(x.H.V[x.V])).ToHashSet();
        var strecken = new List<(FigurHaut H, int A, int B)>();
        foreach (var h in hautAlle)
        {
            var gesehenS = new HashSet<((long, long, long), (long, long, long))>();
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                for (var e = 0; e < 3; e++)
                {
                    var (va, vb) = (h.Idx[i + e], h.Idx[i + ((e + 1) % 3)]);
                    var (la, lb) = (Lage(h.V[va]), Lage(h.V[vb]));
                    if (la == lb || !kantenLagen.Contains(la) || !kantenLagen.Contains(lb)) { continue; }
                    if (gesehenS.Add(la.CompareTo(lb) < 0 ? (la, lb) : (lb, la))) { strecken.Add((h, va, vb)); }
                }
            }
        }
        // Saum und Bund des Rocks (offene Kanten, RandRinge Ringe): dort endet der Stoff, ein Bein darunter oder daneben ist kein Durchstich
        var rockKanten = new Dictionary<((long, long, long), (long, long, long)), int>();
        var rockNachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
        foreach (var h in rock)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a1 = Lage(h.V[h.Idx[i + j]]);
                    var b1 = Lage(h.V[h.Idx[i + ((j + 1) % 3)]]);
                    if (a1 == b1) { continue; }
                    var key = a1.CompareTo(b1) < 0 ? (a1, b1) : (b1, a1);
                    rockKanten[key] = rockKanten.GetValueOrDefault(key) + 1;
                    if (!rockNachbarn.TryGetValue(a1, out var na)) { rockNachbarn[a1] = na = []; }
                    if (!rockNachbarn.TryGetValue(b1, out var nb)) { rockNachbarn[b1] = nb = []; }
                    na.Add(b1);
                    nb.Add(a1);
                }
            }
        }
        var rockRand = rockKanten.Where(x => x.Value == 1).SelectMany(x => new[] { x.Key.Item1, x.Key.Item2 }).ToHashSet();
        for (var rr = 1; rr < RandRinge; rr++) { rockRand.UnionWith(rockRand.SelectMany(x => rockNachbarn[x]).ToArray()); }
        if (rock.Count == 0) { return new Ergebnis(0, 0, 0, 0, 0f, "", kante.Count, beinEcken); }
        var becken = sk.FindBone("pelvis");
        // Umlaufsinn je Rock-Teil: in Ruhe zeigt die Normale der meisten Dreiecke (nach Flaeche) vom Becken weg oder zu ihm hin
        var aussenVorzeichen = new Dictionary<FigurHaut, float>();
        var beckenRuhe = sk.GetBoneGlobalRest(becken).Origin;
        foreach (var h in rock)
        {
            var summe = 0f;
            for (var j = 0; j + 2 < h.Idx.Length; j += 3)
            {
                var (pa, pb, pc) = (h.V[h.Idx[j]], h.V[h.Idx[j + 1]], h.V[h.Idx[j + 2]]);
                var n = (pb - pa).Cross(pc - pa);
                var r = ((pa + pb + pc) / 3f) - beckenRuhe;
                r.Y = 0f;
                summe += n.Dot(r.Normalized());
            }
            aussenVorzeichen[h] = summe >= 0f ? 1f : -1f;
            if (Diag) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG umlauf teil {rock.IndexOf(h)}: {summe:0.0000} -> {aussenVorzeichen[h]}")); }
        }
        // Blick zur Kamera leicht von oben (KameraHoehe Grad, wie die Kamera des Spiels hinter und ueber der Figur): waagerecht sieht man
        // unter dem Saum zwischen den Beinen hindurch in den Rock (Fund 16.12.: Gehen, Schnitt auf Hoehe 0,62 m), das zeigt das Spiel nie
        var richtungen = Blick.Select(w => new Vector3(MathF.Sin(Mathf.DegToRad(w)) * MathF.Cos(Mathf.DegToRad(KameraHoehe)), MathF.Sin(Mathf.DegToRad(KameraHoehe)), MathF.Cos(Mathf.DegToRad(w)) * MathF.Cos(Mathf.DegToRad(KameraHoehe)))).ToArray();
        int bilder = 0, rotB = 0, durchSum = 0, kanteSum = 0;
        var jeBewegung = new SortedDictionary<string, (int Rot, int Durch, int Kante)>(StringComparer.Ordinal);
        var maxCm = 0f;
        var erstes = "";
        sk.ResetBonePoses();
        if (Diag)
        {
            // Ruhe: Schnittkante gegen den Rock (ohne Haltung)
            var netzR = Strahlnetz.Aus(rock.Select(x => (x, x.V)));
            foreach (var (h, v) in kante.Take(36))
            {
                var q = h.V[v];
                var frei = richtungen.Select(d => Strahlnetz.Erster(netzR, q + (d * Abstand), d, Sicht)).Select(x => x >= Sicht ? "-" : x.ToString("0.00", CultureInfo.InvariantCulture));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG ruhe kante ({q.X:0.000},{q.Y:0.000},{q.Z:0.000}) rock-strahlen {string.Join(" ", frei)}"));
            }
        }
        foreach (var bn in bewegungen ?? FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            var zahl = Math.Max(1, (int)Math.Round(a.Length * bilderJeS));
            for (var i = 0; i <= zahl; i++)
            {
                var t = Math.Min(a.Length, i / (double)bilderJeS);
                FigurHaltung.Setzen(sk, a, t);
                var g = new Dictionary<FigurHaut, Vector3[]>();
                Vector3[] G(FigurHaut h) => g.TryGetValue(h, out var p) ? p : g[h] = FigurNetz.Gehaeutet(sk, h);
                var mitte = sk.GetBoneGlobalPose(becken).Origin;
                // Rock-Dreiecke im Gitter
                var dr = new List<(FigurHaut H, int I)>();
                var gitter = new Dictionary<(int, int, int), List<int>>();
                foreach (var h in rock)
                {
                    var p = G(h);
                    for (var j = 0; j + 2 < h.Idx.Length; j += 3)
                    {
                        var (pa, pb, pc) = (p[h.Idx[j]], p[h.Idx[j + 1]], p[h.Idx[j + 2]]);
                        if (rockRand.Contains(Lage(h.V[h.Idx[j]])) || rockRand.Contains(Lage(h.V[h.Idx[j + 1]])) || rockRand.Contains(Lage(h.V[h.Idx[j + 2]]))) { continue; }
                        var n = dr.Count;
                        dr.Add((h, j));
                        var lo = Z3(new Vector3(MathF.Min(pa.X, MathF.Min(pb.X, pc.X)), MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)), MathF.Min(pa.Z, MathF.Min(pb.Z, pc.Z))) - (Vector3.One * Nah));
                        var hi = Z3(new Vector3(MathF.Max(pa.X, MathF.Max(pb.X, pc.X)), MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y)), MathF.Max(pa.Z, MathF.Max(pb.Z, pc.Z))) + (Vector3.One * Nah));
                        for (var x = lo.Item1; x <= hi.Item1; x++)
                        {
                            for (var y = lo.Item2; y <= hi.Item2; y++)
                            {
                                for (var z = lo.Item3; z <= hi.Item3; z++)
                                {
                                    if (!gitter.TryGetValue((x, y, z), out var l)) { gitter[(x, y, z)] = l = []; }
                                    l.Add(n);
                                }
                            }
                        }
                    }
                }
                var durch = 0;
                Strahlnetz? netzAnderer = null;
                Strahlnetz? netzStoff = null;
                Strahlnetz? netzHautS = null;
                foreach (var (h, punkte) in bein)
                {
                    var p = G(h);
                    foreach (var v in punkte)
                    {
                        var q = p[v];
                        if (!gitter.TryGetValue(Z3(q), out var kand)) { continue; }
                        var best = float.MaxValue;
                        var bestD = 0f;
                        var bestI = -1;
                        var bestN = Vector3.Zero;
                        foreach (var di in kand)
                        {
                            var (rh, j) = dr[di];
                            var rp = G(rh);
                            var (pa, pb, pc) = (rp[rh.Idx[j]], rp[rh.Idx[j + 1]], rp[rh.Idx[j + 2]]);
                            var n = (pb - pa).Cross(pc - pa);
                            if (n.LengthSquared() < 1e-14f) { continue; }
                            n = n.Normalized();
                            var d = (q - pa).Dot(n);
                            if (MathF.Abs(d) > Nah || MathF.Abs(d) >= best) { continue; }
                            var s = q - (d * n);
                            if (!Innen(s, pa, pb, pc, n)) { continue; }
                            // aussen nach dem Umlaufsinn des Dreiecks (je Teil in Ruhe bestimmt), nicht nach der Richtung vom Becken: zwischen den
                            // Beinen zeigt die nur ungenau nach aussen (Fund 16.12.: Innenseite des Oberschenkels beim Joggen)
                            if (aussenVorzeichen[rh] < 0f) { d = -d; n = -n; }
                            bestN = n;
                            best = MathF.Abs(d);
                            bestD = d;
                            bestI = di;
                        }
                        if (bestI < 0) { continue; }
                        if (schubAussen > 0f && bestD <= 0f && bestD >= -Unter) { bestD += schubAussen; }
                        if (bestD <= Grenze) { continue; }
                        // unter einem anderen Stoff (Bluse ueber dem Rockbund) sieht man es nicht
                        netzAnderer ??= Strahlnetz.Aus(anderer.Select(x => (x, G(x))));
                        if (Strahlnetz.Erster(netzAnderer, q, bestN, Sicht) < Sicht) { continue; }
                        // A 1.65.0 Teil 7: nur was eine Kamera sieht (Fund: beim Sitzen drueckt der Oberschenkel unten in den Rock, dort sieht
                        // man nie hin; Fotos sauber). Sichtbar: in mindestens einer Blickrichtung trifft der Strahl weder Stoff noch Haut
                        netzStoff ??= Strahlnetz.Aus(alle.Select(x => (x, G(x))));
                        netzHautS ??= Strahlnetz.Aus(hautAlle.Select(x => (x, G(x))));
                        // Gegenprobe "1 cm aussen": die Ecke liegt dann wirklich um schubAussen weiter aussen (vor dem Stoff)
                        var qs = schubAussen > 0f ? q + (bestN * (schubAussen + Abstand)) : q;
                        if (!richtungen.Any(dd => Strahlnetz.Erster(netzStoff, qs + (dd * Abstand), dd, Sicht) >= Sicht && Strahlnetz.Erster(netzHautS, qs + (dd * HautAbstand), dd, Sicht) >= Sicht)) { continue; }
                        durch++;
                        maxCm = Math.Max(maxCm, bestD * 100f);
                        if (Diag && _diagD++ < 12)
                        {
                            var (dh, dj) = dr[bestI];
                            var dp = G(dh);
                            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG durch {bn} q ({q.X:0.000},{q.Y:0.000},{q.Z:0.000}) ruhe ({h.V[v].X:0.000},{h.V[v].Y:0.000},{h.V[v].Z:0.000}) d {bestD * 100f:0.00} cm knochen {sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]])} dreieck ({dp[dh.Idx[dj]].X:0.000},{dp[dh.Idx[dj]].Y:0.000},{dp[dh.Idx[dj]].Z:0.000}) mitte ({mitte.X:0.000},{mitte.Y:0.000},{mitte.Z:0.000})"));
                        }
                        if (fund is not null)
                        {
                            var (rh, j) = dr[bestI];
                            for (var e = 0; e < 3; e++) { fund(rh, rh.Idx[j + e]); }
                        }
                    }
                }
                var sichtbar = 0;
                if (kante.Count > 0)
                {
                    // (b) als Kamera-Raster (A 1.65.0 Teil 7, Fund Teil 6: Strahlen von der Kante aus meldeten beim Joggen 15 Bilder, deren
                    // Fotos sauber sind): je Blickrichtung ein Raster (Zelle) um die Schnittkante; rot, wenn der vorderste Treffer einer Zelle
                    // Bein-Haut ist, die naeher als KanteNah an der Schnittkante liegt (das sieht die Kamera wirklich)
                    var treffer = KanteRaster(alle.Select(h => (h, G(h))), hautAlle.Select(h => (h, G(h))), strecken.Select(x => (G(x.H)[x.A], G(x.H)[x.B])).ToList(), kante.Select(x => G(x.H)[x.V]).ToList(), richtungen);
                    sichtbar = treffer.Count;
                    if (Diag)
                    {
                        foreach (var q in treffer.Take(2))
                        {
                            var st = strecken.Select(x => (G(x.H)[x.A], G(x.H)[x.B], x.H.V[x.A], x.H.V[x.B])).MinBy(x => Abstand2(q, x.Item1, x.Item2));
                            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG kante {bn} {t:0.00} sichtbar ({q.X:0.000},{q.Y:0.000},{q.Z:0.000}) strecke {st.Item1} {st.Item2} ruhe {st.Item3} {st.Item4} abstand {MathF.Sqrt(Abstand2(q, st.Item1, st.Item2)) * 1000:0.0} mm"));
                        }
                    }
                    if (fund is not null)
                    {
                        foreach (var q in treffer)
                        {
                            foreach (var rh in rock)
                            {
                                var rp = G(rh);
                                foreach (var rv in rh.Punkte)
                                {
                                    if (rp[rv].DistanceTo(q) <= Umkreis) { fund(rh, rv); }
                                }
                            }
                        }
                    }
                }
                bilder++;
                durchSum += durch;
                kanteSum += sichtbar;
                if (durch > 0 || sichtbar > 0)
                {
                    rotB++;
                    var alt = jeBewegung.GetValueOrDefault(bn);
                    jeBewegung[bn] = (alt.Rot + 1, alt.Durch + (durch > 0 ? 1 : 0), alt.Kante + (sichtbar > 0 ? 1 : 0));
                    if (erstes == "") { erstes = string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s"); }
                }
            }
        }
        sk.ResetBonePoses();
        if (melden) { GD.Print("FIGURPRUEFUNG   rock je bewegung (rote bilder, davon durch, davon kante): " + string.Join(", ", jeBewegung.Select(x => $"{x.Key} {x.Value.Rot}/{x.Value.Durch}/{x.Value.Kante}"))); }
        return new Ergebnis(bilder, rotB, durchSum, kanteSum, maxCm, erstes, kante.Count, beinEcken);
    }

    /// <summary>Schmaler Spalt im Stoff (Schlitz, Ueberlappung des Rocks): der freie Strahl laeuft auf den ersten SpaltLaenge ueberall
    /// naeher als Spalt an einer Ecke des Rocks vorbei. Eine Schnittkante, die so nur durch einen Spalt zu sehen ist, zaehlt nicht; ein
    /// Bein, das aus dem Rock herauskommt, liegt frei (Versuch 2/3 der Rock-Bilder).</summary>
    public const float Spalt = 0.012f, SpaltLaenge = 0.04f;

    private static Dictionary<(int, int, int), List<Vector3>> Punktgitter(IEnumerable<Vector3> punkte)
    {
        var g = new Dictionary<(int, int, int), List<Vector3>>();
        foreach (var p in punkte)
        {
            var z = Z3(p);
            if (!g.TryGetValue(z, out var l)) { g[z] = l = []; }
            l.Add(p);
        }
        return g;
    }

    private static bool DurchSpalt(Dictionary<(int, int, int), List<Vector3>> rockPunkte, Vector3 q, Vector3 d)
    {
        for (var t = 0.005f; t <= SpaltLaenge; t += 0.005f)
        {
            var p = q + (d * t);
            var z = Z3(p);
            var nah = false;
            for (var x = -1; x <= 1 && !nah; x++)
            {
                for (var y = -1; y <= 1 && !nah; y++)
                {
                    for (var zz = -1; zz <= 1 && !nah; zz++)
                    {
                        if (rockPunkte.TryGetValue((z.Item1 + x, z.Item2 + y, z.Item3 + zz), out var l)) { nah = l.Any(r => r.DistanceSquaredTo(p) < Spalt * Spalt); }
                    }
                }
            }
            if (!nah) { return false; }
        }
        return true;
    }

    /// <summary>Haut so nah (m) an der Schnittkante zaehlt als Kante; Rasterzelle (m) und Umkreis der Zellen um jede Kanten-Ecke (Zellen).</summary>
    public const float KanteNah = 0.01f, RasterZelle = 0.004f;

    public const int RasterUmkreis = 3, MinZellen = 2;

    private static float Abstand2(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        var t = ab.LengthSquared() < 1e-12f ? 0f : Math.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
        return (a + (ab * t)).DistanceSquaredTo(p);
    }

    /// <summary>
    /// Kamera-Raster je Richtung (Kamera bei +d, schaut nach -d): nur Zellen bis RasterUmkreis um die Kanten-Ecken. Je Zelle der vorderste
    /// Treffer (groesste Tiefe entlang d) aller Dreiecke von Stoff und Haut. Rueckgabe: Lagen der Zellen, deren vorderster Treffer Haut
    /// naeher als KanteNah an einer Strecke der Schnittkante ist (nicht je Dreieck: die Dreiecke an der Kante reichen bis unter den Saum),
    /// wenn eine Richtung mindestens MinZellen solche Zellen hat.
    /// </summary>
    private static List<Vector3> KanteRaster(IEnumerable<(FigurHaut H, Vector3[] P)> stoff, IEnumerable<(FigurHaut H, Vector3[] P)> haut, List<(Vector3 A, Vector3 B)> strecken, List<Vector3> kante, Vector3[] richtungen)
    {
        var dreiecke = new List<(Vector3 A, Vector3 B, Vector3 C, bool Rot)>();
        foreach (var (h, p) in stoff)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3) { dreiecke.Add((p[h.Idx[i]], p[h.Idx[i + 1]], p[h.Idx[i + 2]], false)); }
        }
        foreach (var (h, p) in haut)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3) { dreiecke.Add((p[h.Idx[i]], p[h.Idx[i + 1]], p[h.Idx[i + 2]], true)); }
        }
        var r = new List<Vector3>();
        foreach (var d in richtungen)
        {
            var rechts = Vector3.Up.Cross(d).Normalized();
            var hoch = d.Cross(rechts).Normalized();
            (int, int) Zelle(Vector3 q) => ((int)MathF.Floor(q.Dot(rechts) / RasterZelle), (int)MathF.Floor(q.Dot(hoch) / RasterZelle));
            var zellen = new Dictionary<(int, int), (float Tiefe, bool Rot, Vector3 Q)>();
            var stoffT = new Dictionary<(int, int), (float T, int N)>();
            foreach (var q in kante)
            {
                var (cx, cy) = Zelle(q);
                for (var x = -RasterUmkreis; x <= RasterUmkreis; x++)
                {
                    for (var y = -RasterUmkreis; y <= RasterUmkreis; y++) { zellen[(cx + x, cy + y)] = (float.NegativeInfinity, false, Vector3.Zero); }
                }
            }
            foreach (var (a, b, c, rot) in dreiecke)
            {
                var (ax, ay, bx, by, cx, cy) = (a.Dot(rechts), a.Dot(hoch), b.Dot(rechts), b.Dot(hoch), c.Dot(rechts), c.Dot(hoch));
                var det = ((bx - ax) * (cy - ay)) - ((cx - ax) * (by - ay));
                if (MathF.Abs(det) < 1e-12f) { continue; }
                var x0 = (int)MathF.Floor(MathF.Min(ax, MathF.Min(bx, cx)) / RasterZelle);
                var x1 = (int)MathF.Floor(MathF.Max(ax, MathF.Max(bx, cx)) / RasterZelle);
                var y0 = (int)MathF.Floor(MathF.Min(ay, MathF.Min(by, cy)) / RasterZelle);
                var y1 = (int)MathF.Floor(MathF.Max(ay, MathF.Max(by, cy)) / RasterZelle);
                if ((x1 - x0 + 1) * (y1 - y0 + 1) > 4000) { _diagGross++; continue; }
                for (var x = x0; x <= x1; x++)
                {
                    for (var y = y0; y <= y1; y++)
                    {
                        if (!zellen.TryGetValue((x, y), out var alt)) { continue; }
                        var (px, py) = ((x + 0.5f) * RasterZelle, (y + 0.5f) * RasterZelle);
                        var u = (((px - ax) * (cy - ay)) - ((cx - ax) * (py - ay))) / det;
                        var v = (((bx - ax) * (py - ay)) - ((px - ax) * (by - ay))) / det;
                        if (u < 0f || v < 0f || u + v > 1f) { continue; }
                        var q = a + ((b - a) * u) + ((c - a) * v);
                        var tiefe = q.Dot(d);
                        if (tiefe > alt.Tiefe) { zellen[(x, y)] = (tiefe, rot, q); }
                        if (Diag && !rot) { var st0 = stoffT.GetValueOrDefault((x, y), (float.NegativeInfinity, 0)); stoffT[(x, y)] = (Math.Max(st0.Item1, tiefe), st0.Item2 + 1); }
                    }
                }
            }
            var rotZ = zellen.Values.Where(z => z.Rot && strecken.Any(st => Abstand2(z.Q, st.A, st.B) < KanteNah * KanteNah)).Select(z => z.Q).ToList();
            if (rotZ.Count >= MinZellen) { r.AddRange(rotZ); }
            if (Diag && rotZ.Count >= MinZellen)
            {
                var k0 = zellen.First(z => z.Value.Rot && z.Value.Q == rotZ[0]);
                var sT = stoffT.GetValueOrDefault(k0.Key, (float.NegativeInfinity, 0));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG raster dreiecke {dreiecke.Count} stoff {dreiecke.Count(x => !x.Rot)} zu gross {_diagGross} zellen {zellen.Count} stoff-zellen {stoffT.Count}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG raster zelle haut-tiefe {k0.Value.Tiefe:0.000} stoff-tiefe {sT.Item1:0.000} stoff-dreiecke {sT.Item2}"));
            }
            if (Diag && rotZ.Count >= MinZellen) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROCKDIAG raster richtung ({d.X:0.00},{d.Y:0.00},{d.Z:0.00}) zellen {rotZ.Count} erste ({rotZ[0].X:0.000},{rotZ[0].Y:0.000},{rotZ[0].Z:0.000})")); }
        }
        return r;
    }

    private static bool Innen(Vector3 s, Vector3 a, Vector3 b, Vector3 c, Vector3 n) =>
        (b - a).Cross(s - a).Dot(n) >= -1e-9f && (c - b).Cross(s - b).Dot(n) >= -1e-9f && (a - c).Cross(s - c).Dot(n) >= -1e-9f;

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                if (!HatRock(m.Kleidung)) { m.Wurzel.Free(); continue; }
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var e = Messen(m.Skelett, ap, m.Haut, m.Kleidung, FigurTabelle.FussBilderJeS, Diag && System.Environment.GetEnvironmentVariable("B2ROCKBEW") is { Length: > 0 } nurB ? nurB.Split(',') : null, melden: true);
                    var ga = Messen(m.Skelett, ap, m.Haut, m.Kleidung, 10, ProbeBewegungen, schubAussen: Probe);
                    var gb = Messen(m.Skelett, ap, m.Haut, m.Kleidung, 10, ProbeBewegungen, ohneRock: true);
                    if (e.Bilder == 0 || e.BeinEcken == 0 || e.Rot > 0)
                    {
                        rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Bein im Rock {k} {kl}: {e.Rot} von {e.Bilder} Bildern (Bein durch den Stoff {e.Durch} Ecken bis {e.MaxCm:0.0} cm, Schnittkante sichtbar {e.Kante} Ecken), zuerst {e.Erstes}"));
                    }
                    if (ga.Durch == 0) { rotListe.Add($"Gegenprobe Bein im Rock {k} {kl}: Bein 1 cm nach aussen sticht nicht durch (Pruefung blind)"); }
                    if (e.KantenEcken > 0 && gb.Kante == 0) { rotListe.Add($"Gegenprobe Bein im Rock {k} {kl}: ohne Rock keine Schnittkante zu sehen (Pruefung blind)"); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{e.Bilder},\"rot\":{e.Rot},\"durch_ecken\":{e.Durch},\"max_cm\":{e.MaxCm:0.00},\"kante_sichtbar\":{e.Kante},\"kanten_ecken\":{e.KantenEcken},\"bein_ecken\":{e.BeinEcken},\"gegenprobe_durch\":{ga.Durch},\"gegenprobe_kante\":{gb.Kante}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG rock {k} {kl}: bilder {e.Bilder} rot {e.Rot} (durch {e.Durch} ecken bis {e.MaxCm:0.00} cm, schnittkante sichtbar {e.Kante}; zuerst {e.Erstes}) bein-ecken {e.BeinEcken} kanten-ecken {e.KantenEcken}, gegenprobe 1 cm aussen durch {ga.Durch} (rot {ga.Rot} von {ga.Bilder}), gegenprobe ohne rock kante {gb.Kante} (rot {gb.Rot} von {gb.Bilder})"));
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
        }
        if (zeilen.Count == 0) { rotListe.Add("Bein im Rock: keine Kleidung mit Rock gefunden (Pruefung blind)"); }
        return string.Join(",\n", zeilen);
    }

    /// <summary>
    /// Dreiecke im Gitter fuer Strahlen. Anders als FigurDurch.Netz steht jedes Dreieck auch in den Nachbarzellen seiner Huelle: ein
    /// schraeger Strahl, der eine Zelle nur an der Ecke streift (Proben alle halbe Zelle), verpasst sonst dort liegende Dreiecke und
    /// "sieht" durch geschlossenen Stoff (Fund 16.12.: Schnittkante in Ruhe verdeckt, in Haltung unter 40 Grad scheinbar frei).
    /// </summary>
    internal sealed class Strahlnetz
    {
        private const float Z = 0.03f;
        private readonly List<(Vector3 A, Vector3 B, Vector3 C)> _d = [];
        private readonly Dictionary<(int, int, int), List<int>> _g = [];

        private static (int, int, int) Z3(Vector3 q) => ((int)MathF.Floor(q.X / Z), (int)MathF.Floor(q.Y / Z), (int)MathF.Floor(q.Z / Z));

        public static Strahlnetz Aus(IEnumerable<(FigurHaut H, Vector3[] P)> teile)
        {
            var n = new Strahlnetz();
            foreach (var (h, p) in teile)
            {
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var (a, b, c) = (p[h.Idx[i]], p[h.Idx[i + 1]], p[h.Idx[i + 2]]);
                    var k = n._d.Count;
                    n._d.Add((a, b, c));
                    var lo = Z3(new Vector3(MathF.Min(a.X, MathF.Min(b.X, c.X)), MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), MathF.Min(a.Z, MathF.Min(b.Z, c.Z))));
                    var hi = Z3(new Vector3(MathF.Max(a.X, MathF.Max(b.X, c.X)), MathF.Max(a.Y, MathF.Max(b.Y, c.Y)), MathF.Max(a.Z, MathF.Max(b.Z, c.Z))));
                    for (var x = lo.Item1 - 1; x <= hi.Item1 + 1; x++)
                    {
                        for (var y = lo.Item2 - 1; y <= hi.Item2 + 1; y++)
                        {
                            for (var z = lo.Item3 - 1; z <= hi.Item3 + 1; z++)
                            {
                                if (!n._g.TryGetValue((x, y, z), out var l)) { n._g[(x, y, z)] = l = []; }
                                l.Add(k);
                            }
                        }
                    }
                }
            }
            return n;
        }

        /// <summary>Abstand bis zum ersten Treffer (ab 0,5 mm), sonst float.MaxValue.</summary>
        public static float Erster(Strahlnetz netz, Vector3 o, Vector3 d, float weit)
        {
            var best = float.MaxValue;
            var kand = new HashSet<int>();
            var schritte = (int)MathF.Ceiling(weit / (Z * 0.5f));
            for (var s = 0; s <= schritte; s++)
            {
                if (netz._g.TryGetValue(Z3(o + (d * Math.Min(weit, s * Z * 0.5f))), out var l)) { kand.UnionWith(l); }
            }
            foreach (var di in kand)
            {
                var (a, b, c) = netz._d[di];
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
}
