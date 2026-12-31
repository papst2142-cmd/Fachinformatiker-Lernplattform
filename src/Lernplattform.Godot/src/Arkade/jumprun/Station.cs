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
    public IReadOnlyList<Node3D> Pressen { get; } = [];
    public IReadOnlyList<Node3D> Bahnen { get; } = [];

    /// <summary>Foerderbaender; ihr Muster laeuft mit der Spielzeit und steht in der Pause.</summary>
    public List<ShaderMaterial> Laufend { get; } = [];
    private readonly IReadOnlyList<string> _waffen = [];

    /// <summary>Wo die Dinge „blume“ stehen; sie bringen ihren Kuebel selbst mit.</summary>
    private readonly IReadOnlyList<float> _blumen = [];

    public Station()
    {
    }

    public Station(Level level, IReadOnlyList<string> waffen, string grafik)
    {
        _waffen = waffen;
        _blumen = [.. level.Dinge.Where(d => d.Art == "blume").Select(d => d.X)];
        _grafik = grafik;
        _weltall = Shader("weltall");
        _weltall.SetShaderParameter("bild", Vorrat.Laden<Texture2D>($"{grafik}/weltall.webp"));
        AddChild(new MeshInstance3D { Name = "Weltall", Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = new(160, 80), Material = _weltall }), Position = new(0, 0, -45), Visible = !level.Orte.Any(o => Gedanken(o.Art)) });

        _orte = level.Orte.Count > 0 ? level.Orte : [new("halle", level.Boeden.Min(b => b.Von), level.Boeden.Max(b => b.Bis))];
        (_boeden, _bewuchs) = (level.Boeden, level.Bewuchs);
        for (var i = 0; i < _orte.Count; i++)
        {
            Einrichten(_orte[i], i);
            if (i > 0)
            {
                Durchgang(_orte[i - 1], _orte[i]);
            }
        }
        foreach (var b in level.Boeden)
        {
            // die aeussersten Boeden gehen wie ihre Orte ueber den Rand des Bildes hinaus weiter
            Deck(b with { Von = b.Von <= _orte[0].Von ? b.Von - Ueberstand : b.Von, Bis = b.Bis >= _orte[^1].Bis ? b.Bis + Ueberstand : b.Bis }, level.Luefter);
            if (_bewuchs)
            {
                Bewachsen(b, level.Luefter);
            }
        }
        foreach (var p in level.Platten)
        {
            var h = p.Breite / 2;
            if (Unter(p.X).Art == "nebel")
            {
                // im Nebelhaus tragen Pilze: flacher Hut genau in der Hoehe, auf der man steht, damit er nicht taeuscht
                var hier = level.Boeden.Where(b => p.X > b.Von && p.X < b.Bis).Select(b => b.Y).DefaultIfEmpty(p.Y - 8).Max();
                Roehre(new(p.X, (hier + p.Y - 0.5f) / 2, -0.75f), 0.36f, p.Y - 0.5f - hier, false, new("d9cdb4"));
                Form(new CylinderMesh { TopRadius = h * 0.96f, BottomRadius = h * 0.25f, Height = 0.5f, RadialSegments = 18, Rings = 1, CapBottom = false, CapTop = false }, new(Basis.FromScale(new(1, 1, 0.8f)), new(p.X, p.Y - 0.5f, 0)), new("b9a98c"));
                Form(new CylinderMesh { TopRadius = h * 0.96f, BottomRadius = h * 1.02f, Height = 0.26f, RadialSegments = 18, Rings = 1, CapBottom = false }, new(Basis.FromScale(new(1, 1, 0.8f)), new(p.X, p.Y - 0.13f, 0)), Pilzrot);
                for (var i = -2; i <= 2; i++)
                {
                    Form(new SphereMesh { Radius = 0.1f, Height = 0.2f, RadialSegments = 7, Rings = 3 }, new(Basis.FromScale(new(1.3f, 0.8f, 0.5f)), new(p.X + (i * h * 0.36f), p.Y - 0.14f, h * 0.8f * MathF.Sqrt(1 - (0.13f * i * i)))), new("9ff0d0"), Glimmen);
                }
                continue;
            }
            if (p.Art is "solar" or "dach")
            {
                Vordach(p, level);
                continue;
            }
            var kern = Unter(p.X).Art == "kern";
            var hinten = kern ? KernHinten : -1.3f;
            Quader(new(p.X - h, p.Y - 0.28f, hinten), new(p.X + h, p.Y, 1.3f), new("55658c"));
            Quader(new(p.X - h + 0.2f, p.Y - 0.5f, hinten + 0.2f), new(p.X + h - 0.2f, p.Y - 0.28f, 0.9f), new("2a3450"));
            Leiste(new(p.X - h, p.Y - 0.13f, 1.28f), new(p.X + h, p.Y - 0.02f, 1.35f));
            if (_bewuchs)
            {
                Ranke(p.X - (h * 0.7f), p.Y - 0.2f, 1.36f, 0.7f + (0.7f * Wuerfel(p.X)));
                Ranke(p.X + (h * 0.5f), p.Y - 0.2f, 1.36f, 0.5f + (0.6f * Wuerfel(p.X, 1)));
            }
            if (kern)
            {
                // hinter ihr bewegt sich NULL: sie steht vorn auf einer Saeule statt an Traegern nach hinten
                var fuss = level.Boeden.Where(b => p.X > b.Von && p.X < b.Bis).Max(b => b.Y);
                Roehre(new(p.X, (fuss + p.Y - 0.5f) / 2, SaeuleTief), SaeuleDick, p.Y - 0.5f - fuss, false, new("2a3450"));
                Quader(new(p.X - 0.24f, fuss, SaeuleTief - SaeuleDick), new(p.X + 0.24f, fuss + 0.24f, SaeuleTief + SaeuleDick), new("55658c"));
                continue;
            }
            if (level.Gegner.Any(g => g.Art == "haftlaeufer" && Math.Abs(g.Y - p.Y) < 0.01f && g.Von >= p.X - h - 0.1f && g.Bis <= p.X + h + 0.1f))
            {
                // Magnetschiene, an der die Haftlaeufer kopfueber gehen: ihre Unterkante ist die der Regeln
                Quader(new(p.X - h + 0.1f, p.Y - Umriss.PlatteUnten, -0.7f), new(p.X + h - 0.1f, p.Y - 0.5f, 0.75f), Gelb.Darkened(0.15f));
            }
            // Traeger nach hinten: eine Platte haengt nicht in der Luft
            foreach (var s in new[] { -1, 1 })
            {
                Quader(new(p.X + (s * h * 0.6f) - 0.12f, p.Y - 0.5f, -5), new(p.X + (s * h * 0.6f) + 0.12f, p.Y - 0.25f, -1.3f), new("2a3450"));
            }
        }
        foreach (var k in level.Kisten)
        {
            Unter(k.X);
            if (OrtBei(k.X).Art == "leitwarte")
            {
                Deckung(k);
            }
            if (OrtBei(k.X).Art == "rechenkern")
            {
                Schrank(k);
                continue;
            }
            for (var i = 0; i < k.Breit * k.Hoch; i++)
            {
                Teil("Prop_Crate3", k.X + (i % k.Breit) + 0.5f, k.Y + (i / k.Breit) + 0.5f, 0);
            }
        }
        foreach (var b in level.Baender)
        {
            // Wangen und Rollen; das laufende Band selbst ist ein eigener Knoten
            Unter(b.Von);
            Quader(new(b.Von, b.Y - 0.5f, 1.95f), new(b.Bis, b.Y + 0.05f, 2.15f), new("3a3f4a"));
            var netz = new BoxMesh { Size = new(b.Bis - b.Von, 0.06f, 3.6f) };
            var farbe = Shader("band");
            farbe.SetShaderParameter("tempo", b.Tempo);
            Laufend.Add(farbe);
            AddChild(new MeshInstance3D { Name = "Band", Mesh = netz, MaterialOverride = farbe, Position = new((b.Von + b.Bis) / 2, b.Y - 0.005f, 0) });
        }
        foreach (var d in level.Daempfe)
        {
            Ventil(d);
        }
        foreach (var s in level.Stoerungen)
        {
            Sender(s.Von);
            Sender(s.Bis);
        }
        Pressen = [.. level.Pressen.Select(p =>
        {
            Unter(p.Von);
            var (l, r) = (p.Von, p.Bis);
            foreach (var x in new[] { l - 0.35f, r + 0.1f })
            {
                Quader(new(x, p.Y, -2.3f), new(x + 0.25f, p.Y + p.Hoch + 3, -1.9f), new("4a4f5c"));
            }
            Quader(new(l - 0.5f, p.Y + p.Hoch + 2.6f, -2.4f), new(r + 0.5f, p.Y + p.Hoch + 3.6f, 1.4f), new("4a4f5c"));
            var n = new MeshInstance3D { Name = "Presse", Mesh = Formen.Presse(r - l, 3.4f), MaterialOverride = Shader("form") };
            AddChild(n);
            return (Node3D)n;
        })];
        Bahnen = [.. level.Bahnen.Select(b =>
        {
            if (b.Dy > 0 && OrtBei(b.X).Art == "aufzugschacht")
            {
                Fuehrung(b);
            }
            var n = new MeshInstance3D { Name = "Bahn", Mesh = b.Art == "container" ? Formen.Container(b.Breite) : b.Art == "rohr" ? Formen.Rohr(b.Breite) : b.Art == "wagen" ? Formen.Wagen(b.Breite) : b.Art == "paket" ? Formen.Paket(b.Breite, b.Zerfaellt > 0 ? Paketrot : b.Y > OrtBei(b.X).Boden + 3 ? Magenta : Cyan) : Formen.Platte(b.Breite), MaterialOverride = Shader("form") };
            AddChild(n);
            return (Node3D)n;
        })];
        Sperren = new Node3D?[level.Sperren.Count];
        for (var i = 0; i < level.Sperren.Count; i++)
        {
            Sperren[i] = Sperre(level.Sperren[i]);
        }
        Bodenplatten(level);
        Dinge = new Node3D?[level.Dinge.Count];
        foreach (var d in level.Dinge.Where(d => d.Art == "schalter"))
        {
            Unter(d.X);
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
            if (l.Art == "funk")
            {
                Funksender(l);
                continue;
            }
            var f = Einzeln("station/Prop_Fan_Small", l.X, l.Y, 0, 0, 1.7f);
            Spielen(f, "Fan_Idle");
            Luefter.Add(f);
        }
        Vordergrund(level);
        _material = Shader("station");
        _material.SetShaderParameter("zufall", Rauschen());
        Lichtkegel();
        KartenAufstellen();
        // in der dritten Welt ist es ohne Strom noch dunkler; im Kernraum muss man den Kampf sehen
        Lichtwert("dunkel", level.Gegner.Any(g => g.Art == "null") ? 0.2f : level.Stimmung == "reaktor" ? 0.075f : 0.1f);
        _material.SetShaderParameter("farbe", Stapel(m => m.AlbedoTexture));
        _material.SetShaderParameter("normale", Stapel(m => m.NormalTexture));
        _material.SetShaderParameter("orm", Stapel(m => m.RoughnessTexture));
        foreach (var (stueck, sammler) in _stuecke)
        {
            AddChild(new MeshInstance3D { Name = $"S{stueck}", Mesh = sammler.Fertig(), MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    /// <summary>Bis hierhin (x) brennt Licht.</summary>
    /// <summary>So weit nach hinten reichen Plattformen im Kernraum (sonst 1,3 m), und dort steht ihre Saeule: dahinter ist Platz fuer NULL.</summary>
    public const float KernHinten = -0.55f, SaeuleTief = -0.43f, SaeuleDick = 0.12f;

    public float Strom
    {
        get;
        set
        {
            field = value;
            Lichtwert("strom_x", value);
            _kegel?.SetShaderParameter("strom_x", value);
        }
    }

    /// <summary>Hier (x) steht gerade die Lichtwelle nach dem Hauptschalter.</summary>
    public float Welle { set => Lichtwert("welle_x", value); }

    /// <summary>Werte aus <c>licht.gdshaderinc</c>: gelten fuer die Station und ihre Pflanzen gleich.</summary>
    private void Lichtwert(string name, float wert)
    {
        _material.SetShaderParameter(name, wert);
        _laub?.SetShaderParameter(name, wert);
    }

    public void Mitwandern(Vector3 kamera)
    {
        GetNode<Node3D>("Weltall").Position = new(kamera.X, kamera.Y, -45);
        _weltall.SetShaderParameter("weg", kamera.X * 0.12f);
    }

    public ShaderMaterial Shader(string name) => ArkadeFesthalten.Halten(new ShaderMaterial { Shader = Vorrat.Laden<Shader>($"{_grafik}/{name}.gdshader") });

    /// <summary>Ein beweglicher Gegenstand (eigener Knoten).</summary>
    public Node3D Einzeln(string datei, float x, float y, float z, float grad, float skala = 1)
    {
        var n = Vorrat.Laden<PackedScene>($"{_grafik}/{datei}.gltf").Instantiate<Node3D>();
        Buendel.Machen(n, Vorrat.Laden<Shader>($"{_grafik}/buendel.gdshader"));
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
        if (s.Art == "decke")
        {
            Kopfdecke(s);
            return null;
        }
        if (s.Art == "feuer")
        {
            return Feuertor(s);
        }
        if (s.Art != "balken")
        {
            var netz = s.Art is "tor" or "schott" ? Formen.Tor(b, h, s.Art == "tor") : s.Art == "schleuse" ? Formen.Schleusentor(b, h) : Formen.Morsch(b, h, s.Art == "boden" ? 3.8f : 1.7f);
            var teil = new MeshInstance3D { Name = "Sperre", Mesh = netz, MaterialOverride = Shader("form"), Position = new(mitte, s.Unten, 0) };
            AddChild(teil);
            return teil;
        }
        // Decken und Zwischenboeden so tief wie das Deck, stehende Waende schmaler: darunter soll man die Figur ganz sehen
        Unter(mitte);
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
        if (_boeden.Any(b => s.Von > b.Von && s.Von < b.Bis && s.Unten - b.Y is > 0.5f and < Lauf.Groesse))
        {
            Rutschzeichen(s, tief + 0.08f);
        }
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
            case "blume":
                // die Bluete im Blumenkuebel, vor dem Farn
                Unter(d.X);
                Roehre(new(d.X, d.Y + 0.35f, -1.7f), 0.36f, 0.7f, true, Rost);
                Farn(d.X, d.Y + 0.6f, -1.75f, 1);
                Blume(d.X + 0.1f, d.Y + 0.6f, -1.45f, 1.7f, Rosa);
                return null;
            // Tablets zeichnet Neustart als je eine Gruppe (Plan JR-16)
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
            var n = Vorrat.Laden<PackedScene>($"{_grafik}/station/{name}.gltf").Instantiate<Node3D>();
            Sammeln(n, Transform3D.Identity, netze);
            n.Free();
            _teile[name] = netze;
        }
        var dreh = Basis.FromEuler(new(0, -Mathf.DegToRad(grad), 0));
        var lage = new Transform3D(new Basis(new(breite, 0, 0), new(0, hoehe, 0), new(0, 0, 1)) * dreh, new(x, y, z));
        foreach (var (netz, t, schicht, farbe) in netze)
        {
            Stelle(x).Dazu(netz, lage * t, schicht, (farbe * (ton ?? _ton)) with { A = _klar }, _lampe, _grund);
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
        // Bilderliste bis nach dem Aufruf festhalten: Godots Anbindung tut es nicht (siehe NetzFelder)
        Godot.Collections.Array<Image> bilder = [.. _vorlagen.Select(m => welche(m).GetImage())];
        var fehler = a.CreateFromImages(bilder);
        GC.KeepAlive(bilder);
        return fehler == Error.Ok ? ArkadeFesthalten.Halten(a) : throw new InvalidOperationException("Texturen der Station passen nicht zusammen: " + fehler);
    }

    private Netzsammler Stelle(float x)
    {
        var nr = (int)MathF.Floor(x / Stueck);
        var s = _stuecke.TryGetValue(nr, out var da) ? da : _stuecke[nr] = new();
        s.Vorn = _vorn;
        return s;
    }

    private void Leiste(Vector3 a, Vector3 b) => Kasten(-2, Colors.White, a, b);

    private void Quader(Vector3 a, Vector3 b, Color farbe) => Kasten(-1, farbe, a, b);

    /// <summary>Lange Kaesten werden an den Stueckgrenzen geteilt.</summary>
    private void Kasten(int schicht, Color farbe, Vector3 a, Vector3 b)
    {
        for (var x = a.X; x < b.X - 0.001f;)
        {
            var ende = Math.Min(b.X, (MathF.Floor((x + 0.001f) / Stueck) + 1) * Stueck);
            var groesse = new Vector3(ende - x, b.Y - a.Y, b.Z - a.Z);
            // an der Stueckgrenze geht der Kasten weiter: dort keine Kante
            Stelle(x + 0.001f).Dazu(schicht == -1 && Dick(groesse) ? Fase(groesse, x > a.X + 0.001f, ende < b.X - 0.001f) : new BoxMesh { Size = groesse }.GetMeshArrays(), new(Basis.Identity, new((x + ende) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2)), schicht, farbe with { A = _klar }, _lampe, _grund);
            x = ende;
        }
    }
}
