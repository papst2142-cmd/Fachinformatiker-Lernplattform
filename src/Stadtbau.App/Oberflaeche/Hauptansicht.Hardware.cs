using System.Globalization;
using Avalonia.Controls;
using Lernplattform.Core.Diagnose;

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
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                var hz = Lernplattform.Spiel.Systemwerte.Bildwiederholrate;
                var hzText = hz > 0 ? hz.ToString("0", CultureInfo.InvariantCulture) + " Hz" : "Bildrate unbekannt";
                if (top.Screens?.ScreenFromVisual(top) is { } s)
                {
                    var b = s.Bounds;
                    bildschirm = string.Create(CultureInfo.InvariantCulture,
                        $"{b.Width} × {b.Height} Bildpunkte, Skalierung {s.Scaling * 100:0} %, {hzText}{(b.Width >= b.Height ? ", quer" : ", hoch")}");
                }
                else
                {
                    var g = top.ClientSize;
                    bildschirm = string.Create(CultureInfo.InvariantCulture,
                        $"Fenster {g.Width:0} × {g.Height:0}, Skalierung {top.RenderScaling * 100:0} %, {hzText}");
                }
            }
        }
        catch (Exception)
        {
            // ohne Bildschirmangaben (unbekannt)
        }
        return Hardware.Sammeln(_ordner.Wurzel, Lernplattform.Spiel.StadtFlaeche.ZuletztGrafik ?? "3D-Ansicht in dieser Sitzung noch nicht geöffnet",
            bildschirm, "Stadtbau-Werkzeug (keine Grafikstufe)", "im Werkzeug nicht gemessen");
    }
}
