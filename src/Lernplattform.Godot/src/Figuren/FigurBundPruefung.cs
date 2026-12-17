// A 1.65.0 (Weisung P12-958 Punkt 1, Kleidung frei mischen): Pruefung am Bund fuer gemischte Kombinationen (Oberteil des einen,
// Unterteil des anderen Outfits). Laeuft im Werkzeug-Lauf --mischungen-pruefen ueber alle Kombinationen und die ganzen mischbaren
// Outfits (zum Vergleich), in allen Bewegungen des Spiels (je Bewegung Anfang und Mitte):
//  - Fremder Stoff am Bund: Raster wie FigurOberteilPruefung um das Becken (12 cm darunter bis 25 cm darueber), von vorn, schraeg
//    und hinten; Stuecke der Unterteil-Stelle als "innen": ein Stueck Unterteil, das ringsum nur an Oberteil grenzt und vor ihm
//    liegt, sticht durch den Saum (Beispiel P12-958: Pulli-Fetzen im Bund; Fund Mischfoto: Bund der Jacke-Hose unter dem Hemd).
//    Gegenprobe (muss rot sein): Stueck Unterteil mitten in den Stoff gesetzt.
//    A 1.65.0 (Weisung P12-965 M3, Frau Bluse + Anzughose: der Bund sticht im Spiel hinten durch die Bluse, die Pruefung war gruen):
//    Ursache: die Pruefung stellte die Figur nur in die rohe Bewegungsdatei (Idle_Loop = Bereitschaftshaltung, Knie gebeugt); im
//    Spiel steht die Figur entspannt (Spielfigur.Entspannt: Beine gerade, Becken gerade, Oberkoerper aufgerichtet), und Gehen,
//    Joggen und Rennen sind nach dem Tempo gemischt. In dieser Haltung kam der Hosenbund vor die Bluse. Darum zusaetzlich die
//    Bilder "spiel ..." in genau der Haltung von Spielfigur.Takt (Stehen, Gehen, Joggen, Rennen).
// Verworfen (Versuch 16.12.2026): "Spalt am Bund" mit Strahlen quer zur Becken-Achse bis zur Mitte des Querschnitts; schon die
// ganzen Outfits waren in 38 bis 86 von 88 Bildern rot (Spalten zwischen Lagen, Achsel, Beine), als Mass nicht brauchbar.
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
    public const float Unten = -0.12f, Oben = 0.25f;

    /// <summary>Bilder je Tempo in der Haltung wie im Spiel (je 0,25 s nach 1 s Einschwingen).</summary>
    public const int SpielBilder = 4;

    public static string Bericht(Node wurzel, AnimationPlayer ap, IEnumerable<(string Koerper, string Kleidung)> liste, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, kl) in liste)
        {
            var m = FigurModell.Bauen(k, kl, "kurz", false, false);
            // A 1.65.0 (P12-965 M3): Spielfigur um das Modell, fuer die Haltung wie im Spiel
            var sf = Spielfigur.UmModell(m);
            wurzel.AddChild(sf.Knoten);
            try
            {
                var (dBilder, dRot, dGroesst, dErste, gegen) = Durch(sf, ap);
                if (dBilder == 0 || dRot > 0) { rotListe.Add($"Fremder Stoff am Bund {k} {kl}: {dRot} von {dBilder} Bildern (zuerst {dErste}), groesstes Stueck {dGroesst} Strahlen"); }
                if (gegen <= 0) { rotListe.Add($"Gegenprobe fremder Stoff am Bund {k} {kl}: Stueck Unterteil im Stoff nicht gefunden (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"fremd_bilder\":{dBilder},\"fremd_rot\":{dRot},\"fremd_groesst\":{dGroesst},\"fremd_gegenprobe\":{gegen}}}"));
                GD.Print($"FIGURPRUEFUNG bund {k} {kl}: fremder stoff rot {dRot} von {dBilder}{(dErste == "" ? "" : $" (zuerst {dErste})")} groesstes {dGroesst}, gegenprobe {gegen}");
            }
            finally
            {
                wurzel.RemoveChild(sf.Knoten);
                sf.Knoten.Free();
            }
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Fremder Stoff am Bund: Bilder, rote Bilder, groesstes Stueck, erstes rotes Bild, Gegenprobe (Stuecke gefunden).</summary>
    public static (int Bilder, int Rot, int Groesst, string Erste, int Gegen) Durch(Spielfigur sf, AnimationPlayer ap)
    {
        var m = sf.Modell;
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
        // A 1.65.0 (P12-965 M3): Haltung wie im Spiel (Spielfigur.Takt): je Tempo 1 s einschwingen, dann 4 Bilder je 0,25 s
        foreach (var (name, ms) in new[] { ("stehen", 0f), ("gehen", sf.GehMs), ("joggen", sf.JoggMs), ("rennen", sf.RennMs) })
        {
            for (var i = 0; i < 10; i++) { sf.Takt(0.1f, Vector3.Zero, 0f, 1f, ms, FigurTun.Stehen); }
            for (var j = 1; j <= SpielBilder; j++)
            {
                sf.Takt(0.25f, Vector3.Zero, 0f, 1f, ms, FigurTun.Stehen);
                var r = FigurOberteilPruefung.Raster(m, null, 0, knochen: "pelvis", unten: Unten, oben: Oben, art: Art);
                for (var i = 0; i < r.Count; i++)
                {
                    bilder++;
                    var (f, g) = FigurOberteilPruefung.Bewerten(r[i]);
                    if (f > 0)
                    {
                        rot++;
                        groesst = Math.Max(groesst, g);
                        if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"spiel {name} {1 + (0.25 * j):0.00} s blick {FigurOberteilPruefung.Winkel[i]:0}"); }
                    }
                }
            }
        }
        m.Skelett.ResetBonePoses();
        return (bilder, rot, groesst, erste, gegen);
    }
}
