using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Die Spielfigur: Koerper aus <see cref="ArkadeKontext.Figur"/> (unveraendert), Bewegungen aus dem Paket (Universal Animation Library).
/// Beine laufen, der Oberkoerper neigt sich in die Schussrichtung. Die Waffe steht genau dort, wo die Spielregeln schießen
/// (<see cref="Lauf.Muendung"/>); die Haende greifen nach ihr (Godots <see cref="TwoBoneIK3D"/>), nicht umgekehrt.
/// </summary>
internal sealed partial class Figur : Node3D
{
    private readonly Skeleton3D? _skelett;
    private readonly AnimationPlayer _spieler = new() { CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
    private readonly List<(int Knochen, Quaternion Gerade, Quaternion Hoch)> _ziel = [];
    private readonly IReadOnlyList<Waffe> _werte = [];
    private readonly List<Node3D> _waffen = [];
    private readonly Node3D _griff = new() { Name = "Griff" }, _links = new() { Name = "Links" };
    private readonly Transform3D _handAmGriff = Transform3D.Identity, _skelettHier = Transform3D.Identity;
    private readonly SkeletonModifier3D[] _greifen = [];
    private readonly Vector3 _linksAmGriff;
    private readonly int _huefte = -1, _ruecken = -1;
    private readonly Quaternion _huefteZiel = Quaternion.Identity;
    private float _drehung = 1, _zielt, _hoehe;

    /// <summary>So weit vor der Spielebene liegt die Waffe (rechte Hand), nach links gedreht dahinter.</summary>
    public const float WaffenTiefe = 0.16f;

    private const float Rueckstoss = 0.06f;

    public Figur()
    {
    }

    public Figur(Node3D? koerper, IReadOnlyList<Waffe> waffen, string grafik)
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

        (_huefte, _ruecken) = (_skelett.FindBone("pelvis"), _skelett.FindBone("spine_01"));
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
        _werte = waffen;
        AddChild(_griff);
        foreach (var w in waffen)
        {
            var n = GD.Load<PackedScene>($"{grafik}/roboter/{w.Modell}.gltf").Instantiate<Node3D>();
            // im Modell zeigt der Lauf nach -X, hier nach vorn (+Z)
            n.Transform = new(Basis.FromEuler(new(0, Mathf.Pi / 2, 0)).Scaled(Vector3.One * w.Groesse), Vector3.Zero);
            n.Visible = false;
            _griff.AddChild(n);
            _waffen.Add(n);
        }

        // so liegen die Haende in der Zielhaltung der Bewegungen am Griff; das behalten sie in jeder Richtung
        _skelett.SetBonePoseRotation(_huefte, _huefteZiel);
        _ziel.ForEach(z => _skelett.SetBonePoseRotation(z.Knochen, z.Gerade));
        var zuMir = _skelett.Transform;
        for (var k = _skelett.GetParent(); k != this; k = k.GetParent())
        {
            zuMir = k is Node3D d ? d.Transform * zuMir : zuMir;
        }
        Transform3D Hand(string name) => (zuMir * _skelett.GetBoneGlobalPose(_skelett.FindBone(name))).Orthonormalized();
        // die Handflaeche liegt etwas hinter und unter den Fingerknochen
        var griff = Hand("middle_01_r").Origin - new Vector3(0, 0.025f, 0.04f);
        var rechts = new Node3D { Name = "Rechts", Transform = Hand("hand_r").Translated(-griff) };
        (_handAmGriff, _skelettHier) = (rechts.Transform, zuMir);
        _links.Transform = Hand("hand_l").Translated(-griff);
        _linksAmGriff = _links.Position;
        _griff.AddChild(rechts);
        _griff.AddChild(_links);
        _skelett.ResetBonePoses();
        var arme = new TwoBoneIK3D { Name = "Arme" };
        var haende = new CopyTransformModifier3D { Name = "Haende" };
        _skelett.AddChild(arme);
        _skelett.AddChild(haende);
        arme.SetSettingCount(2);
        haende.SetSettingCount(2);
        foreach (var (i, seite, ziel) in new[] { (0, "r", rechts), (1, "l", _links) })
        {
            // Ellenbogen nach unten und etwas nach außen
            var ellenbogen = new Node3D { Name = "Ellenbogen_" + seite, Position = new(i == 0 ? -0.7f : 0.7f, 0.3f, 0.1f) };
            AddChild(ellenbogen);
            arme.SetRootBoneName(i, "upperarm_" + seite);
            arme.SetMiddleBoneName(i, "lowerarm_" + seite);
            arme.SetEndBoneName(i, "hand_" + seite);
            arme.SetTargetNode(i, arme.GetPathTo(ziel));
            arme.SetPoleNode(i, arme.GetPathTo(ellenbogen));
            haende.SetApplyBoneName(i, "hand_" + seite);
            haende.SetReferenceType(i, BoneConstraint3D.ReferenceType.Node);
            haende.SetReferenceNode(i, haende.GetPathTo(ziel));
            haende.SetCopyPosition(i, false);
            haende.SetCopyScale(i, false);
            haende.SetCopyRotation(i, true);
        }
        _greifen = [arme, haende];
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
        // wer schießt, steht schon richtig herum: sonst kaeme der Schuss aus dem Ruecken
        _drehung = l.SeitSchuss < Lauf.Dt ? l.Blick : Mathf.MoveToward(_drehung, l.Blick, dt * 14);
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
        if (l.SeitSchuss < Lauf.Dt)
        {
            _zielt = 1;
        }
        // beim Schuss zeigt der Lauf sofort dorthin, wohin geschossen wird
        var winkel = MathF.Asin(MathF.Sin(l.Zielwinkel()));
        _hoehe = l.SeitSchuss < Lauf.Dt ? winkel : Mathf.MoveToward(_hoehe, winkel, dt * 16);
        if (_zielt > 0)
        {
            // 0.55 = 45 Grad nach oben; nach unten geht dieselbe Bewegung in die andere Richtung weiter
            // steil nach unten zeigen nur die Arme weiter, sonst knickt der Kopf auf die Brust
            var neigung = Math.Max(-0.4f, _hoehe / (Mathf.Pi / 4) * 0.55f);
            var huefte = _skelett.GetBonePoseRotation(_huefte);
            foreach (var (k, gerade, hoch) in _ziel)
            {
                var q = gerade.Slerp(hoch, neigung);
                if (k == _ruecken)
                {
                    q = huefte.Inverse() * _huefteZiel * q;
                }
                _skelett.SetBonePoseRotation(k, _skelett.GetBonePoseRotation(k).Slerp(q.Normalized(), _zielt));
            }
        }
        foreach (var m in _greifen)
        {
            m.Active = _zielt > 0;
            m.Influence = _zielt;
        }
        _griff.Visible = mitWaffe;
        for (var i = 0; i < _waffen.Count; i++)
        {
            _waffen[i].Visible = i == l.WaffeNr;
        }
        if (!mitWaffe)
        {
            return;
        }
        // Waffe in Weltrichtungen: Drehpunkt in der Koerpermitte, der Lauf liegt genau auf der Schusslinie. Nur waehrend des Umdrehens geht sie mit dem Koerper.
        var w = _werte[l.WaffeNr];
        var wende = Basis.FromEuler(new(0, (_drehung - l.Blick) * Mathf.Pi / 2, 0));
        var dreh = wende * Basis.FromEuler(new(0, l.Blick * Mathf.Pi / 2, 0)) * Basis.FromEuler(new(-_hoehe, 0, 0));
        var zurueck = Rueckstoss * MathF.Max(0, MathF.Sin(MathF.Min(l.SeitSchuss / 0.14f, 1) * Mathf.Pi));
        var platz = new Vector3(0, Lauf.Anschlag, 0) + (wende * new Vector3(0, 0, WaffenTiefe * l.Blick)) + (dreh * new Vector3(0, -w.Lauf[1] * w.Groesse, w.Griff - zurueck));
        _griff.Transform = new Transform3D(Transform.Basis.Inverse(), Vector3.Zero) * new Transform3D(dreh, platz);
        if (_zielt < 0.99f)
        {
            // wer nicht zielt (rutschen, stampfen), traegt die Waffe in der Hand, sonst schwebte sie ueber der liegenden Figur
            var hand = (_skelettHier * _skelett.GetBoneGlobalPose(_skelett.FindBone("hand_r"))).Orthonormalized();
            _griff.Transform = (hand * _handAmGriff.Inverse()).InterpolateWith(_griff.Transform, _zielt);
        }
        _links.Position = w.Stuetze is { } s ? new Vector3(_linksAmGriff.X, s[1] * w.Groesse, s[0] * w.Groesse) : _linksAmGriff;
    }

    /// <summary>Wo das Bild die Muendung wirklich zeigt und wohin der Lauf zeigt (fuer die Probe): gerechnet aus dem gezeichneten Modell.</summary>
    public (Vector3 Ort, Vector3 Richtung) GezeichneteMuendung()
    {
        var i = _waffen.FindIndex(n => n.Visible);
        var t = _waffen[i].GlobalTransform;
        return (t * new Vector3(-_werte[i].Lauf[0], _werte[i].Lauf[1], 0), (t.Basis * Vector3.Left).Normalized());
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
