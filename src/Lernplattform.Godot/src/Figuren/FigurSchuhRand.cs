// A 1.65.0 Teil 7 (Weisung P12-948 K1: "an den Schuhen von Frau Alltag und Mann Alltag steht die Kante zwischen Schuh und Sohle als
// grobe schwarze/graue Saegezaehne ab, vorher UND jetzt"). Ursache (Messung an der Quelle alltag/<W>_Alltag2.gltf): die Unterkante des
// Schuh-Oberteils laeuft ueber der Sohle im Zickzack: von oben gesehen liegt jede zweite Rand-Ecke auf dem Umriss der Sohle, die naechste
// 6 bis 32 mm weiter innen. Zwischen den Zacken sieht man die schwarze Sohle (Saegezahn).
//  - Bau (Glaetten): je Schuh und Fuss der Umriss der Sohle (Teilflaeche mit der tiefsten Ecke) als Abstand zur Sohlenmitte je Winkel
//    (Faecher Grad 2). Eine Rand-Ecke eines anderen Teils (Kante nur an einem Dreieck), die hoechstens Band ueber der Oberkante der
//    Sohle liegt und mehr als Zacke weiter innen als BEIDE Nachbarn auf dem Rand, kommt auf die Mitte ihrer Nachbarn (Abstand zum
//    Umriss); alle Ecken derselben Lage in allen Teilflaechen gleich (keine Naht reisst). Schalter B2VSCHUHRAND=aus nur fuer die Gegenprobe.
//  - Pruefung (Bericht, Abschnitt "schuhrand"): dieselbe Messung ueber alle Kleidungen mit eigener Sohle, alle Bewegungen des Spiels
//    (Anfang, Viertel, Mitte, Dreiviertel), beide Fuesse; seit Teil 8 je Rand-Ecke mit ihrer eigenen Haeutung in die Ruhelage
//    zurueckgerechnet (MessenBewegt; die Spitze haengt am Ballen, nicht am Fuss), nur die Rand-Ecken im Band der Ruhelage
//    (BandEcken). Rot: eine Zacke tiefer als Zacke. Gegenprobe je Koerper: jede
//    zweite Rand-Ecke im Band GegenprobeZacke nach innen: rot. Kleidungen ohne eigene Sohlen-Teilflaeche (Bauer, Waldlaeufer: ein Netz
//    mit Textur) stehen mit "ohne sohle" im Bericht und werden per Nahaufnahme geprueft.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSchuhRand
{
    /// <summary>Glaetten im Bau an (Vorgabe); B2VSCHUHRAND=aus nur fuer die Gegenprobe "alter Stand".</summary>
    public static readonly bool An = System.Environment.GetEnvironmentVariable("B2VSCHUHRAND") != "aus";

    /// <summary>Rand-Ecken bis so weit (m) ueber der Oberkante der Sohle zaehlen.</summary>
    public const float Band = 0.005f;

    /// <summary>Eine Ecke, die mehr als so weit (m) innen liegt als beide Nachbarn, ist eine Zacke.</summary>
    public const float Zacke = 0.003f;

    /// <summary>A 1.65.0 Teil 8: der Bau glaettet schon ab 1 mm (Pruefung rot ab 3 mm): in Bewegung kamen zu Rest-Zacken von 2-2,5 mm
    /// in Ruhe bis 1 mm dazu (Pruefung MessenBewegt, mann anzug 3,1 mm Joggen).</summary>
    public const float BauZacke = 0.001f;

    /// <summary>Zacke der Gegenprobe (m).</summary>
    public const float GegenprobeZacke = 0.01f;

    public const int Faecher = 180;

    private static readonly bool Diag = System.Environment.GetEnvironmentVariable("B2SCHUHDIAG") == "1";

    public static bool IstSchuh(string name) => name.Split('_').Skip(2).Contains("Schuhe");

    /// <summary>Eine Teilflaeche: Lagen (Ruhe- bzw. Fussrahmen), Dreiecke, Fuss je Ecke (true = links).</summary>
    public sealed record Flaeche(Vector3[] P, int[] Idx, bool[] Links);

    /// <summary>Rand-Ecken (Vertreter gleicher Lage) mit genau zwei Rand-Nachbarn je Teilflaeche (wie FigurBuendchenPruefung; die Rand-
    /// Schleifen der Schuhe sind an Ecken mit mehr als zwei Randkanten unterbrochen, darum nicht FigurSaum.Schleifen).</summary>
    private static List<(int V, int A, int B)> RandEcken(Flaeche f)
    {
        var (_, w) = FigurSaum.Schleifen(f.P, f.Idx);
        var kanten = new Dictionary<(int, int), int>();
        for (var i = 0; i + 2 < f.Idx.Length; i += 3)
        {
            for (var q = 0; q < 3; q++)
            {
                var (a, b) = (w[f.Idx[i + q]], w[f.Idx[i + ((q + 1) % 3)]]);
                if (a != b) { var key = a < b ? (a, b) : (b, a); kanten[key] = kanten.GetValueOrDefault(key) + 1; }
            }
        }
        var nach = new Dictionary<int, List<int>>();
        foreach (var ((a, b), _) in kanten.Where(x => x.Value == 1))
        {
            (nach.TryGetValue(a, out var la) ? la : nach[a] = []).Add(b);
            (nach.TryGetValue(b, out var lb) ? lb : nach[b] = []).Add(a);
        }
        return [.. nach.Where(x => x.Value.Count == 2).OrderBy(x => x.Key).Select(x => (x.Key, x.Value[0], x.Value[1]))];
    }

    private sealed class Umriss
    {
        public Vector2 Mitte;
        public float Oben;
        public float[] R = new float[Faecher];

        public int Fach(Vector3 q) => ((int)Math.Floor((Mathf.Atan2(q.Z - Mitte.Y, q.X - Mitte.X) + Mathf.Pi) / Mathf.Tau * Faecher) % Faecher + Faecher) % Faecher;

        /// <summary>Abstand (m) zum Umriss, negativ = innen.</summary>
        public float Aussen(Vector3 q) => new Vector2(q.X - Mitte.X, q.Z - Mitte.Y).Length() - R[Fach(q)];
    }

    private static Umriss? UmrissVon(Flaeche sohle, bool links)
    {
        var pk = sohle.Idx.Distinct().Where(v => sohle.Links[v] == links).Select(v => sohle.P[v]).ToList();
        if (pk.Count < 3) { return null; }
        var u = new Umriss { Mitte = new Vector2(pk.Average(q => q.X), pk.Average(q => q.Z)), Oben = pk.Max(q => q.Y) };
        foreach (var q in pk) { var f = u.Fach(q); u.R[f] = Math.Max(u.R[f], new Vector2(q.X - u.Mitte.X, q.Z - u.Mitte.Y).Length()); }
        // leere Faecher (an Spitze und Ferse liegen wenige Ecken der Sohle): linear zwischen den naechsten gefuellten Faechern
        if (u.R.All(x => x <= 0f)) { return null; }
        var voll = u.R.Select(x => x > 0f).ToArray();
        for (var i = 0; i < Faecher; i++)
        {
            if (voll[i]) { continue; }
            var (l, r) = (1, 1);
            while (!voll[(i - l + Faecher) % Faecher]) { l++; }
            while (!voll[(i + r) % Faecher]) { r++; }
            u.R[i] = ((u.R[(i - l + Faecher) % Faecher] * r) + (u.R[(i + r) % Faecher] * l)) / (l + r);
        }
        // Spitzen: groesster Wert der Nachbarfaecher (Umriss ist die aeussere Kante)
        var g = new float[Faecher];
        for (var i = 0; i < Faecher; i++) { g[i] = Math.Max(u.R[i], Math.Max(u.R[(i + 1) % Faecher], u.R[(i + Faecher - 1) % Faecher])); }
        u.R = g;
        return u;
    }

    /// <summary>Index der Sohle: Teilflaeche mit der tiefsten Ecke; -1 bei nur einer Teilflaeche (keine eigene Sohle).</summary>
    public static int Sohle(IReadOnlyList<Flaeche> f)
    {
        if (f.Count < 2) { return -1; }
        return Enumerable.Range(0, f.Count).Where(k => f[k].Idx.Length > 0).MinBy(k => f[k].Idx.Min(v => f[k].P[v].Y));
    }

    /// <summary>Zacken (Anzahl, tiefste in m) und je Zacke Teilflaeche, Ecke und neuer Abstand zum Umriss (Mitte der Nachbarn).</summary>
    public static (int Zacken, float Tiefst, List<(int K, int V, float Ziel, bool Links)> Stellen) Messen(IReadOnlyList<Flaeche> f, HashSet<(int K, int V)>? nur = null, float grenze = Zacke, bool mittel = false)
    {
        var stellen = new List<(int, int, float, bool)>();
        var tiefst = 0f;
        var so = Sohle(f);
        if (so < 0) { return (0, 0f, stellen); }
        foreach (var links in new[] { true, false })
        {
            if (UmrissVon(f[so], links) is not { } u) { continue; }
            if (Diag) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHUHDIAG sohle {so} links {links} oben {u.Oben:0.0000} mitte {u.Mitte} r {string.Join(" ", u.R.Where((_, i) => i % 15 == 0).Select(x => (x * 1000).ToString("0", CultureInfo.InvariantCulture)))}")); }
            for (var k = 0; k < f.Count; k++)
            {
                if (k == so) { continue; }
                if (Diag) { var re = RandEcken(f[k]).Where(x => f[k].Links[x.V] == links).ToList(); GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHUHDIAG flaeche {k} rand {re.Count} im band {re.Count(x => f[k].P[x.V].Y <= u.Oben + Band)} aussen {string.Join(" ", re.Where(x => f[k].P[x.V].Y <= u.Oben + Band).Take(30).Select(x => (u.Aussen(f[k].P[x.V]) * 1000).ToString("0", CultureInfo.InvariantCulture)))}")); }
                foreach (var (v, a, b) in RandEcken(f[k]))
                {
                    var (p, pa, pb) = (f[k].P[v], f[k].P[a], f[k].P[b]);
                    if (f[k].Links[v] != links) { continue; }
                    if (nur is null ? p.Y > u.Oben + Band || pa.Y > u.Oben + Band || pb.Y > u.Oben + Band : !nur.Contains((k, v)) || !nur.Contains((k, a)) || !nur.Contains((k, b))) { continue; }
                    var (o, oa, ob) = (u.Aussen(p), u.Aussen(pa), u.Aussen(pb));
                    // Bau (mittel): gegen die Mitte der Nachbarn; A 1.65.0 Teil 10: eine Rand-Ecke 3,4 mm innen neben einem Nachbarn, aber nur
                    // 0,6 mm tiefer als der andere, blieb stehen; in Bewegung ging der andere 3 mm nach aussen (Zacke 4,8 mm, mann alltag)
                    var tief = (mittel ? (oa + ob) * 0.5f : Math.Min(oa, ob)) - o;
                    if (tief <= grenze) { continue; }
                    stellen.Add((k, v, (oa + ob) * 0.5f, links));
                    tiefst = Math.Max(tiefst, tief);
                }
            }
        }
        return (stellen.Count, tiefst, stellen);
    }

    /// <summary>Rand-Ecken im Band ueber der Sohle in der Ruhelage (Teilflaeche, Ecke). In Bewegung werden genau diese Ecken gemessen:
    /// beugen sich die Zehen, steigt die Oberkante der Sohle, und das Band wuerde Rand-Ecken der Zunge und der Schnuerung erfassen,
    /// die keine Kante zwischen Schuh und Sohle sind (A 1.65.0 Teil 8, Fehlalarm 12-84 mm in Crawl/Walk/Sitting).</summary>
    public static HashSet<(int K, int V)> BandEcken(IReadOnlyList<Flaeche> f)
    {
        var r = new HashSet<(int, int)>();
        var so = Sohle(f);
        if (so < 0) { return r; }
        foreach (var links in new[] { true, false })
        {
            if (UmrissVon(f[so], links) is not { } u) { continue; }
            for (var k = 0; k < f.Count; k++)
            {
                if (k == so) { continue; }
                foreach (var (v, _, _) in RandEcken(f[k]))
                {
                    if (f[k].Links[v] == links && f[k].P[v].Y <= u.Oben + Band) { r.Add((k, v)); }
                }
            }
        }
        return r;
    }

    /// <summary>Gewichte der Rand-Ecken von der Sohle (Vorgabe an); B2VSCHUHGEWICHT=aus nur fuer den Vergleich.</summary>
    public static readonly bool GewichteAn = System.Environment.GetEnvironmentVariable("B2VSCHUHGEWICHT") != "aus";

    /// <summary>So viele Runden werden die Rand-Gewichte entlang des Randes geglaettet (GewichteVonSohle).</summary>
    /// A 1.66.0 Teil 12: 6 -> 12 Runden (Pruefung zj: Schuhrand 3,3-3,7 mm bei 5 Outfits; die Rand-Ecke kehrt in die Ruhelage zurueck,
    /// ihre Nachbarn mit 0,02-0,05 anderen Gewichten wanderten in Bewegung 3 mm nach aussen).
    public const int RandGlaetten = 12;

    /// <summary>A 1.66.0 Teil 14: Rand-Gewichte nach der Laenge des Fusses (Breite des Mittels laengs, m); B2VSCHUHLAENGS=aus = Stand zk.</summary>
    public static readonly float LaengsBreite = float.TryParse(System.Environment.GetEnvironmentVariable("B2VSCHUHBREITE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : 0.01f;

    public static readonly bool LaengsAn = System.Environment.GetEnvironmentVariable("B2VSCHUHLAENGS") != "aus";

    /// <summary>
    /// A 1.65.0 Teil 8: in Ruhe ist der Rand nach dem Glaetten gerade, in Bewegung kamen bis 7 mm Zacken zurueck (Pruefung MessenBewegt):
    /// die Rand-Ecken des Schuh-Oberteils hatten etwas andere Gewichte als die Sohle darunter (Ballen/Fuss bis 0,23 Unterschied) und
    /// wanderten gegen sie. Jetzt bekommt jede Rand-Ecke im Band (<see cref="BandEcken"/>) Knochen und Gewichte der naechsten Sohlen-Ecke
    /// desselben Fusses; so bewegen sich Kante und Sohle gleich. Rueckgabe: Zahl der Ecken.
    /// </summary>
    /// <summary>Versuch 3 (P12-989 N4): Rand-Gewichte von der Sohle genau darunter (B2VSCHUHFLAECHE=an).</summary>
    public static readonly bool FlaecheAn = System.Environment.GetEnvironmentVariable("B2VSCHUHFLAECHE") == "an";

    /// <summary>Ecken und Anteile des Sohlen-Dreiecks unter p (von oben, X/Z); liegt p ausserhalb, das naechste Dreieck mit dem naechsten
    /// Punkt darauf.</summary>
    private static (int, float)[]? SohlePunkt(Flaeche so, Vector3 p, bool links)
    {
        (int, float)[]? best = null;
        var bd = float.MaxValue;
        var q = new Vector2(p.X, p.Z);
        for (var i = 0; i + 2 < so.Idx.Length; i += 3)
        {
            var (ia, ib, ic) = (so.Idx[i], so.Idx[i + 1], so.Idx[i + 2]);
            if (so.Links[ia] != links) { continue; }
            var (a, b, c) = (new Vector2(so.P[ia].X, so.P[ia].Z), new Vector2(so.P[ib].X, so.P[ib].Z), new Vector2(so.P[ic].X, so.P[ic].Z));
            var (v0, v1, v2) = (b - a, c - a, q - a);
            var den = (v0.X * v1.Y) - (v1.X * v0.Y);
            if (MathF.Abs(den) < 1e-10f) { continue; }
            var w1 = ((v2.X * v1.Y) - (v1.X * v2.Y)) / den;
            var w2 = ((v0.X * v2.Y) - (v2.X * v0.Y)) / den;
            var w0 = 1f - w1 - w2;
            // ausserhalb: auf das Dreieck klemmen (Abstand als Guete)
            var (c0, c1, c2) = (Math.Max(0f, w0), Math.Max(0f, w1), Math.Max(0f, w2));
            var cs = c0 + c1 + c2;
            (c0, c1, c2) = (c0 / cs, c1 / cs, c2 / cs);
            var d = ((a * c0) + (b * c1) + (c * c2)).DistanceSquaredTo(q);
            if (d < bd - 1e-12f) { (bd, best) = (d, [(ia, c0), (ib, c1), (ic, c2)]); }
        }
        return best;
    }

    public static int GewichteVonSohle(MeshInstance3D m)
    {
        if (!GewichteAn) { return 0; }
        var flaechen = new List<Flaeche>();
        var arrays = new List<Godot.Collections.Array>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            arrays.Add(ar);
            var p = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Select(q => m.Transform * q).ToArray();
            flaechen.Add(new Flaeche(p, (int[])ar[(int)Mesh.ArrayType.Index], [.. p.Select(q => q.X > 0f)]));
        }
        var so = Sohle(flaechen);
        if (so < 0 || arrays[so][(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil) { return 0; }
        var band = BandEcken(flaechen);
        if (band.Count == 0) { return 0; }
        var sb = (int[])arrays[so][(int)Mesh.ArrayType.Bones];
        var sw = (float[])arrays[so][(int)Mesh.ArrayType.Weights];
        var sst = sb.Length / flaechen[so].P.Length;
        var sohle = flaechen[so].Idx.Distinct().ToArray();
        // je Lage (alle Ecken gleicher Lage in allen Teilflaechen, auch der Sohle, bekommen dieselben Gewichte: keine Naht reisst)
        static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
        var ziel = new Dictionary<(long, long, long), int>();
        foreach (var (k, v) in band)
        {
            var p = flaechen[k].P[v];
            var links = flaechen[k].Links[v];
            var best = -1;
            var bd = float.MaxValue;
            foreach (var q in sohle)
            {
                if (flaechen[so].Links[q] != links) { continue; }
                var d = flaechen[so].P[q].DistanceSquaredTo(p);
                if (d < bd) { (bd, best) = (d, q); }
            }
            if (best >= 0) { ziel.TryAdd(Lage(p), best); }
        }
        // A 1.65.0 Teil 10: Gewichte entlang des Randes glaetten (RandGlaetten Runden, je Ecke halb eigen, je ein Viertel die Nachbarn
        // auf dem Rand); beim Kriechen (Zehen stark gebeugt) liefen benachbarte Rand-Ecken mit verschiedenen Sohlen-Gewichten bis 4,7 mm
        // gegeneinander
        var gew = new Dictionary<(long, long, long), Dictionary<int, float>>();
        var lagePunkt = new Dictionary<(long, long, long), (Vector3 P, bool Links)>();
        foreach (var (k, v) in band) { lagePunkt.TryAdd(Lage(flaechen[k].P[v]), (flaechen[k].P[v], flaechen[k].Links[v])); }
        foreach (var (lage, q) in ziel)
        {
            var d = new Dictionary<int, float>();
            if (FlaecheAn && lagePunkt.TryGetValue(lage, out var lf) && SohlePunkt(flaechen[so], lf.P, lf.Links) is { } sp)
            {
                // Versuch 3 (P12-989 N4): Gewichte der Sohle genau unter der Rand-Ecke (Dreieck der Sohle von oben gesehen, Mischung nach
                // Flaechenanteilen); Kante und Sohle verformen sich dann wie ein Stueck, ohne Glaetten laengs des Randes
                foreach (var (q2, g) in sp)
                {
                    for (var j = 0; j < sst; j++) { if (sw[(q2 * sst) + j] > 0f) { d[sb[(q2 * sst) + j]] = d.GetValueOrDefault(sb[(q2 * sst) + j]) + (g * sw[(q2 * sst) + j]); } }
                }
                gew[lage] = d;
                continue;
            }
            if (LaengsAn && lagePunkt.TryGetValue(lage, out var lp))
            {
                // A 1.66.0 Teil 14 (Weisung P12-989 N4): Gewichte nach der Laenge des Fusses (Mittel der Sohle im Abstand LaengsBreite
                // laengs, quer egal): benachbarte Rand-Ecken bekommen Gewichte, die laengs des Fusses gleichmaessig zu- oder abnehmen. Mit der
                // naechsten Sohlen-Ecke je Rand-Ecke wechselten die Gewichte am Rand hin und her (Mann Hemd: 0,90 zwischen 0,86 und 0,92), beim
                // Kriechen blieb die mittlere Ecke zurueck (Zacke 3,9 mm). Schalter B2VSCHUHLAENGS=aus = Stand zk.
                var gs = 0f;
                foreach (var q2 in sohle)
                {
                    if (flaechen[so].Links[q2] != lp.Links) { continue; }
                    var dz = (flaechen[so].P[q2].Z - lp.P.Z) / LaengsBreite;
                    if (dz * dz > 9f) { continue; }
                    var g = MathF.Exp(-dz * dz);
                    gs += g;
                    for (var j = 0; j < sst; j++) { if (sw[(q2 * sst) + j] > 0f) { d[sb[(q2 * sst) + j]] = d.GetValueOrDefault(sb[(q2 * sst) + j]) + (g * sw[(q2 * sst) + j]); } }
                }
                if (gs > 0f) { gew[lage] = d.ToDictionary(x => x.Key, x => x.Value / gs); continue; }
                d.Clear();
            }
            for (var j = 0; j < sst; j++) { if (sw[(q * sst) + j] > 0f) { d[sb[(q * sst) + j]] = d.GetValueOrDefault(sb[(q * sst) + j]) + sw[(q * sst) + j]; } }
            gew[lage] = d;
        }
        var nachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
        for (var k = 0; k < flaechen.Count; k++)
        {
            if (k == so) { continue; }
            foreach (var (v, a, b) in RandEcken(flaechen[k]))
            {
                var lv = Lage(flaechen[k].P[v]);
                if (!gew.ContainsKey(lv)) { continue; }
                if (!nachbarn.TryGetValue(lv, out var nb)) { nachbarn[lv] = nb = []; }
                foreach (var x in new[] { a, b }) { var lx = Lage(flaechen[k].P[x]); if (gew.ContainsKey(lx) && lx != lv) { nb.Add(lx); } }
            }
        }
        for (var r = 0; r < (FlaecheAn ? 0 : RandGlaetten); r++)
        {
            var neuG = new Dictionary<(long, long, long), Dictionary<int, float>>();
            foreach (var (lage, d) in gew)
            {
                var nb = nachbarn.GetValueOrDefault(lage);
                if (nb is null || nb.Count == 0) { neuG[lage] = d; continue; }
                var m0 = d.ToDictionary(x => x.Key, x => x.Value * 0.5f);
                foreach (var l in nb) { foreach (var (kn, w) in gew[l]) { m0[kn] = m0.GetValueOrDefault(kn) + (w * 0.5f / nb.Count); } }
                neuG[lage] = m0;
            }
            gew = neuG;
        }
        var fertig = gew.ToDictionary(x => x.Key, x =>
        {
            var ob = x.Value.OrderByDescending(y => y.Value).ThenBy(y => y.Key).Take(sst).ToArray();
            var ws = ob.Sum(y => y.Value);
            return (Bo: Enumerable.Range(0, sst).Select(j => j < ob.Length ? ob[j].Key : 0).ToArray(), We: Enumerable.Range(0, sst).Select(j => j < ob.Length ? ob[j].Value / ws : 0f).ToArray());
        });
        var zahl = 0;
        var neu = new ArrayMesh();
        for (var k = 0; k < arrays.Count; k++)
        {
            var ar = arrays[k];
            var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / flaechen[k].P.Length;
            // A 1.66.0 Teil 11 (Fund voller Bau zg: Naht am Schuh offen nach "schuhrand" in allen Outfits mit Schuhen, z. B. mann alltag
            // 135 offene Naehte, Gewicht bis 0,22): seit die Rand-Gewichte entlang des Randes geglaettet werden (Teil 10), bekommen auch
            // die Sohlen-Ecken an derselben Lage die geglaetteten Gewichte (vorher behielten sie ihre eigenen, die Naht zur Sohle riss)
            if (ar[(int)Mesh.ArrayType.Bones].VariantType != Variant.Type.Nil)
            {
                var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
                var we = (float[])ar[(int)Mesh.ArrayType.Weights];
                for (var v = 0; v < flaechen[k].P.Length; v++)
                {
                    if (!fertig.TryGetValue(Lage(flaechen[k].P[v]), out var best)) { continue; }
                    for (var j = 0; j < st; j++)
                    {
                        bo[(v * st) + j] = j < sst ? best.Bo[j] : 0;
                        we[(v * st) + j] = j < sst ? best.We[j] : 0f;
                    }
                    zahl++;
                }
                ar[(int)Mesh.ArrayType.Bones] = bo;
                ar[(int)Mesh.ArrayType.Weights] = we;
            }
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
            neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
        }
        neu.ResourceName = m.Mesh.ResourceName;
        m.Mesh = neu;
        return zahl;
    }

    // ---------- Bau ----------

    /// <summary>So oft wird geglaettet (eine geglaettete Ecke kann ihren Nachbarn zur neuen Zacke machen).</summary>
    public const int Runden = 8;

    /// <summary>Zacken am Schuhrand des Outfits glaetten (Ruhelage, bis 0 oder Runden); Rueckgabe Zacken vorher und nachher.</summary>
    public static (int Vorher, int Nachher, float TiefstVorher) Glaetten(MeshInstance3D m)
    {
        var (vorher, nachher, tief) = GlaettenEinmal(m);
        for (var r = 1; r < Runden && nachher > 0 && An; r++) { nachher = GlaettenEinmal(m).Nachher; }
        return (vorher, nachher, tief);
    }

    private static (int Vorher, int Nachher, float TiefstVorher) GlaettenEinmal(MeshInstance3D m)
    {
        var flaechen = new List<Flaeche>();
        var arrays = new List<Godot.Collections.Array>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            arrays.Add(ar);
            var p = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Select(q => m.Transform * q).ToArray();
            flaechen.Add(new Flaeche(p, (int[])ar[(int)Mesh.ArrayType.Index], [.. p.Select(q => q.X > 0f)]));
        }
        var (vorher, tiefVorher, stellen) = Messen(flaechen, null, BauZacke, true);
        if (!An || vorher == 0) { return (vorher, vorher, tiefVorher); }
        var so = Sohle(flaechen);
        var ziel = new Dictionary<(long, long, long), Vector3>();
        static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
        foreach (var links in new[] { true, false })
        {
            if (UmrissVon(flaechen[so], links) is not { } u) { continue; }
            foreach (var (k, v, z, l) in stellen.Where(x => x.Links == links))
            {
                var p = flaechen[k].P[v];
                var d = new Vector2(p.X - u.Mitte.X, p.Z - u.Mitte.Y);
                if (d.Length() < 1e-5f) { continue; }
                var r = Math.Max(0f, u.R[u.Fach(p)] + z);
                var n = u.Mitte + (d.Normalized() * r);
                ziel[Lage(p)] = new Vector3(n.X, p.Y, n.Y);
            }
        }
        var inv = m.Transform.AffineInverse();
        var neu = new ArrayMesh();
        for (var k = 0; k < arrays.Count; k++)
        {
            var ar = arrays[k];
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            for (var i = 0; i < p.Length; i++)
            {
                if (ziel.TryGetValue(Lage(flaechen[k].P[i]), out var z)) { p[i] = inv * z; flaechen[k].P[i] = z; }
            }
            ar[(int)Mesh.ArrayType.Vertex] = p;
            var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
            neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
        }
        neu.ResourceName = m.Mesh.ResourceName;
        m.Mesh = neu;
        return (vorher, Messen(flaechen, null, BauZacke, true).Zacken, tiefVorher);
    }

    // ---------- Pruefung ----------

    /// <summary>Teilflaechen des Schuhs in der aktuellen Haltung, je Fuss in die Ruhelage des Fussknochens zurueckgerechnet.</summary>
    private static List<Flaeche> Lagen(Skeleton3D sk, List<FigurHaut> hs, bool ruhe)
    {
        var fl = sk.FindBone("foot_l");
        var fr = sk.FindBone("foot_r");
        var zurueckL = sk.GetBoneGlobalRest(fl) * sk.GetBoneGlobalPose(fl).AffineInverse();
        var zurueckR = sk.GetBoneGlobalRest(fr) * sk.GetBoneGlobalPose(fr).AffineInverse();
        var r = new List<Flaeche>();
        foreach (var h in hs)
        {
            var p = ruhe ? FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest) : FigurNetz.Gehaeutet(sk, h);
            var links = new bool[p.Length];
            foreach (var v in h.Punkte)
            {
                links[v] = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).EndsWith("_l", StringComparison.Ordinal);
                if (!ruhe) { p[v] = (links[v] ? zurueckL : zurueckR) * p[v]; }
            }
            r.Add(new Flaeche(p, h.Idx, links));
        }
        return r;
    }

    /// <summary>Haeutungs-Matrizen je Bind (wie FigurNetz.Gehaeutet).</summary>
    private static Transform3D[] Matrizen(Skeleton3D sk, FigurHaut h, bool ruhe)
    {
        var t = new Transform3D[h.Knochen.Length];
        for (var i = 0; i < t.Length; i++) { t[i] = (ruhe ? sk.GetBoneGlobalRest(h.Knochen[i]) : sk.GetBoneGlobalPose(h.Knochen[i])) * h.Bind[i]; }
        return t;
    }

    /// <summary>
    /// A 1.65.0 Teil 8: Messung in Bewegung. Teil 7 rechnete alle Ecken mit dem Fussknochen in die Ruhelage zurueck; die Spitze des Schuhs
    /// haengt aber am Ballen (ball_l/r) und knickt beim Gehen und Kriechen ab: Sohle und Oberteil lagen dann schraeg im Faecher-Umriss, der
    /// Umriss (groesster Abstand je Winkel ueber alle Hoehen der Sohle) passte nicht mehr zur Kante, Fehlalarm bis 84 mm. Jetzt wird je
    /// Rand-Ecke v ihre Nachbarn a, b mit der Haeutung von v in die Ruhelage zurueckgerechnet (Ruhe(v) * Pose(v)^-1); v selbst landet so
    /// genau auf seiner Ruhelage, a und b dort, wo sie relativ zu v in der Bewegung liegen. Gemessen wird gegen den Umriss der Sohle in Ruhe.
    /// Eine Zacke, die erst in der Bewegung entsteht (Nachbarn mit anderen Gewichten wandern gegen v), wird so gefunden; die Haltung des
    /// ganzen Schuhs zaehlt nicht. Nur Ecken aus <see cref="BandEcken"/>.
    /// </summary>
    public static (int Zacken, float Tiefst) MessenBewegt(IReadOnlyList<Flaeche> ruhe, IReadOnlyList<Vector3[]> bewegt, IReadOnlyList<Transform3D[]> tRuhe,
        IReadOnlyList<Transform3D[]> tBewegt, IReadOnlyList<FigurHaut> hs, HashSet<(int K, int V)> band)
    {
        var (zacken, tiefst) = (0, 0f);
        var so = Sohle(ruhe);
        if (so < 0) { return (0, 0f); }
        foreach (var links in new[] { true, false })
        {
            if (UmrissVon(ruhe[so], links) is not { } u) { continue; }
            for (var k = 0; k < ruhe.Count; k++)
            {
                if (k == so) { continue; }
                foreach (var (v, a, b) in RandEcken(ruhe[k]))
                {
                    if (ruhe[k].Links[v] != links || !band.Contains((k, v)) || !band.Contains((k, a)) || !band.Contains((k, b))) { continue; }
                    var zu = FigurNetz.Blend(tRuhe[k], hs[k], v) * FigurNetz.Blend(tBewegt[k], hs[k], v).AffineInverse();
                    var (o, oa, ob) = (u.Aussen(zu * bewegt[k][v]), u.Aussen(zu * bewegt[k][a]), u.Aussen(zu * bewegt[k][b]));
                    var tief = Math.Min(oa, ob) - o;
                    if (tief <= Zacke) { continue; }
                    if (Diag)
                    {
                        string Gw(int e) => string.Join("/", Enumerable.Range(0, hs[k].St).Where(j => hs[k].We[(e * hs[k].St) + j] > 0.01f).Select(j => string.Create(CultureInfo.InvariantCulture, $"{hs[k].Knochen[hs[k].Bo[(e * hs[k].St) + j]]}:{hs[k].We[(e * hs[k].St) + j]:0.00}")));
                        var (r0, ra, rb) = (u.Aussen(ruhe[k].P[v]), u.Aussen(ruhe[k].P[a]), u.Aussen(ruhe[k].P[b]));
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"SCHUHDIAG bewegt k{k} v{v} tief {tief * 1000:0.0} mm o {o * 1000:0.0}/{oa * 1000:0.0}/{ob * 1000:0.0} ruhe {r0 * 1000:0.0}/{ra * 1000:0.0}/{rb * 1000:0.0} p {ruhe[k].P[v]} gew {Gw(v)} | {Gw(a)} | {Gw(b)}"));
                    }
                    zacken++;
                    tiefst = Math.Max(tiefst, tief);
                }
            }
        }
        return (zacken, tiefst);
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            var gegen = -1;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var sk = m.Skelett;
                    var schuhe = m.Kleidung.Where(x => IstSchuh(x.Name.ToString())).Select(x => FigurNetz.HautVon(sk, x, null)).Where(x => x.Count >= 2).ToList();
                    if (schuhe.Count == 0)
                    {
                        zeilen.Add($" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"ohne_sohle\":true}}");
                        GD.Print($"FIGURPRUEFUNG schuhrand {k} {kl}: ohne sohle (ein Netz mit Textur, Pruefung per Nahaufnahme)");
                        continue;
                    }
                    if (gegen < 0)
                    {
                        // Gegenprobe: jede zweite Rand-Ecke im Band nach innen
                        var f = Lagen(sk, schuhe[0], true);
                        var bandG = BandEcken(f);
                        var so = Sohle(f);
                        var zaehl = 0;
                        foreach (var links in new[] { true, false })
                        {
                            if (UmrissVon(f[so], links) is not { } u) { continue; }
                            for (var q = 0; q < f.Count; q++)
                            {
                                if (q == so) { continue; }
                                foreach (var (v, _, _) in RandEcken(f[q]).Where(x => f[q].Links[x.V] == links && f[q].P[x.V].Y <= u.Oben + Band))
                                {
                                    if (zaehl++ % 2 != 0) { continue; }
                                    var p = f[q].P[v];
                                    var d = new Vector2(p.X - u.Mitte.X, p.Z - u.Mitte.Y);
                                    if (d.Length() > GegenprobeZacke * 2) { var n = d - (d.Normalized() * GegenprobeZacke); f[q].P[v] = new Vector3(u.Mitte.X + n.X, p.Y, u.Mitte.Y + n.Y); }
                                }
                            }
                        }
                        // derselbe Weg wie in Bewegung (MessenBewegt, Ruhe-Matrizen: Rueckrechnung = 1), Umriss der unveraenderten Sohle
                        var tR = schuhe[0].Select(h => Matrizen(sk, h, true)).ToList();
                        gegen = MessenBewegt(Lagen(sk, schuhe[0], true), f.Select(x => x.P).ToList(), tR, tR, schuhe[0], bandG).Zacken;
                    }
                    var ruheF = schuhe.Select(s => Lagen(sk, s, true)).ToList();
                    var band = ruheF.Select(BandEcken).ToList();
                    var tRuhe = schuhe.Select(s => s.Select(h => Matrizen(sk, h, true)).ToList()).ToList();
                    var (tiefst, wo, bilder, rot) = (0f, "", 0, 0);
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
                        {
                            FigurHaltung.Setzen(sk, a, t);
                            bilder++;
                            var (zacken, tf) = (0, 0f);
                            for (var si = 0; si < schuhe.Count; si++)
                            {
                                var bew = schuhe[si].Select(h => FigurNetz.Gehaeutet(sk, h)).ToList();
                                var tBew = schuhe[si].Select(h => Matrizen(sk, h, false)).ToList();
                                var (z, ti) = MessenBewegt(ruheF[si], bew, tRuhe[si], tBew, schuhe[si], band[si]);
                                zacken += z;
                                tf = Math.Max(tf, ti);
                            }
                            if (zacken > 0) { rot++; }
                            if (tf > tiefst) { (tiefst, wo) = (tf, string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s, {zacken} Zacken")); }
                        }
                    }
                    if (rot > 0) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Zacke am Schuhrand {k} {kl}: {rot} von {bilder} Bildern, tiefste Zacke {tiefst * 1000:0.0} mm ({wo}), Grenze {Zacke * 1000:0.0} mm")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rot},\"zacke_mm\":{tiefst * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG schuhrand {k} {kl}: rot {rot} von {bilder} bildern, tiefste zacke {tiefst * 1000:0.0} mm ({wo})"));
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
            if (gegen == 0) { rotListe.Add($"Gegenprobe Schuhrand {k}: gesetzte Zacken nicht gefunden (Pruefung blind)"); }
            zeilen.Add($" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"zacken\":{gegen}}}");
            GD.Print($"FIGURPRUEFUNG schuhrand gegenprobe {k}: zacken {gegen}");
        }
        return string.Join(",\n", zeilen);
    }
}
