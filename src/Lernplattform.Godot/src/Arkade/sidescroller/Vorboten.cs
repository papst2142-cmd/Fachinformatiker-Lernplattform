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
    /// <summary>Solange ein Bild kuerzer dauert (ms), kommen im naechsten doppelt so viele Vorboten dazu.</summary>
    private const ulong KurzesBild = 100;

    /// <summary>Nur Vulkan (und Direct3D, Metal) kennt die zwei Fassungen je Stoff; unter OpenGL gibt es keine Vorboten.</summary>
    public static bool Moeglich => RenderingServer.GetRenderingDevice() is not null;

    /// <summary>Stellt neben jede Schar aus <paramref name="scharen"/> ihren Vorboten, noch unsichtbar; OpenGL kennt keine zwei Fassungen und braucht keine.</summary>
    public static List<Node3D> Stellen(IEnumerable<MultiMeshInstance3D> scharen)
    {
        var boten = new List<Node3D>();
        if (!Moeglich)
        {
            return boten;
        }
        foreach (var schar in scharen)
        {
            var echt = schar.Multimesh;
            var leer = ArkadeFesthalten.Halten(new MultiMesh { TransformFormat = echt.TransformFormat, UseColors = echt.UseColors, UseCustomData = echt.UseCustomData, Mesh = echt.Mesh });
            RenderingServer.MultimeshAllocateData(leer.GetRid(), 1, RenderingServer.MultimeshTransformFormat.Transform3D, echt.UseColors, echt.UseCustomData, true);
            var bote = new MultiMeshInstance3D { Visible = false, Multimesh = leer, MaterialOverride = schar.MaterialOverride, CustomAabb = schar.CustomAabb.HasVolume() ? schar.CustomAabb : schar.GetAabb() };
            schar.GetParent().AddChild(bote);
            bote.Transform = schar.Transform;
            boten.Add(bote);
        }
        return boten;
    }

    /// <summary>
    /// Zeigt die Vorboten nach und nach (auch das leere Zeichnen kostet den Treiber je Netz rund 0,1 s) und wartet, bis Godots Hilfsstraenge die angeforderten Programme gebaut haben: ein eigener leerer Auftrag stellt sich hinten an. Der Hauptstrang laeuft
    /// dabei weiter, Bild fuer Bild. Ohne Vorboten nur ein Bild. <paramref name="nebenher"/> laeuft je Bild einmal: kurze Arbeit,
    /// die solange mit erledigt wird. Rueckgabe: ob es weitergehen darf.
    /// </summary>
    public static async Task<bool> Abwarten(IReadOnlyList<Node3D> boten, Func<bool> weiter, Action nebenher)
    {
        for (var (i, schub) = (0, 1); i < boten.Count;)
        {
            for (var ende = Math.Min(i + schub, boten.Count); i < ende; i++)
            {
                boten[i].Visible = true;
            }
            nebenher();
            var t0 = Time.GetTicksMsec();
            await ToSignal();
            if (!weiter())
            {
                return false;
            }
            schub = Time.GetTicksMsec() - t0 < KurzesBild ? schub * 2 : 1;
        }
        if (boten.Count == 0)
        {
            await ToSignal();
            return weiter();
        }
        var fertig = false;
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => Volatile.Write(ref fertig, true)), highPriority: false, description: "Vorboten");
        while (!Volatile.Read(ref fertig))
        {
            nebenher();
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
