using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Die sichtbare Welt einer Karte: gebackene Netze, Boden, Wasser, Himmel und Licht. Kennt keine Spielregeln.</summary>
public sealed partial class DrBild : Node3D
{
    public const string Ordner = "res://arkade/arkade_aeterna_b/";
    public const float TurmGroesse = 1.45f;
    private const int RingPlaetze = 4;

    private readonly System.Collections.Generic.Dictionary<string, Mesh> _modelle;
    private readonly ShaderMaterial _boden;

    public DrBild(string karte, ArkadeGrafik grafik)
    {
        Karte = KarteLesen(karte);
        _modelle = Modelle();
        AddChild(Netz(_modelle[$"karte_{karte}_welt"], Welt(), schatten: false));
        AddChild(Schatten(_modelle[$"karte_{karte}_schatten"]));
        AddChild(Netz(_modelle[$"karte_{karte}_boden"], _boden = Boden(), schatten: false));
        if (_modelle.TryGetValue($"karte_{karte}_wasser", out var wasser))
        {
            var m = Bemalt("wasser", ("wellen", "wellen.png"));
            m.SetShaderParameter("farbe", new Color(0.12f, 0.62f, 0.62f));
            AddChild(Netz(wasser, m, schatten: false));
        }
        Lampe(new Vector3(Karte.Obelisk.X, 6, Karte.Obelisk.Y), Karte.Farbe, 6, 14);
        foreach (var r in Karte.Risse)
        {
            Lampe(new Vector3(r.X, 2, r.Y + 0.6f), new Color(0.6f, 0.25f, 1), 4, 8);
        }
        DrNebel.Einrichten(Himmel(this, Karte.Licht, grafik, 75, Bild($"ferne_{karte}.png")), grafik);
    }

    public DrKarte Karte { get; }

    /// <summary>Ringe am Boden (Reichweite, Ziel, Auswahl), hoechstens vier; die Deckung der Farbe gibt die Staerke an.</summary>
    public void Ringe(IReadOnlyList<(Vector2 Ort, float Radius, bool Flaeche, Color Farbe)> ringe)
    {
        var ort = new Vector4[RingPlaetze];
        var farbe = new Vector4[RingPlaetze];
        for (var i = 0; i < Math.Min(ringe.Count, RingPlaetze); i++)
        {
            var r = ringe[i];
            var f = r.Farbe.SrgbToLinear();
            (ort[i], farbe[i]) = (new Vector4(r.Ort.X, r.Ort.Y, r.Radius, r.Flaeche ? 1 : 0), new Vector4(f.R, f.G, f.B, r.Farbe.A));
        }
        _boden.SetShaderParameter("ring_ort", ort);
        _boden.SetShaderParameter("ring_farbe", farbe);
    }

    /// <summary>Alle gebackenen Modelle nach Namen.</summary>
    public static System.Collections.Generic.Dictionary<string, Mesh> Modelle()
    {
        var alle = GD.Load<MeshLibrary>(Ordner + "modelle.res");
        return alle.GetItemList().ToDictionary(alle.GetItemName, alle.GetItemMesh, StringComparer.Ordinal);
    }

    public Mesh Modell(string name) => _modelle[name];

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

    public static ShaderMaterial Shader(string name) => ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Halten(GD.Load<Shader>($"{Ordner}shader/{name}.gdshader")) });

    /// <summary>Oberflaeche der festen Welt: Fels, Holz, Laub und Mauerwerk aus einem gemeinsamen Bild, darum ein Zeichenaufruf.</summary>
    private static ShaderMaterial Welt() => Bemalt("welt", ("stoffe", "stoffe.png"));

    /// <summary>Oberflaeche mit Bildern aus dem Ordner grafik (Name im Shader, Datei).</summary>
    public static ShaderMaterial Bemalt(string shader, params (string Name, string Datei)[] bilder)
    {
        var m = Shader(shader);
        foreach (var (name, datei) in bilder)
        {
            m.SetShaderParameter(name, Bild(datei));
        }
        return m;
    }

    /// <summary>Unsichtbares Netz, das nur den Schatten wirft (allein die Seiten zur Sonne, netze.gd).</summary>
    public static MeshInstance3D Schatten(Mesh netz) => new() { Mesh = netz, MaterialOverride = Shader("schatten"), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly };

    public static Texture2D Bild(string datei) => ArkadeFesthalten.Halten(GD.Load<Texture2D>($"{Ordner}grafik/{datei}"));

    /// <summary>Haut eines Wesens mit seiner Laufbewegung; getarnte sind durchsichtig.</summary>
    public static ShaderMaterial Haut(string art, bool getarnt)
    {
        var m = Shader(getarnt ? "getarnt" : "wesen_bild");
        m.SetShaderParameter("bewegung", Bewegung(art));
        m.RenderPriority = 2;   // nach dem Giftnebel (1), vor Funken, Rauch und Lebensbalken (3)
        return m;
    }

    /// <summary>Dieselbe Bewegung fuer das Netz, das nur den Schatten wirft.</summary>
    public static ShaderMaterial SchattenHaut(string art)
    {
        var m = Shader("wesen");
        m.SetShaderParameter("bewegung", Bewegung(art));
        return m;
    }

    /// <summary>Gebackene Laufbewegung: je Ecke eine Spalte, je Phase eine Zeile Orte, darunter ebenso die Normalen.</summary>
    public static Texture2D Bewegung(string art) => ArkadeFesthalten.Halten(GD.Load<Texture2D>($"{Ordner}bewegung_{art}.res"));

    public static MeshInstance3D Netz(Mesh netz, Material material, bool schatten) => new()
    {
        Mesh = netz,
        MaterialOverride = material,
        CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private ShaderMaterial Boden()
    {
        var m = Bemalt("boden", ("gras", "gras.webp"), ("weg", "weg.webp"), ("fels", "fels.webp"), ("wiese", "wiese.png"), ("flecken_bild", "flecken.png"));
        m.SetShaderParameter("maske", ArkadeFesthalten.Halten(GD.Load<Texture2D>($"{Ordner}maske_{Karte.Name}.png")));
        m.SetShaderParameter("ganz", Bild($"boden_{Karte.Name}.webp"));
        m.SetShaderParameter("bereich", new Vector4(Karte.Bereich.Position.X, Karte.Bereich.Position.Y, Karte.Bereich.Size.X, Karte.Bereich.Size.Y));
        m.SetShaderParameter("gras_ton", Karte.GrasTon);
        m.SetShaderParameter("weg_ton", Karte.WegTon);
        m.SetShaderParameter("kachel", 0.2f);
        m.RenderPriority = 1;   // nach Baeumen, Felsen und Tuermen: was sie verdecken, wird gar nicht erst gemalt
        return m;
    }

    private void Lampe(Vector3 ort, Color farbe, float kraft, float weite) =>
        AddChild(new OmniLight3D { Position = ort, LightColor = farbe, LightEnergy = kraft, OmniRange = weite, OmniAttenuation = 1.4f });

    // Zahlen wie umgebung() der Spielbilder AEB-14 bis AEB-24
    /// <summary>Himmel mit gemalter Ferne, Nebel und Sonne aus den Angaben einer Karte.</summary>
    private static Godot.Environment Himmel(Node3D wohin, Dictionary licht, ArkadeGrafik grafik, float schattenWeite, Texture2D ferne)
    {
        Color F(string name) => Color.FromHtml((string)licht[name]);
        var himmel = Shader("himmel");
        himmel.SetShaderParameter("oben", F("himmel"));
        himmel.SetShaderParameter("horizont", F("horizont"));
        himmel.SetShaderParameter("unten", F("unten"));
        himmel.SetShaderParameter("ferne", ferne);
        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = ArkadeFesthalten.Halten(new Sky { SkyMaterial = himmel }),
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            GlowEnabled = grafik != ArkadeGrafik.Niedrig,
            GlowIntensity = 0.9f,
            GlowBloom = 0.08f,
            GlowHdrThreshold = 1.1f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            FogEnabled = true,
            FogLightColor = F("nebel"),
            FogDensity = (float)licht["dichte"],
            FogSkyAffect = 0.12f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.25f,
            AdjustmentContrast = 1.05f,
        };
        wohin.AddChild(new WorldEnvironment { Environment = ArkadeFesthalten.Halten(e) });
        var dreh = licht["dreh"].AsFloat32Array();
        wohin.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(dreh[0], dreh[1], dreh[2]),
            LightColor = F("sonne"),
            LightEnergy = (float)licht["kraft"],
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = schattenWeite,
            ShadowBlur = 1.5f,
            LightVolumetricFogEnergy = 2,   // helle Kuppen, dunklere Taeler im Giftnebel
        });
        return e;
    }
}
