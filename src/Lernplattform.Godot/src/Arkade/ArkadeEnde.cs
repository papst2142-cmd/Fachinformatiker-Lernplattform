using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Beendet das Programm, ohne haengen zu bleiben. Godot 4.8 wartet beim Beenden mit Vulkan ewig auf seine Hilfsarbeiter, wenn noch Auftraege
/// mit niedrigem Vorrang anstehen (die Grafik uebersetzt kurz nach dem Start ihre Shader im Hintergrund): Fenster weg, Programm noch da.
/// Deshalb nichts mehr zeichnen (sonst kommen im letzten Bild neue Auftraege dazu), einen eigenen Auftrag hinten anstellen und auf ihn
/// warten, dann ist die Schlange leer.
/// Dazu raeumt .NET vorher seine weggeworfenen Godot-Dinge auf (jedes Tasten- und Mausereignis ist eines): Laeuft der Aufraeumer erst, wenn
/// Godot schon abbaut, greift er in freigegebenen Speicher und das Programm stuerzt beim Beenden ab.
/// Und die Musik muss vorher aus sein: Godot gibt einen laufenden Ton erst frei, wenn der Tonfaden ihn ausgeblendet hat. Wer vorher beendet, laesst
/// ihn liegen („2 resources still in use at exit“).
/// </summary>
public static class ArkadeEnde
{
    private static bool _laeuft;

    public static async void Beenden(SceneTree baum)
    {
        if (_laeuft)
        {
            return;
        }
        _laeuft = true;
        await TonAus(baum);
        RenderingServer.RenderLoopEnabled = false;
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "ArkadeEnde");
        WorkerThreadPool.WaitForTaskCompletion(letzter);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        baum.Quit();
    }

    /// <summary>
    /// Haelt alle Toene an, auch die, die gerade noch anfangen, und wartet, bis Godot sie losgelassen hat (wenige Bilder); ohne Tonfaden nach einer
    /// halben Sekunde trotzdem weiter. Den Szenenbaum dafuer nicht anhalten: Pause und Stopp zugleich lassen einen Ton haengen.
    /// </summary>
    private static async Task TonAus(SceneTree baum)
    {
        var start = Time.GetTicksMsec();
        List<AudioStreamPlayback> laufend = [];
        do
        {
            foreach (var p in baum.Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>().Where(p => p.Playing))
            {
                laufend.Add(p.GetStreamPlayback());
                p.Stop();
            }
            await baum.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        }
        // eine Zaehlung bleibt: die eigene hier
        while (laufend.Any(t => t.GetReferenceCount() > 1) && Time.GetTicksMsec() - start < 500);
        laufend.ForEach(t => t.Dispose());
    }
}
