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
        RenderingServer.RenderLoopEnabled = false;
        await TonAus(baum);
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "ArkadeEnde");
        WorkerThreadPool.WaitForTaskCompletion(letzter);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        baum.Quit();
    }

    /// <summary>
    /// Nimmt allen Spielern ihren Ton weg (das haelt ihn an) und wartet, bis Godot jeden davon wirklich freigegeben hat. Das dauert mehrere Mischungen und
    /// Bilder: Der Tonfaden blendet erst aus, und aufgeraeumt wird nur in einem Bild, in dem er gerade nicht mischt. Eine feste Zahl Bilder reicht deshalb
    /// nicht. Haelt das Spiel einen Ton selbst fest, wird er nie frei; dann genuegen 20 Bilder mit je einer neuen Mischung. Mischt eine Sekunde lang
    /// niemand, gibt es keinen Tonfaden. Den Szenenbaum dafuer nicht anhalten: Pause und Stopp zugleich lassen einen Ton haengen.
    /// </summary>
    private static async Task TonAus(SceneTree baum)
    {
        static double LetzteMischung() => Time.GetTicksUsec() / 1e6 - AudioServer.GetTimeSinceLastMix();
        var toene = new HashSet<ulong>();
        var (bilder, zuletzt) = (0, LetzteMischung());
        do
        {
            Wegnehmen(baum, toene);
            // auch .NET haelt weggeworfene Verweise auf die Toene, bis der Aufraeumer laeuft
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await baum.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            var jetzt = LetzteMischung();
            bilder += jetzt > zuletzt + 0.002 ? 1 : 0;
            zuletzt = jetzt;
        }
        while (toene.Any(GodotObject.IsInstanceIdValid) && bilder < 20 && AudioServer.GetTimeSinceLastMix() < 1);
    }

    private static void Wegnehmen(SceneTree baum, HashSet<ulong> toene)
    {
        foreach (var p in baum.Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>())
        {
            if (p.Stream is { } ton)
            {
                toene.Add(ton.GetInstanceId());
                p.Stream = null;
            }
        }
    }
}
