using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Engine-Welle V3 (Weisung P12-460/461, Nico 4a): Werkzeug bei grossen Staedten schneller. Die schnelleren Rechnungen der
/// Engine (Linien und Punkte nach Feldern, Strassennetz der Autos, Fahrbahn und Kreuzungsfelder im Verkehr) muessen GENAU
/// dasselbe ergeben wie die ganze Rechnung bis A 1.21.0 (Gegenproben je Ablauf: <see cref="Linienraster.AusFuerTests"/>,
/// <see cref="Autostrecken.NetzAusAltFuerTests"/>, <see cref="Verkehr.FahrbahnAltFuerTests"/>), an Stadt 1 (aktive Fassung),
/// Fassung 0 und der Testkarte. Der Verkehr im Spiel faehrt dadurch unveraendert (gleicher Stand nach gleichen Schritten).
/// </summary>
public sealed class EngineRasterTests
{
    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    private static readonly Dictionary<string, Lazy<StadtSzene>> Szenen = new()
    {
        ["aktiv"] = new(() => Szene(AktiveFassung.Laden(Lesen))),
        ["fassung0"] = new(() => Szene(AktiveFassung.LadenNummer(Lesen, 0))),
        ["testkarte"] = new(() => Szene(StadtFassung.Lesen(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "tests/Lernplattform.Tests/Testdaten/testkarte_256.fistadt"))))),
    };

    private static StadtSzene Szene(StadtFassung f)
    {
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        return StadtSzene.Bauen(f.StadtFuer(inhalt), null, SpielGrafikTests.Bibliothek.Value);
    }

    public static TheoryData<string> Staedte => ["aktiv", "fassung0", "testkarte"];

    private static T Alt<T>(Func<T> rechnen)
    {
        (Linienraster.AusFuerTests, Autostrecken.NetzAusAltFuerTests, Verkehr.FahrbahnAltFuerTests) = (true, true, true);
        try
        {
            return rechnen();
        }
        finally
        {
            (Linienraster.AusFuerTests, Autostrecken.NetzAusAltFuerTests, Verkehr.FahrbahnAltFuerTests) = (false, false, false);
        }
    }

    private static string Text(Autostrecken.Netz n) => string.Join("\n",
        [string.Join(";", n.Knoten), string.Join(";", n.Grad), string.Join(";", n.Ringe),
            .. n.Kanten.Select(k => $"{k.Von} {k.Nach} {k.Teil} {k.Vorwaerts} {k.Ring} {k.Strasse} {string.Join(",", k.Linie)}")]);

    [Theory]
    [MemberData(nameof(Staedte))]
    public void Strassennetz_GleichWieGanzeRechnung(string welche)
    {
        var s = Szenen[welche].Value.Strassen;
        var neu = Autostrecken.NetzAus(s);
        var alt = Alt(() => Autostrecken.NetzAus(s));
        Assert.NotEmpty(neu.Kanten);
        Assert.Equal(Text(alt), Text(neu));
        Assert.Equal(Alt(() => Verkehr.KreuzungenAus(s)), Verkehr.KreuzungenAus(s));
    }

    /// <summary>
    /// Viele Strassen, deren Enden knapp (bis zu <see cref="Autostrecken.KnotenNah"/>) neben gemeinsamen Punkten auf und an den
    /// Grenzen der Felder liegen, dazu Enden auf einer anderen Strasse: dasselbe Netz wie die ganze Rechnung.
    /// </summary>
    [Fact]
    public void Strassennetz_EndenAnFeldgrenzen_GleichWieGanzeRechnung()
    {
        var z = new Random(4612);
        var feld = 2 * Autostrecken.KnotenNah;
        var punkte = Enumerable.Range(0, 60).Select(_ => new Vector2(z.Next(0, 40) * feld, z.Next(0, 40) * feld)).ToList();
        Vector2 Nahe(Vector2 p) => p + new Vector2((float)((z.NextDouble() * 2) - 1) * Autostrecken.KnotenNah * 0.99f, (float)((z.NextDouble() * 2) - 1) * Autostrecken.KnotenNah * 0.99f);
        var strassen = new List<IReadOnlyList<Vector2>>();
        for (var i = 0; i < 150; i++)
        {
            var (a, b) = (punkte[z.Next(punkte.Count)], punkte[z.Next(punkte.Count)]);
            if (a != b)
            {
                strassen.Add([Nahe(a), (a + b) / 2, Nahe(b)]);
            }
        }
        var neu = Autostrecken.NetzAus(strassen);
        Assert.Equal(Text(Alt(() => Autostrecken.NetzAus(strassen))), Text(neu));
        Assert.Equal(Alt(() => Verkehr.KreuzungenAus(strassen)), Verkehr.KreuzungenAus(strassen));
    }

    /// <summary>Nicos Ziel „das Spiel bleibt gleich“: Autos und Busse stehen nach gleichen Schritten genau gleich, auch mit der Figur auf der Strasse.</summary>
    [Theory]
    [MemberData(nameof(Staedte))]
    public void Verkehr_GleicherStandWieGanzeRechnung(string welche)
    {
        var szene = Szenen[welche].Value;
        var figur = szene.Strassen.Where(l => l.Count > 0).Select(l => l[l.Count / 2]).ToList();
        string Fahren()
        {
            var v = Verkehr.Fuer(szene);
            var zeilen = new List<string>();
            for (var i = 0; i < 6; i++)
            {
                var f = figur[(i * 7) % figur.Count];
                v.Probe(5, f.X, f.Y);
                zeilen.Add(string.Join(";", v.Autos.Select(a => $"{a.Modell} {a.Weg:R} {a.Lage().Ort}")));
            }
            return string.Join("\n", zeilen);
        }
        var neu = Fahren();
        Assert.Equal(Alt(Fahren), neu);
        Assert.Contains("car-", neu);
    }

    [Fact]
    public void Linienraster_FindetJedeLinieInDerWeite_GleicheErsteWieAlle()
    {
        var z = new Random(461);
        var linien = new List<IReadOnlyList<Vector2>>();
        for (var i = 0; i < 300; i++)
        {
            var p = new Vector2((float)(z.NextDouble() * 200), (float)(z.NextDouble() * 200));
            var l = new List<Vector2> { p };
            for (var k = z.Next(0, 6); k > 0; k--)
            {
                p += new Vector2((float)(z.NextDouble() * 30) - 15, (float)(z.NextDouble() * 30) - 15);
                l.Add(p);
            }
            linien.Add(l);
        }
        linien.Add([]);
        linien.Add([new(float.NaN, 3)]);
        foreach (var weite in new[] { 0.5f, 1.25f, 3f })
        {
            var r = new Linienraster(linien, weite);
            for (var n = 0; n < 3000; n++)
            {
                var q = new Vector2((float)(z.NextDouble() * 220) - 10, (float)(z.NextDouble() * 220) - 10);
                var kandidaten = r.Kandidaten(q).ToList();
                Assert.Equal(kandidaten.Order().Distinct(), kandidaten);
                for (var i = 0; i < linien.Count; i++)
                {
                    if (linien[i].Count > 0 && Kurve.Abstand(q, linien[i]) < weite)
                    {
                        Assert.Contains(i, kandidaten);
                    }
                }
                var erste = Enumerable.Range(0, linien.Count).FirstOrDefault(i => Kurve.Abstand(q, linien[i]) < weite, -1);
                Assert.Equal(erste, r.Erste(q, weite));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => r.Erste(Vector2.Zero, weite + 0.01f));
        }
    }

    /// <summary>Flaechen (Teiche): ein Punkt innen und das schliessende Stueck vom letzten zum ersten Punkt finden ihren Rand.</summary>
    [Fact]
    public void Linienraster_Flaechen_PunktInnenUndSchliessendesStueck()
    {
        IReadOnlyList<Vector2> teich = [new(10, 10), new(30, 10), new(30, 30), new(10, 30)];
        var r = new Linienraster([teich], 0.5f, flaechen: true);
        Assert.Contains(0, r.Kandidaten(new Vector2(20, 20)));
        Assert.Contains(0, r.Kandidaten(new Vector2(10.2f, 20)));
        Assert.Empty(r.Kandidaten(new Vector2(40, 40)));
        var ohne = new Linienraster([teich], 0.5f);
        Assert.Empty(ohne.Kandidaten(new Vector2(20, 20)));
    }

    [Fact]
    public void Punktraster_ImRechteck_AlleUndAufsteigend()
    {
        var z = new Random(460);
        var punkte = Enumerable.Range(0, 2000).Select(_ => new Vector2((float)(z.NextDouble() * 100), (float)(z.NextDouble() * 100))).ToList();
        punkte.Add(new Vector2(float.PositiveInfinity, 0));
        var r = new Punktraster(punkte);
        for (var n = 0; n < 500; n++)
        {
            var (x0, y0) = ((float)(z.NextDouble() * 110) - 5, (float)(z.NextDouble() * 110) - 5);
            var (x1, y1) = (x0 + (float)(z.NextDouble() * 8), y0 + (float)(z.NextDouble() * 8));
            var im = r.Im(x0, y0, x1, y1);
            Assert.Equal(im.Order(), im);
            for (var i = 0; i < punkte.Count; i++)
            {
                var p = punkte[i];
                if (p.X >= x0 && p.X <= x1 && p.Y >= y0 && p.Y <= y1)
                {
                    Assert.Contains(i, im);
                }
            }
            Assert.Contains(punkte.Count - 1, im);
        }
    }

    [Fact]
    public void Gegenprobe_AusFuerTests_AlleLinienUndPunkte()
    {
        IReadOnlyList<Vector2> a = [new(0, 0), new(1, 0)];
        IReadOnlyList<Vector2> b = [new(100, 100), new(101, 100)];
        Assert.Equal([0], new Linienraster([a, b], 1f).Kandidaten(new Vector2(0.5f, 0.5f)));
        Linienraster.AusFuerTests = true;
        try
        {
            Assert.Equal([0, 1], new Linienraster([a, b], 1f).Kandidaten(new Vector2(0.5f, 0.5f)));
            Assert.Equal([0, 1], new Punktraster([a[0], b[0]]).Im(0, 0, 1, 1));
        }
        finally
        {
            Linienraster.AusFuerTests = false;
        }
    }
}
