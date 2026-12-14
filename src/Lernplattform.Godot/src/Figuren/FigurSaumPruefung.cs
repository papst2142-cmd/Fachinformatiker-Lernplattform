// A 1.64.0 (Weisung P12-927 Nachtrag, Nico 14.12.2026 13:42: "Hemd unten/Hose unten" kaputt; Fehlerart "gezackter/ausgefranster Saum"
// ueber ALLE Outfits und Teile (Hals, Bund, Aermel, Hosensaum), alle Bewegungen, mit Pruefung und Gegenprobe): je Koerper, jede Kleidung
// (alte Outfits, Alltag und Kleidungswelle), jedes Teil, jede Bewegung des Spiels am Anfang und in der Mitte: an jeder Randschleife
// (FigurSaum) die groesste Zacke (Ecke, deren Biegung gegen die beider Nachbarn zeigt; Hoehe = Abstand zum Mittel der Nachbarn).
//  - Grenze: SaumGrenze (2 mm). Eine sichtbare Saegezahn-Kante der Quelle hat Zacken von mehreren Millimetern; die Haeutung selbst
//    biegt einen geraden Saum nur glatt (weit unter 1 mm von Ecke zu Ecke).
//  - Gegenprobe je Koerper: am ersten Saum Zacken von GegenprobeZacke (6 mm) abwechselnd auf und ab gesetzt: muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSaumPruefung
{
    /// <summary>Groesste erlaubte Zacke eines Saums (m).</summary>
    public const float SaumGrenze = 0.002f;

    /// <summary>Zacke der Gegenprobe (m).</summary>
    public const float GegenprobeZacke = 0.006f;

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            var gegen = -1f;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var sk = m.Skelett;
                    var teile = new List<(string Name, FigurHaut H, List<List<int>> S)>();
                    foreach (var mi in m.Kleidung)
                    {
                        foreach (var h in FigurNetz.HautVon(sk, mi, null))
                        {
                            var (sch, _) = FigurSaum.Schleifen(h.V, h.Idx);
                            if (sch.Count > 0) { teile.Add((mi.Name.ToString(), h, sch)); }
                        }
                    }
                    if (gegen < 0f && teile.Count > 0)
                    {
                        var (_, h0, s0) = teile[0];
                        var lage = s0[0].Select(q => h0.V[q]).ToArray();
                        var n = FigurSaum.Ebene(lage).N;
                        for (var i = 0; i < lage.Length; i++) { lage[i] += n * (i % 2 == 0 ? GegenprobeZacke : -GegenprobeZacke); }
                        gegen = FigurSaum.Zacke(lage);
                    }
                    var (groesst, wo, bilder, rot) = (0f, "", 0, 0);
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        foreach (var t in new[] { 0.0, a.Length / 2 })
                        {
                            FigurHaltung.Setzen(sk, a, t);
                            bilder++;
                            var bildRot = false;
                            foreach (var (name, h, saeume) in teile)
                            {
                                var g = FigurNetz.Gehaeutet(sk, h);
                                foreach (var s in saeume)
                                {
                                    var z = FigurSaum.Zacke([.. s.Select(q => g[q])]);
                                    if (z > SaumGrenze) { bildRot = true; }
                                    if (z > groesst) { (groesst, wo) = (z, string.Create(CultureInfo.InvariantCulture, $"{name} {bn} {t:0.00} s")); }
                                }
                            }
                            if (bildRot) { rot++; }
                        }
                    }
                    var anzahl = teile.Sum(x => x.S.Count);
                    if (rot > 0) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Saum gezackt {k} {kl}: {rot} von {bilder} Bildern, groesste Zacke {groesst * 1000:0.0} mm ({wo}), Grenze {SaumGrenze * 1000:0.0} mm")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"saeume\":{anzahl},\"bilder\":{bilder},\"rot\":{rot},\"zacke_mm\":{groesst * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum {k} {kl}: {anzahl} saeume, rot {rot} von {bilder} bildern, groesste zacke {groesst * 1000:0.0} mm ({wo})"));
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
            if (gegen <= SaumGrenze) { rotListe.Add($"Gegenprobe Saum {k}: gesetzte Zacken nicht gefunden (Pruefung blind)"); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"zacke_mm\":{gegen * 1000:0.0}}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum gegenprobe {k}: zacke {gegen * 1000:0.0} mm"));
        }
        return string.Join(",\n", zeilen);
    }
}
