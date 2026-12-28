using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Die sichtbare Welt einer Karte: gebackene Netze, Boden, Wasser, Himmel und Licht. Kennt keine Spielregeln.</summary>
public sealed partial class DrBild : Node3D
{
    public const string Ordner = "res://arkade/arkade_aeterna_b/";
    public const float TurmGroesse = 1.45f;

    private readonly System.Collections.Generic.Dictionary<string, Mesh> _modelle = new(StringComparer.Ordinal);
    private readonly Material _welt = Shader("welt");
    private readonly Material _durch = Shader("durch");
    private readonly ArkadeGrafik _grafik;

    public DrBild(string karte, ArkadeGrafik grafik)
    {
        _grafik = grafik;
        Karte = KarteLesen(karte);
        var alle = GD.Load<MeshLibrary>(Ordner + "modelle.res");
        foreach (var n in alle.GetItemList())
        {
            _modelle[alle.GetItemName(n)] = alle.GetItemMesh(n);
        }
        for (var i = 0; i < 4; i++)
        {
            Setzen($"karte_{karte}_{i}", Transform3D.Identity);
        }
        AddChild(Netz(_modelle[$"karte_{karte}_boden"], Boden(), schatten: false));
        if (_modelle.TryGetValue($"karte_{karte}_wasser", out var wasser))
        {
            var m = Shader("wasser");
            m.SetShaderParameter("farbe", new Color(0.12f, 0.62f, 0.62f));
            AddChild(Netz(wasser, m, schatten: false));
        }
        Lampe(new Vector3(Karte.Obelisk.X, 6, Karte.Obelisk.Y), Karte.Farbe, 6, 14);
        foreach (var r in Karte.Risse)
        {
            Lampe(new Vector3(r.X, 2, r.Y + 0.6f), new Color(0.6f, 0.25f, 1), 4, 8);
        }
        Himmel();
    }

    public DrKarte Karte { get; }

    public Mesh Modell(string name) => _modelle[name];

    /// <summary>Ein Modell in die Welt setzen; Getarntes (Schleicher) ist durchsichtig und wirft keinen Schatten.</summary>
    public MeshInstance3D Setzen(string modell, Transform3D lage)
    {
        var getarnt = modell.StartsWith("wesen_schleicher", StringComparison.Ordinal);
        var n = Netz(_modelle[modell], getarnt ? _durch : _welt, !getarnt);
        n.Transform = lage;
        AddChild(n);
        return n;
    }

    /// <summary>Lage eines Turms (oder leeren Sockels) auf Sockel <paramref name="i"/>: Blick zum naechsten Wegpunkt.</summary>
    public Transform3D SockelLage(int i)
    {
        var p = Karte.Sockel[i];
        var ziel = Enumerable.Range(0, (int)(Karte.Wege.Max(w => w.Laenge) * 2))
            .SelectMany(m => Karte.Wege.Select(w => w.Bei(m * 0.5f).Ort)).MinBy(q => q.DistanceSquaredTo(p));
        var d = ziel - p;
        return new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-d.X, -d.Y)).Scaled(Vector3.One * TurmGroesse), new Vector3(p.X, 0.12f, p.Y));
    }

    public static DrKarte KarteLesen(string name) => new(name, Lesen($"karte_{name}.json"));

    public static string Text(string datei) => Godot.FileAccess.GetFileAsString(Ordner + datei) is { Length: > 0 } text
        ? text : throw new InvalidOperationException($"{Ordner}{datei} fehlt.");

    public static Dictionary Lesen(string datei)
    {
        var text = Godot.FileAccess.GetFileAsString(Ordner + datei);
        return text.Length > 0 && Json.ParseString(text).Obj is Dictionary d ? d : throw new InvalidOperationException($"{datei} fehlt oder ist beschaedigt");
    }

    private static ShaderMaterial Shader(string name) => new() { Shader = GD.Load<Shader>($"{Ordner}shader/{name}.gdshader") };

    private static MeshInstance3D Netz(Mesh netz, Material material, bool schatten) => new()
    {
        Mesh = netz,
        MaterialOverride = material,
        CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private ShaderMaterial Boden()
    {
        var m = Shader("boden");
        m.SetShaderParameter("gras", GD.Load<Texture2D>(Ordner + "grafik/Grass004.jpg"));
        m.SetShaderParameter("weg", GD.Load<Texture2D>(Ordner + "grafik/Ground037.jpg"));
        m.SetShaderParameter("fels", GD.Load<Texture2D>(Ordner + "grafik/Rock030.jpg"));
        m.SetShaderParameter("maske", GD.Load<Texture2D>($"{Ordner}maske_{Karte.Name}.png"));
        m.SetShaderParameter("bereich", new Vector4(Karte.Bereich.Position.X, Karte.Bereich.Position.Y, Karte.Bereich.Size.X, Karte.Bereich.Size.Y));
        m.SetShaderParameter("gras_ton", Karte.GrasTon);
        m.SetShaderParameter("weg_ton", Karte.WegTon);
        m.SetShaderParameter("kachel", 0.2f);
        return m;
    }

    private void Lampe(Vector3 ort, Color farbe, float kraft, float weite) =>
        AddChild(new OmniLight3D { Position = ort, LightColor = farbe, LightEnergy = kraft, OmniRange = weite, OmniAttenuation = 1.4f });

    // Zahlen wie umgebung() der Spielbilder AEB-14 bis AEB-24
    private void Himmel()
    {
        Color F(string name) => Color.FromHtml((string)Karte.Licht[name]);
        var himmel = new ProceduralSkyMaterial { SkyTopColor = F("himmel"), SkyHorizonColor = F("horizont"), GroundHorizonColor = F("horizont"), GroundBottomColor = F("unten"), SunAngleMax = 20 };
        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = himmel },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            GlowEnabled = _grafik != ArkadeGrafik.Niedrig,
            GlowIntensity = 0.9f,
            GlowBloom = 0.08f,
            GlowHdrThreshold = 1.1f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            FogEnabled = true,
            FogLightColor = F("nebel"),
            FogDensity = (float)Karte.Licht["dichte"],
            FogSkyAffect = 0.3f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.25f,
            AdjustmentContrast = 1.05f,
        };
        AddChild(new WorldEnvironment { Environment = e });
        var dreh = Karte.Licht["dreh"].AsFloat32Array();
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(dreh[0], dreh[1], dreh[2]),
            LightColor = F("sonne"),
            LightEnergy = (float)Karte.Licht["kraft"],
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits,
            DirectionalShadowMaxDistance = 60,
            ShadowBlur = 1.5f,
        });
    }
}
