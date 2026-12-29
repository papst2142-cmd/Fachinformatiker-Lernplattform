using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Patch 2 Teil 1 (Weisung GU-45au, Kurzplan GU-81 Abschnitt 1): Verlauf der Godot-Monitore im Problembericht und im Start-Test.
/// Prueft Anfang/jetzt/hoechster, den Zuwachs der Shader-Uebersetzungen je Abschnitt, die feste Zeilengrenze und dass der Bericht
/// mit den Monitor-Zeilen unter seiner Grenze bleibt. Gegenprobe: ohne Messpunkt keine Zeile.
/// </summary>
public sealed class GodotMonitoreTests
{
    private const double MB = 1024 * 1024;

    // Reihenfolge wie MonitorVerlauf.Werte: speicher, verwaltet, objekte, ressourcen, knoten, verwaist, video, textur, puffer, prozess, physik, uebersetzt
    private static double[] W(double speicherMb, double knoten, double verwaist, double videoMb, double uebersetzt) =>
        [speicherMb * MB, 20 * MB, 5000, 300, knoten, verwaist, videoMb * MB, 40 * MB, 10 * MB, 0.004, 0.001, uebersetzt];

    [Fact]
    public void OhneMesspunkt_KeineZeilen()
    {
        var v = new MonitorVerlauf();
        Assert.Empty(v.Zeilen());
        Assert.Null(v.StartTestZeile());
    }

    [Fact]
    public void AnfangJetztHoechster_UndZuwachsDerUebersetzungen()
    {
        var v = new MonitorVerlauf();
        v.Aufnehmen(10, W(100, 1200, 0, 80, 50));
        v.Aufnehmen(20, W(140, 1500, 2, 95, 57));
        v.Aufnehmen(30, W(120, 1300, 1, 90, 57));
        var z = v.Zeilen();
        Assert.Equal(5, z.Count);
        Assert.Contains("Speicher Godot MB 100.0 / 120.0 / 140.0", z[0]);
        Assert.Contains("Knoten 1200 / 1300 / 1500", z[0]);
        Assert.Contains("verwaiste Knoten 0 / 1 / 2", z[0]);
        Assert.Contains("Prozesszeit ms 4.0 / 4.0 / 4.0", z[0]);
        Assert.Contains("Shader-Uebersetzungen 50 / 57 / 57", z[0]);
        Assert.StartsWith("Godot-Monitore je 10 s (3 Messpunkte;", z[1]);
        Assert.Equal("  00:00:10 100.0/20.0 MB, Knoten 1200, verwaist 0, Video 80.0 MB, neu uebersetzt 0", z[2]);
        Assert.Equal("  00:00:20 140.0/20.0 MB, Knoten 1500, verwaist 2, Video 95.0 MB, neu uebersetzt 7", z[3]);
        Assert.Equal("  00:00:30 120.0/20.0 MB, Knoten 1300, verwaist 1, Video 90.0 MB, neu uebersetzt 0", z[4]);
        Assert.StartsWith("MONITORE (nur Angabe, Anfang -> Ende): Speicher Godot MB 100.0 -> 120.0;", v.StartTestZeile());
    }

    [Fact]
    public void HoechstensZeilenMax_AnfangUndHoechstBleiben()
    {
        var v = new MonitorVerlauf();
        for (var i = 0; i < MonitorVerlauf.ZeilenMax + 7; i++)
        {
            v.Aufnehmen(i * 10, W(i == 2 ? 500 : 100 + i, 1000, 0, 80, i));
        }
        var z = v.Zeilen();
        Assert.Equal(MonitorVerlauf.ZeilenMax + 2, z.Count);
        Assert.Contains("die ersten 7 weggelassen", z[1]);
        Assert.Contains("Speicher Godot MB 100.0 / 124.0 / 500.0", z[0]);
        Assert.StartsWith("  00:01:10 107.0/", z[2]);
    }

    [Fact]
    public void FalscheZahlDerWerte_KlarerFehler()
    {
        var v = new MonitorVerlauf();
        Assert.Throws<ArgumentException>(() => v.Aufnehmen(0, [1.0, 2.0]));
    }

    [Fact]
    public void ImBerichtText_UndUnterDerGrenze()
    {
        var log = new GodotBildLog();
        var v = new MonitorVerlauf();
        for (var i = 0; i < 40; i++)
        {
            v.Aufnehmen(i * 10, W(100, 1000, 0, 80, i));
        }
        for (var i = 0; i < 20_000; i++)
        {
            log.Aufnehmen(i * 0.02, 20, 3, 4, 5, 0, 0, 0, 100, 1000.0 / 60);
        }
        log.MonitorZeilen = v.Zeilen();
        var text = log.Text();
        Assert.Contains("Godot-Monitore (Anfang / jetzt / hoechster", text);
        Assert.Contains("Godot-Monitore je 10 s (40 Messpunkte, die ersten 22 weggelassen", text);
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(text) <= GodotBildLog.DateiMax);
    }
}
