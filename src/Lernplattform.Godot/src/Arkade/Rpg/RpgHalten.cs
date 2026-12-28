using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Haelt die C#-Griffe geteilter Godot-Teile fest: Netze, Haeute und Stoffe, die zu einer Datei gehoeren und die sich viele Figuren teilen.
/// <para>
/// Godot hat je Teil genau einen C#-Griff. Haelt ihn im Spiel niemand, raeumt ihn die Speicherbereinigung ab, obwohl das Teil in Godot weiterlebt. Holt das Spiel
/// es im selben Augenblick wieder ueber eine Eigenschaft (<c>netz.Mesh</c>, <c>netz.Skin</c>), greift Godot nach dem halb abgeraeumten Griff:
/// "Handle is not initialized" (Weisung ARK-103, jede Stelle, an der es bisher geschah, holte ein ungehaltenes Teil). Was hier liegt, wird nie abgeraeumt,
/// solange Godot es benutzt; es gibt also nichts, was zusammentreffen koennte.
/// </para>
/// Nie mit <c>using</c> oder <c>Dispose</c> loslassen: denselben Griff haben auch alle anderen.
/// </summary>
public static class RpgHalten
{
    private static readonly Dictionary<ulong, RefCounted> Gehalten = [];

    public static int Zahl => Gehalten.Count;

    public static T Fest<T>(T teil) where T : RefCounted
    {
        Gehalten.TryAdd(teil.GetInstanceId(), teil);
        return teil;
    }

    /// <summary>Alles, was das Spiel von einer eben gebauten Figur noch einmal holt: ihre Netze, Haeute, Stoffe und deren Bilder.</summary>
    public static void Alles(Node figur)
    {
        foreach (var n in figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            if (n.Mesh is not { } netz) { continue; }
            Fest(netz);
            if (n.Skin is { } haut) { Fest(haut); }
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (n.GetActiveMaterial(i) is not { } stoff) { continue; }
                Fest(stoff);
                if (stoff is not StandardMaterial3D s) { continue; }
                foreach (var bild in new[] { s.AlbedoTexture, s.NormalTexture, s.RoughnessTexture, s.MetallicTexture }) { if (bild is not null) { Fest(bild); } }
            }
        }
    }

    /// <summary>Was Godot selbst nicht mehr benutzt (nur noch dieser Griff), geht: jeder Held bringt beim Neubau eigene Teile mit.</summary>
    public static void Aufraeumen()
    {
        foreach (var (nr, teil) in Gehalten.Where(t => t.Value.GetReferenceCount() <= 1).ToList()) { Gehalten.Remove(nr); }
    }
}
