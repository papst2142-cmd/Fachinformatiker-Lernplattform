using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Pruefung.Wiso2026;

/// <summary>
/// Teil-Thread L-D (Weisung L-06 Punkt 5): WiSo im Format 2026. 30 Aufgaben, 60 Minuten, 100 Punkte, Antworten nur als
/// Ziffern auf einem Loesungsbogen. Antwortformen: eine aus fuenf, zwei aus sechs, Reihenfolge, Zuordnung, offene Rechnung.
/// </summary>
public enum WisoForm
{
    EineAusFuenf,
    ZweiAusSechs,
    Reihenfolge,
    Zuordnung,
    Rechnung,
}

/// <summary>Kleine Situation ueber einer Gruppe von Aufgaben.</summary>
public sealed record WisoSituation(string Kennung, string Titel, IReadOnlyList<string> Text);

/// <summary>Anlage des Satzes (Gesetzesauszug, spaeter Bild).</summary>
public sealed record WisoAnlage(string Kennung, string Titel, IReadOnlyList<string> Zeilen);

/// <summary>
/// Eine Aufgabe. <see cref="Optionen"/> bei eine aus fuenf und zwei aus sechs; <see cref="Schritte"/> bei Reihenfolge;
/// <see cref="Begriffe"/> und <see cref="Faelle"/> bei Zuordnung; <see cref="Einheit"/>, <see cref="VorKomma"/> und
/// <see cref="NachKomma"/> bei Rechnung.
/// </summary>
public sealed record WisoAufgabe(
    int Nummer,
    WisoForm Form,
    int Punkte,
    string? Situation,
    string Text,
    IReadOnlyList<string> Optionen,
    IReadOnlyList<string> Schritte,
    IReadOnlyList<string> Begriffe,
    IReadOnlyList<string> Faelle,
    string Einheit,
    int VorKomma,
    int NachKomma,
    IReadOnlyList<int> Loesung,
    string LoesungBetrag)
{
    /// <summary>So viele Kaestchen hat die Zeile auf dem Loesungsbogen.</summary>
    public int Kaestchen => Form switch
    {
        WisoForm.EineAusFuenf => 1,
        WisoForm.ZweiAusSechs => 2,
        WisoForm.Reihenfolge => Schritte.Count,
        WisoForm.Zuordnung => Faelle.Count,
        _ => VorKomma + NachKomma,
    };

    /// <summary>Die richtigen Ziffern je Kaestchen, so wie sie auf dem Loesungsbogen stehen muessen.</summary>
    public IReadOnlyList<string> Soll
    {
        get
        {
            if (Form == WisoForm.Rechnung)
            {
                var teile = LoesungBetrag.Split(',');
                var vor = teile[0].PadLeft(VorKomma, ' ');
                var nach = (teile.Length > 1 ? teile[1] : "").PadRight(NachKomma, '0');
                return (vor + nach).Select(z => z == ' ' ? "" : z.ToString()).ToList();
            }
            var werte = Form == WisoForm.ZweiAusSechs ? Loesung.OrderBy(z => z).ToList() : Loesung.ToList();
            return werte.Select(z => z.ToString(CultureInfo.InvariantCulture)).ToList();
        }
    }
}

/// <summary>Ein Wert eines Balkenbilds: Name und je Gruppe ein Wert (ohne Gruppen genau ein Wert).</summary>
public sealed record WisoBalken(string Name, IReadOnlyList<double> Werte);

/// <summary>Kaestchen eines Organigramms; <see cref="Ueber"/> = Kennung der vorgesetzten Stelle, <see cref="Stab"/> = Stabsstelle.</summary>
public sealed record WisoKnoten(string Kennung, string Text, string? Ueber, bool Stab);

/// <summary>Sicherheitszeichen aus Form, Farbe und einem einfachen, selbst gezeichneten Bildzeichen (Weisung L-17, kein ISO-Piktogramm).</summary>
public sealed record WisoZeichen(string Marke, string Form, string Farbe, string Symbol);

/// <summary>
/// Frage 5 a (Weisung L-10): ab Satz 2 je Satz ein Bild, nur aus Formen in der App gezeichnet, keine fremde Grafik.
/// Arten: "balken" (Werte, wahlweise mit Gruppen), "organigramm" (Knoten), "zeichen" (Sicherheitszeichen).
/// </summary>
public sealed record WisoBild(string Art, string Kennung, string Titel, string Einheit, IReadOnlyList<string> Gruppen,
    IReadOnlyList<WisoBalken> Balken, IReadOnlyList<WisoKnoten> Knoten, IReadOnlyList<WisoZeichen> Zeichen)
{
    public const string ArtBalken = "balken";
    public const string ArtOrganigramm = "organigramm";
    public const string ArtZeichen = "zeichen";
    public static readonly IReadOnlyList<string> Formen = ["kreis", "kreis_balken", "dreieck", "quadrat"];
    public static readonly IReadOnlyList<string> Farben = ["blau", "rot", "gelb", "gruen"];
    public static readonly IReadOnlyList<string> Symbole = ["handschuh", "zigarette", "ausrufezeichen", "kreuz", "feuerloescher"];
}

/// <summary>Ein WiSo-Satz (30 Aufgaben).</summary>
public sealed record WisoSatz(
    string Kennung,
    string Firma,
    IReadOnlyList<string> Ausgangssituation,
    IReadOnlyDictionary<string, WisoSituation> Situationen,
    IReadOnlyList<WisoAnlage> Anlagen,
    IReadOnlyList<WisoAufgabe> Aufgaben,
    WisoBild? Bild = null)
{
    /// <summary>Erste und letzte Aufgabe, die zu einer Situation gehoeren.</summary>
    public (int Von, int Bis) Bereich(string situation)
    {
        var nummern = Aufgaben.Where(a => a.Situation == situation).Select(a => a.Nummer).ToList();
        return (nummern.Min(), nummern.Max());
    }
}

/// <summary>Fehler beim Laden mit klarer Meldung (nie ein Absturz).</summary>
public sealed class WisoLadefehler(string meldung) : Exception(meldung);

/// <summary>Lader und Ladepruefung von <c>inhalte_csharp/lernen/wiso_2026.json</c>.</summary>
public static class WisoLader
{
    public const int Aufgaben = 30;
    public const int Punkte = 100;
    public const int Minuten = 60;

    /// <summary>Art im Lernstand wie ein Teil im echten Format (EchtArten.Praefix + "wiso", Thread L 07.12.2026).</summary>
    public const string Art = "echt_wiso";

    public static IReadOnlyList<WisoSatz> Laden(string json)
    {
        var wurzel = JsonNode.Parse(json) as JsonObject ?? throw new WisoLadefehler("wiso_2026.json: kein Objekt");
        if (wurzel["format"]?.GetValue<int>() != 1)
        {
            throw new WisoLadefehler("wiso_2026.json: unbekanntes Format");
        }
        var saetze = new List<WisoSatz>();
        foreach (var s in (wurzel["saetze"] as JsonArray) ?? throw new WisoLadefehler("wiso_2026.json: saetze fehlt"))
        {
            saetze.Add(Satz((JsonObject)s!));
        }
        return saetze;
    }

    private static List<string> Texte(JsonNode? n) => n is JsonArray a ? a.Select(x => x!.GetValue<string>()).ToList() : [];

    private static List<int> Zahlen(JsonNode? n) => n is JsonArray a ? a.Select(x => x!.GetValue<int>()).ToList() : [];

    private static WisoSatz Satz(JsonObject s)
    {
        var kennung = s["kennung"]?.GetValue<string>() ?? throw new WisoLadefehler("Satz ohne kennung");
        var situationen = new Dictionary<string, WisoSituation>(StringComparer.Ordinal);
        if (s["situationen"] is JsonObject so)
        {
            foreach (var (k, v) in so)
            {
                situationen[k] = new WisoSituation(k, v!["titel"]!.GetValue<string>(), Texte(v["text"]));
            }
        }
        var anlagen = (s["anlagen"] as JsonArray ?? []).Select(a => new WisoAnlage(a!["kennung"]!.GetValue<string>(),
            a["titel"]!.GetValue<string>(), Texte(a["zeilen"]))).ToList();
        var aufgaben = new List<WisoAufgabe>();
        foreach (var a in (s["aufgaben"] as JsonArray) ?? throw new WisoLadefehler(kennung + ": aufgaben fehlt"))
        {
            aufgaben.Add(Aufgabe(kennung, aufgaben.Count + 1, (JsonObject)a!, situationen));
        }
        if (aufgaben.Count != Aufgaben)
        {
            throw new WisoLadefehler(string.Create(CultureInfo.InvariantCulture, $"{kennung}: {aufgaben.Count} statt {Aufgaben} Aufgaben"));
        }
        if (aufgaben.Sum(a => a.Punkte) != Punkte)
        {
            throw new WisoLadefehler(string.Create(CultureInfo.InvariantCulture, $"{kennung}: {aufgaben.Sum(a => a.Punkte)} statt {Punkte} Punkte"));
        }
        return new WisoSatz(kennung, s["firma"]?.GetValue<string>() ?? "", Texte(s["ausgangssituation"]), situationen, anlagen, aufgaben,
            s["bild"] is JsonObject b ? Bild(kennung, b) : null);
    }

    private static WisoBild Bild(string satz, JsonObject b)
    {
        var wo = satz + " Bild";
        var art = b["art"]?.GetValue<string>() ?? "";
        var titel = b["titel"]?.GetValue<string>() ?? "";
        var gruppen = Texte(b["gruppen"]);
        var balken = new List<WisoBalken>();
        var knoten = new List<WisoKnoten>();
        var zeichen = new List<WisoZeichen>();
        if (titel.Length == 0)
        {
            throw new WisoLadefehler(wo + ": titel fehlt");
        }
        switch (art)
        {
            case WisoBild.ArtBalken:
                foreach (var w in b["werte"] as JsonArray ?? [])
                {
                    var zeile = w!.AsArray();
                    var werte = zeile.Skip(1).Select(x => x!.GetValue<double>()).ToList();
                    if (werte.Count != Math.Max(1, gruppen.Count) || werte.Any(x => x < 0))
                    {
                        throw new WisoLadefehler(wo + ": Werte passen nicht zu den Gruppen");
                    }
                    balken.Add(new WisoBalken(zeile[0]!.GetValue<string>(), werte));
                }
                if (balken.Count is < 2 or > 8 || gruppen.Count > 3)
                {
                    throw new WisoLadefehler(wo + ": 2 bis 8 Balken, höchstens 3 Gruppen");
                }
                break;
            case WisoBild.ArtOrganigramm:
                foreach (var k in b["knoten"] as JsonArray ?? [])
                {
                    knoten.Add(new WisoKnoten(k!["id"]!.GetValue<string>(), k["text"]!.GetValue<string>(), k["ueber"]?.GetValue<string>(),
                        k["stab"]?.GetValue<bool>() == true));
                }
                if (knoten.Count(k => k.Ueber is null) != 1 || knoten.Any(k => k.Ueber is not null && knoten.All(o => o.Kennung != k.Ueber))
                    || knoten.Select(k => k.Kennung).Distinct().Count() != knoten.Count || knoten.Count > 12)
                {
                    throw new WisoLadefehler(wo + ": Organigramm braucht genau eine Spitze, bekannte Vorgesetzte und höchstens 12 Stellen");
                }
                break;
            case WisoBild.ArtZeichen:
                foreach (var z in b["zeichen"] as JsonArray ?? [])
                {
                    zeichen.Add(new WisoZeichen(z!["marke"]!.GetValue<string>(), z["form"]!.GetValue<string>(), z["farbe"]!.GetValue<string>(),
                        z["symbol"]?.GetValue<string>() ?? ""));
                }
                if (zeichen.Count is < 2 or > 6 || zeichen.Any(z => !WisoBild.Formen.Contains(z.Form) || !WisoBild.Farben.Contains(z.Farbe)
                    || !WisoBild.Symbole.Contains(z.Symbol)))
                {
                    throw new WisoLadefehler(wo + ": 2 bis 6 Zeichen mit bekannter Form und Farbe und bekanntem Symbol");
                }
                break;
            default:
                throw new WisoLadefehler(wo + ": unbekannte Art " + art);
        }
        return new WisoBild(art, b["kennung"]?.GetValue<string>() ?? "", titel, b["einheit"]?.GetValue<string>() ?? "", gruppen, balken, knoten, zeichen);
    }

    private static WisoAufgabe Aufgabe(string satz, int nr, JsonObject a, Dictionary<string, WisoSituation> situationen)
    {
        var wo = string.Create(CultureInfo.InvariantCulture, $"{satz} Aufgabe {nr}");
        var form = a["form"]?.GetValue<string>() switch
        {
            "eine_aus_fuenf" => WisoForm.EineAusFuenf,
            "zwei_aus_sechs" => WisoForm.ZweiAusSechs,
            "reihenfolge" => WisoForm.Reihenfolge,
            "zuordnung" => WisoForm.Zuordnung,
            "rechnung" => WisoForm.Rechnung,
            var f => throw new WisoLadefehler(wo + ": unbekannte Form " + f),
        };
        var situation = a["situation"]?.GetValue<string>();
        if (situation is not null && !situationen.ContainsKey(situation))
        {
            throw new WisoLadefehler(wo + ": Situation " + situation + " fehlt");
        }
        var aufgabe = new WisoAufgabe(nr, form, a["punkte"]?.GetValue<int>() ?? 0, situation, a["text"]!.GetValue<string>(),
            Texte(a["optionen"]), Texte(a["schritte"]), Texte(a["begriffe"]), Texte(a["faelle"]),
            a["einheit"]?.GetValue<string>() ?? "", a["vorKomma"]?.GetValue<int>() ?? 0, a["nachKomma"]?.GetValue<int>() ?? 0,
            form == WisoForm.Rechnung ? [] : Zahlen(a["loesung"]), form == WisoForm.Rechnung ? a["loesung"]!.GetValue<string>() : "");
        var ok = form switch
        {
            WisoForm.EineAusFuenf => aufgabe.Optionen.Count == 5 && aufgabe.Loesung.Count == 1 && aufgabe.Loesung[0] is >= 1 and <= 5,
            WisoForm.ZweiAusSechs => aufgabe.Optionen.Count == 6 && aufgabe.Loesung.Count == 2 && aufgabe.Loesung.Distinct().Count() == 2
                && aufgabe.Loesung.All(z => z is >= 1 and <= 6),
            WisoForm.Reihenfolge => aufgabe.Schritte.Count is >= 3 and <= 9 && aufgabe.Loesung.OrderBy(z => z).SequenceEqual(Enumerable.Range(1, aufgabe.Schritte.Count)),
            WisoForm.Zuordnung => aufgabe.Begriffe.Count is >= 2 and <= 9 && aufgabe.Faelle.Count is >= 2 and <= 9
                && aufgabe.Loesung.Count == aufgabe.Faelle.Count && aufgabe.Loesung.All(z => z >= 1 && z <= aufgabe.Begriffe.Count),
            _ => aufgabe.VorKomma is >= 1 and <= 7 && aufgabe.NachKomma is >= 0 and <= 3 && aufgabe.Einheit.Length > 0
                && System.Text.RegularExpressions.Regex.IsMatch(aufgabe.LoesungBetrag,
                    "^[0-9]{1," + aufgabe.VorKomma.ToString(CultureInfo.InvariantCulture) + "}(,[0-9]{" + aufgabe.NachKomma.ToString(CultureInfo.InvariantCulture) + "})?$"),
        };
        if (!ok || aufgabe.Punkte <= 0)
        {
            throw new WisoLadefehler(wo + ": Angaben passen nicht zur Form");
        }
        return aufgabe;
    }
}

/// <summary>
/// Der Loesungsbogen: je Aufgabe so viele Kaestchen wie <see cref="WisoAufgabe.Kaestchen"/>, in jedem hoechstens eine Ziffer.
/// Wertung wie auf dem maschinenlesbaren Bogen: eine Aufgabe zaehlt nur, wenn alle ihre Kaestchen stimmen.
/// </summary>
public sealed class WisoBogen
{
    private readonly WisoSatz _satz;
    private readonly Dictionary<int, string[]> _felder = new();

    public WisoBogen(WisoSatz satz)
    {
        _satz = satz;
        foreach (var a in satz.Aufgaben)
        {
            _felder[a.Nummer] = Enumerable.Repeat("", a.Kaestchen).ToArray();
        }
    }

    public IReadOnlyList<string> Zeile(int nummer) => _felder[nummer];

    public void Setzen(int nummer, int kaestchen, string ziffer) =>
        _felder[nummer][kaestchen] = ziffer.Length == 1 && char.IsAsciiDigit(ziffer[0]) ? ziffer : "";

    /// <summary>Eine aus fuenf und zwei aus sechs: Antwort antippen setzt bzw. nimmt die Ziffer.</summary>
    public void Waehlen(int nummer, int option)
    {
        var a = _satz.Aufgaben[nummer - 1];
        var f = _felder[nummer];
        var z = option.ToString(CultureInfo.InvariantCulture);
        if (a.Form == WisoForm.EineAusFuenf)
        {
            f[0] = f[0] == z ? "" : z;
            return;
        }
        var gewaehlt = f.Where(x => x.Length > 0).ToList();
        if (!gewaehlt.Remove(z))
        {
            gewaehlt.Add(z);
        }
        gewaehlt = gewaehlt.TakeLast(2).OrderBy(x => x, StringComparer.Ordinal).ToList();
        for (var i = 0; i < f.Length; i++)
        {
            f[i] = i < gewaehlt.Count ? gewaehlt[i] : "";
        }
    }

    public bool Gewaehlt(int nummer, int option) => _felder[nummer].Contains(option.ToString(CultureInfo.InvariantCulture));

    public bool Ausgefuellt(int nummer) => _felder[nummer].All(x => x.Length > 0) || (_satz.Aufgaben[nummer - 1].Form == WisoForm.Rechnung
        && _felder[nummer].Any(x => x.Length > 0));

    public int AusgefuellteZeilen => _satz.Aufgaben.Count(a => Ausgefuellt(a.Nummer));

    public bool Richtig(int nummer)
    {
        var a = _satz.Aufgaben[nummer - 1];
        var ist = _felder[nummer];
        if (a.Form == WisoForm.ZweiAusSechs)
        {
            return ist.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(a.Soll);
        }
        if (a.Form == WisoForm.Rechnung)
        {
            // fuehrende Nullen zaehlen wie leere Kaestchen
            static string Betrag(IEnumerable<string> z) => string.Concat(z.Select(x => x.Length == 0 ? "0" : x)).TrimStart('0');
            return Betrag(ist) == Betrag(a.Soll);
        }
        return ist.SequenceEqual(a.Soll);
    }

    public int Erreicht => _satz.Aufgaben.Where(a => Richtig(a.Nummer)).Sum(a => a.Punkte);

    /// <summary>Eintraege fuer den Laufzustand: je Aufgabe die Kaestchen als Liste von Texten.</summary>
    public JsonObject AlsJson()
    {
        var o = new JsonObject();
        foreach (var (nr, f) in _felder.OrderBy(x => x.Key))
        {
            o[nr.ToString(CultureInfo.InvariantCulture)] = new JsonArray(f.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
        }
        return o;
    }

    /// <summary>Bogen aus einem gespeicherten Laufzustand; Unpassendes (fremde Nummer, falsche Laenge, keine Ziffer) bleibt leer.</summary>
    public static WisoBogen Aus(WisoSatz satz, JsonObject? gespeichert)
    {
        var b = new WisoBogen(satz);
        foreach (var (k, v) in gespeichert ?? [])
        {
            if (int.TryParse(k, NumberStyles.None, CultureInfo.InvariantCulture, out var nr) && b._felder.TryGetValue(nr, out var f)
                && v is JsonArray liste && liste.Count == f.Length)
            {
                for (var i = 0; i < f.Length; i++)
                {
                    b.Setzen(nr, i, liste[i] is JsonValue w && w.TryGetValue<string>(out var s) ? s : "");
                }
            }
        }
        return b;
    }
}
