using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Stadtbau.Core;

public sealed partial class DreiAblauf
{
    /// <summary>
    /// S 0.84.0: Tasten draussen in 3D wie bisher: zuerst die der Stadt von oben (Auswahl schieben, drehen, loeschen, kopieren, Escape), dann
    /// kippt Bild hoch/runter, sonst die Kamera-Tasten nach der Tastenbelegung des Spiels (Q dreht, + und − zoomen, Pfeile schieben).
    /// </summary>
    public bool Taste(string taste, bool strg, bool umschalt)
    {
        if (_karte.Taste(taste, strg, umschalt, PinselZugWeg))
        {
            _bild.AnfordernBild();
            return true;
        }
        if (strg)
        {
            return false;
        }
        switch (taste)
        {
            case "PageUp":
                Kippen(8);
                return true;
            case "PageDown":
                Kippen(-8);
                return true;
        }
        // E ist im Werkzeug „Einrasten“, die Ich-Sicht und Hineingehen gibt es hier nicht
        var aufgabe = Tastenbelegung.Aktuell.AufgabeFuer(taste);
        if (Kamera is not { } k || aufgabe is null or Tastenbelegung.IchSicht or Tastenbelegung.Hinein || !Kamerabedienung.Taste(k, false, aufgabe, Hoehe))
        {
            return false;
        }
        _bild.AnfordernBild();
        return true;
    }

    private bool PinselZugWeg()
    {
        var zug = _pinselZug.Count > 0;
        _pinselZug.Clear();
        return zug;
    }
}
