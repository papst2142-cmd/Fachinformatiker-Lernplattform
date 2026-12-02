namespace Lernplattform.Spiel;

/// <summary>
/// Weisung P7-16 (Haenger "ausserhalb"): Werte des Betriebssystems fuer langsame Bilder in spiel_bilder.log.
/// Die Plattform setzt sie (Android: MainActivity mit Speicherbereinigung von Java, Waermezustand,
/// ausgelassenen Bildern und Beruehrungen); am PC bleiben sie leer. Nur messen, nichts aendern (ausser der Bildwiederholrate, Patch A 1.20.1).
/// </summary>
public static class Systemwerte
{
    /// <summary>Zeile fuer den Kopf der Datei (z. B. Android-Version, Bildwiederholrate), null = keine.</summary>
    public static Func<string?>? Kopf { get; set; }

    /// <summary>
    /// Werte im Zeitraum von <c>von</c> bis jetzt (Zeitstempel von <see cref="System.Diagnostics.Stopwatch.GetTimestamp"/>),
    /// gerufen nur fuer langsame Bilder im Oberflaechen-Thread; null = nichts.
    /// </summary>
    public static Func<long, string?>? Seit { get; set; }

    /// <summary>
    /// Weisung P7-17: Zeitstempel (<see cref="System.Diagnostics.Stopwatch.GetTimestamp"/>) des letzten Fingers
    /// auf oder ab, gesetzt von der Plattform (Android: MainActivity), 0 = keiner.
    /// </summary>
    public static long Finger { get; set; }

    /// <summary>
    /// Patch A 1.20.1 (Weisung P12-449 Punkt 1): Takt des Bildschirms in Hz, von der Plattform gesetzt (Android: Bildwiederholrate
    /// der Anzeige), 0 = unbekannt (PC). Damit warten Bildbremse und Zeitschritt im Takt (<see cref="Core.Spiel.Probe.Bildtakt"/>).
    /// </summary>
    public static double Bildwiederholrate { get; set; }

    /// <summary>
    /// Welle G1 A 1.43.0 (Weisung P12-566, Nico 1a): Waermestatus des Geraets (Android <c>PowerManager.CurrentThermalStatus</c>,
    /// 0 bis 6, -1 = nicht verfuegbar), von der Plattform gesetzt; null = keiner (PC). Die Stadt liest ihn hoechstens einmal je Sekunde.
    /// </summary>
    public static Func<int>? Waerme { get; set; }

    /// <summary>
    /// Patch A 1.20.2 (Weisung P12-451 Punkt 2): Takt-Rueckruf des Systems (Android: Choreographer, im Oberflaechen-Faden), mit dem
    /// Zeitpunkt des Takts als Zeitstempel von <see cref="System.Diagnostics.Stopwatch.GetTimestamp"/>. Am PC kommt keiner.
    /// </summary>
    public static event Action<long>? Takt;

    /// <summary>Die Plattform meldet einen Takt (nur im Oberflaechen-Faden).</summary>
    public static void TaktMelden(long zeitstempel)
    {
        _taktGemeldet = true;
        Takt?.Invoke(zeitstempel);
    }

    /// <summary>Patch A 1.20.2: hat die Plattform schon einen Takt gemeldet? (sonst Bildbremse wie bis A 1.20.1)</summary>
    public static bool TaktDa => Takt is not null && _taktGemeldet;

    private static bool _taktGemeldet;

    /// <summary>
    /// Patch A 1.20.2 (Weisung P12-451 Punkt 3): wie lange die Plattform den letzten Finger auf/ab selbst bearbeitet hat
    /// (Android: Dauer von DispatchTouchEvent in ms, Speicher in Bytes, Art) fuer die Zeile eines langsamen Bilds.
    /// </summary>
    public static (double Ms, long Bytes, string Art) FingerArbeit { get; set; }
}
