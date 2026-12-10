namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung GP-85 (Antwort GP-78 Frage 1 = a): Zeitlogik der App, waehrend sie auf den Spielprozess wartet (Android,
/// <c>GodotSpielStart.Starten</c>). Laeuft <see cref="Grenze"/> lang kein Spielprozess, gilt das Spiel als abgestuerzt. Gezaehlt
/// wird nur Zeit, in der die App wirklich prueft: liegt zwischen zwei Pruefungen mehr als <see cref="Sprung"/>, war die App
/// eingefroren (Android-Freezer, solange das Spiel vorn ist) und diese Zeit zaehlt nicht. Vorher lief eine Stoppuhr auch
/// waehrend des Einfrierens weiter; nach dem Auftauen war sie ueber 20 s, die App gab auf, ohne den Prozess zu fragen, und
/// startete das Spiel im noch sterbenden Prozess neu (Laeufe 48410686568, 48427372527: "app died", Runde 1 ohne Rueckgabe).
/// Reine Logik ohne Uhr und ohne Prozesse (Tests in Lernplattform.Tests).
/// </summary>
public sealed class SpielWarten
{
    /// <summary>So lange ohne Spielprozess = Absturz (Lauf 48089091411: der Neustart der Messung brauchte 14 s; nicht lockern).</summary>
    public static readonly TimeSpan Grenze = TimeSpan.FromSeconds(20);

    /// <summary>Mehr Zeit zwischen zwei Pruefungen (sonst 250 ms) = die App war eingefroren.</summary>
    public static readonly TimeSpan Sprung = TimeSpan.FromSeconds(1);

    /// <summary>Nach dem Ende hoechstens so lange warten, bis der Spielprozess weg ist (Neustart nie im sterbenden Prozess).</summary>
    public static readonly TimeSpan NachlaufGrenze = TimeSpan.FromSeconds(5);

    private readonly bool _alterWeg;
    private TimeSpan? _letzte;
    private TimeSpan _ohne;
    private TimeSpan _letzterLauf;

    /// <param name="alterWeg">Nur Gegenprobe im Test: der Weg vor GP-85 (Stoppuhr seit dem letzten gesehenen Prozess, Grenze vor
    /// der Frage nach dem Prozess geprueft).</param>
    public SpielWarten(bool alterWeg = false) => _alterWeg = alterWeg;

    /// <summary>Gezaehlte Zeit ohne Spielprozess.</summary>
    public TimeSpan OhneProzess => _ohne;

    /// <summary>Eine Pruefung zur App-Zeit <paramref name="jetzt"/>; <paramref name="laeuft"/> = ein Prozess ":spiel"/":phoenix"
    /// lebt. true = aufgeben (Absturz).</summary>
    public bool Aufgeben(TimeSpan jetzt, bool laeuft)
    {
        if (_alterWeg)
        {
            // vorher: while (ohneProzess.Elapsed < 20 s) { if (SpielLaeuft) ohneProzess.Restart(); ... } (Uhr ab dem Start)
            if (_letzte is null)
            {
                _letzte = jetzt;
                _letzterLauf = jetzt;
            }
            if (jetzt - _letzterLauf >= Grenze)
            {
                return true;
            }
            if (laeuft)
            {
                _letzterLauf = jetzt;
            }
            return false;
        }
        var schritt = _letzte is { } l ? jetzt - l : TimeSpan.Zero;
        _letzte = jetzt;
        if (laeuft)
        {
            _ohne = TimeSpan.Zero;
            return false;
        }
        if (schritt > Sprung)
        {
            // eingefroren: die Zeit dazwischen zaehlt nicht, nur ab jetzt
            schritt = TimeSpan.Zero;
        }
        _ohne += schritt;
        return _ohne >= Grenze;
    }

    /// <summary>Nach dem Ende: weiter warten, solange ein Spielprozess lebt, hoechstens <see cref="NachlaufGrenze"/> ab
    /// <paramref name="seitEnde"/> = 0.</summary>
    public static bool NachlaufWarten(TimeSpan seitEnde, bool laeuft) => laeuft && seitEnde < NachlaufGrenze;
}
