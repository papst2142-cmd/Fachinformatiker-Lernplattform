namespace Lernplattform.Programm;

/// <summary>
/// U1 Schritt 3 (EE-W31): Messzeilen des mitgebauten <c>Zustand</c> im Godot-Teil (in der App: <c>Lernplattform.Messung.Messwerte</c>;
/// der Name <c>Lernplattform.Messung</c> ist im Godot-Teil schon eine Klasse des Spiels). Nur Sammeln, der Start-Test liest sie.
/// </summary>
public static class Messwerte
{
    private static readonly System.Collections.Concurrent.ConcurrentQueue<string> _zeilen = new();

    public static IReadOnlyCollection<string> Zeilen => _zeilen;

    public static void Notiere(string text) => _zeilen.Enqueue(text);
}
