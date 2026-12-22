namespace Stadtbau.Core;

/// <summary>
/// S 0.84.0 (Weisung GU-45o Punkt 4): Tasten fuer das gewaehlte Moebel, eine Auswertung fuer den Grundriss (Avalonia) und den
/// Innenraum im 3D-Fenster (Godot): Pfeile schieben, R dreht, Entf loescht, Strg+D kopiert, Esc hebt die Auswahl auf. Namen der
/// Tasten wie in Avalonia, Godot-Namen uebersetzt <see cref="AussenAblauf.TasteAusGodot"/>.
/// </summary>
public sealed partial class InnenAblauf
{
    /// <summary>Taste anwenden; true = verarbeitet (nur mit gewaehltem Moebel in einem Raum, der sich bearbeiten laesst).</summary>
    public bool Taste(string taste, bool strg, bool umschalt)
    {
        if (Auswahl is null || Gesperrt)
        {
            return false;
        }
        if (taste == "Escape")
        {
            Waehlen(null);
            return true;
        }
        if (umschalt)
        {
            return false;
        }
        var schritt = Raster ? Bearbeitung.Raster : Bearbeitung.RasterFein;
        switch (taste)
        {
            case "Left" when !strg:
                VerschiebenStill(-schritt, 0);
                return true;
            case "Right" when !strg:
                VerschiebenStill(schritt, 0);
                return true;
            case "Up" when !strg:
                VerschiebenStill(0, -schritt);
                return true;
            case "Down" when !strg:
                VerschiebenStill(0, schritt);
                return true;
            case "R" when !strg:
                Drehen();
                return true;
            case "Delete" or "Back" when !strg:
                Loeschen();
                return true;
            case "D" when strg:
                Kopieren();
                return true;
            default:
                return false;
        }
    }
}
