namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Regel P12-678 (Fix nur mit Gegenprobe): ein Fix laesst sich fuer einen Test einzeln abschalten; der Test zeigt dann das Verhalten
/// vor dem Fix. Nur Tests (AsyncLocal, Sammelliste 307), im Programm immer leer. Namen: Kurzname des Fixes (siehe Aufrufer).
/// </summary>
public static class Gegenprobe
{
    private static readonly AsyncLocal<string[]?> Aus = new();

    /// <summary>Abgeschaltete Fixe, durch Komma getrennt (z. B. "P515A"); null oder leer = alle Fixe an.</summary>
    public static string? OhneFuerTests
    {
        get => Aus.Value is { } a ? string.Join(",", a) : null;
        set => Aus.Value = string.IsNullOrEmpty(value) ? null : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>Ist dieser Fix fuer den laufenden Test abgeschaltet?</summary>
    public static bool Ohne(string name) => Aus.Value is { } a && Array.IndexOf(a, name) >= 0;
}
