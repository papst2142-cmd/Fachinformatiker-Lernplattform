namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.52.0 (Weisung P12-684, Kachel-Bau schneller): welche Dreiecke oder Flaechen eine Ecke nutzen, als Felder statt als eine Menge
/// je Ecke (weniger Speicher-Anlegen, weniger Speicherbereinigung beim Hausbau). Gleiche Antworten wie die Mengen des alten Wegs
/// (<see cref="Baupruefung.SucheAltFuerTests"/>, Test HausBauSchnellTests).
/// </summary>
public sealed partial class Netz
{
    /// <summary>
    /// Je Ecke: nutzen Dreiecke aus mindestens zwei verschiedenen Gruppen sie (alte Frage <c>nutzer[e].Count &gt; 1</c>)? Gezaehlt
    /// werden die Dreiecke 0 bis <paramref name="dn"/> mit ihrer Gruppe <paramref name="gruppe"/>.
    /// </summary>
    private bool[] MehrereGruppenJeEcke(int dn, Func<int, int> gruppe)
    {
        var ecken = AnzahlEcken;
        var erste = new int[ecken];
        var belegt = new bool[ecken];
        var mehrere = new bool[ecken];
        for (var d = 0; d < dn; d++)
        {
            var g = gruppe(d);
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                if (!belegt[e])
                {
                    (belegt[e], erste[e]) = (true, g);
                }
                else if (erste[e] != g)
                {
                    mehrere[e] = true;
                }
            }
        }
        return mehrere;
    }

    /// <summary>Je Ecke die Dreiecke, die sie nutzen (alle heutigen Dreiecke), als Bereich in einem Feld.</summary>
    private sealed class DreieckeJeEcke
    {
        private readonly int[] _start;
        private readonly int[] _liste;

        public DreieckeJeEcke(Netz netz)
        {
            var ix = netz._indizes;
            var ecken = netz.AnzahlEcken;
            _start = new int[ecken + 1];
            foreach (var e in ix)
            {
                _start[e + 1]++;
            }
            for (var i = 0; i < ecken; i++)
            {
                _start[i + 1] += _start[i];
            }
            _liste = new int[ix.Count];
            var pos = (int[])_start.Clone();
            for (var j = 0; j < ix.Count; j++)
            {
                _liste[pos[ix[j]]++] = j / 3;
            }
        }

        /// <summary>Liegen alle Dreiecke an Ecke <paramref name="e"/> in <paramref name="menge"/> (alte Frage <c>nutzer[e].IsSubsetOf(menge)</c>)?</summary>
        public bool AlleIn(int e, HashSet<int> menge)
        {
            if (e < 0 || e + 1 >= _start.Length || _start[e] == _start[e + 1])
            {
                throw new KeyNotFoundException("Ecke ohne Dreieck: " + e);
            }
            for (var i = _start[e]; i < _start[e + 1]; i++)
            {
                if (!menge.Contains(_liste[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
