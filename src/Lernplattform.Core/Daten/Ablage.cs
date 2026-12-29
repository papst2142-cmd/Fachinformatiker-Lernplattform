namespace Lernplattform.Core.Daten;

/// <summary>
/// Datenordner der C#-Linie (Plan 4.2): Windows %APPDATA%\Fachinformatiker-Lernplattform,
/// Linux ~/.local/share/fachinformatiker-lernplattform, macOS und Android im
/// App-Datenordner. Getrennt vom alten Ordner FISI-Lernplattform der Python-Linie.
/// Bleibt bei jedem Update gleich (durchgehende Update-Linie A, B, 1.0).
/// </summary>
public static class Ablage
{
    public const string Name = "Fachinformatiker-Lernplattform";

    /// <summary>
    /// Eine Engine U1 (Fund M2, Meldung EE-14): App-Ordner der Plattform, wenn .NET ihn nicht selbst kennt. Die .NET-Android-App
    /// setzt HOME auf den App-Ordner (<c>Context.getFilesDir()</c>), das Godot-Programm als eigene APK nicht: dort ist HOME leer
    /// und .NET rechnet <c>/data/Fachinformatiker-Lernplattform</c>. Das Godot-Programm meldet deshalb beim Modul-Start eine
    /// Quelle an (Godot <c>OS.GetUserDataDir()</c> = <c>getFilesDir()</c>); sie wird erst beim ersten Aufruf von
    /// <see cref="Datenordner"/> gefragt und gilt nur unter Android. Ohne Quelle bleibt alles wie bisher.
    /// </summary>
    public static void AppOrdnerQuelle(Func<string?> quelle)
    {
        ArgumentNullException.ThrowIfNull(quelle);
        _appOrdner = new Lazy<string?>(quelle, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    private static Lazy<string?>? _appOrdner;

    public static string Datenordner() =>
        Rechnen(Environment.GetEnvironmentVariable("LERNPLATTFORM_DATEN"), OperatingSystem.IsWindows(), OperatingSystem.IsLinux(),
            OperatingSystem.IsAndroid() ? _appOrdner?.Value : null, Environment.GetFolderPath);

    /// <summary>Die Regel von <see cref="Datenordner"/> ohne Zugriff auf das System (fuer Tests).</summary>
    internal static string Rechnen(string? eigener, bool windows, bool linux, string? appOrdner, Func<Environment.SpecialFolder, string> ordner)
    {
        if (eigener is { Length: > 0 })
        {
            return eigener;
        }
        if (windows)
        {
            return Path.Combine(ordner(Environment.SpecialFolder.ApplicationData), Name);
        }
        if (appOrdner is { Length: > 0 })
        {
            // Android: gleicher Ordner wie die .NET-Android-App (LocalApplicationData = getFilesDir(), Name ohne Kleinschreibung)
            return Path.Combine(appOrdner, Name);
        }
        var basis = ordner(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(basis, linux ? Name.ToLowerInvariant() : Name);
    }

    /// <summary>
    /// Phase 0, Spike D: Probe-Datei im Datenordner. Wird einmal angelegt und nie
    /// ueberschrieben; nach einem Update zeigt sie, dass der Datenordner erhalten blieb.
    /// </summary>
    public static string UpdateProbe(string version)
    {
        var ordner = Datenordner();
        Directory.CreateDirectory(ordner);
        var datei = Path.Combine(ordner, "update_probe.txt");
        if (!File.Exists(datei))
        {
            File.WriteAllText(datei, $"angelegt von {version} am {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        }
        return File.ReadAllText(datei);
    }
}
