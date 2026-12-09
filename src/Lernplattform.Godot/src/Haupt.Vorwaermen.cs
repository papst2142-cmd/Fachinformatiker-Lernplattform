using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GP-18 Punkt 2 (Nico Lenovo 08.12.: Einzelbilder 926 ms / 262 ms im Messlauf Kaufhaus, je beim ersten Blick in eine neue
/// Richtung): Compatibility (OpenGL) uebersetzt einen Shader erst, wenn ein Netz damit zum ersten Mal gezeichnet wird. Darum
/// beim Laden einige Bilder lang ALLE Netze, Saetze und Fernkaesten von oben ins Bild nehmen (jeder Teil-Shader, mit und ohne
/// Instancing, wird so einmal gezeichnet und uebersetzt), danach die Sicht wie vorher. Das Spielbild danach ist unveraendert.
/// </summary>
public partial class Haupt
{
    /// <summary>Bilder, in denen vorgewaermt wird (Godot zeichnet ab dem ersten Bild; 3 Bilder fangen verzoegertes Hochladen ab).</summary>
    private const int VorwaermBilder = 3;

    private int _vorwaermen = -1;
    private (bool Kosten, bool Kaufhaus)? _messlaufWartet;
    private double _vorwaermMs;

    /// <summary>GP-27: alle Vorwaermungen seit dem Start (beim Laden, dann je Messlauf); die erste uebersetzt alle Programme der
    /// Stufe im Treiber (Mali ~4,5 s), spaetere nur, was die neue Stufe neu braucht.</summary>
    private readonly List<double> _vorwaermAlle = [];
    private readonly System.Diagnostics.Stopwatch _vorwaermUhr = new();
    private readonly List<(GeometryInstance3D Knoten, bool Sichtbar)> _vorSichtbar = [];

    private void VorwaermenStarten()
    {
        if (Arg("--ohne-vorwaermen"))
        {
            return;
        }
        _vorwaermen = VorwaermBilder;
        _vorwaermUhr.Restart();
        // Sichtbarkeit vorher merken (auch Netze, die KachelnAnwenden nicht schaltet), danach genau so zurueck
        _vorSichtbar.Clear();
        foreach (var k in _netzKnoten)
        {
            if (k is not null)
            {
                _vorSichtbar.Add((k, k.Visible));
            }
        }
        foreach (var (knoten, _) in _saetzeKnoten)
        {
            if (knoten is not null)
            {
                _vorSichtbar.Add((knoten, knoten.Visible));
            }
        }
        if (_fern is not null)
        {
            _vorSichtbar.Add((_fern, _fern.Visible));
        }
    }

    /// <summary>Im Bild nach KameraSetzen: solange vorgewaermt wird, Kamera hoch ueber die Stadt und alles sichtbar.</summary>
    private void VorwaermSchritt()
    {
        if (_vorwaermen < 0 || _d is null)
        {
            return;
        }
        if (_vorwaermen == 0)
        {
            _vorwaermen = -1;
            StartAbschnitt("vorgewaermt");
            _vorwaermMs = _vorwaermUhr.Elapsed.TotalMilliseconds;
            _vorwaermAlle.Add(_vorwaermMs);
            _kamera.Far = _g.Sicht;
            foreach (var (knoten, sichtbar) in _vorSichtbar)
            {
                knoten.Visible = sichtbar;
            }
            _vorSichtbar.Clear();
            KachelnAnwenden(true);
            KameraSetzen();
            _instanzenNeu = true;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"GPBERICHT vorwaermen fertig ms={_vorwaermMs:0}"));
            if (_messlaufWartet is { } w)
            {
                _messlaufWartet = null;
                MesslaufStarten(w.Kosten, w.Kaufhaus);
            }
            return;
        }
        _vorwaermen--;
        var box = new Aabb();
        var erste = true;
        foreach (var k in _netzKnoten)
        {
            if (k?.Mesh is { } m)
            {
                k.Visible = true;
                var b = k.GlobalTransform * m.GetAabb();
                box = erste ? b : box.Merge(b);
                erste = false;
            }
        }
        foreach (var (knoten, _) in _saetzeKnoten)
        {
            if (knoten is not null)
            {
                knoten.Visible = true;
            }
        }
        if (_fern is not null)
        {
            _fern.Visible = true;
        }
        var mitte = box.GetCenter();
        var hoehe = Math.Max(box.Size.X, box.Size.Z) * 1.5f + 1f;
        _kamera.Near = 0.3f;
        _kamera.Far = hoehe * 3f;
        _kamera.Position = mitte + new Vector3(0f, hoehe, 0.001f);
        _kamera.LookAt(mitte, Vector3.Up);
    }

    private string VorwaermZeile() => _vorwaermAlle.Count > 0
        ? string.Create(CultureInfo.InvariantCulture, $"Shader vorgewaermt ({VorwaermBilder} Bilder je Mal; GP-18/27): beim Laden {_vorwaermAlle[0]:0} ms{(_vorwaermAlle.Count > 1 ? ", danach vor Messlaeufen " + string.Join(" / ", _vorwaermAlle.Skip(1).Select(v => v.ToString("0", CultureInfo.InvariantCulture))) + " ms" : "")} (die erste uebersetzt alle Programme der Stufe, spaetere nur neue)")
        : "Shader nicht vorgewaermt";
}
