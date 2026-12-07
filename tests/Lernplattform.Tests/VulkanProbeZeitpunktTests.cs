using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.53.0 (Weisungen P12-694 und P12-695). Abnahmesaetze:
/// (1) P12-694: wer nach Installation oder Update gleich ins Spiel geht (Nicos Weg mit A 1.52.0 auf Lenovo, PC und Alexa), bekommt
/// schon beim ersten Betreten den Zeichenweg, den die Vulkan-Probe ergibt: die Probe startet sofort beim Programmstart, das
/// Betreten bricht sie nicht ab, die 3D-Flaeche wartet vor der Wahl hoechstens <see cref="ProbeWarten.Grenze"/> auf sie.
/// Gegenprobe: ohne Warten (Stand A 1.52.0) ist die Wahl beim Betreten „OpenGL, Vulkan-Probe noch ohne Ergebnis“.
/// (2) Dauert die Probe laenger als die Grenze, gilt das alte Verhalten (OpenGL fuer dieses Betreten, Probe bricht ab).
/// (3) P12-695: die Probe liest ihr Bild erst nach einer ausdruecklichen Abhaengigkeit vom Zeichnen zur Kopie und einer Sperre zur
/// Kopie fuer den Prozessor zurueck (ohne sie meldet die Pruefschicht von Vulkan SYNC-HAZARD-READ-AFTER-WRITE an der Kopie; ein
/// Kachel-Grafikchip wie Mali darf dann ein schwarzes Bild liefern); die Berichtszeile nennt Deckkraft und Speicherart.
/// Die Oberflaeche ist kein Teil der Unit-Tests: dass das Programm diese Regeln nutzt, prueft der Test am Quelltext.
/// </summary>
public class VulkanProbeZeitpunktTests
{
    private static string Quelle(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", pfad));

    // A 1.53.1 (Weisung P12-702): Vulkan nur mit Vergleich; hier gemessen nicht langsamer, damit der Zeitpunkt der Probe zaehlt
    private static GrafikwegWahl Wahl(IReadOnlyList<string> zeilen) =>
        Grafikweg.Waehlen(false, false, Grafikweg.ZeichnenEingebaut, zeilen, (6.0, 8.0));

    [Fact]
    public async Task NicosWeg_SpielSofortBetreten_ZeichenwegNachProbe()
    {
        // Programmstart mit frischem Datenordner: die erste Probe dieser Version beginnt sofort
        Assert.Equal(TimeSpan.Zero, ProbeWarten.Verzoegerung);
        var w = new ProbeWarten();
        IReadOnlyList<string> zeilen = [];
        w.Beginnen();
        var probe = Task.Run(async () =>
        {
            await Task.Delay(400, TestContext.Current.CancellationToken);
            zeilen = ["Vulkan-Probe: ja (Vulkan 1.3.278 zeichnet richtig)", "  Dreieck: Mitte 255,128,0, Ecke 0 -> richtig"];
            w.Fertig();
        }, TestContext.Current.CancellationToken);
        // Nico geht sofort ins Spiel: das Betreten bricht die Probe nicht ab
        Assert.True(w.SpielWartet);
        Assert.False(w.BetretenBrichtAb);
        // Gegenprobe Stand A 1.52.0: haette die Flaeche jetzt ohne Warten gewaehlt, waere es OpenGL ohne Ergebnis
        var ohneWarten = Wahl(zeilen);
        Assert.Equal(GrafikwegArt.OpenGl, ohneWarten.Weg);
        Assert.Equal("Vulkan-Probe noch ohne Ergebnis", ohneWarten.Grund);
        // die 3D-Flaeche wartet auf die Probe und waehlt dann nach ihrem Ergebnis
        var (fertig, ms) = await w.AbwartenAsync(ProbeWarten.Grenze);
        await probe;
        Assert.True(fertig);
        Assert.InRange(ms, 0, (long)ProbeWarten.Grenze.TotalMilliseconds);
        Assert.Equal(GrafikwegArt.Vulkan, Wahl(zeilen).Weg);
        // danach wartet niemand mehr (naechstes Betreten bricht eine spaetere Probe wie bisher ab)
        Assert.False(w.SpielWartet);
        Assert.Equal((true, 0L), await w.AbwartenAsync(ProbeWarten.Grenze));
    }

    [Fact]
    public async Task ProbeSagtNein_ZeichenwegOpenGlMitGrund()
    {
        var w = new ProbeWarten();
        IReadOnlyList<string> zeilen = [];
        w.Beginnen();
        _ = Task.Run(async () =>
        {
            await Task.Delay(200, TestContext.Current.CancellationToken);
            zeilen = ["Vulkan-Probe: nein (Dreieck falsch gezeichnet)"];
            w.Fertig();
        }, TestContext.Current.CancellationToken);
        Assert.True((await w.AbwartenAsync(ProbeWarten.Grenze)).Fertig);
        var wahl = Wahl(zeilen);
        Assert.Equal(GrafikwegArt.OpenGl, wahl.Weg);
        Assert.NotEqual("Vulkan-Probe noch ohne Ergebnis", wahl.Grund);
    }

    [Fact]
    public async Task ProbeZuLangsam_AnDerGrenzeAltesVerhalten()
    {
        var w = new ProbeWarten();
        w.Beginnen();
        var (fertig, ms) = await w.AbwartenAsync(TimeSpan.FromMilliseconds(300));
        Assert.False(fertig);
        Assert.True(ms >= 250, ms.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.True(w.Aufgegeben);
        // jetzt bricht das Betreten die Probe ab (altes Verhalten A 1.51.0), kein zweites Warten
        Assert.True(w.BetretenBrichtAb);
        Assert.False(w.SpielWartet);
        Assert.Equal((true, 0L), await w.AbwartenAsync(ProbeWarten.Grenze));
        Assert.True(ProbeWarten.Grenze <= TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task OhneLaufendeProbe_KeinWarten()
    {
        // Ergebnis dieser Version schon gespeichert, oder Start-Test (misst selbst): niemand wartet
        var w = new ProbeWarten();
        Assert.False(w.SpielWartet);
        Assert.True(w.BetretenBrichtAb);
        Assert.Equal((true, 0L), await w.AbwartenAsync(ProbeWarten.Grenze));
    }

    [Fact]
    public void Programm_NutztDieRegeln()
    {
        var messung = Quelle("Spiel/VulkanMessung.cs");
        Assert.Contains("public static readonly TimeSpan Verzoegerung = ProbeWarten.Verzoegerung;", messung, StringComparison.Ordinal);
        Assert.Contains("Erste.Beginnen();", messung, StringComparison.Ordinal);
        Assert.Contains("Erste.Fertig();", messung, StringComparison.Ordinal);
        Assert.Contains("if (Erste.BetretenBrichtAb)", messung, StringComparison.Ordinal);
        Assert.Contains("while (!SpielWartet && !Darf(Stopwatch.GetTimestamp()))", messung, StringComparison.Ordinal);
        Assert.Contains("if (Volatile.Read(ref _spielOffen) == 1 && !SpielWartet)", messung, StringComparison.Ordinal);
        // beide Wege der 3D-Flaeche (Ring und alter Weg mit Kopie) warten vor der Wahl des Zeichenwegs
        var flaeche = Quelle("Spiel/GlFlaeche.cs");
        Assert.Equal(2, flaeche.Split("await VulkanMessung.ErgebnisAbwartenAsync();").Length - 1);
        Assert.Contains("KopieNachProbeAnlegen();", flaeche, StringComparison.Ordinal);
    }

    [Fact]
    public void Probe_LiestNachAbhaengigkeitUndSperre()
    {
        var probe = Quelle("Spiel/VulkanProbe.cs");
        Assert.Contains("DependencyCount = 1, PDependencies = (nint)(&abh),", probe, StringComparison.Ordinal);
        Assert.Contains("Von = 0, Nach = UeberDenPassHinaus, VonStufe = StufeColorOutput, NachStufe = StufeTransfer,", probe, StringComparison.Ordinal);
        Assert.Contains("VonZugriff = AccColorWrite, NachZugriff = AccTransferRead,", probe, StringComparison.Ordinal);
        Assert.Contains("SrcAccessMask = AccTransferWrite, DstAccessMask = AccHostRead", probe, StringComparison.Ordinal);
        Assert.Contains("_befehle, StufeTransfer, StufeHost, 0, 1, &mb, 0, 0, 0, 0);", probe, StringComparison.Ordinal);
        Assert.Contains("Dreieck gelesen: Deckkraft Mitte", probe, StringComparison.Ordinal);
    }

    [Fact]
    public void Berichtszeile_DeckkraftUndSpeicherart()
    {
        Assert.Equal("Bild kam zurueck", VulkanRegeln.Gelesen(255, 255));
        Assert.Equal("nichts kam zurueck", VulkanRegeln.Gelesen(0, 0));
        Assert.Equal("Bild kam zurueck, Mitte ohne Deckkraft", VulkanRegeln.Gelesen(0, 255));
        Assert.Equal("Bild nur teilweise zurueck", VulkanRegeln.Gelesen(255, 0));
        Assert.Equal("Art 0 (Grafikkarte, sichtbar, stimmig, zwischengespeichert)", VulkanRegeln.SpeicherartText(0, 0xF));
        Assert.Equal("Art 3 (sichtbar, zwischengespeichert)", VulkanRegeln.SpeicherartText(3, 0xA));
        Assert.Equal("Art 1 (ohne Merkmale)", VulkanRegeln.SpeicherartText(1, 0));
    }
}
