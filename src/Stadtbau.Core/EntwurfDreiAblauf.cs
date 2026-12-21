using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.83.0 Schritt 2 (Weisung P12-999/1007, WG-08 Abschnitt 2): die Auswertung von Maus und Finger der 3D-Vorschau im Editor
/// „Gebäude entwerfen“ ohne Oberflaeche. Hierher kam, was bis S 0.82.0 die Avalonia-Ebene <c>EntwurfBedienung</c> selbst rechnete
/// (wie in Schritt 1 die Auswertung der 3D-Ansicht nach <see cref="DreiAblauf"/>): ein Finger oder die linke Maustaste waehlt ein
/// Teil oder setzt das gewaehlte Teil auf das Feld unter dem Finger, auf freier Flaeche ziehen schiebt die Ansicht, zwei Finger
/// zoomen, kippen und drehen, Maus rechts dreht und kippt, mittlere Taste oder Leertaste schiebt, Mausrad zoomt. Beim Setzen zeigt
/// ein Schatten auf dem Feld gruen (passt) oder rot (neuer roter Fund). Jeder Schritt am Entwurf laeuft ueber
/// <see cref="EntwurfAblauf"/>. Die alte Vorschau und das Godot-Werkzeug rufen beide dasselbe; die Oberflaeche liefert nur
/// Bildgroesse, Kamera und die Funde (<see cref="IEntwurfBild"/>) und zeichnet Raster, Auswahl und Schatten, die hier stehen.
/// </summary>
public sealed class EntwurfDreiAblauf
{
    private readonly EntwurfAblauf _ablauf;
    private readonly IEntwurfBild _bild;
    private Fingergeste _geste = new();
    private readonly Dictionary<long, Punkt> _finger = [];
    private double _winkel;

    private enum Griff { Keiner, Finger, Schieben, Drehen }

    private Griff _griff;
    private Punkt _letzt;

    // Schatten
    private (int X, int Y)? _feld;
    private bool? _passt;
    private string? _grund;

    public EntwurfDreiAblauf(EntwurfAblauf ablauf, IEntwurfBild bild)
    {
        _ablauf = ablauf;
        _bild = bild;
    }

    /// <summary>Gegenprobe im Start-Test: Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => _geste = new Fingergeste(altFuerTests: value); }

    public EntwurfAblauf Ablauf => _ablauf;

    private Entwurf Entwurf => _ablauf.Entwurf;

    private Kamera? Kamera => _bild.Kamera;

    /// <summary>Gruen (true), rot (false); null ohne Schatten.</summary>
    public bool? Passt => _feld is null ? null : _passt;

    /// <summary>Gibt es gerade einen Schatten?</summary>
    public bool SchattenDa => _feld is not null;

    /// <summary>Feld des Schattens im Bauraster.</summary>
    public (int X, int Y)? SchattenFeld => _feld;

    public string? SchattenText => _feld is null ? null : Texte.Schatten(_passt, _grund);

    /// <summary>Zeit fuer den letzten Schatten (Pruefung mit dem neuen Teil) in ms.</summary>
    public double SchattenMs { get; private set; }

    /// <summary>Der Entwurf, die Ebene oder das Teil zum Setzen hat sich geaendert: Schatten neu.</summary>
    public void StandGeaendert()
    {
        if (_feld is { } f && _ablauf.SetzenTeil is not null)
        {
            SchattenSetzen(f.X, f.Y);
        }
        else
        {
            SchattenWeg();
        }
        _bild.NeuZeichnen();
    }

    // ---- Kamera -----------------------------------------------------------------------------------

    public void Kippen(float grad)
    {
        if (Kamera is { } k)
        {
            k.Neigung = Bauen3D.Kippen(k.Neigung, grad);
            _bild.AnfordernBild();
        }
    }

    public void Drehen(float grad)
    {
        if (Kamera is { } k)
        {
            k.Drehen(grad);
            _bild.AnfordernBild();
        }
    }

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

    /// <summary>Das Gebaeude (oder das leere Raster) ganz ins Bild, Neigung 48 Grad.</summary>
    public void GanzZeigen()
    {
        if (Kamera is { } k)
        {
            var (x, z, abstand) = EntwurfAnsicht3D.GanzZeigen(Entwurf);
            k.Setzen(x, z);
            k.Zoomen(k.Abstand / abstand);
            k.Neigung = 48;
            _bild.AnfordernBild();
        }
    }

    private (Vector3 Start, Vector3 Richtung)? StrahlAn(Punkt p) => Kamera?.Strahl((float)p.X, (float)p.Y, _bild.Breite, _bild.Hoehe);

    /// <summary>Feld der gewaehlten Ebene unter dem Bildpunkt (oder null).</summary>
    public (int X, int Y)? FeldAn(Punkt p) =>
        StrahlAn(p) is { } s ? EntwurfAnsicht3D.Feld(s.Start, s.Richtung, _ablauf.Ebene, RasterHalle) : null;

    /// <summary>
    /// S 0.31.0: Raster einer Halle (1/3 Feld, Ebene 1,0)? Ja bei einer Halle, ohne Teil einer Gebaeudeart auch, wenn ein
    /// Hallen-Teil zum Setzen gewaehlt ist.
    /// </summary>
    public bool RasterHalle =>
        _ablauf.SetzenTeil is { } id && !Entwurf.Teile.Any(t => !Bauteile.IstAufsatz(t.Id)) && !Bauteile.IstAufsatz(id)
            ? Bauteile.IstHalle(id)
            : Entwurf.Halle;

    /// <summary>Teil unter dem Bildpunkt (Ebenen bis zur gewaehlten) oder -1.</summary>
    public int TeilAn(Punkt p) =>
        StrahlAn(p) is { } s ? EntwurfAnsicht3D.Treffer(Entwurf, s.Start, s.Richtung, _ablauf.Ebene) : -1;

    // ---- Eingabe ----------------------------------------------------------------------------------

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
        _griff = Griff.Finger;
        if (!e.Maus)
        {
            _finger[e.Id] = p;
            if (_finger.Count == 2)
            {
                _winkel = Winkel();
            }
            if (_ablauf.SetzenTeil is not null && _finger.Count == 1)
            {
                // am Tablet gibt es kein Schweben: der Schatten erscheint unter dem Finger
                SchattenAn(p);
            }
        }
        // Frage 5 = a: ein Finger zieht nie ein Teil (Verschieben nur mit den Pfeilen)
        Anwenden(_geste.Druecken(e.Id, p.X, p.Y, aufStueck: false));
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
                if (maus && _ablauf.SetzenTeil is not null)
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
        // zuerst auswerten, dann freigeben (Lehre S 0.5.1)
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
            case Fingergeste.Art.Tippen:
                Tippen(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.AnsichtSchieben when Kamera is { } k:
                k.Verschieben((float)s.Dx, (float)s.Dy, _bild.Hoehe);
                _bild.AnfordernBild();
                break;
            case Fingergeste.Art.Zoomen when Kamera is { } k:
            {
                k.Zoomen((float)s.Faktor);
                // zwei Finger gemeinsam hoch = steiler, Drehung der Finger dreht die Kamera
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

    /// <summary>Tippen (Finger oder linke Maustaste ohne Ziehen): setzen oder waehlen.</summary>
    public void Tippen(Punkt p)
    {
        if (_ablauf.SetzenTeil is not null)
        {
            SetzenAn(p);
            return;
        }
        var i = TeilAn(p);
        _ablauf.Waehlen(i);
        if (i >= 0 && Entwurf.Teile[i] is var t)
        {
            _bild.Melden(Texte.EntwurfGewaehlt(t.Art?.Anzeige ?? t.Name));
        }
    }

    /// <summary>Setzen an einem Bildpunkt (Tippen oder Start-Test): ein Schritt im Verlauf des Entwurfs.</summary>
    public int SetzenAn(Punkt p)
    {
        if (FeldAn(p) is not { } f)
        {
            return -1;
        }
        SchattenWeg();
        return _ablauf.SetzenAn(f.X, f.Y);
    }

    // ---- Schatten ---------------------------------------------------------------------------------

    /// <summary>Schatten fuer das naechste gesetzte Teil unter dem Bildpunkt (Schweben, Finger beim Setzen).</summary>
    public void SchattenAn(Punkt p)
    {
        if (FeldAn(p) is { } f)
        {
            if (_feld != f)
            {
                SchattenSetzen(f.X, f.Y);
            }
        }
        else if (_feld is not null)
        {
            SchattenWeg();
        }
    }

    private void SchattenSetzen(int x, int y)
    {
        if (_ablauf.SetzenTeil is not { } id)
        {
            return;
        }
        var uhr = Stopwatch.StartNew();
        _feld = (x, y);
        // dieselbe Pruefung wie die Liste rechts, mit dem Teil auf einer Kopie: rot nur bei einem neuen roten Fund
        var vorher = _bild.Funde;
        var kopie = new Entwurf { HalleWunsch = Entwurf.HalleWunsch };
        kopie.Teile.AddRange(Entwurf.Teile);
        kopie.Eingaenge.AddRange(Entwurf.Eingaenge);
        if (kopie.Setzen(id, x, y, _ablauf.Ebene, _ablauf.SetzenDreh) < 0)
        {
            (_passt, _grund) = (false, Texte.EntwurfNichtImRaster);
        }
        else
        {
            var neu = Bauen3D.NeuRot(vorher, kopie.Pruefen(Katalog.Bauteil));
            (_passt, _grund) = (neu is null, neu?.Text);
        }
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        _bild.NeuZeichnen();
    }

    /// <summary>Schatten weg (gesetzt, abgebrochen, anderes Teil).</summary>
    public void SchattenWeg()
    {
        _feld = null;
        _passt = null;
        _grund = null;
        _bild.NeuZeichnen();
    }

    // ---- was die Oberflaeche zeichnet (Bildpunkte) ------------------------------------------------

    private Punkt? Bildpunkt(Kamera k, Vector3 v) => k.Bildpunkt(v, _bild.Breite, _bild.Hoehe) is { } b ? new Punkt(b.X, b.Y) : null;

    /// <summary>
    /// Linien des Rasters der gewaehlten Ebene als Bildpunkte (Rand = aeussere Linie). Feldweise: liegt ein Ende hinter der Kamera
    /// (nah herangezoomt), fehlen nur die Stuecke dort, nicht die ganze Linie.
    /// </summary>
    public List<(Punkt A, Punkt B, bool Rand)> RasterLinien()
    {
        var aus = new List<(Punkt, Punkt, bool)>();
        if (Kamera is not { } k)
        {
            return aus;
        }
        var halle = RasterHalle;
        var h = (_ablauf.Ebene * Bauteile.EbeneHoehe(halle)) + 0.02f;
        var f = Bauteile.Feld(halle);
        var felder = Entwurf.RasterVon(halle);
        float r = EntwurfAnsicht3D.Rand, n = Entwurf.Raster;
        void Linie(Vector3 a, Vector3 b, bool rand)
        {
            var vorher = Bildpunkt(k, a);
            for (var i = 1; i <= Entwurf.Raster; i++)
            {
                var jetzt = Bildpunkt(k, Vector3.Lerp(a, b, i / (float)Entwurf.Raster));
                if (vorher is { } p && jetzt is { } q)
                {
                    aus.Add((p, q, rand));
                }
                vorher = jetzt;
            }
        }
        for (var i = 0; i <= felder; i++)
        {
            var rand = i == 0 || i == felder;
            Linie(new Vector3(r + (i * f), h, r), new Vector3(r + (i * f), h, r + n), rand);
            Linie(new Vector3(r, h, r + (i * f)), new Vector3(r + n, h, r + (i * f)), rand);
        }
        return aus;
    }

    /// <summary>Die 12 Kanten des Kastens des gewaehlten Teils als Bildpunkte (leer = nichts gewaehlt oder hinter der Kamera).</summary>
    public List<(Punkt A, Punkt B)> AuswahlKanten()
    {
        var aus = new List<(Punkt, Punkt)>();
        if (Kamera is not { } k || _ablauf.Auswahl is not (var a and >= 0) || a >= Entwurf.Teile.Count)
        {
            return aus;
        }
        var (min, max) = EntwurfAnsicht3D.Kasten(Entwurf.Teile[a], Entwurf.Halle);
        var p = new Punkt[8];
        for (var i = 0; i < 8; i++)
        {
            if (Bildpunkt(k, new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z)) is not { } b)
            {
                return [];
            }
            p[i] = b;
        }
        for (var i = 0; i < 8; i++)
        {
            foreach (var bit in (int[])[1, 2, 4])
            {
                if ((i & bit) == 0)
                {
                    aus.Add((p[i], p[i | bit]));
                }
            }
        }
        return aus;
    }

    /// <summary>Vieleck des Schattens als Bildpunkte (null = kein Schatten oder hinter der Kamera).</summary>
    public Punkt[]? SchattenVieleck()
    {
        if (Kamera is not { } k || _feld is not { } f)
        {
            return null;
        }
        var ecken = EntwurfAnsicht3D.FeldEcken(f.X, f.Y, _ablauf.Ebene, 0.03f, RasterHalle);
        var aus = new Punkt[ecken.Length];
        for (var i = 0; i < ecken.Length; i++)
        {
            if (Bildpunkt(k, ecken[i]) is not { } b)
            {
                return null;
            }
            aus[i] = b;
        }
        return aus;
    }
}

/// <summary>Was <see cref="EntwurfDreiAblauf"/> von der Oberflaeche braucht (alte Vorschau des Editors, Godot-Werkzeug).</summary>
public interface IEntwurfBild
{
    /// <summary>Kamera der Engine (null = noch keine Vorschau).</summary>
    Kamera? Kamera { get; }

    /// <summary>Breite der Bildflaeche in Bildpunkten.</summary>
    float Breite { get; }

    /// <summary>Hoehe der Bildflaeche in Bildpunkten.</summary>
    float Hoehe { get; }

    /// <summary>Funde der letzten Pruefung des Entwurfs (Liste rechts; rot ist der Schatten nur bei einem neuen roten Fund).</summary>
    IReadOnlyList<StadtbauFund> Funde { get; }

    /// <summary>Kamera hat sich bewegt: neues Bild.</summary>
    void AnfordernBild();

    /// <summary>Raster, Auswahl und Schatten neu zeichnen.</summary>
    void NeuZeichnen();

    /// <summary>Text in der Statuszeile.</summary>
    void Melden(string text);
}
