// A 1.65.0 Teil 6 (Weisung P12-939 Punkt 1: "eckiger Rocksaum beim Joggen gehoert zum Anpasser"): die Quelle gibt dem Rock (Bluse mit
// Rock, Kleid) die Gewichte einer kurzen Hose: ab etwa 20 cm unter dem Bund folgt jede Ecke ganz dem Oberschenkel ihrer Seite, darueber
// faellt der Anteil auf 15 cm Hoehe von 1 auf 0,1. Hebt sich beim Joggen ein Bein, knickt der Rock an dieser kurzen Strecke wie eine
// Kiste ab (Blatt 20 der Mindestabstand-Bilder). Hier werden die Gewichte des Rocks ueber die Nachbarecken gemittelt (Runden mal je
// halb eigenes Gewicht, halb Mittel der Nachbarn); der Bund (Bein-Anteil unter BundAnteil) bleibt fest, damit der Rock oben am Koerper
// bleibt. Gleiche Lage = gleiche Gewichte in allen Teilflaechen (Naehte bleiben zu).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurRock
{
    /// <summary>Ecken mit weniger Bein-Anteil (Oberschenkel und Wade) bleiben fest (Bund).</summary>
    public const float BundAnteil = 0.2f;

    /// <summary>Runden des Mittels (Nico 16.12.2026 05:45 MEZ: Versuch 1 geglaettet, 8 Runden; 0 = Gewichte der Quelle). Schalter B2VROCKGLATT nur fuer Vergleiche.</summary>
    public static readonly int Runden = int.TryParse(System.Environment.GetEnvironmentVariable("B2VROCKGLATT"), out var r) ? r : 8;

    /// <summary>Anteil der Bein-Gewichte, der bleibt (Rest geht an das Becken); 1 = wie die Quelle. Schalter B2VROCKBEIN nur fuer Vergleiche.</summary>
    public static readonly float BeinAnteil = float.TryParse(System.Environment.GetEnvironmentVariable("B2VROCKBEIN"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ba) ? ba : 1f;

    public static bool IstRock(string name) => name.EndsWith("_Rock", StringComparison.Ordinal);

    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    /// <summary>Gewichte je Lage: Quelle, gemittelt (Runden, BeinAnteil), feste Lagen (Bund) und Nachbarn.</summary>
    private sealed record Rechnung(Dictionary<(long, long, long), Dictionary<int, float>> Quelle, Dictionary<(long, long, long), Dictionary<int, float>> Glatt,
        HashSet<(long, long, long)> Fest, Dictionary<(long, long, long), HashSet<(long, long, long)>> Nachbarn);

    private static Rechnung Rechnen(Skeleton3D sk, MeshInstance3D m, int runden)
    {
        var skin = m.Skin;
        var bein = new bool[skin.GetBindCount()];
        for (var i = 0; i < bein.Length; i++)
        {
            var n = FigurNetz.KnochenName(sk, skin, i);
            bein[i] = n.StartsWith("thigh", StringComparison.Ordinal) || n.StartsWith("calf", StringComparison.Ordinal);
        }
        var gew = new Dictionary<(long, long, long), Dictionary<int, float>>();
        var nachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
            var we = (float[])ar[(int)Mesh.ArrayType.Weights];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            var st = bo.Length / p.Length;
            for (var v = 0; v < p.Length; v++)
            {
                var l = Lage(p[v]);
                if (gew.ContainsKey(l)) { continue; }
                var d = new Dictionary<int, float>();
                for (var q = 0; q < st; q++)
                {
                    if (we[(v * st) + q] > 0f) { d[bo[(v * st) + q]] = d.GetValueOrDefault(bo[(v * st) + q]) + we[(v * st) + q]; }
                }
                gew[l] = d;
            }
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
        var quelle = gew;
        var becken = Enumerable.Range(0, bein.Length).FirstOrDefault(i => FigurNetz.KnochenName(sk, skin, i) == "pelvis", -1);
        var fest = gew.Where(x => x.Value.Where(w => bein[w.Key]).Sum(w => w.Value) < BundAnteil).Select(x => x.Key).ToHashSet();
        var schluessel = gew.Keys.OrderBy(x => x).ToArray();
        for (var rr = 0; rr < runden; rr++)
        {
            var neu = new Dictionary<(long, long, long), Dictionary<int, float>>();
            foreach (var l in schluessel)
            {
                if (fest.Contains(l) || !nachbarn.TryGetValue(l, out var nl) || nl.Count == 0) { neu[l] = gew[l]; continue; }
                var d = new Dictionary<int, float>();
                foreach (var (b, w) in gew[l]) { d[b] = d.GetValueOrDefault(b) + (0.5f * w); }
                foreach (var n in nl.OrderBy(x => x))
                {
                    foreach (var (b, w) in gew[n]) { d[b] = d.GetValueOrDefault(b) + (0.5f * w / nl.Count); }
                }
                neu[l] = d;
            }
            gew = neu;
        }
        if (BeinAnteil < 1f && becken >= 0)
        {
            var neu = new Dictionary<(long, long, long), Dictionary<int, float>>(gew);
            foreach (var l in schluessel)
            {
                if (fest.Contains(l)) { continue; }
                var d = new Dictionary<int, float>();
                foreach (var (b, w) in gew[l])
                {
                    if (bein[b]) { d[b] = d.GetValueOrDefault(b) + (BeinAnteil * w); d[becken] = d.GetValueOrDefault(becken) + ((1f - BeinAnteil) * w); }
                    else { d[b] = d.GetValueOrDefault(b) + w; }
                }
                neu[l] = d;
            }
            gew = neu;
        }
        return new Rechnung(quelle, gew, fest, nachbarn);
    }

    /// <summary>Schreibt je Ecke die Gewichte ihrer Lage (null = unveraendert) in ein neues Netz (gleiche Ecken, gleiche Reihenfolge).</summary>
    private static int Schreiben(MeshInstance3D m, Mesh quelle, Func<(long, long, long), Dictionary<int, float>?> gewicht)
    {
        var geaendert = 0;
        var mesh = new ArrayMesh();
        for (var k = 0; k < quelle.GetSurfaceCount(); k++)
        {
            var ar = quelle.SurfaceGetArrays(k);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var bo = (int[])((int[])ar[(int)Mesh.ArrayType.Bones]).Clone();
            var we = (float[])((float[])ar[(int)Mesh.ArrayType.Weights]).Clone();
            var st = bo.Length / p.Length;
            for (var v = 0; v < p.Length; v++)
            {
                if (gewicht(Lage(p[v])) is not { } g) { continue; }
                var oben = g.Where(x => x.Value > 1e-4f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(st).ToArray();
                var s = oben.Sum(x => x.Value);
                for (var q = 0; q < st; q++)
                {
                    bo[(v * st) + q] = q < oben.Length ? oben[q].Key : 0;
                    we[(v * st) + q] = q < oben.Length ? oben[q].Value / s : 0f;
                }
                geaendert++;
            }
            ar[(int)Mesh.ArrayType.Bones] = bo;
            ar[(int)Mesh.ArrayType.Weights] = we;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(quelle, k, st));
            mesh.SurfaceSetMaterial(k, quelle.SurfaceGetMaterial(k));
        }
        mesh.ResourceName = quelle.ResourceName;
        m.Mesh = mesh;
        return geaendert;
    }

    /// <summary>Rueckgabe: Zahl der Ecken, deren Gewichte sich geaendert haben.</summary>
    public static int Glaetten(Skeleton3D sk, MeshInstance3D m, int runden)
    {
        if (runden <= 0 && BeinAnteil >= 1f) { return 0; }
        var r = Rechnen(sk, m, runden);
        return Schreiben(m, m.Mesh, l => r.Fest.Contains(l) ? null : r.Glatt[l]);
    }

    /// <summary>Anpasser an (Vorgabe); B2VROCKANPASSEN=aus nur fuer Vergleiche (dann ueberall gemittelt wie Versuch 1).</summary>
    public static readonly bool AnpassenAn = System.Environment.GetEnvironmentVariable("B2VROCKANPASSEN") != "aus";

    /// <summary>Je Runde geht der Anteil der gemittelten Gewichte an einer roten Stelle um Schritt zurueck zur Quelle.</summary>
    public const float Schritt = 0.25f;

    public const int MaxRunden = 6, TeilRunden = 3;

    /// <summary>
    /// A 1.65.0 Teil 6 (Nico 16.12.2026 05:46 MEZ: "Bau sie so um, dass wir das beste Ergebnis kriegen. Ohne dass irgendwie das Bein
    /// durchglitscht"): so glatt wie Versuch 1, aber nur, wo das Bein in keiner Bewegung durch den Rock kommt. Erst ueberall die
    /// gemittelten Gewichte; dann misst FigurRockPruefung (alle Bewegungen, bilderJeS) mit der geschnittenen Haut; an jeder roten Stelle
    /// (Rock-Ecken am Durchstich, im Umkreis einer sichtbaren Schnittkante) geht der Anteil t der gemittelten Gewichte um Schritt zur
    /// Quelle zurueck (weich ueber TeilRunden Nachbarringe), bis nichts mehr rot ist oder MaxRunden erreicht sind.
    /// Rueckgabe: Runden, Lagen mit t kleiner 1, rote Bilder am Ende, Bilder.
    /// </summary>
    public static (int Runden, int Zurueck, int Rot, int Bilder) Anpassen(Skeleton3D sk, AnimationPlayer ap, MeshInstance3D m, IList<MeshInstance3D> outfit, MeshInstance3D haut, int runden, int bilderJeS, Action<string>? melde = null)
    {
        var quelle = m.Mesh;
        var r = Rechnen(sk, m, runden);
        var t = r.Glatt.Keys.Where(l => !r.Fest.Contains(l)).ToDictionary(l => l, _ => 1f);
        Dictionary<int, float>? Mischen((long, long, long) l)
        {
            if (!t.TryGetValue(l, out var a)) { return null; }
            var d = new Dictionary<int, float>();
            foreach (var (b, w) in r.Quelle[l]) { d[b] = d.GetValueOrDefault(b) + ((1f - a) * w); }
            foreach (var (b, w) in r.Glatt[l]) { d[b] = d.GetValueOrDefault(b) + (a * w); }
            return d;
        }
        var (rotB, bilder, rr) = (0, 0, 0);
        for (rr = 0; rr <= MaxRunden; rr++)
        {
            Schreiben(m, quelle, Mischen);
            var rot = new HashSet<(long, long, long)>();
            var e = FigurRockPruefung.Messen(sk, ap, [haut], outfit, bilderJeS, fund: (h, v) => rot.Add(Lage(h.V[v])));
            (rotB, bilder) = (e.Rot, e.Bilder);
            melde?.Invoke(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"    rock anpassen {m.Name} runde {rr}: rot {e.Rot} von {e.Bilder} (durch {e.Durch} bis {e.MaxCm:0.00} cm, kante {e.Kante}), rote lagen {rot.Count}, t<1 {t.Count(x => x.Value < 1f)}"));
            if (e.Rot == 0 || rr == MaxRunden) { break; }
            var weniger = false;
            foreach (var l in rot.Where(t.ContainsKey))
            {
                if (t[l] <= 0f) { continue; }
                t[l] = Math.Max(0f, t[l] - Schritt);
                weniger = true;
            }
            if (!weniger) { break; }
            for (var w = 0; w < TeilRunden; w++)
            {
                var neu = new Dictionary<(long, long, long), float>(t);
                foreach (var (l, a) in t)
                {
                    if (!r.Nachbarn.TryGetValue(l, out var nl)) { continue; }
                    var nb = nl.Where(t.ContainsKey).Select(x => t[x]).ToArray();
                    if (nb.Length > 0) { neu[l] = Math.Min(a, Math.Max(nb.Min(), (a + nb.Average()) / 2f)); }
                }
                t = neu;
            }
        }
        return (rr, t.Count(x => x.Value < 1f), rotB, bilder);
    }
}
