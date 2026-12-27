using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Nur mit <c>--mitschrift &lt;datei&gt;</c>: schreibt laufend auf, was gespielt wird und welche Tafel offen ist. Aus Anfang und Eingaben je Rechenschritt
/// laesst sich jedes Spiel genau nachrechnen; der Mausspieler (<c>werkzeuge/arkade_lichtleiter/mausspieler</c>) spielt so das echte Programm mit echter Maus.
/// </summary>
public partial class LichtleiterSpiel
{
    private StreamWriter? _mitschrift;

    private void MitschriftBeginnen(string[] angaben)
    {
        if (Array.IndexOf(angaben, "--mitschrift") is >= 0 and var i && i + 1 < angaben.Length)
        {
            _mitschrift = new StreamWriter(angaben[i + 1]) { AutoFlush = true };
            _anzeige.TafelOffen += TafelMitschreiben;
        }
    }

    private void SpielMitschreiben(bool ruhig) =>
        _mitschrift?.WriteLine($"SPIEL {_missionen[_mission].Datei} {(ruhig ? "ruhig" : "normal")} teile:{string.Join(",", _lauf.Teile)} {_etappe} {_lauf.Zufall} {_regeln!.Balken} {_regeln.Punkte} {_endlosBis}");

    /// <summary>Wo der Weltpunkt 0, 0 auf dem Bildschirm liegt und wie viele Bildpunkte ein Meter hat: die Kamera schaut gerade auf die Spielebene.</summary>
    private void BildMitschreiben()
    {
        if (_mitschrift is not null && _laeuft)
        {
            var (nah, eins) = (_welt.Kamera.UnprojectPosition(new Vector3(_regeln!.Signal, 0, 0)), _welt.Kamera.UnprojectPosition(new Vector3(_regeln.Signal + 1, 0, 0)));
            _mitschrift.WriteLine(string.Create(CultureInfo.InvariantCulture, $"BILD {nah.X - (_regeln.Signal * (eins.X - nah.X)):R} {nah.Y:R} {eins.X - nah.X:R}"));
        }
    }

    private async void TafelMitschreiben(string titel)
    {
        // erst wenige Bilder nachdem sie zu sehen ist, steht fest, wo die Knoepfe liegen
        for (var bilder = 0; bilder < 3; bilder += _anzeige.Visible ? 1 : 0)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        _mitschrift?.WriteLine($"TAFEL {titel}|{string.Join("|", _anzeige.Knoepfe().Select(k => $"{k.Text};{(int)k.Mitte.X};{(int)k.Mitte.Y}"))}");
    }

    /// <summary>Nur mit <c>--zaehlen</c>: meldet je Tafel, ob sie mit allen Knoepfen ganz im Bild liegt (ARK-51: nie Text oder Knoepfe ausserhalb).</summary>
    private async void TafelPruefen(string titel)
    {
        for (var bilder = 0; bilder < 3; bilder += _anzeige.Visible ? 1 : 0)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        var (passt, wo, neben) = _anzeige.TafelImBild();
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"TAFEL {(passt ? "im Bild" : "RAGT HINAUS")} {(neben ? "nebeneinander" : "einspaltig")} {wo.Position.X:0},{wo.Position.Y:0} {wo.Size.X:0}x{wo.Size.Y:0} Bild {GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0} {titel}"));
        // ARK-66 L1: neben oder unter einer offenen Tafel steht kein Hinweis
        // (am Schluss an der Kueste ist die Meereswelt mit allen Hinweisen schon weg)
        var hinweise = _kueste is not null ? [] : _welt.Schilder.ImBild(_welt.Kamera).Select(h => h.Name).ToList();
        GD.Print("TAFEL Hinweise daneben: " + (hinweise.Count == 0 ? "keine" : "FEHLER " + string.Join(", ", hinweise)));
    }
}
