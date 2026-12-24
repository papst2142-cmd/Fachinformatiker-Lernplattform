using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Gemeinsame Oberflaechen des Pakets fuer alle Figuren.</summary>
public sealed record RpgHaut(Shader Haut, Shader Zerfall, Material Stein);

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
    private RpgFaust _faust = null!;
    private ShaderMaterial? _haut;
    private Shader? _zerfallHaut;
    private MeshInstance3D? _netz;
    private DirectionalLight3D? _blitz;
    private RpgBewegungen _bewegungen = null!;
    private Vector2 _lauf;
    private float _treffer, _gluehen, _drehung;
    private WesenTun _tun = WesenTun.Steht;
    private WesenArt _art;

    /// <summary>Eigene Groesse der Figur in Metern.</summary>
    public float Groesse { get; private set; }

    /// <summary>Sekunden seit dem Zerfallen, negativ = lebt.</summary>
    public float Zerfall { get; private set; } = -1f;

    /// <summary>Breite des weichen Schattens am Boden.</summary>
    public float Fleckbreite { get; set; }

    /// <summary>Wie viel von der Figur noch da ist: 1 = lebt, 0 = zerfallen.</summary>
    public float Rest => Zerfall < 0 ? 1f : Math.Clamp(1f - (Zerfall / ZerfallDauer), 0f, 1f);

    /// <summary>Lage der Handlaterne (nur Held).</summary>
    public Node3D? Laterne { get; private set; }

    private static readonly StringName Mischung = "parameters/lauf/blend_position", ObenStart = "parameters/oben_einmal/request", GanzStart = "parameters/ganz_einmal/request",
        ObenTempo = "parameters/oben_tempo/scale", GanzTempo = "parameters/ganz_tempo/scale", LaufTempo = "parameters/lauf_tempo/scale", GanzAktiv = "parameters/ganz_einmal/active", ObenAktiv = "parameters/oben_einmal/active";

    private static readonly StringName UTreffer = "treffer", UGluehen = "gluehen", UZerfall = "zerfall";

    public static RpgFigur Bauen(WesenArt art, RpgBewegungen bewegungen, Func<string, Mesh> teile, Mesh schwert, RpgHaut haut, Node3D? figur = null)
    {
        var f = new RpgFigur { _art = art, _bewegungen = bewegungen, Name = art.ToString() };
        if (art != WesenArt.Held || figur is null || !f.FigurNehmen(figur)) { f.EigeneBauen(art, teile, schwert, haut); }
        if (art == WesenArt.Held) { f.LaterneBauen(teile, haut); }
        f.BaumBauen(art);
        foreach (var n in f.FindChildren("*", "VisualInstance3D", true, false).OfType<VisualInstance3D>()) { n.Layers = RpgBuehne.FigurenEbene | (art == WesenArt.Held ? RpgBuehne.HeldEbene : 1u); }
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
        Zusammenlegen(figur, sk);
        // Getroffen: rotes Licht nur auf den Helden. Ein Farbueberzug wuerde die ganze Figur ein zweites Mal zeichnen
        _blitz = new DirectionalLight3D { LightColor = new Color(1f, 0.16f, 0.10f), LightCullMask = RpgBuehne.HeldEbene, TopLevel = true, RotationDegrees = new Vector3(-50, 0, 0), Visible = false };
        AddChild(_blitz);
        return true;
    }

    /// <summary>
    /// Kleidung und Koerper der App-Figur bestehen aus vielen Netzen, oft mit demselben Stoff: gleicher Stoff und gleiche Knochenbindung kommen
    /// in ein Netz (ein Zeichenaufruf). Ecken, Stoffe und Aussehen bleiben, die Dateien der App werden nicht angefasst.
    /// </summary>
    private void Zusammenlegen(Node3D figur, Skeleton3D sk)
    {
        static string Bindung(Skin s) => string.Join('|', Enumerable.Range(0, s.GetBindCount()).Select(i => $"{s.GetBindName(i)},{s.GetBindBone(i)},{s.GetBindPose(i)}"));
        var gruppen = new Dictionary<(string, string), Sammlung>();
        var netze = figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
            .Where(n => n.Visible && n.Skin is not null && n.GetParent() == sk && n.Transform.IsEqualApprox(Transform3D.Identity)).ToList();
        foreach (var n in netze)
        {
            var bindung = Bindung(n.Skin);
            for (var i = 0; i < n.Mesh.GetSurfaceCount(); i++)
            {
                var stoff = n.GetActiveMaterial(i);
                var art = stoff is StandardMaterial3D s ? $"{s.AlbedoTexture?.GetRid()} {s.AlbedoColor} {s.Transparency} {s.CullMode} {s.NormalTexture?.GetRid()} {s.RoughnessTexture?.GetRid()} {s.VertexColorUseAsAlbedo}" : stoff.GetRid().ToString();
                if (!gruppen.TryGetValue((art, bindung), out var g)) { gruppen[(art, bindung)] = g = new Sammlung(stoff, n.Skin); }
                g.Dazu(n.Mesh.SurfaceGetArrays(i));
            }
        }
        foreach (var n in netze) { sk.RemoveChild(n); n.QueueFree(); }
        foreach (var g in gruppen.Values)
        {
            var n = new MeshInstance3D { Mesh = g.Netz(), MaterialOverride = g.Stoff, Skin = g.Haut, Skeleton = new NodePath(".."), CastShadow = g.Klein ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On };
            sk.AddChild(n);
            if (g.Klein) { _feinheiten.Add(n); }
        }
    }

    private sealed class Sammlung(Material stoff, Skin haut)
    {
        private readonly List<Vector3> _ecken = [], _richtungen = [];
        private readonly List<Vector2> _bild = [];
        private readonly List<Color> _farben = [];
        private readonly List<float> _tangenten = [], _gewichte = [];
        private readonly List<int> _knochen = [], _folge = [];

        public Material Stoff => stoff;

        public Skin Haut => haut;

        /// <summary>Augen, Brauen, Wimpern, Haaransatz: liegen im Umriss des Kopfes, ihr eigener Schatten waere nie zu sehen.</summary>
        public bool Klein => _folge.Count < 6000;

        public void Dazu(Godot.Collections.Array a)
        {
            bool Hat(Mesh.ArrayType art) => a[(int)art].VariantType != Variant.Type.Nil;
            var (ab, ecken) = (_ecken.Count, (Vector3[])a[(int)Mesh.ArrayType.Vertex]);
            _ecken.AddRange(ecken);
            _richtungen.AddRange((Vector3[])a[(int)Mesh.ArrayType.Normal]);
            _bild.AddRange(Hat(Mesh.ArrayType.TexUV) ? (Vector2[])a[(int)Mesh.ArrayType.TexUV] : new Vector2[ecken.Length]);
            // ohne eigene Eckenfarbe zaehlt der Stoff unveraendert, das ist Weiss
            _farben.AddRange(Hat(Mesh.ArrayType.Color) ? (Color[])a[(int)Mesh.ArrayType.Color] : Enumerable.Repeat(Colors.White, ecken.Length));
            _tangenten.AddRange(Hat(Mesh.ArrayType.Tangent) ? (float[])a[(int)Mesh.ArrayType.Tangent] : Enumerable.Range(0, ecken.Length).SelectMany(_ => new[] { 1f, 0f, 0f, 1f }));
            var (knochen, gewichte) = ((int[])a[(int)Mesh.ArrayType.Bones], (float[])a[(int)Mesh.ArrayType.Weights]);
            if (knochen.Length != ecken.Length * 4) { throw new InvalidOperationException("Figur mit " + (knochen.Length / ecken.Length) + " Knochen je Ecke"); }
            _knochen.AddRange(knochen);
            _gewichte.AddRange(gewichte);
            _folge.AddRange((Hat(Mesh.ArrayType.Index) ? (int[])a[(int)Mesh.ArrayType.Index] : Enumerable.Range(0, ecken.Length)).Select(i => i + ab));
        }

        public ArrayMesh Netz()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _ecken.ToArray();
            a[(int)Mesh.ArrayType.Normal] = _richtungen.ToArray();
            a[(int)Mesh.ArrayType.Tangent] = _tangenten.ToArray();
            a[(int)Mesh.ArrayType.Color] = _farben.ToArray();
            a[(int)Mesh.ArrayType.TexUV] = _bild.ToArray();
            a[(int)Mesh.ArrayType.Bones] = _knochen.ToArray();
            a[(int)Mesh.ArrayType.Weights] = _gewichte.ToArray();
            a[(int)Mesh.ArrayType.Index] = _folge.ToArray();
            var m = new ArrayMesh();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            return m;
        }
    }

    private readonly List<MeshInstance3D> _feinheiten = [];

    /// <summary>Augen, Brauen, Wimpern und Haaransatz unter der Kapuze: in der Pixel-Optik kleiner als ein Bildpunkt, dort weggelassen.</summary>
    public bool Feinheiten { set { foreach (var n in _feinheiten) { n.Visible = value; } } }

    private void LaterneBauen(Func<string, Mesh> teile, RpgHaut haut)
    {
        // Laterne in der linken Hand: haengt immer senkrecht, deshalb an der Figur und nicht am Knochen (Lage siehe Haltung)
        _faust = new RpgFaust(_skelett);
        _bein = [(_skelett.FindBone("thigh_l"), _skelett.FindBone("calf_l")), (_skelett.FindBone("calf_l"), _skelett.FindBone("foot_l"))];
        Laterne = new Node3D();
        AddChild(Laterne);
        Laterne.AddChild(new MeshInstance3D { Mesh = teile("laterne"), MaterialOverride = haut.Stein, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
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
        _netz = new MeshInstance3D { Mesh = Netz(art, _skelett, teile, schwert), MaterialOverride = _haut, CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)) };
        _skelett.AddChild(_netz);
        _netz.Skin = _skelett.CreateSkinFromRestTransforms();
        _netz.Skeleton = new NodePath("..");
    }

    private static readonly Dictionary<WesenArt, ArrayMesh> Netze = [];

    private static ArrayMesh Netz(WesenArt art, Skeleton3D sk, Func<string, Mesh> teile, Mesh schwert)
    {
        if (!Netze.TryGetValue(art, out var m)) { Netze[art] = m = RpgKoerper.Bauen(art, sk, teile, schwert); }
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
        // der scharfe Schatten kostet je Figur einen Zeichenaufruf; im Zerfallen reicht der weiche Fleck am Boden, der mit ihr verblasst
        if (_netz is not null && _art != WesenArt.Held) { _netz.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        if (_haut is not null && _art != WesenArt.Held) { _haut.Shader = _zerfallHaut; }
        // Daemonen und Krieger sacken nur an, dann sind sie Asche: ein ganzer Sturz laege quer in den anderen
        Ganz("Death01", _art == WesenArt.Held ? 1.9f : ZerfallDauer * 4f);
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

    private const float ZerfallDauer = RpgWelt.ZerfallDauer;

    /// <summary>Nur noch zerfallen; true = fertig, kann weg.</summary>
    public bool ZerfallWeiter(float zeit)
    {
        Zerfall += zeit;
        Haltung(zeit);
        Farben(zeit);
        if (_art == WesenArt.Held) { return false; }
        _haut?.SetShaderParameter(UZerfall, Math.Clamp((Zerfall - 0.08f) / (ZerfallDauer - 0.12f), 0f, 1f));
        return Zerfall > ZerfallDauer;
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
            _blitz.LightEnergy = _treffer * 18f;
            _blitz.Visible = _treffer > 0;
        }
    }

    /// <summary>Haltung dieses Bildes berechnen, danach die Laterne in die Hand haengen. Beides hier und nicht in Godots eigenem Takt,
    /// sonst haengen Laterne, Licht und Schein bei schnellen Armen ein Bild hinterher.</summary>
    private void Haltung(float zeit)
    {
        _baum.Advance(zeit);
        if (Laterne is null) { return; }
        // Die Zeit zaehlt mit, damit die Laterne nicht springt, wenn sie dem Bein ausweicht
        var (griff, achse) = _faust.Schliessen(_skelett);
        var lage = GlobalTransform.AffineInverse() * _skelett.GlobalTransform;
        (griff, achse) = (lage * griff, (lage.Basis * achse).Normalized());
        // Buegel laengs in der Faust, die Laterne haengt darunter und pendelt nur um den Buegel
        var tief = (Vector3.Down - (achse * Vector3.Down.Dot(achse))).Normalized();
        var ruhe = new Basis(achse, -tief, achse.Cross(-tief));
        _pendel = Mathf.Lerp(_pendel, Ausweichwinkel(griff, ruhe, lage), 1f - MathF.Exp(-18f * zeit));
        Laterne.Transform = new Transform3D(ruhe * new Basis(Vector3.Right, _pendel + (MathF.Sin(Time.GetTicksMsec() * 0.004f) * 0.03f)), griff);
        if (Pruefung is not null) { GriffMessen(griff, achse, lage); }
    }

    /// <summary>Nur zum Pruefen: hier hinein meldet jede Figur ihre Messwerte.</summary>
    public static RpgPruefung? Pruefung { get; set; }

    /// <summary>Nur zum Pruefen (Gegenprobe): Hand so offen, wie die Bewegung sie haelt.</summary>
    public bool HandOffen { set => _faust.Offen = value; }

    private void GriffMessen(Vector3 griff, Vector3 achse, Transform3D lage)
    {
        var tun = _treffer > 0 ? "getroffen" : (bool)_baum.Get(ObenAktiv) ? (_lauf.Length() > 0.5f ? "schiesst im Gehen" : "schiesst im Stehen") : _tun switch { WesenTun.Geht => "geht", WesenTun.Weicht => "weicht aus", _ => Zerfall >= 0 ? "faellt" : "steht" };
        // die Stange dort messen, wo die Laterne wirklich haengt
        var l = lage.AffineInverse() * Laterne!.Transform;
        Pruefung!.Griff(tun, _faust.Messen(_skelett, l.Origin, l.Basis.X));
    }

    private RpgGlied[]? _glieder;

    /// <summary>Glieder in der Welt, wie sie ohne <see cref="Versatz"/> laegen (siehe <see cref="RpgAbstand"/>).</summary>
    public (Vector3 Von, Vector3 Bis, float Dicke)[] Lage { get; private set; } = [];

    /// <summary>So weit rueckt die Figur im Bild zur Seite, damit sie in keiner anderen steht.</summary>
    public Vector2 Versatz { get; set; }

    private Vector3 _ohneVersatz;

    /// <summary>Standpunkt mit Versatz.</summary>
    public Vector2 Stand => new Vector2(_ohneVersatz.X, _ohneVersatz.Z) + Versatz;

    /// <summary>Weicht anderen nicht aus.</summary>
    public bool StehtFest => _art == WesenArt.Held || Zerfall >= 0 || _tun == WesenTun.Erscheint;

    public void GliederHolen()
    {
        _glieder ??= RpgAbstand.Glieder(_art, _skelett);
        if (Lage.Length == 0) { Lage = new (Vector3, Vector3, float)[_glieder.Length]; }
        if (Zerfall < 0) { _ohneVersatz = Position; }
        Position = _ohneVersatz;
        var w = _skelett.GlobalTransform;
        var g = _art == WesenArt.Held && _blitz is not null ? 1f : Groesse / 1.80f;
        for (var i = 0; i < Lage.Length; i++)
        {
            var k = _glieder[i];
            Lage[i] = (w * _skelett.GetBoneGlobalPose(k.Von).Origin, w * _skelett.GetBoneGlobalPose(k.Bis).Origin, k.Dicke * g);
        }
    }

    public void Ruecken() => Position = _ohneVersatz + new Vector3(Versatz.X, 0, Versatz.Y);

    public string Kurz => _art + (Zerfall >= 0 ? " (zerfaellt)" : _tun == WesenTun.Erscheint ? " (erscheint)" : _tun == WesenTun.Weicht ? " (rollt)" : "");

    /// <summary>Was die Figur gerade tut (nur zum Pruefen).</summary>
    public string Taetigkeit => _treffer > 0 ? "getroffen" : _tun.ToString();

    /// <summary>Glieder dieser Figur in der Welt (nur zum Pruefen).</summary>
    public List<(string Name, Vector3 Von, Vector3 Bis, float Dicke)> Koerperlage()
    {
        _glieder ??= RpgAbstand.Glieder(_art, _skelett);
        var w = _skelett.GlobalTransform;
        var g = _art == WesenArt.Held && _blitz is not null ? 1f : Groesse / 1.80f;
        return [.. _glieder.Select(x => (x.Name, w * _skelett.GetBoneGlobalPose(x.Von).Origin, w * _skelett.GetBoneGlobalPose(x.Bis).Origin, x.Dicke * g))];
    }

    private float _pendel;

    /// <summary>Haengt die Laterne am Bein an, pendelt sie so weit zur Seite, wie noetig ist, damit sie nicht hindurchgeht (hoechstens 40 Grad).</summary>
    private float Ausweichwinkel(Vector3 griff, Basis ruhe, Transform3D lage)
    {
        var beine = Array.ConvertAll(_bein, b => (A: lage * _skelett.GetBoneGlobalPose(b.Oben).Origin, B: lage * _skelett.GetBoneGlobalPose(b.Unten).Origin));
        float Frei(float winkel)
        {
            var hin = ruhe * new Basis(Vector3.Right, winkel) * Vector3.Down;
            var frei = float.MaxValue;
            foreach (var (a, b) in beine)
            {
                foreach (var tiefe in new[] { 0.14f, 0.36f })
                {
                    var ort = griff + (hin * tiefe);
                    frei = MathF.Min(frei, ort.DistanceTo(Geometry3D.GetClosestPointToSegment(ort, a, b)));
                }
            }
            return frei;
        }
        var (bester, weit) = (0f, Frei(0f));
        for (var i = 1; i <= 14 && weit < Beinabstand; i++)
        {
            foreach (var w in new[] { i * 0.05f, -i * 0.05f }) { if (Frei(w) is var f && f > weit) { (bester, weit) = (w, f); } }
        }
        return bester;
    }

    /// <summary>Dicke des Beins samt Stiefel und halbe Laterne.</summary>
    private const float Beinabstand = 0.155f;

    private (int Oben, int Unten)[] _bein = [];

    public bool Beschaeftigt => (bool)_baum.Get(GanzAktiv);
}
