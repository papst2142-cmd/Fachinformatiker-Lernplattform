using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.50.0 (Weisung P12-606 Punkt 4, Sollwert-Aenderung Nr. 36, Fund von Chat „Gittermuster an den braunen Unterseiten des
/// Nadelbaums“): Die Tannen des Graveyard Kit flackerten, weil die braune Unterseite jeder Nadelschicht genau in der Ebene der
/// gruenen Oberseite lag (das Spiel zeichnet beide Seiten, dann gewinnt mal die eine, mal die andere Flaeche). Die reparierte
/// Fassung (Tabelle <see cref="Tannenmodelle"/>) hat keine zwei Flaechen mehr uebereinander in einer Ebene, steht nur einmal im
/// Modell (die Original-Datei enthaelt das Netz zweimal) und sieht sonst gleich aus (Kasten, Farben). Gegenprobe: die alten Modelle.
/// </summary>
public sealed class TannenReparaturTests
{
    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static Vector3 Ecke(GrafikModell m, int d, int k) => new(m.Ecken[(d * 9) + (k * 3)], m.Ecken[(d * 9) + (k * 3) + 1], m.Ecken[(d * 9) + (k * 3) + 2]);

    private static Vector3 Normale(GrafikModell m, int d)
    {
        var n = Vector3.Cross(Ecke(m, d, 1) - Ecke(m, d, 0), Ecke(m, d, 2) - Ecke(m, d, 0));
        return n.Length() > 0 ? Vector3.Normalize(n) : n;
    }

    private static bool Innen(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 v0 = b - a, v1 = c - a, v2 = p - a;
        float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1);
        var nenner = (d00 * d11) - (d01 * d01);
        if (MathF.Abs(nenner) < 1e-12f)
        {
            return false;
        }
        var v = ((d11 * d20) - (d01 * d21)) / nenner;
        var w = ((d00 * d21) - (d01 * d20)) / nenner;
        return MathF.Min(MathF.Min(1 - v - w, v), w) > 0.02f;
    }

    /// <summary>Paare von Flaechen, die in einer Ebene (Abstand unter 0,005) uebereinander liegen (gleiche oder Gegen-Normale).</summary>
    internal static int PaareInEinerEbene(GrafikModell m)
    {
        var paare = 0;
        for (var i = 0; i < m.Dreiecke; i++)
        {
            var ni = Normale(m, i);
            for (var j = i + 1; j < m.Dreiecke; j++)
            {
                var nj = Normale(m, j);
                if (MathF.Abs(Vector3.Dot(ni, nj)) < 0.98f || MathF.Abs(Vector3.Dot(ni, Ecke(m, j, 0) - Ecke(m, i, 0))) > 0.005f)
                {
                    continue;
                }
                var mi = (Ecke(m, i, 0) + Ecke(m, i, 1) + Ecke(m, i, 2)) / 3;
                var mj = (Ecke(m, j, 0) + Ecke(m, j, 1) + Ecke(m, j, 2)) / 3;
                var jInI = new[] { Ecke(m, j, 0), Ecke(m, j, 1), Ecke(m, j, 2), mj }.Any(p => Innen(p, Ecke(m, i, 0), Ecke(m, i, 1), Ecke(m, i, 2)));
                var iInJ = new[] { Ecke(m, i, 0), Ecke(m, i, 1), Ecke(m, i, 2), mi }.Any(p => Innen(p, Ecke(m, j, 0), Ecke(m, j, 1), Ecke(m, j, 2)));
                if (jInI || iInJ)
                {
                    paare++;
                }
            }
        }
        return paare;
    }

    public static TheoryData<string> Tannen() => [.. Tannenmodelle.Repariert];

    [Theory]
    [MemberData(nameof(Tannen))]
    public void Repariert_KeineFlaechenUebereinander_GegenprobeAlt(string name)
    {
        var alt = Grafik.Modell(name)!;
        var neu = Grafik.Modell(Tannenmodelle.Zeichnen(name))!;
        Assert.Equal(name + Tannenmodelle.Zusatz, neu.Name);
        Assert.Equal(0, PaareInEinerEbene(neu));
        // Gegenprobe: das alte Modell hat solche Paare (doppeltes Netz und Unterseiten in der Ebene der Oberseite)
        Assert.True(PaareInEinerEbene(alt) > 100, name + " alt: " + PaareInEinerEbene(alt));
    }

    [Theory]
    [MemberData(nameof(Tannen))]
    public void Repariert_HalbSoVieleDreiecke_GleicherKastenUndGleicheFarben(string name)
    {
        var alt = Grafik.Modell(name)!;
        var neu = Grafik.Modell(Tannenmodelle.Zeichnen(name))!;
        Assert.Equal(alt.Dreiecke / 2, neu.Dreiecke);
        Assert.Equal(alt.Min, neu.Min);
        Assert.Equal(alt.Max, neu.Max);
        var farbenAlt = Enumerable.Range(0, alt.Dreiecke).Select(alt.Farbe).ToHashSet();
        var farbenNeu = Enumerable.Range(0, neu.Dreiecke).Select(neu.Farbe).ToHashSet();
        Assert.True(farbenAlt.SetEquals(farbenNeu));
        // keine Ecke wandert weiter als der Abstand der Unterseite (0,02)
        for (var d = 0; d < neu.Dreiecke; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var p = Ecke(neu, d, k);
                var naechste = Enumerable.Range(0, alt.Dreiecke).SelectMany(a => new[] { Ecke(alt, a, 0), Ecke(alt, a, 1), Ecke(alt, a, 2) }).Min(q => Vector3.Distance(p, q));
                Assert.True(naechste <= 0.0201f, name + ": Ecke " + d + "/" + k + " " + naechste);
            }
        }
    }

    [Fact]
    public void Szene_ZeichnetDieReparierteTanne_InJederJahreszeit()
    {
        // die heutigen Tannen (seit A 1.51.0 zeichnet das Spiel eigene, Tannenersatz; die Reparatur gilt fuer die Gegenprobe)
        Tannenersatz.AusFuerTests = true;
        try
        {
            ZeichnetDieReparierteTanne();
        }
        finally
        {
            Tannenersatz.AusFuerTests = false;
        }
    }

    private static void ZeichnetDieReparierteTanne()
    {
        foreach (var j in new[] { Jahreszeit.Sommer, Jahreszeit.Herbst })
        {
            var szene = StadtSzene.Bauen(new Stadt(SpielInhaltTests.Inhalt, SpielStadtTests.Daten.Value), null, Grafik, null, FestDekoTests.Daten.Value, j);
            var tannen = szene.Stuecke.Count(s => s.Name.StartsWith("gy-pine", StringComparison.Ordinal));
            Assert.True(tannen > 5);
            var neu = szene.PaketNetzBauen(false, zellen: false).AnzahlEcken / 3;
            int alt;
            Tannenmodelle.AltFuerTests = true;
            try
            {
                alt = szene.PaketNetzBauen(false, zellen: false).AnzahlEcken / 3;
            }
            finally
            {
                Tannenmodelle.AltFuerTests = false;
            }
            // je Tanne die Haelfte weniger: das doppelte Netz (336 Dreiecke) faellt weg; zwei davon haben keine Flaeche und
            // fehlten schon im Netz (Netz.Hinzu laesst sie weg), darum 334 je Tanne und Jahreszeit
            Assert.Equal(tannen * 334, alt - neu);
        }
    }
}
