namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.58.3 (Sammelliste 572): Netz aus fertigen Ecken (je <see cref="Zahlen"/> Werte) und Indizes, z. B. fuer den Godot-Teil, der
/// ein Modell nach dem Laden umrechnet (<c>ZugEbenen</c>). Keine Faerbung, keine Marken: die Werte werden genau so uebernommen.
/// </summary>
public sealed partial class Netz
{
    public static Netz AusFeldern(IEnumerable<float> ecken, IEnumerable<uint> indizes)
    {
        var n = new Netz();
        n._ecken.AddRange(ecken);
        n._indizes.AddRange(indizes);
        if (n._ecken.Count % Zahlen != 0 || n._indizes.Count % 3 != 0 || n._indizes.Any(i => i >= n._ecken.Count / Zahlen))
        {
            throw new ArgumentException("Ecken oder Indizes passen nicht zusammen");
        }
        return n;
    }
}
