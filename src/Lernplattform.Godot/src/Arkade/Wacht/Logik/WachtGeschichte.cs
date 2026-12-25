namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Story-Schnipsel (Schritt 7, <c>daten/wacht_schnipsel.json</c>): Sammelstuecke, die die Geschichte langsam aufklaeren. Je Lauf kommt jeder
/// hoechstens einmal, und zwar in der Reihenfolge der Datei (sonst kaeme das Ende vor dem Anfang). Sind die Schnipsel des Abschnitts alle gelesen,
/// ist die Schrift verwittert (<see cref="Naechster"/> = null).
/// </summary>
public sealed class WachtGeschichte(IReadOnlyList<WachtGeschichte.Schnipsel> alle)
{
    public sealed record Schnipsel(string Id, int Abschnitt, string Titel, string Text, string Gewusst);

    private sealed record Datei(string Hinweis, Schnipsel[] Schnipsel);

    private readonly HashSet<string> _gelesen = [];

    public IReadOnlyList<Schnipsel> Alle => alle;

    public IReadOnlyCollection<string> Gelesen => _gelesen;

    public static WachtGeschichte Lesen(string json)
    {
        var d = WachtJson.Lesen<Datei>(json);
        var doppelt = d.Schnipsel.GroupBy(s => s.Id).FirstOrDefault(g => g.Count() > 1);
        if (doppelt is not null) { throw new System.Text.Json.JsonException("Schnipsel doppelt: " + doppelt.Key); }
        return new WachtGeschichte(d.Schnipsel);
    }

    /// <summary>Den naechsten ungelesenen Schnipsel des Abschnitts nehmen (und als gelesen merken).</summary>
    public Schnipsel? Naechster(int abschnitt)
    {
        var s = alle.FirstOrDefault(x => x.Abschnitt == abschnitt && !_gelesen.Contains(x.Id));
        if (s is not null) { _gelesen.Add(s.Id); }
        return s;
    }

    /// <summary>Neuer Lauf: alles wieder ungelesen.</summary>
    public void Neu() => _gelesen.Clear();
}
