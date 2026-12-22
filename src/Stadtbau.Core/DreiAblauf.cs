using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.83.0 Schritt 1 (Weisung P12-996/999, WG-08 Abschnitt 2): was eine 3D-Ansicht zum Bauen braucht, ohne Oberflaeche. Hierher
/// kam die Auswertung von Maus und Finger der alten 3D-Ansicht (<c>DreiBedienung</c> des Avalonia-Werkzeugs): Waehlen per Strahl,
/// Setzen mit Schatten gruen/rot (Pruefung im Hintergrund, der neueste Wunsch gewinnt), Ziehen und Punkt zu Punkt, Mehrfachauswahl,
/// Gruppe, Reihe, Drehgriff, Tuer, Gelaende-Pinsel, Massband und die Kamera (Maus, zwei Finger, Knoepfe). Jeder Schritt am Projekt
/// laeuft ueber <see cref="AussenAblauf"/> (dieselben Schritte wie die Draufsicht). Die alte 3D-Ansicht und das Godot-Werkzeug
/// rufen beide dasselbe: gleiche Eingabe = gleiche Datei durch Bauart. Die Oberflaeche liefert nur Bildgroesse, Kamera und die
/// Kaesten der gebauten Haeuser (<see cref="IDreiBild"/>) und zeichnet, was hier steht.
/// Nico 17.12.2026 (P12-996): im Godot-Werkzeug gibt es keine Figur; <see cref="FigurLaufen"/> nutzt nur noch die alte Ansicht.
/// </summary>
public sealed partial class DreiAblauf
{
    private readonly AussenAblauf _karte;
    private readonly IDreiBild _bild;
    private Fingergeste _geste = new();
    private readonly Dictionary<long, Punkt> _finger = [];
    private double _winkel;

    private enum Griff { Keiner, Bauen, Schieben, Drehen }

    private Griff _griff;
    private Punkt _letzt;
    private Vector2? _ziehStart;

    // Welle Z: Ziehen von Punkt zu Punkt (Anfang in dieser Geste, Rechtsklick ohne Bewegung bricht ab)
    private bool _anfangInDieserGeste;
    private Punkt? _rechtsStart;
    private bool _rechtsBewegt;

    // Schatten
    private Bauen3D.Vorschau? _vorschau;
    private bool _ziehen;
    private (double, double)? _schluessel;
    private bool? _passt;
    private string? _grund;
    private int _nr;
    private bool _laeuft;
    private int _standNr;
    private int _basisNr = -1;
    private List<StadtbauFund>? _basis;

    /// <summary>Gegenprobe im Start-Test: Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => _geste = new Fingergeste(altFuerTests: value); }

    public DreiAblauf(AussenAblauf karte, IDreiBild bild)
    {
        _karte = karte;
        _bild = bild;
        _karte.AuswahlGeaendert += () =>
        {
            if (_karte.SetzenArt is null && !_ziehen)
            {
                SchattenWeg();
            }
            _bild.NeuZeichnen();
        };
        // Welle Z: ohne Anfang gibt es keinen Schatten (gesetzt, abgebrochen)
        _karte.ZiehenGeaendert += () =>
        {
            if (_karte.ZiehAnfang is null)
            {
                SchattenWeg();
            }
            _bild.NeuZeichnen();
        };
        // S 0.51.0: die Nachpruefung der Ausstattung ist fertig: Schatten mit dem geprueften Plan neu bauen (gleich dem Schritt)
        _karte.ZugGeprueft += () =>
        {
            if (Projekt is { } proj && _karte.ZiehArtAktiv is { } art && _karte.ZiehAnfang is { } a && _karte.ZiehZiel is { } z && _vorschau is not null)
            {
                _vorschau = Bauen3D.Ziehen(proj.AussenStand, art, a.X, a.Y, z.X, z.Y, _karte.Raster, _karte.ZugAktiv ? _karte.ZugVorlage : null, _karte.ZugVorschau);
                PruefungAnstossen();
                _bild.NeuZeichnen();
            }
        };
        // S 0.27.0: Massband (gleiche Messung wie in der Draufsicht)
        _karte.MassbandGeaendert += _bild.NeuZeichnen;
        // Welle E4 Nachtrag (P12-249): Pinsel an/aus oder anderer Pinsel, ein angefangener Zug faellt weg
        _karte.PinselGeaendert += () =>
        {
            _pinselZug.Clear();
            _bild.NeuZeichnen();
        };
        // S 0.28.0: Tuer setzen (Vorschau, Modus); die Tueren des Modells aus der schon gebauten 3D-Szene
        _karte.TuerModusGeaendert += () =>
        {
            if (_karte.TuerFuer is not null && _bild.Szene is { } sz)
            {
                _karte.TuerModellTuerenAus(sz);
            }
            _bild.NeuZeichnen();
        };
        // S 0.9.1 (Weisung P12-53 Teil A): Setzen abgewaehlt, dann verschwindet der Schatten sofort
        _karte.SetzenGeaendert += () =>
        {
            if (_karte.SetzenArt is null && !_ziehen)
            {
                SchattenWeg();
            }
            _bild.NeuZeichnen();
        };
    }

    /// <summary>Der Ablauf der Karte, ueber den jeder Schritt geht.</summary>
    public AussenAblauf Karte => _karte;

    /// <summary>Schalter „Figur laufen lassen“ (nur alte Ansicht): Tippen laesst die Figur laufen, gebaut wird nichts.</summary>
    public bool FigurLaufen { get; set; }

    /// <summary>Zeit des letzten Schattens bis zum fertigen Umriss in ms (Start-Test „3D Schatten folgt“).</summary>
    public double SchattenMs { get; private set; }

    /// <summary>Gruen (true), rot (false) oder noch in Pruefung (null); null auch ohne Schatten.</summary>
    public bool? Passt => _vorschau is null ? null : _passt;

    /// <summary>Gibt es gerade einen Schatten am Boden?</summary>
    public bool SchattenDa => _vorschau is { Umriss.Count: > 0 };

    /// <summary>Umrisse des Schattens am Boden (Welt, x/y der Karte); leer = kein Schatten.</summary>
    public IReadOnlyList<Vector2[]> SchattenUmriss => _vorschau?.Umriss ?? [];

    public string? SchattenText => _vorschau is null ? null : Texte.Schatten(_passt, _grund);

    /// <summary>Wird gerade ein Stueck oder eine Gruppe gezogen (dann kein Rahmen um die Auswahl)?</summary>
    public bool ZiehtStueck => _ziehen;

    /// <summary>Letzter Abbruch der Schatten-Pruefung (Start-Test meldet ihn).</summary>
    public string? Abbruch { get; private set; }

    /// <summary>Pruefung des Schattens ist fertig (Start-Test).</summary>
    public event Action? SchattenGeprueft;

    public Projekt? Projekt => _karte.Projekt;

    private Kamera? Kamera => _bild.Kamera;

    private float Breite => _bild.Breite;

    private float Hoehe => _bild.Hoehe;

    /// <summary>Der Stand draussen hat sich geaendert: Funde von vorher neu rechnen, Schatten neu.</summary>
    public void StandGeaendert()
    {
        _standNr++;
        _basis = null;
        if (_karte.SetzenArt is not null && _schluessel is not null && _letztBoden is { } b)
        {
            _schluessel = null;
            SchattenSetzen(b.X, b.Y);
        }
        else if (!_ziehen)
        {
            SchattenWeg();
        }
        _bild.NeuZeichnen();
    }

    private Vector2? _letztBoden;

    // ---- Kamera -----------------------------------------------------------------------------------

    public void Kippen(float grad)
    {
        if (Kamera is { } k)
        {
            k.Neigung = Bauen3D.Kippen(k.Neigung, grad);
            _bild.AnfordernBild();
        }
    }

    public void GanzeStadt()
    {
        if (Kamera is { } k && Projekt is { } p)
        {
            var (x, z, abstand) = Bauen3D.GanzeStadt(p.AussenStand);
            k.Setzen(x, z);
            k.Zoomen(k.Abstand / abstand);
            k.Neigung = Bauen3D.NeigungMax - 15;
            _bild.AnfordernBild();
        }
    }

    /// <summary>Welle S 0.33.0 (Sammelliste 273): Kamera faehrt zur Weltstelle (x, y der Karte); Neigung, Drehung und Abstand bleiben.</summary>
    public void Hinfahren(double x, double y)
    {
        if (Kamera is { } k)
        {
            k.Setzen((float)x, (float)y);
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

    public Vector2? BodenAn(Punkt p) => Kamera?.Boden((float)p.X, (float)p.Y, Breite, Hoehe);

    /// <summary>Weltstelle (x, y der Karte) als Bildpunkt (null = hinter der Kamera).</summary>
    public Punkt? Bildpunkt(double x, double y) =>
        Kamera is { } k && k.Bildpunkt(new Vector3((float)x, Bauen3D.SchattenHoehe, (float)y), Breite, Hoehe) is { } b ? new Punkt(b.X, b.Y) : null;

    private List<Bauen3D.Kasten> Haeuser(Projekt proj)
    {
        var szene = _bild.Haeuser;
        return Bauen3D.Haeuser(proj.AussenStand, szene is null ? null : f => Bauen3D.HoeheAus(szene, f));
    }

    /// <summary>Stueck unter dem Bildpunkt (Fassade zuerst, sonst Boden wie in der Draufsicht).</summary>
    public AussenStelle? TrefferAn(Punkt p)
    {
        if (Kamera is not { } k || Projekt is not { } proj || k.Strahl((float)p.X, (float)p.Y, Breite, Hoehe) is not { } strahl)
        {
            return null;
        }
        return Bauen3D.Treffer(proj.AussenStand, strahl.Start, strahl.Richtung, Haeuser(proj), Bauen3D.Greifen(k.Abstand));
    }

    // ---- Eingabe ----------------------------------------------------------------------------------

    /// <summary>Ein Druck von Maus oder Finger (Bildpunkte der Bildflaeche).</summary>
    /// <param name="Id">Zeiger (Maus oder Finger).</param>
    /// <param name="Maus">Maus (sonst Finger oder Stift).</param>
    /// <param name="Links">linke Maustaste (bei Fingern ohne Bedeutung).</param>
    /// <param name="Rechts">rechte Maustaste.</param>
    /// <param name="Mitte">mittlere Maustaste.</param>
    /// <param name="Umschalt">Umschalttaste gehalten.</param>
    /// <param name="Leertaste">Leertaste gehalten (schiebt wie die mittlere Taste).</param>
    /// <param name="Klicks">Anzahl schneller Klicks (2 = Doppelklick).</param>
    public readonly record struct Druck(long Id, double X, double Y, bool Maus, bool Links = true, bool Rechts = false, bool Mitte = false,
        bool Umschalt = false, bool Leertaste = false, int Klicks = 1);

    public void Druecken(Druck e)
    {
        var p = new Punkt(e.X, e.Y);
        if (_drehZeiger is not null)
        {
            return;
        }
        if (!_geste.Aktiv && !FigurLaufen && GriffMitte is { } gm && Drehgriff.Getroffen(gm.X, gm.Y, p.X, p.Y) && !(e.Maus && !e.Links))
        {
            // Welle E: Drehgriff wie in der Draufsicht (ein Finger dreht in Rasten, zwei Finger bleiben bei der Kamera)
            _drehZeiger = e.Id;
            _drehPunkt = p;
            _bild.NeuZeichnen();
            return;
        }
        if (e.Maus && !_geste.Aktiv)
        {
            if (e.Rechts)
            {
                _griff = Griff.Drehen;
                _letzt = p;
                _rechtsStart = p;
                _rechtsBewegt = false;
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
        if (erster)
        {
            _anfangInDieserGeste = false;
            _reiheAnfangHier = false;
            _mehr = null;
        }
        var bauen = !FigurLaufen && Projekt is { NurLesen: false };
        if (Malt)
        {
            // Welle E4 Nachtrag (P12-249): der Pinsel malt auch in 3D; ein Finger oder die linke Maustaste zieht den Zug
            if (erster && bauen)
            {
                PinselDruecken(p);
            }
            Anwenden(_geste.Druecken(e.Id, p.X, p.Y, bauen));
            return;
        }
        if (_karte.TuerFuer is not null && !FigurLaufen)
        {
            // S 0.28.0: ein Finger setzt und zieht die Tuer, zwei Finger bewegen die Kamera
            Anwenden(_geste.Druecken(e.Id, p.X, p.Y, bauen));
            if (erster && bauen && TuerPunktAn(p) is { } tp)
            {
                _karte.TuerVorschauAn(tp.X, tp.Y);
            }
            return;
        }
        AussenStelle? s = null;
        if (!FigurLaufen && _karte.SetzenArt is null && !_karte.MassbandAn && erster)
        {
            s = TrefferAn(p);
            if (MehrDrucken(e.Umschalt && e.Maus, s, p))
            {
                // S 0.30.0: Umschalt, „Mehrere wählen“ oder ein Stueck der Gruppe: ein Finger zieht Gruppe oder Rahmen
                Anwenden(_geste.Druecken(e.Id, p.X, p.Y, true));
                return;
            }
        }
        // beim Setzen zieht der Finger den Schatten mit (am Tablet gibt es kein Schweben)
        Anwenden(_geste.Druecken(e.Id, p.X, p.Y, bauen && (s is not null || _karte.SetzenArt is not null)));
        if (!erster || FigurLaufen)
        {
            return;
        }
        if (_karte.SetzenArt is not null)
        {
            if (bauen && !_karte.ReiheAktiv)
            {
                SchattenAn(p);
            }
            return;
        }
        if (e.Klicks == 2 && s is not null && _karte.InnenOeffnen(s))
        {
            return;
        }
        if (Projekt is not null && !_karte.MassbandAn)
        {
            _karte.WaehlenMitMeldung(s);
        }
        _ziehStart = BodenAn(p);
    }

    /// <summary>Zeiger bewegt sich (auch ohne Druck: Maus schwebt).</summary>
    public void Bewegen(long id, double x, double y, bool maus)
    {
        var p = new Punkt(x, y);
        if (_drehZeiger is { } dz)
        {
            if (dz == id)
            {
                _drehPunkt = p;
                _bild.NeuZeichnen();
            }
            return;
        }
        switch (_griff)
        {
            case Griff.Drehen when Kamera is { } k:
                if (_rechtsStart is { } rs && Math.Abs(p.X - rs.X) + Math.Abs(p.Y - rs.Y) > 4)
                {
                    _rechtsBewegt = true;
                }
                k.Drehen((float)((p.X - _letzt.X) * 0.4));
                k.Neigung = Bauen3D.Kippen(k.Neigung, (float)((p.Y - _letzt.Y) * 0.3));
                _letzt = p;
                _bild.AnfordernBild();
                return;
            case Griff.Schieben when Kamera is { } k:
                k.Verschieben((float)(p.X - _letzt.X), (float)(p.Y - _letzt.Y), Hoehe);
                _letzt = p;
                _bild.AnfordernBild();
                return;
            case Griff.Keiner:
                // Maus schwebt: beim Setzen folgt der Schatten
                if (maus && _karte.SetzenArt is not null && !FigurLaufen && Projekt is { NurLesen: false })
                {
                    if (_karte.ReiheAktiv)
                    {
                        // S 0.30.0: Reihe, die Vorschau folgt der Maus ab dem Anfang
                        if (_karte.ReiheAnfang is not null && BodenAn(p) is { } rb)
                        {
                            _karte.ReiheZielSetzen(rb.X, rb.Y);
                        }
                    }
                    else
                    {
                        SchattenAn(p);
                    }
                }
                // S 0.27.0: Massband, das Ende folgt der Maus
                if (maus && _karte.MassbandAn && !FigurLaufen && Kamera is { } mk && BodenAn(p) is { } mb)
                {
                    _karte.MassbandSchweben3D(mb.X, mb.Y, Bauen3D.Greifen(mk.Abstand));
                    _bild.NeuZeichnen();
                }
                return;
        }
        if (_finger.ContainsKey(id))
        {
            _finger[id] = p;
        }
        Anwenden(_geste.Bewegen(id, p.X, p.Y));
    }

    /// <summary>Zeiger losgelassen; true = die Oberflaeche gibt den Zeiger frei.</summary>
    public void Loslassen(long id, double x, double y)
    {
        var p = new Punkt(x, y);
        if (_drehZeiger is { } dz)
        {
            if (dz == id)
            {
                GriffLoslassen(p);
            }
            return;
        }
        if (_griff is Griff.Drehen or Griff.Schieben)
        {
            // Welle Z: Rechtsklick ohne Bewegung bricht das Ziehen ab (erst den Anfang, dann das Ziehen selbst)
            if (_griff == Griff.Drehen && _rechtsStart is not null && !_rechtsBewegt && _karte.ZiehArtAktiv is not null && !_karte.ZiehAbbrechen())
            {
                _karte.SetzenBeenden();
            }
            else if (_griff == Griff.Drehen && _rechtsStart is not null && !_rechtsBewegt && _karte.ReiheAktiv && !_karte.ReiheAbbrechen())
            {
                _karte.SetzenBeenden();
            }
            else if (_griff == Griff.Drehen && _rechtsStart is not null && !_rechtsBewegt && _karte.GelaendePinsel is not null)
            {
                // wie in der Draufsicht: Rechtsklick ohne Bewegung beendet den Pinsel
                _karte.GelaendePinsel = null;
            }
            _rechtsStart = null;
            _griff = Griff.Keiner;
            return;
        }
        // zuerst auswerten, dann freigeben (wie die Draufsicht, Lehre S 0.5.1)
        Anwenden(_geste.Loslassen(id));
        _finger.Remove(id);
        if (!_geste.Aktiv)
        {
            _griff = Griff.Keiner;
        }
    }

    /// <summary>Zeiger ist verloren (Fenster verlassen, Oberflaeche nimmt ihn weg).</summary>
    public void Verloren(long id)
    {
        if (_drehZeiger == id)
        {
            _drehZeiger = null;
            _bild.NeuZeichnen();
            return;
        }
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
        if (Malt && PinselAnwenden(s))
        {
            return;
        }
        if (_karte.TuerFuer is not null && !FigurLaufen && TuerAnwenden(s))
        {
            return;
        }
        if (Reiht && ReiheAnwenden(s))
        {
            return;
        }
        if (_mehr is not null && MehrAnwenden(s))
        {
            return;
        }
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen when FigurLaufen:
                _bild.FigurTippen(s.X, s.Y);
                break;
            case Fingergeste.Art.Tippen when _karte.MassbandAn && !FigurLaufen:
                MassbandTippen(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.Tippen when Zieht && BodenAn(new Punkt(s.X, s.Y)) is { } b:
                ZiehenTippen(b);
                break;
            case Fingergeste.Art.StueckZiehen when Zieht:
                if (_karte.ZiehAnfang is null && BodenAn(new Punkt(s.X - s.Dx, s.Y - s.Dy)) is { } start)
                {
                    _karte.ZiehAnfangSetzen(start.X, start.Y);
                    _anfangInDieserGeste = true;
                }
                SchattenAn(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.StueckFertig when Zieht && BodenAn(new Punkt(s.X, s.Y)) is { } b:
                SchattenWeg();
                _karte.ZiehenBis(b.X, b.Y);
                break;
            case Fingergeste.Art.StueckAbbrechen when Zieht:
                // ein zweiter Finger: die Kamera bewegt sich, ein eben erst begonnener Anfang faellt weg
                if (_anfangInDieserGeste)
                {
                    _karte.ZiehAnfangVerwerfen();
                }
                SchattenWeg();
                break;
            case Fingergeste.Art.Tippen when _karte.SetzenArt is not null:
            case Fingergeste.Art.StueckFertig when _karte.SetzenArt is not null:
                SetzenAn(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.StueckZiehen when _karte.SetzenArt is not null:
                SchattenAn(new Punkt(s.X, s.Y));
                break;
            case Fingergeste.Art.StueckZiehen when _karte.Auswahl is not null && _ziehStart is { } a && BodenAn(new Punkt(s.X, s.Y)) is { } b:
                ZiehenVorschau(b.X - a.X, b.Y - a.Y);
                break;
            case Fingergeste.Art.StueckFertig when _ziehen:
            {
                _ziehen = false;
                var (dx, dy) = _ziehDelta;
                SchattenWeg();
                _karte.Verschieben(dx, dy);
                break;
            }
            case Fingergeste.Art.StueckAbbrechen:
                if (_ziehen)
                {
                    _ziehen = false;
                    SchattenWeg();
                }
                break;
            case Fingergeste.Art.AnsichtSchieben when Kamera is { } k:
                k.Verschieben((float)s.Dx, (float)s.Dy, Hoehe);
                _bild.AnfordernBild();
                break;
            case Fingergeste.Art.Zoomen when Kamera is { } k:
            {
                k.Zoomen((float)s.Faktor);
                // zwei Finger gemeinsam hoch = steiler (mehr von oben), Drehung der Finger dreht die Kamera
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

    /// <summary>S 0.27.0: ein Tipp mit dem Massband am Boden (auch fuer den Start-Test).</summary>
    public void MassbandTippen(Punkt p)
    {
        if (Kamera is { } k && BodenAn(p) is { } b)
        {
            _karte.MassbandTippen(b.X, b.Y, Bauen3D.Greifen(k.Abstand), dreiD: true);
        }
    }

    private bool Zieht => _karte.ZiehArtAktiv is not null && !FigurLaufen && Projekt is { NurLesen: false };

    /// <summary>Welle Z: erster Tipp = Anfang, zweiter Tipp = bis hierher ziehen (ein Schritt ueber die Draufsicht).</summary>
    private void ZiehenTippen(Vector2 b)
    {
        if (_karte.ZiehAnfang is null)
        {
            _karte.ZiehAnfangSetzen(b.X, b.Y);
        }
        else
        {
            SchattenWeg();
            _karte.ZiehenBis(b.X, b.Y);
        }
    }

    /// <summary>Start-Test: Tippen beim Ziehen an einem Bildpunkt (Anfang oder Ende).</summary>
    public void ZiehenTippenFuerTests(Punkt p)
    {
        if (BodenAn(p) is { } b)
        {
            ZiehenTippen(b);
        }
    }

    /// <summary>Setzen an einem Bildpunkt (Tippen oder Start-Test): ein Schritt im Verlauf ueber die Draufsicht.</summary>
    public AussenStelle? SetzenAn(Punkt p)
    {
        if (BodenAn(p) is not { } b)
        {
            return null;
        }
        SchattenWeg();
        return _karte.SetzenAn(b.X, b.Y);
    }

    // ---- Schatten ---------------------------------------------------------------------------------

    private (double, double) _ziehDelta;

    /// <summary>Schatten fuer das naechste gesetzte Stueck unter dem Bildpunkt (Schweben, Finger beim Setzen).</summary>
    public void SchattenAn(Punkt p)
    {
        if (BodenAn(p) is { } b)
        {
            SchattenSetzen(b.X, b.Y);
        }
    }

    private double Schritt => _karte.Raster ? Bearbeitung.Raster : Bearbeitung.RasterFein;

    private (double, double) Runden(double x, double y) => (Math.Round(x / Schritt) * Schritt, Math.Round(y / Schritt) * Schritt);

    private void SchattenSetzen(double x, double y)
    {
        if (Projekt is not { } proj || _karte.SetzenArt is not { } art)
        {
            return;
        }
        _letztBoden = new Vector2((float)x, (float)y);
        var schluessel = Runden(x, y);
        if (_schluessel == schluessel && _vorschau is not null)
        {
            return;
        }
        if (_karte.ZiehArtAktiv is { } ziehArt)
        {
            // Welle Z: Vorschau vom Anfang bis hier, gleich dem echten Schritt (Bauen3D.Ziehen auf einer Kopie)
            if (_karte.ZiehAnfang is not { } a)
            {
                SchattenWeg();
                return;
            }
            _schluessel = schluessel;
            var zuhr = Stopwatch.StartNew();
            _karte.ZiehZielSetzen(x, y);
            _vorschau = Bauen3D.Ziehen(proj.AussenStand, ziehArt, a.X, a.Y, x, y, _karte.Raster, _karte.ZugAktiv ? _karte.ZugVorlage : null, _karte.ZugVorschau);
            SchattenMs = zuhr.Elapsed.TotalMilliseconds;
            PruefungAnstossen();
            return;
        }
        _schluessel = schluessel;
        var uhr = Stopwatch.StartNew();
        var dreh = AussenAblauf.DrehbarBeimSetzen(art) ? _karte.SetzenDreh : 0;
        _vorschau = Bauen3D.Setzen(proj.AussenStand, art, x, y, _karte.Raster, _karte.SetzenModell, dreh, _karte.SetzenBlueprint);
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        PruefungAnstossen();
    }

    private void ZiehenVorschau(double dx, double dy)
    {
        if (Projekt is not { } proj || _karte.Auswahl is not { } s)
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
        _vorschau = Bauen3D.Verschieben(proj.AussenStand, s, dx, dy, _karte.Raster);
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        PruefungAnstossen();
    }

    /// <summary>Schatten weg (gesetzt, abgebrochen, anderes Werkzeug).</summary>
    public void SchattenWeg()
    {
        _vorschau = null;
        _schluessel = null;
        _passt = null;
        _grund = null;
        _nr++;
        _bild.NeuZeichnen();
    }

    private void PruefungAnstossen()
    {
        _nr++;
        if (_vorschau is { Stelle: null } v)
        {
            _passt = false;
            _grund = v.Grund;
            SchattenGeprueft?.Invoke();
        }
        else
        {
            _passt = null;
            _grund = null;
            PruefungStarten();
        }
        _bild.NeuZeichnen();
    }

    private void PruefungStarten()
    {
        if (_laeuft || _vorschau is not { Stelle: not null } v || Projekt is not { } proj)
        {
            return;
        }
        _laeuft = true;
        var nr = _nr;
        var standNr = _standNr;
        var basis = _basisNr == standNr ? _basis : null;
        var vorherStand = basis is null ? (PyObjekt)Py.Kopie(proj.AussenStand)! : null;
        var fassung = proj.Basis;
        var innen = proj.Innenraeume();
        var daten = proj.Daten;
        var vorrat = proj.PruefVorrat;
        var nachher = v.Stand;
        // S 0.26.0: mit den automatischen Laternen des echten Schritts (gleiche Funde wie danach in der Liste)
        var laternen = proj.LaternenFuerVorschau();
        _ = Task.Run(() =>
        {
            var vorher = basis ?? Bauen3D.Pruefen(vorherStand!, fassung, innen, daten, vorrat);
            return (vorher, neu: Bauen3D.NeuRot(vorher, Bauen3D.Pruefen(laternen(nachher), fassung, innen, daten, vorrat)));
        }).ContinueWith(t => _karte.Zurueck(() =>
        {
            _laeuft = false;
            if (t.IsFaulted)
            {
                // die Liste „Prüfungen draußen“ meldet denselben Abbruch; der Schatten bleibt grau
                Abbruch = t.Exception?.InnerException?.Message;
                return;
            }
            if (standNr == _standNr)
            {
                _basis = t.Result.vorher;
                _basisNr = standNr;
            }
            if (nr == _nr && standNr == _standNr)
            {
                _passt = t.Result.neu is null;
                _grund = t.Result.neu?.Text;
                SchattenGeprueft?.Invoke();
                _bild.NeuZeichnen();
                return;
            }
            // inzwischen ein neuerer Wunsch: den neuesten pruefen
            PruefungStarten();
        }), TaskScheduler.Default);
    }

    // ---- Drehgriff (Welle E) -----------------------------------------------------------------------

    private long? _drehZeiger;
    private Punkt _drehPunkt;

    /// <summary>Wird der Drehgriff gerade gezogen? Dann der Punkt des Zeigers.</summary>
    public Punkt? DrehPunkt => _drehZeiger is null ? null : _drehPunkt;

    /// <summary>Mitte des gewaehlten Stuecks im Bild, wenn es einen Drehgriff hat.</summary>
    public Punkt? GriffMitte
    {
        get
        {
            if (Kamera is null || Projekt is not { NurLesen: false } proj || _karte.SetzenArt is not null || _ziehen || _karte.Auswahl is not { } s
                || !AussenBearbeitung.Gueltig(proj.AussenStand, s) || AussenBearbeitung.DrehenNicht(proj.AussenStand, s) is not null
                || (AussenBearbeitung.MitEckpunkten(s.Art) && s.Punkt >= 0))
            {
                return null;
            }
            var m = AussenBearbeitung.Alle(proj.AussenStand).FirstOrDefault(z => z.Stelle == s);
            return Bildpunkt(m.X, m.Y);
        }
    }

    /// <summary>Lage des Drehgriffs im Bild (Start-Test).</summary>
    public Punkt? Griff3D => GriffMitte is { } m ? new Punkt(Drehgriff.Lage(m.X, m.Y).X, Drehgriff.Lage(m.X, m.Y).Y) : null;

    /// <summary>Grad, um die der gezogene Drehgriff gerade dreht (null = er wird nicht gezogen).</summary>
    public int? DrehGrad => _drehZeiger is not null && GriffMitte is { } m && _karte.Auswahl is { } s
        ? Drehgriff.Grad(m.X, m.Y, _drehPunkt.X, _drehPunkt.Y, AussenBearbeitung.DrehSchritt(s.Art)) : null;

    private void GriffLoslassen(Punkt p)
    {
        _drehZeiger = null;
        if (GriffMitte is { } m && _karte.Auswahl is { } s)
        {
            _karte.DrehenUm(Drehgriff.Grad(m.X, m.Y, p.X, p.Y, AussenBearbeitung.DrehSchritt(s.Art)));
        }
        _bild.NeuZeichnen();
    }

    /// <summary>Start-Test: Drehgriff von seiner Lage bis (x, y) ziehen.</summary>
    public void GriffZiehenFuerTests(double x, double y)
    {
        if (Griff3D is { } g)
        {
            _drehZeiger = -1;
            _drehPunkt = g;
            GriffLoslassen(new Punkt(x, y));
        }
    }
}

/// <summary>Was <see cref="DreiAblauf"/> von der Oberflaeche braucht (alte 3D-Ansicht, Godot-Werkzeug).</summary>
public interface IDreiBild
{
    /// <summary>Kamera der Engine (null = noch keine Stadt).</summary>
    Kamera? Kamera { get; }

    /// <summary>Breite der Bildflaeche in Bildpunkten.</summary>
    float Breite { get; }

    /// <summary>Hoehe der Bildflaeche in Bildpunkten.</summary>
    float Hoehe { get; }

    /// <summary>Kaesten der gebauten Haeuser (Hoehe fuer die Treffer); null = keine Szene.</summary>
    IReadOnlyList<(Vector3 Min, Vector3 Max)>? Haeuser { get; }

    /// <summary>Gebaute Szene (Tueren der Modelle beim Tuer-Setzen); null = keine.</summary>
    StadtSzene? Szene { get; }

    /// <summary>Kamera hat sich bewegt: neues Bild.</summary>
    void AnfordernBild();

    /// <summary>Anzeigen (Schatten, Rahmen, Griff) neu zeichnen.</summary>
    void NeuZeichnen();

    /// <summary>„Figur laufen lassen“: Tipp an den Bildpunkt (nur alte Ansicht; das Godot-Werkzeug hat keine Figur, P12-996).</summary>
    void FigurTippen(double x, double y);
}
