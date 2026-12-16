using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Inhalte;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.18.0 (L0, Weisung P12-424 Nico 1b): Stand von inhalte_csharp/lernen VOR dem Loeschen, bytegleich wieder
/// zusammengesetzt aus der heutigen Datei und den geloeschten Textstuecken (Testdaten/l0_vorher.json, erzeugt von
/// <c>werkzeuge/inhalte/loeschliste.py vorher</c>). Die Tests der Wellen davor („nur angehaengt“, alte und neue Fassung,
/// Gegenproben ohne Ausschluss) rechnen weiter auf diesem Stand; <see cref="L0LoeschlisteTests"/> prueft, dass die heutige
/// Datei genau der alte Stand ohne die Eintraege der Loeschliste ist.
/// </summary>
internal static class L0Vorher
{
    private static readonly string Lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");

    private static readonly Lazy<JsonNode> Daten = new(() =>
        JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "l0_vorher.json")))!);

    /// <summary>Die drei Dateien, aus denen L0 geloescht hat.</summary>
    public static IEnumerable<string> Dateien => Daten.Value["dateien"]!.AsObject().Select(p => p.Key);

    /// <summary>Datei (ohne .json) wie vor L0, bytegleich (SHA-256 geprueft); andere Dateien wie heute.</summary>
    public static byte[] Datei(string name)
    {
        // A 1.20.0: pruefungssaetze.json traegt seit Format 6 neue Fassungen; der Stand nach L0 liegt bytegleich eingefroren
        // in tests/Lerninhalte/echt/pruefungssaetze_format5.json (EchtTestDatei.NachL0, Test EchtSchreibtischTests)
        var heute = name == "pruefungssaetze" ? EchtTestDatei.NachL0 : NachL0(name);
        if (Daten.Value["dateien"]![name] is not JsonObject teil)
        {
            return heute;
        }
        var nachher = (string)teil["sha256_nachher"]!;
        if (Sha(heute) != nachher)
        {
            throw new InvalidOperationException(name + ".json: heutige Datei ist nicht der Stand nach L0 (neue Eintraege seitdem?)");
        }
        var puffer = new List<byte>(heute);
        foreach (var stueck in teil["stuecke"]!.AsArray())
        {
            puffer.InsertRange((int)stueck!["byte"]!, Encoding.UTF8.GetBytes((string)stueck["text"]!));
        }
        var vorher = puffer.ToArray();
        if (Sha(vorher) != (string)teil["sha256_vorher"]!)
        {
            throw new InvalidOperationException(name + ".json: Stand vor L0 nicht bytegleich");
        }
        return vorher;
    }

    /// <summary>
    /// A 1.24.0 (Weisung P12-477): Zahl der Eintraege bis A 1.22.1 (nach L0). Seitdem haengen neue Eintraege an (FIDP
    /// Pruefungsaufgaben); der alte Stand ist der Anfang der heutigen Datei bis zum Ende dieses Eintrags.
    /// </summary>
    private static readonly Dictionary<string, int> AnzahlVorP477 = new(StringComparer.Ordinal)
    {
        ["karteikarten"] = 5519,
        ["quizfragen"] = 7921,
        ["szenarien_ap2"] = 990,
    };

    /// <summary>
    /// A 1.24.0: Lesefunktion fuer <see cref="Lerninhalte.MitLernen"/>: der heutige Ordner ohne die seit A 1.24.0 angehaengten
    /// Eintraege (Stand A 1.22.1). Die Zaehltests der Wellen davor rechnen darauf.
    /// </summary>
    public static Func<string, byte[]?> OrdnerVorP477()
    {
        var heute = U525Vorher.Lesen;   // U525: alle Vor-Staende liegen auch vor dem Einmischen
        return name => AnzahlVorP477.ContainsKey(name) ? NachL0(name) : heute(name);
    }

    /// <summary>
    /// A 1.25.0 (Weisung P12-477): Zahl der Eintraege bis A 1.24.0 (mit den FIDP-Pruefungsaufgaben). Seitdem haengen die
    /// FIDV-Pruefungsaufgaben an; der Zaehltest FIDP rechnet auf diesem Stand.
    /// </summary>
    private static readonly Dictionary<string, int> AnzahlVorFidv = new(StringComparer.Ordinal)
    {
        ["karteikarten"] = 5579,
        ["quizfragen"] = 8001,
        ["szenarien_ap2"] = 1010,
    };

    /// <summary>A 1.25.0: Lesefunktion wie <see cref="OrdnerVorP477"/>, aber Stand A 1.24.0 (ohne die FIDV-Pruefungsaufgaben).</summary>
    public static Func<string, byte[]?> OrdnerVorFidv()
    {
        var heute = U525Vorher.Lesen;   // U525: alle Vor-Staende liegen auch vor dem Einmischen
        return name => AnzahlVorFidv.TryGetValue(name, out var anzahl)
            ? Anfang(U525Vorher.Lesen(name)!, anzahl) : heute(name);
    }

    /// <summary>
    /// A 1.26.0 (Weisung P12-479): Zahl der Eintraege bis A 1.25.0 (mit den FIDP- und FIDV-Pruefungsaufgaben). Seitdem haengen
    /// die FIAE-Pruefungsaufgaben an; der Zaehltest FIDV rechnet auf diesem Stand.
    /// </summary>
    private static readonly Dictionary<string, int> AnzahlVorFiae = new(StringComparer.Ordinal)
    {
        ["karteikarten"] = 5639,
        ["quizfragen"] = 8081,
        ["szenarien_ap2"] = 1030,
    };

    /// <summary>A 1.26.0: Lesefunktion wie <see cref="OrdnerVorFidv"/>, aber Stand A 1.25.0 (ohne die FIAE-Pruefungsaufgaben).</summary>
    public static Func<string, byte[]?> OrdnerVorFiae()
    {
        var heute = U525Vorher.Lesen;   // U525: alle Vor-Staende liegen auch vor dem Einmischen
        return name => AnzahlVorFiae.TryGetValue(name, out var anzahl)
            ? Anfang(U525Vorher.Lesen(name)!, anzahl) : heute(name);
    }

    /// <summary>Datei nach L0, bytegleich: der heutige Anfang bis zum Ende des letzten Eintrags von damals, dann wieder "\n]\n" (Pruefsumme unten).</summary>
    private static byte[] NachL0(string name)
    {
        var heute = U525Vorher.Lesen(name)!;
        return AnzahlVorP477.TryGetValue(name, out var anzahl) ? Anfang(heute, anzahl) : heute;
    }

    /// <summary>Die ersten <paramref name="anzahl"/> Eintraege einer Liste, wie Python json.dumps(indent=1) sie schreibt (Ende "}\n]\n").</summary>
    internal static byte[] Anfang(byte[] roh, int anzahl)
    {
        var leser = new System.Text.Json.Utf8JsonReader(roh);
        var gezaehlt = 0;
        while (leser.Read())
        {
            if (leser.CurrentDepth == 1 && leser.TokenType == System.Text.Json.JsonTokenType.EndObject && ++gezaehlt == anzahl)
            {
                var ende = (int)leser.TokenStartIndex + 1;
                return [.. roh.AsSpan(0, ende), .. "\n]\n"u8];
            }
        }
        throw new InvalidOperationException("weniger als " + anzahl + " Eintraege");
    }

    /// <summary>Die Textstuecke einer Datei (Byte-Stelle in der alten Datei, Text), wie geloescht.</summary>
    public static IReadOnlyList<(int Byte, string Text)> Stuecke(string name) =>
        [.. Daten.Value["dateien"]![name]!["stuecke"]!.AsArray().Select(s => ((int)s!["byte"]!, (string)s["text"]!))];

    /// <summary>ausschluss.json vor L0 (entfaellt seit A 1.18.0).</summary>
    public static byte[] Ausschluss => Encoding.UTF8.GetBytes((string)Daten.Value["ausschluss"]!);

    /// <summary>Lesefunktion fuer <see cref="Lerninhalte.MitLernen"/>: der ganze Ordner wie vor L0 (mit ausschluss.json).</summary>
    public static Func<string, byte[]?> Ordner()
    {
        var heute = U525Vorher.Lesen;   // U525: alle Vor-Staende liegen auch vor dem Einmischen
        return name => name == Lerninhalte.AusschlussDatei ? Ausschluss
            : name == Lerninhalte.GeloeschtDatei ? null
            : Dateien.Contains(name) ? Datei(name) : AnzahlVorP477.ContainsKey(name) ? NachL0(name) : heute(name);
    }

    /// <summary>Stelle eines Eintrags heute aus seiner Stelle vor L0 (null: geloescht).</summary>
    public static int? StelleHeute(string datei, int stelleVorher) => StelleHeute(GeloeschteStellen(datei), stelleVorher);

    /// <summary>Stellen vor L0 der geloeschten Eintraege einer Datei (aus der Loeschliste).</summary>
    public static IReadOnlyList<int> GeloeschteStellen(string datei) =>
        [.. LerninhalteTests.GeloeschtListe().Where(g => g.Datei == datei).Select(g => g.Stelle)];

    /// <summary>
    /// Wie <see cref="StelleHeute(string, int)"/> mit einmal gelesener Loeschliste (SL 591, Weisung L-63 M1: die Gegenprobe der
    /// Verneinungs-Pruefung las sie vorher fuer jeden Eintrag neu).
    /// </summary>
    public static int? StelleHeute(IReadOnlyList<int> weg, int stelleVorher) =>
        weg.Contains(stelleVorher) ? null : stelleVorher - weg.Count(w => w < stelleVorher);

    private static string Sha(byte[] daten) => Convert.ToHexStringLower(SHA256.HashData(daten));
}
