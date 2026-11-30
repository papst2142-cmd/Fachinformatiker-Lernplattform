using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Inhalte;

namespace Lernplattform.Core.Pakete;

/// <summary>
/// Welle A 1.30.0 (Sammelliste 484, Weisung P12-487): eine bisherige Datei der App (inhalte/, mit den Platzhaltern der
/// FISI-Eintraege) mit den Eintraegen des Pakets lernen_si an genau diesen Stellen; ohne Paket bleibt die Datei, wie sie ist
/// (die Leser ueberspringen Platzhalter). Andere Stellen aendert das Paket nie (Pruefung „nur angehaengt“).
/// </summary>
public static class BisherDateien
{
    public static byte[] Fuellen(byte[] datei, string name, FachrichtungsInhalt? paket)
    {
        if (paket is null || !paket.Bisher.TryGetValue(name, out var eintraege) || eintraege.Count == 0)
        {
            return datei;
        }
        var wurzel = JsonNode.Parse(datei) ?? throw new InvalidDataException(name + ".json ist leer");
        var liste = (name == Lerninhalte.FachgespraechDatei ? wurzel["fragen"] : wurzel) as JsonArray
            ?? throw new InvalidDataException(name + ".json enthaelt keine Liste");
        foreach (var (stelle, eintrag) in eintraege)
        {
            if (stelle < liste.Count && liste[stelle] is JsonObject platz && Lerninhalte.IstPlatzhalter(platz))
            {
                liste[stelle] = JsonNode.Parse(eintrag.GetRawText());
            }
        }
        return JsonSerializer.SerializeToUtf8Bytes(wurzel);
    }
}
