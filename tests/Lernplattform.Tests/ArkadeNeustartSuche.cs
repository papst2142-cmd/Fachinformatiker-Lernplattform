using System.Globalization;
using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>
/// Sucht im Automatenspiel „Neustart“ selbst einen Weg bis zum Hauptschalter, ohne getroffen zu werden oder abzustuerzen: probiert je
/// Zehntelsekunde Laufen und Springen in alle Richtungen und behaelt nur die besten Staende (Strahlsuche). Der Finger bleibt wie beim
/// Dauerfeuer auf Schießen, die Aktion wird gedrueckt, sobald etwas davor steht. Findet sie nichts, ist das Level so nicht zu schaffen.
/// </summary>
internal static class ArkadeNeustartSuche
{
    public const int Schritte = 12;
    private static readonly (float X, bool Sprung)[] Griffe = [(1, false), (1, true), (0, false), (0, true), (-1, false), (-1, true)];

    private sealed record Stand(Lauf Lauf, Stand? Vor, int Griff);

    /// <summary>Folge der Griffe bis zum Ziel oder null; <paramref name="weit"/> = weitestes erreichtes x.</summary>
    public static int[]? Suchen(Lauf start, int breite, int sekunden, out float weit)
    {
        weit = start.X;
        List<Stand> strahl = [new(start, null, 0)];
        for (var runde = 0; runde < sekunden * Lauf.Takt / Schritte && strahl.Count > 0; runde++)
        {
            var neu = new Stand?[strahl.Count * Griffe.Length];
            var alt = strahl;
            Parallel.For(0, neu.Length, i =>
            {
                var l = alt[i / Griffe.Length].Lauf.Kopie();
                Spielen(l, i % Griffe.Length);
                if (l.Treffer == 0 && l.Stuerze == 0)
                {
                    neu[i] = new(l, alt[i / Griffe.Length], i % Griffe.Length);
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
                .DistinctBy(s => (MathF.Round(s.Lauf.X * 4), MathF.Round(s.Lauf.Y * 4), MathF.Round(s.Lauf.Vy / 2), s.Lauf.AmBoden))
                .OrderByDescending(s => s.Lauf.X).Take(breite)];
            weit = strahl.Count > 0 ? Math.Max(weit, strahl[0].Lauf.X) : weit;
        }
        return null;
    }

    public static void Spielen(Lauf l, int griff)
    {
        for (var i = 0; i < Schritte && !l.Geschafft; i++)
        {
            l.Schritt(new(Griffe[griff].X, false, Griffe[griff].Sprung, true, l.DingHier() >= 0 && i % 2 == 0, false));
        }
    }

    /// <summary>Als Text: je Griff ein Zeichen 0 bis 5.</summary>
    public static string Text(int[] weg) => string.Concat(weg.Select(g => g.ToString(CultureInfo.InvariantCulture)));

    public static IEnumerable<int> Lesen(string text) => text.Trim().Select(c => c - '0');
}
