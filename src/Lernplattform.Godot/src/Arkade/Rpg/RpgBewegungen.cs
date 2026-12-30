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

    private static readonly string[] Schleifen = ["Idle", "Jog", "Crouch", "Walk", "Sprint", "Sword_Idle", "Idle_Lantern", "Zombie_Idle", "Zombie_Walk"];

    /// <summary>Bewegungen, die auch nur mit dem Oberkoerper ueber den laufenden Beinen gespielt werden.</summary>
    private static readonly string[] NurOben = ["Spell_Simple_Shoot", "Spell_Double_Enter", "Hit_Chest", "Hit_Head"];

    private readonly Node3D _quelle;

    public AnimationLibrary Alle { get; } = new();

    /// <summary>
    /// Die Bewegungen, so wie Godot sie eingelesen hat. Sie gehoeren der Datei und nicht uns: hier bleiben ihre Griffe fest, solange die Figuren leben. Liess
    /// man sie los (using) oder ueberliess man sie der Speicherbereinigung, bekam ein spaeteres Laden derselben Datei von Godot denselben, schon
    /// geschlossenen Griff wieder ("Handle is not initialized", Weisung ARK-103).
    /// </summary>
    private readonly List<Animation> _originale = [];

    /// <summary>Die eigenen Fassungen in <see cref="Alle"/>, aus demselben Grund gehalten: ihre Laenge braucht das Spiel bei jedem Schlag.</summary>
    private readonly Dictionary<string, Animation> _eigene = [];

    public Animation Bewegung(string name) => _eigene[Da(name)];

    /// <param name="weitere">Weitere Dateien mit demselben Skelett; traegt eine den Namen einer frueheren Bewegung, gilt die spaetere.</param>
    public RpgBewegungen(PackedScene datei, params PackedScene[] weitere)
    {
        _quelle = datei.Instantiate<Node3D>();
        Dazu(_quelle);
        foreach (var w in weitere) { var mehr = w.Instantiate<Node3D>(); Dazu(mehr); mehr.Free(); }
        var skelett = NeuesSkelett();
        foreach (var name in NurOben) { HuefteEinrechnen(_eigene[name], skelett); }
        skelett.Free();
    }

    private void Dazu(Node3D quelle)
    {
        var spieler = quelle.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in spieler.GetAnimationList())
        {
            var original = spieler.GetAnimation(name);
            _originale.Add(original);
            var a = RpgHalten.Fest((Animation)original.Duplicate());
            for (var i = a.GetTrackCount() - 1; i >= 0; i--)
            {
                var knochen = a.TrackGetPath(i).ToString().Split('/', ':')[^1];
                if (knochen is "root" or "Armature" || a.TrackGetType(i) == Animation.TrackType.Scale3D) { a.RemoveTrack(i); continue; }
                a.TrackSetPath(i, SkelettName + ":" + knochen);
            }
            // Godot laesst beim Einlesen Drehungen weg, die der Ruhelage dieser Datei gleichen; eine Figur mit eigener Ruhelage stuende dort sonst anders als
            // in der Bewegung (Ruecken, ARK-90)
            foreach (var k in ((Node3D)quelle.FindChild("root", true, false)).FindChildren("*", "Node3D", true, false).OfType<Node3D>())
            {
                NodePath weg = SkelettName + ":" + k.Name;
                if (a.FindTrack(weg, Animation.TrackType.Rotation3D) >= 0) { continue; }
                var neu = a.AddTrack(Animation.TrackType.Rotation3D);
                a.TrackSetPath(neu, weg);
                a.RotationTrackInsertKey(neu, 0, k.Quaternion);
            }
            // Godot nimmt beim Einlesen das "_Loop" aus dem Namen
            if (Array.Exists(Schleifen, s => name.ToString().StartsWith(s, StringComparison.Ordinal))) { a.LoopMode = Animation.LoopModeEnum.Linear; }
            if (Alle.HasAnimation(name)) { Alle.RemoveAnimation(name); }
            Alle.AddAnimation(name, a);
            _eigene[name.ToString()] = a;
        }
    }

    /// <summary>
    /// Diese Bewegungen drehen den Koerper schon in der Huefte (beim Schuss um 41 Grad). Spielt nur der Oberkoerper, fehlte die Drehung und der
    /// Arm zeigte daneben: darum bekommt der erste Oberkoerper-Knochen sie dazu.
    /// </summary>
    private static void HuefteEinrechnen(Animation a, Skeleton3D sk)
    {
        Quaternion Ruhe(string k) => sk.GetBoneRest(sk.FindBone(k)).Basis.GetRotationQuaternion();
        int Spur(string k) => a.FindTrack(SkelettName + ":" + k, Animation.TrackType.Rotation3D);
        var (becken, unten, oben) = (Spur("pelvis"), Spur("spine_01"), Spur("spine_02"));
        Quaternion Bei(int spur, string k, double t) => spur < 0 ? Ruhe(k) : a.RotationTrackInterpolate(spur, t).Normalized();
        var gerade = (Ruhe("pelvis") * Ruhe("spine_01")).Inverse();
        var werte = new List<(double Zeit, Quaternion Drehung)>();
        for (var i = 0; i <= 30; i++)
        {
            var t = a.Length * i / 30.0;
            werte.Add((t, (gerade * Bei(becken, "pelvis", t) * Bei(unten, "spine_01", t) * Bei(oben, "spine_02", t)).Normalized()));
        }
        if (oben >= 0) { a.RemoveTrack(oben); }
        oben = a.AddTrack(Animation.TrackType.Rotation3D);
        a.TrackSetPath(oben, SkelettName + ":spine_02");
        foreach (var (t, q) in werte) { a.RotationTrackInsertKey(oben, t, q); }
    }

    private AnimationLibrary? _gestreckt;
    private IReadOnlyDictionary<string, float>? _gestrecktNach;

    /// <summary>
    /// Dieselben Bewegungen fuer ein Skelett, dessen Gelenke weiter auseinander liegen (Aschling: Haende und Fuesse vergroessert, ARK-63 Fund 1):
    /// die Lage-Spur jedes Knochens in <paramref name="faktor"/> wird mit seinem Faktor gestreckt, Drehungen bleiben. Einmal gebaut, danach geteilt.
    /// </summary>
    public AnimationLibrary Gestreckt(IReadOnlyDictionary<string, float> faktor)
    {
        if (_gestreckt is not null)
        {
            return ReferenceEquals(faktor, _gestrecktNach) ? _gestreckt : throw new InvalidOperationException("Nur eine Streckung je Paket");
        }
        _gestreckt = new AnimationLibrary();
        _gestrecktNach = faktor;
        foreach (var name in Alle.GetAnimationList())
        {
            var a = RpgHalten.Fest((Animation)_eigene[name.ToString()].Duplicate());
            for (var i = 0; i < a.GetTrackCount(); i++)
            {
                if (a.TrackGetType(i) != Animation.TrackType.Position3D) { continue; }
                if (!faktor.TryGetValue(a.TrackGetPath(i).ToString().Split(':')[^1], out var f) || f == 1) { continue; }
                for (var k = 0; k < a.TrackGetKeyCount(i); k++) { a.TrackSetKeyValue(i, k, (Vector3)a.TrackGetKeyValue(i, k) * f); }
            }
            _gestreckt.AddAnimation(name, a);
        }
        return _gestreckt;
    }

    public void Dispose() => _quelle.Free();

    public float Laenge(string name) => (float)Bewegung(name).Length;

    /// <summary>Name im Baum; eine fehlende Bewegung faellt so sofort auf statt als starre Figur.</summary>
    public string Da(string name) => Alle.HasAnimation(name) ? name : throw new InvalidOperationException("Bewegung fehlt im Paket: " + name);

    /// <summary>Ein neues Skelett mit den Knochen und der Ruhelage der Bewegungsdatei.</summary>
    public Skeleton3D NeuesSkelett()
    {
        var wurzel = (Node3D)_quelle.FindChild("root", true, false);
        var sk = new Skeleton3D { Name = SkelettName };
        Dazu(wurzel, -1);
        // Knochen ohne eigene Spur bleiben sonst im Nullpunkt statt in der Ruhelage
        sk.ResetBonePoses();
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
}
