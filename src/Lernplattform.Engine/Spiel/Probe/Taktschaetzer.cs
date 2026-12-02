namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, offener Punkt aus Meldung P12-347/P12-348): Takt am PC. Windows, macOS und Linux melden den Takt
/// des Bildschirms nicht verlaesslich (mehrere Bildschirme, variable Bildrate). Darum zaehlt die Bildbremse am PC die Takte, in
/// denen Avalonia das Bild zusammensetzt (Rueckruf <c>RequestAnimationFrame</c>): genau dann wird ein fertiges Bild gezeigt. Dieser
/// Schaetzer misst die Abstaende der Takte und nennt nur dann eine Taktrate, wenn sie gleichmaessig ist; sonst 0, und die Bremse
/// wartet wie bisher nach Zeit (eine falsche Zahl wuerde die Bremse verschlechtern). Nur Zahlen, kein Avalonia (in Tests pruefbar).
/// </summary>
public sealed class Taktschaetzer
{
    /// <summary>So viele Abstaende werden betrachtet.</summary>
    public const int Fenster = 60;

    /// <summary>Erst ab so vielen Abstaenden gibt es eine Taktrate.</summary>
    public const int Mindestens = 30;

    /// <summary>So weit (Anteil) darf ein Abstand vom Mittel (Median) abweichen und gilt noch als gleichmaessig.</summary>
    public const double Spielraum = 0.15;

    /// <summary>Mindestens dieser Anteil der Abstaende muss gleichmaessig sein.</summary>
    public const double AnteilGleich = 0.9;

    /// <summary>Nur Taktraten in diesem Bereich (Hz) gelten (darunter ruckelt der Rechner, darueber misst der Rueckruf Unsinn).</summary>
    public const double HertzMin = 30;

    /// <summary>Obergrenze der Taktrate (Hz).</summary>
    public const double HertzMax = 360;

    /// <summary>Ab so langer Pause (Sekunden) beginnt die Messung neu (Fenster verdeckt, Rueckruf ruhte).</summary>
    public const double PauseNeu = 0.5;

    private readonly double[] _abstaende = new double[Fenster];
    private readonly double[] _sortiert = new double[Fenster];
    private int _zahl;
    private int _naechster;
    private double _letzter = double.NaN;

    /// <summary>Gemessene Taktrate in Hz, 0 = (noch) nicht gleichmaessig.</summary>
    public double Hertz { get; private set; }

    /// <summary>Ein Takt kam zum Zeitpunkt <paramref name="zeit"/> (Sekunden).</summary>
    public void Takt(double zeit)
    {
        if (double.IsNaN(_letzter) || zeit - _letzter > PauseNeu || zeit <= _letzter)
        {
            if (!double.IsNaN(_letzter) && zeit - _letzter > PauseNeu)
            {
                Neu();
            }
            _letzter = zeit;
            return;
        }
        _abstaende[_naechster] = zeit - _letzter;
        _naechster = (_naechster + 1) % Fenster;
        _zahl = Math.Min(_zahl + 1, Fenster);
        _letzter = zeit;
        Hertz = Schaetzen();
    }

    /// <summary>Messung verwerfen (z. B. Bremse aus, Fenster verdeckt).</summary>
    public void Neu()
    {
        _zahl = 0;
        _naechster = 0;
        _letzter = double.NaN;
        Hertz = 0;
    }

    private double Schaetzen()
    {
        if (_zahl < Mindestens)
        {
            return 0;
        }
        Array.Copy(_abstaende, _sortiert, _zahl);
        Array.Sort(_sortiert, 0, _zahl);
        var median = _sortiert[_zahl / 2];
        var gleich = 0;
        for (var i = 0; i < _zahl; i++)
        {
            if (Math.Abs(_abstaende[i] - median) <= Spielraum * median)
            {
                gleich++;
            }
        }
        if (gleich < AnteilGleich * _zahl || median <= 0)
        {
            return 0;
        }
        var hz = 1 / median;
        return hz is >= HertzMin and <= HertzMax ? hz : 0;
    }
}
