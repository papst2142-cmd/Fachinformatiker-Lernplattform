using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Reiter „3D-Ansicht“ und „Gebäude entwerfen“, dazu „In 3D bauen“ und „Räume des Spiels“ in 3D: die Ansicht aus
/// <see cref="StadtbauApp.Drei"/> steht im selben Fenster an der Stelle der Karte und arbeitet auf demselben Projekt.
/// </summary>
public partial class Hauptansicht
{
    private Border? _dreiAnsicht;

    /// <summary>Zeigt das Fenster gerade 3D (Stadt, Innenraum oder „Gebäude entwerfen“)?</summary>
    public bool ZeigtDrei => _dreiAnsicht is not null && ReferenceEquals(_inhalt.Content, _dreiAnsicht);

    /// <summary>3D mit dem offenen Projekt zeigen. <paramref name="ziel"/>: <see cref="GodotAnsicht.ZielSchalter"/>. Ohne Projekt
    /// nur fuer „Gebäude entwerfen“.</summary>
    public void DreiZeigen(string? ziel = null)
    {
        if (_projekt is null && ziel != GodotAnsicht.ZielEntwurf)
        {
            return;
        }
        if (StadtbauApp.Drei is not { } drei)
        {
            Melden(Texte.Ansicht3DFehlt);
            return;
        }
        Karte.SetzenBeenden();
        _innen = false;
        _geschichteOffen = false;
        drei.Meldung = Melden;
        if (_dreiAnsicht is null)
        {
            _dreiAnsicht = new Border { Child = drei.Platz };
            // im Editor gespeicherte Gebaeude stehen danach links bei den Blueprints
            drei.Platz.Gezeigt += da =>
            {
                if (!da && _projekt is not null)
                {
                    BlueprintsZeigen();
                }
            };
        }
        _inhalt.Content = _dreiAnsicht;
        drei.Zeigen(_projekt, ziel);
        drei.Platz.Focus();
        KnoepfeFreigeben();
    }
}
