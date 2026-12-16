using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Werkzeug in Godot Stufe W1, Meldung WG-01 Frage 2a): nur die Stadt zeigen. Das Werkzeug zeigt in W1
/// nur, was diese Darstellung baut (Netze, Instanz-Saetze, Fernkaesten, Ampellichter im Zustand nach dem Aufbau); Figur, Autos,
/// Bus, Zug und Leute sind Teile des Spiels. Fuer den Bildvergleich Werkzeug = Spiel (0 Bildpunkte verschieden) blendet die
/// Bilderprobe des Spiels mit <c>--nur-stadt</c> genau diese Teile aus; ohne den Schalter ruft niemand diese Datei, das Spielbild
/// bleibt unveraendert.
/// </summary>
public partial class StadtBild
{
    /// <summary>Koerper der Stadt nach dem Aufbau (ohne alles, was das Spiel danach anhaengt).</summary>
    private protected readonly HashSet<GeometryInstance3D> _stadtKoerper = [];

    /// <summary>Am Ende von <see cref="Aufbauen"/>, bevor das Spiel Bewegtes anhaengt: die Koerper der Stadt merken.</summary>
    private protected void StadtKoerperMerken()
    {
        _stadtKoerper.Clear();
        _stadtKoerper.UnionWith(_koerper);
    }

    /// <summary>
    /// Je Bild: alle 3D-Knoten unter diesem Knoten, die nicht zur Stadt gehoeren (Figur, Bewegtes, Leute), unsichtbar; die
    /// Ampellichter (Art 4) so, wie der Aufbau sie setzt (sichtbar). Kamera, Umgebung und Licht bleiben.
    /// </summary>
    private protected void NurStadtZeigen()
    {
        if (_d is null || _netzKnoten is null)
        {
            return;
        }
        foreach (var kind in GetChildren())
        {
            if (kind is Node3D n and not Camera3D and not Light3D && !(n is GeometryInstance3D g && _stadtKoerper.Contains(g)))
            {
                n.Visible = false;
            }
        }
        for (var i = 0; i < _d.Netze.Count; i++)
        {
            if (_d.Netze[i].Art == 4 && _netzKnoten[i] is { } a)
            {
                a.Visible = true;
            }
        }
    }
}
