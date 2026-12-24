using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Zeichnet einen Raum der <see cref="RpgWelt"/> in 3D: Boden und Mauern aus Bauteilen des Pakets, Licht, Figuren,
/// Seelen, Funken und Teilchen. Die Pixel-Optik nutzt genau dieselbe Szene, nur kleiner berechnet (<see cref="LaternenwachtSpiel"/>).
/// </summary>
public sealed partial class RpgBuehne : Node3D
{
    private const float Neigung = 54f, Sichtwinkel = 30f, Abstand = 14.5f;

    /// <summary>Mondlicht; mit OpenGL und Schatten so weit kleiner, dass beide Darstellungen gleich hell sind (gemessen).</summary>
    private const float Mond = 0.55f, MondOpenGl = 0.20f;

    /// <summary>So hoch liegt die Schrift der Steintafel ueber dem Boden (m).</summary>
    public const float TafelHoch = 0.03f;

    /// <summary>Zeichenebene des Schattennetzes der Ruine.</summary>
    private const uint SchattenEbene = 8;

    /// <summary>Zeichenebene der Figuren: ein schwaches Licht nur fuer sie hebt sie vom dunklen Boden ab.</summary>
    public const uint FigurenEbene = 2;

    /// <summary>Nur der Held (rotes Licht beim Treffer).</summary>
    public const uint HeldEbene = 16;

    private readonly Dictionary<string, Mesh> _teile = new(StringComparer.Ordinal);
    private readonly Dictionary<int, RpgFigur> _figuren = [];
    private readonly List<RpgFigur> _zerfallend = [];
    private readonly Dictionary<int, NVec> _vorher = [];
    private readonly List<(OmniLight3D Licht, float Staerke, float Eigen)> _feuer = [];
    private readonly Random _wuerfel = new(7);
    private RpgWelt _welt = null!;
    private RpgBewegungen _bewegungen = null!;
    private Mesh _schwert = null!;
    private RpgHaut _haut = null!;
    private ShaderMaterial _stein = null!, _flamme = null!;
    private MultiMesh _stuecke = null!, _scheine = null!;
    private readonly RpgTeilchen _teilchen = new();
    private OmniLight3D _laterne = null!, _seelenlicht = null!;
    private DirectionalLight3D _mond = null!;
    private Godot.Environment _umgebung = null!;
    private Node3D _raum = null!;
    private Vector3 _blick;
    private float _zeit, _wackeln, _aufflammen;

    /// <summary>1 = Spielabstand, kleiner = naeher (nur fuer Pruefbilder).</summary>
    public float Naehe { get; set; } = 1f;

    /// <summary>Nur fuer Pruefbilder: Kamera nah an der Handlaterne, aus dieser Richtung (Grad um die Figur, 0 = von vorn).</summary>
    public float? Rundum { get; set; }

    public Camera3D Kamera { get; private set; } = null!;

    public static Vector3 Welt(NVec p, float hoch = 0) => new(p.X, hoch, p.Y);

    public void Aufbauen(string ordner, RpgWelt welt, ArkadeGrafik grafik, Func<Node3D?>? figur)
    {
        _welt = welt;
        var ruine = GD.Load<PackedScene>(ordner + "grafik/ruine.glb").Instantiate();
        foreach (var n in ruine.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) { _teile[n.Name] = n.Mesh; }
        ruine.Free();
        _bewegungen = new RpgBewegungen(GD.Load<PackedScene>(ordner + "grafik/bewegungen.glb"));
        _teile["laterne"] = MitLicht(_teile["laterne"], _teile["laterne_licht"]);
        _schwert = InEinem(GD.Load<PackedScene>(ordner + "grafik/schwert.fbx"));
        ShaderMaterial M(string name) => new() { Shader = GD.Load<Shader>($"{ordner}grafik/{name}.gdshader") };
        (_stein, _flamme) = (M("stein"), M("leuchten"));
        _flamme.SetShaderParameter("flackern", 1f);
        _flamme.SetShaderParameter("staerke", 2.2f);
        _haut = new RpgHaut(GD.Load<Shader>(ordner + "grafik/haut.gdshader"), GD.Load<Shader>(ordner + "grafik/haut_zerfall.gdshader"), GD.Load<Shader>(ordner + "grafik/kleidung.gdshader"), _stein);

        LichtBauen();
        _raum = new Node3D { Name = "Raum" };
        AddChild(_raum);
        RaumBauen();
        _stuecke = Viele(Formen(_teile["seele"], _teile["funke"]), M("stuecke"), 64 + 64, true);
        _scheine = Viele(new QuadMesh { Size = Vector2.One }, M("schein"), 48 + 160 + RpgTeilchen.Hoechstens, true);

        Kamera = new Camera3D { Fov = Sichtwinkel, Near = 1f, Far = 60f, RotationDegrees = new Vector3(-Neigung, 0, 0) };
        AddChild(Kamera);
        Kamera.MakeCurrent();
        _blick = Blickpunkt(Welt(welt.Held.Ort));

        Neu(welt.Held, figur?.Invoke());
        foreach (var w in welt.Alle) { _vorher[w.Nr] = w.Ort; }
        Grafik(grafik);
    }

    /// <summary>Licht und Schatten nach Stufe; die Szene bleibt dieselbe.</summary>
    public void Grafik(ArkadeGrafik g)
    {
        var gl = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
        _mond.ShadowEnabled = g == ArkadeGrafik.Hoch;
        // OpenGL zaehlt ein Licht mit Schatten erst nach dem Umrechnen in Bildschirmwerte dazu, dort wirkt dasselbe Licht staerker
        _mond.LightEnergy = gl && _mond.ShadowEnabled ? MondOpenGl : Mond;
        // Mit OpenGL zeichnet Godot fuer jedes Licht mit Schatten alles Beschienene noch einmal: dort wirft nur der Mond Schatten
        _laterne.ShadowEnabled = g == ArkadeGrafik.Hoch && !gl;
        if (_figuren.TryGetValue(_welt.Held.Nr, out var held)) { held.Feinheiten = g != ArkadeGrafik.Niedrig; }
        _umgebung.GlowEnabled = g != ArkadeGrafik.Niedrig;
    }

    /// <summary>Nur zum Pruefen: Leere hinter dem Raum in reinem Magenta, ohne Nachbearbeitung.</summary>
    public void LeereZeigen()
    {
        (_umgebung.BackgroundColor, _umgebung.TonemapMode, _umgebung.GlowEnabled) = (new Color(1, 0, 1), Godot.Environment.ToneMapper.Linear, false);
    }

    /// <summary>Alle Figuren im Bild, auch die zerfallenden.</summary>
    public IReadOnlyList<RpgFigur> AlleFiguren => [.. _figuren.Values, .. _zerfallend];

    public RpgFigur Heldfigur => _figuren[_welt.Held.Nr];

    // ---------- Raum ----------

    private void LichtBauen()
    {
        _umgebung = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.020f, 0.022f, 0.045f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.58f, 0.80f),
            AmbientLightEnergy = 0.42f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapWhite = 3f,
            GlowIntensity = 0.7f,
            GlowBloom = 0.02f,
            GlowHdrThreshold = 1.05f,
        };
        AddChild(new WorldEnvironment { Environment = _umgebung });
        _mond = new DirectionalLight3D
        {
            LightColor = new Color(0.66f, 0.74f, 1f),
            LightEnergy = Mond,
            RotationDegrees = new Vector3(-52, 38, 0),
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 26f,
            ShadowBlur = 1.4f,
        };
        AddChild(_mond);
        AddChild(new DirectionalLight3D { LightColor = new Color(1f, 0.93f, 0.84f), LightEnergy = 1.15f, RotationDegrees = new Vector3(-38, -20, 0), LightCullMask = FigurenEbene });
        _laterne = new OmniLight3D { LightColor = new Color(1f, 0.74f, 0.40f), LightEnergy = 2.6f, OmniRange = 6.5f, OmniAttenuation = 1.1f, ShadowBlur = 1.5f, ShadowCasterMask = SchattenEbene };
        // Schatten der Handlaterne nur von Mauern, Saeulen und Graebern; Figuren werfen ihren Schatten im Mondlicht
        AddChild(_laterne);
        _seelenlicht = new OmniLight3D { LightColor = new Color(0.35f, 1f, 0.86f), LightEnergy = 0f, OmniRange = 4.5f };
        AddChild(_seelenlicht);
    }

    private void RaumBauen()
    {
        var r = _welt.Raum;
        var lage = new Dictionary<string, List<(Transform3D Lage, Color Farbe)>>(StringComparer.Ordinal);
        void Setzen(string teil, Vector3 ort, float drehung = 0, float groesse = 1, float hell = 1)
        {
            if (!lage.TryGetValue(teil, out var l)) { lage[teil] = l = []; }
            l.Add((new Transform3D(new Basis(Vector3.Up, drehung).Scaled(Vector3.One * groesse), ort), new Color(hell, hell, hell)));
        }
        float Zufall(float a, float b) => a + (_wuerfel.NextSingle() * (b - a));
        int Eins(int n) => _wuerfel.Next(n);

        for (var y = 0; y < r.Hoehe; y++)
        {
            for (var x = 0; x < r.Breite; x++)
            {
                var c = r.Zeichen(x, y);
                var o = new Vector3(x + 0.5f, 0, y + 0.5f);
                if (c == RpgRaum.Wand)
                {
                    var (ost, west) = (r.Zeichen(x + 1, y) == RpgRaum.Wand, r.Zeichen(x - 1, y) == RpgRaum.Wand);
                    if (y == 0) { Setzen(x % 5 == 2 ? "mauer_fenster" : new[] { "mauer_hoch_a", "mauer_hoch_b", "mauer_hoch_c" }[Eins(3)], o, 0, 1, Zufall(0.85f, 1f)); if (x % 5 == 2) { Setzen("fensterglas", o); } }
                    else if (y == r.Hoehe - 1) { Setzen(Eins(2) == 0 ? "mauer_tief_a" : "mauer_tief_b", o, MathF.PI, 1, Zufall(0.8f, 0.95f)); }
                    else if (x == 0 || x == r.Breite - 1) { Setzen(y > r.Hoehe - 5 ? "mauer_tief_b" : Eins(2) == 0 ? "mauer_hoch_b" : "mauer_hoch_c", o, x == 0 ? MathF.PI / 2 : -MathF.PI / 2, 1, Zufall(0.85f, 1f)); }
                    else { Setzen("mauer_innen", o, ost || west ? 0 : MathF.PI / 2, 1, Zufall(0.9f, 1.05f)); }
                    continue;
                }
                var wahl = Eins(20);
                Setzen(wahl < 11 ? "platte_a" : wahl < 14 ? "platte_b" : wahl < 17 ? "platte_c" : "platte_d", o, Eins(4) * MathF.PI / 2, 1, Zufall(0.74f, 1.04f));
                switch (c)
                {
                    // hohe Saeulen nur hinten: davor wuerden sie die Kaempfenden verdecken
                    case RpgRaum.Saeule: Setzen(y <= 4 ? "saeule" : Eins(2) == 0 ? "saeule_kaputt" : "saeule_stumpf", o, Eins(4) * MathF.PI / 2, 1, Zufall(0.9f, 1.05f)); break;
                    case RpgRaum.Grab: Setzen(Eins(2) == 0 ? "grab_a" : "grab_b", o, Zufall(-0.12f, 0.12f), 1.25f, Zufall(0.95f, 1.15f)); break;
                    case RpgRaum.Schutt: Setzen("schutt", o, Zufall(0, 6), 1.25f); break;
                    case RpgRaum.Fackel: Setzen("feuerschale", o); Setzen("glut", o); Setzen("flamme", o + new Vector3(0, 1.14f, 0), 0, 1.15f); Feuer(o); break;
                    case RpgRaum.Riss: Setzen("riss", o, Zufall(0, 6), 1.1f); break;
                }
                // Gras und Kerzen dort, wo niemand laeuft: an Mauern und Graebern
                var amRand = !r.Frei(x - 1, y) || !r.Frei(x + 1, y) || !r.Frei(x, y - 1);
                if (c == RpgRaum.Boden && amRand && Eins(3) == 0) { Setzen("gras", o + new Vector3(Zufall(-0.3f, 0.3f), 0, Zufall(-0.42f, -0.2f)), Zufall(0, 6), Zufall(0.9f, 1.5f)); }
                if (c == RpgRaum.Grab && Eins(3) == 0) { var k = o + new Vector3(Zufall(-0.25f, 0.25f), 0.12f, 0.42f); Setzen("kerzen", k); Setzen("kerzen_licht", k); }
            }
        }
        // Alles, was fest steht, in einem Netz, dazu eins nur fuer Schatten: dort sind die Mauern glatte Quader, denn ihre vielen Einzelsteine sieht
        // man im Schatten nicht, sie kosten aber je Lichtrichtung noch einmal. Leuchtendes hat die Deckung 0 (siehe stein.gdshader)
        var licht = new HashSet<string> { "glut", "kerzen_licht", "riss", "fensterglas" };
        var raum = (P: new List<Vector3>(), N: new List<Vector3>(), F: new List<Color>());
        var schatten = (P: new List<Vector3>(), N: new List<Vector3>(), F: new List<Color>());
        foreach (var (teil, l) in lage)
        {
            if (teil == "flamme")
            {
                var m = Viele(teil, _flamme, l.Count);
                for (var i = 0; i < l.Count; i++) { m.SetInstanceTransform(i, l[i].Lage); m.SetInstanceColor(i, l[i].Farbe); }
                m.VisibleInstanceCount = l.Count;
                continue;
            }
            var leuchtet = licht.Contains(teil);
            var wirft = !leuchtet && teil != "gras" && !teil.StartsWith("platte", StringComparison.Ordinal);
            var glatt = teil.StartsWith("mauer", StringComparison.Ordinal) ? Quader(_teile[teil].GetAabb(), teil == "mauer_fenster") : null;
            var a = _teile[teil].SurfaceGetArrays(0);
            var (p, n, f) = ((Vector3[])a[(int)Mesh.ArrayType.Vertex], (Vector3[])a[(int)Mesh.ArrayType.Normal], (Color[])a[(int)Mesh.ArrayType.Color]);
            var folge = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, p.Length).ToArray() : (int[])a[(int)Mesh.ArrayType.Index];
            foreach (var (t, farbe) in l)
            {
                foreach (var i in folge) { raum.P.Add(t * p[i]); raum.N.Add((t.Basis * n[i]).Normalized()); raum.F.Add(new Color(f[i] * farbe, leuchtet ? 0f : 1f)); }
                if (!wirft) { continue; }
                foreach (var e in glatt ?? folge.Select(i => p[i])) { schatten.P.Add(t * e); schatten.N.Add(Vector3.Up); schatten.F.Add(Colors.White); }
            }
        }
        // Hof rund um den Raum: am Rand sieht die Kamera ueber die Mauern hinaus, dort liegt mondheller Boden statt schwarzer Leere
        void Flaeche(float x0, float z0, float x1, float z1, float hell, float hoch = -0.02f)
        {
            var ecken = new[] { new Vector3(x0, hoch, z0), new Vector3(x1, hoch, z0), new Vector3(x1, hoch, z1), new Vector3(x0, hoch, z1) };
            foreach (var i in new[] { 0, 1, 2, 0, 2, 3 }) { raum.P.Add(ecken[i]); raum.N.Add(Vector3.Up); raum.F.Add(new Color(0.25f * hell, 0.29f * hell, 0.37f * hell)); }
        }
        if (r.Tafel is { } tafel)
        {
            // Steinrahmen der Tafel mit der Steuerung, etwas groesser als die Schrift
            var (b, h) = ((tafel.Breite / 2f) + 0.14f, (LaternenwachtSpiel.TafelHoehe(tafel.Breite) / 2f) + 0.14f);
            Flaeche(tafel.Ort.X - b, tafel.Ort.Y - h, tafel.Ort.X + b, tafel.Ort.Y + h, 1.9f, TafelHoch - 0.012f);
        }
        const int Hof = 8, Feld = 2;
        Flaeche(-40, -40, r.Breite + 40, r.Hoehe + 40, 0.35f, -0.25f);   // dunkler Grund unter den Fugen aller Platten
        for (var z = -Hof; z < r.Hoehe + Hof; z += Feld)
        {
            for (var x = -Hof; x < r.Breite + Hof; x += Feld)
            {
                if (x < 0 || z < 0 || x >= r.Breite || z >= r.Hoehe) { Flaeche(x, z, x + Feld, z + Feld, Zufall(0.8f, 1.2f)); }
            }
        }
        foreach (var (x0, z0, x1, z1) in new (float, float, float, float)[] { (-40f, -40f, r.Breite + 40f, -Hof), (-40f, r.Hoehe + Hof, r.Breite + 40f, r.Hoehe + 40f), (-40f, -Hof, -Hof, r.Hoehe + Hof), (r.Breite + Hof, -Hof, r.Breite + 40f, r.Hoehe + Hof) }) { Flaeche(x0, z0, x1, z1, 1f); }
        _raum.AddChild(new MeshInstance3D { Mesh = Netz(raum.P, raum.N, raum.F), MaterialOverride = _stein, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _raum.AddChild(new MeshInstance3D { Mesh = Netz(schatten.P, schatten.N, schatten.F), MaterialOverride = _stein, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Layers = SchattenEbene });
    }

    /// <summary>Ein Mauerstueck fuer den Schatten als glatter Quader; eine Fenstermauer als vier Quader rund um die Oeffnung (erzeuge_ruine.py, mauer).</summary>
    private static Vector3[] Quader(Aabb a, bool fenster)
    {
        static IEnumerable<Vector3> Einer(Vector3 von, Vector3 bis) => new BoxMesh { Size = bis - von }.GetFaces().Select(e => e + ((von + bis) / 2f));
        const float Halb = 0.2f, Unten = 1.08f, Oben = 2.52f;
        var (v, b) = (a.Position, a.End);
        return fenster
            ? [.. Einer(v, b with { Y = Unten }), .. Einer(v with { Y = Oben }, b), .. Einer(v with { Y = Unten }, new Vector3(-Halb, Oben, b.Z)), .. Einer(new Vector3(Halb, Unten, v.Z), b with { Y = Oben })]
            : [.. Einer(v, b)];
    }

    /// <summary>Netz mit mehreren einfarbigen Flaechen zu einer Flaeche mit Eckenfarben: ein Zeichenaufruf statt fuenf.</summary>
    internal static ArrayMesh InEinem(PackedScene datei)
    {
        var szene = datei.Instantiate<Node3D>();
        var (p, n, f) = (new List<Vector3>(), new List<Vector3>(), new List<Color>());
        foreach (var m in szene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            for (var i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                var farbe = m.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D s ? s.AlbedoColor : Colors.White;
                var a = m.Mesh.SurfaceGetArrays(i);
                var (ecken, richtungen) = ((Vector3[])a[(int)Mesh.ArrayType.Vertex], (Vector3[])a[(int)Mesh.ArrayType.Normal]);
                foreach (var k in (int[])a[(int)Mesh.ArrayType.Index]) { p.Add(m.Transform * ecken[k]); n.Add((m.Transform.Basis * richtungen[k]).Normalized()); f.Add(farbe); }
            }
        }
        szene.Free();
        return Netz(p, n, f);
    }

    /// <summary>Bauteil und sein Leuchtendes (Deckung 0) in einem Netz.</summary>
    internal static ArrayMesh MitLicht(Mesh fest, Mesh licht)
    {
        var (p, n, f) = (new List<Vector3>(), new List<Vector3>(), new List<Color>());
        foreach (var (m, deckung) in new[] { (fest, 1f), (licht, 0f) })
        {
            var a = m.SurfaceGetArrays(0);
            var (ecken, richtungen, farben) = ((Vector3[])a[(int)Mesh.ArrayType.Vertex], (Vector3[])a[(int)Mesh.ArrayType.Normal], (Color[])a[(int)Mesh.ArrayType.Color]);
            var folge = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : (int[])a[(int)Mesh.ArrayType.Index];
            foreach (var i in folge) { p.Add(ecken[i]); n.Add(richtungen[i]); f.Add(new Color(farben[i], deckung)); }
        }
        return Netz(p, n, f);
    }

    private static ArrayMesh Netz(List<Vector3> p, List<Vector3> n, List<Color> f)
    {
        var ar = new Godot.Collections.Array();
        ar.Resize((int)Mesh.ArrayType.Max);
        ar[(int)Mesh.ArrayType.Vertex] = p.ToArray();
        ar[(int)Mesh.ArrayType.Normal] = n.ToArray();
        ar[(int)Mesh.ArrayType.Color] = f.ToArray();
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar);
        return netz;
    }

    /// <summary>Mehrere Formen in einem Netz, die Nummer steht in UV.x (stuecke.gdshader zeigt je Stueck nur eine).</summary>
    private static ArrayMesh Formen(params Mesh[] formen)
    {
        var (p, f, nummer) = (new List<Vector3>(), new List<Color>(), new List<Vector2>());
        for (var k = 0; k < formen.Length; k++)
        {
            var a = formen[k].SurfaceGetArrays(0);
            var ecken = (Vector3[])a[(int)Mesh.ArrayType.Vertex];
            var farben = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : (Color[])a[(int)Mesh.ArrayType.Color];
            var folge = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : (int[])a[(int)Mesh.ArrayType.Index];
            foreach (var i in folge) { p.Add(ecken[i]); f.Add(farben?[i] ?? Colors.White); nummer.Add(new Vector2(k, 0)); }
        }
        var ar = new Godot.Collections.Array();
        ar.Resize((int)Mesh.ArrayType.Max);
        ar[(int)Mesh.ArrayType.Vertex] = p.ToArray();
        ar[(int)Mesh.ArrayType.Color] = f.ToArray();
        ar[(int)Mesh.ArrayType.TexUV] = nummer.ToArray();
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar);
        return netz;
    }

    private void Feuer(Vector3 ort)
    {
        var l = new OmniLight3D { LightColor = new Color(1f, 0.52f, 0.22f), LightEnergy = 2.4f, OmniRange = 6.5f, OmniAttenuation = 1.2f, Position = ort + new Vector3(0, 1.75f, 0.1f) };
        _raum.AddChild(l);
        _feuer.Add((l, 2.4f, ort.X * 1.7f));
    }

    private MultiMesh Viele(string teil, Material material, int anzahl) => Viele(_teile[teil], material, anzahl);

    private MultiMesh Viele(Mesh netz, Material material, int anzahl, bool angaben = false)
    {
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = angaben, Mesh = netz, InstanceCount = anzahl, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = m, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(_welt.Raum.Breite + 4, 8, _welt.Raum.Hoehe + 4)) });
        return m;
    }

    // ---------- Figuren ----------

    private RpgFigur Neu(Wesen w, Node3D? figur = null)
    {
        var f = RpgFigur.Bauen(w.Art, _bewegungen, n => _teile[n], _schwert, _haut, figur);
        AddChild(f);
        _figuren[w.Nr] = f;
        return f;
    }

    /// <summary>Vor jedem Takt der Regeln: Lage merken, damit das Bild zwischen zwei Takten weich bleibt.</summary>
    public void Merken()
    {
        foreach (var w in _welt.Alle) { _vorher[w.Nr] = w.Ort; }
        foreach (var f in _welt.Funken) { _vorher[f.Nr] = f.Ort; }
        foreach (var s in _welt.Seelen) { _vorher[s.Nr] = s.Ort; }
    }

    /// <summary>Was in einem Takt geschah, als Bild.</summary>
    public void Ereignis(in Ereignis e)
    {
        var o = Welt(e.Ort, 1f);
        switch (e.Art)
        {
            case EreignisArt.Funke: _figuren[_welt.Held.Nr].Oben("Spell_Simple_Shoot", 0.5f); break;
            case EreignisArt.FunkeWeg: _teilchen.Stoss(Welt(e.Ort, 1.05f), new Color(1f, 0.8f, 0.4f), 7, 2.2f, 0.25f, 0.05f); break;
            case EreignisArt.Treffer: if (_figuren.TryGetValue(e.Nr, out var g)) { g.Getroffen(); } break;
            case EreignisArt.HeldGetroffen: _figuren[_welt.Held.Nr].Getroffen(); _wackeln = 0.28f; break;
            case EreignisArt.Zerfallen:
                if (_figuren.Remove(e.Nr, out var f))
                {
                    f.Zerfallen();
                    _zerfallend.Add(f);
                    if (e.Wer != WesenArt.Held)
                    {
                        _teilchen.Stoss(o, e.Wer == WesenArt.Krieger ? new Color(0.55f, 0.95f, 0.85f) : new Color(1f, 0.42f, 0.14f), 16, 2.4f, 0.8f, 0.07f, -1f);
                        _teilchen.Stoss(o, new Color(0.16f, 0.14f, 0.17f), 14, 1.4f, 1.1f, 0.09f, -1.5f);
                    }
                }
                break;
            case EreignisArt.SeeleGenommen: _teilchen.Stoss(o, new Color(0.35f, 1f, 0.85f), 8, 1.6f, 0.4f, 0.05f, 2f); break;
            case EreignisArt.SeeleGefressen: _teilchen.Stoss(o, new Color(0.7f, 0.3f, 1f), 18, 2.6f, 0.6f, 0.06f, 1f); break;
            case EreignisArt.KriegerGerufen: _teilchen.Ring(Welt(e.Ort, 0.1f), new Color(0.3f, 1f, 0.85f), 26, 0.75f); _figuren[_welt.Held.Nr].Oben("Spell_Double_Enter", 0.6f); break;
            case EreignisArt.Geheilt: _teilchen.Ring(Welt(e.Ort, 0.15f), new Color(1f, 0.78f, 0.36f), 30, 0.55f); _aufflammen = 1f; break;
            case EreignisArt.Ausgewichen: _teilchen.Stoss(Welt(e.Ort, 0.12f), new Color(0.32f, 0.33f, 0.42f), 9, 1.6f, 0.4f, 0.07f, 0.5f); break;
        }
    }

    /// <summary>Ein Bild zeichnen. <paramref name="anteil"/> = wie weit zwischen zwei Takten (0 bis 1).</summary>
    public void Zeigen(float anteil, float zeit)
    {
        _zeit += zeit;
        var schatten = _mond.ShadowEnabled ? 0.35f : 0.62f;
        int stuecke = 0, scheine = 0;
        void Dazu(MultiMesh m, ref int n, Transform3D lage, Color farbe, Color angaben)
        {
            if (n >= m.InstanceCount) { return; }
            m.SetInstanceTransform(n, lage);
            m.SetInstanceColor(n, farbe);
            m.SetInstanceCustomData(n++, angaben);
        }
        void Stueck(int form, Transform3D lage) => Dazu(_stuecke, ref stuecke, lage, Colors.White, new Color(form, 0, 0));
        void Fleck(Vector3 o, float g, float a) => Dazu(_scheine, ref scheine, new Transform3D(Basis.FromScale(new Vector3(g, 1, g)), new Vector3(o.X, 0.022f, o.Z)), new Color(0.01f, 0.01f, 0.03f, a), new Color(0, 0, 0));
        void Schein(Vector3 o, float g, Color f) => Dazu(_scheine, ref scheine, new Transform3D(Basis.FromScale(Vector3.One * g), o), f, new Color(1, 0, 0));

        foreach (var w in _welt.Alle)
        {
            if (!w.Lebt) { continue; }
            var f = _figuren.TryGetValue(w.Nr, out var da) ? da : Neu(w);
            var ort = Mischen(w.Nr, w.Ort, anteil);
            f.Zeigen(w, ort, zeit, _welt.Z);
        }
        for (var i = _zerfallend.Count - 1; i >= 0; i--)
        {
            if (_zerfallend[i].ZerfallWeiter(zeit)) { _zerfallend[i].QueueFree(); _zerfallend.RemoveAt(i); }
        }
        RpgAbstand.Loesen(AlleFiguren, _welt.Raum, zeit);
        foreach (var w in _welt.Alle)
        {
            if (!w.Lebt) { continue; }
            var ort = _figuren[w.Nr].Position with { Y = 0 };
            Fleck(ort, _figuren[w.Nr].Fleckbreite = w.Radius * 3.4f, w.Tun == WesenTun.Erscheint ? schatten * 0.4f : schatten);
        }
        foreach (var f in _zerfallend) { Fleck(f.Position, f.Fleckbreite, schatten * f.Rest); }
        // erst alle dunklen Flecken auf dem Boden, dann das Licht darueber
        foreach (var w in _welt.Alle)
        {
            if (w.Lebt && w.Art == WesenArt.Krieger) { var ort = _figuren[w.Nr].Position with { Y = 0 }; Schein(ort + new Vector3(0, 1.1f, 0), 0.9f, new Color(0.10f, 0.42f, 0.36f, 0.35f)); }
        }

        foreach (var s in _welt.Seelen)
        {
            var o = Mischen(s.Nr, s.Ort, anteil) + new Vector3(0, 0.55f + (MathF.Sin((_zeit * 2.6f) + s.Nr) * 0.09f) + (0.5f * MathF.Max(0, 0.35f - s.Alter)), 0);
            var g = MathF.Min(1, s.Alter * 4f) * 1.45f;
            Stueck(0, new Transform3D(new Basis(Vector3.Up, _zeit * 1.5f).Scaled(Vector3.One * g), o));
            Schein(o + new Vector3(0, 0.05f, 0), 1.15f + (MathF.Sin((_zeit * 4f) + s.Nr) * 0.1f), new Color(0.16f, 0.75f, 0.62f, 0.8f));
        }
        foreach (var k in _welt.Funken)
        {
            var o = Mischen(k.Nr, k.Ort, anteil) + new Vector3(0, 1.05f, 0);
            Stueck(1, new Transform3D(new Basis(Vector3.Up, _zeit * 9f).Scaled(Vector3.One * 1.5f), o));
            Schein(o, 1.3f, new Color(1f, 0.55f, 0.18f, 1f));
            for (var i = 1; i < 5; i++) { Schein(o - (Welt(k.Tempo) * 0.016f * i), 0.62f - (i * 0.1f), new Color(1f, 0.45f, 0.12f, 0.8f - (i * 0.15f))); }
        }

        for (var i = 0; i < _feuer.Count; i++)
        {
            var (l, st, eigen) = _feuer[i];
            var flackern = 1f + (0.10f * MathF.Sin((_zeit * 11f) + eigen)) + (0.07f * MathF.Sin((_zeit * 17.3f) + (eigen * 2f)));
            l.LightEnergy = st * flackern;
            Schein(l.Position - new Vector3(0, 0.3f, 0), 2.6f * flackern, new Color(1f, 0.38f, 0.10f, 0.55f));
            if (_wuerfel.NextSingle() < zeit * 7f) { _teilchen.Stoss(l.Position - new Vector3(0, 0.3f, 0), new Color(1f, 0.55f, 0.2f), 1, 0.35f, 1.3f, 0.035f, 1.3f); }
        }
        foreach (var r in _welt.Raum.Risse) { Schein(Welt(r, 0.25f), 2.2f + (0.2f * MathF.Sin((_zeit * 2f) + r.X)), new Color(0.9f, 0.16f, 0.05f, 0.6f)); }

        // Handlaterne: Licht an der Lampe, flammt beim Heilen auf
        var held = Mischen(_welt.Held.Nr, _welt.Held.Ort, anteil);
        var lampe = _figuren.TryGetValue(_welt.Held.Nr, out var hf) && hf.Laterne is { } la ? la.GlobalPosition + new Vector3(0, -0.25f, 0) : held + new Vector3(0, 0.6f, 0);
        _aufflammen = Mathf.MoveToward(_aufflammen, 0, zeit * 1.3f);
        var aus = _welt.Held.Lebt ? 1f : Math.Max(0, 1f - ((_welt.Held.Zeit + _tot) * 0.7f));
        if (!_welt.Held.Lebt) { _tot += zeit; }
        _laterne.Position = lampe + new Vector3(0, 0.55f, 0);
        _laterne.LightEnergy = (2.6f + (_aufflammen * 5f) + (0.15f * MathF.Sin(_zeit * 9f))) * aus;
        _laterne.OmniRange = 6.5f + (_aufflammen * 3f);
        // klein: der Schein liegt im Bild ueber allem hinter der Lampe, ein grosser liesse das Bein durchsichtig wirken
        Schein(lampe, (0.5f + (_aufflammen * 1.5f)) * aus, new Color(1f, 0.62f, 0.24f, 0.55f));

        // ein Licht fuer die Seele, die dem Helden am naechsten liegt
        var nah = _welt.Seelen.MinBy(s => NVec.DistanceSquared(s.Ort, _welt.Held.Ort));
        _seelenlicht.LightEnergy = Mathf.MoveToward(_seelenlicht.LightEnergy, nah is null ? 0 : 1.6f, zeit * 5f);
        if (nah is not null) { _seelenlicht.Position = Welt(nah.Ort, 0.9f); }

        _teilchen.Weiter(zeit, (o, g, drehung, farbe) => Dazu(_scheine, ref scheine, new Transform3D(Basis.FromScale(Vector3.One * g), o), farbe, new Color(2, drehung, 0)));
        _scheine.VisibleInstanceCount = scheine;
        _stuecke.VisibleInstanceCount = stuecke;

        _blick = _blick.Lerp(Blickpunkt(held), 1f - MathF.Exp(-7f * zeit));
        _wackeln = Mathf.MoveToward(_wackeln, 0, zeit);
        var w0 = _wackeln * 0.35f;
        if (Rundum is { } grad && hf?.Laterne is { } nahe)
        {
            Kamera.RotationDegrees = new Vector3(-12, Mathf.RadToDeg(hf.Rotation.Y) + grad, 0);
            (Kamera.Near, Kamera.Position) = (0.05f, nahe.GlobalPosition + new Vector3(0, -0.05f, 0) + (Kamera.Basis.Z * 1.7f));
            return;
        }
        Kamera.Position = _blick + (Kamera.Basis.Z * Abstand * Naehe) + new Vector3(MathF.Sin(_zeit * 71f) * w0, MathF.Sin(_zeit * 57f) * w0, 0);
    }

    private float _tot;

    /// <summary>Kamera folgt dem Helden, bleibt aber im Raum.</summary>
    private Vector3 Blickpunkt(Vector3 held)
    {
        var r = _welt.Raum;
        return new Vector3(Math.Clamp(held.X, MathF.Min(7f, r.Breite / 2f), MathF.Max(r.Breite - 7f, r.Breite / 2f)), 0.6f, Math.Clamp(held.Z, 4.2f, r.Hoehe - 3.6f));
    }

    private Vector3 Mischen(int nr, NVec jetzt, float anteil) => Welt(_vorher.TryGetValue(nr, out var v) ? NVec.Lerp(v, jetzt, anteil) : jetzt);

    /// <summary>Punkt auf dem Spielfeld unter einem Bildpunkt dieser Ansicht (Hoehe, in der die Funken fliegen).</summary>
    public NVec? Unter(Vector2 bildpunkt)
    {
        var (von, richtung) = (Kamera.ProjectRayOrigin(bildpunkt), Kamera.ProjectRayNormal(bildpunkt));
        if (richtung.Y > -0.01f) { return null; }
        var p = von + (richtung * ((1.05f - von.Y) / richtung.Y));
        return new NVec(p.X, p.Z);
    }

    /// <summary>Lebende Figuren mit ihrem Bildpunkt ueber dem Kopf (fuer die kleinen Lebensbalken).</summary>
    public IEnumerable<(Wesen Wer, Vector2 Bildpunkt)> UeberKoepfen()
    {
        foreach (var w in _welt.Alle)
        {
            if (w.Lebt && w.Tun != WesenTun.Erscheint && _figuren.TryGetValue(w.Nr, out var f))
            {
                yield return (w, Kamera.UnprojectPosition((f.Position with { Y = 0 }) + new Vector3(0, f.Groesse + 0.28f, 0)));
            }
        }
    }

    public override void _ExitTree()
    {
        RpgFigur.Leeren();
        _bewegungen.Dispose();
    }
}
