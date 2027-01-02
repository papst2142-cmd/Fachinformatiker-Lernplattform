namespace Lernplattform.Starter;

/// <summary>
/// Eine Engine U1 (Weisung EE-W25): die Regeln des Starters ohne Zugriff auf das System (Tests in Lernplattform.Tests).
/// </summary>
public static class StarterRegel
{
    /// <summary>Godot-Programm neben dem Starter, wie es <c>werkzeuge/godot/export.sh</c> nennt (Windows <c>Spiel.exe</c>,
    /// Linux <c>Spiel</c>). Immer der volle Pfad: Godot wechselt beim Start in seinen Programmordner.</summary>
    public static string SpielPfad(string starterOrdner, bool windows) =>
        Path.GetFullPath(Path.Combine(starterOrdner, windows ? "Spiel.exe" : "Spiel"));

    /// <summary>Ist dieser Aufruf ein Velopack-Schritt (<c>--veloapp-install</c>, <c>-updated</c>, <c>-obsolete</c>,
    /// <c>-uninstall</c>)? Dann startet der Starter das Godot-Programm nie, auch wenn Velopack einmal nicht selbst beendet.</summary>
    public static bool IstVelopackSchritt(IReadOnlyList<string> args) =>
        args.Count > 0 && args[0].StartsWith("--veloapp-", StringComparison.Ordinal);

    /// <summary>Umgebung fuer das Godot-Programm: voller Pfad der Uebergabe-Datei (gleich <c>StarterDienst.UebergabeUmgebung</c>).</summary>
    public const string UebergabeUmgebung = "LERNPLATTFORM_STARTER_UEBERGABE";

    /// <summary>So oft schaut der Starter, ob der Godot-Dienst uebernommen hat (oder das Programm endete).</summary>
    public const int UebergabeAbfrageMs = 100;

    /// <summary>Uebergabe-Datei im Datenordner, je Starter eigene (Prozessnummer), damit ein liegen gebliebener Rest nie gilt.</summary>
    public static string UebergabePfad(string datenordner, int pid) =>
        Path.GetFullPath(Path.Combine(datenordner, "starter-" + pid.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".uebergabe"));

    /// <summary>
    /// A 1.69.1 (Weisung EE-W62j F3 a): Umgebung fuer das Godot-Programm, wenn der Starter ohne Tongeraet mit dem stillen Treiber
    /// startet (Wert <see cref="KeinTongeraet"/>); die Diagnose zeigt dann „Ton: kein Gerät“.
    /// </summary>
    public const string TonGeraetUmgebung = "LERNPLATTFORM_TON_GERAET";

    public const string KeinTongeraet = "keins";

    /// <summary>
    /// Unter Linux ohne Tongeraet (kein <c>/dev/snd</c> oder darin kein <c>pcm…</c>-Geraet): Godots ALSA-Treiber schriebe beim Start
    /// „ERR_CANT_OPEN“ ins Protokoll (snd_pcm_open scheitert, vor jedem Code der App) und naehme dann selbst den stillen Treiber.
    /// Dann startet der Starter Godot gleich mit <c>--audio-driver Dummy</c>. Windows und Mac nie; ein vom Aufrufer schon gewaehlter
    /// Treiber bleibt. <paramref name="snd"/> = Eintraege in <c>/dev/snd</c> oder null, wenn der Ordner fehlt.
    /// </summary>
    public static bool StillerTon(bool linux, IEnumerable<string>? snd, IReadOnlyList<string> args) =>
        linux && !args.Any(a => a == "--audio-driver" || a.StartsWith("--audio-driver=", StringComparison.Ordinal))
        && (snd is null || !snd.Any(n => Path.GetFileName(n).StartsWith("pcm", StringComparison.Ordinal)));
}
