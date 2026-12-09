using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Lernplattform.Programm;

/// <summary>
/// Weisung L-49 (Plan B): benannte Arbeit im Oberflaechen-Faden mit ihrer Dauer. <see cref="Messen"/> umschliesst ein Stueck
/// Arbeit (Seite vorbauen, Liste zeichnen, Bericht ins Textfeld setzen ...); die Scroll-Messung haengt die Arbeit seit dem
/// letzten Bild an jedes langsame Bild in <c>lernteil_bilder.log</c>, und jede Arbeit ab
/// <see cref="Core.Diagnose.ScrollBildZeiten.ArbeitAbMs"/> steht dort in einem eigenen Abschnitt, auch ohne Scrollen.
/// <see cref="Ereignis"/> merkt ein Ereignis ohne Dauer (z. B. neue Fenstergroesse durch die Bildschirmtastatur). Nur
/// Messung: aendert nichts am Ablauf. Nur im Oberflaechen-Faden aufrufen.
/// </summary>
internal static class OberflaechenArbeit
{
    /// <summary>So viele Eintraege seit dem letzten Bild werden hoechstens gemerkt (aelteste fallen weg).</summary>
    private const int Hoechstens = 32;

    private static readonly List<(string Name, double Ms)> SeitBild = [];

    /// <summary>Eine laufende Messung; <see cref="Dispose"/> beendet sie.</summary>
    internal readonly struct Messung(string name, long ab) : IDisposable
    {
        public void Dispose()
        {
            if (name is null)
            {
                return;
            }
            Fertig(name, Stopwatch.GetElapsedTime(ab).TotalMilliseconds);
        }
    }

    /// <summary>Misst die Arbeit bis zum Ende des <c>using</c>-Blocks unter <paramref name="name"/>.</summary>
    internal static Messung Messen(string name) => new(name, Stopwatch.GetTimestamp());

    /// <summary>Fertige Arbeit (auch fuer Dauern, die anders gemessen wurden).</summary>
    internal static void Fertig(string name, double ms)
    {
        Merken(name, ms);
        ScrollMessung.Arbeit(name, ms);
    }

    /// <summary>Ein Ereignis ohne Dauer seit dem letzten Bild (steht beim naechsten langsamen Bild).</summary>
    internal static void Ereignis(string text) => Merken(text, -1);

    private static void Merken(string name, double ms)
    {
        lock (SeitBild)
        {
            if (SeitBild.Count >= Hoechstens)
            {
                SeitBild.RemoveAt(0);
            }
            SeitBild.Add((name, ms));
        }
    }

    /// <summary>
    /// Weisung L-49 (Plan N/K): wartet, bis das naechste Bild (mit Layout) gezeichnet ist, damit die naechste Arbeit in einem
    /// eigenen Bild liegt. Ohne Fenster sofort; hoechstens <paramref name="hoechstensMs"/> (minimiertes Fenster zeichnet nicht).
    /// </summary>
    internal static async Task NachDemBildAsync(Visual v, int hoechstensMs = 200)
    {
        if (TopLevel.GetTopLevel(v) is not { } oben)
        {
            return;
        }
        var fertig = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // im Bild-Rueckruf kommen danach erst Layout und Zeichnen; der Auftrag mit niedrigerer Stufe laeuft nach dem Bild
        oben.RequestAnimationFrame(_ => Dispatcher.UIThread.Post(() => fertig.TrySetResult(), DispatcherPriority.Background));
        await Task.WhenAny(fertig.Task, Task.Delay(hoechstensMs));
    }

    /// <summary>
    /// Bei jedem Bild der Scroll-Messung: die Arbeit seit dem Bild davor abholen und vergessen. Nur wenn
    /// <paramref name="text"/> true ist, entsteht ein Text (die drei laengsten Arbeiten und alle Ereignisse), sonst "".
    /// </summary>
    internal static string Abholen(bool text)
    {
        lock (SeitBild)
        {
            if (!text || SeitBild.Count == 0)
            {
                SeitBild.Clear();
                return "";
            }
            var teile = SeitBild.Where(a => a.Ms >= 0).OrderByDescending(a => a.Ms).Take(3)
                .Select(a => a.Name + " " + a.Ms.ToString("F0", CultureInfo.InvariantCulture) + " ms")
                .Concat(SeitBild.Where(a => a.Ms < 0).Select(a => a.Name)).ToList();
            SeitBild.Clear();
            return teile.Count == 0 ? "" : "Arbeit: " + string.Join(", ", teile);
        }
    }
}
