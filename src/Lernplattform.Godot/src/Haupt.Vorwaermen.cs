using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GP-18 Punkt 2 (Nico Lenovo 08.12.: Einzelbilder 926 ms / 262 ms im Messlauf Kaufhaus, je beim ersten Blick in eine neue
/// Richtung): Compatibility (OpenGL) uebersetzt einen Shader erst, wenn ein Netz damit zum ersten Mal gezeichnet wird. Darum
/// beim Laden einige Bilder lang ALLE Netze, Saetze und Fernkaesten von oben ins Bild nehmen (jeder Teil-Shader, mit und ohne
/// Instancing, wird so einmal gezeichnet und uebersetzt), danach die Sicht wie vorher. Das Spielbild danach ist unveraendert.
/// GU-12 Punkt 5 (L11/L12): nicht mehr alles in einem Bild, sondern in Teilen (<see cref="VorwaermTeile"/>), damit kein
/// Vorwaerm-Bild auf einem Rechner ohne Grafikchip ueber die Grenze des Waechters kommt.
/// </summary>
public partial class Haupt
{
    /// <summary>Bilder des laufenden Vorwaermens (Teile * <see cref="VorwaermTeile.BilderJeTeil"/>); fuer den Ring der Tafel.</summary>
    private int _vorwaermBilder = 1;

    /// <summary>Netz-Teile des laufenden Vorwaermens (Index in <c>_netzKnoten</c>); danach ein Teil Saetze und Fern.</summary>
    private List<List<int>> _vorwaermTeile = [];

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
        var dreiecke = new long[_netzKnoten.Length];
        for (var i = 0; i < dreiecke.Length; i++)
        {
            dreiecke[i] = _netzKnoten[i]?.Mesh is not null && _d is not null && i < _d.Netze.Count ? _d.Netze[i].Indizes.Length / 3 : -1;
        }
        _vorwaermTeile = VorwaermTeile.Einteilen(dreiecke);
        _vorwaermBilder = VorwaermTeile.Bilder(_vorwaermTeile.Count);
        _vorwaermen = _vorwaermBilder;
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
        // Umstieg Godot (L11/L12, Lauf godot_spiel 79 Intel-Mac): das Bild, in dem die Stadt aufgebaut wird, zeigte bis hier alle
        // sichtbaren Netze vor dem ersten Teil (ab_start_ms 9637 bis zum ersten Teil, also uebersetzte schon dieses Bild fast alle
        // Programme). Jetzt ist ab hier bis zum ersten Teil nichts davon sichtbar: kein Bild zeigt mehr als einen Teil.
        foreach (var (knoten, _) in _vorSichtbar)
        {
            knoten.Visible = false;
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
            VorwaermExtraEntfernen();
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
        var teil = VorwaermTeile.TeilFuer(_vorwaermen, _vorwaermTeile.Count);
        _vorwaermen--;
        // nur dieser Teil sichtbar (die uebrigen Netze, Saetze und Fern aus), Kamera ueber genau diesen Teil
        var box = new Aabb();
        var erste = true;
        void Dazu(Aabb b)
        {
            box = erste ? b : box.Merge(b);
            erste = false;
        }
        var netze = teil < _vorwaermTeile.Count ? _vorwaermTeile[teil] : [];
        var zeigen = new HashSet<int>(netze);
        for (var i = 0; i < _netzKnoten.Length; i++)
        {
            if (_netzKnoten[i] is { } k)
            {
                k.Visible = zeigen.Contains(i);
                if (k.Visible && k.Mesh is { } m)
                {
                    Dazu(k.GlobalTransform * m.GetAabb());
                }
            }
        }
        var saetze = teil == _vorwaermTeile.Count;
        foreach (var (knoten, _) in _saetzeKnoten)
        {
            if (knoten is not null)
            {
                knoten.Visible = saetze;
                if (saetze)
                {
                    Dazu(knoten.GlobalTransform * knoten.GetAabb());
                }
            }
        }
        if (_fern is not null)
        {
            _fern.Visible = saetze;
            if (saetze)
            {
                Dazu(_fern.GlobalTransform * _fern.GetAabb());
            }
        }
        // Protokoll je Bild (Intel-Mac-Haenger GU-12: welches Bild wie lange); Abstand zweier Zeilen = Dauer eines Bilds
        long teilDreiecke = 0;
        foreach (var i in netze)
        {
            teilDreiecke += _d.Netze[i].Indizes.Length / 3;
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"GPBERICHT vorwaermen teil={teil + 1}/{_vorwaermTeile.Count + 1} netze={netze.Count} dreiecke={teilDreiecke}{(saetze ? " saetze+fern" : "")} ab_start_ms={_vorwaermUhr.Elapsed.TotalMilliseconds:0}"));
        if (erste)
        {
            return;
        }
        var mitte = box.GetCenter();
        if (saetze)
        {
            // GU-19 Punkt 2: Tafel-Zeichenarten und Innenraum-Materialien mit uebersetzen (Haupt.VorwaermExtra.cs)
            VorwaermExtraZeigen(mitte);
        }
        var hoehe = Math.Max(box.Size.X, box.Size.Z) * 1.5f + 1f;
        _kamera.Near = 0.3f;
        _kamera.Far = hoehe * 3f;
        // L11/L12: 1 % schraeg statt 0,001 (senkrecht nach unten waren Blick und "oben" fast gleich: Warnung "colinear" je Teil)
        _kamera.Position = mitte + new Vector3(0f, hoehe, hoehe * 0.01f);
        _kamera.LookAt(mitte, Vector3.Up);
    }

    private string VorwaermZeile() => _vorwaermAlle.Count > 0
        ? string.Create(CultureInfo.InvariantCulture, $"Shader vorgewaermt ({_vorwaermTeile.Count + 1} Teile zu je {VorwaermTeile.BilderJeTeil} Bildern, hoechstens {VorwaermTeile.Grenze} Dreiecke je Bild; GP-18/27, GU-12): beim Laden {_vorwaermAlle[0]:0} ms{(_vorwaermAlle.Count > 1 ? ", danach vor Messlaeufen " + string.Join(" / ", _vorwaermAlle.Skip(1).Select(v => v.ToString("0", CultureInfo.InvariantCulture))) + " ms" : "")} (die erste uebersetzt alle Programme der Stufe, spaetere nur neue)")
        : "Shader nicht vorgewaermt";
}
