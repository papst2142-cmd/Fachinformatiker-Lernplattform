using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Wer etwas sagt und was. Die Zeitpunkte (nach welchem Ereignis, wie lange, Hologramm) stehen in der Level-Datei.</summary>
public sealed record SpruchText(string Wer, string Text);

/// <summary>Ein Wissens-Tablet: kurze Ueberschrift und hoechstens zwei Saetze.</summary>
public sealed record WissenText(string Titel, string Text);

/// <summary>Die Seite „Was wirklich geschah“ nach dem Schluss (Weisung ARK-25): Ueberschrift, die Absaetze der Zusammenfassung und am Ende die Moral.</summary>
public sealed record NachwortText(string Titel, IReadOnlyList<string> Absaetze, string Moral)
{
    /// <summary>Der ganze Text, wie er auf der Seite und im Einsatzbuch steht.</summary>
    public string Ganz => string.Join("\n\n", Absaetze.Append(Moral));
}

/// <summary>Alle Woerter eines Levels, in derselben Reihenfolge wie die Saetze und Geschichts-Tablets in seiner Level-Datei.</summary>
public sealed record LevelTexte
{
    public IReadOnlyList<SpruchText> Sprueche { get; init; } = [];
    public IReadOnlyList<string> Tablets { get; init; } = [];
    public WissenText? Wissen { get; init; }

    /// <summary>Eintrag ins Einsatzbuch am Ende einer Welt; leer = keiner.</summary>
    public string Einsatzbuch { get; init; } = "";

    /// <summary>
    /// Weisung ARK-92: „Start“ heisst auch ein Knopf am Controller, und kein Text im Spiel nennt eine Taste. Im Titel von 5-Bonus ist aber der Tag gemeint, an
    /// dem NULL zum ersten Mal lief. Ausgenommen ist nur diese ganze Zeichenkette, nur als Titel und nur in diesem Level, nie das Wort allein.
    /// </summary>
    public static bool TitelMeintKeineTaste(string kennung, string titel) => kennung == "5-Bonus" && titel == "5-Bonus Der erste Start";
}

/// <summary>
/// Alle Texte der Geschichte aus <c>texte.json</c> des Pakets (Weisung ARK-24): Titeltafel, Anfangs- und Schlussbilder, je Level Saetze,
/// Geschichts-Tablets, Wissen und Einsatzbuch, dazu das Wissen, das erst nach dem Schluss dazukommt. Die Level-Dateien enthalten keine Woerter,
/// eine Aenderung der Geschichte ist also nur ein Austausch dieser einen Datei.
/// </summary>
public sealed record Texte
{
    public string Titel { get; init; } = "";
    public IReadOnlyList<string> Anfang { get; init; } = [];
    public IReadOnlyList<string> Schluss { get; init; } = [];
    public IReadOnlyList<WissenText> NachSchluss { get; init; } = [];

    /// <summary>Erst nach dem Schluss zu lesen, danach im Einsatzbuch.</summary>
    public NachwortText Nachwort { get; init; } = new("", [], "");
    public IReadOnlyDictionary<string, LevelTexte> Level { get; init; } = new Dictionary<string, LevelTexte>();

    public LevelTexte Von(string kennung) => Level.TryGetValue(kennung, out var t) ? t : new();

    public static Texte Lesen(string json) => JsonSerializer.Deserialize<Texte>(json, Json.Art) ?? throw new FormatException("texte.json ist leer");

    /// <summary>Setzt die Woerter in das Level. Passt die Zahl nicht zur Level-Datei, ist das ein klarer Fehler statt eines stummen Satzes.</summary>
    public Level Einsetzen(string kennung, Level l)
    {
        var t = Von(kennung);
        var tablets = l.Dinge.Count(d => d.Art == "karte");
        var wissen = l.Dinge.Count(d => d.Art == "wissen");
        if (t.Sprueche.Count != l.Sprueche.Count || t.Tablets.Count != tablets || (t.Wissen is null ? 0 : 1) != wissen)
        {
            throw new FormatException($"texte.json passt nicht zu {kennung}: Saetze {t.Sprueche.Count}/{l.Sprueche.Count}, Tablets {t.Tablets.Count}/{tablets}, Wissen {(t.Wissen is null ? 0 : 1)}/{wissen}");
        }
        var nr = 0;
        return l with
        {
            Sprueche = [.. l.Sprueche.Select((s, i) => s with { Wer = t.Sprueche[i].Wer, Text = t.Sprueche[i].Text })],
            Dinge = [.. l.Dinge.Select(d => d.Art switch
            {
                "karte" => d with { Text = t.Tablets[nr++] },
                "wissen" => d with { Text = t.Wissen!.Text, Titel = t.Wissen.Titel },
                _ => d,
            })],
        };
    }
}
