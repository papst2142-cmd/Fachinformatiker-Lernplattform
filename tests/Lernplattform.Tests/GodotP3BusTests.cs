using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 3 Welle 3a T2 (Teil P3-B): Busse und Mitfahrt im Godot-Teil wie im alten Spiel. Gleichlauf: die gezeichneten Lagen der Busse
/// nach N festen Schritten sind bitgleich die Lagen, die die App aus der Engine zeichnet (gleiche Regel, Ort aus <c>Lage</c>, Blick aus
/// <c>Blick</c>); Zeitraffer "Mit dem Bus": der erste Bus steht an der Figur, die Figur ist weg; sichtbare Mitfahrt: Einsteigen,
/// der Bus faehrt die Figur (Kamera folgt der Figur = dem Bus), Aussteigen an der naechsten Haltestelle; Festabend: kein Bus;
/// je Bild keine neuen Objekte. Mit Gegenproben (Fehlerart: Richtung statt Blick, Figur nicht im Bus).
/// </summary>
public sealed class GodotP3BusTests
{
    private const double Dt = 1.0 / 60;

    private static GrafikModell BusModell => SpielGrafikTests.Bibliothek.Value.Modell(Buslinie.Modell)!;

    /// <summary>Lage eines Busses, wie die App sie zeichnet (StadtFlaeche.AutoLagenRechnen), unabhaengig von BusAnsicht gerechnet.</summary>
    private static Matrix4x4 WieDieApp(Verkehr.Auto a, GrafikModell m, bool blick = true)
    {
        var (ort, richtung) = (a.Lage(a.Weg).Ort, blick ? a.Blick(a.Weg) : a.Lage(a.Weg).Richtung);
        var anker = new Vector3((m.Min.X + m.Max.X) / 2, m.Min.Y, (m.Min.Z + m.Max.Z) / 2);
        return StadtSzene.Lage(m, anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), richtung);
    }

    /// <summary>Ein Bild wie im Godot-Teil: erst das Gehen des Kerns (SpielAnbindung), dann der feste Takt (Haupt.Bewegt), dann die Lagen.</summary>
    private static void Bild(StadtSpiel spiel, BewegtTakt takt, BusAnsicht ansicht, double dt = Dt)
    {
        spiel.Fortschreiten(dt);
        takt.Weiter(dt, spiel.FigurX, spiel.FigurZ, !spiel.ImInnenraum);
        ansicht.Rechnen(takt.Verkehr, spiel);
    }

    private static bool Bis(StadtSpiel spiel, BewegtTakt takt, BusAnsicht ansicht, Func<bool> bis, double sekunden)
    {
        for (var t = 0.0; t < sekunden; t += Dt)
        {
            if (bis())
            {
                return true;
            }
            Bild(spiel, takt, ansicht);
        }
        return bis();
    }

    [Fact]
    public void Gleichlauf_LagenDerBusse_WieDieAppAusDerEngine()
    {
        var spiel = SpielMitfahrtTests.Stadt1();
        var takt = new BewegtTakt(spiel.Szene, spiel);
        var ansicht = new BusAnsicht(BusModell);
        var busse = takt.Verkehr.Autos.Where(BusAnsicht.IstBus).ToList();
        Assert.NotEmpty(busse);
        Assert.True(busse.Count <= BusAnsicht.Hoechstens);
        var zufall = new Random(11);
        var gegenprobe = 0;
        // zwei Minuten mit wechselnder Bildrate: Busse fahren, halten an Haltestellen, fahren durch Kurven
        for (var zeit = 0.0; zeit < 120;)
        {
            var dt = 0.004 + (zufall.NextDouble() * 0.05);
            Bild(spiel, takt, ansicht, dt);
            zeit += dt;
            Assert.Equal(busse.Count, ansicht.Anzahl);
            for (var i = 0; i < busse.Count; i++)
            {
                Assert.Equal(WieDieApp(busse[i], BusModell), ansicht.Lagen[i]);
                // Gegenprobe Fehlerart: Richtung der Strecke statt Blick (Achse Heck-Front) gaebe in Kurven andere Lagen
                gegenprobe += WieDieApp(busse[i], BusModell, blick: false) != ansicht.Lagen[i] ? 1 : 0;
            }
            Assert.False(ansicht.FaehrtFigur);
        }
        Assert.True(gegenprobe > 0, "Gegenprobe: die Regel Richtung statt Blick muesste sich in Kurven unterscheiden");
        // Festabend (Verkehr des Festsatzes, wie die App ihn tauscht): kein Bus, Figur nicht im Bus
        Assert.Equal(0, ansicht.Rechnen(FestVerkehr.VerkehrFuer(spiel.Szene, FestVerkehr.Satz.Weihnachten), spiel));
        Assert.False(ansicht.FaehrtFigur);
    }

    [Fact]
    public void MitDemBus_Zeitraffer_ErsterBusAnDerFigur_FigurWeg_DanachWiederImUmlauf()
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var takt = new BewegtTakt(spiel.Szene, spiel);
        var ansicht = new BusAnsicht(BusModell);
        Assert.Equal(StadtGrund.Ok, spiel.MitBusZu("amt"));
        Assert.True(Bis(spiel, takt, ansicht, () => spiel.ImBus, 600), "kommt nicht in den Bus");
        var imZeitraffer = 0;
        while (spiel.ImBus)
        {
            Bild(spiel, takt, ansicht);
            if (!spiel.ImBus)
            {
                break;
            }
            imZeitraffer++;
            var erster = takt.Verkehr.Autos.Where(BusAnsicht.IstBus).ToList().FindIndex(a => a.Nummer == Buslinie.ErsteNummer);
            var lage = ansicht.Lagen[erster];
            // Mitte unten des Busses steht auf der Figur, Blick in ihre Richtung
            Assert.Equal(spiel.FigurX, lage.M41, 3);
            Assert.Equal(spiel.FigurZ, lage.M43, 3);
            Assert.True(ansicht.FaehrtFigur);
            // Gegenprobe: der Bus im Umlauf stuende woanders (sonst prueft der Test nichts)
            Assert.NotEqual(WieDieApp(takt.Verkehr.Autos.First(a => a.Nummer == Buslinie.ErsteNummer), BusModell), lage);
            Assert.True(imZeitraffer < 60 * 60, "Zeitraffer endet nicht");
        }
        Assert.True(imZeitraffer > 0);
        // ausgestiegen: Figur wieder da, der erste Bus wieder auf seinem Umlauf
        Bild(spiel, takt, ansicht);
        Assert.False(ansicht.FaehrtFigur);
        var busse = takt.Verkehr.Autos.Where(BusAnsicht.IstBus).ToList();
        for (var i = 0; i < busse.Count; i++)
        {
            Assert.Equal(WieDieApp(busse[i], BusModell), ansicht.Lagen[i]);
        }
    }

    /// <summary>
    /// Sichtbare Mitfahrt wie in der App (Welle A 0.73.0): zur Haltestelle, warten, "Einsteigen", der Bus faehrt die Figur (sie ist
    /// weg, ihr Ort = Ort des Busses, darum folgt die Kamera dem Bus), "Aussteigen", an der naechsten Haltestelle neben ihr stehen.
    /// </summary>
    [Fact]
    public void Mitfahrt_Einsteigen_BusFaehrtFigur_Aussteigen()
    {
        var spiel = SpielMitfahrtTests.Stadt1();
        var takt = new BewegtTakt(spiel.Szene, spiel);
        var ansicht = new BusAnsicht(BusModell);
        var linie = spiel.Linie!;
        var h = spiel.Szene.Haltestellen.First(x => linie.Halte.Any(l => l.Haltestelle == x.Nr));
        var runde = SpielMitfahrtTests.Runde(takt.Verkehr);
        var haeuschen = h.Haeuschen;
        Assert.True(spiel.GeheZu(haeuschen.X, haeuschen.Y) || spiel.HaltestelleBei(spiel.FigurX, spiel.FigurZ) == h.Nr);
        Assert.True(Bis(spiel, takt, ansicht, () => !spiel.Geht, 120), "kommt nicht an der Haltestelle an");
        Assert.True(Bis(spiel, takt, ansicht, () => spiel.BusZumEinsteigen is not null, runde), "kein Bus zum Einsteigen");
        var nummer = spiel.BusZumEinsteigen!.Value;
        Assert.True(spiel.Einsteigen());
        Assert.True(Bis(spiel, takt, ansicht, () => spiel.SitztImBus, 30), "sitzt nicht im Bus");
        var busse = takt.Verkehr.Autos.Where(BusAnsicht.IstBus).ToList();
        var index = busse.FindIndex(a => a.Nummer == nummer);
        for (var i = 0; i < 300; i++)
        {
            Bild(spiel, takt, ansicht);
            Assert.True(ansicht.FaehrtFigur);
            // die Figur (und damit die Kamera) ist dort, wo der Bus gezeichnet wird
            Assert.Equal(spiel.FigurX, ansicht.Lagen[index].M41, 3);
            Assert.Equal(spiel.FigurZ, ansicht.Lagen[index].M43, 3);
        }
        Assert.True(spiel.Aussteigen());
        Assert.True(Bis(spiel, takt, ansicht, () => !spiel.MitfahrtAktiv, runde), "steigt nicht aus");
        Assert.False(ansicht.FaehrtFigur);
        Assert.NotNull(spiel.LetzteMitfahrt);
        Assert.NotNull(spiel.HaltestelleBei(spiel.FigurX, spiel.FigurZ));
    }

    [Fact]
    public void JeBild_KeineNeuenObjekte()
    {
        var spiel = SpielMitfahrtTests.Stadt1();
        var takt = new BewegtTakt(spiel.Szene, spiel);
        var ansicht = new BusAnsicht(BusModell);
        for (var i = 0; i < 600; i++)
        {
            takt.Weiter(Dt, 30f, 30f, true);
            ansicht.Rechnen(takt.Verkehr, spiel);
        }
        var vor = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 6000; i++)
        {
            ansicht.Rechnen(takt.Verkehr, spiel);
        }
        var neu = GC.GetAllocatedBytesForCurrentThread() - vor;
        Assert.True(neu < 512, $"{neu} Byte in 6000 Bildern");
    }

    [Fact]
    public void Stufen_Fernform_WieDieApp_BusseImmer()
    {
        Assert.Same(Grafikstufen.Niedrig, BusAnsicht.Werte(0));
        Assert.Same(Grafikstufen.Mittel, BusAnsicht.Werte(1));
        Assert.Same(Grafikstufen.Hoch, BusAnsicht.Werte(2));
        Assert.Same(Grafikstufen.Mittel, BusAnsicht.Werte(3));
        Assert.True(BusAnsicht.Werte(0).Fern(Grafikstufen.FernAbNiedrig + 0.1f));
        Assert.False(BusAnsicht.Werte(1).Fern(Grafikstufen.FernAbNiedrig + 0.1f));
        Assert.False(BusAnsicht.Werte(2).Fern(Kamera.AbstandMax));
        // "nur jedes zweite Auto" laesst Busse stehen (wie FestVerkehr.Gezeigt)
        var spiel = SpielMitfahrtTests.Stadt1();
        var v = Verkehr.Fuer(spiel.Szene);
        Assert.Equal(v.Autos.Count(BusAnsicht.IstBus), FestVerkehr.Gezeigt(v, true).Count(BusAnsicht.IstBus));
    }
}
