using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

public sealed partial class Netz
{
    /// <summary>
    /// A 1.52.0 (P12-682 N2): Bereich der Ecken, die <see cref="StoesseSchliessen"/> zuletzt angelegt hat. Sie liegen auf der Stelle einer
    /// fremden Ecke, verbinden aber fuer die Marken-Regel (<c>Entmischen</c>) keine Teile, die vorher nur an einem T-Stoss aneinander
    /// lagen (Tuergriff am Rahmen der Gewerbehof-Tuer bleibt ohne Textur wie heute).
    /// </summary>
    internal (int Von, int Bis) StossEcken { get; private set; }

    /// <summary>
    /// A 1.52.0 (P12-682 N2): Ecken des ganzen Dreiecks je Teildreieck aus <see cref="StoesseSchliessen"/>. Die Fassadenregel beurteilt
    /// Dreiecke nach ihrer Form (Dicke, Hoehe, Breite); Teildreiecke sehen dort das ganze Dreieck wie vor dem Teilen (sonst kippt z. B.
    /// die Filiale: schmale Teildreiecke senken den Anteil flacher Flaechen, und die Wand verliert ihre Textur).
    /// </summary>
    internal Dictionary<int, (Vector3 A, Vector3 B, Vector3 C)>? StossGanz { get; private set; }

    /// <summary>
    /// A 1.52.0 (P12-684, schneller Hausbau): Dreiecke, die der letzte Aufruf von <see cref="StoesseSchliessen"/> geaendert oder angehaengt
    /// hat. Die naechste Runde muss nur ihre Kanten ganz pruefen; die Kanten aller anderen Dreiecke hatten in dieser Runde keinen Stoss und
    /// koennen nur an Ecken der geaenderten Dreiecke einen bekommen (<see cref="Baupruefung.TStoesse"/> mit geaendert).
    /// </summary>
    internal HashSet<int>? StossGeaendert { get; private set; }


    /// <summary>
    /// A 1.52.0 (Weisung P12-682 N2, Fehlerart t der Baupruefung): T-Stoesse schliessen. Liegt eine Ecke eines Dreiecks mitten auf
    /// der Kante eines anderen Dreiecks derselben Ebene (<see cref="Baupruefung.TStoesse"/>), rastert die Grafikkarte beide Seiten nicht
    /// Bildpunkt fuer Bildpunkt gleich, und durch die Ritze scheint, was hinter dem Haus liegt (gruene Linie neben der Gewerbehof-Hintertuer).
    /// Das Dreieck mit der langen Kante wird an diesen Ecken geteilt: genau eine Kante betroffen = Faecher von der gegenueberliegenden Ecke,
    /// sonst Faecher um den Schwerpunkt. Die neuen Ecken bekommen alle Werte (Normale, Farbe, Marken) linear entlang der Kante wie heute
    /// auf der Flaeche gezeichnet, aber den Ort der fremden Ecke (Ritze genau zu). Das erste Teildreieck bleibt an seinem Platz, die
    /// weiteren und die neuen Ecken kommen ans Ende (Bereiche davor bleiben gueltig). Dreiecke in <paramref name="ohne"/> (Indexbereiche:
    /// Baeume und Deko ohne Textur) bleiben. Ergebnis: Zahl der neuen Dreiecke.
    /// </summary>
    public int StoesseSchliessen(int vonDreieck = 0, IReadOnlyList<(int Von, int Bis)>? ohne = null, int eckenVon = -1,
        IReadOnlySet<int>? nurGeaendert = null)
    {
        var stoesse = Baupruefung.TStoesse(this, ohne, von: vonDreieck, geaendert: nurGeaendert);
        var geaendert = new HashSet<int>();
        StossGeaendert = geaendert;
        if (stoesse.Count == 0)
        {
            return 0;
        }

        var neu = 0;
        eckenVon = eckenVon < 0 ? AnzahlEcken : eckenVon;
        // Modellfarbe je Dreieck (Baupruefung) fuer die Teildreiecke mitfuehren
        var ur = Baupruefung.Ur.TryGetValue(this, out var u) ? new List<Vector3>(u) : null;
        foreach (var gruppe in stoesse.GroupBy(s => s.D))
        {
            var d = gruppe.Key;
            var ecke = new[] { (int)_indizes[d * 3], (int)_indizes[(d * 3) + 1], (int)_indizes[(d * 3) + 2] };
            var auf = new List<int>[3];
            foreach (var (_, k, l) in gruppe)
            {
                auf[k] = l;
            }
            // Rand des Dreiecks als Vieleck: Ecke k, dann die Ecken auf Kante k (je als neue Ecke mit den Werten dieses Dreiecks)
            var rand = new List<int>();
            for (var k = 0; k < 3; k++)
            {
                rand.Add(ecke[k]);
                foreach (var fremd in auf[k] ?? [])
                {
                    rand.Add(EckeAufKante(ecke[k], ecke[(k + 1) % 3], fremd));
                }
            }
            StossGanz ??= [];
            var ganz = StossGanz.TryGetValue(d, out var frueher) ? frueher : (Ort(ecke[0]), Ort(ecke[1]), Ort(ecke[2]));
            StossGanz[d] = ganz;
            var dreiecke = new List<(int, int, int)>();
            var betroffen = auf.Count(x => x is not null);
            if (betroffen == 1)
            {
                // Faecher von der Ecke gegenueber der einen Kante
                var k = Array.FindIndex(auf, x => x is not null);
                var spitze = ecke[(k + 2) % 3];
                var kette = new List<int> { ecke[k] };
                kette.AddRange(rand.Skip(rand.IndexOf(ecke[k]) + 1).Take(auf[k].Count));
                kette.Add(ecke[(k + 1) % 3]);
                for (var i = 0; i + 1 < kette.Count; i++)
                {
                    dreiecke.Add((kette[i], kette[i + 1], spitze));
                }
            }
            else
            {
                var mitte = Schwerpunkt(ecke);
                for (var i = 0; i < rand.Count; i++)
                {
                    dreiecke.Add((rand[i], rand[(i + 1) % rand.Count], mitte));
                }
            }
            // erste Ecke jedes Teildreiecks moeglichst eine alte Ecke (Regeln, die ein Dreieck nach seiner ersten Ecke einem Bereich
            // zuordnen: Modellstueck, Fensterbild); Drehen erhaelt den Umlaufsinn
            var alt = new HashSet<int>(ecke);
            for (var i = 0; i < dreiecke.Count; i++)
            {
                var (a0, b0, c0) = dreiecke[i];
                dreiecke[i] = alt.Contains(a0) ? (a0, b0, c0) : alt.Contains(b0) ? (b0, c0, a0) : alt.Contains(c0) ? (c0, a0, b0) : (a0, b0, c0);
            }
            (_indizes[d * 3], _indizes[(d * 3) + 1], _indizes[(d * 3) + 2]) = ((uint)dreiecke[0].Item1, (uint)dreiecke[0].Item2, (uint)dreiecke[0].Item3);
            geaendert.Add(d);
            foreach (var (a, b, c) in dreiecke.Skip(1))
            {
                _indizes.Add((uint)a);
                _indizes.Add((uint)b);
                _indizes.Add((uint)c);
                ur?.Add(ur[d]);
                StossGanz[(_indizes.Count / 3) - 1] = ganz;
                geaendert.Add((_indizes.Count / 3) - 1);
                neu++;
            }
        }
        StossEcken = (eckenVon, AnzahlEcken);
        if (ur is not null)
        {
            Baupruefung.Ur.AddOrUpdate(this, [.. ur]);
        }
        return neu;
    }

    /// <summary>Neue Ecke am Ort von <paramref name="fremd"/>, Werte linear zwischen <paramref name="a"/> und <paramref name="b"/>.</summary>
    private int EckeAufKante(int a, int b, int fremd)
    {
        var pa = new Vector3(_ecken[a * Zahlen], _ecken[(a * Zahlen) + 1], _ecken[(a * Zahlen) + 2]);
        var pb = new Vector3(_ecken[b * Zahlen], _ecken[(b * Zahlen) + 1], _ecken[(b * Zahlen) + 2]);
        var pf = new Vector3(_ecken[fremd * Zahlen], _ecken[(fremd * Zahlen) + 1], _ecken[(fremd * Zahlen) + 2]);
        var t = Math.Clamp(Vector3.Dot(pf - pa, pb - pa) / (pb - pa).LengthSquared(), 0f, 1f);
        var neu = AnzahlEcken;
        for (var j = 0; j < Zahlen; j++)
        {
            _ecken.Add(j < 3 ? pf[j] : _ecken[(a * Zahlen) + j] + ((_ecken[(b * Zahlen) + j] - _ecken[(a * Zahlen) + j]) * t));
        }
        Kopie(neu, a);
        // Sommerfarbe gleich gerechnet (so gleicht sie im Sommer bitgenau der Farbe)
        if (_sommer is { } so)
        {
            so.Add(so[a] + ((so[b] - so[a]) * t));
        }
        return neu;
    }

    /// <summary>Neue Ecke im Schwerpunkt des Dreiecks, alle Werte gemittelt.</summary>
    private int Schwerpunkt(int[] ecke)
    {
        var neu = AnzahlEcken;
        for (var j = 0; j < Zahlen; j++)
        {
            // so gerechnet, dass drei gleiche Werte (Marken) genau gleich bleiben
            var v0 = _ecken[(ecke[0] * Zahlen) + j];
            _ecken.Add(v0 + ((_ecken[(ecke[1] * Zahlen) + j] - v0 + (_ecken[(ecke[2] * Zahlen) + j] - v0)) / 3f));
        }
        Kopie(neu, ecke[0]);
        if (_sommer is { } so)
        {
            var s0 = so[ecke[0]];
            so.Add(s0 + ((so[ecke[1]] - s0 + (so[ecke[2]] - s0)) / 3f));
        }
        return neu;
    }

    /// <summary>A 1.52.0 (P12-682 N2): Breite des Schutzstreifens hinter einer offenen Stufe.</summary>
    public const float StreifenBreite = 5e-3f;

    /// <summary>
    /// A 1.52.0 (Weisung P12-682 N2, Fehlerart t): offene Stufen schliessen (<see cref="Baupruefung.OffeneStufen"/>, Linie im Sockel der
    /// Gewerbehof-Hintertuer). Hinter jeder solchen Kante kommt in der hinteren Ebene ein Schutzstreifen (5 mm breit, ganz hinter der vorderen
    /// Flaeche) mit allen Werten der hinteren Kante (Farbe, Marken): wo die Grafikkarte zwischen den beiden Kanten keinen
    /// Bildpunkt der vorderen Flaeche zeichnet, liegt jetzt dieselbe Flaeche statt des Bodens hinter dem Haus. Zwei Dreiecke je Kante, am
    /// Ende angehaengt (hinter allen Dreiecken mit Modellfarbe, die Baupruefung zaehlt sie nicht als Teile). Ergebnis: Zahl der Streifen.
    /// </summary>
    public int StufenSchliessen(IReadOnlyList<(int Von, int Bis)>? ohne = null)
    {
        var stufen = Baupruefung.OffeneStufen(this, ohne);
        var schon = new HashSet<(int, int)>();
        var zahl = 0;
        foreach (var (h, k, v) in stufen)
        {
            if (!schon.Add((h, k)))
            {
                continue;
            }
            var (ia, ib) = ((int)_indizes[(h * 3) + k], (int)_indizes[(h * 3) + ((k + 1) % 3)]);
            var (a, b) = (Ort(ia), Ort(ib));
            var n = Vector3.Normalize(Vector3.Cross(Ort((int)_indizes[(h * 3) + 1]) - Ort((int)_indizes[h * 3]), Ort((int)_indizes[(h * 3) + 2]) - Ort((int)_indizes[h * 3])));
            // dritte Ecke der vorderen Flaeche in die hintere Ebene geschoben: der Streifen liegt ganz hinter der vorderen Flaeche
            // (ragt nirgends ueber sie hinaus) und reicht von der Kante StreifenBreite weit zu ihr hin
            var richtung = Vector3.Normalize(b - a);
            float Abstand(Vector3 p) => Vector3.Cross(richtung, p - a).Length();
            var vorn = Enumerable.Range(0, 3).Select(j => Ort((int)_indizes[(v * 3) + j])).MaxBy(Abstand);
            vorn -= n * Vector3.Dot(vorn - a, n);
            var hoehe = Abstand(vorn);
            var t = hoehe > 0f ? MathF.Min(1f, StreifenBreite / hoehe) : 0f;
            var (sa, sb) = ((vorn - a) * t, (vorn - b) * t);
            var e0 = AnzahlEcken;
            foreach (var (quelle, verschoben) in new[] { (ia, Vector3.Zero), (ib, Vector3.Zero), (ib, sb), (ia, sa) })
            {
                for (var z = 0; z < Zahlen; z++)
                {
                    _ecken.Add(_ecken[(quelle * Zahlen) + z] + (z < 3 ? verschoben[z] : 0f));
                }
                Kopie(AnzahlEcken - 1, quelle);
            }
            // Umlauf wie das hintere Dreieck (Normale n)
            var gleich = Vector3.Dot(Vector3.Cross(b - a, (b + sb) - a), n) > 0f;
            uint[] neu = gleich ? [(uint)e0, (uint)(e0 + 1), (uint)(e0 + 2), (uint)e0, (uint)(e0 + 2), (uint)(e0 + 3)]
                : [(uint)e0, (uint)(e0 + 2), (uint)(e0 + 1), (uint)e0, (uint)(e0 + 3), (uint)(e0 + 2)];
            _indizes.AddRange(neu);
            zahl++;
        }
        // die Streifen bekommen keine Modellfarbe (Baupruefung.Ur): sie sind verborgene Helfer, keine Flaeche des Modells
        return zahl;
    }
}
