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
    private readonly List<string?> _stueckeIn = [];

    /// <summary>
    /// Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 1/8): gerade laufender Abschnitt des Oberflaechen-Fadens (gesetzt von
    /// <see cref="Abschnitt"/>), null = keiner. Nur Angabe fuer den Bericht.
    /// </summary>
    private static volatile string? _abschnitt;

    /// <summary>Gerade laufender Abschnitt (Tests, Bericht), null = keiner.</summary>
    public static string? AbschnittJetzt => _abschnitt;

    /// <summary>
    /// Abschnitt fuer die Dauer eines Schritts im Oberflaechen-Faden markieren (<c>using var _ = FadenWaechter.Abschnitt("…");</c>);
    /// danach gilt wieder der vorige. Aendert nichts am Ablauf.
    /// </summary>
    public static Marke Abschnitt(string name)
    {
        var vorher = _abschnitt;
        _abschnitt = name;
        return new Marke(vorher, name, Stopwatch.GetTimestamp());
    }

    /// <summary>Ende eines Abschnitts: stellt den vorigen wieder her und merkt ihn, wenn er lang war.</summary>
    public readonly struct Marke(string? vorher, string name, long ab) : IDisposable
    {
        public void Dispose()
        {
            _abschnitt = vorher;
            var ms = Stopwatch.GetElapsedTime(ab).TotalMilliseconds;
            if (ms >= ListeAbMs)
            {
                LangMerken(name, ab, ms);
            }
        }
    }

    /// <summary>So viele lange Abschnitte merkt sich <see cref="LangeSeit"/> hoechstens (die aeltesten fallen heraus).</summary>
    public const int LangeHoechstens = 64;

    private static readonly System.Collections.Concurrent.ConcurrentQueue<(string Name, long Ab, double Ms)> Lange = new();

    private static void LangMerken(string name, long ab, double ms)
    {
        Lange.Enqueue((name, ab, ms));
        while (Lange.Count > LangeHoechstens && Lange.TryDequeue(out _))
        {
        }
    }

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 1): die langen Abschnitte (ab <see cref="ListeAbMs"/>) im Oberflaechen-Faden, die
    /// nach <paramref name="seit"/> begonnen haben, als Text fuer die Zeile eines langsamen Bilds (aelteste zuerst, dann geleert);
    /// null, wenn keiner. So zeigt spiel_bilder.log auch nach dem Betreten, welcher Schritt ein Bild aufgehalten hat. Nur Angabe.
    /// </summary>
    public static string? LangeSeit(long seit)
    {
        var teile = new List<string>();
        while (Lange.TryDequeue(out var e))
        {
            if (e.Ab >= seit)
            {
                teile.Add(e.Name + " " + e.Ms.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " ms");
            }
        }
        return teile.Count == 0 ? null : "Abschnitte im Oberflaechen-Faden: " + string.Join(", ", teile);
    }

    /// <summary>Abschnitt beim groessten Stueck (null = keiner markiert).</summary>
    public string? GroesstesIn { get; private set; }

    /// <summary>Abschnitte zu <see cref="Stuecke"/> (gleiche Stelle, null = keiner markiert).</summary>
    public IReadOnlyList<string?> StueckeIn
    {
        get
        {
            lock (_sperre)
            {
                return [.. _stueckeIn];
            }
        }
    }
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
                // Welle Ruckeln 2: waehrend des Wartens alle 5 ms den laufenden Abschnitt ansehen (der erste markierte zaehlt);
                // haengt der Faden laenger als die ganze Messzeit, endet die Messung trotzdem
                string? inAbschnitt = null;
                var angekommen = false;
                while (Stopwatch.GetElapsedTime(ab).TotalSeconds < HoechstensSekunden)
                {
                    if (dran.WaitOne(5))
                    {
                        angekommen = true;
                        break;
                    }
                    inAbschnitt ??= _abschnitt;
                }
                if (!angekommen)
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
                        GroesstesIn = inAbschnitt;
                    }
                    if (ms >= ListeAbMs)
                    {
                        _stuecke.Add((ab, ms));
                        _stueckeIn.Add(inAbschnitt);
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
