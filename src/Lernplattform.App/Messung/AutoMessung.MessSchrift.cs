using Avalonia.Controls;
using Avalonia.Media;
using Lernplattform.Spiel;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-66 Punkt 3 (Sammelliste 594): die Breite eines Knopfs im Spiel (<c>SpielSeite.EinzeiligBreite</c>) misst mit
    /// der Schrift des Fensters, auch wenn der Knopf gerade nicht im Fenster haengt. Gegenprobe: der alte Weg (Schrift des
    /// Textes) liefert fuer einen nicht eingehaengten Knopf "$Default" - damit warf Lauf 1619 (Linux) "Could not create
    /// glyphTypeface $Default".
    /// </summary>
    private static int MessSchriftPruefen()
    {
        var text = new TextBlock { Text = "Spiel verlassen", FontWeight = FontWeight.Bold, FontSize = 14 };
        var knopf = new Button { Content = text };
        var alt = text.FontFamily.Name;
        var neu = SpielSeite.MessSchrift(text).Name;
        double breite;
        string? fehler = null;
        try
        {
            breite = SpielSeite.EinzeiligBreite(knopf);
        }
        catch (InvalidOperationException e)
        {
            breite = 0;
            fehler = e.Message;
        }
        var ok = alt == FontFamily.Default.Name && neu != FontFamily.Default.Name && fehler is null && breite > 20;
        Messwerte.Notiere(ok
            ? $"Spiel: Knopfbreite misst mit Fensterschrift (L-66, SL 594): {neu}, Breite {breite:0}; Gegenprobe alter Weg {alt}"
            : $"Spiel: Knopfbreite misst mit Fensterschrift (L-66, SL 594): FEHLER (alt {alt}, neu {neu}, Breite {breite:0}{(fehler is null ? "" : ", " + fehler)})");
        return ok ? 0 : 1;
    }

    /// <summary>
    /// Weisung L-80 G5 (Sammelliste 540): die frei gezeichneten Texte im Anordnen-Modus nehmen die Systemschrift, wenn sie sich
    /// anlegen laesst (Aussehen wie bisher), sonst die Fensterschrift. Belegt: auf diesem Rechner bleibt es bei der
    /// Systemschrift; der Ersatzweg liefert eine anlegbare Schrift, die nicht "$Default" heisst und Text misst. Gegenprobe:
    /// der alte Weg (<see cref="Typeface.Default"/>) heisst "$Default" und haengt allein an der Systemschrift (Lauf 1619).
    /// </summary>
    private static int SystemOderFensterPruefen()
    {
        var jetzt = Design.SchriftVorladen.SystemOderFenster();
        var fenster = Avalonia.Application.Current?.TryFindResource("ContentControlThemeFontFamily", out var f) == true ? f as FontFamily : null;
        var ersatz = Design.SchriftVorladen.Waehlen(false, fenster);
        var anlegbar = FontManager.Current.TryGetGlyphTypeface(ersatz, out _);
        var hoehe = new FormattedText("Platz", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, ersatz, 11, null).Height;
        bool systemDa;
        try
        {
            systemDa = FontManager.Current.TryGetGlyphTypeface(Typeface.Default, out _);
        }
        catch (InvalidOperationException)
        {
            systemDa = false;
        }
        // fehlt die Systemschrift (wie in Lauf 1619), ist der Ersatz der richtige Weg, kein Fund
        var ok = (systemDa ? jetzt == Typeface.Default : jetzt.FontFamily.Name != FontFamily.DefaultFontFamilyName)
            && ersatz.FontFamily.Name != FontFamily.DefaultFontFamilyName && anlegbar && hoehe > 5
            && Typeface.Default.FontFamily.Name == FontFamily.DefaultFontFamilyName;
        Messwerte.Notiere(ok
            ? $"Spiel: Anordnen-Texte Systemschrift oder Fensterschrift (L-80 G5, SL 540): hier {(systemDa ? "Systemschrift" : "Fensterschrift (Systemschrift fehlt)")}, Ersatz {ersatz.FontFamily.Name} anlegbar, Hoehe {hoehe:0.0}; Gegenprobe alter Weg {Typeface.Default.FontFamily.Name}"
            : $"Spiel: Anordnen-Texte Systemschrift oder Fensterschrift (L-80 G5, SL 540): FEHLER (jetzt {jetzt.FontFamily.Name}, Ersatz {ersatz.FontFamily.Name}, anlegbar {anlegbar}, Hoehe {hoehe:0.0})");
        return ok ? 0 : 1;
    }
}
