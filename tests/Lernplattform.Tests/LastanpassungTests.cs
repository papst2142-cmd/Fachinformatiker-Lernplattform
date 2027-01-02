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

    /// <summary>
    /// Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 2): Ablauf des Tab A9+ (90 Hz) beim Betreten: viele lange Bilder beim
    /// Vorladen und Hochladen (bis 1028 ms). Als Ladebilder gemeldet schalten sie nicht um; Gegenprobe: dieselben Bilder ohne
    /// Merker schalten wie in A 1.46.0 (5,6 s) auf 75 %. Danach echte Dauerlast wie am Mac ab 35 s schaltet weiter um.
    /// </summary>
    [Fact]
    public void Laden_ZaehltNichtAlsLast_DauerlastDanachSchon()
    {
        const double takt90 = 1000.0 / 90;
        double[] beimLaden = [30, 45, 548, 60, 1028, 97, 109, 176, 70, 40, 34, 33, 36, 45, 50, 28, 29, 31];
        foreach (var gemeldet in new[] { true, false })
        {
            var a = new Lastanpassung();
            var t = 4.0;
            foreach (var ms in beimLaden)
            {
                t += ms / 1000;
                a.Bild(t, ms, takt90, gemeldet);
            }
            Assert.Equal(!gemeldet, a.Last);
            Assert.Equal(gemeldet ? beimLaden.Length : 0, a.LadenAusgenommen);
            Assert.Equal(gemeldet ? 0 : beimLaden.Length, a.Takttreue.Bilder);
        }
        // Mac (60 Hz): nach dem Laden lange puenktlich, ab 35 s Dauerlast (je Bild 2 Takte): schaltet weiter um
        var mac = new Lastanpassung();
        var z = 0.0;
        for (var i = 0; i < 30; i++)
        {
            z += 0.1;
            mac.Bild(z, 500, Takt, true);
        }
        z = Bilder(mac, z, 1800, Takt);
        Assert.False(mac.Last);
        Bilder(mac, z, Lastanpassung.LastBilder, Takt * 2);
        Assert.True(mac.Last);
        Assert.Contains("(dazu 30 Bilder mit Laden, zählen nicht)", mac.Text(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Ablauf mit festem Takt: je Bild Abstand aus <paramref name="abstand"/>(i), GPU-Zeit aus <paramref name="gpu"/>(i) (NaN = keine).
    /// Rueckgabe: Zeit danach.
    /// </summary>
    private static double Ablauf(Lastanpassung a, double ab, double sekunden, double taktMs, Func<int, double> abstand, Func<int, double> gpu)
    {
        var t = ab;
        for (var i = 0; t < ab + sekunden; i++)
        {
            var ms = abstand(i);
            t += ms / 1000;
            var soll = a.HalberTakt ? 1000.0 / a.HalbBilder : taktMs;
            a.Bild(t, ms, soll);
            if (!double.IsNaN(gpu(i)))
            {
                a.Gpu(t, gpu(i));
            }
        }
        return t;
    }

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-585, Nico 2a): Tab A9+ (90 Hz) aus dem Bericht: jedes 7. Bild zu spaet (14 %, nie 10 am Stueck),
    /// GPU 95 % 10,5 ms bei 11,1 ms Takt. Die alte Regel schaltete nie; die neue nach dem ersten vollen Fenster auf 75 %.
    /// </summary>
    [Fact]
    public void Fenster_A9Plus_SchaltetAuf75()
    {
        const double takt = 1000.0 / 90;
        var a = new Lastanpassung();
        Ablauf(a, 0, 3, takt, i => i % 7 == 0 ? takt * 2.5 : takt, _ => 9);
        Assert.True(a.Last);
        Assert.False(a.HalberTakt, string.Join("; ", a.Wechsel));
        Assert.Contains("Bildern in 2 s zu spät): Auflösung 75 %", a.Text(), StringComparison.Ordinal);
        // nur die GPU (kein Bild zu spaet): 95 % ueber 90 % des Takts schaltet ebenso
        var g = new Lastanpassung();
        Ablauf(g, 0, 3, takt, _ => takt, i => i % 10 == 0 ? 9.5 : 10.4);
        Assert.True(g.Last);
        Assert.Contains("GPU 95 % 10,4 ms".Replace(',', '.'), g.Text(), StringComparison.Ordinal);
        // Gegenprobe: knapp unter der Grenze (jedes 12. Bild zu spaet, GPU genau 90 %) nicht
        var grenze = new Lastanpassung();
        Ablauf(grenze, 0, 10, takt, i => i % 12 == 0 ? takt * 2.5 : takt, _ => takt * Lastanpassung.GpuAnteil);
        Assert.False(grenze.Last);
    }

    [Fact]
    public void Fenster_Mac_NachFuenfSekundenHalberTakt_ZurueckInStufen()
    {
        // Mac (60 Hz): 35 % der Bilder zu spaet, GPU 95 % 18 ms bei 16,7 ms Takt, auch mit 75 % (GPU-Last bleibt)
        var a = new Lastanpassung();
        var t = Ablauf(a, 0, 2.5, Takt, i => i % 3 == 0 ? Takt * 2 : Takt, _ => 18);
        Assert.True(a.Last);
        Assert.False(a.HalberTakt);
        // bis knapp nach dem Wechsel auf den halben Takt (danach zaehlen Bilder mit 2 Takten nicht mehr als zu spaet)
        for (var n = 0; n < 1000 && !a.HalberTakt; n++)
        {
            t = Ablauf(a, t, 0.01, Takt, i => (n + i) % 3 == 0 ? Takt * 2 : Takt, _ => 18);
        }
        Assert.True(a.HalberTakt, string.Join("; ", a.Wechsel));
        Assert.Equal(30, a.HalbBilder);
        Assert.Equal(30, a.Anwenden(Grafikstufen.Mittel).BilderHoechstens);
        Assert.Equal(75, a.Anwenden(Grafikstufen.Hoch).Aufloesung);
        // mit halbem Takt ruhig (GPU 18 ms bei 33,3 ms): erst nach der Ruhezeit der volle Takt, die Aufloesung erst danach
        t = Ablauf(a, t, Lastanpassung.RuheSekunden - 0.5, 1000.0 / 30, _ => 1000.0 / 30, _ => 18);
        Assert.True(a.HalberTakt, string.Join("; ", a.Wechsel) + " t=" + t);
        // die Bremse laesst wieder den vollen Takt zu (GPU nach dem Wechsel 8 ms)
        t = Ablauf(a, t, 1, Takt, _ => Takt, _ => 8);
        Assert.False(a.HalberTakt);
        Assert.True(a.Last);
        // voller Takt, ruhig (GPU 8 ms): nach der Ruhezeit wieder die Stufe
        t = Ablauf(a, t, Lastanpassung.RuheSekunden + 1, Takt, _ => Takt, _ => 8);
        Assert.False(a.Last, string.Join("; ", a.Wechsel) + " t=" + t);
        Assert.Contains("Last geringer: wieder voller Takt", string.Join("; ", a.Wechsel), StringComparison.Ordinal);
    }

    [Fact]
    public void Fenster_OhneLast_SchaltetNie()
    {
        // S24 (120 Hz, GPU 2 bis 4 ms, Abstand 95 % 9,4 ms) und PC (144 Hz, GPU 0,3 ms) laufen eine Minute: nie ein Wechsel
        var s24 = new Lastanpassung();
        Ablauf(s24, 0, 60, 1000.0 / 120, i => i % 50 == 0 ? 11.5 : 8.3, i => 2 + (i % 3));
        Assert.Empty(s24.Wechsel);
        var pc = new Lastanpassung();
        Ablauf(pc, 0, 60, 1000.0 / 144, i => i % 100 == 0 ? 9.5 : 6.9, _ => 0.3);
        Assert.Empty(pc.Wechsel);
        // Tab 12 Pro ohne Zeitabfrage der GPU: nur der Anteil zu spaeter Bilder zaehlt (4 von 1190 je 10 s): nie
        var tab = new Lastanpassung();
        Ablauf(tab, 0, 60, 1000.0 / 120, i => i % 300 == 0 ? 25 : 8.3, _ => double.NaN);
        Assert.Empty(tab.Wechsel);
        // Ladebilder mit hoher GPU-Zeit zaehlen nicht (Gegenprobe Punkt 2)
        var laden = new Lastanpassung();
        for (var i = 0; i < 300; i++)
        {
            laden.Bild(i / 60.0, 40, Takt, true);
            laden.Gpu(i / 60.0, 30, true);
        }
        Ablauf(laden, 5, 3, Takt, _ => Takt, _ => 5);
        Assert.Empty(laden.Wechsel);
    }

    [Fact]
    public void Laden_UnterbrichtDieReiheNicht()
    {
        // ein Ladebild mitten in der Reihe zu spaeter Bilder ist weder puenktlich noch zu spaet: die Reihe zaehlt weiter
        var a = new Lastanpassung();
        var t = Bilder(a, 0, Lastanpassung.LastBilder - 1, Takt * 2);
        a.Bild(t + 0.01, Takt, Takt, true);
        Bilder(a, t + 0.01, 1, Takt * 2);
        Assert.True(a.Last);
        // Gegenprobe: ein puenktliches Bild ohne Laden setzt sie zurueck
        var b = new Lastanpassung();
        t = Bilder(b, 0, Lastanpassung.LastBilder - 1, Takt * 2);
        b.Bild(t + 0.01, Takt, Takt, false);
        Bilder(b, t + 0.01, 1, Takt * 2);
        Assert.False(b.Last);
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

    /// <summary>
    /// A 1.69.1 (Meldung EE-39a F3, Weisung EE-W62i F3 a): Lenovo-Szenario nachgerechnet. Die Grafikkarte braucht bei 100 % 24 ms je
    /// Bild (waechst mit der Flaeche, also mit dem Quadrat der Aufloesung), der Bildschirm zeigt im 60-Hz-Raster, 168 s lang wie im
    /// Bericht. Weich: hoechstens ein paar Schritte am Anfang, danach steht die Aufloesung, nie halber Takt, nie Bildbremse, nie unter
    /// 60 %. Gegenprobe: dieselbe Last mit der alten Stufen-Regel (Stand bis A 1.69.0) wechselt laufend (Flattern).
    /// </summary>
    [Fact]
    public void Weich_Lenovo_OhneFlattern_GegenprobeAltFlattert()
    {
        var (neu, neuPct, neuBremse, neuSpaetAb20) = Lenovo(weich: true);
        var (alt, _, _, _) = Lenovo(weich: false);
        Assert.True(neu.WechselGesamt <= 8, "weich: " + neu.WechselGesamt + " Wechsel (" + string.Join("; ", neu.Wechsel) + ")");
        Assert.Equal(0, neuBremse);                       // Takt immer voll
        Assert.InRange(neuPct.Min(), Lastanpassung.WeichMindestens, 100);
        // nach 20 s steht die Aufloesung: kein Schritt mehr, kaum noch ein zu spaetes Bild
        Assert.Single(neuPct.Skip(20 * 60).Distinct());
        Assert.True(neuSpaetAb20 < 0.01, "zu spaet ab 20 s: " + neuSpaetAb20);
        // nach dem Einpendeln (ab 20 s): weich kein einziger Wechsel, die alte Regel wechselt weiter hin und her
        Assert.Equal(0, WechselAb20(neu));
        Assert.True(WechselAb20(alt) >= 4, "alte Regel ab 20 s: " + WechselAb20(alt) + " (" + string.Join("; ", alt.Wechsel) + ")");
    }

    private static int WechselAb20(Lastanpassung a) =>
        a.Wechsel.Count(w => double.Parse(w.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture) >= 20);

    private static (Lastanpassung A, List<int> Prozent, int Bremse, double SpaetAb20) Lenovo(bool weich)
    {
        var a = new Lastanpassung { Weich = weich };
        var zufall = new Random(1691);
        var prozent = new List<int>();
        var (t, bremse, spaet, ab20) = (0.0, 0, 0, 0);
        var stufe = Grafikstufen.Mittel with { Aufloesung = 100, BilderHoechstens = 0 };
        while (t < 168)
        {
            var w = a.Anwenden(stufe);
            var p = w.Aufloesung / 100.0;
            var gpu = 24 * p * p * (0.92 + (0.16 * zufall.NextDouble()));
            var soll = w.BilderHoechstens > 0 ? 1000.0 / w.BilderHoechstens : Takt;
            bremse += w.BilderHoechstens > 0 ? 1 : 0;
            var abstand = Math.Ceiling(Math.Max(gpu, soll) / Takt - 1e-9) * Takt;
            t += abstand / 1000;
            a.Bild(t, abstand, soll);
            a.Gpu(t, gpu);
            prozent.Add(w.Aufloesung);
            if (t >= 20)
            {
                ab20++;
                spaet += abstand > soll * Lastanpassung.ZuSpaetAb ? 1 : 0;
            }
        }
        return (a, prozent, bremse, ab20 > 0 ? spaet / (double)ab20 : 0);
    }

    /// <summary>A 1.69.1: weich ohne Zeit der Grafikkarte (Geraete ohne Zeitabfrage): nur der Bildabstand; geht hinunter und bleibt.</summary>
    [Fact]
    public void Weich_OhneGpu_NurBildabstand_UndAusAendertNichts()
    {
        var a = new Lastanpassung { Weich = true };
        var t = Bilder(a, 0, 600, Takt * 2);   // 20 s jedes Bild doppelt so lang
        Assert.True(a.WeichProzent < 100);
        Assert.True(a.Last);
        Assert.Equal(0, a.Anwenden(Grafikstufen.Mittel with { BilderHoechstens = 0 }).BilderHoechstens);
        Assert.Contains("weich", a.Text(), StringComparison.Ordinal);
        // wieder im Takt: erst nach der Ruhezeit Schritt fuer Schritt hinauf bis 100 %
        Bilder(a, t, 60 * 120, Takt);
        Assert.Equal(100, a.WeichProzent);
        Assert.False(a.Last);
        // Anpassung aus: immer genau die Stufe
        a.An = false;
        Bilder(a, t + 200, 600, Takt * 2);
        Assert.Equal(Grafikstufen.Mittel, a.Anwenden(Grafikstufen.Mittel));
        Assert.Equal("Anpassung an Wärme und Last: aus", a.Text());
    }
}
