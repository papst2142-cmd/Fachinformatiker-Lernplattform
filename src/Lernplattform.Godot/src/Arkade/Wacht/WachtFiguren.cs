using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Der Held im Bild: die Figur der App mit Schwert rechts und Laterne links. Godots AnimationTree mischt Stehen, Gehen und Laufen in acht Richtungen, darueber
/// einmalige Bewegungen. Danach dreht diese Klasse Oberkoerper und Kopf zum Zeiger: die Beine laufen zum Ziel, der Blick bleibt beim Zeiger. Das rechnet
/// sie selbst statt mit LookAtModifier3D, weil der einen Knochen auf einen Punkt kippt (der Zeiger liegt am Boden, die Figur saehe auf ihre Fuesse) und
/// die Drehung hier auf fuenf Knochen verteilt nur um die Hochachse geht.
/// </summary>
public sealed partial class WachtHeld : Node3D
{
    private const float Groesse = 1.12f, Oberkoerper = 1.25f, Hals = 1.0f;

    private static readonly StringName Mischung = "parameters/lauf/blend_position", LaufTempo = "parameters/lauf_tempo/scale", LinkerArm = "parameters/arm/blend_amount", RechterArm = "parameters/arm_rechts/blend_amount",
        RechteHand = "parameters/hand/blend_amount", Gang = "parameters/gang/blend_amount", Anfang = "parameters/lauf_anfang/seek_request", DrehStart = "parameters/dreh_einmal/request", DrehTempo = "parameters/dreh_tempo/scale", ObenStart = "parameters/oben_einmal/request", ObenTempo = "parameters/oben_tempo/scale", GanzStart = "parameters/ganz_einmal/request", GanzTempo = "parameters/ganz_tempo/scale";

    private AnimationTree _baum = null!;
    private AnimationNodeOneShot _ganzEinmal = null!;
    private AnimationNodeAnimation _oben = null!, _ganz = null!, _dreh = null!;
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

    /// <summary>
    /// Trage-Griff der Schwerthand (Weisungen ARK-90 und ARK-94): so weit ist die Faust nach aussen gedreht (x) und nach vorn gekippt (y, Grad). Mit dem
    /// haengenden Arm aus <see cref="SchwertarmTragen"/> zeigt die Klinge neben dem Bein schraeg nach vorn unten. Schwingt der Arm nach vorn, gibt das
    /// Handgelenk um 17 Grad nach: mit einem festen Griff stand die Klinge dann fast waagerecht wie eine Lanze (21 statt mindestens 30 Grad, ARK-95).
    /// </summary>
    private static readonly Vector2 GriffSteht = new(60, 55), GriffVorn = new(10, 95), GriffHinten = new(10, 78);

    /// <summary>Griffe der Meldung AR-23 beim Gehen und Laufen, nur fuer die Gegenprobe <see cref="WieMeldung23"/>.</summary>
    private static readonly Vector2 AltGeht = new(80, 40), AltLaeuft = new(60, 30);

    /// <summary>
    /// Schwertarm beim Gehen und Laufen: Mitte des Schwungs zwischen vorderster (0) und hinterster (1) Haltung von Walk und wie weit er
    /// davon ausschlaegt, wie weit der Oberarm absteht (Grad), und bei welcher Spreizung der
    /// Schenkel (Grad) der Schwung voll ist, beim Gehen und beim Joggen.
    /// </summary>
    private const float Schwungmitte = 0.62f, Armschwung = 0.3f, ArmAb = 17, SpreizGehen = 48, SpreizJoggen = 100;

    /// <summary>So schnell loest eine ganze Bewegung (Schlag, Hieb, Rolle) das Laufen ab (Sekunden).</summary>
    private const float Einblenden = 0.05f;

    private const float Gehstelle = WachtGang.Gehstelle;

    /// <summary>In dieser Zeit (Sekunden) loest beim Losgehen der erste Schritt das Stehen ab, und beim Anhalten das Stehen den letzten.</summary>
    private const float Losgehen = 0.10f, Stehenbleiben = 0.18f;

    /// <summary>So weit (Bogenmass) dreht sich im Stehen nur der Oberkoerper zum Zeiger; darueber setzt er die Fuesse um.</summary>
    private const float NurOberkoerper = 50 * MathF.PI / 180;

    /// <summary>Wie weit das Gehen das Stehen abgeloest hat (0 bis 1), und wie weit davon die Mischung schon Gehen ist.</summary>
    private float _gang;

    private float GehAnteil => _gang * MathF.Min(1, _lauf.Length() / Gehstelle);

    // Umdrehen auf der Stelle: Anfang, ganzer Weg (Bogenmass), Anteil und Dauer
    private bool _dreht;
    private float _drehVon, _drehWeg, _drehTeil, _drehDauer;

    private WachtSchatten.Teil[] _schatten = [];

    /// <summary>Einfache Schattenkoerper des Helden und seines Schwerts in der jetzigen Haltung.</summary>
    public void Schatten(WachtSchatten s) => s.Dazu(_skelett, _schatten);

    public Node3D Laterne { get; private set; } = null!;

    /// <summary>Gegenprobe zur Blickmessung: die Figur bleibt nach vorn gerichtet, wie Nico es an der alten Fassung sah.</summary>
    public static bool OhneDrehung { get; set; }

    /// <summary>Gegenprobe zur Laufprobe (ARK-81 L3): Haltung und Drehung wie in Testprogramm 6.</summary>
    public static bool WieTestprogramm6 { get; set; }

    /// <summary>Gegenprobe zur Trage-Haltung (ARK-94): Arm und Griff wie in Meldung AR-23, die Klinge steht beim Laufen hoch und quer.</summary>
    public static bool WieMeldung23 { get; set; }

    /// <summary>Sollwert der Laufprobe (ARK-90): nur die unveraenderte Bewegung von Quaternius, kein Arm, keine Drehung, kein Griff von uns.</summary>
    public bool NurOriginal { get; set; }

    /// <summary>Nur zum Zeigen der reinen Bewegung: ohne Schwert und Laterne.</summary>
    public void OhneGepaeck() => (_schwert.Visible, Laterne.Visible) = (false, false);

    private Node3D _schwert = null!;
    private bool _rollt;
    private float _fuehrung, _quer;
    private int _handRechts, _becken;
    private int[] _fuesse = [], _ballen = [];
    private readonly float[] _gehoben = new float[2];
    private int[] _linkerArm = [], _rechtesBein = [];

    /// <summary>So viel Luft (Meter) haelt die Klinge beim Schlagen zur Mitte des linken Arms: der gepolsterte Oberarm ist am dicksten.</summary>
    private const float ArmLuft = 0.17f, BeinLuft = 0.14f;

    /// <summary>
    /// Handgelenk der Schwerthand: solange er nicht schlaegt, der Trage-Griff. In der Rolle zeigt die Klinge quer zur Seite: um diese Achse rollt er, so
    /// kommt sie weder an Kopf noch Beine. Schlaege und Hieb bleiben, wie die Bewegung sie fuehrt.
    /// </summary>
    private void KlingeFuehren(float zeit)
    {
        // ein Schlag blendet in 0,05 s ein, genauso schnell muss die Hand den Trage-Griff loslassen: sonst fuehrt der Schlag die Klinge noch im falschen
        // Griff, und direkt aus der Rolle heraus ging sie so ein Bild lang durch den Kopf (Fund der Spielprobe, ARK-90)
        var schlaegt = _ganzRest > 0 && !_rollt;
        _fuehrung = Mathf.MoveToward(_fuehrung, schlaegt ? 0 : 1, zeit * (schlaegt ? 1 / Einblenden : 10));
        // aus der Rolle heraus dreht die Klinge erst mit dem Aufrichten wieder nach vorn, sonst streift sie das noch gebeugte Knie
        _quer = _rollt && _ganzRest > 0 ? 1 : Mathf.MoveToward(_quer, 0, zeit * (schlaegt ? 1 / Einblenden : 5));
        if (WieTestprogramm6) { return; }
        if (_fuehrung < 1) { KlingeVorbei(_linkerArm, ArmLuft); }
        if (_fuehrung <= 0) { return; }
        // im Handknochen zeigt y zu den Fingern, z zum Daumen (dort sitzt die Klinge), x zum Handruecken
        var tempo = _lauf.Length();
        var g = GriffSteht.Lerp(WieMeldung23 ? AltGeht : GriffVorn.Lerp(GriffHinten, _hinten), WieMeldung23 ? MathF.Min(1, tempo / Gehstelle) : _geht);
        if (WieMeldung23 && tempo > Gehstelle) { g = AltGeht.Lerp(AltLaeuft, MathF.Min(1, (tempo - Gehstelle) / (1 - Gehstelle))); }
        var griff = new Quaternion(Vector3.Up, Mathf.DegToRad(g.X)) * new Quaternion(Vector3.Right, -Mathf.DegToRad(g.Y));
        _skelett.SetBonePoseRotation(_handRechts, (_skelett.GetBonePoseRotation(_handRechts) * Quaternion.Identity.Slerp(griff, _fuehrung)).Normalized());
        if (_quer <= 0) { return; }
        var hand = _skelett.GetBoneGlobalPose(_handRechts);
        var jetzt = (hand.Basis * _schwert.Transform.Basis.Y).Normalized();
        // rechts am Koerper: im Skelett -x (es schaut nach +z)
        var becken = _skelett.GetBoneGlobalPose(_becken).Basis * _skelett.GetBoneGlobalRest(_becken).Basis.Inverse();
        var dreh = Quaternion.Identity.Slerp(new Quaternion(jetzt, (becken * new Vector3(-1, 0.3f, 0)).Normalized()), _quer);
        var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(_handRechts)).Basis.GetRotationQuaternion();
        _skelett.SetBonePoseRotation(_handRechts, (eltern.Inverse() * dreh * hand.Basis.GetRotationQuaternion()).Normalized());
        KlingeVorbei(_rechtesBein, BeinLuft);
    }

    /// <summary>
    /// Der Laternenarm traegt: er haelt die Haltung von Idle_Lantern zur Huefte, nicht zur Brust. Die Brust dreht beim Joggen bis 55 Grad hin und her, sonst
    /// floege die Laterne mit. Die Schulter bleibt an der Brust, gedreht wird erst der Oberarm.
    /// </summary>
    private void LaternenarmHalten()
    {
        var anteil = _arm * _gang * MathF.Min(1, _lauf.Length());
        if (anteil <= 0) { return; }
        var arm = _linkerArm[0];
        var hier = _skelett.GetBonePoseRotation(arm);
        var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(arm)).Basis.GetRotationQuaternion();
        // etwas abgespreizt, damit die Laterne neben dem gehobenen Schenkel haengt; den Blick zur Seite macht der Arm nur zum Teil mit, sonst kaeme sie hinter ihn
        var ruhig = eltern.Inverse() * new Quaternion(Vector3.Up, (_verdreht * 0.4f) + 0.3f) * new Quaternion(Vector3.Back, 0.3f) * _laternenschulter * hier;
        _skelett.SetBonePoseRotation(arm, hier.Slerp(ruhig.Normalized(), anteil).Normalized());
    }

    /// <summary>
    /// Der Schwertarm traegt: beim Joggen ist der Ellbogen in der Bewegung um 80 bis 95 Grad gebeugt, darum stand die Klinge vor der Brust hoch (ARK-94).
    /// Quaternius hat keine Bewegung zum Gehen oder Laufen mit Waffe. Darum haengt der Arm wie in seiner Bewegung Walk und schwingt zwischen deren vorderster
    /// und hinterster Haltung, gegengleich zu den Beinen, wie sie gerade stehen. Wie der Laternenarm richtet er sich nach der Huefte.
    /// </summary>
    private void SchwertarmTragen()
    {
        var anteil = MathF.Min(_arm, _fuehrung) * _geht;
        if (anteil <= 0) { return; }
        // die Schenkel nach der Huefte gemessen: laeuft er schraeg, dreht die Bewegung sie um 45 Grad, die Brust bleibt vorn
        var becken = _skelett.GetBoneGlobalPose(_becken).Basis * _skelett.GetBoneGlobalRest(_becken).Basis.Inverse() * Vector3.Back;
        float Vor(int oben, int unten) => _skelett.GetBoneGlobalPose(unten).Origin - _skelett.GetBoneGlobalPose(oben).Origin is var r ? MathF.Atan2(r.Dot(becken), -r.Y) : 0;
        var spreiz = Mathf.RadToDeg(Vor(_linkesBein[0], _linkesBein[1]) - Vor(_rechtesBein[0], _rechtesBein[1]));
        var voll = Mathf.Lerp(SpreizGehen, SpreizJoggen, Math.Clamp((_lauf.Length() - Gehstelle) / (1 - Gehstelle), 0, 1));
        var hinten = _hinten = Schwungmitte - (Armschwung * Math.Clamp(spreiz / voll, -1, 1));
        for (var i = 0; i < 3; i++)
        {
            var ziel = _armVorn[i].Slerp(_armHinten[i], hinten);
            if (i == 0)
            {
                var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(_rechterArm[0])).Basis.GetRotationQuaternion();
                ziel = eltern.Inverse() * new Quaternion(Vector3.Up, _verdreht * 0.25f) * new Quaternion(Vector3.Back, -Mathf.DegToRad(ArmAb)) * ziel;
            }
            _skelett.SetBonePoseRotation(_rechterArm[i], _skelett.GetBonePoseRotation(_rechterArm[i]).Slerp(ziel.Normalized(), anteil).Normalized());
        }
    }

    /// <summary>Wie weit der Schwertarm gerade hinten ist: 0 = vorderste, 1 = hinterste Haltung von Walk.</summary>
    private float _hinten = Schwungmitte;

    /// <summary>
    /// Traegt er wie im Gehen (1) oder wie im Stehen (0)? Beim ploetzlichen Umdrehen geht die Mischung der Laufrichtungen kurz durch null; ohne den Nachlauf
    /// <see cref="Anhalten"/> schwang die Klinge dabei jedes Mal zur Seite in die Haltung des Stehens und zurueck (90 statt hoechstens 88 cm, ARK-94).
    /// </summary>
    private float _geht;

    /// <summary>So lange braucht er beim Anhalten, bis er das Schwert wieder wie im Stehen haelt (Sekunden).</summary>
    private const float Anhalten = 0.3f;

    private int[] _rechterArm = [], _linkesBein = [];

    /// <summary>Oberarm (im Raum des Skeletts), Unterarm und Hand (am Gelenk) aus Walk, wo der rechte Arm am weitesten vorn und hinten ist.</summary>
    private Quaternion[] _armVorn = [], _armHinten = [];

    private Quaternion[] ArmAus(string bewegung, float anteil)
    {
        var a = _bewegungen.Bewegung(bewegung);
        var zeit = a.Length * anteil;
        return [(Schulter(bewegung, _rechterArm[0], zeit) * Drehung(a, _rechterArm[0], zeit)).Normalized(), Drehung(a, _rechterArm[1], zeit), Drehung(a, _rechterArm[2], zeit)];
    }

    /// <summary>Drehung der linken Schulter im Raum des Skeletts, wenn er mit der Laterne steht (Idle_Lantern).</summary>
    private Quaternion _laternenschulter;

    // die Spuren der Datei sind auf wenige Bit gerundet: was Godot daraus liefert, hat nicht genau die Laenge 1, und damit rechnet es selbst nicht weiter
    private Quaternion Drehung(Animation a, int knochen, double zeit) => (
        a.FindTrack(RpgBewegungen.SkelettName + ":" + _skelett.GetBoneName(knochen), Animation.TrackType.Rotation3D) is >= 0 and var spur ? a.RotationTrackInterpolate(spur, zeit) : _skelett.GetBoneRest(knochen).Basis.GetRotationQuaternion()).Normalized();

    /// <summary>Drehung alles dessen, woran <paramref name="arm"/> haengt, im Raum des Skeletts.</summary>
    private Quaternion Schulter(string bewegung, int arm, double zeit)
    {
        var a = _bewegungen.Bewegung(bewegung);
        var ganz = Quaternion.Identity;
        for (var k = _skelett.GetBoneParent(arm); k >= 0; k = _skelett.GetBoneParent(k)) { ganz = Drehung(a, k, zeit) * ganz; }
        return ganz.Normalized();
    }

    /// <summary>
    /// Der Rueckhandschlag endet neben dem linken Arm. Mit dem laengeren Schwert des Helden ging die Klinge beim Mann drei Bilder lang durch den Unterarm
    /// (ARK-81 L3): kommt sie dem Glied naeher als <paramref name="luft"/>, weicht das Handgelenk um genau das
    /// fehlende Stueck aus. Beim Aufstehen aus der Rolle ebenso am rechten Bein, das noch gebeugt zur Seite steht.
    /// </summary>
    private void KlingeVorbei(int[] glied, float luft)
    {
        var hand = _skelett.GetBoneGlobalPose(_handRechts);
        var (von, bis) = Klinge()[0];
        var richtung = (bis - von).Normalized();
        for (var i = 0; i + 1 < glied.Length; i++)
        {
            var paar = Geometry3D.GetClosestPointsBetweenSegments(_skelett.GetBoneGlobalPose(glied[i]).Origin, _skelett.GetBoneGlobalPose(glied[i + 1]).Origin, von, bis);
            var weg = paar[1] - paar[0];
            var hebel = (paar[1] - hand.Origin).Length();
            if (weg.Length() is var ab && (ab >= luft || ab < 1e-4f || hebel < 0.1f)) { continue; }
            var achse = richtung.Cross(weg / ab);
            if (achse.Length() < 0.1f) { continue; }
            var dreh = new Quaternion(achse.Normalized(), MathF.Min(0.6f, (luft - ab) / hebel));
            var eltern = _skelett.GetBoneGlobalPose(_skelett.GetBoneParent(_handRechts)).Basis.GetRotationQuaternion();
            _skelett.SetBonePoseRotation(_handRechts, (eltern.Inverse() * dreh * hand.Basis.GetRotationQuaternion()).Normalized());
            return;
        }
    }

    /// <summary>
    /// Die Klinge als drei Geraden (Mitte und beide Schneiden, vom Heft bis zur Spitze) im Raum des Skeletts. Heft und Handhoehe
    /// zaehlen nicht, sie stecken in der Faust.
    /// </summary>
    public (Vector3 Von, Vector3 Bis)[] Klinge()
    {
        var netz = (MeshInstance3D)_schwert;
        var k = netz.GetAabb();
        var lage = _skelett.GetBoneGlobalPose(_skelett.FindBone("hand_r")) * _schwert.Transform;
        // im Netz liegt die Klinge laengs +y; die unteren 22 Prozent sind Griff und Parierstange
        Vector3 P(float x, float y) => lage * new Vector3(k.Position.X + (k.Size.X * x), k.Position.Y + (k.Size.Y * y), k.Position.Z + (k.Size.Z / 2));
        return [(P(0.5f, 0.24f), P(0.5f, 1f)), (P(0.42f, 0.24f), P(0.42f, 0.95f)), (P(0.58f, 0.24f), P(0.58f, 0.95f))];
    }

    /// <summary>
    /// Nur zum Messen (ARK-94), in Metern: wie hoch die Klinge ueber der Schulter des Schwertarms liegt (minus = darunter), wie weit sie seitlich ueber diese
    /// Schulter hinausragt, wie hoch die Spitze ueber dem Boden ist, und die Laenge der Klinge.
    /// </summary>
    public (float UeberSchulter, float Seitlich, float Boden, float Laenge, float Hinab) Klingenlage()
    {
        var (von, bis) = Klinge()[0];
        var schulter = _skelett.GetBoneGlobalPose(_rechterArm[0]).Origin;
        // rechts am Koerper ist im Skelett -x
        return ((MathF.Max(von.Y, bis.Y) - schulter.Y) * Scale.X, (schulter.X - MathF.Min(von.X, bis.X)) * Scale.X, MathF.Min(von.Y, bis.Y) * Scale.X, von.DistanceTo(bis) * Scale.X, Mathf.RadToDeg(MathF.Asin((von.Y - bis.Y) / von.DistanceTo(bis))));
    }

    /// <summary>
    /// Nur zum Messen: wie weit Kopf, Brust und Huefte neben der Stelle des Helden liegen (Meter, quer zu seiner Laufrichtung nach +y der Halle) und
    /// wohin sie drehen (Grad).
    /// </summary>
    public (float Kopf, float Brust, float Huefte, float KopfDreh, float BrustDreh, float HuefteDreh) Seitlich()
    {
        float X(int k) => (_skelett.GlobalTransform * _skelett.GetBoneGlobalPose(k).Origin).X - GlobalPosition.X;
        return (X(_kopf), X(_brust), X(_skelett.FindBone("pelvis")), Mathf.RadToDeg(Richtung(_kopf, _kopfVorn)), Mathf.RadToDeg(Richtung(_brust, _brustVorn)), Mathf.RadToDeg(GlobalRotation.Y));
    }

    /// <summary>Nur zum Messen: Kopf und Brust quer zu einer Richtung am Boden, gemessen neben der Stelle des Helden (Meter).</summary>
    public (float Kopf, float Brust) Seitlich(Vector3 quer)
    {
        float X(int k) => ((_skelett.GlobalTransform * _skelett.GetBoneGlobalPose(k).Origin) - GlobalPosition).Dot(quer.Normalized());
        return (X(_kopf), X(_brust));
    }

    /// <summary>Nur zum Messen: wird nach jedem gezeichneten Bild mit Blick, Ort und Zeit dieses Bildes gerufen.</summary>
    public Action<System.Numerics.Vector2, Vector3, float>? Gezeigt { get; set; }

    public static WachtHeld Bauen(Node3D figur, RpgBewegungen bewegungen, Mesh schwert, Mesh laterne, Shader stein, Shader kleidung)
    {
        var h = new WachtHeld { _bewegungen = bewegungen, Name = "Held", Scale = Vector3.One * Groesse };
        h.AddChild(figur);
        RpgHalten.Alles(figur);
        var sk = h._skelett = figur.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        sk.Name = RpgBewegungen.SkelettName;
        var netze = figur.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(n => n.Visible && n.Skin is not null && n.GetParent() == sk).ToList();
        foreach (var (n, _) in RpgStoffe.Zusammenlegen(netze, kleidung)) { sk.AddChild(n); n.CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)); }
        foreach (var n in netze) { sk.RemoveChild(n); n.QueueFree(); }
        // Schwert (Quaternius, im Original 5,5 m lang): Klinge zur Daumenseite, Schneide in Schlagrichtung
        var hand = new BoneAttachment3D { BoneName = "hand_r" };
        sk.AddChild(hand);
        hand.AddChild(h._schwert = new MeshInstance3D { Mesh = schwert, MaterialOverride = RpgHalten.Fest(new ShaderMaterial { Shader = stein }), Transform = new Transform3D(new Basis(Vector3.Up, Vector3.Back, Vector3.Right).Scaled(Vector3.One * 0.19f), new Vector3(-0.03f, 0.095f, 0.03f)) });
        h._faust = new RpgFaust(sk);
        h._laternenlage = new RpgLaternenlage(sk);
        h.AddChild(h.Laterne = new Node3D());
        h.Laterne.AddChild(new MeshInstance3D { Mesh = laterne, MaterialOverride = RpgHalten.Fest(new ShaderMaterial { Shader = stein }), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        h._ruecken = [.. new[] { "spine_01", "spine_02", "spine_03" }.Select(n => sk.FindBone(n))];
        h._nacken = [.. new[] { "neck_01", "Head" }.Select(n => sk.FindBone(n))];
        h._linkerArm = [.. new[] { "upperarm_l", "lowerarm_l", "hand_l" }.Select(n => sk.FindBone(n))];
        h._rechtesBein = [.. new[] { "thigh_r", "calf_r", "foot_r" }.Select(n => sk.FindBone(n))];
        h._linkesBein = [.. new[] { "thigh_l", "calf_l" }.Select(n => sk.FindBone(n))];
        h._rechterArm = [.. new[] { "upperarm_r", "lowerarm_r", "hand_r" }.Select(n => sk.FindBone(n))];
        h._fuesse = [.. new[] { "foot_l", "foot_r" }.Select(n => sk.FindBone(n))];
        h._ballen = [.. new[] { "ball_l", "ball_r" }.Select(n => sk.FindBone(n))];
        (h._handRechts, h._becken) = (sk.FindBone("hand_r"), sk.FindBone("pelvis"));
        (h._kopf, h._brust) = (sk.FindBone("Head"), sk.FindBone("spine_03"));
        h._kopfVorn = sk.GetBoneGlobalRest(h._kopf).Basis.Inverse() * Vector3.Back;
        h._brustVorn = sk.GetBoneGlobalRest(h._brust).Basis.Inverse() * Vector3.Back;
        h.BaumBauen();
        h._laternenschulter = h.Schulter("Idle_Lantern", h._linkerArm[0], 0);
        (h._armVorn, h._armHinten) = (h.ArmAus("Walk", 0), h.ArmAus("Walk", 0.58f));
        h._schatten = [.. WachtSchatten.Vermessen(sk, sk.GetChildren().OfType<MeshInstance3D>().Where(n => n.Skin is not null && !n.IsQueuedForDeletion()).SelectMany(n => WachtBossGestalt.Koerper.Lesen(n, sk) is var k ? k.Ruhe.Select((o, i) => (k.Haupt(i), o)) : [])),
            new WachtSchatten.Teil(h._handRechts, h._schwert.Transform * WachtSchatten.Kasten(schwert.GetAabb()))];
        foreach (var n in h.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { n.Layers = WachtBild.FigurenEbene | WachtBild.HeldEbene | 1u; n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        // getroffen: rotes Licht nur auf den Helden, ein Farbueberzug wuerde ihn ein zweites Mal zeichnen
        h._blitz = new DirectionalLight3D { LightColor = new Color(1f, 0.16f, 0.10f), LightCullMask = WachtBild.HeldEbene, TopLevel = true, RotationDegrees = new Vector3(-50, 40, 0), Visible = false };
        h.AddChild(h._blitz);
        return h;
    }

    private void BaumBauen()
    {
        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + _bewegungen.Da(name) };
        // alle Bewegungen unveraendert aus der Bibliothek von Quaternius (ARK-90): Gehen und Joggen in acht Richtungen (WachtGang), Godot haelt sie im Takt
        var lauf = new AnimationNodeBlendSpace2D { MinSpace = new Vector2(-1.2f, -1.2f), MaxSpace = new Vector2(1.2f, 1.2f), AutoTriangles = true, SyncMode = AnimationNodeBlendSpace2D.SyncModeEnum.CyclicMutable };
        lauf.AddBlendPoint(A("Idle_Lantern"), Vector2.Zero, -1, "steht");
        foreach (var (ring, weit) in new[] { (WachtGang.Gehen, Gehstelle), (WachtGang.Joggen, 1f) })
        {
            foreach (var g in ring) { lauf.AddBlendPoint(A(g.Name), WachtGang.Stelle(Mathf.DegToRad(g.Grad), weit) is var s ? new Vector2(s.X, s.Y) : default, -1, g.Name); }
        }
        (_oben, _ganz, _dreh) = (A("Hit_Chest"), A("Sword_Regular_A"), A("Turn90_L"));
        var arm = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "upperarm_l"));
        var armRechts = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "clavicle_r"));
        var hand = Gefiltert(new AnimationNodeBlend2(), n => Unter(n, "hand_r") && n != "hand_r");
        // getroffen: der Schwertarm bleibt in seiner Haltung (die Bewegung risse die Klinge durch den Kopf, ARK-81 L3)
        var oben = Gefiltert(new AnimationNodeOneShot { FadeInTime = 0.05f, FadeOutTime = 0.15f }, n => Unter(n, "spine_02") && (WieTestprogramm6 || !Unter(n, "clavicle_r")));
        var ganz = _ganzEinmal = new AnimationNodeOneShot { FadeInTime = Einblenden, FadeOutTime = 0.2f };
        var b = new AnimationNodeBlendTree();
        foreach (var (name, knoten) in new (string, AnimationNode)[]
        {
            ("lauf", lauf), ("lauf_anfang", new AnimationNodeTimeSeek()), ("lauf_tempo", new AnimationNodeTimeScale()), ("steht", A("Idle_Lantern")), ("dreh", _dreh), ("dreh_tempo", new AnimationNodeTimeScale()),
            ("dreh_einmal", new AnimationNodeOneShot { FadeInTime = 0.06f, FadeOutTime = 0.12f }), ("gang", new AnimationNodeBlend2()), ("fackel", A("Idle_Lantern")), ("arm", arm), ("haengt", A("Idle")), ("arm_rechts", armRechts), ("griff", A("Sword_Idle")), ("hand", hand),
            ("oben", _oben), ("oben_tempo", new AnimationNodeTimeScale()), ("oben_einmal", oben), ("ganz", _ganz), ("ganz_tempo", new AnimationNodeTimeScale()), ("ganz_einmal", ganz),
        }) { b.AddNode(name, knoten); }
        foreach (var (nach, eingang, von) in new[]
        {
            ("lauf_anfang", 0, "lauf"), ("lauf_tempo", 0, "lauf_anfang"), ("dreh_tempo", 0, "dreh"), ("dreh_einmal", 0, "steht"), ("dreh_einmal", 1, "dreh_tempo"), ("gang", 0, "dreh_einmal"), ("gang", 1, "lauf_tempo"), ("arm", 0, "gang"), ("arm", 1, "fackel"), ("oben_tempo", 0, "oben"), ("arm_rechts", 0, "arm"), ("arm_rechts", 1, "haengt"), ("oben_einmal", 0, "arm_rechts"), ("oben_einmal", 1, "oben_tempo"),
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
        _rollt = false;
    }

    public void Schlag(int nummer) => Ganz(nummer % 2 == 1 ? "Sword_Regular_A" : "Sword_Regular_B", 0.44f, 0.40f);

    public void Hieb(float dauer) => Ganz("Sword_Attack", dauer * 1.7f, dauer);

    public void Rolle(float dauer)
    {
        Ganz("Roll", dauer * 1.75f, dauer * 1.2f);
        _rollt = true;
    }

    public void Fallen()
    {
        _ganzEinmal.FadeOutTime = 0;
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

    /// <summary>In diesem Bild setzte ein Fuss auf (fuer den Klang des Schritts, ARK-81 L6): an der gezeichneten Figur abgelesen, nicht an einer Uhr.</summary>
    public bool Auftritt { get; private set; }

    /// <summary>Hoehe der beiden Fussknochen ueber ihrer Ruhelage (Meter), auch zum Messen.</summary>
    public float Fusshoehe(int fuss) => _skelett.GetBoneGlobalPose(_fuesse[fuss]).Origin.Y - _skelett.GetBoneGlobalRest(_fuesse[fuss]).Origin.Y;

    /// <summary>
    /// So hoch steht die Sohle ueber dem Boden (Meter): Ferse oder Ballen, was tiefer ist. Beim Abrollen hebt sich die Ferse, der Ballen steht noch. Gemessen
    /// gegen seine Haltung im Stehen, nicht gegen die Ruhelage des Skeletts: in der haengen die Fuesse fuenf Zentimeter hoeher, und jeder Schritt, der den
    /// Fuss weniger als 15 cm hob, blieb darum bis Testprogramm 8 stumm.
    /// </summary>
    public float Sohle(int fuss) => (MathF.Min(Hoehe(_fuesse[fuss]) - Stand[fuss, 0], Hoehe(_ballen[fuss]) - Stand[fuss, 1]) * Groesse) + _hebt;

    private float _hebt;

    private float Hoehe(int knochen) => _skelett.GetBoneGlobalPose(knochen).Origin.Y;

    private float[,]? _stehtSo;

    /// <summary>Hoehe von Ferse und Ballen, wenn er steht; einmal am ersten Bild abgelesen, bevor sich etwas bewegt.</summary>
    private float[,] Stand
    {
        get
        {
            if (_stehtSo is null)
            {
                _baum.Advance(0);
                _stehtSo = new float[2, 2];
                for (var i = 0; i < 2; i++) { (_stehtSo[i, 0], _stehtSo[i, 1]) = (Hoehe(_fuesse[i]), Hoehe(_ballen[i])); }
            }
            return _stehtSo;
        }
    }

    /// <summary>Nur zum Messen: wo der Ballen in der Welt steht.</summary>
    public Vector3 Fussort(int fuss) => _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_ballen[fuss]).Origin;

    private float _runde = -1;

    /// <summary>
    /// Wann ein Schritt klingt. Im Gehen steht es in der Bewegung selbst: jede Schleife aus <c>gangarten.glb</c> setzt den linken Fuss an ihrem Anfang auf und
    /// den rechten in ihrer Mitte, und Godot haelt alle im Takt. Eine Hoehe als Schwelle ging nie fuer alle acht Richtungen: seitwaerts hebt sich der Fuss
    /// sechs Zentimeter, vorwaerts achtunddreissig. Bleibt er stehen oder dreht sich um, klingt jeder Fuss, der noch oben war, wenn er den Boden beruehrt.
    /// </summary>
    private void Auftreten(bool geht, bool bewegt)
    {
        Auftritt = false;
        var runde = geht ? Runde() : -1;
        if (runde >= 0 && _runde >= 0) { Auftritt = bewegt && (runde < _runde || (_runde < 0.5f && runde >= 0.5f)); }
        _runde = runde;
        for (var i = 0; i < 2; i++)
        {
            if (geht) { _gehoben[i] = 0; continue; }
            var hoch = Sohle(i);
            if (hoch > 0.018f) { _gehoben[i] = MathF.Max(_gehoben[i], hoch); }
            else if (_gehoben[i] > 0 && hoch < 0.01f) { _gehoben[i] = 0; Auftritt |= bewegt; }
        }
    }

    /// <summary>Wo die Schleife steht (0 bis 1), an der Bewegung abgelesen, die in der Mischung am naechsten liegt.</summary>
    private float Runde()
    {
        var naechste = WachtGang.Naechste(new System.Numerics.Vector2(_lauf.X, _lauf.Y));
        var (stelle, laenge) = ((float)_baum.Get($"parameters/lauf/{naechste}/current_position"), (float)_baum.Get($"parameters/lauf/{naechste}/current_length"));
        return laenge > 0 ? Mathf.PosMod(stelle, laenge) / laenge : -1;
    }

    private static float Winkel(Vector2 r) => MathF.Atan2(r.X, r.Y);

    private static float Kurz(float w) => MathF.IEEERemainder(w, MathF.Tau);

    /// <summary>
    /// Im Stehen folgt erst der Oberkoerper dem Zeiger. Zeigt er weiter zur Seite, setzt der Held die Fuesse um, mit der Bewegung von Quaternius dafuer: sie
    /// dreht sich gleichmaessig, genauso dreht hier die Figur, dann stehen die Fuesse fest. Dreht der Zeiger derweil weiter, waechst der Weg mit.
    /// </summary>
    private void Umdrehen(float blick, float zeit)
    {
        if (!_dreht)
        {
            var weg = Kurz(blick - _huefte);
            if (MathF.Abs(weg) <= NurOberkoerper) { return; }
            var (name, winkel, dreht) = WachtGang.Drehung(Mathf.RadToDeg(weg));
            (_dreht, _drehVon, _drehWeg, _drehTeil) = (true, _huefte, weg, 0);
            _drehDauer = winkel > 90 ? 0.6f : Mathf.Lerp(0.3f, 0.48f, MathF.Abs(weg) / (0.75f * MathF.PI));
            _dreh.Animation = "rpg/" + _bewegungen.Da(name);
            _baum.Set(DrehTempo, dreht / _drehDauer);
            _baum.Set(DrehStart, (int)AnimationNodeOneShot.OneShotRequest.Fire);
        }
        var mehr = _drehWeg + Kurz(blick - _drehVon - _drehWeg);
        if (MathF.Abs(mehr) < MathF.PI && MathF.Sign(mehr) == MathF.Sign(_drehWeg)) { _drehWeg = mehr; }
        _drehTeil = MathF.Min(1, _drehTeil + (zeit / _drehDauer));
        _huefte = _drehVon + (_drehWeg * _drehTeil);
        if (_drehTeil >= 1) { UmdrehenAbbrechen(); }
    }

    private void UmdrehenAbbrechen()
    {
        if (!_dreht) { return; }
        _dreht = false;
        _baum.Set(DrehStart, (int)AnimationNodeOneShot.OneShotRequest.FadeOut);
    }

    /// <summary>Ein Bild: Lage aus den Regeln, dann Haltung, Blick und Laterne.</summary>
    public void Zeigen(WachtWelt w, System.Numerics.Vector2 hin, Vector3 ort, float zeit)
    {
        Position = ort;
        _ = Stand;
        _ganzRest -= zeit;
        var blick = OhneDrehung ? 0 : Winkel(new(hin.X, hin.Y));
        var lauf = new Vector2(w.Lauf.X, w.Lauf.Y);
        var geht = w.Tun == HeldTun.Geht && lauf.Length() > 0.3f;
        var fest = w.Tun is HeldTun.Schlaegt or HeldTun.Hiebt or HeldTun.Weicht || _ganzRest > 0;
        // im Gehen schaut die Figur zum Zeiger, und die Beine laufen dorthin, wo er hingeht: dafuer hat Quaternius je Richtung eine eigene Bewegung
        if (geht || fest) { UmdrehenAbbrechen(); _huefte += Kurz((OhneDrehung && geht ? Winkel(lauf) : blick) - _huefte) * (1 - MathF.Exp(-(fest ? 32f : 13f) * zeit)); }
        else { Umdrehen(blick, zeit); }
        Rotation = new Vector3(0, _huefte, 0);

        if (geht)
        {
            var (stelle, abspielen, _) = WachtGang.Mischung(Winkel(lauf) - _huefte, lauf.Length(), Groesse);
            var ziel = new Vector2(stelle.X, stelle.Y);
            if (_gang <= 0)
            {
                // aus dem Stand beginnt er mit einem Gehschritt, auch wenn er losrennt: das Joggen steht 16 cm tiefer, und unmittelbar aus dem Stehen
                // hineingemischt traten die Fuesse 6 cm in den Boden. Zur linken Seite geht der linke Fuss zuerst (halbe Runde), sonst der rechte
                _lauf = ziel.LimitLength(Gehstelle);
                _baum.Set(Anfang, ziel.X < -1.05f * MathF.Abs(ziel.Y) ? 0.5f * WachtGang.GehRunde : 0f);
            }
            _lauf = _lauf.Lerp(ziel, 1 - MathF.Exp(-16f * zeit));
            _baum.Set(LaufTempo, abspielen);
        }
        _gang = Mathf.MoveToward(_gang, geht ? 1 : 0, zeit / (geht ? Losgehen : Stehenbleiben));
        _baum.Set(Mischung, _lauf);
        _baum.Set(Gang, _gang);
        _arm = Mathf.MoveToward(_arm, fest ? 0 : 1, zeit * 8);
        _baum.Set(LinkerArm, _arm);
        // im Stehen haengt der Schwertarm ruhig, im Gehen und Joggen schwingt er wie in der Bewegung
        _baum.Set(RechterArm, _arm * (1 - GehAnteil));
        if (NurOriginal) { foreach (var was in new[] { LinkerArm, RechterArm, RechteHand }) { _baum.Set(was, 0f); } }
        _baum.Advance(zeit);
        if (NurOriginal) { return; }
        // zwischen zwei Haltungen sind die Beine gemischt laenger als in jeder einzelnen: dann hebt sich der Held so weit, dass der tiefere Fuss auf dem Boden steht
        _hebt = _gang > 0 ? MathF.Max(0, _hebt - MathF.Min(Sohle(0), Sohle(1))) : 0;
        Position = ort + new Vector3(0, _hebt, 0);

        if (w.Lebt && !OhneDrehung)
        {
            // gedreht wird nur um den Winkel zwischen Huefte und Blick, nie nach der Haltung dieses Bildes: die Bewegung laeuft darunter unveraendert weiter und
            // haelt ihren Kopf selbst gerade. Bis Testprogramm 6 glich diese Stelle das Drehen der Brust in jedem Bild einen Augenblick zu spaet aus, das
            // verdoppelte das Pendeln des Kopfes (ARK-90)
            var quer = Kurz(blick - _huefte);
            var drehen = fest ? 0 : Math.Clamp(quer, -Oberkoerper, Oberkoerper);
            if (WieTestprogramm6 && !fest) { drehen = Kurz(_huefte + drehen - Richtung(_brust, _brustVorn)); }
            _verdreht = Mathf.Lerp(_verdreht, drehen, 1 - MathF.Exp(-22f * zeit));
            Verdrehen(_ruecken, _verdreht);
            if (w.Tun != HeldTun.Weicht) { Verdrehen(_nacken, Math.Clamp(WieTestprogramm6 ? Kurz(blick - Richtung(_kopf, _kopfVorn)) : quer - _verdreht, -Hals, Hals)); }
        }
        if (!WieTestprogramm6)
        {
            LaternenarmHalten();
            var gehen = GehAnteil;
            _geht = MathF.Max(gehen, Mathf.MoveToward(_geht, gehen, zeit / Anhalten));
            if (!WieMeldung23) { SchwertarmTragen(); }
        }
        KlingeFuehren(zeit);
        Auftreten(geht, w.Lebt && !(_rollt && _ganzRest > 0));
        var (griff, achse) = _faust.Schliessen(_skelett);
        var lage = GlobalTransform.AffineInverse() * _skelett.GlobalTransform;
        (griff, achse) = (lage * griff, (lage.Basis * achse).Normalized());
        Laterne.Transform = _laternenlage.Haengen(griff, achse, lage, zeit, MathF.Sin(Time.GetTicksMsec() * 0.004f) * 0.03f);
        _treffer = Mathf.MoveToward(_treffer, 0, zeit * 5);
        (_blitz.LightEnergy, _blitz.Visible) = (_treffer * 8, _treffer > 0);
        Gezeigt?.Invoke(hin, ort, zeit);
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

    /// <summary>Wie weit die Laterne gerade neben den Beinen ausweicht (Grad); nur zum Messen.</summary>
    public float Laternenpendel => _laternenlage.Pendel;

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
    private AnimationNodeBlendSpace1D _laufNetz = null!;
    private AnimationNodeAnimation _einmal = null!;
    private RpgBewegungen _bewegungen = null!;
    private AnimationLibrary _bibliothek = null!;
    private ShaderMaterial _haut = null!;
    private MeshInstance3D _netz = null!;
    private Skeleton3D _skelett = null!;
    private AschlingTun _tun;
    private WachtBossArt _art;
    private WachtBossTun _bossTun;
    private MeshInstance3D? _schmuck, _gestalt, _schein;
    private Basis _modell;
    private int _schmuckKnochen = -1;
    private float _flattern;
    private float _treffer, _gluehen, _lauf, _drehung = float.NaN;

    private static WachtSchatten.Teil[]? AschlingSchatten;
    private static readonly Dictionary<WachtBossArt, WachtSchatten.Teil[]> BossSchatten = [];
    private WachtSchatten.Teil[] _schatten = [];

    private static IEnumerable<(int, Vector3)> Ecken(Skeleton3D sk, MeshInstance3D netz)
    {
        var k = WachtBossGestalt.Koerper.Lesen(netz, sk);
        return k.Ruhe.Select((o, i) => (k.Haupt(i), o));
    }

    /// <summary>Einfache Schattenkoerper dieser Figur in ihrer jetzigen Haltung; Glocke, Fluegel und Schein eines Bosses werfen ihren Schatten selbst.</summary>
    public void Schatten(WachtSchatten s) => s.Dazu(_skelett, _schatten);

    /// <summary>Sekunden seit dem Zerfallen, negativ = lebt.</summary>
    public float Zerfall { get; private set; } = -1;

    public static WachtAschling Bauen(PackedScene koerper, RpgBewegungen bewegungen, Material haut, int nr)
    {
        var a = new WachtAschling { Name = "Aschling", Scale = Vector3.One * (Groesse * (0.95f + (0.025f * (nr % 5)))), _bewegungen = bewegungen, _haut = RpgHalten.Fest((ShaderMaterial)haut.Duplicate()) };
        var figur = koerper.Instantiate<Node3D>();
        a.AddChild(figur);
        RpgHalten.Alles(figur);
        var sk = figur.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        sk.Name = RpgBewegungen.SkelettName;
        a._skelett = sk;
        a._netz = sk.GetChildren().OfType<MeshInstance3D>().First();
        a._netz.MaterialOverride = a._haut;
        a._netz.CustomAabb = new Aabb(new Vector3(-1.2f, -0.3f, -1.2f), new Vector3(2.4f, 2.9f, 2.4f));
        a._netz.Layers = WachtBild.FigurenEbene | 1u;
        a._netz.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        a._schatten = AschlingSchatten ??= WachtSchatten.Vermessen(sk, Ecken(sk, a._netz));
        a._bibliothek = AlteGelenkeFuerProbe ? bewegungen.Alle : GelenkeStrecken(sk, a._netz, bewegungen);

        AnimationNodeAnimation A(string name) => new() { Animation = "rpg/" + bewegungen.Da(name) };
        var lauf = a._laufNetz = new AnimationNodeBlendSpace1D { MinSpace = 0, MaxSpace = 1 };
        lauf.AddBlendPoint(A("Zombie_Idle"), 0, -1, "steht");
        lauf.AddBlendPoint(A("Jog_Fwd"), 1, -1, "laeuft");
        var b = new AnimationNodeBlendTree();
        a._einmal = A("Zombie_Scratch");
        b.AddNode("lauf", lauf); b.AddNode("lauf_tempo", new AnimationNodeTimeScale()); b.AddNode("bewegung", a._einmal); b.AddNode("einmal_tempo", new AnimationNodeTimeScale());
        b.AddNode("einmal", new AnimationNodeOneShot { FadeInTime = 0.06f, FadeOutTime = 0.18f });
        b.ConnectNode("lauf_tempo", 0, "lauf"); b.ConnectNode("einmal_tempo", 0, "bewegung"); b.ConnectNode("einmal", 0, "lauf_tempo"); b.ConnectNode("einmal", 1, "einmal_tempo"); b.ConnectNode("output", 0, "einmal");
        a._baum = new AnimationTree { TreeRoot = b, RootNode = new NodePath(".."), CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
        a._baum.AddAnimationLibrary("rpg", a._bibliothek);
        sk.GetParent().AddChild(a._baum);
        a._baum.Active = true;
        // nicht alle im gleichen Tritt
        a._baum.Advance(0.37 * (nr % 7));
        return a;
    }

    /// <summary>
    /// So viel groesser hat <c>werkzeug/neu/erzeuge_aschling.mjs</c> diese Teile des Koerpers gemacht (Tabelle <c>mass</c> dort, je um das eigene Gelenk).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, float> Vergroessert = new Dictionary<string, float>
    {
        ["Head"] = 1.5f, ["hand_l"] = 1.75f, ["hand_r"] = 1.75f, ["lowerarm_l"] = 1.12f, ["lowerarm_r"] = 1.12f, ["foot_l"] = 1.28f, ["foot_r"] = 1.28f,
    };

    /// <summary>Nur zum Pruefen (Handprobe): die Gegenprobe mit den alten Gelenken (Finger und Zehen drehen um ihre Stelle in der kleinen Hand).</summary>
    internal static bool AlteGelenkeFuerProbe;

    private static Skin? _gestreckteHaut;
    private static Dictionary<string, float>? _gelenkFaktor;

    /// <summary>
    /// Je Knochen: um so viel liegt er weiter von seinem Eltern-Knochen weg, weil ein Vorfahre vergroessert wurde (Finger in der Hand: 1,75; Zehen
    /// im Fuss: 1,28). Ein vergroesserter Knochen selbst bleibt, wo er ist: das Netz wurde um sein eigenes Gelenk gestreckt.
    /// </summary>
    internal static float GelenkFaktor(Skeleton3D sk, int knochen)
    {
        for (var k = knochen; k >= 0; k = sk.GetBoneParent(k))
        {
            if (Vergroessert.TryGetValue(sk.GetBoneName(k), out var f)) { return k == knochen ? 1 : f; }
        }
        return 1;
    }

    /// <summary>
    /// Wurzel von ARK-63 Fund 1 (Haende zerfallen): das Netz hat grosse Haende, die Fingerknochen sassen aber noch dort, wo sie in der kleinen Hand
    /// waren, also tief in der grossen Handflaeche. Jeder gebeugte Finger drehte darum um eine Stelle in der Handflaeche, nicht um sein Gelenk, und
    /// riss vom Rest der Hand weg. Hier ruecken die Gelenke dorthin, wo sie im gestreckten Netz liegen: Ruhelage des Skeletts, Bindung des Netzes
    /// (Godots Skin, einmal kopiert) und die Lage-Spuren der Bewegungen (<see cref="RpgBewegungen.Gestreckt"/>). Drehungen bleiben unveraendert.
    /// </summary>
    private static AnimationLibrary GelenkeStrecken(Skeleton3D sk, MeshInstance3D netz, RpgBewegungen bewegungen)
    {
        var faktor = new float[sk.GetBoneCount()];
        var alt = new Transform3D[faktor.Length];
        for (var b = 0; b < faktor.Length; b++) { (faktor[b], alt[b]) = (GelenkFaktor(sk, b), sk.GetBoneGlobalRest(b)); }
        for (var b = 0; b < faktor.Length; b++)
        {
            if (faktor[b] == 1) { continue; }
            var ruhe = sk.GetBoneRest(b);
            ruhe.Origin *= faktor[b];
            sk.SetBoneRest(b, ruhe);
            sk.SetBonePosePosition(b, ruhe.Origin);
        }
        if (_gestreckteHaut is null)
        {
            var haut = RpgHalten.Fest((Skin)netz.Skin.Duplicate());
            for (var i = 0; i < haut.GetBindCount(); i++)
            {
                var b = haut.GetBindBone(i);
                if (b < 0) { b = sk.FindBone(haut.GetBindName(i)); }
                // vom Netz in den Raum des Knochens: erst wie bisher in seinen alten Raum, von dort in die Halle, dann in seinen neuen Raum
                if (faktor[b] != 1) { haut.SetBindPose(i, sk.GetBoneGlobalRest(b).AffineInverse() * alt[b] * haut.GetBindPose(i)); }
            }
            _gestreckteHaut = haut;
            _gelenkFaktor = Enumerable.Range(0, faktor.Length).Where(b => faktor[b] != 1).ToDictionary(sk.GetBoneName, b => faktor[b]);
        }
        netz.Skin = _gestreckteHaut;
        return bewegungen.Gestreckt(_gelenkFaktor!);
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

    /// <summary>Wie die Gestalt die Figur streckt: der Donnerfuerst breit, der Engel hager und hoch (Weisung ARK-46 Fund 1).</summary>
    public static Vector3 BossForm(WachtBossArt art) => art switch { WachtBossArt.Donnerfuerst => new Vector3(1.14f, 1, 1.12f), WachtBossArt.Engel => new Vector3(0.9f, 1.06f, 0.9f), _ => Vector3.One };

    /// <summary>
    /// Aus dem Aschling wird ein Boss: groesser, andere Glut in den Rissen und seine eigene Gestalt (<see cref="WachtBossGestalt"/>): Kleidung, Ruestung,
    /// Krone und Schein haengen an den Knochen (ein Netz, ein Zeichenaufruf), Glocke bzw. Fluegel sind ein zweites Netz, das pendelt bzw. schlaegt.
    /// </summary>
    public void AlsBoss(WachtBossArt art, Material stoff)
    {
        _art = art;
        Scale *= BossGroesse(art);
        Scale *= BossForm(art);
        var (glut, hell, grau) = art switch
        {
            WachtBossArt.Gloeckner => (new Vector3(1.0f, 0.30f, 0.04f), 1.0f, 0.2f),
            WachtBossArt.Donnerfuerst => (new Vector3(0.30f, 0.55f, 1.0f), 0.75f, 0.9f),
            _ => (new Vector3(1.0f, 0.72f, 0.30f), 2.6f, 0.92f),
        };
        _haut.SetShaderParameter("glutfarbe", glut);
        _haut.SetShaderParameter("hell", hell);
        _haut.SetShaderParameter("grau", grau);
        var ebenen = WachtBild.FigurenEbene | 1u;
        if (ArmHaltung(art) is { } haltung && !AlteHaltungFuerProbe)
        {
            // Bosse mit Gewand halten die Arme etwas vom Koerper weg, damit die Haende nie in den Rock greifen (ARK-69 Frage 1): eigene Bewegungen
            _bibliothek = ArmeFrei(_skelett, _bibliothek, art, haltung);
            _baum.RemoveAnimationLibrary("rpg");
            _baum.AddAnimationLibrary("rpg", _bibliothek);
        }
        _skelett.AddChild(_gestalt = new MeshInstance3D { Name = "Gestalt", Mesh = WachtBossGestalt.Kleid(art, _skelett, _netz), MaterialOverride = stoff, Layers = ebenen, Skeleton = new NodePath(".."), CustomAabb = _netz.CustomAabb, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (!BossSchatten.TryGetValue(art, out var schatten))
        {
            // der Umriss mit Gewand und Ruestung, nicht nur der Koerper darunter
            var kleid = WachtBossGestalt.KleidMitDaten(art, _skelett, WachtBossGestalt.Koerper.Lesen(_netz, _skelett), false);
            BossSchatten[art] = schatten = WachtSchatten.Vermessen(_skelett, Ecken(_skelett, _netz).Concat(kleid.Ecken.Select((o, i) => (kleid.Haupt(i), o))));
        }
        _schatten = schatten;
        // Bosse gehen schwer im Schritt der Aschlinge statt zu joggen: beim Joggen schlagen Waden und Fersen so weit aus, dass weder Kutte noch Gewand
        // noch Umhang folgen (ARK-56 Fund 1, Kleidprobe). Das Tempo in Metern bleibt, nur die Bewegung ist eine andere
        {
            var lauf = _laufNetz;
            ((AnimationNodeAnimation)lauf.GetBlendPointNode(1)).Animation = "rpg/" + _bewegungen.Da(Gang);
            _gangTempo = GangTempo;
        }
        if (art == WachtBossArt.Engel)
        {
            _modell = WachtBossGestalt.Modell(_skelett).Basis;
            AddChild(_schein = new MeshInstance3D { Name = "Schein", Mesh = WachtBossGestalt.Schein(), MaterialOverride = stoff, Layers = ebenen, TopLevel = true });
        }
        if (WachtBossGestalt.Beweglich(art) is not { } beweglich) { return; }
        _schmuckKnochen = _skelett.FindBone(art == WachtBossArt.Gloeckner ? GlockenHand : "spine_03");
        AddChild(_schmuck = new MeshInstance3D { Name = "Schmuck", Mesh = beweglich, MaterialOverride = stoff, Layers = ebenen, TopLevel = true });
    }

    /// <summary>
    /// Armhaltung der Bosse mit Gewand (Grad): so weit hebt jede Schulter den Oberarm seitlich vom Koerper weg (<c>Weg</c>) und nach vorn (<c>Vor</c>),
    /// in jeder Bewegung zusaetzlich zu dem, was die Bewegungsdatei tut. In der Datei haengen die Haende in Ruhe, beim Zaubern und getroffen bis auf
    /// 0,6 bis 1,1 cm an Beinen und Bauch (Kleidprobe AR-16); ein Rock mit Luft ueber den Beinen wird dort immer geschnitten. Ausgemessen mit der
    /// Kleidprobe: 28 Grad weg und 16 nach vorn gibt Hand 0 fuer Engel und Gloeckner (14/6: Engel 692, Gloeckner 1 713 Kanten; 24/14: Gloeckner 76).
    /// null = Arme wie in der Datei (Donnerfuerst: kein Gewand, sein Umhang liegt nur am Ruecken).
    /// </summary>
    public static (float Weg, float Vor)? ArmHaltung(WachtBossArt art) => art switch
    {
        WachtBossArt.Gloeckner or WachtBossArt.Engel => (28f, 16f),
        _ => null,
    };

    /// <summary>Nur zum Pruefen (Kleidprobe, ARK-69): die Gegenprobe mit der alten Armhaltung (Arme wie in der Bewegungsdatei).</summary>
    internal static bool AlteHaltungFuerProbe;

    private static readonly Dictionary<WachtBossArt, AnimationLibrary> Haltungen = [];

    /// <summary>
    /// Die Bewegungen mit der Armhaltung des Bosses: jede Drehung der Oberarme bekommt vorweg eine Drehung in der Schulter (im Raum des Schluesselbeins
    /// in Ruhe: um die Achse nach vorn vom Koerper weg, um die Achse zur Seite nach vorn). Ganz nur, solange der Oberarm haengt, waagerecht nicht mehr.
    /// Nur die Spuren der beiden Oberarme aendern sich; einmal je Boss.
    /// </summary>
    private static AnimationLibrary ArmeFrei(Skeleton3D sk, AnimationLibrary quelle, WachtBossArt art, (float Weg, float Vor) haltung)
    {
        if (Haltungen.TryGetValue(art, out var fertig)) { return fertig; }
        var modell = WachtBossGestalt.Modell(sk).Basis.Orthonormalized();
        var (links, vorn) = (modell.X, modell.Z);
        var oben = modell.Y;
        var dreh = new Dictionary<string, (Quaternion Q, Basis Eltern, Vector3 Unterarm)>();
        foreach (var (seite, s) in new[] { ("l", 1f), ("r", -1f) })
        {
            var arm = sk.FindBone("upperarm_" + seite);
            var eltern = sk.GetBoneGlobalRest(sk.GetBoneParent(arm)).Basis.Orthonormalized();
            // im Raum des Skeletts: erst seitlich weg (links um +vorn, rechts um -vorn), dann nach vorn (um die Achse nach links, Hand nach vorn)
            var r = new Basis(links, -Mathf.DegToRad(haltung.Vor)) * new Basis(vorn, s * Mathf.DegToRad(haltung.Weg));
            dreh[sk.GetBoneName(arm)] = ((eltern.Inverse() * r * eltern).GetRotationQuaternion(), eltern, sk.GetBoneRest(sk.FindBone("lowerarm_" + seite)).Origin.Normalized());
        }
        // ganz nur, wenn der Oberarm haengt: je hoeher er in der Bewegung steht (Ausholen, Hieb), desto weniger, waagerecht nichts mehr; sonst stiesse
        // die Faust beim Glockenhieb in die Kapuze
        float Haengt(Basis eltern, Quaternion lage, Vector3 unterarm) => Math.Clamp((eltern * new Basis(lage) * unterarm).Normalized().Dot(-oben) / 0.4f, 0, 1);
        var neu = new AnimationLibrary();
        foreach (var name in quelle.GetAnimationList())
        {
            var a = RpgHalten.Fest((Animation)quelle.GetAnimation(name).Duplicate());
            for (var i = 0; i < a.GetTrackCount(); i++)
            {
                if (a.TrackGetType(i) != Animation.TrackType.Rotation3D || !dreh.TryGetValue(a.TrackGetPath(i).ToString().Split(':')[^1], out var d)) { continue; }
                for (var k = 0; k < a.TrackGetKeyCount(i); k++)
                {
                    var lage = ((Quaternion)a.TrackGetKeyValue(i, k)).Normalized();
                    a.TrackSetKeyValue(i, k, (Quaternion.Identity.Slerp(d.Q, Haengt(d.Eltern, lage, d.Unterarm)) * lage).Normalized());
                }
            }
            neu.AddAnimation(name, a);
        }
        return Haltungen[art] = neu;
    }

    /// <summary>
    /// Nur zum Pruefen (Bossbilder, ARK-63 Fund 4): Punkte im Raum, die die ganze Figur in ihrer jetzigen Haltung umschliessen: jede Ecke von Koerper
    /// und Gestalt so, wie Godot sie zeichnet (ueber Knochen und Gewichte), dazu die Ecken des Kastens um Glocke bzw. Fluegel.
    /// </summary>
    internal IEnumerable<Vector3> HuellePunkte()
    {
        var lage = Enumerable.Range(0, _skelett.GetBoneCount()).Select(_skelett.GetBoneGlobalPose).ToArray();
        var welt = _skelett.GlobalTransform;
        var koerper = WachtBossGestalt.Koerper.Lesen(_netz, _skelett);
        for (var i = 0; i < koerper.Netz.Length; i++) { yield return welt * koerper.Bei(i, lage); }
        if (_gestalt is not null)
        {
            var kleid = WachtBossGestalt.KleidMitDaten(_art, _skelett, koerper, false);
            var ruheInvers = Enumerable.Range(0, _skelett.GetBoneCount()).Select(i => _skelett.GetBoneGlobalRest(i).AffineInverse()).ToArray();
            for (var e = 0; e < kleid.Ecken.Length; e++) { yield return welt * kleid.Bei(e, lage, ruheInvers); }
        }
        if (_schein is not null)
        {
            var kasten = _schein.GetAabb();
            for (var k = 0; k < 8; k++) { yield return _schein.GlobalTransform * kasten.GetEndpoint(k); }
        }
        if (_schmuck is not null)
        {
            var kasten = _schmuck.GetAabb();
            for (var k = 0; k < 8; k++) { yield return _schmuck.GlobalTransform * kasten.GetEndpoint(k); }
        }
    }

    /// <summary>Nur zum Pruefen (Kleidprobe): Skelett und Koerpernetz.</summary>
    internal (Skeleton3D Skelett, MeshInstance3D Netz) ProbeTeile => (_skelett, _netz);

    private AnimationPlayer? _probeSpieler;

    /// <summary>Nur zum Pruefen: die Figur steht in dieser Bewegung zu dieser Zeit (der Baum ruht, ein eigener Spieler stellt die Lage ein).</summary>
    internal void HaltungFuerProbe(string bewegung, double zeit)
    {
        if (_probeSpieler is null)
        {
            _baum.Active = false;
            _probeSpieler = new AnimationPlayer { RootNode = new NodePath(".."), CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual };
            _probeSpieler.AddAnimationLibrary("rpg", _bibliothek);
            _skelett.GetParent().AddChild(_probeSpieler);
        }
        _probeSpieler.Play("rpg/" + _bewegungen.Da(bewegung));
        _probeSpieler.Seek(zeit, true);
        if (_zuletzt is { } g) { SchmuckFuehren(g, 0); } else { ScheinFuehren(); }
    }

    private Aschling? _zuletzt;

    /// <summary>Gehen der Bosse mit Gewand und wie schnell diese Bewegung im Verhaeltnis zum Joggen vorankommt (Schrittweite durch Dauer, gemessen in der Kleidprobe: 1,09 zu 2,51).</summary>
    public const string Gang = "Zombie_Walk_Fwd";

    /// <summary>
    /// Bewegung des Gloeckners, wenn er die Glocke schwingt. Vorher Punch_Cross: dort stehen beide Faeuste als Deckung vor dem Kinn, in der Kapuze und vor der Brust (Kleidprobe AR-16: 643 Kanten der
    /// Haende durch die Kapuze, auch mit der alten Armhaltung). Jetzt holt er mit einem Arm aus und schleudert die Glocke nach vorn (ARK-69).
    /// </summary>
    public const string GlockenHieb = "Spell_Simple_Shoot";

    /// <summary>Die Glocke haengt in der linken Faust: in <see cref="GlockenHieb"/> holt der linke Arm aus (vorher rechts beim Faustschlag).</summary>
    public const string GlockenHand = "hand_l";
    private const float GangTempo = 1.091f / 2.506f;
    private float _gangTempo = 1;

    /// <summary>Erschoepft (Engel nach dem Sturzflug): er krummt sich wie getroffen und haelt so inne. Knien geht im langen Gewand nicht (Kleidprobe).</summary>
    public const string Erschoepft = "Hit_Chest";

    /// <summary>Ausholen zu einem Angriff: jede Art hat ihre eigene Bewegung, so lange wie die Warnung am Boden steht.</summary>
    public void Ausholen(string angriff, float dauer)
    {
        var bewegung = angriff switch
        {
            // der Gloeckner schwingt die Glocke mit einem Hieb aus der Schulter; der Schwerthieb mit Ausfallschritt riss die Beine durch die Kutte
            "glocke" => GlockenHieb,
            "welle" or "ruf" or "feuerkreis" => "Spell_Double_Enter",
            "blitz" or "federn" => "Spell_Simple_Shoot",
            _ => "",
        };
        if (bewegung.Length > 0) { Einmal(bewegung, MathF.Max(0.3f, dauer)); }
    }

    /// <summary>
    /// Fresser und Hetzer erkennt man von weitem an Groesse und Glut: der Fresser ist ein grosser, verkohlter Klotz mit dunkelroter Glut, der Hetzer
    /// klein und fast weiss gluehend.
    /// </summary>
    public void AlsSorte(WachtSorte sorte, float groesse)
    {
        if (sorte == WachtSorte.Aschling) { return; }
        Scale *= groesse;
        var (glut, hell, breit) = sorte == WachtSorte.Fresser ? (new Color(0.85f, 0.03f, 0.01f), 0.55f, 1.18f) : (new Color(1f, 0.62f, 0.16f), 1.5f, 0.88f);
        Scale = new Vector3(Scale.X * breit, Scale.Y, Scale.Z * breit);
        _haut.SetShaderParameter("glutfarbe", new Vector3(glut.R, glut.G, glut.B));
        _haut.SetShaderParameter("hell", hell);
    }

    public void Zerfallen()
    {
        Zerfall = 0;
        _treffer = 1;
        Einmal("Hit_Knockback", ZerfallDauer * 1.3f);
    }

    public void Zeigen(Aschling g, Vector3 ort, float zeit, WachtZahlen z)
    {
        Position = ort + new Vector3(0, g.Hoehe, 0);
        if (g.BossTun != _bossTun)
        {
            // erschoepft nach dem Sturzflug: er krummt sich langsam zusammen, so lange er doppelten Schaden nimmt
            if (g.BossTun == WachtBossTun.Erschoepft && z.Bosse.TryGetValue("engel", out var engel)) { Einmal(Erschoepft, engel.Angriffe["sturz"].Dauer); }
            _bossTun = g.BossTun;
        }
        var soll = MathF.Atan2(g.Blick.X, g.Blick.Y);
        _drehung = float.IsNaN(_drehung) ? soll : Mathf.LerpAngle(_drehung, soll, 1 - MathF.Exp(-14f * zeit));
        Rotation = new Vector3(0, _drehung, 0);
        var tempo = g.Lauf.Length();
        _lauf = Mathf.Lerp(_lauf, tempo > 0.3f ? 1 : 0, 1 - MathF.Exp(-10f * zeit));
        _baum.Set(Lauf, _lauf);
        _baum.Set(Tempo, tempo > 0.3f ? tempo / (5f * Groesse * g.Werte.Groesse * _gangTempo) : 1f);
        // Kratzen: die Krallen treffen in der Bewegungsdatei nach 0,62 Sekunden, hier am Ende des Ausholens
        if (g.Tun != _tun && g.Tun == AschlingTun.HoltAus) { Einmal("Zombie_Scratch", _bewegungen.Laenge("Zombie_Scratch") * z.Aschling.HoltAus * g.Werte.HoltAus / 0.62f); }
        _tun = g.Tun;
        _baum.Advance(zeit);
        // ein Boss glueht beim Ausholen auf, erschoepft verglimmt er fast
        var glueht = g.Boss ? g.BossTun switch { WachtBossTun.Holt or WachtBossTun.Fliegt => 1f, WachtBossTun.Erschoepft => -0.6f, _ => 0f } : g.Tun == AschlingTun.HoltAus ? 1 : 0;
        _gluehen = Mathf.MoveToward(_gluehen, glueht, zeit * 4);
        Farben(zeit);
        _zuletzt = g;
        SchmuckFuehren(g, zeit);
    }

    /// <summary>
    /// Glocke und Fluegel folgen ihrem Knochen, stehen aber aufrecht. Die Glocke haengt am Seil in der Faust; reicht die Faust nicht weit genug vom
    /// Koerper weg, haelt der Gloeckner sie schraeg nach aussen, damit sie nie in die Beine schneidet (ARK-46 Fund 1). Die Fluegel schlagen im Flug weit,
    /// atmen am Boden und haengen, wenn der Engel erschoepft ist.
    /// </summary>
    private void SchmuckFuehren(Aschling g, float zeit)
    {
        ScheinFuehren();
        if (_schmuck is null || _schmuckKnochen < 0) { return; }
        var knochen = _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_schmuckKnochen);
        var dreh = new Basis(Vector3.Up, Rotation.Y);
        var vorn = dreh * Vector3.Back;
        if (_art == WachtBossArt.Gloeckner)
        {
            _schmuck.GlobalTransform = new Transform3D(GlockeNeigung(knochen.Origin), knochen.Origin);
            return;
        }
        _flattern += zeit * (g.BossTun == WachtBossTun.Fliegt ? 9 : 2.2f);
        var weit = g.BossTun switch { WachtBossTun.Fliegt => 0.82f + (0.3f * MathF.Sin(_flattern)), WachtBossTun.Erschoepft => 0.62f, _ => 0.95f + (0.05f * MathF.Sin(_flattern)) };
        _schmuck.GlobalTransform = new Transform3D(dreh * Basis.FromScale(new Vector3(weit, g.BossTun == WachtBossTun.Erschoepft ? 0.8f : 1, 1)), knochen.Origin - (vorn * 0.18f));
    }

    /// <summary>Der Heiligenschein folgt dem Kopf und steht immer senkrecht dahinter, in der Drehung der Figur (ARK-67 F8).</summary>
    private void ScheinFuehren(float rest = 1)
    {
        if (_schein is null) { return; }
        var kopf = _skelett.GlobalTransform * _skelett.GetBoneGlobalPose(_skelett.FindBone("Head")).Origin;
        var k = (_skelett.GlobalTransform.Basis * _modell).Y.Length();
        _schein.GlobalTransform = WachtBossGestalt.ScheinLage(kopf, new Basis(Vector3.Up, Rotation.Y), k * rest);
    }

    /// <summary>Seitlicher Abstand der Glockenmitte von der Koerperachse, den sie mindestens braucht (Saum der Kutte, 0,30 m im Modell, plus Glockenrand, Meter).</summary>
    public float GlockeAbstand => (0.30f * Scale.X / BossForm(_art).X) + WachtBossGestalt.GlockeRand + 0.04f;

    /// <summary>Drehung der Glocke um die Faust: senkrecht, ausser die Glocke kaeme dem Koerper zu nah, dann so weit nach aussen gekippt, wie noetig.</summary>
    private Basis GlockeNeigung(Vector3 faust)
    {
        var achse = new Vector3(Position.X, faust.Y, Position.Z);
        var weg = faust - achse;
        var seitlich = new Vector3(weg.X, 0, weg.Z);
        var abstand = seitlich.Length();
        var lang = WachtBossGestalt.Seil + (WachtBossGestalt.GlockeHoch * 0.5f);
        var fehlt = GlockeAbstand - abstand;
        var pendel = MathF.Sin(Time.GetTicksMsec() * 0.003f) * 0.10f;
        var dreh = new Basis(Vector3.Up, Rotation.Y);
        if (fehlt <= 0) { return dreh.Rotated(dreh * Vector3.Right, pendel); }
        var aussen = abstand < 1e-3f ? dreh * Vector3.Left : seitlich / abstand;
        // um die Achse quer zu "aussen" kippen, so dass das untere Ende nach aussen zeigt
        var kipp = MathF.Asin(Math.Clamp(fehlt / lang, 0, 0.85f)) + MathF.Abs(pendel);
        var quer = Vector3.Up.Cross(aussen).Normalized();
        return dreh.Rotated(quer, -kipp);
    }

    /// <summary>true = ganz zerfallen.</summary>
    public bool ZerfallWeiter(float zeit)
    {
        Zerfall += zeit;
        // Kleidung, Glocke und Fluegel zerfallen mit: sie sinken in sich zusammen, bevor der Koerper zu Asche ist
        var rest = Math.Clamp(1 - (Zerfall / (ZerfallDauer * 0.8f)), 0.01f, 1);
        if (_gestalt is not null) { _gestalt.Scale = new Vector3(1, rest, 1); _gestalt.Visible = rest > 0.02f; }
        if (_schmuck is not null) { _schmuck.Scale = Vector3.One * rest; _schmuck.Visible = rest > 0.02f; }
        if (_schein is not null) { ScheinFuehren(rest); _schein.Visible = rest > 0.02f; }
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
