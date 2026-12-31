using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Reihenfolge der Level aus <c>level/reihe.json</c> des Pakets; je Kennung (z. B. <c>1-1</c>) eine Datei daneben.</summary>
public sealed record Reihe(IReadOnlyList<Welt> Welten)
{
    /// <summary>Der Weg durch das Spiel, ohne die Bonuslevel.</summary>
    public IReadOnlyList<string> Alle => [.. Welten.SelectMany(w => w.Level)];

    /// <summary>Dazu die Bonuslevel, jedes hinter seiner Welt.</summary>
    public IReadOnlyList<string> MitBonus => [.. Welten.SelectMany(w => w.Bonus.Length > 0 ? w.Level.Append(w.Bonus) : w.Level)];

    public Welt WeltVon(string kennung) => Welten.First(w => w.Bonus == kennung || w.Level.Contains(kennung));

    public static Reihe Lesen(string json) => JsonSerializer.Deserialize<Reihe>(json, Json.Art) ?? throw new FormatException("reihe.json ist leer");
}

/// <param name="Licht">Dieser Teil der Stadt leuchtet nach dem letzten Level der Welt wieder.</param>
/// <param name="Bonus">Kennung des Bonuslevels, frei ab <see cref="Fortschritt.KartenFuerBonus"/> Karten dieser Welt (drei Viertel); leer = keines.</param>
public sealed record Welt(string Name, IReadOnlyList<string> Level, string Licht = "", string Bonus = "");

/// <summary>Was in einem Level erreicht ist. <c>Karten</c> = Nummern der gefundenen Schluesselkarten im Level (0, 1, 2).</summary>
public sealed record LevelStand(bool Geschafft = false, float Bestzeit = 0, int Zellen = 0)
{
    public IReadOnlyList<int> Karten { get; init; } = [];

    /// <summary>Das Wissens-Tablet des Levels ist gefunden (aeltere Spielstaende: nein).</summary>
    public bool Wissen { get; init; }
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

    /// <summary>Schluesselkarten (Tablets) in jedem Level einer Welt ausser dem Bonuslevel.</summary>
    public const int KartenJeLevel = 3;

    /// <summary>
    /// So viele Schluesselkarten einer Welt oeffnen ihr Bonuslevel: drei Viertel, abgerundet (Konzept Kapitel 6: neun von zwoelf; Nico 25.12. 14:40
    /// zu JR-19: Welt 1 mit dem Wohnquartier elf von fuenfzehn). Das Finale hat keine Karten und zaehlt darum in seiner Welt nicht mit (ARK-89).
    /// </summary>
    public static int KartenFuerBonus(Welt w) => w.Level.Count(k => k != "Finale") * KartenJeLevel * 3 / 4;

    public int Karten(Welt w) => w.Level.Sum(k => Von(k).Karten.Count);

    /// <summary>
    /// Spielbar ist das erste Level und jedes, vor dem alle geschafft sind, dazu jedes schon geschaffte (vor dem Finale kamen spaeter zwei Welten dazu);
    /// ein Bonuslevel, sobald genug Karten seiner Welt gefunden sind.
    /// </summary>
    public bool Frei(Reihe reihe, string kennung) => Von(kennung).Geschafft || (reihe.WeltVon(kennung) is { } w && w.Bonus == kennung ? Karten(w) >= KartenFuerBonus(w) : reihe.Alle.TakeWhile(k => k != kennung).All(k => Von(k).Geschafft));

    /// <summary>Wo es weitergeht: das erste noch nicht geschaffte Level, sonst das zuletzt gespielte.</summary>
    public string Weiter(Reihe reihe) => reihe.Alle.FirstOrDefault(k => !Von(k).Geschafft) ?? (reihe.MitBonus.Contains(Zuletzt) ? Zuletzt : reihe.Alle[0]);

    /// <summary>
    /// Nur zum Nachlesen in der Pause (Nico zu JR-15: Tablet spaeter in Ruhe nachlesen, nach dem Level oder in der Pause): was der laufende Versuch
    /// schon gefunden hat, dazu. Geschafft, Bestzeit, Zellen und Waffen bleiben; gespeichert wird weiter erst im Ziel.
    /// </summary>
    public Fortschritt Gefunden(string kennung, Lauf l)
    {
        var alt = Von(kennung);
        var neu = alt with { Karten = [.. alt.Karten.Union(KartenVon(l)).Order()], Wissen = alt.Wissen || l.Wissen };
        return this with { Level = new Dictionary<string, LevelStand>(Level) { [kennung] = neu } };
    }

    private static IEnumerable<int> KartenVon(Lauf l) => l.Level.Dinge.Select((d, i) => (d, i)).Where(d => d.d.Art == "karte").Select((d, nr) => (nr, Da: l.DingFertig[d.i])).Where(k => k.Da).Select(k => k.nr);

    public Fortschritt Mit(string kennung, Lauf l)
    {
        var alt = Von(kennung);
        var karten = KartenVon(l);
        var neu = alt with
        {
            Geschafft = true,
            Bestzeit = alt.Geschafft ? Math.Min(alt.Bestzeit, l.Zeit) : l.Zeit,
            Zellen = Math.Max(alt.Zellen, l.AnzahlZellen),
            Karten = [.. alt.Karten.Union(karten).Order()],
            Wissen = alt.Wissen || l.Wissen,
        };
        return this with
        {
            Level = new Dictionary<string, LevelStand>(Level) { [kennung] = neu },
            Waffen = [.. Waffen.Union(Enumerable.Range(0, l.Werte.Waffen.Count).Where(l.HatWaffe)).Order()],
            Zuletzt = kennung,
        };
    }

    /// <summary>
    /// Stand der Levelnamen, in dem die Datei geschrieben ist: 0 = vor dem Wohnquartier (Testprogramm 9 und frueher), 1 = mit dem Wohnquartier als 1-3,
    /// 2 = mit den acht neuen Leveln (ARK-40/42, je Welt sieben). Aeltere Dateien haben das Feld nicht und lesen sich als 0.
    /// </summary>
    public int Stand { get; init; }

    /// <summary>Der Stand, den <see cref="Schreiben"/> vermerkt.</summary>
    public const int AktuellerStand = 2;

    public string Schreiben() => JsonSerializer.Serialize(this with { Stand = AktuellerStand }, Json.Art);

    /// <summary>Eine kaputte Datei ist ein leerer Fortschritt, kein Absturz. Ein aelterer Stand wird auf die heutigen Levelnamen gehoben.</summary>
    public static Fortschritt Lesen(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Fortschritt>(json, Json.Art) is { Level: not null, Waffen: not null } f ? Heben(f) : new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    /// <summary>
    /// Weisung ARK-27: das Wohnquartier kam als neues 1-3 dazu, die alten Level 1-3 und 1-4 hiessen danach 1-4 und 1-5 (Stand 1). Weisungen ARK-40/42:
    /// acht neue Level fuegten sich in die Nummern ein (Stand 2), die alten Level rueckten nach. Ein Spielstand von vorher gehoert darum zu den neuen
    /// Namen; sonst stuende ein nie gespieltes neues Level als geschafft da und ein Endgegner waere wieder zu.
    /// </summary>
    private static Fortschritt Heben(Fortschritt f)
    {
        if (f.Stand >= AktuellerStand)
        {
            return f;
        }
        static string Neu1(string k) => k switch { "1-3" => "1-4", "1-4" => "1-5", _ => k };
        static string Neu2(string k) => k switch
        {
            "1-3" => "1-4", "1-4" => "1-5", "1-5" => "1-7", "2-2" => "2-3", "2-3" => "2-5", "2-4" => "2-7", "3-2" => "3-3", "3-3" => "3-5", "3-4" => "3-7", _ => k,
        };
        string Neu(string k) => Neu2(f.Stand >= 1 ? k : Neu1(k));
        return f with { Level = f.Level.ToDictionary(e => Neu(e.Key), e => e.Value), Zuletzt = Neu(f.Zuletzt), Stand = AktuellerStand };
    }
}
