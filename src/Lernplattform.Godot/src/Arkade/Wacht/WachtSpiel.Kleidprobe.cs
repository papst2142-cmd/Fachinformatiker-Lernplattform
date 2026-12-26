using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisung ARK-56 Fund 1): <c>--wacht-kleidprobe datei</c> stellt jeden Boss in jede Bewegung, die er im Spiel macht (je 24 Zeitpunkte),
/// rechnet Koerper und Kleidung so, wie Godot sie zeichnet (jede Ecke ueber ihre Knochen und Gewichte), und zaehlt die Ecken des Koerpers, die durch Kutte,
/// Gewand, Umhang oder Kapuze nach aussen stossen (mehr als 1 cm). Dazu dieselbe Kleidung mit der alten Bindung (jede Ecke starr an einem Knochen) als
/// Gegenprobe: sie muss Durchstiche zeigen. Ausserdem je Huelle der Abstand zwischen Koerper und Stoff (90 von 100 Ecken liegen naeher), damit man sieht,
/// dass der Stoff am Koerper haengt und nicht frei daneben.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Was jeder Boss im Spiel tut: stehen, laufen und seine Angriffe (WachtAschling.Ausholen), der Engel kniet erschoepft.</summary>
    private static string[] KleidBewegungen(WachtBossArt art) => art switch
    {
        WachtBossArt.Gloeckner => ["Zombie_Idle", WachtAschling.Gang, "Punch_Cross", "Spell_Double_Enter"],
        WachtBossArt.Donnerfuerst => ["Zombie_Idle", WachtAschling.Gang, "Spell_Simple_Shoot"],
        _ => ["Zombie_Idle", WachtAschling.Gang, "Spell_Simple_Shoot", "Spell_Double_Enter", WachtAschling.Erschoepft],
    };

    private async void Kleidprobe(string datei)
    {
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        aus.WriteLine("boss;bewegung;zeit;huelle;geprueft;durch_neu;tiefe_neu_cm;durch_alt;tiefe_alt_cm;abstand_mitte_neu_cm");
        var fehler = new List<string>();
        var (summeNeu, summeAlt) = (0, 0);
        foreach (var art in new[] { WachtBossArt.Gloeckner, WachtBossArt.Donnerfuerst, WachtBossArt.Engel })
        {
            var figur = _bild.BossFigur(art);
            AddChild(figur);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var (sk, netz) = figur.ProbeTeile;
            var koerper = WachtBossGestalt.Koerper.Lesen(netz, sk);
            var neu = WachtBossGestalt.KleidMitDaten(art, sk, koerper, false);
            var alt = WachtBossGestalt.KleidMitDaten(art, sk, koerper, true);
            var mass = MathF.Min(figur.Scale.X, MathF.Min(figur.Scale.Y, figur.Scale.Z));
            var grenze = 0.01f / mass;
            var ruheInvers = Enumerable.Range(0, sk.GetBoneCount()).Select(i => sk.GetBoneGlobalRest(i).AffineInverse()).ToArray();
            var pruefNeu = new Huellen(neu, koerper);
            var pruefAlt = new Huellen(alt, koerper);
            foreach (var bewegung in KleidBewegungen(art))
            {
                var laenge = _bild.BewegungLaenge(bewegung);
                for (var s = 0; s < 24; s++)
                {
                    var zeit = laenge * s / 24;
                    figur.HaltungFuerProbe(bewegung, zeit);
                    var lage = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalPose).ToArray();
                    var n = pruefNeu.Messen(lage, ruheInvers, grenze);
                    var a = pruefAlt.Messen(lage, ruheInvers, grenze);
                    foreach (var (teil, (name, _, _)) in neu.Huellen)
                    {
                        var (gn, dn, tn, ln) = n[teil];
                        var (_, da, ta, _) = a[teil];
                        (summeNeu, summeAlt) = (summeNeu + dn, summeAlt + da);
                        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{WachtWelt.Schluessel(art)};{bewegung};{zeit:0.00};{name};{gn};{dn};{tn * mass * 100:0.0};{da};{ta * mass * 100:0.0};{ln * mass * 100:0.0}"));
                        if (dn > 0) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: {WachtWelt.Schluessel(art)} {bewegung} {zeit:0.00} s: {dn} Ecken durch {name}, bis {tn * mass * 100:0.0} cm ({pruefNeu.Wo(teil, sk)})")); }
                    }
                }
            }
            if (art == WachtBossArt.Engel) { ScheinPruefen(aus, fehler, figur, sk, koerper, mass); }
            // wie weit ein Fuss je Schritt vor und zurueck geht (Schrittweite im Modell), fuer das Tempo der Gehbewegung
            foreach (var gang in new[] { "Jog_Fwd", "Zombie_Walk_Fwd" })
            {
                var (vor, zurueck, laenge) = (float.MinValue, float.MaxValue, _bild.BewegungLaenge(gang));
                for (var s = 0; s < 48; s++)
                {
                    figur.HaltungFuerProbe(gang, laenge * s / 48);
                    var fuss = sk.GetBoneGlobalPose(sk.FindBone("foot_l")).Origin - sk.GetBoneGlobalPose(sk.FindBone("pelvis")).Origin;
                    var vorn = (sk.GetBoneGlobalRest(sk.FindBone("hand_l")).Origin - sk.GetBoneGlobalRest(sk.FindBone("hand_r")).Origin).Cross(Vector3.Up).Normalized();
                    (vor, zurueck) = (MathF.Max(vor, fuss.Dot(vorn)), MathF.Min(zurueck, fuss.Dot(vorn)));
                }
                aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"gang;{WachtWelt.Schluessel(art)};{gang};weite {vor - zurueck:0.000};laenge {laenge:0.000};tempo {(vor - zurueck) * 2 / laenge:0.000}"));
            }
            figur.QueueFree();
        }
        foreach (var f in fehler) { aus.WriteLine(f); }
        aus.WriteLine($"summe: neu {summeNeu} Durchstiche, alte Bindung (Gegenprobe) {summeAlt}");
        aus.WriteLine(summeNeu == 0 && summeAlt > 0 ? "ok: kein Durchstich, Gegenprobe rot" : "FEHLER gesamt");
        GetTree().Quit();
    }

    /// <summary>
    /// ARK-63 Fund 2: der Heiligenschein haengt am Kopf und schwebt frei. In jeder Haltung des Engels (je 24 Zeitpunkte) der kleinste Abstand zwischen dem
    /// Ring (Mittellinie, 72 Punkte, abzueglich seiner Dicke) und dem Koerper; unter 1 cm = FEHLER. Gegenprobe: der alte Stab (fest am Ruecken bei
    /// spine_03, vom Ruecken bis unter den alten Ring, Masse wie vorher in Metern der Welt), Abstand zum Kopf: er muss durch den Kopf gehen.
    /// </summary>
    private void ScheinPruefen(StreamWriter aus, List<string> fehler, WachtAschling figur, Skeleton3D sk, WachtBossGestalt.Koerper koerper, float mass)
    {
        // ARK-67 F8: der Schein folgt dem Kopfknochen und steht aufrecht in der Drehung der Figur (wie WachtAschling.ScheinFuehren)
        var modell = WachtBossGestalt.Modell(sk);
        var aufrecht = modell.Basis.Orthonormalized();
        var mm = modell.Basis.Y.Length();
        var ring = WachtBossGestalt.ScheinLinie(72).ToArray();
        var dicke = WachtBossGestalt.ScheinDicke * mm;
        var hoehen = new List<float>();
        var alteNeigung = new List<float>();
        var (kopf, ruecken) = (sk.FindBone("Head"), sk.FindBone("spine_03"));
        var (kopfRuhe, rueckenRuhe) = (sk.GetBoneGlobalRest(kopf).AffineInverse(), sk.GetBoneGlobalRest(ruecken).AffineInverse());
        var (kleinstNeu, kleinstAlt) = (float.MaxValue, float.MaxValue);
        // alter Stab: von (0, -0,02, -0,14) bis (0, 0,84, -0,365) Meter neben dem Rueckenknochen, in die Achsen des Modells und den Massstab der Figur gerechnet
        var b = modell.Basis.Orthonormalized();
        var stabRuhe = Enumerable.Range(0, 31).Select(i => new Vector3(0, -0.02f, -0.14f).Lerp(new Vector3(0, 0.84f, -0.365f), i / 30f))
            .Select(p => sk.GetBoneGlobalRest(ruecken).Origin + (b * new Vector3(p.X / figur.Scale.X, p.Y / figur.Scale.Y, p.Z / figur.Scale.Z))).ToArray();
        var stabDicke = 0.018f / figur.Scale.Y;
        var kopfEcken = Enumerable.Range(0, koerper.Netz.Length).Where(i => koerper.Haupt(i) == kopf).ToArray();
        foreach (var bewegung in KleidBewegungen(WachtBossArt.Engel))
        {
            var laenge = _bild.BewegungLaenge(bewegung);
            for (var s = 0; s < 24; s++)
            {
                figur.HaltungFuerProbe(bewegung, laenge * s / 24);
                var lage = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalPose).ToArray();
                var leib = Enumerable.Range(0, koerper.Netz.Length).Select(i => koerper.Bei(i, lage)).ToArray();
                var schein = WachtBossGestalt.ScheinLage(lage[kopf].Origin, aufrecht, mm);
                var neu = ring.Min(p => { var w = schein * p; return leib.Min(v => v.DistanceTo(w)); }) - dicke;
                // Lage: die Achse des Rings liegt immer waagerecht (Ring senkrecht), gleich in jeder Haltung
                hoehen.Add(MathF.Abs((schein.Basis * Vector3.Back).Normalized().Dot(aufrecht.Y)));
                // Gegenprobe: der alte Ring am Kopfknochen (Achse im Modell 0 / 1 / 0,35): Winkel seiner Achse zur Senkrechten je Haltung
                var alteAchse = ((lage[kopf] * kopfRuhe).Basis * (modell.Basis * new Vector3(0, 1, 0.35f))).Normalized();
                alteNeigung.Add(Mathf.RadToDeg(MathF.Acos(Math.Clamp(alteAchse.Dot(aufrecht.Y), -1, 1))));
                var alt = stabRuhe.Min(p => { var w = lage[ruecken] * rueckenRuhe * p; return kopfEcken.Min(i => leib[i].DistanceTo(w)); }) - stabDicke;
                (kleinstNeu, kleinstAlt) = (MathF.Min(kleinstNeu, neu), MathF.Min(kleinstAlt, alt));
                if (neu * mass < 0.01f) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: engel {bewegung} {laenge * s / 24:0.00} s: Heiligenschein {neu * mass * 100:0.0} cm am Koerper")); }
            }
        }
        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"schein;engel;kleinster Abstand zum Koerper {kleinstNeu * mass * 100:0.0} cm (am Kopf); Gegenprobe alter Stab bis zum Kopf {kleinstAlt * mass * 100:0.0} cm; Neigung der Ringachse hoechstens {Mathf.RadToDeg(MathF.Asin(Math.Min(1, hoehen.Max()))):0.0} Grad; Gegenprobe alter Ring am Kopf: Achse {alteNeigung.Min():0} bis {alteNeigung.Max():0} Grad zur Senkrechten"));
        if (alteNeigung.Max() - alteNeigung.Min() < 30) { fehler.Add("FEHLER: Gegenprobe alter Ring kippt nicht"); }
        if (hoehen.Max() > 0.01f) { fehler.Add("FEHLER: Heiligenschein steht nicht in jeder Haltung senkrecht"); }
        if (kleinstAlt * mass >= 0.01f) { fehler.Add("FEHLER: Gegenprobe alter Stab beruehrt den Kopf nie"); }
    }

    /// <summary>Die Huellen einer Kleidung mit allem, was sich nicht mit der Haltung aendert (Kanten am Rand, Richtung nach aussen, gepruefte Ecken).</summary>
    private sealed class Huellen
    {
        private readonly WachtBossGestalt.Kleidung _k;
        private readonly WachtBossGestalt.Koerper _koerper;
        private readonly Dictionary<int, int[]> _dreiecke = [];
        private readonly Dictionary<int, int[]> _ecken = [];
        private readonly float[] _aussen;
        private readonly HashSet<(long, long)> _rand = [];
        private readonly HashSet<long> _randEcke = [];
        private readonly Dictionary<int, List<int>> _durch = [];

        /// <summary>Welche Knochen und wo (Hoehe im Ruhemodell, Winkel um die Achse) die durchstossenden Ecken der letzten Messung haben.</summary>
        public string Wo(int teil, Skeleton3D sk) => string.Join(", ", _durch.GetValueOrDefault(teil, []).GroupBy(i => sk.GetBoneName(_koerper.Haupt(i)))
            .Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Key} {g.Count()} y {g.Average(i => _koerper.Ruhe[i].Y):0.00} w {g.Average(i => Mathf.RadToDeg(MathF.Atan2(_koerper.Ruhe[i].Z, _koerper.Ruhe[i].X))):0}")));

        private static long Schluessel(Vector3 p) => ((long)MathF.Round(p.X * 4000) * 73856093L) ^ ((long)MathF.Round(p.Y * 4000) * 19349663L) ^ ((long)MathF.Round(p.Z * 4000) * 83492791L);

        public Huellen(WachtBossGestalt.Kleidung k, WachtBossGestalt.Koerper koerper)
        {
            (_k, _koerper) = (k, koerper);
            _aussen = new float[k.Teil.Length];
            var kanten = new Dictionary<(long, long), int>();
            for (var d = 0; d < k.Teil.Length; d++)
            {
                if (k.Teil[d] == 0) { continue; }
                var (a, b, c) = (k.Ecken[d * 3], k.Ecken[(d * 3) + 1], k.Ecken[(d * 3) + 2]);
                var n = (b - a).Cross(c - a);
                // nach aussen = weg von innen (in der Ruhelage bestimmt, die Ecken behalten ihre Reihenfolge)
                _aussen[d] = MathF.Sign(n.Dot(((a + b + c) / 3) - k.Innen[d]));
                if (_aussen[d] == 0) { continue; }
                foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
                {
                    var (x, y) = (Schluessel(p), Schluessel(q));
                    var kante = x < y ? (x, y) : (y, x);
                    kanten[kante] = kanten.GetValueOrDefault(kante) + 1;
                }
            }
            foreach (var (kante, zahl) in kanten.Where(x => x.Value == 1)) { _rand.Add(kante); _randEcke.Add(kante.Item1); _randEcke.Add(kante.Item2); }
            foreach (var (teil, (_, deckt, ohne)) in k.Huellen)
            {
                _dreiecke[teil] = [.. Enumerable.Range(0, k.Teil.Length).Where(d => k.Teil[d] == teil && _aussen[d] != 0)];
                _ecken[teil] = [.. Enumerable.Range(0, koerper.Ruhe.Length).Where(i => deckt.Contains(koerper.Haupt(i)) && (ohne is null || !ohne(koerper.Ruhe[i])))];
            }
        }

        /// <summary>Je Huelle: wie viele Ecken geprueft, wie viele durchstossen, wie tief (Meter im Modell), Abstand Koerper-Stoff (90 von 100 naeher).</summary>
        public Dictionary<int, (int Geprueft, int Durch, float Tiefe, float Abstand)> Messen(Transform3D[] lage, Transform3D[] ruheInvers, float grenze)
        {
            var stoff = new Vector3[_k.Ecken.Length];
            for (var e = 0; e < stoff.Length; e++) { stoff[e] = _k.Bei(e, lage, ruheInvers); }
            var ergebnis = new Dictionary<int, (int, int, float, float)>();
            foreach (var (teil, dreiecke) in _dreiecke)
            {
                var (durch, tiefe, abstaende, geprueft) = (0, 0f, new List<float>(), 0);
                var welche = _durch[teil] = [];
                var leib = _ecken[teil].Select(i => _koerper.Bei(i, lage)).ToArray();
                for (var n = 0; n < leib.Length; n++)
                {
                    var (i, v) = (_ecken[teil][n], leib[n]);
                    var (best, bd) = (-1, float.MaxValue);
                    var bary = Vector3.Zero;
                    foreach (var d in dreiecke)
                    {
                        var (q, u) = Naechster(v, stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]);
                        var dd = v.DistanceSquaredTo(q);
                        if (dd < bd) { (best, bd, bary) = (d, dd, u); }
                    }
                    if (best < 0) { continue; }
                    // liegt der naechste Punkt auf dem Rand der Huelle (Saum unten, Kapuzenoeffnung, Schlitz), ist die Ecke nicht unter dem Stoff
                    var null_ = (bary.X < 1e-4f ? 1 : 0) + (bary.Y < 1e-4f ? 1 : 0) + (bary.Z < 1e-4f ? 1 : 0);
                    Vector3[] e3 = [_k.Ecken[best * 3], _k.Ecken[(best * 3) + 1], _k.Ecken[(best * 3) + 2]];
                    if (null_ == 2)
                    {
                        var ecke = bary.X >= 1e-4f ? e3[0] : bary.Y >= 1e-4f ? e3[1] : e3[2];
                        if (_randEcke.Contains(Schluessel(ecke))) { continue; }
                    }
                    else if (null_ == 1)
                    {
                        var (p, q2) = bary.X < 1e-4f ? (e3[1], e3[2]) : bary.Y < 1e-4f ? (e3[0], e3[2]) : (e3[0], e3[1]);
                        var (x, y) = (Schluessel(p), Schluessel(q2));
                        if (_rand.Contains(x < y ? (x, y) : (y, x))) { continue; }
                    }
                    // Richtung nach aussen: am naechsten Punkt gemittelt ueber alle Dreiecke, die ihn teilen (Falz zwischen zwei Flaechen)
                    var punkt = (stoff[best * 3] * bary.X) + (stoff[(best * 3) + 1] * bary.Y) + (stoff[(best * 3) + 2] * bary.Z);
                    var normale = Vector3.Zero;
                    foreach (var d in dreiecke)
                    {
                        var (q, _) = Naechster(v, stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]);
                        if (v.DistanceSquaredTo(q) <= bd + 1e-8f) { normale += (stoff[(d * 3) + 1] - stoff[d * 3]).Cross(stoff[(d * 3) + 2] - stoff[d * 3]).Normalized() * _aussen[d]; }
                    }
                    if (normale.LengthSquared() < 1e-12f) { continue; }
                    geprueft++;
                    var sd = (v - punkt).Dot(normale.Normalized());
                    if (sd > grenze) { durch++; tiefe = MathF.Max(tiefe, sd); welche.Add(i); }
                }
                // haengt der Stoff am Koerper? je Dreieck der Huelle der Abstand seiner Mitte zur naechsten bedeckten Ecke des Koerpers
                foreach (var d in dreiecke)
                {
                    var m = (stoff[d * 3] + stoff[(d * 3) + 1] + stoff[(d * 3) + 2]) / 3;
                    abstaende.Add(MathF.Sqrt(leib.Min(m.DistanceSquaredTo))); 
                }
                abstaende.Sort();
                ergebnis[teil] = (geprueft, durch, tiefe, abstaende.Count == 0 ? 0 : abstaende[abstaende.Count / 2]);
            }
            return ergebnis;
        }

        /// <summary>Naechster Punkt auf einem Dreieck (Ericson, Real-Time Collision Detection 5.1.5) und seine Anteile an a, b, c.</summary>
        internal static (Vector3 Punkt, Vector3 Anteil) Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var (ab, ac, ap) = (b - a, c - a, p - a);
            var (d1, d2) = (ab.Dot(ap), ac.Dot(ap));
            if (d1 <= 0 && d2 <= 0) { return (a, new Vector3(1, 0, 0)); }
            var bp = p - b;
            var (d3, d4) = (ab.Dot(bp), ac.Dot(bp));
            if (d3 >= 0 && d4 <= d3) { return (b, new Vector3(0, 1, 0)); }
            var vc = (d1 * d4) - (d3 * d2);
            if (vc <= 0 && d1 >= 0 && d3 <= 0) { var v = d1 / (d1 - d3); return (a + (ab * v), new Vector3(1 - v, v, 0)); }
            var cp = p - c;
            var (d5, d6) = (ab.Dot(cp), ac.Dot(cp));
            if (d6 >= 0 && d5 <= d6) { return (c, new Vector3(0, 0, 1)); }
            var vb = (d5 * d2) - (d1 * d6);
            if (vb <= 0 && d2 >= 0 && d6 <= 0) { var w = d2 / (d2 - d6); return (a + (ac * w), new Vector3(1 - w, 0, w)); }
            var va = (d3 * d6) - (d5 * d4);
            if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) { var w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); return (b + ((c - b) * w), new Vector3(0, 1 - w, w)); }
            var denom = 1 / (va + vb + vc);
            var (vv, ww) = (vb * denom, vc * denom);
            return (a + (ab * vv) + (ac * ww), new Vector3(1 - vv - ww, vv, ww));
        }
    }
}
