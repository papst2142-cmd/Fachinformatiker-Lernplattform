using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 4, Nico 2a): beim Loslassen des Sticks geht die Figur nie gegen die Gehrichtung zurueck
/// (Rueckfedern des Daumens ueber den Startpunkt hinaus); echtes Umkehren wirkt weiter sofort (grosser Ausschlag) bzw. nach
/// hoechstens <see cref="StickFilter.HaltenSekunden"/> (kleiner Ausschlag). Gegenprobe ohne Filter (Stand A 1.20.3): die Figur geht zurueck.
/// </summary>
public sealed class SpielStickFilterTests
{
    private const double Dt = 1.0 / 60;

    /// <summary>
    /// Ablauf wie am Tab A8: 1 s voll vor, der Daumen gleitet in 4 Bildern zur Mitte, federt 2 Bilder lang mit 30 % bzw. 15 %
    /// in die Gegenrichtung, dann hebt er ab. Rueckgabe: kleinste Aenderung der Lage in Gehrichtung je Bild (negativ = zurueck).
    /// </summary>
    private static double KleinsterSchritt(int federBilder = 2, double feder = 0.3)
    {
        var filter = new StickFilter();
        var lage = 0.0;
        var kleinster = double.MaxValue;
        var eingaben = new List<(double Vor, double Seit)>();
        eingaben.AddRange(Enumerable.Repeat((1.0, 0.0), 60));
        eingaben.AddRange([(0.75, 0.0), (0.5, 0.02), (0.25, 0.0), (0.0, 0.0)]);
        for (var i = 0; i < federBilder; i++)
        {
            eingaben.Add((-feder / (i + 1), 0.01));
        }
        foreach (var e in eingaben)
        {
            var (vor, _) = filter.Filtern(e, Dt);
            var schritt = vor * StadtSpiel.Tempo * Dt;
            lage += schritt;
            kleinster = Math.Min(kleinster, schritt);
        }
        filter.Loslassen();
        return kleinster;
    }

    [Fact]
    public void Rueckfedern_FigurGehtNieZurueck()
    {
        Assert.True(KleinsterSchritt() >= 0, "Figur ging zurück");
        Assert.True(KleinsterSchritt(federBilder: 4, feder: 0.45) >= 0, "Figur ging zurück (4 Bilder, 45 %)");
    }

    [Fact]
    public void Gegenprobe_OhneFilter_FigurGehtZurueck()
    {
        try
        {
            StickFilter.AltFuerTests = true;
            // -0,3 * 3,5 / 60 = -17,5 mm in einem Bild (am Tab A8 gemessen: -2,2 bis -11,6 mm)
            Assert.True(KleinsterSchritt() < -0.005, "ohne Filter ging die Figur nicht zurück");
        }
        finally
        {
            StickFilter.AltFuerTests = false;
        }
    }

    /// <summary>Grosser Ausschlag in die Gegenrichtung: wirkt im selben Bild.</summary>
    [Fact]
    public void EchtesUmkehren_GrosserAusschlag_Sofort()
    {
        var filter = new StickFilter();
        for (var i = 0; i < 30; i++)
        {
            filter.Filtern((1, 0), Dt);
        }
        Assert.Equal((-0.8, 0.0), filter.Filtern((-0.8, 0), Dt));
        Assert.Equal((-0.5, 0.0), filter.Filtern((-0.5, 0), Dt));
    }

    /// <summary>Kleiner Ausschlag in die Gegenrichtung, gehalten: wirkt nach hoechstens 0,12 s und bleibt dann.</summary>
    [Fact]
    public void EchtesUmkehren_KleinerAusschlag_NachHoechstensHaltezeit()
    {
        var filter = new StickFilter();
        for (var i = 0; i < 30; i++)
        {
            filter.Filtern((1, 0), Dt);
        }
        var zeit = 0.0;
        var wirkt = double.NaN;
        for (var i = 0; i < 30 && double.IsNaN(wirkt); i++)
        {
            zeit += Dt;
            if (filter.Filtern((-0.3, 0), Dt).Vor < 0)
            {
                wirkt = zeit;
            }
        }
        Assert.True(wirkt <= StickFilter.HaltenSekunden + Dt + 1e-9, $"wirkt erst nach {wirkt} s");
        Assert.Equal((-0.3, 0.0), filter.Filtern((-0.3, 0), Dt));
        Assert.True(filter.Gefiltert > 0);
    }

    /// <summary>Seitwaerts (90 Grad) und Bogen nach vorn werden nie gefiltert; nach dem Loslassen gilt jede Richtung sofort.</summary>
    [Fact]
    public void SeitwaertsUndNeuerDaumen_NieGefiltert()
    {
        var filter = new StickFilter();
        filter.Filtern((1, 0), Dt);
        Assert.Equal((0.0, 0.3), filter.Filtern((0, 0.3), Dt));
        Assert.Equal((0.2, 0.3), filter.Filtern((0.2, 0.3), Dt));
        filter.Loslassen();
        Assert.Equal((-0.2, 0.0), filter.Filtern((-0.2, 0), Dt));
        Assert.Equal(0, filter.Gefiltert);
    }
}
