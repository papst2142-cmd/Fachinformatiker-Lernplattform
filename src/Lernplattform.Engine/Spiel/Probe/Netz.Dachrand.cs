using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Sammelliste 618 (Weisung GU-45r, Kaufhaus-Dach): saubere Dachraender. Die Dach-Bauteile der CC0-Modelle stehen je Seite einen
/// schmalen Rand ueber und liegen damit im Nachbarteil auf genau gleicher Hoehe. Bis A 1.50.0 fiel das nicht auf (gleiche Farbe);
/// seit das Dach Bitumen traegt, der schmale Rand aber nicht (<see cref="DachMindestbreite"/>), stritten beide je Bildpunkt um
/// dieselbe Tiefe und die helle Leiste franste aus. Hier wird das Bitumen genau dort ausgeschnitten, wo ein Rand darauf liegt.
/// </summary>
public sealed partial class Netz
{
    /// <summary>Hoechster Abstand zweier Dachflaechen, die als gleich hoch gelten.</summary>
    private const float GleichHoch = 0.002f;

    /// <summary>Kleinste Flaeche, die beim Ausschneiden zaehlt (darunter nur Rundung).</summary>
    private const float KleinsteFlaeche = 1e-6f;

    /// <summary>Gegenprobe Sammelliste 618: Dachraender wie bis A 1.67.0 (nur Tests, je Ablauf).</summary>
    public static bool DachrandAltFuerTests { get => DachrandAlt.Value; set => DachrandAlt.Value = value; }
    private static readonly AsyncLocal<bool> DachrandAlt = new();

    /// <summary>Schneidet aus den Dreiecken mit der Textur <paramref name="dach"/> alles aus, was ein gleich hoher Rand ohne sie deckt.</summary>
    private void DachraenderAusschneiden(int dach, bool[] gesperrt)
    {
        if (dach < 0 || DachrandAlt.Value)
        {
            return;
        }
        var flaechen = new List<int>();
        var raender = new List<int>();
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if (_ecken[(e0 * Zahlen) + 4] <= 0.95f || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
            {
                continue;
            }
            var marken = (Marke(e0) == dach ? 1 : 0) + (Marke(e1) == dach ? 1 : 0) + (Marke(e2) == dach ? 1 : 0);
            (marken == 3 ? flaechen : raender).Add(d);
        }
        if (flaechen.Count == 0 || raender.Count == 0)
        {
            return;
        }
        foreach (var d in flaechen)
        {
            var ganz = Eckig(d);
            List<List<float[]>> stuecke = [ganz];
            var geschnitten = false;
            foreach (var r in raender)
            {
                if (MathF.Abs(_ecken[((int)_indizes[r] * Zahlen) + 1] - ganz[0][1]) > GleichHoch)
                {
                    continue;
                }
                var rand = Eckig(r);
                if (!KastenTrifft(ganz, rand))
                {
                    continue;
                }
                var rest = new List<List<float[]>>();
                foreach (var s in stuecke)
                {
                    geschnitten |= Ausschneiden(s, rand, rest);
                }
                stuecke = rest;
            }
            if (geschnitten)
            {
                Ersetzen(d, stuecke);
            }
        }

        int Marke(int e) => Texturen.Lesen(new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8])).Schicht;

        List<float[]> Eckig(int d)
        {
            var aus = new List<float[]>(3);
            for (var k = 0; k < 3; k++)
            {
                var von = (int)_indizes[d + k] * Zahlen;
                var ecke = new float[Zahlen];
                for (var z = 0; z < Zahlen; z++)
                {
                    ecke[z] = _ecken[von + z];
                }
                aus.Add(ecke);
            }
            return aus;
        }
    }

    /// <summary>Ersetzt das Dreieck <paramref name="d"/> durch die Vielecke (das erste Dreieck an seiner Stelle, weitere am Ende).</summary>
    private void Ersetzen(int d, List<List<float[]>> stuecke)
    {
        var erstes = true;
        foreach (var s in stuecke)
        {
            var basis = (uint)AnzahlEcken;
            foreach (var ecke in s)
            {
                _ecken.AddRange(ecke);
            }
            for (var k = 1; k + 1 < s.Count; k++)
            {
                if (erstes)
                {
                    (_indizes[d], _indizes[d + 1], _indizes[d + 2]) = (basis, basis + (uint)k, basis + (uint)k + 1);
                    erstes = false;
                    continue;
                }
                _indizes.AddRange([basis, basis + (uint)k, basis + (uint)k + 1]);
            }
        }
        if (erstes)
        {
            // ganz verdeckt: leeres Dreieck, damit alle Bereiche nach Dreiecksnummer gueltig bleiben
            (_indizes[d + 1], _indizes[d + 2]) = (_indizes[d], _indizes[d]);
        }
    }

    private static bool KastenTrifft(List<float[]> a, List<float[]> b) =>
        a.Min(e => e[0]) < b.Max(e => e[0]) && b.Min(e => e[0]) < a.Max(e => e[0])
        && a.Min(e => e[2]) < b.Max(e => e[2]) && b.Min(e => e[2]) < a.Max(e => e[2]);

    /// <summary>
    /// Zieht das Dreieck <paramref name="rand"/> (von oben gesehen) vom gewoelbten Vieleck ab und legt die Reste in
    /// <paramref name="rest"/>. Rueckgabe: ob etwas weggeschnitten wurde (sonst liegt das Vieleck unveraendert im Rest).
    /// </summary>
    private static bool Ausschneiden(List<float[]> vieleck, List<float[]> rand, List<List<float[]>> rest)
    {
        var dreh = MathF.Sign(FlaecheVonOben(rand));
        var innen = vieleck;
        var aussen = new List<List<float[]>>();
        for (var k = 0; k < 3 && dreh != 0; k++)
        {
            var (p, q) = (rand[k], rand[(k + 1) % 3]);
            var laenge = MathF.Sqrt(((q[0] - p[0]) * (q[0] - p[0])) + ((q[2] - p[2]) * (q[2] - p[2])));
            float Seite(float[] e) => dreh * (((q[0] - p[0]) * (e[2] - p[2])) - ((q[2] - p[2]) * (e[0] - p[0]))) / laenge;
            var weg = Halb(innen, e => -Seite(e));
            if (MathF.Abs(FlaecheVonOben(weg)) > KleinsteFlaeche)
            {
                aussen.Add(weg);
            }
            innen = Halb(innen, Seite);
        }
        if (dreh == 0 || MathF.Abs(FlaecheVonOben(innen)) <= KleinsteFlaeche)
        {
            rest.Add(vieleck);
            return false;
        }
        rest.AddRange(aussen);
        return true;
    }

    /// <summary>Doppelte Flaeche von oben mit Vorzeichen (Drehsinn).</summary>
    private static float FlaecheVonOben(List<float[]> v)
    {
        var summe = 0f;
        for (var i = 1; i + 1 < v.Count; i++)
        {
            summe += ((v[i][0] - v[0][0]) * (v[i + 1][2] - v[0][2])) - ((v[i][2] - v[0][2]) * (v[i + 1][0] - v[0][0]));
        }
        return summe;
    }

    /// <summary>Teil des gewoelbten Vielecks mit <paramref name="seite"/> ab 0; neue Ecken liegen auf der Schnittlinie.</summary>
    private static List<float[]> Halb(List<float[]> v, Func<float[], float> seite)
    {
        const float genau = 1e-5f;
        var aus = new List<float[]>(v.Count + 1);
        for (var i = 0; i < v.Count; i++)
        {
            var (a, b) = (v[i], v[(i + 1) % v.Count]);
            var (sa, sb) = (seite(a), seite(b));
            if (sa >= -genau)
            {
                aus.Add(a);
            }
            if ((sa > genau && sb < -genau) || (sa < -genau && sb > genau))
            {
                var t = sa / (sa - sb);
                var neu = new float[Zahlen];
                for (var z = 0; z < Zahlen; z++)
                {
                    neu[z] = a[z] + ((b[z] - a[z]) * t);
                }
                aus.Add(neu);
            }
        }
        return aus;
    }
}
