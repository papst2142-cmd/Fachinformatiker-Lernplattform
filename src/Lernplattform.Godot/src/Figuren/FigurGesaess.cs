// A 1.65.0 (Weisung P12-939 Punkt 3, Nico-Fund 15.12.2026 12:12 MEZ "Huefte beim Joggen von der Seite zu schmal, hinteres Bein, kein
// Gesaess", alle Hosen). Ursache (Gegenaufnahme Koerper ohne Kleidung, Blatt "Huefte Ursache"): der Koerper hat beim Joggen ein Gesaess,
// die Hose nicht. Das Gesaess des Koerpers haengt in der Quelle ganz am Oberschenkel (Gewicht 1,0 bis auf Hoehe des Hueftgelenks), das
// Gesaess der Hose fast ganz am Becken (0,85-0,95). Geht das Bein nach hinten, geht das Gesaess des Koerpers mit, die Hose bleibt flach
// am Becken stehen; der Koerper verschwindet darunter (dort ist die Haut ausgeschnitten), von der Seite fehlt das Gesaess.
// Fix (Baustein 1a des Kleidungs-Anpassers, "Gewichte vom Koerper", zuerst an der Huefte):
//  1. KoerperGewichte: das Gesaess des Koerpers geht weich vom Becken zum Oberschenkel ueber (oben am Gelenk ObenAnteil am Oberschenkel,
//     unten an der Gesaessfalte ganz), statt ganz am Oberschenkel. So bleibt das Gesaess auch beim Anheben des Beins (Hocken, Sitzen,
//     Krabbeln) stehen und kippt nicht mit nach vorn (in der Quelle lag es dann bis 6 cm VOR dem Gelenk).
//  2. HoseGewichte: jede Hosen-Ecke im Hueftbereich bekommt die Gewichte des Koerpers an derselben Stelle (Mittel der naechsten Ecken,
//     nach Abstand gewichtet), am Rand des Bereichs weich in die eigenen uebergehend. Gleiche Lage = gleiche Gewichte (Naehte bleiben zu).
//  3. Pruefen (Zeile "gesaess" im Baubericht, liest FigurHueftePruefung): in jeder Bewegung des Spiels (Anfang, 1/4, Mitte, 3/4) liegt
//     das Gesaess des Koerpers hoechstens Ueberstand hinter der Kleidung (sonst ist die Kleidung dort flacher als der Koerper).
//     Gegenprobe je Hose: dieselbe Messung mit den Gewichten der Quelle muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurGesaess
{
    /// <summary>Anteil des Oberschenkels am Gesaess auf Hoehe des Hueftgelenks (oben); nach unten bis zur Gesaessfalte steigt er auf 1.</summary>
    public const float ObenAnteil = 0.3f;

    /// <summary>Gesaess relativ zum Hueftgelenk (m): von Oben ueber bis Falte unter dem Gelenk, ab Hinten hinter dem Gelenk, Seite.</summary>
    public const float Oben = 0.04f, Falte = 0.16f, HintenAb = 0.01f, HintenVoll = 0.04f, Seite = 0.14f;

    /// <summary>Bereich der Hose mit den Gewichten des Koerpers (m relativ zum Gelenk): ganzes Bein (Unten bis unter den Fuss) bis Oben
    /// ueber dem Gelenk voll, oberer Rand weich (Bund und Taille behalten ihre Gewichte, dort folgt die Hose dem Oberteil).</summary>
    public const float HoseUnten = 1.2f, HoseOben = 0.15f, HoseRand = 0.06f;

    /// <summary>Naechste Koerper-Ecken je Hosen-Ecke.</summary>
    public const int Nachbarn = 6;

    /// <summary>Pruefung: so weit (m) darf das Gesaess des Koerpers hinter der Kleidung hervorstehen.</summary>
    public const float Ueberstand = 0.003f;

    public static bool IstHose(string name)
    {
        var w = name.Split('_').Skip(2).ToArray();
        return w.Any(x => x is "Hose" or "Jeans" or "Legs");
    }

    private static float Glatt(float a, float b, float x)
    {
        var t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Hueftgelenke l und r am Ort im Modell (aus den Bind-Posen des Koerpers; Ruhelagen werden immer am Ort im Modell
    /// verglichen, nie ueber die Ruhehaltung des Skeletts: die Kleidung ist in einer anderen Haltung gebunden als der Koerper).</summary>
    private static (int Knochen, Vector3 G)[] Gelenke(Skeleton3D sk, FigurHaut koerper) =>
        [.. new[] { "thigh_l", "thigh_r" }.Select(n =>
        {
            var kn = sk.FindBone(n);
            var bi = Array.IndexOf(koerper.Knochen, kn);
            if (bi < 0) { throw new InvalidOperationException($"Gesaess: Koerper ohne {n}"); }
            return (kn, koerper.Bind[bi].AffineInverse().Origin);
        })];

    private static ArrayMesh NeuMitGewichten(MeshInstance3D m, List<(int[] Bo, float[] We)> je)
    {
        var neu = new ArrayMesh();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            var st = je[k].Bo.Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
            ar[(int)Mesh.ArrayType.Bones] = je[k].Bo;
            ar[(int)Mesh.ArrayType.Weights] = je[k].We;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
            neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
        }
        neu.ResourceName = m.Mesh.ResourceName;
        return neu;
    }

    /// <summary>Schritt 1: Gesaess des Koerpers weich vom Becken zum Oberschenkel. Rueckgabe: Zahl geaenderter Ecken.</summary>
    public static int KoerperGewichte(Skeleton3D sk, MeshInstance3D koerper)
    {
        var becken = sk.FindBone("pelvis");
        var hs = FigurNetz.HautVon(sk, koerper, null);
        var gel = Gelenke(sk, hs[0]);
        var je = new List<(int[], float[])>();
        var geaendert = 0;
        foreach (var h in hs)
        {
            var ruhe = h.V;
            var bo = (int[])h.Bo.Clone();
            var we = (float[])h.We.Clone();
            var bi = Array.IndexOf(h.Knochen, becken);
            foreach (var v in h.Punkte)
            {
                foreach (var (ok, g) in gel)
                {
                    var d = ruhe[v] - g;
                    if ((g.X > 0f) != (ruhe[v].X > 0f) || Math.Abs(d.X) > Seite || d.Y > Oben || d.Y < -Falte) { continue; }
                    var hinten = Glatt(-HintenAb, -HintenVoll, d.Z);
                    if (hinten <= 0f) { continue; }
                    var ki = Array.IndexOf(h.Knochen, ok);
                    var u = Math.Clamp((Oben - d.Y) / (Oben + Falte), 0f, 1f);
                    var ziel = ObenAnteil + ((1f - ObenAnteil) * u * u);
                    var j = -1;
                    for (var q = 0; q < h.St; q++) { if (bo[(v * h.St) + q] == ki && we[(v * h.St) + q] > 0f) { j = q; } }
                    if (j < 0 || we[(v * h.St) + j] <= ziel || bi < 0) { continue; }
                    var weg = (we[(v * h.St) + j] - ziel) * hinten;
                    we[(v * h.St) + j] -= weg;
                    // Platz fuer das Becken: schon vorhanden, sonst ein freier, sonst der kleinste andere (sein Gewicht faellt weg)
                    var jb = Enumerable.Range(0, h.St).FirstOrDefault(q => q != j && bo[(v * h.St) + q] == bi && we[(v * h.St) + q] > 0f, -1);
                    if (jb < 0)
                    {
                        jb = Enumerable.Range(0, h.St).Where(q => q != j).OrderBy(q => we[(v * h.St) + q]).ThenBy(q => q).First();
                        bo[(v * h.St) + jb] = bi;
                        we[(v * h.St) + jb] = 0f;
                    }
                    we[(v * h.St) + jb] += weg;
                    var s = 0f;
                    for (var q = 0; q < h.St; q++) { s += we[(v * h.St) + q]; }
                    for (var q = 0; q < h.St; q++) { we[(v * h.St) + q] /= s; }
                    geaendert++;
                }
            }
            je.Add((bo, we));
        }
        if (geaendert > 0) { koerper.Mesh = NeuMitGewichten(koerper, je); }
        return geaendert;
    }

    /// <summary>Bund unter dem Oberteil (A 1.65.0, Weisung P12-957 N1): Hosen-Ecken, die so weit (m) ueber dem Saum des Oberteils
    /// darueber liegen, bekommen voll die Gewichte der naechsten Oberteil-Ecke (BundRand weicher Uebergang darunter); Oberteil-Ecke
    /// hoechstens BundNah entfernt. Saum je Richtung um die Koerperachse (BundSektoren).</summary>
    public const float BundVoll = 0.03f, BundNah = 0.05f;
    public const int BundSektoren = 48;

    /// <summary>Nur fuer Vergleich/Gegenprobe (Schalter B2VBUND=aus): Bund behaelt seine Gewichte (Stand vor P12-957).</summary>
    public static bool BundAus => System.Environment.GetEnvironmentVariable("B2VBUND") == "aus";

    /// <summary>
    /// Schritt 3 (nach HoseGewichte fuer Hose und Oberteil): der Bund unter dem Oberteil bekommt dessen Gewichte, damit beide Schichten
    /// in jeder Haltung gleich laufen (Fund N1: beim Rennen stieg der Bund hinten ueber den Pullover-Saum, Pulli-Fetzen in der Hose).
    /// Gleiche Gewichte = gleiche Verformung: der Abstand der Schichten aus der Ruhe bleibt. Rueckgabe: Zahl geaenderter Ecken.
    /// </summary>
    public static int Bund(Skeleton3D sk, MeshInstance3D hose, IEnumerable<MeshInstance3D> oben)
    {
        if (BundAus) { return 0; }
        var op = new List<Vector3>();
        var ow = new List<Dictionary<int, float>>();
        foreach (var om in oben)
        {
            foreach (var h in FigurNetz.HautVon(sk, om, null))
            {
                foreach (var v in h.Punkte)
                {
                    op.Add(h.V[v]);
                    ow.Add(Gewichte(h, v));
                }
            }
        }
        if (op.Count == 0) { return 0; }
        var mitte = op.Aggregate(Vector3.Zero, (a, b) => a + b) / op.Count;
        int Sektor(Vector3 q) => (int)MathF.Floor(((MathF.Atan2(q.Z - mitte.Z, q.X - mitte.X) / MathF.Tau) + 1f) * BundSektoren) % BundSektoren;
        var saum = Enumerable.Repeat(float.PositiveInfinity, BundSektoren).ToArray();
        foreach (var q in op) { var s0 = Sektor(q); saum[s0] = Math.Min(saum[s0], q.Y); }
        return Uebernehmen(sk, hose, r =>
        {
            var f = Glatt(0f, BundVoll, r.Y - saum[Sektor(r)]);
            if (f <= 0f) { return (0f, null); }
            var (ni, nd) = (-1, float.PositiveInfinity);
            for (var i = 0; i < op.Count; i++)
            {
                var d2 = op[i].DistanceSquaredTo(r);
                if (d2 < nd) { (ni, nd) = (i, d2); }
            }
            return nd > BundNah * BundNah ? (0f, null) : (f, ow[ni]);
        });
    }

    /// <summary>Gewichte einer Ecke (Knochen des Skeletts -> Gewicht).</summary>
    public static Dictionary<int, float> Gewichte(FigurHaut h, int v)
    {
        var d = new Dictionary<int, float>();
        for (var q = 0; q < h.St; q++)
        {
            var w = h.We[(v * h.St) + q];
            if (w > 0f) { d[h.Knochen[h.Bo[(v * h.St) + q]]] = d.GetValueOrDefault(h.Knochen[h.Bo[(v * h.St) + q]]) + w; }
        }
        return d;
    }

    /// <summary>
    /// Mischt in jede Ecke von <paramref name="ziel"/> die Gewichte, die <paramref name="wahl"/> fuer ihre Ruhelage nennt, mit dem
    /// Anteil F (0 = eigene bleiben, 1 = ganz uebernehmen). Rueckgabe: Zahl geaenderter Ecken.
    /// </summary>
    public static int Uebernehmen(Skeleton3D sk, MeshInstance3D ziel, Func<Vector3, (float F, Dictionary<int, float>? W)> wahl)
    {
        var je = new List<(int[], float[])>();
        var geaendert = 0;
        foreach (var h in FigurNetz.HautVon(sk, ziel, null))
        {
            var bo = (int[])h.Bo.Clone();
            var we = (float[])h.We.Clone();
            var bindVon = new Dictionary<int, int>();
            for (var i = 0; i < h.Knochen.Length; i++) { bindVon.TryAdd(h.Knochen[i], i); }
            foreach (var v in h.Punkte)
            {
                var (f, fremd) = wahl(h.V[v]);
                if (f <= 0f || fremd is null) { continue; }
                var misch = new Dictionary<int, float>();
                foreach (var (kn, w) in fremd) { misch[kn] = misch.GetValueOrDefault(kn) + (f * w); }
                foreach (var (kn, w) in Gewichte(h, v)) { misch[kn] = misch.GetValueOrDefault(kn) + ((1f - f) * w); }
                var ob = misch.Where(x => bindVon.ContainsKey(x.Key) && x.Value > 1e-4f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(h.St).ToArray();
                var ws = ob.Sum(x => x.Value);
                for (var q = 0; q < h.St; q++)
                {
                    bo[(v * h.St) + q] = q < ob.Length ? bindVon[ob[q].Key] : 0;
                    we[(v * h.St) + q] = q < ob.Length ? ob[q].Value / ws : 0f;
                }
                geaendert++;
            }
            je.Add((bo, we));
        }
        if (geaendert > 0) { ziel.Mesh = NeuMitGewichten(ziel, je); }
        return geaendert;
    }

    /// <summary>Schritt 2: Hosen-Ecken im Hueftbereich mit den Gewichten des Koerpers. Rueckgabe: Zahl geaenderter Ecken.</summary>
    /// <summary>A 1.66.0 Teil 12 (P12-983, Saum-Zacken in Bewegung): offene Oberteile, die von den Schultern haengen (Blazer, Sakko, Jacke;
    /// bei Bauer und Waldlaeufer machte es die Saum-Stufen groesser, dort bleiben die Koerper-Gewichte), bekommen die
    /// Koerper-Gewichte nur, wo sie am Koerper anliegen: voll bis AnliegendVoll Abstand zur naechsten Koerper-Ecke, keine ab AnliegendNull.
    /// Ein frei haengender Saum (Blazer vorn zwischen den Beinen, Sakko-Seite ueber dem Oberschenkel) folgte sonst dem naechsten
    /// Oberschenkel: Mitte blieb beim Sitzen am Becken, die Nachbarn gingen mit den Beinen hoch (Spitze 12 mm), die Seite kippte beim
    /// Sprint mit dem Bein (Stufe 44,5 mm). Schalter B2OBENANLIEGEND=aus = alt (Gegenprobe).</summary>
    public const float AnliegendVoll = 0.015f, AnliegendNull = 0.04f;

    /// <summary>A 1.68.0 (Nico 19.12., Blazer-Saum seitlich zackig an der Huefte beim Rennen): beim Hosenanzug endet die Rampe erst bei
    /// 8 cm (vorher 4 cm), der Saum folgt dem Bein weicher. Nur Hosenanzug (andere Outfits nicht geprueft). Schalter B2ANLIEGENDNULL=alt = 4 cm.</summary>
    public const float AnliegendNullHosenanzug = 0.08f;

    public static bool AnliegendAus => System.Environment.GetEnvironmentVariable("B2OBENANLIEGEND") == "aus";

    public static int HoseGewichte(Skeleton3D sk, MeshInstance3D koerper, MeshInstance3D hose, bool nurAnliegend = false)
    {
        var anliegendNull = hose.Name.ToString().Contains("_Hosenanzug_", StringComparison.Ordinal) && System.Environment.GetEnvironmentVariable("B2ANLIEGENDNULL") != "alt" ? AnliegendNullHosenanzug : AnliegendNull;
        var kh = FigurNetz.HautVon(sk, koerper, null);
        var gel = Gelenke(sk, kh[0]);
        var gy = (gel[0].G.Y + gel[1].G.Y) / 2f;
        var kp = new List<Vector3>();
        var kw = new List<Dictionary<int, float>>();
        foreach (var h in kh)
        {
            var r = h.V;
            foreach (var v in h.Punkte)
            {
                if (r[v].Y < gy - HoseUnten - HoseRand - 0.05f || r[v].Y > gy + HoseOben + HoseRand + 0.05f) { continue; }
                var d = new Dictionary<int, float>();
                for (var q = 0; q < h.St; q++)
                {
                    var w = h.We[(v * h.St) + q];
                    if (w > 0f) { d[h.Knochen[h.Bo[(v * h.St) + q]]] = d.GetValueOrDefault(h.Knochen[h.Bo[(v * h.St) + q]]) + w; }
                }
                kp.Add(r[v]);
                kw.Add(d);
            }
        }
        var hs = FigurNetz.HautVon(sk, hose, null);
        var je = new List<(int[], float[])>();
        var geaendert = 0;
        var cache = new Dictionary<(int, int, int), (int[] Bo, float[] We)>();
        foreach (var h in hs)
        {
            var r = h.V;
            var bo = (int[])h.Bo.Clone();
            var we = (float[])h.We.Clone();
            var bindVon = new Dictionary<int, int>();
            for (var i = 0; i < h.Knochen.Length; i++) { bindVon.TryAdd(h.Knochen[i], i); }
            foreach (var v in h.Punkte)
            {
                var dy = r[v].Y - gy;
                var f = Math.Min(Glatt(-HoseUnten - HoseRand, -HoseUnten, dy), 1f - Glatt(HoseOben, HoseOben + HoseRand, dy));
                if (f <= 0f) { continue; }
                // gleiche Lage = gleiche Gewichte (Naehte): Ergebnis je gerundeter Lage merken
                var key = ((int)MathF.Round(h.V[v].X * 1e5f), (int)MathF.Round(h.V[v].Y * 1e5f), (int)MathF.Round(h.V[v].Z * 1e5f));
                if (!cache.TryGetValue(key, out var fertig))
                {
                    var naechste = Enumerable.Range(0, kp.Count).Select(i => (i, d: kp[i].DistanceSquaredTo(r[v]))).OrderBy(x => x.d).ThenBy(x => x.i).Take(Nachbarn).ToArray();
                    if (nurAnliegend && !AnliegendAus && naechste.Length > 0) { f *= 1f - Glatt(AnliegendVoll, anliegendNull, MathF.Sqrt(naechste[0].d)); }
                    var summe = new Dictionary<int, float>();
                    var gs = 0f;
                    foreach (var (i, d2) in naechste)
                    {
                        var g = 1f / (MathF.Sqrt(d2) + 0.002f);
                        gs += g;
                        foreach (var (kn, w) in kw[i]) { summe[kn] = summe.GetValueOrDefault(kn) + (g * w); }
                    }
                    var eigen = new Dictionary<int, float>();
                    for (var q = 0; q < h.St; q++)
                    {
                        var w = h.We[(v * h.St) + q];
                        if (w > 0f) { eigen[h.Knochen[h.Bo[(v * h.St) + q]]] = eigen.GetValueOrDefault(h.Knochen[h.Bo[(v * h.St) + q]]) + w; }
                    }
                    var misch = new Dictionary<int, float>();
                    foreach (var (kn, w) in summe) { misch[kn] = misch.GetValueOrDefault(kn) + (f * w / gs); }
                    foreach (var (kn, w) in eigen) { misch[kn] = misch.GetValueOrDefault(kn) + ((1f - f) * w); }
                    var oben = misch.Where(x => bindVon.ContainsKey(x.Key) && x.Value > 1e-4f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(h.St).ToArray();
                    var ws = oben.Sum(x => x.Value);
                    var nb = new int[h.St];
                    var nw = new float[h.St];
                    for (var q = 0; q < h.St; q++)
                    {
                        nb[q] = q < oben.Length ? bindVon[oben[q].Key] : 0;
                        nw[q] = q < oben.Length ? oben[q].Value / ws : 0f;
                    }
                    fertig = (nb, nw);
                    cache[key] = fertig;
                }
                for (var q = 0; q < h.St; q++)
                {
                    bo[(v * h.St) + q] = fertig.Bo[q];
                    we[(v * h.St) + q] = fertig.We[q];
                }
                geaendert++;
            }
            je.Add((bo, we));
        }
        if (geaendert > 0) { hose.Mesh = NeuMitGewichten(hose, je); }
        return geaendert;
    }

    /// <summary>Koerper-Ecken unter der Hose an der Huefte (Ruhe hoechstens UnterHose von einer Hosen-Ecke entfernt, Hoehe HueftUnten
    /// unter bis HueftOben ueber dem Gelenk).</summary>
    public const float UnterHose = 0.04f, HueftUnten = 0.30f, HueftOben = 0.02f;

    /// <summary>Schritt zwischen den Beinen und Gesaessnaht (m von der Mitte, Koerper-Ecke und Hosen-Ecke): nicht gemessen, dort ist die Haut ausgeschnitten und von aussen nichts zu
    /// sehen; die Hose haengt dort in der Quelle frei (in tiefem Hocken laege der Koerper sonst bis 15 cm "draussen").</summary>
    public const float SchrittMitte = 0.045f;

    /// <summary>Gemessen wird Gesaess und Seite der Huefte: hoechstens VornBis vor dem Hueftgelenk (m). Vorn an der Leiste faltet sich
    /// beim Anheben des Beins der Koerper selbst ineinander (wie die Kniekehle); dort liegt keine Silhouette, die die Hose zeigen muesste.</summary>
    public const float VornBis = 0.02f;

    /// <summary>Gitter der Hosen-Ecken (Zelle 3 cm) fuer die Suche der naechsten Ecke.</summary>
    private sealed class Gitter
    {
        private const float Zelle = 0.03f;
        private readonly Dictionary<(int, int, int), List<int>> _z = [];
        private readonly Vector3[] _p;
        private static (int, int, int) Z(Vector3 p) => ((int)MathF.Floor(p.X / Zelle), (int)MathF.Floor(p.Y / Zelle), (int)MathF.Floor(p.Z / Zelle));

        public Gitter(Vector3[] p)
        {
            _p = p;
            for (var i = 0; i < p.Length; i++)
            {
                var z = Z(p[i]);
                if (!_z.TryGetValue(z, out var l)) { _z[z] = l = []; }
                l.Add(i);
            }
        }

        public int Naechste(Vector3 q, float max)
        {
            var (x, y, z) = Z(q);
            var (best, bd) = (-1, max * max);
            for (var a = -1; a <= 1; a++)
            {
                for (var b = -1; b <= 1; b++)
                {
                    for (var c = -1; c <= 1; c++)
                    {
                        if (!_z.TryGetValue((x + a, y + b, z + c), out var l)) { continue; }
                        foreach (var i in l)
                        {
                            var d = _p[i].DistanceSquaredTo(q);
                            if (d < bd || (d == bd && i < best)) { (best, bd) = (i, d); }
                        }
                    }
                }
            }
            return best;
        }
    }

    private static (int, int, int) Lage(Vector3 p) => ((int)MathF.Round(p.X * 1e5f), (int)MathF.Round(p.Y * 1e5f), (int)MathF.Round(p.Z * 1e5f));

    /// <summary>Hosen in einer Haltung: Ecken (alle Flaechen hintereinander), je Ecke die anliegenden Dreiecke, Normalen der Dreiecke
    /// (nach aussen), Rand: Ecke an einer offenen Kante (Bund, Saum; Kanten nach Lage am Ort im Modell verschweisst, Naehte zaehlen nicht).</summary>
    private sealed class HosenLage
    {
        public Vector3[] P = [];
        public int[][] Dreiecke = [];
        public int[] Idx = [];
        public bool[] Rand = [];
        private readonly List<FigurHaut> _hs;

        public HosenLage(List<FigurHaut> hs)
        {
            _hs = hs;
            var kanten = new Dictionary<((int, int, int), (int, int, int)), int>();
            var idx = new List<int>();
            var off = 0;
            foreach (var h in hs)
            {
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    for (var e = 0; e < 3; e++)
                    {
                        var a = Lage(h.V[h.Idx[i + e]]);
                        var b = Lage(h.V[h.Idx[i + ((e + 1) % 3)]]);
                        var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                        kanten[key] = kanten.GetValueOrDefault(key) + 1;
                    }
                    idx.Add(off + h.Idx[i]);
                    idx.Add(off + h.Idx[i + 1]);
                    idx.Add(off + h.Idx[i + 2]);
                }
                off += h.V.Length;
            }
            Idx = [.. idx];
            var randLage = new HashSet<(int, int, int)>();
            foreach (var (k, c) in kanten) { if (c == 1) { randLage.Add(k.Item1); randLage.Add(k.Item2); } }
            var je = Enumerable.Range(0, off).Select(_ => new List<int>()).ToArray();
            for (var f = 0; f < Idx.Length / 3; f++) { for (var e = 0; e < 3; e++) { je[Idx[(f * 3) + e]].Add(f); } }
            Dreiecke = [.. je.Select(l => l.ToArray())];
            Rand = [.. hs.SelectMany(h => h.V.Select(v => randLage.Contains(Lage(v))))];
            P = [.. hs.SelectMany(h => h.V)];
        }

        /// <summary>Lage der Ecken und Normalen der Dreiecke (nach aussen) in der Haltung (ruhe: Ort im Modell).</summary>
        public (Vector3[] P, Vector3[] N) In(Skeleton3D sk, bool ruhe)
        {
            var p = ruhe ? P : [.. _hs.SelectMany(h => FigurNetz.Gehaeutet(sk, h))];
            var n = new Vector3[Idx.Length / 3];
            for (var f = 0; f < n.Length; f++)
            {
                // Godot: Vorderseite im Uhrzeigersinn, die Normale nach aussen ist (c - a) x (b - a)
                var a = p[Idx[f * 3]];
                var c = (p[Idx[(f * 3) + 2]] - a).Cross(p[Idx[(f * 3) + 1]] - a);
                n[f] = c.LengthSquared() > 1e-16f ? c.Normalized() : Vector3.Zero;
            }
            return (p, n);
        }

        /// <summary>Wie weit q vor der Hose an Ecke i liegt: kleinster Abstand vor den anliegenden Dreiecken (an einer Falte nach innen
        /// zaehlt nur, was vor allen liegt).</summary>
        public float Vor(Vector3[] p, Vector3[] n, int i, Vector3 q)
        {
            var d = float.PositiveInfinity;
            foreach (var f in Dreiecke[i]) { if (n[f] != Vector3.Zero) { d = Math.Min(d, (q - p[i]).Dot(n[f])); } }
            return d;
        }
    }

    /// <summary>
    /// Schritt 3: in jeder Bewegung des Spiels (Anfang, 1/4, Mitte, 3/4) sticht keine Koerper-Ecke unter der Hose an der Huefte mehr als
    /// Ueberstand aus der Hose heraus (Abstand zur Ebene der naechsten Hosen-Ecke, nach aussen). Sonst ist die Hose dort schmaler als der
    /// Koerper (Nicos Fund: vorn an der Leiste und hinten am Gesaess, hinteres Bein). Rueckgabe: Bilder, rote Bilder, groesster Ueberstand, wo.
    /// </summary>
    public static (int Bilder, int Rot, float Max, string Wo) Pruefen(Skeleton3D sk, AnimationPlayer ap, MeshInstance3D koerper, List<MeshInstance3D> hosen, Dictionary<MeshInstance3D, Mesh>? ersatz, float[]? jeEcke = null)
    {
        Mesh M(MeshInstance3D m) => ersatz is not null && ersatz.TryGetValue(m, out var e) ? e : m.Mesh;
        var kh = FigurNetz.HautVon(sk, M(koerper), koerper.Skin, null);
        var gel = Gelenke(sk, kh[0]);
        var gy = (gel[0].G.Y + gel[1].G.Y) / 2f;
        var hs = hosen.SelectMany(m => FigurNetz.HautVon(sk, M(m), m.Skin, null)).ToList();
        var hl = new HosenLage(hs);
        var (hr, hrn) = hl.In(sk, true);
        var gr = new Gitter(hr);
        // Paare in Ruhe: Koerper-Ecke unter der Hose -> naechste Hosen-Ecke (kein Rand: Bund, Saum; Koerper innen). In jeder Haltung
        // wird an derselben Hosen-Ecke gemessen (sonst sprang die Suche im Schritt auf das andere Bein).
        var paare = kh.Select(h =>
        {
            var r = h.V;
            return h.Punkte.Select(v => (v, i: r[v].Y > gy - HueftUnten && r[v].Y < gy + HueftOben ? gr.Naechste(r[v], UnterHose) : -1))
                .Where(x => x.i >= 0 && Math.Abs(r[x.v].X) > SchrittMitte && Math.Abs(hr[x.i].X) > SchrittMitte && r[x.v].Z < gel[0].G.Z + VornBis && !hl.Rand[x.i] && hl.Vor(hr, hrn, x.i, r[x.v]) < 0f).ToArray();
        }).ToList();
        var (bilder, rot, max, wo) = (0, 0, float.NegativeInfinity, "");
        foreach (var bn in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
            {
                FigurHaltung.Setzen(sk, a, t);
                bilder++;
                var (hp, hn) = hl.In(sk, false);
                var bildMax = float.NegativeInfinity;
                for (var k = 0; k < kh.Count; k++)
                {
                    var kp = FigurNetz.Gehaeutet(sk, kh[k]);
                    foreach (var (v, i) in paare[k])
                    {
                        var dd = hl.Vor(hp, hn, i, kp[v]);
                        if (jeEcke is not null) { jeEcke[i] = Math.Max(jeEcke[i], dd); }
                        bildMax = Math.Max(bildMax, dd);
                    }
                }
                if (bildMax > Ueberstand) { rot++; }
                if (bildMax > max) { (max, wo) = (bildMax, string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s")); }
            }
        }
        sk.ResetBonePoses();
        return (bilder, rot, max, wo);
    }

    /// <summary>Hosen weiten: so weit (m) bleibt die Hose nach dem Weiten mindestens vor dem Koerper; Umkreis (m), in dem die Nachbarn
    /// weich mitgehen; hoechstens WeitenRunden Runden.</summary>
    public const float WeitenLuft = 0.002f, WeitenUmkreis = 0.03f;

    /// <summary>Hoechstens so weit (m) wird eine Hosen-Ecke geweitet; mehr waere eine sichtbare Beule (dann bleibt die Pruefung rot).</summary>
    public const float WeitenMax = 0.012f;
    public const int WeitenRunden = 5;

    /// <summary>Ort (am Ort im Modell) der zuletzt am weitesten geweiteten Hosen-Ecke, fuer den Baubericht.</summary>
    public static string WeitenWo { get; private set; } = "-";

    /// <summary>
    /// Schritt 2b (Kleidungs-Anpasser, Mindestabstand in Bewegung): wo der Koerper trotz gleicher Gewichte in einer Bewegung noch aus der
    /// Hose sticht (Pruefen, Ueberstand), geht die Hose dort in Ruhe um den groessten Ueberstand plus WeitenLuft nach aussen (entlang ihrer
    /// Normale), die Nachbarn bis WeitenUmkreis weich mit; gleiche Lage = gleiche Verschiebung (Naehte bleiben zu).
    /// Rueckgabe: Runden, verschobene Ecken, groesste Verschiebung (m).
    /// </summary>
    public static (int Runden, int Ecken, float Max) Weiten(Skeleton3D sk, AnimationPlayer ap, MeshInstance3D koerper, List<MeshInstance3D> hosen)
    {
        var (runden, ecken, groesst) = (0, 0, 0f);
        WeitenWo = "-";
        for (var r = 1; r <= WeitenRunden; r++)
        {
            var hs = hosen.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
            var hl = new HosenLage(hs);
            var je = new float[hl.P.Length];
            Array.Fill(je, float.NegativeInfinity);
            var (_, rot, _, _) = Pruefen(sk, ap, koerper, hosen, null, je);
            if (rot == 0) { break; }
            runden = r;
            var (p, n) = hl.In(sk, true);
            // Schub je Ecke (nach Lage), dann weich auf die Nachbarn
            var quellen = Enumerable.Range(0, je.Length).Where(i => je[i] > Ueberstand - 0.001f).ToArray();
            var g = new Gitter(p);
            var schub = new Dictionary<(int, int, int), Vector3>();
            var normale = new Vector3[p.Length];
            for (var i = 0; i < p.Length; i++)
            {
                foreach (var f in hl.Dreiecke[i]) { normale[i] += n[f]; }
                normale[i] = normale[i].LengthSquared() > 1e-12f ? normale[i].Normalized() : Vector3.Zero;
            }
            foreach (var q in quellen)
            {
                var weit = Math.Min(je[q] + WeitenLuft, WeitenMax);
                groesst = Math.Max(groesst, weit);
                for (var i = 0; i < p.Length; i++)
                {
                    var d = p[i].DistanceTo(p[q]);
                    if (d > WeitenUmkreis || normale[i] == Vector3.Zero) { continue; }
                    var w = weit * (1f - (d / WeitenUmkreis));
                    var key = Lage(p[i]);
                    var alt = schub.GetValueOrDefault(key);
                    if (w > alt.Length()) { schub[key] = normale[i] * w; }
                }
            }
            ecken += schub.Count;
            if (quellen.Length > 0)
            {
                var q0 = quellen.OrderByDescending(i => je[i]).First();
                WeitenWo = string.Create(CultureInfo.InvariantCulture, $"({p[q0].X:0.000},{p[q0].Y:0.000},{p[q0].Z:0.000})");
            }
            foreach (var m in hosen)
            {
                var neu = new ArrayMesh();
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var ar = m.Mesh.SurfaceGetArrays(k);
                    var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    for (var i = 0; i < v.Length; i++) { if (schub.TryGetValue(Lage(v[i]), out var sv)) { v[i] += sv; } }
                    ar[(int)Mesh.ArrayType.Vertex] = v;
                    var st = ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / v.Length;
                    neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                    neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
                }
                neu.ResourceName = m.Mesh.ResourceName;
                m.Mesh = neu;
            }
        }
        sk.ResetBonePoses();
        return (runden, ecken, groesst);
    }
}
