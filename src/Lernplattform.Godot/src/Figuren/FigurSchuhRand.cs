// A 1.65.0 Teil 7 (Weisung P12-948 K1: "an den Schuhen von Frau Alltag und Mann Alltag steht die Kante zwischen Schuh und Sohle als
// grobe schwarze/graue Saegezaehne ab, vorher UND jetzt"). Ursache (Messung an der Quelle alltag/<W>_Alltag2.gltf): die Unterkante des
// Schuh-Oberteils laeuft ueber der Sohle im Zickzack: von oben gesehen liegt jede zweite Rand-Ecke auf dem Umriss der Sohle, die naechste
// 6 bis 32 mm weiter innen. Zwischen den Zacken sieht man die schwarze Sohle (Saegezahn).
//  - Bau (Glaetten): je Schuh und Fuss der Umriss der Sohle (Teilflaeche mit der tiefsten Ecke) als Abstand zur Sohlenmitte je Winkel
//    (Faecher Grad 2). Eine Rand-Ecke eines anderen Teils (Kante nur an einem Dreieck), die hoechstens Band ueber der Oberkante der
//    Sohle liegt und mehr als Zacke weiter innen als BEIDE Nachbarn auf dem Rand, kommt auf die Mitte ihrer Nachbarn (Abstand zum
//    Umriss); alle Ecken derselben Lage in allen Teilflaechen gleich (keine Naht reisst). Schalter B2VSCHUHRAND=aus nur fuer die Gegenprobe.
//  - Pruefung (Bericht, Abschnitt "schuhrand"): dieselbe Messung ueber alle Kleidungen mit eigener Sohle, alle Bewegungen des Spiels
//    (Anfang, Viertel, Mitte, Dreiviertel), beide Fuesse; die Ecken werden je Fuss in die Ruhelage des Fussknochens zurueckgerechnet
//    (der Schuh haengt am Fuss), so ist "oben" immer die Sohlen-Normale. Rot: eine Zacke tiefer als Zacke. Gegenprobe je Koerper: jede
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
    public static (int Zacken, float Tiefst, List<(int K, int V, float Ziel, bool Links)> Stellen) Messen(IReadOnlyList<Flaeche> f)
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
                    if (f[k].Links[v] != links || p.Y > u.Oben + Band || pa.Y > u.Oben + Band || pb.Y > u.Oben + Band) { continue; }
                    var (o, oa, ob) = (u.Aussen(p), u.Aussen(pa), u.Aussen(pb));
                    var tief = Math.Min(oa, ob) - o;
                    if (tief <= Zacke) { continue; }
                    stellen.Add((k, v, (oa + ob) * 0.5f, links));
                    tiefst = Math.Max(tiefst, tief);
                }
            }
        }
        return (stellen.Count, tiefst, stellen);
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
        var (vorher, tiefVorher, stellen) = Messen(flaechen);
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
        return (vorher, Messen(flaechen).Zacken, tiefVorher);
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
                        gegen = Messen(f).Zacken;
                    }
                    var (tiefst, wo, bilder, rot) = (0f, "", 0, 0);
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
                        {
                            FigurHaltung.Setzen(sk, a, t);
                            bilder++;
                            var (zacken, tf) = (0, 0f);
                            foreach (var s in schuhe)
                            {
                                var (z, ti, _) = Messen(Lagen(sk, s, false));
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
