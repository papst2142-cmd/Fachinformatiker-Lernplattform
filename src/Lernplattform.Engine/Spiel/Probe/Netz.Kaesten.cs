using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

public sealed partial class Netz
{
    /// <summary>
    /// A 1.52.0 (Weisung P12-682, Entscheid F01; Fehlerart o der Baupruefung): ein dunkler Kasten des Modells, der ganz vor einer
    /// Glasscheibe sitzt und einen Teil von ihr zudeckt (Filiale: untere Scheibe des Fensters oben links), verschwindet; man sieht die
    /// Scheibe dahinter wie bei den anderen Fenstern. Seine Dreiecke werden zu Punkten (alle drei Ecken gleich), Zahl und Reihenfolge der
    /// Dreiecke bleiben. Ergebnis: Zahl der Kaesten.
    /// </summary>
    public int KaestenVorScheibenEntfernen()
    {
        var kaesten = Baupruefung.KaestenVorScheiben(this);
        foreach (var kasten in kaesten)
        {
            foreach (var d in kasten)
            {
                _indizes[(d * 3) + 1] = _indizes[d * 3];
                _indizes[(d * 3) + 2] = _indizes[d * 3];
            }
        }
        return kaesten.Count;
    }

    /// <summary>
    /// A 1.52.0 (Weisung P12-683 M2, Fehlerart n): die Oberseite jeder Tuerplatte (<see cref="Baupruefung.PlattenDeckel"/>) sieht aus und
    /// wird beleuchtet wie die Vorderseite der Platte (Farbe und Marke der Vorderseite, Normale nach aussen, im Winter ohne Schnee): von oben
    /// keine helle Linie ueber der Tuer. Ecken, die andere Dreiecke mitnutzen, werden dafuer verdoppelt.
    /// </summary>
    public void PlattenDeckelGlaetten(IReadOnlyList<StadtTuer> tueren)
    {
        foreach (var (oben, vorn, aussen) in Baupruefung.PlattenDeckel(this, tueren))
        {
            Baupruefung.PlattenOben.GetOrCreateValue(this).UnionWith(oben);
            var drin = oben.ToHashSet();
            var fremd = new HashSet<int>();
            for (var d = 0; d < _indizes.Count / 3; d++)
            {
                if (!drin.Contains(d))
                {
                    for (var k = 0; k < 3; k++)
                    {
                        fremd.Add((int)_indizes[(d * 3) + k]);
                    }
                }
            }
            var kopien = new Dictionary<int, int>();
            foreach (var d in oben)
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(d * 3) + k];
                    if (fremd.Contains(e))
                    {
                        if (!kopien.TryGetValue(e, out var neu))
                        {
                            neu = AnzahlEcken;
                            for (var z = 0; z < Zahlen; z++)
                            {
                                _ecken.Add(_ecken[(e * Zahlen) + z]);
                            }
                            Kopie(neu, e);
                            kopien[e] = neu;
                        }
                        _indizes[(d * 3) + k] = (uint)neu;
                        e = neu;
                    }
                    _ecken[(e * Zahlen) + 3] = aussen.X;
                    _ecken[(e * Zahlen) + 4] = aussen.Y;
                    _ecken[(e * Zahlen) + 5] = aussen.Z;
                    for (var z = 6; z < Zahlen; z++)
                    {
                        _ecken[(e * Zahlen) + z] = _ecken[(vorn * Zahlen) + z];
                    }
                }
            }
        }
    }

}
