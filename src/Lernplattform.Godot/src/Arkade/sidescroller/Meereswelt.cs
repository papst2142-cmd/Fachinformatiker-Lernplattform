using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Zeichnet, was die <see cref="Regeln"/> rechnen: Boot, Stoerer, Kabel und Kulisse im Stil der Skizze 1. Rechnet selbst keine Spielregel.
/// Alles Gleiche liegt in einer <see cref="Schar"/> (ein Zeichenaufruf je Modell), weil das die Obergrenze des Konzepts verlangt.
/// </summary>
public sealed partial class Meereswelt : Node3D
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/";
    /// <summary>Wo die Linse des Scheinwerfers im Bootsmodell sitzt.</summary>
    private static readonly Vector3 Linse = new(1.08f, -0.57f, 0.8f);
    private static readonly Color Lampenlicht = Color.FromHtml("#ffe9b8");
    /// <summary>Die Brocken entstehen aus dem grauen Fels: Farbe je Stueck, darum heller als der Sand.</summary>
    private static readonly Color Ketteneisen = Color.FromHtml("#4c5661"), Sandbrocken = new(2.0f, 1.7f, 1.25f);
    private static readonly Color Signallicht = Color.FromHtml("#9ff4ff");
    // Deckkraft = wie stark die Muffe selbst leuchtet
    private static readonly Color MuffeAlt = new(Color.FromHtml("#59636f"), 0f), MuffeNeu = new(Color.FromHtml("#bff6ff"), 0.55f);

    private readonly Abschnitt _abschnitt;
    private readonly ShaderMaterial _stoff;
    /// <summary>Boden und Fernsicht (Weisung ARK-104).</summary>
    private readonly ShaderMaterial _grundStoff;
    /// <summary>Wie <see cref="_stoff"/>, aber bei Nacht nie ganz dunkel: Boot, Stoerer, Bruch und Kisten muessen immer zu erkennen sein.</summary>
    private readonly ShaderMaterial _spielStoff;
    /// <summary>Wie <see cref="_spielStoff"/>, fuer Modelle, die sich einen Zeichenaufruf teilen.</summary>
    private readonly ShaderMaterial _gemeinsamStoff;

    /// <summary>Eigene Kopie des Spielstoffs fuer den Greifarm: nur dort ist <c>arm_laenge</c> gesetzt (Klaue behaelt ihre Groesse, ARK-48 Punkt 3).</summary>
    private readonly ShaderMaterial _armStoff;
    /// <summary>Echtes Licht des Scheinwerfers, ohne Schatten; auf Stufe niedrig null, dort zeigen nur Lichtkegel und Lichtfleck.</summary>
    private readonly SpotLight3D? _scheinwerfer;
    /// <summary>Mit Scheinwerfer braucht jeder Stoff mit Licht ein eigenes Grafik-Programm.</summary>
    public bool MitScheinwerfer => _scheinwerfer is not null;

    private readonly Kabelnetz _kabel;
    private readonly Camera3D _kamera = new() { Fov = 34, Near = 1, Far = 90 };
    private readonly Node3D _boot = new();
    private readonly Einzeln _schraube;
    private readonly Einzeln _arm;
    private readonly Dictionary<string, Schar> _scharen = [];
    private readonly Dictionary<string, List<(Transform3D Ort, Color Farbe)>> _kulisse = [];
    private readonly List<Fisch> _fische = [];
    private readonly List<(Vector3 Ort, float Groesse, float Tempo)> _blasen = [];
    private readonly List<Blitzlicht> _lichter = [];
    /// <summary>Dichte Bueschel vor dem Kabel: Meter und wie weit sie gerade auseinandergebogen sind (0 bis 1).</summary>
    private readonly Dictionary<float, float> _bueschel = [];
    /// <summary>Kette des Schleppankers im letzten Bild, fuer die Pruefung der Schilder.</summary>
    private readonly List<Vector3> _ankerPunkte = [];
    private readonly ShaderMaterial _kabelStoff;
    private readonly bool _niedrig;
    private float _zeit;
    private float _armLaenge = 1f;
    /// <summary>Halbe Breite dessen, was auf der Spielebene zu sehen ist.</summary>
    private float _halb = 16;
    /// <summary>Oberkante der Schilder in Bildschirmeinheiten: knapp unter der Anzeige.</summary>
    private const float SchildOben = Anzeige.LeisteUnten + 10;

    private sealed class Fisch
    {
        public Vector3 Ort;
        public float Tempo;
        public string Art = "";
        public float Phase;
    }

    private sealed class Blitzlicht(Vector3 ort, Color farbe, float groesse, float dauer, bool funken)
    {
        public Vector3 Ort { get; } = ort;
        public Color Farbe { get; } = farbe;
        public float Groesse { get; } = groesse;
        public float Dauer { get; } = dauer;
        public bool Funken { get; } = funken;
        public float Alter { get; set; }
    }

    /// <param name="schilder">Hinweistafeln je Schluessel, ihre Beschriftung kommt spaeter mit <see cref="Schilder.Beschriften"/>.</param>
    public Meereswelt(Abschnitt abschnitt, ArkadeGrafik grafik, IReadOnlyDictionary<string, Schildtext> schilder)
    {
        _abschnitt = abschnitt;
        _stoff = Stoff("stoff");
        _spielStoff = Stoff("stoff");
        _armStoff = ArkadeFesthalten.Halten((ShaderMaterial)_spielStoff.Duplicate());
        _gemeinsamStoff = ArkadeFesthalten.Halten((ShaderMaterial)_spielStoff.Duplicate());
        var kabelStoff = Stoff("kabel");
        if (abschnitt.Nacht)
        {
            if (grafik != ArkadeGrafik.Niedrig)
            {
                _scheinwerfer = new SpotLight3D { SpotRange = 24, SpotAngle = 24, SpotAngleAttenuation = 0.8f, SpotAttenuation = 0.35f, LightEnergy = 3.2f, LightColor = Lampenlicht, ShadowEnabled = false };
            }
        }
        (_kabelStoff, _niedrig) = (kabelStoff, grafik == ArkadeGrafik.Niedrig);
        _grundStoff = GrundStoff(abschnitt);
        _kabel = new Kabelnetz(abschnitt, kabelStoff, _grundStoff);
        Schilder = new Schilder(abschnitt.Vorkommen.Where(v => v.Art == "hinweis"), schilder, Wasser.Darkened(0.35f));
        foreach (var v in abschnitt.Vorkommen.Where(v => v.Art == "tang" || v.Verdeckt))
        {
            _bueschel[v.Meter] = 0;
        }
        _schraube = Teil("schraube");
        _arm = Teil("arm");
        _arm.MaterialOverride = _armStoff;
    }

    /// <summary>Hinweise in der Welt.</summary>
    public Schilder Schilder { get; }

    private Color Wasser => Color.FromHtml(_abschnitt.Kulisse.Wasser is { Length: > 0 } w ? w : _abschnitt.Nacht ? "#08304a" : "#1787a8");

    public Transform3D Boot => _boot.Transform;

    public IReadOnlyList<Vector3> AnkerPunkte => _ankerPunkte;

    public Camera3D Kamera => _kamera;

    /// <summary>Beim Spielen mit den Fingern schaut die Kamera tiefer, damit unter dem Kabel Platz fuer die Daumen ist (Konzept Abschnitt 8).</summary>
    public bool Finger { get; set; }

    private static Mesh Netz(string name) => ArkadeFesthalten.Laden<Mesh>(Ordner + "modelle/" + name + ".res");

    private static ShaderMaterial Stoff(string name) => ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Laden<Shader>($"{Ordner}stoffe/{name}.gdshader") });

    private Einzeln Teil(string name) => new(Netz(name), _spielStoff);

    public override void _Ready()
    {
        var nacht = _abschnitt.Nacht;
        var wasser = Wasser;
        _umgebung = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = wasser,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Color.FromHtml(nacht ? "#7fa8d4" : "#c4dde2"),
            FogEnabled = true,
            FogMode = Godot.Environment.FogModeEnum.Depth,
            FogLightColor = wasser,
            FogDepthBegin = 26,
            FogDepthEnd = 72,
            FogDepthCurve = 0.8f,
            FogDensity = 1f,
        };
        AddChild(new WorldEnvironment { Environment = _umgebung });
        _mond = new DirectionalLight3D { RotationDegrees = new Vector3(-48, -24, 0), LightColor = Color.FromHtml(nacht ? "#9fc4ff" : "#fff4dc"), ShadowEnabled = false };
        AddChild(_mond);
        Beleuchten();
        AddChild(_kamera);
        AddChild(_kabel);
        AddChild(Schilder);
        _rumpf = Teil("boot");
        _boot.AddChild(_rumpf);
        _schraube.Position = new Vector3(-1.62f, 0, 0);
        _boot.AddChild(_schraube);
        AddChild(_boot);
        AddChild(_arm);
        if (_scheinwerfer is not null)
        {
            AddChild(_scheinwerfer);
        }
        GemeinsameScharen();
        foreach (var (name, zahl) in new[]
        {
            // Spielfiguren und Kabelteile, danach Kulisse
            ("krabbe", 8), ("schere", 16), ("qualle", 6), ("stromfeld", 6), ("mine", 14), ("netz", 6), ("anker", 10), ("glied", 32), ("glied_auf", 6), ("verstaerker", 1),
            ("leuchtqualle", 8), ("ventil", 5), ("bohrer", 4), ("knaeuel", 1), ("greifer", 6), ("klaue", 3),
            ("fels", 70), ("gras", 110), ("fass", 14), ("container", 14), ("wrack", 3), ("panzer", 8), ("blase", 420),
            ("kristall", 110), ("rohr", 14), ("geruest", 8), ("schlot", 10),
        })
        {
            _scharen[name] = new Schar(Netz(name), name is "fels" or "gras" or "fass" or "container" or "wrack" or "rohr" or "geruest" ? KulissenStoff(name) : _spielStoff, zahl);
            AddChild(_scharen[name]);
        }
        for (var i = 1; i <= 3; i++)
        {
            var stoff = Stoff("fisch");
            stoff.SetShaderParameter("bewegung", ArkadeFesthalten.Laden<Texture2D>($"{Ordner}modelle/fisch{i}_bewegung.res"));
            AddChild(_scharen["fisch" + i] = new Schar(Netz("fisch" + i), stoff, 8));
        }
        _scharen["tang"] = new Schar(Netz("tang"), Stoff("tang"), 380, mitForm: true);
        AddChild(_scharen["tang"]);
        NeueScharen();
        _scharen["licht"] = new Schar(ArkadeFesthalten.Halten(new QuadMesh { Size = Vector2.One }), Stoff("licht"), 72, mitForm: true);
        AddChild(_scharen["licht"]);
        KulisseStellen();
    }

    // ---------- Kulisse ----------

    private void KulisseStellen()
    {
        var plan = _abschnitt.Kulisse;
        var z = new Random(plan.Zufall);
        // hohe Klippen erst dort, wo keine Tafel mehr im Bild haengt: sie duerfen keine verdecken
        var letzte = _abschnitt.Vorkommen.Where(v => v.Art == "hinweis").Select(v => v.Meter).DefaultIfEmpty(-100).Max();
        string[] grasFarben = ["#c8503c", "#d9a23c", "#c040a0", "#3cc09a", "#3cc09a"];
        // Lage und Umriss der Wracks und Container: dort waechst nichts, sonst sticht der Tang durchs Deck
        var belegt = plan.Stuecke.Select(s => (Hinein: new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(s.Drehung)), new Vector3(s.Meter, 0, s.Tiefe)).AffineInverse(), Umriss: Netz(s.Modell).GetAabb())).ToList();
        foreach (var (name, jeHundert) in plan.Dichte.OrderBy(d => d.Key, StringComparer.Ordinal))
        {
            var liste = _kulisse[name] = [];
            var laenge = _abschnitt.Laenge + 90f;
            for (var i = 0; i < jeHundert * laenge / 100f; i++)
            {
                var x = (z.NextSingle() * laenge) - 40f;
                var w = z.NextSingle();
                var neu = NeueKulisseStellen(name, w, z);
                var tiefe = neu?.Tiefe ?? name switch
                {
                    "gras" or "kristall" => w < 0.3f ? 0.9f + (z.NextSingle() * 2.2f) : -1f - (z.NextSingle() * 9f),
                    "tang" => -2.2f - (w * 15f),
                    "fels" => -3.5f - (w * w * 26f),
                    "fass" => -1.8f - (w * 4f),
                    _ => -5f - (w * 24f),
                };
                if (name is "gras" or "kristall" or "st_koralle" && tiefe > 0 && _abschnitt.Vorkommen.Any(v => v.Art == "bruch" && Mathf.Abs(v.Meter - x) < 2.2f))
                {
                    // vor einem Bruch waechst nichts: er muss immer zu sehen sein
                    continue;
                }
                if (name == "roehrenwurm" && tiefe > 0 && _abschnitt.Vorkommen.Any(v => v.Art == "bruch" && Mathf.Abs(v.Meter - x) < 2.2f))
                {
                    continue;
                }
                var gross = neu?.Gross ?? name switch
                {
                    "fels" => 0.7f + (z.NextSingle() * 1.5f) + (w * w * 1.6f),
                    "tang" => 0.65f + (z.NextSingle() * 0.75f),
                    "gras" => 0.6f + (z.NextSingle() * 0.8f),
                    "kristall" => 0.55f + (z.NextSingle() * 0.9f),
                    _ => 1f,
                };
                var farbe = name switch
                {
                    "gras" or "st_koralle" => Color.FromHtml(grasFarben[z.Next(grasFarben.Length)]),
                    "kristall" => Color.FromHtml(Leuchtfarben[z.Next(Leuchtfarben.Length)]),
                    "fass" => Color.FromHtml("#c06a3c"),
                    "eisfels" or "lavastein" or "roehrenwurm" or "reifen" or "poller" => Colors.White.Lerp(Colors.Gray, z.NextSingle() * 0.2f),
                    _ => Colors.White.Lerp(Colors.Gray, z.NextSingle() * 0.35f),
                };
                var dreh = new Basis(Vector3.Up, z.NextSingle() * Mathf.Tau);
                if (name is "fels" or "fass" or "eisfels" or "lavastein" && z.Next(3) == 0)
                {
                    dreh *= new Basis(Vector3.Forward, name == "fass" ? Mathf.Pi / 2 : 0.5f);
                }
                // der Tang im Hintergrund ist hoeher als der am Kabel
                var form = name == "tang" ? new Vector3(1.35f, 1.8f, 1.35f) : Vector3.One;
                if (name is "tang" or "gras" or "kristall" && belegt.Any(b => b.Hinein * new Vector3(x, 0, tiefe) is var p && p.X > b.Umriss.Position.X - 0.3f && p.X < b.Umriss.End.X + 0.3f
                    && p.Z > b.Umriss.Position.Z - 0.3f && p.Z < b.Umriss.End.Z + 0.3f))
                {
                    continue;
                }
                liste.Add((new Transform3D(dreh.Scaled(form * gross), new Vector3(x, _kabel.Boden(x, tiefe) - 0.08f, tiefe)), farbe));
            }
        }
        var unten = 0f;
        foreach (var s in plan.Stuecke)
        {
            unten = (s.Darauf ? unten : _kabel.Boden(s.Meter, s.Tiefe) - 0.35f) + s.Hoehe;
            if (s.Modell == "st_aquaedukt")
            {
                // die Boegen stehen in einer Flucht, egal wie der Grund wellt
                unten = _abschnitt.Grund(s.Meter) - _abschnitt.Tiefer - 0.9f;
            }
            if (!_kulisse.TryGetValue(s.Modell, out var liste))
            {
                liste = _kulisse[s.Modell] = [];
            }
            liste.Add((new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(s.Drehung)) * new Basis(Vector3.Back, Mathf.DegToRad(s.Kippen)), new Vector3(s.Meter, unten, s.Tiefe)), Color.FromHtml(s.Farbe)));
        }
        TreppenStellen();
        for (var i = 0; i < 18; i++)
        {
            _fische.Add(new Fisch
            {
                Ort = new Vector3((z.NextSingle() * 34f) - 5f, 4.6f + (z.NextSingle() * 5f), -2.5f - (z.NextSingle() * 7f)), Tempo = 0.7f + (z.NextSingle() * 0.8f),
                Art = "fisch" + (((i + 1) % 3) + 1), Phase = z.NextSingle() * 6f,
            });
        }
        for (var i = 0; i < 46; i++)
        {
            _blasen.Add((new Vector3(z.NextSingle() * 52f, z.NextSingle() * 17f, -9f + (z.NextSingle() * 11f)), 0.05f + (z.NextSingle() * 0.08f), 0.4f + (z.NextSingle() * 0.7f)));
        }
    }

    /// <summary>Eine Kugel liegt wenigstens teilweise im Sichtkegel (die Ebenen zeigen nach aussen).</summary>
    private static bool ImKegel(Plane[] ebenen, Vector3 mitte, float halbmesser)
    {
        foreach (var e in ebenen)
        {
            if (e.DistanceTo(mitte) > halbmesser)
            {
                return false;
            }
        }
        return true;
    }

    private void KulisseZeigen(float mitte)
    {
        var grund = _abschnitt.Grund(mitte) - _abschnitt.Tiefer;
        // nur zeichnen, was ins Bild der Kamera reicht (ARK-68): Kugel um das Modell gegen die sechs Ebenen des Sichtkegels; die Schar selbst
        // hat einen riesigen Umriss und wird von Godot nie ausgelassen, jedes Stueck ausserhalb kostete sonst Dreiecke
        var kegel = _kamera.GetFrustum();
        var ebenen = new Plane[kegel.Count];
        for (var i = 0; i < ebenen.Length; i++)
        {
            ebenen[i] = kegel[i];
        }
        foreach (var (name, liste) in _kulisse)
        {
            var umriss = _scharen[name].Multimesh.Mesh.GetAabb();
            // halber Meter dazu: Tang und Gras wiegen sich im Stoff ueber ihren Umriss hinaus
            var halbmesser = (umriss.Size.Length() / 2f) + 0.5f;
            foreach (var (ort, farbe) in liste)
            {
                if (ImKegel(ebenen, ort * umriss.GetCenter(), halbmesser * ort.Basis.Scale[(int)ort.Basis.Scale.Abs().MaxAxisIndex()]))
                {
                    _scharen[name].Dazu(ort, farbe);
                }
            }
        }
        foreach (var f in _fische)
        {
            f.Ort.X += f.Tempo * (float)GetProcessDeltaTime();
            // wandert im Kreis mit dem Bild
            var x = mitte - 26f + Mathf.PosMod(f.Ort.X - mitte + 26f, 52f);
            f.Ort.X = x;
            var fisch = new Transform3D(Basis.Identity, f.Ort + new Vector3(0, grund + (Mathf.Sin((_zeit * 0.7f) + f.Phase) * 0.3f), 0));
            // Fische ausserhalb des Bildes kosten nur Dreiecke (ARK-68); sie schwimmen weiter und kommen wieder herein
            var umriss = _scharen[f.Art].Multimesh.Mesh.GetAabb();
            if (ImKegel(ebenen, fisch * umriss.GetCenter(), (umriss.Size.Length() / 2f) + 0.5f))
            {
                _scharen[f.Art].Dazu(fisch, new Color(1, 1, 1, f.Phase / 6f));
            }
        }
        foreach (var (ort, groesse, tempo) in _blasen)
        {
            var x = mitte - 26f + Mathf.PosMod(ort.X - mitte, 52f);
            var y = Mathf.PosMod(ort.Y + (_zeit * tempo), 15f) - 1f;
            if (y > 9.5f)
            {
                // keine Blase vor der Schrift der Schilder
                continue;
            }
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * groesse), new Vector3(x + (Mathf.Sin(_zeit + ort.X) * 0.15f), y + grund, ort.Z)), Colors.White);
        }
    }

    // ---------- Jedes Bild ----------

    /// <summary><paramref name="rest"/> = Anteil des naechsten Rechenschritts, damit das Bild auch bei 120 Hz glatt laeuft.</summary>
    /// <param name="ziel">Punkt unter dem Mauszeiger, wenn mit der Maus gezielt wird.</param>
    public void Zeigen(Regeln r, float dt, float rest, (float X, float Y)? ziel)
    {
        _zeit += dt;
        var weiter = r.Ausgang == Ausgang.Laeuft ? r.Tempo * Regeln.Takt * rest : 0f;
        var links = r.Links + weiter;
        var mitte = links + (r.Werte.FeldBreite / 2);
        KameraStellen(r, mitte);
        Schilder.Zeigen(_kamera, SchildOben * Anzeige.Einheit(GetViewport().GetVisibleRect().Size));
        foreach (var s in _scharen.Values)
        {
            s.Leeren();
        }
        KulisseZeigen(mitte);
        _kabel.Zeigen(links, links + r.Werte.FeldBreite, r.Signal + weiter, r.Brueche);
        KabelZeigen(r, weiter);
        BueschelZeigen(r, dt);
        BootZeigen(r, weiter, dt);
        StoererZeigen(r);
        WurfZeigen(r, ziel);
        VentileZeigen(r);
        BohrerZeigen(r);
        StroemungZeigen(r);
        KnaeuelZeigen(r);
        LandschaftZeigen(r, mitte);
        NeueGefahrenZeigen(r);
        StadtZeigen(r);
        BossZeigen(r);
        TiereZeigen(r);
        LichterZeigen(dt);
        foreach (var s in _scharen.Values)
        {
            s.Fertig();
        }
    }

    private void KameraStellen(Regeln r, float mitte)
    {
        var bild = GetViewport().GetVisibleRect().Size;
        var tan = Mathf.Tan(Mathf.DegToRad(_kamera.Fov / 2));
        // von oben: Anzeige, Streifen der Schilder, das Boot an seiner hoechsten Stelle, das Kabel; unten am Bildschirm noch Stick und Knoepfe
        var boot = r.Werte.FeldHoehe - r.Werte.PlatzOben + 1.95f;
        // schmaler als 4:3 (hoch gehalten) sind Anzeige, Schilder und Sticks nach der Breite bemessen (Anzeige.Einheit) und belegen weniger von der Hoehe
        var schmal = Mathf.Min(1f, bild.X * 0.75f / Mathf.Max(1f, bild.Y));
        var oben = (SchildOben + Schilder.Hoch + 6) / 720f * schmal;
        var hoch = Finger ? boot / (1 - oben - (0.235f * schmal)) : (boot + 1.7f) / (1 - oben);
        // das ganze Feld muss passen, in der Hoehe und in der Breite (schmale Fenster ruecken weiter weg)
        var weit = Mathf.Max(hoch / 2 / tan, r.Werte.FeldBreite / 2 / tan / (bild.X / Mathf.Max(1f, bild.Y)));
        var sicht = weit * tan * 2;
        _halb = sicht / 2 * bild.X / Mathf.Max(1f, bild.Y);
        _kamera.Position = new Vector3(mitte, boot + ((oben - 0.5f) * sicht) + _abschnitt.Grund(mitte) - _abschnitt.Tiefer, weit);
    }

    private void KabelZeigen(Regeln r, float weiter)
    {
        var signal = r.Signal + weiter;
        for (var m = Mathf.Ceil((Mitte(r) - _halb - 1.5f) / 6.5f) * 6.5f; m < Mitte(r) + _halb + 1.5f; m += 6.5f)
        {
            if (r.Brueche.All(b => Mathf.Abs(b.Meter - m) > 1.3f))
            {
                Muffe(AmKabel(m), m < signal);
            }
        }
        foreach (var b in r.Brueche.Where(b => Sichtbar(r, b.Meter)))
        {
            // ein frei haengender Bruch schwingt in der Stroemung (Abschnitt 22)
            var ort = AmKabel(r.BruchX(b));
            if (b.Geflickt)
            {
                Muffe(ort, true);
                continue;
            }
            // unter geschlossenem Tang sind die Kabelenden dunkel wie das Kabel, sonst verraet ihr Orange das Versteck
            _scharen["bruch"].Dazu(ort, b.Verdeckt ? new Color(0.1f, 0.12f, 0.14f).Lerp(Colors.White, _bueschel[b.Meter]) : Colors.White);
            KrusteZeigen(r, b, ort);
            // unter der Eiskruste: kein Funke, kein Flackern (Abschnitte 12 und 13)
            if (!b.Zusehen || b.Vereist)
            {
                continue;
            }
            if (b is { Verdeckt: true, Vorbei: false })
            {
                Licht(ort.Origin + new Vector3(0, 0.6f, 1.8f), Signallicht, 3.8f, 0.35f + (0.25f * Mathf.Sin(_zeit * 9f)), ohneKern: true);
            }
            var flackern = 0.75f + (0.25f * Mathf.Sin((_zeit * 17f) + b.Meter) * Mathf.Sin(_zeit * 7.3f));
            Licht(ort.Origin, Color.FromHtml(b.Vorbei ? "#ff5a30" : "#ffc24a"), 3.4f * flackern, flackern);
            for (var i = 0; i < 4 && !b.Vorbei; i++)
            {
                var t = Mathf.PosMod((_zeit * 1.3f) + (i * 0.27f) + b.Meter, 1f);
                var w = (i * 1.9f) + Mathf.Floor((_zeit * 1.3f) + (i * 0.27f) + b.Meter);
                _scharen["funke"].Dazu(new Transform3D(new Basis(Vector3.Forward, w).Scaled(Vector3.One * 0.13f * (1 - t)), ort.Origin + new Vector3(Mathf.Sin(w) * t * 0.9f, t * 1.2f, 0.2f)), Colors.White);
            }
        }
        if (_abschnitt.Laenge < r.Rechts + 6f)
        {
            // das Ziel des Abschnitts: der Verstaerker, bei dem das Signal ankommt
            _scharen[_abschnitt.Kulisse.Ziel].Dazu(new Transform3D(Basis.Identity, AmKabel(_abschnitt.Laenge).Origin), Colors.White);
            if (r.Ausgang == Ausgang.Geschafft)
            {
                Licht(AmKabel(_abschnitt.Laenge).Origin + new Vector3(0, 1.2f, 0.9f), Color.FromHtml("#8dffb0"), 7f, 0.8f + (0.2f * Mathf.Sin(_zeit * 5f)));
            }
        }
        var y = _abschnitt.KabelHoehe(signal);
        Licht(new Vector3(signal, y, 0.3f), Signallicht, 6.2f + (0.5f * Mathf.Sin(_zeit * 9f)), 0.9f);
        Licht(new Vector3(signal, y, 0.4f), Colors.White, 2.4f, 1f);
    }

    /// <summary>Der Tang ueber einem verdeckten Bruch biegt sich zur Seite, sobald das Echolot ihn gefunden hat.</summary>
    private void BueschelZeigen(Regeln r, float dt)
    {
        const int Halme = 34, Niedrig = 10;
        foreach (var m in _bueschel.Keys.Where(m => Sichtbar(r, m)).ToList())
        {
            var offen = r.Brueche.Any(b => b.Verdeckt && b.Meter == m && (b.Zusehen || b.Geflickt)) ? 1f : 0f;
            var auf = _bueschel[m] = Mathf.MoveToward(_bueschel[m], offen, dt * 2.5f);
            if (_abschnitt.Kulisse.Versteck == "rauch")
            {
                // dunkle Rauchschwaden aus den Schwarzen Rauchern liegen darueber; das Echolot zeigt den Bruch, dann ziehen sie nach oben weg
                for (var i = 0; i < 9; i++)
                {
                    var h = Mathf.PosMod(Mathf.Sin((m * 12.99f) + (i * 78.23f)) * 437.5f, 1f);
                    var zieht = Mathf.SmoothStep(0f, 1f, auf);
                    var ort = new Vector3(m - 1.4f + (i * 0.35f) + (Mathf.Sin((_zeit * 0.5f) + i) * 0.25f), _abschnitt.KabelHoehe(m) + 0.3f + (h * 0.9f) + (zieht * (2.5f + (h * 2f))), 0.9f + (h * 0.6f));
                    _scharen["rauch"].Dazu(new Transform3D(new Basis(Vector3.Up, (_zeit * 0.2f) + i).Scaled(Vector3.One * (0.75f + (h * 0.4f)) * (1f - (0.5f * zieht))), ort), Colors.White);
                }
                continue;
            }
            if (_abschnitt.Kulisse.Versteck == "platte")
            {
                PlattenZeigen(m, auf);
                continue;
            }
            // in der Tiefsee liegt kein Tang darueber, dort ist der Bruch nur erloschen
            for (var i = 0; i < Halme && !_abschnitt.Tiefsee; i++)
            {
                // feste, unregelmaessige Lage je Halm; geschlossen lehnen sie sich von beiden Seiten ueber den Bruch, offen biegen sie sich nach aussen weg.
                // Die niedrigen stehen in der Mitte vor dem Bruch und legen sich beim Oeffnen flach zur Seite
                var h = Mathf.PosMod(Mathf.Sin((m * 12.99f) + (i * 78.23f)) * 437.5f, 1f);
                var seite = i % 2 == 0 ? -1f : 1f;
                var niedrig = i < Niedrig;
                var weit = niedrig ? (i / 2) / ((Niedrig / 2) - 1f) : ((i - Niedrig) / 2) / (((Halme - Niedrig) / 2) - 1f);
                var ort = new Vector3(m + (seite * (niedrig ? 0.08f + (weit * 0.55f) : 0.92f + (weit * 0.7f))), 0, niedrig ? 1.6f + (Mathf.PosMod(h * 7.3f, 1f) * 0.4f) : 0.7f + (Mathf.PosMod(h * 7.3f, 1f) * 0.9f));
                ort.Y = _kabel.Boden(ort.X, ort.Z) - 0.08f;
                var zu = -seite * (niedrig ? h * 0.5f : (1f - (weit * 0.8f)) * (1.4f + (h * 0.5f)));
                var weg = seite * (niedrig ? 2.7f + (h * 0.3f) : 1.55f - (weit * 0.65f) + (h * 0.3f));
                _scharen["tang"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (niedrig ? 0.62f + (h * 0.14f) : 0.72f + (h * 0.3f))), ort), Colors.White.Lerp(Colors.Gray, h * 0.3f), new Color(Mathf.Lerp(zu, weg, Mathf.SmoothStep(0f, 1f, auf)), 0, 0, 0));
            }
        }
    }

    private void Muffe(Transform3D ort, bool neu) =>
        _scharen["muffe"].Dazu(neu ? ort.ScaledLocal(new Vector3(1f, 0.38f / 0.36f, 0.38f / 0.36f)) : ort, neu ? MuffeNeu : MuffeAlt);

    private Transform3D AmKabel(float m)
    {
        var steigung = (_abschnitt.KabelHoehe(m + 0.1f) - _abschnitt.KabelHoehe(m - 0.1f)) / 0.2f;
        return new Transform3D(new Basis(Vector3.Back, Mathf.Atan(steigung)), new Vector3(m, _abschnitt.KabelHoehe(m), 0));
    }

    /// <summary>Der haengende Arm faehrt ueber dem Grund ein (mit Langem Arm reicht er sonst durch Kabel und Boden).</summary>
    private Vector3 Ruhe(Vector3 klaue) => klaue with { Y = Mathf.Max(klaue.Y, _abschnitt.KabelHoehe(klaue.X) + 0.35f) };

    private void BootZeigen(Regeln r, float weiter, float dt)
    {
        var lahm = r.Lahm > 0;
        var angedockt = r.AmBruch is not null;
        var ort = new Vector3(r.BootX + (angedockt ? 0 : weiter), r.BootY + (Mathf.Sin(_zeit * 1.7f) * 0.07f), 0);
        var neigen = Mathf.Clamp(r.BootVY * 0.035f, -0.3f, 0.3f) - Mathf.Clamp(r.BootVX * 0.015f, -0.12f, 0.12f);
        var zittern = lahm ? Mathf.Sin(_zeit * 47f) * 0.08f : 0f;
        // nach der Wahl eines Teils leuchtet der neue Anbau zu Beginn kurz auf
        AnbauMoment(r);
        _boot.Transform = new Transform3D(new Basis(Vector3.Up, -0.3f) * new Basis(Vector3.Back, neigen + zittern), ort);
        // nach einem Treffer blinkt das Boot, solange es geschuetzt ist
        _boot.Visible = lahm || r.Schutz <= 0 || Mathf.PosMod(_zeit, 0.24f) < 0.16f;
        _schraube.RotateX(dt * (lahm ? 1.5f : 14f + (Mathf.Abs(r.BootVX) * 3f)));

        var haengt = ort + new Vector3(0.2f, -0.95f, 0.15f);
        var ziel = r.AmBruch is { } b ? new Vector3(b.Meter + (Mathf.Sin(_zeit * 11f) * 0.3f), _abschnitt.KabelHoehe(b.Meter) + 0.12f, 0.1f)
            : r.AmNetz is { } netz ? new Vector3(Mathf.Clamp(haengt.X + 0.9f, netz.X - 1.2f, netz.X + 1.2f), Mathf.Clamp(haengt.Y + (Mathf.Sin(_zeit * 9f) * 0.7f), netz.Y - 1.6f, netz.Y + 1.6f), 1f)
            : r is { AmEnde: true, Knaeuel: { } berg } && r.EndeOrt(berg) is var ende ? new Vector3(ende.X + (Mathf.Sin(_zeit * 9f) * 0.12f), ende.Y, 0.5f)
            : r is { AmKern: true, Boss: { } w } ? new Vector3(w.KernX - 0.25f, w.KernY - 0.1f, KernTiefe + 0.6f)
            : r.AmArm is { } m ? new Vector3(m.X + weiter, m.Y + 0.55f, 0)
            : Ruhe(haengt + new Vector3(0.12f - (r.BootVX * 0.03f), -0.85f - _armZusatz, 0));
        var strecke = ziel - haengt;
        _armLaenge = Mathf.Lerp(_armLaenge, strecke.Length(), Mathf.Min(1f, dt * 14f));
        var runter = -strecke.Normalized();
        var quer = runter.Cross(Vector3.Back).Normalized();
        _arm.Transform = new Transform3D(new Basis(quer, runter * _armLaenge, Vector3.Back), haengt);
        _armStoff.SetShaderParameter("arm_laenge", _armLaenge);
        _arm.Visible = _boot.Visible;
        if (_abschnitt.Nacht)
        {
            ScheinwerferZeigen(r);
        }
        if (r.AmBruch is not null || r.AmNetz is not null || r.AmEnde)
        {
            Licht(ziel, Color.FromHtml("#d8fbff"), 1.8f + Mathf.Sin(_zeit * 31f), 1f);
        }
        if (lahm)
        {
            Licht(ort, Color.FromHtml("#b48cff"), 4.4f, 0.35f + (0.25f * Mathf.Sin(_zeit * 40f)));
            _scharen["stromfeld"].Dazu(Feld(ort, 1.6f), Colors.White);
        }
        foreach (var ring in r.Ringe)
        {
            var radius = r.Werte.RingRadius + (ring.Weg * r.Werte.RingWachstum);
            var vor = new Vector3(ring.RX, ring.RY, 0);
            // leicht zur Kamera gedreht wie in der Skizze, sonst waere der Ring nur ein Strich
            var dreh = new Basis(Vector3.Up, 0.42f) * new Basis(vor, new Vector3(-ring.RY, ring.RX, 0), Vector3.Back);
            _scharen["ring"].Dazu(new Transform3D(dreh.Scaled(Vector3.One * radius), new Vector3(ring.X + weiter, ring.Y, 0)), Colors.White);
        }
    }

    /// <summary>
    /// Der Scheinwerfer beginnt immer an der Linse und schwenkt auf das Kabel vor dem Boot, egal wie hoch es schwebt. Lichtkegel und Lichtfleck
    /// liegen in der Schar „licht“ und kosten keinen eigenen Zeichenaufruf.
    /// </summary>
    private void ScheinwerferZeigen(Regeln r)
    {
        var linse = _boot.Transform * Linse;
        var boden = _abschnitt.KabelHoehe(linse.X + 6f);
        var hoch = Mathf.Max(0.4f, linse.Y - boden);
        // hoch oben steiler, damit das Licht noch vor dem Boot ankommt
        var voraus = Mathf.Clamp(hoch * 1.5f, 5.5f, 9f);
        var ziel = new Vector3(linse.X + voraus, _abschnitt.KabelHoehe(linse.X + voraus), -0.2f);
        // der gezeichnete Kegel bleibt vor dem Kabel, sonst schnitte es ihn an
        var strahl = ziel + new Vector3(0, 0, 1.3f) - linse;
        if (_scheinwerfer is not null)
        {
            _scheinwerfer.LookAtFromPosition(linse, ziel);
            _scheinwerfer.Visible = _boot.Visible;
        }
        if (!_boot.Visible)
        {
            return;
        }
        var laenge = strahl.Length() * 1.35f;
        var vor = strahl.Normalized();
        var quer = Vector3.Back.Cross(vor).Normalized();
        _scharen["licht"].Dazu(new Transform3D(new Basis(vor * laenge, quer * (laenge * 0.8f), Vector3.Back), linse + (vor * laenge / 2)), new Color(Lampenlicht, _abschnitt.Tiefsee ? 0.6f : 0.46f), new Color(1, 0, 0, 0));
        Licht(linse + new Vector3(0.05f, 0, 0.1f), Lampenlicht, 1.1f, 1f);
        if (_abschnitt.Tiefsee)
        {
            KabelLicht(r);
        }
        if (_scheinwerfer is null)
        {
            // breiter Schein statt des echten Lichts: liegt schraeg knapp ueber Kabel und Boden, damit er nichts durchschneidet
            _scharen["licht"].Dazu(new Transform3D(new Basis(Vector3.Right * 11f, new Vector3(0, 1.2f, -9f), Vector3.Up), ziel + new Vector3(0.6f, 0.55f, 3.2f)), new Color(Lampenlicht, 0.75f), new Color(0, 1, 0, 0));
        }
    }

    private Transform3D Feld(Vector3 ort, float radius) =>
        new(new Basis(new Vector3(0.3f, 1f, 0.2f).Normalized(), Mathf.Floor(_zeit * 14f) * 1.7f).Scaled(Vector3.One * radius), ort);

    private void StoererZeigen(Regeln r)
    {
        foreach (var k in r.Krabben.Where(k => k.Flucht < 1.6f && Sichtbar(r, k.Meter)))
        {
            var laeuft = Mathf.Sin((_zeit * 13f) + k.Meter);
            var hoch = _abschnitt.KabelHoehe(k.Meter) + 0.12f + (Mathf.Abs(laeuft) * 0.05f);
            var ort = new Vector3(k.Meter + (k.Flucht * 2.2f), hoch + (Mathf.Sin(Mathf.Min(k.Flucht, 0.8f) * 3.9f) * 1.1f) - (k.Flucht * 0.3f), -k.Flucht * 3.2f);
            var dreh = new Basis(Vector3.Back, (laeuft * 0.05f) + (k.Schub > 0 ? 0.3f : 0f) - (k.Flucht * 4f));
            var hell = Hell(r, k.Meter, hoch);
            _scharen["krabbe"].Dazu(new Transform3D(dreh, ort), hell);
            if (_abschnitt.Tiefsee && !k.Weg)
            {
                // im Dunkeln verraten sie nur ihre Augen
                Licht(ort + new Vector3(0, 0.68f, 0.8f), Color.FromHtml("#ff3b2e"), 1.7f, 0.75f);
            }
            if (k.Panzer)
            {
                _scharen["panzer"].Dazu(new Transform3D(dreh, ort), hell);
            }
            var auf = k.Schneidet > 0 ? 0.55f * Mathf.Abs(Mathf.Sin(_zeit * 16f)) : 0.1f * laeuft;
            foreach (var s in new[] { -1f, 1f })
            {
                // Spiegeln wuerde die Vorderseiten umdrehen, darum halbe Drehung
                var seite = s > 0 ? Basis.Identity : new Basis(Vector3.Up, Mathf.Pi);
                var gelenk = dreh * new Vector3(0.62f * s, 0.72f, 0.38f);
                var neigung = k.Schneidet > 0 ? new Basis(Vector3.Back, -s * (0.9f + auf)) : new Basis(Vector3.Back, -s * auf);
                _scharen["schere"].Dazu(new Transform3D(dreh * neigung * seite, ort + gelenk), hell);
            }
            if (k.Schneidet > 0)
            {
                Licht(new Vector3(k.Meter, hoch, 0.7f), Color.FromHtml("#ff7a3a"), 2.6f, 0.4f + (0.4f * Mathf.Abs(Mathf.Sin(_zeit * 16f))));
            }
        }
        foreach (var q in r.Quallen.Where(q => !q.Weg && Sichtbar(r, q.X)))
        {
            var puls = 1f + (0.06f * Mathf.Sin(_zeit * 3f));
            var ort = new Vector3(q.X, q.Y, 0);
            var bunt = q.Farbe.Length > 0;
            var farbe = Color.FromHtml(bunt ? q.Farbe : "#b070ff");
            _scharen[bunt ? "leuchtqualle" : "qualle"].Dazu(new Transform3D(new Basis(Vector3.Up, _zeit * 0.3f).Scaled(new Vector3(puls, 2f - puls, puls)), ort), bunt ? new Color(farbe, 1.5f) : Colors.White);
            if (bunt && !q.FeldAn && !q.Warnt)
            {
                Licht(ort + (Vector3.Forward * 1.2f), farbe, 5.2f, 0.32f, ohneKern: true);
            }
            if (q.FeldAn)
            {
                _scharen["stromfeld"].Dazu(Feld(ort, r.Werte.QualleFeld), Colors.White);
                Licht(ort, farbe, r.Werte.QualleFeld * 3.1f, 0.75f);
            }
            else if (q.Warnt)
            {
                Licht(ort, farbe, r.Werte.QualleFeld * 2.4f, 0.3f + (0.3f * Mathf.Sin(_zeit * 38f)));
            }
        }
        foreach (var m in r.Minen.Where(m => m.Zustand != MinenZustand.Weg && Sichtbar(r, m.X)))
        {
            if (_abschnitt.Nacht)
            {
                // roter Schein dahinter: der dunkle Koerper hebt sich vom dunklen Wasser ab
                Licht(new Vector3(m.X, m.Y, -1.2f), Color.FromHtml("#ff5a40"), 4.6f, 0.6f);
            }
            _scharen["mine"].Dazu(new Transform3D(new Basis(Vector3.Back, (Mathf.Sin(_zeit * 0.8f) * 0.15f) + (m.Geflogen * 7f)), new Vector3(m.X, m.Y, 0)), Colors.White);
            if (Mathf.PosMod(_zeit, 1f) < 0.35f)
            {
                Licht(new Vector3(m.X + 0.3f, m.Y + 0.15f, 0.7f), Color.FromHtml("#ff3b2e"), 1.3f, 0.7f);
            }
        }
        foreach (var n in r.Netze.Where(n => Sichtbar(r, n.X)))
        {
            // zerschnitten sinkt es zusammengefallen hinter das Kabel und bleibt dort liegen
            var fall = Mathf.Min(1f, n.Sinkt / 1.6f);
            var boden = _abschnitt.KabelHoehe(n.X);
            var ruck = r.AmNetz == n || r.ImNetz == n ? Mathf.Sin(_zeit * 23f) * 0.035f : 0f;
            var dreh = new Basis(Vector3.Up, (Mathf.Sin(n.X) * 0.25f) + ruck) * new Basis(Vector3.Back, (Mathf.Sin((_zeit * 0.7f) + n.X) * 0.05f * (1 - fall)) + (fall * 0.12f));
            _scharen["netz"].Dazu(new Transform3D(dreh.ScaledLocal(new Vector3(1, 1 - (0.86f * fall), 1)), new Vector3(n.X, Mathf.Lerp(n.Y, boden + 0.1f, fall * fall), -2.4f * fall)), Colors.White);
        }
        _ankerPunkte.Clear();
        foreach (var a in r.AlleAnker.Where(a => a.Zustand is not (AnkerZustand.Wartet or AnkerZustand.Weg) && Mathf.Abs(a.X - Mitte(r)) < _halb + 14f))
        {
            AnkerZeigen(r, a);
        }
        foreach (var k in r.Kisten.Where(k => !k.Weg && Sichtbar(r, k.X)))
        {
            _scharen["kiste"].Dazu(new Transform3D(new Basis(Vector3.Up, 0.4f + (Mathf.Sin(_zeit * 0.6f) * 0.4f)), new Vector3(k.X, k.Y + (Mathf.Sin(_zeit + k.X) * 0.15f), 0)), Colors.White);
        }
    }

    /// <summary>
    /// Solange eine Mine am Arm haengt: Wurflinie, Zielmarke und Reichweite des Knalls, gerechnet von den Regeln selbst. Orange heisst, der Knall trifft
    /// dort jemanden. Nach dem Wurf bleibt die Marke stehen, bis die Mine ankommt. Alles aus Punkten der Schar der Blasen, ohne eigenen Zeichenaufruf.
    /// </summary>
    private void WurfZeigen(Regeln r, (float X, float Y)? ziel)
    {
        const int Linie = 12, Marke = 14, Rand = 30;
        var wuerfe = r.Minen.Where(m => m.Zustand == MinenZustand.Fliegt).Select(m => (m.Wurf, Ab: m.Geflogen));
        foreach (var (wurf, ab) in r.AmArm is { } am ? wuerfe.Append((r.WurfPlanen(am, ziel).Wurf, 0f)) : wuerfe)
        {
            var farbe = r.Trifft(wurf.Ziel.X, wurf.Ziel.Y) ? new Color(1.05f, 0.55f, 0.12f, 1.6f) : new Color(1f, 1f, 1f, 1.2f);
            for (var i = 1; i <= Linie; i++)
            {
                var t = (i - 0.5f) / Linie;
                if (t > ab)
                {
                    var (x, y) = wurf.Ort(t);
                    Punkt(new Vector3(x, y, 0.9f), 0.085f + (0.05f * t));
                }
            }
            var mitte = new Vector3(wurf.Ziel.X, wurf.Ziel.Y, 0.9f);
            Punkt(mitte, 0.15f);
            Kreis(Marke, 0.5f + (0.05f * Mathf.Sin(_zeit * 7f)), 0.11f, 0);
            Kreis(Rand, r.KnallWeite, 0.075f, _zeit * 0.25f);

            void Kreis(int zahl, float radius, float dick, float dreh)
            {
                for (var i = 0; i < zahl; i++)
                {
                    var w = dreh + (i * Mathf.Tau / zahl);
                    Punkt(mitte + (new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0) * radius), dick);
                }
            }

            void Punkt(Vector3 ort, float dick) => _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * dick), ort), farbe);
        }
    }

    /// <summary>Der Schleppanker mit seiner Kette bis ueber den Bildrand. Reisst sie, faellt er hinter das Kabel, und das Schiff nimmt den Rest der Kette mit.</summary>
    private void AnkerZeigen(Regeln r, Anker a)
    {
        const int Kette = 14;
        const float Liegt = -1.32f, Hinten = -3.4f;
        var gefallen = a.Zustand == AnkerZustand.Gefallen;
        var fall = gefallen ? Mathf.Min(1f, a.Uhr / 1.1f) : 0f;
        fall *= fall;
        var fuss = new Vector3(a.X, _abschnitt.KabelHoehe(a.X) + a.Hoch, 0);
        var ringMitte = fuss + new Vector3(0, Anker.RingHoch, 0);
        var ruck = a.Zustand switch { AnkerZustand.Warnt => Mathf.Sin(_zeit * 31f) * 0.05f, AnkerZustand.Schleift => Mathf.Sin(_zeit * 19f) * 0.03f, _ => Mathf.Sin(_zeit * 1.3f) * 0.05f };
        // beim Schleifen haengt der Fuss dem Ring hinterher
        var schraeg = a.Zustand switch { AnkerZustand.Schleift => Mathf.Min(1f, a.Uhr * 4f), AnkerZustand.Gefallen or AnkerZustand.Hebt => Mathf.Max(0f, 1f - (a.Hoch / r.Werte.AnkerHoch * 3f)), _ => 0f };
        // haengend dreht er sich um seinen Ring, liegend ruht er auf dem Boden
        var haengt = new Transform3D(new Basis(Vector3.Back, ruck + (0.12f * schraeg)), ringMitte).TranslatedLocal(new Vector3(0, -Anker.RingHoch, 0));
        var boden = new Transform3D(new Basis(Vector3.Up, 0.35f) * new Basis(Vector3.Back, Liegt), new Vector3(a.X, _kabel.Boden(a.X, Hinten) + 0.9f, Hinten));
        var ort = gefallen ? haengt.InterpolateWith(boden, fall) : haengt;
        _scharen["anker"].Dazu(ort, Colors.White);
        for (var i = 0; i < Kette; i++)
        {
            var glied = a.Glieder.FirstOrDefault(g => g.Platz == i);
            var (x, y) = r.GliedOrt(a, i);
            var mitte = new Vector3(x, y, 0);
            var dreh = new Basis(Vector3.Back, -Anker.Neigung + (ruck * 0.6f * Mathf.Sin(i * 1.7f)));
            if (gefallen && i >= a.RissPlatz)
            {
                // das lose Ende schnellt hoch
                mitte += new Vector3(a.Uhr * (r.Tempo + 2f), a.Uhr * a.Uhr * 9f, 0);
                dreh = new Basis(Vector3.Back, Mathf.Sin((a.Uhr * 9f) - (i * 0.8f)) * 0.5f) * dreh;
            }
            else if (gefallen)
            {
                var unten = boden * new Vector3(Mathf.Sin(i * 1.9f) * 0.35f, Anker.RingHoch + Anker.ErstesGlied + (i * Anker.GliedAbstand), 0);
                unten.Y = _kabel.Boden(unten.X, unten.Z) + 0.15f;
                mitte = mitte.Lerp(unten, fall);
                dreh = new Basis(dreh.GetRotationQuaternion().Slerp(new Basis(Vector3.Back, -1.5f).GetRotationQuaternion(), fall));
            }
            if (mitte.Y > 19f)
            {
                continue;
            }
            if (!gefallen)
            {
                _ankerPunkte.Add(mitte);
                _ankerPunkte.Add(mitte + new Vector3(Mathf.Sin(Anker.Neigung), Mathf.Cos(Anker.Neigung), 0) * (Anker.GliedAbstand / 2));
            }
            // jedes zweite Glied steht quer, gelbe zeigen immer ihre breite Seite
            var lage = new Transform3D(dreh * new Basis(Vector3.Up, glied is null ? (i % 2 == 0 ? 0.25f : 1.3f) : 0f), mitte);
            if (glied is null)
            {
                _scharen["glied"].Dazu(lage, new Color(Ketteneisen, 0f));
            }
            else if (glied.Auf)
            {
                _scharen["glied_auf"].Dazu(lage, new Color(Color.FromHtml("#b98a2c"), 0f));
            }
            else
            {
                // mit jedem Treffer roter und unruhiger
                var wund = (float)glied.Treffer / r.Werte.GliedTreffer;
                _scharen["glied"].Dazu(lage.ScaledLocal(Vector3.One * (1.12f + (0.05f * Mathf.Sin(_zeit * (4f + (wund * 24f)))))), new Color(Color.FromHtml("#ffc21f").Lerp(Color.FromHtml("#ff6a1f"), wund), 0.35f));
                if (r.Erreichbar(a, glied))
                {
                    Licht(mitte + (Vector3.Forward * 0.5f), Color.FromHtml("#ffd34a"), 3.4f, 0.4f + (0.15f * Mathf.Sin(_zeit * 6f)), ohneKern: true);
                }
            }
        }
        if (a.Zustand == AnkerZustand.Warnt)
        {
            // hier setzt er gleich auf
            Licht(new Vector3(a.X, _abschnitt.KabelHoehe(a.X) + 0.2f, 0.7f), Color.FromHtml("#ff7a3a"), 5f, 0.35f + (0.35f * Mathf.Abs(Mathf.Sin(_zeit * 11f))), ohneKern: true);
        }
        if (a.Zustand == AnkerZustand.Schleift || (gefallen && a.Uhr is > 0.9f and < 1.9f))
        {
            // aufgewuehlter Sand, in der Schar der Felsen
            var ab = gefallen ? new Vector3(a.X, _kabel.Boden(a.X, Hinten), Hinten) : new Vector3(a.X, _abschnitt.KabelHoehe(a.X) - 0.2f, 0);
            for (var i = 0; i < 12; i++)
            {
                var t = Mathf.PosMod((_zeit * 1.4f) + (i * 0.381f), 1f);
                var s = Mathf.PosMod(Mathf.Sin(i * 78.2f) * 43.7f, 1f);
                var wohin = new Vector3(((s * 4.4f) - 2.2f) * (0.6f + (t * 0.7f)) - (t * 0.9f), Mathf.Sin(t * Mathf.Pi) * (0.5f + (s * 1.1f)), (Mathf.PosMod(s * 7f, 1f) * 1.8f) - 0.6f);
                _scharen["fels"].Dazu(new Transform3D(new Basis(Vector3.Back, (t * 5f) + i).Scaled(Vector3.One * (0.16f + (0.3f * Mathf.PosMod(s * 3.3f, 1f))) * (1f - (t * 0.5f))), ab + wohin), Sandbrocken);
            }
        }
    }

    private static float Mitte(Regeln r) => (r.Links + r.Rechts) / 2;

    private bool Sichtbar(Regeln r, float x) => Mathf.Abs(x - Mitte(r)) < _halb + 3f;

    // ---------- Kurze Lichter ----------

    public void Aufblitzen(Meldung m)
    {
        var ort = new Vector3(m.X, m.Y, 0.5f);
        switch (m.Art)
        {
            case Ereignis.Geflickt: _lichter.Add(new Blitzlicht(ort, Signallicht, 6f, 0.5f, true)); break;
            case Ereignis.SignalDurch: _lichter.Add(new Blitzlicht(ort, Signallicht, 8f, 0.45f, false)); break;
            case Ereignis.BalkenWeg: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ff4a30"), 9f, 0.7f, true)); break;
            case Ereignis.MineKnall: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffb040"), 9f, 0.6f, true)); break;
            case Ereignis.Kiste: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffe27a"), 5f, 0.5f, true)); break;
            case Ereignis.NetzWeg: _lichter.Add(new Blitzlicht(ort + Vector3.Back, Signallicht, 5f, 0.4f, true)); break;
            case Ereignis.Entdeckt: _lichter.Add(new Blitzlicht(ort + (Vector3.Back * 1.4f), Signallicht, 7f, 0.5f, false)); break;
            case Ereignis.KrabbeGetroffen: _lichter.Add(new Blitzlicht(ort + (Vector3.Up * 0.5f), Signallicht, 3.4f, 0.25f, false)); break;
            case Ereignis.AnkerSchlag: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffd9a0"), 7f, 0.35f, true)); break;
            case Ereignis.AnkerAbprall: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#dfe6ee"), 2.2f, 0.2f, false)); break;
            case Ereignis.GliedGetroffen: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffd34a"), 3.6f, 0.25f, false)); break;
            case Ereignis.GliedAuf: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffc030"), 7f, 0.6f, true)); break;
            case Ereignis.Notgeflickt: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#8dffb0"), 8f, 0.7f, true)); break;
            case Ereignis.GegnerWeg: _lichter.Add(new Blitzlicht(ort, Signallicht, 4f, 0.3f, true)); break;
            case Ereignis.GreiferVerheddert: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffb040"), 3.4f, 0.3f, false)); break;
            case Ereignis.EndeFrei: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffd34a"), 7f, 0.5f, true)); break;
            case Ereignis.KabelGezogen: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffd34a"), 9f, 0.6f, true)); break;
            case Ereignis.KnaeuelWeg: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffb040"), 16f, 1f, true)); break;
            case Ereignis.NeuerBruch: _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ff7a3a"), 5f, 0.4f, true)); break;
            case Ereignis.SaeuleSchlag when m.Text != "fern": _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#ffe2b0"), 5f, 0.35f, true)); break;
            case Ereignis.SiegelGetroffen: _lichter.Add(new Blitzlicht(ort + Vector3.Back, Color.FromHtml("#ffd34a"), 3.6f, 0.25f, false)); break;
            case Ereignis.SiegelAuf: _lichter.Add(new Blitzlicht(ort + Vector3.Back, Color.FromHtml("#ffc030"), 7f, 0.6f, true)); break;
            case Ereignis.SpiegelGedreht: _lichter.Add(new Blitzlicht(ort, Sonnenlicht, 5f, 0.5f, false)); break;
            case Ereignis.KernGegriffen: _lichter.Add(new Blitzlicht(ort + (Vector3.Back * 2f), Color.FromHtml("#ffd34a"), 5f, 0.4f, true)); break;
            case Ereignis.SchlotZu: _schlotZu.Add((m.X, m.Y, _zeit)); break;
            case Ereignis.FingerZurueck: FingerZerspringt(m.X); _lichter.Add(new Blitzlicht(ort, Color.FromHtml("#e6f6ff"), 4f, 0.35f, true)); break;
        }
    }

    private void Licht(Vector3 ort, Color farbe, float groesse, float staerke, bool ohneKern = false) =>
        _scharen["licht"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * groesse), ort), new Color(farbe, Mathf.Clamp(staerke, 0f, 1f)), new Color(0, ohneKern ? 1 : 0, 0, 0));

    private void LichterZeigen(float dt)
    {
        foreach (var l in _lichter)
        {
            l.Alter += dt;
            var t = Mathf.Min(1f, l.Alter / l.Dauer);
            Licht(l.Ort, l.Farbe, l.Groesse * (0.5f + (0.5f * t)), 1f - t);
            for (var i = 0; i < 8 && l.Funken; i++)
            {
                var w = i * Mathf.Tau / 8;
                _scharen["funke"].Dazu(new Transform3D(new Basis(Vector3.Back, w).Scaled(Vector3.One * 0.2f * (1 - t)), l.Ort + (new Vector3(Mathf.Cos(w), Mathf.Sin(w) + 0.3f, 0) * t * 1.8f)), Colors.White);
            }
        }
        _lichter.RemoveAll(l => l.Alter >= l.Dauer);
    }
}
