using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Welche Aufgaben „Neustart“ benutzt und was sie in jeder Lage tun. In einer Lage hat jede Taste nur eine Aufgabe (Weisung ARK-4): Die Aktion
/// schaltet am Pult das Licht ein, rutscht sonst am Boden und stampft in der Luft (Konzept Kapitel 7). Dass <see cref="Lauf"/> sich daran
/// haelt, pruefen die Tests; die Tasten selbst pruefen Tests und Eingabeprobe.
/// </summary>
public static class Steuerung
{
    /// <summary>Nico 24.12.2026: in diesem Spiel springt A, die Aktion liegt auf X.</summary>
    public static readonly IReadOnlyDictionary<string, string> Knoepfe = new Dictionary<string, string> { [ArkadeBelegung.Springen] = "A", [ArkadeBelegung.Handeln] = "X" };

    /// <summary>ARK-86: der rechte Daumen zielt; springen und handeln geht dabei auch mit den Zeigefingern.</summary>
    public static readonly IReadOnlyDictionary<string, string> Zusatz = new Dictionary<string, string> { [ArkadeBelegung.Springen] = "LB", [ArkadeBelegung.Handeln] = "LT" };

    private static readonly (string Aufgabe, string Was)[] Immer =
    [
        (ArkadeBelegung.Links, "links"), (ArkadeBelegung.Rechts, "rechts"), (ArkadeBelegung.Hoch, "hoch zielen"), (ArkadeBelegung.Springen, "springen"),
        (ArkadeBelegung.Schiessen, "schießen"), (ArkadeBelegung.Waffe, "Waffe wechseln"), (ArkadeBelegung.Pause, "Pause"),
        (ArkadeBelegung.StickLinks, "links"), (ArkadeBelegung.StickRechts, "rechts"),
        (ArkadeBelegung.ZielLinks, "nach links zielen"), (ArkadeBelegung.ZielRechts, "nach rechts zielen"), (ArkadeBelegung.ZielHoch, "nach oben zielen"), (ArkadeBelegung.ZielRunter, "nach unten zielen"),
    ];

    /// <summary>Lage, dazu je Aufgabe, was sie dort tut.</summary>
    public static readonly IReadOnlyList<(string Lage, IReadOnlyList<(string Aufgabe, string Was)> Aufgaben)> Lagen =
    [
        ("am Boden vor Pult, Kiste oder Schalter", [.. Immer, (ArkadeBelegung.Handeln, "einschalten")]),
        ("sonst am Boden", [.. Immer, (ArkadeBelegung.Handeln, "rutschen")]),
        ("in der Luft", [.. Immer, (ArkadeBelegung.Handeln, "stampfen")]),
        ("Pause offen", [(ArkadeBelegung.Pause, "weiterspielen"), (ArkadeBelegung.Zurueck, "weiterspielen")]),
    ];

    /// <summary>Doppelte Belegungen je Lage; <paramref name="womit"/> nennt die Tasten und Knoepfe einer Aufgabe.</summary>
    public static List<string> Doppelt(Func<string, IEnumerable<string>> womit) =>
        [.. Lagen.SelectMany(l => ArkadeBelegung.Doppelt(l.Aufgaben.Select(a => (a.Was, womit(a.Aufgabe)))).Select(d => $"{l.Lage}, {d}"))];
}
