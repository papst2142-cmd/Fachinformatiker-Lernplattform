// A 1.68.0 Teil 17 (Nico 17.12.2026 22:25 MEZ: beim Liegen sieht man durch den Spalt zwischen Blazer-Saum und Hose hautfarbene Flecken,
// Blick bis zum Hals): Pruefung "Blick unter den Saum". Gemessen wird im Bau (FigurFutterDeckel.Pruefen, dort liegt alles in Ruhe vor):
// je Richtung ein senkrechter Strahl knapp unter dem Saum des Oberteils nach oben, erstes Dreieck (Haut oder Kleidung) hoechstens
// FigurFutterDeckel.Frei entfernt. Hier wird jede Zeile "blick-saum ..." des Bauberichts gelesen: jede Kleidung jedes Koerpers braucht
// eine Zeile, jede muss "ok" sein; die Gegenprobe (ohne Futter-Deckel, Stand bis Teil 16) muss beim Hosenanzug rot sein.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBlickSaumPruefung
{
    public static string Bericht(List<string> rot)
    {
        var text = Godot.FileAccess.GetFileAsString($"res://{FigurTabelle.Ordner}/bau_bericht.txt");
        var zeilen = text.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith("blick-saum ", StringComparison.Ordinal)).ToList();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                if (!zeilen.Any(z => z.StartsWith($"blick-saum {k} {kl}:", StringComparison.Ordinal))) { rot.Add($"Blick unter den Saum {k} {kl}: keine Zeile im Baubericht (Pruefung lief nicht)"); }
            }
        }
        // Gegenprobe: ohne Deckel sieht man beim Hosenanzug unter dem Blazer bis zum Hals (Nico-Fund), sonst ist die Pruefung blind
        if (FigurTabelle.KleidungenVon("frau").Contains("hosenanzug")
            && !zeilen.Any(z => z.StartsWith("blick-saum frau hosenanzug:", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(z, @"gegenprobe rot [1-9]")))
        {
            rot.Add("Gegenprobe Blick unter den Saum frau hosenanzug: ohne Futter-Deckel nicht rot (Pruefung blind)");
        }
        foreach (var z in zeilen.Where(z => !z.EndsWith(" ok", StringComparison.Ordinal))) { rot.Add("Blick unter den Saum " + z["blick-saum ".Length..]); }
        GD.Print($"FIGURPRUEFUNG blick-saum: {zeilen.Count} Zeilen, rot {zeilen.Count(z => !z.EndsWith(" ok", StringComparison.Ordinal))}");
        return string.Join(",\n", zeilen.Select(z => " " + System.Text.Json.JsonSerializer.Serialize(z)));
    }
}
