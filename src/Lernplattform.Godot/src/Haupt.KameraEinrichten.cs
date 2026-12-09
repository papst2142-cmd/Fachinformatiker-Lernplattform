using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-73 Punkt 3): Markierung beim Einrichten wie die App (<see cref="KameraEinrichten.Markierung"/>):
/// Vorschau-Quader gruen/gelb/rot bzw. Rahmen um das gewaehlte Moebel, als Netz des Kerns mit dem durchscheinenden Material des
/// Innenraums (Raster wie uDurch = 1 der App, StadtFlaeche.GlSchicht.Markierung; Fund V1 GP-77; P2-D,
/// immer Tageslicht) unter dem Raumknoten; neu gebaut nur bei neuem Schluessel oder neuem Raum. Das Tippen geht ueber die Kamera
/// (<see cref="KameraFuehrung.Tippen"/> -> Kern).
/// </summary>
public partial class Haupt
{
    private MeshInstance3D? _einrichtenMarke;
    private string _einrichtenSchluessel = "";
    private Node3D? _einrichtenRaum;

    partial void EinrichtenNachKamera(KameraFuehrung f)
    {
        var mark = KameraEinrichten.Markierung(f.Spiel);
        if (mark is null || _innenKnoten is null || _innenMatDurch is null)
        {
            EinrichtenMarkeWeg();
            return;
        }
        if (_einrichtenMarke is not null && mark.Value.Schluessel == _einrichtenSchluessel && ReferenceEquals(_einrichtenRaum, _innenKnoten))
        {
            return;
        }
        EinrichtenMarkeWeg();
        var netz = Lernplattform.Core.Spiel.Probe.Netz.Aus(mark.Value.Teile);
        var indizes = new int[netz.Indizes.Count];
        for (var i = 0; i < indizes.Length; i++)
        {
            indizes[i] = (int)netz.Indizes[i];
        }
        _einrichtenMarke = InnenNetz(([.. netz.Ecken], indizes), _innenMatDurch);
        _einrichtenSchluessel = mark.Value.Schluessel;
        _einrichtenRaum = _innenKnoten;
    }

    private void EinrichtenMarkeWeg()
    {
        if (_einrichtenMarke is not null && IsInstanceValid(_einrichtenMarke))
        {
            _einrichtenMarke.QueueFree();
        }
        _einrichtenMarke = null;
        _einrichtenSchluessel = "";
        _einrichtenRaum = null;
    }
}
