using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Lernplattform.Design;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Pruefung 2026 (Weisung L-25): Gegenprobe der Layoutpruefung Regel 14 "ragt aus dem Kasten". Derselbe Kasten mit einer Zeile
/// "Letzte Pruefungen" zweimal: im alten Aufbau (WrapPanel, Spalten mit fester Breite, wie vor Fund F-K4-1) muss Regel 14
/// anschlagen, mit <see cref="SpaltenZeile"/> darf sie nichts melden. Schlaegt der alte Aufbau nicht an, ist Regel 14 blind
/// (falsches Gruen); meldet der neue etwas, ist der Fix unwirksam.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Name der Zeile, der bei Schrift 200 % breiter als ein Handy-Kasten ist (wie im Fund F-K4-1).</summary>
    internal const string Regel14Name = "Netzwerke · alte Form, abgebrochen";

    /// <summary>Breite des Kastens (Karte am Handy 412 px abzueglich Raender) und Schriftfaktor des Funds (200 %).</summary>
    private const double Regel14Kasten = 340, Regel14Faktor = 2.0;

    /// <summary>Funde der Regel 14 fuer den alten (true) oder neuen Aufbau; Zeile mit Datum, Name, Punkte, Note.</summary>
    internal static List<string> Regel14Funde(bool alt)
    {
        TextBlock Text(string t, double? breite)
        {
            var text = new TextBlock { Text = t, FontSize = 14 * Regel14Faktor, TextWrapping = TextWrapping.Wrap };
            // Lauf 1489 (Intel-Mac): der freie TextBlock haengt nicht im Fenster und bekam nur "$Default" (Systemschrift),
            // deren Laden dort fehlschlug. Die echte Ansicht erbt die App-Schrift; die Gegenprobe misst mit derselben.
            if (Application.Current?.TryFindResource("ContentControlThemeFontFamily", out var schrift) == true && schrift is FontFamily familie)
            {
                text.FontFamily = familie;
            }
            if (breite is { } b)
            {
                text.Width = b * Regel14Faktor;
            }
            return text;
        }
        Panel zeile = alt
            ? new WrapPanel { Children = { Text("07.12.2026 21:31", 150), Text(Regel14Name, 260), Text("45 Punkte", 100), Text("5 (Mangelhaft)", null) } }
            : new SpaltenZeile(150 * Regel14Faktor / Schrift.Faktor, 260 * Regel14Faktor / Schrift.Faktor, 100 * Regel14Faktor / Schrift.Faktor, 0)
            {
                Children = { Text("07.12.2026 21:31", null), Text(Regel14Name, null), Text("45 Punkte", null), Text("5 (Mangelhaft)", null) },
            };
        var kasten = new Border { Background = Brushes.White, Padding = new Thickness(16), Width = Regel14Kasten, Child = zeile };
        var wurzel = new Border { Width = Regel14Kasten + 36, Padding = new Thickness(18, 0), Child = kasten };
        wurzel.Measure(new Size(wurzel.Width, double.PositiveInfinity));
        wurzel.Arrange(new Rect(wurzel.DesiredSize));
        wurzel.UpdateLayout();
        return Layoutpruefung.Pruefe(wurzel).Where(f => f.StartsWith("ragt aus dem Kasten", StringComparison.Ordinal)).ToList();
    }

    /// <summary>Gegenprobe Regel 14 im Start-Test: alter Aufbau mindestens ein Fund, neuer keiner.</summary>
    private static int Regel14Gegenprobe()
    {
        var alt = Regel14Funde(alt: true);
        var neu = Regel14Funde(alt: false);
        var funde = 0;
        if (alt.Count == 0)
        {
            Messwerte.Notiere("  FEHLER: Layoutpruefung Regel 14: Gegenprobe alter Aufbau (WrapPanel) schlaegt nicht an");
            funde++;
        }
        foreach (var f in neu)
        {
            Messwerte.Notiere("  FEHLER: Layoutpruefung Regel 14: neuer Aufbau (SpaltenZeile) meldet " + f);
            funde++;
        }
        Messwerte.Notiere("Layoutpruefung Regel 14 Gegenprobe: alter Aufbau " + alt.Count + " Funde (" + string.Join("; ", alt) + "), neuer Aufbau " + neu.Count);
        return funde;
    }
}
