using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// <c>--speicherprobe [Sekunden]</c>: baut immer wieder die Stationen von sechs Leveln und die gezeichneten Formen, waehrend ein zweiter Strang ohne Pause den
/// Speicher von C# bereinigt. Wird ein Godot-Feld freigegeben, solange Godot noch daraus liest, kommt ein Netz anders heraus als beim ersten Mal, es gibt eine
/// Ausnahme oder das Programm stuerzt ab. So zeigt sich in Sekunden, was im Spiel nur alle paar hundert Levelwechsel geschieht.
/// </summary>
public sealed partial class Neustart
{
    private async void Speicherprobe(double sekunden)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SetProcess(false);
        string[] kennungen = [.. new[] { "1-1", "2-1", "2-6", "3-7", "4-4", "5-1" }.Where(_alle.ContainsKey)];
        var bauen = new List<(string Name, Func<Node3D> Bauen)>();
        foreach (var k in kennungen)
        {
            bauen.Add(("Station " + k, () => new Station(_alle[k], [.. _werte.Waffen.Select(w => w.Modell)], _ordner + "/grafik")));
        }
        bauen.Add(("Formen", () =>
        {
            var n = new Node3D();
            foreach (var netz in new Mesh[] { Formen.Laeufer(), Formen.Schilddrohne(), Formen.Schild(), Formen.Spaeher(), Formen.Kegel(), Formen.Ping(), Formen.Tablet(false), Formen.Zelle(), Formen.Brocken(), Formen.Tor(1, 3, true) })
            {
                n.AddChild(new MeshInstance3D { Mesh = netz });
            }
            return n;
        }));
        static string Summe(Node3D n) => string.Join(" ", n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Mesh is ArrayMesh).Select(m =>
        {
            var netz = (ArrayMesh)m.Mesh;
            var kasten = netz.GetAabb();
            return FormattableString.Invariant($"{Enumerable.Range(0, netz.GetSurfaceCount()).Sum(netz.SurfaceGetArrayLen)}/{Enumerable.Range(0, netz.GetSurfaceCount()).Sum(netz.SurfaceGetArrayIndexLen)}/{kasten.Position.Length():0.000}/{kasten.Size.Length():0.000}");
        }));
        // Soll ohne den Bereiniger, zweimal gleich: sonst waere der Vergleich nichts wert
        var soll = new Dictionary<string, string>();
        foreach (var (name, was) in bauen)
        {
            for (var i = 0; i < 2; i++)
            {
                var n = was();
                var s = Summe(n);
                n.Free();
                GC.KeepAlive(n);
                if (soll.TryGetValue(name, out var alt) && alt != s)
                {
                    GD.Print($"SPEICHER FEHLER: {name} ist schon ohne Bereiniger nicht gleich");
                }
                soll[name] = s;
            }
        }
        using var ende = new CancellationTokenSource();
        var bereiniger = new Thread(() =>
        {
            while (!ende.IsCancellationRequested)
            {
                GC.Collect(0);
                GC.WaitForPendingFinalizers();
            }
        }) { IsBackground = true };
        bereiniger.Start();
        var (runden, netze, fehler, uhr, vorher) = (0, 0, 0, System.Diagnostics.Stopwatch.StartNew(), GC.CollectionCount(0));
        while (uhr.Elapsed.TotalSeconds < sekunden)
        {
            foreach (var (name, was) in bauen)
            {
                try
                {
                    var n = was();
                    var s = Summe(n);
                    n.Free();
                    GC.KeepAlive(n);
                    netze += s.Count(c => c == ' ') + 1;
                    if (s != soll[name])
                    {
                        fehler++;
                        GD.Print($"SPEICHER FEHLER: Runde {runden}, {name}: Netz anders als beim ersten Mal");
                    }
                }
                catch (Exception e)
                {
                    fehler++;
                    GD.Print($"SPEICHER FEHLER: Runde {runden}, {name}: {e.GetType().Name} {e.Message}");
                }
            }
            runden++;
        }
        ende.Cancel();
        bereiniger.Join();
        GD.Print($"SPEICHERPROBE {(fehler == 0 ? "gut" : "FEHLER")}: {runden} Runden, {netze} Netze gebaut, {GC.CollectionCount(0) - vorher} Bereinigungen dabei, {fehler} Fehler");
        ArkadeEnde.Beenden(GetTree());
    }
}
