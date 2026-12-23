using System.Text.Json;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Inhalt der Probe: echte Aufgaben aus <c>inhalte/spiel/aufgaben.json</c> (Titel, erste Ticket-Zeile, Fachrichtung), so oft
/// wiederholt, bis die verlangte Zahl Karten erreicht ist (jede Wiederholung mit eigener Nummer). Beide Wege bekommen dieselbe Liste.
/// </summary>
internal static class QuestKarten
{
    internal sealed record Karte(string Titel, string Unter, string Marke);

    private static readonly string[] Marken = ["si", "ae", "dpa", "dv"];

    public static IReadOnlyList<Karte> Laden(int anzahl)
    {
        var roh = Quelle.Lesen("inhalte/spiel/aufgaben.json") ?? throw new InvalidOperationException("aufgaben.json fehlt");
        using var doc = JsonDocument.Parse(roh);
        var quellen = new List<(string Titel, string Unter)>();
        foreach (var a in doc.RootElement.EnumerateArray())
        {
            var titel = a.GetProperty("titel").GetString() ?? "";
            var unter = a.TryGetProperty("ticket", out var t) && t.ValueKind == JsonValueKind.Array && t.GetArrayLength() > 0
                ? t[0].GetString() ?? "" : "";
            quellen.Add((titel, unter));
        }
        var karten = new List<Karte>(anzahl);
        for (var i = 0; i < anzahl; i++)
        {
            var (titel, unter) = quellen[i % quellen.Count];
            var runde = i / quellen.Count;
            karten.Add(new Karte(runde == 0 ? titel : titel + " (" + (runde + 1) + ")", unter, Marken[i % Marken.Length]));
        }
        return karten;
    }
}
