// A 1.65.0 (Weisung P12-939 Punkt 3, Nico-Fund 15.12.2026 12:12 MEZ: "Huefte beim Joggen von der Seite zu schmal, hinteres Bein,
// kein Gesaess", alle Hosen): Pruefung "Gesaess und Huefte so voll wie der Koerper" ueber alle Kleidungen und alle Bewegungen.
// Gemessen wird im Bau (FigurGesaess.Pruefen, dort liegt der ganze Koerper vor, im Spiel ist er unter der Hose ausgeschnitten): in
// keiner Bewegung des Spiels sticht der Koerper an Gesaess und Seite der Huefte mehr als FigurGesaess.Ueberstand aus der Hose; die
// Gegenprobe mit den Gewichten der Quelle (Stand bis A 1.64.0) ist je Koerper in mindestens einer Kleidung rot. Hier wird jede Zeile "gesaess ..." des Bauberichts gelesen:
// jede Kleidung jedes Koerpers braucht eine Zeile, und jede muss "ok" sein (wie die Naht-Pruefung).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHueftePruefung
{
    public static string Bericht(List<string> rot)
    {
        var text = Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/bau_bericht.txt");
        var zeilen = text.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith("gesaess ", StringComparison.Ordinal) && z.Contains(" bilder ", StringComparison.Ordinal)).ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (!zeilen.Any(z => z.StartsWith($"gesaess {k} {kl}:", StringComparison.Ordinal))) { rot.Add($"Gesaess {k} {kl}: keine Zeile im Baubericht (Pruefung lief nicht)"); }
            }
            // Gegenprobe (Gewichte der Quelle): je Koerper mindestens eine Kleidung rot, sonst ist die Pruefung blind
            if (!zeilen.Any(z => z.StartsWith($"gesaess {k} ", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(z, @"gegenprobe rot [1-9]")))
            {
                rot.Add($"Gegenprobe Gesaess {k}: mit den Gewichten der Quelle in keiner Kleidung rot (Pruefung blind)");
            }
        }
        foreach (var z in zeilen.Where(z => !z.EndsWith(" ok", StringComparison.Ordinal))) { rot.Add("Gesaess " + z["gesaess ".Length..]); }
        GD.Print($"FIGURPRUEFUNG huefte: {zeilen.Count} Zeilen, rot {zeilen.Count(z => !z.EndsWith(" ok", StringComparison.Ordinal))}");
        return string.Join(",\n", zeilen.Select(z => " " + System.Text.Json.JsonSerializer.Serialize(z)));
    }
}
