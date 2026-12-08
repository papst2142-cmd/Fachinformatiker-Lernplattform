using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>Ein Vorgang der Projektplanung: Kennung (A, B, C1 ...), Name, Dauer, Vorgaenger.</summary>
public sealed record EchtVorgang(string Id, string Name, int Dauer, IReadOnlyList<string> Vor);

/// <summary>Zeitwerte eines Vorgangs, vom Programm gerechnet (Start bei 0).</summary>
public sealed record EchtZeiten(int Faz, int Fez, int Saz, int Sez, int Gp, int Fp)
{
    public bool Kritisch => Gp == 0;

    public int Wert(string feld) => feld switch
    {
        "faz" => Faz,
        "fez" => Fez,
        "saz" => Saz,
        "sez" => Sez,
        "gp" => Gp,
        "fp" => Fp,
        _ => throw new ArgumentOutOfRangeException(nameof(feld), feld, null),
    };
}

/// <summary>
/// Antwortform "netzplan" (Format 7, Format-Blatt L-A-01 Abschnitt 6.2): Vorgangsliste, Einheit, Modus ("zeichnen" = Knoten und
/// Pfeile selbst setzen, "werte" = Netz vorgegeben), einzutragende Felder, vorgegebene Werte ("A.faz") und Punkte.
/// </summary>
public sealed record EchtProjektnetz(string Einheit, string Modus, IReadOnlyList<EchtVorgang> Vorgaenge, IReadOnlyList<string> Felder,
    IReadOnlyList<string> Vorgegeben, int PunktePfeile, int PunkteWerte, int PunktePfad)
{
    public int Punkte => PunktePfeile + PunkteWerte + PunktePfad;

    /// <summary>Zeitwerte je Vorgang (Vorwaerts- und Rueckwaertsrechnung; freier Puffer gegen den fruehesten Nachfolger).</summary>
    public IReadOnlyDictionary<string, EchtZeiten> Zeiten => EchtProjektnetzRechnung.Rechnen(Vorgaenge);

    /// <summary>Offene Felder ("A.faz" ...), die man eintraegt.</summary>
    public IReadOnlyList<string> Offen => Vorgaenge.SelectMany(v => Felder.Select(f => v.Id + "." + f)).Where(f => !Vorgegeben.Contains(f)).ToList();
}

/// <summary>Lesen, Pruefen, Rechnen und Bewerten der Antwortform "netzplan".</summary>
public static class EchtProjektnetzRechnung
{
    public const string Form = "netzplan";
    public static readonly IReadOnlyList<string> AlleFelder = ["faz", "fez", "saz", "sez", "gp", "fp"];
    private static readonly Regex IdMuster = new("^[A-Z][0-9]?$", RegexOptions.CultureInvariant);

    public static EchtProjektnetz Lesen(JsonObject a, string wo)
    {
        var einheit = Text(a["einheit"]) is { Length: > 0 } e ? e : throw new EchtLadefehler(wo + ": \"einheit\" fehlt (z. B. Tage)");
        var modus = Text(a["modus"]) ?? "";
        if (modus is not ("zeichnen" or "werte"))
        {
            throw new EchtLadefehler(wo + ": \"modus\" ist \"zeichnen\" oder \"werte\"");
        }
        if (a["vorgaenge"] is not JsonArray liste || liste.Count is < 3 or > 12 || liste.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(wo + ": 3 bis 12 Vorgänge");
        }
        var vorgaenge = liste.Cast<JsonObject>().Select(v =>
        {
            var id = Text(v["id"]) ?? "";
            if (!IdMuster.IsMatch(id))
            {
                throw new EchtLadefehler(wo + ": Vorgang \"" + id + "\": Kennung wie A oder C1");
            }
            var dauer = v["dauer"] is JsonValue d && d.GetValueKind() == JsonValueKind.Number && d.TryGetValue<int>(out var x) && x is >= 1 and <= 99 ? x
                : throw new EchtLadefehler(wo + ": Vorgang " + id + ": \"dauer\" muss eine ganze Zahl von 1 bis 99 sein");
            var vor = v["vor"] is JsonArray l ? l.Select(y => Text(y) ?? throw new EchtLadefehler(wo + ": Vorgang " + id + ": \"vor\" enthält etwas anderes als Text")).ToList()
                : throw new EchtLadefehler(wo + ": Vorgang " + id + ": \"vor\" fehlt (leere Liste beim Anfang)");
            return new EchtVorgang(id, Text(v["name"]) is { Length: > 0 } n ? n : throw new EchtLadefehler(wo + ": Vorgang " + id + " ohne Namen"), dauer, vor);
        }).ToList();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (vorgaenge.FirstOrDefault(v => !ids.Add(v.Id)) is { } doppelt)
        {
            throw new EchtLadefehler(wo + ": Vorgang " + doppelt.Id + " doppelt");
        }
        foreach (var v in vorgaenge)
        {
            if (v.Vor.FirstOrDefault(x => !ids.Contains(x) || x == v.Id) is { } fremd)
            {
                throw new EchtLadefehler(wo + ": Vorgang " + v.Id + ": Vorgänger " + fremd + " gibt es nicht");
            }
            if (v.Vor.Distinct(StringComparer.Ordinal).Count() != v.Vor.Count)
            {
                throw new EchtLadefehler(wo + ": Vorgang " + v.Id + ": Vorgänger doppelt");
            }
        }
        if (Reihenfolge(vorgaenge) is null)
        {
            throw new EchtLadefehler(wo + ": die Vorgänge bilden einen Kreis");
        }
        var anfang = vorgaenge.Where(v => v.Vor.Count == 0).ToList();
        var ende = vorgaenge.Where(v => vorgaenge.All(w => !w.Vor.Contains(v.Id))).ToList();
        if (anfang.Count != 1 || ende.Count != 1)
        {
            throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture,
                $"{wo}: der Netzplan braucht genau einen Anfang und ein Ende (hier {anfang.Count} und {ende.Count})"));
        }
        var felder = a["felder"] is JsonArray fl ? fl.Select(f => Text(f) ?? "").ToList() : [.. AlleFelder];
        if (felder.Count == 0 || felder.Any(f => !AlleFelder.Contains(f)) || felder.Distinct().Count() != felder.Count)
        {
            throw new EchtLadefehler(wo + ": \"felder\" nur aus faz, fez, saz, sez, gp, fp, jedes einmal");
        }
        var vorgegeben = a["vorgegeben"] is JsonArray vl ? vl.Select(f => Text(f) ?? "").ToList() : [];
        if (vorgegeben.FirstOrDefault(f => f.Split('.') is not [var i, var g] || !ids.Contains(i) || !felder.Contains(g)) is { } falsch)
        {
            throw new EchtLadefehler(wo + ": vorgegebenes Feld \"" + falsch + "\" passt nicht (z. B. \"A.faz\")");
        }
        var pfeile = Ganz(a["punkte_pfeile"], wo, "punkte_pfeile", 0);
        var werte = Ganz(a["punkte_werte"], wo, "punkte_werte", 1);
        var pfad = Ganz(a["punkte_pfad"], wo, "punkte_pfad", 0);
        if (modus == "werte" && pfeile != 0)
        {
            throw new EchtLadefehler(wo + ": im Modus \"werte\" ist das Netz vorgegeben, \"punkte_pfeile\" muss 0 sein");
        }
        if (modus == "zeichnen" && pfeile == 0)
        {
            throw new EchtLadefehler(wo + ": im Modus \"zeichnen\" braucht es Punkte für die Pfeile");
        }
        var netz = new EchtProjektnetz(einheit, modus, vorgaenge, felder, vorgegeben, pfeile, werte, pfad);
        if (netz.Offen.Count == 0)
        {
            throw new EchtLadefehler(wo + ": kein Feld bleibt zum Eintragen offen");
        }
        return netz;
    }

    /// <summary>Zeitwerte aller Vorgaenge (FAZ ab 0; Projektende = groesster FEZ).</summary>
    public static IReadOnlyDictionary<string, EchtZeiten> Rechnen(IReadOnlyList<EchtVorgang> vorgaenge)
    {
        var folge = Reihenfolge(vorgaenge) ?? throw new InvalidOperationException("Kreis im Netzplan");
        var faz = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var v in folge)
        {
            faz[v.Id] = v.Vor.Count == 0 ? 0 : v.Vor.Max(x => faz[x] + vorgaenge.First(w => w.Id == x).Dauer);
        }
        var ende = vorgaenge.Max(v => faz[v.Id] + v.Dauer);
        var sez = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var v in Enumerable.Reverse(folge))
        {
            var nach = vorgaenge.Where(w => w.Vor.Contains(v.Id)).ToList();
            sez[v.Id] = nach.Count == 0 ? ende : nach.Min(w => sez[w.Id] - w.Dauer);
        }
        return vorgaenge.ToDictionary(v => v.Id, v =>
        {
            var fez = faz[v.Id] + v.Dauer;
            var nach = vorgaenge.Where(w => w.Vor.Contains(v.Id)).ToList();
            var fp = (nach.Count == 0 ? ende : nach.Min(w => faz[w.Id])) - fez;
            return new EchtZeiten(faz[v.Id], fez, sez[v.Id] - v.Dauer, sez[v.Id], sez[v.Id] - fez, fp);
        }, StringComparer.Ordinal);
    }

    /// <summary>
    /// Bewertung (automatisch, Weisung L-09 Antwort 4a): Werte anteilig (richtige offene Felder, abgerundet), Pfeile anteilig
    /// (richtige minus falsche, nicht unter 0, abgerundet), kritischer Pfad ganz oder gar nicht.
    /// </summary>
    public static int Bewerten(EchtProjektnetz netz, IReadOnlyDictionary<string, string> eingaben, IReadOnlyCollection<(string Von, string Nach)> pfeile,
        IReadOnlyCollection<string> kritisch)
    {
        var zeiten = netz.Zeiten;
        var offen = netz.Offen;
        var richtig = offen.Count(f =>
        {
            var (id, feld) = (f.Split('.')[0], f.Split('.')[1]);
            return eingaben.TryGetValue(f, out var e) && int.TryParse(e.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var w)
                && w == zeiten[id].Wert(feld);
        });
        var punkte = netz.PunkteWerte * richtig / offen.Count;
        if (netz.Modus == "zeichnen")
        {
            var soll = netz.Vorgaenge.SelectMany(v => v.Vor.Select(x => (x, v.Id))).ToHashSet();
            var gut = pfeile.Distinct().Count(soll.Contains);
            var schlecht = pfeile.Distinct().Count(p => !soll.Contains(p));
            punkte += netz.PunktePfeile * Math.Max(0, gut - schlecht) / soll.Count;
        }
        var pfad = zeiten.Where(z => z.Value.Kritisch).Select(z => z.Key).ToHashSet(StringComparer.Ordinal);
        if (pfad.SetEquals(kritisch))
        {
            punkte += netz.PunktePfad;
        }
        return punkte;
    }

    /// <summary>Topologische Reihenfolge; null bei einem Kreis.</summary>
    private static List<EchtVorgang>? Reihenfolge(IReadOnlyList<EchtVorgang> vorgaenge)
    {
        var fertig = new HashSet<string>(StringComparer.Ordinal);
        var folge = new List<EchtVorgang>();
        while (folge.Count < vorgaenge.Count)
        {
            var naechster = vorgaenge.FirstOrDefault(v => !fertig.Contains(v.Id) && v.Vor.All(fertig.Contains));
            if (naechster is null)
            {
                return null;
            }
            fertig.Add(naechster.Id);
            folge.Add(naechster);
        }
        return folge;
    }

    private static int Ganz(JsonNode? k, string wo, string name, int min) =>
        k is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<int>(out var i) && i >= min ? i
            : throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: \"{name}\" muss eine ganze Zahl ab {min} sein"));

    private static string? Text(JsonNode? k) => k is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
