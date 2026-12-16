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
}
