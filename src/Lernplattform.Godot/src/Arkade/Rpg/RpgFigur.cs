using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Eine Figur im Bild: der Held ist die Figur des Hauptspiels in der Waldlaeufer-Kleidung (unveraendert), alle anderen eigene Platzhalter
/// (<see cref="RpgKoerper"/>). Godots AnimationTree mischt Gehen nach Tempo und Richtung, darueber einmalige Bewegungen fuer den
/// Oberkoerper (Funke) oder den ganzen Koerper (Schlag, Treffer, Rolle).
/// </summary>
public sealed partial class RpgFigur : Node3D
{
    private AnimationNodeAnimation _oben = null!, _ganz = null!;
    private AnimationTree _baum = null!;
    private Skeleton3D _skelett = null!;
    private ShaderMaterial? _haut;
    private MeshInstance3D? _netz;
    private readonly List<MeshInstance3D> _heldNetze = [];
    private StandardMaterial3D? _blitz;
    private RpgBewegungen _bewegungen = null!;
    private Vector2 _lauf;
    private float _treffer, _gluehen, _drehung;
    private WesenTun _tun = WesenTun.Steht;
    private WesenArt _art;

    /// <summary>Eigene Groesse der Figur in Metern.</summary>
    public float Groesse { get; private set; }

    /// <summary>Sekunden seit dem Zerfallen, negativ = lebt.</summary>
    public float Zerfall { get; private set; } = -1f;

    /// <summary>Lage der Handlaterne (nur Held).</summary>
    public Node3D? Laterne { get; private set; }

    private static readonly StringName Mischung = "parameters/lauf/blend_position", ObenStart = "parameters/oben_einmal/request", GanzStart = "parameters/ganz_einmal/request",
        ObenTempo = "parameters/oben_tempo/scale", GanzTempo = "parameters/ganz_tempo/scale", LaufTempo = "parameters/lauf_tempo/scale", GanzAktiv = "parameters/ganz_einmal/active";

    private static readonly StringName UTreffer = "treffer", UGluehen = "gluehen", UZerfall = "zerfall";

    public static RpgFigur Bauen(WesenArt art, RpgBewegungen bewegungen, Func<string, Mesh> teile, PackedScene schwert, Shader haut)
    {
        var f = new RpgFigur { _art = art, _bewegungen = bewegungen, Name = art.ToString() };
        if (art == WesenArt.Held) { f.HeldBauen(teile); } else { f.EigeneBauen(art, teile, schwert, haut); }
        f.BaumBauen(art);
        return f;
    }

    private void HeldBauen(Func<string, Mesh> teile)
    {
        var m = FigurModell.Bauen("mann", "ranger", null, bart: true, fern: false);
        Groesse = 1.85f;
        m.Wurzel.Scale = Vector3.One * m.Skala;
        AddChild(m.Wurzel);
        _skelett = m.Skelett;
        _skelett.Name = RpgBewegungen.SkelettName;
        _blitz = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(1, 0.25f, 0.2f, 0f) };
        foreach (var n in m.Haut.Concat(m.Kleidung).Concat(m.Haar)) { _heldNetze.Add(n); }

        // Laterne in der linken Hand: haengt immer senkrecht (Lage folgt der Hand, Drehung nicht)
        var hand = new BoneAttachment3D { BoneName = "middle_01_l" };
        _skelett.AddChild(hand);
        Laterne = new Node3D { TopLevel = true };
        hand.AddChild(Laterne);
        Laterne.AddChild(new MeshInstance3D { Mesh = teile("laterne") });
        Laterne.AddChild(new MeshInstance3D { Mesh = teile("laterne_licht"), Name = "Licht" });
    }

    private void EigeneBauen(WesenArt art, Func<string, Mesh> teile, PackedScene schwert, Shader haut)
    {
        Groesse = art switch { WesenArt.Aschling => 1.25f, WesenArt.Seelenfresser => 2.05f, _ => 1.75f };
        _skelett = _bewegungen.NeuesSkelett();
        var w = new Node3D { Name = "Koerper", Scale = Vector3.One * (Groesse / 1.80f) };
        AddChild(w);
        w.AddChild(_skelett);
        _haut = new ShaderMaterial { Shader = haut };
        _haut.SetShaderParameter("rand", art switch { WesenArt.Krieger => new Color(0.2f, 1f, 0.85f), WesenArt.Aschling => new Color(1f, 0.35f, 0.1f), _ => new Color(0.7f, 0.35f, 1f) });
        _netz = new MeshInstance3D { Mesh = Netz(art, _skelett, teile), MaterialOverride = _haut, CustomAabb = FigurModell.Sichtbox };
        _skelett.AddChild(_netz);
        _netz.Skin = _skelett.CreateSkinFromRestTransforms();
        _netz.Skeleton = new NodePath("..");
        if (art == WesenArt.Krieger)
        {
            var hand = new BoneAttachment3D { BoneName = "hand_r" };
            _skelett.AddChild(hand);
            var s = schwert.Instantiate<Node3D>();
            var griff = new Node3D { Transform = SchwertInHand };
            griff.AddChild(s);
            hand.AddChild(griff);
        }
    }

    /// <summary>Griff des Schwerts an der rechten Hand (Quaternius-Schwert, unveraendert).</summary>
    public static Transform3D SchwertInHand { get; set; } = new(Basis.FromEuler(new Vector3(0, 0, 0)), new Vector3(0, 0.08f, 0.02f));

    private static readonly Dictionary<WesenArt, ArrayMesh> Netze = [];

    private static ArrayMesh Netz(WesenArt art, Skeleton3D sk, Func<string, Mesh> teile)
    {
        if (!Netze.TryGetValue(art, out var m)) { Netze[art] = m = RpgKoerper.Bauen(art, sk, teile); }
        return m;
    }

    /// <summary>Beim Verlassen: geteilte Netze freigeben.</summary>
    public static void Leeren() => Netze.Clear();

    private void BaumBauen(WesenArt art)
    {
        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + name };
        var steht = art switch { WesenArt.Held => "Idle_Loop", WesenArt.Krieger => "Sword_Idle", _ => "Crouch_Idle_Loop" };
        var lauf = new AnimationNodeBlendSpace2D { MinSpace = new Vector2(-1.6f, -1.6f), MaxSpace = new Vector2(1.6f, 1.6f), AutoTriangles = true, Sync = true };
        lauf.AddBlendPoint(A(steht), Vector2.Zero, -1, "steht");
        lauf.AddBlendPoint(A(art == WesenArt.Seelenfresser ? "Crouch_Fwd_Loop" : "Jog_Fwd_Loop"), new Vector2(0, 1), -1, "vor");
        lauf.AddBlendPoint(A("Jog_Bwd_Loop"), new Vector2(0, -1), -1, "zurueck");
        lauf.AddBlendPoint(A("Jog_Left_Loop"), new Vector2(-1, 0), -1, "links");
        lauf.AddBlendPoint(A("Jog_Right_Loop"), new Vector2(1, 0), -1, "rechts");

        _oben = A("Spell_Simple_Shoot");
        _ganz = A("Hit_Chest");
        var oben = new AnimationNodeOneShot { FadeInTime = 0.06f, FadeOutTime = 0.18f, FilterEnabled = true };
        for (var i = 0; i < _skelett.GetBoneCount(); i++)
        {
            if (Oberkoerper(i)) { oben.SetFilterPath(RpgBewegungen.SkelettName + ":" + _skelett.GetBoneName(i), true); }
        }
        var ganz = new AnimationNodeOneShot { FadeInTime = 0.08f, FadeOutTime = 0.16f };
        var b = new AnimationNodeBlendTree();
        b.AddNode("lauf", lauf);
        b.AddNode("lauf_tempo", new AnimationNodeTimeScale());
        b.AddNode("oben", _oben);
        b.AddNode("oben_tempo", new AnimationNodeTimeScale());
        b.AddNode("oben_einmal", oben);
        b.AddNode("ganz", _ganz);
        b.AddNode("ganz_tempo", new AnimationNodeTimeScale());
        b.AddNode("ganz_einmal", ganz);
        b.ConnectNode("lauf_tempo", 0, "lauf");
        b.ConnectNode("oben_tempo", 0, "oben");
        b.ConnectNode("oben_einmal", 0, "lauf_tempo");
        b.ConnectNode("oben_einmal", 1, "oben_tempo");
        b.ConnectNode("ganz_tempo", 0, "ganz");
        b.ConnectNode("ganz_einmal", 0, "oben_einmal");
        b.ConnectNode("ganz_einmal", 1, "ganz_tempo");
        b.ConnectNode("output", 0, "ganz_einmal");
        _baum = new AnimationTree { TreeRoot = b, RootNode = new NodePath("..") };
        _baum.AddAnimationLibrary("rpg", _bewegungen.Alle);
        _skelett.GetParent().AddChild(_baum);
        _baum.Active = true;
    }

    private bool Oberkoerper(int knochen)
    {
        for (var i = knochen; i >= 0; i = _skelett.GetBoneParent(i))
        {
            if (_skelett.GetBoneName(i) == "spine_02") { return true; }
        }
        return false;
    }

    /// <summary>Einmalige Bewegung nur mit dem Oberkoerper, die Beine laufen weiter.</summary>
    public void Oben(string bewegung, float dauer) => Einmal(_oben, ObenTempo, ObenStart, bewegung, dauer);

    /// <summary>Einmalige Bewegung mit dem ganzen Koerper, in <paramref name="dauer"/> Sekunden abgespielt.</summary>
    public void Ganz(string bewegung, float dauer) => Einmal(_ganz, GanzTempo, GanzStart, bewegung, dauer);

    private void Einmal(AnimationNodeAnimation knoten, StringName tempo, StringName start, string bewegung, float dauer)
    {
        knoten.Animation = "rpg/" + bewegung;
        _baum.Set(tempo, _bewegungen.Laenge(bewegung) / dauer);
        _baum.Set(start, (int)AnimationNodeOneShot.OneShotRequest.Fire);
    }

    public void Getroffen()
    {
        _treffer = 1f;
        if (Zerfall < 0 && _tun is not (WesenTun.HoltAus or WesenTun.Weicht)) { Oben(_art == WesenArt.Held ? "Hit_Chest" : "Hit_Head", 0.35f); }
    }

    public void Zerfallen()
    {
        Zerfall = 0f;
        Ganz("Death01", _art == WesenArt.Held ? 1.9f : 1.5f);
        ((AnimationNodeOneShot)((AnimationNodeBlendTree)_baum.TreeRoot).GetNode("ganz_einmal")).FadeOutTime = 0f;
    }

    /// <summary>Bild an die Regeln angleichen (Lage zwischen zwei Takten schon gemischt).</summary>
    public void Zeigen(Wesen w, Vector3 ort, float zeit, in RpgZahlen z)
    {
        var soll = MathF.Atan2(w.Blick.X, w.Blick.Y);
        _drehung = Mathf.LerpAngle(_drehung, soll, 1f - MathF.Exp(-(w.Tun == WesenTun.Weicht ? 40f : 16f) * zeit));
        Rotation = new Vector3(0, _drehung, 0);
        var tief = 0f;
        if (w.Tun == WesenTun.Erscheint)
        {
            var dauer = w.Art == WesenArt.Krieger ? z.Krieger.Aufstehen : RpgWelt.ErscheinenDauer;
            var a = Math.Clamp(w.Zeit / dauer, 0f, 1f);
            tief = -Groesse * 0.95f * (1f - (a * a * (3f - (2f * a))));
        }
        Position = ort + new Vector3(0, tief, 0);

        // Lauf im Blick der Figur: vorn/hinten/seitlich, Tempo gegen das eigene Tempo der Bewegung
        var tempo = new Vector2(w.Lauf.X, w.Lauf.Y);
        var vorn = new Vector2(w.Blick.X, w.Blick.Y);
        var lokal = new Vector2(-((vorn.X * tempo.Y) - (vorn.Y * tempo.X)), vorn.Dot(tempo));
        var eigen = (w.Art == WesenArt.Seelenfresser ? 1.5f : 3.6f) * Groesse / 1.80f;
        var ziel = lokal / eigen;
        _lauf = _lauf.Lerp(ziel.LimitLength(1f), 1f - MathF.Exp(-14f * zeit));
        _baum.Set(Mischung, new Vector2(-_lauf.X, _lauf.Y));
        _baum.Set(LaufTempo, Math.Clamp(ziel.Length(), 1f, 2.4f));

        if (w.Tun != _tun)
        {
            if (w.Tun == WesenTun.HoltAus)
            {
                // Schlag so abspielen, dass die Klinge bzw. Faust am Ende des Ausholens trifft
                var (vorlauf, bewegung, treffer) = w.Art switch
                {
                    WesenArt.Krieger => (z.Krieger.SchlagVorlauf, "Sword_Attack", 0.42f),
                    WesenArt.Aschling => (z.Aschling.SchlagVorlauf, "Punch_Cross", 0.42f),
                    _ => (z.Seelenfresser.SchlagVorlauf, "Punch_Cross", 0.42f),
                };
                Ganz(bewegung, vorlauf / treffer);
            }
            else if (w.Tun == WesenTun.Weicht) { Ganz("Roll", z.Held.AusweichDauer * 1.7f); }
            else if (w.Tun == WesenTun.Frisst) { Ganz("PickUp_Kneeling", z.Seelenfresser.Fressen * 1.25f); }
            else if (_tun == WesenTun.Frisst) { _baum.Set(GanzStart, (int)AnimationNodeOneShot.OneShotRequest.FadeOut); }
            _tun = w.Tun;
        }
        _gluehen = Mathf.MoveToward(_gluehen, w.Tun is WesenTun.HoltAus or WesenTun.Frisst ? 1f : 0f, zeit * (w.Tun == WesenTun.HoltAus ? 5f : 3f));
        Farben(zeit);
    }

    /// <summary>Nur noch zerfallen; true = fertig, kann weg.</summary>
    public bool ZerfallWeiter(float zeit)
    {
        Zerfall += zeit;
        Farben(zeit);
        if (_art == WesenArt.Held) { return false; }
        _haut?.SetShaderParameter(UZerfall, Math.Clamp((Zerfall - 0.25f) / 0.95f, 0f, 1f));
        return Zerfall > 1.25f;
    }

    private void Farben(float zeit)
    {
        _treffer = Mathf.MoveToward(_treffer, 0f, zeit * 5f);
        if (_haut is not null)
        {
            _haut.SetShaderParameter(UTreffer, _treffer);
            _haut.SetShaderParameter(UGluehen, _gluehen);
        }
        else if (_blitz is not null)
        {
            _blitz.AlbedoColor = _blitz.AlbedoColor with { A = _treffer * 0.55f };
            foreach (var n in _heldNetze) { n.MaterialOverlay = _treffer > 0 ? _blitz : null; }
        }
        if (Laterne is not null)
        {
            Laterne.GlobalPosition = ((Node3D)Laterne.GetParent()).GlobalPosition;
            Laterne.GlobalRotation = new Vector3(MathF.Sin(Time.GetTicksMsec() * 0.004f) * 0.06f, _drehung, _lauf.Length() * 0.12f);
        }
    }

    public bool Beschaeftigt => (bool)_baum.Get(GanzAktiv);
}
