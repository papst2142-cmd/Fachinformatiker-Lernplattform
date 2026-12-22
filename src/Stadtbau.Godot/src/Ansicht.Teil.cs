using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Die 3D-Ansicht als Teil des Werkzeugs (<see cref="Flaeche.DreiAnsicht"/>): sie bekommt das offene <see cref="Projekt"/> statt einer
/// Datei, meldet in die Meldezeile des Werkzeugs und laesst Oeffnen, Speichern und Beenden dessen Fenster.
/// </summary>
public partial class Ansicht
{
    /// <summary>Was das Werkzeug mitgibt.</summary>
    internal sealed record Teil(Werkzeugordner Ordner, double Skala, Action<string> Melden);

    private Teil? _teil;
    private bool _ruht;

    /// <summary>Vor dem Einhaengen setzen.</summary>
    internal void AlsTeil(Teil teil) => _teil = teil;

    /// <summary>Kopfleiste: nur die Vorschau (Tag, Jahreszeit, Fest) bleibt, alles andere steht in der Kopfzeile des Werkzeugs.</summary>
    private void TeilEinrichten()
    {
        foreach (var k in _kopfReihe.GetChildren().OfType<Godot.Control>().TakeWhile(k => k != _lichtWahl))
        {
            k.Visible = false;
        }
        _meldung.Visible = false;
    }

    /// <summary>Die Ansicht ist zu sehen (falsch) oder nicht (wahr). Aenderungen dazwischen rechnet sie einmal, wenn sie wieder zu sehen ist.</summary>
    internal bool Ruht
    {
        get => _ruht;
        set
        {
            _ruht = value;
            if (!value && _neubauNoetig)
            {
                NeubauAnstossen();
            }
        }
    }

    /// <summary>Stadt des Projekts (ohne: die geltende Stadt 1) zeigen und an die Stelle <paramref name="ziel"/> gehen.</summary>
    internal void Zeigen(Projekt? projekt, string? ziel)
    {
        var gleich = projekt is null ? _projekt is null && _fassung is not null : ReferenceEquals(projekt, _projekt);
        if (!gleich)
        {
            // eine Rechnung fuer die vorige Stadt laeuft zu Ende und wird vergessen
            _rechnen = null;
            EntwurfSchliessen();
            InnenSchliessen();
            StadtSchliessen();
            if (projekt is not null)
            {
                ProjektZeigen(projekt);
            }
            else
            {
                FassungOeffnen(GodotAnsicht.Fassungen(Quelle.Lesen)[^1]);
            }
        }
        else if (ziel != GodotAnsicht.ZielEntwurf && EntwurfOffen)
        {
            // der angefangene Entwurf: erst fragen
            EntwurfZurueckFragen();
        }
        else if (InnenOffen && GodotAnsicht.InnenAus(ziel) != _innenOrt)
        {
            InnenSchliessen();
        }
        ModelleUndBlueprintsZeigen();
        _ziel = ziel;
    }
}
