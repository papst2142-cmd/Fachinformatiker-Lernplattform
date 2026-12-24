using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Gemeinsame Oberflaechen des Pakets fuer alle Figuren.</summary>
public sealed record RpgHaut(Shader Haut, Shader Zerfall, Material Stein, Material Licht);

/// <summary>
/// Eine Figur im Bild: der Held ist die Figur, die die App mitgibt (<c>ArkadeKontext.Figur</c>), ohne sie und bei allen anderen ein eigener
/// Koerper (<see cref="RpgKoerper"/>). Godots AnimationTree mischt Gehen nach Tempo und Richtung, darueber einmalige Bewegungen fuer den
/// Oberkoerper (Funke) oder den ganzen Koerper (Schlag, Treffer, Rolle).
/// </summary>
public sealed partial class RpgFigur : Node3D
{
    private AnimationNodeAnimation _oben = null!, _ganz = null!;
    private AnimationTree _baum = null!;
    private Skeleton3D _skelett = null!;
    private int _handKnochen;
    private ShaderMaterial? _haut;
    private Shader? _zerfallHaut;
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

    public static RpgFigur Bauen(WesenArt art, RpgBewegungen bewegungen, Func<string, Mesh> teile, Mesh schwert, RpgHaut haut, Node3D? figur = null)
    {
        var f = new RpgFigur { _art = art, _bewegungen = bewegungen, Name = art.ToString() };
        if (art != WesenArt.Held || figur is null || !f.FigurNehmen(figur)) { f.EigeneBauen(art, teile, schwert, haut); }
        if (art == WesenArt.Held) { f.LaterneBauen(teile, haut); }
        f.BaumBauen(art);
        foreach (var n in f.FindChildren("*", "VisualInstance3D", true, false).OfType<VisualInstance3D>()) { n.Layers = RpgBuehne.FigurenEbene | (art == WesenArt.Held ? 0u : 1u); }
        return f;
    }

    /// <summary>Figur der App uebernehmen; false = sie hat kein passendes Skelett.</summary>
    private bool FigurNehmen(Node3D figur)
    {
        if (figur.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is not { } sk
            || sk.FindBone("spine_02") < 0 || sk.FindBone("middle_01_l") < 0)
        {
            figur.QueueFree();
            return false;
        }
        Groesse = 1.85f;
        AddChild(figur);
        _skelett = sk;
        _skelett.Name = RpgBewegungen.SkelettName;
        _blitz = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(1, 0.25f, 0.2f, 0f) };
        _heldNetze.AddRange(figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>());
        return true;
    }

    private void LaterneBauen(Func<string, Mesh> teile, RpgHaut haut)
    {
        // Laterne in der linken Hand: haengt immer senkrecht, deshalb an der Figur und nicht am Knochen (Lage siehe LaterneFuehren)
        _handKnochen = _skelett.FindBone("middle_01_l");
        Laterne = new Node3D();
        AddChild(Laterne);
        Laterne.AddChild(new MeshInstance3D { Mesh = teile("laterne"), MaterialOverride = haut.Stein });
        Laterne.AddChild(new MeshInstance3D { Mesh = teile("laterne_licht"), MaterialOverride = haut.Licht });
    }

    private void EigeneBauen(WesenArt art, Func<string, Mesh> teile, Mesh schwert, RpgHaut haut)
    {
        Groesse = art switch { WesenArt.Aschling => 1.25f, WesenArt.Seelenfresser => 2.05f, WesenArt.Held => 1.85f, _ => 1.75f };
        _skelett = _bewegungen.NeuesSkelett();
        var w = new Node3D { Name = "Koerper", Scale = Vector3.One * (Groesse / 1.80f) };
        AddChild(w);
        w.AddChild(_skelett);
        _haut = new ShaderMaterial { Shader = haut.Haut };
        _zerfallHaut = haut.Zerfall;
        _haut.SetShaderParameter("rand", art switch { WesenArt.Krieger => new Color(0.2f, 1f, 0.85f), WesenArt.Aschling => new Color(1f, 0.35f, 0.1f), WesenArt.Held => new Color(1f, 0.75f, 0.35f), _ => new Color(0.7f, 0.35f, 1f) });
        _netz = new MeshInstance3D { Mesh = Netz(art, _skelett, teile), MaterialOverride = _haut, CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)) };
        _skelett.AddChild(_netz);
        _netz.Skin = _skelett.CreateSkinFromRestTransforms();
        _netz.Skeleton = new NodePath("..");
        if (art == WesenArt.Krieger)
        {
            var hand = new BoneAttachment3D { BoneName = "hand_r" };
            _skelett.AddChild(hand);
            hand.AddChild(new MeshInstance3D { Mesh = schwert, MaterialOverride = haut.Stein, Transform = SchwertInHand });
        }
    }

    /// <summary>Griff des Schwerts (Quaternius, unveraendert, dort 5,5 m lang) in der rechten Hand: Klinge zur Daumenseite, Schneide in Schlagrichtung.</summary>
    private static readonly Transform3D SchwertInHand = new(new Basis(Vector3.Up, Vector3.Back, Vector3.Right).Scaled(Vector3.One * 0.19f), new Vector3(-0.03f, 0.095f, 0.03f));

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
        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + _bewegungen.Da(name) };
        var steht = art switch { WesenArt.Held => "Idle", WesenArt.Krieger => "Sword_Idle", _ => "Crouch_Idle" };
        var lauf = new AnimationNodeBlendSpace2D { MinSpace = new Vector2(-1.6f, -1.6f), MaxSpace = new Vector2(1.6f, 1.6f), AutoTriangles = true, SyncMode = AnimationNodeBlendSpace2D.SyncModeEnum.Independent };
        lauf.AddBlendPoint(A(steht), Vector2.Zero, -1, "steht");
        lauf.AddBlendPoint(A("Jog_Fwd"), new Vector2(0, 1), -1, "vor");
        lauf.AddBlendPoint(A("Jog_Bwd"), new Vector2(0, -1), -1, "zurueck");
        lauf.AddBlendPoint(A("Jog_Left"), new Vector2(-1, 0), -1, "links");
        lauf.AddBlendPoint(A("Jog_Right"), new Vector2(1, 0), -1, "rechts");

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
        _baum = new AnimationTree { TreeRoot = b, RootNode = new NodePath(".."), CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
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
        if (_haut is not null && _art != WesenArt.Held) { _haut.Shader = _zerfallHaut; }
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
        var eigen = 5f * Groesse / 1.80f;
        var ziel = lokal / eigen;
        _lauf = _lauf.Lerp(ziel.Length() > 0.05f ? ziel.Normalized() : Vector2.Zero, 1f - MathF.Exp(-14f * zeit));
        _baum.Set(Mischung, new Vector2(-_lauf.X, _lauf.Y));
        // gemessen: Joggen der Bewegungsdatei etwa 5 m/s bei 1,80 m; grosse Daemonen stampfen dadurch langsamer
        _baum.Set(LaufTempo, Math.Clamp(ziel.Length(), 0.6f, 2.2f));

        if (w.Tun != _tun)
        {
            if (w.Tun == WesenTun.HoltAus)
            {
                // Schlag so abspielen, dass die Klinge bzw. Faust am Ende des Ausholens trifft
                var (vorlauf, bewegung, treffer) = w.Art switch
                {
                    WesenArt.Krieger => (z.Krieger.SchlagVorlauf, "Sword_Attack", 0.53f),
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
        Haltung(zeit);
        _gluehen = Mathf.MoveToward(_gluehen, w.Tun is WesenTun.HoltAus or WesenTun.Frisst ? 1f : 0f, zeit * (w.Tun == WesenTun.HoltAus ? 5f : 3f));
        Farben(zeit);
    }

    /// <summary>Nur noch zerfallen; true = fertig, kann weg.</summary>
    public bool ZerfallWeiter(float zeit)
    {
        Zerfall += zeit;
        Haltung(zeit);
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
    }

    /// <summary>Haltung dieses Bildes berechnen, danach die Laterne in die Hand haengen. Beides hier und nicht in Godots eigenem Takt,
    /// sonst haengen Laterne, Licht und Schein bei schnellen Armen ein Bild hinterher.</summary>
    private void Haltung(float zeit)
    {
        _baum.Advance(zeit);
        if (Laterne is null) { return; }
        var hand = _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_handKnochen).Origin;
        Laterne.Transform = new Transform3D(Basis.FromEuler(new Vector3(MathF.Sin(Time.GetTicksMsec() * 0.004f) * 0.06f, 0, _lauf.Length() * 0.12f)), ToLocal(hand));
    }

    public bool Beschaeftigt => (bool)_baum.Get(GanzAktiv);
}
