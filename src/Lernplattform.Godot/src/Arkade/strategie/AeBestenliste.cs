using System.Text.Json;
using FileAccess = Godot.FileAccess;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Bestzeiten nach Weisung ARK-39 (Nico 25.12.2026): nur lokal; die Liste startet mit 10 erfundenen Namen, Platz 1 = 1,25 x berechneter
/// Bestwert B, Platz 10 = 4 x B, gleichmaessig gestaffelt; eigene Zeiten reihen sich ein. B kommt aus der Durchlauf-Probe (Skript-Spieler).
/// Uebergang: sobald der gemeinsame Teil der Arkade-Grundlage (plant Neustart) da ist, zieht das Spiel dorthin um; die Datei bleibt lesbar.
/// </summary>
public sealed class AeBestenliste
{
    public static readonly string[] Namen = ["Mira Holt", "Ansgar Velt", "Juna Brack", "Til Somer", "Ilka Ferne", "Ben Arndt", "Rosa Klee", "Okko Lindt", "Fenja Pohl", "Hagen Ruth"];

    public sealed record Eintrag(string Wer, double Sekunden, bool Erfunden);

    public List<Eintrag> Liste { get; set; } = [];

    public static AeBestenliste Neu(double bestwert)
    {
        var l = new AeBestenliste();
        for (var i = 0; i < 10; i++)
        {
            l.Liste.Add(new(Namen[i], Math.Round(bestwert * (1.25 + (i * (4 - 1.25) / 9))), true));
        }
        return l;
    }

    /// <summary>Traegt eine Zeit ein und gibt den Platz (1 = bester) zurueck.</summary>
    public int Eintragen(string wer, double sekunden)
    {
        Liste.Add(new(wer, Math.Round(sekunden, 1), false));
        Liste = [.. Liste.OrderBy(e => e.Sekunden)];
        return Liste.FindIndex(e => !e.Erfunden && e.Sekunden == Math.Round(sekunden, 1) && e.Wer == wer) + 1;
    }

    public double? Bestzeit => Liste.Where(e => !e.Erfunden).Select(e => (double?)e.Sekunden).Min();

    public static string Uhr(double s) => s >= 3600 ? $"{(int)(s / 3600)}:{(int)(s % 3600 / 60):00}:{(int)(s % 60):00}" : $"{(int)(s / 60)}:{(int)(s % 60):00}";

    public static AeBestenliste Laden(string pfad, double bestwert)
    {
        if (FileAccess.FileExists(pfad))
        {
            var t = FileAccess.GetFileAsString(pfad);
            if (JsonSerializer.Deserialize<AeBestenliste>(t) is { Liste.Count: >= 10 } l)
            {
                return l;
            }
        }
        return Neu(bestwert);
    }

    public void Speichern(string pfad)
    {
        using var f = FileAccess.Open(pfad, FileAccess.ModeFlags.Write);
        f?.StoreString(JsonSerializer.Serialize(this));
    }
}
