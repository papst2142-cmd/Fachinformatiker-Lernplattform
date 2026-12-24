using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Reihenfolge der Level aus <c>level/reihe.json</c> des Pakets; je Kennung (z. B. <c>1-1</c>) eine Datei daneben.</summary>
public sealed record Reihe(IReadOnlyList<Welt> Welten)
{
    public IReadOnlyList<string> Alle => [.. Welten.SelectMany(w => w.Level)];

    public static Reihe Lesen(string json) => JsonSerializer.Deserialize<Reihe>(json, Json.Art) ?? throw new FormatException("reihe.json ist leer");
}

/// <param name="Licht">Dieser Teil der Stadt leuchtet nach dem letzten Level der Welt wieder.</param>
public sealed record Welt(string Name, IReadOnlyList<string> Level, string Licht = "");

/// <summary>Was in einem Level erreicht ist. <c>Karten</c> = Nummern der gefundenen Schluesselkarten im Level (0, 1, 2).</summary>
public sealed record LevelStand(bool Geschafft = false, float Bestzeit = 0, int Zellen = 0)
{
    public IReadOnlyList<int> Karten { get; init; } = [];
}

/// <summary>
/// Fortschritt des Spiels, nur auf diesem Geraet und getrennt vom Lernstand (Konzept Kapitel 8). Unveraenderlich: <see cref="Mit"/> liefert den
/// neuen Stand. Es geht nie etwas verloren, auch wenn man ein Level spaeter schlechter spielt.
/// </summary>
public sealed record Fortschritt
{
    public IReadOnlyDictionary<string, LevelStand> Level { get; init; } = new Dictionary<string, LevelStand>();

    /// <summary>Gefundene Waffen; man behaelt sie, auch fuer aeltere Level.</summary>
    public IReadOnlyList<int> Waffen { get; init; } = [];

    /// <summary>Zuletzt gespieltes Level.</summary>
    public string Zuletzt { get; init; } = "";

    public LevelStand Von(string kennung) => Level.TryGetValue(kennung, out var s) ? s : new();

    /// <summary>Spielbar ist das erste Level und jedes, vor dem alle geschafft sind.</summary>
    public bool Frei(Reihe reihe, string kennung) => reihe.Alle.TakeWhile(k => k != kennung).All(k => Von(k).Geschafft);

    /// <summary>Wo es weitergeht: das erste noch nicht geschaffte Level, sonst das zuletzt gespielte.</summary>
    public string Weiter(Reihe reihe) => reihe.Alle.FirstOrDefault(k => !Von(k).Geschafft) ?? (reihe.Alle.Contains(Zuletzt) ? Zuletzt : reihe.Alle[0]);

    public Fortschritt Mit(string kennung, Lauf l)
    {
        var alt = Von(kennung);
        var karten = l.Level.Dinge.Select((d, i) => (d, i)).Where(d => d.d.Art == "karte").Select((d, nr) => (nr, Da: l.DingFertig[d.i])).Where(k => k.Da).Select(k => k.nr);
        var neu = alt with
        {
            Geschafft = true,
            Bestzeit = alt.Geschafft ? Math.Min(alt.Bestzeit, l.Zeit) : l.Zeit,
            Zellen = Math.Max(alt.Zellen, l.AnzahlZellen),
            Karten = [.. alt.Karten.Union(karten).Order()],
        };
        return this with
        {
            Level = new Dictionary<string, LevelStand>(Level) { [kennung] = neu },
            Waffen = [.. Waffen.Union(Enumerable.Range(0, l.Werte.Waffen.Count).Where(l.HatWaffe)).Order()],
            Zuletzt = kennung,
        };
    }

    public string Schreiben() => JsonSerializer.Serialize(this, Json.Art);

    /// <summary>Eine kaputte Datei ist ein leerer Fortschritt, kein Absturz.</summary>
    public static Fortschritt Lesen(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Fortschritt>(json, Json.Art) is { Level: not null, Waffen: not null } f ? f : new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}
