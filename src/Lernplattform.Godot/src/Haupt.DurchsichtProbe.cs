using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.66.1 (Weisung GU-28 Punkt 3, Lenovo A 1.66.0: erstes Durchsicht-Bild Steher, mit Durchsicht 30 statt 52 Bilder/s): Schritt
/// "Durchsicht" des Start-Tests (<c>--startmessung</c>). Die Figur steht zu Hause, die Kamera wie im Spiel. Zuerst
/// <see cref="DpBilder"/> Bilder ohne Durchsicht (alle Haeuser undurchsichtig erzwungen), dann wird das Haus, das der Kamera am
/// naechsten im Bild steht, durchsichtig erzwungen (wie wenn es zwischen Kamera und Figur stuende): das erste Bild damit (hoechstes der
/// ersten <see cref="DpErsteBilder"/> Bilder) und danach <see cref="DpBilder"/> Bilder mit Durchsicht. Messpunkte "Durchsicht erstes
/// Bild", "Durchsicht Mitte ohne", "Durchsicht Mitte mit"; Grenzen (Nico, Weisung GU-29 Nachtrag) in <see cref="SmDurchsichtGrenzen"/>.
/// Mit <c>--nur-durchsicht</c> nur Platzwahl, Figur, Tafel zu und dieser Schritt (Runde "durchsicht_mali" in startmessung.sh, Weg wie
/// am Lenovo: Godot ohne Tiefen-Vorpass, frischer Shader-Speicher).
/// </summary>
public partial class Haupt
{
    /// <summary>Bilder je Teil (ohne, mit).</summary>
    private const int DpBilder = 90;

    /// <summary>So viele Bilder nach dem Umschalten zaehlen als "erstes Bild" (das Umschalten wirkt im Bild danach).</summary>
    private const int DpErsteBilder = 3;

    /// <summary>Nico 19.12.2026 13:28 MEZ (Weisung GU-29 Nachtrag, fest, nie lockern): das erste Durchsicht-Bild darf hoechstens so viel
    /// laenger sein als die Mitte mit Durchsicht.</summary>
    public const double DpErstesZuschlagMs = 100;

    /// <summary>Nico 19.12.2026 13:28 MEZ (Weisung GU-29 Nachtrag, fest, nie lockern): Mitte je Bild mit Durchsicht hoechstens so viel
    /// mal die Mitte ohne (1,25 = mindestens 80 % der Bilder/s).</summary>
    public const double DpMitFaktor = 1.25;

    /// <summary>Erzwungene Durchsicht der Probe: null = keine Probe, "" = kein Haus durchsichtig, sonst die Haus-Kennung.</summary>
    private string? _durchErzwungen;

    private int _dpPhase = -1;
    private int _dpBilder;
    private double _dpLetztes = -1;
    private double _dpErstes;
    private readonly List<double> _dpOhne = [], _dpMit = [];
    private readonly List<double> _dpAufrufeOhne = [], _dpAufrufeMit = [], _dpDreieckeOhne = [], _dpDreieckeMit = [];

    private bool SmDurchsichtFertig() => _dpPhase == 3;

    private void SmDurchsichtStarten()
    {
        if (Arg("--ohne-durchsicht"))
        {
            throw new InvalidOperationException("Durchsicht ist mit --ohne-durchsicht aus");
        }
        _durchErzwungen = "";
        (_dpPhase, _dpBilder, _dpLetztes, _dpErstes) = (0, 0, -1, 0);
        foreach (var l in (List<double>[])[_dpOhne, _dpMit, _dpAufrufeOhne, _dpAufrufeMit, _dpDreieckeOhne, _dpDreieckeMit])
        {
            l.Clear();
        }
    }

    /// <summary>Haus, das der Kamera am naechsten ist und dessen Mitte im Bild liegt (null = keins).</summary>
    private string? DpHausWaehlen()
    {
        if (_netzeJeHaus is null || _netzKnoten is null)
        {
            return null;
        }
        var auge = _kamera.GlobalPosition;
        (string Id, float Abstand)? beste = null;
        foreach (var (id, netze) in _netzeJeHaus)
        {
            Aabb? box = null;
            foreach (var i in netze)
            {
                if (_netzKnoten[i] is { Mesh: { } m } k && k.IsVisibleInTree())
                {
                    var b = k.GlobalTransform * m.GetAabb();
                    box = box is { } x ? x.Merge(b) : b;
                }
            }
            if (box is not { } bx || !_kamera.IsPositionInFrustum(bx.GetCenter()))
            {
                continue;
            }
            var abstand = bx.GetCenter().DistanceTo(auge);
            if (beste is null || abstand < beste.Value.Abstand)
            {
                beste = (id, abstand);
            }
        }
        return beste?.Id;
    }

    /// <summary>Je Bild, solange der Schritt "Durchsicht" laeuft (aus <see cref="StartmessungTakt"/>).</summary>
    private void SmDurchsichtTakt(double jetzt)
    {
        if (_dpPhase is < 0 or 3)
        {
            return;
        }
        var abstand = _dpLetztes > 0 ? jetzt - _dpLetztes : -1;
        _dpLetztes = jetzt;
        if (abstand < 0)
        {
            return;
        }
        switch (_dpPhase)
        {
            case 0:
                // erst nach dem Nachwaermen (wie im Spiel nach den ersten Sekunden); die ersten Bilder nach dem Erzwingen zaehlen nicht
                // (eine schon durchsichtige Flaeche wird zurueckgesetzt)
                if (!_nachwaermFertig)
                {
                    _dpBilder = 0;
                }
                else if (++_dpBilder > DpErsteBilder)
                {
                    _dpOhne.Add(abstand);
                    _dpAufrufeOhne.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
                    _dpDreieckeOhne.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
                }
                if (_dpOhne.Count >= DpBilder)
                {
                    _durchErzwungen = DpHausWaehlen() ?? throw new InvalidOperationException("kein Haus im Bild fuer die Durchsicht");
                    GD.Print("DURCHSICHTPROBE Haus " + _durchErzwungen);
                    (_dpPhase, _dpBilder) = (1, 0);
                }
                break;
            case 1:
                _dpErstes = Math.Max(_dpErstes, abstand);
                if (++_dpBilder >= DpErsteBilder)
                {
                    if (DurchsichtZahl == 0)
                    {
                        throw new InvalidOperationException("Haus " + _durchErzwungen + " wurde nicht durchsichtig");
                    }
                    (_dpPhase, _dpBilder) = (2, 0);
                }
                break;
            default:
                _dpMit.Add(abstand);
                _dpAufrufeMit.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
                _dpDreieckeMit.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
                if (_dpMit.Count >= DpBilder)
                {
                    SmDurchsichtGrenzen();
                    // A 1.66.1 (Weisung GU-29 Punkt 1): danach jeder weitere Weg der Mess-Fassung (DurchWege)
                    if (DurchWegeJetzt().Wege.Count > 1)
                    {
                        (_dpPhase, _dpWeg, _dpBilder, _dpWegErstes) = (4, 1, 0, 0);
                        _dpWegMs.Clear();
                        DurchWegeJetzt().Setzen(_dpWeg);
                    }
                    else
                    {
                        SmDurchsichtEnde();
                    }
                }
                break;
            case 4:
                SmDurchsichtWegTakt(abstand);
                break;
        }
    }

    /// <summary>A 1.66.1 (GU-29): Bilder je Weg nach dem Wechsel (die ersten <see cref="DpErsteBilder"/> zaehlen als "erstes Bild").</summary>
    private const int DpWegBilder = 30;

    private int _dpWeg;
    private double _dpWegErstes, _dpMitte0;
    private readonly List<double> _dpWegMs = [];

    private void SmDurchsichtEnde()
    {
        _dpPhase = 3;
        _durchErzwungen = null;
    }

    /// <summary>
    /// A 1.66.1 (Weisung GU-29 Punkt 1): Wechsel auf jeden weiteren Weg der Mess-Fassung, je Weg das erste Bild nach dem Wechsel und
    /// die Mitte von <see cref="DpWegBilder"/> Bildern. Grenze wie das erste Durchsicht-Bild (Nico GU-29 Nachtrag): erstes Bild nach dem
    /// Wechsel hoechstens Mitte mit (Weg 1) + <see cref="DpErstesZuschlagMs"/> ms (sonst uebersetzt der Wechsel am Geraet ein Programm
    /// und die Mess-Fassung selbst wuerde alle 10 s stocken). Am Ende wieder Weg 1.
    /// </summary>
    private void SmDurchsichtWegTakt(double abstand)
    {
        var w = DurchWegeJetzt();
        if (++_dpBilder <= DpErsteBilder)
        {
            _dpWegErstes = Math.Max(_dpWegErstes, abstand);
            return;
        }
        _dpWegMs.Add(abstand);
        if (_dpWegMs.Count < DpWegBilder)
        {
            return;
        }
        var inv = CultureInfo.InvariantCulture;
        var mitte = DpMitte(_dpWegMs);
        var name = w.Wege[_dpWeg].Name;
        GD.Print(string.Create(inv, $"DURCHSICHTPROBE Weg {_dpWeg + 1} ({name}): erstes nach Wechsel {_dpWegErstes:0.0} ms, Mitte {mitte:0.0} ms ({1000 / mitte:0.0} B/s)"));
        _sm!.Punkt("Durchsicht Weg " + (_dpWeg + 1) + " erstes Bild", _dpWegErstes);
        _sm.Punkt("Durchsicht Weg " + (_dpWeg + 1) + " Mitte", mitte);
        var faktor = Arg("--startmessung-grenzen-gegenprobe") ? 0.01 : 1;
        var grenze = (_dpMitte0 + DpErstesZuschlagMs) * faktor;
        if (_dpWegErstes > grenze)
        {
            _sm.Fehlt(string.Create(inv, $"Grenze: Durchsicht Wegwechsel Weg {_dpWeg + 1} ({name}) erstes Bild {_dpWegErstes:0.0} ms > {grenze:0.0} ms (Mitte mit Weg 1 + {DpErstesZuschlagMs * faktor:0.##} ms)"));
        }
        if (++_dpWeg < w.Wege.Count)
        {
            (_dpBilder, _dpWegErstes) = (0, 0);
            _dpWegMs.Clear();
            w.Setzen(_dpWeg);
            return;
        }
        w.Setzen(0);
        SmDurchsichtEnde();
    }

    private static double DpMitte(List<double> l)
    {
        var s = l.Order().ToList();
        return s[s.Count / 2];
    }

    /// <summary>Messpunkte und Grenzen; Gegenprobe (<c>--startmessung-grenzen-gegenprobe</c>): Grenzen ein Hundertstel, beide rot.</summary>
    private void SmDurchsichtGrenzen()
    {
        var faktor = Arg("--startmessung-grenzen-gegenprobe") ? 0.01 : 1;
        var ohne = DpMitte(_dpOhne);
        var mit = DpMitte(_dpMit);
        _dpMitte0 = mit;
        _sm!.Punkt("Durchsicht erstes Bild", _dpErstes);
        _sm.Punkt("Durchsicht Mitte ohne", ohne);
        _sm.Punkt("Durchsicht Mitte mit", mit);
        var inv = CultureInfo.InvariantCulture;
        GD.Print(string.Create(inv,
            $"DURCHSICHTPROBE erstes {_dpErstes:0.0} ms, Mitte ohne {ohne:0.0} ms ({1000 / ohne:0.0} B/s), mit {mit:0.0} ms ({1000 / mit:0.0} B/s), Hausteile {_durchTeile}, Dreiecke {_durchDreiecke}, Vorpass {(VorpassFuerDurchsicht() ? "an" : "aus")}, Aufrufe ohne {DpMitte(_dpAufrufeOhne):0} mit {DpMitte(_dpAufrufeMit):0}, Dreiecke im Bild ohne {DpMitte(_dpDreieckeOhne):0} mit {DpMitte(_dpDreieckeMit):0}"));
        var grenzeErstes = (mit + DpErstesZuschlagMs) * faktor;
        if (_dpErstes > grenzeErstes)
        {
            _sm.Fehlt(string.Create(inv, $"Grenze: Durchsicht erstes Bild {_dpErstes:0.0} ms > {grenzeErstes:0.0} ms (Mitte mit + {DpErstesZuschlagMs * faktor:0.##} ms)"));
        }
        var grenzeMit = ohne * DpMitFaktor * faktor;
        if (mit > grenzeMit)
        {
            _sm.Fehlt(string.Create(inv, $"Grenze: Durchsicht Mitte mit {mit:0.0} ms > {grenzeMit:0.0} ms ({DpMitFaktor * faktor:0.####} x Mitte ohne {ohne:0.0} ms)"));
        }
    }
}
