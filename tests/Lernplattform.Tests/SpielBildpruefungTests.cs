using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 1, Nico: „30 FPS Vorgabe an schwachen Geraeten“): ein Geraet, das 60 FPS nachweislich nicht
/// haelt, startet mit 30 FPS; ein starkes bleibt unveraendert; eine eigene Wahl bleibt immer. Profile nach dem Bericht des Galaxy
/// Tab A8 (A 1.20.3, 28.11.2026 20:15 MEZ): 60 Hz, Abstand Mitte 17 ms mit 8 bis 19 % verpassten Takten, „bis Abgabe“ Mitte 33 ms.
/// </summary>
public sealed class SpielBildpruefungTests
{
    /// <summary>Laesst eine Pruefung mit dem Profil laufen: Abstand je Bild (ms) und „bis Abgabe“ je Bild (ms), 60 Hz.</summary>
    private static Bildpruefung.Ergebnis? Laufen(Func<int, double> abstand, Func<int, double> abgabe, int bilderHoechstens = 0, double hertz = 60, double sekunden = 20)
    {
        var p = new Bildpruefung();
        var zeit = 0.0;
        for (var i = 0; zeit < sekunden && p.Fertig is null; i++)
        {
            var a = abstand(i);
            zeit += a / 1000;
            p.Bild(zeit, a, bilderHoechstens, hertz);
            p.Abgabe(zeit, abgabe(i));
        }
        return p.Fertig;
    }

    /// <summary>Tab A8 bei 60 FPS: jedes 6. Bild verpasst einen Takt (33,3 ms), Abgabe 33 ms.</summary>
    private static double TabA8Abstand(int i) => i % 6 == 5 ? 33.3 : 16.7;

    /// <summary>Starkes Geraet: jeder Takt, Abgabe um einen Takt (20 ms).</summary>
    private static double StarkAbstand(int i) => 16.7;

    [Fact]
    public void SchwachesProfil_Ergibt30()
    {
        var e = Laufen(TabA8Abstand, _ => 33);
        Assert.NotNull(e);
        Assert.True(e.Schwach, e.Text);
        Assert.Equal(30, e.Bilder);
        Assert.Contains("hält den Takt nicht, Vorgabe 30 Bilder je s", e.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void StarkesProfil_Bleibt()
    {
        var e = Laufen(StarkAbstand, _ => 20);
        Assert.NotNull(e);
        Assert.False(e.Schwach, e.Text);
        Assert.Equal(0, e.Bilder);
    }

    /// <summary>Nur spaete Abgabe bei vollen 60 Bildern je Sekunde (tiefe Warteschlange) ist kein Grund.</summary>
    [Fact]
    public void SpaeteAbgabeOhneVerpassteTakte_Bleibt()
    {
        var e = Laufen(StarkAbstand, _ => 33.3);
        Assert.NotNull(e);
        Assert.False(e.Schwach, e.Text);
    }

    /// <summary>Wenige Bilder je Sekunde allein reichen (z. B. 45 je s), auch mit frueher Abgabe.</summary>
    [Fact]
    public void ZuWenigeBilder_Ergibt30()
    {
        var e = Laufen(i => i % 3 == 2 ? 33.3 : 16.7, _ => 18);
        Assert.NotNull(e);
        Assert.True(e.Schwach, e.Text);
    }

    /// <summary>Stufen mit Bremse 30, Bildschirme mit 90/120 Hz und der PC (0 Hz) werden nicht geprueft.</summary>
    [Fact]
    public void NichtPruefbar_KeinErgebnis()
    {
        Assert.Null(Laufen(TabA8Abstand, _ => 33, bilderHoechstens: 30));
        Assert.Null(Laufen(i => 8.3, _ => 30, hertz: 120));
        Assert.Null(Laufen(TabA8Abstand, _ => 33, hertz: 0));
        Assert.NotNull(Laufen(TabA8Abstand, _ => 33, bilderHoechstens: 60));
    }

    /// <summary>Vorlauf und Fenster: vor 5 + 10 s gibt es kein Ergebnis; mit Pausen (Abstand ab 250 ms) faengt die Messung neu an.</summary>
    [Fact]
    public void VorlaufUndFenster()
    {
        Assert.Null(Laufen(TabA8Abstand, _ => 33, sekunden: Bildpruefung.VorlaufSekunden + Bildpruefung.FensterSekunden - 0.5));
        Assert.Null(Laufen(i => i % 2 == 0 ? 300 : 16.7, _ => 33, sekunden: 30));
    }

    /// <summary>Gegenprobe: ohne die Pruefung (Stand A 1.20.3) gibt es nie eine Vorgabe von 30.</summary>
    [Fact]
    public void Gegenprobe_OhnePruefungNie30()
    {
        try
        {
            Bildpruefung.AltFuerTests = true;
            Assert.Null(Laufen(TabA8Abstand, _ => 33));
        }
        finally
        {
            Bildpruefung.AltFuerTests = false;
        }
    }

    private static Bildpruefung.Ergebnis Schwach() => Laufen(TabA8Abstand, _ => 33)!;

    private static Bildpruefung.Ergebnis Stark() => Laufen(StarkAbstand, _ => 20)!;

    /// <summary>Automatisch gewaehlte Stufe Mittel, schwaches Geraet: Werte von Mittel mit 30 Bildern je s (als „Eigene“), Merker bleibt.</summary>
    [Fact]
    public void Einstellungen_SchwachAutomatisch_Mittel30()
    {
        var w = new JsonObject();
        Grafikstufen.AutoWert(w, Grafikstufe.Mittel);
        Assert.True(Grafikstufen.PruefungOffen(w));
        Assert.True(Grafikstufen.NachPruefung(w, Schwach()));
        Assert.Equal(Grafikstufen.Mittel with { BilderHoechstens = 30 }, Grafikstufen.Aktuell(w));
        Assert.Equal(Grafikstufe.Eigene, Grafikstufen.Lesen(w));
        Assert.True(Grafikstufen.Automatisch(w));
        Assert.False(Grafikstufen.PruefungOffen(w));
        // nur einmal: eine zweite Pruefung aendert nichts mehr
        Assert.False(Grafikstufen.NachPruefung(w, Stark()));
        Assert.Equal(30, Grafikstufen.Aktuell(w).BilderHoechstens);
    }

    /// <summary>Starkes Geraet: Stufe und Werte unveraendert, nur das Ergebnis ist gemerkt.</summary>
    [Fact]
    public void Einstellungen_StarkAutomatisch_Unveraendert()
    {
        var w = new JsonObject();
        Grafikstufen.AutoWert(w, Grafikstufe.Mittel);
        Assert.False(Grafikstufen.NachPruefung(w, Stark()));
        Assert.Equal(Grafikstufe.Mittel, Grafikstufen.Lesen(w));
        Assert.Equal(Grafikstufen.Mittel, Grafikstufen.Aktuell(w));
        Assert.False(Grafikstufen.PruefungOffen(w));
        Assert.Contains("hält den Takt, bleibt", (string)w[Grafikstufen.SchluesselPruefung]!, StringComparison.Ordinal);
    }

    /// <summary>Eigene Wahl bleibt immer: selbst gewaehlte Stufe (auch ein Spielstand vor A 1.20.4 ohne Merker) wird nie geaendert.</summary>
    [Fact]
    public void Einstellungen_EigeneWahlBleibt()
    {
        foreach (var stufe in (Grafikstufe[])[Grafikstufe.Niedrig, Grafikstufe.Mittel, Grafikstufe.Hoch, Grafikstufe.Eigene])
        {
            var w = new JsonObject();
            Grafikstufen.AutoWert(w, Grafikstufe.Mittel);
            Grafikstufen.Wert(w, stufe);
            var vorher = w.ToJsonString();
            Assert.False(Grafikstufen.PruefungOffen(w));
            Assert.False(Grafikstufen.NachPruefung(w, Schwach()));
            Assert.Equal(vorher, w.ToJsonString());
        }
        // vor A 1.20.4: nur der Merker der Stufe, ohne „automatisch“
        var alt = new JsonObject { [Grafikstufen.Schluessel] = "mittel" };
        Assert.False(Grafikstufen.NachPruefung(alt, Schwach()));
        Assert.Equal("{\"grafik_stufe\":\"mittel\"}", alt.ToJsonString());
        // Einzelwerte von „Eigene“ geaendert = eigene Wahl
        var eigen = new JsonObject();
        Grafikstufen.AutoWert(eigen, Grafikstufe.Mittel);
        Grafikstufen.EigeneWert(eigen, Grafikstufen.Mittel with { BilderHoechstens = 0 });
        Assert.False(Grafikstufen.Automatisch(eigen));
    }

    /// <summary>Stand eines Geraets nach A 1.20.4: automatisch Mittel, erste Pruefung schwach (Eigene mit 30 Bildern je s).</summary>
    private static JsonObject NachA1204Schwach()
    {
        var w = new JsonObject();
        Grafikstufen.AutoWert(w, Grafikstufe.Mittel);
        // so schrieb A 1.20.4 das Ergebnis (nur der alte Merker)
        w[Grafikstufen.SchluesselPruefung] = Schwach().Text;
        Grafikstufen.EigeneWert(w, Grafikstufen.Mittel with { BilderHoechstens = 30 });
        Grafikstufen.AutoWert(w, Grafikstufe.Eigene);
        return w;
    }

    /// <summary>
    /// Welle A 1.21.0 (Nico 3a): nach dem Update prueft ein Geraet mit automatischer Stufe genau einmal neu. Haelt es jetzt den Takt,
    /// bekommt es seine automatische Stufe zurueck (Mittel mit 60); danach steht keine Pruefung mehr aus.
    /// </summary>
    [Fact]
    public void Einstellungen_NachUpdate_EinmalNeu_StarkWiederMittel()
    {
        var w = NachA1204Schwach();
        Assert.Equal(30, Grafikstufen.Aktuell(w).BilderHoechstens);
        Assert.True(Grafikstufen.PruefungOffen(w));
        Assert.True(Grafikstufen.NachPruefung(w, Stark()));
        Assert.Equal(Grafikstufe.Mittel, Grafikstufen.Lesen(w));
        Assert.Equal(Grafikstufen.Mittel, Grafikstufen.Aktuell(w));
        Assert.True(Grafikstufen.Automatisch(w));
        Assert.False(Grafikstufen.PruefungOffen(w));
        Assert.Contains("hält den Takt", (string)w[Grafikstufen.SchluesselPruefungRing]!, StringComparison.Ordinal);
        // nur einmal: eine weitere Pruefung aendert nichts
        Assert.False(Grafikstufen.NachPruefung(w, Schwach()));
        Assert.Equal(Grafikstufen.Mittel, Grafikstufen.Aktuell(w));
    }

    /// <summary>Welle A 1.21.0: ist das Geraet auch beim neuen Pruefen schwach, bleibt es bei 30.</summary>
    [Fact]
    public void Einstellungen_NachUpdate_EinmalNeu_SchwachBleibt30()
    {
        var w = NachA1204Schwach();
        var vorher = Grafikstufen.Aktuell(w);
        Assert.False(Grafikstufen.NachPruefung(w, Schwach()));
        Assert.Equal(vorher, Grafikstufen.Aktuell(w));
        Assert.Equal(Grafikstufe.Eigene, Grafikstufen.Lesen(w));
        Assert.False(Grafikstufen.PruefungOffen(w));
    }

    /// <summary>Welle A 1.21.0: ein starkes Geraet aus A 1.20.4 prueft einmal neu und bleibt unveraendert.</summary>
    [Fact]
    public void Einstellungen_NachUpdate_StarkBleibt()
    {
        var w = new JsonObject();
        Grafikstufen.AutoWert(w, Grafikstufe.Hoch);
        w[Grafikstufen.SchluesselPruefung] = Stark().Text;
        Assert.True(Grafikstufen.PruefungOffen(w));
        Assert.False(Grafikstufen.NachPruefung(w, Stark()));
        Assert.Equal(Grafikstufe.Hoch, Grafikstufen.Lesen(w));
        Assert.False(Grafikstufen.PruefungOffen(w));
    }

    /// <summary>Welle A 1.21.0 (Nico 3a): eigene Wahl bleibt auch beim neuen Pruefen (Nicos Mittel am Tab A8: kein Merker „automatisch“).</summary>
    [Fact]
    public void Einstellungen_NachUpdate_EigeneWahlBleibt()
    {
        var nico = new JsonObject { [Grafikstufen.Schluessel] = "mittel" };
        Assert.False(Grafikstufen.PruefungOffen(nico));
        Assert.False(Grafikstufen.NachPruefung(nico, Stark()));
        Assert.Equal("{\"grafik_stufe\":\"mittel\"}", nico.ToJsonString());
        var w = NachA1204Schwach();
        Grafikstufen.EigeneWert(w, Grafikstufen.Mittel with { BilderHoechstens = 30 });
        var vorher = w.ToJsonString();
        Assert.False(Grafikstufen.PruefungOffen(w));
        Assert.False(Grafikstufen.NachPruefung(w, Stark()));
        Assert.Equal(vorher, w.ToJsonString());
    }

    /// <summary>Automatisch Niedrig (schwaches Handy laut Tabelle) hat schon 30: nichts aendert sich.</summary>
    [Fact]
    public void Einstellungen_Niedrig_HatSchon30()
    {
        var w = new JsonObject();
        Grafikstufen.AutoWert(w, Grafikstufe.Niedrig);
        Assert.False(Grafikstufen.NachPruefung(w, Schwach()));
        Assert.Equal(Grafikstufe.Niedrig, Grafikstufen.Lesen(w));
    }

    /// <summary>
    /// Gegenprobe zum Stand vor der Aenderung (A 1.20.3): dort setzte der erste Start nur den Merker der Stufe (wie <see cref="Grafikstufen.Wert"/>),
    /// ohne „automatisch“; damit gibt es keine Pruefung und das schwache Geraet bliebe bei Mittel ohne Bremse.
    /// </summary>
    [Fact]
    public void Gegenprobe_ErsterStartAlt_BleibtOhneBremse()
    {
        var w = new JsonObject();
        Grafikstufen.Wert(w, Grafikstufe.Mittel);
        Assert.False(Grafikstufen.PruefungOffen(w));
        Assert.False(Grafikstufen.NachPruefung(w, Schwach()));
        Assert.Equal(0, Grafikstufen.Aktuell(w).BilderHoechstens);
    }

    /// <summary>Teile von „bis Abgabe“ und Warteschlange der GPU stehen in der Zeile des Fensters und beim langsamen Bild.</summary>
    [Fact]
    public void BildZeiten_TeileDerAbgabe()
    {
        var z = new BildZeiten();
        var zeit = 0.0;
        for (var i = 0; i < 12 * 60; i++)
        {
            zeit += 1.0 / 60;
            var langsam = i == 300;
            z.Aufnehmen(new BildZeiten.Bild(zeit, langsam ? 40 : 16.7, 0.2, 0.5, langsam ? 25 : 2, 1, 0, 0, 0, 512, false, GpuMhz: 400));
            z.Nachtragen(zeit, gpuMs: 2, abgabeMs: 33, fadenMs: 14, kopieMs: 6, gpuWarteMs: 9);
        }
        var text = z.Text();
        Assert.Contains("bis Abgabe 33,0/33,0/33,0 ms (davon bis Übernahme durch den Bildschirm-Faden 14,0, Kopie und Vorbereitung 6,0, Oberfläche zeichnen und Pufferwechsel 13,0)", text, StringComparison.Ordinal);
        Assert.Contains("Warteschlange der GPU vor dem 3D 9,0/9,0/9,0 ms", text, StringComparison.Ordinal);
        Assert.Contains("GPU-Takt 400/400/400 MHz", text, StringComparison.Ordinal);
        Assert.Contains("davor in der Warteschlange der GPU 9,0 ms, bis Abgabe 33,0 ms (davon", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Welle A 1.22.0 (Weisung P12-467 Punkt 4): liefert der Treiber Zeitstempel und Uhr der Grafikkarte auf verschiedenen Uhren
    /// (Mali am Tab A8: „Warteschlange der GPU vor dem 3D“ etwa 1 528 000 000 ms), zeigt der Bericht keinen Unsinnswert.
    /// </summary>
    [Fact]
    public void BildZeiten_GpuWarte_NurGlaubhafteWerte()
    {
        Assert.Equal(9.0, BildZeiten.GpuWarte(1_009_000_000, 1_000_000_000), 6);
        Assert.Equal(0.0, BildZeiten.GpuWarte(1_000_000_000, 1_000_500_000), 6);   // Rundung knapp unter 0
        Assert.Equal(BildZeiten.GpuWarteHoechstensMs, BildZeiten.GpuWarte(2_000_000_000, 1_000_000_000), 6);
        Assert.True(double.IsNaN(BildZeiten.GpuWarte(1_528_000_000_000_000_000, 4_000_000)));   // absolute Zeit statt Abstand
        Assert.True(double.IsNaN(BildZeiten.GpuWarte(4_000_000, 1_528_000_000_000_000_000)));
        Assert.True(double.IsNaN(BildZeiten.GpuWarte(2_000_000_001, 1_000_000_000)));
        var z = new BildZeiten();
        var zeit = 0.0;
        for (var i = 0; i < 12 * 60; i++)
        {
            zeit += 1.0 / 60;
            z.Aufnehmen(new BildZeiten.Bild(zeit, 16.7, 0.2, 0.5, 2, 1, 0, 0, 0, 512, false));
            z.Nachtragen(zeit, gpuMs: 2, abgabeMs: 33, fadenMs: 14, kopieMs: 6, gpuWarteMs: BildZeiten.GpuWarte(1_528_000_000_000_000_000, 4_000_000));
        }
        var text = z.Text();
        Assert.DoesNotContain("Warteschlange der GPU vor dem 3D", text, StringComparison.Ordinal);
        Assert.DoesNotContain("1528", text, StringComparison.Ordinal);
        Assert.Contains("bis Abgabe 33,0/33,0/33,0 ms", text, StringComparison.Ordinal);
    }
}
