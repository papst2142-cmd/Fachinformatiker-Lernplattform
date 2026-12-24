using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Die Bewegungen des Pakets (Quaternius Universal Animation Library, CC0, unveraendert) fuer alle Figuren: die Datei traegt die Knochen als
/// Knoten, hier werden daraus einmal Spuren fuer <c>Skelett:Knochen</c>. Die Wurzelspur faellt weg, weil die Regeln die Figur fuehren (wie
/// im Hauptspiel). Dazu das Skelett selbst fuer die eigenen Figuren.
/// </summary>
public sealed class RpgBewegungen : IDisposable
{
    public const string SkelettName = "Skelett";

    private readonly Node3D _quelle;

    public AnimationLibrary Alle { get; } = new();

    public RpgBewegungen(PackedScene datei)
    {
        _quelle = datei.Instantiate<Node3D>();
        var spieler = _quelle.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in spieler.GetAnimationList())
        {
            var a = (Animation)spieler.GetAnimation(name).Duplicate();
            for (var i = a.GetTrackCount() - 1; i >= 0; i--)
            {
                var knochen = a.TrackGetPath(i).ToString().Split('/', ':')[^1];
                if (knochen is "root" or "Armature" || a.TrackGetType(i) == Animation.TrackType.Scale3D) { a.RemoveTrack(i); continue; }
                a.TrackSetPath(i, SkelettName + ":" + knochen);
            }
            if (name.ToString().EndsWith("_Loop", StringComparison.Ordinal)) { a.LoopMode = Animation.LoopModeEnum.Linear; }
            Alle.AddAnimation(name, a);
        }
    }

    public void Dispose() => _quelle.Free();

    public float Laenge(string name) => (float)Alle.GetAnimation(name).Length;

    /// <summary>Ein neues Skelett mit den Knochen und der Ruhelage der Bewegungsdatei.</summary>
    public Skeleton3D NeuesSkelett()
    {
        var wurzel = (Node3D)_quelle.FindChild("root", true, false);
        var sk = new Skeleton3D { Name = SkelettName };
        Dazu(wurzel, -1);
        return sk;

        void Dazu(Node3D k, int eltern)
        {
            var i = sk.AddBone(k.Name);
            if (eltern >= 0) { sk.SetBoneParent(i, eltern); }
            sk.SetBoneRest(i, eltern >= 0 ? k.Transform : BisWurzel(k));
            foreach (var kind in k.GetChildren().OfType<Node3D>()) { Dazu(kind, i); }
        }

        Transform3D BisWurzel(Node3D k)
        {
            var t = k.Transform;
            for (var e = k.GetParent() as Node3D; e is not null && e != _quelle; e = e.GetParent() as Node3D) { t = e.Transform * t; }
            return t;
        }
    }

    public void Freigeben() => _quelle.Free();
}
