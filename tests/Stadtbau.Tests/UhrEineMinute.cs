using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.81.0 (Weisungen P12-747 und P12-753): neue Staedte bekommen die Uhr 13 Minuten je 105 Schritte, die Stadt-Datei damit
/// Formatversion 8, das Projekt 10. Tests, die eine andere Formatnummer oder eine alte Datei bitgleich pruefen (ihr Ziel ist
/// nicht die Uhr), rechnen in diesem Block mit der Uhr bis S 0.80.4 (<see cref="Aussen.UhrEineMinuteFuerTests"/>); die neue
/// Uhr pruefen <c>W4bTests</c> und die Formattests mit Nenner.
/// </summary>
internal sealed class UhrEineMinute : IDisposable
{
    private readonly bool _vorher = Aussen.UhrEineMinuteFuerTests;

    public UhrEineMinute() => Aussen.UhrEineMinuteFuerTests = true;

    public void Dispose() => Aussen.UhrEineMinuteFuerTests = _vorher;
}
