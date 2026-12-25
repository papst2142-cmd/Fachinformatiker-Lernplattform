using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Der Held im Bild: die Figur der App mit Schwert rechts und Laterne links. Godots AnimationTree mischt Stehen und Laufen in vier Richtungen, darueber
/// einmalige Bewegungen. Danach dreht diese Klasse Oberkoerper und Kopf zum Zeiger: die Beine laufen zum Ziel, der Blick bleibt beim Zeiger. Das rechnet
/// sie selbst statt mit LookAtModifier3D, weil der einen Knochen auf einen Punkt kippt (der Zeiger liegt am Boden, die Figur saehe auf ihre Fuesse) und
/// die Drehung hier auf fuenf Knochen verteilt nur um die Hochachse geht.
/// </summary>
public sealed partial class WachtHeld : Node3D
{
    private const float Groesse = 1.12f, Oberkoerper = 1.25f, Hals = 1.0f;

    private static readonly StringName Mischung = "parameters/lauf/blend_position", LaufTempo = "parameters/lauf_tempo/scale", LinkerArm = "parameters/arm/blend_amount", RechterArm = "parameters/arm_rechts/blend_amount",
        RechteHand = "parameters/hand/blend_amount", ObenStart = "parameters/oben_einmal/request", ObenTempo = "parameters/oben_tempo/scale", GanzStart = "parameters/ganz_einmal/request", GanzTempo = "parameters/ganz_tempo/scale";

    private AnimationTree _baum = null!;
    private AnimationNodeAnimation _oben = null!, _ganz = null!;
    private RpgBewegungen _bewegungen = null!;
    private Skeleton3D _skelett = null!;
    private RpgFaust _faust = null!;
    private RpgLaternenlage _laternenlage = null!;
    private DirectionalLight3D _blitz = null!;
    private int[] _ruecken = [], _nacken = [];
    private int _kopf, _brust;
    private Vector3 _kopfVorn, _brustVorn;
    private Vector2 _lauf;
    private float _huefte, _treffer, _ganzRest, _verdreht, _arm = 1;

    public Node3D Laterne { get; private set; } = null!;

    /// <summary>Gegenprobe zur Blickmessung: die Figur bleibt nach vorn gerichtet, wie Nico es an der alten Fassung sah.</summary>
    public static bool OhneDrehung { get; set; }

    public static WachtHeld Bauen(Node3D figur, RpgBewegungen bewegungen, Mesh schwert, Mesh laterne, Shader stein, Shader kleidung)
    {
        var h = new WachtHeld { _bewegungen = bewegungen, Name = "Held", Scale = Vector3.One * Groesse };
        h.AddChild(figur);
        var sk = h._skelett = figur.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        sk.Name = RpgBewegungen.SkelettName;
        var netze = figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(n => n.Visible && n.Skin is not null && n.GetParent() == sk).ToList();
        foreach (var (n, _) in RpgStoffe.Zusammenlegen(netze, kleidung)) { sk.AddChild(n); n.CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)); }
        foreach (var n in netze) { sk.RemoveChild(n); n.QueueFree(); }
        // Schwert (Quaternius, im Original 5,5 m lang): Klinge zur Daumenseite, Schneide in Schlagrichtung
        var hand = new BoneAttachment3D { BoneName = "hand_r" };
        sk.AddChild(hand);
        hand.AddChild(new MeshInstance3D { Mesh = schwert, MaterialOverride = new ShaderMaterial { Shader = stein }, Transform = new Transform3D(new Basis(Vector3.Up, Vector3.Back, Vector3.Right).Scaled(Vector3.One * 0.19f), new Vector3(-0.03f, 0.095f, 0.03f)) });
        h._faust = new RpgFaust(sk);
        h._laternenlage = new RpgLaternenlage(sk);
        h.AddChild(h.Laterne = new Node3D());
        h.Laterne.AddChild(new MeshInstance3D { Mesh = laterne, MaterialOverride = new ShaderMaterial { Shader = stein }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        h._ruecken = [.. new[] { "spine_01", "spine_02", "spine_03" }.Select(n => sk.FindBone(n))];
        h._nacken = [.. new[] { "neck_01", "Head" }.Select(n => sk.FindBone(n))];
        (h._kopf, h._brust) = (sk.FindBone("Head"), sk.FindBone("spine_03"));
        h._kopfVorn = sk.GetBoneGlobalRest(h._kopf).Basis.Inverse() * Vector3.Back;
        h._brustVorn = sk.GetBoneGlobalRest(h._brust).Basis.Inverse() * Vector3.Back;
        h.BaumBauen();
        foreach (var n in h.FindChildren("*", "VisualInstance3D", true, false).OfType<VisualInstance3D>()) { n.Layers = WachtBild.FigurenEbene | WachtBild.HeldEbene | 1u; }
        // getroffen: rotes Licht nur auf den Helden, ein Farbueberzug wuerde ihn ein zweites Mal zeichnen
        h._blitz = new DirectionalLight3D { LightColor = new Color(1f, 0.16f, 0.10f), LightCullMask = WachtBild.HeldEbene, TopLevel = true, RotationDegrees = new Vector3(-50, 40, 0), Visible = false };
        h.AddChild(h._blitz);
        return h;
    }

    private void BaumBauen()
    {
        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + _bewegungen.Da(name) };
        var lauf = new AnimationNodeBlendSpace2D { MinSpace = new Vector2(-1.2f, -1.2f), MaxSpace = new Vector2(1.2f, 1.2f), AutoTriangles = true, SyncMode = AnimationNodeBlendSpace2D.SyncModeEnum.Independent };
        lauf.AddBlendPoint(A("Idle_Lantern"), Vector2.Zero, -1, "steht");
        lauf.AddBlendPoint(A("Jog_Fwd"), new Vector2(0, 1), -1, "vor");
        lauf.AddBlendPoint(A("Jog_Bwd"), new Vector2(0, -1), -1, "zurueck");
        lauf.AddBlendPoint(A("Jog_Left"), new Vector2(-1, 0), -1, "links");
        lauf.AddBlendPoint(A("Jog_Right"), new Vector2(1, 0), -1, "rechts");
        (_oben, _ganz) = (A("Hit_Chest"), A("Sword_Regular_A"));
        var arm = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "clavicle_l"));
        var armRechts = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "clavicle_r"));
        var hand = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "hand_r") && n != "hand_r");
        var oben = Gefiltert(new AnimationNodeOneShot { FadeInTime = 0.05f, FadeOutTime = 0.15f }, n => Unter(n, "spine_02"));
        var ganz = new AnimationNodeOneShot { FadeInTime = 0.05f, FadeOutTime = 0.2f };
        var b = new AnimationNodeBlendTree();
        foreach (var (name, knoten) in new (string, AnimationNode)[]
        {
            ("lauf", lauf), ("lauf_tempo", new AnimationNodeTimeScale()), ("fackel", A("Idle_Lantern")), ("arm", arm), ("haengt", A("Idle")), ("arm_rechts", armRechts), ("griff", A("Sword_Idle")), ("hand", hand),
            ("oben", _oben), ("oben_tempo", new AnimationNodeTimeScale()), ("oben_einmal", oben), ("ganz", _ganz), ("ganz_tempo", new AnimationNodeTimeScale()), ("ganz_einmal", ganz),
        }) { b.AddNode(name, knoten); }
        foreach (var (nach, eingang, von) in new[]
        {
            ("lauf_tempo", 0, "lauf"), ("arm", 0, "lauf_tempo"), ("arm", 1, "fackel"), ("oben_tempo", 0, "oben"), ("arm_rechts", 0, "arm"), ("arm_rechts", 1, "haengt"), ("oben_einmal", 0, "arm_rechts"), ("oben_einmal", 1, "oben_tempo"),
            ("ganz_tempo", 0, "ganz"), ("ganz_einmal", 0, "oben_einmal"), ("ganz_einmal", 1, "ganz_tempo"), ("hand", 0, "ganz_einmal"), ("hand", 1, "griff"), ("output", 0, "hand"),
        }) { b.ConnectNode(nach, eingang, von); }
        _baum = new AnimationTree { TreeRoot = b, RootNode = new NodePath(".."), CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
        _baum.AddAnimationLibrary("rpg", _bewegungen.Alle);
        _skelett.GetParent().AddChild(_baum);
        _baum.Active = true;
        _baum.Set(RechteHand, 1f);
    }

    private T Gefiltert<T>(T knoten, Func<string, bool> nimmt) where T : AnimationNode
    {
        knoten.FilterEnabled = true;
        for (var i = 0; i < _skelett.GetBoneCount(); i++) { if (nimmt(_skelett.GetBoneName(i))) { knoten.SetFilterPath(RpgBewegungen.SkelettName + ":" + _skelett.GetBoneName(i), true); } }
        return knoten;
    }

    private bool Unter(string knochen, string oben)
    {
        for (var i = _skelett.FindBone(knochen); i >= 0; i = _skelett.GetBoneParent(i)) { if (_skelett.GetBoneName(i) == oben) { return true; } }
        return false;
    }

    private void Ganz(string bewegung, float dauer, float haelt)
    {
        _ganz.Animation = "rpg/" + _bewegungen.Da(bewegung);
        _baum.Set(GanzTempo, _bewegungen.Laenge(bewegung) / dauer);
        _baum.Set(GanzStart, (int)AnimationNodeOneShot.OneShotRequest.Fire);
        _ganzRest = haelt;
    }

    public void Schlag(int nummer) => Ganz(nummer % 2 == 1 ? "Sword_Regular_A" : "Sword_Regular_B", 0.44f, 0.40f);

    public void Hieb(float dauer) => Ganz("Sword_Attack", dauer * 1.7f, dauer);

    public void Rolle(float dauer) => Ganz("Roll", dauer * 1.75f, dauer * 1.2f);

    public void Fallen()
    {
        ((AnimationNodeOneShot)((AnimationNodeBlendTree)_baum.TreeRoot).GetNode("ganz_einmal")).FadeOutTime = 0;
        Ganz("Death01", 1.9f, 99);
    }

    public void Getroffen()
    {
        _treffer = 1;
        if (_ganzRest > 0) { return; }
        _oben.Animation = "rpg/Hit_Chest";
        _baum.Set(ObenTempo, _bewegungen.Laenge("Hit_Chest") / 0.3f);
        _baum.Set(ObenStart, (int)AnimationNodeOneShot.OneShotRequest.Fire);
    }

    private static float Winkel(Vector2 r) => MathF.Atan2(r.X, r.Y);

    private static float Kurz(float w) => MathF.IEEERemainder(w, MathF.Tau);

    /// <summary>Ein Bild: Lage aus den Regeln, dann Haltung, Blick und Laterne.</summary>
    public void Zeigen(WachtWelt w, System.Numerics.Vector2 hin, Vector3 ort, float zeit)
    {
        Position = ort;
        _ganzRest -= zeit;
        var blick = OhneDrehung ? 0 : Winkel(new(hin.X, hin.Y));
        var lauf = new Vector2(w.Lauf.X, w.Lauf.Y);
        var geht = w.Tun == HeldTun.Geht && lauf.Length() > 0.3f;
        var soll = blick;
        if (geht)
        {
            // Beine zum Ziel: bis 55 Grad dreht sich nur der Oberkoerper zum Zeiger, darueber dreht die Huefte mit bis zum reinen Rueckwaertsgehen
            var ab = Kurz(blick - Winkel(lauf));
            const float Weit = 55 * MathF.PI / 180;
            var a = MathF.Abs(ab);
            soll = OhneDrehung ? Winkel(lauf) : blick - (MathF.Sign(ab) * (a <= Weit ? a : Weit * (MathF.PI - a) / (MathF.PI - Weit)));
        }
        var fest = w.Tun is HeldTun.Schlaegt or HeldTun.Hiebt or HeldTun.Weicht || _ganzRest > 0;
        var vorher = _huefte;
        _huefte += Kurz(soll - _huefte) * (1 - MathF.Exp(-(fest ? 32f : 13f) * zeit));
        Rotation = new Vector3(0, _huefte, 0);

        var rel = geht ? Winkel(lauf) - _huefte : 0;
        var ziel = geht ? new Vector2(-MathF.Sin(rel), MathF.Cos(rel)) : Vector2.Zero;
        // Drehen auf der Stelle: kleine Seitschritte, sonst rutschten die Fuesse
        if (!geht && !fest && zeit > 0) { ziel.X = Math.Clamp(-Kurz(_huefte - vorher) / zeit * 0.09f, -0.45f, 0.45f); }
        _lauf = _lauf.Lerp(ziel, 1 - MathF.Exp(-16f * zeit));
        _baum.Set(Mischung, _lauf);
        _baum.Set(LaufTempo, geht ? Math.Clamp(lauf.Length() / (5f * Groesse), 0.6f, 1.6f) : 1.2f);
        _arm = Mathf.MoveToward(_arm, fest ? 0 : 1, zeit * 8);
        _baum.Set(LinkerArm, _arm);
        // im Stehen haengt der Schwertarm ruhig, beim Laufen schwingt er mit
        _baum.Set(RechterArm, _arm * (1 - MathF.Min(1, _lauf.Length())));
        // spine_01 hat in keiner Bewegung eine eigene Spur: ohne Zuruecksetzen bliebe die Drehung vom vorigen Bild stehen, der Held neigte sich mit jeder Wendung weiter vor
        foreach (var k in _ruecken) { _skelett.ResetBonePose(k); }
        foreach (var k in _nacken) { _skelett.ResetBonePose(k); }
        _baum.Advance(zeit);

        if (w.Lebt && !OhneDrehung)
        {
            // begrenzt wird, wie weit die Brust am Ende neben der Huefte steht; das Schwingen der Laufbewegung wird immer ganz ausgeglichen
            var brust = _huefte + Math.Clamp(Kurz(blick - _huefte), -Oberkoerper, Oberkoerper);
            var drehen = fest ? 0 : Kurz(brust - Richtung(_brust, _brustVorn));
            _verdreht = Mathf.Lerp(_verdreht, drehen, 1 - MathF.Exp(-22f * zeit));
            Verdrehen(_ruecken, _verdreht);
            if (w.Tun != HeldTun.Weicht) { Verdrehen(_nacken, Math.Clamp(Kurz(blick - Richtung(_kopf, _kopfVorn)), -Hals, Hals)); }
        }
        var (griff, achse) = _faust.Schliessen(_skelett);
        var lage = GlobalTransform.AffineInverse() * _skelett.GlobalTransform;
        (griff, achse) = (lage * griff, (lage.Basis * achse).Normalized());
        Laterne.Transform = _laternenlage.Haengen(griff, achse, lage, zeit, MathF.Sin(Time.GetTicksMsec() * 0.004f) * 0.03f);
        _treffer = Mathf.MoveToward(_treffer, 0, zeit * 5);
        (_blitz.LightEnergy, _blitz.Visible) = (_treffer * 8, _treffer > 0);
    }

    /// <summary>Knochen nacheinander um die Hochachse drehen, zusammen um <paramref name="winkel"/>.</summary>
    private void Verdrehen(int[] knochen, float winkel)
    {
        if (MathF.Abs(winkel) < 1e-4f) { return; }
        var hoch = (_skelett.GlobalBasis.Inverse() * Vector3.Up).Normalized();
        var teil = new Quaternion(hoch, winkel / knochen.Length);
        foreach (var k in knochen)
        {
            var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(k)).Basis.GetRotationQuaternion();
            _skelett.SetBonePoseRotation(k, (eltern.Inverse() * teil * _skelett.GetBoneGlobalPose(k).Basis.GetRotationQuaternion()).Normalized());
        }
    }

    /// <summary>Wohin ein Knochen in der Welt zeigt (Winkel um die Hochachse), so wie er gezeichnet wird.</summary>
    private float Richtung(int knochen, Vector3 vorn) => _skelett.GlobalBasis * (_skelett.GetBoneGlobalPose(knochen).Basis * vorn) is var r ? MathF.Atan2(r.X, r.Z) : 0;

    /// <summary>Wie weit der Koerper gerade aus dem Lot steht (Grad, Huefte bis Kopf); nur zum Messen.</summary>
    public float Neigung => (_skelett.GlobalBasis * (_skelett.GetBoneGlobalPose(_kopf).Origin - _skelett.GetBoneGlobalPose(_ruecken[0]).Origin)) is var r ? Mathf.RadToDeg(r.AngleTo(Vector3.Up)) : 0;

    /// <summary>Gezeichnete Richtungen von Kopf, Brust und Huefte (nur zum Messen, aus den Knochen dieses Bildes).</summary>
    public (float Kopf, float Brust, float Huefte) Gezeichnet => (Richtung(_kopf, _kopfVorn), Richtung(_brust, _brustVorn), GlobalRotation.Y);
}

/// <summary>Ein Aschling im Bild: ein Netz, ein Zeichenaufruf (<c>werkzeug/neu/erzeuge_aschling.mjs</c>).</summary>
public sealed partial class WachtAschling : Node3D
{
    public const float Groesse = 0.86f, ZerfallDauer = 0.75f;

    private static readonly StringName Lauf = "parameters/lauf/blend_position", Tempo = "parameters/lauf_tempo/scale", Start = "parameters/einmal/request", EinmalTempo = "parameters/einmal_tempo/scale";
    private static readonly StringName UTreffer = "treffer", UGluehen = "gluehen", UZerfall = "zerfall";

    private AnimationTree _baum = null!;
    private AnimationNodeAnimation _einmal = null!;
    private RpgBewegungen _bewegungen = null!;
    private ShaderMaterial _haut = null!;
    private MeshInstance3D _netz = null!;
    private Skeleton3D _skelett = null!;
    private AschlingTun _tun;
    private WachtBossArt _art;
    private WachtBossTun _bossTun;
    private MeshInstance3D? _schmuck;
    private int _schmuckKnochen = -1;
    private float _flattern;
    private float _treffer, _gluehen, _lauf, _drehung = float.NaN;

    /// <summary>Sekunden seit dem Zerfallen, negativ = lebt.</summary>
    public float Zerfall { get; private set; } = -1;

    public static WachtAschling Bauen(PackedScene koerper, RpgBewegungen bewegungen, Material haut, int nr)
    {
        var a = new WachtAschling { Name = "Aschling", Scale = Vector3.One * (Groesse * (0.95f + (0.025f * (nr % 5)))), _bewegungen = bewegungen, _haut = (ShaderMaterial)haut.Duplicate() };
        var figur = koerper.Instantiate<Node3D>();
        a.AddChild(figur);
        var sk = figur.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        sk.Name = RpgBewegungen.SkelettName;
        a._skelett = sk;
        a._netz = sk.GetChildren().OfType<MeshInstance3D>().First();
        a._netz.MaterialOverride = a._haut;
        a._netz.CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.9f, 2.4f));
        a._netz.Layers = WachtBild.FigurenEbene | WachtBild.GegnerEbene | 1u;

        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + bewegungen.Da(name) };
        var lauf = new AnimationNodeBlendSpace1D { MinSpace = 0, MaxSpace = 1 };
        lauf.AddBlendPoint(A("Zombie_Idle"), 0, -1, "steht");
        lauf.AddBlendPoint(A("Jog_Fwd"), 1, -1, "laeuft");
        var b = new AnimationNodeBlendTree();
        a._einmal = A("Zombie_Scratch");
        b.AddNode("lauf", lauf); b.AddNode("lauf_tempo", new AnimationNodeTimeScale()); b.AddNode("bewegung", a._einmal); b.AddNode("einmal_tempo", new AnimationNodeTimeScale());
        b.AddNode("einmal", new AnimationNodeOneShot { FadeInTime = 0.06f, FadeOutTime = 0.18f });
        b.ConnectNode("lauf_tempo", 0, "lauf"); b.ConnectNode("einmal_tempo", 0, "bewegung"); b.ConnectNode("einmal", 0, "lauf_tempo"); b.ConnectNode("einmal", 1, "einmal_tempo"); b.ConnectNode("output", 0, "einmal");
        a._baum = new AnimationTree { TreeRoot = b, RootNode = new NodePath(".."), CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
        a._baum.AddAnimationLibrary("rpg", bewegungen.Alle);
        sk.GetParent().AddChild(a._baum);
        a._baum.Active = true;
        // nicht alle im gleichen Tritt
        a._baum.Advance(0.37 * (nr % 7));
        return a;
    }

    private void Einmal(string bewegung, float dauer)
    {
        _einmal.Animation = "rpg/" + _bewegungen.Da(bewegung);
        _baum.Set(EinmalTempo, _bewegungen.Laenge(bewegung) / dauer);
        _baum.Set(Start, (int)AnimationNodeOneShot.OneShotRequest.Fire);
    }

    public void Getroffen(bool heftig)
    {
        _treffer = 1;
        // ein Boss zuckt nur (er taumelt nicht, die Regeln halten ihn auch nicht an), sonst braeche jeder Treffer sein Ausholen ab
        if (_art != WachtBossArt.Keiner) { return; }
        Einmal(heftig ? "Hit_Knockback" : "Hit_Chest", heftig ? 0.6f : 0.3f);
    }

    /// <summary>Groesser als ein Aschling, je Boss so viel mal.</summary>
    public static float BossGroesse(WachtBossArt art) => art switch { WachtBossArt.Gloeckner => 2.0f, WachtBossArt.Donnerfuerst => 2.1f, _ => 1.95f };

    /// <summary>
    /// Aus dem Aschling wird ein Boss: groesser, andere Glut in den Rissen und sein Kennzeichen (Glocke in der Hand, Dornenkrone, Fluegel mit zerbrochenem
    /// Ring), alles ein Netz mit einem Stoff (<see cref="WachtBossSchmuck"/>), damit er nur einen Zeichenaufruf mehr kostet.
    /// </summary>
    public void AlsBoss(WachtBossArt art, Mesh schmuck, Material stoff)
    {
        _art = art;
        Scale *= BossGroesse(art);
        var (glut, hell, grau) = art switch
        {
            WachtBossArt.Gloeckner => (new Vector3(1.0f, 0.30f, 0.04f), 1.0f, 0.2f),
            WachtBossArt.Donnerfuerst => (new Vector3(0.30f, 0.55f, 1.0f), 0.75f, 0.9f),
            _ => (new Vector3(1.0f, 0.72f, 0.30f), 2.6f, 0.92f),
        };
        _haut.SetShaderParameter("glutfarbe", glut);
        _haut.SetShaderParameter("hell", hell);
        _haut.SetShaderParameter("grau", grau);
        _schmuckKnochen = _skelett.FindBone(art switch { WachtBossArt.Gloeckner => "hand_r", WachtBossArt.Donnerfuerst => "Head", _ => "spine_03" });
        AddChild(_schmuck = new MeshInstance3D { Name = "Schmuck", Mesh = schmuck, MaterialOverride = stoff, Layers = WachtBild.FigurenEbene | WachtBild.GegnerEbene | 1u, TopLevel = true });
    }

    /// <summary>Ausholen zu einem Angriff: jede Art hat ihre eigene Bewegung, so lange wie die Warnung am Boden steht.</summary>
    public void Ausholen(string angriff, float dauer)
    {
        var bewegung = angriff switch
        {
            "glocke" => "Sword_Attack",
            "welle" or "ruf" or "feuerkreis" => "Spell_Double_Enter",
            "blitz" or "federn" => "Spell_Simple_Shoot",
            _ => "",
        };
        if (bewegung.Length > 0) { Einmal(bewegung, MathF.Max(0.3f, dauer)); }
    }

    public void Zerfallen()
    {
        Zerfall = 0;
        _treffer = 1;
        _netz.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Einmal("Hit_Knockback", ZerfallDauer * 1.3f);
    }

    public void Zeigen(Aschling g, Vector3 ort, float zeit, WachtZahlen z)
    {
        Position = ort + new Vector3(0, g.Hoehe, 0);
        if (g.BossTun != _bossTun)
        {
            // erschoepft nach dem Sturzflug: er sinkt auf ein Knie, so lange er doppelten Schaden nimmt
            if (g.BossTun == WachtBossTun.Erschoepft && z.Bosse.TryGetValue("engel", out var engel)) { Einmal("Fixing_Kneeling", engel.Angriffe["sturz"].Dauer); }
            _bossTun = g.BossTun;
        }
        var soll = MathF.Atan2(g.Blick.X, g.Blick.Y);
        _drehung = float.IsNaN(_drehung) ? soll : Mathf.LerpAngle(_drehung, soll, 1 - MathF.Exp(-14f * zeit));
        Rotation = new Vector3(0, _drehung, 0);
        var tempo = g.Lauf.Length();
        _lauf = Mathf.Lerp(_lauf, tempo > 0.3f ? 1 : 0, 1 - MathF.Exp(-10f * zeit));
        _baum.Set(Lauf, _lauf);
        _baum.Set(Tempo, tempo > 0.3f ? tempo / (5f * Groesse) : 1f);
        // Kratzen: die Krallen treffen in der Bewegungsdatei nach 0,62 Sekunden, hier am Ende des Ausholens
        if (g.Tun != _tun && g.Tun == AschlingTun.HoltAus) { Einmal("Zombie_Scratch", _bewegungen.Laenge("Zombie_Scratch") * z.Aschling.HoltAus / 0.62f); }
        _tun = g.Tun;
        _baum.Advance(zeit);
        // ein Boss glueht beim Ausholen auf, erschoepft verglimmt er fast
        var glueht = g.Boss ? g.BossTun switch { WachtBossTun.Holt or WachtBossTun.Fliegt => 1f, WachtBossTun.Erschoepft => -0.6f, _ => 0f } : g.Tun == AschlingTun.HoltAus ? 1 : 0;
        _gluehen = Mathf.MoveToward(_gluehen, glueht, zeit * 4);
        Farben(zeit);
        SchmuckFuehren(g, zeit);
    }

    /// <summary>Das Kennzeichen folgt seinem Knochen, steht aber aufrecht (die Glocke haengt, die Krone sitzt gerade, die Fluegel schlagen im Flug).</summary>
    private void SchmuckFuehren(Aschling g, float zeit)
    {
        if (_schmuck is null || _schmuckKnochen < 0) { return; }
        var knochen = _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_schmuckKnochen);
        var dreh = new Basis(Vector3.Up, Rotation.Y);
        var vorn = dreh * Vector3.Back;
        switch (_art)
        {
            case WachtBossArt.Gloeckner:
                // die Glocke haengt am Griff in der Faust und pendelt etwas nach
                _schmuck.GlobalTransform = new Transform3D(dreh.Rotated(dreh * Vector3.Right, MathF.Sin(Time.GetTicksMsec() * 0.003f) * 0.12f), knochen.Origin);
                break;
            case WachtBossArt.Donnerfuerst:
                _schmuck.GlobalTransform = new Transform3D(dreh, knochen.Origin + new Vector3(0, 0.2f * Scale.Y, 0));
                break;
            default:
                // im Flug schlagen die Fluegel weit, am Boden atmen sie, erschoepft haengen sie
                _flattern += zeit * (g.BossTun == WachtBossTun.Fliegt ? 9 : 2.2f);
                var weit = g.BossTun switch { WachtBossTun.Fliegt => 0.82f + (0.3f * MathF.Sin(_flattern)), WachtBossTun.Erschoepft => 0.62f, _ => 0.95f + (0.05f * MathF.Sin(_flattern)) };
                _schmuck.GlobalTransform = new Transform3D(dreh * Basis.FromScale(new Vector3(weit, g.BossTun == WachtBossTun.Erschoepft ? 0.8f : 1, 1)), knochen.Origin - (vorn * 0.18f));
                break;
        }
    }

    /// <summary>true = ganz zerfallen.</summary>
    public bool ZerfallWeiter(float zeit)
    {
        Zerfall += zeit;
        _baum.Advance(zeit);
        Farben(zeit);
        _haut.SetShaderParameter(UZerfall, Math.Clamp((Zerfall - 0.1f) / (ZerfallDauer - 0.12f), 0f, 1f));
        return Zerfall > ZerfallDauer;
    }

    private void Farben(float zeit)
    {
        _treffer = Mathf.MoveToward(_treffer, 0, zeit * 6);
        _haut.SetShaderParameter(UTreffer, _treffer);
        _haut.SetShaderParameter(UGluehen, _gluehen);
    }
}

/// <summary>
/// Kennzeichen der drei Bosse, selbst gebaut (keine fertigen Modelle in CC0 gefunden, Konzept AR-7: "Gloeckner mit Glocke, Donnerfuerst mit Blitzen,
/// Engel mit Fluegeln"). Farbe a = Leuchten. Je Boss ein Netz.
/// </summary>
public static class WachtBossSchmuck
{
    public static Mesh Bauen(WachtBossArt art)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        switch (art)
        {
            case WachtBossArt.Gloeckner: Glocke(st); break;
            case WachtBossArt.Donnerfuerst: Krone(st); break;
            default: Fluegel(st); break;
        }
        st.GenerateNormals();
        return st.Commit();
    }

    private static void Dreieck(SurfaceTool st, Color c, Vector3 a, Vector3 b, Vector3 d)
    {
        st.SetColor(c); st.AddVertex(a);
        st.SetColor(c); st.AddVertex(b);
        st.SetColor(c); st.AddVertex(d);
    }

    /// <summary>Drehkoerper aus einem Umriss (Radius, Hoehe), unten offen; <paramref name="farbe"/> je Ring.</summary>
    private static void Drehen(SurfaceTool st, (float R, float Y)[] umriss, Vector3 mitte, int teile, Func<int, Color> farbe)
    {
        for (var k = 0; k < umriss.Length - 1; k++)
        {
            for (var i = 0; i < teile; i++)
            {
                var (w0, w1) = (i * MathF.Tau / teile, (i + 1) * MathF.Tau / teile);
                Vector3 P(int ring, float w) => mitte + new Vector3(MathF.Cos(w) * umriss[ring].R, umriss[ring].Y, MathF.Sin(w) * umriss[ring].R);
                Dreieck(st, farbe(k), P(k, w0), P(k + 1, w0), P(k + 1, w1));
                Dreieck(st, farbe(k), P(k, w0), P(k + 1, w1), P(k, w1));
            }
        }
    }

    /// <summary>Grosse Bronzeglocke am Griff, darunter der Kloeppel; der Rand glueht matt (sie ist heiss vom Glutschlund).</summary>
    private static void Glocke(SurfaceTool st)
    {
        var bronze = new Color(0.50f, 0.34f, 0.15f, 0);
        var dunkel = new Color(0.30f, 0.20f, 0.10f, 0);
        var rand = new Color(1.0f, 0.45f, 0.12f, 0.35f);
        // Griff (Hoehe 0) bis zum Rand 0,8 m darunter
        // so gross, dass man sie im Spiel von oben sofort als Glocke erkennt (1,2 m hoch, fast 1,2 m breit)
        const float G = 1.5f;
        (float R, float Y)[] umriss = [(0.03f, 0.02f), (0.06f, -0.04f), (0.13f, -0.10f), (0.17f, -0.20f), (0.19f, -0.40f), (0.23f, -0.60f), (0.33f, -0.75f), (0.37f, -0.80f), (0.33f, -0.79f), (0.22f, -0.62f), (0.12f, -0.30f)];
        Drehen(st, [.. umriss.Select(p => (p.R * G, p.Y * G))], Vector3.Zero, 20, k => k == 7 ? rand : k > 7 ? dunkel : bronze);
        // Kloeppel als kleine Kugel
        (float R, float Y)[] kloeppel = [(0.0f, -0.62f), (0.06f, -0.66f), (0.08f, -0.72f), (0.06f, -0.78f), (0.0f, -0.80f)];
        Drehen(st, [.. kloeppel.Select(p => (p.R * G, p.Y * G))], Vector3.Zero, 10, _ => dunkel);
    }

    /// <summary>Dornenkrone, deren Spitzen blau leuchten wie die Risse des Donnerfuersten.</summary>
    private static void Krone(SurfaceTool st)
    {
        var eisen = new Color(0.22f, 0.22f, 0.26f, 0);
        var blitz = new Color(0.45f, 0.70f, 1.0f, 1.0f);
        (float, float)[] reif = [(0.17f, -0.02f), (0.18f, 0.04f), (0.17f, 0.08f)];
        Drehen(st, reif, Vector3.Zero, 16, _ => eisen);
        for (var i = 0; i < 7; i++)
        {
            var w = i * MathF.Tau / 7;
            var hoch = i % 2 == 0 ? 0.30f : 0.20f;
            var m = new Vector3(MathF.Cos(w) * 0.17f, 0.06f, MathF.Sin(w) * 0.17f);
            var seite = new Vector3(-MathF.Sin(w), 0, MathF.Cos(w)) * 0.045f;
            var spitze = new Vector3(MathF.Cos(w) * 0.20f, hoch, MathF.Sin(w) * 0.20f);
            var aussen = new Vector3(MathF.Cos(w), 0, MathF.Sin(w)) * 0.02f;
            Dreieck(st, blitz, m - seite + aussen, m + seite + aussen, spitze);
            Dreieck(st, blitz, m + seite - aussen, m - seite - aussen, spitze);
        }
    }

    /// <summary>Zwei Fluegel aus je sieben Schwungfedern (verrusst, Kiel golden) und ein zerbrochener Lichtring ueber dem Kopf.</summary>
    private static void Fluegel(SurfaceTool st)
    {
        var russ = new Color(0.16f, 0.15f, 0.15f, 0);
        var kiel = new Color(1.0f, 0.72f, 0.30f, 0.55f);
        foreach (var seite in new[] { -1f, 1f })
        {
            for (var i = 0; i < 7; i++)
            {
                // Federn faechern von der Schulter nach aussen und unten
                // breite Schwungfedern, die einander ueberlappen: von oben gesehen eine geschlossene Flaeche
                var w = (0.35f + (i * 0.2f)) * seite;
                var richtung = new Vector3(MathF.Sin(MathF.Abs(w)) * seite, MathF.Cos(w) * 0.8f, 0);
                var lang = 1.45f - (i * 0.08f);
                var wurzel = new Vector3(0.12f * seite, 0.05f, -0.05f);
                var spitze = wurzel + (richtung.Normalized() * lang) + new Vector3(0, -0.2f * i / 6, -0.10f - (0.02f * i));
                var quer = richtung.Cross(Vector3.Back).Normalized() * 0.2f;
                var mitte = wurzel.Lerp(spitze, 0.5f);
                Dreieck(st, russ, wurzel, mitte + quer, spitze);
                Dreieck(st, russ, wurzel, spitze, mitte - quer);
                // der Kiel als duenner Lichtstreifen
                var k = quer * 0.12f + new Vector3(0, 0, 0.005f);
                Dreieck(st, kiel, wurzel - k, wurzel + k, spitze);
            }
        }
        // zerbrochener Ring: 300 Grad, ueber dem Kopf, leicht geneigt
        var ring = new Color(1.0f, 0.80f, 0.40f, 1.0f);
        for (var i = 0; i < 20; i++)
        {
            var (w0, w1) = (0.5f + (i * 5.2f / 20), 0.5f + ((i + 1) * 5.2f / 20));
            Vector3 P(float w, float r) => new(MathF.Cos(w) * r, 0.98f + (MathF.Sin(w) * 0.03f), (MathF.Sin(w) * r) + 0.02f);
            Dreieck(st, ring, P(w0, 0.15f), P(w0, 0.19f), P(w1, 0.19f));
            Dreieck(st, ring, P(w0, 0.15f), P(w1, 0.19f), P(w1, 0.15f));
        }
    }
}
