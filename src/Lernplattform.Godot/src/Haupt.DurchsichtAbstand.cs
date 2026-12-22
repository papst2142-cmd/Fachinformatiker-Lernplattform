using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45a, Nico 21.12.2026 15:49 MEZ: "umso naeher ich ranzoome an die Durchsicht, umso weiter fallen die FPS"):
/// Schritt "Durchsicht Abstand" des Start-Tests, nur in der Runde wie am Lenovo (<c>--nur-durchsicht</c>, startmessung.sh
/// "durchsicht_mali"). Ein festes Haus (das der Kamera am naechsten im Bild, einmal gewaehlt) wird aus festen Abstaenden
/// (<see cref="DaAbstaende"/>, fern bis ganz nah, gemessen von der Hauswand) angesehen; je Abstand <see cref="DaBilder"/> Bilder ohne
/// und mit Durchsicht dieses Hauses. Je Abstand: Mitte, 10-%- und 90-%-Wert (Streuung), Anteil des Hauses an der Bildflaeche,
/// Dreiecke und Aufrufe. Messpunkte "Durchsicht Abstand &lt;m&gt; m ohne/mit", nur Angabe (keine Grenze: die Software-Grafik der CI
/// zeigt den Einbruch des Lenovo nicht, Meldung GU-47). Nur Messung, nur mit <c>--durchsicht-abstand</c>: die Kamera des Spiels selbst
/// bleibt unveraendert, ausserhalb dieses Schritts gibt es keinen Eingriff.
/// </summary>
public partial class Haupt
{
    /// <summary>Abstaende von der Hauswand in Metern, fern bis ganz nah.</summary>
    internal static readonly float[] DaAbstaende = [40f, 20f, 10f, 5f, 2.5f];

    /// <summary>Bilder je Teil (ohne, mit) und Abstand.</summary>
    private const int DaBilder = 40;

    /// <summary>Bilder nach dem Setzen der Kamera bzw. dem Umschalten, die nicht zaehlen.</summary>
    private const int DaRuhe = 6;

    private string? _daHaus;
    private Aabb _daBox;
    private Vector3 _daRichtung;
    private int _daNr = -1, _daPhase = -1, _daBilder;
    private double _daLetztes = -1;
    private readonly List<double> _daOhne = [], _daMit = [];
    private double _daAnteil, _daDreieckeOhne, _daDreieckeMit, _daAufrufeOhne, _daAufrufeMit;

    /// <summary>Kamera dieses Schritts (nach KameraAnwenden): vor der Hauswand im Abstand, Blick auf die Hausmitte.</summary>
    private void DurchsichtAbstandKamera()
    {
        if (_daPhase < 0 || _daHaus is null)
        {
            return;
        }
        var mitte = _daBox.GetCenter();
        var halb = _daBox.Size * 0.5f;
        // Weg von der Mitte bis zur Wand in Blickrichtung (Kasten), dazu der Abstand
        var wand = Math.Min(Math.Abs(_daRichtung.X) > 1e-4f ? halb.X / Math.Abs(_daRichtung.X) : float.MaxValue,
            Math.Abs(_daRichtung.Z) > 1e-4f ? halb.Z / Math.Abs(_daRichtung.Z) : float.MaxValue);
        var auge = mitte + _daRichtung * (wand + DaAbstaende[_daNr]);
        _kamera.LookAtFromPosition(auge, mitte, Vector3.Up);
    }

    private void SmDurchsichtAbstandStarten(int nr)
    {
        if (_daHaus is null)
        {
            _daHaus = DpHausWaehlen() ?? throw new InvalidOperationException("kein Haus im Bild fuer die Durchsicht nach Abstand");
            _daBox = DaHausKasten(_daHaus) ?? throw new InvalidOperationException("Haus " + _daHaus + " ohne sichtbares Netz");
            var r = _kamera.GlobalPosition - _daBox.GetCenter();
            r.Y = 0;
            _daRichtung = r.LengthSquared() > 1e-6f ? r.Normalized() : Vector3.Back;
            GD.Print("DURCHSICHTABSTAND Haus " + _daHaus);
        }
        _durchErzwungen = "";
        (_daNr, _daPhase, _daBilder, _daLetztes) = (nr, 0, 0, -1);
        _daOhne.Clear();
        _daMit.Clear();
        (_daAnteil, _daDreieckeOhne, _daDreieckeMit, _daAufrufeOhne, _daAufrufeMit) = (0, 0, 0, 0, 0);
    }

    private bool SmDurchsichtAbstandFertig() => _daPhase == 9;

    private Aabb? DaHausKasten(string id)
    {
        Aabb? box = null;
        foreach (var i in _netzeJeHaus![id])
        {
            if (_netzKnoten![i] is { Mesh: { } m } k && k.IsVisibleInTree())
            {
                var b = k.GlobalTransform * m.GetAabb();
                box = box is { } x ? x.Merge(b) : b;
            }
        }
        return box;
    }

    /// <summary>Anteil eines Kastens an der Bildflaeche, 0 bis 1 (Rechteck um die Ecken im Bild; Ecke hinter der Kamera: ganzes Bild).</summary>
    private double BildAnteil(Aabb kasten)
    {
        var rect = GetViewport().GetVisibleRect();
        var (x0, y0, x1, y1) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
        for (var e = 0; e < 8; e++)
        {
            var p = kasten.GetEndpoint(e);
            if (_kamera.IsPositionBehind(p))
            {
                return 1;
            }
            var s = _kamera.UnprojectPosition(p);
            (x0, y0, x1, y1) = (Math.Min(x0, s.X), Math.Min(y0, s.Y), Math.Max(x1, s.X), Math.Max(y1, s.Y));
        }
        var b = Math.Max(0, Math.Min(x1, rect.End.X) - Math.Max(x0, rect.Position.X));
        var h = Math.Max(0, Math.Min(y1, rect.End.Y) - Math.Max(y0, rect.Position.Y));
        return b * h / (rect.Size.X * rect.Size.Y);
    }

    /// <summary>Je Bild, solange ein Schritt "Durchsicht Abstand" laeuft (aus <see cref="StartmessungTakt"/>).</summary>
    private void SmDurchsichtAbstandTakt(double jetzt)
    {
        if (_daPhase is < 0 or 9)
        {
            return;
        }
        var abstand = _daLetztes > 0 ? jetzt - _daLetztes : -1;
        _daLetztes = jetzt;
        if (abstand < 0)
        {
            return;
        }
        var aufrufe = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        var dreiecke = Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
        switch (_daPhase)
        {
            case 0:
                if (++_daBilder > DaRuhe)
                {
                    _daOhne.Add(abstand);
                    (_daAufrufeOhne, _daDreieckeOhne) = (aufrufe, dreiecke);
                }
                if (_daOhne.Count >= DaBilder)
                {
                    _daAnteil = BildAnteil(_daBox);
                    _durchErzwungen = _daHaus;
                    (_daPhase, _daBilder) = (1, 0);
                }
                break;
            default:
                if (++_daBilder > DaRuhe)
                {
                    if (DurchsichtZahl == 0)
                    {
                        throw new InvalidOperationException("Haus " + _daHaus + " wurde nicht durchsichtig");
                    }
                    _daMit.Add(abstand);
                    (_daAufrufeMit, _daDreieckeMit) = (aufrufe, dreiecke);
                }
                if (_daMit.Count >= DaBilder)
                {
                    SmDurchsichtAbstandAuswerten();
                    _durchErzwungen = "";
                    _daPhase = 9;
                    if (_daNr == DaAbstaende.Length - 1)
                    {
                        // letzter Abstand: Kamera wieder dem Spiel, Durchsicht wieder nach der Regel
                        (_daPhase, _durchErzwungen, _daHaus) = (9, null, null);
                    }
                }
                break;
        }
    }

    private static double DaWert(List<double> l, double anteil)
    {
        var s = l.Order().ToList();
        return s[Math.Clamp((int)(anteil * s.Count), 0, s.Count - 1)];
    }

    private void SmDurchsichtAbstandAuswerten()
    {
        var inv = CultureInfo.InvariantCulture;
        var m = DaAbstaende[_daNr];
        var (ohne, mit) = (DaWert(_daOhne, 0.5), DaWert(_daMit, 0.5));
        GD.Print(string.Create(inv,
            $"DURCHSICHTABSTAND {m:0.0} m: Bildanteil Haus {_daAnteil * 100:0} %, ohne Mitte {ohne:0.0} ms (10 % {DaWert(_daOhne, 0.1):0.0}, 90 % {DaWert(_daOhne, 0.9):0.0}), mit Mitte {mit:0.0} ms (10 % {DaWert(_daMit, 0.1):0.0}, 90 % {DaWert(_daMit, 0.9):0.0}), Faktor {mit / ohne:0.00}, Hausteile {_durchTeile}, Dreiecke Haus {_durchDreiecke}, im Bild ohne {_daDreieckeOhne:0} mit {_daDreieckeMit:0}, Aufrufe ohne {_daAufrufeOhne:0} mit {_daAufrufeMit:0}, Vorpass {(VorpassFuerDurchsicht() ? "an" : "aus")}"));
        _sm!.Punkt(string.Create(inv, $"Durchsicht Abstand {m:0.0} m ohne"), ohne);
        _sm.Punkt(string.Create(inv, $"Durchsicht Abstand {m:0.0} m mit"), mit);
    }
}
