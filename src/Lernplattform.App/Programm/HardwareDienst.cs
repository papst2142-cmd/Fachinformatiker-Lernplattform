using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.GodotTeil;

namespace Lernplattform.Programm;

/// <summary>
/// Weisung P12-499 (Sammelliste 487): Angaben fuer den Block „Gerät und Hardware“ im Problembericht, die nur die Oberflaeche
/// kennt (Grafik des Spiels, Bildschirm, Bildzeiten). Der Bericht wird im Hintergrund gebaut: die Oberflaeche merkt sich
/// die Werte vorher (<see cref="BildschirmMerken"/>, Grafik beim Start des Spiels), der Bericht liest nur die Merker.
/// </summary>
public static partial class HardwareDienst
{
    /// <summary>
    /// Bildschirm des Fensters merken (nur im Oberflaechen-Faden). Sammelliste 490 W2: am Windows-PC stand „unbekannt“, weil
    /// die Diagnose beim ersten Oeffnen noch nicht im Fenster haengt (kein TopLevel); dann gilt das Hauptfenster der App.
    /// </summary>
    public static void BildschirmMerken(Visual? sicht)
    {
        try
        {
            if (((sicht is null ? null : TopLevel.GetTopLevel(sicht)) ?? Hauptfenster()) is { } top && BildschirmText(top) is { } text)
            {
                _bildschirm = text;
            }
        }
        catch (Exception)
        {
            // Bericht geht auch ohne Bildschirmangaben (unbekannt)
        }
    }

    /// <summary>Hauptfenster (PC) bzw. Hauptansicht (Android) der laufenden App; null ohne App (Tests).</summary>
    private static TopLevel? Hauptfenster() => Application.Current?.ApplicationLifetime switch
    {
        Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime d => d.MainWindow,
        Avalonia.Controls.ApplicationLifetimes.ISingleViewApplicationLifetime s => TopLevel.GetTopLevel(s.MainView),
        _ => null,
    };

    /// <summary>
    /// Sammelliste 490 W2: Bildschirm, auf dem das Fenster steht (Bildpunkte, Skalierung, Bildrate, Ausrichtung, bei mehreren
    /// Bildschirmen die Anzahl); auch fuer die Hardware-Datei des Werkzeugs. Bildrate: Android von der Plattform, Windows ueber
    /// den Bildschirm des Fensters, sonst unbekannt.
    /// </summary>
    public static string? BildschirmText(TopLevel top)
    {
        var hz = Lernplattform.Spiel.Systemwerte.Bildwiederholrate;
        if (hz <= 0)
        {
            // Sammelliste 490 W2/M3/L4: Windows ueber den Bildschirm des Fensters, Mac ueber CoreGraphics, Linux ueber xrandr
            hz = Hardware.BildrateDesBildschirms(top.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero);
        }
        var anzahl = top.Screens?.ScreenCount ?? 0;
        if (top.Screens?.ScreenFromVisual(top) is { } s)
        {
            var b = s.Bounds;
            return Hardware.BildschirmPcText(b.Width, b.Height, s.Scaling, hz, anzahl);
        }
        var g = top.ClientSize;
        return "Fenster " + Hardware.BildschirmPcText((int)g.Width, (int)g.Height, top.RenderScaling, hz, anzahl);
    }
}
