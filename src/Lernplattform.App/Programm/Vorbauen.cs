using System.Diagnostics;
using System.Globalization;

namespace Lernplattform.Programm;

/// <summary>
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
    }

    /// <summary>Speicher jetzt: Arbeitsspeicher des Programms und verwalteter Speicher in MB.</summary>
    internal static (double Arbeit, double Verwaltet) Speicher()
    {
        using var p = Process.GetCurrentProcess();
        return (p.WorkingSet64 / 1048576.0, GC.GetTotalMemory(false) / 1048576.0);
    }

    internal static string Zeile(string seite, double ms, (double Arbeit, double Verwaltet) vorher, (double Arbeit, double Verwaltet) nachher) =>
        string.Create(CultureInfo.InvariantCulture,
            $"Vorgebaut im Leerlauf: {seite} {ms:F0} ms, Arbeitsspeicher {vorher.Arbeit:F0} -> {nachher.Arbeit:F0} MB, verwaltet {vorher.Verwaltet:F1} -> {nachher.Verwaltet:F1} MB");
}
