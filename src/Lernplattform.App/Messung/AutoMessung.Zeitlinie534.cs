using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Sammelliste 534 (Weisung L-37): Zeitlinie des Oberflaechen-Fadens beim ersten Oeffnen der Karteikarten, nur Bericht.
/// Beim Mac stand die Seite 231-382 ms, obwohl das Lesen im Hintergrund nur 14-54 ms brauchte: die Fortsetzung wartete
/// auf den Oberflaechen-Faden. Die Zeitlinie zeigt, womit er in dieser Zeit beschaeftigt ist: Schritte in
/// <c>MainView.Zeige</c>, Layout-Durchlaeufe des Fensters, die ersten Bilder und jede Sperre des Fadens ueber
/// <see cref="SperreAbMs"/> (gemessen von einem Hintergrund-Faden, der alle 2 ms eine Aufgabe mit hoechster Prioritaet
/// schickt und wartet, bis sie laeuft). Aendert kein Urteil und nichts am Ablauf der Seite.
/// </summary>
internal sealed class UiZeitlinie : IDisposable
{
    /// <summary>Sperren des Oberflaechen-Fadens ab dieser Dauer werden einzeln notiert.</summary>
    internal const double SperreAbMs = 20;

    private const int HoechstensLayouts = 4, HoechstensBilder = 4, HoechstensSperren = 8;

    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private readonly MainView _ansicht;
    private readonly List<(string Name, double Ms)> _marken = [];
    private readonly List<(double Ab, double Dauer)> _sperren = [];
    private readonly CancellationTokenSource _ende = new();
    private readonly Task _probe;
    private int _layouts, _bilder;

    internal UiZeitlinie(MainView ansicht)
    {
        _ansicht = ansicht;
        _ansicht.ZeigeGenau = true;
        _ansicht.LayoutUpdated += BeiLayout;
        if (TopLevel.GetTopLevel(ansicht) is { } top)
        {
            void Bild(TimeSpan _)
            {
                if (_ende.IsCancellationRequested)
                {
                    return;
                }
                Marke("Bild " + ++_bilder);
                if (_bilder < HoechstensBilder)
                {
                    top.RequestAnimationFrame(Bild);
                }
            }
            top.RequestAnimationFrame(Bild);
        }
        _probe = Task.Run(ProbeAsync);
    }

    /// <summary>Zeit seit dem Beginn der Zeitlinie.</summary>
    internal double Jetzt => _uhr.Elapsed.TotalMilliseconds;

    private void Marke(string name)
    {
        lock (_marken)
        {
            _marken.Add((name, Jetzt));
        }
    }

    private void BeiLayout(object? sender, EventArgs e)
    {
        if (++_layouts <= HoechstensLayouts)
        {
            Marke("Layout " + _layouts + " fertig");
        }
    }

    private async Task ProbeAsync()
    {
        while (!_ende.IsCancellationRequested)
        {
            var ab = Jetzt;
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Send);
            var dauer = Jetzt - ab;
            if (dauer >= SperreAbMs)
            {
                lock (_sperren)
                {
                    _sperren.Add((ab, dauer));
                }
            }
            try
            {
                await Task.Delay(2, _ende.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Zeitlinie beenden und als Teilschritte liefern: Schritte von <c>Zeige</c> (ab <paramref name="zeigeAb"/>), Layouts,
    /// Bilder, die Zeitpunkte der Seite (ab <paramref name="seiteAb"/>) und die Sperren (Beginn, Dauer), alles ab Beginn.
    /// </summary>
    internal IEnumerable<(string Name, double? Ms)> Ende(double zeigeAb, double seiteAb, IEnumerable<(string Name, double Ms)> seite)
    {
        _ende.Cancel();
        _ansicht.ZeigeGenau = false;
        _ansicht.LayoutUpdated -= BeiLayout;
        _probe.Wait(TimeSpan.FromSeconds(2));
        var alle = new List<(string Name, double Ms)>();
        alle.AddRange(_ansicht.ZeigeSchritte.Select(s => ("Zeige: " + s.Name, zeigeAb + s.Ms)));
        lock (_marken)
        {
            alle.AddRange(_marken);
        }
        alle.AddRange(seite.Select(s => ("Seite: " + s.Name, seiteAb + s.Ms)));
        var zeilen = alle.OrderBy(m => m.Ms).Select(m => (m.Name, (double?)m.Ms)).ToList();
        List<(double Ab, double Dauer)> sperren;
        lock (_sperren)
        {
            sperren = _sperren.OrderByDescending(s => s.Dauer).Take(HoechstensSperren).OrderBy(s => s.Ab).ToList();
        }
        zeilen.AddRange(sperren.Select(s => (string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Sperre ab {s.Ab:F0} ms (Dauer)"), (double?)s.Dauer)));
        zeilen.Add(("Sperren zusammen (Dauer)", sperren.Sum(s => s.Dauer)));
        return zeilen;
    }

    public void Dispose()
    {
        _ende.Cancel();
        _ansicht.ZeigeGenau = false;
        _ansicht.LayoutUpdated -= BeiLayout;
    }
}
