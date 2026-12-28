namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.7 (Weisung GU-45bk Frage 1a, Meldung GU-92): fester Blocker nur fuer die Ende-Probe. Godot 4.8 haengt beim Beenden nur, wenn im
/// Augenblick von <c>WorkerThreadPool::exit_languages_threads()</c> noch ein Auftrag niedrigen Vorrangs WARTET; dieser Augenblick liegt
/// erst nach dem Abbau des Szenenbaums (lokal 700-900 ms nach dem X), auf schnellen Rechnern ist die Schlange bis dahin leer und die
/// Gegenprobe traf den Fall nicht (0 von 3). Mit dem Schalter <see cref="Schalter"/> stellt <c>GodotEnde.Beenden</c> deshalb zuerst einen
/// Auftrag an, der <see cref="SchlafMs"/> schlaeft (belegt den einen Platz niedrigen Vorrangs), und einen dahinter (wartet): genau Godots
/// Haenger-Bedingung, auf jedem Rechner. Ohne Schalter: nichts (Test <c>GodotEndeBlockerTests</c>).
/// </summary>
public static class EndeBlocker
{
    /// <summary>Schalter nur fuer die Ende-Probe (Job godot_spiel), wie <c>--ende-ohne-leeren</c>; nie im normalen Spiel.</summary>
    public const string Schalter = "--ende-blocker";

    /// <summary>So lange schlaeft der erste Auftrag (laenger als der Szenen-Abbau, kuerzer als die 20 s, nach denen die Probe "haengt" sagt).</summary>
    public const int SchlafMs = 3000;

    /// <summary>Schalter nur fuer die Ende-Probe "Schliessen waehrend des Ladens" (Weisung GU-45cp): ein Auftrag hohen Vorrangs laeuft
    /// beim Beenden, bis das erste Leeren durch ist, und stellt dann die zwei Auftraege niedrigen Vorrangs des Blockers an.</summary>
    public const string LadeSchalter = "--ende-lade-blocker";

    /// <summary>Nur das genaue Wort <see cref="LadeSchalter"/> schaltet den Lade-Blocker ein.</summary>
    public static bool LadeVerlangt(IReadOnlyList<string> benutzerArgumente) =>
        benutzerArgumente.Any(a => string.Equals(a, LadeSchalter, StringComparison.Ordinal));

    /// <summary>Nur das genaue Wort <see cref="Schalter"/> unter den Benutzer-Argumenten schaltet den Blocker ein.</summary>
    public static bool Verlangt(IReadOnlyList<string> benutzerArgumente) =>
        benutzerArgumente.Any(a => string.Equals(a, Schalter, StringComparison.Ordinal));
}
