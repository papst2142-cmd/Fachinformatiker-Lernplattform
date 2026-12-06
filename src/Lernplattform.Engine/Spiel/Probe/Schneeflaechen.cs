using System.Numerics;
using System.Runtime.CompilerServices;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Entwurf P12-676 A6/A7: Schnee-Splitter je ganzer Flaeche statt je Dreieck. Eine Flaeche = zusammenhaengende Dreiecke in
/// derselben Ebene (Normale gleich, Abstand unter 1 mm). Splitter (ohne Schnee) ist eine Flaeche nur ganz: schmale Kante
/// (Breite = Flaeche / Diagonale unter 4 cm bei mehr als 10 cm Laenge und schraeg, flach erst unter 1 cm) oder kleine Schraege
/// (Diagonale unter 12 cm, nicht flach).
/// So ist jede nach oben zeigende Flaeche ganz weiss oder ganz ohne Schnee, nie Teilstreifen (Fensterbank als Saegezahn).
/// Pflanzen (Gruen) sind nie Splitter (Schnee wie in A 1.51.0).
/// </summary>
internal static class Schneeflaechen
{
    /// <summary>Je Dreieck: Breite und Diagonale seiner Flaeche im Raum des Modells.</summary>
    internal sealed record Masse(float[] Breite, float[] Diagonale);

    private static readonly ConditionalWeakTable<GrafikModell, Masse> Gemerkt = [];

    public static Masse Von(GrafikModell m) => Gemerkt.GetValue(m, Rechnen);

    /// <summary>Ist das Dreieck <paramref name="d"/> Teil einer Splitter-Flaeche (Masse mit <paramref name="groesse"/> skaliert)?</summary>
    public static bool Splitter(GrafikModell m, int d, float groesse, float oben)
    {
        if (Jahreszeitfarben.PflanzeDreieck(m, d))
        {
            return false;
        }
        var w = Von(m);
        var breite = w.Breite[d] * groesse;
        var diagonale = w.Diagonale[d] * groesse;
        // flache schmale Flaechen (Fensterbank, Traufe, Gesims) behalten Schnee wie in A 1.51.0, nur unter 1 cm Breite nicht
        return (diagonale > 0.1f && (breite < 0.01f || (breite < 0.04f && oben < 0.97f))) || (diagonale < 0.12f && oben < 0.99f);
    }

    private static Masse Rechnen(GrafikModell m)
    {
        var e = m.Ecken;
        var n = m.Dreiecke;
        var normale = new Vector3[n];
        var abstand = new float[n];
        var flaeche = new float[n];
        var eltern = new int[n];
        for (var d = 0; d < n; d++)
        {
            eltern[d] = d;
            var a = P(e, d, 0);
            var k = Vector3.Cross(P(e, d, 1) - a, P(e, d, 2) - a);
            var l = k.Length();
            flaeche[d] = l / 2;
            normale[d] = l > 1e-12f ? k / l : Vector3.Zero;
            abstand[d] = Vector3.Dot(normale[d], a);
        }
        int Wurzel(int x)
        {
            while (eltern[x] != x)
            {
                eltern[x] = eltern[eltern[x]];
                x = eltern[x];
            }
            return x;
        }
        // gemeinsame Ecke (auf 0,5 mm gerundet) und gleiche Ebene -> gleiche Flaeche
        var jeEcke = new Dictionary<(int, int, int), List<int>>();
        for (var d = 0; d < n; d++)
        {
            if (normale[d] == Vector3.Zero)
            {
                continue;
            }
            for (var i = 0; i < 3; i++)
            {
                var p = P(e, d, i);
                var s = ((int)MathF.Round(p.X * 2000), (int)MathF.Round(p.Y * 2000), (int)MathF.Round(p.Z * 2000));
                if (!jeEcke.TryGetValue(s, out var liste))
                {
                    jeEcke[s] = liste = [];
                }
                foreach (var o in liste)
                {
                    if (Vector3.Dot(normale[o], normale[d]) > 0.9998f && MathF.Abs(abstand[o] - abstand[d]) < 0.001f)
                    {
                        var ra = Wurzel(o);
                        var rb = Wurzel(d);
                        if (ra != rb)
                        {
                            eltern[ra] = rb;
                        }
                    }
                }
                liste.Add(d);
            }
        }
        var summe = new Dictionary<int, (float Flaeche, Vector3 Min, Vector3 Max)>();
        for (var d = 0; d < n; d++)
        {
            var r = Wurzel(d);
            var (f, lo, hi) = summe.TryGetValue(r, out var v) ? v : (0f, new Vector3(float.MaxValue), new Vector3(float.MinValue));
            for (var i = 0; i < 3; i++)
            {
                lo = Vector3.Min(lo, P(e, d, i));
                hi = Vector3.Max(hi, P(e, d, i));
            }
            summe[r] = (f + flaeche[d], lo, hi);
        }
        var breite = new float[n];
        var diagonale = new float[n];
        for (var d = 0; d < n; d++)
        {
            var (f, lo, hi) = summe[Wurzel(d)];
            var diag = Vector3.Distance(lo, hi);
            diagonale[d] = diag;
            breite[d] = diag > 1e-6f ? f / diag : 0;
        }
        return new Masse(breite, diagonale);
    }

    private static Vector3 P(float[] e, int d, int i) => new(e[(d * 9) + (i * 3)], e[(d * 9) + (i * 3) + 1], e[(d * 9) + (i * 3) + 2]);
}
