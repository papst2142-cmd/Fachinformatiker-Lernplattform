using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5a (A 1.50.0): Materialmarken fuer die Texturen (<see cref="Texturen"/>). Nur die Eckfarben aendern sich (Marke auf
/// dem Gruenanteil); Lage, Normalen, Dreiecke und Indizes bleiben gleich.
/// </summary>
public sealed partial class Netz
{
    /// <summary>Hoechster Abstand der Dreiecksfarbe zur Fassadenfarbe, der noch als Fassade zaehlt (Entwurf P12-363).</summary>
    public const float FassadenAbstand = 0.22f;

    /// <summary>Mindestbreite eines Dachdreiecks in beide Richtungen (Simse und schmale Kanten bleiben ohne Bitumen).</summary>
    public const float DachMindestbreite = 0.15f;

    /// <summary>Zahl der Ecken mit Materialmarke (fuer Tests und den Problembericht).</summary>
    public int MitMarke
    {
        get
        {
            var n = 0;
            for (var e = 0; e < AnzahlEcken; e++)
            {
                if (_ecken[(e * Zahlen) + 7] >= 15.5f)
                {
                    n++;
                }
            }
            return n;
        }
    }

    /// <summary>
    /// Boden der Stadt: jede nach oben zeigende Ecke, deren Farbe (bis 0,004) in <paramref name="tabelle"/> steht, bekommt die
    /// Marke dieser Textur (Gehweg, Strasse, Gras). Ecken mit Schnee oder Leuchtmarke bleiben ohne Marke.
    /// </summary>
    public void BodenMarkieren(IReadOnlyList<(Vector3 Farbe, int Schicht)> tabelle)
    {
        for (var e = 0; e < AnzahlEcken; e++)
        {
            var i = e * Zahlen;
            if (_ecken[i + 4] < 0.7f || _ecken[i + 6] >= 1.5f || _ecken[i + 7] >= 1.5f)
            {
                continue;
            }
            var f = new Vector3(_ecken[i + 6], _ecken[i + 7], _ecken[i + 8]);
            foreach (var (farbe, schicht) in tabelle)
            {
                if (Vector3.Distance(farbe, f) < 0.004f)
                {
                    _ecken[i + 7] += Texturen.Marke(schicht);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Ein Haus (Entwurf P12-363, Lehren der Probe): Fassade = groesste Familie der Wandfarben nach Flaeche (Toene bis 0,13
    /// zusammen); jedes Wanddreieck dieser Familie (mittlere Farbe bis <see cref="FassadenAbstand"/>) bekommt
    /// <paramref name="wand"/>. Dach = nach oben zeigende Dreiecke ab 30 % der Haushoehe, mindestens
    /// <see cref="DachMindestbreite"/> breit, bekommen <paramref name="dach"/>. Glas (Leuchtmarke mit Glasfarbe) bekommt
    /// <see cref="Texturen.Glas"/>. Je Dreieck entschieden, alle drei Ecken gleich (sonst mischt der Shader markierte und
    /// unmarkierte Ecken). Rahmen, Tueren, Deko, Pflanzen behalten ihre Farbe. <paramref name="ziegel"/> (Wahl im Werkzeug,
    /// Weisung P12-575): schraege Dachflaechen (Normale nach oben zwischen 0,3 und 0,95) ab 30 % der Haushoehe, gleiche Breite;
    /// -1 = ohne Textur wie bisher. <paramref name="wand"/> -1 = Waende ohne Textur (Wahl „Farbe“).
    /// </summary>
    public void HausMarkieren(int wand, int dach, int ziegel = -1)
    {
        var n = AnzahlEcken;
        if (n == 0)
        {
            return;
        }
        var maxY = float.MinValue;
        for (var e = 0; e < n; e++)
        {
            maxY = MathF.Max(maxY, _ecken[(e * Zahlen) + 1]);
        }
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        Vector3 F(int e) => new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
        static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
        var histogramm = new Dictionary<Vector3, float>();
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            var e = (int)_indizes[d];
            var f = F(e);
            if (f.X >= 1.5f || f.Y >= 1.5f || Hell(f) < 0.1f || MathF.Abs(_ecken[(e * Zahlen) + 4]) >= 0.3f)
            {
                continue;
            }
            var flaeche = Vector3.Cross(P(_indizes[d + 1]) - P(_indizes[d]), P(_indizes[d + 2]) - P(_indizes[d])).Length() / 2;
            var q = new Vector3(MathF.Round(f.X * 50) / 50, MathF.Round(f.Y * 50) / 50, MathF.Round(f.Z * 50) / 50);
            histogramm[q] = histogramm.GetValueOrDefault(q) + flaeche;
        }
        Vector3? fassade = histogramm.Count == 0 ? null
            : histogramm.Keys.OrderByDescending(k => histogramm.Where(h => Vector3.Distance(h.Key, k) <= 0.13f).Sum(h => (double)h.Value))
                .ThenBy(k => k.X).ThenBy(k => k.Y).ThenBy(k => k.Z).First();
        var markiert = new bool[n];
        Vector3 Ohne(int e)
        {
            var f = F(e);
            return markiert[e] ? Texturen.Lesen(f).Farbe : f;
        }
        void Setzen(int e0, int e1, int e2, int schicht)
        {
            foreach (var e in (ReadOnlySpan<int>)[e0, e1, e2])
            {
                if (!markiert[e])
                {
                    _ecken[(e * Zahlen) + 7] += Texturen.Marke(schicht);
                    markiert[e] = true;
                }
            }
        }
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if (markiert[e0] && markiert[e1] && markiert[e2])
            {
                continue;
            }
            var fm = (Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f;
            var ny = _ecken[(e0 * Zahlen) + 4];
            if (fm.X >= 3.5f && fm.X < 5.5f)
            {
                if (StadtTueren.IstGlas(fm - new Vector3(Nachtlicht.Marke)))
                {
                    Setzen(e0, e1, e2, Texturen.Glas);
                }
            }
            else if (wand >= 0 && fassade is { } fa && fm.X < 1.5f && fm.Y < 1.5f && MathF.Abs(ny) < 0.3f && Hell(fm) >= 0.1f
                && Vector3.Distance(fm, fa) <= FassadenAbstand)
            {
                Setzen(e0, e1, e2, wand);
            }
        }
        if (dach < 0 && ziegel < 0)
        {
            return;
        }
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if (markiert[e0] && markiert[e1] && markiert[e2])
            {
                continue;
            }
            var (a, b, c) = (P(_indizes[d]), P(_indizes[d + 1]), P(_indizes[d + 2]));
            var ny = _ecken[(e0 * Zahlen) + 4];
            var schicht = ny > 0.95f ? dach : ny > 0.3f ? ziegel : -1;
            if (schicht < 0 || a.Y < maxY * 0.3f)
            {
                continue;
            }
            var bx = MathF.Max(a.X, MathF.Max(b.X, c.X)) - MathF.Min(a.X, MathF.Min(b.X, c.X));
            var bz = MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - MathF.Min(a.Z, MathF.Min(b.Z, c.Z));
            var fm = (Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f;
            if (bx >= DachMindestbreite && bz >= DachMindestbreite && fm.X < 1.5f && fm.Y < 1.5f && Hell(fm) >= 0.1f)
            {
                Setzen(e0, e1, e2, schicht);
            }
        }
    }
}
