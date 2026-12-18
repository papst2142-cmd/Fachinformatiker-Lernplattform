using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Teil P2-C2: die Symbole der runden Knoepfe wie <c>DaumenKnopf</c> der App (Linien auf einem Raster 24 x 24, gleiche
/// Pfade und Dicken), dazu X und Pfeil der Hinweiszeile (in der App Zeichen der Symbolschrift, hier als Linien). Ohne Godot: jeder
/// Pfad wird in Linienzuege zerlegt (M, L, Q, Z wie die App sie nutzt), der Godot-Teil zeichnet sie.
/// </summary>
public static class SpielHudSymbole
{
    /// <summary>Ein Teil eines Symbols: Linienzug (Punkte, Dicke, geschlossen) oder gefuellter Kreis (Punkte = [Mitte], Halbmesser).</summary>
    public sealed record Teil(IReadOnlyList<(double X, double Y)> Punkte, double Dicke, bool Kreis = false, double Halbmesser = 0);

    /// <summary>
    /// Weisung GU-13 F1 (Ich-Sicht 50 %: das Auge war ein gefuellter Fleck, die App zeigt Umriss und Pupille): wie dick Godot eine
    /// Linie der Dicke <paramref name="dicke"/> (Raster 24) beim Massstab <paramref name="k"/> (Bildpunkte je Rastereinheit) zeichnet.
    /// Godot legt um geglaettete Linien einen Saum von etwa 1 Bildpunkt, darum Kern = echte Dicke - 1 (GP-64). Bisher galt
    /// mindestens 1 (dazu runde Kappen an jedem Punkt): unter 2 Bildpunkten echter Dicke wurde die Linie so bis doppelt so dick wie
    /// in der App. Jetzt: Kern unter 1 ohne Kappen (unter 0,05 die duenne Linie von Godot, Breite -1); ab echter Dicke 2 wie bisher.
    /// </summary>
    public static (float Breite, bool Kappen) Linie(double dicke, double k)
    {
        var echt = dicke * k;
        var kern = echt - 1;
        if (kern >= 1)
        {
            return ((float)kern, true);
        }
        return kern < 0.05 ? (-1f, false) : ((float)kern, false);
    }

    /// <summary>Sichtbare Breite einer Linie aus <see cref="Linie"/> (Kern + Saum 1; duenne Linie 1 Bildpunkt).</summary>
    public static double Sichtbar((float Breite, bool Kappen) linie) => linie.Breite < 0 ? 1 : linie.Breite + 1;

    /// <summary>Pfade wie <c>DaumenKnopf.Zeichnen</c> der App (Text, Dicke); Kreise als „K x,y,r“.</summary>
    private static readonly Dictionary<string, (string Daten, double Dicke)[]> Pfade = new(StringComparer.Ordinal)
    {
        ["tuer"] =
        [
            ("M3,21.5 L21,21.5", 2),
            ("M6.5,21.5 L6.5,2.5 L17.5,2.5 L17.5,21.5", 2.4),
            ("M9.5,21.5 L9.5,5.5 L17.5,5.5", 1.6),
            ("K14.8,12.8,1.4", 0),
        ],
        ["bus"] =
        [
            ("M5,3.5 L19,3.5 Q20.5,3.5 20.5,5 L20.5,17.5 L3.5,17.5 L3.5,5 Q3.5,3.5 5,3.5 Z", 2.4),
            ("M3.5,10.5 L20.5,10.5", 2),
            ("M12,3.5 L12,10.5", 1.6),
            ("K7.5,19.8,1.9", 0),
            ("K16.5,19.8,1.9", 0),
        ],
        ["hand"] =
        [
            ("M8,21 L8,13 Q8,11 6.5,10 L4.5,8.5", 2.2),
            ("M8,13 L8,4.5 M11,12 L11,3 M14,12 L14,4 M17,13 L17,6.5", 2.2),
            ("M17,13 L17,16 Q17,21 12.5,21 L8,21", 2.2),
        ],
        ["telefon"] =
        [
            ("M8.5,2.5 L15.5,2.5 Q17.5,2.5 17.5,4.5 L17.5,19.5 Q17.5,21.5 15.5,21.5 L8.5,21.5 Q6.5,21.5 6.5,19.5 L6.5,4.5 Q6.5,2.5 8.5,2.5 Z", 2.2),
            ("M9,5.5 L15,5.5 L15,16.5 L9,16.5 Z", 1.4),
            ("M11,19 L13,19", 2),
        ],
        ["auge"] =
        [
            ("M2,12 Q12,3 22,12 Q12,21 2,12 Z", 2.2),
            ("K12,12,3.2", 0),
        ],
        // Zeichen der Symbolschrift der App (fisi_symbole.otf, Raster 512 auf 24 umgerechnet, Weisung GP-64 Fund C6):
        // close_rounded (U+F647) = zwei Balken mit runden Enden (Mittellinie 6,42..17,58, Breite 1,99);
        // chevron_right (U+E15F) = gefuelltes Sechseck (Dicke 0 = Flaeche)
        ["close_rounded"] = [("M6.42,6.42 L17.58,17.58 M17.58,6.42 L6.42,17.58", 1.99)],
        ["chevron_right"] = [("M9.98,6 L8.58,7.41 L13.17,12 L8.58,16.59 L9.98,18 L15.98,12 Z", 0)],
    };

    /// <summary>
    /// Figuren der Haltungs-Knoepfe wie <c>DaumenKnopf.Figuren</c> der App (Welle A 1.7.0, Raster 100 des Entwurfs, Faktor 0,24):
    /// k = Kopf (x, y, r), r = Rumpf (Linie 1,3fach dick), l = Glied (Linienzug), g = Boden (x1, y, x2; 0,55fach), b = Sprungbogen
    /// (x1, y1, x2, y2, Scheitel; gestrichelt: jedes zweite von 14 Stuecken, 0,5fach). Weisung GP-64 (Haltungs-Knoepfe an P2-C2).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (char Art, double[] Werte)[]> Figuren = new Dictionary<string, (char, double[])[]>(StringComparer.Ordinal)
    {
        ["aufstehen"] = [('k', [50, 15, 9]), ('r', [50, 28, 50, 56]), ('l', [50, 32, 36, 44, 31, 56]), ('l', [50, 32, 64, 44, 69, 56]),
            ('l', [50, 56, 42, 71, 40, 88]), ('l', [50, 56, 58, 71, 60, 88])],
        ["springen"] = [('k', [54, 12, 9]), ('r', [53, 25, 50, 49]), ('l', [53, 29, 39, 23, 31, 10]), ('l', [53, 29, 67, 22, 75, 10]),
            ('l', [50, 49, 36, 57, 40, 72]), ('l', [50, 49, 63, 59, 60, 75]), ('b', [12, 94, 88, 94, 80])],
        ["knien"] = [('k', [43, 22, 9]), ('r', [44, 35, 49, 60]), ('l', [44, 39, 57, 49, 67, 58]), ('l', [44, 39, 35, 52, 32, 64]),
            ('l', [49, 60, 37, 83, 17, 84]), ('l', [49, 60, 69, 61, 70, 84]), ('g', [8, 90, 92])],
        ["liegen"] = [('k', [79, 54, 9]), ('r', [68, 65, 38, 68]), ('l', [67, 66, 79, 74, 94, 72]), ('l', [65, 67, 57, 76, 69, 77]),
            ('l', [38, 68, 22, 73, 6, 72]), ('l', [38, 68, 26, 60, 14, 67]), ('g', [2, 84, 98])],
    };

    /// <summary>Teile einer Figur auf dem Raster 24 (wie <c>DaumenKnopf.Figur</c>).</summary>
    private static List<Teil> FigurTeile(string name)
    {
        const double f = 0.24;
        const double dicke = 7.5 * f;
        var liste = new List<Teil>();
        foreach (var (art, w) in Figuren[name])
        {
            switch (art)
            {
                case 'k':
                    liste.Add(new Teil([(w[0] * f, w[1] * f)], 0, true, w[2] * f));
                    break;
                case 'l':
                case 'r':
                    var punkte = new List<(double X, double Y)>();
                    for (var i = 0; i < w.Length; i += 2)
                    {
                        punkte.Add((w[i] * f, w[i + 1] * f));
                    }
                    liste.Add(new Teil(punkte, art == 'r' ? dicke * 1.3 : dicke));
                    break;
                case 'g':
                    liste.Add(new Teil([(w[0] * f, w[1] * f), (w[2] * f, w[1] * f)], dicke * 0.55));
                    break;
                default:
                    const int n = 14;
                    (double X, double Y) Q(double t) => (w[0] + ((w[2] - w[0]) * t), w[1] - (4 * (w[1] - w[4]) * t * (1 - t)));
                    for (var i = 0; i < n; i += 2)
                    {
                        var (a, b) = (Q(i / (double)n), Q((i + 1) / (double)n));
                        liste.Add(new Teil([(a.X * f, a.Y * f), (b.X * f, b.Y * f)], dicke * 0.5));
                    }
                    break;
            }
        }
        return liste;
    }

    /// <summary>Namen aller Symbole.</summary>
    public static IEnumerable<string> Namen => Pfade.Keys.Concat(Figuren.Keys);

    /// <summary>Die Pfade (Text) eines Symbols, wie sie die App zeichnet (Tests vergleichen mit der App).</summary>
    public static IReadOnlyList<(string Daten, double Dicke)> Roh(string name) => Pfade[name];

    /// <summary>Teile eines Symbols auf dem Raster 24 x 24 (Q mit <paramref name="stuecke"/> Stuecken angenaehert).</summary>
    public static IReadOnlyList<Teil> Teile(string name, int stuecke = 8)
    {
        if (Figuren.ContainsKey(name))
        {
            return FigurTeile(name);
        }
        var liste = new List<Teil>();
        foreach (var (daten, dicke) in Pfade[name])
        {
            if (daten.StartsWith('K'))
            {
                var w = daten[1..].Split(',').Select(Zahl).ToArray();
                liste.Add(new Teil([(w[0], w[1])], 0, true, w[2]));
                continue;
            }
            liste.AddRange(Zerlegen(daten, dicke, stuecke));
        }
        return liste;
    }

    private static double Zahl(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>Pfad mit M, L, Q, Z (absolute Werte, wie in der App) in Linienzuege zerlegen.</summary>
    public static IReadOnlyList<Teil> Zerlegen(string daten, double dicke, int stuecke = 8)
    {
        var teile = new List<Teil>();
        var zug = new List<(double X, double Y)>();
        var start = (X: 0d, Y: 0d);
        var worte = daten.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        (double X, double Y) Punkt(string w)
        {
            var p = w.Split(',');
            return (Zahl(p[0]), Zahl(p[1]));
        }
        void Ende(bool zu)
        {
            if (zug.Count > 1)
            {
                teile.Add(new Teil([.. zug], dicke, false, zu ? 1 : 0));
            }
            zug = [];
        }
        for (var i = 0; i < worte.Length; i++)
        {
            var w = worte[i];
            switch (w[0])
            {
                case 'M':
                    Ende(false);
                    start = Punkt(w[1..]);
                    zug.Add(start);
                    break;
                case 'L':
                    zug.Add(Punkt(w[1..]));
                    break;
                case 'Q':
                    var steuer = Punkt(w[1..]);
                    var ziel = Punkt(worte[++i]);
                    var von = zug[^1];
                    for (var k = 1; k <= stuecke; k++)
                    {
                        var t = k / (double)stuecke;
                        var a = (1 - t) * (1 - t);
                        var b = 2 * (1 - t) * t;
                        var c = t * t;
                        zug.Add(((a * von.X) + (b * steuer.X) + (c * ziel.X), (a * von.Y) + (b * steuer.Y) + (c * ziel.Y)));
                    }
                    break;
                case 'Z':
                    zug.Add(start);
                    Ende(true);
                    break;
                default:
                    throw new FormatException("Unbekannter Pfadteil: " + w);
            }
        }
        Ende(false);
        return teile;
    }
}
