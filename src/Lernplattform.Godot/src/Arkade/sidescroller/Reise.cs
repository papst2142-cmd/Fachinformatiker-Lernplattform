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
    /// <summary>Zweite Stufe (ab Abschnitt 11 waehlbar, Weisung ARK-23 1a): ohne Angabe wirkt das Teil noch einmal halb so stark; bei ganzen Zahlen steht hier, was sie aendert.</summary>
    public IReadOnlyDictionary<string, Aenderung> Stufe2 { get; init; } = new Dictionary<string, Aenderung>();
    /// <summary>Text der zweiten Stufe; ohne Angabe der Text der ersten.</summary>
    public string Text2 { get; init; } = "";

    /// <summary>Dritte Stufe „Gold“ (ab Abschnitt 32, Weisung ARK-88): ohne Angabe wirkt das Teil noch einmal ein Viertel so stark; bei ganzen Zahlen steht hier, was sie aendert.</summary>
    public IReadOnlyDictionary<string, Aenderung> Gold { get; init; } = new Dictionary<string, Aenderung>();
    public string TextGold { get; init; } = "";

    /// <summary>Was die Stufe Gold zusaetzlich aendert.</summary>
    public IReadOnlyDictionary<string, Aenderung> Dritte => Gold.Count > 0 ? Gold : Aendert.ToDictionary(a => a.Key, a => new Aenderung { Mal = 1 + ((a.Value.Mal - 1) / 4), Plus = a.Value.Plus / 4 });

    /// <summary>Was die zweite Stufe zusaetzlich aendert.</summary>
    public IReadOnlyDictionary<string, Aenderung> Zweite => Stufe2.Count > 0 ? Stufe2 : Aendert.ToDictionary(a => a.Key, a => new Aenderung { Mal = 1 + ((a.Value.Mal - 1) / 2), Plus = a.Value.Plus / 2 });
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
    /// <summary>Ab diesem Abschnitt laesst sich ein eingebautes Teil ein zweites Mal waehlen.</summary>
    public const int ZweiteStufeAb = 11;
    /// <summary>Ab diesem Abschnitt (also nach 31) laesst sich ein voll ausgebautes Teil veredeln: Stufe Gold, neun Wahlen bis zum Schluss.</summary>
    public const int GoldAb = 32;
    /// <summary>Hoechste Stufe eines Teils.</summary>
    public const int HoechsteStufe = 3;

    /// <summary>So oft laesst sich ein Teil vor diesem Abschnitt hoechstens waehlen.</summary>
    public static int Hoechstens(int nummer) => nummer >= GoldAb ? HoechsteStufe : nummer >= ZweiteStufeAb ? 2 : 1;

    private readonly string _werte;

    public Ausbau(string json, string werteJson)
    {
        Teile = Daten.Lesen<List<Ausbauteil>>(json);
        _werte = werteJson;
        if (Teile.Select(t => t.Kennung).Distinct(StringComparer.Ordinal).Count() != Teile.Count || Teile.Any(t => t.Name.Length == 0 || t.Text.Length == 0 || t.Aendert.Count == 0 || !t.Fuer.All(Abschnitt.Arten.Contains)
            || (t.Stufe2.Count > 0) != (t.Text2.Length > 0) || (t.Gold.Count > 0) != (t.TextGold.Length > 0)))
        {
            throw new InvalidDataException("ausbau.json: Kennung doppelt oder Angaben fehlen");
        }
        // ein Teil mit einer unbekannten Zahl faellt schon beim Laden auf, nicht erst nach der Wahl
        Werte(Teile);
        Werte([.. Teile, .. Teile, .. Teile]);
    }

    public IReadOnlyList<Ausbauteil> Teile { get; }

    /// <summary>Teile zu gespeicherten Kennungen (eine Kennung zweimal = zweite Stufe); was es in einem neuen Paketstand nicht mehr gibt, faellt weg.</summary>
    public IReadOnlyList<Ausbauteil> Zu(IEnumerable<string> kennungen) => [.. kennungen.Select(k => Teile.FirstOrDefault(t => t.Kennung == k)).OfType<Ausbauteil>()];

    public Werte Werte(IEnumerable<Ausbauteil> eingebaut)
    {
        var alle = JsonNode.Parse(_werte)!.AsObject();
        var schon = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, wie) in eingebaut.SelectMany(t => (schon[t.Kennung] = schon.GetValueOrDefault(t.Kennung) + 1) switch { 1 => t.Aendert, 2 => t.Zweite, _ => t.Dritte }))
        {
            var bisher = alle[name] ?? throw new InvalidDataException($"ausbau.json: „{name}“ gibt es in werte.json nicht");
            // ohne Nullen am Ende: ganze Zahlen bleiben ganz
            var neu = (bisher.GetValue<decimal>() * wie.Mal) + wie.Plus;
            // eine ganze Zahl bleibt ganz: eine halbe Krabbe gibt es nicht (ausbau.json nennt dafuer eine eigene zweite Stufe)
            if (decimal.IsInteger(bisher.GetValue<decimal>()) && !decimal.IsInteger(neu) && wie.Mal == 1)
            {
                throw new InvalidDataException($"ausbau.json: „{name}“ ist eine ganze Zahl, die zweite Stufe und Gold brauchen eine eigene Angabe");
            }
            alle[name] = JsonNode.Parse(neu.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
        }
        return SideScroller.Werte.Lesen(alle.ToJsonString());
    }

    /// <summary>
    /// Drei verschiedene Teile, die auf dem Weg voraus nuetzen (weniger nur, wenn es keine drei mehr gibt): bis Abschnitt 10 nur neue, ab 11 auch ein
    /// eingebautes ein zweites Mal (zweite Stufe), ab 32 auch ein drittes Mal (Gold), nie oefter.
    /// </summary>
    /// <param name="nummer">Der Abschnitt, vor dem gewaehlt wird.</param>
    /// <param name="zufall">Gleiche Zahl = gleiches Angebot: neu starten bringt keine andere Auswahl.</param>
    public IReadOnlyList<Ausbauteil> Angebot(IReadOnlyList<string> eingebaut, IEnumerable<Abschnitt> voraus, int nummer, int zufall)
    {
        var arten = voraus.SelectMany(a => a.Vorkommen).Select(v => v.Art).ToHashSet(StringComparer.Ordinal);
        var hoechstens = Hoechstens(nummer);
        var frei = Teile.Where(t => eingebaut.Count(k => k == t.Kennung) < hoechstens).ToArray();
        var moeglich = frei.Where(t => t.Fuer.Length == 0 || t.Fuer.Any(arten.Contains)).ToArray();
        var zufaellig = new Random(zufall);
        zufaellig.Shuffle(moeglich);
        if (moeglich.Length >= Wahl)
        {
            return [.. moeglich.Take(Wahl)];
        }
        // gegen Ende der Reise hilft kaum noch ein freies Teil gegen das, was kommt: dann fuellen die uebrigen freien Teile auf. Sind weniger als drei
        // frei (vor Abschnitt 30 und 31 moeglich, dann sind fast alle in zweiter Stufe), gibt es nur noch diese.
        var rest = frei.Except(moeglich).ToArray();
        zufaellig.Shuffle(rest);
        return [.. moeglich.Concat(rest).Take(Wahl)];
    }

    /// <summary>true = dieses Teil ist schon eingebaut, die Wahl waere seine zweite Stufe.</summary>
    public static bool IstZweite(IReadOnlyList<string> eingebaut, Ausbauteil teil) => NaechsteStufe(eingebaut, teil) == 2;

    /// <summary>Stufe, die dieses Teil mit der Wahl bekaeme: 1 neu, 2 zweite Stufe, 3 Gold.</summary>
    public static int NaechsteStufe(IReadOnlyList<string> eingebaut, Ausbauteil teil) => eingebaut.Count(k => k == teil.Kennung) + 1;
}

/// <summary>Eine laufende Reise: sie liegt nach jedem Abschnitt im Speicherordner des Spiels und laesst sich spaeter fortsetzen.</summary>
public sealed record Lauf
{
    public bool Ruhig { get; init; }
    /// <summary>Der Abschnitt (1 bis 40), der als naechster dran ist. Staende aus der Zeit mit zehn oder dreissig Abschnitten gelten unveraendert weiter.</summary>
    public int Nummer { get; init; } = 1;
    /// <summary>Kennungen der eingebauten Teile; eine Kennung zweimal = zweite Stufe, dreimal = Gold.</summary>
    public IReadOnlyList<string> Teile { get; init; } = [];
    public int Zufall { get; init; }
    /// <summary>Vor dem naechsten Abschnitt steht noch die Wahl eines Teils an.</summary>
    public bool Waehlen { get; init; }
    /// <summary>Spielzeit dieser Reise in Sekunden, alle Versuche mitgezaehlt (Weisung ARK-39); die Pause zaehlt nicht.</summary>
    public double Zeit { get; init; }
    /// <summary>Punkte aller geschafften Abschnitte dieser Reise (Weisung ARK-85); Fehlversuche bringen keine.</summary>
    public int Punkte { get; init; }
    /// <summary>Der zuletzt geschaffte Abschnitt und seine Punkte in <see cref="Punkte"/>: noch einmal gefahren zaehlt nur, was besser ist.</summary>
    public int LetzterAbschnitt { get; init; }
    public int LetztePunkte { get; init; }
    /// <summary>Bei welchem Abschnitt die Reise begann; nur eine Reise ab 1 kommt in die Bestenliste. 0 = aus der Zeit davor, unbekannt.</summary>
    public int Start { get; init; }
    /// <summary>Die ersten drei Meere dieser Reise stehen schon in den Listen „1 bis 30“: Abschnitt 30 noch einmal gefahren gibt keine zweite Zeile.</summary>
    public bool Bis30 { get; init; }

    public string Schreiben() => JsonSerializer.Serialize(this, Daten.Wie);

    public static Lauf Lesen(string json)
    {
        var l = Daten.Lesen<Lauf>(json);
        return l.Nummer is >= 1 and <= Reise.Stationen ? l : throw new InvalidDataException("Reise: Abschnitt " + l.Nummer);
    }

    /// <summary>Der Abschnitt ist geschafft: Zeit dazu, Punkte dazu (beim selben Abschnitt nur der Zugewinn).</summary>
    public Lauf Geschafft(int nummer, double zeit, int punkte)
    {
        var bisher = nummer == LetzterAbschnitt ? LetztePunkte : 0;
        var beste = Math.Max(bisher, punkte);
        return this with { Zeit = Zeit + zeit, Punkte = Punkte + beste - bisher, LetzterAbschnitt = nummer, LetztePunkte = beste };
    }

    public Lauf Mit(Ausbauteil teil) => this with { Teile = [.. Teile, teil.Kennung], Waehlen = false };

    /// <summary>Zufallszahl der Wahl vor diesem Abschnitt.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int Wuerfel => unchecked((Zufall * 31) + Nummer);
}

/// <summary>Weg durch die Abschnitte und die Endlosfahrt danach.</summary>
public static class Reise
{
    /// <summary>So viele Abschnitte hat die Reise: vier Meere zu je zehn (Weisungen ARK-23 und ARK-88).</summary>
    public const int Stationen = 40, JeMeer = 10;
    /// <summary>So weit ging die Reise vor der versunkenen Stadt: ihre Bestenlisten „1 bis 30“ bleiben (Plan SS-22).</summary>
    public const int AlteReise = 30;

    /// <summary>Das Meer eines Abschnitts: 0 = Kuestenmeer (1 bis 10), 1 = Nordmeer und Feuergrund, 2 = Abgrund und Heimathafen, 3 = die versunkene Stadt.</summary>
    public static int Meer(int nummer) => (nummer - 1) / JeMeer;

    /// <summary>Etappen der Endlosfahrt: so lang und so viel schneller als die vorige; mit einem grossen Gegner nur halb so viel, seine Arme und Ketten brauchen ihre Zeit.</summary>
    public const float EtappeLang = 150, Schneller = 0.05f, SchnellerGross = 0.025f;
    private const float Anlauf = 18, Auslauf = 6;

    /// <summary>Abschnitte, die die Endlosfahrt aufnimmt, wenn man bis <paramref name="bis"/> gekommen ist: jede erreichte Landschaft, ohne die Bosse (ARK-23 4a).</summary>
    public static int[] Landschaften(IReadOnlyList<Abschnitt> missionen, int bis) =>
        [.. missionen.Where(m => m.Nummer <= Math.Max(bis, JeMeer) && !m.Vorkommen.Any(v => v.Art == "boss")).Select(m => m.Nummer).Distinct().Order()];

    /// <summary>
    /// Etappe der Endlosfahrt (1, 2, …) aus den Strecken des Pakets: jede Folge von Etappen kommt in neuer Reihenfolge durch alle erreichten Landschaften,
    /// jeweils an einer zufaelligen Stelle. Bei den grossen Gegnern beginnt die Etappe kurz vor ihnen; das Knaeuel ist hier kleiner.
    /// </summary>
    /// <param name="bis">Der weiteste erreichte Abschnitt; die Endlosfahrt nimmt mindestens die ersten zehn.</param>
    public static Abschnitt Etappe(IReadOnlyList<Abschnitt> missionen, int nummer, int zufall, int bis = JeMeer)
    {
        var folge = Landschaften(missionen, bis);
        var runde = (nummer - 1) / folge.Length;
        new Random(unchecked((zufall * 31) + runde)).Shuffle(folge);
        var z = new Random(unchecked((zufall * 7919) + nummer));
        var hier = missionen.Where(m => m.Nummer == folge[(nummer - 1) % folge.Length]).ToList();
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
