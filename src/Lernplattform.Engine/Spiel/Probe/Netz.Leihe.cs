using System.Buffers;
using System.Runtime.InteropServices;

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
    /// <summary>
    /// A 1.52.0 (Hausbau schneller, gleiches Ergebnis): Wert an die Liste einer Kante haengen, mit einer Suche im Woerterbuch statt
    /// zwei, die neue Liste gleich fuer zwei Werte (fast jede Kante gehoert zu zwei Dreiecken). Reihenfolge wie vorher.
    /// </summary>
    internal static void KanteDazu<TK, T>(Dictionary<TK, List<T>> jeKante, TK kante, T wert) where TK : notnull
    {
        ref var liste = ref CollectionsMarshal.GetValueRefOrAddDefault(jeKante, kante, out _);
        (liste ??= new List<T>(2)).Add(wert);
    }
}
