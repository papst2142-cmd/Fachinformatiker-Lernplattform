using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Zeichnet die Halle und alles darin. Kamera schraeg von oben wie in der angenommenen Skizze 01.</summary>
public sealed partial class WachtBild : Node3D
{
    /// <summary>Alle Figuren (eigenes schwaches Licht hebt sie vom Boden ab) und nur der Held (rotes Licht beim Treffer).</summary>
    public const uint FigurenEbene = 2, HeldEbene = 16;

    /// <summary>Was im Licht der Laterne Schatten wirft: Gegner und Saeulen, nicht der Held selbst (hinter ihm laege ein grosser dunkler Fleck).</summary>
    private const uint LaternenEbene = 64;

    private const float Drehung = 45, Neigung = 46, Sichtwinkel = 26, Abstand = 17;
    private const int Hoechstens = 700;

    /// <summary>Lichtstaerken der Skizze (three.js, Candela) in Godot.</summary>
    private const float Licht = 1 / MathF.PI;

    private readonly Dictionary<string, Mesh> _teile = new(StringComparer.Ordinal);
    private readonly Dictionary<int, WachtAschling> _figuren = [];
    private readonly List<WachtAschling> _zerfallend = [];
    private readonly Dictionary<int, NVec> _vorher = [];
    private readonly List<(OmniLight3D Licht, float Staerke, float Eigen)> _feuer = [];
    private readonly List<(Vector3 Ort, float Alter, float Dauer, float Von, float Bis, float Innen, Color Farbe)> _ringe = [];
    private static readonly StringName HeldOrt = "held";

    private readonly RpgTeilchen _teilchen = new();
    private readonly Random _wuerfel = new(5);
    private WachtWelt _welt = null!;
    private RpgBewegungen _bewegungen = null!;
    private static Mesh? _schwertNetz, _laternenNetz;
    private Mesh _schwert = null!, _laterne = null!;
    private PackedScene _koerper = null!;
    private ShaderMaterial _haut = null!, _halle = null!;
    private Shader _teileShader = null!, _kleidung = null!;
    private MultiMesh _effekte = null!;
    private MultiMeshInstance3D _effektknoten = null!;
    private OmniLight3D _heldlicht = null!, _seelenlicht = null!;
    private DirectionalLight3D _mond = null!;
    private Godot.Environment _umgebung = null!;
    private Func<Node3D?>? _figur;
    private Vector3 _blick;
    private NVec _heldVorher;

    /// <summary>Gezeigte Hoehe des Helden: nach der Rolle vom Podest (ARK-81 L2) faellt er mit der Schwere hinab, statt um 36 cm zu springen.</summary>
    private float _heldHoehe, _fall;
    private Vector3 _stoss;
    private float _ruckZeit;
    private float _zeit, _wackeln, _aufflammen, _blitz, _tot, _schlagAlter = 99;
    private int _n, _schlagNr;
    private bool _flecken;

    public Camera3D Kamera { get; private set; } = null!;

    public WachtHeld Held { get; private set; } = null!;

    /// <summary>Gegner unter dem Zeiger oder Ziel des Helden: bekommt den roten Ring.</summary>
    public int Markiert { get; set; }

    public static Vector3 Welt(NVec p, float hoch = 0) => new(p.X, hoch, p.Y);

    public void Aufbauen(string ordner, WachtWelt welt, Func<Node3D?>? figur)
    {
        (_welt, _figur) = (welt, figur);
        var g = ordner + "grafik/";
        var ruine = GD.Load<PackedScene>(g + "ruine.glb").Instantiate();
        foreach (var n in ruine.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) { _teile[n.Name] = RpgHalten.Fest(n.Mesh); }
        ruine.Free();
        _bewegungen = new RpgBewegungen(GD.Load<PackedScene>(g + "bewegungen.glb"), GD.Load<PackedScene>(g + "wacht/bewegungen2.glb"), GD.Load<PackedScene>(g + "wacht/gangarten.glb"));
        // in jedem Raum dieselben: nur einmal bauen
        _laterne = _laternenNetz ??= RpgBuehne.MitLicht(_teile["laterne"], _teile["laterne_licht"]);
        _schwert = _schwertNetz ??= RpgBuehne.InEinem(GD.Load<PackedScene>(g + "schwert.fbx"));
        _koerper = GD.Load<PackedScene>(g + "wacht/aschling.glb");
        _haut = new ShaderMaterial { Shader = GD.Load<Shader>(g + "wacht/aschling.gdshader") };
        _haut.SetShaderParameter("bild", MitStufen(GD.Load<Texture2D>(g + "wacht/aschling.png")));
        (_teileShader, _kleidung) = (GD.Load<Shader>(g + "wacht/teile.gdshader"), GD.Load<Shader>(g + "kleidung.gdshader"));

        LichtBauen();
        HalleBauen(g + "wacht/");
        SchattenBauen();
        _effekte = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = Vector2.One }), InstanceCount = Hoechstens, VisibleInstanceCount = 0 };
        AddChild(_effektknoten = new MultiMeshInstance3D
        {
            Multimesh = _effekte, MaterialOverride = ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Halten(GD.Load<Shader>(g + "wacht/effekte.gdshader")) }), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-2, -1, -2), new Vector3(welt.Raum.Breite + 4, 6, welt.Raum.Tiefe + 4)),
        });
        Kamera = new Camera3D { Fov = Sichtwinkel, Near = 3, Far = 60, RotationDegrees = new Vector3(-Neigung, Drehung, 0) };
        AddChild(Kamera);
        Kamera.MakeCurrent();
        Runde(welt);
    }

    /// <summary>
    /// Bild einer Figur fuer die Wahl am Anfang (Skizze 01_b): eigene kleine Welt mit warmem Licht von vorn und kuehlem von hinten, die Figur steht
    /// mit Schwert und Laterne wie im Spiel. Lebt nur, solange die Wahl offen ist.
    /// </summary>
    public (SubViewport Bild, WachtHeld Held) Vorschau(Node3D figur, Vector2I groesse)
    {
        var v = new SubViewport { OwnWorld3D = true, Size = groesse, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        var umgebung = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("0e141c"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("5a6478"), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic };
        v.AddChild(new WorldEnvironment { Environment = umgebung });
        v.AddChild(new DirectionalLight3D { LightColor = new Color("ffc888"), LightEnergy = 1.6f, RotationDegrees = new Vector3(-30, 35, 0) });
        v.AddChild(new DirectionalLight3D { LightColor = new Color("9ab8ff"), LightEnergy = 1.1f, RotationDegrees = new Vector3(-25, 200, 0) });
        var held = WachtHeld.Bauen(figur, _bewegungen, _schwert, _laterne, _teileShader, _kleidung);
        v.AddChild(held);
        v.AddChild(new Camera3D { Fov = 24, Position = new Vector3(0, 1.08f, 5.9f), RotationDegrees = new Vector3(-1, 0, 0), Current = true });
        return (v, held);
    }

    /// <summary>
    /// Nur zum Pruefen (Bossprobe): ein Boss allein in eigener kleiner Welt, von der Seite <paramref name="winkel"/> (Grad) gesehen, mit dem Licht
    /// der Halle (Mond kuehl, Feuer warm). Fuer Nahbilder aus vier Blickwinkeln.
    /// </summary>
    public SubViewport BossBild(Node eltern, WachtBossArt art, float winkel, Vector2I groesse, WachtZahlen z, float neigung = 6, (string Bewegung, float Anteil)? haltung = null)
    {
        var v = new SubViewport { OwnWorld3D = true, Size = groesse, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        // erst in den Baum, sonst stimmt die Lage der Knochen fuer das Kennzeichen nicht
        eltern.AddChild(v);
        v.AddChild(new WorldEnvironment { Environment = _umgebung });
        v.AddChild(new DirectionalLight3D { LightColor = new Color("8fb0e8"), LightEnergy = 1.6f * Licht, RotationDegrees = new Vector3(-40, 160, 0) });
        v.AddChild(new OmniLight3D { LightColor = new Color("ffb860"), LightEnergy = 19 * Licht, OmniRange = 10, OmniAttenuation = 1.7f, Position = new Vector3(1.2f, 2.6f, 3.2f) });
        var f = WachtAschling.Bauen(_koerper, _bewegungen, _haut, 1);
        f.AlsBoss(art, _schmuckStoff ??= Schmuckstoff());
        v.AddChild(f);
        var a = new Aschling { Nr = 1, Art = art, Radius = 0.7f, Blick = new System.Numerics.Vector2(MathF.Sin(winkel * MathF.PI / 180), MathF.Cos(winkel * MathF.PI / 180)), Tun = AschlingTun.Kommt };
        f.Zeigen(a, Vector3.Zero, 0.5f, z);
        // eine Kampfhaltung: die Bewegung an dieser Stelle (0 = Anfang, 1 = Ende)
        if (haltung is { } h) { f.HaltungFuerProbe(h.Bewegung, _bewegungen.Laenge(h.Bewegung) * h.Anteil); }
        // die Kamera schaut um <paramref name="neigung"/> Grad von oben auf die Mitte der ganzen Figur mit allem, was sie traegt (Hoerner, Krone,
        // Heiligenschein, Fluegel), aus mindestens 8,6 m und so weit, dass nichts aus dem Bild ragt (ARK-63 Fund 4: vorher fest auf 1,1 m Hoehe aus
        // 8,6 m, hohe Bosse verloren Hoerner und Schein am oberen Rand)
        var huelle = f.HuellePunkte().ToArray();
        var (unten, oben) = (huelle.Min(p => p.Y), huelle.Max(p => p.Y));
        var kamera = BossKamera(huelle, new Vector3(0, (unten + oben) / 2, 0), neigung, groesse);
        v.AddChild(kamera);
        BossBildHuelle = (huelle, BossKamera(huelle, new Vector3(0, 1.1f, 0), neigung, groesse, 8.6f));
        return v;
    }

    /// <summary>Nur zum Pruefen: Punkte der Huelle des letzten Bossbilds und zur Gegenprobe die alte feste Kamera (1,1 m Hoehe, 8,6 m).</summary>
    public (Vector3[] Punkte, Camera3D AlteKamera) BossBildHuelle { get; private set; }

    /// <summary>
    /// Kamera um <paramref name="neigung"/> Grad von oben auf <paramref name="ziel"/>: aus <paramref name="fest"/> Metern, oder (ohne) aus mindestens
    /// 8,6 m und so weit, dass jeder Punkt der Huelle mit 4 Prozent Rand im Bild liegt (Oeffnung 30 Grad senkrecht).
    /// </summary>
    /// <summary>Rand der Nahkamera: die Figur liegt mindestens 4 Prozent vom Bildrand weg. Nicos Grenze (Nico 26.12.2026 09:57 MEZ, Weisung ARK-73), aendern nur mit Nico.</summary>
    private const float BildRand = 0.04f;

    private static Camera3D BossKamera(Vector3[] huelle, Vector3 ziel, float neigung, Vector2I groesse, float? fest = null)
    {
        var w = Mathf.DegToRad(neigung);
        var rueck = new Vector3(0, MathF.Sin(w), MathF.Cos(w));
        var hoch = new Vector3(0, MathF.Cos(w), -MathF.Sin(w));
        var senkrecht = MathF.Tan(Mathf.DegToRad(15)) * (1 - BildRand);
        var waagrecht = senkrecht * groesse.X / groesse.Y;
        var abstand = fest ?? huelle.Aggregate(8.6f, (m, p) =>
        {
            var d = p - ziel;
            return MathF.Max(m, MathF.Max((MathF.Abs(d.Dot(hoch)) / senkrecht) + d.Dot(rueck), (MathF.Abs(d.X) / waagrecht) + d.Dot(rueck)));
        });
        return new Camera3D { Fov = 30, Position = ziel + (rueck * abstand), RotationDegrees = new Vector3(-neigung, 0, 0), Current = fest is null };
    }

    /// <summary>Nur zum Pruefen (Kleidprobe): Laenge einer Bewegung in Sekunden.</summary>
    public float BewegungLaenge(string bewegung) => _bewegungen.Laenge(bewegung);

    /// <summary>Nur zum Pruefen (Kleidprobe): ein Boss als Figur, noch nicht im Baum.</summary>
    public WachtAschling BossFigur(WachtBossArt art)
    {
        var f = WachtAschling.Bauen(_koerper, _bewegungen, _haut, 1);
        f.AlsBoss(art, _schmuckStoff ??= Schmuckstoff());
        return f;
    }

    /// <summary>Nur zum Pruefen (Handprobe): ein einfacher Aschling als Figur, noch nicht im Baum.</summary>
    public WachtAschling AschlingFigur() => WachtAschling.Bauen(_koerper, _bewegungen, _haut, 1);

    /// <summary>Neue Runde in derselben Halle.</summary>
    public void Runde(WachtWelt welt)
    {
        _welt = welt;
        RpgHalten.Aufraeumen();
        foreach (var a in _figuren.Values.Concat(_zerfallend)) { a.QueueFree(); }
        _figuren.Clear(); _zerfallend.Clear(); _vorher.Clear(); _ringe.Clear();
        (_tot, _schlagAlter, _aufflammen, _blitz, _wackeln, _stoss, Markiert) = (0, 99, 0, 0, 0, Vector3.Zero, 0);
        Held?.QueueFree();
        AddChild(Held = WachtHeld.Bauen(_figur?.Invoke() ?? throw new InvalidOperationException("Der Wirt baut keine Figur"), _bewegungen, _schwert, _laterne, _teileShader, _kleidung));
        foreach (var a in welt.Gegner) { Neu(a); }
        Merken();
        _blick = Blickpunkt(Welt(welt.Ort));
    }

    private WachtAschling Neu(Aschling a)
    {
        var f = _figuren[a.Nr] = WachtAschling.Bauen(_koerper, _bewegungen, _haut, a.Nr);
        // der Boss des Abschnitts: ein grosser Aschling mit eigener Glut und seinem Kennzeichen
        if (a.Boss) { f.AlsBoss(a.Art, _schmuckStoff ??= Schmuckstoff()); }
        else { f.AlsSorte(a.Sorte, a.Werte.Groesse); }
        AddChild(f);
        return f;
    }

    private ShaderMaterial? _schmuckStoff;

    private static ShaderMaterial Schmuckstoff()
    {
        var m = ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Halten(new Shader { Code = SchmuckShader }) });
        return m;
    }

    /// <summary>Stoff fuer die Gestalt der Bosse: Farbe aus dem Netz, Farbe a = Leuchten, UV.x = Metall (0 = Stoff, matt).</summary>
    private const string SchmuckShader = """
        shader_type spatial;
        render_mode cull_disabled;
        void fragment() {
            vec3 c = COLOR.rgb;
            ALBEDO = c * (1.0 - COLOR.a * 0.7);
            METALLIC = UV.x;
            ROUGHNESS = mix(0.9, 0.42, clamp(UV.x / 0.6, 0.0, 1.0));
            EMISSION = c * COLOR.a * 3.0;
            if (OUTPUT_IS_SRGB) {
                // OpenGL nimmt die Ausgabe als Bildschirmwerte: umrechnen, Eckenfarben stehen in Lichtwerten (ARK-63 2a, wie aschling.gdshader)
                ALBEDO = mix(ALBEDO * 12.92, pow(ALBEDO, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), ALBEDO));
                EMISSION = mix(EMISSION * 12.92, pow(EMISSION, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), EMISSION));
            }
        }
        """;

    private static ImageTexture MitStufen(Texture2D t)
    {
        var b = Entpackt(t);
        b.GenerateMipmaps();
        return ImageTexture.CreateFromImage(b);
    }

    private static Image Entpackt(Texture2D t)
    {
        var b = t.GetImage();
        if (b.IsCompressed()) { b.Decompress(); }
        return b;
    }

    /// <summary>Stein der Halle (drei Ebenen) und die zwei Kulissenbilder des Abschnitts als ein Stapel: ein Zeichenaufruf fuer alles.</summary>
    private static Texture2DArray Stapel(string ordner, string endung, int abschnitt)
    {
        var s = new Texture2DArray();
        s.CreateFromImages([.. new[] { "mauer", "boden", "rahmen", $"kulisse_{abschnitt}_a", $"kulisse_{abschnitt}_b" }.Select((n, nr) =>
        {
            var b = Entpackt(GD.Load<Texture2D>($"{ordner}{n}{endung}.png"));
            var kulisse = nr > 2;
            b.Convert(endung.Length > 0 ? Image.Format.Rgb8 : Image.Format.Rgba8);
            // im Richtungsbild der Kulisse ist blau die Glut, kein Teil der Richtung: nicht auf Laenge 1 bringen
            b.GenerateMipmaps(endung.Length > 0 && !kulisse);
            if (kulisse && endung.Length == 0) { DeckungHalten(b); }
            return b;
        })]);
        return s;
    }

    /// <summary>
    /// Laub und Zweige werden in den Verkleinerungsstufen immer durchsichtiger und verschwaenden an der Schwelle des Shaders (halb gedeckt): jede Stufe
    /// bekommt so viel mehr Deckung, dass gleich viel vom Bild stehen bleibt wie in voller Groesse.
    /// </summary>
    private static void DeckungHalten(Image b)
    {
        var daten = b.GetData();
        var (breit, stufen) = (b.GetWidth(), b.GetMipmapCount());
        float Anteil(int von, int zahl, float mal) { var da = 0; for (var i = 0; i < zahl; i++) { if (daten[von + (i * 4) + 3] * mal >= 127.5f) { da++; } } return (float)da / zahl; }
        var soll = Anteil(0, breit * breit, 1);
        for (var s = 1; s <= stufen; s++)
        {
            var (von, zahl) = ((int)b.GetMipmapOffset(s), Math.Max(1, breit >> s) * Math.Max(1, breit >> s));
            var (klein, gross) = (1f, 4f);
            for (var k = 0; k < 7; k++) { var m = (klein + gross) / 2; if (Anteil(von, zahl, m) < soll) { klein = m; } else { gross = m; } }
            for (var i = 0; i < zahl; i++) { ref var a = ref daten[von + (i * 4) + 3]; a = (byte)MathF.Min(255, a * klein); }
        }
        b.SetData(breit, b.GetHeight(), true, Image.Format.Rgba8, daten);
    }

    private void HalleBauen(string g)
    {
        var stoff = _halle = new ShaderMaterial { Shader = GD.Load<Shader>(g + "halle.gdshader") };
        stoff.SetShaderParameter("farben", Stapel(g, "", Abschnitt));
        stoff.SetShaderParameter("richtungen", Stapel(g, "_richtung", Abschnitt));
        stoff.SetShaderParameter("zeichen", MitStufen(GD.Load<Texture2D>(g + "zeichen.png")));
        var z = _welt.Raum.Zeichen;
        stoff.SetShaderParameter("zeichen_ort", new Vector3(z[0], z[1], z[2]));
        stoff.SetShaderParameter("abschnitt", Abschnitt);
        var (bild, schatten) = _welt.Raum.Plan is null ? WachtHalle.Bauen(_welt.Raum, n => _teile[n]) : WachtHalle.AusPlan(_welt.Raum, n => _teile[n], _welt.Offen);
        AddChild(new MeshInstance3D { Name = "Halle", Mesh = bild, MaterialOverride = stoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(new MeshInstance3D { Name = "Hallenschatten", Mesh = schatten, MaterialOverride = ArkadeFesthalten.Halten(new StandardMaterial3D { CullMode = BaseMaterial3D.CullModeEnum.Disabled }), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
        // Wachfeuer: Steinring, Scheite und Glut baut die Halle selbst (WachtHalle.Wachfeuer); hier nur der Ort fuer Flammen und Funken
        foreach (var d in _welt.Raum.Dinge.Where(d => d.Teil == "wachfeuer")) { _wachfeuer.Add(new Vector3(d.Ort[0], 0, d.Ort[1])); }
    }

    /// <summary>Dreiecke, die die Netze eines Raums ins Bild bringen (Halle und ihr Schatten); der hoehere Wert aus Tueren zu und Tueren offen.</summary>
    public int HalleDreiecke(WachtRaum raum)
    {
        static int Zaehlen(ArrayMesh n) => Enumerable.Range(0, n.GetSurfaceCount()).Sum(i => (n.SurfaceGetArrayIndexLen(i) is > 0 and var k ? k : n.SurfaceGetArrayLen(i)) / 3);
        int Raum(int[] offen)
        {
            var (bild, schatten) = WachtHalle.AusPlan(raum, n => _teile[n], offen);
            using (bild) { using (schatten) { return Zaehlen(bild) + Zaehlen(schatten); } }
        }
        return Math.Max(Raum([]), Raum([.. Enumerable.Range(0, raum.Plan!.Tueren.Count)]));
    }

    private readonly List<Vector3> _wachfeuer = [];

    private WachtSchatten _heldSchatten = null!, _gegnerSchatten = null!;

    /// <summary>Aufrufe fuer den Schatten der Laterne: ein Koerpernetz, hoechstens sechs Seiten.</summary>
    public int LaternenAufrufe => _heldlicht.ShadowEnabled ? 6 : 0;

    private void SchattenBauen()
    {
        var r = _welt.Raum;
        // nicht hoeher als noetig: was unter dem Licht der Laterne bleibt (2,35 m ueber dem Helden), zeichnet dessen Schattenseite nach oben nicht mit;
        // nur ein Boss springt und fliegt
        var hoch = _welt.BossLebt ? 8 : 2.2f + (r.Plan is { Hoch.Count: > 0 } ? WachtRaum.Podest : 0);
        var raum = new Aabb(new Vector3(-1, -0.6f, -1), new Vector3(r.Breite + 2, hoch + 0.6f, r.Tiefe + 2));
        AddChild(_heldSchatten = WachtSchatten.Bauen(1, raum));
        AddChild(_gegnerSchatten = WachtSchatten.Bauen(1 | LaternenEbene, raum));
    }

    private void SchattenZeichnen()
    {
        if (!_mond.ShadowEnabled && !_heldlicht.ShadowEnabled) { return; }
        _heldSchatten.Anfang();
        Held.Schatten(_heldSchatten);
        _heldSchatten.Ende();
        _gegnerSchatten.Anfang();
        foreach (var s in _welt.Raum.Saeulen)
        {
            // Schaft und Sockel; der Schaft reicht etwas in den Boden, damit sein rundes Ende den Schatten nicht vom Fuss loest
            var o = new Vector3(s.Ort[0], 0, s.Ort[1]);
            var hoch = MathF.Min(2.2f, s.Hoch + 0.44f);
            _gegnerSchatten.Dazu(new Transform3D(Basis.FromScale(new Vector3(0.36f, (hoch + 0.5f) / 2, 0.36f)), o + new Vector3(0, (hoch - 0.5f) / 2, 0)));
            _gegnerSchatten.Dazu(new Transform3D(Basis.FromScale(new Vector3(0.52f, 0.32f, 0.52f)), o + new Vector3(0, 0.08f, 0)));
        }
        foreach (var f in _figuren.Values) { f.Schatten(_gegnerSchatten); }
        _gegnerSchatten.Ende();
    }

    /// <summary>Nur fuer die Tascheprobe: ein Pruefbild des Wachfeuers ohne Flammen und Lichthof, damit man Scheite, Glut und Kohlen darunter sieht.</summary>
    public bool OhneFlammenFuerProbe { get; set; }

    private OmniLight3D Lampe(Color farbe, float candela, float weit, Vector3 ort)
    {
        var l = new OmniLight3D { LightColor = farbe, LightEnergy = candela * Licht, OmniRange = weit, OmniAttenuation = 1.7f, LightSpecular = 0.4f, Position = ort };
        AddChild(l);
        return l;
    }

    /// <summary>Abschnitt des Raums (0 Klosterruine, 1 Gruft, 2 Glutschlund): jeder hat sein eigenes Licht und seinen eigenen Stein (ARK-46 Fund 5).</summary>
    private int Abschnitt => _welt.Raum.Plan?.Abschnitt ?? 0;

    /// <summary>
    /// Belichtung der Halle, in Vulkan und OpenGL gleich (ARK-63 2a/3a). Vorher OpenGL 0,8 statt 1,2 und Figuren dort mal 1,25: beides glich nur aus,
    /// dass die Stoffe in OpenGL ihre Ausgabe nicht in Bildschirmwerte umrechneten (jetzt ausgeben() in jedem Stoff der Laternenwacht).
    /// </summary>
    private const float Belichtung = 1.2f;

    private void LichtBauen()
    {
        // Klosterruine: kuehles Mondlicht; Gruft: fahles gruenes Licht, dunkler; Glutschlund: roter Widerschein von unten
        var (grund, umher, umherStaerke, mond, mondStaerke) = Abschnitt switch
        {
            1 => (new Color("04080a"), new Color("5e807a"), 0.42f, new Color("8fdcc4"), 1.35f),
            2 => (new Color("120504"), new Color("8c4a3a"), 0.46f, new Color("ff9058"), 1.25f),
            _ => (new Color("07080b"), new Color("7b7896"), 0.50f, new Color("8fb0e8"), 1.6f),
        };
        _umgebung = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = grund,
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = umher, AmbientLightEnergy = umherStaerke,
            TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapWhite = 8,
            TonemapExposure = Belichtung,
            GlowIntensity = 0.55f, GlowBloom = 0, GlowHdrThreshold = 1.1f,
        };
        AddChild(new WorldEnvironment { Environment = _umgebung });
        _mond = new DirectionalLight3D
        {
            LightColor = mond, LightEnergy = mondStaerke * Licht, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 34,
            ShadowBlur = 1.2f, LightSpecular = 0.4f, ShadowBias = 0.3f,
        };
        AddChild(_mond);
        _mond.LookAtFromPosition(new Vector3(-9, 13, -3), Vector3.Zero);
        // schwaches Licht von der Kamera her nur auf Figuren, damit niemand im Dunkeln verschwindet
        AddChild(new DirectionalLight3D { LightColor = new Color(1f, 0.93f, 0.84f), LightEnergy = 0.20f, RotationDegrees = new Vector3(-40, Drehung + 20, 0), LightCullMask = FigurenEbene, LightSpecular = 0.2f });

        var r = _welt.Raum;
        foreach (var f in r.Feuer) { _feuer.Add((Lampe(new Color("ff8a30"), 18, 8, new Vector3(f[0], 1.9f, f[1])), 18 * Licht, f[0] * 1.7f)); }
        foreach (var b in r.BoegenLinks.Where(b => b.Art == "glut")) { Lampe(new Color("ff5020"), 30, 7, new Vector3(0.5f, 1.4f, b.Bei)); }
        foreach (var b in r.BoegenHinten.Where(b => b.Art == "gang")) { Lampe(new Color("7aa0ff"), 14, 7, new Vector3(b.Bei, 1.6f, 0.6f)); }
        _heldlicht = Lampe(new Color("ffb860"), 19, 10, Vector3.Zero);
        // das Licht um den Helden zeichnet bis zu sechs Schattenseiten: nur Saeulen und Gegner, sonst liefe allein dafuer die ganze Halle sechsmal mit
        _heldlicht.ShadowCasterMask = LaternenEbene;
        _seelenlicht = Lampe(new Color("40f0d0"), 0, 4, Vector3.Zero);
    }

    /// <summary>Licht und Schatten nach Stufe, die Szene bleibt dieselbe.</summary>
    public void Grafik(ArkadeGrafik g)
    {
        // OpenGL (Compatibility) zeichnet jedes Licht mit Schatten in einem eigenen Durchgang und zaehlt ihn erst NACH der Umrechnung in
        // Bildschirmwerte dazu: Mond mit Schatten plus Umgebungslicht ergab dort Bildschirmwert(Umgebung) + Bildschirmwert(Mond) statt
        // Bildschirmwert(Umgebung + Mond), die Hallen wurden 1,2- bis 1,5-mal heller als in Vulkan (ARK-63, Meldung AR-15; auch mit Godots
        // eigenem StandardMaterial3D gemessen). Ohne Schatten liegen alle Lichter im ersten Durchgang und beide Darsteller zeigen dasselbe.
        // Darum werfen in OpenGL weder Mond noch Heldenlicht Schatten; das spart dort ausserdem den zweiten Durchgang.
        // Gegenprobe: --wacht-gl-mondschatten laesst den Mond in OpenGL wieder Schatten werfen (Bossprobe zeigt dann die alte Helligkeit).
        var gl = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
        var mondGl = Array.IndexOf(OS.GetCmdlineUserArgs(), "--wacht-gl-mondschatten") >= 0;
        _mond.ShadowEnabled = g == ArkadeGrafik.Hoch && (!gl || mondGl);
        _heldlicht.ShadowEnabled = g == ArkadeGrafik.Hoch && !gl;
        _umgebung.GlowEnabled = g != ArkadeGrafik.Niedrig;
        _flecken = g != ArkadeGrafik.Hoch;
    }

    // ---------- Zeiger ----------

    /// <summary>Punkt am Boden und Gegner unter einem Bildpunkt.</summary>
    public (NVec? Boden, int Gegner) Unter(Vector2 bildpunkt)
    {
        var (von, hin) = (Kamera.ProjectRayOrigin(bildpunkt), Kamera.ProjectRayNormal(bildpunkt));
        var (gegner, nah) = (0, 0.45f);
        foreach (var (nr, f) in _figuren)
        {
            var p = Geometry3D.GetClosestPointsBetweenSegments(von, von + (hin * 60), f.Position + new Vector3(0, 0.3f, 0), f.Position + new Vector3(0, 1.35f, 0));
            var weit = p[0].DistanceTo(p[1]);
            if (weit < nah) { (gegner, nah) = (nr, weit); }
        }
        return (new Plane(Vector3.Up, 0).IntersectsRay(von, hin) is { } b ? new NVec(b.X, b.Z) : null, gegner);
    }

    /// <summary>Welche Tuer liegt unter dem Bildpunkt (null = keine)?</summary>
    public int? TuerUnter(Vector2 bildpunkt)
    {
        var (von, hin) = (Kamera.ProjectRayOrigin(bildpunkt), Kamera.ProjectRayNormal(bildpunkt));
        return _welt.Raum.TuerUnter(new(von.X, von.Y, von.Z), new(hin.X, hin.Y, hin.Z));
    }

    /// <summary>Nur zum Pruefen (Tuerprobe): andere Welt im selben Raum, die Kamera steht sofort ueber dem Helden.</summary>
    public void WeltFuerProbe(WachtWelt welt) => _welt = welt;

    public void KameraFuerProbe() => Kamera.Position = (_blick = Blickpunkt(Welt(_welt.Ort))) + (Kamera.Basis.Z * Abstand);

    /// <summary>So viel kuerzer sieht ein Meter Boden vom Betrachter weg aus als einer quer (Blick schraeg herab).</summary>
    public float Stauchung { get; } = MathF.Sin(Mathf.DegToRad(Neigung));

    public Vector2 Bildpunkt(Vector3 ort) => Kamera.UnprojectPosition(ort);

    public Vector3? Figurenort(int nr) => _figuren.TryGetValue(nr, out var f) ? f.Position : null;

    public int Figurenzahl => 1 + _figuren.Count + _zerfallend.Count;

    // ---------- Ablauf ----------

    /// <summary>Vor jedem Takt: Lage merken, damit das Bild zwischen zwei Takten weich bleibt.</summary>
    public void Merken()
    {
        _heldVorher = _welt.Ort;
        foreach (var g in _welt.Gegner) { _vorher[g.Nr] = g.Ort; }
        foreach (var s in _welt.Seelen) { _vorher[s.Nr] = s.Ort; }
    }

    private Vector3 Mischen(int nr, NVec jetzt, float anteil)
    {
        var p = _vorher.TryGetValue(nr, out var v) ? NVec.Lerp(v, jetzt, anteil) : jetzt;
        return Welt(p, _welt.Raum.Hoehe(p));
    }

    public void Klickring(NVec ort) => _ringe.Add((Welt(ort, 0.03f), 0, 0.38f, 0.42f, 0.12f, 0.72f, new Color(1f, 0.81f, 0.44f, 0.95f)));

    public void Ereignis(in WachtEreignis e)
    {
        var o = Welt(e.Ort, 1f);
        switch (e.Art)
        {
            case WachtArt.Schlag: Held.Schlag(e.Nr); (_schlagAlter, _schlagNr) = (0, e.Nr); break;
            case WachtArt.Treffer:
                if (_figuren.TryGetValue(e.Nr, out var g)) { g.Getroffen(e.Wert > 10); }
                _teilchen.Stoss(o + new Vector3(0, 0.1f, 0), new Color(1f, 0.72f, 0.30f), 9, 2.6f, 0.35f, 0.055f);
                break;
            case WachtArt.Zerfallen:
                if (_figuren.Remove(e.Nr, out var z))
                {
                    z.Zerfallen();
                    _zerfallend.Add(z);
                    _teilchen.Stoss(o, new Color(1f, 0.38f, 0.10f), 16, 2.3f, 0.8f, 0.065f, -1f);
                    _teilchen.Stoss(o, new Color(0.10f, 0.08f, 0.08f), 16, 1.4f, 1.2f, 0.10f, -1.4f);
                }
                break;
            case WachtArt.HeldGetroffen: Held.Getroffen(); _wackeln = 0.22f; break;
            case WachtArt.HeldGefallen: Held.Fallen(); break;
            case WachtArt.Seele: _teilchen.Stoss(o, new Color(0.38f, 0.90f, 0.81f), 8, 1.6f, 0.4f, 0.05f, 2f); break;
            case WachtArt.Seelenhieb:
                for (var i = 0; i < 3; i++) { _ringe.Add((o - new Vector3(0, 0.05f + (0.12f * i), 0), -0.05f * i, 0.42f, 0.7f, _welt.Z.Seelenhieb.Radius + 0.3f - (0.3f * i), 0.80f, new[] { new Color(0.55f, 1f, 0.92f, 0.6f), new Color(0.31f, 0.94f, 0.85f, 0.5f), new Color(0.13f, 0.66f, 0.56f, 0.45f) }[i])); }
                _teilchen.Stoss(o, new Color(0.38f, 1f, 0.85f), 22, 4.2f, 0.5f, 0.06f, -1f);
                (_blitz, _wackeln) = (1, 0.12f);
                break;
            case WachtArt.Eisenhaut: _teilchen.Ring(Welt(e.Ort, 0.1f), new Color(0.72f, 0.80f, 0.92f), 24, 0.55f); break;
            case WachtArt.Geheilt: _teilchen.Ring(Welt(e.Ort, 0.12f), new Color(1f, 0.78f, 0.36f), 30, 0.55f); _aufflammen = 1; break;
            case WachtArt.Ausgewichen: Held.Rolle(_welt.Z.Held.AusweichDauer); _teilchen.Stoss(Welt(e.Ort, 0.12f), new Color(0.28f, 0.26f, 0.26f), 9, 1.6f, 0.4f, 0.07f, 0.5f); break;
            case WachtArt.Truhe or WachtArt.Schnipsel:
                // Truhe steht jetzt offen, der Schnipsel ist weg: nur das Netz der Halle neu (ein Aufruf, kein neuer Raum)
                if (_welt.Raum.Plan is not null && GetNodeOrNull<MeshInstance3D>("Halle") is { } halle && GetNodeOrNull<MeshInstance3D>("Hallenschatten") is { } hs)
                {
                    var (neu, schatten) = WachtHalle.AusPlan(_welt.Raum, n => _teile[n], _welt.Offen);
                    (halle.Mesh, hs.Mesh) = (neu, schatten);
                }
                _teilchen.Stoss(Welt(e.Ort, 0.5f), new Color(1f, 0.72f, 0.30f), 18, 1.8f, 0.7f, 0.05f, 1.5f);
                break;
            case WachtArt.Wachfeuer: _teilchen.Ring(Welt(e.Ort, 0.12f), new Color(1f, 0.6f, 0.2f), 30, 0.7f); _aufflammen = 1; break;
            case WachtArt.Nachschub: _teilchen.Stoss(o, new Color(1f, 0.32f, 0.08f), 30, 2.4f, 0.9f, 0.08f, 0.5f); break;
            case WachtArt.BossHolt:
                if (_figuren.TryGetValue(e.Wert, out var boss) && Gefahr(e.Nr) is { } holt) { boss.Ausholen(holt.Angriff, holt.Warnung); }
                break;
            case WachtArt.BossSchlag when Gefahr(e.Nr) is { } f:
                var farbe = Gefahrfarbe(f.Angriff);
                var boden = Welt(e.Ort, 0.2f);
                switch (f.Angriff)
                {
                    case "blitz": _teilchen.Stoss(boden, new Color(0.7f, 0.85f, 1f), 18, 4f, 0.45f, 0.05f, 1f); _wackeln = MathF.Max(_wackeln, 0.14f); break;
                    case "glocke" or "sturz": _teilchen.Stoss(boden, new Color(0.45f, 0.40f, 0.36f), 22, 3f, 0.8f, 0.09f, 0.6f); _teilchen.Stoss(boden, farbe, 14, 3.5f, 0.5f, 0.05f, 1f); _wackeln = MathF.Max(_wackeln, 0.22f); break;
                    case "feuerkreis": _wackeln = MathF.Max(_wackeln, 0.18f); break;
                    case "welle": _wackeln = MathF.Max(_wackeln, 0.16f); break;
                    case "ruf": _teilchen.Ring(boden, farbe, 30, f.Radius); break;
                }
                break;
            case WachtArt.BossLandet: _teilchen.Stoss(Welt(e.Ort, 0.2f), new Color(0.45f, 0.40f, 0.36f), 26, 3.2f, 0.9f, 0.1f, 0.6f); _wackeln = MathF.Max(_wackeln, 0.25f); break;
            case WachtArt.BossRuf: _teilchen.Stoss(Welt(e.Ort, 1.5f), new Color(1f, 0.35f, 0.1f), 30, 3f, 0.9f, 0.08f, 0.5f); break;
        }
    }

    private WachtGefahr? Gefahr(int nr) => _welt.Gefahren.FirstOrDefault(f => f.Nr == nr);

    /// <summary>Farbe der Warnung je Angriff: Gloeckner glutrot, Donnerfuerst blau, Engel golden, sein Feuerkreis rot.</summary>
    private static Color Gefahrfarbe(string angriff) => angriff switch
    {
        "glocke" or "welle" => new Color(1f, 0.42f, 0.10f),
        "ruf" => new Color(0.85f, 0.18f, 0.08f),
        "blitz" or "kette" or "sprung" or "donnerschlag" => new Color(0.42f, 0.66f, 1f),
        "feuerkreis" => new Color(1f, 0.30f, 0.06f),
        _ => new Color(1f, 0.76f, 0.32f),
    };

    /// <summary>
    /// Punkte jeder Warnung am Boden im Bild (Bildpunkte): Rand und Inneres jedes Kreises, Ring der Welle, beide Kanten jeder Linie, die Scheibe ohne ihre
    /// Luecke. Fuer die Leiste (sie wird durchsichtig, wenn eine Warnung darunter liegt) und fuer die Bossprobe (Weisung ARK-46 Fund 4).
    /// </summary>
    public IEnumerable<Vector2> Warnpunkte(int dichte)
    {
        IEnumerable<NVec> Scheibe(NVec m, float r, float luecke = 0, float halb = -1)
        {
            yield return m;
            foreach (var anteil in new[] { 0.35f, 0.7f, 1f })
            {
                for (var i = 0; i < dichte; i++)
                {
                    var w = i * MathF.Tau / dichte;
                    if (halb >= 0 && MathF.Abs(MathF.IEEERemainder(w - luecke, MathF.Tau)) < halb) { continue; }
                    yield return m + (new NVec(MathF.Cos(w), MathF.Sin(w)) * r * anteil);
                }
            }
        }
        foreach (var f in _welt.Gefahren)
        {
            var punkte = f.Form switch
            {
                WachtGefahrForm.Kreis => Scheibe(f.Ort, f.Radius),
                WachtGefahrForm.Welle when !f.Scharf => Scheibe(f.Ort, 3.2f * Math.Clamp(f.Alter / MathF.Max(0.01f, f.Warnung), 0, 1)),
                WachtGefahrForm.Welle => Enumerable.Range(0, dichte * 2).Select(i => f.Ort + (new NVec(MathF.Cos(i * MathF.Tau / (dichte * 2)), MathF.Sin(i * MathF.Tau / (dichte * 2))) * (f.Ring + (f.Breite / 2)))),
                WachtGefahrForm.Linie => Enumerable.Range(0, dichte + 1).SelectMany(i =>
                {
                    var d = f.Bis - f.Ort;
                    var quer = d.LengthSquared() < 1e-6f ? NVec.Zero : NVec.Normalize(new NVec(-d.Y, d.X)) * (f.Breite / 2);
                    var p = f.Ort + (d * (i / (float)dichte));
                    return new[] { p + quer, p - quer };
                }),
                _ => Scheibe(f.Ort, f.Radius, MathF.Atan2(f.Bis.Y, f.Bis.X), f.Breite * MathF.PI / 180),
            };
            foreach (var p in punkte)
            {
                var o = Welt(p, 0.05f);
                if (!Kamera.IsPositionBehind(o)) { yield return Kamera.UnprojectPosition(o); }
            }
        }
    }

    /// <summary>Liegt ein Teil einer Warnung in dieser Flaeche des Bildes?</summary>
    public bool WarnungIn(Rect2 flaeche) => Warnpunkte(24).Any(flaeche.HasPoint);

    /// <summary>
    /// Warnungen der Bosse am Boden: ein Kreis, der sich fuellt, bis er trifft; ein Ring, der waechst; ein Streifen (Blitzkette, Feder); eine Scheibe mit
    /// dunkler Luecke (Feuerkreis). Danach kurz der Einschlag. Alles im einen Effekt-Aufruf.
    /// </summary>
    private void GefahrenZeichnen()
    {
        foreach (var f in _welt.Gefahren)
        {
            var farbe = Gefahrfarbe(f.Angriff);
            var t = Math.Clamp(f.Alter / MathF.Max(0.01f, f.Warnung), 0, 1);
            var nach = Math.Clamp((f.Alter - f.Warnung) / WachtGefahr.Nachleuchten, 0, 1);
            var puls = 0.8f + (0.2f * MathF.Sin(_zeit * 16));
            var o = Welt(f.Ort, 0.045f);
            switch (f.Form)
            {
                case WachtGefahrForm.Kreis when !f.Scharf:
                    if (f.Angriff == "sturz") { Stueck(o with { Y = 0.03f }, 2 * f.Radius * (0.3f + (0.7f * t)), new Color(0.01f, 0.01f, 0.015f, 0.75f), 0); }
                    Stueck(o, 2 * f.Radius, farbe with { A = 0.12f + (0.5f * t * t) }, 6, 0, 0, 0);
                    // ein innerer Ring laeuft zum Rand: wenn er ihn erreicht, trifft es
                    Stueck(o + new Vector3(0, 0.005f, 0), 2 * f.Radius * MathF.Max(0.05f, t), (farbe * 1.4f) with { A = 0.9f * puls }, 3, 0.86f, 0, 1);
                    break;
                case WachtGefahrForm.Kreis:
                    Stueck(o, 2 * f.Radius * (1 + (0.25f * nach)), (farbe * 2f) with { A = 1 - nach }, 6, 0, 0, 0);
                    Stueck(o + new Vector3(0, 0.6f, 0), 2.2f * f.Radius, farbe with { A = 0.7f * (1 - nach) }, 1);
                    if (f.Angriff == "blitz") { Stueck(Welt(f.Ort, 2.4f), 4.8f, farbe with { A = 0.9f * (1 - (nach * nach)) }, 8, f.Nr + (_zeit * 0.2f)); }
                    break;
                case WachtGefahrForm.Welle when !f.Scharf:
                    // vor dem Ausloesen: wie weit sie reichen wird, und ein pulsierender Kern am Boss
                    Stueck(o, 2 * f.Radius, farbe with { A = 0.05f + (0.1f * t) }, 6, 0.97f, 0, 0);
                    Stueck(o, 3.2f * t, (farbe * 1.4f) with { A = 0.9f * puls }, 3, 0.7f, 0, 1);
                    break;
                case WachtGefahrForm.Welle:
                    var aussen = f.Ring + (f.Breite / 2);
                    var schwinden = 1 - Math.Clamp((f.Ring - (f.Radius * 0.8f)) / (f.Radius * 0.2f), 0, 1);
                    Stueck(o, 2 * aussen, (farbe * 2f) with { A = 0.95f * schwinden }, 3, Math.Clamp((f.Ring - (f.Breite / 2)) / aussen, 0, 0.98f), 0, 1);
                    break;
                case WachtGefahrForm.Linie:
                    var d = f.Bis - f.Ort;
                    var lang = d.Length();
                    var lage = new Basis(Vector3.Up, MathF.Atan2(-d.Y, d.X)) * Basis.FromScale(new Vector3(lang, 1, f.Breite));
                    var mitte = Welt((f.Ort + f.Bis) / 2, 0.05f);
                    Stueck(new Transform3D(lage, mitte), (f.Scharf ? farbe * 2.2f : farbe) with { A = f.Scharf ? 1 - nach : 0.1f + (0.5f * t * t) }, 7);
                    if (f.Scharf && f.Angriff == "kette")
                    {
                        // der Strom springt zwischen den Einschlaegen: kleine Blitze entlang der Linie
                        for (var i = 1; i < 4; i++) { Stueck(Welt(f.Ort + (d * (i / 4f)), 0.9f), 1.8f, (farbe * 1.6f) with { A = 1 - nach }, 8, (i * 3.1f) + (_zeit * 0.4f)); }
                    }
                    if (f.Scharf && f.Angriff == "federn") { Stueck(Welt(f.Ort + (d * nach), 0.6f), 0.7f, (farbe * 2f) with { A = 1 - nach }, 1); }
                    break;
                case WachtGefahrForm.Scheibe:
                    var luecke = MathF.Atan2(f.Bis.Y, f.Bis.X);
                    var halb = f.Breite * MathF.PI / 180;
                    Stueck(o, 2 * f.Radius, (f.Scharf ? farbe * 2f : farbe) with { A = f.Scharf ? 1 - nach : 0.12f + (0.45f * t * t) }, 6, 0, luecke, halb);
                    // die beiden Kanten der Luecke als helle Linien, damit man sie sofort sieht
                    foreach (var kante in new[] { luecke - halb, luecke + halb })
                    {
                        var k = new System.Numerics.Vector2(MathF.Cos(kante), MathF.Sin(kante)) * f.Radius;
                        Stueck(new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-k.Y, k.X)) * Basis.FromScale(new Vector3(f.Radius, 1, 0.16f)), Welt(f.Ort + (k / 2), 0.055f)), new Color(1.6f, 0.9f, 0.5f, 1 - nach), 7);
                    }
                    // am Rand der Scheibe lodern Flammen, beim Ausloesen ueberall
                    var zahl = f.Scharf ? 26 : 14;
                    for (var i = 0; i < zahl; i++)
                    {
                        var w = i * MathF.Tau / zahl;
                        var ab = MathF.Abs(MathF.IEEERemainder(w - luecke, MathF.Tau));
                        if (ab < halb + 0.05f) { continue; }
                        var r2 = f.Scharf ? f.Radius * (0.35f + (0.6f * ((i * 7) % 10) / 10f)) : f.Radius * 0.96f;
                        var p = f.Ort + (new System.Numerics.Vector2(MathF.Cos(w), MathF.Sin(w)) * r2);
                        var gross = f.Scharf ? 1.4f * (1 - nach) : 0.35f + (0.55f * t);
                        Stueck(Welt(p, gross * 0.45f), gross, new Color(1.5f, 0.45f, 0.1f, 0.85f), 5, _zeit + i);
                    }
                    break;
            }
        }
    }

    private void Stueck(Transform3D lage, Color farbe, float art, float a = 0, float b = 0, float c = 0)
    {
        if (_n >= Hoechstens) { return; }
        _effekte.SetInstanceTransform(_n, lage);
        _effekte.SetInstanceColor(_n, farbe);
        _effekte.SetInstanceCustomData(_n++, new Color(art, a, b, c));
    }

    private void Stueck(Vector3 ort, float breit, Color farbe, float art, float a = 0, float b = 0, float c = 0) => Stueck(new Transform3D(Basis.FromScale(Vector3.One * breit), ort), farbe, art, a, b, c);

    /// <summary>Ein Bild zeichnen; <paramref name="anteil"/> = wie weit zwischen zwei Takten (0 bis 1).</summary>
    /// <param name="zeiger">Mauszeiger im Bild. Der Held schaut dorthin, wo der Zeiger in DIESEM Bild steht: die Regeln kennen nur die Kamera des vorigen Bildes,
    /// im Laufen laege der Blick sonst bei langsamen Bildern bis 25 Grad daneben.</param>
    /// <param name="echt">Wirklich vergangene Zeit fuer den Ruck der Kamera; in der Trefferpause steht <paramref name="zeit"/> still, der Ruck laeuft weiter.</param>
    public void Zeigen(float anteil, float zeit, Vector2? zeiger = null, float? echt = null)
    {
        _zeit += zeit;
        _n = 0;
        if (_welt.Tun == HeldTun.Hiebt && _welt.Zeit <= WachtWelt.Takt && zeit > 0) { Held.Hieb(_welt.Z.Seelenhieb.Dauer); }
        var held = Welt(NVec.Lerp(_heldVorher, _welt.Ort, anteil));
        var unten = _welt.Raum.Hoehe(new NVec(held.X, held.Z));
        if (unten < _heldHoehe - 0.01f && zeit > 0)
        {
            _fall += 9.81f * zeit;
            _heldHoehe = MathF.Max(unten, _heldHoehe - (_fall * zeit));
        }
        // hinauf mit hoechstens anderthalb Podesthoehen je halbe Sekunde: seitlich auf die Treppe ist es ein Schritt, kein Sprung
        else { (_heldHoehe, _fall) = (zeit > 0 ? MathF.Min(unten, _heldHoehe + (3 * WachtRaum.Podest * zeit)) : unten, 0); }
        held.Y = _heldHoehe;
        KameraFuehren(held, zeit, echt ?? zeit);
        var blick = _welt.Blick;
        if (zeiger is { } z && _welt.BlickFrei && Unter(z) is var (boden, gegner) && (Figurenort(gegner) is { } figur ? new NVec(figur.X, figur.Z) : boden) is { } da
            && da - new NVec(held.X, held.Z) is var hin && hin.Length() > 0.12f) { blick = NVec.Normalize(hin); }
        Held.Zeigen(_welt, blick, held, zeit);
        _halle.SetShaderParameter(HeldOrt, held + new Vector3(0, 0.9f, 0));
        foreach (var g in _welt.Gegner) { (_figuren.TryGetValue(g.Nr, out var f) ? f : Neu(g)).Zeigen(g, Mischen(g.Nr, g.Ort, anteil), zeit, _welt.Z); }
        for (var i = _zerfallend.Count - 1; i >= 0; i--) { if (_zerfallend[i].ZerfallWeiter(zeit)) { _zerfallend[i].QueueFree(); _zerfallend.RemoveAt(i); } }

        // Boden zuerst: Schatten, dann Ringe
        void Fleck(Vector3 o, float a) => Stueck(o with { Y = o.Y + 0.02f }, 1.25f, new Color(0.01f, 0.01f, 0.015f, a), 0);
        var dunkel = _flecken ? 0.62f : 0.28f;
        Fleck(held, dunkel);
        foreach (var f in _figuren.Values) { Fleck(f.Position, dunkel); }
        if (Figurenort(Markiert) is { } ziel) { Stueck(ziel with { Y = 0.035f }, 1.24f, new Color(1.0f, 0.10f, 0.04f), 3, 0.86f, 0, 1); }
        if (_welt.Eisen > 0) { Stueck(held with { Y = 0.04f }, 1.35f, new Color(0.70f, 0.80f, 0.95f, 0.9f), 3, 0.88f, 0, MathF.Min(1, _welt.Eisen / _welt.Z.Eisenhaut.Dauer)); }
        GefahrenZeichnen();
        RingeZeichnen(zeit);
        Schwung(held, zeit);
        FeuerZeichnen(zeit);
        SeelenZeichnen(anteil, zeit);
        foreach (var s in _welt.Geschosse) { Stueck(Welt(s.Ort + (s.Richtung * (s.Werte.Tempo * WachtWelt.Takt * anteil)), 1.05f), 0.45f, new Color(1.5f, 1.2f, 0.7f, 0.95f), 1); }
        HeldlichtFuehren(held, zeit);
        SchattenZeichnen();
        _teilchen.Weiter(zeit, (o, g, d, farbe) => Stueck(o, g, farbe, 2, d));
        _effekte.VisibleInstanceCount = _n;
        // eine leere Liste zaehlt in Godot sonst trotzdem als Zeichenaufruf (JR-35a)
        if (_effektknoten.Visible != _n > 0) { _effektknoten.Visible = _n > 0; }
    }

    /// <summary>Kurzer Stoss der Kamera in Schlagrichtung (Weisung ARK-81 L7), <paramref name="weit"/> Meter, nach etwa 0,15 s vorbei.</summary>
    public void Stossen(NVec richtung, float weit) => _stoss = Welt(richtung) * weit;

    private void KameraFuehren(Vector3 held, float zeit, float echt)
    {
        _blick = _blick.Lerp(Blickpunkt(held), 1 - MathF.Exp(-7 * zeit));
        _ruckZeit += echt;
        _wackeln = Mathf.MoveToward(_wackeln, 0, echt);
        var w = _wackeln * 0.3f;
        Kamera.Position = _blick + (Kamera.Basis.Z * Abstand) + new Vector3(MathF.Sin(_ruckZeit * 71) * w, MathF.Sin(_ruckZeit * 57) * w, 0) + _stoss;
        _stoss *= MathF.Exp(-20 * echt);
    }

    private void RingeZeichnen(float zeit)
    {
        for (var i = _ringe.Count - 1; i >= 0; i--)
        {
            var r = _ringe[i] with { Alter = _ringe[i].Alter + zeit };
            if (r.Alter >= r.Dauer) { _ringe.RemoveAt(i); continue; }
            _ringe[i] = r;
            if (r.Alter < 0) { continue; }
            var t = 1 - MathF.Pow(1 - (r.Alter / r.Dauer), 2);
            Stueck(r.Ort, 2 * Mathf.Lerp(r.Von, r.Bis, t), r.Farbe with { A = r.Farbe.A * (1 - (t * t)) }, 3, r.Innen, 0, 1);
        }
    }

    /// <summary>Lichtbogen hinter der Klinge, abwechselnd von rechts und links.</summary>
    private void Schwung(Vector3 held, float zeit)
    {
        _schlagAlter += zeit;
        var t = (_schlagAlter - 0.06f) / 0.20f;
        if (t is < 0 or > 1.5f) { return; }
        var kopf = Mathf.Lerp(-1.25f, 1.25f, MathF.Min(1, t));
        var laenge = MathF.Min(1.7f, 0.2f + (2.3f * MathF.Min(1, t)));
        var blick = _welt.Blick;
        var lage = new Basis(Vector3.Up, MathF.Atan2(-blick.X, -blick.Y)) * Basis.FromScale(new Vector3(_schlagNr % 2 == 1 ? -1 : 1, 1, 1) * 3.3f);
        Stueck(new Transform3D(lage, held + new Vector3(0, 1.05f, 0)), new Color(1f, 0.90f, 0.70f, 0.75f * Math.Clamp((1.5f - t) * 2, 0, 1)), 3, 0.55f, kopf - laenge, laenge / MathF.Tau);
    }

    /// <summary>Flammenzungen des Wachfeuers: Abstand von der Mitte, Richtung, Groesse, ob es der helle Kern ist (aussen rot, innen gelb).</summary>
    private static readonly (float Weit, float Winkel, float Gross, bool Kern)[] Zungen =
    [
        (0.13f, 0.4f, 0.50f, false), (0.14f, 2.5f, 0.46f, false), (0.12f, 4.4f, 0.54f, false), (0.20f, 1.5f, 0.32f, false),
        (0.21f, 3.6f, 0.30f, false), (0.19f, 5.6f, 0.34f, false), (0.04f, 0.0f, 0.62f, false),
        (0.05f, 1.2f, 0.40f, true), (0.06f, 3.3f, 0.36f, true), (0.07f, 5.2f, 0.33f, true), (0.17f, 0.9f, 0.20f, true),
    ];

    private void FeuerZeichnen(float zeit)
    {
        foreach (var (l, staerke, eigen) in _feuer)
        {
            var fl = 1 + (0.10f * MathF.Sin((_zeit * 11) + eigen)) + (0.07f * MathF.Sin((_zeit * 17.3f) + (eigen * 2)));
            l.LightEnergy = staerke * fl;
            var o = l.Position with { Y = 1.12f };
            Stueck(o + new Vector3(0, 0.3f, 0), 2.3f * fl, new Color(1f, 0.42f, 0.12f, 0.5f), 1);
            for (var i = 0; i < 3; i++)
            {
                var g = (0.62f + (0.14f * i)) * (0.92f + (0.1f * MathF.Sin((_zeit * (9 + i)) + eigen + i)));
                Stueck(o + new Vector3(MathF.Cos(i * 2.1f) * 0.11f, (g / 2) - 0.08f, MathF.Sin(i * 2.1f) * 0.11f), g, new Color(1.5f, 0.52f + (0.12f * i), 0.12f, 0.8f), 5, _zeit + (i * 0.7f) + eigen);
            }
            if (_wuerfel.NextSingle() < zeit * 6) { _teilchen.Stoss(o + new Vector3(0, 0.3f, 0), new Color(1f, 0.55f, 0.2f), 1, 0.35f, 1.4f, 0.03f, 1.2f); }
        }
        // Wachfeuer: Flammen ueber den Scheiten, Funken steigen auf (ohne eigenes Licht, das kostet Schatten). Statt einer grossen Flamme viele
        // Zungen verschieden gross, hoch und hell, ueber die Glut verteilt und je fuer sich flackernd: so wirkt das Feuer aus jeder Richtung
        // rund und nicht wie ein flaches Blatt (ARK-46 Frage 1 a). Alles im einen Zeichenaufruf der Effekte.
        foreach (var w in OhneFlammenFuerProbe ? [] : _wachfeuer)
        {
            var eigen = w.X * 1.3f;
            // Lichthof um das Feuer und ein innerer ueber den Flammen, nicht auf den Scheiten (ARK-56 Fund 4). So schwach wie er unter OpenGL zu sehen war:
            // dort wurde er (wie jeder Effekt) als Bildschirmwert genommen und kam etwa mit Staerke hoch 2,2 heraus (0,45 -> 0,17; 0,4 -> 0,13), Vulkan
            // zeigte ihn voll und legte einen Schleier ueber Steine und Boden (ARK-63 Fund 7). Jetzt rechnen beide gleich, darum die Staerken selbst kleiner
            Stueck(w + new Vector3(0, 0.30f, 0), 2.4f, new Color(1f, 0.42f, 0.12f, 0.17f), 1);
            Stueck(w + new Vector3(0, 0.40f, 0), 0.9f, new Color(1f, 0.55f, 0.18f, 0.13f), 1);
            for (var i = 0; i < Zungen.Length; i++)
            {
                var (weit, winkel, gross, kern) = Zungen[i];
                var takt = (_zeit * (7.5f + (i * 0.9f))) + eigen + (i * 1.7f);
                var g = gross * (0.86f + (0.14f * MathF.Sin(takt)) + (0.06f * MathF.Sin(takt * 2.3f)));
                var ort = w + new Vector3(MathF.Cos(winkel) * weit, 0.08f + (g / 2) - 0.05f, MathF.Sin(winkel) * weit);
                var farbe = kern ? new Color(1.6f, 0.85f, 0.25f, 0.9f) : new Color(1.35f, 0.32f + (0.04f * (i % 3)), 0.06f, 0.75f);
                Stueck(ort, g, farbe, 5, _zeit + (i * 0.37f) + eigen);
            }
            if (_wuerfel.NextSingle() < zeit * 8) { _teilchen.Stoss(w + new Vector3(0, 0.5f, 0), new Color(1f, 0.55f, 0.2f), 1, 0.4f, 1.6f, 0.03f, 1.3f); }
        }
        foreach (var k in _welt.Raum.Kerzen) { Stueck(new Vector3(k[0], 0.42f, k[1]), 1.5f + (0.08f * MathF.Sin((_zeit * 8) + k[0])), new Color(1f, 0.60f, 0.22f, 0.5f), 1); }
        // schwebender Staub im Licht
        if (_wuerfel.NextSingle() < zeit * 9)
        {
            var o = _blick + new Vector3((_wuerfel.NextSingle() - 0.5f) * 13, 0.3f + (_wuerfel.NextSingle() * 2), (_wuerfel.NextSingle() - 0.5f) * 13);
            _teilchen.Stoss(o, _wuerfel.Next(2) == 0 ? new Color(0.9f, 0.55f, 0.25f) : new Color(0.45f, 0.52f, 0.66f), 1, 0.12f, 2.6f, 0.022f, 0.03f);
        }
    }

    private void SeelenZeichnen(float anteil, float zeit)
    {
        foreach (var s in _welt.Seelen)
        {
            var o = Mischen(s.Nr, s.Ort, anteil) + new Vector3(0, 0.48f + (MathF.Sin((_zeit * 2.6f) + s.Nr) * 0.07f), 0);
            var da = MathF.Min(1, s.Alter * 3.5f);
            Stueck(o with { Y = 0.03f }, 2.0f * da, new Color(0.16f, 0.80f, 0.68f, 0.45f), 1);
            Stueck(o, 1.15f * da, new Color(0.20f, 0.85f, 0.72f, 0.75f), 1);
            Stueck(o + new Vector3(0, 0.06f, 0), 0.5f * da, new Color(0.38f, 1.0f, 0.86f), 4, _zeit + s.Nr);
        }
        _blitz = Mathf.MoveToward(_blitz, 0, zeit * 2.6f);
        var nah = _welt.Seelen.MinBy(s => NVec.DistanceSquared(s.Ort, _welt.Ort));
        if (_blitz > 0) { (_seelenlicht.Position, _seelenlicht.LightEnergy, _seelenlicht.OmniRange) = (Welt(_welt.Ort, 1.6f), 16 * Licht * _blitz, 6); return; }
        _seelenlicht.OmniRange = 4;
        _seelenlicht.LightEnergy = Mathf.MoveToward(_seelenlicht.LightEnergy, nah is null ? 0 : 4 * Licht, zeit * 5);
        if (nah is not null) { _seelenlicht.Position = Welt(nah.Ort, 0.8f); }
    }

    private void HeldlichtFuehren(Vector3 held, float zeit)
    {
        _aufflammen = Mathf.MoveToward(_aufflammen, 0, zeit * 1.3f);
        if (!_welt.Lebt) { _tot += zeit; }
        var an = _welt.Lebt ? 1 : Math.Max(0.12f, 1 - (_tot * 0.6f));
        // wie in der Skizze: das Licht steht etwas ueber und zur Kamera hin vor dem Helden, sonst laege sein Gesicht im Dunkeln
        _heldlicht.Position = _heldlicht.Position.DistanceTo(held) > 6 ? held + new Vector3(0.55f, 2.35f, 0.75f) : _heldlicht.Position.Lerp(held + new Vector3(0.55f, 2.35f, 0.75f), 1 - MathF.Exp(-14 * zeit));
        _heldlicht.LightEnergy = (19 + (22 * _aufflammen) + (0.7f * MathF.Sin(_zeit * 9)) + (0.4f * MathF.Sin(_zeit * 14.3f))) * Licht * an;
        var lampe = Held.Laterne.GlobalPosition + new Vector3(0, -0.25f, 0);
        Stueck(lampe, (0.75f + (_aufflammen * 1.6f)) * an, new Color(1f, 0.62f, 0.24f, 0.55f), 1);
    }

    /// <summary>Kamera folgt dem Helden; er steht etwas ueber der Bildmitte, weil unten die Leiste liegt.</summary>
    private Vector3 Blickpunkt(Vector3 held)
    {
        var r = _welt.Raum;
        var p = held + new Vector3(0.45f, 0, 0.45f);
        // in kleinen Kammern steht die Kamera ueber der Mitte
        static float Klemmen(float x, float a, float b) => a > b ? (a + b) / 2 : Math.Clamp(x, a, b);
        return new Vector3(Klemmen(p.X, 3.5f, r.Breite - 3), 0.6f, Klemmen(p.Z, 3.5f, r.Tiefe - 3));
    }

    public override void _ExitTree() => _bewegungen.Dispose();
}
