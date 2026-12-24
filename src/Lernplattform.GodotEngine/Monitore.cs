using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Patch 2 Teil 1 (Weisung GU-45au, Kurzplan GU-81 Abschnitt 1): die eine Stelle, an der Spiel und Werkzeug Godots Monitore lesen
/// (<c>Performance.GetMonitor</c>). Reihenfolge wie <see cref="MonitorVerlauf.Werte"/>. Nur selten aufrufen (alle 10 s, Ende einer
/// Messung); je Bild liest das Spiel weiter nur, was es schon vorher las (Aufrufe, Dreiecke, Zeiten des RenderingServer).
/// </summary>
public static class Monitore
{
    /// <summary>Alle Werte jetzt (Bytes, Anzahl, Sekunden, Zaehler).</summary>
    public static double[] Lesen() =>
    [
        Performance.GetMonitor(Performance.Monitor.MemoryStatic),
        GC.GetGCMemoryInfo().HeapSizeBytes,
        Performance.GetMonitor(Performance.Monitor.ObjectCount),
        Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
        Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
        Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount),
        Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed),
        Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed),
        Performance.GetMonitor(Performance.Monitor.RenderBufferMemUsed),
        Performance.GetMonitor(Performance.Monitor.TimeProcess),
        Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess),
        Uebersetzungen(),
    ];

    /// <summary>Shader-Uebersetzungen seit dem Start, alle fuenf Arten zusammen (Godot zaehlt nur hoch).</summary>
    public static long Uebersetzungen() =>
        (long)(Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh)
        + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw)
        + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization));
}
