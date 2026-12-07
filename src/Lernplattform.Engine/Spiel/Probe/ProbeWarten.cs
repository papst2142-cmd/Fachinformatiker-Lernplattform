using System.Diagnostics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.53.0 (Weisung P12-694, Nicos Berichte A 1.52.0 von Lenovo TB311FU, Windows-PC und Alexa: auf keinem Geraet lief die
/// Vulkan-Probe, alle zeichneten mit OpenGL „Vulkan-Probe noch ohne Ergebnis“): die erste Vulkan-Probe einer Version und das
/// Betreten des Spiels. Bis A 1.52.0 startete die Probe erst 20 s nach dem Programmstart und nie bei offenem Spiel; wer gleich
/// ins Spiel ging, brach sie jedes Mal ab und bekam nie Vulkan. Jetzt startet sie sofort, und die 3D-Flaeche wartet vor der
/// Wahl des Zeichenwegs auf ihr Ergebnis (hoechstens <see cref="Grenze"/>). Nur wenn das nicht reicht, gilt das alte Verhalten:
/// dieses Betreten zeichnet mit OpenGL, die Probe bricht ab und folgt nach dem Verlassen. Der Absturzschutz (Merker, eigener
/// Prozess am PC, Mac-Regel P12-679) bleibt unveraendert.
/// </summary>
public sealed class ProbeWarten
{
    /// <summary>Wartezeit der Probe nach dem Programmstart (bis A 1.52.0: 20 s).</summary>
    public static readonly TimeSpan Verzoegerung = TimeSpan.Zero;

    /// <summary>So lange wartet die 3D-Flaeche hoechstens auf die erste Probe (Probe am PC mit zwei eigenen Prozessen: 2-6 s).</summary>
    public static readonly TimeSpan Grenze = TimeSpan.FromSeconds(15);

    private TaskCompletionSource? _erste;
    private volatile bool _aufgegeben;

    /// <summary>Die erste Probe dieser Version beginnt (im Hintergrund).</summary>
    public void Beginnen()
    {
        _aufgegeben = false;
        _erste = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Die erste Probe ist zu Ende (mit oder ohne Ergebnis); wartende Flaechen waehlen jetzt.</summary>
    public void Fertig() => _erste?.TrySetResult();

    /// <summary>Wurde das Warten an der <see cref="Grenze"/> aufgegeben?</summary>
    public bool Aufgegeben => _aufgegeben;

    /// <summary>
    /// Laeuft die erste Probe und wartet ein Betreten auf sie (nicht aufgegeben)? Dann bricht das Betreten die Probe nicht ab
    /// und die Probe startet auch bei offenem Spiel.
    /// </summary>
    public bool SpielWartet => _erste is { Task.IsCompleted: false } && !_aufgegeben;

    /// <summary>Bricht das Betreten des Spiels eine laufende Probe ab (altes Verhalten, nur wenn kein Betreten auf sie wartet)?</summary>
    public bool BetretenBrichtAb => !SpielWartet;

    /// <summary>
    /// Vor der Wahl des Zeichenwegs: auf die erste Probe warten, hoechstens <paramref name="grenze"/>. True = Ergebnis da (oder
    /// keine Probe laeuft, z. B. Ergebnis dieser Version schon gespeichert oder Start-Test); false = Grenze erreicht, aufgegeben.
    /// <paramref name="dauerMs"/> = gewartete Zeit (fuer den Bericht).
    /// </summary>
    public async Task<(bool Fertig, long DauerMs)> AbwartenAsync(TimeSpan grenze)
    {
        if (_erste is not { } erste || erste.Task.IsCompleted || _aufgegeben)
        {
            return (true, 0);
        }
        var uhr = Stopwatch.StartNew();
        var fertig = await Task.WhenAny(erste.Task, Task.Delay(grenze)).ConfigureAwait(true) == erste.Task;
        if (!fertig)
        {
            _aufgegeben = true;
        }
        return (fertig, uhr.ElapsedMilliseconds);
    }
}
