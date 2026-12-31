using System.Runtime.CompilerServices;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// <c>--handleprobe</c>: stellt Godots Meldung „Handle is not initialized“ sicher nach (ARK-103). Sie kommt so: Laesst das Spiel ein Modell los, gibt Godot
/// es frei, die Stoffe und Bilder daraus haelt dann nur noch ihr Verweis in C#. Raeumt .NET diese Verweise weg, melden sie sich erst einen Augenblick spaeter
/// bei Godot ab. Laedt das Spiel genau dazwischen dasselbe Modell noch einmal, nimmt Godot die alten Stoffe wieder, findet ihren Verweis tot vor und merkt
/// sich „schwach, aber leer“. Beim naechsten Griff nach dem Stoff faellt es darueber. Die Probe haelt den Abmelder in diesem Augenblick an, fuer jedes
/// Modell des Spiels einmal, und zaehlt jeden Fehler, den Godot ausgibt.
/// </summary>
public sealed partial class Neustart
{
    private static readonly ManualResetEventSlim Steht = new(), Weiter = new();

    private async void Handleprobe()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SetProcess(false);
        var zaehler = new Fehlerzaehler();
        OS.AddLogger(zaehler);
        var grafik = _ordner + "/grafik/";
        string[] modelle = [.. new[] { "roboter/", "station/" }.SelectMany(o => ResourceLoader.ListDirectory(grafik + o).Where(d => d.EndsWith(".gltf", StringComparison.Ordinal)).Select(d => o + d[..^5]))];
        var (schlecht, stoffe) = (0, 0);
        foreach (var m in modelle)
        {
            var vorher = zaehler.Zahl;
            stoffe += Anfassen(m);
            // das Modell ist weg, seine Stoffe haelt nur noch C# (die beiden Bereinigungen machen sie alt genug fuer den naechsten Schritt)
            Bereinigen();
            Bereinigen();
            Steht.Reset();
            Weiter.Reset();
            Anhalten();
            GC.Collect(0);
            Steht.Wait();
            // der Abmelder steht: jetzt sterben die Verweise auf die Stoffe, und das Modell kommt wieder
            GC.Collect();
            var n = _station.Einzeln(m, 0, 0, 0, 0);
            Weiter.Set();
            Bereinigen();
            Stoffe(n);
            n.Free();
            if (zaehler.Zahl > vorher)
            {
                schlecht++;
                GD.Print($"HANDLEPROBE FEHLER {m}: {zaehler.Zahl - vorher}-mal {zaehler.Letzter}");
            }
        }
        OS.RemoveLogger(zaehler);
        GD.Print($"HANDLEPROBE {(schlecht == 0 && stoffe > 0 ? "gut" : "FEHLER")}: {modelle.Length} Modelle mit {stoffe} Stoffen und Bildern, {schlecht} Modelle mit Fehlermeldung");
        ArkadeEnde.Beenden(GetTree());
    }

    private static void Bereinigen()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    // eigene Funktionen, damit kein Verweis in der Probe liegen bleibt
    [MethodImpl(MethodImplOptions.NoInlining)]
    private int Anfassen(string modell)
    {
        var n = _station.Einzeln(modell, 0, 0, 0, 0);
        var zahl = Stoffe(n);
        n.Free();
        return zahl;
    }

    /// <summary>Greift nach allen Stoffen und Farbbildern, wie es die Station beim Zusammenfassen tut.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Stoffe(Node3D n)
    {
        var zahl = 0;
        foreach (var netz in n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(n as MeshInstance3D).OfType<MeshInstance3D>().Select(m => m.Mesh))
        {
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                zahl += netz.SurfaceGetMaterial(i) is BaseMaterial3D s ? s.AlbedoTexture is null ? 1 : 2 : 0;
            }
        }
        return zahl;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Anhalten() => _ = new Halt();

    /// <summary>Haelt den Abmelder von .NET an, sobald er an der Reihe ist.</summary>
    private sealed class Halt
    {
        ~Halt()
        {
            Steht.Set();
            Weiter.Wait();
        }
    }

    private sealed partial class Fehlerzaehler : Logger
    {
        private int _zahl;

        public int Zahl => _zahl;

        public string Letzter { get; private set; } = "";

        public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
        {
            Letzter = (rationale.Length > 0 ? rationale : code).Split('\n')[0];
            Interlocked.Increment(ref _zahl);
        }
    }
}
