using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Weisung ARK-147 (Wurzel des Wartens beim Schliessen). Godot baut das passende Grafik-Programm eines Stoffs erst, wenn etwas damit gezeichnet werden soll,
/// und zeichnet bis dahin mit einer Fassung fuer alle Lagen. Diese baut der Grafiktreiber beim ersten Zeichnen am Stueck (Software-Grafik 1,5 bis 4 s je
/// Stoff), der Hauptstrang wartet auf das Bild, und solange kommt kein X an. Ein Vorbote ist die leere Fassung einer Schar: gleiches Netz, gleicher Stoff,
/// gleiche Stelle, aber die Zahl der Stuecke steht auf der Grafikkarte (Godots <c>use_indirect</c>) und ist dort 0. Godot fordert damit das passende Programm
/// im Hintergrund an, gezeichnet wird nichts. Kommt danach das echte Modell, ist sein Programm da und die Fassung fuer alle Lagen wird nie gebaut.
/// </summary>
public static class Vorboten
{
    /// <summary>Stellt neben jede Schar aus <paramref name="scharen"/> ihren Vorboten; OpenGL kennt keine zwei Fassungen und braucht keine.</summary>
    public static List<Node> Stellen(IEnumerable<MultiMeshInstance3D> scharen)
    {
        var boten = new List<Node>();
        if (RenderingServer.GetRenderingDevice() is null)
        {
            return boten;
        }
        foreach (var schar in scharen)
        {
            var echt = schar.Multimesh;
            var leer = ArkadeFesthalten.Halten(new MultiMesh { TransformFormat = echt.TransformFormat, UseColors = echt.UseColors, UseCustomData = echt.UseCustomData, Mesh = echt.Mesh });
            RenderingServer.MultimeshAllocateData(leer.GetRid(), 1, RenderingServer.MultimeshTransformFormat.Transform3D, echt.UseColors, echt.UseCustomData, true);
            var bote = new MultiMeshInstance3D { Multimesh = leer, MaterialOverride = schar.MaterialOverride, CustomAabb = schar.CustomAabb.HasVolume() ? schar.CustomAabb : schar.GetAabb() };
            schar.GetParent().AddChild(bote);
            bote.Transform = schar.Transform;
            boten.Add(bote);
        }
        return boten;
    }

    /// <summary>
    /// Wartet, bis Godots Hilfsstraenge die angeforderten Programme gebaut haben: ein eigener leerer Auftrag stellt sich hinten an. Der Hauptstrang laeuft
    /// dabei weiter, Bild fuer Bild. Ohne Vorboten nur ein Bild. Rueckgabe: ob es weitergehen darf.
    /// </summary>
    public static async Task<bool> Abwarten(bool gestellt, Func<bool> weiter)
    {
        await ToSignal();
        if (!weiter() || !gestellt)
        {
            return weiter();
        }
        var fertig = false;
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => Volatile.Write(ref fertig, true)), highPriority: false, description: "Vorboten");
        while (!Volatile.Read(ref fertig))
        {
            await ToSignal();
            if (!weiter())
            {
                return false;
            }
        }
        WorkerThreadPool.WaitForTaskCompletion(letzter);
        return true;

        static SignalAwaiter ToSignal() => RenderingServer.Singleton.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    }
}
