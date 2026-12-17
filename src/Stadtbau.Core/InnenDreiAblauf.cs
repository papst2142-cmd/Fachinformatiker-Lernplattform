using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.83.0 Schritt 3 (Weisung P12-999/1007, WG-08 Abschnitt 2 „Innenraum“): die Auswertung von Maus und Finger beim Bauen im
/// Innenraum in 3D ohne Oberflaeche. Hierher kam, was bis S 0.82.0 die Avalonia-Ebene <c>InnenDreiBedienung</c> selbst rechnete (wie
/// in Schritt 1 nach <see cref="DreiAblauf"/>): Treffer mit einem Strahl aus der Kamera (<see cref="InnenBauen3D.Treffer"/>), Moebel
/// waehlen und ziehen, Setzen mit Schatten am Boden gruen/rot nach derselben Pruefung wie die Liste rechts im Grundriss
/// (<see cref="InnenBauen3D.Pruefen"/>, im Hintergrund, der neueste Wunsch gewinnt) und die Kamera (Maus, zwei Finger). Jeder Schritt
/// laeuft ueber <see cref="InnenAblauf"/> (dieselbe Auswahl, derselbe Verlauf, dasselbe Raster wie der Grundriss). Die alte Ansicht und
/// das Godot-Werkzeug rufen beide dasselbe; die Oberflaeche liefert nur Bildgroesse, Kamera und den gebauten Raum (<see cref="IInnenBild"/>).
/// </summary>
public sealed class InnenDreiAblauf
{
    private readonly InnenAblauf _grund;
    private readonly IInnenBild _bild;
    private Fingergeste _geste = new();
    private readonly Dictionary<long, Punkt> _finger = [];
    private double _winkel;

    private enum Griff { Keiner, Bauen, Schieben, Drehen }

    private Griff _griff;
    private Punkt _letzt;
    private Vector2? _ziehStart;

    // Schatten
    private InnenBauen3D.Vorschau? _vorschau;
    private bool _ziehen;
    private (double, double) _ziehDelta;
    private (double, double)? _schluessel;
    private bool? _passt;
    private string? _grundText;
    private int _nr;
    private bool _laeuft;
    private string? _basisSchluessel;
    private List<StadtbauFund>? _basis;

    public InnenDreiAblauf(InnenAblauf grund, IInnenBild bild)
    {
        _grund = grund;
        _bild = bild;
        _grund.AuswahlGeaendert += () =>
        {
            if (_grund.SetzenTyp is null && !_ziehen)
            {
                SchattenWeg();
            }
            _bild.NeuZeichnen();
        };
    }

    /// <summary>Rueckruf aus dem Hintergrund (Pruefung des Schattens) auf den Faden der Oberflaeche.</summary>
    public Action<Action> Zurueck { get; set; } = a => a();

    /// <summary>Nur Start-Test (Gegenprobe): Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => _geste = new Fingergeste(altFuerTests: value); }

    /// <summary>Schalter „Figur laufen lassen“ (nur alte Ansicht; das Godot-Werkzeug hat keine Figur, P12-996): Tippen laesst die
    /// Figur laufen, gebaut wird nichts.</summary>
    public bool FigurLaufen { get; set; }

    public InnenAblauf Grund => _grund;

    /// <summary>Gruen (true), rot (false) oder noch in Pruefung (null); null auch ohne Schatten.</summary>
    public bool? Passt => _vorschau is null ? null : _passt;

    /// <summary>Gibt es gerade einen Schatten am Boden?</summary>
    public bool SchattenDa => _vorschau is { Umriss.Length: > 0 };

    /// <summary>Text unter dem Schatten (null = kein Schatten).</summary>
    public string? SchattenText => _vorschau is null ? null : Texte.Schatten(_passt, _grundText);

    /// <summary>Zeit vom letzten Schatten-Wunsch bis zum fertigen Umriss in ms (Start-Test).</summary>
    public double SchattenMs { get; private set; }

    /// <summary>Letzter Abbruch der Schatten-Pruefung (Start-Test meldet ihn).</summary>
    public string? Abbruch { get; private set; }

    /// <summary>Pruefung des Schattens ist fertig (Start-Test).</summary>
    public event Action? SchattenGeprueft;

    /// <summary>Wird gerade ein Moebel gezogen (dann kein Rahmen um die Auswahl)?</summary>
    public bool Zieht => _ziehen;

    private Kamera? Kamera => _bild.Kamera;

    private Projekt? Projekt => _grund.Projekt;

    private bool Bauen => !FigurLaufen && Projekt is { NurLesen: false } && _grund.Ort is not null && !SpielRaeume.Ist(_grund.Ort);

    /// <summary>Der Grundriss hat sich geaendert: Funde von vorher neu, Schatten weg.</summary>
    public void StandGeaendert()
    {
        _basis = null;
        _basisSchluessel = null;
        if (!_ziehen && _grund.SetzenTyp is null)
        {
            SchattenWeg();
        }
        _bild.NeuZeichnen();
    }

    // ---- Kamera ---------------------------------------------------------------------------------------

    public void Zoomen(float faktor)
    {
        if (Kamera is { } k)
        {
            k.Zoomen(faktor);
            _bild.AnfordernBild();
        }
    }

    /// <summary>Mausrad (Schritte, nach oben positiv).</summary>
    public void Rad(double schritte) => Zoomen(MathF.Pow(1.12f, (float)schritte));

    public void Kippen(float grad)
    {
        if (Kamera is { } k)
        {
            k.Neigung = Bauen3D.Kippen(k.Neigung, grad);
            _bild.AnfordernBild();
        }
    }

    // ---- Treffer --------------------------------------------------------------------------------------

    private Vector2? BodenAn(Punkt p) => Kamera?.Boden((float)p.X, (float)p.Y, _bild.Breite, _bild.Hoehe);

    /// <summary>Moebel unter dem Bildpunkt (vorderster Kasten, sonst Boden wie der Grundriss) oder null.</summary>
    public Stelle? TrefferAn(Punkt p)
    {
        if (Kamera is not { } k || _grund.GebaeudeJetzt is not { } g || k.Strahl((float)p.X, (float)p.Y, _bild.Breite, _bild.Hoehe) is not { } strahl)
        {
            return null;
        }
        return InnenBauen3D.Treffer(g, InnenBauen3D.Kaesten(g, _bild.Innen), strahl.Start, strahl.Richtung);
    }

    /// <summary>Bildpunkt einer Stelle am Boden des Innenraums (Start-Test, Fotos).</summary>
    public Punkt? BildpunktAm(double x, double z, float hoehe = 0) =>
        Kamera?.Bildpunkt(new Vector3((float)x, hoehe, (float)z), _bild.Breite, _bild.Hoehe) is { } b ? new Punkt(b.X, b.Y) : null;

    // ---- Eingabe --------------------------------------------------------------------------------------

    public void Druecken(DreiAblauf.Druck e)
    {
        var p = new Punkt(e.X, e.Y);
        if (e.Maus && !_geste.Aktiv)
        {
            if (e.Rechts)
            {
                _griff = Griff.Drehen;
                _letzt = p;
                return;
            }
            if (e.Mitte || e.Leertaste)
            {
                _griff = Griff.Schieben;
                _letzt = p;
                return;
            }
        }
        _griff = Griff.Bauen;
        if (!e.Maus)
        {
            _finger[e.Id] = p;
            if (_finger.Count == 2)
            {
                _winkel = Winkel();
            }
        }
        var erster = !_geste.Aktiv;
        Stelle? s = null;
        if (erster && Bauen && _grund.SetzenTyp is null)
        {
            s = TrefferAn(p);
        }
        // beim Setzen zieht der Finger den Schatten mit (am Tablet gibt es kein Schweben)
        Anwenden(_geste.Druecken(e.Id, p.X, p.Y, Bauen && (s is not null || _grund.SetzenTyp is not null)));
        if (!erster || FigurLaufen)
        {
            return;
        }
        if (_grund.SetzenTyp is not null)
        {
            if (Bauen)
            {
                SchattenAn(p);
            }
            return;
        }
        if (Projekt is not null && s != _grund.Auswahl)
        {
            _grund.Waehlen(s);
        }
        _ziehStart = BodenAn(p);
    }

    public void Bewegen(long id, double x, double y, bool maus)
    {
        var p = new Punkt(x, y);
        switch (_griff)
        {
            case Griff.Drehen when Kamera is { } k:
                k.Drehen((float)((p.X - _letzt.X) * 0.4));
                k.Neigung = Bauen3D.Kippen(k.Neigung, (float)((p.Y - _letzt.Y) * 0.3));
                _letzt = p;
                _bild.AnfordernBild();
                return;
            case Griff.Schieben when Kamera is { } k:
                k.Verschieben((float)(p.X - _letzt.X), (float)(p.Y - _letzt.Y), _bild.Hoehe);
                _letzt = p;
                _bild.AnfordernBild();
                return;
            case Griff.Keiner:
                // Maus schwebt: beim Setzen folgt der Schatten
                if (maus && _grund.SetzenTyp is not null && Bauen)
                {
                    SchattenAn(p);
                }
                return;
        }
        if (_finger.ContainsKey(id))
        {
            _finger[id] = p;
        }
        Anwenden(_geste.Bewegen(id, p.X, p.Y));
    }

    public void Loslassen(long id)
    {
        if (_griff is Griff.Drehen or Griff.Schieben)
        {
            _griff = Griff.Keiner;
            return;
        }
        // zuerst auswerten, dann freigeben (wie Grundriss und Draufsicht, Lehre S 0.5.1)
        Anwenden(_geste.Loslassen(id));
        _finger.Remove(id);
        if (!_geste.Aktiv)
        {
            _griff = Griff.Keiner;
        }
    }

    public void Verloren(long id)
    {
        Anwenden(_geste.Verloren(id));
        _finger.Remove(id);
        if (!_geste.Aktiv)
        {
            _griff = Griff.Keiner;
        }
    }

    private double Winkel()
    {
        var f = _finger.Values.Take(2).ToArray();
        return f.Length < 2 ? 0 : Math.Atan2(f[1].Y - f[0].Y, f[1].X - f[0].X) * 180 / Math.PI;
    }

    private void Anwenden(Fingergeste.Schritt s)
    {
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen when FigurLaufen:
                _bild.FigurTippen(s.X, s.Y);
                break;
            case Fingergeste.Art.Tippen when _grund.SetzenTyp is not null && Bauen:
            case Fingergeste.Art.StueckFertig when _grund.SetzenTyp is not null && Bauen:
                SetzenAn(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.StueckZiehen when _grund.SetzenTyp is not null:
                SchattenAn(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.StueckZiehen when _grund.Auswahl is not null && _ziehStart is { } a && BodenAn(new Punkt(s.X, s.Y)) is { } b:
                ZiehenVorschau(b.X - a.X, b.Y - a.Y);
                break;
            case Fingergeste.Art.StueckFertig when _ziehen:
            {
                _ziehen = false;
                var (dx, dy) = _ziehDelta;
                SchattenWeg();
                _grund.VerschiebenUm(dx, dy);
                break;
            }
            case Fingergeste.Art.StueckAbbrechen:
                if (_ziehen || _grund.SetzenTyp is not null)
                {
                    _ziehen = false;
                    SchattenWeg();
                }
                break;
            case Fingergeste.Art.AnsichtSchieben when Kamera is { } k:
                k.Verschieben((float)s.Dx, (float)s.Dy, _bild.Hoehe);
                _bild.AnfordernBild();
                break;
            case Fingergeste.Art.Zoomen when Kamera is { } k:
            {
                k.Zoomen((float)s.Faktor);
                // zwei Finger gemeinsam hoch = steiler, Drehung der Finger dreht die Kamera (wie draussen in 3D)
                k.Neigung = Bauen3D.Kippen(k.Neigung, (float)(-s.Dy * 0.3));
                if (_finger.Count >= 2)
                {
                    var w = Winkel();
                    var d = w - _winkel;
                    d = d > 180 ? d - 360 : d < -180 ? d + 360 : d;
                    k.Drehen((float)d);
                    _winkel = w;
                }
                _bild.AnfordernBild();
                break;
            }
        }
    }

    /// <summary>Das gewaehlte Stueck dort setzen, wo der Bildpunkt den Boden trifft (derselbe Schritt wie im Grundriss).</summary>
    public Stelle? SetzenAn(Punkt p)
    {
        if (BodenAn(p) is not { } b)
        {
            return null;
        }
        SchattenWeg();
        return _grund.SetzenAn(b.X, b.Y);
    }

    /// <summary>Das gewaehlte Moebel um den Weg am Boden zwischen zwei Bildpunkten verschieben (Start-Test, gleich dem Ziehen).</summary>
    public Stelle? ZiehenVon(Punkt von, Punkt bis) =>
        BodenAn(von) is { } a && BodenAn(bis) is { } b ? _grund.VerschiebenUm(b.X - a.X, b.Y - a.Y) : null;

    // ---- Schatten -------------------------------------------------------------------------------------

    private double Schritt => _grund.Raster ? Bearbeitung.Raster : Bearbeitung.RasterFein;

    private (double, double) Runden(double x, double y) => (Math.Round(x / Schritt) * Schritt, Math.Round(y / Schritt) * Schritt);

    /// <summary>Schatten fuer das naechste gesetzte Stueck unter dem Bildpunkt (Schweben, Finger beim Setzen).</summary>
    public void SchattenAn(Punkt p)
    {
        if (BodenAn(p) is not { } b || _grund.GebaeudeJetzt is not { } g || _grund.SetzenTyp is not { } typ)
        {
            return;
        }
        var schluessel = Runden(b.X, b.Y);
        if (_schluessel == schluessel && _vorschau is not null)
        {
            return;
        }
        _schluessel = schluessel;
        var uhr = Stopwatch.StartNew();
        _vorschau = InnenBauen3D.Setzen(g, typ, b.X, b.Y, _grund.Raster);
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        PruefungAnstossen();
    }

    private void ZiehenVorschau(double dx, double dy)
    {
        if (_grund.GebaeudeJetzt is not { } g || _grund.Auswahl is not { } s)
        {
            return;
        }
        _ziehen = true;
        _ziehDelta = (dx, dy);
        var schluessel = Runden(dx, dy);
        if (_schluessel == schluessel && _vorschau is not null)
        {
            return;
        }
        _schluessel = schluessel;
        var uhr = Stopwatch.StartNew();
        _vorschau = InnenBauen3D.Verschieben(g, s, dx, dy, _grund.Raster);
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        PruefungAnstossen();
    }

    /// <summary>Schatten weg (gesetzt, abgebrochen, abgewaehlt).</summary>
    public void SchattenWeg()
    {
        _vorschau = null;
        _schluessel = null;
        _passt = null;
        _grundText = null;
        _nr++;
        _bild.NeuZeichnen();
    }

    private void PruefungAnstossen()
    {
        _nr++;
        if (_vorschau is { Stelle: null } v)
        {
            _passt = false;
            _grundText = v.Grund;
            SchattenGeprueft?.Invoke();
        }
        else
        {
            _passt = null;
            _grundText = null;
            PruefungStarten();
        }
        _bild.NeuZeichnen();
    }

    private void PruefungStarten()
    {
        if (_laeuft || _vorschau is not { Stelle: not null } v || Projekt is not { } proj || _grund.Ort is not { } ort
            || _grund.GebaeudeJetzt is not { } g)
        {
            return;
        }
        _laeuft = true;
        var nr = _nr;
        var vorherText = ort + "\n" + PythonJson.Text(g);
        var basis = _basisSchluessel == vorherText ? _basis : null;
        var vorher = basis is null ? (PyObjekt)Py.Kopie(g)! : null;
        var auftrag = InnenBauen3D.Vorbereiten(proj, ort);
        var nachher = v.Gebaeude;
        _ = Task.Run(() =>
        {
            var alt = basis ?? InnenBauen3D.Pruefen(auftrag, vorher!).Funde;
            return (alt, neu: Bauen3D.NeuRot(alt, InnenBauen3D.Pruefen(auftrag, nachher).Funde));
        }).ContinueWith(t => Zurueck(() =>
        {
            _laeuft = false;
            if (t.IsFaulted)
            {
                // die Pruefung rechts meldet denselben Abbruch; der Schatten bleibt grau
                Abbruch = t.Exception?.InnerException?.Message;
                return;
            }
            if (_grund.Ort is { } jetzt && _grund.GebaeudeJetzt is { } gj && jetzt + "\n" + PythonJson.Text(gj) == vorherText)
            {
                (_basis, _basisSchluessel) = (t.Result.alt, vorherText);
                if (nr == _nr)
                {
                    _passt = t.Result.neu is null;
                    _grundText = t.Result.neu?.Text;
                    SchattenGeprueft?.Invoke();
                    _bild.NeuZeichnen();
                    return;
                }
            }
            // inzwischen ein neuerer Wunsch oder ein anderer Stand: den neuesten pruefen
            PruefungStarten();
        }), TaskScheduler.Default);
    }

    // ---- was die Oberflaeche zeichnet (Bildpunkte) ----------------------------------------------------

    private Punkt[]? Vieleck(Kamera k, Vector3[] vieleck)
    {
        var aus = new Punkt[vieleck.Length];
        for (var i = 0; i < vieleck.Length; i++)
        {
            if (k.Bildpunkt(vieleck[i], _bild.Breite, _bild.Hoehe) is not { } b)
            {
                return null;
            }
            aus[i] = new Punkt(b.X, b.Y);
        }
        return aus.Length >= 3 ? aus : null;
    }

    private static Vector3[] Ecken(Vector3 min, Vector3 max, float y) =>
        [new(min.X, y, min.Z), new(max.X, y, min.Z), new(max.X, y, max.Z), new(min.X, y, max.Z)];

    /// <summary>Auswahl: Kasten des Moebels unten und oben als Vielecke in Bildpunkten (leer = keine Auswahl sichtbar).</summary>
    public List<Punkt[]> AuswahlVielecke()
    {
        var aus = new List<Punkt[]>();
        if (Kamera is not { } k || _grund.GebaeudeJetzt is not { } g || _grund.Auswahl is not { } s || _ziehen
            || InnenBauen3D.Kaesten(g, _bild.Innen).FirstOrDefault(x => x.Stelle == s) is not { } kasten)
        {
            return aus;
        }
        foreach (var v in new[] { Ecken(kasten.Min, kasten.Max, kasten.Min.Y + 0.02f), Ecken(kasten.Min, kasten.Max, kasten.Max.Y) })
        {
            if (Vieleck(k, v) is { } p)
            {
                aus.Add(p);
            }
        }
        return aus;
    }

    /// <summary>Umriss des Schattens am Boden in Bildpunkten (null = kein Schatten oder hinter der Kamera).</summary>
    public Punkt[]? SchattenVieleck() =>
        Kamera is { } k && _vorschau is { Umriss.Length: > 0 } v ? Vieleck(k, [.. v.Umriss.Select(e => new Vector3(e.X, Bauen3D.SchattenHoehe, e.Y))]) : null;

    /// <summary>Gibt es eine Vorschau (dann auch den Text, waehrend die Pruefung noch laeuft)?</summary>
    public bool VorschauDa => _vorschau is not null;
}

/// <summary>Was <see cref="InnenDreiAblauf"/> von der Oberflaeche braucht (alte Innenraum-3D-Ansicht, Godot-Werkzeug).</summary>
public interface IInnenBild
{
    /// <summary>Kamera der Engine (null = noch kein Raum).</summary>
    Kamera? Kamera { get; }

    /// <summary>Breite der Bildflaeche in Bildpunkten.</summary>
    float Breite { get; }

    /// <summary>Hoehe der Bildflaeche in Bildpunkten.</summary>
    float Hoehe { get; }

    /// <summary>Der gebaute Innenraum (Kaesten der Moebel mit ihrer Hoehe); null = noch keiner.</summary>
    Innenraum? Innen { get; }

    /// <summary>Kamera hat sich bewegt: neues Bild.</summary>
    void AnfordernBild();

    /// <summary>Auswahl und Schatten neu zeichnen.</summary>
    void NeuZeichnen();

    /// <summary>„Figur laufen lassen“: Tipp an den Bildpunkt (nur alte Ansicht).</summary>
    void FigurTippen(double x, double y);
}
