using System.Globalization;
using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>
/// Sucht im Automatenspiel „Neustart“ selbst einen Weg bis zum Hauptschalter, ohne getroffen zu werden oder abzustuerzen: probiert je
/// Zehntelsekunde Laufen, Springen, Rutschen und Stampfen (<see cref="Griffe"/>) und behaelt nur die besten Staende (Strahlsuche). Der Finger
/// bleibt wie beim Dauerfeuer auf Schießen (oder nie), die Aktion wird gedrueckt, sobald etwas davor steht. Findet sie nichts, ist das Level so nicht zu schaffen.
/// </summary>
internal static class ArkadeNeustartSuche
{
    private sealed record Stand(Lauf Lauf, Stand? Vor, int Griff);

    /// <summary>Folge der Griffe bis zum Ziel oder null; <paramref name="weit"/> = weitestes erreichtes x.</summary>
    public static int[]? Suchen(Lauf start, int breite, int sekunden, out float weit, bool schiessen = true)
    {
        weit = start.X;
        var griffe = Griffe.Anzahl(start.Level);
        List<Stand> strahl = [new(start, null, 0)];
        for (var runde = 0; runde < sekunden * Lauf.Takt / Griffe.Schritte && strahl.Count > 0; runde++)
        {
            var neu = new Stand?[strahl.Count * griffe];
            var alt = strahl;
            Parallel.For(0, neu.Length, i =>
            {
                var l = alt[i / griffe].Lauf.Kopie();
                Spielen(l, i % griffe, schiessen);
                if (l.Treffer == 0 && l.Stuerze == 0)
                {
                    neu[i] = new(l, alt[i / griffe], i % griffe);
                }
            });
            if (Array.Find(neu, s => s?.Lauf.Geschafft == true) is { } ziel)
            {
                weit = ziel.Lauf.X;
                var weg = new List<int>();
                for (var s = ziel; s.Vor is not null; s = s.Vor)
                {
                    weg.Insert(0, s.Griff);
                }
                return [.. weg];
            }
            strahl = [.. neu.OfType<Stand>()
                .DistinctBy(s => (MathF.Round(s.Lauf.X * 4), MathF.Round(s.Lauf.Y * 4), MathF.Round(s.Lauf.Vy / 2), s.Lauf.AmBoden, s.Lauf.Rutscht, s.Lauf.Stampft, Offen(s.Lauf)))
                .OrderByDescending(s => s.Lauf.X + (20 * Offen(s.Lauf))).Take(breite)];
            weit = strahl.Count > 0 ? Math.Max(weit, strahl[0].Lauf.X) : weit;
        }
        return null;
    }

    /// <summary>Wie viel vom Weg schon aufgemacht ist: Sperren und die Sicherungen davor. Sonst faellt der, der stehen bleibt und schießt, aus dem Strahl.</summary>
    private static float Offen(Lauf l) => l.SperreOffen.Count(o => o) + (0.1f * l.Gegner.Where(g => g.IstSicherung).Sum(g => l.Werte.SicherungLeben - Math.Max(0, g.Leben)) / l.Werte.SicherungLeben);

    public static void Spielen(Lauf l, int griff, bool schiessen = true)
    {
        for (var i = 0; i < Griffe.Schritte && !l.Geschafft; i++)
        {
            l.Schritt(Griffe.Lesen(l, griff, i, schiessen));
        }
    }

    /// <summary>Als Text: je Griff ein Zeichen.</summary>
    public static string Text(int[] weg) => string.Concat(weg.Select(g => g.ToString(CultureInfo.InvariantCulture)));

    public static IEnumerable<int> Lesen(string text) => text.Trim().Select(c => c - '0');
}
