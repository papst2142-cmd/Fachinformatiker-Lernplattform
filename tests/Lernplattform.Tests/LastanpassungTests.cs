using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>Welle Engine Grafik G1 (A 1.43.0, Weisung P12-561, Nico 3a): Anpassung an Waerme und Last, mit Gegenproben.</summary>
public sealed class LastanpassungTests
{
    private const double Takt = 1000.0 / 60;

    /// <summary>Bilder im Takt 60 Hz melden; Rueckgabe: Zeit danach.</summary>
    private static double Bilder(Lastanpassung a, double ab, int anzahl, double abstandMs)
    {
        var t = ab;
        for (var i = 0; i < anzahl; i++)
        {
            t += abstandMs / 1000;
            a.Bild(t, abstandMs, Takt);
        }
        return t;
    }

    [Fact]
    public void Last_ZehnZuSpaet_Dann75_UndNeunNicht()
    {
        var a = new Lastanpassung();
        var t = Bilder(a, 0, Lastanpassung.LastBilder - 1, Takt * 2);
        Assert.False(a.Last);
        // Gegenprobe: ein puenktliches Bild setzt die Zaehlung zurueck
        t = Bilder(a, t, 1, Takt);
        t = Bilder(a, t, Lastanpassung.LastBilder - 1, Takt * 2);
        Assert.False(a.Last);
        Bilder(a, t, 1, Takt * 2);
        Assert.True(a.Last);
        Assert.Equal(75, a.Anwenden(Grafikstufen.Mittel).Aufloesung);
        Assert.Equal(75, a.Anwenden(Grafikstufen.Hoch).Aufloesung);
        // die Bildbremse bleibt bei Last, wie sie ist
        Assert.Equal(Grafikstufen.Mittel.BilderHoechstens, a.Anwenden(Grafikstufen.Mittel).BilderHoechstens);
    }

    [Fact]
    public void Last_GrenzeEinhalbTakte()
    {
        var a = new Lastanpassung();
        var t = Bilder(a, 0, 50, Takt * Lastanpassung.ZuSpaetAb);
        Assert.False(a.Last);
        Bilder(a, t, Lastanpassung.LastBilder, (Takt * Lastanpassung.ZuSpaetAb) + 0.01);
        Assert.True(a.Last);
    }

    [Fact]
    public void Last_ZurueckErstNachRuhe_UndNieVorZweiSekunden()
    {
        var a = new Lastanpassung();
        var t = Bilder(a, 0, Lastanpassung.LastBilder, Takt * 2);
        Assert.True(a.Last);
        // knapp unter der Ruhezeit puenktlich: bleibt 75 %
        var bis = t + Lastanpassung.RuheSekunden - 0.05;
        while (t < bis)
        {
            t = Bilder(a, t, 1, Takt);
        }
        Assert.True(a.Last);
        t = Bilder(a, t, 6, Takt);
        Assert.False(a.Last);
        Assert.Equal(100, a.Anwenden(Grafikstufen.Mittel).Aufloesung);
    }

    [Fact]
    public void Last_Rueckfall_VerdoppeltRuhe_BisHoechstens()
    {
        var a = new Lastanpassung();
        var t = 0.0;
        var ruhe = new List<double>();
        for (var runde = 0; runde < 6; runde++)
        {
            // nach dem Wechsel zurueck frueestens nach 2 s wieder 75 % (kein Flackern)
            var beginn = t;
            for (var i = 0; i < 400 && !a.Last; i++)
            {
                t = Bilder(a, t, 1, Takt * 2);
            }
            Assert.True(a.Last);
            Assert.True(runde == 0 || t - beginn >= Lastanpassung.MindestSekunden - 0.001, "zu frueh: " + (t - beginn));
            ruhe.Add(a.Ruhe);
            while (a.Last)
            {
                t = Bilder(a, t, 1, Takt);
            }
        }
        Assert.Equal([5, 10, 20, 40, 60, 60], ruhe);
        // Gegenprobe: kommt die Last erst nach der Rueckfall-Zeit wieder, bleibt die Ruhezeit
        t = Bilder(a, t, (int)((Lastanpassung.RueckfallSekunden + 1) * 60), Takt);
        Bilder(a, t, Lastanpassung.LastBilder, Takt * 2);
        Assert.Equal(60, a.Ruhe);
    }

    [Fact]
    public void Waerme_Maessig75_Schwer30_ZurueckNach60s()
    {
        var a = new Lastanpassung();
        a.Waerme(0, 1);
        Assert.Equal(Grafikstufen.Hoch, a.Anwenden(Grafikstufen.Hoch));
        a.Waerme(1, Lastanpassung.WaermeAufloesung);
        var w = a.Anwenden(Grafikstufen.Hoch);
        Assert.Equal(75, w.Aufloesung);
        Assert.Equal(0, w.BilderHoechstens);
        a.Waerme(2, Lastanpassung.WaermeBilder);
        w = a.Anwenden(Grafikstufen.Hoch);
        Assert.Equal((75, 30), (w.Aufloesung, w.BilderHoechstens));
        // Formen, Gruen und Autos bleiben wie die Stufe
        Assert.Equal((Grafikstufen.Hoch.FernAb, Grafikstufen.Hoch.GruenBis, Grafikstufen.Hoch.AutosHalb), (w.FernAb, w.GruenBis, w.AutosHalb));
        a.Waerme(2 + Lastanpassung.WaermeRuheSekunden - 0.1, 0);
        Assert.True(a.Heiss);
        a.Waerme(2 + Lastanpassung.WaermeRuheSekunden, 0);
        Assert.False(a.Heiss || a.Warm);
        Assert.Equal(Grafikstufen.Hoch, a.Anwenden(Grafikstufen.Hoch));
        Assert.Equal(3, a.Wechsel.Count);
    }

    [Fact]
    public void Niedrig_UndEngereBremse_WerdenNieGelockert()
    {
        var a = new Lastanpassung();
        a.Waerme(0, 6);
        Bilder(a, 0, Lastanpassung.LastBilder, Takt * 3);
        Assert.Equal(Grafikstufen.Niedrig, a.Anwenden(Grafikstufen.Niedrig));
        var eigene = Grafikstufen.Mittel with { BilderHoechstens = 30 };
        Assert.Equal(30, a.Anwenden(eigene).BilderHoechstens);
        var sechzig = Grafikstufen.Mittel with { BilderHoechstens = 60 };
        Assert.Equal(30, a.Anwenden(sechzig).BilderHoechstens);
    }

    [Fact]
    public void Takttreue_ZaehltZuSpaeteBilder()
    {
        var a = new Lastanpassung();
        var t = Bilder(a, 0, 7, Takt);
        Bilder(a, t, 3, Takt * 2);
        Assert.Equal((10L, 3L), a.Takttreue);
        Assert.Contains("Takt-Treue 7 von 10 Bildern im Takt", a.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void Aus_ImmerDieStufe()
    {
        var a = new Lastanpassung { An = false };
        a.Waerme(0, 6);
        Bilder(a, 0, 100, Takt * 3);
        Assert.Equal(Grafikstufen.Mittel, a.Anwenden(Grafikstufen.Mittel));
        Assert.Empty(a.Wechsel);
        Assert.Contains("aus", a.Text(), StringComparison.Ordinal);
        // Gegenprobe: an mit denselben Meldungen
        var b = new Lastanpassung();
        b.Waerme(0, 6);
        Assert.NotEqual(Grafikstufen.Mittel, b.Anwenden(Grafikstufen.Mittel));
    }
}
