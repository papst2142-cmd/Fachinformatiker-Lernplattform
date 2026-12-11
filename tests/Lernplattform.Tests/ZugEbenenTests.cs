using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.3, Sammelliste 572 (Weisung P12-826 Frage 2 a): Streifen am Zug im Godot-Teil. Abnahmesaetze: nach dem Laden liegt im Zug
/// an keiner Stelle einer Ebene mehr als ein Dreieck (0 Paare; Gegenprobe: das Netz der App hat Paare), und an jeder Stelle zeigt der
/// Godot-Teil dieselbe Farbe wie die App (dort gewinnt bei gleicher Tiefe das spaetere Dreieck). Geprueft an Probepunkten in jedem
/// Dreieck des App-Netzes, fuer jeden Wagen.
/// </summary>
public sealed class ZugEbenenTests
{
    private const int Z = Netz.Zahlen;

    private readonly record struct D(Vector3 A, Vector3 B, Vector3 C, Vector3 N, int Index)
    {
        public static D Aus(Netz n, int t)
        {
            Vector3 P(int k)
            {
                var i = (int)n.Indizes[(t * 3) + k] * Z;
                return new(n.Ecken[i], n.Ecken[i + 1], n.Ecken[i + 2]);
            }
            var (a, b, c) = (P(0), P(1), P(2));
            var x = Vector3.Cross(b - a, c - a);
            return new(a, b, c, x.Length() < 1e-12f ? Vector3.Zero : Vector3.Normalize(x), t);
        }

        public bool Gleich(D o) => N != Vector3.Zero && MathF.Abs(Vector3.Dot(N, o.N)) > 0.99995f && MathF.Abs(Vector3.Dot(N, o.A - A)) < 2e-5f;

        /// <summary>Gewichte von <paramref name="p"/> (in der Ebene) und ob der Punkt im Dreieck liegt (mit Rand <paramref name="rand"/>).</summary>
        public (float, float, float, bool) In(Vector3 p, float rand)
        {
            var (v0, v1, v2) = (B - A, C - A, p - A);
            var (d00, d01, d11) = (Vector3.Dot(v0, v0), Vector3.Dot(v0, v1), Vector3.Dot(v1, v1));
            var (d20, d21) = (Vector3.Dot(v2, v0), Vector3.Dot(v2, v1));
            var den = (d00 * d11) - (d01 * d01);
            var v = ((d11 * d20) - (d01 * d21)) / den;
            var w = ((d00 * d21) - (d01 * d20)) / den;
            var u = 1 - v - w;
            return (u, v, w, u >= rand && v >= rand && w >= rand);
        }
    }

    private static Vector3 Farbe(Netz n, D d, Vector3 p)
    {
        var (u, v, w, _) = d.In(p, 0);
        Vector3 F(int k)
        {
            var i = ((int)n.Indizes[(d.Index * 3) + k] * Z) + 6;
            return new(n.Ecken[i], n.Ecken[i + 1], n.Ecken[i + 2]);
        }
        return (F(0) * u) + (F(1) * v) + (F(2) * w);
    }

    [Fact]
    public void Zug_KeinePaareMehr_FarbeWieApp_GegenprobeAppNetz()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var app = szene.ZugNetze();
        Assert.NotEmpty(app);
        var paareApp = 0;
        var proben = 0;
        foreach (var roh in app)
        {
            var neu = ZugEbenen.OhneVerdeckte(roh, out var vorher);
            Assert.Equal(ZugEbenen.Paare(roh), vorher);
            paareApp += vorher;
            Assert.Equal(0, ZugEbenen.Paare(neu));
            var alt = Enumerable.Range(0, roh.Indizes.Count / 3).Select(t => D.Aus(roh, t)).ToArray();
            var jetzt = Enumerable.Range(0, neu.Indizes.Count / 3).Select(t => D.Aus(neu, t)).Where(d => d.N != Vector3.Zero).ToArray();
            foreach (var d in alt.Where(d => d.N != Vector3.Zero))
            {
                // Probepunkte im Inneren (Schwerpunkt und drei Punkte zu den Ecken hin)
                var s = (d.A + d.B + d.C) / 3;
                foreach (var p in new[] { s, (s * 0.7f) + (d.A * 0.3f), (s * 0.7f) + (d.B * 0.3f), (s * 0.7f) + (d.C * 0.3f) })
                {
                    // nur Punkte, die nicht auf einer Kante eines Dreiecks dieser Ebene liegen (die Reste haben nur Kanten auf
                    // Kanten der Ursprungsdreiecke: so liegt der Punkt in genau einem Rest)
                    var ebene = alt.Where(o => o.Gleich(d)).ToList();
                    if (ebene.Any(o => o.In(p, -1e-3f).Item4 && !o.In(p, 1e-3f).Item4))
                    {
                        continue;
                    }
                    // App: das letzte Dreieck derselben Ebene, das den Punkt enthaelt
                    var sieger = ebene.Last(o => o.In(p, 0).Item4);
                    var soll = Farbe(roh, sieger, p);
                    var treffer = jetzt.Where(o => o.Gleich(d) && o.In(p, 0).Item4).ToList();
                    Assert.Single(treffer);
                    Assert.True(Vector3.Distance(soll, Farbe(neu, treffer[0], p)) < 2e-3f, $"Farbe weicht ab bei {p}: {soll} gegen {Farbe(neu, treffer[0], p)}");
                    proben++;
                }
            }
        }
        Assert.True(paareApp > 1000, $"Gegenprobe: App-Netz hat nur {paareApp} Paare");
        Assert.True(proben > 1000);
    }

    [Fact]
    public void Klein_ZweiQuadrate_SpaeteresGewinnt()
    {
        // unten ein rotes Quadrat 0..2, darueber (spaeter, gleiche Ebene) ein blaues 1..2: Rest rot = 1x2, blau ganz
        var ecken = new List<float>();
        var ix = new List<uint>();
        void Quad(float x0, float x1, float r, float b, bool gegen)
        {
            var s = (uint)(ecken.Count / Z);
            foreach (var (x, z) in new[] { (x0, 0f), (x1, 0f), (x1, 2f), (x0, 2f) })
            {
                ecken.AddRange([x, 0, z, 0, 1, 0, r, 0, b]);
            }
            ix.AddRange(gegen ? [s, s + 1, s + 2, s, s + 2, s + 3] : [s, s + 2, s + 1, s, s + 3, s + 2]);
        }
        // das blaue liegt mit der Rueckseite nach oben: das Spiel zeichnet beide Seiten, es kaempft also auch mit dem roten
        Quad(0, 2, 1, 0, false);
        Quad(1, 2, 0, 1, true);
        var n = Netz.AusFeldern(ecken, ix);
        Assert.True(ZugEbenen.Paare(n) > 0);
        var neu = ZugEbenen.OhneVerdeckte(n, out _);
        Assert.Equal(0, ZugEbenen.Paare(neu));
        float Flaeche(Func<float, bool> farbe)
        {
            var f = 0f;
            for (var t = 0; t < neu.Indizes.Count / 3; t++)
            {
                var d = D.Aus(neu, t);
                if (farbe(neu.Ecken[((int)neu.Indizes[t * 3] * Z) + 6]))
                {
                    f += Vector3.Cross(d.B - d.A, d.C - d.A).Length() / 2;
                }
            }
            return f;
        }
        Assert.Equal(2f, Flaeche(r => r > 0.5f), 3);
        Assert.Equal(2f, Flaeche(r => r < 0.5f), 3);
        // Umlauf bleibt je Ursprungsdreieck: rote Reste wie das rote, blaue wie das blaue Quadrat
        for (var t = 0; t < neu.Indizes.Count / 3; t++)
        {
            var rot = neu.Ecken[((int)neu.Indizes[t * 3] * Z) + 6] > 0.5f;
            Assert.Equal(Math.Sign(Vector3.Dot(D.Aus(n, rot ? 0 : 2).N, Vector3.UnitY)), Math.Sign(Vector3.Dot(D.Aus(neu, t).N, Vector3.UnitY)));
        }
        Assert.NotEqual(Math.Sign(D.Aus(n, 0).N.Y), Math.Sign(D.Aus(n, 2).N.Y));
    }
}
