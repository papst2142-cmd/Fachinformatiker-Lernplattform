using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotTeil;

/// <summary>Wie ein Arkade-Spiel wertet: nach Zeit (weniger ist besser) oder nach Punkten (mehr ist besser, z. B. Strecke oder Arena-Stufe).</summary>
public enum ArkadeWertung
{
    Zeit,
    Punkte,
}

/// <summary>
/// Eine Zeile der Bestenliste. <see cref="Herkunft"/>: <see cref="ArkadeBestenliste.Ausgedacht"/> (die zehn erfundenen Plaetze),
/// <see cref="ArkadeBestenliste.Hier"/> (an diesem Geraet gespielt), spaeter <c>freund:&lt;Kennung&gt;</c> (Abgleich unter Freunden, Beta-Idee).
/// Felder, die eine spaetere Fassung dazuschreibt, bleiben beim Lesen und Schreiben erhalten.
/// </summary>
public sealed record ArkadeEintrag(string Name, double Wert, string Datum, string Herkunft)
{
    /// <summary>Bei Punkte-Spielen die Zeit dazu in Sekunden (wird in der Liste mitgezeigt, Weisung ARK-43); 0 = keine.</summary>
    public double Zeit { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Rest { get; init; }

    [JsonIgnore]
    public bool Eigen => Herkunft == ArkadeBestenliste.Hier;
}

/// <summary>Was nach einem Level oder Durchlauf zu zeigen ist: eigene Zeit, eigene Bestzeit (mit dieser), Platz 1 bis 10 oder 0 = nicht in der Liste.</summary>
public sealed record ArkadeErgebnis(double Wert, double Bestwert, int Platz, bool NeueBestzeit);

/// <summary>
/// Weisung ARK-39 (Nico 25.12.2026): Bestenliste eines Abschnitts (Level oder ganzer Durchlauf) fuer alle Arkade-Spiele, nur an diesem Geraet.
/// Sie beginnt mit zehn ausgedachten Plaetzen, die aus dem belegten Bestwert B des Spiels gerechnet sind (fehlerfrei, alles gesammelt):
/// Zeit-Spiele Platz 1 = 1,25 × B bis Platz 10 = 4 × B, Punkte-Spiele Platz 1 = 0,8 × B bis Platz 10 = 0,25 × B, dazwischen gleichmaessig
/// gestaffelt (jeder Platz um denselben Faktor schlechter, Nico 18:05 zu JR-23b). Eigene Ergebnisse reihen sich ein, die Liste behaelt die besten zehn.
/// </summary>
public sealed record ArkadeBestenliste
{
    public const string Ausgedacht = "ausgedacht", Hier = "hier", FreundVorsilbe = "freund:";

    public const int Plaetze = 10;

    /// <summary>Name der eigenen Zeilen, solange man keinen eigenen eingibt.</summary>
    public const string EigenerName = "Du";

    /// <summary>Die zehn erfundenen Spielenden, in allen Arkade-Spielen gleich und in dieser Reihenfolge auf Platz 1 bis 10 (man erkennt „seine Gegner“ wieder).</summary>
    public static readonly IReadOnlyList<string> Namen = ["Kira", "Tobi", "Selin", "Mats", "Ronja", "Emil", "Yara", "Finn", "Lotta", "Ben"];

    /// <summary>Faktoren fuer Platz 1 und Platz 10 je Wertung (fest fuer alle Arkade-Spiele, Nico 25.12.2026 18:05).</summary>
    public static (double Erster, double Letzter) Faktoren(ArkadeWertung w) => w == ArkadeWertung.Zeit ? (1.25, 4) : (0.8, 0.25);

    public ArkadeWertung Wertung { get; init; }

    /// <summary>Der belegte Bestwert, aus dem die ausgedachten Plaetze gerechnet sind.</summary>
    public double B { get; init; }

    public IReadOnlyList<ArkadeEintrag> Eintraege { get; init; } = [];

    /// <summary>Das beste eigene Ergebnis, auch wenn es (noch) nicht in der Liste steht; 0 = noch keins.</summary>
    public double EigenerBestwert { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Rest { get; init; }

    /// <summary>Wert der ausgedachten Plaetze 1 bis 10: geometrisch von Faktor erster × B bis Faktor letzter × B.</summary>
    /// <param name="faktoren">Eigene Faktoren eines Spiels fuer Platz 1 und Platz 10; null = die gemeinsamen aus <see cref="Faktoren"/>.</param>
    public static IReadOnlyList<double> Staffel(double b, ArkadeWertung wertung, (double Erster, double Letzter)? faktoren = null)
    {
        if (!(b > 0) || double.IsInfinity(b))
        {
            throw new ArgumentOutOfRangeException(nameof(b), b, "Der Bestwert muss groesser als 0 sein.");
        }
        var (erster, letzter) = faktoren ?? Faktoren(wertung);
        return [.. Enumerable.Range(0, Plaetze).Select(i => b * erster * Math.Pow(letzter / erster, i / (double)(Plaetze - 1)))];
    }

    public static ArkadeBestenliste Neu(double b, ArkadeWertung wertung, (double Erster, double Letzter)? faktoren = null) =>
        new() { Wertung = wertung, B = b, Eintraege = [.. Staffel(b, wertung, faktoren).Select((w, i) => new ArkadeEintrag(Namen[i], w, "", Ausgedacht))] };

    /// <summary>Ist <paramref name="a"/> besser als <paramref name="b"/>? Gleich gut ist nicht besser: wer zuerst da war, bleibt vorn.</summary>
    public bool Besser(double a, double b) => Wertung == ArkadeWertung.Zeit ? a < b : a > b;

    /// <summary>
    /// Passt die Liste an einen neuen Bestwert an (das Spiel hat ein Level geaendert): die ausgedachten Plaetze werden neu gerechnet, eigene und
    /// fremde Zeilen bleiben. Die eigene Bestzeit steht danach auch dann in der Liste, wenn sie vorher nicht unter den besten zehn war und es jetzt ist
    /// (ohne Tag, denn der war nicht gespeichert).
    /// </summary>
    public ArkadeBestenliste MitB(double b, ArkadeWertung wertung, (double Erster, double Letzter)? faktoren = null)
    {
        if (faktoren is null && b == B && wertung == Wertung && Eintraege.Count > 0)
        {
            return this;
        }
        var echt = Eintraege.Where(e => e.Herkunft != Ausgedacht).ToList();
        if (EigenerBestwert > 0 && wertung == Wertung && !echt.Any(e => e.Eigen && e.Wert == EigenerBestwert))
        {
            echt.Add(new ArkadeEintrag(EigenerName, EigenerBestwert, "", Hier));
        }
        var neu = Neu(b, wertung, faktoren);
        return this with { Wertung = wertung, B = b, Eintraege = neu.Sortiert(neu.Eintraege.Concat(echt)) };
    }

    private IReadOnlyList<ArkadeEintrag> Sortiert(IEnumerable<ArkadeEintrag> alle)
    {
        List<ArkadeEintrag> liste = [];
        foreach (var e in alle)
        {
            // stabil: hinter alle, die mindestens so gut sind
            var platz = liste.FindIndex(x => Besser(e.Wert, x.Wert));
            liste.Insert(platz < 0 ? liste.Count : platz, e);
        }
        return [.. liste.Take(Plaetze)];
    }

    /// <summary>Platz 1 bis 10, den dieser Wert bekaeme, oder 0, wenn er nicht in die Liste kommt.</summary>
    public int PlatzFuer(double wert)
    {
        var vor = Eintraege.Count(e => !Besser(wert, e.Wert));
        return vor < Plaetze ? vor + 1 : 0;
    }

    /// <summary>Traegt ein eigenes Ergebnis ein; <paramref name="datum"/> als Text (yyyy-MM-dd), damit der Test kein Datum braucht.</summary>
    /// <param name="zeit">Bei Punkte-Spielen die Zeit dazu (Sekunden), nur zum Zeigen; zaehlt nicht fuer den Platz.</param>
    public (ArkadeBestenliste Liste, ArkadeErgebnis Ergebnis) Eintragen(double wert, string datum, string name = EigenerName, double zeit = 0)
    {
        if (!(wert > 0) || double.IsInfinity(wert))
        {
            throw new ArgumentOutOfRangeException(nameof(wert), wert, "Ein Ergebnis muss groesser als 0 sein.");
        }
        var platz = PlatzFuer(wert);
        var neueBeste = EigenerBestwert <= 0 || Besser(wert, EigenerBestwert);
        var beste = neueBeste ? wert : EigenerBestwert;
        var liste = this with { Eintraege = Sortiert(Eintraege.Append(new ArkadeEintrag(name, wert, datum, Hier) { Zeit = zeit })), EigenerBestwert = beste };
        return (liste, new ArkadeErgebnis(wert, beste, platz, neueBeste));
    }

    /// <summary>Anzeige eines Werts: Zeit als m:ss (ab einer Stunde h:mm:ss), Punkte als ganze Zahl mit Tausenderpunkt.</summary>
    public static string Text(double wert, ArkadeWertung wertung)
    {
        if (wertung == ArkadeWertung.Punkte)
        {
            return Math.Round(wert).ToString("#,0", CultureInfo.GetCultureInfo("de-DE"));
        }
        var s = (long)Math.Floor(wert);
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }
}

/// <summary>
/// Misst, wie lange man fuer einen Abschnitt (Level) und fuer einen ganzen Durchlauf braucht (Weisung ARK-39 Punkt 1). Fehlversuche zaehlen mit:
/// jeder abgebrochene oder gescheiterte Versuch kommt zur Zeit des Abschnitts dazu, bis er geschafft ist. Die Pause zaehlt nicht (das Spiel
/// meldet nur Spielzeit).
/// <para>
/// Ein Durchlauf ist die feste Reihe der Abschnitte vom ersten bis zum letzten. Er beginnt, sobald man den ersten Abschnitt anfaengt und gerade
/// keiner laeuft (oder der laufende den ersten noch nicht geschafft hat). Es zaehlt nur die Zeit im jeweils naechsten Abschnitt der Reihe;
/// ein schon geschafftes Level noch einmal oder ein Bonuslevel dazwischen zaehlt nicht und bricht ihn auch nicht ab. Er bleibt ueber das
/// Beenden des Spiels hinweg erhalten.
/// </para>
/// </summary>
public sealed record ArkadeUhr
{
    /// <summary>Laufender Durchlauf: Index des naechsten Abschnitts der Reihe, -1 = keiner laeuft.</summary>
    public int Naechster { get; init; } = -1;

    /// <summary>Bisherige Zeit des laufenden Durchlaufs in Sekunden.</summary>
    public double Durchlauf { get; init; }

    /// <summary>Zeit der Fehlversuche je Abschnitt, der noch nicht geschafft ist.</summary>
    public IReadOnlyDictionary<string, double> Versuche { get; init; } = new Dictionary<string, double>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Rest { get; init; }

    /// <summary>Man faengt einen Abschnitt an (nicht beim Neuversuch desselben).</summary>
    public ArkadeUhr Anfangen(string abschnitt, IReadOnlyList<string> reihe) =>
        reihe.Count > 0 && abschnitt == reihe[0] && Naechster < 0 ? this with { Naechster = 0, Durchlauf = 0 } : this;

    /// <summary>Ein Versuch ist vorbei, ohne geschafft zu sein (gescheitert, neu begonnen, Level gewechselt, Spiel beendet).</summary>
    public ArkadeUhr Zaehlen(string abschnitt, double sekunden, IReadOnlyList<string> reihe) => sekunden <= 0 ? this : this with
    {
        Versuche = new Dictionary<string, double>(Versuche) { [abschnitt] = Versuche.GetValueOrDefault(abschnitt) + sekunden },
        Durchlauf = ImDurchlauf(abschnitt, reihe) ? Durchlauf + sekunden : Durchlauf,
    };

    /// <summary>
    /// Der Abschnitt ist geschafft, der letzte Versuch dauerte <paramref name="sekunden"/>. Ergebnis: Zeit des Abschnitts mit allen Fehlversuchen,
    /// und die Zeit des Durchlaufs, wenn er damit fertig ist (sonst null).
    /// </summary>
    public (ArkadeUhr Uhr, double Zeit, double? Durchlauf) Geschafft(string abschnitt, double sekunden, IReadOnlyList<string> reihe)
    {
        var zeit = Versuche.GetValueOrDefault(abschnitt) + sekunden;
        var versuche = new Dictionary<string, double>(Versuche);
        versuche.Remove(abschnitt);
        if (!ImDurchlauf(abschnitt, reihe))
        {
            return (this with { Versuche = versuche }, zeit, null);
        }
        var summe = Durchlauf + sekunden;
        return Naechster + 1 >= reihe.Count
            ? (this with { Versuche = versuche, Naechster = -1, Durchlauf = 0 }, zeit, summe)
            : (this with { Versuche = versuche, Naechster = Naechster + 1, Durchlauf = summe }, zeit, null);
    }

    private bool ImDurchlauf(string abschnitt, IReadOnlyList<string> reihe) => Naechster >= 0 && Naechster < reihe.Count && reihe[Naechster] == abschnitt;
}

/// <summary>
/// Die Datei <c>bestenliste.json</c> im Speicherort eines Arkade-Spiels: je Abschnitt eine Liste (Schluessel frei, z. B. Levelkennung, dazu
/// <see cref="DurchlaufSchluessel"/>) und die Uhr. Mit Formatnummer; eine neuere Nummer wird gelesen, ohne etwas zu verlieren (unbekannte
/// Felder bleiben), aber nie mit einer aelteren ueberschrieben. Eine kaputte Datei ist ein leerer Stand, kein Absturz.
/// </summary>
public sealed record ArkadeBestenstand
{
    public const int AktuellesFormat = 1;

    public const string Datei = "bestenliste.json", DurchlaufSchluessel = "durchlauf";

    public int Format { get; init; } = AktuellesFormat;

    public IReadOnlyDictionary<string, ArkadeBestenliste> Listen { get; init; } = new Dictionary<string, ArkadeBestenliste>();

    public ArkadeUhr Uhr { get; init; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Rest { get; init; }

    /// <summary>Eine Datei aus einer neueren Fassung: lesen ja, schreiben nein (sonst gingen ihre Angaben verloren).</summary>
    [JsonIgnore]
    public bool Neuer => Format > AktuellesFormat;

    private static readonly JsonSerializerOptions Art = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        NumberHandling = JsonNumberHandling.Strict,
    };

    /// <summary>Die Liste eines Abschnitts mit dem heutigen Bestwert des Spiels (neu angelegt oder angepasst).</summary>
    /// <param name="faktoren">Eigene Faktoren des Spiels, siehe <see cref="ArkadeBestenliste.Staffel"/>.</param>
    public ArkadeBestenliste Liste(string schluessel, double b, ArkadeWertung wertung, (double Erster, double Letzter)? faktoren = null) =>
        Listen.TryGetValue(schluessel, out var l) ? l.MitB(b, wertung, faktoren) : ArkadeBestenliste.Neu(b, wertung, faktoren);

    /// <summary>Gesamte Spielzeit in Sekunden ueber alle Versuche (Nico 27.12.2026, ARK-87), ohne Rangliste; aeltere Dateien beginnen bei 0.</summary>
    public double Spielzeit { get; init; }

    public ArkadeBestenstand Gespielt(double sekunden) => sekunden > 0 ? this with { Spielzeit = Spielzeit + sekunden } : this;

    /// <summary>Lange Dauer in Worten: <c>12 Min. 5 Sek.</c>, ab einer Stunde <c>3 Std. 7 Min.</c></summary>
    public static string Dauer(double sekunden)
    {
        var s = (long)Math.Floor(Math.Max(0, sekunden));
        return s >= 3600 ? $"{s / 3600} Std. {s / 60 % 60} Min." : $"{s / 60} Min. {s % 60} Sek.";
    }

    public ArkadeBestenstand Mit(string schluessel, ArkadeBestenliste liste) =>
        this with { Listen = new Dictionary<string, ArkadeBestenliste>(Listen) { [schluessel] = liste } };

    public string Schreiben() => Neuer ? throw new InvalidOperationException("Datei aus einer neueren Fassung wird nicht ueberschrieben.") : JsonSerializer.Serialize(this, Art);

    public static ArkadeBestenstand Lesen(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ArkadeBestenstand>(json, Art) is { Listen: not null, Uhr.Versuche: not null } s
                && s.Listen.Values.All(l => l is { Eintraege: not null } && l.Eintraege.All(e => e is { Name: not null, Datum: not null, Herkunft: not null }))
                ? s : new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}
