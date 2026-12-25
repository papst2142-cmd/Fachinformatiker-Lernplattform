using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.7 (Weisung GU-45bh, Meldung GU-90): die eine Stelle, an der Spiel und Werkzeug Godot beenden. Godot 4.8 bleibt beim Beenden
/// sonst ewig haengen, wenn noch Auftraege niedrigen Vorrangs in der Schlange der Hilfsarbeiter stehen (unter Vulkan uebersetzt die
/// Grafik kurz nach dem Start ihre Pipelines so): <c>WorkerThreadPool::exit_languages_threads()</c> wartet, bis jeder Hilfsarbeiter
/// "untaetig" meldet, das meldet er nur bei leeren Schlangen, und schlafende Arbeiter werden danach nie mehr geweckt (Fenster bleibt
/// sichtbar, Prozess bleibt; im Container 12 von 12 Laeufen beim Schliessen nach 10 s). Darum vor dem Beenden: nichts mehr zeichnen
/// (sonst kommen im letzten Bild neue Auftraege dazu), einen eigenen leeren Auftrag niedrigen Vorrangs hinten anstellen und auf ihn
/// warten. Die Schlange niedrigen Vorrangs laeuft der Reihe nach, also sind danach alle frueheren Auftraege durch.
/// Alle Stellen, die Godot beenden, rufen <see cref="Beenden"/> (Gegenliste <c>GodotEndeTests</c>); das Fenster-X laeuft mit
/// <c>AutoAcceptQuit = false</c> ueber die Benachrichtigung <c>NotificationWMCloseRequest</c> ebenfalls hierher.
/// </summary>
public static class GodotEnde
{
    /// <summary>Schalter nur fuer die Gegenprobe der Ende-Probe (Job godot_spiel): ohne Leeren, Godot haengt dann wie vorher.</summary>
    public const string OhneLeerenSchalter = "--ende-ohne-leeren";

    private static bool _laeuft;

    /// <summary>
    /// Haelt Zeichnen und Verarbeitung an und beendet Godot mit <paramref name="code"/> im naechsten Bild, nachdem die Schlange der
    /// Hilfsarbeiter geleert ist (ausser mit <see cref="OhneLeerenSchalter"/>). Zweiter Aufruf (zweites Fenster-X) tut nichts.
    /// Warum erst im naechsten Bild (Ende-Probe 25.12., 2 von 16 Laeufen mit warmem Shader-Vorrat hingen trotz Leeren): der Rest des
    /// laufenden Bildes (Vorwaermen, _Process anderer Knoten) stellt nach dem Leeren neue Pipeline-Auftraege an; Godot beendet erst am
    /// Ende des Bildes. Mit angehaltener Verarbeitung kommt im naechsten Bild nichts mehr dazu, dort wird geleert und beendet.
    /// </summary>
    public static void Beenden(SceneTree baum, int code = 0)
    {
        if (_laeuft)
        {
            return;
        }
        _laeuft = true;
        var ohneLeeren = Array.IndexOf(OS.GetCmdlineUserArgs(), OhneLeerenSchalter) >= 0;
        if (ohneLeeren)
        {
            GD.Print($"GODOTENDE ohne_leeren code={code}");
            baum.Quit(code);
            return;
        }
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        RenderingServer.RenderLoopEnabled = false;
        baum.Root.ProcessMode = Node.ProcessModeEnum.Disabled;
        baum.Connect(SceneTree.SignalName.ProcessFrame, Callable.From(() =>
        {
            Leeren();
            GD.Print($"GODOTENDE geleert ms={uhr.ElapsedMilliseconds} code={code}");
            baum.Quit(code);
        }), (uint)GodotObject.ConnectFlags.OneShot);
    }

    private static void Leeren()
    {
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "GodotEnde");
        WorkerThreadPool.WaitForTaskCompletion(letzter);
    }
}
