namespace Stadtbau.Core;

/// <summary>
/// S 0.84.0: Tasten draussen, einmal fuer die Stadt von oben (KartenFlaeche) und das Godot-Fenster (DreiAblauf.Taste). Vorher lag die
/// Auswertung in der Karte und wirkte in der alten 3D-Ansicht mit; das Godot-Fenster kannte draussen keine Taste. Tastennamen wie
/// Avalonia (<see cref="Texte.TastenListe"/>), Godot-Namen uebersetzt <see cref="TasteAusGodot"/>.
/// </summary>
public sealed partial class AussenAblauf
{
    /// <summary>Taste anwenden; true = verarbeitet. <paramref name="pinselZugWeg"/> verwirft einen angefangenen Pinselzug der Ansicht
    /// (true, wenn es einen gab): erst der Zug, beim naechsten Mal der Pinsel.</summary>
    public bool Taste(string taste, bool strg, bool umschalt, Func<bool>? pinselZugWeg = null)
    {
        var schritt = Raster ? Bearbeitung.Raster : Bearbeitung.RasterFein;
        switch (taste)
        {
            case "Escape":
                TasteAbbrechen(pinselZugWeg);
                return true;
            case "U" when !strg:
                MehrereWaehlen = !MehrereWaehlen;
                return true;
            case "A" when strg:
                AlleWaehlen();
                return true;
            case "Delete" or "Back" when Gewaehlt.Count > 0:
                Loeschen();
                return true;
            case "R" when !strg && DrehbarBeimSetzen(SetzenArt):
                SetzenDrehen(umschalt);
                return true;
            case "R" when !strg && Gewaehlt.Count > 0:
                Drehen(umschalt);
                return true;
            case "D" when strg && Gewaehlt.Count > 0:
                Kopieren();
                return true;
            case "M" when !strg && SetzenArt == AussenArt.Kurve:
                SetzenSpiegeln();
                return true;
            case "M" when !strg && Auswahl is { } kurve && Projekt is { } p && AussenBearbeitung.IstKurve(p.AussenStand, kurve):
                Spiegeln();
                return true;
            case "Left" when Gewaehlt.Count > 0:
                Verschieben(-schritt, 0);
                return true;
            case "Right" when Gewaehlt.Count > 0:
                Verschieben(schritt, 0);
                return true;
            case "Up" when Gewaehlt.Count > 0:
                Verschieben(0, -schritt);
                return true;
            case "Down" when Gewaehlt.Count > 0:
                Verschieben(0, schritt);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Escape: immer nur das Innerste beenden (Ziehen, Reihe, Tuer, Pinselzug, Pinsel, Messung, Massband, dann Setzen und Auswahl).</summary>
    private void TasteAbbrechen(Func<bool>? pinselZugWeg)
    {
        if (ZiehAbbrechen() || ReiheAbbrechen())
        {
            return;
        }
        if (TuerFuer is not null)
        {
            TuerSetzenBeenden();
            Melden(Texte.TuerSetzenBeenden);
        }
        else if (GelaendePinsel is not null)
        {
            if (pinselZugWeg?.Invoke() != true)
            {
                GelaendePinsel = null;
            }
        }
        else if (MassbandAn)
        {
            // S 0.27.0: erst die Messung leeren, dann das Massband beenden
            if (Massband.Anfang is not null)
            {
                Massband.Leeren();
                MassbandMelden();
            }
            else
            {
                MassbandAn = false;
            }
        }
        else
        {
            if (SetzenArt is null && Gewaehlt.Count == 0)
            {
                // S 0.30.0: nichts mehr gewaehlt, dann endet „Mehrere wählen“
                MehrereWaehlen = false;
            }
            SetzenBeenden();
            Waehlen(null);
        }
    }

    /// <summary>Tastenname von Godot als Tastenname des Werkzeugs (die meisten heissen gleich). „Back“ ist in Godot die Zurück-Taste
    /// von Android (und die des Browsers), im Werkzeug aber die Rücktaste, also „löschen“: ohne eigenen Namen löschte „Zurück“ am
    /// Tablet das ausgewählte Stück (Emulator-Lauf 1714).</summary>
    public static string TasteAusGodot(string name) => name switch
    {
        "Backspace" => "Back",
        "Back" => "BrowserBack",
        "Pageup" => "PageUp",
        "Pagedown" => "PageDown",
        "Plus" or "Equal" => "OemPlus",
        "KpAdd" => "Add",
        "Minus" => "OemMinus",
        "KpSubtract" => "Subtract",
        _ => name,
    };
}
