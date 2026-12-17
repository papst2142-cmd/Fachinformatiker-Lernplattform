// A 1.68.0 (Haupt Teil 16, Nico 17.12.2026 21:21 MEZ, Probe-Video Frau Hosenanzug Sekunde 29: "die Haende glitschen in die Hose").
// Fehlerart "Hand steckt beim Sitzen in der Kleidung" (FigurHandSitz.Messen): echte Spielfigur, Spielfigur.Takt mit FigurTun.Sitzen auf
// einer Sitzstelle, 2 s sitzen (Wechsel fertig), dann je Hand die groesste Tiefe einer Hand-Ecke unter der Oberflaeche der sichtbaren
// Kleidung (mm). Rot ueber TiefeMm. Zur Information auch der Stand ohne Heben (vorher).
// Gegenprobe je Koerper: dieselbe Figur mit den Haenden GegenprobeTieferMm tiefer als die Spielfigur sie legt: rot.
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
    public const float TiefeMm = 4f, GegenprobeTieferMm = 25f;

    public readonly record struct Ergebnis(float L, float R, string Wo);

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde.</summary>
    public static string Bericht(Node wurzel, List<string> rot)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var erste = true;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", kl }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                var e = Messen(wurzel, aus, 0f, false);
                var v = Messen(wurzel, aus, 0f, true);
                var r = Math.Max(e.L, e.R) > TiefeMm;
                if (r)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Hand im Stoff beim Sitzen {k} {kl}: links {e.L:0} mm, rechts {e.R:0} mm (Grenze {TiefeMm}, {e.Wo})"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"links_mm\":{e.L:0},\"rechts_mm\":{e.R:0},\"wo\":\"{e.Wo}\",\"vorher_links_mm\":{v.L:0},\"vorher_rechts_mm\":{v.R:0},\"rot\":{(r ? "true" : "false")}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG handsitz {k} {kl}: links {e.L:0} rechts {e.R:0} mm ({e.Wo}), vorher {v.L:0}/{v.R:0} mm {(r ? "ROT" : "ok")}"));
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
            }
        }
        return string.Join(",\n", zeilen);
    }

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
            for (var i = 0; i < 120; i++) { sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Sitzen, hl); }
            var sk = sf.Modell.Skelett;
            var t = FigurHandSitz.Messen(sk, sf.Modell.Haut, sf.Modell.Kleidung, sk.GetBoneGlobalPose, Vector3.Zero);
            var mm = sk.GlobalTransform.Basis.Y.Length() * 1000f;
            return new Ergebnis(t.L * mm, t.R * mm, $"links {t.WoL}, rechts {t.WoR}");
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
