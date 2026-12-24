using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Die Spielfigur: Koerper aus <see cref="ArkadeKontext.Figur"/> (unveraendert), Bewegungen aus dem Paket (Universal Animation Library).
/// Beine laufen, der Oberkoerper zielt mit der Waffe in die Schussrichtung.
/// </summary>
internal sealed partial class Figur : Node3D
{
    private readonly Skeleton3D? _skelett;
    private readonly AnimationPlayer _spieler = new() { CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
    private readonly List<(int Knochen, Quaternion Gerade, Quaternion Hoch)> _ziel = [];
    private readonly List<Node3D> _waffen = [];
    private readonly int _hand = -1, _huefte = -1, _ruecken = -1;
    private readonly Quaternion _huefteZiel = Quaternion.Identity;
    private float _drehung = 1, _zielt, _hochWert;

    public Figur()
    {
    }

    public Figur(Node3D? koerper, IReadOnlyList<string> waffen, string grafik)
    {
        if (koerper is null)
        {
            // Platzhalter, falls die App keine Figur liefert
            AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.3f, Height = Lauf.Groesse }, Position = new(0, Lauf.Groesse / 2, 0) });
            return;
        }
        AddChild(koerper);
        _skelett = koerper.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        var quelle = GD.Load<PackedScene>($"{grafik}/bewegungen.glb").Instantiate<Node3D>();
        var alt = quelle.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var neu = new AnimationLibrary();
        foreach (var name in alt.GetAnimationList())
        {
            // der Import laesst die Endung „_Loop“ je nach Einstellung stehen oder weg
            var kurz = name.Replace("_Loop", "", StringComparison.Ordinal);
            neu.AddAnimation(kurz, Umhaengen(alt.GetAnimation(name), kurz is "Idle" or "Jog_Fwd" or "Sprint" or "NinjaJump_Idle" or "Slide"));
        }
        quelle.Free();
        AddChild(_spieler);
        _spieler.RootNode = _spieler.GetPathTo(_skelett);
        _spieler.AddAnimationLibrary("", neu);

        (_hand, _huefte, _ruecken) = (_skelett.FindBone("middle_01_r"), _skelett.FindBone("pelvis"), _skelett.FindBone("spine_01"));
        var (gerade, hoch) = (neu.GetAnimation("Pistol_Aim_Neutral"), neu.GetAnimation("Pistol_Aim_Up"));
        _huefteZiel = Drehung(gerade, _huefte);
        for (var k = 0; k < _skelett.GetBoneCount(); k++)
        {
            for (var o = k; o >= 0; o = _skelett.GetBoneParent(o))
            {
                if (o == _ruecken)
                {
                    _ziel.Add((k, Drehung(gerade, k), Drehung(hoch, k)));
                    break;
                }
            }
        }
        foreach (var name in waffen)
        {
            var w = GD.Load<PackedScene>($"{grafik}/roboter/{name}.gltf").Instantiate<Node3D>();
            w.Visible = false;
            AddChild(w);
            _waffen.Add(w);
        }
        _spieler.Play("Idle");
    }

    /// <summary>Spuren auf Knochen des Skeletts umschreiben (letzter Name im Pfad = Knochen).</summary>
    private Animation Umhaengen(Animation a, bool schleife)
    {
        a = (Animation)a.Duplicate();
        for (var t = a.GetTrackCount() - 1; t >= 0; t--)
        {
            var pfad = a.TrackGetPath(t);
            var knochen = pfad.GetSubNameCount() > 0 ? pfad.GetSubName(pfad.GetSubNameCount() - 1) : pfad.GetName(pfad.GetNameCount() - 1);
            if (_skelett!.FindBone(knochen) < 0 || knochen == "root")
            {
                a.RemoveTrack(t);
                continue;
            }
            a.TrackSetPath(t, ".:" + knochen);
        }
        a.LoopMode = schleife ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        return a;
    }

    private Quaternion Drehung(Animation a, int knochen)
    {
        var t = a.FindTrack(".:" + _skelett!.GetBoneName(knochen), Animation.TrackType.Rotation3D);
        return t < 0 ? _skelett.GetBoneRest(knochen).Basis.GetRotationQuaternion() : a.RotationTrackInterpolate(t, 0);
    }

    public void Zeigen(Lauf l, Vector3 ort, float dt, bool schiesst)
    {
        Position = ort;
        _drehung = Mathf.MoveToward(_drehung, l.Blick, dt * 14);
        // ein wenig zur Kamera gedreht, damit man Gesicht und Waffe sieht
        Rotation = new(0, (_drehung * Mathf.Pi / 2) - (0.18f * _drehung), 0);
        Visible = l.Schutz <= 0 || l.Geschafft || Mathf.PosMod(l.Schutz * 10, 1) > 0.35f;
        if (_skelett is null)
        {
            return;
        }
        var tempo = Math.Abs(l.Vx);
        if (l.Rutscht)
        {
            Spielen("Slide", 0.08, 1);
        }
        else if (l.Stampft)
        {
            Spielen("Jump", 0.06, 1);
        }
        else if (l.Haftet)
        {
            Spielen("NinjaJump_Land", 0.02, 1);
        }
        else if (!l.AmBoden)
        {
            Spielen(l.Vy > 2 ? "NinjaJump_Start" : "NinjaJump_Idle", 0.12, 1.4f);
        }
        else if (tempo > 0.6f)
        {
            // mit der Maus nach hinten gezielt: dieselbe Bewegung rueckwaerts
            var rueckwaerts = l.Vx * l.Blick < 0;
            Spielen(tempo > 4.5f && !rueckwaerts ? "Sprint" : "Jog_Fwd", 0.12, rueckwaerts ? -tempo / 4.4f : tempo > 4.5f ? tempo / 6.2f : tempo / 3.6f);
        }
        else
        {
            Spielen("Idle", 0.18, 1);
        }
        _spieler.Advance(dt);

        var mitWaffe = l.WaffeNr >= 0;
        // beim Rutschen und Stampfen gehoeren die Arme zur Bewegung
        var frei = l.Rutscht || l.Stampft || l.Haftet;
        _zielt = Mathf.MoveToward(_zielt, frei ? 0 : mitWaffe && (schiesst || !l.AmBoden || tempo > 0.6f) ? 1 : mitWaffe ? 0.999f : 0, dt * (frei ? 14 : 6));
        // 0.55 = 45 Grad nach oben; nach unten geht dieselbe Bewegung in die andere Richtung weiter
        _hochWert = Mathf.MoveToward(_hochWert, l.Zielhoehe / (Mathf.Pi / 4) * 0.55f, dt * 12);
        if (_zielt > 0)
        {
            var huefte = _skelett.GetBonePoseRotation(_huefte);
            foreach (var (k, gerade, hoch) in _ziel)
            {
                var q = gerade.Slerp(hoch, _hochWert);
                if (k == _ruecken)
                {
                    q = huefte.Inverse() * _huefteZiel * q;
                }
                _skelett.SetBonePoseRotation(k, _skelett.GetBonePoseRotation(k).Slerp(q.Normalized(), _zielt));
            }
        }
        for (var i = 0; i < _waffen.Count; i++)
        {
            var waffe = _waffen[i];
            waffe.Visible = i == l.WaffeNr;
            if (!waffe.Visible)
            {
                continue;
            }
            var hand = GlobalTransform.AffineInverse() * _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_hand).Origin;
            waffe.Position = hand;
            waffe.Basis = Basis.FromEuler(new(-_hochWert / 0.55f * Mathf.Pi / 4, 0.18f, 0)) * Basis.FromEuler(new(0, Mathf.Pi / 2, 0)) * Basis.FromScale(Vector3.One * (i == 2 ? 0.95f : 1.15f));
            if (i == 2)
            {
                // das Gewehr sitzt vor der Schulter und unter dem Kinn, sonst verdeckt der Schaft das Gesicht
                waffe.Position += waffe.Basis.Orthonormalized() * new Vector3(0, -0.07f, 0.16f);
            }
        }
    }

    private void Spielen(string name, double blende, float tempo)
    {
        if (_spieler.CurrentAnimation != name)
        {
            _spieler.Play(name, blende);
        }
        _spieler.SpeedScale = tempo;
    }
}
