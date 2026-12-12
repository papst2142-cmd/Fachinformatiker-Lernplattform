using System.Globalization;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// A 1.62.0 (Weisungen P12-877, P12-878, P12-880, Nico 12.12.2026): die Haarfarbe der Spielfigur ist frei aus dem ganzen
/// Farbspektrum waehlbar (auch Lila, Gruen, Blau), dazu die natuerlichen Farben als schnelle Vorwahl. Gespeichert als Zusatz
/// <see cref="Teil"/> = <c>"#rrggbb"</c> im Aussehen, nur wenn er von der Farbe der Python-Wahl <c>haarfarbe</c> abweicht (alte
/// Spielstaende, ihre Zeilen und alle Fingerabdruecke bleiben gleich; ohne Eintrag gilt die natuerliche Farbe der Wahl).
/// Waehlbar nur beim Anlegen (spaeter beim Friseur, Beta 1); am Kleiderschrank gesperrt (<see cref="Charakter.GesperrteTeile"/>).
/// Leute in der Stadt bekommen nur natuerliche Farben (P12-878). Bart und Augenbrauen nehmen die Haarfarbe mit.
/// </summary>
public static class Haarfarben
{
    /// <summary>Schluessel im Aussehen (nur C#-Linie).</summary>
    public const string Teil = Aussehen.HaartonTeil;

    /// <summary>Die fuenf Farben der Python-Wahl <c>haarfarbe</c> (SpielBilder.HAIR_COLORS, Python 0.63.2).</summary>
    public static readonly IReadOnlyDictionary<string, string> Wahl = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["schwarz"] = "#2B2233", ["braun"] = "#6B4226", ["blond"] = "#E8C872", ["rot"] = "#C2562E", ["grau"] = "#B8B4C4",
    };

    /// <summary>
    /// Natuerliche Haarfarben (schnelle Vorwahl, P12-877 Punkt 1) mit Abstufungen; die fuenf der Python-Wahl stehen mit ihrem
    /// Hexwert darin. Je Eintrag die naechste Python-Wahl (fuer <c>haarfarbe</c>).
    /// </summary>
    public static readonly IReadOnlyList<(string Name, string Hex, string Wahl)> Natuerlich =
    [
        ("Schwarz", "#2B2233", "schwarz"), ("Dunkelbraun", "#3E2A1E", "braun"), ("Braun", "#6B4226", "braun"),
        ("Hellbraun", "#916440", "braun"), ("Dunkelblond", "#B08A52", "blond"), ("Blond", "#E8C872", "blond"),
        ("Rot", "#C2562E", "rot"), ("Grau", "#B8B4C4", "grau"), ("Weiß", "#ECEAF0", "grau"),
    ];

    /// <summary>Regler der freien Farbe (Bauart wie die eigenen Farben der App): Farbton, Saettigung, Helligkeit.</summary>
    public static readonly IReadOnlyList<(string Id, string Name, int Min, int Max)> Kanaele =
    [
        ("h", "Farbton", 0, 359), ("s", "Sättigung", 0, 100), ("l", "Helligkeit", 0, 100),
    ];

    /// <summary>
    /// Farbspur eines Reglers zur heutigen Farbe <paramref name="hex"/>: je Stufe der Wert und die Farbe, die ein Tipp darauf ergibt
    /// (<see cref="Mit"/>). Farbton in 12 Stufen zu 30 Grad (dabei mindestens Saettigung 50 und Helligkeit 30..70, sonst saehe die
    /// Spur bei Schwarz oder Grau ueberall gleich aus), Saettigung 0..100 und Helligkeit 10..90 in Zehnern.
    /// </summary>
    public static IReadOnlyList<(int Wert, string Hex)> Spur(string id, string hex)
    {
        var stufen = id switch
        {
            "h" => Enumerable.Range(0, 12).Select(i => i * 30),
            "s" => Enumerable.Range(0, 11).Select(i => i * 10),
            "l" => Enumerable.Range(1, 9).Select(i => i * 10),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
        };
        return [.. stufen.Select(w => (w, Mit(id, hex, w)))];
    }

    /// <summary>Farbe <paramref name="hex"/> mit dem Wert <paramref name="wert"/> im Regler <paramref name="id"/> (h, s, l).</summary>
    public static string Mit(string id, string hex, int wert)
    {
        var (h, s, l) = Hsl(hex);
        return id switch
        {
            "h" => Hex(wert, Math.Max(s, 50), Math.Clamp(l, 30, 70)),
            "s" => Hex(h, wert, l),
            "l" => Hex(h, s, wert),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
        };
    }

    /// <summary>Ist <paramref name="wert"/> ein gueltiger freier Farbwert (<c>#rrggbb</c>, Kleinbuchstaben)?</summary>
    public static bool Gueltig(object? wert) => Aussehen.HaartonGueltig(wert);

    /// <summary>Haarfarbe (Hexwert) eines normalisierten Aussehens: der freie Wert, sonst die Farbe der Wahl <c>haarfarbe</c>.</summary>
    public static string Von(PyObjekt aussehen) =>
        aussehen[Teil] is string frei && Gueltig(frei) ? frei.ToUpperInvariant() : Wahl[aussehen["haarfarbe"] as string ?? "schwarz"];

    /// <summary>
    /// Haarfarbe setzen: <c>haarfarbe</c> = <paramref name="wahl"/>, der freie Wert nur, wenn er von deren Farbe abweicht
    /// (sonst entfernt; so bleibt ein Aussehen mit einer der fuenf Farben Zeile fuer Zeile wie bisher).
    /// </summary>
    public static void Setzen(PyObjekt aussehen, string hex, string wahl)
    {
        Py.Setzen(aussehen, "haarfarbe", wahl);
        var klein = hex.ToLowerInvariant();
        if (string.Equals(klein, Wahl[wahl], StringComparison.OrdinalIgnoreCase))
        {
            aussehen.RemoveAll(p => p.Key == Teil);
        }
        else
        {
            Py.Setzen(aussehen, Teil, klein);
        }
    }

    /// <summary>Naechste Python-Wahl zu einer freien Farbe (nach Helligkeit und Farbton, fuer Stellen, die nur die fuenf kennen).</summary>
    public static string NaechsteWahl(string hex)
    {
        var (r, g, b) = Rgb(hex);
        return Wahl.MinBy(w =>
        {
            var (r2, g2, b2) = Rgb(w.Value);
            return ((r - r2) * (r - r2)) + ((g - g2) * (g - g2)) + ((b - b2) * (b - b2));
        }).Key;
    }

    /// <summary>Rot, Gruen, Blau 0..255 aus <c>#rrggbb</c>.</summary>
    public static (int R, int G, int B) Rgb(string hex) =>
        (int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
         int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
         int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    /// <summary>Farbe aus Farbton 0..359, Saettigung und Helligkeit 0..100 (HSL), als <c>#rrggbb</c> in Kleinbuchstaben.</summary>
    public static string Hex(int h, int s, int l)
    {
        var hh = ((h % 360) + 360) % 360 / 60.0;
        var ss = Math.Clamp(s, 0, 100) / 100.0;
        var ll = Math.Clamp(l, 0, 100) / 100.0;
        var c = (1 - Math.Abs((2 * ll) - 1)) * ss;
        var x = c * (1 - Math.Abs((hh % 2) - 1));
        var (r, g, b) = hh switch
        {
            < 1 => (c, x, 0.0),
            < 2 => (x, c, 0.0),
            < 3 => (0.0, c, x),
            < 4 => (0.0, x, c),
            < 5 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        var m = ll - (c / 2);
        static int K(double v) => Math.Clamp((int)Math.Round(v * 255, MidpointRounding.AwayFromZero), 0, 255);
        return string.Create(CultureInfo.InvariantCulture, $"#{K(r + m):x2}{K(g + m):x2}{K(b + m):x2}");
    }

    /// <summary>Farbton 0..359, Saettigung und Helligkeit 0..100 (HSL, gerundet) aus <c>#rrggbb</c>.</summary>
    public static (int H, int S, int L) Hsl(string hex)
    {
        var (ri, gi, bi) = Rgb(hex);
        double r = ri / 255.0, g = gi / 255.0, b = bi / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2;
        var d = max - min;
        double h = 0, s = 0;
        if (d > 1e-9)
        {
            s = d / (1 - Math.Abs((2 * l) - 1));
            h = max == r ? 60 * (((g - b) / d) % 6) : max == g ? 60 * (((b - r) / d) + 2) : 60 * (((r - g) / d) + 4);
        }
        static int R(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
        return ((R(h) % 360 + 360) % 360, Math.Clamp(R(s * 100), 0, 100), Math.Clamp(R(l * 100), 0, 100));
    }
}
