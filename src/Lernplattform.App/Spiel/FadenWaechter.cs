using System.Diagnostics;
using Avalonia.Threading;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.41.0 (Weisung P12-548 Punkt 1 und 2, Sammelliste 491): misst beim Betreten des Spiels, wie lange der
/// Oberflaechen-Faden am Stueck belegt ist. Ein eigener Faden reicht alle paar Millisekunden einen leeren Auftrag mit der
/// hoechsten Stufe ein und misst, bis er drankommt; die Wartezeit ist so lang wie das Stueck, das der Oberflaechen-Faden
/// gerade ohne Pause rechnet (waehrenddessen entsteht kein Bild). Nur Messung: aendert nichts am Ablauf, laeuft nur vom Bau
/// der Spielseite bis zum ersten Stadt-Bild (hoechstens <see cref="HoechstensSekunden"/>).
/// </summary>
public sealed class FadenWaechter
{
    /// <summary>Stuecke ab dieser Dauer kommen in die Liste (ein Bild bei 60 Hz).</summary>
    public const double ListeAbMs = 16;

    /// <summary>Laenger misst der Waechter nie (falls kein Stadt-Bild kommt).</summary>
    public const double HoechstensSekunden = 60;

    private readonly object _sperre = new();
    private readonly List<(long Ab, double Ms)> _stuecke = [];
    private volatile bool _laeuft;
    private Thread? _faden;

    /// <summary>Groesstes Stueck in ms (0 = keins gemessen).</summary>
    public double GroesstesMs { get; private set; }

    /// <summary>Beginn des groessten Stuecks (Stopwatch-Zeitstempel, 0 = keins).</summary>
    public long GroesstesAb { get; private set; }

    /// <summary>Alle Stuecke ab <see cref="ListeAbMs"/> (Beginn als Stopwatch-Zeitstempel, Dauer in ms), in zeitlicher Folge.</summary>
    public IReadOnlyList<(long Ab, double Ms)> Stuecke
    {
        get
        {
            lock (_sperre)
            {
                return [.. _stuecke];
            }
        }
    }

    public void Starten()
    {
        if (_laeuft)
        {
            return;
        }
        _laeuft = true;
        var beginn = Stopwatch.GetTimestamp();
        _faden = new Thread(() =>
        {
            using var dran = new AutoResetEvent(false);
            while (_laeuft && Stopwatch.GetElapsedTime(beginn).TotalSeconds < HoechstensSekunden)
            {
                var ab = Stopwatch.GetTimestamp();
                Dispatcher.UIThread.Post(() => dran.Set(), DispatcherPriority.Send);
                // haengt der Faden laenger als die ganze Messzeit, endet die Messung trotzdem
                if (!dran.WaitOne(TimeSpan.FromSeconds(HoechstensSekunden)))
                {
                    break;
                }
                var ms = Stopwatch.GetElapsedTime(ab).TotalMilliseconds;
                lock (_sperre)
                {
                    if (ms > GroesstesMs)
                    {
                        GroesstesMs = ms;
                        GroesstesAb = ab;
                    }
                    if (ms >= ListeAbMs)
                    {
                        _stuecke.Add((ab, ms));
                    }
                }
                Thread.Sleep(2);
            }
            _laeuft = false;
        })
        {
            IsBackground = true,
            Name = "Faden-Waechter Spiel betreten",
        };
        _faden.Start();
    }

    public void Beenden() => _laeuft = false;
}
