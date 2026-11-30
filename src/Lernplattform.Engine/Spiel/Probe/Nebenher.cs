namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Engine-Welle V3b (Weisung P12-481): Arbeit nebenher auf einem eigenen Faden (nicht im Thread-Pool). Wer danach auf das
/// Ergebnis wartet, blockiert keinen Faden des Pools, auf den andere Arbeit wartet (die Pruefung des Werkzeugs laeuft selbst
/// im Pool neben Grenzen live und Laufzeiten). Ein Fehler kommt beim Warten als er selbst heraus (GetAwaiter().GetResult()).
/// </summary>
public static class Nebenher
{
    public static Task<T> Starten<T>(Func<T> arbeit) =>
        Task.Factory.StartNew(arbeit, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    public static Task Starten(Action arbeit) =>
        Task.Factory.StartNew(arbeit, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
