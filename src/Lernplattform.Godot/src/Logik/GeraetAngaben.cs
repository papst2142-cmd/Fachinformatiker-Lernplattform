using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.69.1 (Fehler-Patch, Meldung EE-39a F5, Weisung EE-W62g 3/4, P12-506): Geraeteangaben des Godot-Programms fuer "Bericht
/// senden". Bis A 1.69.0 setzte die Haken der Core (<c>Hardware.Plattform</c>, <c>Hardware.PlattformZusatz</c>,
/// <c>Hardware.KleinsteBreiteDp</c>) nur die alte App (<c>GeraetZusatz.cs</c>) und das Werkzeug (<c>Fenster.Tablet.cs</c>): im Godot-
/// Programm blieben Hersteller und Chip leer, und ohne kleinste Breite galt jedes Android-Geraet als Handy (Lenovo-Bericht "Handy").
/// Hier nur das Lesen der Zeilen des Plugins (<c>LernUpdate.geraet()</c>), rein C#, damit Tests es pruefen.
/// </summary>
public static class GeraetAngaben
{
    /// <summary>Zeilen "schluessel=wert" in ein Woerterbuch (leere Werte fallen weg).</summary>
    public static Dictionary<string, string> Lesen(string? text)
    {
        var werte = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var zeile in (text ?? "").Split('\n'))
        {
            var i = zeile.IndexOf('=', StringComparison.Ordinal);
            if (i > 0 && i < zeile.Length - 1)
            {
                werte[zeile[..i].Trim()] = zeile[(i + 1)..].Trim();
            }
        }
        return werte;
    }

    public static int? Zahl(IReadOnlyDictionary<string, string> w, string s) =>
        w.TryGetValue(s, out var t) && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out var z) ? z : null;

    public static double? Komma(IReadOnlyDictionary<string, string> w, string s) =>
        w.TryGetValue(s, out var t) && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var z) ? z : null;

    public static bool? JaNein(IReadOnlyDictionary<string, string> w, string s) =>
        w.TryGetValue(s, out var t) ? t == "ja" ? true : t == "nein" ? false : null : null;

    public static string? Text(IReadOnlyDictionary<string, string> w, string s) => w.TryGetValue(s, out var t) ? t : null;

    /// <summary>
    /// Kleinste Breite in dp: die Angabe von Android (<c>smallestScreenWidthDp</c>), sonst aus Bildpunkten und Dichte gerechnet wie
    /// <see cref="GeraetAnsicht.KleinsteDp"/> (Godot meldet Groesse und dpi); null ohne beides.
    /// </summary>
    public static int? KleinsteBreiteDp(IReadOnlyDictionary<string, string> w, int breitePx, int hoehePx, int dpi)
    {
        if (Zahl(w, "sw_dp") is { } sw and > 0)
        {
            return sw;
        }
        return breitePx > 0 && hoehePx > 0 && dpi > 0 ? (int)Math.Round(GeraetAnsicht.KleinsteDp(breitePx, hoehePx, dpi)) : null;
    }
}
