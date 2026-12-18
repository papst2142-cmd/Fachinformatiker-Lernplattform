// A 1.68.0 Teil 18 (Nico 17.12.2026 22:26 MEZ: "Aufstehen aus dem Liegen schoener: zur Seite, Sitzen, Stehen"; Funde Probe-Video v2:
// im Bett rutschte die Figur im Sitzen 36 cm zur Kante, Schuhe bis 318 mm durch die Matratze; am Boden Sprung 878 mm in einem Bild
// zur Steh-Stelle, Schuhe bis 27 mm im Boden). Pruefung mit der echten Spielfigur (Spielfigur.Takt wie das Spiel, 60 Bilder je s):
// 3 s liegen (im Bett 1,0 x 2,15 m, Matratze 0,45 m hoch, bzw. am Boden), dann 8 s Stehen an der Steh-Stelle neben dem Bett. Gemessen:
//  a) Sprung: das Becken bewegt sich in keinem Bild weiter als SprungMm (Welt) bzw. als beim gewoehnlichen Anhalten plus SprungZugabeMm;
//  b) unter der Flaeche: im Sitzen (am Boden, an der Bettkante) keine Ecke von Haut oder Kleidung mehr als UnterMm unter dem Boden bzw. im
//     Bett Unterschenkel und Fuesse unter der Matratze-Oberseite (Ecken waagrecht innerhalb der Matratze, 1 cm Rand); im Stehen und Gehen nur
//     gemeldet, mit dem Vergleichslauf (gewoehnlich gehen und anhalten): dort liegt die Sohle schon im ganzen Spiel tiefer (eigener Fund);
//  c) Ziel: am Ende steht die Figur an der Steh-Stelle (Wurzel hoechstens ZielMm daneben, Haltung Stehen).
// Gegenprobe je Koerper: der Ablauf von Teil 17 (Spielfigur.AufstehenTeil17FuerPruefung) muss im Bett in b) und am Boden in a) rot sein.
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
    public const float SprungMm = 40f, UnterMm = 5f, ZielMm = 20f;

    /// <summary>Bett (Welt, Meter): Grundflaeche und Hoehe der Matratze-Oberseite; Steh-Stelle wie im Probe-Video v2.</summary>
    public const float BettX = 0.5f, BettZ = 1.075f, MatratzeM = 0.45f, StehX = 0.8f, StehZ = -0.9f;

    /// <summary>Unter = Sitzen (am Boden, an der Bettkante), Steh = Stehen und GroundSit_Exit, Gang = Gehen zur Steh-Stelle.</summary>
    public readonly record struct Ergebnis(float SprungMm, string SprungWo, float UnterMm, string UnterWo, float ZielMm, string Art, float GangMm, string GangWo,
        float StehMm, string StehWo);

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
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aufstehen {k} {kl} vergleich_gehen: gang {vergleich.GangMm:0} mm ({vergleich.GangWo}) stehen {vergleich.StehMm:0} mm ({vergleich.StehWo}) sprung {vergleich.SprungMm:0} mm ({vergleich.SprungWo})"));
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"ort\":\"vergleich_gehen\",\"gang_mm\":{vergleich.GangMm:0},\"gang_wo\":\"{vergleich.GangWo}\",\"steh_mm\":{vergleich.StehMm:0},\"steh_wo\":\"{vergleich.StehWo}\",\"sprung_mm\":{vergleich.SprungMm:0},\"sprung_wo\":\"{vergleich.SprungWo}\"}}"));
                foreach (var imBett in new[] { true, false })
                {
                    var ort = imBett ? "bett" : "boden";
                    var e = Messen(wurzel, aus, imBett);
                    // Stehen und Gehen: nur gemeldet (die Sohle liegt schon beim gewoehnlichen Anhalten tief im Boden, eigener Fund)
                    var r = e.SprungMm > sprungGrenze || e.UnterMm > UnterMm || e.ZielMm > ZielMm || e.Art != "Idle_Loop";
                    if (r)
                    {
                        rot.Add(string.Create(CultureInfo.InvariantCulture,
                            $"Aufstehen {k} {kl} {ort}: Sprung {e.SprungMm:0} mm (Grenze {sprungGrenze:0}, {e.SprungWo}), unter der Flaeche {e.UnterMm:0} mm (Grenze {UnterMm}, {e.UnterWo}), im Gehen {e.GangMm:0} mm (Grenze {gangGrenze:0}, {e.GangWo}), im Stehen {e.StehMm:0} mm (Grenze {stehGrenze:0}, {e.StehWo}), Ziel {e.ZielMm:0} mm (Grenze {ZielMm}, {e.Art})"));
                    }
                    zeilen.Add(Zeile(k, kl, ort, "jetzt", e, r));
                    GD.Print(Druck(k, kl, ort, "jetzt", e, r));
                    if (!erste) { continue; }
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

    private static string Zeile(string k, string kl, string ort, string stand, Ergebnis e, bool r) => string.Create(CultureInfo.InvariantCulture,
        $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"ort\":\"{ort}\",\"stand\":\"{stand}\",\"sprung_mm\":{e.SprungMm:0},\"sprung_wo\":\"{e.SprungWo}\",\"unter_mm\":{e.UnterMm:0},\"unter_wo\":\"{e.UnterWo}\",\"gang_mm\":{e.GangMm:0},\"gang_wo\":\"{e.GangWo}\",\"steh_mm\":{e.StehMm:0},\"steh_wo\":\"{e.StehWo}\",\"ziel_mm\":{e.ZielMm:0},\"art\":\"{e.Art}\",\"rot\":{(r ? "true" : "false")}}}");

    private static string Druck(string k, string kl, string ort, string stand, Ergebnis e, bool r) => string.Create(CultureInfo.InvariantCulture,
        $"FIGURPRUEFUNG aufstehen {k} {kl} {ort} {stand}: sprung {e.SprungMm:0} mm ({e.SprungWo}) unter {e.UnterMm:0} mm ({e.UnterWo}) gang {e.GangMm:0} mm ({e.GangWo}) stehen {e.StehMm:0} mm ({e.StehWo}) ziel {e.ZielMm:0} mm {e.Art} {(r ? "ROT" : "ok")}");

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
    public static Ergebnis Messen(Node wurzel, PyObjekt aussehen, bool imBett, bool gehen = false)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            const float dt = 1f / 60f;
            var alte = Innenraum.FigurHoehe / Innenraum.Meter;
            var flaeche = imBett ? MatratzeM : 0f;
            var hl = (Ort: new Vector3(0f, flaeche + ((Figur.LiegenRuecken + Figur.LiegenUeber) * alte), 0.8f), Blick: 0f, AlteGroesse: alte);
            (float, float, float, float)? bett = imBett ? (-BettX, -BettZ, BettX, BettZ) : null;
            var steh = new Vector3(StehX, 0f, StehZ);
            var sk = sf.Modell.Skelett;
            var becken = sk.FindBone("pelvis");
            var netze = sf.Modell.Haut.Concat(sf.Modell.Kleidung).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null).ToArray();
            var (sprung, sprungWo, unter, unterWo, gang, gangWo, stehT, stehWo) = (0f, "-", 0f, "-", 0f, "-", 0f, "-");
            Vector3? alt = null;
            var (vergleichMs, auslauf) = (0f, 0f);
            var bilder = (int)MathF.Round((gehen ? VergleichDauer : 3f + 8f) / dt);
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
                if (Diag && !liegt)
                {
                    Vector3 W(string n) => sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone(n)).Origin;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"AUFSTEHENDIAG {(imBett ? "bett" : "boden")} {t - 3f:0.000} {art} becken {b.X:0.000} {b.Y:0.000} {b.Z:0.000} wurzel {sf.Knoten.Position.X:0.000} {sf.Knoten.Position.Z:0.000} knieL {W("calf_l").X:0.000} {W("calf_l").Y:0.000} ballL {W("ball_l").X:0.000} {W("ball_l").Y:0.000} {W("ball_l").Z:0.000}"));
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
                            var innen = imBett && bein && Math.Abs(p.X) < BettX - 0.01f && Math.Abs(p.Z) < BettZ - 0.01f;
                            var u = ((innen ? flaeche : 0f) - p.Y) * 1000f;
                            bildTief = Math.Max(bildTief, u);
                            var klasse = art == "gang" ? 2 : art is "Idle_Loop" or "GroundSit_Exit" ? 1 : 0;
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
            return new Ergebnis(sprung, sprungWo, unter, unterWo, ziel, sf.Stand.Art, gang, gangWo, stehT, stehWo);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.QueueFree();
        }
    }
}
