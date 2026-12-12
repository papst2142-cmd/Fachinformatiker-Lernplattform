using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>A 1.61.0 (P456 Welle 0, Antwort 3a): Grundlage der Kamera, gemeinsam fuer Spiel und Werkzeug: Umgebung, Kamera
/// (Abstand 8, Neigung 52 Grad, Sichtfeld 40 Grad wie im Spiel), Lage aus Ziel, Drehung, Neigung und Abstand. Die Fuehrung
/// hinter der Figur und die Sticks bleiben im Spiel. Unveraendert aus <c>Haupt</c> (bis A 1.60.0).</summary>
public partial class StadtBild
{
    private protected const float Abstand = 8f, NeigungStart = 52f, Sichtfeld = 40f;

    private protected float _drehung, _neigung = NeigungStart;
    private protected float _abstand = Abstand;
    private protected Vector3? _kamZiel;

    /// <summary>Hintergrund ohne Tonwert-Anpassung und die Kamera anlegen (in dieser Reihenfolge in den Baum).</summary>
    private protected void UmgebungUndKameraBauen()
    {
        _umgebung = new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, TonemapMode = Godot.Environment.ToneMapper.Linear } };
        AddChild(_umgebung);
        _kamera = new Camera3D { Fov = Sichtfeld, Near = Math.Max(0.3f, Abstand * 0.3f), Far = 200f, Current = true };
        AddChild(_kamera);
    }

    /// <summary>Kamera auf <paramref name="ziel"/> richten.</summary>
    private protected void KameraAufZiel(Vector3 ziel)
    {
        // wie Kamera.AugeNormal der Engine: Ziel + (sin d * w, Abstand * sin n, cos d * w), w = Abstand * cos n
        var n = Mathf.DegToRad(_neigung);
        var d = Mathf.DegToRad(_drehung);
        var w = _abstand * Mathf.Cos(n);
        var auge = ziel + new Vector3(Mathf.Sin(d) * w, _abstand * Mathf.Sin(n), Mathf.Cos(d) * w);
        _kamera.Position = auge;
        _kamera.Near = Math.Max(0.3f, _abstand * 0.3f);
        _kamera.LookAt(ziel, Vector3.Up);
    }
}
