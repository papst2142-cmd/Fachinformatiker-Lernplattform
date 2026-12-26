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
    /// <param name="karte">Statt zum Hauptschalter zu dieser Schluesselkarte.</param>
    public static int[]? Suchen(Lauf start, int breite, int sekunden, out float weit, bool schiessen = true, Ding? karte = null)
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
            if (Array.Find(neu, s => s is not null && (karte is null ? s.Lauf.Geschafft : karte.Art == "wissen" ? s.Lauf.Wissen : s.Lauf.Karten > start.Karten)) is { } ziel)
            {
                weit = ziel.Lauf.X;
                var weg = new List<int>();
                for (var s = ziel; s.Vor is not null; s = s.Vor)
                {
                    weg.Insert(0, s.Griff);
                }
                return [.. weg];
            }
            List<Stand> alle = [.. neu.OfType<Stand>()
                .DistinctBy(s => (MathF.Round(s.Lauf.X * 4), MathF.Round(s.Lauf.Y * 4), MathF.Round(s.Lauf.Vy / 2), s.Lauf.AmBoden, s.Lauf.Rutscht, s.Lauf.Stampft, Offen(s.Lauf), RieseLage(s.Lauf)))
                .OrderByDescending(s => Wert(s.Lauf))];
            // dazu die besten, die stehen: wer zu frueh ueber den Abgrund springt, ist weit rechts und verdraengt sonst jeden, der auf die Bahn wartet
            strahl = [.. alle.Take(breite), .. alle.Skip(breite).Where(s => s.Lauf.AmBoden).Take(breite / 4)];
            var jetzt = strahl.Count > 0 ? strahl[0].Lauf : null;
            if (jetzt is not null && Wert(jetzt) > beste + 0.5f)
            {
                (beste, seit) = (Wert(jetzt), runde);
            }
            weit = jetzt is not null ? Math.Max(weit, jetzt.X) : weit;
            if (runde - seit > StillStand * Lauf.Takt / Griffe.Schritte)
            {
                // so lange kommt keiner mehr weiter: hier ist Schluss
                return null;
            }
        }
        return null;

        float Wert(Lauf l) => karte is null ? Weit(l) + (20 * Offen(l)) : -MathF.Sqrt(((l.X - karte.X) * (l.X - karte.X)) + ((l.Y - karte.Y) * (l.Y - karte.Y)));
    }

    /// <summary>Der Kampf entscheidet sich daran, wo der große Gegner steht und was er tut, nicht daran, wie weit rechts die Figur ist.</summary>
    private static (int, float, float) RieseLage(Lauf l) => l.Gegner.Find(g => g.IstGross && !g.Aus) switch
    {
        null => default,
        { IstRiese: true } r => ((int)r.Tut, MathF.Round(r.X), 0),
        { IstKoloss: true } k => ((int)k.Macht, MathF.Round(k.X), k.Beine),
        { IstNull: true } => ((int)l.Arm.Tut, MathF.Round(l.Arm.X), l.Gegner.Where(g => g.IstSicherung).Sum(g => Math.Max(0, g.Leben))),
        { } a => ((int)a.Blickt, MathF.Round(a.Blickt == Riesenauge.Strahlt ? a.StrahlX : a.X), a.Klappe),
    };

    /// <summary>Wie viel vom Weg schon aufgemacht ist: Sperren und die Sicherungen davor. Sonst faellt der, der stehen bleibt und schießt, aus dem Strahl.</summary>
    private static float Offen(Lauf l) => l.SperreOffen.Count(o => o) + (0.1f * l.Gegner.Where(g => g.IstSicherung && g.Angabe.Leben == 0).Sum(g => l.Werte.SicherungLeben - Math.Max(0, g.Leben)) / l.Werte.SicherungLeben);

    /// <summary>Im Kampf zaehlen Treffer am großen Gegner, sonst die Strecke; ist er gerade offen, zaehlt die Naehe zu ihm, sonst steht man in der Mitte gut.</summary>
    private static float Weit(Lauf l)
    {
        if (l.Gegner.Find(g => g.IstGross) is not { } g)
        {
            return l.X;
        }
        if (g.Aus)
        {
            return l.X + 500;
        }
        var mitte = 0.1f * Math.Abs(((g.Angabe.Von + g.Angabe.Bis) / 2) - l.X);
        var treffer = g.Angabe.Von + (100 * (l.Werte.RieseLeben - g.Leben));
        return g switch
        {
            { IstRiese: true, Tut: not Riese.Schlaeft } => treffer + (10 * (int)g.Tut) - (g.Tut == Riese.Steckt ? Math.Abs(g.X - l.X) : mitte),
            { IstRiesenauge: true, Blickt: not Riesenauge.Schlaeft } => treffer + (10 * (g.Blickt == Riesenauge.Schuettelt ? 0 : (int)g.Blickt)) + (2 * (l.Werte.KlappeLeben - g.Klappe))
                - (g.Blickt == Riesenauge.Offen ? Math.Abs(g.X - l.X) : g.Blickt == Riesenauge.Heiss ? Math.Abs(Math.Abs(g.X - l.X) - 3) : mitte),
            // stehend: Beine beschießen und Abstand halten; kniend: hinauf und stampfen
            { IstKoloss: true, Macht: Koloss.Kniet } => treffer + 60 - (2 * Math.Abs(g.X - l.X)) + Math.Min(l.Y - g.Y, 4),
            { IstKoloss: true, Macht: not Koloss.Schlaeft } => treffer + (2 * (l.Werte.KolossBeine - g.Beine)) - (0.5f * Math.Abs(Math.Abs(g.X - l.X) - 7)) - mitte + (Math.Sign(g.X - l.X) == l.Blick ? 1 : 0),
            { IstNull: true, Blickt: not Riesenauge.Schlaeft } => g.Angabe.Bis + Null(l, g),
            _ => l.X,
        };
    }

    /// <summary>NULL: erst auf die linke Platte und die Sicherung beschießen, dann mit Hilfe des Arms auf die rechte, zuletzt von dort auf die Haube oben.</summary>
    private static float Null(Lauf l, Gegner g)
    {
        var raus = l.NullSicherungen;
        var naechste = l.Gegner.Find(s => s is { IstSicherung: true, Aus: false } && s.Angabe.Weg == (raus == 0 ? "" : raus == 1 ? "ziehen" : "stampfen"))!;
        if (raus == 0)
        {
            var platte = l.Level.Platten[^2];
            return (2 * (naechste.Angabe.Leben - naechste.Leben)) - Math.Abs(l.X - platte.X) + (l.Y >= platte.Y ? 5 : 0) + l.Blick;
        }
        var oben = l.Level.Platten[^1];
        var ziel = l.Y >= oben.Y - 0.1f ? 60 - Math.Abs(l.X - naechste.X) : l.ArmLiegt ? 30 - Math.Abs(l.Arm.X - l.X) + (2 * l.Y) : l.Arm.Tut is Greifarm.Zielt or Greifarm.Schlaegt ? 15 - (2 * Math.Abs(l.Arm.X - oben.X)) : -Math.Abs(l.X - oben.X);
        return (200 * raus) + ziel;
    }

    public static void Spielen(Lauf l, int griff, bool schiessen = true, bool wechseln = true)
    {
        for (var i = 0; i < Griffe.Schritte && !l.Geschafft; i++)
        {
            l.Schritt(Griffe.Lesen(l, griff, i, schiessen, wechseln));
        }
    }

    /// <summary>Als Text: je Griff ein Zeichen, davor das Kennzeichen, wenn nicht geschossen wird.</summary>
    public static string Text(int[] weg, bool schiessen = true) => (schiessen ? "" : Griffe.OhneSchiessen.ToString()) + string.Concat(weg.Select(g => g.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Spielt einen gespeicherten Durchlauf genau so, wie ihn auch das Programm mit <c>--lauf</c> spielt.</summary>
    public static void Abspielen(Lauf l, string text, bool? schiessen = null)
    {
        foreach (var g in Lesen(text))
        {
            Spielen(l, g, schiessen ?? Griffe.Gespeichert(text).Schiessen);
        }
    }

    public static IEnumerable<int> Lesen(string text) => Griffe.Gespeichert(text).Folge.Select(c => c - '0');
}
