using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// S 0.83.0 Schritt 1 (Weisung P12-999, WG-08 Abschnitt 3): das Godot-Werkzeug baut die Stadt nach jeder Aenderung neu. Damit das
/// Bild danach genau dem Bild nach frischem Oeffnen derselben Datei gleicht, baut <see cref="StadtAbbauen"/> alles ab, was
/// <see cref="Aufbauen"/> angelegt hat (Knoten, Materialien, Saetze, Stadtteile, Fernkaesten), und setzt jeden Merker der Stadt auf
/// den Stand vor dem ersten Aufbau. Kamera, Umgebung, Licht, Grafik-Wahl und Oberflaeche bleiben. Das Spiel ruft es nicht auf (sein
/// Bild bleibt gleich).
/// </summary>
public partial class StadtBild
{
    /// <summary>Die gebaute Stadt ganz abbauen (danach <see cref="Aufbauen"/> wie beim ersten Mal).</summary>
    private protected void StadtAbbauen()
    {
        foreach (var k in _koerper)
        {
            if (GodotObject.IsInstanceValid(k))
            {
                if (k.GetParent() == this)
                {
                    RemoveChild(k);
                }
                k.QueueFree();
            }
        }
        _koerper.Clear();
        _stadtKoerper.Clear();
        _saetzeKnoten.Clear();
        _netzKnoten = [];
        _fern = null;
        _fernLage = [];
        _fernNormale = [];
        _fernFarbe = [];
        _fernIndizes = [];
        _materialien.Clear();
        _matTeil.Clear();
        _instanzMaterialien.Clear();
        _bodenMaterialien.Clear();
        _bewegtMaterialien.Clear();
        _geladen.Clear();
        _flickenKachel.Clear();
        _satzDaten.Clear();
        _satzAuswahl.Clear();
        _fernSichtbar.Clear();
        _fernNeu.Clear();
        _fernSchluessel = "";
        _ersatzNamen = [];
        _gruenAngewandt = null;
        _teilAngewandt = -1;
        _instanzenNeu = true;
        _letzteKamera = default;
        _flaechenTeile.Clear();
        Array.Clear(_teilZahl);
        _d = null;
    }
}
