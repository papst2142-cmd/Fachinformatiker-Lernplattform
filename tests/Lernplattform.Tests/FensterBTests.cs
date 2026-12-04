using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 Fenster b (Nico 03.12.2026 19:24 MEZ, Weisung P12-609 Punkt 2): an Bank und Amt keine gelben Lichtflaechen mehr,
/// sondern Fenster mit Rahmen; nachts leuchten je Haus genau 2 Fenster an beliebiger Seite, Unterkante ab 0,28, fest nach ihrer
/// Lage (bei jedem Bau gleich). Keine Dreiecke dazu. Gegenprobe: mit der Darstellung bis A 1.50.0 gibt es die gelben Flaechen.
/// </summary>
public sealed class FensterBTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene()
    {
        var f = AktiveFassung.Laden(Lesen);
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value);
    }

    private static readonly Vector3 Gelb = Netz.Farbe("#FCE7A6");

    /// <summary>Gezeichnete Ecken (in einem Dreieck) eines Netzes.</summary>
    private static IEnumerable<int> Gezeichnet(Netz netz) => netz.Indizes.Select(i => (int)i).Distinct();

    /// <summary>Gezeichnete Ecken in der gelben Lichtfarbe (auch mit Leuchtmarke) eines Netzes.</summary>
    private static int GelbeEcken(Netz netz)
    {
        var n = 0;
        foreach (var e in Gezeichnet(netz))
        {
            var f = Texturen.Lesen(netz.FarbeAn(e)).Farbe;
            f = f.X >= 3.5f ? f - new Vector3(Nachtlicht.Marke) : f;
            n += Vector3.Distance(f, Gelb) < 0.03f ? 1 : 0;
        }
        return n;
    }

    [Fact]
    public void BankUndAmt_FensterbildStattGelb_ZweiLeuchten_Fest()
    {
        var sz = Szene();
        foreach (var id in Netz.FensterHaeuser)
        {
            var haus = sz.Haeuser.Single(h => h.Id == id);
            var netz = sz.HausNetz(haus);
            var noch = sz.HausNetz(haus);
            Assert.True(netz.FensterScheiben >= 4, id + ": zu wenige Scheiben " + netz.FensterScheiben);
            Assert.Equal(Netz.LeuchtJeHaus, netz.LeuchtFenster.Count);
            Assert.All(netz.LeuchtFenster, p => Assert.True(p.Y >= Netz.UnterkanteAb, id + ": Tuerscheibe leuchtet"));
            // fest: derselbe Bau waehlt dieselben Fenster
            Assert.Equal(netz.LeuchtFenster, noch.LeuchtFenster);
            // keine gelbe Flaeche mehr, keine Dreiecke dazu
            Assert.Equal(0, GelbeEcken(netz));
            StadtSzene.FensterAltFuerTests = true;
            try
            {
                var alt = sz.HausNetz(haus);
                Assert.Equal(alt.Indizes.Count, netz.Indizes.Count);
                // nachts leuchtet nur noch das Glas der 2 Fenster (Ecken mit Leuchtmarke und Fenstermarke)
                var leuchtend = Gezeichnet(netz).Count(e => netz.FarbeAn(e).X >= 3.5f && Texturen.Lesen(netz.FarbeAn(e)).Schicht == Texturen.Fenster);
                var leuchtendAlt = Gezeichnet(alt).Count(e => alt.FarbeAn(e).X >= 3.5f);
                // (Bank: vorher viele gelbe Lichtflaechen, jetzt weniger; Amt: vorher nichts im Netz, jetzt die 2 Fenster)
                Assert.True(leuchtend > 0 && (leuchtendAlt == 0 || leuchtend < leuchtendAlt), $"{id}: leuchtend {leuchtend}, vorher {leuchtendAlt}");
            }
            finally
            {
                StadtSzene.FensterAltFuerTests = false;
            }
        }
    }

    /// <summary>Gegenprobe: bis A 1.50.0 haben Bank oder Amt gelbe Lichtflaechen; andere Haeuser bleiben ohne Fensterbild.</summary>
    [Fact]
    public void Gegenprobe_Alt_GelbeFlaechen_AndereHaeuserOhneFensterbild()
    {
        var sz = Szene();
        StadtSzene.FensterAltFuerTests = true;
        try
        {
            Assert.Contains(Netz.FensterHaeuser, id => GelbeEcken(sz.HausNetz(sz.Haeuser.Single(h => h.Id == id))) > 0);
        }
        finally
        {
            StadtSzene.FensterAltFuerTests = false;
        }
        foreach (var haus in sz.Haeuser.Where(h => !Netz.FensterHaeuser.Contains(h.Id.Split('#')[0])))
        {
            var netz = sz.HausNetz(haus);
            Assert.DoesNotContain(Enumerable.Range(0, netz.AnzahlEcken), e => Texturen.Lesen(netz.FarbeAn(e)).Schicht == Texturen.Fenster);
        }
    }
}
