using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Baut die Raumstation eines Levels: Teile des Paket-Baukastens je Stueck von 12 Metern zu einem Netz zusammengefasst (<see cref="Netzsammler"/>),
/// alle Texturen in einem Stapel. Alles steht fest; das Licht wandert nur als Zahl <see cref="Strom"/> durch die Shader.
/// </summary>
internal sealed partial class Station : Node3D
{
    private const float Stueck = 12;
    private readonly SortedDictionary<int, Netzsammler> _stuecke = [];
    private readonly Dictionary<string, int> _schichten = [];
    private readonly List<StandardMaterial3D> _vorlagen = [];
    private readonly Dictionary<string, List<(Godot.Collections.Array Netz, Transform3D Lage, int Schicht, Color Ton)>> _teile = [];
    private readonly ShaderMaterial _material = null!;
    private readonly ShaderMaterial _weltall = null!;
    private readonly string _grafik = "";

    /// <summary>Je Ding des Levels sein Modell (null = unsichtbar oder eigenes Bild).</summary>
    public Node3D?[] Dinge { get; } = [];
    public List<Node3D> Luefter { get; } = [];

    /// <summary>Je Sperre ihr beweglicher Teil (Tor, morsche Wand, morscher Boden), null = fest eingebaut.</summary>
    public Node3D?[] Sperren { get; } = [];
    private readonly IReadOnlyList<string> _waffen = [];

    public Station()
    {
    }

    public Station(Level level, IReadOnlyList<string> waffen, string grafik)
    {
        _waffen = waffen;
        _grafik = grafik;
        _weltall = Shader("weltall");
        AddChild(new MeshInstance3D { Name = "Weltall", Mesh = new QuadMesh { Size = new(160, 80), Material = _weltall }, Position = new(0, 0, -45) });

        var (von, bis) = (level.Boeden.Min(b => b.Von) - 16, level.Boeden.Max(b => b.Bis) + 16);
        var wand = new Color("8b9fcb");
        for (var (x, i) = (von, 0); x < bis; x += 4, i++)
        {
            var fenster = i % 3 != 0;
            Teil(fenster ? "WallAstra_Straight_Flat_Window" : "WallAstra_Straight", x, 0, -5, 90, ton: wand);
            // Aufsaetze beginnen im Baukasten schon auf Wandhoehe (3 bis 5 Meter)
            Teil(i % 3 == 0 ? "TopCables_Straight" : "TopAstra_Straight", x, 0, -5, 90, ton: wand);
            Teil(fenster ? "WallAstra_Straight" : "WallAstra_Straight_Flat_Window", x, 5, -5, 90, ton: wand);
            Teil("TopAstra_Straight", x, 5, -5, 90, ton: wand);
            Teil("Platform_DarkPlates", x, -0.03f, -4);
        }
        // die Waende stehen einen Meter hinter den Bodenplatten: Streifen dazwischen, sonst scheint dort das Weltall durch
        Quader(new(von - 2, -0.3f, -7.1f), new(bis + 2, -0.03f, -5.9f), new("46557a"));
        foreach (var b in level.Boeden)
        {
            var n = Math.Max(1, (int)MathF.Round((b.Bis - b.Von) / 4));
            var breite = (b.Bis - b.Von) / n;
            for (var i = 0; i < n; i++)
            {
                var x = b.Von + ((i + 0.5f) * breite);
                Teil("Platform_Squares", x, b.Y, 0, breite: breite / 4);
                for (var y = 1; y <= 5; y++)
                {
                    Teil("ShortWall_DarkMetal2_Straight", x, b.Y - (y * 2), 4, 90, breite: breite / 4);
                }
            }
            Quader(new(b.Von, b.Y - 10, -2), new(b.Von + 0.02f, b.Y - 0.01f, 2), new("232c42"));
            Quader(new(b.Bis - 0.02f, b.Y - 10, -2), new(b.Bis, b.Y - 0.01f, 2), new("232c42"));
            Leiste(new(b.Von, b.Y - 0.13f, 1.98f), new(b.Bis, b.Y - 0.01f, 2.06f));
        }
        foreach (var p in level.Platten)
        {
            var h = p.Breite / 2;
            Quader(new(p.X - h, p.Y - 0.45f, -1.4f), new(p.X + h, p.Y, 1.4f), new("46557a"));
            Leiste(new(p.X - h, p.Y - 0.14f, 1.38f), new(p.X + h, p.Y - 0.02f, 1.45f));
        }
        foreach (var k in level.Kisten)
        {
            for (var i = 0; i < k.Breit * k.Hoch; i++)
            {
                Teil("Prop_Crate3", k.X + (i % k.Breit) + 0.5f, k.Y + (i / k.Breit) + 0.5f, 0);
            }
        }
        foreach (var b in level.Boeden.Where(b => b.Y < -4))
        {
            // Gang unter dem Deck: eigene Rueckwand bis hinauf zum Hauptdeck
            var n = Math.Max(1, (int)MathF.Round((b.Bis - b.Von) / 4));
            var breite = (b.Bis - b.Von) / n;
            for (var i = 0; i < n; i++)
            {
                var x = b.Von + ((i + 0.5f) * breite);
                for (var y = 0; y < 3; y++)
                {
                    // schlichte Platten statt der Fensterwand: hier sind beide Decks zugleich im Bild, das kostet sonst zu viele Dreiecke
                    Teil("ShortWall_DarkMetal2_Straight", x, b.Y + (y * 5f / 3), -4, 90, breite: breite / 4, hoehe: 5f / 6, ton: Colors.White);
                }
                Teil("Platform_DarkPlates", x, b.Y - 0.03f, -4, breite: breite / 4);
            }
        }
        Sperren = new Node3D?[level.Sperren.Count];
        for (var i = 0; i < level.Sperren.Count; i++)
        {
            Sperren[i] = Sperre(level.Sperren[i]);
        }
        Dinge = new Node3D?[level.Dinge.Count];
        foreach (var d in level.Dinge.Where(d => d.Art == "schalter"))
        {
            // Hauptschalter: eigener Schrank mit Leuchtkanten, daran der Schalter
            Quader(new(d.X - 0.8f, d.Y, -1.7f), new(d.X + 0.8f, d.Y + 2.7f, -1.1f), new("46557a"));
            Leiste(new(d.X - 0.8f, d.Y + 2.5f, -1.12f), new(d.X + 0.8f, d.Y + 2.6f, -1.05f));
            Leiste(new(d.X - 0.8f, d.Y + 0.15f, -1.12f), new(d.X + 0.8f, d.Y + 0.25f, -1.05f));
        }
        for (var i = 0; i < level.Dinge.Count; i++)
        {
            Dinge[i] = Ding(level.Dinge[i]);
        }
        foreach (var l in level.Luefter)
        {
            var f = Einzeln("station/Prop_Fan_Small", l.X, l.Y, 0, 0, 1.7f);
            Spielen(f, "Fan_Idle");
            Luefter.Add(f);
        }
        _material = Shader("station");
        _material.SetShaderParameter("farbe", Stapel(m => m.AlbedoTexture));
        _material.SetShaderParameter("normale", Stapel(m => m.NormalTexture));
        _material.SetShaderParameter("orm", Stapel(m => m.RoughnessTexture));
        foreach (var (stueck, sammler) in _stuecke)
        {
            AddChild(new MeshInstance3D { Name = $"S{stueck}", Mesh = sammler.Fertig(), MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    /// <summary>Bis hierhin (x) brennt Licht.</summary>
    public float Strom
    {
        get;
        set
        {
            field = value;
            _material.SetShaderParameter("strom_x", value);
        }
    }

    public void Mitwandern(Vector3 kamera)
    {
        GetNode<Node3D>("Weltall").Position = new(kamera.X, kamera.Y, -45);
        _weltall.SetShaderParameter("weg", kamera.X * 0.12f);
    }

    public ShaderMaterial Shader(string name) => new() { Shader = GD.Load<Shader>($"{_grafik}/{name}.gdshader") };

    /// <summary>Ein beweglicher Gegenstand (eigener Knoten).</summary>
    public Node3D Einzeln(string datei, float x, float y, float z, float grad, float skala = 1)
    {
        var n = GD.Load<PackedScene>($"{_grafik}/{datei}.gltf").Instantiate<Node3D>();
        n.Position = new(x, y, z);
        n.RotationDegrees = new(0, grad, 0);
        n.Scale = Vector3.One * skala;
        AddChild(n);
        return n;
    }

    /// <summary>Spielt eine Bewegung des Modells, wenn es sie hat.</summary>
    public static AnimationPlayer? Spielen(Node3D modell, string name, bool schleife = true)
    {
        var a = modell.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().FirstOrDefault();
        if (a is null || !a.HasAnimation(name))
        {
            return null;
        }
        a.GetAnimation(name).LoopMode = schleife ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        a.Play(name, 0.15);
        return a;
    }

    private MeshInstance3D? Sperre(Sperre s)
    {
        var (b, h, mitte) = (s.Bis - s.Von, s.Oben - s.Unten, (s.Von + s.Bis) / 2);
        if (s.Art != "balken")
        {
            var netz = s.Art == "tor" ? Formen.Tor(b, h) : Formen.Morsch(b, h, s.Art == "boden" ? 3.8f : 1.7f);
            var teil = new MeshInstance3D { Name = "Sperre", Mesh = netz, MaterialOverride = Shader("form"), Position = new(mitte, s.Unten, 0) };
            AddChild(teil);
            return teil;
        }
        // Decken und Zwischenboeden so tief wie das Deck, stehende Waende schmaler: darunter soll man die Figur ganz sehen
        var tief = b > h ? 2 : 0.9f;
        var (spalten, zeilen) = (Math.Max(1, (int)MathF.Round(b / 4)), Math.Max(1, (int)MathF.Round(h / 2)));
        for (var i = 0; i < spalten * zeilen; i++)
        {
            Teil("ShortWall_DarkMetal2_Straight", s.Von + (((i % spalten) + 0.5f) * b / spalten), s.Unten + (i / spalten * h / zeilen), tief + 2, 90, breite: b / spalten / 4, hoehe: h / zeilen / 2);
        }
        for (var i = 0; b > h && i < spalten; i++)
        {
            Teil("Platform_Squares", s.Von + ((i + 0.5f) * b / spalten), s.Oben, 0, breite: b / spalten / 4);
        }
        Quader(new(s.Von, s.Unten, -tief), new(s.Von + 0.02f, s.Oben - 0.01f, tief), new("232c42"));
        Quader(new(s.Bis - 0.02f, s.Unten, -tief), new(s.Bis, s.Oben - 0.01f, tief), new("232c42"));
        Quader(new(s.Von, s.Unten, -tief), new(s.Bis, s.Unten + 0.02f, tief), new("232c42"));
        Leiste(new(s.Von, s.Unten + 0.02f, tief - 0.02f), new(s.Bis, s.Unten + 0.14f, tief + 0.06f));
        return null;
    }

    private Node3D? Ding(Ding d)
    {
        switch (d.Art)
        {
            case "pult":
                return Einzeln("station/Prop_Computer", d.X, d.Y, -0.7f, 20, 1.05f);
            case "schalter":
                return Einzeln("station/Prop_AccessPoint", d.X, d.Y, -1.05f, 0, 1.5f);
            case "ping" or "truhe":
                return Einzeln("station/Prop_Chest", d.X, d.Y, -0.5f, 0, d.Art == "ping" ? 1 : 1.15f);
            case "karte":
                return Einzeln("roboter/Prop_KeyCard", d.X, d.Y + 0.6f, 0, 0, 3);
            case "waffe":
                return Einzeln("roboter/" + _waffen[d.Nr], d.X, d.Y + 0.7f, 0, 180, d.Nr == 0 ? 2.2f : 1.7f);
            default:
                return null;
        }
    }

    // ---------- Zusammenfassen ----------

    /// <param name="grad">Waende des Baukastens stehen laengs der z-Achse bei x = -2; mit 90 liegt ihre Vorderseite bei z - 2.</param>
    private void Teil(string name, float x, float y, float z, float grad = 0, float breite = 1, float hoehe = 1, Color? ton = null)
    {
        if (!_teile.TryGetValue(name, out var netze))
        {
            netze = [];
            var n = GD.Load<PackedScene>($"{_grafik}/station/{name}.gltf").Instantiate<Node3D>();
            Sammeln(n, Transform3D.Identity, netze);
            n.Free();
            _teile[name] = netze;
        }
        var dreh = Basis.FromEuler(new(0, -Mathf.DegToRad(grad), 0));
        var lage = new Transform3D(new Basis(new(breite, 0, 0), new(0, hoehe, 0), new(0, 0, 1)) * dreh, new(x, y, z));
        foreach (var (netz, t, schicht, farbe) in netze)
        {
            Stelle(x).Dazu(netz, lage * t, schicht, farbe * (ton ?? Colors.White));
        }
    }

    private void Sammeln(Node k, Transform3D t, List<(Godot.Collections.Array, Transform3D, int, Color)> netze)
    {
        if (k is Node3D d)
        {
            t *= d.Transform;
        }
        for (var i = 0; k is MeshInstance3D { Mesh: var netz } && i < netz.GetSurfaceCount(); i++)
        {
            // Glas und Aufkleber (ohne Normalentextur) bleiben weg: hinter den Fenstern sieht man das Weltall
            if (netz.SurfaceGetMaterial(i) is StandardMaterial3D { AlbedoTexture: not null, NormalTexture: not null } m)
            {
                var name = m.AlbedoTexture.ResourcePath;
                if (!_schichten.TryGetValue(name, out var schicht))
                {
                    _schichten[name] = schicht = _vorlagen.Count;
                    _vorlagen.Add(m);
                }
                netze.Add((netz.SurfaceGetArrays(i), t, schicht, m.AlbedoColor));
            }
        }
        foreach (var kind in k.GetChildren())
        {
            Sammeln(kind, t, netze);
        }
    }

    /// <summary>Alle Texturen einer Sorte uebereinander (gleiche Groesse und Art, so liegen sie im Paket).</summary>
    private Texture2DArray Stapel(Func<StandardMaterial3D, Texture2D> welche)
    {
        var a = new Texture2DArray();
        var fehler = a.CreateFromImages([.. _vorlagen.Select(m => welche(m).GetImage())]);
        return fehler == Error.Ok ? a : throw new InvalidOperationException("Texturen der Station passen nicht zusammen: " + fehler);
    }

    private Netzsammler Stelle(float x)
    {
        var nr = (int)MathF.Floor(x / Stueck);
        return _stuecke.TryGetValue(nr, out var s) ? s : _stuecke[nr] = new();
    }

    private void Leiste(Vector3 a, Vector3 b) => Kasten(-2, Colors.White, a, b);

    private void Quader(Vector3 a, Vector3 b, Color farbe) => Kasten(-1, farbe, a, b);

    /// <summary>Lange Kaesten werden an den Stueckgrenzen geteilt.</summary>
    private void Kasten(int schicht, Color farbe, Vector3 a, Vector3 b)
    {
        for (var x = a.X; x < b.X - 0.001f;)
        {
            var ende = Math.Min(b.X, (MathF.Floor((x + 0.001f) / Stueck) + 1) * Stueck);
            var netz = new BoxMesh { Size = new(ende - x, b.Y - a.Y, b.Z - a.Z) };
            Stelle(x + 0.001f).Dazu(netz.GetMeshArrays(), new(Basis.Identity, new((x + ende) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2)), schicht, farbe);
            x = ende;
        }
    }
}
