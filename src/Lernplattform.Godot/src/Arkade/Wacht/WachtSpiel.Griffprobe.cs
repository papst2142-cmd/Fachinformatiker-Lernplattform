using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisung ARK-103, "Handle is not initialized"): <c>--wacht-griffprobe datei</c> baut Held und Aschlinge immer wieder neu und zeichnet
/// ihre Schattenkoerper, waehrend nebenher ohne Pause aufgeraeumt wird. Im Spiel trifft beides nur selten zusammen, hier staendig. Gezaehlt wird die Meldung
/// im Protokoll. Gegenprobe <c>--wacht-griffprobe-alt</c>: dieselben Teile wie bis Testprogramm 8 ungehalten ueber die Eigenschaft geholt.
/// </summary>
public sealed partial class WachtSpiel
{
    private async void Griffprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _tafel.Schliessen();
        await Bilderlang(3);
        SetProcess(false);
        var alt = Hat("--wacht-griffprobe-alt");
        using var ende = new CancellationTokenSource();
        var raeumen = Task.Run(() => { while (!ende.IsCancellationRequested) { GC.Collect(); GC.WaitForPendingFinalizers(); } });
        var (schatten, griffe) = (WachtSchatten.Bauen(1, new Aabb(Vector3.Zero, Vector3.One)), 0);
        AddChild(schatten);
        for (var runde = 0; runde < 40; runde++)
        {
            RpgHalten.Aufraeumen();
            var (vor, held) = _bild.Vorschau(WachtFigur.Bauen(runde % 2 == 0), new Vector2I(64, 64));
            AddChild(vor);
            var netze = held.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToList();
            for (var bild = 0; bild < 60; bild++)
            {
                schatten.Anfang();
                if (alt)
                {
                    for (var i = 0; i < 100; i++) { schatten.Multimesh.SetInstanceTransform(i, Transform3D.Identity); griffe++; }
                    foreach (var n in netze) { griffe += n.Mesh?.GetSurfaceCount() > 0 && n.Skin?.GetBindCount() > 0 ? 2 : 0; }
                }
                else { for (var i = 0; i < 100; i++) { schatten.Dazu(Transform3D.Identity); griffe++; } }
                schatten.Ende();
            }
            vor.QueueFree();
            await Bilderlang(1);
        }
        ende.Cancel();
        await raeumen;
        Belegt($"{griffe} Zugriffe in 40 Neubauten, gehalten {RpgHalten.Zahl} Teile{(alt ? " (Gegenprobe: ungehalten)" : "")}", RpgHalten.Zahl is > 0 and < 400);
        schatten.QueueFree();
        ProbeFertig();
    }
}
