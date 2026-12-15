// A 1.65.0 (Weisung P12-937 F2, Nico 15.12.2026 04:58: Kaufhaus "Ansehen" zeigte Frau Bluse mit Rock und Mann Anzug von hinten):
// die Vorschau im Kaufhaus pendelt um die Vorderseite (FigurDreh.Richtung mit vornPendeln). Pruefung mit der echten Spielfigur je
// Koerper und Outfit des Kaufhauses ueber ein ganzes Pendeln (alle 0,1 s): der Blick (vom Kopfknochen zum Auge vor dem Gesicht,
// waagerecht) zeigt hoechstens 45 Grad neben die Kamera der Vorschau (sie steht auf +Z). Gegenprobe: die Drehung rundum (Stand bis
// A 1.64.0) zeigt in derselben Zeit auch den Ruecken (ueber 90 Grad), sonst ist die Pruefung blind.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurVorschauPruefung
{
    /// <summary>Groesster Winkel (Grad) zwischen Blick der Figur und Richtung zur Kamera.</summary>
    public const float HoechstensGrad = 45f;

    /// <summary>Groesster Winkel ueber <paramref name="sekunden"/> Sekunden Vorschau (pendelnd oder rundum).</summary>
    public static float Messen(Node wurzel, PyObjekt aussehen, bool pendeln, float sekunden)
    {
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            var max = 0f;
            const float dt = 0.1f;
            for (var i = 0; i * dt <= sekunden; i++)
            {
                sf.Takt(i == 0 ? 0f : dt, Vector3.Zero, FigurDreh.Richtung(pendeln, i * dt), 1f, 0f, FigurTun.Stehen);
                // Blick des Gesichts = Auge minus Kopfknochen (bis 15.12. Auge minus Fusspunkt: der waagerechte Rest war nur wenige cm und
                // vom Wiegen des Kopfes bestimmt, die Pruefung meldete 84-105 Grad bei richtiger Vorschau)
                var blick = sf.AugeWelt() - sf.KopfWelt();
                var waag = new Vector2(blick.X, blick.Z);
                if (waag.Length() < 1e-4f) { return 180f; }
                var grad = Mathf.RadToDeg(waag.Normalized().AngleTo(new Vector2(0f, 1f)));
                max = Math.Max(max, Math.Abs(grad));
            }
            return max;
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.Free();
        }
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper und Outfit des Kaufhauses.</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var id in Outfits.Modelle(k).Select(m => m.Id))
            {
                var aus = new PyObjekt { { "koerper", k }, { "kleidung", id }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
                var vorn = Messen(wurzel, aus, true, FigurDreh.PendelSekunden);
                var rundum = Messen(wurzel, aus, false, 360f / FigurDreh.GradJeSekunde);
                if (vorn > HoechstensGrad)
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Vorschau Kaufhaus {k} {id}: Blick bis {vorn:0} Grad neben der Kamera (Grenze {HoechstensGrad:0})"));
                }
                if (rundum <= 90f)
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Vorschau {k} {id}: Drehung rundum nur bis {rundum:0} Grad (Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"outfit\":\"{id}\",\"vorn_grad\":{vorn:0.0},\"rundum_grad\":{rundum:0.0}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG vorschau {k} {id}: pendeln bis {vorn:0.0} Grad, rundum bis {rundum:0.0} Grad"));
            }
        }
        return string.Join(",\n", zeilen);
    }
}
