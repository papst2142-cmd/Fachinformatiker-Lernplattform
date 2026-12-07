using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-679 (Nico 05.12.2026 22:45 MEZ): automatische Wahl Vulkan/OpenGL auch am Mac. Abnahmesaetze:
/// (1) die Probe entscheidet auf jedem System, Rueckfall OpenGL; (2) seit A 1.53.1 (Weisung P12-702/703, Nicos S24 Ultra) auf ALLEN
/// Geraeten (vorher nur am Mac): Vulkan nur, wenn Vulkan gemessen nicht langsamer ist als OpenGL; (3) Nicos MacBook (Probe nein, Absturz im Treiber abgefangen) nimmt OpenGL mit Grund; (4) der Bericht
/// zeigt auf allen Geraeten „Grafikweg: … (Grund: …)“; (5) der Notschalter LERNPLATTFORM_MAC_OPENGL=1 erzwingt am Mac OpenGL.
/// Jede Regel hat ihre Gegenprobe.
/// </summary>
public class GrafikwegTests
{
    private static readonly string[] Ja = ["Vulkan-Probe: ja (Dreieck gezeichnet und zurueckgelesen)", "  Geraet: Test"];

    private static GrafikwegWahl Mac(IReadOnlyList<string> probe, (double, double)? vergleich, bool notschalter = false) =>
        Grafikweg.Waehlen(mac: true, notschalter, zeichnenEingebaut: true, probe, vergleich);

    private static GrafikwegWahl Pc(IReadOnlyList<string> probe, (double, double)? vergleich = null) =>
        Grafikweg.Waehlen(mac: false, notschalter: false, zeichnenEingebaut: true, probe, vergleich);

    /// <summary>Gemessen: Vulkan schneller als OpenGL.</summary>
    private static readonly (double, double) Schneller = (6.0, 8.3);

    /// <summary>Probe nein -> OpenGL, am Mac und anderswo; der Grund ist die Zeile der Probe.</summary>
    [Fact]
    public void ProbeNein_OpenGl()
    {
        string[] nein = ["Vulkan-Probe: nein (kein Vulkan-Treiber)"];
        Assert.Equal(GrafikwegArt.OpenGl, Pc(nein).Weg);
        Assert.Equal(GrafikwegArt.OpenGl, Mac(nein, (1, 2)).Weg);
        Assert.Equal("Grafikweg: OpenGL (Grund: Vulkan-Probe: nein (kein Vulkan-Treiber))", Pc(nein).Zeile);
        // Gegenprobe: dieselbe Lage mit „ja“ (und gemessen nicht langsamer) waehlt Vulkan
        Assert.Equal(GrafikwegArt.Vulkan, Pc(Ja, Schneller).Weg);
        Assert.Equal(GrafikwegArt.Vulkan, Mac(Ja, (1, 2)).Weg);
    }

    /// <summary>Ohne Ergebnis der Probe (sie laeuft erst 20 s nach dem Start) -> OpenGL.</summary>
    [Fact]
    public void OhneProbe_OpenGl()
    {
        Assert.Equal(new GrafikwegWahl(GrafikwegArt.OpenGl, "Vulkan-Probe noch ohne Ergebnis"), Pc([]));
        Assert.Equal(GrafikwegArt.OpenGl, Mac([], (1, 2)).Weg);
    }

    /// <summary>Mac: Probe ja, aber Vulkan langsamer -> OpenGL; Gegenprobe: gleich schnell oder schneller -> Vulkan.</summary>
    [Fact]
    public void Mac_ProbeJa_Langsamer_OpenGl()
    {
        var langsamer = Mac(Ja, (8.4, 8.3));
        Assert.Equal(GrafikwegArt.OpenGl, langsamer.Weg);
        Assert.Equal("Grafikweg: OpenGL (Grund: Vulkan-Probe ja, aber Vulkan langsamer (Vulkan 8.4 ms = 119 Bilder/s gegen OpenGL 8.3 ms = 120 Bilder/s))", langsamer.Zeile);
        Assert.Equal(GrafikwegArt.Vulkan, Mac(Ja, (8.3, 8.3)).Weg);
        var schneller = Mac(Ja, (6.0, 8.3));
        Assert.Equal(GrafikwegArt.Vulkan, schneller.Weg);
        Assert.Equal("Grafikweg: Vulkan (Grund: Vulkan-Probe ja und nicht langsamer (Vulkan 6.0 ms = 167 Bilder/s gegen OpenGL 8.3 ms = 120 Bilder/s))", schneller.Zeile);
    }

    /// <summary>Ohne gueltigen Vergleich -> OpenGL, seit A 1.53.1 auf allen Geraeten (vorher nur am Mac).</summary>
    [Fact]
    public void OhneVergleich_OpenGl_AlleGeraete()
    {
        Assert.Equal(GrafikwegArt.OpenGl, Mac(Ja, null).Weg);
        Assert.Equal(GrafikwegArt.OpenGl, Mac(Ja, (double.NaN, 8)).Weg);
        Assert.Equal(GrafikwegArt.OpenGl, Mac(Ja, (0, 8)).Weg);
        Assert.Equal(GrafikwegArt.OpenGl, Mac(Ja, (6, double.PositiveInfinity)).Weg);
        Assert.Equal(new GrafikwegWahl(GrafikwegArt.OpenGl, "Vulkan-Probe ja, Vergleich mit OpenGL noch nicht gemessen"), Pc(Ja));
        Assert.Equal(GrafikwegArt.OpenGl, Pc(Ja, (double.NaN, 8)).Weg);
        // Gegenprobe: mit gueltigem Vergleich (nicht langsamer) Vulkan
        Assert.Equal(GrafikwegArt.Vulkan, Pc(Ja, Schneller).Weg);
    }

    /// <summary>
    /// Weisung P12-702/703 (Nicos S24 Ultra, Adreno 750, 120 Hz, A 1.53.0): Vulkan-Probe ja und Dreieck richtig, aber mit Vulkan
    /// 57-66 Bilder/s (Abstand ~16,7 ms), mit OpenGL 107-120 (~8,3 ms). Der Fall muss OpenGL waehlen, Grund mit beiden Zeiten.
    /// Gegenprobe Stand A 1.53.0: ohne Vergleich ausserhalb des Mac waere es Vulkan gewesen.
    /// </summary>
    [Fact]
    public void S24_ProbeJaAberLangsamer_OpenGl()
    {
        string[] s24 = ["Vulkan-Probe: ja (Vulkan 1.3.284 zeichnet richtig)", "  Geraet: Adreno (TM) 750"];
        var wahl = Pc(s24, (16.7, 8.3));
        Assert.Equal(GrafikwegArt.OpenGl, wahl.Weg);
        Assert.Equal("Grafikweg: OpenGL (Grund: Vulkan-Probe ja, aber Vulkan langsamer (Vulkan 16.7 ms = 60 Bilder/s gegen OpenGL 8.3 ms = 120 Bilder/s))", wahl.Zeile);
        // Gegenprobe A 1.53.0: ausserhalb des Mac genuegte die Probe (so kam Nico zu Vulkan)
        Assert.Equal(GrafikwegArt.Vulkan, AlteRegelA1530(s24));
        // ein schnelleres Geraet behaelt Vulkan
        Assert.Equal(GrafikwegArt.Vulkan, Pc(s24, (8.2, 8.3)).Weg);
        // Quelltext: das Spiel misst auf allen Geraeten (nicht nur am Mac) und gibt den Vergleich in die Wahl
        var jetzt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "Vulkan", "ZeichenwegJetzt.cs"));
        Assert.DoesNotContain("IsMacOS())\n        {\n            return;", jetzt, StringComparison.Ordinal);
        Assert.Contains("var (vergleich, vulkanMessen) = Zeichenweg.Vergleich(gelesen);", jetzt, StringComparison.Ordinal);
        var messen = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.Vorladen.cs"));
        Assert.Contains("Vulkan.ZeichenwegJetzt.BildZeit(abstandMs, ZeichnetMitVulkan))", messen, StringComparison.Ordinal);
        // A 1.53.2 (Weisung P12-710): ist Vulkan gerade gemessen langsamer, schaltet die Flaeche sofort um (nicht erst beim
        // naechsten Betreten) und baut dazu den Ring neu (die Wahl liest dann den neuen Vergleich)
        Assert.Contains("Dispatcher.UIThread.Post(VulkanLangsamAus,", messen, StringComparison.Ordinal);
        var flaeche = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "GlFlaeche.cs"));
        var aus = flaeche[flaeche.IndexOf("protected void VulkanLangsamAus()", StringComparison.Ordinal)..];
        aus = aus[..aus.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("RingAbbauen(true);", aus, StringComparison.Ordinal);
        Assert.Contains("RequestNextFrameRendering();", aus, StringComparison.Ordinal);
        Assert.DoesNotContain("ZeichenwegJetzt.Fehler(", aus, StringComparison.Ordinal);
        Assert.Contains("if (!Zeichenweg.SofortAufOpenGl(vulkan, wert, o))", jetzt, StringComparison.Ordinal);
    }

    /// <summary>Die Regel bis A 1.53.0 (nur zur Gegenprobe): ausserhalb des Mac waehlte die Probe allein.</summary>
    private static GrafikwegArt AlteRegelA1530(IReadOnlyList<string> probe) =>
        probe.FirstOrDefault()?.StartsWith("Vulkan-Probe: ja", StringComparison.Ordinal) == true ? GrafikwegArt.Vulkan : GrafikwegArt.OpenGl;

    /// <summary>
    /// Nicos MacBook (Bericht A 1.51.0, fi-fehlerberichte 8c4179f): Probe nein, auch schonend nein, Absturz im Treiber abgefangen
    /// (Rueckgabe 6) -> OpenGL, der Grund nennt den Absturz. Ein „ja“ erst im schonenden Versuch zaehlt nicht.
    /// </summary>
    [Fact]
    public void NicosMacBook_OpenGl_MitGrund()
    {
        var erste = VulkanRegeln.OhneErgebnis("Vulkan-Probe", AbsturzFang.Rueckgabe, "Dreieck zeichnen und zuruecklesen").TrimEnd('\n');
        var schonend = VulkanRegeln.OhneErgebnis(VulkanRegeln.SchonendTitel, AbsturzFang.Rueckgabe, "Dreieck zeichnen und zuruecklesen").TrimEnd('\n');
        var wahl = Mac([erste, schonend], (1, 2));
        Assert.Equal(GrafikwegArt.OpenGl, wahl.Weg);
        Assert.StartsWith("Grafikweg: OpenGL (Grund: Vulkan-Probe: nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe 6;", wahl.Zeile, StringComparison.Ordinal);
        Assert.Equal(GrafikwegArt.OpenGl, Mac([erste, VulkanRegeln.SchonendTitel + ": ja (Dreieck gezeichnet)"], (1, 2)).Weg);
    }

    /// <summary>Notschalter nur am Mac: erzwingt OpenGL; Gegenprobe: ohne Schalter Vulkan, und an anderen Systemen wirkt er nicht.</summary>
    [Fact]
    public void MacNotschalter_OpenGl()
    {
        Assert.Equal("LERNPLATTFORM_MAC_OPENGL", Grafikweg.MacNotschalter);
        var wahl = Mac(Ja, (6, 8), notschalter: true);
        Assert.Equal(new GrafikwegWahl(GrafikwegArt.OpenGl, "Notschalter LERNPLATTFORM_MAC_OPENGL=1"), wahl);
        Assert.Equal(GrafikwegArt.Vulkan, Mac(Ja, (6, 8)).Weg);
        Assert.Equal(GrafikwegArt.Vulkan, Grafikweg.Waehlen(mac: false, notschalter: true, zeichnenEingebaut: true, Ja, (6, 8)).Weg);
    }

    /// <summary>
    /// Seit G4b (A 1.52.0) ist das Zeichnen ueber Vulkan eingebaut: Probe ja (und seit A 1.53.1 gemessen nicht langsamer) = Vulkan;
    /// Gegenprobe: mit zeichnenEingebaut = false bliebe es bei OpenGL und dem Grund „noch nicht eingebaut“.
    /// </summary>
    [Fact]
    public void SeitG4b_VulkanBeiProbeJa()
    {
        Assert.True(Grafikweg.ZeichnenEingebaut);
        var wahl = Grafikweg.Waehlen(mac: false, notschalter: false, Grafikweg.ZeichnenEingebaut, Ja, (6, 8));
        Assert.Equal("Grafikweg: Vulkan (Grund: Vulkan-Probe ja und nicht langsamer (Vulkan 6.0 ms = 167 Bilder/s gegen OpenGL 8.0 ms = 125 Bilder/s))", wahl.Zeile);
        Assert.Equal(GrafikwegArt.OpenGl, Grafikweg.Waehlen(mac: true, notschalter: false, Grafikweg.ZeichnenEingebaut, Ja, null).Weg);
        var ohne = Grafikweg.Waehlen(mac: false, notschalter: false, zeichnenEingebaut: false, Ja, null);
        Assert.Equal("Grafikweg: OpenGL (Grund: Vulkan-Probe ja, Zeichnen ueber Vulkan ist noch nicht eingebaut)", ohne.Zeile);
    }

    /// <summary>
    /// Der Bericht (spiel_bilder.log, „Bericht senden“) zeigt auf allen Geraeten zuerst die Zeile „Grafikweg: …“ aus dieser Wahl;
    /// die Oberflaeche ist kein Teil der Unit-Tests, darum am Quelltext.
    /// </summary>
    [Fact]
    public void Bericht_ZeigtGrafikweg()
    {
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "App.axaml.cs"));
        Assert.Contains("[Spiel.Vulkan.ZeichenwegJetzt.Zeile, Spiel.VulkanMessung.Grafikweg().Zeile, .. Spiel.VulkanMessung.Zeilen,", app, StringComparison.Ordinal);
        // A 1.53.1 (Weisung P12-697 Punkt 4): danach die Zeile „Shader-Variante: …“
        // B-08: danach die Zeilen „Netze je Shader-Teil: …“ und „Teilprobe …“
        Assert.Contains("Spiel.StadtFlaeche.ShaderZeile, Spiel.StadtFlaeche.TeileZeile, Spiel.StadtFlaeche.TeilprobeZeile];", app, StringComparison.Ordinal);
        var messung = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "VulkanMessung.cs"));
        // A 1.53.1 (Weisung P12-702): die Zeile im Bericht kommt aus derselben Automatik wie die Wahl (mit Vergleich, alle Geraete)
        // B-08 Punkt 3: mit OpenGL in den Optionen haengt die Zeile an, dass der Vergleich ruht (GrafikwegOptionTests)
        Assert.Contains("Core.Spiel.Probe.Grafikweg.MitOption(Vulkan.ZeichenwegJetzt.Automatik(), ", messung, StringComparison.Ordinal);
        var jetzt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "Vulkan", "ZeichenwegJetzt.cs"));
        Assert.Contains("Grafikweg.Waehlen(OperatingSystem.IsMacOS(), Environment.GetEnvironmentVariable(Grafikweg.MacNotschalter) == \"1\",", jetzt, StringComparison.Ordinal);
        // Lehre P12-628: die Probe abzuschalten ist keine Loesung; die Wahl liest nur ihr Ergebnis
        Assert.Contains("VulkanRegeln.Plan(OperatingSystem.IsWindows() || OperatingSystem.IsLinux())", messung, StringComparison.Ordinal);
    }
}
