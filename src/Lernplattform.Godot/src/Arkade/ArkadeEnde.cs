using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Beendet das Programm, ohne haengen zu bleiben. Godot 4.8 wartet beim Beenden mit Vulkan ewig auf seine Hilfsarbeiter, wenn noch Auftraege
/// mit niedrigem Vorrang anstehen (die Grafik uebersetzt kurz nach dem Start ihre Shader im Hintergrund): Fenster weg, Programm noch da.
/// Deshalb nichts mehr zeichnen (sonst kommen im letzten Bild neue Auftraege dazu), einen eigenen Auftrag hinten anstellen und auf ihn
/// warten, dann ist die Schlange leer.
/// Dazu raeumt .NET vorher seine weggeworfenen Godot-Dinge auf (jedes Tasten- und Mausereignis ist eines): Laeuft der Aufraeumer erst, wenn
/// Godot schon abbaut, greift er in freigegebenen Speicher und das Programm stuerzt beim Beenden ab.
/// </summary>
public static class ArkadeEnde
{
    public static void Beenden(SceneTree baum)
    {
        RenderingServer.RenderLoopEnabled = false;
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "ArkadeEnde");
        WorkerThreadPool.WaitForTaskCompletion(letzter);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        baum.Quit();
    }
}
