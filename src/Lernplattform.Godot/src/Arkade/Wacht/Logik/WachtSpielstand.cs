using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Alles, was der Held bei sich hat, zum Speichern (<see cref="WachtBesitz.Merken"/>, <see cref="WachtBesitz.Aus"/>).</summary>
public sealed record WachtBesitzstand(WachtFund?[] Fach, WachtFund[] Getragen, int[] Steine, WachtStein?[] Schwert, WachtStein?[] Laterne, int Asche, WachtStaerkung Staerkung, int Abschnitt);

/// <summary>
/// Wo ein Lauf steht: der Dungeon (aus der Startzahl wieder derselbe), der Raum und die Tuer, durch die man hereinkam, was schon erledigt ist, und der
/// Held mit Leben, Seelen und Besitz.
/// </summary>
/// <param name="Raum">Nummer des Raums, -1 = Anfang des Dungeons.</param>
/// <param name="Geraeumt">Raeume ohne Gegner; die anderen fuellen sich beim Betreten wieder, wie beim Wechsel durch die Tuer.</param>
/// <param name="Erledigt">Raum zu den Dingen, die dort schon geoeffnet oder aufgehoben sind.</param>
/// <param name="BossLeben">So viel Leben hat ein angeschlagener Boss noch (0 = unberuehrt).</param>
/// <param name="Sekunden">Spielzeit in diesem Dungeon, sie laeuft beim Weiterspielen weiter.</param>
public sealed record WachtLaufstand(int Startzahl, int Abschnitt, int Nummer, int Raum, int Eingang, int[] Geraeumt, int[] Besucht, Dictionary<int, int> Uebrig,
    Dictionary<int, int[]> Erledigt, double Sekunden, int Leben, int Seelen, int Besiegt, WachtBesitzstand Besitz, string[] Gelesen, int BossLeben = 0)
{
    [JsonIgnore]
    public string Schluessel => WachtZeiten.Schluessel(Abschnitt, Nummer);

    /// <summary>Derselbe Dungeon von vorn, mit allem, was der Held beim Betreten hatte.</summary>
    public WachtLaufstand VonVorn() => this with { Raum = -1, Eingang = 0, Geraeumt = [], Besucht = [], Uebrig = [], Erledigt = [], Sekunden = 0, BossLeben = 0 };

    internal bool Gueltig => Startzahl >= 0 && Abschnitt is >= 0 and <= 2 && Nummer is >= 1 and <= 10 && Leben > 0 && Seelen >= 0 && Sekunden >= 0
        && Geraeumt is not null && Besucht is not null && Uebrig is not null && Erledigt is not null && Gelesen is not null
        && Besitz is { Fach.Length: WachtBesitz.Faecher, Getragen: not null, Schwert.Length: WachtBesitz.Fassungen, Laterne.Length: WachtBesitz.Fassungen, Steine: not null, Staerkung: not null, Asche: >= 0 };
}

/// <summary>
/// Der Spielstand (<c>stand.json</c>), Nico 28.12.2026: dort wieder einsteigen, wo man war, und jeden Dungeon waehlen, den man schon erreicht hat.
/// <c>Jetzt</c> ist der laufende Stand (null = keiner), <c>Anfaenge</c> je erreichtem Dungeon, wie man ihn zuletzt betreten hat. Darum ist er beim
/// Wiederkommen so schwer wie damals, und die Bestzeiten bleiben vergleichbar.
/// </summary>
public sealed record WachtSpielstand(int Fassung, WachtLaufstand? Jetzt, IReadOnlyDictionary<string, WachtLaufstand> Anfaenge)
{
    public const int DieseFassung = 1;

    public static readonly WachtSpielstand Leer = new(DieseFassung, null, new Dictionary<string, WachtLaufstand>());

    private static readonly JsonSerializerOptions Art = new() { IgnoreReadOnlyProperties = true };

    /// <summary>Ein Stand aus einem neueren Spiel: nicht lesbar und darum auch nie zu ueberschreiben.</summary>
    [JsonIgnore]
    public bool Fremd => Fassung > DieseFassung;

    public bool Erreicht(string schluessel) => Anfaenge.ContainsKey(schluessel);

    public WachtSpielstand Mit(WachtLaufstand jetzt, bool anfang) => this with
    {
        Jetzt = jetzt, Anfaenge = anfang ? new Dictionary<string, WachtLaufstand>(Anfaenge) { [jetzt.Schluessel] = jetzt.VonVorn() } : Anfaenge,
    };

    public string Schreiben() => JsonSerializer.Serialize(this, Art);

    /// <summary>Fehlende oder kaputte Datei = kein Stand; ein einzelner kaputter Anfang faellt allein weg.</summary>
    public static WachtSpielstand Lesen(string? json)
    {
        if (json is not { Length: > 0 }) { return Leer; }
        try
        {
            using var d = JsonDocument.Parse(json);
            if (d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty(nameof(Fassung), out var f) && f.TryGetInt32(out var nr) && nr > DieseFassung) { return Leer with { Fassung = nr }; }
            if (JsonSerializer.Deserialize<WachtSpielstand>(json, Art) is not { Anfaenge: not null } s) { return Leer; }
            return s with { Jetzt = s.Jetzt is { Gueltig: true } j ? j : null, Anfaenge = s.Anfaenge.Where(a => a.Value is { Gueltig: true } && a.Value.Schluessel == a.Key).ToDictionary(a => a.Key, a => a.Value) };
        }
        catch (JsonException) { return Leer; }
    }
}
