using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Was die Knopf-Probe (<see cref="Neustart"/>, Weisung ARK-95) von der Anzeige wissen muss: welche Tafel offen ist, welche Knoepfe es gibt und wie weit der Text gerollt ist.</summary>
internal sealed partial class Anzeige
{
    public Welche Offen => _welche;

    /// <summary>Alle Knoepfe des offenen Fensters, auch graue und solche, die nur ihren Platz halten.</summary>
    /// <returns>Name (wie der Code ihn nennt, bei Leveln die Kennung), der Knopf und ob er waehlbar sein soll.</returns>
    public IEnumerable<(string Name, Button Knopf, bool Da)> Knopfliste()
    {
        (string, Button)[] feste =
        [
            ("Naechstes", _naechstes), ("Weiter", _weiter), ("Nochmal", _nochmal), ("Auswahl", _auswahl), ("Buch", _buch), ("Ruhig", _ruhig), ("Halten", _halten),
            ("Zurueck", _zurueck), ("Verlassen", _verlassen),
        ];
        var alle = _welche == Welche.Bilder ? [("Umblaettern", _umblaettern), ("Ueberspringen", _ueberspringen)]
            : _liste.GetChildren().OfType<Button>().Select(b => ("Level " + b.Text.Split('\n')[0].Split(' ')[0], b))
                .Concat(_reiter.GetChildren().OfType<Button>().Select(b => ("Reiter " + b.GetIndex(), b))).Concat(feste);
        return alle.Where(e => e.Item2.IsVisibleInTree()).Select(e => (e.Item1, e.Item2, !e.Item2.Disabled));
    }

    /// <summary>Welcher Reiter des Buchs seinen Text zeigt, sonst -1.</summary>
    public int ReiterOffen => _welche == Welche.Buch ? _reiterOffen : -1;

    /// <summary>Welche Seite der Bilder zu sehen ist, sonst -1.</summary>
    public int SeiteOffen => _welche == Welche.Bilder ? _seitenNr : -1;

    /// <summary>Aufschrift der beiden Einstellungen: sie muss zu dem passen, was gilt.</summary>
    public string Einstellungstext => _ruhig.Text + " | " + _halten.Text;

    /// <summary>Rollstand des Textes im Buch oder Nachwort und sein Ende.</summary>
    public (int Jetzt, int Ende) Rollstand => (_rolle.ScrollVertical, (int)(_rolle.GetVScrollBar().MaxValue - _rolle.GetVScrollBar().Page));

    public Rect2 Rollfenster => _rolle.GetGlobalRect();

    public void Rollen(int wohin) => _rolle.ScrollVertical = wohin;

    /// <summary>Lage und Groesse jedes sichtbaren Teils, bei Texten auch die Zeilenzahl (fuer die Erstbildprobe).</summary>
    public Dictionary<string, string> Teile() => FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c.IsVisibleInTree())
        .ToDictionary(c => GetPathTo(c).ToString(), c => $"{c.GetGlobalRect()}{(c is Label l ? $" {l.GetLineCount()} Zeilen „{l.Text[..Math.Min(12, l.Text.Length)]}“" : c is Button b ? $" „{b.Text}“" : "")}");
}
