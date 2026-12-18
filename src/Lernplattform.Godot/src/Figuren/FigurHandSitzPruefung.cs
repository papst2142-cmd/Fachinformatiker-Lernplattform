// A 1.68.0 (Haupt Teil 16, Nico 17.12.2026 21:21 MEZ, Probe-Video Frau Hosenanzug Sekunde 29: "die Haende glitschen in die Hose").
// Fehlerart "Hand steckt beim Sitzen in der Kleidung" (FigurHandSitz.Messen): echte Spielfigur, Spielfigur.Takt mit FigurTun.Sitzen auf
// einer Sitzstelle, 2 s sitzen (Wechsel fertig), dann je Hand die groesste Tiefe einer Hand-Ecke unter der Oberflaeche der sichtbaren
// Kleidung (mm). Rot ueber TiefeMm. Zur Information auch der Stand ohne Heben (vorher).
// Gegenprobe je Koerper: dieselbe Figur mit den Haenden GegenprobeTieferMm tiefer als die Spielfigur sie legt: rot.
// A 1.68.0 Teil 17 (Fund Pruefbilder 4: nach dem Heben schwebte die linke Hand 1-4 cm ueber dem Stoff): Fehlerart "Hand schwebt": liegt
// keine Hand-Ecke im Stoff, ist der kleinste Abstand einer Hand-Ecke zum Stoff hoechstens SchwebtMm (nur wo Stoff im Umkreis ist);
// Gegenprobe Haende GegenprobeTieferMm hoeher: rot.
// A 1.68.0 Teil 18 (Fund Pruefbilder 4 haende3: kleiner Finger 28 mm seitlich im Rock, Pruefung sagte 0): FigurHandSitz misst zusaetzlich
// gegen die naechste Stoff-Flaeche (alle Neigungen); zum Vergleich steht die Messung von Teil 17 im Bericht (messung_teil17_*). Bleibt eine
// Hand nach dem Heben im Stoff oder schwebt, schwenkt die Spielfigur den Unterarm (Spielfigur.Schwenken); Gegenprobe ohne Schwenken: bei
// mindestens einer Kleidung rot (Bluse/Rock, Kleid).
// A 1.68.0 Teil 20 (Fund Pruefung handsitz, Bluse/Rock links: im Lauf der Sitz-Bewegung kippte die Hand in der Haelfte der Bilder
// 37 mm unter den Rock, gemessen war nur ein Bild): gemessen wird nach 2 s Sitzen ueber eine ganze Sitz-Schleife (jedes zweite Bild), es
// zaehlt das schlechteste Bild (tiefste Hand, groesster Abstand ueber dem Stoff). Gegenprobe ohne Nachpruefung ueber die Schleife
// (FigurHandSitz.OhneSchleifeFuerPruefung): bei mindestens einer Kleidung rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHandSitzPruefung
{
    /// <summary>Grenze (mm) und Gegenprobe (mm tiefer).</summary>
    public const float TiefeMm = 4f, GegenprobeTieferMm = 25f, SchwebtMm = 8f, GegenprobeOhneM = 0.30f;

    public readonly record struct Ergebnis(float L, float R, string Wo, float FreiL = float.NaN, float FreiR = float.NaN, float[]? Finger = null,
        float HaendeMm = float.NaN);

    /// <summary>Teil 19: Finger-Abstaende als Text (links Zeige/Mittel/Ring/klein | rechts ...), mm.</summary>
    private static string FingerText(Ergebnis e) => e.Finger is { } f ? string.Join("/", f.Take(4).Select(Zahl)) + " | " + string.Join("/", f.Skip(4).Select(Zahl)) : "-";

    private static bool Schwebt(Ergebnis e) => e.FreiL > SchwebtMm || e.FreiR > SchwebtMm;

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde.</summary>
    public static string Bericht(Node wurzel, List<string> rot)
    {
        var zeilen = new List<string>();
        var ohneSchwenkenRot = false;
        var ohneSchleifeRot = false;
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var erste = true;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is { Length: > 0 } nurKl && nurKl != kl) { continue; }
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", kl }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                var e = Messen(wurzel, aus, 0f, false);
                var suchMs = Spielfigur.HandSucheMs;
                var v = Messen(wurzel, aus, 0f, true);
                // Gegenprobe Teil 18: ohne Schwenken (Stand Teil 17 plus neue Messung) muss mindestens eine Kleidung rot sein
                FigurHandSitz.OhneSchwenkenFuerPruefung.Value = true;
                Ergebnis os;
                try { os = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneSchwenkenFuerPruefung.Value = false; }
                var osRot = Math.Max(os.L, os.R) > TiefeMm || Schwebt(os);
                ohneSchwenkenRot |= osRot;
                // Gegenprobe Teil 20: ohne Nachpruefung ueber die Sitz-Schleife muss mindestens eine Kleidung rot sein
                FigurHandSitz.OhneSchleifeFuerPruefung.Value = true;
                Ergebnis oz;
                try { oz = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneSchleifeFuerPruefung.Value = false; }
                ohneSchleifeRot |= Math.Max(oz.L, oz.R) > TiefeMm;
                // A 1.68.0 Teil 18: zum Vergleich die Messung von Teil 17 (nur senkrechte Strahlen; sah den kleinen Finger seitlich im Rock nicht)
                FigurHandSitz.OhneNaechsteFuerPruefung.Value = true;
                Ergebnis e17;
                try { e17 = Messen(wurzel, aus, 0f, false); }
                finally { FigurHandSitz.OhneNaechsteFuerPruefung.Value = false; }
                var r = Math.Max(e.L, e.R) > TiefeMm || Schwebt(e);
                if (Math.Max(e.L, e.R) > TiefeMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Hand im Stoff beim Sitzen {k} {kl}: links {e.L:0} mm, rechts {e.R:0} mm (Grenze {TiefeMm}, {e.Wo})"));
                }
                // Hand ohne Stoff: vorher lag Stoff unter/um die Hand, nach dem Anpassen nicht mehr (Hand vom Oberschenkel gerutscht)
                var ohne = (L: float.IsNaN(e.FreiL) && (v.L > 0f || !float.IsNaN(v.FreiL)), R: float.IsNaN(e.FreiR) && (v.R > 0f || !float.IsNaN(v.FreiR)));
                if (ohne.L || ohne.R)
                {
                    r = true;
                    rot.Add($"Hand ohne Stoff darunter beim Sitzen {k} {kl}: {(ohne.L ? "links " : "")}{(ohne.R ? "rechts" : "")} (vorher lag sie auf, {e.Wo})");
                }
                if (Schwebt(e))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Hand schwebt beim Sitzen {k} {kl}: links {e.FreiL:0} mm, rechts {e.FreiR:0} mm ueber dem Stoff (Grenze {SchwebtMm}, {e.Wo})"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"links_mm\":{e.L:0},\"rechts_mm\":{e.R:0},\"frei_links_mm\":{Zahl(e.FreiL)},\"frei_rechts_mm\":{Zahl(e.FreiR)},\"wo\":\"{e.Wo}\",\"vorher_links_mm\":{v.L:0},\"vorher_rechts_mm\":{v.R:0},\"messung_teil17_links_mm\":{e17.L:0},\"messung_teil17_rechts_mm\":{e17.R:0},\"ohne_schwenken_links_mm\":{os.L:0},\"ohne_schwenken_rechts_mm\":{os.R:0},\"ohne_schwenken_frei_links_mm\":{Zahl(os.FreiL)},\"ohne_schwenken_frei_rechts_mm\":{Zahl(os.FreiR)},\"ohne_schleife_links_mm\":{oz.L:0},\"ohne_schleife_rechts_mm\":{oz.R:0},\"suche_ms\":{suchMs:0},\"rot\":{(r ? "true" : "false")}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz {k} {kl}: links {e.L:0} rechts {e.R:0} mm, frei {Zahl(e.FreiL)}/{Zahl(e.FreiR)} mm ({e.Wo}), vorher {v.L:0}/{v.R:0} mm, Messung Teil 17 {e17.L:0}/{e17.R:0} mm, ohne Schwenken {os.L:0}/{os.R:0} mm frei {Zahl(os.FreiL)}/{Zahl(os.FreiR)}, ohne Schleife {oz.L:0}/{oz.R:0} mm, Suche {suchMs:0} ms, finger {FingerText(e)} mm, haende {e.HaendeMm:0} mm {(r ? "ROT" : "ok")}"));
                if (!erste) { continue; }
                erste = false;
                var g = Messen(wurzel, aus, -GegenprobeTieferMm / 1000f, false);
                if (Math.Max(g.L, g.R) <= TiefeMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand im Stoff {k}: Haende {GegenprobeTieferMm} mm tiefer nicht rot ({g.L:0}/{g.R:0} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe\":true,\"links_mm\":{g.L:0},\"rechts_mm\":{g.R:0},\"wo\":\"{g.Wo}\"}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe {k}: {g.L:0}/{g.R:0} mm"));
                var gs = Messen(wurzel, aus, GegenprobeTieferMm / 1000f, false);
                if (!Schwebt(gs))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand schwebt {k}: Haende {GegenprobeTieferMm} mm hoeher nicht rot (frei {Zahl(gs.FreiL)}/{Zahl(gs.FreiR)} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe_schwebt\":true,\"frei_links_mm\":{Zahl(gs.FreiL)},\"frei_rechts_mm\":{Zahl(gs.FreiR)}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe schwebt {k}: frei {Zahl(gs.FreiL)}/{Zahl(gs.FreiR)} mm"));
                // Gegenprobe "ohne Stoff": Haende 30 cm hoeher (Winkel bis 25 Grad) haben nichts mehr in Reichweite unter sich und muessen als
                // "ohne Stoff" zaehlen (sonst haelt die Spielfigur eine weggerutschte Hand fuer fertig, Fund Kleid rechts -25 Grad)
                var go = Messen(wurzel, aus, GegenprobeOhneM, false);
                if (!float.IsNaN(go.FreiL) || !float.IsNaN(go.FreiR))
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Hand ohne Stoff {k}: Haende {GegenprobeOhneM * 100f:0} cm hoeher haben noch Stoff darunter (frei {Zahl(go.FreiL)}/{Zahl(go.FreiR)} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe_ohne_stoff\":true,\"frei_links_mm\":{Zahl(go.FreiL)},\"frei_rechts_mm\":{Zahl(go.FreiR)}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz gegenprobe ohne stoff {k}: frei {Zahl(go.FreiL)}/{Zahl(go.FreiR)} mm"));
            }
        }
        if (!ohneSchleifeRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add("Gegenprobe Hand ohne Nachpruefung ueber die Sitz-Schleife: keine Kleidung rot (Pruefung blind fuer die Hand im Lauf der Sitz-Bewegung)");
        }
        if (!ohneSchwenkenRot && System.Environment.GetEnvironmentVariable("B2HANDSITZKL") is not { Length: > 0 })
        {
            rot.Add("Gegenprobe Hand ohne Schwenken: keine Kleidung rot (Pruefung blind fuer die Hand am Rand des Oberschenkels)");
        }
        return string.Join(",\n", zeilen);
    }

    private static string Zahl(float x) => float.IsNaN(x) ? "null" : x.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Figur 2 s sitzen lassen, dann messen; <paramref name="zusatz"/> (m) Haende zusaetzlich heben (negativ = tiefer, Gegenprobe).</summary>
    public static Ergebnis Messen(Node wurzel, PyObjekt aussehen, float zusatz, bool ohneHeben)
    {
        var (az, ao) = (FigurHandSitz.ZusatzFuerPruefung.Value, FigurHandSitz.AusFuerPruefung.Value);
        FigurHandSitz.ZusatzFuerPruefung.Value = zusatz;
        FigurHandSitz.AusFuerPruefung.Value = ohneHeben;
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            const float dt = 1f / 60f;
            var alte = Innenraum.FigurHoehe / Innenraum.Meter;
            var hl = (Ort: new Vector3(0f, 0.45f, 0f), Blick: 0f, AlteGroesse: alte);
            var sk = sf.Modell.Skelett;
            var diagT = System.Environment.GetEnvironmentVariable("B2HANDDIAG") == "1";
            for (var i = 0; i < 120; i++)
            {
                sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Sitzen, hl);
                if (diagT && i % 6 == 5)
                {
                    var td = FigurHandSitz.Messen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, Vector3.Zero);
                    var mmd = sk.GlobalTransform.Basis.Y.Length() * 1000f;
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"HANDSITZTAKT {i + 1}: links {td.L * mmd:0.0} frei {td.FreiL * mmd:0.0} ({td.WoL}) rechts {td.R * mmd:0.0} frei {td.FreiR * mmd:0.0}"));
                }
            }
            var t = FigurHandSitz.Messen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, Vector3.Zero);
            var mm = sk.GlobalTransform.Basis.Y.Length() * 1000f;
            // Teil 20: eine ganze Sitz-Schleife weiter, jedes zweite Bild; das schlechteste Bild zaehlt (tiefste Hand, groesster Abstand)
            var schleife = (int)MathF.Ceiling(FigurBewegungen.Hole("Sitting_Idle_Loop").Length / dt);
            for (var i = 0; i < schleife; i++)
            {
                sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Sitzen, hl);
                if (i % 2 != 1) { continue; }
                var ti = FigurHandSitz.Messen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, Vector3.Zero);
                static float Mehr(float a, float b) => float.IsNaN(a) ? b : float.IsNaN(b) ? a : Math.Max(a, b);
                t = t with
                {
                    L = Math.Max(t.L, ti.L), R = Math.Max(t.R, ti.R), WoL = ti.L > t.L ? ti.WoL : t.WoL, WoR = ti.R > t.R ? ti.WoR : t.WoR,
                    FreiL = Mehr(t.FreiL, ti.FreiL), FreiR = Mehr(t.FreiR, ti.FreiR),
                };
            }
            var finger = FigurHandSitz.FingerFrei(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose).Select(x => x * mm).ToArray();
            var haende = FigurHandSitz.HaendeAbstand(sk, sk.GetBoneGlobalPose) * mm;
            return new Ergebnis(t.L * mm, t.R * mm, $"links {t.WoL}, rechts {t.WoR}", t.FreiL * mm, t.FreiR * mm, finger, haende);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.QueueFree();
            FigurHandSitz.ZusatzFuerPruefung.Value = az;
            FigurHandSitz.AusFuerPruefung.Value = ao;
        }
    }
}
