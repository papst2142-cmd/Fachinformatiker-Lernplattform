using System.Diagnostics;
using System.Globalization;

namespace Lernplattform.Programm;

/// <summary>
/// Weisung L-49: nur in Ruhe (<see cref="Ruhig"/>) und in Stuecken (Bauen, Einhaengen, Vorvermessen je Teil; Optionen je
/// Gruppe), damit kein Stueck ein Bild lang aufhaelt.
/// Weisung L-46 Frage 2a (Sammelliste 545): Rechner und Optionen werden nach dem ersten Bild im Leerlauf vorgebaut, einzeln
/// nacheinander, damit ihr erstes Oeffnen nicht auf das Bauen wartet (Linux 294 ms bzw. 194 ms, Lenovo mehr). Erst nachdem
/// die Lerninhalte geladen sind (der Start-Messpunkt „Inhalte laden“ bleibt unberuehrt) und nie bei knappem Speicher:
/// am Handy meldet Android ihn (<see cref="AndroidSpeicherKnapp"/>, ActivityManager.MemoryInfo.LowMemory), ueberall gilt
/// zusaetzlich die Grenze der .NET-Speicherbereinigung (Speicherlast ab der hohen Schwelle).
/// </summary>
public static class Vorbauen
{
    /// <summary>Von der Android-Activity gesetzt: true, wenn Android knappen Speicher meldet.</summary>
    public static Func<bool>? AndroidSpeicherKnapp { get; set; }

    /// <summary>Knapper Speicher: dann wird nichts vorgebaut.</summary>
    public static bool SpeicherKnapp()
    {
        try
        {
            if (AndroidSpeicherKnapp?.Invoke() == true)
            {
                return true;
            }
        }
        catch (Exception fehler)
        {
            // Abfrage gescheitert: lieber nicht vorbauen
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return true;
        }
        var info = GC.GetGCMemoryInfo();
        return info.HighMemoryLoadThresholdBytes > 0 && info.MemoryLoadBytes >= info.HighMemoryLoadThresholdBytes;
    }

    private static readonly List<string> _notizen = [];

    /// <summary>Was vorgebaut wurde (Seite, Dauer, Speicher vorher/nachher) oder warum nicht; fuer Messung und Problembericht.</summary>
    public static IReadOnlyList<string> Notizen
    {
        get
        {
            lock (_notizen)
            {
                return [.. _notizen];
            }
        }
    }

    internal static void Notiere(string text)
    {
        lock (_notizen)
        {
            _notizen.Add(text);
        }
        Avalonia.Threading.Dispatcher.UIThread.Post(SeitenwechselMessung.SchreibenPlanen);
    }

    /// <summary>Speicher jetzt: Arbeitsspeicher des Programms und verwalteter Speicher in MB.</summary>
    internal static (double Arbeit, double Verwaltet) Speicher()
    {
        using var p = Process.GetCurrentProcess();
        return (p.WorkingSet64 / 1048576.0, GC.GetTotalMemory(false) / 1048576.0);
    }

    /// <summary>
    /// Weisung L-49 (Plan V): vorgebaut wird nur in Ruhe, d. h. wenn seit <see cref="RuheSekunden"/> keine Eingabe (Zeiger,
    /// Taste, Rad), kein Scrollen und kein Seitenwechsel war; am Lenovo legte das Vorbauen in einem Stueck sonst Bilder von
    /// 191-364 ms direkt nach dem Start an (Meldung L-24).
    /// </summary>
    public const double RuheSekunden = 2;

    /// <summary>A 1.58.4: Ruhe samt Zeigern, die unten sind (<see cref="Core.Diagnose.EingabeRuhe"/>).</summary>
    private static readonly Core.Diagnose.EingabeRuhe _ruhe = new(Stopwatch.GetTimestamp());

    /// <summary>Waehrend ein Stueck Vorbauen laeuft (Oberflaechen-Faden): Scroll-Ereignisse dabei sind kein Scrollen.</summary>
    internal static bool ImStueck { get; set; }

    /// <summary>Eine Eingabe, ein Scrollen oder ein Seitenwechsel: die Ruhe beginnt neu.</summary>
    internal static void Unruhe() => _ruhe.Unruhe(Stopwatch.GetTimestamp());

    /// <summary>A 1.58.4 (Weisung P12-863 Punkt 3): Finger oder Maustaste unten; bis zum Loslassen ist keine Ruhe.</summary>
    internal static void Gedrueckt(long zeiger) => _ruhe.Gedrueckt(zeiger, Stopwatch.GetTimestamp());

    /// <summary>A 1.58.4: Finger oder Maustaste wieder oben (losgelassen oder vom System entzogen).</summary>
    internal static void Losgelassen(long zeiger) => _ruhe.Losgelassen(zeiger, Stopwatch.GetTimestamp());

    /// <summary>A 1.58.4: ist gerade ein Finger oder eine Maustaste unten (Scroll-Messung misst dann weiter)?</summary>
    internal static bool ZeigerUnten => _ruhe.ZeigerUnten;

    /// <summary>
    /// Seit <see cref="RuheSekunden"/> keine Unruhe, kein Finger und keine Maustaste unten (A 1.58.4: ein still liegender Finger
    /// ist keine Ruhe) und kein laufender Seitenwechsel.
    /// </summary>
    internal static bool Ruhig() =>
        !SeitenwechselMessung.Laeuft && _ruhe.Ruhig(Stopwatch.GetTimestamp(), RuheSekunden);

    /// <summary>Wartet, bis es <see cref="Ruhig"/> ist (prueft alle 250 ms).</summary>
    internal static async Task RuheAbwartenAsync()
    {
        while (!Ruhig())
        {
            await Task.Delay(250);
        }
    }

    /// <summary>
    /// Zeile fuer seitenwechsel.log und die Messung: Dauer je Teil (jedes Teil ein eigener Auftrag im Oberflaechen-Faden mit
    /// Ruhe dazwischen), das laengste Stueck, Speicher vorher/nachher.
    /// </summary>
    internal static string Zeile(string seite, IReadOnlyList<(string Teil, double Ms, double Jit)> teile, (double Arbeit, double Verwaltet) vorher, (double Arbeit, double Verwaltet) nachher)
    {
        var inv = CultureInfo.InvariantCulture;
        var gruppen = teile.GroupBy(t => t.Teil).Select(g => g.Count() == 1
            ? string.Create(inv, $"{g.Key} {g.First().Ms:F0}")
            : string.Create(inv, $"{g.Key} {g.Count()}x {g.Sum(t => t.Ms):F0}"));
        var laengstes = teile.Count == 0 ? 0 : teile.Max(t => t.Ms);
        // Uebersetzen (JIT) im Oberflaechen-Faden; Android ist vorab uebersetzt (AOT), dort faellt dieser Teil weg
        return string.Create(inv,
            $"Vorgebaut im Leerlauf: {seite} {teile.Sum(t => t.Ms):F0} ms in {teile.Count} Stuecken ({string.Join(" + ", gruppen)}; laengstes {laengstes:F0} ms; davon Uebersetzen {teile.Sum(t => t.Jit):F0} ms), Arbeitsspeicher {vorher.Arbeit:F0} -> {nachher.Arbeit:F0} MB, verwaltet {vorher.Verwaltet:F1} -> {nachher.Verwaltet:F1} MB");
    }
}
