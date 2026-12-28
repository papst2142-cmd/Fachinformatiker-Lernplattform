using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Alle Wesen einer Art als ein MultiMesh (ein Zeichenaufruf), dazu eines aus der groben Fassung nur fuer den Schatten. Die Laufbewegung
/// spielt der Shader ab, und zwar nach dem Weg und nicht nach der Zeit: so stehen die Fuesse beim Auftreten fest auf dem Boden. Getarnte Wesen sind durchsichtig und werfen keinen Schatten.
/// </summary>
public sealed partial class DrWesenNetz : Node3D
{
    public const float Groesse = 1.3f;
    private const int Zahlen = 16;               // je Wesen: 12 fuer die Lage, 4 fuer den Shader
    private const float Verborgen = 0.35f;       // Deckung, solange kein Wachposten den Schleicher enthuellt

    private readonly bool _getarnt;
    private readonly ShaderMaterial _haut;
    private readonly Mesh _voll;
    private readonly Mesh _fern;
    private readonly MultiMesh _wesen;
    private readonly MultiMesh? _schatten;
    private readonly MultiMeshInstance3D _bildKnoten;
    private readonly MultiMeshInstance3D? _schattenKnoten;
    private readonly int _dreieckeVoll;
    private readonly float _umlauf;              // Meter je Umlauf der Laufbewegung
    private float[] _puffer = [];

    public DrWesenNetz(DrBild bild, string art, bool getarnt)
    {
        _getarnt = getarnt;
        Art = art;
        _voll = bild.Modell($"wesen_{art}");
        _fern = bild.Modell($"wesen_{art}_fern");
        _umlauf = Umlauf(art);
        _dreieckeVoll = _voll.GetFaces().Length / 3;
        _haut = DrBild.Haut(art, getarnt);
        _wesen = Neu(_voll);
        AddChild(_bildKnoten = new MultiMeshInstance3D { Multimesh = _wesen, MaterialOverride = _haut, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (!getarnt)
        {
            _schatten = Neu(bild.Modell($"wesen_{art}_grob"));
            AddChild(_schattenKnoten = new MultiMeshInstance3D { Multimesh = _schatten, MaterialOverride = DrBild.SchattenHaut(art), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
        }
    }

    public string Art { get; }

    /// <summary>Weg in Metern, den ein Wesen je Umlauf seiner Laufbewegung zuruecklegt.</summary>
    public static float Umlauf(string art) => DrBild.Lesen("modelle.json")[$"wesen_{art}"].AsGodotDictionary()["umlauf"].AsSingle() * Groesse;

    private static MultiMesh Neu(Mesh netz) => new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = netz };

    /// <summary>Dreiecke dieser Wesen in der vollen Fassung.</summary>
    public int Dreiecke(IEnumerable<DrWesen> alle) => _dreieckeVoll * alle.Count(w => w.Art == Art);

    public void Zeigen(DrSim sim, float anteil, bool fern)
    {
        var liste = sim.Wesen.Where(w => w.Art == Art && w.Da).ToArray();
        if (liste.Length * Zahlen > _puffer.Length)
        {
            var platz = Math.Max(16, liste.Length * 2);
            _puffer = new float[platz * Zahlen];
            _wesen.InstanceCount = platz;
            if (_schatten is not null)
            {
                _schatten.InstanceCount = platz;
            }
        }
        for (var i = 0; i < liste.Length; i++)
        {
            var w = liste[i];
            var meter = Mathf.Lerp(w.MeterVor, w.Meter, anteil);
            var (p, r) = w.Lage(meter);
            var vorn = sim.Karte.Hoehe(p + (r * 0.5f));
            var hinten = sim.Karte.Hoehe(p - (r * 0.5f));
            // am Hang neigt sich der Koerper mit
            var z = -new Vector3(r.X, vorn - hinten, r.Y).Normalized();
            var x = Vector3.Up.Cross(z).Normalized();
            var b = new Basis(x, z.Cross(x), z).Scaled(Vector3.One * Groesse);
            var o = new Vector3(p.X, Math.Max((vorn + hinten) / 2, sim.Karte.Hoehe(p)), p.Y);
            var gift = w.VergiftetBis > sim.Zeit ? 1 : 0;
            var treffer = Mathf.Clamp(1 - ((sim.Zeit - w.GetroffenAb) / 0.15f), 0, 1);
            ReadOnlySpan<float> werte =
            [
                b.X.X, b.Y.X, b.Z.X, o.X, b.X.Y, b.Y.Y, b.Z.Y, o.Y, b.X.Z, b.Y.Z, b.Z.Z, o.Z,
                (meter / _umlauf) + (w.Nr * 0.382f), gift, treffer, !_getarnt || w.Sichtbar ? 1 : Verborgen,
            ];
            werte.CopyTo(_puffer.AsSpan(i * Zahlen));
        }
        _wesen.Mesh = fern ? _fern : _voll;
        Setzen(_wesen, liste.Length);
        if (_schatten is not null)
        {
            Setzen(_schatten, liste.Length);
        }
    }

    /// <summary>Wo gerade Giftnebel steht: darin sind die Wesen verschleiert, aber als Umriss zu erkennen.</summary>
    public void Nebel(Vector4[] orte, int zahl)
    {
        _haut.SetShaderParameter("nebel_ort", orte);
        _haut.SetShaderParameter("nebel_zahl", zahl);
    }

    public void OhneUmrissFuerProbe(bool ohne) => _bildKnoten.MaterialOverride = ohne ? DrBild.SchattenHaut(Art) : _haut;

    public void OhneSchattenFuerProbe(bool ohne)
    {
        if (_schattenKnoten is not null)
        {
            _schattenKnoten.Visible = !ohne;
        }
    }

    private void Setzen(MultiMesh m, int anzahl)
    {
        m.VisibleInstanceCount = anzahl;
        if (anzahl > 0)
        {
            m.Buffer = _puffer;
        }
    }
}
