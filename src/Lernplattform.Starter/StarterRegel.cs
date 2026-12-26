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
}
