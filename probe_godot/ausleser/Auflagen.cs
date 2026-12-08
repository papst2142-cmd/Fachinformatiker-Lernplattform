// GP-26 (Nico 08.12.2026, nur Messung und Vorschlag, kein Bau im Spiel): Haeuser ohne Doppelarbeit.
// Fenster, Tueren, Sockel, Schilder und Schmuck liegen als eigene Flaechen knapp VOR einer Wand (oder Flaeche) desselben Hauses.
// Jeder Bildpunkt dort wird zweimal gerechnet (Wand, dann Auflage). Hier: je Haus die Dreiecke finden, die parallel und hoechstens
// 40 cm vor einer anderen Flaeche liegen und von ihr ganz getragen werden (Ecken und Schwerpunkt auf Flaechen derselben Ebene), Flaechen zaehlen und ein
// Netz "ohne Auflagen" schreiben (Art 31, nur fuer den Kostenfall "Haeuser ohne Auflagen": zeigt, was die Doppelarbeit kostet).
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace GodotProbe.Ausleser;

internal static class Auflagen
{
    private const int Z = Netz.Zahlen;

    /// <summary>Hoechster Abstand einer Auflage vor ihrer Wand: 0,08 Einheiten = 40 cm (1 Einheit = 5 m; Sockel der CC0-Modelle 0,035 bis 0,07).</summary>
    private static readonly float Abstand = float.Parse(Environment.GetEnvironmentVariable("GP_AUFLAGE_ABSTAND") ?? "0.08", System.Globalization.CultureInfo.InvariantCulture);

    public static readonly double[] Verteilung = new double[20];

    public sealed record Ergebnis(string Name, int Art, float[] Ecken, uint[] Indizes);

    private readonly record struct Tri(Vector3 A, Vector3 B, Vector3 C, Vector3 N, float D, float Flaeche);

    public static List<Ergebnis> Bauen(IReadOnlyList<(string Name, int Art, Netz Netz)> netze, Action<string> zeile)
    {
        var aus = new List<Ergebnis>();
        double alleFlaeche = 0, alleAuflage = 0;
        long alleTri = 0, alleAufTri = 0;
        foreach (var (name, art, netz) in netze)
        {
            if (art != 1)
            {
                continue;
            }
            var e = netz.EckenFeld.ToArray();
            var ix = netz.IndizesFeld.ToArray();
            var tris = new Tri[ix.Length / 3];
            for (var t = 0; t < tris.Length; t++)
            {
                Vector3 P(uint i) => new(e[i * Z], e[(i * Z) + 1], e[(i * Z) + 2]);
                var a = P(ix[t * 3]);
                var b = P(ix[(t * 3) + 1]);
                var c = P(ix[(t * 3) + 2]);
                var kreuz = Vector3.Cross(b - a, c - a);
                var fl = kreuz.Length() / 2;
                var n = fl > 1e-12f ? Vector3.Normalize(kreuz) : Vector3.Zero;
                tris[t] = new Tri(a, b, c, n, Vector3.Dot(n, a), fl);
            }
            var auflage = new bool[tris.Length];
            double flaeche = 0, aufFlaeche = 0;
            for (var t = 0; t < tris.Length; t++)
            {
                var x = tris[t];
                flaeche += x.Flaeche;
                if (x.Flaeche <= 1e-12f)
                {
                    continue;
                }
                // getragen: die drei Ecken und der Schwerpunkt liegen je auf einer Flaeche derselben Ebene dahinter (die Wand darf aus
                // mehreren Dreiecken bestehen, z. B. ein Viereck mit Diagonale unter dem Fenster)
                var punkte = new[] { x.A, x.B, x.C, (x.A + x.B + x.C) / 3 };
                var ebenen = new Dictionary<int, int>();
                for (var w = 0; w < tris.Length; w++)
                {
                    var y = tris[w];
                    if (w == t || y.Flaeche <= 1e-12f || Vector3.Dot(x.N, y.N) < 0.995f)
                    {
                        continue;
                    }
                    var vor = Vector3.Dot(y.N, x.A) - y.D;
                    if (vor <= 1e-5f || vor > Abstand)
                    {
                        continue;
                    }
                    var schluessel = (int)MathF.Round(vor * 1e4f);
                    ebenen.TryGetValue(schluessel, out var maske);
                    for (var k = 0; k < 4; k++)
                    {
                        if (Traegt(y, punkte[k]))
                        {
                            maske |= 1 << k;
                        }
                    }
                    ebenen[schluessel] = maske;
                    if (maske == 15)
                    {
                        auflage[t] = true;
                        aufFlaeche += x.Flaeche;
                        Verteilung[Math.Min(19, (int)(vor / Abstand * 20))] += x.Flaeche;
                        break;
                    }
                }
            }
            var neuIx = new List<uint>();
            for (var t = 0; t < tris.Length; t++)
            {
                if (!auflage[t])
                {
                    neuIx.AddRange([ix[t * 3], ix[(t * 3) + 1], ix[(t * 3) + 2]]);
                }
            }
            var anzahl = auflage.Count(v => v);
            alleFlaeche += flaeche;
            alleAuflage += aufFlaeche;
            alleTri += tris.Length;
            alleAufTri += anzahl;
            zeile(System.FormattableString.Invariant($"AUFLAGEN {name}: Dreiecke {tris.Length}, Auflagen {anzahl}, Flaeche {flaeche * 25:0} m2, Auflagen {aufFlaeche * 25:0} m2 ({100 * aufFlaeche / Math.Max(flaeche, 1e-9):0.0} %)"));
            aus.Add(new Ergebnis(name + ":ohne_auflagen", 31, e, [.. neuIx]));
        }
        zeile(System.FormattableString.Invariant($"AUFLAGEN gesamt: Dreiecke {alleTri}, Auflagen {alleAufTri}, Flaeche {alleFlaeche * 25:0} m2, Auflagen {alleAuflage * 25:0} m2 ({100 * alleAuflage / Math.Max(alleFlaeche, 1e-9):0.0} %)"));
        zeile("AUFLAGEN Abstand-Verteilung (m2 je 1/20 der Grenze): " + string.Join(" ", Verteilung.Select(v => (v * 25).ToString("0", System.Globalization.CultureInfo.InvariantCulture))));
        return aus;
    }

    /// <summary>Punkt p (nach Projektion auf die Ebene von y) liegt im Dreieck y (mit kleiner Zugabe).</summary>
    private static bool Traegt(Tri y, Vector3 p)
    {
        var q = p - (y.N * (Vector3.Dot(y.N, p) - y.D));
        var v0 = y.C - y.A;
        var v1 = y.B - y.A;
        var v2 = q - y.A;
        float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d02 = Vector3.Dot(v0, v2), d11 = Vector3.Dot(v1, v1), d12 = Vector3.Dot(v1, v2);
        var nenner = (d00 * d11) - (d01 * d01);
        if (Math.Abs(nenner) < 1e-14f)
        {
            return false;
        }
        var u = ((d11 * d02) - (d01 * d12)) / nenner;
        var v = ((d00 * d12) - (d01 * d02)) / nenner;
        const float zugabe = 1e-3f;
        return u >= -zugabe && v >= -zugabe && u + v <= 1 + zugabe;
    }
}
