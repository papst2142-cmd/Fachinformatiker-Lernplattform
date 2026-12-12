namespace Lernplattform.Core.Diagnose;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 3 mit P12-865, Lenovo A 1.58.3: Dashboard "hakt richtig", die Messung sah es nicht):
/// "Ruhe" fuer das Vorbauen im Leerlauf (Weisung L-49) ohne Oberflaeche, damit sie pruefbar ist. Ruhe = seit
/// <c>sekunden</c> keine Unruhe (Eingabe, Scrollen, Seitenwechsel) UND kein Finger/keine Maustaste unten. Bis A 1.58.3 zaehlte ein
/// still liegender Finger als Ruhe: dann lief ein Stueck Vorbauen (Lenovo 50-190 ms) und die naechste Fingerbewegung wartete
/// darauf. Zeiten in Ticks von <see cref="System.Diagnostics.Stopwatch"/>. Nur im Oberflaechen-Faden benutzen.
/// </summary>
public sealed class EingabeRuhe
{
    private readonly HashSet<long> _unten = [];
    private long _letzteUnruhe;

    public EingabeRuhe(long jetzt) => _letzteUnruhe = jetzt;

    /// <summary>Finger oder Maustaste <paramref name="zeiger"/> ist unten (zaehlt auch als Unruhe).</summary>
    public void Gedrueckt(long zeiger, long jetzt)
    {
        _unten.Add(zeiger);
        _letzteUnruhe = jetzt;
    }

    /// <summary>Finger oder Maustaste <paramref name="zeiger"/> ist oben (losgelassen oder vom System entzogen).</summary>
    public void Losgelassen(long zeiger, long jetzt)
    {
        _unten.Remove(zeiger);
        _letzteUnruhe = jetzt;
    }

    /// <summary>Eine Eingabe, ein Scrollen oder ein Seitenwechsel: die Ruhe beginnt neu.</summary>
    public void Unruhe(long jetzt) => _letzteUnruhe = jetzt;

    /// <summary>Ist gerade ein Finger oder eine Maustaste unten?</summary>
    public bool ZeigerUnten => _unten.Count > 0;

    /// <summary>
    /// Ein Zeiger, der so lange unten ist, ohne dass irgendeine Eingabe kam, gilt als verloren (das System kann einen Abbruch ohne
    /// Loslassen melden); sonst baute nach einem verlorenen Loslassen nie mehr etwas vor.
    /// </summary>
    public const double VerlorenNachSekunden = 30;

    /// <summary>Seit <paramref name="sekunden"/> keine Unruhe und kein Zeiger unten.</summary>
    public bool Ruhig(long jetzt, double sekunden)
    {
        var still = System.Diagnostics.Stopwatch.GetElapsedTime(_letzteUnruhe, jetzt).TotalSeconds;
        return still >= sekunden && (_unten.Count == 0 || still >= VerlorenNachSekunden);
    }

    /// <summary>
    /// Wartezeit einer Eingabe in ms: vom Zeitstempel des Systems (<paramref name="zeitstempel"/>, ms) bis zur Verarbeitung
    /// (<paramref name="jetztMs"/> = <see cref="Environment.TickCount64"/>). Gleiche Uhr haben Android (MotionEvent.EventTime =
    /// uptimeMillis = CLOCK_MONOTONIC, wie TickCount64) und Windows (GetMessageTime bzw. Zeiger-Zeit = GetTickCount, 32 Bit, darum
    /// nur die unteren 32 Bit). Andere Systeme (X11-Serverzeit, Mac) haben eine eigene Uhr: null = nicht messbar. Ein Wert ausserhalb
    /// 0 bis 10 s ist keine echte Wartezeit (andere Uhr oder Uhrsprung): ebenfalls null.
    /// </summary>
    public static double? Wartezeit(ulong zeitstempel, long jetztMs, bool android, bool windows)
    {
        long ms;
        if (android)
        {
            ms = jetztMs - unchecked((long)zeitstempel);
        }
        else if (windows)
        {
            ms = unchecked((uint)jetztMs - (uint)zeitstempel);
        }
        else
        {
            return null;
        }
        return ms is >= 0 and <= 10_000 ? ms : null;
    }
}
