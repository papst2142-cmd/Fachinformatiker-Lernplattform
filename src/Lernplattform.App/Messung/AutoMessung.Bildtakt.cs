using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-69 Frage 1 = a (Messschritt zu L-66 Punkt 2): wie regelmaessig liefert das System den Bildtakt, wenn sonst nichts
    /// geschieht? Die langsamen Seitenwechsel am Mac (Lauf 1620/1622) waren meist fertig gezeichnet und warteten auf den naechsten
    /// Takt. Zwei Teile je 30 s Leerlauf auf der gerade gezeigten Seite (nach den Optionen-Proben): (1) jeder Takt fordert sofort den naechsten an (Abstand der Takte),
    /// (2) alle 250 ms ein einzelner Takt angefordert (Wartezeit von der Anforderung bis zum Takt, so wie ein Seitenwechsel ihn
    /// braucht). Reine Messung (Zeilen "Bildtakt (L-69)"), kein Fund. Nur am Mac (beide Rechner) oder mit
    /// LERNPLATTFORM_BILDTAKT=1 (zum Vergleich unter Linux/Windows).
    /// </summary>
    private static async Task<int> BildtaktMessenAsync(Views.MainView ansicht)
    {
        if (!OperatingSystem.IsMacOS() && Environment.GetEnvironmentVariable("LERNPLATTFORM_BILDTAKT") != "1") { return 0; }
        var top = TopLevel.GetTopLevel(ansicht);
        if (top is null) { return 0; }
        var uhr = Stopwatch.StartNew();
        // (1) Takt an Takt
        var takte = new List<double>();
        var ende1 = new TaskCompletionSource();
        void Takt(TimeSpan _)
        {
            takte.Add(uhr.Elapsed.TotalMilliseconds);
            if (uhr.Elapsed.TotalSeconds < 30) { top.RequestAnimationFrame(Takt); }
            else { ende1.TrySetResult(); }
        }
        top.RequestAnimationFrame(Takt);
        await ende1.Task;
        var abstand = takte.Zip(takte.Skip(1), (a, b) => b - a).ToList();
        // (2) einzelne Anforderung, Wartezeit bis zum Takt
        var warte = new List<double>();
        var start2 = uhr.Elapsed.TotalSeconds;
        while (uhr.Elapsed.TotalSeconds - start2 < 30)
        {
            var an = uhr.Elapsed.TotalMilliseconds;
            var da = new TaskCompletionSource<double>();
            top.RequestAnimationFrame(_ => da.TrySetResult(uhr.Elapsed.TotalMilliseconds - an));
            var fertig = await Task.WhenAny(da.Task, Task.Delay(5000));
            warte.Add(fertig == da.Task ? da.Task.Result : 5000);
            await Task.Delay(250);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }
        Messwerte.Notiere($"Bildtakt (L-69) Takt an Takt 30 s: {Kurz(abstand)}");
        Messwerte.Notiere($"Bildtakt (L-69) einzeln angefordert alle 250 ms, Wartezeit bis zum Takt: {Kurz(warte)}");
        return 0;
    }

    private static string Kurz(List<double> w)
    {
        if (w.Count == 0) { return "keine Takte"; }
        var s = w.Order().ToList();
        double P(double p) => s[Math.Min(s.Count - 1, (int)Math.Floor(p * (s.Count - 1)))];
        return FormattableString.Invariant(
            $"{w.Count} Werte, Mitte {P(0.5):0.0} ms, 95 % {P(0.95):0.0} ms, 99 % {P(0.99):0.0} ms, hoechstens {s[^1]:0.0} ms, ueber 50 ms {w.Count(x => x > 50)}, ueber 100 ms {w.Count(x => x > 100)}, ueber 300 ms {w.Count(x => x > 300)}");
    }
}
