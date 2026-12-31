using System;
using System.IO;
using System.Linq;
using System.Threading;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Belastungsprobe <c>--wacht-speicherprobe &lt;datei&gt;</c>: baut die Netze, die jeder neue Raum braucht (Schwert, Laterne, Figur), immer wieder, waehrend ein
/// zweiter Strang ohne Pause den Speicher von C# bereinigt. Kommt ein Netz einmal anders heraus als beim ersten Mal, zaehlt das als Fehler; ein zu frueh
/// freigegebenes Godot-Feld zeigt sich so in Sekunden statt einmal in vielen hundert Raumwechseln.
/// </summary>
public sealed partial class WachtSpiel
{
    private void Speicherprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        var g = _ordner + "grafik/";
        var ruine = GD.Load<PackedScene>(g + "ruine.glb").Instantiate();
        var teile = ruine.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToDictionary(n => n.Name.ToString(), n => n.Mesh);
        ruine.Free();
        var schwert = GD.Load<PackedScene>(g + "schwert.fbx");
        using var ende = new CancellationTokenSource();
        var bereiniger = new Thread(() => { while (!ende.IsCancellationRequested) { GC.Collect(0); GC.WaitForPendingFinalizers(); } }) { IsBackground = true };
        bereiniger.Start();
        ulong Summe(Mesh m) => (ulong)Enumerable.Range(0, m.GetSurfaceCount()).Sum(i => (long)((ArrayMesh)m).SurfaceGetArrayLen(i)) + ((ulong)MathF.Round(m.GetAabb().Size.Length() * 10000) << 24);
        var soll = new ulong[3];
        var (runden, uhr) = (0, System.Diagnostics.Stopwatch.StartNew());
        for (; uhr.Elapsed.TotalSeconds < 40; runden++)
        {
            for (var art = 0; art < 3; art++)
            {
                ulong ist;
                if (art == 2)
                {
                    if (runden % 20 != 0) { continue; }
                    var figur = WachtFigur.Bauen(runden % 40 == 0);
                    ist = 1;
                    if (figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Any(n => Summe(n.Mesh) % (1 << 24) == 0)) { ist = 2; }
                    figur.Free();
                }
                else
                {
                    using var netz = art == 0 ? RpgBuehne.InEinem(schwert) : RpgBuehne.MitLicht(teile["laterne"], teile["laterne_licht"]);
                    ist = Summe(netz);
                }
                if (runden == 0) { soll[art] = ist; }
                if (ist != soll[art]) { _probeFehler++; _probeAus.WriteLine($"Runde {runden}, Netz {art}: {ist:x} statt {soll[art]:x}"); }
            }
        }
        ende.Cancel();
        bereiniger.Join();
        _probeAus.WriteLine($"{runden} Runden");
        ProbeFertig();
    }
}
