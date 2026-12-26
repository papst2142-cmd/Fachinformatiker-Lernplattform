namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Gespeicherte Eingaben eines ganzen Durchlaufs: je Zehntelsekunde ein Zeichen. Die Suche der Tests schreibt sie, Tests und Proben spielen sie ab.</summary>
public static class Griffe
{
    /// <summary>Rechenschritte je Zeichen.</summary>
    public const int Schritte = 12;

    /// <summary>0 bis 5 = rechts, stehen, links, je ohne und mit Springen; 6 = rechts mit Aktion (rutschen), 7 = Aktion im Stand (stampfen).</summary>
    private static readonly (float X, bool Sprung, bool Aktion)[] Alle =
        [(1, false, false), (1, true, false), (0, false, false), (0, true, false), (-1, false, false), (-1, true, false), (1, false, true), (0, false, true)];

    /// <summary>Steht dieses Zeichen vorn, wird im ganzen Durchlauf nicht geschossen: abgeschossene Gegner bleiben als Huelle liegen, mit Schuessen kaeme die Figur anders voran.</summary>
    public const char OhneSchiessen = '-';

    /// <summary>Gespeicherter Durchlauf: seine Griffe und ob dabei geschossen wird.</summary>
    public static (string Folge, bool Schiessen) Gespeichert(string text) => text.Trim() is var t && t.StartsWith(OhneSchiessen) ? (t[1..], false) : (t, true);

    public static int Anzahl(Level l) => l.Stampfen ? Alle.Length : l.Rutschen ? Alle.Length - 1 : 6;

    /// <summary>Eingabe im Schritt <paramref name="i"/> des Zeichens; steht etwas davor, wird die Aktion von selbst gedrueckt.</summary>
    /// <param name="wechseln">Vor einer morschen Wand die Waffe nehmen, die sie bricht.</param>
    public static Eingabe Lesen(Lauf l, int griff, int i, bool schiessen = true, bool wechseln = true)
    {
        var (x, sprung, aktion) = Alle[griff];
        return new(x, false, sprung, schiessen, (l.DingHier() >= 0 && i % 2 == 0) || (aktion && i > 0), wechseln && i % 2 == 0 && Wechseln(l));
    }

    /// <summary>Vor einer morschen Wand wechseln, bis die Waffe in der Hand sie bricht; sonst bleibt sie, wie sie ist.</summary>
    private static bool Wechseln(Lauf l)
    {
        if (l.WaffeNr < 0 || l.Werte.Waffen[l.WaffeNr].Bricht || !Enumerable.Range(0, l.Werte.Waffen.Count).Any(w => l.HatWaffe(w) && l.Werte.Waffen[w].Bricht))
        {
            return false;
        }
        for (var i = 0; i < l.Level.Sperren.Count; i++)
        {
            if (l.Level.Sperren[i].Art == "wand" && !l.SperreOffen[i] && l.Level.Sperren[i].Von - l.X is > -1 and < 9)
            {
                return true;
            }
        }
        return false;
    }
}
