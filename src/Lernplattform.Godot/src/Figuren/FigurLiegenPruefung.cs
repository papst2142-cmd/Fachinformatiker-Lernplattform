// A 1.66.0 Teil 15 (Nico 17.12.2026 21:31 MEZ, Rundum-Video Frau Hosenanzug Sekunde 51: "Wenn der Charakter auf dem Boden liegt,
// liegt er schraeg, nicht ganz gerade. Dadurch glitscht der eine Arm in den Boden"). Pruefung mit der echten Spielfigur
// (Spielfigur.Takt mit FigurTun.Liegen wie im Bett, Liegeflaeche = Matratze der Regel Spielfigur.HaltungLage):
//  a) Kippung um die Laengsachse: Schulterlinie (Oberarme) und Hueftlinie (Oberschenkel) hoechstens KippGrad gegen die Waagrechte;
//  b) nichts unter der Liegeflaeche: keine Ecke von Haut oder Kleidung mehr als UnterMm unter ihr.
// Gegenprobe je Koerper: dieselbe Figur um 18 Grad um ihre Laengsachse gekippt (wie im Video gemessen) muss in a) und b) rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurLiegenPruefung
{
    /// <summary>Grenzen: Kippung (Grad) und Tiefe unter der Liegeflaeche (mm).</summary>
    public const float KippGrad = 4f, UnterMm = 5f, GegenprobeGrad = 18f;

    public readonly record struct Ergebnis(float KippGrad, float UnterMm, string UnterWo);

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
                var e = Messen(wurzel, aus, 0f);
                var r = e.KippGrad > KippGrad || e.UnterMm > UnterMm;
                if (r)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Liegen {k} {kl}: gekippt {e.KippGrad:0.0} Grad (Grenze {KippGrad}), unter der Liegeflaeche {e.UnterMm:0} mm (Grenze {UnterMm}, {e.UnterWo})"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"kipp_grad\":{e.KippGrad:0.0},\"unter_mm\":{e.UnterMm:0},\"wo\":\"{e.UnterWo}\",\"rot\":{(r ? "true" : "false")}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG liegen {k} {kl}: kipp {e.KippGrad:0.0} Grad unter {e.UnterMm:0} mm ({e.UnterWo}) {(r ? "ROT" : "ok")}"));
                if (!erste) { continue; }
                erste = false;
                var g = Messen(wurzel, aus, GegenprobeGrad);
                if (g.KippGrad <= KippGrad || g.UnterMm <= UnterMm)
                {
                    rot.Add(string.Create(CultureInfo.InvariantCulture,
                        $"Gegenprobe Liegen {k}: um {GegenprobeGrad} Grad gekippte Figur nicht rot (Kippung {g.KippGrad:0.0} Grad, unter {g.UnterMm:0} mm, Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"gegenprobe\":true,\"kipp_grad\":{g.KippGrad:0.0},\"unter_mm\":{g.UnterMm:0},\"wo\":\"{g.UnterWo}\"}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG liegen gegenprobe {k}: kipp {g.KippGrad:0.0} Grad unter {g.UnterMm:0} mm ({g.UnterWo})"));
            }
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Figur 1,5 s liegen lassen (Wechsel fertig), dann messen; <paramref name="kippen"/> Grad zusaetzlich um die Laengsachse (Gegenprobe).</summary>
    public static Ergebnis Messen(Node wurzel, PyObjekt aussehen, float kippen)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            const float dt = 1f / 60f;
            var alte = Innenraum.FigurHoehe / Innenraum.Meter;
            var hl = (Ort: new Vector3(0f, 1f, 0f), Blick: 0f, AlteGroesse: alte);
            for (var i = 0; i < 90; i++) { sf.Takt(dt, hl.Ort, 0f, 1f, 0f, FigurTun.Liegen, hl); }
            var sk = sf.Modell.Skelett;
            Vector3 W(string n) => sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone(n)).Origin;
            if (kippen != 0f)
            {
                // um die Laengsachse (Fuesse -> Kopf) durch das Becken kippen
                var achse = (W("Head") - ((W("foot_l") + W("foot_r")) / 2f)).Normalized();
                var drehpunkt = W("pelvis");
                var dreh = new Basis(achse, Mathf.DegToRad(kippen));
                var t = sf.Knoten.Transform;
                sf.Knoten.Transform = new Transform3D(dreh * t.Basis, drehpunkt + (dreh * (t.Origin - drehpunkt)));
            }
            float Kipp(string l, string r)
            {
                var q = W(r) - W(l);
                return Mathf.RadToDeg(MathF.Asin(Math.Min(1f, Math.Abs(q.Y) / Math.Max(1e-6f, q.Length()))));
            }
            var kipp = Math.Max(Kipp("upperarm_l", "upperarm_r"), Kipp("thigh_l", "thigh_r"));
            var flaeche = hl.Ort.Y - ((Figur.LiegenRuecken + Figur.LiegenUeber) * hl.AlteGroesse);
            var (unter, wo) = (0f, "-");
            foreach (var m in sf.Modell.Haut.Concat(sf.Modell.Kleidung).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
            {
                foreach (var h in FigurNetz.HautVon(sk, m, null))
                {
                    var g = FigurNetz.Gehaeutet(sk, h);
                    foreach (var v in h.Punkte)
                    {
                        var p = sk.GlobalTransform * g[v];
                        var u = (flaeche - p.Y) * 1000f;
                        if (u > unter)
                        {
                            var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                            (unter, wo) = (u, $"{m.Name} {bn}");
                        }
                    }
                }
            }
            return new Ergebnis(kipp, unter, wo);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.QueueFree();
        }
    }
}
