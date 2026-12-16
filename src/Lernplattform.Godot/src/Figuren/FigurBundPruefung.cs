// A 1.65.0 (Weisung P12-958 Punkt 1, Kleidung frei mischen): Pruefung am Bund fuer gemischte Kombinationen (Oberteil des einen,
// Unterteil des anderen Outfits). Laeuft im Werkzeug-Lauf --mischungen-pruefen ueber alle Kombinationen und die ganzen Outfits
// (zum Vergleich), in allen Bewegungen des Spiels (je Bewegung Anfang, Viertel, Mitte, Dreiviertel). Zwei Arten:
//  - Luecke am Bund: laengs der Achse Becken (pelvis) bis spine_02 in Schritten von 1 cm je 24 Strahlen quer zur Achse von aussen
//    (40 cm) bis zur Mitte des Querschnitts (die Knochen liegen nahe am Ruecken). Getroffen werden darf jede Haut und Kleidung ausser an Armen und Haenden. Ein Strahl
//    ohne Treffer sieht durch einen Spalt zwischen Saum des Oberteils und Bund des Unterteils in die Figur (die Haut unter dem
//    Stoff ist beim Bau weggeschnitten) = Loch. Rot ab MinLoch Strahlen an einer Stelle der Achse.
//    Gegenprobe (muss rot sein): Alltag je Koerper ohne die Stuecke der Oberteil-Stelle.
//  - Fremder Stoff am Bund: Raster wie FigurOberteilPruefung um das Becken (12 cm darunter bis 25 cm darueber), Stuecke der
//    Unterteil-Stelle als "innen": ein Stueck Unterteil, das ringsum nur an Oberteil grenzt und vor ihm liegt, sticht durch den
//    Saum (Beispiel P12-958: Pulli-Fetzen im Bund). Gegenprobe (muss rot sein): Stueck Unterteil mitten in den Stoff gesetzt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Zeichen = Lernplattform.GodotSpiel.Figuren.FigurOberteilPruefung.Zeichen;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBundPruefung
{
    public const int Strahlen = 24;
    public const float Schritt = 0.01f, Aussen = 0.4f, Unten = -0.12f, Oben = 0.25f;

    /// <summary>Ab so vielen Strahlen ohne Treffer an einer Stelle ist ein Bild rot (ein Strahl kann durch eine Kante fallen).</summary>
    public const int MinLoch = 2;

    public static readonly double[] Anteile = [0.0, 0.25, 0.5, 0.75];

    /// <summary>Arme und Haende zaehlen nicht als Treffer (eine Hand an der Huefte verdeckt keinen Spalt im Bund).</summary>
    private static readonly string[] OhneGruppen = ["hand", "unterarm", "oberarm"];

    private static readonly bool Diag = System.Environment.GetEnvironmentVariable("B2DIAG") == "1";

    public static string Bericht(Node wurzel, AnimationPlayer ap, IEnumerable<(string Koerper, string Kleidung)> liste, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, kl) in liste)
        {
            var m = FigurModell.Bauen(k, kl, "kurz", false, false);
            wurzel.AddChild(m.Wurzel);
            try
            {
                var (bilder, rot, groesst, erste) = Luecke(m, ap, ohneOberteil: false);
                var (gBilder, gRot) = (0, 0);
                if (kl == "alltag")
                {
                    (gBilder, gRot, _, _) = Luecke(m, ap, ohneOberteil: true);
                    if (gRot == 0) { rotListe.Add($"Gegenprobe Luecke am Bund {k} alltag: ohne Oberteil kein rotes Bild (Pruefung blind)"); }
                }
                if (bilder == 0 || rot > 0) { rotListe.Add($"Luecke am Bund {k} {kl}: {rot} von {bilder} Bildern (zuerst {erste}), groesstes Loch {groesst} Strahlen"); }
                var (dBilder, dRot, dGroesst, dErste, gegen) = Durch(m, ap);
                if (dBilder == 0 || dRot > 0) { rotListe.Add($"Fremder Stoff am Bund {k} {kl}: {dRot} von {dBilder} Bildern (zuerst {dErste}), groesstes Stueck {dGroesst} Strahlen"); }
                if (gegen <= 0) { rotListe.Add($"Gegenprobe fremder Stoff am Bund {k} {kl}: Stueck Unterteil im Stoff nicht gefunden (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"luecke_bilder\":{bilder},\"luecke_rot\":{rot},\"luecke_groesst\":{groesst},\"gegenprobe_bilder\":{gBilder},\"gegenprobe_rot\":{gRot},\"fremd_bilder\":{dBilder},\"fremd_rot\":{dRot},\"fremd_groesst\":{dGroesst},\"fremd_gegenprobe\":{gegen}}}"));
                GD.Print($"FIGURPRUEFUNG bund {k} {kl}: luecke rot {rot} von {bilder}{(erste == "" ? "" : $" (zuerst {erste})")} groesstes {groesst}, gegenprobe ohne oberteil rot {gRot} von {gBilder}; fremder stoff rot {dRot} von {dBilder}{(dErste == "" ? "" : $" (zuerst {dErste})")} groesstes {dGroesst}, gegenprobe {gegen}");
            }
            finally
            {
                wurzel.RemoveChild(m.Wurzel);
                m.Wurzel.Free();
            }
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Luecke am Bund: Bilder, rote Bilder, groesstes Loch (Strahlen an einer Stelle), erstes rotes Bild.</summary>
    public static (int Bilder, int Rot, int Groesst, string Erste) Luecke(FigurModell m, AnimationPlayer ap, bool ohneOberteil)
    {
        var sk = m.Skelett;
        var s = 1f / m.Skala;
        var becken = sk.FindBone("pelvis");
        var bauch = sk.FindBone("spine_02");
        if (becken < 0 || bauch < 0) { throw new InvalidOperationException("Bund: Knochen pelvis oder spine_02 fehlt"); }
        var teile = new List<(FigurHaut H, int[] Idx)>();
        foreach (var mi in m.Haut.Concat(m.Kleidung).Where(x => x.Visible && !x.Name.ToString().Contains("Eye", StringComparison.Ordinal)))
        {
            if (ohneOberteil && m.Kleidung.Contains(mi) && m.StelleVon(mi) == "oberteil") { continue; }
            foreach (var h in FigurNetz.HautVon(sk, mi, null))
            {
                var nur = new List<int>();
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var g = FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[(h.Idx[i] * h.St) + FigurNetz.Staerkster(h, h.Idx[i])]]));
                    if (!OhneGruppen.Contains(g)) { nur.AddRange([h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]]); }
                }
                if (nur.Count > 0) { teile.Add((h, [.. nur])); }
            }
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
                var p0 = sk.GetBoneGlobalPose(becken).Origin;
                var achse = sk.GetBoneGlobalPose(bauch).Origin - p0;
                var laenge = achse.Length();
                if (laenge < 1e-6f) { continue; }
                var r = achse / laenge;
                var quer = (MathF.Abs(r.Y) < 0.9f ? Vector3.Forward : Vector3.Right).Cross(r).Normalized();
                // Dreiecke nach ihrer Lage laengs der Achse in Faecher (die Strahlen stehen quer zur Achse: ein Strahl trifft nur
                // Dreiecke, die seine Stelle der Achse ueberdecken)
                var schritt = Schritt * s;
                var zahl = (int)Math.Floor(laenge / schritt) + 1;
                var fach = new List<(Vector3, Vector3, Vector3)>[zahl];
                foreach (var (h, idx) in teile)
                {
                    var g = FigurNetz.Gehaeutet(sk, h);
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var (ta, tb, tc) = (g[idx[i]], g[idx[i + 1]], g[idx[i + 2]]);
                        var la = (ta - p0).Dot(r);
                        var lb = (tb - p0).Dot(r);
                        var lc = (tc - p0).Dot(r);
                        var f0 = (int)Math.Ceiling(Math.Min(la, Math.Min(lb, lc)) / schritt);
                        var f1 = (int)Math.Floor(Math.Max(la, Math.Max(lb, lc)) / schritt);
                        for (var f = Math.Max(0, f0); f <= Math.Min(zahl - 1, f1); f++) { (fach[f] ??= []).Add((ta, tb, tc)); }
                    }
                }
                var loch = 0;
                for (var f = 0; f < zahl; f++)
                {
                    var tris = fach[f] ?? [];
                    // Mitte des Querschnitts (die Knochen liegen nahe am Ruecken): Mitte des Rechtecks um die Schnittpunkte der
                    // Dreieckskanten mit der Ebene quer zur Achse
                    var p = Mitte(p0 + (r * (f * schritt)), r, quer, tris);
                    var hier = 0;
                    for (var j = 0; j < Strahlen; j++)
                    {
                        var u = quer.Rotated(r, MathF.Tau * j / Strahlen);
                        var start = p + (u * Aussen * s);
                        var bis = Aussen * s;
                        var getroffen = false;
                        foreach (var (ta, tb, tc) in tris)
                        {
                            if (Treffer(start, -u, ta, tb, tc) <= bis) { getroffen = true; break; }
                        }
                        if (!getroffen) { hier++; }
                        if (!getroffen && Diag && bilder == 0)
                        {
                            var naechst = tris.Select(x => Treffer(start + (u * s), -u, x.Item1, x.Item2, x.Item3)).DefaultIfEmpty(float.MaxValue).Min();
                            GD.Print(string.Create(CultureInfo.InvariantCulture, $"B2DIAG bund   stelle {f} strahl {j} ({u.X:0.00},{u.Y:0.00},{u.Z:0.00}): naechster Treffer von 1 m weiter aussen bei {naechst / s:0.000} m"));
                        }
                    }
                    loch = Math.Max(loch, hier);
                    if (Diag && bilder == 0) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"B2DIAG bund stelle {f} ({f * Schritt:0.00} m von {laenge / s:0.00}): {hier} ohne Treffer, {tris.Count} Dreiecke")); }
                }
                bilder++;
                if (loch >= MinLoch)
                {
                    rot++;
                    groesst = Math.Max(groesst, loch);
                    if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{bn} {zeit:0.00} s"); }
                }
            }
        }
        sk.ResetBonePoses();
        return (bilder, rot, groesst, erste);
    }

    /// <summary>Fremder Stoff am Bund: Bilder, rote Bilder, groesstes Stueck, erstes rotes Bild, Gegenprobe (Stuecke gefunden).</summary>
    public static (int Bilder, int Rot, int Groesst, string Erste, int Gegen) Durch(FigurModell m, AnimationPlayer ap)
    {
        Zeichen Art(MeshInstance3D mi, string mat) => m.StelleVon(mi) == "unterteil" ? Zeichen.Innen : Zeichen.Stoff;
        int bilder = 0, rot = 0, groesst = 0, gegen = -1;
        var erste = "";
        foreach (var n in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            foreach (var t in new[] { 0.0, a.Length / 2 })
            {
                var r = FigurOberteilPruefung.Raster(m, a, t, knochen: "pelvis", unten: Unten, oben: Oben, art: Art);
                for (var i = 0; i < r.Count; i++)
                {
                    bilder++;
                    var (f, g) = FigurOberteilPruefung.Bewerten(r[i]);
                    if (f > 0)
                    {
                        rot++;
                        groesst = Math.Max(groesst, g);
                        if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{n} {t:0.00} s blick {FigurOberteilPruefung.Winkel[i]:0}"); }
                    }
                    if (gegen < 0 && i == 0 && FigurOberteilPruefung.MitFremd(r[i]) is { } probe) { gegen = FigurOberteilPruefung.Bewerten(probe).Fremd; }
                }
            }
        }
        m.Skelett.ResetBonePoses();
        return (bilder, rot, groesst, erste, gegen);
    }

    private static Vector3 Mitte(Vector3 p, Vector3 r, Vector3 quer, List<(Vector3, Vector3, Vector3)> tris)
    {
        var quer2 = r.Cross(quer);
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
        foreach (var (a, b, c) in tris)
        {
            foreach (var (e, f) in new[] { (a, b), (b, c), (c, a) })
            {
                var de = (e - p).Dot(r);
                var df = (f - p).Dot(r);
                if ((de > 0f) == (df > 0f) || de == df) { continue; }
                var q = e + ((f - e) * (de / (de - df))) - p;
                var (x, y) = (q.Dot(quer), q.Dot(quer2));
                (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
            }
        }
        return x0 > x1 ? p : p + (quer * ((x0 + x1) / 2f)) + (quer2 * ((y0 + y1) / 2f));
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
