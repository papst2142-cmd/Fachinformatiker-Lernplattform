// A 1.68.0 Teil 17 (Fund Pruefbilder 4, a166_teil16/hose_eng_bilder: die enger gemachte Hosenanzug-Hose zeichnete Knie und Wade nach,
// Knick in der Aussenkante 12-14 mm, Quelle 4-5 mm): Pruefung "Knick im Hosen-Umriss". Gemessen wird im Bau (FigurHoseEnger.Knick, Schnitt
// der Dreiecke je 1 cm Hoehe, zweite Differenz der Aussen- und Innenkante bei 3 cm). Hier wird jede Zeile "hose-knick ..." des Bauberichts
// gelesen: jede enger gemachte Kleidung braucht eine Zeile, jede muss "ok" sein (eng hoechstens FigurHoseEnger.KnickGrenzeMm UND die
// Gegenprobe mit der Grenze je Ecke wie bis Teil 16 darueber, sonst ist die Pruefung blind).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHoseKnickPruefung
{
    public static string Bericht(List<string> rot)
    {
        var text = Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/bau_bericht.txt");
        var zeilen = text.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith("hose-knick ", StringComparison.Ordinal)).ToList();
        var noetig = FigurTabelle.Koerper.SelectMany(k => FigurTabelle.KleidungenVon(k.Schluessel)).Where(FigurHoseEnger.Kleidungen.Contains).Distinct().ToList();
        foreach (var kl in noetig)
        {
            if (!zeilen.Any(z => z.StartsWith($"hose-knick {kl}:", StringComparison.Ordinal))) { rot.Add($"Knick im Hosen-Umriss {kl}: keine Zeile im Baubericht (Pruefung lief nicht)"); }
        }
        foreach (var z in zeilen.Where(z => !z.EndsWith(" ok", StringComparison.Ordinal))) { rot.Add("Knick im Hosen-Umriss " + z["hose-knick ".Length..]); }
        GD.Print($"FIGURPRUEFUNG hose-knick: {zeilen.Count} Zeilen, rot {zeilen.Count(z => !z.EndsWith(" ok", StringComparison.Ordinal))}");
        return string.Join(",\n", zeilen.Select(z => " " + System.Text.Json.JsonSerializer.Serialize(z)));
    }
}
