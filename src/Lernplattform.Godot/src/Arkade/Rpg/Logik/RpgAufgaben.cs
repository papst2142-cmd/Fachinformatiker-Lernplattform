namespace Lernplattform.GodotTeil.Arkade.Rpg;

/// <summary>Was man in „Laternenwacht“ in welcher Lage tun kann, mit den Aufgaben aus <see cref="ArkadeBelegung"/>. Damit wird geprueft, dass jede Taste je Lage nur eines tut.</summary>
public static class RpgAufgaben
{
    public static readonly IReadOnlyList<(string Lage, IReadOnlyList<(string Was, string Aufgabe)> Aufgaben)> Lagen =
    [
        ("im Kampf",
        [
            ("nach links gehen", ArkadeBelegung.Links), ("nach links gehen", ArkadeBelegung.StickLinks), ("nach rechts gehen", ArkadeBelegung.Rechts), ("nach rechts gehen", ArkadeBelegung.StickRechts),
            ("nach oben gehen", ArkadeBelegung.Hoch), ("nach oben gehen", ArkadeBelegung.StickHoch), ("nach unten gehen", ArkadeBelegung.Runter), ("nach unten gehen", ArkadeBelegung.StickRunter),
            ("nach links zielen", ArkadeBelegung.ZielLinks), ("nach rechts zielen", ArkadeBelegung.ZielRechts), ("nach oben zielen", ArkadeBelegung.ZielHoch), ("nach unten zielen", ArkadeBelegung.ZielRunter),
            ("schießen", ArkadeBelegung.Schiessen), ("ausweichen", ArkadeBelegung.Ausweichen), ("Krieger rufen", ArkadeBelegung.Kraft1), ("heilen", ArkadeBelegung.Laterne), ("Pause", ArkadeBelegung.Pause),
        ]),
        ("in der Pause", [("weiterspielen", ArkadeBelegung.Pause), ("weiterspielen", ArkadeBelegung.Zurueck), ("Knopf druecken", "ui_accept"), ("Knopf darueber", "ui_up"), ("Knopf darunter", "ui_down")]),
    ];

    /// <summary>Tasten und Knoepfe mit zwei Aufgaben in derselben Lage; leer = in Ordnung.</summary>
    /// <param name="womit">Aufgabe zu den Tasten, die sie ausloesen.</param>
    public static List<string> Doppelt(Func<string, IEnumerable<string>> womit) =>
        [.. Lagen.SelectMany(l => ArkadeBelegung.Doppelt(l.Aufgaben.Select(a => (a.Was, womit(a.Aufgabe)))).Select(d => $"{l.Lage}, {d}"))];
}
