using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Schlussbild der Reise (Konzept, Abschnitt 3): das Signal laeuft aus dem Meer an Land, und in der Stadt an der Kueste gehen die Lichter an, Haus fuer
/// Haus, zuletzt der Leuchtturm. Gezeichnet mit denselben Mitteln wie die Meereswelt, eine Handvoll Zeichenaufrufe. Je Meer ein eigener Schluss
/// (Weisung ARK-23, Frage 3a): nach 10 die Kuestenstadt, nach 20 die Vulkaninsel (Dorf und Erdwaerme-Kraftwerk, zuletzt glueht der Krater auf), nach 30 die
/// Stadt mit dem Rechenzentrum am Ufer, das zuerst hochfaehrt, nach 40 (Weisung ARK-88) der grosse Abschluss: der Waechter steht friedlich im Hafen, hebt die
/// Hand, und von ihr springt das Signal in Boegen zu allen Staedten am Horizont.
/// </summary>
public sealed partial class Kueste : Node3D
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/";
    /// <summary>Sekunden: das Signal ist an Land, die letzte Lampe ist an, die Tafel darf kommen.</summary>
    private const float AnLand = 3.2f, AllesAn = 8f;
    public const float Dauer = 10f;

    private static readonly Color Himmel = Color.FromHtml("#0c1d3c"), Signalblau = Color.FromHtml("#2fe0fa"), Dunkel = Color.FromHtml("#20303c"), Warm = Color.FromHtml("#ffc861");
    private static readonly string[] Waende = ["#c9b89c", "#b98f7d", "#9fb0b8", "#c4a87a", "#a9b59c", "#b8a4b4"];
    // der Weg des Kabels: aus dem Meer ueber den Strand zur Station in der Mitte
    private static readonly Vector3[] WegKueste = [new(-15, 0.05f, 9), new(-9.5f, 0.05f, 6.2f), new(-5, 0.05f, 4.4f), new(-1.8f, 0.12f, 2.6f), new(0, 0.62f, 0.4f), new(0, 1.05f, -1.4f)];
    // auf der Insel: ueber den Strand (1,1 m hoch) durchs Dorf zum Kraftwerk
    private static readonly Vector3[] WegInsel = [new(-17, 0.05f, 11), new(-13, 0.6f, 9.3f), new(-9, 1.17f, 6.5f), new(-3, 1.17f, 4), new(3, 1.17f, 1), new(6.5f, 1.17f, -3), new(7.5f, 1.4f, -5.6f)];
    private static readonly Vector3 Turmlicht = new(-15.2f, 8.75f, -7);

    private readonly Dictionary<string, Schar> _scharen = [];
    private readonly List<(Transform3D Ort, Color Farbe)> _haeuser = [];
    /// <summary>Fenster und Strassenlampen mit der Sekunde, in der sie angehen.</summary>
    private readonly List<(Transform3D Ort, float An, bool Lampe)> _lichter = [];
    private readonly List<(Vector3 Ort, float Gross)> _sterne = [];
    private readonly Camera3D _kamera = new() { Fov = 40 };
    private readonly string _art;
    private int _angegangen;

    /// <param name="landschaft">Landschaft des letzten Abschnitts: <c>feuergrund</c> = Vulkaninsel, <c>hafen</c> = Stadt mit Rechenzentrum, <c>stadt</c> = Waechter im Hafen und das ganze Netz, sonst Kuestenstadt.</param>
    public Kueste(string landschaft = "kueste") => _art = landschaft switch { "feuergrund" => "insel", "hafen" => "stadt", "stadt" => "netz", _ => "kueste" };

    private bool Insel => _art == "insel";
    private Vector3[] Weg => Insel ? WegInsel : WegKueste;

    public float Zeit { get; private set; }

    /// <summary>Wieder ist ein Teil der Stadt hell geworden (fuer den Ton).</summary>
    public event Action? Heller;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Himmel,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Color.FromHtml("#8fb0dc"), AmbientLightEnergy = 0.42f,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = Himmel, FogDepthBegin = 24, FogDepthEnd = 90, FogDensity = 1,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, 28, 0), LightColor = Color.FromHtml("#a9c8ff"), LightEnergy = 0.35f, ShadowEnabled = false });
        AddChild(_kamera);
        _kamera.MakeCurrent();
        var stoff = ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Halten(GD.Load<Shader>(Ordner + "stoffe/stoff.gdshader")) });
        AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + (Insel ? "modelle/insel.res" : "modelle/kueste.res"))), MaterialOverride = stoff });
        if (Netz)
        {
            WaechterBauen(stoff);
        }
        if (_art is "insel" or "stadt")
        {
            // nach 20 das Kraftwerk im Dorf, nach 30 das Rechenzentrum hinter der Landestation (je ein Aufruf)
            AddChild(new MeshInstance3D
            {
                Mesh = ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + (Insel ? "modelle/kraftwerk.res" : "modelle/rechenzentrum_land.res"))), MaterialOverride = stoff,
                Position = Insel ? RechtsImDorf : HinterDerStation, Scale = Insel ? Vector3.One * 1.4f : Vector3.One,
            });
        }
        _scharen["haus"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/haus.res")), stoff, 40);
        _scharen["funke"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/funke.res")), stoff, 400);
        // die weisse Muffe nimmt jede Farbe an, daraus ist hier das Kabel
        _scharen["muffe"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/muffe.res")), stoff, 90);
        _scharen["blase"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/blase.res")), stoff, Netz ? 480 : 90);
        _scharen["licht"] = new Schar(ArkadeFesthalten.Halten(new QuadMesh { Size = Vector2.One }), ArkadeFesthalten.Halten(new ShaderMaterial { Shader = ArkadeFesthalten.Halten(GD.Load<Shader>(Ordner + "stoffe/licht.gdshader")) }), 60, mitForm: true);
        foreach (var s in _scharen.Values)
        {
            AddChild(s);
        }
        StadtBauen();
    }

    private static readonly Vector3 RechtsImDorf = new(7.5f, 1.1f, -7.5f), HinterDerStation = new(0, 1.1f, -5f), Krater = new(6, 11.5f, -26);

    private void StadtBauen()
    {
        var z = new Random(7);
        // drei Reihen, jede hoeher am Hang; in der Mitte vorn steht die Landestation. Auf der Insel ein flaches Dorf aus zwei kurzen Reihen.
        var reihen = Insel ? new[] { (0, -4.6f, 1.1f, 5), (1, -9.6f, 1.1f, 4) } : new[] { (0, -4.2f, 1.1f, 9), (1, -8.8f, 2.5f, 11), (2, -13.6f, 4.1f, 12) };
        if (_art == "stadt")
        {
            // das Rechenzentrum faehrt zuerst hoch: Lampen an seiner Front, gleich wenn das Signal ankommt
            for (var i = 0; i < 6; i++)
            {
                _lichter.Add((new Transform3D(Basis.FromScale(new Vector3(0.6f, 0.34f, 0.06f)), HinterDerStation + new Vector3(-2.3f + (i * 0.92f), 2.1f, 1.53f)), AnLand + 0.1f + (i * 0.12f), false));
                _lichter.Add((new Transform3D(Basis.FromScale(new Vector3(0.6f, 0.34f, 0.06f)), HinterDerStation + new Vector3(-2.3f + (i * 0.92f), 1.2f, 1.53f)), AnLand + 0.2f + (i * 0.12f), false));
            }
        }
        else if (Insel)
        {
            // die Fenster des Kraftwerks zuerst
            for (var i = 0; i < 4; i++)
            {
                _lichter.Add((new Transform3D(Basis.FromScale(new Vector3(0.5f, 0.45f, 0.06f)), RechtsImDorf + new Vector3(-1.6f + (i * 1.05f), 1.6f, 1.7f)), AnLand + 0.1f + (i * 0.15f), false));
            }
        }
        foreach (var (reihe, tiefe, hoch, zahl) in reihen)
        {
            for (var i = 0; i < zahl; i++)
            {
                var x = ((i - ((zahl - 1) / 2f)) * 3.15f) + ((z.NextSingle() - 0.5f) * 0.7f) - (Insel ? 3f : 0f);
                if (reihe == 0 && Mathf.Abs(x) < (_art == "stadt" ? 4f : 1.4f))
                {
                    continue;
                }
                if (Insel && Mathf.Abs(x - RechtsImDorf.X) < 3.6f)
                {
                    continue;
                }
                var gross = new Vector3(1.9f + (z.NextSingle() * 0.5f), 1.5f + (z.NextSingle() * 1.3f), 1.8f);
                var ort = new Vector3(x, hoch, tiefe + ((z.NextSingle() - 0.5f) * 0.8f));
                _haeuser.Add((new Transform3D(Basis.FromScale(gross), ort), Color.FromHtml(Waende[z.Next(Waende.Length)])));
                // je weiter weg von der Station, desto spaeter
                var an = AnLand + 0.3f + ((AllesAn - AnLand - 1f) * Mathf.Min(1, (new Vector2(x, (tiefe + 4) * 1.2f).Length() / 19f) + (z.NextSingle() * 0.06f)));
                var stock = gross.Y > 2.1f ? 2 : 1;
                for (var h = 0; h < stock; h++)
                {
                    for (var f = -1; f <= 1; f += 2)
                    {
                        if (z.Next(7) > 0)
                        {
                            _lichter.Add((new Transform3D(Basis.FromScale(new Vector3(0.42f, 0.5f, 0.06f)), ort + new Vector3(f * gross.X * 0.24f, gross.Y * (stock == 1 ? 0.5f : 0.28f + (h * 0.42f)), gross.Z / 2)), an + (z.NextSingle() * 0.4f), false));
                        }
                    }
                }
            }
        }
        // Lampen an der Uferstrasse, von der Station nach beiden Seiten
        for (var i = Insel ? -4 : -6; i <= (Insel ? 4 : 6); i++)
        {
            _lichter.Add((new Transform3D(Basis.FromScale(new Vector3(0.09f, 1.5f, 0.09f)), new Vector3((i * 2.3f) + 1.15f, 1.75f, -2.1f)), AnLand + (Mathf.Abs(i + 0.5f) * 0.3f), true));
        }
        _lichter.Sort((a, b) => a.An.CompareTo(b.An));
        for (var i = 0; i < 70; i++)
        {
            _sterne.Add((new Vector3((z.NextSingle() - 0.5f) * 74, 12f + (z.NextSingle() * 20), -34), 0.05f + (z.NextSingle() * z.NextSingle() * 0.12f)));
        }
    }

    private Vector3 AmKabel(float t)
    {
        var s = Mathf.Clamp(t, 0, 1) * (Weg.Length - 1);
        var i = Math.Min((int)s, Weg.Length - 2);
        return Weg[i].Lerp(Weg[i + 1], s - i);
    }

    /// <summary>Gleich ans Ende: alles leuchtet.</summary>
    public void Vorspringen() => Zeit = Mathf.Max(Zeit, Dauer);

    public override void _Process(double delta)
    {
        Zeit += (float)Math.Min(delta, 0.1);
        foreach (var s in _scharen.Values)
        {
            s.Leeren();
        }
        // die Kamera steigt langsam mit dem Licht den Hang hinauf
        var fahrt = Mathf.SmoothStep(0, AllesAn, Zeit);
        _kamera.LookAtFromPosition(new Vector3(Mathf.Lerp(-3f, 0, fahrt), Mathf.Lerp(3.6f, 7.2f, fahrt), Mathf.Lerp(19, 27, fahrt)), new Vector3(Mathf.Lerp(-2.4f, 0, fahrt), Mathf.Lerp(2.4f, 4.4f, fahrt), -4));
        foreach (var (ort, farbe) in _haeuser)
        {
            _scharen["haus"].Dazu(ort, farbe);
        }
        foreach (var (ort, gross) in _sterne)
        {
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * gross), ort), new Color(1, 1, 1, 1.5f));
        }

        const int Stuecke = 90;
        var signal = Zeit / AnLand;
        for (var i = 0; i < Stuecke; i++)
        {
            var (a, b) = (AmKabel(i / (float)Stuecke), AmKabel((i + 1.15f) / Stuecke));
            var an = (i + 0.5f) / Stuecke < signal;
            var laengs = (b - a).Normalized();
            var quer = Vector3.Up.Cross(laengs).Normalized();
            _scharen["muffe"].Dazu(new Transform3D(new Basis((b - a) / 0.84f, laengs.Cross(quer) * 0.33f, -quer * 0.33f), (a + b) / 2), new Color(an ? Signalblau : Dunkel, an ? 0.9f : 0));
        }
        if (signal < 1)
        {
            // ein Stueck zur Kamera hin, sonst schneidet der Strand den Schein an
            Fleck(AmKabel(signal).MoveToward(_kamera.Position, 2.5f), 3f, new Color(0.75f, 0.95f, 1f, 1));
        }

        var hell = 0;
        foreach (var (ort, ab, lampe) in _lichter)
        {
            var an = Mathf.Clamp((Zeit - ab) * 5f, 0, 1);
            hell += an > 0 ? 1 : 0;
            _scharen["funke"].Dazu(ort, lampe ? new Color(Dunkel, 0) : new Color(Dunkel.Lerp(Warm, an), an));
            if (lampe && an > 0)
            {
                var kopf = ort.Origin + new Vector3(0, 0.85f, 0);
                _scharen["funke"].Dazu(new Transform3D(Basis.FromScale(new Vector3(0.26f, 0.2f, 0.26f)), kopf), new Color(Warm, 1.2f * an));
                Fleck(kopf, 1.9f, new Color(Warm, 0.55f * an));
            }
        }
        if (hell >= _angegangen + 9)
        {
            _angegangen = hell;
            Heller?.Invoke();
        }

        // zuletzt der Leuchtturm: sein Strahl streicht ueber das Meer (auf der Insel glueht statt dessen der Krater auf)
        var turm = Mathf.Clamp((Zeit - AllesAn) * 2f, 0, 1);
        if (Insel)
        {
            var glut = 0.35f + (0.65f * turm);
            Fleck(Krater, 7f + (3f * turm), new Color(1f, 0.48f, 0.16f, glut * (0.85f + (0.15f * Mathf.Sin(Zeit * 3f)))));
        }
        else if (turm > 0)
        {
            Fleck(Turmlicht, 5f, new Color(1f, 0.93f, 0.7f, turm));
            var winkel = (Zeit - AllesAn) * 0.7f;
            foreach (var seite in new[] { 1f, -1f })
            {
                var vor = new Vector3(Mathf.Cos(winkel) * seite, 0.02f, 0) * 26f;
                _scharen["licht"].Dazu(new Transform3D(new Basis(vor, Vector3.Up * 5f, Vector3.Back), Turmlicht + (vor / 2)), new Color(1f, 0.93f, 0.7f, 0.34f * turm * Mathf.Abs(Mathf.Cos(winkel))), new Color(1, 0, 0, 0));
            }
        }
        if (Netz)
        {
            NetzZeigen();
        }
        foreach (var s in _scharen.Values)
        {
            s.Fertig();
        }
    }

    private void Fleck(Vector3 ort, float gross, Color farbe) => _scharen["licht"].Dazu(new Transform3D(_kamera.Basis * Basis.FromScale(Vector3.One * gross), ort), farbe);
}
