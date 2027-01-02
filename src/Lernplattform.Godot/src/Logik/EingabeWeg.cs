namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.69.1 (Fehler-Patch, Meldung EE-39a F2 und F9): reine Regeln fuer den Weg von Maus, Finger und Fenster in die Spiele, damit
/// Tests sie ohne Godot pruefen (Gegenproben in <c>RueckfallTests</c>).
/// </summary>
public static class EingabeWeg
{
    /// <summary>
    /// F2: Laesst die Wurzel der Lernplattform (Lern-Start) Maus und Finger durch? Waehrend ein Arkade-Spiel laeuft ja, sonst nein
    /// (dann faengt sie wie jedes Fenster der App). Die Gegenprobe (Stand bis A 1.69.0) faengt immer.
    /// </summary>
    public static bool WurzelDurchlaessig(bool spielLaeuft, bool gegenprobe) => spielLaeuft && !gegenprobe;

    /// <summary>
    /// F9: Muss vor dem Bau eines Spiels auf das quer gemeldete Fenster gewartet werden? Nur am Handy (Android, kein Tablet), wenn
    /// das Fenster gerade nicht quer ist; PC und Tablet sind schon quer, dort aendert sich nichts.
    /// </summary>
    public static bool QuerAbwarten(bool android, bool tablet, int breite, int hoehe, bool gegenprobe) =>
        android && !tablet && breite <= hoehe && !gegenprobe;

    /// <summary>F9: Das Fenster gilt als quer, sobald es breiter als hoch ist.</summary>
    public static bool IstQuer(int breite, int hoehe) => breite > hoehe;

    /// <summary>F9: Hoechstens so lange wird auf das Drehen gewartet (danach baut das Spiel trotzdem, mit Fehlerzeile).</summary>
    public const int QuerWartenMs = 3000;
}
