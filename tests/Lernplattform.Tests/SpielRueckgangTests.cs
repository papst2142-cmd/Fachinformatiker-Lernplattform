using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.3 (Weisung P12-454 Punkt 3): „zurueck gegen die Gehrichtung“. Beim Vorwaertsgehen geht weder die Figur noch die
/// Kamera zurueck: der Schritt der Steuerung geht nie gegen die Eingabe (auch an Waenden, beim Gleiten und Einrasten), das weiche
/// Folgen der Kamera entfernt sich nie von der Figur, und in der Probestadt geht die Figur mit gehaltener Richtung in keinem Bild
/// zurueck (30 und 60 Bilder je Sekunde, unregelmaessige Zeitschritte). Die abklingenden Reihen „Kamera folgt“ im Bericht vom
/// 28.11.2026 kamen aus der Messregel: nach einer kurzen Umkehr der Eingabe (Stick beim Loslassen) holte die Kamera wie immer zur
/// Figur auf und zaehlte gegen die neue Richtung; mit der Regel bis A 1.20.2 (Gegenprobe) entsteht genau diese Reihe.
/// Dazu Punkt 2: der Halt beim freien Gehen schreibt sein Ereignis nach dem Bild, mit genau denselben Spielereignissen.
/// </summary>
public sealed class SpielRueckgangTests
{
    /// <summary>Wie StadtFlaeche je Bild: Figur bewegen, Kamera folgt, je Teil pruefen; Gehrichtung aus dem Bild davor.</summary>
    private static (int Figur, int Kamera) Ablauf(IReadOnlyList<(float Dx, float Dz, double Dt)> bilder)
    {
        var kamera = new Kamera(0, 0, 8);
        float fx = 0, fz = 0;
        (float X, float Z) richtung = default;
        int figur = 0, kam = 0;
        foreach (var (dx, dz, dt) in bilder)
        {
            var vorher = new Rueckgang.Lage(fx, fz, kamera.ZielX, kamera.ZielZ);
            (fx, fz) = (fx + dx, fz + dz);
            var nachGehen = new Rueckgang.Lage(fx, fz, kamera.ZielX, kamera.ZielZ);
            kamera.Folgen(fx, fz, dt);
            var nachKamera = new Rueckgang.Lage(fx, fz, kamera.ZielX, kamera.ZielZ);
            if (richtung != default)
            {
                var a = Rueckgang.Pruefen(vorher, nachGehen, richtung);
                var b = Rueckgang.Pruefen(nachGehen, nachKamera, richtung);
                figur += (a.FigurZurueck ? 1 : 0) + (b.FigurZurueck ? 1 : 0);
                kam += (a.KameraZurueck ? 1 : 0) + (b.KameraZurueck ? 1 : 0);
            }
            var laenge = MathF.Sqrt((dx * dx) + (dz * dz));
            if (laenge > Rueckgang.Ab)
            {
                richtung = (dx / laenge, dz / laenge);
            }
        }
        return (figur, kam);
    }

    /// <summary>Bericht 28.11.2026 00:00:47.83: vorwaerts, eine kurze Umkehr der Eingabe (-14 mm), dann steht die Figur (Halt steht aus).</summary>
    private static List<(float, float, double)> BerichtFolge()
    {
        const double dt = 1.0 / 30;
        var bilder = new List<(float, float, double)>();
        for (var i = 0; i < 90; i++)
        {
            bilder.Add((1.2f * (float)dt, 0f, dt));
        }
        bilder.Add((-0.014f, 0f, dt));
        for (var i = 0; i < 9; i++)
        {
            bilder.Add((0f, 0f, dt));
        }
        return bilder;
    }

    [Fact]
    public void BerichtFolge_KameraHoltAuf_KeinKameraZurueck_GegenprobeReiheWieImBericht()
    {
        var neu = Ablauf(BerichtFolge());
        Assert.Equal(1, neu.Figur);
        Assert.Equal(0, neu.Kamera);
        try
        {
            Rueckgang.AltFuerTests = true;
            var alt = Ablauf(BerichtFolge());
            Assert.Equal(1, alt.Figur);
            // wie im Bericht: nach der Umkehr eine abklingende Reihe „Kamera folgt“ (jedes der 9 Bilder)
            Assert.True(alt.Kamera >= 9, $"Gegenprobe nur {alt.Kamera} Zeilen Kamera");
        }
        finally
        {
            Rueckgang.AltFuerTests = false;
        }
    }

    [Fact]
    public void Kamera_EntferntSichNieVonDerFigur_SpringtSieZurueckWirdEsGezaehlt()
    {
        var zufall = new Random(454);
        for (var n = 0; n < 2000; n++)
        {
            var kamera = new Kamera((float)(zufall.NextDouble() * 40), (float)(zufall.NextDouble() * 40), 8);
            var (fx, fz) = ((float)(zufall.NextDouble() * 40), (float)(zufall.NextDouble() * 40));
            var winkel = zufall.NextDouble() * 2 * Math.PI;
            var richtung = ((float)Math.Cos(winkel), (float)Math.Sin(winkel));
            var von = new Rueckgang.Lage(fx, fz, kamera.ZielX, kamera.ZielZ);
            kamera.Folgen(fx, fz, zufall.Next(1, 4) / 60.0);
            Assert.False(Rueckgang.Pruefen(von, von with { KameraX = kamera.ZielX, KameraZ = kamera.ZielZ }, richtung).KameraZurueck);
        }
        // eine Kamera, die sich von der Figur entfernt (Sprung nach hinten), zaehlt
        var weg = Rueckgang.Pruefen(new(5, 0, 4, 0), new(5, 0, 3.9f, 0), (1, 0));
        Assert.True(weg.KameraZurueck);
    }

    [Fact]
    public void Steuerung_SchrittGehtNieGegenDieEingabe_AuchAnWaenden()
    {
        var zufall = new Random(4541);
        for (var n = 0; n < 400; n++)
        {
            // zufaellige Sperre aus Kaesten (Raster 0,25)
            var gesperrt = new HashSet<(int, int)>();
            for (var k = 0; k < 40; k++)
            {
                gesperrt.Add((zufall.Next(-8, 8), zufall.Next(-8, 8)));
            }
            gesperrt.Remove((0, 0));
            bool Frei(double x, double z) => !gesperrt.Contains(((int)Math.Floor(x / 0.25), (int)Math.Floor(z / 0.25)));
            var winkel = zufall.NextDouble() * 2 * Math.PI;
            var (rx, rz) = (Math.Cos(winkel), Math.Sin(winkel));
            var zustand = new Steuerung.Zustand();
            zustand.Neu((rx, rz), 0.1);
            double x = 0.125, z = 0.125;
            for (var bild = 0; bild < 30; bild++)
            {
                var s = Steuerung.Schritt(x, z, rx, rz, 3.5 / 30, Frei, zustand, (_, _) => true);
                Assert.True(((s.X - x) * rx) + ((s.Z - z) * rz) >= -1e-9, $"Schritt gegen die Eingabe bei Probe {n}, Bild {bild}");
                (x, z) = (s.X, s.Z);
            }
        }
    }

    [Fact]
    public void FreiGehen_ProbeStadt_FigurGehtMitGehaltenerRichtungNieZurueck()
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var zufall = new Random(4542);
        var bilder = 0;
        foreach (var ort in spiel.Szene.Orte)
        {
            for (var r = 0; r < 8; r++)
            {
                spiel.StelleFuerTests(ort.StehX, ort.StehZ);
                var winkel = r * Math.PI / 4;
                var (rx, rz) = (Math.Cos(winkel), Math.Sin(winkel));
                for (var i = 0; i < 60; i++)
                {
                    // 30 und 60 Bilder je Sekunde, dazwischen ein verpasster Takt
                    var dt = zufall.Next(3) switch { 0 => 1.0 / 60, 1 => 1.0 / 30, _ => 1.0 / 20 };
                    var (x0, z0) = (spiel.FigurX, spiel.FigurZ);
                    spiel.FreiGehen(rx, rz, dt);
                    var vor = ((spiel.FigurX - x0) * rx) + ((spiel.FigurZ - z0) * rz);
                    Assert.True(vor >= -Rueckgang.Ab, $"Figur zurueck {vor * 1000:F1} mm bei {ort.Id}, Richtung {r}, Bild {i}");
                    bilder++;
                }
                spiel.FreiHalt();
            }
        }
        Assert.True(bilder > 1000);
    }

    /// <summary>Frei gehen und stehen bleiben an jedem Ort, die Aufgaben „nach dem Bild“ laufen nach jedem Bild (wie die Oberflaeche).</summary>
    private static (List<string> Ereignisse, int ImBild) HaltGehen(bool alt)
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var nachher = new List<Action>();
        spiel.NachDemBild = nachher.Add;
        StadtSpiel.HaltImBildAltFuerTests = alt;
        var imBild = 0;
        try
        {
            foreach (var ort in spiel.Szene.Orte)
            {
                foreach (var (rx, rz) in new[] { (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0) })
                {
                    spiel.StelleFuerTests(ort.StehX, ort.StehZ);
                    foreach (var (richtung, dauer) in new[] { (1.0, 0.4), (0.0, StadtSpiel.HaltNach + 0.2) })
                    {
                        for (var t = 0.0; t < dauer; t += 1.0 / 30)
                        {
                            var zahl = spiel.Ablauf.Stand.Verlauf.Count;
                            spiel.FreiGehen(rx * richtung, rz * richtung, 1.0 / 30);
                            imBild += spiel.Ablauf.Stand.Verlauf.Count - zahl;
                            foreach (var aufgabe in nachher.ToList())
                            {
                                aufgabe();
                            }
                            nachher.Clear();
                        }
                    }
                }
            }
        }
        finally
        {
            StadtSpiel.HaltImBildAltFuerTests = false;
        }
        return ([.. spiel.Ablauf.Stand.Verlauf.Select(e => PythonJson.Standard(e.Zeit) + " " + e.Art + " " + PythonJson.Standard(e.Daten))], imBild);
    }

    [Fact]
    public void HaltNachDemBild_GleicheEreignisse_KeinesImBild_GegenprobeImBild()
    {
        var neu = HaltGehen(alt: false);
        var alt = HaltGehen(alt: true);
        Assert.True(alt.ImBild >= 10, $"Gegenprobe: nur {alt.ImBild} Ereignisse im Bild");
        Assert.Equal(0, neu.ImBild);
        Assert.Equal(alt.Ereignisse, neu.Ereignisse);
    }

    [Fact]
    public void HaltNachDemBild_GehtDieFigurVorherWeiter_EntfaelltErWieEinKurzerWechsel()
    {
        var spiel = SpielBusfahrtTests.Spiel();
        var nachher = new List<Action>();
        spiel.NachDemBild = nachher.Add;
        var ort = spiel.Szene.Orte[0];
        spiel.StelleFuerTests(ort.StehX, ort.StehZ);
        var richtung = new[] { (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0) }.First(r =>
        {
            spiel.StelleFuerTests(ort.StehX, ort.StehZ);
            spiel.FreiGehen(r.Item1, r.Item2, 0.2);
            return Math.Abs(spiel.FigurX - ort.StehX) + Math.Abs(spiel.FigurZ - ort.StehZ) > 0.5;
        });
        for (var i = 0; i < 12; i++)
        {
            spiel.FreiGehen(richtung.Item1, richtung.Item2, 1.0 / 30);
        }
        for (var t = 0.0; t < StadtSpiel.HaltNach + 0.05; t += 1.0 / 30)
        {
            spiel.FreiGehen(0, 0, 1.0 / 30);
        }
        Assert.Single(nachher);
        var zahl = spiel.Ablauf.Stand.Verlauf.Count;
        spiel.FreiGehen(richtung.Item1, richtung.Item2, 1.0 / 30);
        nachher[0]();
        Assert.Equal(zahl, spiel.Ablauf.Stand.Verlauf.Count);
        Assert.True(spiel.FreiOffen);
    }
}
