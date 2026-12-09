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
        // Zeichen der Symbolschrift der App (close_rounded, chevron_right) als Linien
        ["close_rounded"] = [("M7,7 L17,17 M17,7 L7,17", 2.4)],
        ["chevron_right"] = [("M9.5,6 L15.5,12 L9.5,18", 2.4)],
    };

    /// <summary>Namen aller Symbole.</summary>
    public static IEnumerable<string> Namen => Pfade.Keys;

    /// <summary>Die Pfade (Text) eines Symbols, wie sie die App zeichnet (Tests vergleichen mit der App).</summary>
    public static IReadOnlyList<(string Daten, double Dicke)> Roh(string name) => Pfade[name];

    /// <summary>Teile eines Symbols auf dem Raster 24 x 24 (Q mit <paramref name="stuecke"/> Stuecken angenaehert).</summary>
    public static IReadOnlyList<Teil> Teile(string name, int stuecke = 8)
    {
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
