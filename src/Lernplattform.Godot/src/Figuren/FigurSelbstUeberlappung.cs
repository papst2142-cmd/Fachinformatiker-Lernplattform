// A 1.65.0 Teil 8 (Weisung P12-951 Punkt 1, Nico 16.12.2026 12:46 MEZ "Ja, Innenseite hell, Pruefung bleibt"): die Rueckseiten von Stoff
// werden im Spiel wie die Vorderseiten beleuchtet (FigurLicht, uStoff). Damit dadurch nichts Echtes versteckt wird, prueft diese Pruefung
// im NETZ (nicht im Licht), ob sich Stoff selbst ueberlappt: eine Kante einer Teilflaeche geht durch ein nicht benachbartes Dreieck
// derselben Teilflaeche. Tiefe = der kleinere Abstand der beiden Kanten-Enden zur Ebene des Dreiecks (so weit sticht der Stoff mindestens
// durch sich selbst). Rot: tiefer als Grenze (2 mm). Alle Kleidungen (Nahform), alle Bewegungen des Spiels, 4 Zeiten (Anfang, Viertel,
// Mitte, Dreiviertel). Paare, die schon in der Ruhelage so liegen (Quellmodell: Lagen, die sich bewusst decken), zaehlen nicht und stehen
// mit Zahl im Bericht. Gegenprobe je Koerper: eine Ecke 5 mm hinter ein nahes Dreieck derselben Teilflaeche gedrueckt: rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSelbstUeberlappung
{
    /// <summary>Rot ab dieser Tiefe (m), Weisung P12-951.</summary>
    public const float Grenze = 0.002f;

    /// <summary>Tiefe der Gegenprobe (m), Weisung P12-951.</summary>
    public const float GegenprobeTiefe = 0.005f;

    private const float Zelle = 0.02f;



    private static readonly bool Diag = System.Environment.GetEnvironmentVariable("B2SELBSTDIAG") == "1";

    /// <summary>Eine Teilflaeche mit zusammengelegten Ecken gleicher Lage (Naehte der Quelle zaehlen als ein Punkt).</summary>
    public sealed class Netz
    {
        public int[] Wer = [];
        public int[] Idx = [];
        public (int A, int B)[] Kanten = [];
        public HashSet<int>[] Nach = [];

        public static Netz Von(Vector3[] ruhe, int[] idx)
        {
            var lage = new Dictionary<(long, long, long), int>();
            var wer = new int[ruhe.Length];
            for (var v = 0; v < ruhe.Length; v++)
            {
                var q = ruhe[v];
                var s = ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
                wer[v] = lage.TryGetValue(s, out var w) ? w : lage[s] = v;
            }
            var kanten = new HashSet<(int, int)>();
            var nach = new Dictionary<int, HashSet<int>>();
            for (var i = 0; i + 2 < idx.Length; i += 3)
            {
                for (var q = 0; q < 3; q++)
                {
                    var (a, b) = (wer[idx[i + q]], wer[idx[i + ((q + 1) % 3)]]);
                    if (a == b) { continue; }
                    kanten.Add(a < b ? (a, b) : (b, a));
                    (nach.TryGetValue(a, out var la) ? la : nach[a] = []).Add(b);
                    (nach.TryGetValue(b, out var lb) ? lb : nach[b] = []).Add(a);
                }
            }
            var n = new HashSet<int>[ruhe.Length];
            foreach (var (v, l) in nach) { n[v] = l; }
            return new Netz { Wer = wer, Idx = idx, Kanten = [.. kanten], Nach = n };
        }

        /// <summary>Ecken bis zwei Schritte um v (diese Dreiecke gelten als benachbart).</summary>
        public HashSet<int> Umfeld(int v)
        {
            var r = new HashSet<int> { v };
            if (Nach[v] is not { } n1) { return r; }
            foreach (var a in n1)
            {
                r.Add(a);
                if (Nach[a] is { } n2) { r.UnionWith(n2); }
            }
            return r;
        }
    }

    /// <summary>Kreuzungen (Kante, Dreieck) mit Tiefe in m. ausser: Paare, die nicht zaehlen (Ruhelage).</summary>
    public static List<((int, int) Kante, int Dreieck, float Tiefe)> Kreuzungen(Netz n, Vector3[] p) => [.. KreuzungenMitOrt(n, p).Select(x => (x.Kante, x.Dreieck, x.Tiefe))];

    /// <summary>Wie <see cref="Kreuzungen"/>, dazu der Ort (Mitte der Kante).</summary>
    public static List<((int, int) Kante, int Dreieck, float Tiefe, Vector3 Ort)> KreuzungenMitOrt(Netz n, Vector3[] p)
    {
        var gitter = new Dictionary<(int, int, int), List<int>>();
        static (int, int, int) Z(Vector3 q) => ((int)Math.Floor(q.X / Zelle), (int)Math.Floor(q.Y / Zelle), (int)Math.Floor(q.Z / Zelle));
        for (var i = 0; i + 2 < n.Idx.Length; i += 3)
        {
            var (a, b, c) = (p[n.Idx[i]], p[n.Idx[i + 1]], p[n.Idx[i + 2]]);
            var (lo, hi) = (Z(a.Min(b).Min(c)), Z(a.Max(b).Max(c)));
            for (var x = lo.Item1; x <= hi.Item1; x++)
            {
                for (var y = lo.Item2; y <= hi.Item2; y++)
                {
                    for (var z = lo.Item3; z <= hi.Item3; z++)
                    {
                        (gitter.TryGetValue((x, y, z), out var l) ? l : gitter[(x, y, z)] = []).Add(i);
                    }
                }
            }
        }
        var r = new List<((int, int), int, float, Vector3)>();
        var gesehen = new HashSet<int>();
        foreach (var (ka, kb) in n.Kanten)
        {
            var (a, b) = (p[ka], p[kb]);
            var (lo, hi) = (Z(a.Min(b)), Z(a.Max(b)));
            gesehen.Clear();
            HashSet<int>? umfeld = null;
            for (var x = lo.Item1; x <= hi.Item1; x++)
            {
                for (var y = lo.Item2; y <= hi.Item2; y++)
                {
                    for (var z = lo.Item3; z <= hi.Item3; z++)
                    {
                        if (!gitter.TryGetValue((x, y, z), out var l)) { continue; }
                        foreach (var t in l)
                        {
                            if (!gesehen.Add(t)) { continue; }
                            var (ta, tb, tc) = (n.Wer[n.Idx[t]], n.Wer[n.Idx[t + 1]], n.Wer[n.Idx[t + 2]]);
                            umfeld ??= n.Umfeld(ka).Union(n.Umfeld(kb)).ToHashSet();
                            if (umfeld.Contains(ta) || umfeld.Contains(tb) || umfeld.Contains(tc)) { continue; }
                            if (Tiefe(a, b, p[n.Idx[t]], p[n.Idx[t + 1]], p[n.Idx[t + 2]]) is { } d) { r.Add(((ka, kb), t, d, (a + b) * 0.5f)); }
                        }
                    }
                }
            }
        }
        return r;
    }

    /// <summary>Geht die Strecke a-b durch das Dreieck? Dann der kleinere Abstand der Enden zur Ebene (m), sonst null.</summary>
    public static float? Tiefe(Vector3 a, Vector3 b, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        var nrm = (p1 - p0).Cross(p2 - p0);
        if (nrm.LengthSquared() < 1e-14f) { return null; }
        nrm = nrm.Normalized();
        var (da, db) = (nrm.Dot(a - p0), nrm.Dot(b - p0));
        if (da * db >= 0f) { return null; }
        var s = da / (da - db);
        var q = a + ((b - a) * s);
        // Punkt im Dreieck (Schwerpunkt-Koordinaten)
        var (v0, v1, v2) = (p1 - p0, p2 - p0, q - p0);
        var (d00, d01, d11, d20, d21) = (v0.Dot(v0), v0.Dot(v1), v1.Dot(v1), v2.Dot(v0), v2.Dot(v1));
        var den = (d00 * d11) - (d01 * d01);
        if (Math.Abs(den) < 1e-18f) { return null; }
        var v = ((d11 * d20) - (d01 * d21)) / den;
        var w = ((d00 * d21) - (d01 * d20)) / den;
        if (v < 0f || w < 0f || v + w > 1f) { return null; }
        return Math.Min(Math.Abs(da), Math.Abs(db));
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        // P12-954: Zahlen je Koerper, Kleidung und Bewegung (Stellen, tiefste Stelle) fuer den Vergleich mit dem abgenommenen Stand
        var jetzt = new Dictionary<string, Lernplattform.GodotTeil.SelbstStand.Wert>(StringComparer.Ordinal);
        var standPfad = ProjectSettings.GlobalizePath($"res://{FigurTabelle.Ordner}/" + Lernplattform.GodotTeil.SelbstStand.Datei);
        var (stand, standFehler) = Lernplattform.GodotTeil.SelbstStand.Laden(standPfad);
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var gegen = -1f;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var sk = m.Skelett;
                    var teile = m.Kleidung.SelectMany(x => FigurNetz.HautVon(sk, x, null).Select((h, f) => (Name: x.Name.ToString(), F: f, H: h))).ToList();
                    var netze = teile.Select(t => Netz.Von(FigurNetz.Gehaeutet(sk, t.H, sk.GetBoneGlobalRest), t.H.Idx)).ToList();
                    var ruhePaare = new List<HashSet<((int, int), int)>>();
                    var ruheZahl = 0;
                    for (var i = 0; i < teile.Count; i++)
                    {
                        var kr = Kreuzungen(netze[i], FigurNetz.Gehaeutet(sk, teile[i].H, sk.GetBoneGlobalRest));
                        ruhePaare.Add([.. kr.Select(x => (x.Kante, x.Dreieck))]);
                        ruheZahl += kr.Count;
                    }
                    // Nur Zahl fuer die Meldung (keine Regel): Stellen an einer Gelenk-Falte (Kante und Dreieck haengen am staerksten an
                    // verschiedenen Knochen, z. B. Aermel gegen Rumpf in der Achsel, Wade gegen Oberschenkel in der Kniekehle)
                    var (mitFalte, ohneFalte) = (0, 0);
                    var tiefsteOhne = new List<(float T, string Wo, Vector3 Ort, string Ecke)>();
                    var ohneTief = 0f;
                    if (gegen < 0f) { gegen = Gegenprobe(sk, teile.Select(t => t.H).ToList(), netze); }
                    var (tiefst, wo, bilder, rot) = (0f, "", 0, 0);
                    var diag = new SortedDictionary<string, (int N, float T)>(StringComparer.Ordinal);
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        var (bStellen, bTiefe) = (0, 0f);
                        foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
                        {
                            FigurHaltung.Setzen(sk, a, t);
                            bilder++;
                            var (stellen, tf, teil) = (0, 0f, "");
                            for (var i = 0; i < teile.Count; i++)
                            {
                                foreach (var x in KreuzungenMitOrt(netze[i], FigurNetz.Gehaeutet(sk, teile[i].H)))
                                {
                                    if (x.Tiefe <= Grenze || ruhePaare[i].Contains((x.Kante, x.Dreieck))) { continue; }
                                    stellen++;
                                    var hh = teile[i].H;
                                    int Kn(int v) => hh.Knochen[hh.Bo[(v * hh.St) + FigurNetz.Staerkster(hh, v)]];
                                    if (Kn(x.Kante.Item1) != Kn(netze[i].Idx[x.Dreieck])) { mitFalte++; } else
                                    {
                                        ohneFalte++;
                                        ohneTief = Math.Max(ohneTief, x.Tiefe);
                                        // die drei tiefsten Stellen ohne Gelenk fuer die Fotos (P12-954 Punkt 1), je Bewegung hoechstens eine
                                        var wo2 = string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s {teile[i].Name}");
                                        var gleich = tiefsteOhne.FindIndex(y => y.Wo.StartsWith(bn + " ", StringComparison.Ordinal));
                                        if (gleich >= 0 && tiefsteOhne[gleich].T >= x.Tiefe) { }
                                        else
                                        {
                                            if (gleich >= 0) { tiefsteOhne.RemoveAt(gleich); }
                                            // P12-956 T5: dazu die Ecke (Netz, Flaeche, Nummer), die Pruefszene rechnet ihren Ort in der Haltung des Spiels
                                            tiefsteOhne.Add((x.Tiefe, wo2, x.Ort, string.Create(CultureInfo.InvariantCulture, $"{teile[i].Name}:{teile[i].F}:{x.Kante.Item1}")));
                                            tiefsteOhne.Sort((u1, u2) => u2.T.CompareTo(u1.T));
                                            if (tiefsteOhne.Count > 3) { tiefsteOhne.RemoveAt(3); }
                                        }
                                    }
                                    if (Diag)
                                    {
                                        var h = teile[i].H;
                                        var kn = sk.GetBoneName(h.Knochen[h.Bo[(x.Kante.Item1 * h.St) + FigurNetz.Staerkster(h, x.Kante.Item1)]]);
                                        var key = $"{bn.Split('_')[0]} {kn}";
                                        var alt = diag.GetValueOrDefault(key);
                                        diag[key] = (alt.N + 1, Math.Max(alt.T, x.Tiefe));
                                    }
                                    if (x.Tiefe > tf) { (tf, teil) = (x.Tiefe, teile[i].Name); }
                                }
                            }
                            if (stellen > 0) { rot++; }
                            (bStellen, bTiefe) = (bStellen + stellen, Math.Max(bTiefe, tf));
                            if (tf > tiefst) { (tiefst, wo) = (tf, string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s, {teil}, {stellen} Stellen")); }
                        }
                        jetzt[Lernplattform.GodotTeil.SelbstStand.Schluessel(k, kl, bn)] = new(bStellen, Lernplattform.GodotTeil.SelbstStand.Zehntel(bTiefe));
                    }
                    foreach (var (tt, ww, oo, ee) in tiefsteOhne) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG selbst tiefste ohne gelenk {k} {kl}: {tt * 1000:0.0} mm {ww} ort ({oo.X:0.000},{oo.Y:0.000},{oo.Z:0.000}) ecke {ee}")); }
                    foreach (var (dk, dv) in diag) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"SELBSTDIAG {k} {kl} {dk}: {dv.N} stellen, tiefste {dv.T * 1000:0.0} mm")); }
                    // Ohne abgenommenen Stand (vor dem ersten sauberen Bau) bleibt jedes Bild mit Stelle rot (nichts gelockert)
                    if (rot > 0 && stand == null) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Stoff ueberlappt sich selbst {k} {kl}: {rot} von {bilder} Bildern, tiefste {tiefst * 1000:0.0} mm ({wo}), Grenze {Grenze * 1000:0.0} mm")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rot},\"tiefe_mm\":{tiefst * 1000:0.0},\"ruhe_paare\":{ruheZahl},\"stellen_gelenk\":{mitFalte},\"stellen_ohne_gelenk\":{ohneFalte},\"tiefe_ohne_gelenk_mm\":{ohneTief * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG selbst {k} {kl}: rot {rot} von {bilder} bildern, tiefste {tiefst * 1000:0.0} mm ({wo}), ruhe-paare {ruheZahl}; stellen an gelenk-falte {mitFalte}, ohne {ohneFalte} (tiefste {ohneTief * 1000:0.0} mm)"));
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
            if (gegen <= Grenze) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Selbstueberlappung {k}: eingedrueckte Ecke nicht gefunden (Pruefung blind, {gegen * 1000:0.0} mm)")); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"tiefe_mm\":{gegen * 1000:0.0}}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG selbst gegenprobe {k}: tiefe {gegen * 1000:0.0} mm"));
        }
        if (System.Environment.GetEnvironmentVariable("B2SELBSTSTAND") == "schreiben")
        {
            // nur auf ausdrueckliche Anweisung (Aenderung des Stands nur mit Chat, P12-954)
            File.WriteAllText(standPfad, Lernplattform.GodotTeil.SelbstStand.Text(jetzt,
                "Abgenommener Stand der Netz-Pruefung selbst (Weisung P12-954): je 'koerper kleidung bewegung' [Stellen ueber der Grenze, tiefste Stelle in 0,1 mm]. Steigt eine Zahl, ist die Figurpruefung rot. Aenderung nur mit Chat, Datei nur mit B2SELBSTSTAND=schreiben."));
            GD.Print($"FIGURPRUEFUNG selbst stand geschrieben: {jetzt.Count} eintraege");
            (stand, standFehler) = Lernplattform.GodotTeil.SelbstStand.Laden(standPfad);
        }
        if (standFehler != null) { rotListe.Add($"Stand Selbstueberlappung: {standFehler}"); }
        if (stand != null)
        {
            foreach (var g in Lernplattform.GodotTeil.SelbstStand.Gestiegen(stand, jetzt)) { rotListe.Add("Selbstueberlappung gestiegen " + g); }
        }
        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"stand\":{(stand == null ? "null" : $"\"{Lernplattform.GodotTeil.SelbstStand.Pruefsumme(stand)}\"")},\"bewegungen\":{{{string.Join(",", jetzt.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"\"{x.Key}\":[{x.Value.Stellen},{x.Value.TiefeZehntelMm}]"))}}}}}"));
        return string.Join(",\n", zeilen);
    }

    /// <summary>Gegenprobe in der Ruhelage: eine Ecke (alle Ecken gleicher Lage) 5 mm hinter die Mitte eines nahen, nicht benachbarten
    /// Dreiecks derselben Teilflaeche; gemessen wie in Bewegung (ohne die Paare der Ruhelage). Rueckgabe: tiefste neue Kreuzung (m).</summary>
    private static float Gegenprobe(Skeleton3D sk, List<FigurHaut> hs, List<Netz> netze)
    {
        for (var i = 0; i < hs.Count; i++)
        {
            var p = FigurNetz.Gehaeutet(sk, hs[i], sk.GetBoneGlobalRest);
            var n = netze[i];
            var ruhe = Kreuzungen(n, p).Select(x => (x.Kante, x.Dreieck)).ToHashSet();
            foreach (var v in hs[i].Punkte.Where(v => n.Wer[v] == v && n.Nach[v] is { Count: >= 3 }).Take(400))
            {
                var umfeld = n.Umfeld(v);
                var best = -1;
                var bestD = 0.03f;
                for (var t = 0; t + 2 < n.Idx.Length; t += 3)
                {
                    if (umfeld.Contains(n.Wer[n.Idx[t]]) || umfeld.Contains(n.Wer[n.Idx[t + 1]]) || umfeld.Contains(n.Wer[n.Idx[t + 2]])) { continue; }
                    var c = (p[n.Idx[t]] + p[n.Idx[t + 1]] + p[n.Idx[t + 2]]) / 3f;
                    var d = c.DistanceTo(p[v]);
                    if (d < bestD) { (best, bestD) = (t, d); }
                }
                if (best < 0) { continue; }
                var (p0, p1, p2) = (p[n.Idx[best]], p[n.Idx[best + 1]], p[n.Idx[best + 2]]);
                var nrm = (p1 - p0).Cross(p2 - p0).Normalized();
                var mitte = (p0 + p1 + p2) / 3f;
                var seite = Math.Sign(nrm.Dot(p[v] - mitte));
                if (seite == 0) { continue; }
                var ziel = mitte - (nrm * (seite * GegenprobeTiefe));
                var q = (Vector3[])p.Clone();
                for (var e = 0; e < q.Length; e++) { if (n.Wer[e] == v) { q[e] = ziel; } }
                var neu = Kreuzungen(n, q).Where(x => !ruhe.Contains((x.Kante, x.Dreieck))).Select(x => x.Tiefe).DefaultIfEmpty(0f).Max();
                if (neu > Grenze) { return neu; }
            }
        }
        return 0f;
    }
}
