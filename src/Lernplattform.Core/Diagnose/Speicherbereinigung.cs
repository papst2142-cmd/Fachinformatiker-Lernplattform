using System.Globalization;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Weisung L-60: die Lernplattform am PC und Mac bereinigt den Speicher auf allen Kernen (Server-GC, Einstellung
/// <c>ServerGarbageCollection</c> in <c>Lernplattform.Desktop.csproj</c>). Mit einem einzigen Faden (Workstation-GC) hielten
/// die Bereinigungen das Programm am Mac bis ueber 1 s an (Seitenwechsel, Nachladen einer Fachrichtung). Der Start-Test
/// schreibt die Zeile und zaehlt einen Fund, wenn die Einstellung fehlt.
/// </summary>
public static class Speicherbereinigung
{
    /// <summary>Zeile fuer die Messdatei und ob sie ein Fund ist.</summary>
    /// <param name="server">laeuft die Bereinigung auf allen Kernen (<c>GCSettings.IsServerGC</c>)</param>
    /// <param name="hintergrund">Hintergrund-Bereinigung an (<c>GCSettings.LatencyMode</c> nicht Batch)</param>
    /// <param name="werte">Einstellungen der Laufzeit (<c>GC.GetConfigurationVariables()</c>)</param>
    /// <param name="kerne">Zahl der Kerne</param>
    public static (string Zeile, bool Fund) Pruefen(bool server, bool hintergrund, IReadOnlyDictionary<string, object> werte, int kerne)
    {
        var datas = server && werte.TryGetValue("GCDynamicAdaptationMode", out var m) && Convert.ToInt64(m, CultureInfo.InvariantCulture) == 1;
        var heaps = werte.TryGetValue("GCHeapCount", out var h) ? Convert.ToString(h, CultureInfo.InvariantCulture) : "?";
        var zeile = string.Create(CultureInfo.InvariantCulture,
            $"Speicherbereinigung (L-60): {(server ? "alle Kerne (Server)" : "ein Faden (Workstation)")}, Hintergrund {(hintergrund ? "an" : "aus")}, DATAS {(datas ? "an" : "aus")}, Heaps {heaps}, {kerne} Kerne");
        return server
            ? (zeile, false)
            : (zeile + "\n  FEHLER: " + zeile + " - erwartet alle Kerne (ServerGarbageCollection in Lernplattform.Desktop.csproj)", true);
    }
}
