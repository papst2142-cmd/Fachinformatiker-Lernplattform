using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// P3 Welle 3a (Weisung P12-790 C Frage 2 = a, B): im Godot-Spiel folgt das Licht der Spieluhr wie in der App
/// (<c>StadtFlaeche.AktuellesLicht</c>); alles Bewegte nimmt "nur jedes zweite Auto" und die Fernform aus einer Stufe.
/// </summary>
public sealed class GodotP3LichtUhrTests
{
    /// <summary>Hin und her gehen (ohne Ereignis des Spiels), bis die Uhr <paramref name="bis"/> erreicht; Rueckgabe die Uhr.</summary>
    private static long GehenBis(StadtSpiel spiel, Spielablauf ablauf, long bis)
    {
        var ziel = spiel.Szene.Orte.First(o => o.Id != Stadt.Bahnhof).Id;
        for (var i = 0; i < 600 && spiel.Jetzt.Uhr < bis; i++)
        {
            Assert.True(spiel.Stadt.Gehen(ablauf, spiel.Jetzt.Ort == ziel ? Stadt.Bahnhof : ziel).Ok);
        }
        Assert.True(spiel.Jetzt.Uhr >= bis, $"Uhr {spiel.Jetzt.Uhr} statt {bis}");
        return spiel.Jetzt.Uhr;
    }

    [Fact]
    public void Licht_NachDerSpieluhr_TagUndNacht_WieDieApp()
    {
        var (spiel, ablauf, _) = SpielZugszeneTests.AmBahnhof();
        var j = spiel.Szene.Jahreszeit;
        var licht = new LichtUhr(spiel);
        // Start: sofort das Licht zur Uhr (kein Ueberblenden)
        var start = spiel.Jetzt.Uhr;
        Assert.True(start < Tageslicht.DaemmerungAb(j), $"Start {start} schon in der Daemmerung");
        Assert.Equal(Tageslicht.Fuer(start, j), licht.Takt(0));
        Assert.Equal(Tageslicht.Tag.Hell, licht.Takt(0).Hell);

        // Gegenprobe wie die App: die Uhr wird nur nach einer Aenderung des Spiels gelesen
        var nacht = GehenBis(spiel, ablauf, Tageslicht.NachtAb);
        Assert.Equal(Tageslicht.Fuer(start, j), licht.Takt(1));

        // Aenderung des Spiels: Ziel = Nacht, Ueberblenden ueber Tageslicht.Ueberblenden
        spiel.Auffrischen();
        var anfang = licht.Takt(10);
        Assert.Equal(Tageslicht.Fuer(nacht, j), licht.Ziel);
        Assert.Equal(1f, licht.Ziel.Nacht);
        Assert.Equal(Tageslicht.Fuer(start, j), anfang);
        var halb = licht.Takt(10 + (Tageslicht.Ueberblenden.TotalSeconds / 2));
        Assert.True(halb.Nacht is > 0.4f and < 0.6f, $"halb {halb.Nacht}");
        Assert.Equal(licht.Ziel, licht.Takt(10 + Tageslicht.Ueberblenden.TotalSeconds));

        // je Bild keine neuen Objekte
        var vorher = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 6000; i++)
        {
            licht.Takt(20 + (i / 60.0));
        }
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - vorher < 512);

        // abgemeldet: eine Aenderung des Spiels wirkt nicht mehr
        licht.Loesen();
        var gemerkt = licht.Ziel;
        var tag2 = spiel.Jetzt.Tag;
        while (spiel.Jetzt.Tag == tag2)
        {
            Assert.True(spiel.Stadt.Gehen(ablauf, spiel.Jetzt.Ort == Stadt.Bahnhof ? spiel.Szene.Orte.First(o => o.Id != Stadt.Bahnhof).Id : Stadt.Bahnhof).Ok);
        }
        spiel.Auffrischen();
        Assert.Equal(gemerkt, licht.Takt(100));

        // eine neue Uhr fuer das Spiel liest wieder sofort: neuer Tag am Morgen ist nicht Nacht
        var neu = new LichtUhr(spiel);
        Assert.Equal(Tageslicht.Fuer(spiel.Jetzt.Uhr, j), neu.Takt(0));
        Assert.True(neu.Takt(0).Nacht < 1f);
        neu.Loesen();
    }

    [Fact]
    public void Schreiben_ReiheWieDieLichttabelle()
    {
        var l = Tageslicht.Fuer(Tageslicht.DaemmerungAb(Jahreszeit.Winter) + 30, Jahreszeit.Winter);
        var reihe = new float[8];
        LichtUhr.Schreiben(l, reihe);
        Assert.Equal([l.Hell, l.Ton.X, l.Ton.Y, l.Ton.Z, l.Nacht, l.Himmel.X, l.Himmel.Y, l.Himmel.Z], reihe);
    }

    [Fact]
    public void Stufe_EineRegelFuerAutosBusseUndWartende()
    {
        // Uebergabe der App geht vor; ohne Uebergabe die Voreinstellung des Godot-Teils (3 = eigene = Mittel)
        Assert.Same(Grafikstufen.Niedrig, BewegtTakt.StufeWerte("niedrig", 2));
        Assert.Same(Grafikstufen.Hoch, BewegtTakt.StufeWerte("hoch", 0));
        Assert.Same(Grafikstufen.Mittel, BewegtTakt.StufeWerte("mittel", 0));
        Assert.Same(Grafikstufen.Niedrig, BewegtTakt.StufeWerte(null, 0));
        Assert.Same(Grafikstufen.Mittel, BewegtTakt.StufeWerte(null, 3));
        // Gegenprobe zum Fund P3-L: Stufe "eigene" im Godot-Teil (3) mit Uebergabe "niedrig" ist weiter halb (frueher _g.Stufe == 0)
        Assert.True(BewegtTakt.StufeWerte("niedrig", 3).AutosHalb);
        foreach (var s in (string?[])[null, "niedrig", "mittel", "hoch"])
        {
            for (var g = 0; g < 4; g++)
            {
                var w = BewegtTakt.StufeWerte(s, g);
                Assert.Same(w, s is null ? BusAnsicht.Werte(g) : VerkehrAnsicht.Werte(s));
            }
        }
    }
}
