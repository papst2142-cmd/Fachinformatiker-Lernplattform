using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Die Spielfigur: Koerper aus <see cref="ArkadeKontext.Figur"/> (unveraendert), Bewegungen aus dem Paket (Universal Animation Library).
/// Beine laufen, der Oberkoerper neigt sich in die Schussrichtung. Die Waffe steht genau dort, wo die Spielregeln schießen
/// (<see cref="Lauf.Muendung"/>); die Haende greifen nach ihr (Godots <see cref="TwoBoneIK3D"/>), nicht umgekehrt.
/// </summary>
internal sealed partial class Figur : Node3D
{
    /// <summary>Alles, was das Bild ueber die Figur wissen muss; so kann auch die Sicherungskopie gezeichnet werden, von der die Regeln nur die Spur kennen.</summary>
    internal readonly record struct Haltung(float Vx, float Vy, int Blick, bool AmBoden, bool Rutscht, bool Stampft, bool Haftet, bool Kopfueber, float Hoehe, int WaffeNr, float SeitSchuss, float Zielhoehe, bool Sichtbar)
    {
        public static Haltung Von(Lauf l) => new(l.Vx, l.Vy, l.Blick, l.AmBoden, l.Rutscht, l.Stampft, l.Haftet, l.Kopfueber, l.Hoehe, l.WaffeNr, l.SeitSchuss, l.Zielhoehe(), l.Schutz <= 0 || l.Geschafft || Mathf.PosMod(l.Schutz * 10, 1) > 0.35f);

        public static Haltung Von(Spur s, float hoehe) => new(s.Vx, s.Vy, s.Blick, s.AmBoden, s.Rutscht, false, false, false, hoehe, -1, 100, 0, true);
    }

    private readonly Skeleton3D? _skelett;
    private readonly AnimationPlayer _spieler = new() { CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
    private readonly List<(int Knochen, Quaternion Gerade)> _ziel = [];
    private readonly int[] _rumpf = [];
    private readonly Quaternion[] _rumpfZiel = [];
    private readonly IReadOnlyList<Waffe> _werte = [];
    private readonly List<Node3D> _waffen = [];
    private readonly Node3D _griff = new() { Name = "Griff" }, _links = new() { Name = "Links" };
    private readonly Transform3D _skelettHier = Transform3D.Identity, _rechtsGrund = Transform3D.Identity, _linksGrund = Transform3D.Identity;
    private readonly Node3D _rechts = new() { Name = "Rechts" };
    private readonly Greifen[] _haende = [];
    private Transform3D _handAmGriff = Transform3D.Identity;
    private readonly SkeletonModifier3D[] _greifen = [];
    private readonly Node3D[] _ellenbogen = new Node3D[2];
    private readonly Unterarm[] _unterarme = new Unterarm[2];
    private readonly Quaternion _nachFigur = Quaternion.Identity;
    private readonly Transform3D _linksAmSchaft;
    private readonly int[] _schluesselbein = [];
    private readonly float _armLang;
    private readonly bool _starr, _frau;
    private readonly int _huefte = -1, _ruecken = -1;
    private readonly Quaternion _huefteZiel = Quaternion.Identity;
    private readonly Vector3 _huefteOrtZiel, _rueckenOrt;

    private readonly Waffenhaltung[] _haltung = [];
    private int _nr;
    private float _drehung = 1, _zielt, _hoehe, _geduckt, _seitlich;

    /// <summary>Die Figur steht ein wenig zur Kamera gedreht (Bogenmaß), nach links wie nach rechts in dieselbe Richtung; die Waffe bleibt in der Spielebene.</summary>
    private const float ZurKamera = 0.18f;

    /// <summary>Steiler (Bogenmaß) hebt und senkt sich der Kopf nicht.</summary>
    private const float KopfHoch = 1.15f, KopfTief = 0.8f;

    /// <summary>
    /// So weit (Grad) neigt sich der Kopf beim Zielen nach oben zur Waffe (geradeaus: <see cref="Waffenhaltung.Kopf"/>). Mit Helm neigt er sich von ihr weg und der Hals
    /// geht nach oben mit: der Helm ist breiter und beruehrte sie sonst (Pruefprogramm P12-1112g).
    /// </summary>
    private (float Hoch, float HalsHoch) KopfZurWaffe(bool lang) => (Anzug, lang) switch
    {
        (true, true) => (-15, -5),
        (true, false) => (-8, -5),
        (false, true) => (4, 0),
        _ => (0, 0),
    };

    /// <summary>Tiefe im Bild, in der ein Schuss aus der gezeichneten Muendung fliegt: vor der Spielebene beim Blick nach rechts, dahinter nach links (kopfueber umgekehrt).</summary>
    public float SchussTiefe(float vx, float vy, bool kopfueber) => _haltung[_nr].Neben(MathF.Atan2(kopfueber ? -vy : vy, MathF.Abs(vx))) * (vx < 0 != kopfueber ? -1 : 1);

    private const float HandVonUnten = -1.1f;

    /// <summary>Gegenprobe <c>--haende-alt</c>: die Haende liegen wie bis JR-43 (Pistolenhaltung an jeder Waffe).</summary>
    public bool HaendeAlt { get; set; }

    /// <summary>Gegenprobe <c>--ellenbogen-alt</c>: der rechte Ellenbogen steht wie bis ARK-145 seitlich neben der Waffe, hoeher als sie; der linke haengt an ihrer Unterseite.</summary>
    public bool EllenbogenAlt { get; set; }

    /// <summary>Gegenprobe <c>--handgelenk-alt</c>: die Waffe rollt beim Zielen nach unten nicht mit dem Oberkoerper mit.</summary>
    public bool HandgelenkAlt { get; set; }

    /// <summary>So weit (Meter) drueckt der Rueckstoß die Waffe gerade zurueck; fuer die Probe.</summary>
    public float ImRueckstoss { get; private set; }

    /// <summary>Rueckstoß (Meter): die Pistole faengt der Arm ab, ein Schaft liegt an der Schulter und kann nicht weiter zurueck.</summary>
    private const float Rueckstoss = 0.06f, RueckstossSchaft = 0.01f;

    /// <summary>Frau oder Mann: die Wurzel der Figur heisst wie die Herstellerfigur (<c>Superhero_Female_FullBody</c> bzw. <c>Superhero_Male_FullBody</c>).</summary>
    internal static bool IstFrau(Node koerper) => koerper.Name.ToString() is var n && (n.Contains("Female", StringComparison.OrdinalIgnoreCase) || n.Contains("frau", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Haengt das Netz des Anzugs an das Skelett der Spielfigur. Die Bindungen laufen ueber die Knochennamen (das Skelett der Datei ist das
    /// unveraenderte der Herstellerfigur), so wie die Pruefbilder des Pruefprogramms den Anzug anhaengen (EINBAU.md Schritt 1).
    /// </summary>
    private static void AnzugAnhaengen(Skeleton3D ziel, string datei)
    {
        var anzug = Vorrat.Laden<PackedScene>(datei).Instantiate<Node3D>();
        var quelle = anzug.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        foreach (var netz in quelle.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            var haut = new Skin();
            for (var i = 0; i < netz.Skin.GetBindCount(); i++)
            {
                var name = netz.Skin.GetBindName(i);
                haut.AddNamedBind(name.IsEmpty ? quelle.GetBoneName(netz.Skin.GetBindBone(i)) : name, netz.Skin.GetBindPose(i));
            }
            quelle.RemoveChild(netz);
            netz.Name = "Raumanzug";
            ziel.AddChild(netz);
            (netz.Skin, netz.Skeleton) = (ArkadeFesthalten.Halten(haut), new NodePath(".."));
        }
        anzug.Free();
    }

    public Figur()
    {
    }

    /// <summary>Die Stiefelsohle des Raumanzugs liegt so weit (Masse der Herstellerfigur) unter der nackten Fusssohle (P12-1112g, EINBAU.md Schritt 3).</summary>
    public const float Sohle = 0.030f;

    /// <summary>Traegt die Figur den Raumanzug (draussen, Welt 4)?</summary>
    public bool Anzug { get; }

    /// <summary>Wie weit (0 bis 1) die Waffe gerade an der Schulter liegt; 0 = sie wird nur getragen (rutschen, stampfen).</summary>
    public float Anlegen => _zielt;

    /// <summary>
    /// Probe: <see cref="Anlegen"/> und <see cref="Hoehe"/> in dem Bild, das zuletzt gemessen wurde. Das Skelett ist erst NACH dem Bildschritt fertig; wer die
    /// Messwerte im naechsten Schritt liest, hat dort schon neue Anteile: ein halb angelegtes Bild galt als angelegt (Kolben 258 mm vom Gelenk, ARK-148).
    /// </summary>
    public (float Anlegen, float Hoehe) Gemessen { get; private set; }

    /// <summary>Probe: Hoehe der gezeigten Zielrichtung vom Koerper aus (Bogenmaß).</summary>
    public float Hoehe => _hoehe;

    /// <summary>Probe: sie laesst die Waffe sinken und nimmt sie gleich wieder an die Schulter.</summary>
    public void WaffeSenken() => _zielt = 0;

    /// <summary>Haltung beim Zielen, an dieser Figur gemessen; der Lauf rechnet den Schuss damit (<see cref="Lauf.Haltung"/>).</summary>
    public Zielhaltung[] Zielt { get; private set; } = [];

    /// <param name="ueberzug">Der ganze Koerper bekommt danach einen einzigen Stoff.</param>
    /// <param name="anzug">Draussen: Raumanzug aus dem Pruefprogramm (P12-1112g) statt Kleidung, Koerper und Haar sind dann ausgeblendet.</param>
    /// <param name="starr">Gegenprobe <c>--haltung-starr</c>: der Oberkoerper lehnt sich beim Zielen nicht mit.</param>
    public Figur(Node3D? koerper, IReadOnlyList<Waffe> waffen, string grafik, bool ueberzug = false, bool anzug = false, bool starr = false)
    {
        if (koerper is null)
        {
            // Platzhalter, falls die App keine Figur liefert
            AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(new CapsuleMesh { Radius = 0.3f, Height = Lauf.Groesse }), Position = new(0, Lauf.Groesse / 2, 0) });
            return;
        }
        AddChild(koerper);
        var skelett = koerper.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        (Anzug, _frau) = (anzug, IstFrau(koerper));
        if (anzug)
        {
            // Der Anzug ist rundum geschlossen: Koerper und Haar aus, BEVOR gebuendelt wird (Buendel nimmt nur sichtbare Netze),
            // und die ganze Figur steht um die Sohle hoeher, sonst steckt sie im Boden
            foreach (var m in skelett.GetChildren().OfType<MeshInstance3D>())
            {
                m.Visible = false;
            }
            koerper.Position += new Vector3(0, Sohle * koerper.Scale.Y, 0);
        }
        Buendel.Machen(koerper, Vorrat.Laden<Shader>($"{grafik}/buendel.gdshader"), ueberzug);
        _skelett = skelett;
        if (anzug)
        {
            // erst nach dem Buendeln: der Anzug ist schon ein Netz mit einem Material (mit Leuchten, das der Buendel-Shader nicht kennt)
            var welcher = IstFrau(koerper) ? "frau" : "mann";
            AnzugAnhaengen(skelett, $"{grafik}/raumanzug_{welcher}.glb");
            GD.Print($"FIGUR Raumanzug {welcher} (Wurzel {koerper.Name})");
        }
        var quelle = Vorrat.Laden<PackedScene>($"{grafik}/bewegungen.glb").Instantiate<Node3D>();
        var alt = quelle.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var neu = new AnimationLibrary();
        foreach (var name in alt.GetAnimationList())
        {
            // der Import laesst die Endung „_Loop“ je nach Einstellung stehen oder weg
            var kurz = name.Replace("_Loop", "", StringComparison.Ordinal);
            neu.AddAnimation(kurz, ArkadeFesthalten.Halten(Umhaengen(alt.GetAnimation(name), kurz is "Idle" or "Jog_Fwd" or "Sprint" or "NinjaJump_Idle")));
        }
        quelle.Free();
        AddChild(_spieler);
        _spieler.RootNode = _spieler.GetPathTo(_skelett);
        _spieler.AddAnimationLibrary("", neu);

        (_huefte, _ruecken, _schluesselbein) = (_skelett.FindBone("pelvis"), _skelett.FindBone("spine_01"), [_skelett.FindBone("clavicle_r"), _skelett.FindBone("clavicle_l")]);
        var gerade = neu.GetAnimation("Pistol_Aim_Neutral");
        _huefteZiel = Drehung(gerade, _huefte);
        var ortSpur = gerade.FindTrack(".:pelvis", Animation.TrackType.Position3D);
        _huefteOrtZiel = ortSpur < 0 ? _skelett.GetBoneRest(_huefte).Origin : gerade.PositionTrackInterpolate(ortSpur, 0);
        _rueckenOrt = _skelett.GetBoneRest(_ruecken).Origin;
        for (var k = 0; k < _skelett.GetBoneCount(); k++)
        {
            for (var o = k; o >= 0; o = _skelett.GetBoneParent(o))
            {
                if (o == _ruecken)
                {
                    _ziel.Add((k, Drehung(gerade, k)));
                    break;
                }
            }
        }
        _werte = waffen;
        AddChild(_griff);
        foreach (var w in waffen)
        {
            var n = Vorrat.Laden<PackedScene>($"{grafik}/roboter/{w.Modell}.gltf").Instantiate<Node3D>();
            // im Modell zeigt der Lauf nach -X, hier nach vorn (+Z)
            n.Transform = new(Basis.FromEuler(new(0, Mathf.Pi / 2, 0)).Scaled(Vector3.One * w.Groesse), Vector3.Zero);
            n.Visible = false;
            _griff.AddChild(n);
            _waffen.Add(n);
            _visierOben.Add(n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Select(m => (ImGriff(m, n) * m.GetAabb()).End.Y).DefaultIfEmpty(0).Max());
        }

        // so liegen die Haende in der Zielhaltung der Bewegungen am Griff; das behalten sie in jeder Richtung
        // Ort und Drehungen VOR dem ersten Lesen: die Figur haengt hier noch nicht im Baum, und dort rechnet Godot die Gesamtlage nach dem ersten Lesen
        // nicht neu. Die Huefte erst danach zu setzen, ließ den Ruecken 4 cm zu weit vorn und 5 bis 7 cm zu hoch messen, der Kolben lag neben der Schulter (ARK-140)
        _skelett.SetBonePosePosition(_huefte, _huefteOrtZiel);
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
        (_rechtsGrund, _linksGrund) = (Hand("hand_r").Translated(-griff), Hand("hand_l").Translated(-griff));
        (_handAmGriff, _skelettHier, _nachFigur) = (_rechtsGrund, zuMir, zuMir.Basis.Orthonormalized().GetRotationQuaternion());
        _haende = Greifen.Lesen(Godot.FileAccess.GetFileAsString($"{grafik}/haende.json"), (IstFrau(koerper) ? "frau" : "mann") + (anzug ? "_anzug" : ""), _skelett);
        // am Vorderschaft: die Handflaeche liegt von unten an, der Daumen links; der Ort meint die Mitte der Handflaeche, nicht das Handgelenk
        var drehen = Basis.FromEuler(new(0, 0, HandVonUnten));
        _linksAmSchaft = new(drehen * _linksGrund.Basis, drehen * (_linksGrund.Origin - Hand("middle_01_l").Translated(-griff).Origin + new Vector3(0.03f, 0, 0)));
        _griff.AddChild(_rechts);
        _griff.AddChild(_links);
        var (oberarm, ellenbeuge, handgelenk) = (Hand("upperarm_l").Origin, Hand("lowerarm_l").Origin, Hand("hand_l").Origin);
        (_schulterWeit, _armGebeugt) = IstFrau(koerper) ? (0.95f, 0.9f) : (0.75f, 1);
        _armLang = 0.985f * (oberarm.DistanceTo(ellenbeuge) + ellenbeuge.DistanceTo(handgelenk));
        // der Rumpf in derselben Haltung: seine Richtungen und die Orte der drei Rueckengelenke (die Grundlage der Zielhaltung)
        _rumpf = [.. new[] { "spine_01", "spine_02", "spine_03", "neck_01", "Head" }.Select(_skelett.FindBone)];
        _rumpfZiel = [.. _rumpf.Select(k => _skelett.GetBoneGlobalPose(k).Basis.GetRotationQuaternion())];
        (float, float) Gelenk(int i)
        {
            var o = zuMir * _skelett.GetBoneGlobalPose(_rumpf[i]).Origin;
            return ((o.Z * MathF.Cos(ZurKamera)) + (o.X * MathF.Sin(ZurKamera)), o.Y);
        }
        _starr = starr;
        _haltung = [.. waffen.Select((_, nr) => Waffenhaltung.Fuer(IstFrau(koerper), anzug, nr))];
        Zielt = [.. _haltung.Select((h, nr) => new Zielhaltung(Gelenk(0), Gelenk(1), Gelenk(2), starr, h.Anschlag, h.Vorn, waffen[nr].Kolben, h.SinktHoch, h.ZurueckTief, h.VorHoch, h.Spaet))];
        _skelett.ResetBonePoses();
        // je Seite eigene Haende am Griff: die rechte haelt die Waffe immer, die linke nur beim Zielen
        var greifen = new List<SkeletonModifier3D>();
        foreach (var (i, seite, ziel) in new[] { (0, "r", _rechts), (1, "l", _links) })
        {
            // Ellenbogen nach unten und etwas nach außen
            var ellenbogen = _ellenbogen[i] = new Node3D { Name = "Ellenbogen_" + seite, Position = new(i == 0 ? -0.7f : 0.7f, 0.3f, 0.1f) };
            AddChild(ellenbogen);
            var arm = new TwoBoneIK3D { Name = "Arm_" + seite };
            _skelett.AddChild(arm);
            arm.SetSettingCount(1);
            arm.SetRootBoneName(0, "upperarm_" + seite);
            arm.SetMiddleBoneName(0, "lowerarm_" + seite);
            arm.SetEndBoneName(0, "hand_" + seite);
            arm.SetTargetNode(0, arm.GetPathTo(ziel));
            arm.SetPoleNode(0, arm.GetPathTo(ellenbogen));
            var unterarm = _unterarme[i] = new Unterarm(_skelett, seite, ziel) { Name = "Unterarm_" + seite };
            _skelett.AddChild(unterarm);
            var hand = new CopyTransformModifier3D { Name = "Hand_" + seite };
            _skelett.AddChild(hand);
            hand.SetSettingCount(1);
            hand.SetApplyBoneName(0, "hand_" + seite);
            hand.SetReferenceType(0, BoneConstraint3D.ReferenceType.Node);
            hand.SetReferenceNode(0, hand.GetPathTo(ziel));
            hand.SetCopyPosition(0, false);
            hand.SetCopyScale(0, false);
            hand.SetCopyRotation(0, true);
            greifen.AddRange([arm, unterarm, hand]);
        }
        _greifen = [.. greifen];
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

    /// <summary>0 = steht auf dem Boden, 1 = kopfueber an der Decke; dazwischen dreht sie sich um ihre Mitte.</summary>
    public float Gewendet { get; private set; }

    public void Zeigen(Lauf lauf, Vector3 ort, float dt, bool schiesst) => Zeigen(Haltung.Von(lauf), ort, dt, schiesst);

    /// <param name="l">Was die Figur (oder ihre Kopie) gerade tut.</param>
    /// <param name="ort">Mitte der Unterkante ihres Umrisses, wie die Regeln ihn kennen; kopfueber ist das der Kopf.</param>
    public void Zeigen(in Haltung l, Vector3 ort, float dt, bool schiesst)
    {
        // wer schießt, steht schon richtig herum: sonst kaeme der Schuss aus dem Ruecken
        _drehung = l.SeitSchuss < Lauf.Dt ? l.Blick : Mathf.MoveToward(_drehung, l.Blick, dt * 14);
        // ein wenig gedreht, damit man Gesicht und Waffe sieht; nach links in dieselbe Richtung wie nach rechts, sonst laege die Waffe dort 20 Grad
        // anders zur Brust (die Waffe bleibt in der Spielebene) und der linke Unterarm vor dem Helm (ARK-131/133)
        Gewendet = Mathf.MoveToward(Gewendet, l.Kopfueber ? 1 : 0, dt * 5);
        var wenden = Basis.FromEuler(new(Gewendet * Mathf.Pi, 0, 0));
        var mitte = new Vector3(0, l.Hoehe / 2, 0);
        Transform = new(wenden * Basis.FromEuler(new(0, (_drehung * Mathf.Pi / 2) - ZurKamera, 0)), ort + mitte - (wenden * mitte));
        Visible = l.Sichtbar;
        if (_skelett is null)
        {
            return;
        }
        var tempo = Math.Abs(l.Vx);
        if (l.Rutscht)
        {
            // die Haltung selbst setzt Rutschen()
            Spielen("Idle", 0.08, 1);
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
            Spielen((l.Kopfueber ? -l.Vy : l.Vy) > 2 ? "NinjaJump_Start" : "NinjaJump_Idle", 0.12, 1.4f);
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
        _geduckt = Mathf.MoveToward(_geduckt, l.Rutscht ? 1 : 0, dt * 10);
        if (_geduckt > 0)
        {
            Rutschen(_geduckt);
        }

        var mitWaffe = l.WaffeNr >= 0;
        _nr = Math.Max(0, l.WaffeNr);
        var lang = _werte[_nr].Stuetze is not null;
        // beim Rutschen und Stampfen gehoeren die Arme zur Bewegung
        var frei = l.Rutscht || l.Stampft || l.Haftet;
        _zielt = Mathf.MoveToward(_zielt, frei ? 0 : mitWaffe && (schiesst || !l.AmBoden || tempo > 0.6f) ? 1 : mitWaffe ? 0.999f : 0, dt * (l.Rutscht ? 10 : frei ? 14 : 6));
        if (l.SeitSchuss < Lauf.Dt)
        {
            _zielt = 1;
        }
        // beim Schuss zeigt der Lauf sofort dorthin, wohin geschossen wird
        var winkel = l.Kopfueber ? -l.Zielhoehe : l.Zielhoehe;
        _hoehe = l.SeitSchuss < Lauf.Dt ? winkel : Mathf.MoveToward(_hoehe, winkel, dt * 16);
        // der Ort des Rueckens kommt sonst nur aus der Grundstellung (siehe unten beim Zielen)
        _skelett.SetBonePosePosition(_ruecken, _rueckenOrt);
        if (_zielt > 0)
        {
            foreach (var (k, gerade) in _ziel)
            {
                _skelett.SetBonePoseRotation(k, _skelett.GetBonePoseRotation(k).Slerp(gerade, _zielt));
            }
            // der Oberkoerper lehnt sich mit (je Rueckengelenk ein Drittel), die linke Schulter steht vor, der Kopf blickt am Lauf entlang
            var lehnen = Zielt[_nr].Lehnen(_hoehe);
            var blick = Math.Clamp(_hoehe, -KopfTief, KopfHoch);
            // die Pistole halten beide Haende gerade vor dem Koerper, bei den langen Waffen steht die linke Schulter vor; nach unten dreht er sich erst
            // allmaehlich zu: schon bei 30 Grad weit gedreht, lag das hintere Ende der Schrotflinte 5 mm im rechten Unterarm
            var seitlich = _seitlich = -Mathf.Lerp(_haltung[_nr].Seitlich, _haltung[_nr].Gedreht(_hoehe) + (lang ? HinterZu * Hinter : 0), Unten * Unten);
            var ((kopfHoch, halsHoch), zurWaffe) = (KopfZurWaffe(lang), _haltung[_nr].Kopf);
            var hinauf = MathF.Max(0, MathF.Sin(_hoehe));
            // steil nach unten haengen Waffe und linke Hand dicht vor der Huefte: schwingt die Bewegung sie im Sprung 4 cm vor, steckte die Hand bis 42 mm darin.
            // Dort bleibt die Huefte waagerecht, wo sie im Stand ist, und kippt nicht; auf und ab geht sie weiter mit (ARK-148)
            var ruhig = Math.Max(0, (_zielt - 0.7f) / 0.3f) * (1 - _geduckt) * Math.Clamp((-Mathf.RadToDeg(_hoehe) - 60) / 20, 0, 1);
            if (ruhig > 0)
            {
                var vater = _skelettHier * _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(_huefte));
                var (ist, dort) = (vater * _skelett.GetBonePosePosition(_huefte), vater * _huefteOrtZiel);
                _skelett.SetBonePosePosition(_huefte, vater.AffineInverse() * ist.Lerp(new(dort.X, ist.Y, dort.Z), ruhig));
                _skelett.SetBonePoseRotation(_huefte, _skelett.GetBonePoseRotation(_huefte).Slerp(_huefteZiel, ruhig));
            }
            var eltern = _skelett.GetBoneGlobalPose(_huefte).Basis.GetRotationQuaternion();
            for (var i = 0; i < _rumpf.Length; i++)
            {
                var ganz = i switch
                {
                    < 3 => Gelehnt(lehnen * (i + 1) / 3) * new Quaternion(Vector3.Up, seitlich * (i + 1) / 3),
                    3 => Gelehnt(((lehnen + blick) / 2) - Mathf.DegToRad(zurWaffe.Hals)) * new Quaternion(Vector3.Back, Mathf.DegToRad(halsHoch * hinauf)) * new Quaternion(Vector3.Up, seitlich / 2),
                    _ => Gelehnt(blick - Mathf.DegToRad(zurWaffe.Nicken)) * new Quaternion(Vector3.Back, Mathf.DegToRad(Mathf.Lerp(zurWaffe.Neigen, kopfHoch, hinauf))),
                };
                ganz = (_nachFigur.Inverse() * ganz * _nachFigur * _rumpfZiel[i]).Normalized();
                _skelett.SetBonePoseRotation(_rumpf[i], _skelett.GetBonePoseRotation(_rumpf[i]).Slerp((eltern.Inverse() * ganz).Normalized(), _zielt));
                eltern = ganz;
            }
            // auch der Ort des Rueckens: die Laufbewegung kippt die Huefte; nur zurueckgedreht stuende der Oberkoerper 6 cm weiter vorn und wippte
            // gegen die Waffe, die nach den Regeln still steht. So ruht er beim Zielen wie im Stand, Huefte und Beine laufen (ARK-131)
            var soll = new Transform3D(new Basis(_huefteZiel), _huefteOrtZiel) * _rueckenOrt;
            var hier = _skelett.GetBonePoseRotation(_huefte).Inverse() * (soll - _skelett.GetBonePosePosition(_huefte));
            _skelett.SetBonePosePosition(_ruecken, _rueckenOrt.Lerp(hier, _zielt));
            KopfAnsVisier();
        }
        if (mitWaffe && !HaendeAlt)
        {
            // die Finger schließen sich um diese Waffe; die rechte Hand traegt sie auch beim Rutschen, Stampfen und Haften und laesst nie los
            foreach (var (k, um) in _haende[l.WaffeNr].Finger)
            {
                var fest = _skelett.GetBoneName(k).EndsWith("_r", StringComparison.Ordinal) ? 1 : Zugreifen * Zugreifen;
                _skelett.SetBonePoseRotation(k, _skelett.GetBonePoseRotation(k).Slerp(um, fest));
            }
        }
        for (var i = 0; i < _greifen.Length; i++)
        {
            // die Haende folgen dem Griff auch auf dem Weg vom Tragen ins Zielen ganz: nur anteilig lag die rechte bis zu 31 mm in der Waffe (P12-1154c)
            var folgt = mitWaffe && !HaendeAlt ? 1 : _zielt;
            _greifen[i].Active = folgt > 0;
            _greifen[i].Influence = folgt;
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
        // der Drehpunkt liegt an der Schulter, der Lauf genau auf der Schusslinie in der Spielebene; beim Umdrehen geht die Waffe mit dem Koerper
        var w = _werte[l.WaffeNr];
        var haende = _haende[l.WaffeNr];
        _handAmGriff = _rechts.Transform = HaendeAlt ? _rechtsGrund : haende.Rechts;
        var ebene = Basis.FromEuler(new(0, ZurKamera, 0));
        var dreh = AmLauf;
        // nach unten sind die Arme angewinkelt: der volle Rueckstoß stieße den Kolben in die Schulter; steil nach oben stieße er die Arme an den Helm
        var steil = Math.Clamp((Mathf.RadToDeg(_hoehe) - 60) / 30, 0, 1);
        var zurueck = (1 - MathF.Max(0.7f * Unten, 0.85f * steil)) * (lang ? RueckstossSchaft : Rueckstoss) * MathF.Max(0, MathF.Sin(MathF.Min(l.SeitSchuss / 0.14f, 1) * Mathf.Pi));
        var (vorn, hoch) = Zielt[_nr].Drehpunkt(_hoehe);
        ImRueckstoss = zurueck;
        _griff.Transform = ImAnschlag(zurueck);
        Ellenbogen(vorn, hoch, dreh);
        if (_zielt < 0.99f)
        {
            // wer nicht zielt (rutschen, stampfen), traegt die Waffe in der Hand, sonst schwebte sie ueber der liegenden Figur
            if (!HaendeAlt)
            {
                // die Bewegungen kennen keine Waffe: mit geradem Handgelenk laege ihr hinteres Ende im Unterarm (nach dem Stampfen 2 bis 6 mm, P12-1154e).
                // Beim Rutschen haelt die Hand sie schon waagerecht
                var k = _skelett.FindBone("hand_r");
                var tragen = _skelett.GetBoneRest(k).Basis.GetRotationQuaternion() * (_nr == Gewehr ? TragehandGewehr : Tragehand);
                _skelett.SetBonePoseRotation(k, _skelett.GetBonePoseRotation(k).Slerp(tragen, 1 - _geduckt));
            }
            var hand = (_skelettHier * _skelett.GetBoneGlobalPose(_skelett.FindBone("hand_r"))).Orthonormalized();
            var kippen = new Transform3D(new Basis(Vector3.Back, _nr == Gewehr ? Mathf.DegToRad(Gekippt) * _geduckt : 0), Vector3.Zero);
            _griff.Transform = (hand * _handAmGriff.Inverse() * kippen).InterpolateWith(_griff.Transform, _zielt);
            // auf dem Weg vom Tragen an die Schulter fuehrt der Arm sie seitlich am Kopf vorbei; geradewegs streifte sie den Helm (P12-1154c Frage 4)
            // steil nach unten haengt links der Oberarm: dorthin weicht sie dann nicht aus, sie ginge bis 34 mm durch ihn (ARK-151)
            var vorbei = _nr == Gewehr ? AmArmVorbeiGewehr : lang ? AmArmVorbei * new Vector3(1 - Unten, 1, 1) : new(-AmKopfVorbei, 0, 0);
            // kurz vor dem Anschlag ist sie schon wieder dicht am Koerper: weiter vorn streckte sie den rechten Arm, der Unterarm streifte ihr hinteres Ende (bis 4,5 mm);
            // nur bei der Frau bleibt sie im weiteren Bogen (Maschinengewehr immer, Schrotflinte auf dem letzten Stueck, wenn sie nach unten zielt): sonst ginge der Schaft an ihrem
            // Oberarm entlang (bis 13 mm)
            var eng = !_frau ? 3 : Mathf.Lerp(_nr == Gewehr ? 1 : 3, _nr == Gewehr ? 0.4f : 1.3f, Math.Clamp((-Mathf.RadToDeg(_hoehe) - 20) / 13, 0, 1) * (_nr == Gewehr ? 1 : Math.Clamp((_zielt - 0.78f) / 0.1f, 0, 1)));
            var bogen = 4 * _zielt * (1 - _zielt);
            _griff.Position += ebene * vorbei * (lang && _zielt > 0.5f ? MathF.Pow(bogen, eng) : bogen);
            _griff.Position += AmKopfFrei(l.WaffeNr) * Math.Min(1, 12 * (1 - _zielt));
            // weiter, als der rechte Arm reicht, geht sie dabei nicht weg: sonst laege die Hand neben dem Griff
            Vector3 Hier(string name) => _skelettHier * _skelett.GetBoneGlobalPose(_skelett.FindBone(name)).Origin;
            var streck = (_griff.Transform * _handAmGriff.Origin) - Hier("upperarm_r");
            _griff.Position += streck.LimitLength(_armLang) - streck;
            // solange er sie nur traegt, bleibt der rechte Ellenbogen, wo die Bewegung ihn hat
            var ellenbogen = Hier("lowerarm_r");
            var weg = ellenbogen - ((Hier("upperarm_r") + hand.Origin) / 2);
            _ellenbogen[0].Position = (ellenbogen + (weg.Normalized() * 0.5f)).Lerp(_ellenbogen[0].Position, _zielt);
            // auf halbem Weg geht er nach außen, sonst streift das hintere Ende der Waffe den Unterarm
            _ellenbogen[0].Position += ebene * new Vector3(-EllenbogenVorbei * (_zielt < 0.5f ? 4 * _zielt * (1 - _zielt) : Math.Min(1, 10 * (1 - _zielt))), 0, 0);
        }
        // Gegenprobe: bis JR-43 lag die linke Hand um die rechte wie in der Bewegung der Herstellerfigur, bei den langen Waffen am Schaft
        _links.Transform = !HaendeAlt ? haende.Links
            : w.Stuetze is { } s ? _linksAmSchaft.Translated(new(0, s[1] * w.Groesse, s[0] * w.Groesse))
            : _linksGrund;
        Nachreichen();
        _unterarme[1].Frei = _zielt < 0.99f && !HaendeAlt ? 1 - Zugreifen : 0;
        if (_zielt < 0.99f && !HaendeAlt)
        {
            // die linke Hand geht vor dem Koerper von der Bewegung an die Waffe: geradewegs ging der Arm beim Zielen nach unten durch die Brust
            Vector3 Hier(string name) => _skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone(name)).Origin;
            var (schulter, ellenbogen) = (Hier("upperarm_l"), Hier("lowerarm_l"));
            var getragen = (_skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone("hand_l"))).Orthonormalized();
            // sie kommt offen von links neben die Waffe (an der Pistole von links vorn, sonst knickte das Handgelenk) und greift erst dort zu; auf dem
            // geraden Weg gingen ihre Finger bis 39 mm durch die Waffe und der Aermel bis 68 mm durch die Brust (P12-1154d)
            var hin = Math.Min(1, _zielt / HandDa);
            var aussen = (w.Stuetze is null ? new Vector3(0.55f, 0, 0.83f) : Vector3.Right) * (VonAussen * MathF.Pow(1 - Zugreifen, ErstZuletztNah));
            var hand = getragen.InterpolateWith((_griff.Transform * _links.Transform.Translated(aussen)).Orthonormalized(), hin);
            // beim Zielen nach oben lehnt sich der Oberkoerper zurueck, der Bauch kommt der Hand entgegen (bis 13 mm): dann im weiteren Bogen
            hand.Origin += new Basis(Vector3.Up, _seitlich * _zielt) * new Vector3(AmKoerperLinks, 0, AmKoerperVorbei) * (4 * hin * (1 - hin) * (1 + (0.6f * Math.Clamp(Mathf.RadToDeg(_hoehe) / 60, 0, 1))));
            hand.Origin = schulter + (hand.Origin - schulter).LimitLength(_armLang);
            _links.Transform = _griff.Transform.AffineInverse() * hand;
            var weg = ellenbogen - ((schulter + getragen.Origin) / 2);
            _ellenbogen[1].Position = (ellenbogen + (weg.Normalized() * 0.5f)).Lerp(_ellenbogen[1].Position, _zielt);
        }
    }

    /// <summary>Rechtes Handgelenk, wenn sie die Waffe nur traegt, gegen die Grundhaltung: 18 Grad geknickt, 10 Grad gedreht. Damit sind Unterarm und Waffe bei Mann und Frau frei.</summary>
    private static readonly Quaternion Tragehand = new Quaternion(Vector3.Back, Mathf.DegToRad(-18)) * new Quaternion(Vector3.Up, Mathf.DegToRad(10));

    /// <summary>Das Maschinengewehr reicht weiter hinter die Hand: sie ist staerker geknickt.</summary>
    private static readonly Quaternion TragehandGewehr = new Quaternion(Vector3.Back, Mathf.DegToRad(-32)) * new Quaternion(Vector3.Up, Mathf.DegToRad(10));

    /// <summary>So weit (Meter) vor und links neben der geraden Linie geht die linke Hand auf halbem Weg an die Waffe, von der Brust aus.</summary>
    private const float AmKoerperVorbei = 0.28f, AmKoerperLinks = 0.16f;

    /// <summary>Beim Anteil <see cref="HandDa"/> des Wegs an die Schulter ist die linke Hand so weit (Meter) neben der Waffe angekommen; den Rest greift sie zu.</summary>
    private const float VonAussen = 0.15f, HandDa = 0.8f;

    /// <summary>Unter 1 bleibt die Hand beim Zugreifen laenger neben der Waffe: mit 1 gingen die halb geschlossenen Finger ein Bild lang bis 21 mm durch die Pistole.</summary>
    private const float ErstZuletztNah = 0.35f;

    /// <summary>So weit (0 bis 1) hat die linke Hand schon zugegriffen; vorher bleiben ihre Finger offen.</summary>
    private float Zugreifen => Math.Clamp((_zielt - HandDa) / (1 - HandDa), 0, 1);

    /// <summary>
    /// Wie weit (0 bis 1) die Figur nach unten zielt; bei 1 wendet sie sich der Waffe ganz zu. Die Waffe haengt dann rechts neben ihr: bliebe der Oberkoerper
    /// geradeaus, ginge der linke Arm bis zu 15 cm tief durch Brust und Bauch (selbst gefunden bei ARK-143). Regeln und Muendung beruehrt das nicht.
    /// </summary>
    private float Unten => _starr ? 0 : Waffenhaltung.Unten(_hoehe);

    /// <summary>
    /// So weit (Bogenmaß) rollt die Waffe um ihren Lauf, wenn die Figur nach unten zielt. Oberkoerper und Arme sind der Waffe dann zugewandt; bliebe sie
    /// gerade, muesste die linke Hand von einer Seite greifen, an die kein Mensch kommt (Handgelenk bis 260 Grad verdreht, P12-1154d). In
    /// <c>Pistol_Aim_Down</c> der Herstellerfigur liegt die Waffe ebenso gerade vor der Brust. Senkrecht nach unten ist oben an der Waffe
    /// dort, wohin die Brust zeigt, geradeaus der Himmel. Der Lauf ist die Achse: Muendung und Schusslinie bleiben, wo sie sind.
    /// </summary>
    private float Mitgerollt()
    {
        var (ab, vor) = (MathF.Sin(-_hoehe), MathF.Cos(_hoehe));
        if (ab <= 0 || HandgelenkAlt)
        {
            return 0;
        }
        var brust = (Lang ? MitrollenLang : Mitrollen) * _haltung[_nr].Gedreht(_hoehe) * Unten;
        return MathF.Atan2(ab * MathF.Sin(brust), (vor * vor) + (ab * ab * MathF.Cos(brust)));
    }

    /// <summary>So viel weiter als der Oberkoerper rollt die Waffe mit: die Schultern greifen um den Rest vor. Mit weniger lag beim Zielen senkrecht nach unten die linke Hand im Bauch.</summary>
    private const float Mitrollen = 2.5f, MitrollenLang = 3.2f;

    /// <summary>Hat die gezeigte Waffe einen Schaft und einen Vorderschaft (alles außer der Pistole)?</summary>
    private bool Lang => _werte[_nr].Stuetze is not null;

    /// <summary>
    /// Wie weit (0 bis 1) die Waffe hinter die Senkrechte zeigt: bis knapp 6 Grad hinter ihr behaelt die Figur ihre Seite (<see cref="Lauf"/>, sonst zappelte
    /// sie). Um so viel (Bogenmaß) wendet sie sich dort weiter zu: die linke Hand lag sonst bis 25 mm im Bauch.
    /// </summary>
    private float Hinter => _starr ? 0 : Math.Clamp((-Mathf.RadToDeg(_hoehe) - 86) / 10, 0, 1);

    private const float HinterZu = 0.3f;

    /// <summary>Zurueckgelehnt (Bogenmaß, vor = negativ) in der Spielebene, im Raum der Figur.</summary>
    private static Quaternion Gelehnt(float zurueck) => new(new Vector3(MathF.Cos(ZurKamera), 0, -MathF.Sin(ZurKamera)), -zurueck);

    private static Transform3D ImGriff(Node3D teil, Node3D waffe)
    {
        var t = teil.Transform;
        for (var n = teil; n != waffe && n.GetParent() is Node3D p; n = p)
        {
            t = p.Transform * t;
        }
        return t;
    }

    /// <summary>So liegt die Waffe in der Hoehe der Zielrichtung im Raum der Figur: Lauf nach vorn, mit dem Oberkoerper mitgerollt.</summary>
    private Basis AmLauf => Basis.FromEuler(new(0, ZurKamera, 0)) * Basis.FromEuler(new(-_hoehe, 0, 0)) * new Basis(Vector3.Back, Mitgerollt());

    /// <summary>Platz des Griffs im Anschlag; <paramref name="zurueck"/> = Rueckstoß in Metern.</summary>
    private Transform3D ImAnschlag(float zurueck)
    {
        var (w, dreh, (vorn, hoch)) = (_werte[_nr], AmLauf, Zielt[_nr].Drehpunkt(_hoehe));
        return new(dreh, (Basis.FromEuler(new(0, ZurKamera, 0)) * new Vector3(-_haltung[_nr].Neben(_hoehe), hoch, vorn)) + (dreh * new Vector3(0, -w.Lauf[1] * w.Groesse, w.Griff - zurueck)));
    }

    /// <summary>
    /// Weisung ARK-150: das Auge sucht das Visier. Waffe und Oberkoerper drehen sich um verschiedene Punkte; schraeg gezielt laege das Auge sonst wieder bis 8 cm neben
    /// der Visierlinie. Der Hals beugt sich darum so weit nach, wie das Auge ueber oder unter ihr liegt, hoechstens <see cref="KopfSucht"/> Grad.
    /// </summary>
    private void KopfAnsVisier()
    {
        var grad = Mathf.RadToDeg(_hoehe);
        var teil = _zielt * Math.Clamp((grad + 65) / 15, 0, 1) * Math.Clamp((80 - grad) / 15, 0, 1);
        if (teil <= 0 || _visierOben.Count <= _nr)
        {
            return;
        }
        var (hals, kopf) = (_rumpf[3], _rumpf[4]);
        var zumGriff = ImAnschlag(0).AffineInverse();
        var auge = zumGriff * (_skelettHier * (_skelett!.GetBoneGlobalPose(kopf).Orthonormalized() * (Anzug ? VisierUnten : _frau ? AugeFrau : AugeMann)));
        // an der Pistole steht der Kopf aufrecht hinter der Waffe (Vorlage 3): nur der Hals beugt sich, das Gesicht bleibt gerade
        var ab = (Lang ? auge : zumGriff * (_skelettHier * _skelett.GetBoneGlobalPose(kopf).Origin)) - (zumGriff * (_skelettHier * _skelett.GetBoneGlobalPose(hals).Origin));
        var achse = new Vector3(MathF.Cos(ZurKamera), 0, -MathF.Sin(ZurKamera));
        var hebel = (zumGriff.Basis * achse).Cross(ab).Y;
        var fehlt = _visierOben[_nr] - auge.Y;
        var sucht = Lang ? KopfSucht : HalsSucht;
        var weit = Math.Clamp(fehlt * hebel / ((hebel * hebel) + 0.0025f), -Mathf.DegToRad(sucht), Mathf.DegToRad(sucht)) * teil;
        // liegt der Schaft (nach unten gezielt) weiter neben dem Gesicht, neigt sich der Hals zu ihm: die Wange bleibt am Schaft
        var daneben = Lang ? Math.Max(0, auge.X - (Anzug ? HelmAb : WangeAb)) : 0;
        var neigen = Math.Clamp(daneben * ab.Y / ((ab.Y * ab.Y) + 0.0025f), 0, Mathf.DegToRad(KopfSuchtSeitlich)) * teil;
        var dreh = _nachFigur.Inverse() * new Quaternion(achse, weit) * new Quaternion((AmLauf * Vector3.Back).Normalized(), neigen) * _nachFigur;
        var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(hals)).Basis.GetRotationQuaternion();
        var gesicht = _skelett.GetBoneGlobalPose(kopf).Basis.GetRotationQuaternion();
        _skelett.SetBonePoseRotation(hals, (eltern.Inverse() * dreh * _skelett.GetBoneGlobalPose(hals).Basis.GetRotationQuaternion()).Normalized());
        if (!Lang)
        {
            _skelett.SetBonePoseRotation(kopf, (_skelett.GetBoneGlobalPose(hals).Basis.GetRotationQuaternion().Inverse() * gesicht).Normalized());
        }
    }

    /// <summary>Dasselbe an der Pistole; dort beugt sich nur der Hals, das Gesicht bleibt gerade.</summary>
    private const float HalsSucht = 40;

    private const float KopfSucht = 16, KopfSuchtSeitlich = 16;

    /// <summary>So weit (Meter) liegt der Schaft hoechstens neben der Mitte der Augen, ehe sich der Hals zu ihm neigt: ohne und mit Helm.</summary>
    private const float WangeAb = 0.108f, HelmAb = 0.2f;

    /// <summary>Hoechster Punkt jeder Waffe (Visier oder Korn) im Raum des Griffs.</summary>
    private readonly List<float> _visierOben = [];

    /// <summary>
    /// Die Ellenbogen haengen wie beim Menschen unter der Linie von der Schulter zur Hand, etwas nach außen, nie neben der Waffe oder ueber der Schulter
    /// (ARK-145). Beim Zielen nach unten haengen die Arme selbst: dann zeigen sie nach außen, der rechte nach hinten, der linke nach vorn.
    /// Am Vorderschaft haengt der linke dabei weiter nach unten (sonst war das Handgelenk ueber 160 Grad verdreht), an der Pistole nicht (sonst knickte es ueber 90 Grad).
    /// </summary>
    private void Ellenbogen(float vorn, float hoch, Basis dreh)
    {
        var mitte = new Vector3(0, hoch, vorn);
        for (var i = 0; i < 2; i++)
        {
            _ellenbogen[i].Position = mitte + (Vector3.Down * 0.6f) + (dreh * new Vector3(i == 0 ? -0.5f : 0.35f, -0.5f, 0.1f));
        }
        if (EllenbogenAlt)
        {
            _ellenbogen[0].Position = mitte + (dreh * new Vector3(-1, 0.3f, 0));
            return;
        }
        Vector3 Hier(string name) => _skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone(name)).Origin;
        var ab = Math.Clamp(-MathF.Sin(_hoehe), 0, 1);
        var brust = new Basis(Vector3.Up, _seitlich);
        var ((rechts, rechtsVorn), (links, linksVorn)) = (_haltung[_nr].Rechts, _haltung[_nr].Links);
        var hinab = Mathf.Lerp(-1, -0.2f, ab);
        _ellenbogen[0].Position = ((Hier("upperarm_r") + (_griff.Transform * _handAmGriff.Origin)) / 2) + (brust * new Vector3(-Mathf.Lerp(rechts, 0.6f, ab), hinab, Mathf.Lerp(rechtsVorn, -0.6f, ab)));
        _ellenbogen[1].Position = ((Hier("upperarm_l") + (_griff.Transform * _haende[_nr].Links.Origin)) / 2) + (brust * new Vector3(Mathf.Lerp(links, 0.6f, ab), Mathf.Lerp(-1, Lang ? -0.8f : 0.1f, ab), Mathf.Lerp(linksVorn, 0.3f, ab)));
    }

    /// <summary>
    /// Die Schultern gehen mit nach vorn, wie wenn man nach etwas greift: das Schluesselbein dreht sich ein Stueck in Richtung der Hand am Griff.
    /// Reicht der linke Arm dann noch nicht bis zum Vorderschaft, fasst er weiter hinten an.
    /// </summary>
    private void Nachreichen()
    {
        // an der Pistole drueckt der Rueckstoß zuerst die Schultern zurueck, dann erst knicken die Ellenbogen ein (sonst bis 10 Grad schon bei 7 mm Rueckstoß)
        var zurueck = Lang ? 0 : ImRueckstoss * SchulterGibtNach * Math.Clamp((Mathf.RadToDeg(_hoehe) + 60) / 30, 0, 1);
        Vorgehen(_schluesselbein[0], "upperarm_r", _handAmGriff.Origin, _haltung[_nr].SchulterRechts - zurueck);
        Vorgehen(_schluesselbein[1], "upperarm_l", _links.Position, _haltung[_nr].SchulterVor - zurueck);
        // reicht es noch nicht, fasst die Hand am Schaft ein Stueck weiter hinten an (Strecke Schulter bis Handgelenk = gestreckter Arm)
        var schulter = _griff.Transform.AffineInverse() * (_skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone("upperarm_l")).Origin);
        var ab = _links.Position - schulter;
        var quer = (_armLang * _armLang) - (ab.X * ab.X) - (ab.Y * ab.Y);
        LinksZurueck = quer > 0 ? Math.Max(0, ab.Z - MathF.Sqrt(quer)) : 0;
        if (LinksZurueck > 0)
        {
            _links.Position = new(_links.Position.X, _links.Position.Y, schulter.Z + MathF.Sqrt(quer));
        }
    }

    /// <summary>So viel (Bogenmaß je Meter Rueckstoß) weichen die Schultern an der Pistole zurueck; steil nach unten nicht, der linke Arm laege sonst im Oberkoerper.</summary>
    private const float SchulterGibtNach = 8;

    /// <summary>So weit (Meter) fasst die linke Hand deshalb weiter hinten an als ihr Griff; fuer die Probe.</summary>
    public float LinksZurueck { get; private set; }

    private void Vorgehen(int schluesselbein, string arm, Vector3 griff, float vor)
    {
        var hier = _skelett!.GetBoneGlobalPose(schluesselbein);
        var ziel = _skelettHier.AffineInverse() * (_griff.Transform * griff);
        var (von, nach) = ((_skelett!.GetBoneGlobalPose(_skelett.FindBone(arm)).Origin - hier.Origin).Normalized(), (ziel - hier.Origin).Normalized());
        var achse = von.Cross(nach);
        if (achse.Length() < 0.01f)
        {
            return;
        }
        // nur wenn der Arm so noch gestreckt waere (oder nicht reicht), geht die Schulter weiter mit, gerade so weit wie noetig
        var (ganz, schulter) = (von.AngleTo(nach), _skelett.GetBoneGlobalPose(_skelett.FindBone(arm)).Origin - hier.Origin);
        var (weit, bis) = (Math.Min(ganz, vor), Math.Min(ganz, _schulterWeit));
        for (var i = 0; i < 12 && weit < bis; i++)
        {
            var halb = (weit + bis) / 2;
            var weg = _skelettHier.Basis * (ziel - hier.Origin - (new Quaternion(achse.Normalized(), halb) * schulter));
            (weit, bis) = weg.Length() > (Lang ? _armGebeugt : ArmPistole) * _armLang ? (halb, bis) : (weit, halb);
        }
        var dreh = new Quaternion(achse.Normalized(), weit * _zielt);
        var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(schluesselbein)).Basis.GetRotationQuaternion();
        _skelett.SetBonePoseRotation(schluesselbein, (eltern.Inverse() * dreh * hier.Basis.GetRotationQuaternion()).Normalized());
    }

    /// <summary>
    /// So weit (Bogenmaß) geht eine Schulter hoechstens mit der Hand mit, wenn der Arm mit <see cref="Waffenhaltung.SchulterVor"/> nicht reicht: mit 0,55 allein lag der linke Arm
    /// der Frau steil nach oben gestreckt am Helm, und die Hand reichte nicht bis an den Schaft (ARK-139/140). Dem Mann mit seinen
    /// laengeren Armen genuegt weniger; bis 0,95 spannte sein Anzugstoff an Schulter und Brust Spitzen (P12-1154c).
    /// </summary>
    private readonly float _schulterWeit;

    /// <summary>Anteil der Armlaenge, ab dem die Schulter weiter mitgeht: bei der Frau bleibt der Ellenbogen gebeugt, sonst laege ihr Arm am Helm; beim Mann nur, was zum Greifen fehlt.</summary>
    private readonly float _armGebeugt;

    /// <summary>Dasselbe an der Pistole: beide Arme zeigen fast gestreckt nach vorn (ARK-150), die Schulter geht nur mit, wenn sie sonst ganz gestreckt waeren (rund 160 Grad am Ellenbogen).</summary>
    private const float ArmPistole = 0.99f;

    private static readonly (string Von, string Bis, float Dick)[] Koerper =
    [
        ("pelvis", "spine_03", 0.17f), ("spine_03", "neck_01", 0.17f), ("neck_01", "Head", 0.08f), ("clavicle_l", "upperarm_l", 0.08f), ("clavicle_r", "upperarm_r", 0.08f),
        ("upperarm_l", "lowerarm_l", 0.07f), ("upperarm_r", "lowerarm_r", 0.07f), ("lowerarm_l", "hand_l", 0.05f), ("lowerarm_r", "hand_r", 0.05f),
        ("thigh_l", "calf_l", 0.09f), ("thigh_r", "calf_r", 0.09f), ("calf_l", "foot_l", 0.07f), ("calf_r", "foot_r", 0.07f),
    ];

    /// <summary>Abstand eines Punktes von der Haut der gezeichneten Figur (Knochen mit ihrer Dicke, der Kopf als Kugel), negativ = darin; fuer die Probe.</summary>
    public float AbstandVomKoerper(Vector3 ort)
    {
        if (_skelett is null)
        {
            return 99;
        }
        Transform3D K(string name) => _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_skelett.FindBone(name));
        var kopf = K("Head");
        var nah = ort.DistanceTo(kopf.Origin + ((kopf.Origin - K("neck_01").Origin).Normalized() * 0.1f)) - 0.14f;
        foreach (var (von, bis, dick) in Koerper)
        {
            nah = Math.Min(nah, ort.DistanceTo(Geometry3D.GetClosestPointToSegment(ort, K(von).Origin, K(bis).Origin)) - dick);
        }
        return nah;
    }

    /// <summary>
    /// Haltung beim Rutschen: tief in den Knien, vorn das gebeugte Bein, das andere schleift hinterher, der Oberkoerper liegt nach vorn, die Waffe zeigt nach vorn.
    /// Die fertige Bewegung „Slide“ sitzt aufrecht auf dem Boden, das sah von der Seite nach Umgefallen aus. Bleibt unter den 0,9 m, mit denen die Regeln rechnen.
    /// Richtungen in der Figur: x = ihre linke Seite, y = oben, z = nach vorn.
    /// </summary>
    private static readonly (string Knochen, string Ende, Vector3 Richtung)[] Rutschhaltung =
    [
        ("spine_01", "spine_02", new(0, 0.6f, 0.8f)), ("spine_02", "spine_03", new(0, 0.52f, 0.85f)), ("spine_03", "neck_01", new(0, 0.5f, 0.87f)), ("neck_01", "Head", new(0, 0.72f, 0.7f)),
        ("thigh_l", "calf_l", new(0.12f, 0.22f, 0.97f)), ("calf_l", "foot_l", new(0, -0.95f, 0.3f)), ("foot_l", "ball_l", new(0.1f, -0.35f, 0.93f)),
        ("thigh_r", "calf_r", new(-0.12f, -0.6f, -0.8f)), ("calf_r", "foot_r", new(0, -0.06f, -1)), ("foot_r", "ball_r", new(0, -0.6f, -0.8f)),
        ("upperarm_r", "lowerarm_r", new(-0.65f, -0.65f, 0.4f)), ("lowerarm_r", "hand_r", new(-0.05f, -0.2f, 1)),
        ("upperarm_l", "lowerarm_l", new(0.68f, 0, -0.73f)), ("lowerarm_l", "hand_l", new(0.35f, 0.25f, -0.9f)),
    ];

    /// <summary>
    /// Mit einer langen Waffe zeigt der rechte Ellenbogen beim Rutschen nach außen: ihr Schaft reicht 30 cm hinter die Hand und lag sonst die ganze Zeit im Unterarm
    /// und im Oberarm (53 und 58 mm). So liegt er zwischen Arm und Koerper.
    /// </summary>
    private static readonly Dictionary<string, Vector3> RutschhaltungLang = new() { ["upperarm_r"] = new(-0.9f, -0.4f, 0.3f), ["lowerarm_r"] = new(0.75f, -0.15f, 0.65f) };

    /// <summary>
    /// Das Maschinengewehr traegt oben ein hohes Visier: es lag beim Rutschen dauernd 26 mm im Helm. Darum haelt die Hand es tiefer und kippt es um
    /// <see cref="Gekippt"/> Grad um seinen Lauf, das Visier vom Kopf weg (ARK-145).
    /// </summary>
    private static readonly Dictionary<string, Vector3> RutschhaltungGewehr = new() { ["upperarm_r"] = new(-0.9f, -0.6f, 0.15f), ["lowerarm_r"] = new(0.6f, -0.55f, 0.65f) };

    private const float Gekippt = -48;

    /// <summary>Nummer des Maschinengewehrs in <c>werte.json</c>.</summary>
    private const int Gewehr = 2;

    private const float RutschHuefte = 0.36f;

    /// <summary>So weit (Meter) geht die Waffe auf halbem Weg zwischen Tragen und Zielen nach außen.</summary>
    private const float AmKopfVorbei = 0.05f;

    /// <summary>
    /// Bei den langen Waffen geht sie stattdessen vor die Brust und nach vorn: ihr Schaft liegt sonst auf dem ganzen Weg im rechten Arm (bis 58 mm, Maschinengewehr
    /// und Schrotflinte beim Rutschen und Stampfen, ARK-148).
    /// </summary>
    private static readonly Vector3 AmArmVorbei = new(0.1f, 0, 0.1f), AmArmVorbeiGewehr = new(0.04f, -0.08f, 0.12f);

    /// <summary>
    /// So weit (Meter) und dorthin muss die Waffe, damit sie beim Tragen und beim Anlegen nicht im Kopf oder Helm steckt: beim Rutschen lag das Maschinengewehr
    /// dauernd 26 mm im Helm, beim Aufstehen jede Waffe kurz bis 25 mm (ARK-148). An der Schulter gilt die Haltung selbst, dort liegt der Kopf an der Waffe.
    /// </summary>
    private Vector3 AmKopfFrei(int waffe)
    {
        var kopf = (_skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone("Head"))).Orthonormalized();
        var mitte = kopf * KopfMitte;
        var ab = Vector3.Zero;
        // weicht sie nach einer Seite aus, kann eine andere Stelle von ihr an den Kopf kommen: dann noch einmal
        for (var i = 0; i < 4; i++)
        {
            var o = _griff.Transform.AffineInverse() * (mitte - ab);
            var weg = Umriss(waffe).MinBy(p => p.DistanceSquaredTo(o)) - o;
            var fehlt = (Anzug ? HelmWeit : _frau ? HaarWeit : KopfWeit) - weg.Length();
            if (fehlt <= 0.0005f)
            {
                break;
            }
            ab += _griff.Transform.Basis * weg.Normalized() * fehlt;
        }
        return ab;
    }

    /// <summary>Punkte auf der Waffe im Abstand von hoechstens zwei Zentimetern, vom Griff aus.</summary>
    private Vector3[] Umriss(int waffe)
    {
        while (_umrisse.Count < _waffen.Count)
        {
            var w = _waffen[_umrisse.Count];
            var hin = _griff.GlobalTransform.AffineInverse();
            var ecken = w.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().SelectMany(t => t.Mesh.GetFaces().Select(e => hin * t.GlobalTransform * e)).ToArray();
            var punkte = new Dictionary<Vector3I, Vector3>();
            for (var i = 0; i < ecken.Length; i += 3)
            {
                var (a, u, v) = (ecken[i], ecken[i + 1] - ecken[i], ecken[i + 2] - ecken[i]);
                var teile = (int)MathF.Ceiling(MathF.Max(u.Length(), MathF.Max(v.Length(), (u - v).Length())) / 0.02f);
                for (var j = 0; j <= teile; j++)
                {
                    for (var k = 0; k <= teile - j; k++)
                    {
                        var p = a + (((u * j) + (v * k)) / Math.Max(1, teile));
                        punkte.TryAdd((Vector3I)(p / 0.02f).Round(), p);
                    }
                }
            }
            _umrisse.Add([.. punkte.Values]);
        }
        return _umrisse[waffe];
    }

    private readonly List<Vector3[]> _umrisse = [];

    /// <summary>Mitte des Kopfs vom Kopfgelenk aus und wie weit (Meter) Helm und Haar von ihr reichen.</summary>
    private static readonly Vector3 KopfMitte = new(0, 0.09f, 0.012f);

    private const float HelmWeit = 0.208f, KopfWeit = 0.18f, HaarWeit = 0.19f;

    /// <summary>So weit (Meter) geht dabei der Zielpunkt des rechten Ellenbogens nach außen.</summary>
    private const float EllenbogenVorbei = 3;

    private void Rutschen(float wieviel)
    {
        var hier = _skelettHier.Basis.Orthonormalized().GetRotationQuaternion();
        Quaternion Jetzt(int k) => _skelett!.GetBoneGlobalPose(k).Basis.GetRotationQuaternion();
        void Drehen(int k, Quaternion q)
        {
            var eltern = Jetzt(_skelett!.GetBoneParent(k));
            _skelett.SetBonePoseRotation(k, (eltern.Inverse() * Quaternion.Identity.Slerp(q, wieviel) * Jetzt(k)).Normalized());
        }
        // Huefte tief und nach vorn geneigt
        var mitte = _skelettHier * _skelett!.GetBoneGlobalPose(_huefte).Origin;
        var tief = _skelettHier.AffineInverse() * new Vector3(mitte.X, Mathf.Lerp(mitte.Y, RutschHuefte, wieviel), mitte.Z);
        _skelett.SetBonePosePosition(_huefte, _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(_huefte)).AffineInverse() * tief);
        Drehen(_huefte, hier.Inverse() * new Quaternion(Vector3.Right, Mathf.DegToRad(40)) * hier);
        foreach (var (knochen, ende, richtung) in Rutschhaltung.Select(r => Lang && (_nr == Gewehr ? RutschhaltungGewehr : RutschhaltungLang).TryGetValue(r.Item1, out var lang) ? (r.Item1, r.Item2, lang) : r))
        {
            var (k, e) = (_skelett.FindBone(knochen), _skelett.FindBone(ende));
            var ist = (_skelett.GetBoneGlobalPose(e).Origin - _skelett.GetBoneGlobalPose(k).Origin).Normalized();
            Drehen(k, new Quaternion(ist, hier.Inverse() * richtung.Normalized()));
        }
        // Kopf hoch, der Blick geht nach vorn
        Drehen(_skelett.FindBone("Head"), hier.Inverse() * new Quaternion(Vector3.Right, Mathf.DegToRad(-8)) * hier);
        // die Hand haelt die Waffe waagerecht nach vorn
        var hand = _skelett.FindBone("hand_r");
        Drehen(hand, hier.Inverse() * _handAmGriff.Basis.GetRotationQuaternion() * Jetzt(hand).Inverse());
    }

    private (Vector3[] Ort, Vector3[] Normale, int[] Knochen, float[] Gewicht, Transform3D[] Bind, int[] BindKnochen, int Je)[]? _hautTeile;
    private List<(int Teil, int Ecke)> _unterarm = [], _rechterArm = [], _kopf = [], _helm = [], _schulter = [];
    /// <summary>Probe: Dreiecke des Rumpfs ohne und mit Schultern und Hals.</summary>
    private readonly List<(int Teil, int Ecke)> _rumpfDreiecke = [], _rumpfMitSchulter = [];

    /// <summary>Probe: Dreiecke des linken und des rechten Arms (Oberarm bis Finger, ein geschlossener Koerper) und zu welchem Teil jedes gehoert.</summary>
    private readonly (List<(int Teil, int Ecke)> Dreiecke, List<Handmessung.ArmTeil> Teile)[] _armKoerper = [([], []), ([], [])];

    /// <summary>Probe: die teure Messung setzt aus, bis das gesuchte Bild steht.</summary>
    public bool MessungRuht { get; set; }

    /// <summary>
    /// Probe: misst ab jetzt nach jedem fertigen Skelett (Godot meldet „skeleton_updated“ erst NACH den Haenden am Griff, vorher stuenden die Arme noch
    /// wie in der Bewegung) den Abstand <see cref="ArmAbstandZumKopf"/>; Ergebnis in <see cref="LetzterArmAbstand"/>.
    /// </summary>
    public void ArmMessungAn()
    {
        if (_skelett is not null)
        {
            _skelett.SkeletonUpdated += () =>
            {
                if (MessungRuht)
                {
                    return;
                }
                Gemessen = (_zielt, _hoehe);
                LetzterArmAbstand = ArmAbstandZumKopf();
                Vector3 Hier(string name) => _skelettHier * _skelett.GetBoneGlobalPose(_skelett.FindBone(name)).Origin;
                LetzteLage = (Hier("Head"), Hier("spine_03"), Hier("pelvis"));
                // liegt die Hand dort, wo der Griff sie haben will? (Probe ARK-131: Abstand Hand zum Ziel am Griff, im Raum)
                Vector3 Welt(string name) => (_skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_skelett.FindBone(name))).Origin;
                Handgelenk = (Verdreht("hand_l"), Verdreht("hand_r"));
                HandAmZiel = (Welt("hand_l").DistanceTo(_links.GlobalPosition), Welt("hand_r").DistanceTo(_rechts.GlobalPosition));
                var zuFigur = GlobalTransform.AffineInverse();
                ZielLinksHier = (zuFigur * _links.GlobalPosition, zuFigur * Welt("hand_l"), zuFigur * Welt("upperarm_l"), zuFigur * _rechts.GlobalPosition);
            };
        }
    }

    /// <summary>
    /// Probe: so weit (Grad) ist die Hand um die Laengsachse des Unterarms gegen die Grundhaltung (Arm haengt schraeg, Handflaeche nach unten) verdreht und so
    /// weit geknickt. Verdreht zaehlt von -270 bis 90; ein Mensch kommt links von etwa 20 (ganz einwaerts) bis -160 (ganz auswaerts), rechts gespiegelt.
    /// </summary>
    public ((float Dreh, float Knick) Links, (float Dreh, float Knick) Rechts) Handgelenk { get; private set; }

    private (float Dreh, float Knick) Verdreht(string hand)
    {
        var (k, links) = (_skelett!.FindBone(hand), hand.EndsWith("_l", StringComparison.Ordinal));
        var ruhe = _skelett.GetBoneRest(k).Basis.GetRotationQuaternion();
        var (arm, dort) = (_skelett.GetBoneGlobalPose(_skelett.GetBoneParent(k)).Basis.GetRotationQuaternion(), _skelett.GetBoneGlobalPose(k).Basis.GetRotationQuaternion());
        // der Unterarm hat die Hand schon ein Stueck mitgedreht: fuer den Menschen zaehlt beides zusammen
        var mit = _unterarme[links ? 1 : 0].Mitgedreht;
        arm *= new Quaternion(Vector3.Up, Mathf.DegToRad(mit) * (links ? -1 : 1));
        var q = ruhe.Inverse() * (arm.Inverse() * dort);
        return (Unterarm.Drehung(ruhe, arm, dort, links), Mathf.RadToDeg(2 * MathF.Acos(Math.Min(1, new Vector2(q.Y, q.W).Length()))));
    }

    private readonly List<(int Teil, int Ecke, string Knochen)> _handHaut = [];
    private readonly (List<(int Teil, int Ecke)> Links, List<(int Teil, int Ecke)> Rechts) _nurUnterarm = ([], []);
    private readonly Handmessung _handmessung = new();
    private readonly List<(int Teil, int Ecke)>[] _handDreiecke = [[], []];
    private Handform[] _handform = [];

    /// <summary>Probe ARK-151: Form der beiden Haende im zuletzt gemessenen Bild.</summary>
    public (Handform.Hand Links, Handform.Hand Rechts) Haendeform { get; private set; }

    /// <summary>Probe ARK-151: Laenge der Hand, Laenge und Hoehe der gezeigten Waffe (Meter).</summary>
    public (float Hand, float Lang, float Hoch) Groessen
    {
        get
        {
            var hier = _griff.GlobalTransform.AffineInverse();
            var kasten = _waffen[_nr].FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Select(m => hier * m.GlobalTransform * m.Mesh.GetAabb()).Aggregate((a, b) => a.Merge(b));
            return (Handform.Laenge(_skelett!) * _skelettHier.Basis.Scale.X, kasten.Size.Z, kasten.Size.Y);
        }
    }
    private int _handBild;

    /// <summary>So viele Bilder liegen zwischen zwei Handmessungen (Haut gegen alle Dreiecke der Waffe, das dauert).</summary>
    private const int HandJedes = 1;

    /// <summary>Probe ARK-139: wie die Haende die Waffe beim letzten Messen beruehrten.</summary>
    public Handmessung.Griff? LetzterGriff { get; private set; }

    /// <summary>Beim letzten Messen hielt nur die rechte Hand die Waffe (Rutschen, Stampfen, Haften und der Weg dahin und zurueck).</summary>
    public bool LetzterGriffFrei { get; private set; }

    /// <summary>Probe ARK-140: so weit (Meter) liegen das untere und das obere Rueckengelenk im Bild neben der <see cref="Zielhaltung"/>; 0 = der Drehpunkt sitzt an der Schulter.</summary>
    public float SchulterNebenRegel { get; private set; }

    private float RueckenNebenRegel()
    {
        if (_zielt < 0.999f)
        {
            return 0;
        }
        float Neben(string name, (float X, float Y) soll)
        {
            var o = _skelettHier * _skelett!.GetBoneGlobalPose(_skelett.FindBone(name)).Origin;
            return new Vector2((o.Z * MathF.Cos(ZurKamera)) + (o.X * MathF.Sin(ZurKamera)) - soll.X, o.Y - soll.Y).Length();
        }
        return Math.Max(Neben("spine_01", Zielt[_nr].Unten), Neben("spine_03", Zielt[_nr].Ruecken(_hoehe)));
    }

    /// <summary>Probe ARK-131: wo Kopf, Brust (<c>spine_03</c>) und Huefte beim letzten Messen lagen, im Raum der Figur (in dem auch die Waffe steht).</summary>
    public (Vector3 Kopf, Vector3 Brust, Vector3 Huefte) LetzteLage { get; private set; }

    /// <summary>Probe ARK-131: Abstand (Meter) linke und rechte Hand zu ihrem Ziel am Griff beim letzten Messen.</summary>
    public (float Links, float Rechts) HandAmZiel { get; private set; }

    /// <summary>Probe ARK-131: Ziel der linken Hand, linke Hand, linke Schulter und Ziel der rechten Hand im Raum der Figur.</summary>
    public (Vector3 Ziel, Vector3 Hand, Vector3 Schulter, Vector3 ZielRechts) ZielLinksHier { get; private set; }

    public float LetzterArmAbstand { get; private set; } = float.NaN;

    /// <summary>
    /// Probe ARK-119: kleinster Abstand (Meter) zwischen der Haut des linken Unterarms (mit Hand) und der Haut von Kopf und Hals, so wie Godot die
    /// Figur gerade zeichnet (Ecken mit ihren Knochen-Gewichten hier nachgerechnet). Zuordnung einer Ecke nach ihrem staerksten Knochen.
    /// </summary>
    public float ArmAbstandZumKopf()
    {
        if (_skelett is null)
        {
            return 99;
        }
        if (_hautTeile is null)
        {
            var teile = new List<(Vector3[], Vector3[], int[], float[], Transform3D[], int[], int)>();
            foreach (var m in _skelett.GetChildren().OfType<MeshInstance3D>().Where(m => m.Skin is not null))
            {
                var anzug = m.Name == "Raumanzug";
                var bind = Enumerable.Range(0, m.Skin.GetBindCount()).Select(i => m.Skin.GetBindPose(i)).ToArray();
                var bindKnochen = Enumerable.Range(0, m.Skin.GetBindCount()).Select(i => m.Skin.GetBindName(i) is { IsEmpty: false } n ? _skelett.FindBone(n) : m.Skin.GetBindBone(i)).ToArray();
                for (var f = 0; f < m.Mesh.GetSurfaceCount(); f++)
                {
                    var a = m.Mesh.SurfaceGetArrays(f);
                    var orte = a.Hole<Vector3[]>(Mesh.ArrayType.Vertex);
                    var normalen = a.Hole<Vector3[]>(Mesh.ArrayType.Normal);
                    var kn = a.Hole<int[]>(Mesh.ArrayType.Bones);
                    var ge = a.Hole<float[]>(Mesh.ArrayType.Weights);
                    if (orte.Length == 0 || kn.Length == 0)
                    {
                        continue;
                    }
                    var je = kn.Length / orte.Length;
                    var stamm = new bool[orte.Length];
                    var staerkster = new int[orte.Length];
                    var nr = teile.Count;
                    teile.Add((orte, normalen, kn, ge, bind, bindKnochen, je));
                    var (arm, hand, kopf, hals) = (_skelett.FindBone("lowerarm_l"), _skelett.FindBone("hand_l"), _skelett.FindBone("Head"), _skelett.FindBone("neck_01"));
                    var (armRechts, handRechts) = (_skelett.FindBone("lowerarm_r"), _skelett.FindBone("hand_r"));
                    var (oberarm, schluesselbein, brust) = (_skelett.FindBone("upperarm_r"), _skelett.FindBone("clavicle_r"), _skelett.FindBone("spine_03"));
                    for (var e = 0; e < orte.Length; e++)
                    {
                        var best = 0;
                        for (var j = 1; j < je; j++)
                        {
                            best = ge[(e * je) + j] > ge[(e * je) + best] ? j : best;
                        }
                        var k = staerkster[e] = bindKnochen[kn[(e * je) + best]];
                        stamm[e] = (!Anzug || anzug) && _skelett.GetBoneName(k) is "pelvis" or "spine_01" or "spine_02" or "spine_03";
                        if (Anzug && !anzug)
                        {
                            // Koerper unter dem Anzug: nicht zu sehen
                            continue;
                        }
                        if (anzug && (k == kopf || _skelett.GetBoneParent(k) == kopf))
                        {
                            _helm.Add((nr, e));
                        }
                        for (var o = k; o >= 0; o = _skelett.GetBoneParent(o))
                        {
                            if (o == hand || o == handRechts)
                            {
                                _handHaut.Add((nr, e, _skelett.GetBoneName(k)));
                                break;
                            }
                        }
                        if (k == arm || k == armRechts)
                        {
                            (k == arm ? _nurUnterarm.Links : _nurUnterarm.Rechts).Add((nr, e));
                        }
                        if (k == armRechts || k == handRechts || _skelett.GetBoneParent(k) == armRechts)
                        {
                            _rechterArm.Add((nr, e));
                        }
                        else if (k == arm || k == hand || _skelett.GetBoneParent(k) == arm)
                        {
                            _unterarm.Add((nr, e));
                        }
                        else if (k == kopf || k == hals || _skelett.GetBoneParent(k) == kopf)
                        {
                            _kopf.Add((nr, e));
                        }
                        else if (k == oberarm || k == schluesselbein || k == brust)
                        {
                            _schulter.Add((nr, e));
                        }
                    }
                    var folge = a.Hole<int[]>(Mesh.ArrayType.Index);
                    bool Unter(int knochen, int oben)
                    {
                        while (knochen >= 0 && knochen != oben)
                        {
                            knochen = _skelett.GetBoneParent(knochen);
                        }
                        return knochen >= 0;
                    }
                    for (var i = 0; i + 2 < folge.Length; i += 3)
                    {
                        for (var s = 0; s < 2 && Anzug == anzug; s++)
                        {
                            var (ab, unten) = s == 0 ? (_skelett.FindBone("upperarm_l"), arm) : (oberarm, armRechts);
                            if (Enumerable.Range(i, 3).All(x => Unter(staerkster[folge[x]], ab)))
                            {
                                _armKoerper[s].Dreiecke.AddRange([(nr, folge[i]), (nr, folge[i + 1]), (nr, folge[i + 2])]);
                                int Zahl(int knochen) => Enumerable.Range(i, 3).Count(x => staerkster[folge[x]] == knochen);
                                _armKoerper[s].Teile.Add(Zahl(unten) >= 2 ? Handmessung.ArmTeil.Unterarm : Zahl(ab) >= 2 ? Handmessung.ArmTeil.Oberarm : Handmessung.ArmTeil.Hand);
                            }
                        }
                        for (var s = 0; s < 2 && Anzug == anzug; s++)
                        {
                            if (Enumerable.Range(i, 3).All(x => Unter(staerkster[folge[x]], s == 0 ? hand : handRechts)))
                            {
                                _handDreiecke[s].AddRange([(nr, folge[i]), (nr, folge[i + 1]), (nr, folge[i + 2])]);
                            }
                        }
                        bool Mitte(int e) => _skelett.GetBoneName(staerkster[e]) is "spine_01" or "spine_02" or "spine_03" or "clavicle_l" or "clavicle_r" or "neck_01";
                        if (Anzug == anzug && Enumerable.Range(i, 3).Count(x => Mitte(folge[x])) >= 2)
                        {
                            _rumpfMitSchulter.AddRange([(nr, folge[i]), (nr, folge[i + 1]), (nr, folge[i + 2])]);
                        }
                        if (stamm[folge[i]] && stamm[folge[i + 1]] && stamm[folge[i + 2]])
                        {
                            _rumpfDreiecke.AddRange([(nr, folge[i]), (nr, folge[i + 1]), (nr, folge[i + 2])]);
                        }
                    }
                }
            }
            _hautTeile = [.. teile];
            _handform = [.. Enumerable.Range(0, 2).Select(s => new Handform(_skelett, s == 0 ? "l" : "r", [.. _handDreiecke[s].Select(e => teile[e.Teil].Item1[e.Ecke])]))];
        }
        var posen = Enumerable.Range(0, _skelett.GetBoneCount()).Select(_skelett.GetBoneGlobalPose).ToArray();
        (Vector3 Ort, Vector3 Normale) EckeMit((int Teil, int Ecke) p)
        {
            var (orte, normalen, kn, ge, bind, bindKnochen, je) = _hautTeile![p.Teil];
            var (v, n) = (Vector3.Zero, Vector3.Zero);
            for (var j = 0; j < je; j++)
            {
                var w = ge[(p.Ecke * je) + j];
                if (w > 0)
                {
                    var b = kn[(p.Ecke * je) + j];
                    var t = posen[bindKnochen[b]] * bind[b];
                    v += w * (t * orte[p.Ecke]);
                    n += w * (t.Basis * normalen[p.Ecke]);
                }
            }
            return (_skelett.GlobalTransform * v, (_skelett.GlobalTransform.Basis * n).Normalized());
        }
        Vector3 Ecke((int Teil, int Ecke) p) => EckeMit(p).Ort;
        SchulterNebenRegel = RueckenNebenRegel();
        var zumSkelett = _skelett.GlobalTransform.AffineInverse();
        Handform.Hand Form(int s, string hand) => _handform[s].Messen([.. _handDreiecke[s].Select(e => zumSkelett * Ecke(e))], Verdreht(hand).Dreh - _unterarme[1 - s].Mitgedreht);
        Haendeform = (Form(0, "hand_l"), Form(1, "hand_r"));
        if (_handBild++ % HandJedes == 0 && _waffen.FindIndex(n => n.Visible) is >= 0 and var waffe)
        {
            var amGriffHaut = _griff.GlobalTransform.AffineInverse();
            (LetzterGriff, LetzterGriffFrei) = (_handmessung.Messen(waffe, _griff, _waffen[waffe], [.. _handHaut.Select(p => (p.Knochen, amGriffHaut * Ecke((p.Teil, p.Ecke))))], [.. _handDreiecke[1].Select(e => amGriffHaut * Ecke(e))]), _zielt < 0.999f);
        }
        var arme = _unterarm.Select(Ecke).ToArray();
        var koepfe = _kopf.Select(Ecke).ToArray();
        float Nah(Vector3[] punkte)
        {
            var nah = float.MaxValue;
            foreach (var a in punkte)
            {
                foreach (var k in koepfe)
                {
                    nah = Math.Min(nah, a.DistanceSquaredTo(k));
                }
            }
            return punkte.Length == 0 || koepfe.Length == 0 ? 99 : MathF.Sqrt(nah);
        }
        RechterArmZumKopf = Nah([.. _rechterArm.Select(Ecke)]);
        (WaffeZumKopf, KolbenZurSchulter) = (99, 99);
        var zumGriff = _griff.GlobalTransform.AffineInverse();
        var schulter = _schulter.Select(e => zumGriff * Ecke(e)).ToArray();
        foreach (var teil in _waffen.Where(n => n.Visible).SelectMany(n => n.FindChildren("*", "MeshInstance3D", true, false)).OfType<MeshInstance3D>())
        {
            var (hin, kasten) = (teil.GlobalTransform.AffineInverse(), teil.GetAabb());
            foreach (var k in koepfe)
            {
                var o = hin * k;
                WaffeZumKopf = Math.Min(WaffeZumKopf, (o - o.Clamp(kasten.Position, kasten.End)).Length() * teil.GlobalTransform.Basis.Scale.X);
            }
            // der Kolben sind die hinteren sechs Zentimeter der Waffe
            var amGriff = zumGriff * teil.GlobalTransform * kasten;
            var ende = amGriff.Position + new Vector3(amGriff.Size.X, amGriff.Size.Y, 0.06f);
            foreach (var o in schulter)
            {
                KolbenZurSchulter = Math.Min(KolbenZurSchulter, (o - o.Clamp(amGriff.Position, ende)).Length());
            }
        }
        // der Kasten um die Waffe ist groesser als sie: liegt er am Kopf an, zaehlen ihre Dreiecke (Fund P12-1154c Frage 4)
        WaffeImKopf = 0;
        if (WaffeZumKopf < 0.03f && _waffen.FindIndex(n => n.Visible) is >= 0 and var offen)
        {
            (WaffeZumKopf, WaffeImKopf) = _handmessung.Kopf(offen, _griff, _waffen[offen], [.. koepfe.Select(k => zumGriff * k)]);
        }
        // Unterarm im Helm: liegt eine Ecke der Unterarm-Haut hinter der naechsten Helm-Ecke (gegen deren Normale)? Wie tief (positiv = darin)
        // Nur die Außenhaut zaehlt: an Rillen und an der Innenseite zeigt die Normale zur Mitte des Helms. Dort galt ein Arm als bis 29 mm tief im Helm, der
        // 28 mm außen daneben lag, und ein Arm wirklich im Helm galt an der Innenseite als frei (Fund beim Zielen knapp hinter die Senkrechte, ARK-148)
        var helm = _helm.Select(EckeMit).ToArray();
        var helmMitte = helm.Length == 0 ? Vector3.Zero : helm.Aggregate(Vector3.Zero, (summe, e) => summe + e.Item1) / helm.Length;
        helm = [.. helm.Where(e => (e.Item1 - helmMitte).Dot(e.Item2) > 0)];
        LetztesHelmEindringen = 0;
        foreach (var a in arme)
        {
            var (bestAb, tief) = (float.MaxValue, 0f);
            foreach (var (o, n) in helm)
            {
                var d = a.DistanceSquaredTo(o);
                if (d < bestAb)
                {
                    (bestAb, tief) = (d, -(a - o).Dot(n));
                }
            }
            // nur Ecken nahe der Helm-Haut zaehlen (das Vorzeichen der naechsten Ecke gilt nur dort; der Helm ist duenn)
            LetztesHelmEindringen = Math.Max(LetztesHelmEindringen, helm.Length == 0 || bestAb > 0.04f * 0.04f ? 0 : tief);
        }
        var rumpf = _rumpfDreiecke.Select(Ecke).ToArray();
        if (_waffen.FindIndex(n => n.Visible) is >= 0 and var gezeigt)
        {
            float Tief(List<(int Teil, int Ecke)> arm) => arm.Count == 0 ? 0 : _handmessung.Kopf(gezeigt, _griff, _waffen[gezeigt], [.. arm.Select(e => zumGriff * Ecke(e))]).Tief;
            // beide Richtungen: der Arm in der Waffe und die Waffe im Arm
            (float Unterarm, float Oberarm) WaffeDrin(int s) => _armKoerper[s].Teile.Count == 0 ? (0, 0) : _handmessung.WaffeImArm(gezeigt, _griff, _waffen[gezeigt], [.. _armKoerper[s].Dreiecke.Select(e => zumGriff * Ecke(e))], [.. _armKoerper[s].Teile]);
            var (links, rechts) = (WaffeDrin(0), WaffeDrin(1));
            UnterarmInWaffe = (Math.Max(Tief(_nurUnterarm.Links), links.Unterarm), Math.Max(Tief(_nurUnterarm.Rechts), rechts.Unterarm));
            WaffeImOberarm = (links.Oberarm, rechts.Oberarm);
            WaffeImRumpf = _werte[_nr].Stuetze is null || _hoehe * 180 / MathF.PI <= Handmessung.SchaftBis ? 0 : _handmessung.KolbenImKoerper(gezeigt, _griff, _waffen[gezeigt], [.. _rumpfMitSchulter.Select(e => zumGriff * Ecke(e))]);
            Vector3 Gelenk(string name) => (_skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_skelett.FindBone(name))).Origin;
            // „oben“ ist, wohin die Brust zeigt: beim Zurueck- und Vorlehnen lehnen sich die Arme mit
            var oben = GlobalBasis.Orthonormalized() * (Gelehnt(Zielt[_nr].Lehnen(_hoehe) - Zielt[_nr].Lehnen(0)) * Vector3.Up);
            float Steil(string seite) => Mathf.RadToDeg(MathF.Asin((Gelenk("lowerarm" + seite) - Gelenk("upperarm" + seite)).Normalized().Dot(oben)));
            OberarmSteil = (Steil("_l"), Steil("_r"));
            SchulterAmGriff = zumGriff * Gelenk("upperarm_r");
            var kolben = _handmessung.Ende(gezeigt, _griff, _waffen[gezeigt]);
            SchaftZurSchulter = SchulterAmGriff.DistanceTo(kolben);
            var auge = zumGriff * (_skelett.GlobalTransform * (_skelett.GetBoneGlobalPose(_skelett.FindBone("Head")).Orthonormalized() * (Anzug ? VisierUnten : _frau ? AugeFrau : AugeMann)));
            // an der Decke haengt sie kopfueber: "oben" ist dort, wo ihr Kopf ist
            var auf = _skelett.GlobalTransform.Basis.Y.Normalized();
            var gelenk = Gelenk("upperarm_r");
            var schulterOben = _schulter.Select(Ecke).Where(e => (e - gelenk).Slide(auf).Length() < 0.03f).DefaultIfEmpty(gelenk).Max(e => e.Dot(auf));
            var maße = _handmessung.Hoehen(gezeigt, _griff, _waffen[gezeigt]);
            var kopf = _skelett.FindBone("Head");
            var blick = zumGriff.Basis * (_skelett.GlobalTransform.Basis * (_skelett.GetBoneGlobalPose(kopf).Basis * _skelett.GetBoneGlobalRest(kopf).Basis.Inverse() * Vector3.Back));
            KopfGesenkt = Mathf.RadToDeg(MathF.Atan2(-blick.Y, new Vector2(blick.X, blick.Z).Length()));
            Augenlage = (auge.Y - maße.Visier, auge.Y - maße.Lauf, auge.X, (_griff.GlobalTransform * maße.Kolben).Dot(auf) - schulterOben, Gebeugt("_l"), Gebeugt("_r"));
            float Gebeugt(string seite) => Mathf.RadToDeg((Gelenk("upperarm" + seite) - Gelenk("lowerarm" + seite)).AngleTo(Gelenk("hand" + seite) - Gelenk("lowerarm" + seite)));
            KolbenAmGelenk = (kolben.X - SchulterAmGriff.X, ((SchulterAmGriff.Y - kolben.Y) * MathF.Cos(_hoehe)) + ((SchulterAmGriff.Z - kolben.Z) * MathF.Sin(_hoehe)));
        }
        ArmImRumpf = (Handmessung.Tief(rumpf, arme), Handmessung.Tief(rumpf, [.. _rechterArm.Select(Ecke)]));
        return Nah(arme);
    }

    /// <summary>So tief (Meter) steckt der linke und der rechte Unterarm samt Hand beim letzten Messen in Brust, Bauch oder Becken.</summary>
    public (float Links, float Rechts) ArmImRumpf { get; private set; }

    /// <summary>So tief (Meter) stecken linker und rechter Unterarm (ohne Hand) in der Waffe oder sie in ihnen; 0 = gar nicht.</summary>
    public (float Links, float Rechts) UnterarmInWaffe { get; private set; }

    /// <summary>So weit (Grad) steht der linke und der rechte Oberarm ueber der Waagrechten; negativ = der Ellenbogen liegt unter der Schulter (ARK-145).</summary>
    public (float Links, float Rechts) OberarmSteil { get; private set; }

    /// <summary>So weit (Meter) ist das hintere Ende der Waffe vom rechten Schultergelenk weg.</summary>
    public float SchaftZurSchulter { get; private set; }

    /// <summary>So weit (Meter) liegt die Mitte des Kolbens vom rechten Schultergelenk aus zur Brust hin (nach außen negativ) und senkrecht darunter.</summary>
    public (float Innen, float Tiefer) KolbenAmGelenk { get; private set; }

    /// <summary>Mitte zwischen den Augen vom Kopfgelenk aus und die Unterkante des Visiers am Helm (an den Netzen gemessen, Meter der Herstellerfigur).</summary>
    private static readonly Vector3 AugeMann = new(0, 0.101f, 0.09f), AugeFrau = new(0, 0.108f, 0.08f), VisierUnten = new(0, 0.04f, 0.167f);

    /// <summary>Probe ARK-150: so weit (Grad) blickt das Gesicht tiefer, als die Waffe zielt; 0 = der Kopf steht aufrecht hinter ihr.</summary>
    public float KopfGesenkt { get; private set; }

    /// <summary>
    /// Probe ARK-150 (Meter): so weit liegt das Auge (mit Helm die Unterkante des Visiers) ueber der Visierlinie und ueber der Oberkante des Laufs, so weit links neben
    /// der Waffe, so weit liegt die Oberkante des Kolbens ueber der Schulter; dazu die Beugung der Ellenbogen (Grad, 180 = gestreckt).
    /// </summary>
    public (float UeberVisier, float UeberLauf, float Neben, float KolbenUeberSchulter, float EllenbogenLinks, float EllenbogenRechts) Augenlage { get; private set; }

    /// <summary>Rechtes Schultergelenk im Raum des Griffs (z nach vorn am Lauf entlang, y nach oben).</summary>
    public Vector3 SchulterAmGriff { get; private set; }

    /// <summary>So tief (Meter) steckt der Schaft in Brust, Schulter oder Hals (nur, solange er an der Schulter liegt).</summary>
    public float WaffeImRumpf { get; private set; }

    /// <summary>So tief (Meter) steckt die Waffe im linken und im rechten Oberarm; 0 = gar nicht.</summary>
    public (float Links, float Rechts) WaffeImOberarm { get; private set; }

    /// <summary>Probe ARK-134: kleinster Abstand (Meter) des rechten Unterarms und des Kastens um die Waffe zu Kopf (oder Helm) und Hals beim letzten Messen.</summary>
    public float RechterArmZumKopf { get; private set; }

    /// <inheritdoc cref="RechterArmZumKopf"/>
    public float WaffeZumKopf { get; private set; }

    /// <summary>So tief (Meter) steckt die Waffe beim letzten Messen in Kopf, Helm oder Hals.</summary>
    public float WaffeImKopf { get; private set; }

    /// <summary>Probe ARK-134: Abstand (Meter) des Kolbens zur Haut (oder zum Anzug) von rechter Schulter und Brust beim letzten Messen; 0 = liegt an.</summary>
    public float KolbenZurSchulter { get; private set; }

    /// <summary>Probe: wie tief (Meter) die Haut des linken Unterarms beim letzten Messen im Helm oder Halsring lag; 0 = nicht.</summary>
    public float LetztesHelmEindringen { get; private set; }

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
