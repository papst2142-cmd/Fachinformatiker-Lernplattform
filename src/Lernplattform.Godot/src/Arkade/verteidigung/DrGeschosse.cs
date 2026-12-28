using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Geschosse, Einschlaege, Giftwolken, Kristallwand und Lebensbalken. Zusammen zwei Zeichenaufrufe: ein MultiMesh fuer alles Feste
/// (Splitter, Pfeile, Kugeln, Bruchstuecke) und eines fuer alles Weiche. Godots Partikelknoten braeuchten je Art und Turm einen eigenen Aufruf.
/// Alles laeuft in Spielzeit: in der Pause steht es, bei Tempo x2 ist es doppelt so schnell.
/// </summary>
public sealed partial class DrGeschosse : Node3D
{
    private const int FestHoechstens = 180;
    private const int WeichHoechstens = 900;
    private const int WeichFuerEffekte = 520;   // der Rest bleibt fuer Giftwolken und Lebensbalken: sie sagen etwas ueber das Spiel aus
    private const int FestZahlen = 20;          // 12 Lage, 4 Farbe, 4 Angaben
    private const float Koerperhoehe = 0.75f;   // dort trifft ein Schuss ein Wesen
    private const float FunkenJeSekunde = 70;

    private enum Fest
    {
        Splitter,
        Pfeil,
        Kugel,
        Wandkristall,
    }

    private enum Weich
    {
        Funke,
        Rauch,
        Flamme,
        Gift,
        Balken,
    }

    private struct Teilchen
    {
        public Weich Art;
        public Vector3 Ort;
        public Vector3 Tempo;
        public float Fall;
        public float Bremse;
        public float Alter;
        public float Dauer;
        public float Von;
        public float Bis;
        public float Dreh;
        public float Zug;
        public float Los;
        public Color Farbe;
    }

    private struct Stueck
    {
        public Fest Art;
        public Vector3 Ort;
        public Vector3 Tempo;
        public Vector3 Achse;
        public float Dreh;
        public float Alter;
        public float Dauer;
        public float Groesse;
        public Color Farbe;
        public float Leuchten;
    }

    private static readonly Color Kristall = new(0.66f, 0.38f, 1.0f);
    private static readonly Color Gift = new(0.42f, 0.95f, 0.22f);
    private static readonly Color Nebel = new(0.62f, 0.78f, 0.24f);        // der Giftnebel der Spielbilder (AEB-8 bis AEB-24)
    private static readonly Color NebelDunkel = new(0.26f, 0.42f, 0.12f);
    private static readonly Color Gold = new(1.0f, 0.78f, 0.3f);
    private static readonly Color Dunkel = new(0.42f, 0.16f, 0.75f);

    private readonly DrSim _sim;
    private readonly DrFeld _feld;
    private readonly bool _sparsam;
    private readonly MultiMesh _fest;
    private readonly MultiMesh _weich;
    private readonly float[] _festPuffer = new float[FestHoechstens * FestZahlen];
    private readonly float[] _weichPuffer = new float[WeichHoechstens * FestZahlen];
    private readonly List<Teilchen> _teilchen = [];
    private readonly List<Stueck> _stuecke = [];
    private readonly List<(float Tiefe, Teilchen T, float Naeher, float Hoch)> _bild = [];
    private readonly Dictionary<DrGeschoss, (Vector3 Von, float Spur)> _flug = [];
    private readonly List<DrEreignis> _vorfaelle = [];
    private readonly Random _zufall = new(32);   // nur fuers Bild, der Regelkern kennt keinen Zufall
    private int _festZahl;
    private float _zeit;

    public DrGeschosse(DrSim sim, DrFeld feld, ArkadeGrafik grafik)
    {
        (_sim, _feld, _sparsam) = (sim, feld, grafik == ArkadeGrafik.Niedrig);
        _fest = Neu(FestNetz(), FestHoechstens);
        _weich = Neu(new QuadMesh(), WeichHoechstens);
        var material = DrBild.Shader("weich");
        using var rausch = new FastNoiseLite { Seed = 5, Frequency = 0.045f, FractalOctaves = 3 };
        var bild = rausch.GetSeamlessImage(128, 128);
        bild.GenerateMipmaps();
        material.SetShaderParameter("rausch", ImageTexture.CreateFromImage(bild));
        material.RenderPriority = 2;
        AddChild(Knoten(_fest, DrBild.Shader("fest"), sim));
        AddChild(Knoten(_weich, material, sim));
    }

    /// <summary>So viele Teile zeigt das letzte Bild (Proben).</summary>
    public (int Fest, int Weich) Anzahl => (_festZahl, _weich.VisibleInstanceCount);

    private static MultiMesh Neu(Mesh netz, int platz) => new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseColors = true,
        UseCustomData = true,
        Mesh = netz,
        InstanceCount = platz,
        VisibleInstanceCount = 0,
    };

    // feste Umgrenzung: Godot rechnete sie sonst in jedem Bild aus der Lage der Teile, die hier zum Teil andere Angaben traegt
    private static MultiMeshInstance3D Knoten(MultiMesh m, Material material, DrSim sim) => new()
    {
        Multimesh = m,
        MaterialOverride = material,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        CustomAabb = new Aabb(new Vector3(sim.Karte.Bereich.Position.X, -5, sim.Karte.Bereich.Position.Y), new Vector3(sim.Karte.Bereich.Size.X, 30, sim.Karte.Bereich.Size.Y)),
    };

    // ---------------- Netz der festen Formen, alle entlang +Y
    private static ArrayMesh FestNetz()
    {
        var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        Fest form = default;
        void Dreieck(Vector3 a, Vector3 b, Vector3 c, Color f, bool rund = false)
        {
            var n = (b - a).Cross(c - a).Normalized();
            if (n.Dot((a + b + c) / 3) < 0)
            {
                n = -n;
            }
            foreach (var p in new[] { a, b, c })
            {
                s.SetNormal(rund ? p.Normalized() : n);
                s.SetColor(f);
                s.SetUV(new Vector2((int)form, 0));
                s.AddVertex(p);
            }
        }
        // Koerper aus Ringen (Hoehe, Radius); Radius 0 = Spitze
        void Dreh(int seiten, Color f, bool rund, params (float Y, float R)[] ringe)
        {
            for (var r = 0; r + 1 < ringe.Length; r++)
            {
                for (var i = 0; i < seiten; i++)
                {
                    Vector3 P(int k, (float Y, float R) g) => new(Mathf.Cos(Mathf.Tau * k / seiten) * g.R, g.Y, Mathf.Sin(Mathf.Tau * k / seiten) * g.R);
                    var (a, b, c, d) = (P(i, ringe[r]), P(i + 1, ringe[r]), P(i, ringe[r + 1]), P(i + 1, ringe[r + 1]));
                    if (ringe[r].R > 0)
                    {
                        Dreieck(a, b, c, f, rund);
                    }
                    if (ringe[r + 1].R > 0)
                    {
                        Dreieck(b, d, c, f, rund);
                    }
                }
            }
        }
        form = Fest.Splitter;
        Dreh(4, Colors.White, false, (-0.32f, 0), (0.06f, 0.1f), (0.34f, 0));
        form = Fest.Pfeil;
        var holz = new Color(0.6f, 0.45f, 0.28f).SrgbToLinear();
        Dreh(3, holz, false, (-0.55f, 0.03f), (0.4f, 0.03f));
        Dreh(3, new Color(0.62f, 0.64f, 0.7f).SrgbToLinear(), false, (0.36f, 0.075f), (0.6f, 0));
        var feder = new Color(0.9f, 0.25f, 0.2f).SrgbToLinear();
        foreach (var quer in new[] { Vector3.Right, Vector3.Back })
        {
            Dreieck(new Vector3(0, -0.3f, 0), new Vector3(0, -0.6f, 0) + (quer * 0.13f), new Vector3(0, -0.6f, 0) - (quer * 0.13f), feder);
        }
        form = Fest.Kugel;
        Dreh(6, Colors.White, true, (-0.5f, 0), (-0.26f, 0.43f), (0.26f, 0.43f), (0.5f, 0));
        form = Fest.Wandkristall;
        Dreh(5, Colors.White, false, (-0.2f, 0.2f), (0.68f, 0.26f), (1, 0));
        return s.Commit();
    }

    // ---------------- Vorfaelle
    /// <summary>Merkt vor, was geschah; gezeigt wird es im naechsten Bild, wenn auch die Tuerme den neuen Stand haben.</summary>
    public void Vorfall(DrEreignis e) => _vorfaelle.Add(e);

    private void VorfallZeigen(DrEreignis e)
    {
        var boden = _sim.Karte.Stand(e.Ort, 0.1f);
        var mitte = boden + (Vector3.Up * Koerperhoehe);
        switch (e.Was)
        {
            case DrVorfall.TurmSchiesst when e.Art == "kanone":
                var rohr = _feld.Muendung(e.Nr);
                var raus = _sim.Tuerme[e.Nr] is { } t ? new Vector3(t.Blick.X, 0.15f, t.Blick.Y) : Vector3.Up;
                Stoss(Weich.Flamme, rohr, raus * 2, 0.5f, Colors.White, 4, 0.22f, 0.9f, 0.5f, 0, 1);
                Stoss(Weich.Rauch, rohr, raus * 2.4f, 0.8f, new Color(0.72f, 0.72f, 0.7f, 0.6f), 7, 1.1f, 0.5f, 1.5f, -0.4f, 2.5f);
                break;
            case DrVorfall.TurmSchiesst when e.Art == "gift":
                Stoss(Weich.Gift, _feld.Muendung(e.Nr), Vector3.Up, 0.5f, new Color(Gift, 0.6f), 4, 0.8f, 0.4f, 1.0f, -0.3f, 2);
                break;
            case DrVorfall.TurmSchiesst when e.Art == "kristall":
                Stoss(Weich.Funke, _feld.Muendung(e.Nr), Vector3.Zero, 1.6f, Kristall, 6, 0.35f, 0.4f, 0.1f, 0, 1);
                break;
            case DrVorfall.Einschlag:
                Einschlag(e, boden, mitte);
                break;
            case DrVorfall.Besiegt:
                // die Dunkelheit weicht: violetter Rauch steigt auf
                Stoss(Weich.Rauch, mitte, Vector3.Up * 1.2f, 1.0f, new Color(Dunkel, 0.75f), 8, 1.2f, 0.7f, 1.7f, -0.8f, 1.8f, 0.3f);
                Stoss(Weich.Funke, mitte, Vector3.Up * 1.5f, 2.2f, new Color(0.8f, 0.55f, 1), 10, 0.9f, 0.22f, 0.05f, -1, 1.5f, 0.3f);
                break;
            case DrVorfall.AmObelisken:
                Stoss(Weich.Funke, mitte, Vector3.Up * 2, 4, new Color(1, 0.25f, 0.2f), 26, 0.8f, 0.35f, 0.05f, 3, 1);
                Stoss(Weich.Rauch, mitte, Vector3.Up, 1.6f, new Color(0.5f, 0.1f, 0.12f, 0.7f), 8, 1, 0.8f, 2, -0.5f, 2);
                break;
            case DrVorfall.Enthuellt:
                Kranz(boden, 0.9f, Gold, 14);
                break;
            case DrVorfall.Gebaut or DrVorfall.Aufgeruestet:
                Kranz(boden, 1.9f, Gold, 26);
                Stoss(Weich.Rauch, boden, Vector3.Up * 0.4f, 1.8f, new Color(0.62f, 0.52f, 0.38f, 0.6f), 12, 0.9f, 0.7f, 1.6f, -0.2f, 3, 1.2f);
                break;
            case DrVorfall.Verkauft:
                Stoss(Weich.Rauch, boden + Vector3.Up, Vector3.Up * 0.4f, 1.8f, new Color(0.62f, 0.52f, 0.38f, 0.7f), 16, 1, 0.8f, 1.8f, -0.2f, 3, 0.9f);
                break;
            case DrVorfall.Faehigkeit when _sim.Drache.Faehigkeit.Art == "wand":
                Kranz(boden, _sim.Drache.Faehigkeit.Radius, Kristall, 34);
                Stoss(Weich.Rauch, boden, Vector3.Up * 0.3f, 2.5f, new Color(0.7f, 0.6f, 0.8f, 0.5f), 14, 0.9f, 0.7f, 1.7f, -0.2f, 2.5f, 1.5f);
                break;
            case DrVorfall.Faehigkeit:
                Kranz(boden, _sim.Drache.Faehigkeit.Radius, Gift, 34);
                break;
        }
    }

    private void Einschlag(DrEreignis e, Vector3 boden, Vector3 mitte)
    {
        switch (e.Art)
        {
            case "kugel":
                Stoss(Weich.Flamme, boden + (Vector3.Up * 0.35f), Vector3.Up * 1.4f, 1.8f, Colors.White, 9, 0.38f, 1.5f, 0.7f, -1, 2, 0.5f);
                Stoss(Weich.Rauch, boden + (Vector3.Up * 0.4f), Vector3.Up * 1.2f, 1.7f, new Color(0.2f, 0.18f, 0.16f, 0.7f), 9, 1.2f, 0.8f, 2.0f, -0.5f, 2.2f, 0.4f);
                Stoss(Weich.Funke, boden + (Vector3.Up * 0.4f), Vector3.Up * 3, 4, new Color(1, 0.65f, 0.25f), 14, 0.7f, 0.2f, 0.04f, 7, 0.5f);
                Bruch(boden, new Color(0.3f, 0.23f, 0.16f), 7, 0, 4);
                break;
            case "wolke":
                Stoss(Weich.Funke, mitte, Vector3.Up * 1.5f, 3, Gift, 14, 0.6f, 0.22f, 0.05f, 6, 0.5f);
                break;
            case "pfeil":
                Stoss(Weich.Rauch, mitte, Vector3.Up * 0.3f, 0.9f, new Color(0.66f, 0.56f, 0.42f, 0.55f), 3, 0.5f, 0.3f, 0.8f, 0, 2);
                Bruch(mitte, new Color(0.6f, 0.45f, 0.28f), 2, 0, 2.5f);
                break;
            default:
                var f = Farbe(e.Element);
                Stoss(Weich.Funke, mitte, Vector3.Up, 3, f, 12, 0.5f, 0.3f, 0.05f, 4, 0.8f);
                if (e.Element == "gift")
                {
                    Stoss(Weich.Gift, mitte, Vector3.Up * 0.4f, 1, new Color(Gift, 0.6f), 5, 0.8f, 0.5f, 1.3f, 0, 2);
                }
                else
                {
                    Bruch(mitte, f, e.Art == "atem" ? 6 : 4, 1.2f, 3.5f);
                }
                break;
        }
    }

    private static Color Farbe(string element) => element == "gift" ? Gift : element == "kristall" ? Kristall : new Color(0.9f, 0.85f, 0.7f);

    // ---------------- Teilchen
    private float Zufall(float von, float bis) => von + ((float)_zufall.NextDouble() * (bis - von));

    private Vector3 Kugelrichtung()
    {
        var y = Zufall(-1, 1);
        var w = Zufall(0, Mathf.Tau);
        var r = Mathf.Sqrt(1 - (y * y));
        return new Vector3(Mathf.Cos(w) * r, y, Mathf.Sin(w) * r);
    }

    private void Stoss(Weich art, Vector3 ort, Vector3 tempo, float streuung, Color farbe, int anzahl, float dauer, float von, float bis, float fall, float bremse, float breite = 0.12f)
    {
        for (var i = _sparsam && anzahl > 3 ? anzahl / 2 : anzahl; i > 0 && _teilchen.Count < WeichFuerEffekte; i--)
        {
            _teilchen.Add(new Teilchen
            {
                Art = art,
                Ort = ort + (Kugelrichtung() * new Vector3(breite, breite * 0.4f, breite)),
                Tempo = tempo + (Kugelrichtung() * streuung * Zufall(0.4f, 1)),
                Fall = fall,
                Bremse = bremse,
                Dauer = dauer * Zufall(0.7f, 1.2f),
                Von = von * Zufall(0.8f, 1.2f),
                Bis = bis,
                Dreh = art == Weich.Flamme ? 0 : Zufall(0, Mathf.Tau),
                Zug = art == Weich.Funke ? 0.05f : 0,
                Los = Zufall(0, 1),
                Farbe = farbe,
            });
        }
    }

    private void Kranz(Vector3 mitte, float radius, Color farbe, int anzahl)
    {
        for (var i = 0; i < anzahl; i++)
        {
            var w = Mathf.Tau * i / anzahl;
            Stoss(Weich.Funke, mitte + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * radius), Vector3.Up * 2.4f, 0.6f, farbe, 1, 0.8f, 0.32f, 0.05f, 1.5f, 1);
        }
    }

    private void Bruch(Vector3 ort, Color farbe, int anzahl, float leuchten, float tempo)
    {
        for (var i = 0; i < anzahl; i++)
        {
            var r = Kugelrichtung();
            _stuecke.Add(new Stueck
            {
                Art = Fest.Splitter,
                Ort = ort,
                Tempo = new Vector3(r.X, Math.Abs(r.Y) + 0.5f, r.Z) * tempo * Zufall(0.6f, 1.1f),
                Achse = Kugelrichtung(),
                Dreh = Zufall(-12, 12),
                Dauer = Zufall(0.5f, 0.9f),
                Groesse = Zufall(0.4f, 0.8f),
                Farbe = farbe,
                Leuchten = leuchten,
            });
        }
    }

    // ---------------- Bild
    /// <summary><paramref name="blick"/> = Blickrichtung der Kamera: nach ihr wird alles Weiche von hinten nach vorn geordnet.</summary>
    public void Zeigen(float anteil, float dauer, Vector3 blick)
    {
        _zeit += dauer;
        _festZahl = 0;
        _bild.Clear();
        _vorfaelle.ForEach(VorfallZeigen);
        _vorfaelle.Clear();
        foreach (var g in _sim.Geschosse)
        {
            Fliegen(g, anteil, dauer);
        }
        foreach (var weg in _flug.Keys.Except(_sim.Geschosse).ToArray())
        {
            _flug.Remove(weg);
        }
        foreach (var w in _sim.Waende)
        {
            Wand(w);
        }
        StueckeBewegen(dauer);
        TeilchenBewegen(dauer);
        foreach (var w in _sim.Wolken)
        {
            Wolke(w);
        }
        for (var i = 0; i < _bild.Count; i++)
        {
            _bild[i] = _bild[i] with { Tiefe = _bild[i].T.Ort.Dot(blick) };
        }
        _bild.Sort((a, b) => b.Tiefe.CompareTo(a.Tiefe));
        Balken(anteil);
        var n = Math.Min(_bild.Count, WeichHoechstens);
        // zu viel: die hintersten fallen weg, die Balken am Ende der Liste nie
        for (var i = 0; i < n; i++)
        {
            WeichSetzen(i, _bild[_bild.Count - n + i]);
        }
        Abgeben(_weich, _weichPuffer, n);
        Abgeben(_fest, _festPuffer, _festZahl);
    }

    private static void Abgeben(MultiMesh m, float[] puffer, int anzahl)
    {
        m.VisibleInstanceCount = anzahl;
        if (anzahl > 0)
        {
            m.Buffer = puffer;
        }
    }

    private void Fliegen(DrGeschoss g, float anteil, float dauer)
    {
        if (!_flug.TryGetValue(g, out var f))
        {
            f = (g.Quelle >= 0 ? _feld.Muendung(g.Quelle) : _feld.DracheMaul, 0);
        }
        // Anteil des Fluges zwischen den letzten beiden Schritten
        var ganz = Math.Max(0.01f, g.Von.DistanceTo(g.Ende));
        var t = Mathf.Clamp(g.Von.DistanceTo(g.OrtVor.Lerp(g.Ort, anteil)) / ganz, 0, 1);
        var ende = _sim.Karte.Stand(g.Ende, g.Form is "wolke" or "kugel" ? 0.1f : 0.1f + Koerperhoehe);
        var bogen = g.Form switch { "wolke" => 2.2f, "kugel" => 1.2f, "pfeil" => 0.16f * ganz, _ => 0.03f * ganz };
        Vector3 Bahn(float a) => f.Von.Lerp(ende, a) + (Vector3.Up * Mathf.Sin(a * Mathf.Pi) * bogen);
        Vector3 Richtung(float a) => (Bahn(Math.Min(a + 0.02f, 1)) - Bahn(Math.Max(a - 0.02f, 0))).Normalized();
        var (p, d) = (Bahn(t), Richtung(t));
        // Spur: gleich dicht bei jeder Bildrate
        f.Spur += dauer * FunkenJeSekunde * (_sparsam ? 0.5f : 1);
        var spur = (int)f.Spur;
        f.Spur -= spur;
        _flug[g] = f;
        switch (g.Form)
        {
            case "pfeil":
                var pfeile = _sim.Tuerme[g.Quelle] is { } turm ? turm.Stufe + 2 : 2;
                for (var i = 0; i < pfeile; i++)
                {
                    var a = Mathf.Clamp(t - (i * 0.05f), 0.02f, 0.98f);
                    var w = i * 2.4f;
                    FestSetzen(Fest.Pfeil, Bahn(a) + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * 0.35f * Mathf.Sqrt(i)), Richtung(a), 1.35f, Colors.White, 0.12f, 0);
                }
                break;
            case "kugel":
                FestSetzen(Fest.Kugel, p, d, 0.55f, new Color(0.13f, 0.13f, 0.15f), 0, 0.8f);
                Stoss(Weich.Rauch, p - (d * 0.3f), Vector3.Zero, 0.15f, new Color(0.7f, 0.7f, 0.68f, 0.5f), Math.Min(spur, 2), 0.7f, 0.3f, 0.8f, -0.2f, 1);
                break;
            case "wolke":
                FestSetzen(Fest.Kugel, p, d, 0.42f, Gift, 1.1f, 0.6f);
                WeichZeigen(new Teilchen { Art = Weich.Gift, Ort = p, Von = 1.15f, Farbe = new Color(Gift, 0.75f), Los = 0.3f }, 0.3f);
                Stoss(Weich.Gift, p, Vector3.Down * 0.5f, 0.3f, new Color(Gift, 0.45f), Math.Min(spur, 1), 0.6f, 0.35f, 0.7f, 2, 1);
                break;
            default:
                var atem = g.Form == "atem";
                var farbe = Farbe(g.Element);
                if (atem && g.Element == "gift")
                {
                    FestSetzen(Fest.Kugel, p, d, 0.5f, Gift, 1.6f, 0.6f);
                    WeichZeigen(new Teilchen { Art = Weich.Gift, Ort = p, Von = 1.5f, Farbe = new Color(Gift, 0.8f), Los = 0.6f }, 0.3f);
                    Stoss(Weich.Gift, p - (d * 0.3f), Vector3.Zero, 0.4f, new Color(Gift, 0.6f), Math.Min(spur, 2), 0.6f, 0.7f, 1.2f, 0, 1);
                }
                else
                {
                    var zahl = atem ? 5 : 3;
                    for (var i = 0; i < zahl; i++)
                    {
                        var a = Mathf.Clamp(t - (i * 0.05f), 0.02f, 0.98f);
                        var w = (i * 2.4f) + (_zeit * 6);
                        FestSetzen(Fest.Splitter, Bahn(a) + (new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0) * 0.16f * i), Richtung(a), atem ? 1.7f - (i * 0.15f) : 1.35f - (i * 0.2f), farbe, 1.5f, 1);
                    }
                    WeichZeigen(new Teilchen { Art = Weich.Funke, Ort = p, Von = atem ? 1.6f : 1.0f, Farbe = new Color(farbe, 0.5f) }, 0.2f);
                }
                Stoss(Weich.Funke, p - (d * 0.4f), d * -0.6f, 0.5f, farbe, Math.Min(spur, 3), 0.4f, atem ? 0.34f : 0.24f, 0.05f, 0, 1);
                break;
        }
    }

    /// <summary>Kristalle im Kreis, die aus dem Boden wachsen und am Ende wieder versinken.</summary>
    private void Wand(DrWand w)
    {
        const int Zahl = 22;
        var hoch = Mathf.SmoothStep(0, 1, Mathf.Clamp(Math.Min((_sim.Zeit - w.Von) / 0.25f, (w.Bis - _sim.Zeit) / 0.35f), 0, 1));
        for (var i = 0; i < Zahl; i++)
        {
            var los = (i * 0.618f) % 1;
            var winkel = (Mathf.Tau * i / Zahl) + (los * 0.12f);
            var aus = new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel));
            var gross = i % 2 == 0 ? 1.7f + (los * 0.6f) : 0.95f + (los * 0.4f);
            var neigung = new Vector3(aus.X * (0.12f + (los * 0.2f)), 1, aus.Y * (0.12f + (los * 0.2f)));
            FestSetzen(Fest.Wandkristall, _sim.Karte.Stand(w.Ort + (aus * (w.Radius - (i % 2 == 0 ? 0 : 0.35f))), (hoch - 1) * gross), neigung, gross, Kristall.Lerp(new Color(0.85f, 0.7f, 1), los * 0.5f), 0.55f, 1);
        }
    }

    /// <summary>Ballen in der Kreisflaeche (Sonnenblumen-Muster), im Giftbund dichter und hoeher; sie kreisen langsam.</summary>
    private void Wolke(DrWolke w)
    {
        var zahl = w.Bund ? 30 : 22;
        var mitte = _sim.Karte.Hoehe(w.Ort);
        var da = Mathf.Clamp(Math.Min((_sim.Zeit - w.Von) / 0.45f, (w.Bis - _sim.Zeit) / 0.7f), 0, 1);
        for (var i = 0; i < zahl; i++)
        {
            var los = (i * 0.618f) % 1;
            var r = Mathf.Sqrt((i + 0.5f) / zahl);
            var winkel = (i * 2.4f) + ((_sim.Zeit - w.Von) * 0.25f * (1.2f - r));
            var p = _sim.Karte.Stand(w.Ort + (new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * r * w.Radius * (0.55f + (0.35f * da))));
            // auf einer Bruecke bleibt die Wolke oben, statt am Rand ins Flussbett zu fallen
            p.Y = Math.Max(p.Y, mitte - 0.3f);
            var hoch = 0.35f + (((1 - (r * 0.7f)) * (0.35f + los)) * (w.Bund ? 1.5f : 0.9f));
            WeichZeigen(new Teilchen
            {
                Art = Weich.Gift,
                Ort = p + (Vector3.Up * hoch),
                Von = w.Radius * (0.62f + (0.25f * los)) * (0.6f + (0.4f * da)),
                Dreh = los * Mathf.Tau,
                Los = los,
                Farbe = new Color(Nebel.Lerp(NebelDunkel, (i % 3) * 0.45f), da * (w.Bund ? 0.68f : 0.55f)),
            }, 0.9f);
        }
    }

    private void Balken(float anteil)
    {
        foreach (var w in _sim.Wesen)
        {
            if (!w.Da || !w.Sichtbar || w.Leben >= w.LebenVoll)
            {
                continue;
            }
            var leben = w.Leben / w.LebenVoll;
            _bild.Add((0, new Teilchen
            {
                Art = Weich.Balken,
                Ort = _sim.Karte.Stand(w.Lage(Mathf.Lerp(w.MeterVor, w.Meter, anteil)).Ort, 1.9f + (w.Daten.Radius * 0.6f)),
                Von = 1.25f,
                Los = leben,
                Farbe = w.VergiftetBis > _sim.Zeit ? new Color(0.35f, 0.85f, 0.15f) : new Color(0.9f, 0.16f, 0.12f),
            }, 40, 0.14f));
        }
    }

    private void TeilchenBewegen(float dauer)
    {
        for (var i = _teilchen.Count - 1; i >= 0; i--)
        {
            var t = _teilchen[i];
            t.Alter += dauer;
            if (t.Alter >= t.Dauer)
            {
                _teilchen[i] = _teilchen[^1];
                _teilchen.RemoveAt(_teilchen.Count - 1);
                continue;
            }
            t.Tempo = (t.Tempo * Mathf.Exp(-t.Bremse * dauer)) + (Vector3.Down * t.Fall * dauer);
            t.Ort += t.Tempo * dauer;
            _teilchen[i] = t;
            var a = t.Alter / t.Dauer;
            var bild = t;
            bild.Von = Mathf.Lerp(t.Von, t.Bis, a);
            // Rauch und Gift blenden weich ein, alles blendet aus
            bild.Farbe.A *= (1 - (a * a)) * (t.Art is Weich.Rauch or Weich.Gift ? Mathf.Clamp(a * 8, 0, 1) : 1);
            WeichZeigen(bild, 0.4f);
        }
    }

    private void StueckeBewegen(float dauer)
    {
        for (var i = _stuecke.Count - 1; i >= 0; i--)
        {
            var s = _stuecke[i];
            s.Alter += dauer;
            if (s.Alter >= s.Dauer)
            {
                _stuecke.RemoveAt(i);
                continue;
            }
            s.Tempo += Vector3.Down * 9 * dauer;
            s.Ort += s.Tempo * dauer;
            var boden = _sim.Karte.Hoehe(new Vector2(s.Ort.X, s.Ort.Z)) + 0.05f;
            if (s.Ort.Y < boden)
            {
                s.Ort.Y = boden;
                s.Tempo = Vector3.Zero;
                s.Dreh = 0;
            }
            s.Achse = s.Achse.Rotated(Vector3.Right, s.Dreh * dauer);
            _stuecke[i] = s;
            FestSetzen(s.Art, s.Ort, s.Achse, s.Groesse * Mathf.Clamp((s.Dauer - s.Alter) * 5, 0.05f, 1), s.Farbe, s.Leuchten, 0.5f);
        }
    }

    private void WeichZeigen(Teilchen t, float naeher) => _bild.Add((0, t, naeher, t.Art == Weich.Flamme ? 1.5f : 1));

    private void WeichSetzen(int i, (float Tiefe, Teilchen T, float Naeher, float Hoch) b)
    {
        var t = b.T;
        var zug = t.Tempo * t.Zug;
        var f = t.Farbe.SrgbToLinear();
        ReadOnlySpan<float> werte =
        [
            t.Von, zug.X, 0, t.Ort.X, t.Dreh, zug.Y, 0, t.Ort.Y, b.Hoch, zug.Z, 1, t.Ort.Z,
            f.R, f.G, f.B, t.Farbe.A,
            (int)t.Art, t.Los, b.Naeher, _zeit,
        ];
        werte.CopyTo(_weichPuffer.AsSpan(i * FestZahlen));
    }

    private void FestSetzen(Fest art, Vector3 ort, Vector3 entlang, float groesse, Color farbe, float leuchten, float glanz)
    {
        if (_festZahl >= FestHoechstens)
        {
            return;
        }
        var y = entlang.Normalized();
        var x = y.Cross(Math.Abs(y.Y) < 0.95f ? Vector3.Up : Vector3.Right).Normalized();
        var z = x.Cross(y) * groesse;
        x *= groesse;
        y *= groesse;
        // die Farben der Ecken (Pfeil) stehen schon umgerechnet im Netz
        var f = farbe.SrgbToLinear();
        ReadOnlySpan<float> werte = [x.X, y.X, z.X, ort.X, x.Y, y.Y, z.Y, ort.Y, x.Z, y.Z, z.Z, ort.Z, f.R, f.G, f.B, 1, (int)art, leuchten, glanz, 0];
        werte.CopyTo(_festPuffer.AsSpan(_festZahl++ * FestZahlen));
    }
}
