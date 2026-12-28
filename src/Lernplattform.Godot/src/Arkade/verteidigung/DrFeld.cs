using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Zeigt den Spielstand eines <see cref="DrSim"/> auf der Karte: Tuerme, Wesen und Kommandant. Aendert nie etwas am Spielstand.</summary>
public sealed partial class DrFeld : Node3D
{
    /// <summary>Darueber zeigt das Feld alle Wesen in der fernen Fassung, damit jedes Bild unter der Grenze von 80 000 Dreiecken bleibt.</summary>
    public const int WesenObergrenze = 18_000;
    public const float DracheGroesse = 0.9f;
    private const float Naehe = 4.5f;   // so nah an einem Wesen setzt sich der Drache nicht: er schwebt darueber
    private const float LandenNach = 0.6f;

    private readonly DrSim _sim;
    private readonly DrTuermeNetz _tuerme;
    private readonly DrWesenNetz[] _wesen;
    private readonly DrDrache _drache;
    private readonly DrGeschosse _geschosse;
    private DrNebel _nebel;
    private float _hoch;
    private float _landenIn;
    private float _blick;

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
        AddChild(_drache = new DrDrache(drache));
        AddChild(_nebel = new DrNebel(sim, DrNebel.Volumen(grafik)));
        _geschosse = new DrGeschosse(sim, this, grafik);
        AddChild(_geschosse);
        _blick = Winkel(sim.DracheBlick);
    }

    /// <summary>Der Giftnebel (Proben).</summary>
    public DrNebel Nebel => _nebel;

    /// <summary>Probe des Giftnebels: nur Tuerme, dazu Wesen (ohne Schatten) und Nebel nach Wahl; null = wieder alles.</summary>
    public void NurFuerProbe(bool? wesen, bool? nebel)
    {
        foreach (var w in _wesen)
        {
            w.Visible = wesen ?? true;
            w.OhneSchattenFuerProbe(wesen is not null);
        }
        _nebel.Visible = nebel ?? true;
        _drache.Visible = _geschosse.Visible = wesen is null;
    }

    /// <summary>Farbprobe: die Ballen des Tablets an derselben Stelle statt des Volumennebels; gibt den bisherigen Nebel zurueck.</summary>
    public DrNebel NebelTauschenFuerProbe(DrNebel neu)
    {
        var alt = _nebel;
        RemoveChild(alt);
        AddChild(_nebel = neu);
        return alt;
    }

    /// <summary>Gegenprobe: die Wesen zeichnen sich wie jedes andere Ding, der Nebel verschluckt sie.</summary>
    public void OhneUmrissFuerProbe(bool ohne) => Array.ForEach(_wesen, w => w.OhneUmrissFuerProbe(ohne));

    public Vector3 DracheOrt => _drache.Position;

    /// <summary>Von hier kommt der Atem des Drachen.</summary>
    public Vector3 DracheMaul => _drache.Transform * _drache.Maul;

    /// <summary>Teile im letzten Bild (Proben).</summary>
    public (int Fest, int Weich) Effekte => _geschosse.Anzahl;

    public void Vorfall(DrEreignis e)
    {
        if (e.Was == DrVorfall.DracheSchiesst)
        {
            _drache.Fauchen();
        }
        _geschosse.Vorfall(e);
    }

    public Vector3 Muendung(int sockel) => _tuerme.Muendung(sockel);

    /// <summary>Von hier einen Schritt in diese Richtung, mit dem Gelaende hinauf oder hinab.</summary>
    private Vector3 AmBoden(Vector2 ort, Vector3 richtung)
    {
        var r = new Vector2(richtung.X, richtung.Z) * 0.8f;
        return _sim.Karte.Stand(ort + r, 0) - _sim.Karte.Stand(ort - r, 0);
    }

    private static float Winkel(Vector2 blick) => Mathf.Atan2(-blick.X, -blick.Y);

    /// <summary><paramref name="anteil"/> = wie weit das Bild zwischen den letzten beiden Schritten liegt (0 bis 1), <paramref name="dauer"/> = Spielsekunden seit dem letzten Bild, <paramref name="blick"/> = Blickrichtung der Kamera.</summary>
    public void Zeigen(float anteil, float dauer, Vector3 blick)
    {
        _tuerme.Zeigen(_sim.Tuerme, dauer);
        var fern = _wesen.Sum(w => w.Dreiecke(_sim.Wesen)) > WesenObergrenze;
        _nebel.Zeigen(blick);
        foreach (var w in _wesen)
        {
            w.Zeigen(_sim, anteil, fern);
            w.Nebel(_nebel.Orte, _nebel.Zahl);
        }
        Drache(anteil, dauer);
        _geschosse.Zeigen(anteil, dauer, blick);
    }

    private void Drache(float anteil, float dauer)
    {
        // er landet erst, wenn er eine Weile steht und kein Wesen mehr unter ihm laeuft: sonst setzt er sich zwischen zwei Schritten kurz hin
        _landenIn = _sim.DracheFliegt || _sim.Wesen.Any(w => w.Ort.DistanceTo(_sim.DracheOrt) < Naehe) ? LandenNach : _landenIn - dauer;
        _hoch = Mathf.MoveToward(_hoch, _landenIn > 0 ? 1 : 0, dauer * 2.5f);
        _blick = Mathf.RotateToward(_blick, Winkel(_sim.DracheBlick), dauer * 10);
        var ort = _sim.DracheOrtVor.Lerp(_sim.DracheOrt, anteil);
        var luft = Mathf.SmoothStep(0, 1, _hoch);
        var lage = new Basis(Vector3.Up, _blick);
        // sitzend steht er so schraeg wie der Boden unter seinen Fuessen, in der Luft gerade
        var (vorn, rechts) = (AmBoden(ort, lage * Vector3.Forward), AmBoden(ort, lage * Vector3.Right));
        var oben = rechts.Cross(vorn).Normalized().Lerp(Vector3.Up, luft).Normalized();
        _drache.Transform = new Transform3D((new Basis(new Quaternion(Vector3.Up, oben)) * lage).Scaled(Vector3.One * DracheGroesse), _sim.Karte.Stand(ort, 0.03f + (luft * DrSim.FlugHoehe)));
        _drache.Zeigen(_hoch, _sim.DracheFliegt, dauer);
    }
}
