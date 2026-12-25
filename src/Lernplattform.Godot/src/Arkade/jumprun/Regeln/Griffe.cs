namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Gespeicherte Eingaben eines ganzen Durchlaufs: je Zehntelsekunde ein Zeichen. Die Suche der Tests schreibt sie, Tests und Proben spielen sie ab.</summary>
public static class Griffe
{
    /// <summary>Rechenschritte je Zeichen.</summary>
    public const int Schritte = 12;

    /// <summary>0 bis 5 = rechts, stehen, links, je ohne und mit Springen; 6 = rechts mit Aktion (rutschen), 7 = Aktion im Stand (stampfen).</summary>
    private static readonly (float X, bool Sprung, bool Aktion)[] Alle =
        [(1, false, false), (1, true, false), (0, false, false), (0, true, false), (-1, false, false), (-1, true, false), (1, false, true), (0, false, true)];

    public static int Anzahl(Level l) => l.Stampfen ? Alle.Length : l.Rutschen ? Alle.Length - 1 : 6;

    /// <summary>Eingabe im Schritt <paramref name="i"/> des Zeichens; steht etwas davor, wird die Aktion von selbst gedrueckt.</summary>
    public static Eingabe Lesen(Lauf l, int griff, int i, bool schiessen = true)
    {
        var (x, sprung, aktion) = Alle[griff];
        return new(x, false, sprung, schiessen, (l.DingHier() >= 0 && i % 2 == 0) || (aktion && i > 0), false);
    }
}
