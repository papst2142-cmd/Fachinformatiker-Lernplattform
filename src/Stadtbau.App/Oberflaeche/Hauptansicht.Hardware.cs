using Avalonia.Controls;
using Lernplattform.Core.Diagnose;
using Stadtbau.Core;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.70.0 (Nico P12-504, Antwort 3a zu P12-321): Angaben fuer die Textdatei „Gerät und Hardware“ bei „An CC senden“, wie der
/// Block im Problembericht der Lernplattform (<see cref="Hardware"/>). Was nur die Oberflaeche kennt (Grafik der 3D-Ansicht,
/// Bildschirm), liest sie hier im Oberflaechen-Faden; den Rest sammelt der Kern. Kein Lesefehler verhindert das Senden.
/// </summary>
public sealed partial class Hauptansicht
{
    private Hardware.Angaben HardwareAngaben()
    {
        string? bildschirm = null;
        try
        {
            // Sammelliste 490 W2: derselbe Bildschirm-Text wie im Problembericht der Lernplattform (mit Bildrate am Windows-PC)
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                bildschirm = Lernplattform.Programm.HardwareDienst.BildschirmText(top);
            }
        }
        catch (Exception)
        {
            // ohne Bildschirmangaben (unbekannt)
        }
        return Hardware.Sammeln(_ordner.Wurzel, GodotAnsicht.GrafikGemerkt(_ordner) ?? "3D-Fenster auf diesem Gerät noch nicht geöffnet",
            bildschirm, "Stadtbau-Werkzeug (keine Grafikstufe)", "im Werkzeug nicht gemessen");
    }
}
