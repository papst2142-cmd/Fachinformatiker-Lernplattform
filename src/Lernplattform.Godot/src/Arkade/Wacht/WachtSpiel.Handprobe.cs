using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisung ARK-63 Fund 1, Haende zerfallen): <c>--wacht-handprobe datei</c> stellt einen Aschling und jeden Boss in jede Bewegung, die er
/// im Spiel macht (je 24 Zeitpunkte), rechnet die Ecken von Haenden und Fuessen so, wie Godot sie zeichnet, und misst jede Kante der Hand: wie viel mal
/// laenger sie ist als in der Ruhelage. Haengt ein Finger an der Hand, bleiben seine Kanten fast gleich lang; dreht er um eine falsche Stelle, reissen
/// die Kanten zwischen Finger und Handflaeche auf (lose Fingerstuecke). Je Netzteil (Handflaeche, jedes Fingerglied, Fuss, Zehen) zaehlt die Probe, ob es
/// noch in der Hand steckt (Abstand 0: eine seiner Kanten schneidet die Hand). Dasselbe mit den alten Gelenken als Gegenprobe: sie muss Risse zeigen.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>So viel laenger als in der Ruhelage darf eine Kante werden, dann gilt sie als gerissen. Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</summary>
    private const float RissGrenze = 1.5f;

    /// <summary>Ein Stueck der Hand, das in der Ruhelage im Rest steckt, darf nie weiter als 1 mm (in der Halle, Rechengenauigkeit) davon weg sein. Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</summary>
    private const float LoseGrenze = 0.001f;

    private async void Handprobe(string datei)
    {
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        aus.WriteLine("figur;bewegung;zeit;kanten;dehnung_neu;gerissen_neu;abstand_neu_mm;stueck_neu;dehnung_alt;gerissen_alt;abstand_alt_mm;stueck_alt");
        var fehler = new List<string>();
        var (summeNeu, summeAlt, loseNeu, loseAlt) = (0, 0, 0, 0);
        WachtBossArt?[] figuren = [null, WachtBossArt.Gloeckner, WachtBossArt.Donnerfuerst, WachtBossArt.Engel];
        foreach (var art in figuren)
        {
            var name = art is { } a0 ? WachtWelt.Schluessel(a0) : "aschling";
            var neu = HandFigur(art, false);
            WachtAschling.AlteGelenkeFuerProbe = true;
            var alt = HandFigur(art, true);
            WachtAschling.AlteGelenkeFuerProbe = false;
            AddChild(neu.Figur); AddChild(alt.Figur);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var mn = neu.Messung();
            var ma = alt.Messung();
            var mass = neu.Figur.Scale.X;
            aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"ruhe;{name};teile {mn.Teile.Count};kanten {mn.Kanten.Count};netz_zu_ruhe_mm {mn.RuheFehler * 1000:0.000};stuecke {mn.Stuecke};abstand_in_ruhe {mn.Ruhe()}"));
            if (mn.RuheFehler > 1e-4f) { fehler.Add($"FEHLER: {name}: die Ruhelage stimmt nicht mit dem Netz ueberein ({mn.RuheFehler * 1000:0.000} mm)"); }
            string[] bewegungen = art is { } b0 ? KleidBewegungen(b0) : ["Zombie_Idle", "Jog_Fwd", "Zombie_Scratch", "Hit_Chest", "Hit_Knockback"];
            foreach (var bewegung in bewegungen)
            {
                var laenge = _bild.BewegungLaenge(bewegung);
                for (var s = 0; s < 24; s++)
                {
                    var zeit = laenge * s / 24;
                    neu.Figur.HaltungFuerProbe(bewegung, zeit);
                    alt.Figur.HaltungFuerProbe(bewegung, zeit);
                    var (dn, gn, ln) = mn.Messen();
                    var (da, ga, la) = ma.Messen();
                    var (lnn, lan) = (ln * mass > LoseGrenze ? 1 : 0, la * mass > LoseGrenze ? 1 : 0);
                    (summeNeu, summeAlt, loseNeu, loseAlt) = (summeNeu + gn, summeAlt + ga, loseNeu + lnn, loseAlt + lan);
                    aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name};{bewegung};{zeit:0.00};{mn.Kanten.Count};{dn:0.00};{gn};{ln * mass * 1000:0.0};{mn.Weg};{da:0.00};{ga};{la * mass * 1000:0.0};{ma.Weg}"));
                    if (gn > 0 || lnn > 0) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: {name} {bewegung} {zeit:0.00} s: {gn} Kanten gerissen ({mn.Wo()}), Stueck {mn.Weg} {ln * mass * 1000:0.0} mm von der Hand weg (in der Ruhelage steckt es drin)")); }
                }
            }
            neu.Figur.QueueFree(); alt.Figur.QueueFree();
        }
        foreach (var f in fehler) { aus.WriteLine(f); }
        aus.WriteLine($"summe: neu {summeNeu} gerissene Kanten, {loseNeu} Haltungen mit losem Stueck; alte Gelenke (Gegenprobe) {summeAlt} gerissene Kanten, {loseAlt} Haltungen mit losem Stueck");
        aus.WriteLine(fehler.Count == 0 && summeNeu == 0 && loseNeu == 0 && summeAlt > 0 ? "ok: Haende und Fuesse ganz, Gegenprobe rot" : "FEHLER gesamt");
        ArkadeEnde.Beenden(GetTree());
    }

    private sealed record HandTeile(WachtAschling Figur, Skeleton3D Sk, WachtBossGestalt.Koerper Koerper, int[] Dreiecke)
    {
        public HandMessung Messung() => new(this);
    }

    private HandTeile HandFigur(WachtBossArt? art, bool alt)
    {
        var f = art is { } a ? _bild.BossFigur(a) : _bild.AschlingFigur();
        var (sk, netz) = f.ProbeTeile;
        using var felder = ((ArrayMesh)netz.Mesh).SurfaceGetArrays(0);
        return new HandTeile(f, sk, WachtBossGestalt.Koerper.Lesen(netz, sk), RpgFelder.Lesen(felder, Mesh.ArrayType.Index, v => v.AsInt32Array()));
    }

    /// <summary>Haende und Fuesse eines Koerpers: Teile (je Knochen die Ecken, an denen er am staerksten zieht), Kanten, Ruhelaengen.</summary>
    private sealed class HandMessung
    {
        private readonly HandTeile _t;
        private readonly Dictionary<int, int> _teilVon = [];
        private int[] _gerissen = [];
        public List<(int A, int B, float Laenge)> Kanten { get; } = [];
        public HashSet<int> Teile { get; } = [];
        public float RuheFehler { get; }
        public int Stuecke { get; }

        private bool Unter(int b, string wurzel) { for (var x = b; x >= 0; x = _t.Sk.GetBoneParent(x)) { if (_t.Sk.GetBoneName(x) == wurzel) { return true; } } return false; }

        public HandMessung(HandTeile t)
        {
            _t = t;
            var (sk, k) = (t.Sk, t.Koerper);
            var drin = new bool[k.Netz.Length];
            for (var i = 0; i < drin.Length; i++)
            {
                var h = k.Haupt(i);
                if (Wurzeln.Any(w => Unter(h, w))) { (drin[i], _teilVon[i]) = (true, h); Teile.Add(h); }
                RuheFehler = MathF.Max(RuheFehler, k.Ruhe[i].DistanceTo(k.Netz[i]));
            }
            var gesehen = new HashSet<(int, int)>();
            for (var d = 0; d < t.Dreiecke.Length; d += 3)
            {
                for (var e = 0; e < 3; e++)
                {
                    var (a, b) = (t.Dreiecke[d + e], t.Dreiecke[d + ((e + 1) % 3)]);
                    if (!drin[a] || !drin[b] || !gesehen.Add(a < b ? (a, b) : (b, a))) { continue; }
                    var l = k.Ruhe[a].DistanceTo(k.Ruhe[b]);
                    if (l > 1e-5f) { Kanten.Add((a, b, l)); }
                }
            }
            var stueck = Zusammen(_ => true);
            Stuecke = stueck.Values.Distinct().Count();
            // Das Netz der Puppe besteht aus einzelnen Stuecken (Handflaeche, Fingerglieder, Daumen), die in der Ruhelage ineinander stecken. Je Stueck
            // seine Kanten und die Dreiecke der anderen Stuecke derselben Hand bzw. desselben Fusses, die in der Ruhelage naeher als 2 cm liegen.
            var gruppe = _teilVon.ToDictionary(x => x.Key, x => Array.FindIndex(Wurzeln, w => Unter(x.Value, w)));
            var ecken = _teilVon.Keys.ToArray();
            var dreiecke = new List<(int A, int B, int C)>();
            for (var d = 0; d < t.Dreiecke.Length; d += 3)
            {
                var (x, y, z) = (t.Dreiecke[d], t.Dreiecke[d + 1], t.Dreiecke[d + 2]);
                if (drin[x] && drin[y] && drin[z] && stueck[x] == stueck[y] && stueck[y] == stueck[z]) { dreiecke.Add((x, y, z)); }
            }
            foreach (var g in ecken.GroupBy(i => stueck[i]))
            {
                var meine = g.ToHashSet();
                var nah = ecken.Where(j => stueck[j] != g.Key && gruppe[j] == gruppe[g.First()] && meine.Any(i => k.Ruhe[i].DistanceTo(k.Ruhe[j]) < 0.02f)).ToHashSet();
                var kanten = Kanten.Where(e => meine.Contains(e.A) && meine.Contains(e.B) && (nah.Count > 0)).Select(e => (e.A, e.B)).ToArray();
                var fremd = dreiecke.Where(d => nah.Contains(d.A) || nah.Contains(d.B) || nah.Contains(d.C)).ToArray();
                // Name: der Knochen, an dem die meisten Ecken des Stuecks haengen, ohne Hand und Fuss (eine Roehre heisst nach ihrem Finger)
                var name = sk.GetBoneName(g.Select(i => _teilVon[i]).GroupBy(x => x).OrderByDescending(x => Wurzeln.Contains(sk.GetBoneName(x.Key)) ? 0 : x.Count()).First().Key);
                var eintrag = (g.Key, name, 0f, kanten, fremd);
                _halt.Add(eintrag with { Item3 = AbstandVon(kanten, fremd, i => k.Ruhe[i]) });
            }
        }

        private static readonly string[] Wurzeln = ["hand_l", "hand_r", "foot_l", "foot_r"];

        /// <summary>Je Stueck: Name (Knochen einer Ecke), Abstand zum Rest in der Ruhelage (0 = steckt drin), eigene Kanten, nahe fremde Dreiecke.</summary>
        private readonly List<(int Stueck, string Name, float Ruhe, (int, int)[] Kanten, (int A, int B, int C)[] Fremd)> _halt = [];

        public string Ruhe() => string.Join(" ", _halt.Select(h => string.Create(CultureInfo.InvariantCulture, $"{h.Name}:{h.Ruhe * 1000:0.0}mm")));

        /// <summary>Kuerzester Abstand zwischen den Kanten eines Stuecks und fremden Dreiecken; schneidet eine Kante ein Dreieck, ist er 0.</summary>
        private static float AbstandVon((int, int)[] kanten, (int A, int B, int C)[] fremd, Func<int, Vector3> bei)
        {
            if (kanten.Length == 0 || fremd.Length == 0) { return float.PositiveInfinity; }
            var best = float.MaxValue;
            foreach (var (a, b, c) in fremd)
            {
                var (pa, pb, pc) = (bei(a), bei(b), bei(c));
                foreach (var (x, y) in kanten)
                {
                    var (px, py) = (bei(x), bei(y));
                    if (Schneidet(px, py, pa, pb, pc)) { return 0; }
                    best = MathF.Min(best, MathF.Min(px.DistanceTo(Huellen.Naechster(px, pa, pb, pc).Punkt), py.DistanceTo(Huellen.Naechster(py, pa, pb, pc).Punkt)));
                }
            }
            return best;
        }

        /// <summary>Schneidet die Strecke p-q das Dreieck a-b-c (Moeller-Trumbore)?</summary>
        private static bool Schneidet(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
        {
            var d = q - p;
            var (e1, e2) = (b - a, c - a);
            var h = d.Cross(e2);
            var det = e1.Dot(h);
            if (MathF.Abs(det) < 1e-12f) { return false; }
            var f = 1 / det;
            var s = p - a;
            var u = f * s.Dot(h);
            if (u < 0 || u > 1) { return false; }
            var qq = s.Cross(e1);
            var v = f * d.Dot(qq);
            if (v < 0 || u + v > 1) { return false; }
            var tt = f * e2.Dot(qq);
            return tt >= 0 && tt <= 1;
        }

        /// <summary>Groesster Abstand eines Stuecks zum Rest seiner Hand, das in der Ruhelage drinsteckt (dort 0), und welches Stueck.</summary>
        public (float Abstand, string Wo) Abstand(Func<int, Vector3> bei)
        {
            var (best, wo) = (0f, "");
            foreach (var (_, name, ruhe, kanten, fremd) in _halt)
            {
                if (ruhe > 0) { continue; }
                var d = AbstandVon(kanten, fremd, bei);
                if (d > best) { (best, wo) = (d, name); }
            }
            return (best, wo);
        }

        /// <summary>Zusammenhaengende Stuecke ueber die Kanten, die <paramref name="heil"/> sind (gleiche Lage = dieselbe Ecke).</summary>
        private Dictionary<int, int> Zusammen(Func<int, bool> heil)
        {
            var wurzel = new Dictionary<int, int>();
            int Finden(int x) { while (wurzel[x] != x) { x = wurzel[x] = wurzel[wurzel[x]]; } return x; }
            var nachLage = new Dictionary<Vector3I, int>();
            foreach (var i in _teilVon.Keys)
            {
                var p = _t.Koerper.Netz[i];
                var schl = new Vector3I((int)MathF.Round(p.X * 20000), (int)MathF.Round(p.Y * 20000), (int)MathF.Round(p.Z * 20000));
                wurzel[i] = nachLage.TryGetValue(schl, out var gleich) ? gleich : i;
                nachLage.TryAdd(schl, i);
            }
            for (var n = 0; n < Kanten.Count; n++)
            {
                if (!heil(n)) { continue; }
                var (x, y) = (Finden(Kanten[n].A), Finden(Kanten[n].B));
                if (x != y) { wurzel[x] = y; }
            }
            return _teilVon.Keys.ToDictionary(i => i, Finden);
        }

        /// <summary>Groesste Dehnung, gerissene Kanten und Teile (Knochen), die ueber keine heile Kante mehr am groessten Stueck ihrer Hand bzw. ihres Fusses haengen.</summary>
        public (float Dehnung, int Gerissen, float Abstand) Messen()
        {
            var sk = _t.Sk;
            var lage = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalPose).ToArray();
            var p = new Dictionary<int, Vector3>();
            Vector3 Bei(int i) => p.TryGetValue(i, out var v) ? v : p[i] = _t.Koerper.Bei(i, lage);
            var dehnung = 0f;
            var riss = new List<int>();
            for (var n = 0; n < Kanten.Count; n++)
            {
                var (a, b, l) = Kanten[n];
                var d = Bei(a).DistanceTo(Bei(b)) / l;
                dehnung = MathF.Max(dehnung, d);
                if (d > RissGrenze) { riss.Add(n); }
            }
            _gerissen = [.. riss];
            var (zuwachs, wo) = Abstand(Bei);
            Weg = wo;
            return (dehnung, riss.Count, zuwachs);
        }

        public string Weg { get; private set; } = "";

        /// <summary>An welchen Knochen die gerissenen Kanten der letzten Messung haengen.</summary>
        public string Wo() => string.Join(", ", _gerissen.Select(n => _t.Sk.GetBoneName(_teilVon[Kanten[n].A]) + "-" + _t.Sk.GetBoneName(_teilVon[Kanten[n].B])).GroupBy(x => x).Select(g => $"{g.Key} {g.Count()}"));
    }
}
