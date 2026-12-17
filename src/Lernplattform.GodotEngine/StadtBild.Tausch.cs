using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L2, Sammelliste 596): die gezeigte Stadt gegen eine neu gerechnete tauschen, ohne Ladebild
/// und ohne Neustart (wie das alte Spiel der App, das seine Szene nach einer neuen Signatur neu baut). Alles, was zur Stadt gehoert
/// (Netze, Instanz-Saetze, Fernkaesten, ihre Materialien und die Zwischenwerte der Stadtteile), wird weggeraeumt und mit
/// <see cref="Aufbauen"/> neu angelegt; was nicht zur Stadt gehoert (Figur, Autos, Leute und ihre Materialien), bleibt. Die Programme
/// (Shader) bleiben dieselben, die Figur bleibt an ihrem Ort.
/// </summary>
public partial class StadtBild
{
    /// <summary>Wie oft die Stadt getauscht wurde (Bericht, Proben).</summary>
    private protected int _getauscht;

    /// <summary>Das Spiel raeumt hier seine eigenen Zwischenwerte zur alten Stadt weg (Durchsicht, Ampeln ...).</summary>
    private protected virtual void VorDemTausch()
    {
    }

    /// <summary>Das Spiel setzt hier seine Zwischenwerte zur neuen Stadt (nach <see cref="Aufbauen"/>).</summary>
    private protected virtual void NachDemTausch()
    {
    }

    /// <summary>Laeuft gerade ein Tausch (die Haken von <see cref="Aufbauen"/> wissen so, dass die Stadt schon einmal stand).</summary>
    private protected bool TauschLaeuft { get; private set; }

    private protected void StadtTauschen(Stadtdaten d)
    {
        VorDemTausch();
        // was nicht zur Stadt gehoert, bleibt (Figur, Bewegtes, Leute); die Koerper der Stadt kommen weg
        var andere = _koerper.Where(k => !_stadtKoerper.Contains(k)).ToList();
        foreach (var k in _stadtKoerper)
        {
            if (GodotObject.IsInstanceValid(k))
            {
                RemoveChild(k);
                k.QueueFree();
            }
        }
        _stadtKoerper.Clear();
        _koerper.Clear();
        _fern = null;
        // Materialien: nur die des Bewegten bleiben (ihre Programme und Werte gelten weiter); die der Stadt und alle davon
        // abgeleiteten (Durchsicht) kommen weg. Die neuen der Stadt stehen danach wieder vorn (_materialien[0] = Stadt).
        var bewegt = _materialien.Where(_bewegtMaterialien.Contains).ToList();
        _materialien.Clear();
        foreach (var m in _matTeil.Keys.Where(m => !_bewegtMaterialien.Contains(m)).ToList())
        {
            _matTeil.Remove(m);
        }
        _instanzMaterialien.RemoveWhere(m => !_bewegtMaterialien.Contains(m));
        _bodenMaterialien.Clear();
        // Zwischenwerte der Stadtteile, Saetze und Fernkaesten
        _netzKnoten = [];
        _saetzeKnoten.Clear();
        _flaechenTeile.Clear();
        Array.Clear(_teilZahl);
        _geladen.Clear();
        _flickenKachel.Clear();
        _satzDaten.Clear();
        _satzAuswahl.Clear();
        _letzteKamera = default;
        _instanzenNeu = true;
        _fernSichtbar.Clear();
        _fernNeu.Clear();
        _fernSchluessel = "";
        _gruenAngewandt = null;
        _teilAngewandt = -1;
        _ersatzNamen = [];
        TauschLaeuft = true;
        try
        {
            Aufbauen(d, tausch: true);
        }
        finally
        {
            TauschLaeuft = false;
        }
        _koerper.AddRange(andere);
        _materialien.AddRange(bewegt);
        _getauscht++;
        NachDemTausch();
    }
}
