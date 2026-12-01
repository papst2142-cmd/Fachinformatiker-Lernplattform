using System.Globalization;
using System.Reflection;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;

namespace Stadtbau.Core;

/// <summary>
/// S 0.70.0 (Weisung P12-497, Nico P12-504: Entwurf E497 frei, Antwort 2a zu P12-321): das Werkzeug zeigt im Reiter „Quests“
/// auch die Quests der Fachrichtungs-Pakete (FIAE, FIDP, FIDV), genau wie das Spiel sie spielt (Werkzeug = Spiel, 1:1).
/// Woher: das Werkzeug laedt die Pakete selbst von denselben Releases <c>vP…</c> wie die Lernplattform in seinen eigenen
/// Datenordner (<c>pakete/</c>, dieselbe Pruefung mit Pruefsumme, <see cref="PaketVerwaltung"/>), unabhaengig von einer
/// installierten Lernplattform. Gelesen wird der Abschnitt <c>spiel.json</c> mit demselben Leser wie im Spiel
/// (<see cref="FachrichtungsSpiel.Lesen"/>). Die Quests sind im Werkzeug nur lesbar (Aendern erst mit eigener Weisung).
/// </summary>
public static class FachrichtungsQuests
{
    /// <summary>Kuerzel in der Marke und im Filter (wie in der Lernplattform: FISI, FIAE, FIDP, FIDV).</summary>
    public static string Kuerzel(string fachrichtung) => fachrichtung switch
    {
        "si" => "FISI",
        "ae" => "FIAE",
        "dpa" => "FIDP",
        "dv" => "FIDV",
        _ => fachrichtung,
    };

    /// <summary>Name der Fachrichtung (wie in der Lernplattform).</summary>
    public static string Name(string fachrichtung) => fachrichtung switch
    {
        "si" => "Systemintegration",
        "ae" => "Anwendungsentwicklung",
        "dpa" => "Daten- und Prozessanalyse",
        "dv" => "Digitale Vernetzung",
        _ => fachrichtung,
    };

    /// <summary>Die Fachrichtungen des Filters in fester Reihenfolge.</summary>
    public static readonly IReadOnlyList<string> Filter = [Spielstaende.Fisi, .. FachrichtungsSpiel.Fachrichtungen];

    /// <summary>
    /// Version der Lernplattform, deren Kern das Werkzeug mitbringt (Paketversion wie <c>1.0.0-a.1.34.0</c>): ein Paket, das eine
    /// neuere Lernplattform braucht, lehnt das Werkzeug genauso ab wie diese.
    /// </summary>
    public static string App { get; } = typeof(FachrichtungsSpiel).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(m => m.Key == "PaketVersion")?.Value ?? "";

    /// <summary>Ablage der Pakete im Datenordner des Werkzeugs (<c>pakete/</c>).</summary>
    public static PaketAblage Ablage(string datenordner) => new(datenordner);

    /// <summary>
    /// Die geladenen, gueltigen Abschnitte <c>spiel</c> (je Fachrichtung hoechstens einer, Reihenfolge FIAE, FIDP, FIDV) und die
    /// Gruende fuer Pakete, die nicht genommen werden. Liest nur den Datenordner (geht ohne Netz, nie eine Ausnahme).
    /// </summary>
    public static (List<FachrichtungsSpiel.Abschnitt> Abschnitte, List<string> Gruende) Lesen(PaketAblage ablage, string app)
    {
        var abschnitte = new List<FachrichtungsSpiel.Abschnitt>();
        var gruende = new List<string>();
        var geladen = ablage.Liste(app);
        foreach (var fr in FachrichtungsSpiel.Fachrichtungen)
        {
            if (geladen.FirstOrDefault(g => g.Kennung == FachrichtungsPaket.Kennung(fr)) is not { } g)
            {
                continue;
            }
            if (g.Grund is not null || g.Lernen is null)
            {
                gruende.Add(Kuerzel(fr) + ": " + (g.Grund ?? Texte.FrPaketUngueltig));
                continue;
            }
            var datei = Path.Combine(ablage.Ordner, g.Kennung, g.Stand.ToString(CultureInfo.InvariantCulture), FachrichtungsSpiel.Datei);
            byte[] bytes;
            try
            {
                if (!File.Exists(datei))
                {
                    continue;
                }
                bytes = File.ReadAllBytes(datei);
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException)
            {
                gruende.Add(Kuerzel(fr) + ": " + x.Message);
                continue;
            }
            var (abschnitt, fehler) = FachrichtungsSpiel.Lesen(bytes, fr);
            if (abschnitt is null)
            {
                gruende.Add(Kuerzel(fr) + ": " + string.Join("; ", fehler));
                continue;
            }
            abschnitte.Add(abschnitt);
        }
        return (abschnitte, gruende);
    }

    /// <summary>
    /// Sucht neue Staende der Fachrichtungs-Pakete FIAE, FIDP, FIDV und laedt sie (aelterer oder kein Stand im Datenordner).
    /// Ergebnis: Kuerzel der geladenen Pakete und Gruende (kein Netz, Paket fehlerhaft). Nie eine Ausnahme ausser Abbruch.
    /// </summary>
    public static async Task<(List<string> Geladen, List<string> Gruende)> AktualisierenAsync(PaketVerwaltung verwaltung, CancellationToken abbruch)
    {
        var geladen = new List<string>();
        var gruende = new List<string>();
        await verwaltung.SuchenAsync(abbruch).ConfigureAwait(false);
        if (verwaltung.SuchFehler is { } suchFehler)
        {
            gruende.Add(suchFehler);
            return (geladen, gruende);
        }
        var staende = verwaltung.Ablage.Liste(FachrichtungsQuests.App).ToDictionary(g => g.Kennung, g => g.Grund is null ? g.Stand : 0, StringComparer.Ordinal);
        foreach (var fr in FachrichtungsSpiel.Fachrichtungen)
        {
            var kennung = FachrichtungsPaket.Kennung(fr);
            var angebot = verwaltung.Angebote.Where(a => a.Kennung == kennung).MaxBy(a => a.Stand);
            if (angebot is null || angebot.Stand <= staende.GetValueOrDefault(kennung))
            {
                continue;
            }
            if (await verwaltung.LadenAsync(angebot, null, abbruch).ConfigureAwait(false) is { } grund)
            {
                gruende.Add(Kuerzel(fr) + ": " + grund);
            }
            else
            {
                geladen.Add(Kuerzel(fr) + " Stand " + angebot.Stand.ToString(CultureInfo.InvariantCulture));
            }
        }
        return (geladen, gruende);
    }

    /// <summary>Anzahl je Marke (FISI zaehlt mit den gemeinsamen, so ergibt die Summe alle Quests), Reihenfolge des Filters.</summary>
    public static List<(string Fachrichtung, int Anzahl)> Zaehlen(IEnumerable<QuestDaten.Quest> quests)
    {
        var liste = quests.ToList();
        return [.. Filter.Select(fr => (fr, fr == Spielstaende.Fisi
            ? liste.Count(q => q.Fachrichtung is Spielstaende.Fisi or QuestDaten.AlleFachrichtungen)
            : liste.Count(q => q.Fachrichtung == fr)))];
    }
}
