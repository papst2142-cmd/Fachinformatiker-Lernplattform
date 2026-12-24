using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Eins der Ausbauteile fuer das Boot (<c>ausbau.json</c> im Paket): nach jedem Abschnitt waehlt der Spieler eins von dreien, es gilt bis zum Ende der Reise.</summary>
public sealed record Ausbauteil
{
    public string Kennung { get; init; } = "";
    public string Name { get; init; } = "";
    public string Text { get; init; } = "";
    /// <summary>Welche Zahlen aus <c>werte.json</c> es wie aendert.</summary>
    public IReadOnlyDictionary<string, Aenderung> Aendert { get; init; } = new Dictionary<string, Aenderung>();
    /// <summary>Nuetzt nur, wo eine dieser Arten noch vorkommt; leer = immer.</summary>
    public string[] Fuer { get; init; } = [];
}

/// <summary>Erst mal, dann plus.</summary>
public sealed record Aenderung
{
    public decimal Mal { get; init; } = 1;
    public decimal Plus { get; init; }
}

/// <summary>Alle Ausbauteile des Pakets und die Zahlen, die mit ihnen gelten.</summary>
public sealed class Ausbau
{
    /// <summary>So viele Teile stehen zur Wahl.</summary>
    public const int Wahl = 3;

    private readonly string _werte;

    public Ausbau(string json, string werteJson)
    {
        Teile = Daten.Lesen<List<Ausbauteil>>(json);
        _werte = werteJson;
        if (Teile.Select(t => t.Kennung).Distinct(StringComparer.Ordinal).Count() != Teile.Count || Teile.Any(t => t.Name.Length == 0 || t.Text.Length == 0 || t.Aendert.Count == 0 || !t.Fuer.All(Abschnitt.Arten.Contains)))
        {
            throw new InvalidDataException("ausbau.json: Kennung doppelt oder Angaben fehlen");
        }
        // ein Teil mit einer unbekannten Zahl faellt schon beim Laden auf, nicht erst nach der Wahl
        Werte(Teile);
    }

    public IReadOnlyList<Ausbauteil> Teile { get; }

    /// <summary>Teile zu gespeicherten Kennungen; was es in einem neuen Paketstand nicht mehr gibt, faellt weg.</summary>
    public IReadOnlyList<Ausbauteil> Zu(IEnumerable<string> kennungen) => [.. kennungen.Select(k => Teile.FirstOrDefault(t => t.Kennung == k)).OfType<Ausbauteil>()];

    public Werte Werte(IEnumerable<Ausbauteil> eingebaut)
    {
        var alle = JsonNode.Parse(_werte)!.AsObject();
        foreach (var (name, wie) in eingebaut.SelectMany(t => t.Aendert))
        {
            var bisher = alle[name] ?? throw new InvalidDataException($"ausbau.json: „{name}“ gibt es in werte.json nicht");
            // ohne Nullen am Ende: ganze Zahlen bleiben ganz
            alle[name] = JsonNode.Parse(((bisher.GetValue<decimal>() * wie.Mal) + wie.Plus).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
        }
        return SideScroller.Werte.Lesen(alle.ToJsonString());
    }

    /// <summary>Drei verschiedene Teile, die noch nicht eingebaut sind und auf dem Weg voraus nuetzen (weniger nur, wenn es keine drei mehr gibt).</summary>
    /// <param name="zufall">Gleiche Zahl = gleiches Angebot: neu starten bringt keine andere Auswahl.</param>
    public IReadOnlyList<Ausbauteil> Angebot(IReadOnlyList<string> eingebaut, IEnumerable<Abschnitt> voraus, int zufall)
    {
        var arten = voraus.SelectMany(a => a.Vorkommen).Select(v => v.Art).ToHashSet(StringComparer.Ordinal);
        var moeglich = Teile.Where(t => !eingebaut.Contains(t.Kennung) && (t.Fuer.Length == 0 || t.Fuer.Any(arten.Contains))).ToArray();
        new Random(zufall).Shuffle(moeglich);
        return [.. moeglich.Take(Wahl)];
    }
}

/// <summary>Eine laufende Reise: sie liegt nach jedem Abschnitt im Speicherordner des Spiels und laesst sich spaeter fortsetzen.</summary>
public sealed record Lauf
{
    public bool Ruhig { get; init; }
    /// <summary>Der Abschnitt (1 bis 10), der als naechster dran ist.</summary>
    public int Nummer { get; init; } = 1;
    /// <summary>Kennungen der eingebauten Teile.</summary>
    public IReadOnlyList<string> Teile { get; init; } = [];
    public int Zufall { get; init; }
    /// <summary>Vor dem naechsten Abschnitt steht noch die Wahl eines Teils an.</summary>
    public bool Waehlen { get; init; }

    public string Schreiben() => JsonSerializer.Serialize(this, Daten.Wie);

    public static Lauf Lesen(string json)
    {
        var l = Daten.Lesen<Lauf>(json);
        return l.Nummer is >= 1 and <= Reise.Stationen ? l : throw new InvalidDataException("Reise: Abschnitt " + l.Nummer);
    }

    public Lauf Mit(Ausbauteil teil) => this with { Teile = [.. Teile, teil.Kennung], Waehlen = false };

    /// <summary>Zufallszahl der Wahl vor diesem Abschnitt.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int Wuerfel => unchecked((Zufall * 31) + Nummer);
}

/// <summary>Weg durch die Abschnitte und die Endlosfahrt danach.</summary>
public static class Reise
{
    /// <summary>So viele Abschnitte hat die Reise (Konzept, Abschnitt 5).</summary>
    public const int Stationen = 10;

    /// <summary>Etappen der Endlosfahrt: so lang und so viel schneller als die vorige; mit einem grossen Gegner nur halb so viel, seine Arme und Ketten brauchen ihre Zeit.</summary>
    public const float EtappeLang = 150, Schneller = 0.05f, SchnellerGross = 0.025f;
    private const float Anlauf = 18, Auslauf = 6;

    /// <summary>
    /// Etappe der Endlosfahrt (1, 2, …) aus den Strecken des Pakets: jede Folge von zehn Etappen kommt in neuer Reihenfolge durch alle zehn Landschaften,
    /// jeweils an einer zufaelligen Stelle. Bei den grossen Gegnern beginnt die Etappe kurz vor ihnen; das Knaeuel ist hier kleiner.
    /// </summary>
    public static Abschnitt Etappe(IReadOnlyList<Abschnitt> missionen, int nummer, int zufall)
    {
        var runde = (nummer - 1) / Stationen;
        var folge = Enumerable.Range(1, Stationen).ToArray();
        new Random(unchecked((zufall * 31) + runde)).Shuffle(folge);
        var z = new Random(unchecked((zufall * 7919) + nummer));
        var hier = missionen.Where(m => m.Nummer == folge[(nummer - 1) % Stationen]).ToList();
        var a = hier[z.Next(hier.Count)];
        var gross = a.Vorkommen.Where(v => v.Art is "anker" or "knaeuel").ToList();
        var (von, lang) = gross.Count == 0 ? (z.NextSingle() * (a.Laenge - EtappeLang), EtappeLang)
            : gross[z.Next(gross.Count)] is { Art: "anker" } anker ? (anker.Meter - 34f, Math.Min(116f, a.Laenge - anker.Meter + 34f)) : (gross[0].Meter - 34f, a.Laenge - gross[0].Meter + 34f);
        var tempo = 1f + ((nummer - 1) * (gross.Count == 0 ? Schneller : SchnellerGross));
        return a with
        {
            Laenge = lang,
            TempoRuhig = a.TempoRuhig * tempo,
            TempoNormal = a.TempoRuhig * tempo,
            Kueste = false,
            // Schilder kennt hier jeder schon; am Anfang bleibt Zeit, sich umzusehen
            Vorkommen = [.. a.Vorkommen.Where(v => v.Art != "hinweis" && (v.Art != "anker" || v.Meter - von is > 30 and < 40)).Select(v => v with { Meter = v.Meter - von, Kabel = Math.Min(v.Kabel, 2) }).Where(v => v.Meter > Anlauf && v.Meter < lang - Auslauf)],
            Kulisse = a.Kulisse with
            {
                Zufall = a.Kulisse.Zufall + nummer,
                Stuecke = Verschoben(a.Kulisse.Stuecke, von, lang),
            },
        };
    }

    /// <summary>Kulissenstuecke im Fenster; ein Stapel bleibt zusammen, weil „darauf“ das vorige Stueck meint.</summary>
    private static List<Stueck> Verschoben(IReadOnlyList<Stueck> alle, float von, float lang)
    {
        var neu = new List<Stueck>();
        var dabei = false;
        foreach (var s in alle)
        {
            dabei = s.Darauf ? dabei : s.Meter - von is > -45f && s.Meter - von < lang + 50f;
            if (dabei)
            {
                neu.Add(s with { Meter = s.Meter - von });
            }
        }
        return neu;
    }
}
