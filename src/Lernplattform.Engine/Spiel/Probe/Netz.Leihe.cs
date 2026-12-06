using System.Buffers;

namespace Lernplattform.Core.Spiel.Probe;

public sealed partial class Netz
{
    /// <summary>
    /// A 1.52.0 (Hausbau schneller): Hilfsfelder eines Schritts aus dem gemeinsamen Vorrat (ArrayPool), geleert wie ein neues Feld;
    /// am Ende des Schritts zurueck (using). Grosse Felder kamen sonst je Schritt neu in den Large Object Heap.
    /// </summary>
    private sealed class Leihe : IDisposable
    {
        private readonly List<Action> _zurueck = [];

        public T[] Neu<T>(int laenge)
        {
            var feld = ArrayPool<T>.Shared.Rent(Math.Max(1, laenge));
            Array.Clear(feld, 0, laenge);
            _zurueck.Add(() => ArrayPool<T>.Shared.Return(feld));
            return feld;
        }

        public void Dispose()
        {
            foreach (var z in _zurueck)
            {
                z();
            }
            _zurueck.Clear();
        }
    }
}
