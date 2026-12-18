// A 1.68.0 Teil 18 (Nico 17.12.2026 22:26 MEZ: "Aufstehen aus dem Liegen schoener: zur Seite, Sitzen, Stehen"; Funde Probe-Video v2:
// im Bett rutschte die Figur im Sitzen 36 cm zur Kante, Schuhe bis 318 mm durch die Matratze; am Boden Sprung 878 mm in einem Bild
// zur Steh-Stelle, Schuhe bis 27 mm im Boden). Pruefung mit der echten Spielfigur (Spielfigur.Takt wie das Spiel, 60 Bilder je s):
// 3 s liegen (im Bett 1,0 x 2,15 m, Matratze 0,45 m hoch, bzw. am Boden), dann 8 s (seit Teil 20: 9 s, die Drehung ist langsamer) Stehen an der Steh-Stelle neben dem Bett. Gemessen:
//  a) Sprung: das Becken bewegt sich in keinem Bild weiter als SprungMm (Welt) bzw. als beim gewoehnlichen Anhalten plus SprungZugabeMm;
//  b) unter der Flaeche: im Sitzen (am Boden, an der Bettkante) keine Ecke von Haut oder Kleidung mehr als UnterMm unter dem Boden bzw. im
//     Bett Unterschenkel und Fuesse unter der Matratze-Oberseite (Ecken waagrecht innerhalb der Matratze, 1 cm Rand); im Stehen und Gehen nur
//     gemeldet, mit dem Vergleichslauf (gewoehnlich gehen und anhalten): dort liegt die Sohle schon im ganzen Spiel tiefer (eigener Fund);
//  c) Ziel: am Ende steht die Figur an der Steh-Stelle (Wurzel hoechstens ZielMm daneben, Haltung Stehen).
// A 1.68.0 Teil 22 (Sammelliste 588): Fehlerart "Schuh im Boden beim Gehen/Stehen" im Vergleichslauf mit fester Grenze UnterMm;
// Gegenprobe je Koerper (erste Kleidung): Sohle wie Teil 21 (Spielfigur.SohleAltFuerPruefung) muss rot sein.
// Gegenprobe je Koerper: der Ablauf von Teil 17 (Spielfigur.AufstehenTeil17FuerPruefung) muss im Bett in b) und am Boden in a) rot sein.
// Teil 19 (Funde Probe-Video aufstehen3: der Mann stand 20 cm hinter der Steh-Stelle auf, drehte sich um und ging zurueck, der hintere
// Schuh streifte 11 Bilder die Bettseite): zweite Bett-Szene "bett_nah" mit der Steh-Stelle nah vor der Sitzstelle; gemessen
//  d) Rueckweg: wie weit die Figur nach dem Aufstehen vom weitesten Punkt wieder zum Bett hin geht (senkrecht zur Bettkante; im Gehen die
//     Wurzel als Summe jedes Schritts zurueck wie in f951b71, im Stehen das Becken als groesster Rueckgang), Grenze RueckMm;
//  e) Bettseite: im Stehen und Gehen steckt keine Ecke von Unterschenkel oder Fuss unter der Matratze-Oberseite waagrecht mehr als UnterMm
//     in der Bett-Grundflaeche (die Ecken innerhalb des 1-cm-Rands zaehlen nicht, wie bei b).
// Teil 19 (Fund Probe-Video aufstehen4: Steh-Stelle 5 cm hinter der Aufsteh-Stelle, die Figur drehte sich zum Bett, ging zurueck und
// drehte sich wieder um, das Becken schwang 14-18 cm hin und her): dritte Bett-Szene "bett_vorn" (Steh-Stelle 30 cm vor der Kante, gerade
// vor der Sitzstelle); gemessen
//  f) Hin und zurueck: nach dem Aufstehen entfernt sich das Becken nie mehr als HinMm wieder von seiner Lage am Ende, nachdem es ihr schon
//     naeher war (kleinster Abstand bis dahin plus HinMm).
// Gegenprobe f): Aufsteh-Stelle und Ende wie f951b71 (Spielfigur.AufstehenV4FuerPruefung) muss beim Mann in "bett_vorn" rot sein.
// Gegenprobe Rueckweg: aufstehen an den Fuessen wie Teil 18 (Spielfigur.AufstehenAnFuessenFuerPruefung) muss in "bett_nah" in d) rot sein
// (Mann; bei der Frau stehen die Fuesse naeher an der Kante als die Steh-Stelle, dort gibt es die Fehlerart nicht, nur gemeldet).
// Teil 19 (Fund Pruefung aufstehen, Szene bett: am Ende drehte die Figur um die Ballen in den Blick des Spiels, das Becken ging 8 cm
// zurueck): Gegenprobe Enddrehung um die Ballen (Spielfigur.AufEndeUmBallenFuerPruefung) muss beim Mann in "bett" in d) oder f) rot sein.
// A 1.68.0 Teil 20 (Funde Probe-Video aufstehen5: die Enddrehung von 90 Grad dauerte 0,2 s, die Fuesse drehten und rutschten ohne
// Schritt, das Becken rueckte bis 25 mm je Bild; nach dem Gang zur Steh-Stelle schoss das Becken 3-5 cm ueber das Ziel und trat
// zurueck): zwei Szenen wie im Video (Huefte in der Bettmitte, Bett z -2,0..0,15: "mitte_seitlich" Steh-Stelle (0,8 / -0,9) direkt an der
// Sitzstelle, "mitte_vorn" (0,8 / 0,06) 0,9 m am Bett entlang); gemessen in jeder Szene nach dem Aufstehen
//  g) Drehtempo: die Figur dreht im Stehen hoechstens DrehGradS Grad je Sekunde;
//  h) Fuss rutscht: ein Ballen, der am Boden steht (hoechstens BodenM hoch), wandert im Stehen ohne Anheben hoechstens RutschMm waagrecht;
//  i) Becken tritt zurueck: nach dem Gang geht das Becken in der letzten Gehrichtung hoechstens ZurueckMm zurueck.
// Gegenprobe je Koerper (erste Kleidung): der Ablauf von 8da18a3 (Spielfigur.AufstehenV5FuerPruefung) muss in "mitte_seitlich" in g) oder
// h) und in "boden" oder "mitte_vorn" in i) rot sein.
// Teil 20 (Funde Probe-Video aufstehen6, fa190fa: beim Uebergang vom Drehen ins Gehen sprang der linke Ballen 26-29 cm in einem Bild; am
// Boden drehte die Figur vor dem Gang in 0,2 s um 135 Grad, die Fuesse sprangen 15-30 cm je Bild): g) gilt jetzt auch im Gehen und in
// GroundSit_Exit; neu
//  j) Ballen springt: kein STEHENDER Ballen (im Bild davor am Boden und waagrecht hoechstens BallStehMm bewegt) bewegt sich nach dem Aufstehen in
//     einem Bild weiter als BallSprungMm. Teil 21: die Grenze ist fest; der Vergleich (gewoehnliches Gehen und Anhalten, viermal) zeigt
//     beim Anlaufen selbst einen Sprung von 258 mm (eigener Fund, wird nur gemeldet), mit ihm als Grenze war die Gegenprobe blind.
// Gegenprobe je Koerper (erste Kleidung): der Ablauf von fa190fa (Spielfigur.AufstehenV6FuerPruefung) muss in "boden" in g) oder j) und in
// "mitte_vorn" in j) rot sein. Teil 21: j) in "boden" und "mitte_vorn" zusaetzlich mit 30 Bildern je s (Grenze aus dem Vergleich mit 30
// Bildern je s); der Fusssprung der Frau zeigte sich nur dort.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurAufstehenPruefung
{
    /// <summary>Grenzen: Sprung des Beckens je Bild (mm, 60 Bilder je s), Tiefe unter Boden/Matratze (mm), Abstand zur Steh-Stelle am Ende (mm).</summary>
    public const float SprungMm = 40f, UnterMm = 5f, ZielMm = 20f, RueckMm = 30f, HinMm = 30f;

    /// <summary>Teil 20: Drehtempo im Stehen (Grad je s), Rutschen eines stehenden Ballens (mm, Ballen hoechstens BodenM ueber dem Boden),
    /// Zuruecktreten des Beckens nach dem Gang (mm).</summary>
    public const float DrehGradS = 180f, RutschMm = 20f, BodenM = 0.03f, ZurueckMm = 15f;

    /// <summary>Teil 20/21: Weg eines stehenden Ballens je Bild (mm, bei 60 und bei 30 Bildern je s).</summary>
    public const float BallSprungMm = 60f;

    /// <summary>Teil 21: ein Ballen gilt als stehend, wenn er im Bild davor am Boden war und sich waagrecht hoechstens so weit bewegte (mm).</summary>
    public const float BallStehMm = 5f;

    /// <summary>Teil 20: Szenen wie im Probe-Video aufstehen5 (Huefte in der Bettmitte): Bett, Steh-Stellen.</summary>
    public const float MitteZ1 = -2.0f, MitteZ2 = 0.15f, MitteSeitZ = -0.9f, MitteVornZ = 0.06f;

    /// <summary>Bett (Welt, Meter): Grundflaeche und Hoehe der Matratze-Oberseite; Steh-Stelle wie im Probe-Video v2.</summary>
    public const float BettX = 0.5f, BettZ = 1.075f, MatratzeM = 0.45f, StehX = 0.8f, StehZ = -0.9f;

    /// <summary>Teil 19: Steh-Stelle der Szene "bett_nah" (35 cm vor der Kante x = BettX, nah vor der Sitzstelle, Huefte bei z ~ 0,06).</summary>
    public const float NahX = 0.85f, NahZ = 0.2f;

    /// <summary>Teil 19: Steh-Stelle der Szene "bett_vorn" (30 cm vor der Kante, gerade vor der Sitzstelle wie im Probe-Video aufstehen4).</summary>
    public const float VornX = 0.8f, VornZ = 0.06f;

    /// <summary>Unter = Sitzen (am Boden, an der Bettkante), Steh = Stehen und GroundSit_Exit, Gang = Gehen zur Steh-Stelle.</summary>
    public readonly record struct Ergebnis(float SprungMm, string SprungWo, float UnterMm, string UnterWo, float ZielMm, string Art, float GangMm, string GangWo,
        float StehMm, string StehWo, float RueckMm = 0f, float SeiteMm = 0f, string SeiteWo = "-", float HinMm = 0f, string HinWo = "-",
        float DrehGrad = 0f, string DrehWo = "-", float RutschMm = 0f, string RutschWo = "-", float ZurueckMm = 0f, string ZurueckWo = "-",
        float BallMm = 0f, string BallWo = "-");

    /// <summary>Im Stehen und Gehen liegt die Schuhsohle schon im gewoehnlichen Spiel unter dem Boden (Hosenanzug im Stehen 10 mm, beim
    /// Abstossen und Anhalten tiefer): dort gilt als Grenze der Vergleichslauf derselben Figur (gewoehnlich gehen mit AufGangMs und anhalten)
    /// plus ZugabeMm; im Sitzen gilt UnterMm fest.</summary>
    public const float ZugabeMm = 2f;

    /// <summary>Sprung: hoechstens SprungMm, oder der Sprung des Beckens beim gewoehnlichen Anhalten (Vergleichslauf) plus SprungZugabeMm.</summary>
    public const float SprungZugabeMm = 5f;

    private static bool Diag => System.Environment.GetEnvironmentVariable("B2AUFSTEHENDIAG") == "1";

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde.</summary>
    public static string Bericht(Node wurzel, List<string> rot)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var erste = true;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (System.Environment.GetEnvironmentVariable("B2AUFSTEHENKL") is { Length: > 0 } nurKl && nurKl != kl) { continue; }
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", kl }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                var vergleich = Messen(wurzel, aus, false, true);
                var gangGrenze = vergleich.GangMm + ZugabeMm;
                var stehGrenze = vergleich.StehMm + ZugabeMm;
                var sprungGrenze = Math.Max(SprungMm, vergleich.SprungMm + SprungZugabeMm);
                // Teil 21: feste Grenze (der Vergleich zeigt beim gewoehnlichen Anlaufen selbst einen Sprung von 258 mm, eigener Fund; mit dem
                // Vergleich als Grenze war die Gegenprobe blind)
                _ballGrenze = BallSprungMm;
                // Teil 21: j) auch mit 30 Bildern je s (Fund aufstehen6 Frau Bett vorn: der Fusssprung zeigte sich nur mit 30 Bildern je s, wie
                // im Video und auf langsamen Geraeten); Grenze aus dem Vergleich mit 30 Bildern je s
                var vergleich30 = Messen(wurzel, aus, false, true, bilderJeS: 30);
                var ballGrenze30 = BallSprungMm;
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aufstehen {k} {kl} vergleich_gehen_30: ballen {vergleich30.BallMm:0} mm ({vergleich30.BallWo})"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aufstehen {k} {kl} vergleich_gehen: gang {vergleich.GangMm:0} mm ({vergleich.GangWo}) stehen {vergleich.StehMm:0} mm ({vergleich.StehWo}) sprung {vergleich.SprungMm:0} mm ({vergleich.SprungWo}) rutsch {vergleich.RutschMm:0} mm ({vergleich.RutschWo}) dreh {vergleich.DrehGrad:0} Grad/s ballen {vergleich.BallMm:0} mm ({vergleich.BallWo})"));
                // A 1.68.0 Teil 22 (Sammelliste 588): Fehlerart "Schuh im Boden beim Gehen/Stehen": im gewoehnlichen Gehen und Anhalten liegt
                // keine Ecke von Haut oder Kleidung mehr als UnterMm unter dem Boden (bis Teil 21 nur gemeldet: Mann Alltag 56/86 mm)
                if (vergleich.GangMm > UnterMm || vergleich.StehMm > UnterMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture, $"aufstehen {k} {kl} vergleich_gehen: Schuh im Boden beim Gehen {vergleich.GangMm:0} mm ({vergleich.GangWo}) / Stehen {vergleich.StehMm:0} mm ({vergleich.StehWo}), Grenze {UnterMm:0} mm"));
                }
                if (erste)
                {
                    // Gegenprobe: Sohle wie bis Teil 21 (Spielfigur.SohleAltFuerPruefung) muss rot sein
                    Spielfigur.SohleAltFuerPruefung.Value = true;
                    Ergebnis alt;
                    try { alt = Messen(wurzel, aus, false, true); }
                    finally { Spielfigur.SohleAltFuerPruefung.Value = false; }
                    var altRot = alt.GangMm > UnterMm || alt.StehMm > UnterMm;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aufstehen {k} {kl} gegenprobe_sohle: gang {alt.GangMm:0} mm ({alt.GangWo}) stehen {alt.StehMm:0} mm ({alt.StehWo}) {(altRot ? "ROT" : "ok")}"));
                    if (!altRot) { rot.Add($"aufstehen {k} {kl} gegenprobe_sohle: Sohle wie Teil 21 nicht rot (Fehlerart Schuh im Boden blind)"); }
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"ort\":\"vergleich_gehen\",\"gang_mm\":{vergleich.GangMm:0},\"gang_wo\":\"{vergleich.GangWo}\",\"steh_mm\":{vergleich.StehMm:0},\"steh_wo\":\"{vergleich.StehWo}\",\"sprung_mm\":{vergleich.SprungMm:0},\"sprung_wo\":\"{vergleich.SprungWo}\"}}"));
                foreach (var ort in new[] { "bett", "bett_nah", "bett_vorn", "boden", "mitte_seitlich", "mitte_vorn" })
                {
                    var imBett = ort != "boden";
                    var nah = ort == "bett_nah";
                    var vorn = ort == "bett_vorn";
                    var mitte = ort.StartsWith("mitte", StringComparison.Ordinal) ? ort : null;
                    if (System.Environment.GetEnvironmentVariable("B2AUFSTEHENORT") is { Length: > 0 } nurOrt && nurOrt != ort) { continue; }
                    var e = Messen(wurzel, aus, imBett, nah: nah, vorn: vorn, mitte: mitte);
                    var rueckGrenze = RueckMm;
                    // Stehen und Gehen: nur gemeldet (die Sohle liegt schon beim gewoehnlichen Anhalten tief im Boden, eigener Fund)
                    var r = e.SprungMm > sprungGrenze || e.UnterMm > UnterMm || e.ZielMm > ZielMm || e.Art != "Idle_Loop" || e.RueckMm > rueckGrenze || e.HinMm > HinMm || e.SeiteMm > UnterMm
                        || Teil20Rot(e);
                    if (r)
                    {
                        rot.Add(string.Create(CultureInfo.InvariantCulture,
                            $"Aufstehen {k} {kl} {ort}: Sprung {e.SprungMm:0} mm (Grenze {sprungGrenze:0}, {e.SprungWo}), unter der Flaeche {e.UnterMm:0} mm (Grenze {UnterMm}, {e.UnterWo}), im Gehen {e.GangMm:0} mm (Grenze {gangGrenze:0}, {e.GangWo}), im Stehen {e.StehMm:0} mm (Grenze {stehGrenze:0}, {e.StehWo}), Ziel {e.ZielMm:0} mm (Grenze {ZielMm}, {e.Art}), Rueckweg {e.RueckMm:0} mm (Grenze {rueckGrenze:0}), Bettseite {e.SeiteMm:0} mm (Grenze {UnterMm}, {e.SeiteWo}), hin und zurueck {e.HinMm:0} mm (Grenze {HinMm}, {e.HinWo}), Drehtempo {e.DrehGrad:0} Grad/s (Grenze {DrehGradS}, {e.DrehWo}), Fuss rutscht {e.RutschMm:0} mm (Grenze {RutschMm}, {e.RutschWo}), Becken tritt zurueck {e.ZurueckMm:0} mm (Grenze {ZurueckMm}, {e.ZurueckWo}), Ballen springt {e.BallMm:0} mm (Grenze {_ballGrenze:0}, {e.BallWo})"));
                    }
                    zeilen.Add(Zeile(k, kl, ort, "jetzt", e, r));
                    GD.Print(Druck(k, kl, ort, "jetzt", e, r));
                    if (ort is "boden" or "mitte_vorn")
                    {
                        // j) mit 30 Bildern je s (nur der Ballen-Sprung: die anderen Grenzen gelten je Bild bei 60 Bildern je s)
                        var e30 = Messen(wurzel, aus, imBett, mitte: mitte, bilderJeS: 30);
                        var r30 = e30.BallMm > ballGrenze30;
                        if (r30)
                        {
                            rot.Add(string.Create(CultureInfo.InvariantCulture,
                                $"Aufstehen {k} {kl} {ort} (30 Bilder je s): Ballen springt {e30.BallMm:0} mm (Grenze {ballGrenze30:0}, {e30.BallWo})"));
                        }
                        zeilen.Add(Zeile(k, kl, ort, "jetzt_30", e30, r30));
                        GD.Print(Druck(k, kl, ort, "jetzt_30", e30, r30));
                    }
                    if (!erste) { continue; }
                    if (mitte is not null || ort == "boden")
                    {
                        // Gegenprobe Teil 20: Ablauf wie 8da18a3 (Enddrehung 540 Grad/s ohne Schritt, Anhalten an der Wurzel)
                        Spielfigur.AufstehenV5FuerPruefung.Value = true;
                        Ergebnis g5;
                        try { g5 = Messen(wurzel, aus, imBett, mitte: mitte); }
                        finally { Spielfigur.AufstehenV5FuerPruefung.Value = false; }
                        _v5Rot[(k, ort)] = g5;
                        zeilen.Add(Zeile(k, kl, ort, "gegenprobe_8da18a3", g5, Teil20Rot(g5)));
                        GD.Print(Druck(k, kl, ort, "gegenprobe_8da18a3", g5, Teil20Rot(g5)));
                        if (ort == "mitte_vorn" && _v5Rot.TryGetValue((k, "mitte_seitlich"), out var s5) && _v5Rot.TryGetValue((k, "boden"), out var b5))
                        {
                            var blindDreh = s5.DrehGrad <= DrehGradS && s5.RutschMm <= RutschMm;
                            var blindZur = b5.ZurueckMm <= ZurueckMm && g5.ZurueckMm <= ZurueckMm;
                            if (blindDreh)
                            {
                                rot.Add(string.Create(CultureInfo.InvariantCulture,
                                    $"Gegenprobe Aufstehen {k} mitte_seitlich: Ablauf 8da18a3 nicht rot (Drehtempo {s5.DrehGrad:0} Grad/s, Fuss rutscht {s5.RutschMm:0} mm, Pruefung blind)"));
                            }
                            if (blindZur)
                            {
                                rot.Add(string.Create(CultureInfo.InvariantCulture,
                                    $"Gegenprobe Aufstehen {k} boden/mitte_vorn: Ablauf 8da18a3 nicht rot (Becken tritt zurueck {b5.ZurueckMm:0}/{g5.ZurueckMm:0} mm, Pruefung blind)"));
                            }
                        }
                        // Gegenprobe Teil 20 (aufstehen6): Ablauf wie fa190fa
                        if (ort is "boden" or "mitte_vorn")
                        {
                            // Teil 23: fa190fa hatte noch die alte Sohle (ohne Zugabe und ohne gehobene Zehen); mit der neuen Sohle hob das Bein
                            // den springenden Ballen beim Losgehen in "mitte_vorn" (Mann) unter die Grenze, die Gegenprobe war blind
                            Spielfigur.AufstehenV6FuerPruefung.Value = true;
                            Spielfigur.SohleAltFuerPruefung.Value = true;
                            Ergebnis g6, g630;
                            try
                            {
                                g6 = Messen(wurzel, aus, imBett, mitte: mitte);
                                g630 = Messen(wurzel, aus, imBett, mitte: mitte, bilderJeS: 30);
                            }
                            finally { Spielfigur.AufstehenV6FuerPruefung.Value = false; Spielfigur.SohleAltFuerPruefung.Value = false; }
                            // Teil 21: in "mitte_vorn" faengt j) den Fusssprung bei 60 oder bei 30 Bildern je s (Frau nur bei 30)
                            var springt6 = g6.BallMm > _ballGrenze || g630.BallMm > ballGrenze30;
                            var blind6 = ort == "boden" ? g6.DrehGrad <= DrehGradS && !springt6 : !springt6;
                            if (blind6)
                            {
                                rot.Add(string.Create(CultureInfo.InvariantCulture,
                                    $"Gegenprobe Aufstehen {k} {ort}: Ablauf fa190fa nicht rot (Drehtempo {g6.DrehGrad:0} Grad/s, Ballen springt {g6.BallMm:0} mm, mit 30 Bildern je s {g630.BallMm:0} mm, Pruefung blind)"));
                            }
                            zeilen.Add(Zeile(k, kl, ort, "gegenprobe_fa190fa", g6, !blind6));
                            GD.Print(Druck(k, kl, ort, "gegenprobe_fa190fa", g6, !blind6));
                            zeilen.Add(Zeile(k, kl, ort, "gegenprobe_fa190fa_30", g630, !blind6));
                            GD.Print(Druck(k, kl, ort, "gegenprobe_fa190fa_30", g630, !blind6));
                        }
                        if (mitte is not null) { continue; }
                    }
                    if (vorn)
                    {
                        // Gegenprobe f): Aufsteh-Stelle wie f951b71
                        Spielfigur.AufstehenV4FuerPruefung.Value = true;
                        Ergebnis gv;
                        try { gv = Messen(wurzel, aus, true, vorn: true); }
                        finally { Spielfigur.AufstehenV4FuerPruefung.Value = false; }
                        // rot in irgendeiner Fehlerart (der Fund aufstehen4 zeigt sich als Hin und zurueck, Rueckweg oder Ziel)
                        var blindV = k == "mann" && gv.HinMm <= HinMm && gv.RueckMm <= RueckMm && gv.ZielMm <= ZielMm;
                        if (blindV)
                        {
                            rot.Add(string.Create(CultureInfo.InvariantCulture,
                                $"Gegenprobe Aufstehen {k} {ort}: Aufsteh-Stelle wie f951b71 nicht rot (hin und zurueck {gv.HinMm:0} mm, Pruefung blind)"));
                        }
                        zeilen.Add(Zeile(k, kl, ort, "gegenprobe_f951b71", gv, !blindV));
                        GD.Print(Druck(k, kl, ort, "gegenprobe_f951b71", gv, !blindV));
                        continue;
                    }
                    if (nah)
                    {
                        // Gegenprobe d): aufstehen an den Fuessen wie Teil 18
                        Spielfigur.AufstehenAnFuessenFuerPruefung.Value = true;
                        Ergebnis gf;
                        try { gf = Messen(wurzel, aus, true, nah: true); }
                        finally { Spielfigur.AufstehenAnFuessenFuerPruefung.Value = false; }
                        // die Fehlerart (an den Fuessen aufstehen, dann zurueck) gibt es nur, wenn die Fuesse weiter als die Steh-Stelle
                        // von der Kante stehen (Mann, Fund aufstehen3); bei der Frau stehen sie naeher, dort ist die Gegenprobe nur gemeldet
                        var blindR = gf.RueckMm <= rueckGrenze && k == "mann";
                        if (blindR)
                        {
                            rot.Add(string.Create(CultureInfo.InvariantCulture,
                                $"Gegenprobe Aufstehen {k} {ort}: Aufstehen an den Fuessen (Teil 18) nicht rot (Rueckweg {gf.RueckMm:0} mm, Pruefung blind)"));
                        }
                        zeilen.Add(Zeile(k, kl, ort, "gegenprobe_teil18", gf, !blindR));
                        GD.Print(Druck(k, kl, ort, "gegenprobe_teil18", gf, !blindR));
                        continue;
                    }
                    if (ort == "bett")
                    {
                        // Gegenprobe Enddrehung: am Ende um die Ballen in den Blick des Spiels drehen wie vor dem Fund
                        Spielfigur.AufEndeUmBallenFuerPruefung.Value = true;
                        Ergebnis gb;
                        try { gb = Messen(wurzel, aus, true); }
                        finally { Spielfigur.AufEndeUmBallenFuerPruefung.Value = false; }
                        var blindB = k == "mann" && gb.RueckMm <= RueckMm && gb.HinMm <= HinMm;
                        if (blindB)
                        {
                            rot.Add(string.Create(CultureInfo.InvariantCulture,
                                $"Gegenprobe Aufstehen {k} {ort}: Enddrehung um die Ballen nicht rot (Rueckweg {gb.RueckMm:0} mm, hin und zurueck {gb.HinMm:0} mm, Pruefung blind)"));
                        }
                        zeilen.Add(Zeile(k, kl, ort, "gegenprobe_ende_ballen", gb, !blindB));
                        GD.Print(Druck(k, kl, ort, "gegenprobe_ende_ballen", gb, !blindB));
                    }
                    Spielfigur.AufstehenTeil17FuerPruefung.Value = true;
                    Ergebnis g;
                    try { g = Messen(wurzel, aus, imBett); }
                    finally { Spielfigur.AufstehenTeil17FuerPruefung.Value = false; }
                    var blind = imBett ? g.UnterMm <= UnterMm : g.SprungMm <= SprungMm;
                    if (blind)
                    {
                        rot.Add(string.Create(CultureInfo.InvariantCulture,
                            $"Gegenprobe Aufstehen {k} {ort}: Ablauf Teil 17 nicht rot (Sprung {g.SprungMm:0} mm, unter {g.UnterMm:0} mm, Pruefung blind)"));
                    }
                    zeilen.Add(Zeile(k, kl, ort, "gegenprobe_teil17", g, !blind));
                    GD.Print(Druck(k, kl, ort, "gegenprobe_teil17", g, !blind));
                }
                erste = false;
            }
        }
        return string.Join(",\n", zeilen);
    }

    private static readonly Dictionary<(string, string), Ergebnis> _v5Rot = [];

    private static float _ballGrenze = BallSprungMm;

    private static bool Teil20Rot(Ergebnis e) => e.DrehGrad > DrehGradS || e.RutschMm > RutschMm || e.ZurueckMm > ZurueckMm || e.BallMm > _ballGrenze;

    private static string Zeile(string k, string kl, string ort, string stand, Ergebnis e, bool r) => string.Create(CultureInfo.InvariantCulture,
        $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"ort\":\"{ort}\",\"stand\":\"{stand}\",\"sprung_mm\":{e.SprungMm:0},\"sprung_wo\":\"{e.SprungWo}\",\"unter_mm\":{e.UnterMm:0},\"unter_wo\":\"{e.UnterWo}\",\"gang_mm\":{e.GangMm:0},\"gang_wo\":\"{e.GangWo}\",\"steh_mm\":{e.StehMm:0},\"steh_wo\":\"{e.StehWo}\",\"ziel_mm\":{e.ZielMm:0},\"art\":\"{e.Art}\",\"rueck_mm\":{e.RueckMm:0},\"seite_mm\":{e.SeiteMm:0},\"seite_wo\":\"{e.SeiteWo}\",\"hin_mm\":{e.HinMm:0},\"hin_wo\":\"{e.HinWo}\",\"dreh_grad_s\":{e.DrehGrad:0},\"dreh_wo\":\"{e.DrehWo}\",\"rutsch_mm\":{e.RutschMm:0},\"rutsch_wo\":\"{e.RutschWo}\",\"zurueck_mm\":{e.ZurueckMm:0},\"zurueck_wo\":\"{e.ZurueckWo}\",\"ballen_mm\":{e.BallMm:0},\"ballen_wo\":\"{e.BallWo}\",\"rot\":{(r ? "true" : "false")}}}");

    private static string Druck(string k, string kl, string ort, string stand, Ergebnis e, bool r) => string.Create(CultureInfo.InvariantCulture,
        $"FIGURPRUEFUNG aufstehen {k} {kl} {ort} {stand}: sprung {e.SprungMm:0} mm ({e.SprungWo}) unter {e.UnterMm:0} mm ({e.UnterWo}) gang {e.GangMm:0} mm ({e.GangWo}) stehen {e.StehMm:0} mm ({e.StehWo}) ziel {e.ZielMm:0} mm {e.Art} rueck {e.RueckMm:0} mm seite {e.SeiteMm:0} mm ({e.SeiteWo}) hin {e.HinMm:0} mm ({e.HinWo}) dreh {e.DrehGrad:0} Grad/s ({e.DrehWo}) rutsch {e.RutschMm:0} mm ({e.RutschWo}) zurueck {e.ZurueckMm:0} mm ({e.ZurueckWo}) ballen {e.BallMm:0} mm ({e.BallWo}) {(r ? "ROT" : "ok")}");

    private static bool Unterbein(Skeleton3D sk, FigurHaut h, int v)
    {
        var n = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
        return n.StartsWith("calf", StringComparison.Ordinal) || n.StartsWith("foot", StringComparison.Ordinal) || n.StartsWith("ball", StringComparison.Ordinal);
    }

    private static readonly float[] VergleichGehS = [1.0f, 1.25f, 1.5f, 1.75f];
    private const float VergleichStehS = 1f;
    private static float VergleichDauer => 1f + VergleichGehS.Sum() + (VergleichGehS.Length * VergleichStehS);

    private static bool VergleichGeht(float t)
    {
        var a = 1f;
        foreach (var g in VergleichGehS)
        {
            if (t >= a && t < a + g) { return true; }
            a += g + VergleichStehS;
        }
        return false;
    }

    /// <summary>Ein Ablauf: liegen, dann stehen; misst je Bild (Tiefe jedes zweite Bild, Haut und Kleidung).</summary>
    public static Ergebnis Messen(Node wurzel, PyObjekt aussehen, bool imBett, bool gehen = false, bool nah = false, bool vorn = false, string? mitte = null,
        int bilderJeS = 60)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            var sk = sf.Modell.Skelett;
            var becken = sk.FindBone("pelvis");
            var dt = 1f / bilderJeS;
            var alte = Innenraum.FigurHoehe / Innenraum.Meter;
            var flaeche = imBett ? MatratzeM : 0f;
            var hl = (Ort: new Vector3(0f, flaeche + ((Figur.LiegenRuecken + Figur.LiegenUeber) * alte), mitte is null ? 0.8f : 0f), Blick: 0f, AlteGroesse: alte);
            var (bx1, bz1, bx2, bz2) = mitte is null ? (-BettX, -BettZ, BettX, BettZ) : (-BettX, MitteZ1, BettX, MitteZ2);
            (float, float, float, float)? bett = imBett ? (bx1, bz1, bx2, bz2) : null;
            var steh = mitte == "mitte_seitlich" ? new Vector3(StehX, 0f, MitteSeitZ) : mitte == "mitte_vorn" ? new Vector3(StehX, 0f, MitteVornZ)
                : nah ? new Vector3(NahX, 0f, NahZ) : vorn ? new Vector3(VornX, 0f, VornZ) : new Vector3(StehX, 0f, StehZ);
            // Teil 20: Drehtempo, Rutschen der stehenden Ballen, Zuruecktreten des Beckens nach dem Gang
            var (drehMax, drehWo, rutschMax, rutschWo, zurueck, zurueckWo) = (0f, "-", 0f, "-", 0f, "-");
            float? gierAlt = null;
            var ballK = new[] { sk.FindBone("ball_l"), sk.FindBone("ball_r") };
            var ballAlt = new Vector3?[2];
            var ballBild = new Vector3?[2];
            var ballWegAlt = new[] { float.MaxValue, float.MaxValue };
            var (ballMax, ballWo) = (0f, "-");
            Vector2? gehRicht = null;
            Vector3? wurzelAlt = null;
            float? weitVor = null;
            // f) Becken-Lagen nach dem Aufstehen (waagrecht), am Ende gegen die Lage im letzten Bild gewertet
            var beckenNach = new List<(float T, Vector2 B)>();
            var netze = sf.Modell.Haut.Concat(sf.Modell.Kleidung).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null).ToArray();
            var (sprung, sprungWo, unter, unterWo, gang, gangWo, stehT, stehWo) = (0f, "-", 0f, "-", 0f, "-", 0f, "-");
            Vector3? alt = null;
            var (vergleichMs, auslauf) = (0f, 0f);
            // Teil 19: Rueckweg (Wurzel zum Bett hin nach dem Aufstehen, Kante x = BettX, aussen = +x) und Bettseite
            var (rueck, seite, seiteWo, gestanden) = (0f, 0f, "-", false);
            float? weitestX = null, weitestB = null;
            var rueckGang = 0f;
            float? letzterGang = null;
            var bilder = (int)MathF.Round((gehen ? VergleichDauer : 3f + 9f) / dt);
            for (var i = 0; i < bilder; i++)
            {
                var t = i * dt;
                var liegt = t < 3f && !gehen;
                if (gehen)
                {
                    // Vergleich: gewoehnliches Gehen mit dem Tempo des Gangs zur Steh-Stelle und Anhalten, viermal mit verschiedener Dauer
                    // (anderer Schritt beim Anhalten): je Abschnitt 1,0 / 1,25 / 1,5 / 1,75 s gehen, dann 1 s stehen
                    // loslassen wie im Spiel: Auslauf (FigurGang.Auslauf, wie Haupt.Spiel und FigurUebergangPruefung)
                    if (VergleichGeht(t)) { (vergleichMs, auslauf) = (FigurGang.Naeher(Math.Max(vergleichMs, FigurGang.Anlauf), Spielfigur.AufGangMs, dt), 0f); }
                    else { (vergleichMs, auslauf) = FigurGang.Auslauf(vergleichMs, auslauf, dt, sf.KannStehen); }
                    steh += new Vector3(0f, 0f, vergleichMs * dt);
                    sf.Takt(dt, steh, 0f, 1f, vergleichMs, FigurTun.Gehen);
                }
                else if (liegt) { sf.Takt(dt, steh, 0f, 1f, 0f, FigurTun.Liegen, hl, bett); }
                else { sf.Takt(dt, steh, 0f, 1f, 0f, FigurTun.Stehen); }
                var b = sk.GlobalTransform * sk.GetBoneGlobalPose(becken).Origin;
                var art = sf.Stand.Art;
                var wo = string.Create(CultureInfo.InvariantCulture, $"{t - 3f:0.00} s {art}");
                // erst ab dem zweiten Bild des Aufstehens (der Wechsel ins Liegen am Anfang zaehlt nicht)
                if (!liegt && alt is { } a && (gehen ? t > dt : t > 3f + dt))
                {
                    var d = (b - a).Length() * 1000f;
                    if (d > sprung) { (sprung, sprungWo) = (d, wo); }
                }
                alt = b;
                if (!liegt)
                {
                    // Teil 20: g) Drehtempo im Stehen, h) Rutschen der stehenden Ballen, i) Zuruecktreten des Beckens nach dem Gang
                    var bzA = sf.Knoten.Transform.Basis.Z;
                    var gier = MathF.Atan2(bzA.X, bzA.Z);
                    var nachAuf = gehen ? t > 1f : t > 3.5f;
                    if (gierAlt is { } ga && art is "Idle_Loop" or "gang" or "GroundSit_Exit" && nachAuf)
                    {
                        var gs = Mathf.RadToDeg(Math.Abs(Mathf.Wrap(gier - ga, -Mathf.Pi, Mathf.Pi))) / dt;
                        if (gs > drehMax) { (drehMax, drehWo) = (gs, wo); }
                    }
                    gierAlt = gier;
                    for (var f = 0; f < 2; f++)
                    {
                        var bp = sk.GlobalTransform * sk.GetBoneGlobalPose(ballK[f]).Origin;
                        // j) nur ein STEHENDER Ballen zaehlt (im Bild davor am Boden und im Bild davor hoechstens BallStehMm bewegt): der Schwungfuss
                        // ist schon im gewoehnlichen Gehen schnell (Vergleich bis 258 mm in einem Bild), ein stehender Fuss springt nie
                        // (waagrecht: beim Abheben steigt der Ballen schon, ehe er vorschwingt; Fund aufstehen6 Bett vorn: der Ballen hob sich
                        // am Anker 2 cm und sprang dann 25-29 cm nach vorn)
                        var weg = ballBild[f] is { } bb0 ? (bp - bb0).Length() * 1000f : float.MaxValue;
                        var wegW = ballBild[f] is { } bw0 ? new Vector2(bp.X - bw0.X, bp.Z - bw0.Z).Length() * 1000f : float.MaxValue;
                        if (nachAuf && ballBild[f] is { } bb1 && bb1.Y <= BodenM && ballWegAlt[f] <= BallStehMm && weg > ballMax)
                        {
                            (ballMax, ballWo) = (weg, $"{wo} {(f == 0 ? "ball_l" : "ball_r")}");
                        }
                        ballWegAlt[f] = wegW;
                        ballBild[f] = bp;
                        // Weg von der Stelle, an der der Ballen aufsetzte (nicht die Summe: die Ruhebewegung wiegt ihn um Bruchteile von mm)
                        if (art == "Idle_Loop" && nachAuf && bp.Y <= BodenM && ballAlt[f] is { } bo)
                        {
                            var wegF = new Vector2(bp.X - bo.X, bp.Z - bo.Z).Length() * 1000f;
                            if (wegF > rutschMax) { (rutschMax, rutschWo) = (wegF, $"{wo} {(f == 0 ? "ball_l" : "ball_r")}"); }
                        }
                        else { ballAlt[f] = art == "Idle_Loop" && nachAuf && bp.Y <= BodenM ? bp : null; }
                    }
                    var wp = sf.Knoten.Position;
                    if (art == "gang" && wurzelAlt is { } wa && new Vector2(wp.X - wa.X, wp.Z - wa.Z).Length() > 1e-5f)
                    {
                        gehRicht = new Vector2(wp.X - wa.X, wp.Z - wa.Z).Normalized();
                        weitVor = null;
                    }
                    else if (art != "gang" && gehRicht is { } gr && nachAuf)
                    {
                        var vor = new Vector2(b.X, b.Z).Dot(gr);
                        weitVor = Math.Max(weitVor ?? vor, vor);
                        var zr = (weitVor.Value - vor) * 1000f;
                        if (zr > zurueck) { (zurueck, zurueckWo) = (zr, wo); }
                    }
                    wurzelAlt = wp;
                }
                if (!liegt && !gehen && imBett)
                {
                    // nach dem ersten Stehen (Aufstehen von der Kante): Rueckgang zum Bett hin. Teil 19: im Gehen jeder Schritt zurueck an
                    // der Wurzel, als Summe (das Becken wiegt bei jedem Schritt 4 cm zur Seite, beim Gang laengs der Kante zaehlte das als
                    // Rueckweg), im Stehen der groesste Rueckgang des Beckens (beim Drehen im Stehen um die Ballen schwingt das Becken, die
                    // Wurzel steht still; beim Drehen um das Becken kreist die Wurzel)
                    gestanden |= art is "Idle_Loop" or "gang" && t > 3.5f;
                    if (gestanden)
                    {
                        var wx2 = sf.Knoten.Position.X;
                        // Teil 20 (Szene mitte_vorn: beim Anhalten nach dem Gang laengs der Kante kehrte das Becken aus dem seitlichen Wiegen des
                        // Schritts 3 cm zur Mitte zurueck, je nach Schritt zum Bett hin oder weg): auch im Anhalten danach (AufRestS) zaehlt wie im
                        // Gehen die Wurzel; das Becken erst danach, von seiner Lage am Ende des Anhaltens an
                        if (art == "gang") { letzterGang = t; }
                        var anhalten = letzterGang is { } lg && art != "gang" && t - lg <= Spielfigur.AufRestS;
                        if (letzterGang is { } lg2 && art != "gang" && !anhalten && t - lg2 <= Spielfigur.AufRestS + dt + 1e-4f) { weitestB = null; }
                        if (art == "gang" || anhalten)
                        {
                            if (weitestX is { } vx2 && wx2 < vx2) { rueckGang += (vx2 - wx2) * 1000f; }
                            weitestX = wx2;
                            rueck = Math.Max(rueck, rueckGang);
                        }
                        else
                        {
                            weitestB = Math.Max(weitestB ?? b.X, b.X);
                            rueck = Math.Max(rueck, (weitestB.Value - b.X) * 1000f);
                        }
                        beckenNach.Add((t - 3f, new Vector2(b.X, b.Z)));
                    }
                }
                if (Diag && !liegt)
                {
                    Vector3 W(string n) => sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone(n)).Origin;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"AUFSTEHENDIAG {(imBett ? "bett" : "boden")} {t - 3f:0.000} {art} gier {Mathf.RadToDeg(gierAlt ?? 0f):0.0} becken {b.X:0.000} {b.Y:0.000} {b.Z:0.000} wurzel {sf.Knoten.Position.X:0.000} {sf.Knoten.Position.Z:0.000} knieL {W("calf_l").X:0.000} {W("calf_l").Y:0.000} ballL {W("ball_l").X:0.000} {W("ball_l").Y:0.000} {W("ball_l").Z:0.000} ballR {W("ball_r").X:0.000} {W("ball_r").Y:0.000} {W("ball_r").Z:0.000}"));
                }
                if (liegt || (i % 2) != 0) { continue; }
                var bildTief = 0f;
                foreach (var m in netze)
                {
                    foreach (var h in FigurNetz.HautVon(sk, m, null))
                    {
                        var g = FigurNetz.Gehaeutet(sk, h);
                        foreach (var v in h.Punkte)
                        {
                            var p = sk.GlobalTransform * g[v];
                            // Matratze nur fuer Unterschenkel und Fuesse (der Fund); Gesaess und Rock liegen beim Sitzen auf der Kante wie auf jedem
                            // Stuhl auf der Sitzflaeche (Regel HaltungLage), unter ihr sind sie von aussen nicht zu sehen
                            var bein = Unterbein(sk, h, v);
                            var innen = imBett && bein && p.X > bx1 + 0.01f && p.X < bx2 - 0.01f && p.Z > bz1 + 0.01f && p.Z < bz2 - 0.01f;
                            var u = ((innen ? flaeche : 0f) - p.Y) * 1000f;
                            bildTief = Math.Max(bildTief, u);
                            var klasse = art == "gang" ? 2 : art is "Idle_Loop" or "GroundSit_Exit" ? 1 : 0;
                            // Bettseite: wie weit (waagrecht) die Ecke unter der Matratze-Oberseite in der Bett-Grundflaeche steckt
                            var seiteU = Math.Min(Math.Min(p.X - bx1, bx2 - p.X), Math.Min(p.Z - bz1, bz2 - p.Z)) * 1000f;
                            if (Diag && innen && klasse != 0 && u > 0f) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"SEITEDIAG {t - 3f:0.000} {m.Name} {p.X:0.000} {p.Y:0.000} {p.Z:0.000} tief {u:0} seite {seiteU:0}")); }
                            if (innen && klasse != 0 && u > 0f && seiteU > seite)
                            {
                                (seite, seiteWo) = (seiteU, $"{wo} {m.Name} {sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]])}");
                            }
                            if (u > (klasse == 2 ? gang : klasse == 1 ? stehT : unter))
                            {
                                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                                var wo2 = $"{wo} {m.Name} {bn}";
                                if (klasse == 2) { (gang, gangWo) = (u, wo2); }
                                else if (klasse == 1) { (stehT, stehWo) = (u, wo2); }
                                else { (unter, unterWo) = (u, wo2); }
                            }
                        }
                    }
                }
                if (Diag) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"AUFSTEHENTIEF {(gehen ? "gehen" : imBett ? "bett" : "boden")} {t - 3f:0.000} {art} tief {bildTief:0}")); }
            }
            var w = sf.Knoten.Position;
            var ziel = new Vector2(w.X - steh.X, w.Z - steh.Z).Length() * 1000f;
            var (hin, hinWo, minD) = (0f, "-", float.PositiveInfinity);
            if (beckenNach.Count > 0)
            {
                var ende = beckenNach[^1].B;
                foreach (var (tb, bp) in beckenNach)
                {
                    var d = (bp - ende).Length() * 1000f;
                    minD = Math.Min(minD, d);
                    if (d - minD > hin) { (hin, hinWo) = (d - minD, string.Create(CultureInfo.InvariantCulture, $"{tb:0.00} s")); }
                }
            }
            return new Ergebnis(sprung, sprungWo, unter, unterWo, ziel, sf.Stand.Art, gang, gangWo, stehT, stehWo, rueck, seite, seiteWo, hin, hinWo,
                drehMax, drehWo, rutschMax, rutschWo, zurueck, zurueckWo, ballMax, ballWo);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.QueueFree();
        }
    }
}
