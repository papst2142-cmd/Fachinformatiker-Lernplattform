// A 1.64.0 (Weisung P12-927 F-03/04: "zwischen Hosensaum (Frau, Hose aus Jacke mit Hose) und Schuh ein heller Hautstreifen an beiden
// Fuessen. Pruefung Haut-Loch Knoechel ueber alle Bewegungen"): je Kleidung mit langer Hose (LangeHose), jede Bewegung des Spiels am
// Anfang und in der Mitte, je Fuss ein Raster (4 mm) um den Fussknochen von vorn, schraeg und hinten (FigurOberteilPruefung.Raster):
// kein Strahl trifft dort Haut von Unterschenkel oder Fuss (die Hose reicht bis in den Schuh). Gegenprobe: ein Fleck Haut 3 x 3 Strahlen in das Raster gesetzt
// wird gezaehlt.
// A 1.65.0 (Weisung P12-945 Frage 1 = a): Frau Hosenanzug und Frau Jacke tragen einen Strumpf (FigurStrumpf, zaehlt als Stoff);
// Gegenprobe "Strumpf aus": dieselben Bilder mit dem Strumpf als Haut sind rot (sonst Pruefung blind).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using static Lernplattform.GodotSpiel.Figuren.FigurOberteilPruefung;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurKnoechelPruefung
{
    /// <summary>Raster um den Fussknochen (m in Dateieinheiten der Figur): von unten bis oben, halbe Breite.</summary>
    public const float Unten = -0.05f, Oben = 0.16f, Halb = 0.08f;

    /// <summary>Kleidungen mit langer Hose bis zum Schuh (Kleid, Rock: Beine frei, gewollt).</summary>
    /// <summary>Haut nur von Unterschenkel und Fuss (calf, foot, ball), nicht Hand oder Knie beim Hocken.</summary>
    public static readonly string[] BeinKnochen = ["calf", "foot", "ball"];

    public static bool LangeHose(string koerper, string kleidung) => !FigurMischung.MitRock(FigurMischung.Teile(kleidung).Unterteil);

    public static int Haut(Zeichen[,] b) => b.Cast<Zeichen>().Count(z => z == Zeichen.Haut);

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        var gegen = -1;
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k).Where(x => LangeHose(k, x)))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var (bilder, rot, groesst, erste) = (0, 0, 0, "");
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        foreach (var t in new[] { 0.0, a.Length / 2 })
                        {
                            foreach (var fuss in new[] { "foot_l", "foot_r" })
                            {
                                var r = Raster(m, a, t, fuss, Unten, Oben, Halb, BeinKnochen);
                                for (var i = 0; i < r.Count; i++)
                                {
                                    bilder++;
                                    var h = Haut(r[i]);
                                    if (h >= MinZellen)
                                    {
                                        rot++;
                                        groesst = Math.Max(groesst, h);
                                        if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{bn} {t:0.00} s {fuss} blick {Winkel[i]:0}"); }
                                    }
                                    if (gegen < 0 && h == 0)
                                    {
                                        var probe = (Zeichen[,])r[i].Clone();
                                        var (cy, cx) = (probe.GetLength(0) / 2, probe.GetLength(1) / 2);
                                        for (var y = cy - 1; y <= cy + 1; y++) { for (var x = cx - 1; x <= cx + 1; x++) { probe[y, x] = Zeichen.Haut; } }
                                        gegen = Haut(probe);
                                    }
                                }
                            }
                        }
                    }
                    // A 1.65.0 (P12-945 Frage 1 = a): Gegenprobe "Strumpf aus": dieselben Bilder mit dem Strumpf als Haut muessen rot sein
                    var strumpfRot = -1;
                    if (FigurStrumpf.Traegt(k, kl))
                    {
                        strumpfRot = 0;
                        foreach (var bn in FigurTabelle.Bewegungen)
                        {
                            var a = ap.GetAnimation(bn);
                            foreach (var t in new[] { 0.0, a.Length / 2 })
                            {
                                foreach (var fuss in new[] { "foot_l", "foot_r" })
                                {
                                    strumpfRot += Raster(m, a, t, fuss, Unten, Oben, Halb, BeinKnochen, strumpfAlsHaut: true).Count(x => Haut(x) >= MinZellen);
                                }
                            }
                        }
                        if (strumpfRot == 0) { rotListe.Add($"Gegenprobe Strumpf aus {k} {kl}: ohne Strumpf kein Bild rot (Pruefung blind oder Strumpf fehlt im Netz)"); }
                        if (!(m.HautNetz?.Mesh is { } hn && Enumerable.Range(0, hn.GetSurfaceCount()).Any(f => FigurStrumpf.IstStrumpf(hn.SurfaceGetMaterial(f)?.ResourceName ?? ""))))
                        {
                            rotListe.Add($"Strumpf fehlt {k} {kl}: Haut-Netz ohne Teilflaeche Strumpf (FigurStrumpf)");
                        }
                    }
                    if (rot > 0) { rotListe.Add($"Haut am Knoechel {k} {kl}: {rot} von {bilder} Bildern (zuerst {erste}), groesstes {groesst} Strahlen"); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rot},\"groesst\":{groesst}{(strumpfRot < 0 ? "" : $",\"strumpf_aus_rot\":{strumpfRot}")}}}"));
                    GD.Print($"FIGURPRUEFUNG knoechel {k} {kl}: rot {rot} von {bilder} bildern{(erste == "" ? "" : $" (zuerst {erste})")}, groesstes {groesst}{(strumpfRot < 0 ? "" : $", gegenprobe strumpf aus rot {strumpfRot}")}");
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
        }
        if (gegen < MinZellen) { rotListe.Add("Gegenprobe Haut am Knoechel: gesetzter Fleck nicht gefunden (Pruefung blind)"); }
        zeilen.Add($" {{\"gegenprobe\":true,\"haut\":{gegen}}}");
        GD.Print($"FIGURPRUEFUNG knoechel gegenprobe: {gegen}");
        return string.Join(",\n", zeilen);
    }
}
