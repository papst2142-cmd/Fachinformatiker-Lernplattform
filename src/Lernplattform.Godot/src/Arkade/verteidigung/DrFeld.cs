using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Zeigt den Spielstand eines <see cref="DrSim"/> auf der Karte: Tuerme, Wesen und Kommandant. Aendert nie etwas am Spielstand.</summary>
public sealed partial class DrFeld : Node3D
{
    /// <summary>Darueber zeigt das Feld alle Wesen in der fernen Fassung, damit jedes Bild unter der Grenze von 80 000 Dreiecken bleibt.</summary>
    public const int WesenObergrenze = 18_000;
    public const float DracheGroesse = 0.9f;
    private const float Flughoehe = 2.4f;
    private const float Naehe = 4.5f;   // so nah an einem Wesen setzt sich der Drache nicht: er schwebt darueber

    private readonly DrSim _sim;
    private readonly DrTuermeNetz _tuerme;
    private readonly DrWesenNetz[] _wesen;
    private readonly MeshInstance3D _drache;
    private readonly ShaderMaterial _dracheMaterial = DrBild.Shader("drache");
    private readonly DrGeschosse _geschosse;
    private readonly (Mesh Netz, Vector3 Maul) _sitzt;
    private readonly (Mesh Netz, Vector3 Maul) _fliegt;
    private Vector3 _maul;
    private float _hoch;
    private float _blick;
    private float _fluegel;

    public DrFeld(DrBild bild, DrSim sim, string drache, ArkadeGrafik grafik)
    {
        _sim = sim;
        _tuerme = new DrTuermeNetz(bild);
        AddChild(_tuerme);
        _wesen = [.. Enumerable.Range(0, sim.Mission.Wellen).SelectMany(w => sim.Werte.Welle(sim.Mission, w)).Select(g => g.Art).Distinct().Select(a => new DrWesenNetz(bild, a, sim.Werte.Wesen[a].Unsichtbar))];
        foreach (var w in _wesen)
        {
            AddChild(w);
        }
        _sitzt = MitMaul(bild.Modell($"drache_{drache}_sitzt"));
        _fliegt = MitMaul(bild.Modell($"drache_{drache}_fliegt"));
        _drache = new MeshInstance3D { MaterialOverride = _dracheMaterial };
        AddChild(_drache);
        _geschosse = new DrGeschosse(sim, this, grafik);
        AddChild(_geschosse);
        _blick = Winkel(sim.DracheBlick);
    }

    public Vector3 DracheOrt => _drache.Position;

    /// <summary>Von hier kommt der Atem des Drachen.</summary>
    public Vector3 DracheMaul => _drache.Transform * _maul;

    /// <summary>Teile im letzten Bild (Proben).</summary>
    public (int Fest, int Weich) Effekte => _geschosse.Anzahl;

    public void Vorfall(DrEreignis e) => _geschosse.Vorfall(e);

    public Vector3 Muendung(int sockel) => _tuerme.Muendung(sockel);

    /// <summary>Die Drachen blicken nach -Z: das Maul ist die vorderste Stelle des Netzes.</summary>
    private static (Mesh Netz, Vector3 Maul) MitMaul(Mesh netz)
    {
        var ecken = netz.GetFaces();
        var vorn = ecken.Min(e => e.Z);
        var maul = ecken.Where(e => e.Z < vorn + 0.12f).ToArray();
        return (netz, maul.Aggregate(Vector3.Zero, (a, b) => a + b) / maul.Length);
    }

    private static float Winkel(Vector2 blick) => Mathf.Atan2(-blick.X, -blick.Y);

    /// <summary><paramref name="anteil"/> = wie weit das Bild zwischen den letzten beiden Schritten liegt (0 bis 1), <paramref name="dauer"/> = Spielsekunden seit dem letzten Bild, <paramref name="blick"/> = Blickrichtung der Kamera.</summary>
    public void Zeigen(float anteil, float dauer, Vector3 blick)
    {
        _tuerme.Zeigen(_sim.Tuerme, dauer);
        var fern = _wesen.Sum(w => w.Dreiecke(_sim.Wesen)) > WesenObergrenze;
        foreach (var w in _wesen)
        {
            w.Zeigen(_sim, anteil, fern);
        }
        Drache(anteil, dauer);
        _geschosse.Zeigen(anteil, dauer, blick);
    }

    private void Drache(float anteil, float dauer)
    {
        _hoch = Mathf.MoveToward(_hoch, _sim.DracheFliegt || _sim.Wesen.Any(w => w.Ort.DistanceTo(_sim.DracheOrt) < Naehe) ? 1 : 0, dauer * 3);
        _blick = Mathf.RotateToward(_blick, Winkel(_sim.DracheBlick), dauer * 10);
        var luft = _hoch > 0.05f;
        _fluegel += dauer * 9;
        var p = _sim.DracheOrtVor.Lerp(_sim.DracheOrt, anteil);
        (_drache.Mesh, _maul) = luft ? _fliegt : _sitzt;
        _drache.Transform = new Transform3D(new Basis(Vector3.Up, _blick).Scaled(Vector3.One * DracheGroesse),
            _sim.Karte.Stand(p, 0.05f + (_hoch * (Flughoehe + (0.12f * Mathf.Sin(_fluegel))))));
        _dracheMaterial.SetShaderParameter("schlag", luft ? Mathf.Sin(_fluegel) * 1.3f : 0);
    }
}
