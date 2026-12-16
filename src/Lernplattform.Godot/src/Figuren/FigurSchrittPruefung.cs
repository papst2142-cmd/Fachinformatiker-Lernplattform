// A 1.65.0 (Weisung P12-956 T1-T4): Pruefung "kein Schritt-Lappen" ueber alle Kleidungen und alle Bewegungen. Gemessen wird im Bau
// (FigurSchritt.Pruefen, dort liegt der ganze Koerper vor): in Ruhe kreuzt keine Hose die Mitte mehr als FigurSchritt.RuheTief unter dem
// Koerper-Schritt, in Bewegung liegt kein Dreieck, das in Ruhe die Mitte kreuzt, mehr als FigurSchritt.BewegtTief darunter. Die
// Gegenprobe mit den Netzen der Quelle (Stand bis Teil 9) ist je Koerper in mindestens einer Kleidung rot. Hier wird jede Zeile
// "schritt ..." des Bauberichts gelesen: jede Kleidung jedes Koerpers braucht eine Zeile, und jede muss "ok" sein.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSchrittPruefung
{
    public static string Bericht(List<string> rot)
    {
        var text = Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/bau_bericht.txt");
        var zeilen = text.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith("schritt ", StringComparison.Ordinal) && z.Contains(" ruhe ", StringComparison.Ordinal)).ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (!zeilen.Any(z => z.StartsWith($"schritt {k} {kl}:", StringComparison.Ordinal))) { rot.Add($"Schritt {k} {kl}: keine Zeile im Baubericht (Pruefung lief nicht)"); }
            }
            if (!zeilen.Any(z => z.StartsWith($"schritt {k} ", StringComparison.Ordinal) && z.Contains(" mm ROT ok", StringComparison.Ordinal)))
            {
                rot.Add($"Gegenprobe Schritt {k}: mit den Netzen der Quelle in keiner Kleidung rot (Pruefung blind)");
            }
        }
        foreach (var z in zeilen.Where(z => !z.EndsWith(" ok", StringComparison.Ordinal))) { rot.Add("Schritt " + z["schritt ".Length..]); }
        GD.Print($"FIGURPRUEFUNG schritt: {zeilen.Count} Zeilen, rot {zeilen.Count(z => !z.EndsWith(" ok", StringComparison.Ordinal))}");
        return string.Join(",\n", zeilen.Select(z => " " + System.Text.Json.JsonSerializer.Serialize(z)));
    }
}
