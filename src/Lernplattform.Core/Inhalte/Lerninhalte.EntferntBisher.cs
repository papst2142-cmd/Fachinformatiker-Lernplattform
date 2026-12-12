using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Inhalte;

/// <summary>
/// U525 (Weisung P12-764 Frage 2 = a, P12-819 Punkt 3, Plan U525-11 Schritt 4): alte Aufgaben der bisherigen Inhalte (FISI in
/// inhalte/szenarien_ap2.json, AP1 in inhalte/szenarien_ap1.json), die eine Uebungsaufgabe 2026 ersetzt. inhalte/ bleibt bytegleich;
/// inhalte_csharp/lernen/entfernt_bisher.json nennt je Stelle Datei, Stelle, titel_hash16 und die Kennung der neuen Aufgabe. Der Lader
/// macht aus diesen Stellen Platzhalter "entfernt" mit denselben Regeln wie bei FIAE/FIDP/FIDV (Schritt 5): die Stelle bleibt
/// (Lernstand-Nummern gleich), nie sichtbar, nie angeboten, keine Aufgabenteile. Das Spiel liest weiter <see cref="Bisher"/> ohne
/// diese Marken. Ein Platzhalter "im_paket" (Paket lernen_si fehlt) bleibt, wie er ist; ein anderer Titel an der Stelle ist ein
/// klarer Fehler (nie still).
/// </summary>
public sealed partial class Lerninhalte
{
    /// <summary>Datei in inhalte_csharp/lernen (ohne ".json"); fehlt sie, ist nichts entfernt.</summary>
    public const string EntferntBisherDatei = "entfernt_bisher";

    /// <summary>Ein Eintrag von entfernt_bisher.json.</summary>
    public sealed record EntferntBisherEintrag(string Datei, int Stelle, string TitelHash16, string Kennung);

    /// <summary>Die Eintraege aus entfernt_bisher.json dieser Inhalte (leer ohne Datei).</summary>
    public IReadOnlyList<EntferntBisherEintrag> EntferntBisher { get; private init; } = [];

    /// <summary>Erste 16 Zeichen von SHA-256 des Titels in UTF-8 (wie werkzeuge/u525/einmischen.py).</summary>
    public static string TitelHash16(string titel) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(titel)))[..16];

    /// <summary>Liest entfernt_bisher.json; jeder Aufbaufehler und jede doppelte Stelle ist ein klarer Fehler.</summary>
    public static IReadOnlyList<EntferntBisherEintrag> EntferntBisherLaden(byte[]? inhalt)
    {
        if (inhalt is null)
        {
            return [];
        }
        var wurzel = LadeObjekt(_ => inhalt, EntferntBisherDatei);
        var liste = wurzel["eintraege"] as JsonArray ?? throw new InvalidDataException(EntferntBisherDatei + ".json: Liste \"eintraege\" fehlt");
        var ergebnis = new List<EntferntBisherEintrag>(liste.Count);
        var gesehen = new HashSet<(string, int)>();
        foreach (var knoten in liste)
        {
            var e = knoten as JsonObject ?? throw new InvalidDataException(EntferntBisherDatei + ".json: Eintrag ist kein Objekt");
            string Text(string feld) => e[feld] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>()
                : throw new InvalidDataException(EntferntBisherDatei + ".json: Feld \"" + feld + "\" fehlt");
            var datei = Text("datei");
            if (datei is not ("szenarien_ap2" or "szenarien_ap1"))
            {
                throw new InvalidDataException(EntferntBisherDatei + ".json: Datei " + datei + " (nur szenarien_ap2 oder szenarien_ap1)");
            }
            var stelle = e["stelle"] is JsonValue s && s.GetValueKind() == JsonValueKind.Number && s.TryGetValue<int>(out var st) && st >= 0 ? st
                : throw new InvalidDataException(EntferntBisherDatei + ".json: \"stelle\" muss eine ganze Zahl ab 0 sein");
            if (!gesehen.Add((datei, stelle)))
            {
                throw new InvalidDataException(EntferntBisherDatei + ".json: " + datei + " Stelle " + stelle + " doppelt");
            }
            ergebnis.Add(new(datei, stelle, Text("titel_hash16"), Text("kennung")));
        }
        return ergebnis;
    }

    /// <summary>
    /// Die Liste <paramref name="liste"/> (bisherige Eintraege der Datei <paramref name="datei"/>, Stelle = Index) mit Platzhaltern
    /// "entfernt" an den eingetragenen Stellen; ohne Eintrag dieselbe Liste.
    /// </summary>
    internal static IReadOnlyList<Lerninhalt> EntferntMarkieren(IReadOnlyList<Lerninhalt> liste, string datei,
        IReadOnlyList<EntferntBisherEintrag> eintraege)
    {
        var meine = eintraege.Where(e => e.Datei == datei).ToList();
        if (meine.Count == 0)
        {
            return liste;
        }
        var ergebnis = liste.ToList();
        foreach (var e in meine)
        {
            if (e.Stelle >= ergebnis.Count)
            {
                throw new InvalidDataException(EntferntBisherDatei + ".json: " + datei + " Stelle " + e.Stelle + " gibt es nicht");
            }
            var alt = ergebnis[e.Stelle];
            if (alt.ImPaket || alt.Entfernt)
            {
                continue;
            }
            if (TitelHash16(alt.Titel ?? "") != e.TitelHash16)
            {
                throw new InvalidDataException(EntferntBisherDatei + ".json: " + datei + " Stelle " + e.Stelle + ": anderer Titel ("
                    + e.Kennung + ")");
            }
            var platzhalter = new JsonObject();
            if (alt.Text(Fachrichtungen.Feld) is { } fr)
            {
                platzhalter[Fachrichtungen.Feld] = fr;
            }
            platzhalter["entfernt"] = true;
            ergebnis[e.Stelle] = new Lerninhalt(alt.Art, alt.Nummer, platzhalter) { Zugehoerigkeit = alt.Zugehoerigkeit };
        }
        return ergebnis;
    }
}
