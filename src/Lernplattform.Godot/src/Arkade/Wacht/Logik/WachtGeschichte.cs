namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Story-Schnipsel (Schritt 7, <c>daten/wacht_schnipsel.json</c>): Sammelstuecke, die die Geschichte langsam aufklaeren. Je Lauf kommt jeder
/// hoechstens einmal, und zwar in der Reihenfolge der Datei (sonst kaeme das Ende vor dem Anfang). In einem Abschnitt liegen rund viermal so viele
/// Tafeln wie Texte: die Texte verteilen sich gleichmaessig ueber alle zehn Dungeons (<see cref="Frei"/>), auf den Tafeln dazwischen ist die Schrift
/// verwittert (<see cref="Naechster"/> = null). Bis Testprogramm 6 kam auf jeder Tafel ein Text, und nach zwei Dungeons war alles gelesen (ARK-81 L4).
/// </summary>
public sealed class WachtGeschichte(IReadOnlyList<WachtGeschichte.Schnipsel> alle)
{
    public sealed record Schnipsel(string Id, int Abschnitt, string Titel, string Text, string Gewusst);

    private sealed record Datei(string Hinweis, Schnipsel[] Schnipsel);

    private readonly HashSet<string> _gelesen = [];

    public IReadOnlyList<Schnipsel> Alle => alle;

    public IReadOnlyCollection<string> Gelesen => _gelesen;

    /// <summary>Aus einem Spielstand: welche Texte dieser Lauf schon hatte (unbekannte fallen weg).</summary>
    public void Setzen(IEnumerable<string> gelesen)
    {
        _gelesen.Clear();
        _gelesen.UnionWith(gelesen.Where(g => alle.Any(s => s.Id == g)));
    }

    public static WachtGeschichte Lesen(string json)
    {
        var d = WachtJson.Lesen<Datei>(json);
        var doppelt = d.Schnipsel.GroupBy(s => s.Id).FirstOrDefault(g => g.Count() > 1);
        if (doppelt is not null) { throw new System.Text.Json.JsonException("Schnipsel doppelt: " + doppelt.Key); }
        return new WachtGeschichte(d.Schnipsel);
    }

    /// <summary>
    /// Wie viele Texte eines Abschnitts bis zu diesem Punkt gelesen sein duerfen: der erste sofort, der letzte kurz vor dem Boss. Wer Tafeln
    /// auslaesst, holt den Text an der naechsten Tafel nach.
    /// </summary>
    /// <param name="texte">Texte des Abschnitts.</param>
    /// <param name="fortschritt">0 = erster Raum des Abschnitts, 1 = Ende von Dungeon 10.</param>
    public static int Frei(int texte, double fortschritt) => Math.Clamp(1 + (int)(Math.Clamp(fortschritt, 0, 1) * texte), 0, texte);

    /// <summary>Wie weit der Held im Abschnitt ist: Dungeon 1 bis 10, darin der Anteil der besuchten Raeume.</summary>
    public static double Fortschritt(int dungeon, int besucht, int raeume) => (dungeon - 1 + ((besucht - 1) / (double)raeume)) / 10;

    /// <summary>Den naechsten ungelesenen Schnipsel des Abschnitts nehmen (und als gelesen merken), wenn er an dieser Stelle schon frei ist.</summary>
    public Schnipsel? Naechster(int abschnitt, double fortschritt)
    {
        var texte = alle.Where(x => x.Abschnitt == abschnitt).ToList();
        var gelesen = texte.Count(x => _gelesen.Contains(x.Id));
        if (gelesen >= Frei(texte.Count, fortschritt)) { return null; }
        var s = texte.First(x => !_gelesen.Contains(x.Id));
        _gelesen.Add(s.Id);
        return s;
    }

    /// <summary>Neuer Lauf: alles wieder ungelesen.</summary>
    public void Neu() => _gelesen.Clear();
}
