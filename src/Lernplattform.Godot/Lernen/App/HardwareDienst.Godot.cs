using Godot;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Programm;

/// <summary>
/// Eine Engine U4 (EE-W34): Bildschirm des Fensters fuer den Block „Gerät und Hardware“ mit Godot-Mitteln (DisplayServer: Bildschirm
/// des Fensters, Groesse, Skalierung, Bildrate, Anzahl). Die App las dieselben Werte ueber Avalonia (<c>HardwareDienst.BildschirmText</c>).
/// Nur im Oberflaechen-Faden; der Bericht liest nur den Merker.
/// </summary>
public static partial class HardwareDienst
{
    /// <summary>Bildschirm merken, auf dem das Hauptfenster steht.</summary>
    public static void BildschirmMerken()
    {
        try
        {
            var s = DisplayServer.WindowGetCurrentScreen();
            var groesse = DisplayServer.ScreenGetSize(s);
            var hz = DisplayServer.ScreenGetRefreshRate(s);
            _bildschirm = Hardware.BildschirmPcText(groesse.X, groesse.Y, DisplayServer.ScreenGetScale(s), hz > 0 ? hz : 0,
                DisplayServer.GetScreenCount());
        }
        catch (Exception)
        {
            // Bericht geht auch ohne Bildschirmangaben (unbekannt)
        }
    }
}
