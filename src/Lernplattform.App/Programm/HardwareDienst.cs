using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;

namespace Lernplattform.Programm;

/// <summary>
/// Weisung P12-499 (Sammelliste 487): Angaben fuer den Block „Gerät und Hardware“ im Problembericht, die nur die Oberflaeche
/// kennt (Grafik des Spiels, Bildschirm, Bildzeiten). Der Bericht wird im Hintergrund gebaut: die Oberflaeche merkt sich
/// die Werte vorher (<see cref="BildschirmMerken"/>, Grafik beim Start des Spiels), der Bericht liest nur die Merker.
/// </summary>
public static class HardwareDienst
{
    /// <summary>Grafik-Zeile des Spiels (OpenGL, Renderer, Treiber), gesetzt beim Start der 3D-Flaeche; null = noch nicht geoeffnet.</summary>
    public static string? Grafik => Lernplattform.Spiel.StadtFlaeche.ZuletztGrafik;

    /// <summary>Bildzeiten der 3D-Flaeche dieser Sitzung (null = Spiel nicht geoeffnet).</summary>
    public static BildZeiten? Zeiten => Lernplattform.Spiel.StadtFlaeche.ZuletztZeiten;

    private static string? _bildschirm;

    /// <summary>Bildschirm des Fensters merken (nur im Oberflaechen-Faden).</summary>
    public static void BildschirmMerken(Visual? sicht)
    {
        try
        {
            if (TopLevel.GetTopLevel(sicht) is not { } top)
            {
                return;
            }
            var hz = Lernplattform.Spiel.Systemwerte.Bildwiederholrate;
            var hzText = hz > 0 ? hz.ToString("0", CultureInfo.InvariantCulture) + " Hz" : "Bildrate unbekannt";
            if (top.Screens?.ScreenFromVisual(top) is { } s)
            {
                var b = s.Bounds;
                // Ausrichtung auf jedem Geraet (wichtig bei Handy und Tablet; am PC steht dort meist „quer“)
                var lage = b.Width >= b.Height ? ", quer" : ", hoch";
                _bildschirm = string.Create(CultureInfo.InvariantCulture,
                    $"{b.Width} × {b.Height} Bildpunkte, Skalierung {s.Scaling * 100:0} %, {hzText}{lage}");
            }
            else
            {
                var g = top.ClientSize;
                _bildschirm = string.Create(CultureInfo.InvariantCulture,
                    $"Fenster {g.Width:0} × {g.Height:0}, Skalierung {top.RenderScaling * 100:0} %, {hzText}");
            }
        }
        catch (Exception)
        {
            // Bericht geht auch ohne Bildschirmangaben (unbekannt)
        }
    }

    /// <summary>Leistungs-Einstellungen: Grafikstufe, Bilder je Sekunde hoechstens, Vollbild.</summary>
    public static string Leistung(System.Text.Json.Nodes.JsonObject werte)
    {
        var stufe = Grafikstufen.Lesen(werte);
        var bilder = Grafikstufen.Aktuell(werte).BilderHoechstens;
        return "Grafikstufe " + (stufe is { } st ? Grafikstufen.Name(st) : "noch nicht gewählt")
            + " · Bilder je Sekunde " + (bilder > 0 ? "höchstens " + bilder.ToString(CultureInfo.InvariantCulture) : "so oft wie der Bildschirm")
            + " · Vollbild " + (VollbildWahl.Lesen(werte) ? "an" : "aus");
    }

    /// <summary>Bilder je Sekunde im Mittel und langsamstes Bild dieser Sitzung.</summary>
    public static string SpielText(BildZeiten? zeiten)
    {
        if (zeiten is null || zeiten.Gesamt == 0 || zeiten.SummeMs <= 0)
        {
            return "in dieser Sitzung noch nicht gespielt (Bildzeiten früherer Sitzungen stehen in spiel_bilder.log)";
        }
        var mittel = zeiten.Gesamt / (zeiten.SummeMs / 1000.0);
        return string.Create(CultureInfo.InvariantCulture,
            $"diese Sitzung {zeiten.Gesamt} Bilder, im Mittel {mittel:0} Bilder je Sekunde, langsamstes Bild {zeiten.LangsamsteMs:0} ms").Replace('.', ',');
    }

    /// <summary>Zeilen des Blocks (im Hintergrund).</summary>
    public static IEnumerable<string> Zeilen()
    {
        var ordner = Core.Daten.Ablage.Datenordner();
        // Weisung P12-506 Punkt 5: ohne Spiel in dieser Sitzung die letzte Grafik aus spiel_bilder.log („aus früherer Sitzung“)
        return Hardware.Zeilen(Hardware.Sammeln(ordner, Hardware.GrafikOderFrueher(Grafik, ordner, "Spiel in dieser Sitzung noch nicht geöffnet"),
            _bildschirm, Leistung(Zustand.Werte), SpielText(Zeiten)));
    }
}
