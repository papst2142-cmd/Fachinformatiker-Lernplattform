using System.Runtime;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-60: Art der Speicherbereinigung des laufenden Programms (Zeile, Fund ohne Server-GC). Der Start-Test
    /// (LaufAsync) laeuft nur am PC und Mac; Android hat eine andere Laufzeit und nutzt nur die Touch-Probe.
    /// </summary>
    private static int SpeicherbereinigungPruefen()
    {
        var (zeile, fund) = Core.Diagnose.Speicherbereinigung.Pruefen(GCSettings.IsServerGC,
            GCSettings.LatencyMode != GCLatencyMode.Batch, GC.GetConfigurationVariables(), Environment.ProcessorCount);
        Messwerte.Notiere(zeile);
        return fund ? 1 : 0;
    }
}
