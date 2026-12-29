using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Zeichnet den Spielstand. Sparsam nach den Grenzen (125 000 Dreiecke seit ARK-78, 32 Aufrufe mit Schatten): Gelaende, Wasser und alle festen
/// Dinge je ein Netz; Gebaeude zusammen ein Netz (neu gebaut, wenn sich etwas aendert; Baustellen wachsen im Shader von unten);
/// alle Menschen eine MultiMesh (Jacke je Figur, Beine schwingen im Shader), dazu Werkzeug/Last und Huete je eine MultiMesh;
/// je Wesen-Art eine MultiMesh. Baeume werden je Bild nur gezeichnet, wenn sie im Bild sind (eigene Auswahl fuer die MultiMesh).
/// </summary>
public sealed partial class AeBild : Node3D
{
    private AeSim _sim = null!;
    private readonly Dictionary<string, Mesh> _m = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Vector3[] V, Vector3[] N, Color[] C, Vector2[] U2, float[] L, float H)> _arrays = new(StringComparer.Ordinal);
    public Camera3D Kamera { get; private set; } = null!;
    private DirectionalLight3D _sonne = null!;
    private Godot.Environment _umwelt = null!;
    private ProceduralSkyMaterial _himmel = null!;
    private Image _nebelBild = null!;
    private ImageTexture _nebel = null!;
    private readonly List<ShaderMaterial> _mitNebel = [];

    /// <summary>Alle Stoffe der Szene mit eigenem Shader (nur fuer die Probe <c>rechenzeit</c>).</summary>
    internal IReadOnlyList<ShaderMaterial> MitNebel => _mitNebel;
    private ShaderMaterial _gelaendeMat = null!;
    private MeshInstance3D _natur = null!, _gebaeude = null!, _geist = null!, _effekte = null!, _vorschau = null!, _drache = null!;
    private MultiMeshInstance3D _baum0 = null!, _baum1 = null!, _felsen = null!, _leute = null!, _hand = null!, _kopf = null!;
    private readonly Dictionary<WesenArt, MultiMeshInstance3D> _wesen = [];
    private readonly List<OmniLight3D> _lichter = [];
    private ShaderMaterial _geistMat = null!, _vorschauMat = null!;
    private float _fortschrittStand = -1;
    private Transform3D _letzteKamera;
    public HashSet<int> Auswahl { get; } = [];
    public int GewaehltesWesen { get; set; } = -1;
    public int GewaehltesGebaeude { get; set; } = -1;
    public bool Schatten { get; set; } = true;

    /// <summary>Nur fuer die Proben: Wesen bzw. Leute ausblenden (Maske = Bild mit minus Bild ohne).</summary>
    public bool WesenZeigen { get; set; } = true;

    public bool LeuteZeigen { get; set; } = true;

    public const string NebelTeil = """
        uniform sampler2D nebel : filter_linear, repeat_disable;
        uniform vec4 bereich;
        varying vec3 welt;
        float erkundet(vec3 w) { return texture(nebel, vec2((w.x - bereich.x) * bereich.z, (w.z - bereich.y) * bereich.w)).r; }
        // Mondlicht ist fast nur blau, gruene Pflanzen haben kaum Blau: Wald und Wiese waeren draussen schwarz. Nachts darum wie fuer das Auge
        // blasser und heller (anteil = Nacht, im Lichtkreis 0)
        vec3 nachts(vec3 c, float anteil) { return mix(c, dot(c, vec3(0.3, 0.59, 0.11)) * vec3(1.2, 2.2, 0.85), anteil * 0.8); }
        vec3 neblig(vec3 c, float e) { return mix(vec3(0.045, 0.06, 0.055), c, 0.18 + (0.82 * e)); }
        """;

    private static string Bau(string vertexZusatz, string fragmentZusatz, string modus = "cull_disabled") => $$"""
        shader_type spatial;
        render_mode {{modus}};
        {{NebelTeil}}
        uniform float leucht_faktor = 1.0;
        {{LichtTeil}}
        {{vertexZusatz}}
        void fragment() {
            float e = erkundet(welt);
            {{fragmentZusatz}}
            // Lichtkreis (Weisung AE-33 Fund 2): im Kreis bekommt jede Flaeche Licht, auch die von allen Lampen abgewandte Seite
            float innen = licht_innen(welt);
            EMISSION += ALBEDO * vec3(1.0, 0.8, 0.6) * innen * nacht * fuellung;
            // Proben: 1 = Maske (gruen im Kreis, blau draussen), 2 = eigene Farbe ohne Licht (Vergleichswert fuer die Mindesthelligkeit)
            if (pruef > 0) { EMISSION = pruef == 1 ? (innen > 0.5 ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0)) : ALBEDO; ALBEDO = vec3(0.0); ROUGHNESS = 1.0; SPECULAR = 0.0; METALLIC = 0.0; }
        }
        """;

    // Lichtkreise nachts wie im Gelaende: innen = 1 im Kreis, am Rand 2 m weich. Die Godot-Lichter (oben ueber dem Feuer) beleuchten nur die
    // ihnen zugewandten Flaechen; nachts ist das Umgebungslicht fast null. Ohne diese Fuellung blieben abgewandte Daecher und Waende im Kreis
    // pechschwarz (AEA-8 Bilder 8-10, 17, 18, 20), obwohl der Boden daneben hell ist.
    private const string LichtTeil = """
        uniform vec4 lichter[16];
        uniform int anzahl = 0;
        uniform float nacht = 0.0;
        uniform float fuellung = 0.55;
        uniform int pruef = 0;
        float licht_innen(vec3 w) {
            float innen = 0.0;
            for (int i = 0; i < anzahl; i++) {
                float d = length(w.xz - lichter[i].xy);
                innen = max(innen, smoothstep(lichter[i].z, lichter[i].z - 2.0, d) * lichter[i].w);
            }
            return innen;
        }
        """;

    // Gebaeude: UV.x = Hoehe im Modell (0..1), UV.y = Baufortschritt; was darueber liegt, ist noch nicht gebaut
    // Stoff und Bildlage: AeKulisse. Laub wiegt sich leicht (je hoeher, desto mehr), Stein und Holz stehen still.
    private const string GebVertex = "welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; " + AeKulisse.StoffVertex + """
         if (schicht >= 11 && schicht < 32) {
            float w = sin(TIME * 1.1 + welt.x * 0.35 + welt.z * 0.2) + 0.5 * sin(TIME * 2.3 + welt.z * 0.9);
            VERTEX.xz += vec2(0.018, 0.01) * w * max(0.0, VERTEX.y);
        }
        """;

    private static string GebFragment(string zuerst) => zuerst + " if (!FRONT_FACING) { NORMAL = -NORMAL; } " + AeKulisse.StoffFragment + """
        vec3 grundton = COLOR.rgb * stoff_farbe;
        if (schicht >= 11 && schicht < 32) { float draussen = nacht * (1.0 - licht_innen(welt)); grundton = nachts(grundton, draussen) * (1.0 + 0.7 * draussen); }
        ALBEDO = neblig(grundton, e);
        ROUGHNESS = schicht > 0 && schicht < 32 ? stoff_rau : 0.75 - UV2.y * 0.5;
        SPECULAR = schicht >= 11 && schicht < 32 ? 0.15 : 0.4;
        EMISSION = COLOR.rgb * UV2.x * 1.4 * leucht_faktor * e;
        """;

    // Die Modelle tragen nach aussen gerichtete Normalen (bau.gd, „mitte“), ihre Dreiecke sind aber nicht alle gleich herum gewickelt.
    // Ohne Rueckseiten-Abschnitt dreht Godot die Normale auf der Rueckseite um: Daecher zeigten dann nach innen und blieben nachts schwarz.
    private static readonly string GebShader = Bau(AeKulisse.StoffTeil + "void vertex() { " + GebVertex + " }", GebFragment("if (UV.x > UV.y + 0.001) { discard; }"));

    // Baeume stehen immer ganz (kein Baufortschritt)
    private static readonly string BaumShader = Bau(AeKulisse.StoffTeil + "void vertex() { " + GebVertex + " }", GebFragment(""));

    // Gras und Blumen schrumpfen zur Ferne hin weg
    private static readonly string GrasShader = Bau(AeKulisse.StoffTeil + "void vertex() { " + GebVertex +
        $" VERTEX *= smoothstep({AeKulisse.Weit}.0, {AeKulisse.Weit - 16}.0, distance(welt, CAMERA_POSITION_WORLD)); }}",
        // im Lichtkreis derselbe warme Grundton wie im Gelaende, sonst stehen die Halme nachts schwarz auf hellem Boden
        GebFragment("") + " EMISSION += nacht * e * licht_innen(welt) * vec3(0.10, 0.075, 0.035);");

    private static readonly string GeistShader = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;
        uniform vec3 farbe = vec3(0.35, 0.75, 1.0);
        uniform bool voll = false;
        void fragment() { if (!voll && UV.x <= UV.y + 0.001) { discard; } ALBEDO = farbe; ALPHA = 0.33; }
        """;

    // Menschen: Jacke (Alpha 0,5) aus INSTANCE_CUSTOM.rgb; INSTANCE_CUSTOM.a = Gangphase * 0,5 + 0,5 wenn gewaehlt (leuchtet).
    // Godot nimmt die Farbe je Stueck mal COLOR; sie bleibt deshalb weiss, sonst ginge die Teil-Kennung in COLOR.a verloren.
    // Beugen (0..1) steckt als ganze Zahl * 2 im Blauanteil: der Oberkoerper dreht sich um die Huefte nach vorn (-Z), Hut und Werkzeug gleich mit.
    private const string Huefte = """
        vec3 beugen_ganz(vec3 v, float w) {
            float y = v.y - 0.86;
            return vec3(v.x, 0.86 + y * cos(w) + v.z * sin(w), v.z * cos(w) - y * sin(w));
        }
        vec3 beugen(vec3 v, float w) { return v.y < 0.86 ? v : beugen_ganz(v, w); }
        """;

    private static readonly string MenschShader = Bau(Huefte + """
        varying vec3 jacke;
        varying float gewaehlt;
        void vertex() {
            float gebeugt = floor(INSTANCE_CUSTOM.b * 0.5);
            jacke = vec3(INSTANCE_CUSTOM.rg, INSTANCE_CUSTOM.b - gebeugt * 2.0);
            VERTEX = beugen(VERTEX, gebeugt / 32.0 * 0.6);
            gewaehlt = step(0.5, INSTANCE_CUSTOM.a);
            float schwung = sin((INSTANCE_CUSTOM.a - gewaehlt * 0.5) * 2.0 * 6.2832) * 0.55;
            if (VERTEX.y < 0.86 && COLOR.a > 0.9) {
                float s = VERTEX.x < 0.0 ? 1.0 : -1.0;
                float w = schwung * s;
                float y = VERTEX.y - 0.86;
                VERTEX.yz = vec2(y * cos(w) - VERTEX.z * sin(w), y * sin(w) + VERTEX.z * cos(w));
                VERTEX.y += 0.86;
            }
            welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        """, "vec3 c = abs(COLOR.a - 0.5) < 0.1 ? jacke : COLOR.rgb; ALBEDO = neblig(c, e); ROUGHNESS = 0.8; EMISSION = c * gewaehlt * 0.4 * 0.6;");

    // Werkzeug und Last: Teil-Nummer im Alpha, INSTANCE_CUSTOM.r = Maske der sichtbaren Teile
    private static readonly string HandShader = Bau(Huefte + """
        void vertex() {
            int teil = int(round(COLOR.a * 32.0)) - 1;
            int maske = int(INSTANCE_CUSTOM.r + 0.5);
            if (((maske >> teil) & 1) == 0) { VERTEX = vec3(0.0); }
            else { VERTEX = beugen_ganz(VERTEX, INSTANCE_CUSTOM.g * 0.6); }
            welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        """, "ALBEDO = neblig(COLOR.rgb, e); ROUGHNESS = 0.75 - UV2.y * 0.5; EMISSION = COLOR.rgb * UV2.x * 1.4 * leucht_faktor;");

    private static readonly string KopfShader = Bau(Huefte +
        "varying vec4 hut; void vertex() { float gebeugt = floor(INSTANCE_CUSTOM.b * 0.5); hut = vec4(INSTANCE_CUSTOM.rg, INSTANCE_CUSTOM.b - gebeugt * 2.0, INSTANCE_CUSTOM.a); VERTEX = beugen(VERTEX, gebeugt / 32.0 * 0.6); welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }",
        "ALBEDO = neblig(hut.rgb * COLOR.r, e); ROUGHNESS = 0.6; METALLIC = hut.a;");

    // Wesen: wippen und wiegen sich (INSTANCE_CUSTOM.x = Phase, .y = Treffer-Aufleuchten)
    private static readonly string WesenShader = Bau("""
        varying float blitz;
        void vertex() {
            float p = INSTANCE_CUSTOM.x * 6.2832;
            VERTEX.y += abs(sin(p)) * 0.08;
            VERTEX.x += sin(p) * 0.04 * VERTEX.y;
            VERTEX.z -= INSTANCE_CUSTOM.z * 0.35 * smoothstep(0.0, 0.6, VERTEX.y); // zustossen beim Schlag
            blitz = INSTANCE_CUSTOM.y;
            welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        """, "ALBEDO = neblig(COLOR.rgb, e); ROUGHNESS = 0.6 - UV2.y * 0.4; EMISSION = COLOR.rgb * (UV2.x * 1.4 + blitz * 2.0);");

    /// <summary>Halbe Breite der sichtbaren Wasserflaeche (Uferlinie), in m.</summary>
    public const float Ufer = 3.2f;

    // Weisung AE-44 Fund 2: das Wasser nimmt keinen Schatten an (shadows_disabled). Vorher fielen die Schatten der Uferfelsen auf die flache
    // Wasserflaeche; im flachen Winkel zur Sonne werden die Texel der Schattenkarte dort lang gezogen und zeigten sich als dunkelblaue
    // Treppenstufen (auf dem gemusterten Boden fallen sie nicht auf, auf dem glatten Wasser schon). Echtes Flusswasser spiegelt vor allem
    // den Himmel, ein Felsschatten ist darauf kaum zu sehen. Der alte Stand (mit Schatten) bleibt nur fuer die Gegenprobe.
    private static string WasserShader(bool schatten) => "shader_type spatial;\n" + (schatten ? "" : "render_mode shadows_disabled;\n") + WasserRumpf;

    private static readonly string WasserRumpf = $"const float UFER = {Ufer.ToString(System.Globalization.CultureInfo.InvariantCulture)};\n" + NebelTeil + """
        uniform sampler2D wellen : filter_linear_mipmap, repeat_enable;
        uniform float nacht = 0.0;
        uniform int pruef = 0;
        void vertex() { welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
        // Uferlinie (Weisung AE-33 Fund 5): das Wasser endet an einer glatten Kurve 3,2 m neben der Flussmitte (AeKarte.Fluss, gleiche Formel).
        // Vorher endete es dort, wo das Gelaendenetz (2 m x 0,8 m) die Wasserflaeche schneidet: das gab Treppenstufen. Innerhalb von 3,2 m
        // liegt das Gelaende ueberall unter dem Wasser (Probe „Uferlinie“), die Kante zeichnet also nur noch diese Kurve.
        float fluss(float x) { return -6.0 + 2.5 * sin(x * 0.06) + 0.8 * sin(x * 0.17); }
        void fragment() {
            float dz = abs(welt.z - fluss(welt.x));
            if (dz > UFER) { discard; }
            float flach = smoothstep(UFER - 1.5, UFER, dz);
            // zwei Wellenbilder ziehen verschieden schnell flussabwaerts; in der Mitte fliesst es schneller als am Ufer
            vec2 lauf = vec2(welt.x, welt.z - fluss(welt.x));
            vec3 w1 = texture(wellen, lauf * vec2(0.16, 0.24) + vec2(TIME * 0.075, 0.0)).rgb;
            vec3 w2 = texture(wellen, lauf * vec2(0.37, 0.45) + vec2(TIME * 0.12, TIME * 0.015)).rgb;
            vec2 neig = (w1.rg + w2.rg - 1.0) * mix(0.55, 0.3, flach);
            NORMAL = normalize((VIEW_MATRIX * vec4(neig.x, 1.0, -neig.y, 0.0)).xyz);
            float e = erkundet(welt);
            // Schaum: ein unruhiger Saum am Ufer und einzelne Streifen im Lauf
            float schaum = smoothstep(0.78, 0.98, flach * 0.5 + w1.b * 0.42 + w2.b * 0.3) * flach * 0.6;
            schaum = max(schaum, smoothstep(0.78, 0.95, w1.b * 0.6 + w2.b * 0.45) * 0.2);
            vec3 tief = mix(vec3(0.02, 0.085, 0.085), vec3(0.12, 0.17, 0.11), flach);
            vec3 c = mix(tief, vec3(0.03, 0.05, 0.09), nacht);
            ALBEDO = neblig(mix(c, mix(vec3(0.75, 0.82, 0.8), vec3(0.16, 0.2, 0.28), nacht), schaum), e);
            ROUGHNESS = mix(0.16, 0.8, schaum); METALLIC = 0.0; SPECULAR = 0.5;
            EMISSION = vec3(0.004, 0.018, 0.018) * (1.0 - nacht) * e;
            // Probe: Maske (das Wasser leuchtet kraeftig rot), damit die Probe weiss, welche Bildpunkte Wasser sind
            if (pruef == 1) { ALBEDO = vec3(0.0); EMISSION = vec3(1.0, 0.0, 0.0); ROUGHNESS = 1.0; SPECULAR = 0.0; METALLIC = 0.0; }
        }
        """;

    private const string EffektShader = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
        void fragment() { ALBEDO = COLOR.rgb; ALPHA = COLOR.a; }
        """;

    public void Aufbauen(AeSim sim, MeshLibrary lib)
    {
        _sim = sim;
        foreach (var id in lib.GetItemList())
        {
            _m[lib.GetItemName(id)] = lib.GetItemMesh(id);
        }
        // Kamera, Licht, Himmel
        Kamera = new Camera3D { Fov = 42, Near = 0.5f, Far = 260, Current = true };
        AddChild(Kamera);
        _himmel = new ProceduralSkyMaterial();
        var himmel = new Sky { SkyMaterial = _himmel };
        _umwelt = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = himmel,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            GlowEnabled = true,
            GlowIntensity = 0.7f,
            GlowHdrThreshold = 1.0f,
            FogEnabled = true,
            FogDensity = 0.0035f,
            FogSkyAffect = 0.3f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.12f,
            AdjustmentContrast = 1.05f,
        };
        GC.KeepAlive(himmel);
        AddChild(new WorldEnvironment { Environment = _umwelt });
        _sonne = new DirectionalLight3D
        {
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits,
            DirectionalShadowMaxDistance = 70,
        };
        AddChild(_sonne);
        for (var i = 0; i < 10; i++)
        {
            var l = new OmniLight3D { OmniRange = 9, LightEnergy = 0, LightColor = new Color(1, 0.75f, 0.45f), ShadowEnabled = false, Visible = false };
            _lichter.Add(l);
            AddChild(l);
        }
        // Nebel des Unbekannten (Bild und neue Textur festhalten, bis Godot sie selbst haelt: Weisung AE-74, Fehlerart ARK-126)
        _nebelBild = Image.CreateEmpty(AeSim.Nebel, AeSim.Nebel, false, Image.Format.L8);
        _nebel = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(_nebelBild)));
        // Gelaende und Wasser
        _gelaendeMat = Mat(AeKulisse.GelaendeShader);
        _gelaendeMat.Bild("boden", AeKulisse.Feld("boden_farbe.png"));
        _gelaendeMat.Bild("boden_neigung", AeKulisse.Feld("boden_normal.png"));
        _grundBild = Image.CreateEmpty(AeKulisse.Breit, AeKulisse.Tief, false, Image.Format.Rgb8);
        _grund = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(_grundBild)));
        _gelaendeMat.SetShaderParameter("grund", _grund);
        AddChild(AeFesthalten.Koerper(sim.Karte.Netz(), _gelaendeMat, "Gelaende"));
        _wasserMat = Mat(WasserShader(false));
        _wasserMatAlt = Mat(WasserShader(true));
        foreach (var w in new[] { _wasserMat, _wasserMatAlt })
        {
            w.Bild("wellen", Textur("wasser_normal.png"));
        }
        _wasser = AeFesthalten.Koerper(sim.Karte.Wasser(), _wasserMat, "Wasser");
        _wasser.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(_wasser);
        var geb = Stoffe(GebShader);
        _natur = new MeshInstance3D { MaterialOverride = geb, Name = "Natur" };
        _gebaeude = new MeshInstance3D { MaterialOverride = geb, Name = "Gebaeude" };
        _geistMat = AeFesthalten.Stoff(GeistShader);
        _geist = new MeshInstance3D { MaterialOverride = _geistMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = "Bauplaene" };
        _vorschauMat = AeFesthalten.Stoff(GeistShader);
        _vorschauMat.SetShaderParameter("voll", true);
        _vorschau = new MeshInstance3D { MaterialOverride = _vorschauMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, Name = "Vorschau" };
        _effekte = AeFesthalten.Koerper(null, AeFesthalten.Stoff(EffektShader), "Effekte");
        _effekte.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _drache = new MeshInstance3D { Mesh = _m["drache"], MaterialOverride = geb, Visible = false, Name = "Drache" };
        foreach (var n in new Node[] { _natur, _gebaeude, _geist, _vorschau, _effekte, _drache })
        {
            AddChild(n);
        }
        _modellMats.Add(geb);
        _baum0 = Viele("baum0", Stoffe(BaumShader), "Baeume0");
        _baum1 = Viele("baum1", (ShaderMaterial)_baum0.MaterialOverride, "Baeume1");
        _felsen = Viele("fels", (ShaderMaterial)_baum0.MaterialOverride, "Felsen");
        var gras = Stoffe(GrasShader);
        _modellMats.Add(gras);
        _gras = Viele("gras", gras, "Gras");
        _blumen = Viele("blumen", gras, "Blumen");
        // Halme werfen keinen eigenen Schatten (kostet je Schattenstufe einen Aufruf und faellt nicht auf)
        _gras.CastShadow = _blumen.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _leute = Viele("mensch", Mat(MenschShader), "Leute", farbe: true, eigen: true);
        _hand = Viele("zubehoer", Mat(HandShader), "Zubehoer", eigen: true);
        _kopf = Viele("hut", Mat(KopfShader), "Huete", eigen: true);
        var wm = Mat(WesenShader);
        _modellMats.AddRange([(ShaderMaterial)_baum0.MaterialOverride, (ShaderMaterial)_leute.MaterialOverride, (ShaderMaterial)_hand.MaterialOverride, (ShaderMaterial)_kopf.MaterialOverride, wm]);
        foreach (var art in Enum.GetValues<WesenArt>())
        {
            var mmi = Viele(WesenModell(art), wm, "Wesen_" + art, eigen: true);
            // Schattenwesen werfen keinen Schatten (auch weniger Aufrufe)
            mmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _wesen[art] = mmi;
        }
        foreach (var m in _mitNebel)
        {
            m.SetShaderParameter("nebel", _nebel);
            m.SetShaderParameter("bereich", new Vector4(AeKarte.X0, AeKarte.Z0, 1 / (AeKarte.X1 - AeKarte.X0), 1 / (AeKarte.Z1 - AeKarte.Z0)));
        }
    }

    private ShaderMaterial Stoffe(string code)
    {
        var m = Mat(code);
        m.Bild("stoffe", AeKulisse.Feld("stoff_farbe.png"));
        m.Bild("stoffe_neigung", AeKulisse.Feld("stoff_normal.png"));
        return m;
    }

    // ---------------- Bodenbild und Gras (AeKulisse)
    private readonly AeKulisse _kulisse = new();
    private MultiMeshInstance3D _gras = null!, _blumen = null!;
    private Image _grundBild = null!;
    private ImageTexture _grund = null!;
    private int _grundStand;
    private Task<byte[]>? _grundMaler;
    private readonly Dictionary<string, List<Vector2>> _standflaechen = new(StringComparer.Ordinal);

    /// <summary>Was auf dem Boden steht, neu ins Bodenbild malen, sobald sich daran etwas geaendert hat (auf einem Nebenstrang).</summary>
    private void Grund()
    {
        if (_grundMaler is { IsCompleted: true } fertig)
        {
            _grundMaler = null;
            _grundBild.SetData(AeKulisse.Breit, AeKulisse.Tief, false, Image.Format.Rgb8, fertig.GetAwaiter().GetResult());
            _grund.Update(_grundBild);
        }
        var h = default(HashCode);
        foreach (var g in _sim.S.Gebaeude)
        {
            h.Add((g.Id, g.Art, g.Fertig || g.Fortschritt > 0.4f));
        }
        var gebaeude = h.ToHashCode();
        foreach (var q in _sim.S.Quellen)
        {
            h.Add((q.Id, q.Menge > 0, (int)(q.Groesse * 5)));
        }
        var stand = h.ToHashCode();
        if (_grundMaler is not null || stand == _grundStand)
        {
            return;
        }
        _grundStand = stand;
        var l = new List<AeKulisse.Fleck>();
        foreach (var q in _sim.S.Quellen)
        {
            if (q.Art == QuelleArt.Baum)
            {
                l.Add(new(q.Pos.X, q.Pos.Z, 5.5f, 1, 0.55f));
                l.Add(new(q.Pos.X, q.Pos.Z, 0.7f * q.Groesse, 0, 0.8f));
                if (q.Menge > 0)
                {
                    l.Add(new(q.Pos.X, q.Pos.Z, 1.55f * q.Groesse, 2, 1.7f));
                }
            }
            else if (q.Menge > 0)
            {
                l.Add(new(q.Pos.X, q.Pos.Z, (q.Art == QuelleArt.Busch ? 1.2f : 1.45f) * q.Groesse, 0, 1.4f));
            }
        }
        foreach (var g in _sim.S.Gebaeude)
        {
            if (g.Art != GebArt.Bruecke && (g.Fertig || g.Fortschritt > 0.4f))
            {
                foreach (var p in Standflaeche(GebModell(g, false)))
                {
                    var q = p.Rotated(-g.Dreh) + new Vector2(g.Pos.X, g.Pos.Z);
                    l.Add(new(q.X, q.Y, 0.85f, 0, 1.0f));
                }
            }
        }
        l.Add(new(AeKarte.Ahnenstein.X, AeKarte.Ahnenstein.Z, 2, 0, 1.3f));
        l.Add(new(AeKarte.Obelisk.X, AeKarte.Obelisk.Z, 5, 0, 1.6f));
        _grundMaler = Task.Run(() => AeKulisse.Malen(l));
        if (gebaeude != _grasStand)
        {
            _grasStand = gebaeude;
            var orte = _sim.S.Gebaeude.Where(g => g.Art != GebArt.Bruecke).Select(g => (g.Pos, R: _sim.W.Gebaeude[g.Art].Radius + 0.6f)).ToList();
            _kulisse.Verteilen(_sim, p => orte.TrueForAll(o => AeSim.Flach(o.Pos, p) > o.R));
            _letzteKamera = default;
        }
    }

    private int _grasStand;

    /// <summary>Bodenzellen (0,4 m) unter einem Modell, im Massstab und in der Lage des Modells.</summary>
    private List<Vector2> Standflaeche(string modell)
    {
        if (!_standflaechen.TryGetValue(modell, out var l))
        {
            l = [.. AeGrundriss.Zellen(Arrays(modell).V, 0.2f, 9).Select(z => new Vector2I(Mathf.FloorToInt(z.X / 2f), Mathf.FloorToInt(z.Y / 2f))).Distinct().Select(z => (new Vector2(z.X, z.Y) * 2 + Vector2.One) * AeGrundriss.Zelle)];
            _standflaechen[modell] = l;
        }
        return l;
    }

    private ShaderMaterial _wasserMat = null!, _wasserMatAlt = null!;
    private MeshInstance3D _wasser = null!;

    /// <summary>Nur fuer die Probe „Wasser ohne Schattenstufen“: 0 = Spiel, 1 = Wasser als rote Maske, 2 = alter Stand (Wasser nimmt Schatten an).</summary>
    public int WasserPruefung
    {
        get => _wasser.MaterialOverride == _wasserMatAlt ? 2 : (int)_wasserMat.GetShaderParameter("pruef");
        set
        {
            _wasserMat.SetShaderParameter("pruef", value == 1 ? 1 : 0);
            _wasser.MaterialOverride = value == 2 ? _wasserMatAlt : _wasserMat;
            _umwelt.GlowEnabled = value != 1 && _lichtPruefung == 0;
            _umwelt.FogEnabled = value != 1 && _lichtPruefung == 0;
            _umwelt.TonemapMode = value == 1 ? Godot.Environment.ToneMapper.Linear : Godot.Environment.ToneMapper.Aces;
            _umwelt.AdjustmentEnabled = value != 1;
        }
    }
    private readonly List<ShaderMaterial> _modellMats = [];
    private float _fuellung = 0.55f;
    private int _lichtPruefung;

    /// <summary>Nur fuer die Proben (Gegenprobe): Fuellung im Lichtkreis (Spiel 0,55; 0 = Stand AEA-8).</summary>
    public float Fuellung
    {
        get => _fuellung;
        set
        {
            _fuellung = value;
            foreach (var m in _modellMats)
            {
                m.SetShaderParameter("fuellung", value);
            }
        }
    }

    /// <summary>
    /// Nur fuer die Proben: 1 = alle Modelle leuchten gruen im Lichtkreis und blau ausserhalb (Maske), 2 = jede Flaeche zeigt ihre eigene Farbe
    /// ohne Licht (Vergleichswert); ohne Glanz, Nebel und Leuchten. 0 = Spiel.
    /// </summary>
    public int LichtPruefung
    {
        get => _lichtPruefung;
        set
        {
            _lichtPruefung = value;
            foreach (var m in _modellMats)
            {
                m.SetShaderParameter("pruef", value);
            }
            _umwelt.GlowEnabled = value == 0;
            _umwelt.FogEnabled = value == 0;
            // die Maske ohne Tonwert-Kurve und Farbanpassung (sonst wird kraeftiges Gruen blassgelb); der Vergleichswert (2) laeuft wie das Spielbild
            _umwelt.TonemapMode = value == 1 ? Godot.Environment.ToneMapper.Linear : Godot.Environment.ToneMapper.Aces;
            _umwelt.AdjustmentEnabled = value != 1;
        }
    }

    public static string WesenModell(WesenArt a) => a switch
    {
        WesenArt.Echse => "wesen_schatten",
        WesenArt.Baum => "wesen_baumwandler",
        WesenArt.Netzweber => "wesen_netzweber",
        WesenArt.Schwarm => "wesen_schwarm",
        WesenArt.Golem => "wesen_golem",
        _ => "wesen_irrgeist",
    };

    public Mesh Modell(string name) => _m[name];

    /// <summary>Wo der Drache steht (nur wenn er zu sehen ist), fuer die Probe „nichts Wichtiges unter einer Anzeige“.</summary>
    public Vector3? DrachePos => _drache.Visible ? _drache.GlobalPosition : null;

    public Transform3D DracheTransform => _drache.GlobalTransform;

    /// <summary>Wo der Drache nach dem Sieg landet (nur gueltig, wenn er zu sehen ist).</summary>
    public Vector3 DracheLandeplatz { get; private set; }

    /// <summary>Drehung des Drachen gegen die Richtung zum Obelisken (Bogenmass): er schaut schraeg hin, die Seite bleibt sichtbar.</summary>
    public const float DracheSchraeg = 0.7f;

    /// <summary>Ecken des Drachen in der Welt (aus der Huelle seines Modells), fuer die Probe „ganz im Bild“.</summary>
    public IEnumerable<Vector3> DracheEcken()
    {
        var h = _drache.Mesh.GetAabb();
        for (var i = 0; i < 8; i++)
        {
            yield return _drache.GlobalTransform * h.GetEndpoint(i);
        }
    }

    /// <summary>
    /// Landeplatz des Drachen: auf einem Ring 9-12 m um den Obelisken (flache Lichtung, ausserhalb der Plattform 3,2 m) der Punkt mit dem
    /// groessten Abstand zum naechsten Baum oder Gebaeude (ab 8 m gilt jeder Platz als frei), seitlich vom Obelisken bevorzugt.
    /// </summary>
    public static Vector3 Landeplatz(AeSim sim)
    {
        var beste = AeKarte.Obelisk + new Vector3(0, 0, 10);
        var besterWert = float.MinValue;
        var hoehe = sim.Karte.Boden(AeKarte.Obelisk.X, AeKarte.Obelisk.Z);
        for (var r = 9f; r <= 12f; r += 1)
        {
            for (var w = 0; w < 360; w += 10)
            {
                var a = Mathf.DegToRad(w);
                var p = AeKarte.Obelisk + new Vector3(r * Mathf.Cos(a), 0, r * Mathf.Sin(a));
                if (Mathf.Abs(sim.Karte.Boden(p.X, p.Z) - hoehe) > 0.6f)
                {
                    continue;
                }
                var frei = FreiRaum(sim, p);
                // seitlich (Osten/Westen) bevorzugt: vom Lager aus (Blick nach Norden) steht der Drache dann neben dem Obelisken, nicht davor
                var wert = Mathf.Min(frei, 8f) + (Mathf.Abs(Mathf.Cos(a)) * 1.5f);
                if (wert > besterWert)
                {
                    (beste, besterWert) = (p, wert);
                }
            }
        }
        return beste;
    }

    /// <summary>Abstand (m) vom Punkt zur naechsten Baumkrone (Radius 1,35 x Groesse) oder Gebaeudekante.</summary>
    public static float FreiRaum(AeSim sim, Vector3 p)
    {
        var frei = float.MaxValue;
        foreach (var q in sim.S.Quellen.Where(q => q.Art == QuelleArt.Baum && q.Menge > 0))
        {
            frei = Mathf.Min(frei, new Vector2(q.Pos.X - p.X, q.Pos.Z - p.Z).Length() - (1.35f * q.Groesse));
        }
        foreach (var g in sim.S.Gebaeude)
        {
            var (mitte, rg) = sim.Grundriss(g);
            frei = Mathf.Min(frei, new Vector2(mitte.X - p.X, mitte.Z - p.Z).Length() - rg);
        }
        return frei;
    }

    private ShaderMaterial Mat(string code)
    {
        if (AeKulisse.Einfach)
        {
            code = code.Replace("shader_type spatial;", "shader_type spatial;\n#define EINFACH", StringComparison.Ordinal);
        }
        var m = AeFesthalten.Stoff(code);
        _mitNebel.Add(m);
        return m;
    }

    private static Texture2D Textur(string datei) => GD.Load<Texture2D>("res://arkade/arkade_aeterna_a/grafik/" + datei);

    private MultiMeshInstance3D Viele(string modell, ShaderMaterial mat, string name, bool farbe = false, bool eigen = false)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = eigen, Mesh = _m[modell] };
        var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, Name = name };
        AddChild(n);
        _ = farbe;
        return n;
    }

    // ---------------- je Bild
    public void Zeichnen(double zeit)
    {
        Licht();
        if (_sim.NebelGeaendert)
        {
            _sim.NebelGeaendert = false;
            _nebelBild.SetData(AeSim.Nebel, AeSim.Nebel, false, Image.Format.L8, _sim.S.Erkundet);
            _nebel.Update(_nebelBild);
        }
        var fortschritt = _sim.S.Gebaeude.Where(g => !g.Fertig).Sum(g => Mathf.Floor(g.Fortschritt * 20) + (g.Geliefert.Sum() * 0.01f));
        if (_sim.GebaeudeGeaendert || Math.Abs(fortschritt - _fortschrittStand) > 0.001f)
        {
            _sim.GebaeudeGeaendert = false;
            _fortschrittStand = fortschritt;
            Gebaeude();
            Natur();
        }
        if (_sim.QuellenGeaendert)
        {
            _sim.QuellenGeaendert = false;
            Natur();
            _letzteKamera = default;
        }
        Grund();
        if (Kamera.GlobalTransform != _letzteKamera)
        {
            _letzteKamera = Kamera.GlobalTransform;
            Baeume();
            NaturZeigen();
            _kulisse.Zeigen(Kamera, p => ImBild(p, 260), _gras.Multimesh, _blumen.Multimesh);
        }
        Leute();
        Wesen();
        Effekte(zeit);
        if (_sim.S.Sieg && !_drache.Visible)
        {
            // Weisung AE-44 Fund 5: vorher fest bei Obelisk + (-14, 0, -8), dort stand er zwischen Baeumen; jetzt auf dem freiesten Platz
            // am Rand der flachen Lichtung um den Obelisken, den Kopf schraeg zum Obelisken (Seite zur Kamera)
            DracheLandeplatz = Landeplatz(_sim);
            var zum = AeKarte.Obelisk - DracheLandeplatz;
            var dreh = Mathf.Atan2(-zum.X, -zum.Z) + DracheSchraeg;
            _drache.Transform = new Transform3D(new Basis(Vector3.Up, dreh).Scaled(Vector3.One * 1.6f), _sim.Karte.Auf(DracheLandeplatz));
            _drache.Visible = true;
        }
    }

    private void Licht()
    {
        var d = _sim.Dunkel;
        var tagAnteil = _sim.IstNacht ? 1 : _sim.ImZyklus / _sim.W.TagSekunden;
        // Sonne wandert von Ost nach West; nachts kuehles Mondlicht
        var hoehe = Mathf.Lerp(-62, -24, Mathf.Abs((tagAnteil * 2) - 1));
        _sonne.RotationDegrees = new Vector3(Mathf.Lerp(hoehe, -48, d), Mathf.Lerp(60, -60, tagAnteil), 0);
        _sonne.LightColor = new Color(1.0f, 0.93f, 0.8f).Lerp(new Color(0.5f, 0.6f, 0.95f), d).Lerp(new Color(1, 0.62f, 0.4f), _sim.IstNacht ? 0 : Mathf.Clamp(d * 2.5f, 0, 1) * (1 - d));
        // ohne echte Schatten (Stufe niedrig) wandert der Schatten der Kronen auf dem Boden mit der Sonne; Kronenmitte etwa 3,4 m hoch
        var weg = _sonne.Basis.Z * (3.4f / Mathf.Max(0.35f, _sonne.Basis.Z.Y));
        _gelaendeMat.SetShaderParameter("sonne_versatz", new Vector2(weg.X / (AeKarte.X1 - AeKarte.X0), weg.Z / (AeKarte.Z1 - AeKarte.Z0)));
        _gelaendeMat.SetShaderParameter("kronen_schatten", Schatten ? 0f : 0.5f);
        _sonne.LightEnergy = Mathf.Lerp(2.3f, 0.32f, d);
        _sonne.ShadowEnabled = Schatten;
        _umwelt.AmbientLightEnergy = Mathf.Lerp(0.75f, 0.22f, d);
        _umwelt.FogLightColor = new Color(0.6f, 0.66f, 0.62f).Lerp(new Color(0.08f, 0.08f, 0.16f), d);
        _himmel.SkyTopColor = new Color(0.32f, 0.5f, 0.78f).Lerp(new Color(0.02f, 0.03f, 0.08f), d);
        _himmel.SkyHorizonColor = new Color(0.68f, 0.74f, 0.78f).Lerp(new Color(0.1f, 0.08f, 0.16f), d);
        _himmel.GroundHorizonColor = _himmel.SkyHorizonColor;
        _himmel.GroundBottomColor = new Color(0.2f, 0.22f, 0.2f).Lerp(new Color(0.02f, 0.02f, 0.04f), d);
        _umwelt.TonemapExposure = Mathf.Lerp(1.0f, 1.25f, d);
        // Lichtkreise nachts: Godot-Lichter (bis 10) und Ringe im Gelaende
        var nacht = Mathf.Clamp((d - 0.3f) / 0.7f, 0, 1);
        var lichter = _sim.Lichter().OrderBy(l => AeSim.Flach(l.P, Fokus)).Take(16).ToList();
        var feld = new Vector4[16];
        for (var i = 0; i < lichter.Count; i++)
        {
            feld[i] = new Vector4(lichter[i].P.X, lichter[i].P.Z, lichter[i].R, 1);
        }
        foreach (var m in _modellMats.Append(_gelaendeMat))
        {
            m.SetShaderParameter("lichter", feld);
            m.SetShaderParameter("anzahl", nacht > 0 || LichtPruefung > 0 ? lichter.Count : 0);
            m.SetShaderParameter("nacht", nacht);
        }
        _wasserMat.SetShaderParameter("nacht", nacht);
        _wasserMatAlt.SetShaderParameter("nacht", nacht);
        for (var i = 0; i < _lichter.Count; i++)
        {
            var l = _lichter[i];
            l.Visible = nacht > 0 && i < lichter.Count;
            if (l.Visible)
            {
                // hoch ueber dem Feuer, damit auch Daecher und die abgewandten Zeltseiten im Lichtkreis Licht bekommen (mit 3,2 m blieben sie schwarz)
                l.Position = lichter[i].P + new Vector3(0, 6f, 0);
                l.OmniRange = lichter[i].R + 6;
                l.LightEnergy = 2.6f * nacht;
            }
        }
    }

    /// <summary>Mitte des Bildes auf dem Boden (dorthin schaut die Kamera).</summary>
    public Vector3 Fokus { get; set; } = AeKarte.Lager;

    // ---------------- Netze zusammensetzen
    /// <summary>
    /// Haelt jedes erzeugte Netz auch auf der C#-Seite fest, bis es ersetzt ist. Sonst kann .NET die Huelle eines Netzes einsammeln,
    /// das Godot noch zeigt; beim Ersetzen meldet Godot dann "Handle is not initialized".
    /// </summary>
    private readonly Dictionary<MeshInstance3D, Mesh?> _gehalten = [];

    private void Setzen(MeshInstance3D mi, Mesh? m)
    {
        mi.Mesh = m;
        _gehalten[mi] = m;
    }

    private (Vector3[] V, Vector3[] N, Color[] C, Vector2[] U2, float[] L, float H) Arrays(string name)
    {
        if (_arrays.TryGetValue(name, out var a))
        {
            return a;
        }
        var m = (ArrayMesh)_m[name];
        if (m.GetSurfaceCount() == 0)
        {
            // z. B. Bruecke bei Fortschritt 0: noch kein Teil gebaut
            a = ([], [], [], [], [], 0.5f);
            _arrays[name] = a;
            return a;
        }
        var arr = m.SurfaceGetArrays(0);
        var v = arr.Hole<Vector3[]>(Mesh.ArrayType.Vertex);
        var n = arr.Hole<Vector3[]>(Mesh.ArrayType.Normal);
        var c = arr.Hole<Color[]>(Mesh.ArrayType.Color);
        var u2 = arr.Hole<Vector2[]>(Mesh.ArrayType.TexUV2);
        var h = Math.Max(0.5f, v.Max(p => p.Y));
        // Bildlage je Ecke; Netze ohne Stoff haben keine
        var lage = arr.Art(Mesh.ArrayType.Custom0) == Variant.Type.Nil ? new float[v.Length * 2] : arr.Hole<float[]>(Mesh.ArrayType.Custom0);
        a = (v, n, c, u2, lage, h);
        _arrays[name] = a;
        return a;
    }

    /// <summary>Umriss des Modells; das Holzlager entsteht neben den stehenden Zelten, darum zaehlen dort beide.</summary>
    public AeGrundriss Grundriss(GebArt art) => art == GebArt.Lager2
        ? new(Arrays("lager1").V, Arrays("lager2").V)
        : new(Arrays(GebModell(new Gebaeude { Art = art, Fertig = true }, false)).V);

    /// <summary>CUSTOM0 = zwei Kommazahlen je Ecke (Bildlage).</summary>
    public const Mesh.ArrayFormat LageFormat = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);

    private sealed class Sammler
    {
        public readonly List<Vector3> V = [], N = [];
        public readonly List<Color> C = [];
        public readonly List<Vector2> U = [], U2 = [];
        public readonly List<float> L = [];

        public void Dazu((Vector3[] V, Vector3[] N, Color[] C, Vector2[] U2, float[] L, float H) a, Transform3D t, float fortschritt)
        {
            var b = t.Basis;
            L.AddRange(a.L);
            for (var i = 0; i < a.V.Length; i++)
            {
                V.Add(t * a.V[i]);
                N.Add((b * a.N[i]).Normalized());
                C.Add(a.C[i]);
                U2.Add(a.U2[i]);
                U.Add(new Vector2(Mathf.Clamp(a.V[i].Y / a.H, 0, 1), fortschritt));
            }
        }

        public ArrayMesh? Netz()
        {
            if (V.Count == 0)
            {
                return null;
            }
            var arr = new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr.Eintragen(Mesh.ArrayType.Vertex, V.ToArray());
            arr.Eintragen(Mesh.ArrayType.Normal, N.ToArray());
            arr.Eintragen(Mesh.ArrayType.Color, C.ToArray());
            arr.Eintragen(Mesh.ArrayType.TexUV, U.ToArray());
            arr.Eintragen(Mesh.ArrayType.TexUV2, U2.ToArray());
            arr.Eintragen(Mesh.ArrayType.Custom0, L.ToArray());
            var m = new ArrayMesh();
            NetzFelder.Flaeche(m, Mesh.PrimitiveType.Triangles, arr, LageFormat);
            return m;
        }
    }

    public static string GebModell(Gebaeude g, bool nacht) => g.Art switch
    {
        GebArt.Lager1 => "lager1",
        GebArt.Lager2 => g.Fertig ? "lager2" : "lager1",
        GebArt.Zelt => "zelt",
        GebArt.Holzfaeller => "holzfaeller",
        GebArt.Steinbruch => "steinbruch",
        GebArt.Sammler => "sammler",
        GebArt.Fischer => "fischer",
        GebArt.Vorrat => "vorrat",
        GebArt.Palisade => "palisade",
        GebArt.Tor => "tor",
        GebArt.Wachturm => "wachturm",
        GebArt.Leuchtfeuer => g.Brennt || (g.Fertig && !nacht) ? "leuchtfeuer_an" : "leuchtfeuer",
        GebArt.Vorposten => "vorposten",
        GebArt.Saegewerk => "saegewerk",
        GebArt.Schmiede => "schmiede",
        GebArt.Kristallgrube => "kristallgrube",
        GebArt.Acker => "acker",
        GebArt.Foerster => "foerster",
        GebArt.Uebungsplatz => "uebungsplatz",
        GebArt.Heilerzelt => "heilerzelt",
        GebArt.Werkstatt => "werkstatt",
        GebArt.Blockhaus => "blockhaus",
        GebArt.Steinmauer => "steinmauer",
        GebArt.Laternenpfahl => nacht && g.Fertig ? "laternenpfahl_an" : "laternenpfahl",
        GebArt.Balliste => "balliste",
        _ => "",
    };

    private void Gebaeude()
    {
        var fest = new Sammler();
        var plan = new Sammler();
        foreach (var g in _sim.S.Gebaeude)
        {
            if (g.Art == GebArt.Bruecke)
            {
                Bruecke(g, fest, plan);
                continue;
            }
            var t = new Transform3D(new Basis(Vector3.Up, g.Dreh), g.Pos);
            var a = Arrays(GebModell(g, _sim.IstNacht));
            // Lager im Ausbau: das Zeltlager steht weiter, das Holzlager waechst daneben als Bauplan
            if (g.Art == GebArt.Lager2 && !g.Fertig)
            {
                fest.Dazu(a, t, 1);
                plan.Dazu(Arrays("lager2"), t, g.Fortschritt);
                fest.Dazu(Arrays("lager2"), t, g.Fortschritt);
                continue;
            }
            var f = g.Fertig ? 1 : g.Fortschritt;
            fest.Dazu(a, t, f);
            if (!g.Fertig)
            {
                plan.Dazu(a, t, f);
            }
        }
        Setzen(_gebaeude, fest.Netz());
        Setzen(_geist, plan.Netz());
    }

    private void Bruecke(Gebaeude g, Sammler fest, Sammler plan)
    {
        var (a, e) = _sim.Karte.BrueckenEnden();
        var mitte = (a + e) / 2;
        var name = $"bruecke_{(int)(g.Fortschritt * 10)}";
        if (!_arrays.ContainsKey(name))
        {
            _m[name] = AeBruecke.Netz(a - mitte, e - mitte, AeKarte.WasserHoehe - 0.6f - mitte.Y, g.Fertig ? 1 : Mathf.Floor(g.Fortschritt * 10) / 10);
        }
        if (!_arrays.ContainsKey("bruecke_plan"))
        {
            _m["bruecke_plan"] = AeBruecke.Netz(a - mitte, e - mitte, AeKarte.WasserHoehe - 0.6f - mitte.Y, 1);
        }
        var t = new Transform3D(Basis.Identity, mitte);
        fest.Dazu(Arrays(name), t, 1);
        if (!g.Fertig)
        {
            // Bauplan: alles, was noch fehlt, halbdurchsichtig
            plan.Dazu(Arrays("bruecke_plan"), t, -1);
        }
    }

    /// <summary>Lose Felsen und Uferfelsen. Wie bei den Baeumen kommt nur in die Zeichnung, was im Bild ist (<see cref="NaturZeigen"/>).</summary>
    private readonly List<Transform3D> _felsLagen = [];

    /// <summary>Alles uebrige Unbewegte (Buesche, Obelisk, Risse, Steine): zusammen ein Netz aus den Teilen im Bild.</summary>
    private readonly List<(string Modell, Transform3D Lage)> _naturTeile = [];

    private int[]? _naturImBild;

    private void NaturZeigen()
    {
        var mm = _felsen.Multimesh;
        Groesse(mm, _felsLagen.Count);
        var n = 0;
        var rand = Kamera.GetFrustum();
        foreach (var t in _felsLagen)
        {
            if (rand.All(e => e.DistanceTo(t.Origin) < 3 + Schattenrand))
            {
                mm.SetInstanceTransform(n, t);
                mm.SetInstanceColor(n++, Colors.White);
            }
        }
        mm.VisibleInstanceCount = n;
        _felsen.Visible = n > 0;
        int[] teile = [.. Enumerable.Range(0, _naturTeile.Count).Where(i => rand.All(e => e.DistanceTo(_naturTeile[i].Lage.Origin) < 8 + Schattenrand))];
        if (_naturImBild is not null && teile.AsSpan().SequenceEqual(_naturImBild))
        {
            return;
        }
        _naturImBild = teile;
        var s = new Sammler();
        foreach (var i in teile)
        {
            s.Dazu(Arrays(_naturTeile[i].Modell), _naturTeile[i].Lage, 1);
        }
        Setzen(_natur, s.Netz());
    }

    /// <summary>Mit echten Schatten zaehlt auch mit, was knapp neben dem Bild steht und hineinwirft.</summary>
    private float Schattenrand => Schatten ? 8 : 0;

    private void Natur()
    {
        _felsLagen.Clear();
        _naturTeile.Clear();
        _naturImBild = null;
        _letzteKamera = default;
        foreach (var q in _sim.S.Quellen)
        {
            var t = new Transform3D(new Basis(Vector3.Up, q.Dreh).Scaled(Vector3.One * q.Groesse), q.Pos);
            switch (q.Art)
            {
                case QuelleArt.Baum when q.Menge <= 0:
                    _naturTeile.Add(("stumpf", t));
                    break;
                case QuelleArt.Fels when q.Menge > 0:
                    _felsLagen.Add(new Transform3D(t.Basis.Scaled(new Vector3(1, 0.4f + (0.6f * q.Menge / 40f), 1)), q.Pos - new Vector3(0, 0.15f, 0)));
                    break;
                case QuelleArt.Busch:
                    _naturTeile.Add((q.Menge > 0 ? "busch_beeren" : "busch", t));
                    break;
                case QuelleArt.Ader when q.Menge > 0:
                    _naturTeile.Add(("ader", t));
                    break;
            }
        }
        // Uferfelsen entlang der Schlucht (fest, nur Zierde)
        var r = new RandomNumberGenerator { Seed = 99 };
        for (var x = AeKarte.X0 + 2; x < AeKarte.X1 - 2; x += r.RandfRange(1.9f, 3.9f))
        {
            foreach (var sd in new[] { -1f, 1f })
            {
                if (Mathf.Abs(x - AeKarte.BrueckeX) < 3)
                {
                    continue;
                }
                var p = new Vector3(x, AeKarte.WasserHoehe + 0.2f, AeKarte.Fluss(x) + (sd * r.RandfRange(3.7f, 4.4f)));
                var gr = r.RandfRange(0.45f, 1.45f);
                _felsLagen.Add(new Transform3D(new Basis(Vector3.Up, r.Randf() * 6).Scaled(new Vector3(gr * 1.5f, 0.4f + (0.97f * gr), gr * 1.06f)), p));
            }
        }
        foreach (var f in _sim.S.Funde)
        {
            _naturTeile.Add((f.Gelesen ? "runenstein_gelesen" : "runenstein", new Transform3D(Basis.Identity, f.Pos)));
        }
        _naturTeile.Add((_sim.S.AhnensteinBesetzt ? "ahnenstein_an" : "ahnenstein", new Transform3D(Basis.Identity, _sim.Karte.Auf(AeKarte.Ahnenstein))));
        _naturTeile.Add((_sim.S.Sieg ? "obelisk_wach" : "obelisk", new Transform3D(Basis.Identity, _sim.Karte.Auf(AeKarte.Obelisk))));
        foreach (var riss in _sim.S.Risse)
        {
            if (!riss.Versiegelt)
            {
                var dreh = Mathf.Atan2(-(AeKarte.Lager.X - riss.Pos.X), -(AeKarte.Lager.Z - riss.Pos.Z)) + Mathf.Pi;
                // Nico TP1: ein angeschlagener Riss wird sichtbar kleiner (Stufe 10 = heil, 1 = fast zu)
                var gr = 0.45f + (0.055f * _sim.RissStufe(riss));
                _naturTeile.Add(("riss", new Transform3D(new Basis(Vector3.Up, dreh).Scaled(new Vector3(gr, 0.6f + (0.4f * gr), gr)), riss.Pos)));
            }
        }
    }

    private bool ImBild(Vector3 p, float rand = 60)
    {
        if (Kamera.IsPositionBehind(p))
        {
            return false;
        }
        var s = Kamera.UnprojectPosition(p);
        var g = GetViewport().GetVisibleRect().Size;
        return s.X > -rand && s.Y > -rand * 2 && s.X < g.X + rand && s.Y < g.Y + rand;
    }

    private void Baeume()
    {
        foreach (var (mmi, form) in new[] { (_baum0, 0), (_baum1, 1) })
        {
            var liste = _sim.S.Quellen.Where(q => q.Art == QuelleArt.Baum && q.Menge > 0 && q.Form == form && ImBild(q.Pos + new Vector3(0, 2, 0), 80)).ToList();
            var mm = mmi.Multimesh;
            if (mm.InstanceCount < liste.Count)
            {
                mm.InstanceCount = Math.Max(liste.Count, mm.InstanceCount * 2);
            }
            mm.VisibleInstanceCount = liste.Count;
            for (var i = 0; i < liste.Count; i++)
            {
                var q = liste[i];
                mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, q.Dreh).Scaled(Vector3.One * q.Groesse), q.Pos - new Vector3(0, 0.1f, 0)));
                var hell = 0.85f + (0.3f * Mathf.PosMod(q.Id * 0.618f, 1));
                mm.SetInstanceColor(i, new Color(hell, hell, hell));
            }
        }
    }

    public static Color Jacke(Beruf b) => b switch
    {
        Beruf.Arbeiter => new Color(0.55f, 0.4f, 0.25f),
        Beruf.Traeger => new Color(0.45f, 0.48f, 0.3f),
        Beruf.Speer => new Color(0.2f, 0.35f, 0.6f),
        Beruf.Armbrust => new Color(0.24f, 0.42f, 0.55f),
        Beruf.Laterne => new Color(0.62f, 0.5f, 0.22f),
        Beruf.Kartografin => new Color(0.36f, 0.4f, 0.27f),
        Beruf.Professor => new Color(0.42f, 0.37f, 0.27f),
        _ => new Color(0.25f, 0.42f, 0.2f),
    };

    private static int Maske(Person p)
    {
        // Reihenfolge wie ZUBEHOER in modelle_a.gd: axt brett stein korb kristall speer armbrust laterne
        var m = p.Beruf switch { Beruf.Speer => 1 << 5, Beruf.Armbrust => 1 << 6, Beruf.Laterne => 1 << 7, _ => 0 };
        if (p.Last is { } l)
        {
            // Bretter wie Holz (Brett auf der Schulter), Werkzeug im Korb
            m |= 1 << (1 + (l switch { Gut.Bretter => (int)Gut.Holz, Gut.Werkzeug => (int)Gut.Nahrung, _ => (int)l }));
        }
        else if (p.Beruf == Beruf.Arbeiter)
        {
            m |= 1;
        }
        return m;
    }

    /// <summary>Wie weit das Bild zwischen vorigem und jetzigem Rechenschritt steht (0..1). 1 = nur der Rechenstand (Durchlauf-Probe, Gegenprobe Ruckeln).</summary>
    public float Anteil { get; set; } = 1;

    public Vector3 Ort(Person p) => p.Zeigen.Ort(p.Pos, Anteil);

    public Vector3 Ort(Wesen w) => w.Zeigen.Ort(w.Pos, Anteil);

    /// <summary>Haltung im Oberkoerper-Shader: 0..1 = wie weit vorgebeugt (Arbeiten, Zuschlagen).</summary>
    private float Beugen(Person p) => p.Laeuft ? 0 : p.Tun switch
    {
        Tun.Sammelt or Tun.Baut or Tun.Werkelt or Tun.Fischt when p.Phase != 0 => 0.5f - (0.5f * Mathf.Cos(p.Zeigen.Arbeit(p.Phase, Anteil) * Mathf.Tau)),
        Tun.Kaempft or Tun.Zerstoert when p.Beruf != Beruf.Armbrust => p.Zeigen.Schlag(p.Takt, Anteil, _sim.W.Leute[p.Beruf].Takt),
        _ => 0,
    };

    /// <summary>Gezeichnete Figuren, fuer die Probe "ruckeln".</summary>
    public MultiMesh LeuteBild => _leute.Multimesh;

    private void Leute()
    {
        _leute.Visible = _hand.Visible = _kopf.Visible = LeuteZeigen;
        var alle = _sim.S.Leute.Where(p => !p.Umgefallen).ToList();
        var mm = _leute.Multimesh;
        Groesse(mm, alle.Count);
        var hand = new List<(Transform3D T, int M, float B)>();
        var kopf = new List<(Transform3D T, Color C, float Metall, float B)>();
        for (var i = 0; i < alle.Count; i++)
        {
            var p = alle[i];
            var t = new Transform3D(new Basis(Vector3.Up, p.Zeigen.Blick(p.Blick, Anteil)), Ort(p));
            var beugen = Beugen(p);
            mm.SetInstanceTransform(i, t);
            var gew = Auswahl.Contains(p.Id) ? 1f : 0f;
            mm.SetInstanceColor(i, Colors.White);
            var phase = p.Laeuft ? p.Zeigen.Phase(p.Phase, Anteil) : 0;
            var j = Jacke(p.Beruf).SrgbToLinear(); // wie alle Modellfarben linear, sonst wirken die Jacken fast weiss
            mm.SetInstanceCustomData(i, new Color(j.R, j.G, j.B + (2 * MathF.Round(beugen * 32)), (Math.Min(phase, 0.999f) * 0.5f) + (gew * 0.5f)));
            var m = Maske(p);
            if (m != 0)
            {
                hand.Add((t, m, beugen));
            }
            if (AeSim.Held(p.Beruf) || AeSim.Wache(p.Beruf))
            {
                kopf.Add((t, p.Beruf switch
                {
                    Beruf.Kartografin => new Color(0.55f, 0.4f, 0.22f),
                    Beruf.Professor => new Color(0.18f, 0.18f, 0.2f),
                    Beruf.Techniker => new Color(0.75f, 0.5f, 0.15f),
                    _ => new Color(0.55f, 0.56f, 0.6f),
                }, AeSim.Wache(p.Beruf) ? 0.7f : 0, beugen));
            }
        }
        Groesse(_hand.Multimesh, hand.Count);
        for (var i = 0; i < hand.Count; i++)
        {
            _hand.Multimesh.SetInstanceTransform(i, hand[i].T);
            _hand.Multimesh.SetInstanceColor(i, Colors.White);
            _hand.Multimesh.SetInstanceCustomData(i, new Color(hand[i].M, hand[i].B, 0, 0));
        }
        Groesse(_kopf.Multimesh, kopf.Count);
        for (var i = 0; i < kopf.Count; i++)
        {
            _kopf.Multimesh.SetInstanceTransform(i, kopf[i].T);
            _kopf.Multimesh.SetInstanceColor(i, Colors.White);
            var hut = kopf[i].C.SrgbToLinear();
            _kopf.Multimesh.SetInstanceCustomData(i, new Color(hut.R, hut.G, hut.B + (2 * MathF.Round(kopf[i].B * 32)), kopf[i].Metall));
        }
    }

    private static void Groesse(MultiMesh mm, int n)
    {
        if (mm.InstanceCount < n)
        {
            mm.InstanceCount = Math.Max(n, Math.Max(8, mm.InstanceCount * 2));
        }
        mm.VisibleInstanceCount = n;
    }

    private void Wesen()
    {
        foreach (var (art, mmi) in _wesen)
        {
            var liste = _sim.S.Wesen.Where(w => w.Art == art && _sim.Erkundet(w.Pos)).ToList();
            var mm = mmi.Multimesh;
            Groesse(mm, liste.Count);
            mmi.Visible = WesenZeigen && liste.Count > 0;
            for (var i = 0; i < liste.Count; i++)
            {
                var w = liste[i];
                var hoch = art switch { WesenArt.Schwarm => 0.0f, WesenArt.Irrgeist => 0.0f, _ => 0f };
                var gr = art == WesenArt.Golem ? 1.5f : 1f;
                mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, w.Zeigen.Blick(w.Blick, Anteil)).Scaled(Vector3.One * gr), Ort(w) + new Vector3(0, hoch, 0)));
                mm.SetInstanceColor(i, Colors.White);
                var schutz = art == WesenArt.Golem && !_sim.Verwundbar(w) ? 0.6f : 0;
                var gew = w.Id == GewaehltesWesen ? 0.5f : 0;
                mm.SetInstanceCustomData(i, new Color(w.Zeigen.Phase(w.Phase, Anteil), w.Angreifen ? 0.25f + schutz + gew : schutz + gew, w.Angreifen ? w.Zeigen.Schlag(w.Takt, Anteil, _sim.W.Wesen[art].Takt) : 0, 0));
            }
        }
    }

    private void Effekte(double zeit)
    {
        // jedes Bild neu: sofort freigeben (sonst wartet die Huelle auf die .NET-Muellabfuhr, die Objekt-Zahl wuchs um eins je Bild)
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var n = 0;
        foreach (var e in _sim.Effekte)
        {
            var farbe = e.Art switch { 0 => new Color(1, 0.9f, 0.6f, 1), 1 => new Color(0.75f, 0.6f, 1, 0.8f), _ => new Color(0.7f, 0.4f, 1, 0.9f) };
            Strich(st, e.Von, e.Nach, e.Art == 1 ? 0.08f : 0.05f, farbe);
            n++;
        }
        foreach (var p in _sim.S.Leute)
        {
            if (Auswahl.Contains(p.Id) && !p.Umgefallen)
            {
                Ring(st, Ort(p), 0.6f, new Color(0.4f, 1, 0.45f, 0.9f));
                n++;
            }
        }
        if (_sim.Wes(GewaehltesWesen) is { } w)
        {
            Ring(st, Ort(w), w.Art == WesenArt.Golem ? 2.6f : 1.0f, new Color(0.85f, 0.35f, 1, 0.9f));
            n++;
        }
        if (_sim.Geb(GewaehltesGebaeude) is { } g)
        {
            Ring(st, g.Pos, Mathf.Max(1.2f, _sim.W.Gebaeude[g.Art].Radius + 0.5f), new Color(0.4f, 0.8f, 1, 0.8f));
            n++;
        }
        if (_rahmen is { } r)
        {
            foreach (var (a, b) in r)
            {
                Strich(st, a, b, 0.07f, new Color(0.5f, 1, 0.6f, 0.7f));
            }
            n++;
        }
        Setzen(_effekte, n > 0 ? st.Commit() : null);
        _ = zeit;
    }

    private List<(Vector3, Vector3)>? _rahmen;

    /// <summary>Auswahlrahmen am Boden (Ecken in der Welt), null = keiner.</summary>
    public void Rahmen(List<(Vector3, Vector3)>? kanten) => _rahmen = kanten;

    private void Strich(SurfaceTool st, Vector3 a, Vector3 b, float breite, Color c)
    {
        var d = (b - a).Normalized();
        var q = d.Cross((Kamera.GlobalPosition - a).Normalized()).Normalized() * breite;
        st.SetColor(c);
        st.AddVertex(a - q); st.AddVertex(a + q); st.AddVertex(b + q);
        st.AddVertex(a - q); st.AddVertex(b + q); st.AddVertex(b - q);
    }

    private void Ring(SurfaceTool st, Vector3 m, float r, Color c)
    {
        const int Ecken = 20;
        st.SetColor(c);
        for (var i = 0; i < Ecken; i++)
        {
            var w0 = Mathf.Tau * i / Ecken;
            var w1 = Mathf.Tau * (i + 1) / Ecken;
            Vector3 P(float w, float rr) => _sim.Auf(m + new Vector3(Mathf.Cos(w) * rr, 0, Mathf.Sin(w) * rr)) + new Vector3(0, 0.08f, 0);
            var (a, b, cc, d) = (P(w0, r - 0.07f), P(w1, r - 0.07f), P(w1, r + 0.07f), P(w0, r + 0.07f));
            st.AddVertex(a); st.AddVertex(b); st.AddVertex(cc);
            st.AddVertex(a); st.AddVertex(cc); st.AddVertex(d);
        }
    }

    // ---------------- Bauvorschau unter dem Zeiger
    public void Vorschau(GebArt? art, Vector3 p, float dreh, bool erlaubt)
    {
        if (art is null)
        {
            _vorschau.Visible = false;
            return;
        }
        var name = art == GebArt.Bruecke ? "bruecke_plan" : GebModell(new Gebaeude { Art = art.Value, Fertig = true }, false);
        if (art == GebArt.Bruecke)
        {
            var (a, e) = _sim.Karte.BrueckenEnden();
            var mitte = (a + e) / 2;
            if (!_m.ContainsKey(name))
            {
                _m[name] = AeBruecke.Netz(a - mitte, e - mitte, AeKarte.WasserHoehe - 0.6f - mitte.Y, 1);
            }
            p = mitte;
            dreh = 0;
        }
        _vorschau.Mesh = _m[name];
        _vorschau.Transform = new Transform3D(new Basis(Vector3.Up, dreh), art == GebArt.Bruecke ? p : _sim.Karte.Auf(p));
        _vorschauMat.SetShaderParameter("farbe", erlaubt ? new Vector3(0.35f, 0.75f, 1) : new Vector3(1, 0.3f, 0.25f));
        _vorschau.Visible = true;
    }

    // ---------------- Messung
    public (int Dreiecke, int Aufrufe, int Schattenaufrufe, int Gesamt) Messen()
    {
        var rid = GetViewport().GetViewportRid();
        var tris = (int)RenderingServer.ViewportGetRenderInfo(rid, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.PrimitivesInFrame);
        var calls = (int)RenderingServer.ViewportGetRenderInfo(rid, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
        var sc = (int)RenderingServer.ViewportGetRenderInfo(rid, RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
        var ges = (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        return (tris, calls, sc, ges);
    }
}
