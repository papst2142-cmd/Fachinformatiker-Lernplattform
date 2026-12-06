namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Regel P12-678 (Optik-Fix nur mit Fehlerart und Gegenprobe): jeder Fix der Fassaden-Logik (A 1.52.0) laesst sich fuer einen
/// Test einzeln abschalten; die Bauprüfung muss dann die zugehoerige Fehlerart wieder finden. Nur Tests (AsyncLocal,
/// Sammelliste 307), im Programm immer leer. Namen: Buchstabe der Fehlerart bzw. Kurzname des Fixes (siehe Aufrufer).
/// </summary>
public static class Gegenprobe
{
    private static readonly AsyncLocal<string[]?> Aus = new();

    /// <summary>Abgeschaltete Fixe, durch Komma getrennt (z. B. "P682J,u"); null oder leer = alle Fixe an.</summary>
    public static string? OhneFuerTests
    {
        get => Aus.Value is { } a ? string.Join(",", a) : null;
        set => Aus.Value = string.IsNullOrEmpty(value) ? null : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Ist dieser Fix fuer den laufenden Test abgeschaltet? <see cref="BisA151"/> schaltet alle Fixe zugleich ab (Darstellung wie
    /// A 1.51.0 fuer die festen Zaehlwerte und Hashes); ausgenommen sind die Gegenproben, die einen Fehler erst erzeugen.
    /// </summary>
    public static bool Ohne(string name) =>
        Aus.Value is { } a && (Array.IndexOf(a, name) >= 0 || (Array.IndexOf(a, BisA151) >= 0 && !Erzeugend.Contains(name)));

    /// <summary>Name fuer "Darstellung bis A 1.51.0" (alle Fassaden-Fixe von A 1.52.0 aus; nur Tests).</summary>
    public const string BisA151 = "A151";

    /// <summary>Gegenproben, die nichts abschalten, sondern einen Fehler erzeugen (unter <see cref="BisA151"/> nie an).</summary>
    private static readonly HashSet<string> Erzeugend = new(StringComparer.Ordinal) { "SPLITTER", "P676ALT", "P684H" };
}
