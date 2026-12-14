// A 1.64.0 (Weisung P12-918 Punkt 8, Nico 14.12.2026 09:03: "da guckt die dunkelblaue Hose zwischen Hand und Pullover durch";
// Uebergabe A 1.64.0: "zwischen Hand und Buendchen darf kein Hintergrund und keine Hose sichtbar sein"): Pruefung Hand-Luecke ueber
// alle Kleidungen und alle Bewegungen des Spiels (je Bewegung Anfang, Viertel, Mitte, Dreiviertel). Je Arm laengs der Unterarm-Achse
// (Ellbogen 0 bis Handgelenk 1) von 0,3 bis 1,0 in Schritten von 1 cm je 12 Strahlen quer zur Achse von aussen (15 cm) durch die
// Achse bis 15 cm dahinter: jeder Strahl muss den Arm treffen (Haut von Unterarm oder Hand derselben Seite, oder Kleidung an Ober-,
// Unterarm oder Hand derselben Seite). Ein Strahl, der nichts trifft, sieht quer durch den Arm hindurch (dahinter Hintergrund oder
// Hose) = Loch. (Durch die ganze Breite, nicht nur bis zur Achse: die Haut unter dem Aermel ist zur Aermel-Achse gezogen und liegt
// nicht immer rings um die Knochen-Achse.) Ein Bild ist rot ab MinLoch Strahlen an einer Stelle der Achse (ein einzelner Strahl kann durch eine Dreieckskante
// fallen). Gegenprobe (Stand bis A 1.63.0: der Unterarm fiel unter langen Aermeln ganz weg): dieselbe Figur ohne die Haut des
// Unterarms muss bei Alltag (Nicos Stelle, Figurwahl) und je Koerper bei mindestens einer weiteren Kleidung rot sein (Peasant und
// Ranger decken das Handgelenk mit Stulpen und Handschuhen selbst, dort bleibt auch die Gegenprobe gruen).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHandLueckePruefung
{
    /// <summary>Strahlen je Stelle, Abstand der Stellen (m), Anfang der Stellen auf der Achse, Start der Strahlen (m).</summary>
    public const int Strahlen = 12;
    public const float Schritt = 0.01f, Ab = 0.3f, Aussen = 0.15f;

    /// <summary>Ab so vielen Strahlen ohne Treffer an einer Stelle ist ein Bild rot.</summary>
    public const int MinLoch = 2;

    public static readonly double[] Anteile = [0.0, 0.25, 0.5, 0.75];

    private static readonly string[] ArmGruppen = ["oberarm", "unterarm", "hand"];

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        var gegenJe = new Dictionary<string, int>();
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var (bilder, rot, groesst, erste, langerAermel) = Messen(m, ap, ohneUnterarm: false);
                    var (gBilder, gRot, _, _, _) = langerAermel ? Messen(m, ap, ohneUnterarm: true) : (0, 0, 0, "", false);
                    if (gRot > 0 && kl != "alltag") { gegenJe[k] = gegenJe.GetValueOrDefault(k) + 1; }
                    if (kl == "alltag" && gRot == 0) { rotListe.Add($"Gegenprobe Hand-Luecke {k} alltag: ohne Unterarm-Haut kein rotes Bild (Pruefung blind)"); }
                    if (bilder == 0 || rot > 0) { rotListe.Add($"Hand-Luecke {k} {kl}: {rot} von {bilder} Bildern (zuerst {erste}), groesstes Loch {groesst} Strahlen"); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rot},\"groesst\":{groesst},\"langer_aermel\":{(langerAermel ? "true" : "false")},\"gegenprobe_bilder\":{gBilder},\"gegenprobe_rot\":{gRot}}}"));
                    GD.Print($"FIGURPRUEFUNG hand-luecke {k} {kl}: rot {rot} von {bilder} bildern{(erste == "" ? "" : $" (zuerst {erste})")}, groesstes {groesst}, langer aermel {langerAermel}, gegenprobe ohne unterarm rot {gRot} von {gBilder}");
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
        }
        foreach (var k in new[] { "mann", "frau" })
        {
            if (gegenJe.GetValueOrDefault(k) == 0) { rotListe.Add($"Gegenprobe Hand-Luecke {k}: ausser Alltag keine Kleidung ohne Unterarm-Haut rot (Pruefung blind)"); }
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>
    /// Bilder, rote Bilder, groesstes Loch (Strahlen an einer Stelle), erstes rotes Bild, und ob die Kleidung einen langen Aermel hat
    /// (Kleidung am Unterarm reicht in Ruhe ueber die Mitte des Unterarms hinaus).
    /// </summary>
    public static (int Bilder, int Rot, int Groesst, string Erste, bool LangerAermel) Messen(FigurModell m, AnimationPlayer ap, bool ohneUnterarm)
    {
        var sk = m.Skelett;
        var s = 1f / m.Skala;
        var haut = m.Haut.Where(x => x.Visible && !x.Name.ToString().Contains("Eye", StringComparison.Ordinal)).SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
        var stoff = m.Kleidung.Where(x => x.Visible).SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
        string Seite(FigurHaut h, int v, out string gruppe)
        {
            var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
            gruppe = FigurNetz.Gruppe(bn);
            return bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : bn.EndsWith("_r", StringComparison.Ordinal) ? "r" : "";
        }
        // Dreiecke je Seite (Indizes bleiben, Lage je Bild neu)
        var jeSeite = new Dictionary<string, List<(FigurHaut H, int[] Idx)>> { ["l"] = [], ["r"] = [] };
        foreach (var (liste, istHaut) in new[] { (haut, true), (stoff, false) })
        {
            foreach (var h in liste)
            {
                var nur = new Dictionary<string, List<int>> { ["l"] = [], ["r"] = [] };
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var se = Seite(h, h.Idx[i], out var g);
                    if (se == "") { continue; }
                    var passt = istHaut ? g == "hand" || (g == "unterarm" && !ohneUnterarm) : ArmGruppen.Contains(g);
                    if (passt) { nur[se].AddRange([h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]]); }
                }
                foreach (var se in nur.Keys) { if (nur[se].Count > 0) { jeSeite[se].Add((h, [.. nur[se]])); } }
            }
        }
        // langer Aermel: Kleidung am Unterarm reicht in Ruhe ueber die Haelfte der Achse
        sk.ResetBonePoses();
        var langerAermel = false;
        foreach (var h in stoff)
        {
            var g0 = FigurNetz.Gehaeutet(sk, h);
            foreach (var v in h.Punkte)
            {
                var se = Seite(h, v, out var g);
                if (g != "unterarm" || se == "") { continue; }
                var e = sk.GetBoneGlobalPose(sk.FindBone($"lowerarm_{se}")).Origin;
                var d = sk.GetBoneGlobalPose(sk.FindBone($"hand_{se}")).Origin - e;
                if ((g0[v] - e).Dot(d) / d.LengthSquared() > 0.5f) { langerAermel = true; break; }
            }
            if (langerAermel) { break; }
        }
        int bilder = 0, rot = 0, groesst = 0;
        var erste = "";
        foreach (var bn in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var anteil in Anteile)
            {
                var zeit = a.Length * anteil;
                FigurHaltung.Setzen(sk, a, zeit);
                foreach (var se in new[] { "l", "r" })
                {
                    var e = sk.GetBoneGlobalPose(sk.FindBone($"lowerarm_{se}")).Origin;
                    var w = sk.GetBoneGlobalPose(sk.FindBone($"hand_{se}")).Origin;
                    var achse = w - e;
                    var laenge = achse.Length();
                    if (laenge < 1e-6f) { continue; }
                    var r = achse / laenge;
                    var quer = (MathF.Abs(r.Y) < 0.9f ? Vector3.Up : Vector3.Right).Cross(r).Normalized();
                    var tris = new List<(Vector3, Vector3, Vector3)>();
                    foreach (var (h, idx) in jeSeite[se])
                    {
                        var g = FigurNetz.Gehaeutet(sk, h);
                        for (var i = 0; i + 2 < idx.Length; i += 3) { tris.Add((g[idx[i]], g[idx[i + 1]], g[idx[i + 2]])); }
                    }
                    var loch = 0;
                    for (var t = Ab; t <= 1.0001f; t += Schritt * s / laenge)
                    {
                        var p = e + (achse * t);
                        var hier = 0;
                        for (var j = 0; j < Strahlen; j++)
                        {
                            var u = quer.Rotated(r, MathF.Tau * j / Strahlen);
                            var start = p + (u * Aussen * s);
                            var bis = 2f * Aussen * s;
                            var getroffen = false;
                            foreach (var (ta, tb, tc) in tris)
                            {
                                if (Treffer(start, -u, ta, tb, tc) < bis) { getroffen = true; break; }
                            }
                            if (!getroffen) { hier++; }
                        }
                        loch = Math.Max(loch, hier);
                    }
                    bilder++;
                    if (loch >= MinLoch)
                    {
                        rot++;
                        groesst = Math.Max(groesst, loch);
                        if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{bn} {zeit:0.00} s arm {se}"); }
                    }
                }
            }
        }
        sk.ResetBonePoses();
        return (bilder, rot, groesst, erste, langerAermel);
    }

    private static float Treffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return float.MaxValue; }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return float.MaxValue; }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return float.MaxValue; }
        var t = e2.Dot(qv) * inv;
        return t > 1e-6f ? t : float.MaxValue;
    }
}
