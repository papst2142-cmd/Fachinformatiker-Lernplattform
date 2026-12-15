// A 1.63.0 (Weisung P12-902 Punkt 1, Nico: „Wenn ich in der Ich-Perspektive bin, muss sich der ganze Charakter drehen“):
// Pruefung der Ich-Sicht mit der echten Spielfigur (Spielfigur.Takt mit ichSicht = true, wie das Spiel): ueber 360 Grad in
// 15-Grad-Schritten, Neigung von ganz oben (-40) bis ganz unten (75 Grad, Grenzen der Engine), im Stehen, Gehen und Joggen,
// darf kein Dreieck von Kopf, Haar, Kapuze oder Kragen der eigenen Figur vor dem Auge im Bild liegen, und die Figur schaut in die
// Blickrichtung. Gegenprobe: der Stand bis A 1.62.0 (Figur dreht nicht mit, Auge an der Stelle der alten Figur) muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurIchPruefung
{
    /// <summary>Halber Blickwinkel waagrecht (Grad): groesstes Blickfeld der Ich-Sicht (110).</summary>
    public const float HalbWinkel = Kamera.IchBlickfeldMax / 2f;

    /// <summary>
    /// Schmalstes Bild, das geprueft wird (Breite durch Hoehe): 4:3 (aeltere Tablets, iPad); die Spiel-App laeuft nur quer
    /// (project.godot sensor_landscape). Senkrecht gilt der Winkel der Engine (Kamera.IchSenkrecht), bei 4:3 am groessten.
    /// </summary>
    public const float SchmalstesBild = 4f / 3f;

    /// <summary>Halber Blickwinkel senkrecht (Grad) beim groessten Blickfeld im schmalsten Bild.</summary>
    public static readonly float HalbSenkrecht = Kamera.IchSenkrecht(Kamera.IchBlickfeldMax, SchmalstesBild) / 2f;

    /// <summary>Naechste Ebene der Ich-Sicht in Metern (Kamera.IchNah in Welt-Einheiten, 0,2 Einheiten je Meter).</summary>
    public const float NahM = Kamera.IchNah / StadtSzene.Meter;

    /// <summary>Neigungen (Grad, negativ = nach oben) von der oberen bis zur unteren Grenze der Engine.</summary>
    public static readonly float[] Neigungen = [-40f, -15f, 10f, 35f, 55f, 75f];

    private static readonly bool Diag = System.Environment.GetEnvironmentVariable("B2DIAG") == "1";

    /// <summary>
    /// Bis zu dieser Neigung (Grad nach unten) darf auch kein Dreieck von Hals oder Kragen im Bild liegen. Steiler nach unten sieht
    /// man (wie im echten Leben) von oben auf Brust und Kragenansatz; Kopf, Haar, Kapuze und Hut bleiben in jeder Neigung verboten.
    /// </summary>
    public const float HalsBis = 35f;

    /// <summary>Dreiecke mit allen Kanten unter dieser Laenge (m) gelten als auf einen Punkt gezogen (unsichtbar).</summary>
    public const float KleinM = 0.002f;

    /// <summary>Ein Ergebnis je Figur und Bewegung.</summary>
    public readonly record struct Ergebnis(int Bilder, int Rot, int MaxDreiecke, float MaxRichtungFehler);

    /// <summary>
    /// Prueft eine Figur (<paramref name="aussehen"/>) in einer Bewegung (Tempo <paramref name="ms"/> m/s, 0 = Stehen).
    /// <paramref name="alt"/> = Gegenprobe: Figur dreht nicht mit, Auge wie bis A 1.62.0 (Engine: 0,10 Figurhoehen vor der Mitte in
    /// Blickrichtung, 0,80 Figurhoehen hoch), Kopf sichtbar.
    /// </summary>
    /// <remarks>A 1.64.0 (P12-913): <paramref name="ruhig"/> = Schalter „Kamera wackelt in der Ich-Sicht beim Laufen“ aus.</remarks>
    public static Ergebnis Pruefen(Node wurzel, PyObjekt aussehen, float ms, bool alt, bool ruhig = false)
    {
        var vorherRuhig = Ichwackeln.Ruhig;
        Ichwackeln.Ruhig = ruhig;
        try
        {
            return PruefenMit(wurzel, aussehen, ms, alt);
        }
        finally
        {
            Ichwackeln.Ruhig = vorherRuhig;
        }
    }

    private static Ergebnis PruefenMit(Node wurzel, PyObjekt aussehen, float ms, bool alt)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        var m = sf.Modell;
        var sk = m.Skelett;
        var kopf = sk.FindBone("Head");
        var teile = new List<(FigurHaut H, MeshInstance3D Mi, string Name)>();
        foreach (var mi in m.Haut.Concat(m.Kleidung).Concat(m.Haar))
        {
            teile.AddRange(FigurNetz.HautVon(sk, mi, null).Select(h => (h, mi, mi.Name.ToString())));
        }
        // Dreiecke mit einer Ecke an Kopf (Knochen Head und darunter: Gesicht, Augen, Haar, Kapuze) oder Hals (neck_*: Hals, Kragen),
        // nach dem staerksten Knochen der Ecke, in allen Netzen (Haut, Kleidung, Haar)
        bool Hals(int b) => sk.GetBoneName(b).ToString().StartsWith("neck", StringComparison.Ordinal);
        bool Kopf(int b)
        {
            for (var x = b; x >= 0; x = sk.GetBoneParent(x)) { if (x == kopf) { return true; } }
            return false;
        }
        int Knochen(FigurHaut h, int v) => h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]];
        // je Dreieck: true = Kopf (immer verboten), false = nur Hals/Kragen (verboten bis zur Neigung HalsBis)
        var dreiecke = teile.Select(t =>
        {
            var d = new List<(int I, bool Kopf)>();
            for (var i = 0; i + 2 < t.H.Idx.Length; i += 3)
            {
                var kn = Enumerable.Range(0, 3).Select(j => Knochen(t.H, t.H.Idx[i + j])).ToArray();
                if (kn.Any(Kopf)) { d.Add((i, true)); }
                else if (kn.Any(Hals)) { d.Add((i, false)); }
            }
            return d.ToArray();
        }).ToArray();
        // Verdecker: alle anderen Dreiecke (nicht Kopf, nicht Hals), nur von vorn gesehen (Godot zeichnet Rueckseiten nicht:
        // aus dem Koerper heraus verdeckt nichts, die Gegenprobe bleibt ehrlich)
        var verdecker = teile.Select((t, ti) =>
        {
            var ausgenommen = dreiecke[ti].Select(x => x.I).ToHashSet();
            return Enumerable.Range(0, t.H.Idx.Length / 3).Select(x => x * 3).Where(x => !ausgenommen.Contains(x)).ToArray();
        }).ToArray();
        var groesse = FigurTabelle.Groesse(m.Koerper);
        var tan = MathF.Tan(HalbWinkel * MathF.PI / 180f);
        var tanS = MathF.Tan(HalbSenkrecht * MathF.PI / 180f);
        int bilder = 0, rot = 0, maxD = 0;
        var maxFehler = 0f;
        var tun = ms > 0f ? FigurTun.Gehen : FigurTun.Stehen;
        for (var g = 0; g < 360; g += 15)
        {
            for (var b = 0; b < 6; b++)
            {
                // Gehen/Joggen: Ort wandert in Blickrichtung (der Fuss-Halt rechnet mit dem echten Weg)
                var r = g * MathF.PI / 180f;
                var vor = new Vector3(MathF.Sin(r), 0f, MathF.Cos(r));
                var ort = vor * (ms * bilder / 10f);
                sf.Takt(0.1f, ort, alt ? 0f : g, 1f, ms, tun, ichSicht: !alt);
                var auge = alt
                    ? ort + new Vector3(0f, IchSicht.AugeAnteil * groesse, 0f) + (vor * IchSicht.AugeVor * groesse)
                    : sf.Auge ?? throw new InvalidOperationException("Ich-Sicht: kein Auge");
                if (!alt)
                {
                    // die Figur schaut in den Blick: Blick der Fuesse (Vorn der Gangdaten) = Blickrichtung
                    maxFehler = Math.Max(maxFehler, MathF.Abs(Mathf.Wrap(sf.Richtung - g, -180f, 180f)));
                }
                if (Diag && g == 0 && b == 0) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"B2DIAG ich skala ms {ms}: kopf global {sk.GetBoneGlobalPose(kopf).Basis.Scale} auge {sf.Auge} knoten {sf.Knoten.GlobalTransform.Origin} kopf {sk.GlobalTransform * sk.GetBoneGlobalPose(kopf).Origin} hals {sk.GlobalTransform * sk.GetBoneGlobalPose(sk.GetBoneParent(kopf)).Origin}")); }
                var welt = teile.Select(t => FigurNetz.Gehaeutet(sk, t.H).Select(p => sk.GlobalTransform * p).ToArray()).ToArray();
                var nahe = new List<(Vector3 A, Vector3 B, Vector3 C)>();
                for (var t = 0; t < teile.Count; t++)
                {
                    if (!teile[t].Mi.Visible) { continue; }
                    var p = welt[t];
                    var idx = teile[t].H.Idx;
                    foreach (var i in verdecker[t])
                    {
                        var (a0, b0, c0) = (p[idx[i]], p[idx[i + 1]], p[idx[i + 2]]);
                        if (a0.DistanceSquaredTo(auge) > 0.36f) { continue; }
                        if ((b0 - a0).Cross(c0 - a0).Dot(auge - a0) >= 0f) { continue; }
                        nahe.Add((a0, b0, c0));
                    }
                }
                foreach (var n in Neigungen)
                {
                    var nr = n * MathF.PI / 180f;
                    var blick = new Vector3(vor.X * MathF.Cos(nr), -MathF.Sin(nr), vor.Z * MathF.Cos(nr));
                    var rechts = blick.Cross(Vector3.Up).Normalized();
                    var hoch = rechts.Cross(blick).Normalized();
                    var im = 0;
                    var diagT = new int[teile.Count];
                    for (var t = 0; t < teile.Count; t++)
                    {
                        // nicht gezeichnete Netze (Haar und Kopfbedeckung in der Ich-Sicht) liegen nicht im Bild
                        if (!teile[t].Mi.Visible) { continue; }
                        var p = welt[t];
                        var idx = teile[t].H.Idx;
                        foreach (var (i, istKopf) in dreiecke[t])
                        {
                            if (!istKopf && n > HalsBis) { continue; }
                            var a = p[idx[i]];
                            var c1 = p[idx[i + 1]];
                            var c2 = p[idx[i + 2]];
                            // auf einen Punkt gezogene Dreiecke (Kopf in der Ich-Sicht) zeichnen nichts: alle Kanten kuerzer als
                            // KleinM (bei 5 cm naechster Ebene hoechstens wenige Bildpunkte, meist hinter der Brust)
                            if (Math.Max(Math.Max(a.DistanceSquaredTo(c1), c1.DistanceSquaredTo(c2)), c2.DistanceSquaredTo(a)) < KleinM * KleinM) { continue; }
                            foreach (var q in new[] { a, c1, c2 })
                            {
                                var d = q - auge;
                                var z = d.Dot(blick);
                                if (z > NahM && MathF.Abs(d.Dot(rechts)) < z * tan && MathF.Abs(d.Dot(hoch)) < z * tanS && !Verdeckt(auge, q, nahe)) { im++; diagT[t]++; break; }
                            }
                        }
                    }
                    bilder++;
                    if (im > 0) { rot++; maxD = Math.Max(maxD, im); }
                    if (Diag && im > 0 && g == 0 && b == 0)
                    {
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"B2DIAG ich {m.Koerper} {m.KleidungName} ms {ms} neigung {n}: {string.Join(" ", Enumerable.Range(0, teile.Count).Where(x => diagT[x] > 0).Select(x => $"{teile[x].Name}:{diagT[x]}"))}"));
                    }
                }
            }
        }
        wurzel.RemoveChild(sf.Knoten);
        sf.Knoten.Free();
        return new Ergebnis(bilder, rot, maxD, maxFehler);
    }

    /// <summary>Liegt zwischen Auge und Punkt ein Verdecker (Strahl trifft vor 99,5 % des Wegs)?</summary>
    private static bool Verdeckt(Vector3 auge, Vector3 q, List<(Vector3 A, Vector3 B, Vector3 C)> nahe)
    {
        var d = q - auge;
        foreach (var (a, b, c) in nahe)
        {
            var e1 = b - a;
            var e2 = c - a;
            var pv = d.Cross(e2);
            var det = e1.Dot(pv);
            if (MathF.Abs(det) < 1e-12f) { continue; }
            var inv = 1f / det;
            var tv = auge - a;
            var u = tv.Dot(pv) * inv;
            if (u < 0f || u > 1f) { continue; }
            var qv = tv.Cross(e1);
            var v = d.Dot(qv) * inv;
            if (v < 0f || u + v > 1f) { continue; }
            var t = e2.Dot(qv) * inv;
            if (t > 1e-4f && t < 0.995f) { return true; }
        }
        return false;
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Figur Stehen, Gehen, Joggen; Gegenprobe je Koerper.</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                foreach (var fr in new[] { "lang", "zopf" })
                {
                    var aus = new PyObjekt { { "koerper", k }, { "kleidung", kl }, { "frisur", fr }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                    foreach (var (art, ms) in new[] { ("stehen", 0f), ("gehen", 0.98f), ("joggen", FigurGang.HoechstMs) })
                    {
                        var e = Pruefen(wurzel, aus, ms, false);
                        if (e.Bilder == 0 || e.Rot > 0 || e.MaxRichtungFehler > 1f)
                        {
                            rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Ich-Sicht {k} {kl} {fr} {art}: {e.Rot} von {e.Bilder} Bildern mit Kopf/Haar/Kapuze/Kragen im Bild (bis {e.MaxDreiecke} Dreiecke), Blick der Figur bis {e.MaxRichtungFehler:0.0} Grad daneben"));
                        }
                        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"frisur\":\"{fr}\",\"bewegung\":\"{art}\",\"bilder\":{e.Bilder},\"rot\":{e.Rot},\"max_dreiecke\":{e.MaxDreiecke},\"blick_fehler_grad\":{e.MaxRichtungFehler:0.0}}}"));
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG ich-sicht {k} {kl} {fr} {art}: bilder {e.Bilder} rot {e.Rot} max {e.MaxDreiecke} dreiecke, blick-fehler {e.MaxRichtungFehler:0.0} grad"));
                    }
                    // A 1.64.0 (P12-913): mit Schalter aus (Auge ruhig) beim Gehen und Joggen ebenso nichts von Kopf, Haar, Kragen im Bild
                    if (fr != "lang") { continue; }
                    foreach (var (art, ms) in new[] { ("gehen", 0.98f), ("joggen", FigurGang.HoechstMs) })
                    {
                        var e = Pruefen(wurzel, aus, ms, false, ruhig: true);
                        if (e.Bilder == 0 || e.Rot > 0 || e.MaxRichtungFehler > 1f)
                        {
                            rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Ich-Sicht ruhig {k} {kl} {fr} {art}: {e.Rot} von {e.Bilder} Bildern mit Kopf/Haar/Kapuze/Kragen im Bild (bis {e.MaxDreiecke} Dreiecke), Blick der Figur bis {e.MaxRichtungFehler:0.0} Grad daneben"));
                        }
                        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"frisur\":\"{fr}\",\"bewegung\":\"{art}\",\"ruhig\":true,\"bilder\":{e.Bilder},\"rot\":{e.Rot},\"max_dreiecke\":{e.MaxDreiecke},\"blick_fehler_grad\":{e.MaxRichtungFehler:0.0}}}"));
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG ich-sicht ruhig {k} {kl} {fr} {art}: bilder {e.Bilder} rot {e.Rot} max {e.MaxDreiecke} dreiecke"));
                    }
                }
            }
            // Gegenprobe: Stand bis A 1.62.0 (Figur dreht nicht mit, Auge der alten Figur) muss rot sein
            var ausG = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "lang" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            var g = Pruefen(wurzel, ausG, 0f, true);
            if (g.Rot == 0) { rotListe.Add($"Gegenprobe Ich-Sicht {k}: Stand bis A 1.62.0 in keinem von {g.Bilder} Bildern rot (Pruefung blind)"); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe_alt\":true,\"bilder\":{g.Bilder},\"rot\":{g.Rot},\"max_dreiecke\":{g.MaxDreiecke}}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG ich-sicht gegenprobe {k}: bilder {g.Bilder} rot {g.Rot} max {g.MaxDreiecke} dreiecke"));
        }
        return string.Join(",\n", zeilen);
    }
}
