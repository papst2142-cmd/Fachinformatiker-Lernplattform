using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// S 0.83.0 Saeulen-Kappe neu (Weisung P12-1046 Punkt 1, Probebau P12-1043 Abschnitt 2). Abnahmesaetze:
/// <list type="bullet">
/// <item>Der Schnee liegt an der obersten Lage der Saeule an und schwebt nie: in allen 8 Zacken ist der Abstand der Kappe zur
/// Lage hoechstens 2 % (Gegenprobe <see cref="Tannenersatz.KappeAltFuerTests"/>: alte runde Kappe = rot).</item>
/// <item>Nie mehr Dreiecke: jede Saeule hat hoechstens 28 Dreiecke (wie heute).</item>
/// <item>Die Kappe traegt die Kennung Gruen 255 (Marke + 14 im Netz), damit der Shader dort im Winter ohne Neigungsgrenze Schnee legt.</item>
/// </list>
/// </summary>
public sealed class TannenKappeTests
{
    private static readonly string[] Saeulen = ["tree_large", "tree_small"];

    private static readonly (bool Mehr, bool Schlank, bool Wahl)[] Formen =
        [(false, false, false), (true, false, false), (false, true, false), (true, true, false), (false, false, true)];

    private static GrafikModell Original(string name)
    {
        Tannenersatz.AusFuerTests = true;
        try
        {
            return SpielGrafikTests.Bibliothek.Value.Modell(Tannenmodelle.Zeichnen(name))!;
        }
        finally
        {
            Tannenersatz.AusFuerTests = false;
        }
    }

    private static Vector3 Ecke(GrafikModell m, int d, int k) =>
        new(m.Ecken[(d * 9) + (k * 3)], m.Ecken[(d * 9) + (k * 3) + 1], m.Ecken[(d * 9) + (k * 3) + 2]);

    private static bool IstKappe(GrafikModell m, int d) =>
        m.EckFarben is { } e && e[(d * 9) + 1] == 255 && e[(d * 9) + 4] == 255 && e[(d * 9) + 7] == 255;

    /// <summary>Dreiecke der Kappe: neu die mit Kennung Gruen 255, alt (ohne Kennung) die letzten 4 (runde Kappe mit 4 Seiten).</summary>
    private static List<int> Kappe(GrafikModell m)
    {
        var neu = Enumerable.Range(0, m.Dreiecke).Where(d => IstKappe(m, d)).ToList();
        return neu.Count > 0 ? neu : [.. Enumerable.Range(m.Dreiecke - 4, 4)];
    }

    /// <summary>Naechster Punkt des Dreiecks a, b, c zu p (Ericson, Real-Time Collision Detection 5.1.5).</summary>
    private static Vector3 Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a;
        var ac = c - a;
        var ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0)
        {
            return a;
        }
        var bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3)
        {
            return b;
        }
        var vc = (d1 * d4) - (d3 * d2);
        if (vc <= 0 && d1 >= 0 && d3 <= 0)
        {
            return a + (ab * (d1 / (d1 - d3)));
        }
        var cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6)
        {
            return c;
        }
        var vb = (d5 * d2) - (d1 * d6);
        if (vb <= 0 && d2 >= 0 && d6 <= 0)
        {
            return a + (ac * (d2 / (d2 - d6)));
        }
        var va = (d3 * d6) - (d5 * d4);
        if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0)
        {
            return b + ((c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))));
        }
        var n = 1f / (va + vb + vc);
        return a + (ab * (vb * n)) + (ac * (vc * n));
    }

    /// <summary>
    /// Je Randpunkt der Kappe (neu 8 Zacken, alt 4 Seiten): kleinster Abstand zur obersten Lage (allen Nadel-Dreiecken ausser der
    /// Kappe), bezogen auf den Abstand des Randpunkts von der Achse der Saeule (unter der Spitze).
    /// </summary>
    private static List<(int Zacke, float Abstand)> Abstaende(GrafikModell m)
    {
        var kappe = Kappe(m);
        var spitze = kappe.SelectMany(d => new[] { Ecke(m, d, 0), Ecke(m, d, 1), Ecke(m, d, 2) }).MaxBy(p => p.Y);
        var lage = Enumerable.Range(0, m.Dreiecke).Except(kappe).ToList();
        var liste = new List<(int, float)>();
        var z = 0;
        foreach (var d in kappe)
        {
            var p = Ecke(m, d, 0);
            var best = float.MaxValue;
            foreach (var l in lage)
            {
                best = MathF.Min(best, Vector3.Distance(p, Naechster(p, Ecke(m, l, 0), Ecke(m, l, 1), Ecke(m, l, 2))));
            }
            var r = new Vector2(p.X - spitze.X, p.Z - spitze.Z).Length();
            liste.Add((z++, best / MathF.Max(r, 1e-6f)));
        }
        return liste;
    }

    [Fact]
    public void SaeulenKappe_SchwebtNie_InAllenAchtZacken()
    {
        foreach (var name in Saeulen)
        {
            var o = Original(name);
            foreach (var art in Tannenersatz.Arten)
            {
                foreach (var (mehr, schlank, wahl) in Formen)
                {
                    var m = Tannenersatz.Ersatz(o, art, mehr, schlank, wahl);
                    var kappe = Enumerable.Range(0, m.Dreiecke).Count(d => IstKappe(m, d));
                    Assert.True(kappe == 8, $"{name} {Tannenersatz.Name(art)} mehr={mehr} schlank={schlank} wahl={wahl}: {kappe} Kappen-Dreiecke statt 8");
                    var ab = Abstaende(m);
                    Assert.Equal(8, ab.Count);
                    foreach (var (z, a) in ab)
                    {
                        Assert.True(a <= 0.02f, $"{name} {Tannenersatz.Name(art)} mehr={mehr} schlank={schlank} wahl={wahl} Zacke {z}: Abstand Kappe zur Lage {a:P1} > 2 %");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Nie mehr Dreiecke als mit der alten Kappe; Saeulen ohne Stamm (A1, A2) hoechstens 28, mit Stamm (B1, B2) kommen die
    /// Stamm-Dreiecke dazu (wie heute).
    /// </summary>
    [Fact]
    public void SaeulenKappe_HoechstensAchtundzwanzigDreiecke()
    {
        foreach (var name in Saeulen)
        {
            var o = Original(name);
            foreach (var art in Tannenersatz.Arten)
            {
                foreach (var (mehr, schlank, wahl) in Formen)
                {
                    var m = Tannenersatz.Ersatz(o, art, mehr, schlank, wahl);
                    GrafikModell alt;
                    Tannenersatz.KappeAltFuerTests = true;
                    try
                    {
                        alt = Tannenersatz.Ersatz(o, art, mehr, schlank, wahl);
                    }
                    finally
                    {
                        Tannenersatz.KappeAltFuerTests = false;
                    }
                    var text = $"{name} {Tannenersatz.Name(art)} mehr={mehr} schlank={schlank} wahl={wahl}: {m.Dreiecke} Dreiecke, alte Kappe {alt.Dreiecke}";
                    Assert.True(m.Dreiecke <= alt.Dreiecke, text);
                    Assert.True(art / 10 != 1 || m.Dreiecke <= 28, text + " > 28");
                }
            }
        }
    }

    [Fact]
    public void Gegenprobe_AlteKappe_SchwebtUndIstRot()
    {
        foreach (var name in Saeulen)
        {
            var o = Original(name);
            GrafikModell alt;
            Tannenersatz.KappeAltFuerTests = true;
            try
            {
                alt = Tannenersatz.Ersatz(o, Tannenersatz.Arten[0], false, false, false);
            }
            finally
            {
                Tannenersatz.KappeAltFuerTests = false;
            }
            Assert.DoesNotContain(Enumerable.Range(0, alt.Dreiecke), d => IstKappe(alt, d));
            Assert.True(alt.Dreiecke <= 28, $"{name}: alte Kappe {alt.Dreiecke} Dreiecke");
            // die alte Kappe ist breiter als die Lage: die Pruefung muss sie in mindestens einer Zacke finden
            var ab = Abstaende(alt);
            Assert.Equal(4, ab.Count);
            Assert.Contains(ab, t => t.Abstand > 0.02f);
        }
    }

    [Fact]
    public void KappenKennung_WirdImNetzZuMarkePlusVierzehn()
    {
        Assert.Equal(14, Tannenersatz.KappeZusatz);
        // seit A 1.66.1 stehen die Shader-Quellen in der Engine (StadtFlaeche.Shader.cs leitet nur weiter)
        var shader = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        Assert.Contains("float kappe = step(13.0, roh.g);", shader, StringComparison.Ordinal);
        Assert.Contains("s *= mix(smoothstep(0.15, 0.35, fn.y), 1.0, kappe);", shader, StringComparison.Ordinal);
    }
}
