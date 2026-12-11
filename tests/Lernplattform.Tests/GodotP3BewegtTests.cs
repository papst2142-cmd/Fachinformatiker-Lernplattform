using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 3 Welle 3a T0 (Plan P3 Abschnitt 1 und 3): der feste Takt fuer alles Bewegte im Godot-Teil. Gleichlauf: gleiche Zahl fester
/// Schritte gibt bitgleich dieselben Lagen wie die Engine allein, gleich bei welcher Bildrate; je Bild keine neuen Objekte (Mono unter
/// Android); "Bewegtes ms" Mitte/95 %.
/// </summary>
public sealed class GodotP3BewegtTests
{
    private static void Vergleich(Verkehr a, Verkehr b)
    {
        Assert.Equal(b.Autos.Select(x => BitConverter.SingleToInt32Bits(x.Weg)), a.Autos.Select(x => BitConverter.SingleToInt32Bits(x.Weg)));
        Assert.Equal(b.Autos.Select(x => x.Haelt), a.Autos.Select(x => x.Haelt));
    }

    [Fact]
    public void Gleichlauf_JedeBildrate_WieDieEngine()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var zufall = new Random(7);
        foreach (var bild in (double[])[1.0 / 30, 1.0 / 144, 1.0 / 60, -1])
        {
            var takt = new BewegtTakt(szene, null);
            var engine = Verkehr.Fuer(szene);
            var zeit = 0.0;
            // ein ganzer Zug (ueber die Schranken) plus Zeit danach; die Zuglage gibt der Test vor wie das Spiel
            while (zeit < 50)
            {
                var dt = bild > 0 ? bild : 0.002 + (zufall.NextDouble() * 0.1);
                var vorher = takt.Schritte;
                // die Engine allein: Schranken, dann Verkehr, je fester Schritt (Zuglage aus der Zeit des Schritts)
                takt.Weiter(dt, 30f, 30f, draussen: true);
                for (var s = vorher; s < takt.Schritte; s++)
                {
                    var vorne = bahn.Durchzug(s * BewegtTakt.Schritt);
                    engine.Schranken!.Weiter(BewegtTakt.Schritt, vorne);
                    engine.Weiter(BewegtTakt.Schritt, 30f, 30f);
                }
                zeit += dt;
            }
            // ohne Spiel kein Zug: der Takt hat die Schranken ohne Zug bewegt, die Engine mit Zug; darum hier nur die
            // Gegenprobe "gleich ohne Zug" auf einer frischen Engine
            var ohneZug = Verkehr.Fuer(szene);
            for (var s = 0L; s < takt.Schritte; s++)
            {
                ohneZug.Schranken!.Weiter(BewegtTakt.Schritt, null);
                ohneZug.Weiter(BewegtTakt.Schritt, 30f, 30f);
            }
            Vergleich(takt.Verkehr, ohneZug);
            Assert.Null(takt.ZugVorne);
        }
    }

    [Fact]
    public void Drinnen_BewegtSichDraussenNichts_UndLangesBildHoechstens()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var takt = new BewegtTakt(szene, null);
        var vorher = takt.Verkehr.Autos.Select(a => a.Weg).ToList();
        Assert.Equal(60, takt.Weiter(1.0, 30f, 30f, draussen: false) + 45);   // 1 s Bild: hoechstens 0,25 s = 15 Schritte
        Assert.Equal(vorher, takt.Verkehr.Autos.Select(a => a.Weg));
        takt.Weiter(0.1, 30f, 30f, draussen: true);
        Assert.NotEqual(vorher, takt.Verkehr.Autos.Select(a => a.Weg));
    }

    [Fact]
    public void JeBild_KeineNeuenObjekte_UndMesswerte()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var takt = new BewegtTakt(szene, null);
        // einschwingen (erste Aufrufe legen Zwischenspeicher an)
        for (var i = 0; i < 1200; i++)
        {
            takt.Weiter(1.0 / 60, 30f, 30f, true);
        }
        _ = takt.Messwerte();
        var vor = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 6000; i++)
        {
            takt.Weiter(1.0 / 60, 30f, 30f, true);
        }
        var (mitte, p95) = takt.Messwerte();
        // 100 s Bilder: kein Zuwachs je Bild (vorher 110 Byte je Schritt: Lambdas und Aufzaehler im Verkehr); hoechstens einmalige
        // Kleinigkeiten der Laufzeit (unter 512 Byte, gemessen 248)
        var neu = GC.GetAllocatedBytesForCurrentThread() - vor;
        Assert.True(neu < 512, $"{neu} Byte in 6000 Bildern");
        Assert.True(mitte > 0 && p95 >= mitte);
        takt.MessungZuruecksetzen();
        Assert.Equal((0.0, 0.0), takt.Messwerte());
    }

    /// <summary>
    /// P12-776 Frage 2 = a: die Messung nach dem Update schreibt je Weg hoechste Dreiecke/Aufrufe und GPU-Zeit (Mitte) in den Bericht;
    /// Staende bis A 1.58.0 ohne diese Werte lesen sich weiter (0 = nicht gemessen, nichts im Bericht); "Bewegtes ms" je Runde.
    /// </summary>
    [Fact]
    public void Messwerte_ImBericht_UndAlteStaende()
    {
        var stand = new GrafikwegStand { Weg = GrafikwegStand.Vulkan, Datum = "10.12.2026" }
            .MitWert(GrafikwegStand.OpenGl, new WegWert(20, 25, 50, "gl") { Dreiecke = 151234, Aufrufe = 38, GpuMitte = 6.25 })
            .MitWert(GrafikwegStand.Vulkan, new WegWert(16, 18, 60, "vk") { Dreiecke = 149000, Aufrufe = 36 });
        var gelesen = GrafikwegStand.Lesen(stand.Json())!;
        Assert.Equal(151234, gelesen.WertOpenGl!.Dreiecke);
        Assert.Equal(38, gelesen.WertOpenGl.Aufrufe);
        Assert.Equal(6.25, gelesen.WertOpenGl.GpuMitte);
        var zeile = gelesen.BerichtZeile();
        Assert.Contains("OpenGL (hoechstens 151.234 Dreiecke, 38 Aufrufe, GPU Mitte 6,3 ms)", zeile);
        Assert.Contains("Vulkan (hoechstens 149.000 Dreiecke, 36 Aufrufe, GPU nicht messbar)", zeile);
        // Stand bis A 1.58.0 (ohne die neuen Felder): liest sich, keine Messwerte im Bericht
        var alt = System.Text.Json.Nodes.JsonNode.Parse(stand.Json())!.AsObject();
        foreach (var weg in (string[])["opengl", "vulkan"])
        {
            var o = alt[weg]!.AsObject();
            o.Remove("dreiecke");
            o.Remove("aufrufe");
            o.Remove("gpu_mitte_ms");
        }
        var altGelesen = GrafikwegStand.Lesen(alt.ToJsonString())!;
        Assert.Equal(0, altGelesen.WertOpenGl!.Dreiecke);
        Assert.DoesNotContain("hoechstens", altGelesen.BerichtZeile());
        Assert.Equal("Bewegtes ms (Zug, Schranken, Verkehr je Bild, ganze Runde): Mitte 0.125, 95 % 0.400 (600 Bilder)", GodotBildLog.BewegtesZeile(0.125, 0.4, 600));
        var log = new GodotBildLog { Bewegtes = GodotBildLog.BewegtesZeile(0.125, 0.4, 600) };
        log.Aufnehmen(0.1, 16, 1, 2, 3, 0, 0, 0, 0, 16.7);
        Assert.Contains("Bewegtes ms", log.Text());
    }
}
