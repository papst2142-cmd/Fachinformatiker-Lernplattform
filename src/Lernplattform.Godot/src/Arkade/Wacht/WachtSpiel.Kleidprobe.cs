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
/// dass der Stoff am Koerper haengt und nicht frei daneben. Seit ARK-67 F3 ausserdem Arme und Haende: jede Kante von Ober- und Unterarm bzw. Hand und
/// Fingern, die eine Flaeche des Stoffs schneidet und mehr als 1 cm dahinter reicht, zaehlt (Gegenprobe: die alte Form der Kleidung, Engel mit Stola als
/// Drehkasten), dazu je Bewegung der kleinste Abstand der Haende zu Rumpf und Beinen (Ursache, wenn eine Hand den Stoff ueber den Beinen schneidet).
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Was jeder Boss im Spiel tut: stehen, laufen und seine Angriffe (WachtAschling.Ausholen), der Engel kniet erschoepft.</summary>
    private static string[] KleidBewegungen(WachtBossArt art) => art switch
    {
        WachtBossArt.Gloeckner => ["Zombie_Idle", WachtAschling.Gang, WachtAschling.GlockenHieb, "Spell_Double_Enter"],
        WachtBossArt.Donnerfuerst => ["Zombie_Idle", WachtAschling.Gang, "Spell_Simple_Shoot"],
        _ => ["Zombie_Idle", WachtAschling.Gang, "Spell_Simple_Shoot", "Spell_Double_Enter", WachtAschling.Erschoepft],
    };

    private async void Kleidprobe(string datei)
    {
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        aus.WriteLine("boss;bewegung;zeit;huelle;geprueft;durch_neu;tiefe_neu_cm;durch_alt;tiefe_alt_cm;abstand_mitte_neu_cm");
        aus.WriteLine("arm|hand;boss;bewegung;zeit;huelle;kanten_nah;durch_neu;tiefe_neu_cm;durch_alte_form_alle_huellen;tiefe_alte_form_cm");
        var fehler = new List<string>();
        var (summeNeu, summeAlt) = (0, 0);
        var (armNeu, armAlt, handNeu, handAlt, handAltHaltung) = (0, 0, 0, 0, 0);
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
            var grenze = StoffGrenze / mass;
            var ruheInvers = Enumerable.Range(0, sk.GetBoneCount()).Select(i => sk.GetBoneGlobalRest(i).AffineInverse()).ToArray();
            var pruefNeu = new Huellen(neu, koerper);
            var pruefAlt = new Huellen(alt, koerper);
            // ARK-67 F3: Arme (Oberarm, Unterarm, Hand mit Fingern) duerfen nie durch Kutte, Gewand, Umhang oder Stola gehen (keine Kante des Arms
            // schneidet den Stoff und reicht mehr als 1 cm dahinter); durch eine Aermeloeffnung oder daneben ist frei. Gegenprobe: die alte Form (Engel: Stola als Drehkasten), gleiche Bindung
            var arme = Armkanten(sk, koerper);
            // Ursache fuer Haende im Stoff: wie nah kommen Hand und Finger in jeder Bewegung an Rumpf und Beine (Ecke zu Ecke)? Liegt eine Hand
            // naeher am Koerper als der Stoff (2 bis 4 cm Luft), muss sie durch jeden Stoff, der dort den Koerper deckt
            var handEcken = arme.Hand.SelectMany(x => new[] { x.A, x.B }).Distinct().ToArray();
            var rumpfBeine = new[] { "pelvis", "spine_01", "spine_02", "spine_03", "thigh_l", "thigh_r", "calf_l", "calf_r" }.Select(sk.FindBone).ToHashSet();
            var rumpfEcken = Enumerable.Range(0, koerper.Ruhe.Length).Where(i => rumpfBeine.Contains(koerper.Haupt(i))).ToArray();
            var formAlt = new Huellen(WachtBossGestalt.KleidMitDaten(art, sk, koerper, false, alteForm: true), koerper);
            foreach (var bewegung in KleidBewegungen(art))
            {
                var laenge = _bild.BewegungLaenge(bewegung);
                var (handNah, handUnter3) = (float.MaxValue, 0);
                for (var s = 0; s < 24; s++)
                {
                    var zeit = laenge * s / 24;
                    figur.HaltungFuerProbe(bewegung, zeit);
                    var lage = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalPose).ToArray();
                    var rumpf = rumpfEcken.Select(i => koerper.Bei(i, lage)).ToArray();
                    foreach (var h in handEcken)
                    {
                        var v = koerper.Bei(h, lage);
                        var d = rumpf.Min(r => r.DistanceTo(v)) * mass;
                        handNah = MathF.Min(handNah, d);
                        if (d < 0.03f) { handUnter3++; }
                    }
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
                    foreach (var (teilName, kanten) in new[] { ("arm", arme.Arm), ("hand", arme.Hand) })
                    {
                        var an = pruefNeu.ArmeMessen(lage, ruheInvers, grenze, kanten);
                        var aa = formAlt.ArmeMessen(lage, ruheInvers, grenze, kanten);
                        // die alte Form hat andere Huellen (Engel: Gewand und Stola): ihre Schnitte zusammen, je Bewegung und Zeitpunkt
                        var (da, ta) = (aa.Values.Sum(x => x.Innen), aa.Values.Select(x => x.Tiefe).DefaultIfEmpty(0).Max());
                        if (teilName == "arm") { armAlt += da; } else { handAlt += da; }
                        foreach (var (teil, (name, _, _)) in neu.Huellen)
                        {
                            var (gn, dn, tn) = an[teil];
                            if (teilName == "arm") { armNeu += dn; } else { handNeu += dn; }
                            aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{teilName};{WachtWelt.Schluessel(art)};{bewegung};{zeit:0.00};{name};{gn};{dn};{tn * mass * 100:0.0};{da};{ta * mass * 100:0.0}"));
                            if (dn > 0) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: {WachtWelt.Schluessel(art)} {bewegung} {zeit:0.00} s: {dn} Kanten {(teilName == "arm" ? "des Arms" : "der Hand")} durch {name}, bis {tn * mass * 100:0.0} cm ({pruefNeu.Wo(teil, sk)})")); }
                        }
                    }
                }
                aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"hand_am_koerper;{WachtWelt.Schluessel(art)};{bewegung};kleinster Abstand Hand zu Rumpf/Beinen {handNah * 100:0.0} cm;Hand-Ecken naeher als 3 cm (24 Zeitpunkte) {handUnter3}"));
            }
            if (WachtAschling.ArmHaltung(art) is not null)
            {
                // ARK-69 Frage 1, Gegenprobe: dieselbe Kleidung mit der alten Armhaltung (Arme wie in der Bewegungsdatei); die Haende muessen dort durch den Stoff
                WachtAschling.AlteHaltungFuerProbe = true;
                var vorher = _bild.BossFigur(art);
                WachtAschling.AlteHaltungFuerProbe = false;
                AddChild(vorher);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                var skAlt = vorher.ProbeTeile.Skelett;
                foreach (var bewegung in KleidBewegungen(art))
                {
                    var (laenge, summe, tiefe) = (_bild.BewegungLaenge(bewegung), 0, 0f);
                    for (var s = 0; s < 24; s++)
                    {
                        vorher.HaltungFuerProbe(bewegung, laenge * s / 24);
                        var lage = Enumerable.Range(0, skAlt.GetBoneCount()).Select(skAlt.GetBoneGlobalPose).ToArray();
                        var an = pruefNeu.ArmeMessen(lage, ruheInvers, grenze, arme.Hand);
                        (summe, tiefe) = (summe + an.Values.Sum(x => x.Innen), MathF.Max(tiefe, an.Values.Select(x => x.Tiefe).DefaultIfEmpty(0).Max()));
                    }
                    handAltHaltung += summe;
                    aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"hand_alte_haltung;{WachtWelt.Schluessel(art)};{bewegung};{summe};bis {tiefe * mass * 100:0.0} cm"));
                }
                vorher.QueueFree();
            }
            if (art == WachtBossArt.Engel) { ScheinPruefen(aus, fehler, figur, sk, koerper, mass); }
            if (art == WachtBossArt.Donnerfuerst) { UmhangMittig(aus, fehler, figur, sk, neu, ruheInvers, mass); }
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
        aus.WriteLine($"summe arme (Ober- und Unterarm): neu {armNeu} Kanten durch den Stoff, alte Form (Gegenprobe) {armAlt}");
        aus.WriteLine($"summe haende (Hand und Finger): neu {handNeu} Kanten durch den Stoff, alte Form {handAlt}");
        aus.WriteLine($"summe haende alte Armhaltung (Gegenprobe ARK-69, Bosse mit Gewand): {handAltHaltung} Kanten durch den Stoff");
        aus.WriteLine(summeNeu == 0 && summeAlt > 0 && armNeu == 0 && armAlt > 0 && handNeu == 0 && handAltHaltung > 0 ? "ok: kein Durchstich, weder Arm noch Hand durch den Stoff, Gegenproben rot" : "FEHLER gesamt");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Kanten des Koerpers, deren beide Ecken am staerksten an einem Armknochen haengen (Oberarm und alles darunter), getrennt: Arm (Ober- und
    /// Unterarm) und Hand (Hand und Finger; eine Kante mit einer Ecke an der Hand zaehlt zur Hand).
    /// </summary>
    private static ((int A, int B)[] Arm, (int A, int B)[] Hand) Armkanten(Skeleton3D sk, WachtBossGestalt.Koerper koerper)
    {
        bool Unter(int b, string[] namen)
        {
            var wurzeln = namen.Select(sk.FindBone).ToArray();
            for (; b >= 0; b = sk.GetBoneParent(b)) { if (wurzeln.Contains(b)) { return true; } }
            return false;
        }
        var arm = Enumerable.Range(0, koerper.Ruhe.Length).Select(i => Unter(koerper.Haupt(i), ["upperarm_l", "upperarm_r"])).ToArray();
        var hand = Enumerable.Range(0, koerper.Ruhe.Length).Select(i => Unter(koerper.Haupt(i), ["hand_l", "hand_r"])).ToArray();
        var kanten = new HashSet<(int, int)>();
        for (var d = 0; d + 2 < koerper.Dreiecke.Length; d += 3)
        {
            for (var j = 0; j < 3; j++)
            {
                var (a, b) = (koerper.Dreiecke[d + j], koerper.Dreiecke[d + ((j + 1) % 3)]);
                if (arm[a] && arm[b]) { kanten.Add(a < b ? (a, b) : (b, a)); }
            }
        }
        return ([.. kanten.Where(x => !hand[x.Item1] && !hand[x.Item2])], [.. kanten.Where(x => hand[x.Item1] || hand[x.Item2])]);
    }

    /// <summary>
    /// ARK-70 H1: haengt der Umhang des Donnerfuersten mittig? In jeder Bewegung (je 24 Zeitpunkte) die Mitte seines Oberrands (Mitte zwischen der
    /// aeussersten linken und rechten Ecke der obersten Reihe) und ihr seitlicher Abstand zur Wirbelsaeule (Gerade durch spine_03 und neck_01),
    /// gemessen quer zum Koerper (Richtung Schluesselbein rechts nach links). Dazu derselbe Abstand in der Ruhelage.
    /// </summary>
    /// <remarks>Hoechstens 2 cm neben der Wirbelsaeule: Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</remarks>
    private const float UmhangGrenze = 0.02f;

    /// <summary>Arm und Hand duerfen hoechstens 1 cm in den Stoff reichen (auch Koerper durch Stoff). Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</summary>
    private const float StoffGrenze = 0.01f;

    /// <summary>Der Heiligenschein bleibt mindestens 1 cm vom Kopf weg (Gegenprobe: der alte Stab kommt naeher). Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</summary>
    private const float ScheinGrenze = 0.01f;

    private void UmhangMittig(StreamWriter aus, List<string> fehler, WachtAschling figur, Skeleton3D sk, WachtBossGestalt.Kleidung k, Transform3D[] ruheInvers, float mass)
    {
        var ecken = Enumerable.Range(0, k.Ecken.Length).Where(e => k.Teil[e / 3] > 0 && k.Huellen[k.Teil[e / 3]].Name == "Umhang").ToArray();
        var oben = ecken.Max(e => k.Ecken[e].Y);
        var rand = ecken.Where(e => k.Ecken[e].Y > oben - 0.005f).ToArray();
        var (links, rechts) = (rand.MaxBy(e => k.Ecken[e].X), rand.MinBy(e => k.Ecken[e].X));
        // Gegenprobe: ein Umhang, der oben nur die linke Haelfte deckt (Oberrand von ganz links bis zur Mitte), muss hier auffallen
        var halb = rand.MinBy(e => MathF.Abs(k.Ecken[e].X));
        var (sp, hals, kl, kr) = (sk.FindBone("spine_03"), sk.FindBone("neck_01"), sk.FindBone("clavicle_l"), sk.FindBone("clavicle_r"));
        float Abstand(Transform3D[] lage, Vector3 l, Vector3 r)
        {
            var mitte = (l + r) / 2;
            var (a, b) = (lage[sp].Origin, lage[hals].Origin);
            var quer = (lage[kl].Origin - lage[kr].Origin).Normalized();
            return (mitte - a).Dot(quer) * mass;
        }
        var ruhe = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalRest).ToArray();
        var inRuhe = Abstand(ruhe, k.Ecken[links], k.Ecken[rechts]);
        var (groesste, gegen) = (0f, float.MaxValue);
        foreach (var bewegung in KleidBewegungen(WachtBossArt.Donnerfuerst))
        {
            var (laenge, je) = (_bild.BewegungLaenge(bewegung), 0f);
            for (var s = 0; s < 24; s++)
            {
                figur.HaltungFuerProbe(bewegung, laenge * s / 24);
                var lage = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBoneGlobalPose).ToArray();
                var d = Abstand(lage, k.Bei(links, lage, ruheInvers), k.Bei(rechts, lage, ruheInvers));
                je = MathF.Max(je, MathF.Abs(d));
                gegen = MathF.Min(gegen, MathF.Abs(Abstand(lage, k.Bei(links, lage, ruheInvers), k.Bei(halb, lage, ruheInvers))));
            }
            groesste = MathF.Max(groesste, je);
            aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"umhang_mitte;donnerfuerst;{bewegung};groesster seitlicher Abstand Oberrand-Mitte zur Wirbelsaeule {je * 100:0.0} cm"));
        }
        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"umhang_mitte;donnerfuerst;Ruhelage {inRuhe * 100:0.0} cm;hoechstens {groesste * 100:0.0} cm;Gegenprobe halber Umhang mindestens {gegen * 100:0.0} cm;Oberrand {k.Ecken[links]} bis {k.Ecken[rechts]}"));
        // Grenze 2 cm: Vorschlag, liegt mit den anderen Pruefgrenzen bei Nico (ARK-69 Frage 3)
        if (groesste > UmhangGrenze) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: Umhang des Donnerfuersten {groesste * 100:0.0} cm neben der Wirbelsaeule")); }
        if (gegen <= UmhangGrenze) { fehler.Add("FEHLER: Gegenprobe halber Umhang faellt nicht auf"); }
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
                if (neu * mass < ScheinGrenze) { fehler.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: engel {bewegung} {laenge * s / 24:0.00} s: Heiligenschein {neu * mass * 100:0.0} cm am Koerper")); }
            }
        }
        aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"schein;engel;kleinster Abstand zum Koerper {kleinstNeu * mass * 100:0.0} cm (am Kopf); Gegenprobe alter Stab bis zum Kopf {kleinstAlt * mass * 100:0.0} cm; Neigung der Ringachse hoechstens {Mathf.RadToDeg(MathF.Asin(Math.Min(1, hoehen.Max()))):0.0} Grad; Gegenprobe alter Ring am Kopf: Achse {alteNeigung.Min():0} bis {alteNeigung.Max():0} Grad zur Senkrechten"));
        if (alteNeigung.Max() - alteNeigung.Min() < 30) { fehler.Add("FEHLER: Gegenprobe alter Ring kippt nicht"); }
        if (hoehen.Max() > 0.01f) { fehler.Add("FEHLER: Heiligenschein steht nicht in jeder Haltung senkrecht"); }
        if (kleinstAlt * mass >= ScheinGrenze) { fehler.Add("FEHLER: Gegenprobe alter Stab beruehrt den Kopf nie"); }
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
        private readonly Dictionary<int, (float Von, float Bis)> _stoffHoehe = [];

        /// <summary>Welche Knochen und wo (Hoehe im Ruhemodell, Winkel um die Achse) die durchstossenden Ecken der letzten Messung haben.</summary>
        public string Wo(int teil, Skeleton3D sk) => string.Join(", ", _durch.GetValueOrDefault(teil, []).GroupBy(i => sk.GetBoneName(_koerper.Haupt(i)))
            .Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Key} {g.Count()} y {g.Average(i => _koerper.Ruhe[i].Y):0.00} w {g.Average(i => Mathf.RadToDeg(MathF.Atan2(_koerper.Ruhe[i].Z, _koerper.Ruhe[i].X))):0}")))
            + (_stoffHoehe.TryGetValue(teil, out var h) ? string.Create(CultureInfo.InvariantCulture, $"; Stoff in Ruhe y {h.Von:0.00} bis {h.Bis:0.00}") : "");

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

        /// <summary>
        /// Wie weit eine Ecke des Koerpers nach aussen ueber dem Stoff liegt (positiv = draussen, negativ = darunter), gemessen am naechsten Punkt der
        /// Huelle entlang ihrer Richtung nach aussen; null, wenn der naechste Punkt auf dem Rand liegt (Saum, Oeffnung, Aermelloch).
        /// </summary>
        private float? Seite(Vector3 v, int[] dreiecke, Vector3[] stoff)
        {
            var (best, bd) = (-1, float.MaxValue);
            var bary = Vector3.Zero;
            foreach (var d in dreiecke)
            {
                var (q, u) = Naechster(v, stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]);
                var dd = v.DistanceSquaredTo(q);
                if (dd < bd) { (best, bd, bary) = (d, dd, u); }
            }
            if (best < 0) { return null; }
            // liegt der naechste Punkt auf dem Rand der Huelle (Saum unten, Kapuzenoeffnung, Schlitz), ist die Ecke nicht unter dem Stoff
            var null_ = (bary.X < 1e-4f ? 1 : 0) + (bary.Y < 1e-4f ? 1 : 0) + (bary.Z < 1e-4f ? 1 : 0);
            Vector3[] e3 = [_k.Ecken[best * 3], _k.Ecken[(best * 3) + 1], _k.Ecken[(best * 3) + 2]];
            if (null_ == 2)
            {
                var ecke = bary.X >= 1e-4f ? e3[0] : bary.Y >= 1e-4f ? e3[1] : e3[2];
                if (_randEcke.Contains(Schluessel(ecke))) { return null; }
            }
            else if (null_ == 1)
            {
                var (p, q2) = bary.X < 1e-4f ? (e3[1], e3[2]) : bary.Y < 1e-4f ? (e3[0], e3[2]) : (e3[0], e3[1]);
                var (x, y) = (Schluessel(p), Schluessel(q2));
                if (_rand.Contains(x < y ? (x, y) : (y, x))) { return null; }
            }
            // Richtung nach aussen: am naechsten Punkt gemittelt ueber alle Dreiecke, die ihn teilen (Falz zwischen zwei Flaechen)
            var punkt = (stoff[best * 3] * bary.X) + (stoff[(best * 3) + 1] * bary.Y) + (stoff[(best * 3) + 2] * bary.Z);
            var normale = Vector3.Zero;
            foreach (var d in dreiecke)
            {
                var (q, _) = Naechster(v, stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]);
                if (v.DistanceSquaredTo(q) <= bd + 1e-8f) { normale += (stoff[(d * 3) + 1] - stoff[d * 3]).Cross(stoff[(d * 3) + 2] - stoff[d * 3]).Normalized() * _aussen[d]; }
            }
            if (normale.LengthSquared() < 1e-12f) { return null; }
            return (v - punkt).Dot(normale.Normalized());
        }

        /// <summary>
        /// ARK-67 F3: je Huelle wie viele Kanten der Arme (beide Ecken an einem Armknochen) in der Naehe des Stoffs liegen, wie viele durch eine Flaeche
        /// des Stoffs gehen und dabei mehr als <paramref name="grenze"/> hinter ihn reichen (Durchstich, gleiche Grenze wie beim Koerper), und wie tief.
        /// Ein Arm durch eine Aermeloeffnung oder neben dem Stoff schneidet ihn nie. Die Tiefe misst, wie weit Ecken des Arms hinter der geschnittenen
        /// Flaeche liegen (senkrecht zu ihr, nur Ecken, die auf die Flaeche fallen, bis 25 cm): eine Hand, die den Stoff nur streift, bleibt unter der Grenze.
        /// </summary>
        public Dictionary<int, (int Geprueft, int Innen, float Tiefe)> ArmeMessen(Transform3D[] lage, Transform3D[] ruheInvers, float grenze, (int A, int B)[] kanten)
        {
            var stoff = new Vector3[_k.Ecken.Length];
            for (var e = 0; e < stoff.Length; e++) { stoff[e] = _k.Bei(e, lage, ruheInvers); }
            var leib = new Dictionary<int, Vector3>();
            foreach (var (a, b) in kanten)
            {
                if (!leib.ContainsKey(a)) { leib[a] = _koerper.Bei(a, lage); }
                if (!leib.ContainsKey(b)) { leib[b] = _koerper.Bei(b, lage); }
            }
            var armEcken = leib.ToArray();
            var ergebnis = new Dictionary<int, (int, int, float)>();
            foreach (var (teil, dreiecke) in _dreiecke)
            {
                var (geprueft, durch, tiefe) = (0, 0, 0f);
                var welche = _durch[teil] = [];
                var kasten = dreiecke.Select(d => new Aabb(stoff[d * 3], Vector3.Zero).Expand(stoff[(d * 3) + 1]).Expand(stoff[(d * 3) + 2]).Grow(0.002f)).ToArray();
                var (min, max) = (kasten[0].Position, kasten[0].End);
                foreach (var k in kasten) { (min, max) = (min.Min(k.Position), max.Max(k.End)); }
                var tiefeJe = new Dictionary<int, (float Tiefe, int Ecke)>();
                _stoffHoehe.Remove(teil);
                foreach (var (a, b) in kanten)
                {
                    var (p, q) = (leib[a], leib[b]);
                    var (lo, hi) = (p.Min(q), p.Max(q));
                    if (hi.X < min.X || hi.Y < min.Y || hi.Z < min.Z || lo.X > max.X || lo.Y > max.Y || lo.Z > max.Z) { continue; }
                    geprueft++;
                    for (var n = 0; n < dreiecke.Length; n++)
                    {
                        var k = kasten[n];
                        if (hi.X < k.Position.X || hi.Y < k.Position.Y || hi.Z < k.Position.Z || lo.X > k.End.X || lo.Y > k.End.Y || lo.Z > k.End.Z) { continue; }
                        var d = dreiecke[n];
                        if (Geometry3D.SegmentIntersectsTriangle(p, q, stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]).VariantType == Variant.Type.Nil) { continue; }
                        if (!tiefeJe.TryGetValue(d, out var t)) { t = tiefeJe[d] = Hinter(d, stoff, armEcken); }
                        if (t.Tiefe <= grenze) { continue; }
                        tiefe = MathF.Max(tiefe, t.Tiefe);
                        var hy = _k.Ecken[d * 3].Y;
                        _stoffHoehe[teil] = _stoffHoehe.TryGetValue(teil, out var alt) ? (MathF.Min(alt.Von, hy), MathF.Max(alt.Bis, hy)) : (hy, hy);
                        durch++;
                        welche.Add(t.Ecke);
                        break;
                    }
                }
                ergebnis[teil] = (geprueft, durch, tiefe);
            }
            return ergebnis;
        }

        /// <summary>Wie weit Ecken des Arms hinter einem Dreieck des Stoffs liegen (innen, senkrecht, nur was auf das Dreieck faellt, bis 25 cm).</summary>
        private (float Tiefe, int Ecke) Hinter(int d, Vector3[] stoff, KeyValuePair<int, Vector3>[] arm)
        {
            var (a, b, c) = (stoff[d * 3], stoff[(d * 3) + 1], stoff[(d * 3) + 2]);
            var n = (b - a).Cross(c - a).Normalized() * _aussen[d];
            var (best, ecke) = (0f, -1);
            foreach (var (i, v) in arm)
            {
                var sd = (v - a).Dot(n);
                if (sd >= 0 || sd < -0.25f || -sd <= best) { continue; }
                var (_, anteil) = Naechster(v - (n * sd), a, b, c);
                var auf = v - (n * sd);
                var punkt = (a * anteil.X) + (b * anteil.Y) + (c * anteil.Z);
                if (auf.DistanceTo(punkt) > 0.005f) { continue; }
                (best, ecke) = (-sd, i);
            }
            return (best, ecke);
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
                _stoffHoehe.Remove(teil);
                var leib = _ecken[teil].Select(i => _koerper.Bei(i, lage)).ToArray();
                for (var n = 0; n < leib.Length; n++)
                {
                    var (i, v) = (_ecken[teil][n], leib[n]);
                    if (Seite(v, dreiecke, stoff) is not { } sd) { continue; }
                    geprueft++;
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
