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
    private const int StillStand = 14;

    private sealed record Stand(Lauf Lauf, Stand? Vor, int Griff);

    /// <summary>Folge der Griffe bis zum Ziel oder null; <paramref name="weit"/> = weitestes erreichtes x.</summary>
    public static int[]? Suchen(Lauf start, int breite, int sekunden, out float weit, bool schiessen = true)
    {
        weit = start.X;
        var (beste, seit) = (float.MinValue, 0);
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
                .DistinctBy(s => (MathF.Round(s.Lauf.X * 4), MathF.Round(s.Lauf.Y * 4), MathF.Round(s.Lauf.Vy / 2), s.Lauf.AmBoden, s.Lauf.Rutscht, s.Lauf.Stampft, Offen(s.Lauf), RieseLage(s.Lauf)))
                .OrderByDescending(s => Weit(s.Lauf) + (20 * Offen(s.Lauf))).Take(breite)];
            var jetzt = strahl.Count > 0 ? strahl[0].Lauf : null;
            if (jetzt is not null && Weit(jetzt) + (20 * Offen(jetzt)) > beste + 0.5f)
            {
                (beste, seit) = (Weit(jetzt) + (20 * Offen(jetzt)), runde);
            }
            weit = jetzt is not null ? Math.Max(weit, jetzt.X) : weit;
            if (runde - seit > StillStand * Lauf.Takt / Griffe.Schritte)
            {
                // so lange kommt keiner mehr weiter: hier ist Schluss
                return null;
            }
        }
        return null;
    }

    /// <summary>Der Kampf entscheidet sich daran, wo der Riesenkrabbler steht und was er tut, nicht daran, wie weit rechts die Figur ist.</summary>
    private static (Riese, float) RieseLage(Lauf l) => l.Gegner.Find(g => g.IstRiese && !g.Aus) is { } r ? (r.Tut, MathF.Round(r.X)) : default;

    /// <summary>Wie viel vom Weg schon aufgemacht ist: Sperren und die Sicherungen davor. Sonst faellt der, der stehen bleibt und schießt, aus dem Strahl.</summary>
    private static float Offen(Lauf l) => l.SperreOffen.Count(o => o) + (0.1f * l.Gegner.Where(g => g.IstSicherung).Sum(g => l.Werte.SicherungLeben - Math.Max(0, g.Leben)) / l.Werte.SicherungLeben);

    /// <summary>Im Kampf zaehlen Treffer am Riesenkrabbler, sonst die Strecke; wer ihm nah ist, waehrend er feststeckt, ist naeher dran.</summary>
    private static float Weit(Lauf l) => l.Gegner.Find(g => g.IstRiese && !g.Aus && g.Tut != Riese.Schlaeft) is { } r
        ? r.Angabe.Von + (100 * (l.Werte.RieseLeben - r.Leben)) + (10 * (int)r.Tut) - (r.Tut == Riese.Steckt ? Math.Abs(r.X - l.X) : 0) : l.X + (l.Gegner.Exists(g => g.IstRiese && g.Aus) ? 500 : 0);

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
