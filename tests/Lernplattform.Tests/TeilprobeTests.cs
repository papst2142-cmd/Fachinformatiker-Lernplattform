using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung B-09 (2a): Teilprobe, GPU-Zeit je Teil einmal je Version, Zeile im Bericht. Abnahmesaetze: (1) Anteil = ganzes Bild
/// minus Bild ohne den Teil, nie negativ, Rest = ganz minus Anteile; (2) gemessen wird nur einmal je Version (die Datei einer
/// anderen Version zaehlt nicht); (3) die Netze des Teils fallen in der Probe weg, sonst nichts (Quelltext).
/// </summary>
public sealed class TeilprobeTests
{
    [Fact]
    public void Zeile_AnteileUndRest()
    {
        var z = Teilprobe.Zeile("A 1.53.3", 1440, 900, 32.0, 20.0, 26.5, 30.0);
        Assert.Equal("Teilprobe (GPU-Zeit je Teil, A 1.53.3, 1440x900): ganzes Bild 32.0 ms; Anteil Boden 12.0, Häuser 5.5, Bäume 2.0, Rest 12.5 ms (kleinste aus 2)", z);
        // ohne Teil laenger als ganz (Schwankung): Anteil 0, nie negativ
        Assert.Contains("Anteil Boden 0.0,", Teilprobe.Zeile("A 1.53.3", 10, 10, 5.0, 5.4, 5.0, 5.0), StringComparison.Ordinal);
    }

    [Fact]
    public void EinmalJeVersion()
    {
        var inhalt = Teilprobe.Inhalt("A 1.53.3", "Teilprobe x");
        Assert.Equal("Teilprobe x", Teilprobe.Gespeichert(inhalt, "A 1.53.3"));
        // Gegenprobe: andere Version misst neu
        Assert.Null(Teilprobe.Gespeichert(inhalt, "A 1.53.4"));
        Assert.Null(Teilprobe.Gespeichert(null, "A 1.53.3"));
        Assert.Null(Teilprobe.Gespeichert("Version A 1.53.3\n", "A 1.53.3"));
    }

    [Fact]
    public void Probe_LaesstNurDenTeilWeg()
    {
        var spiel = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");
        var netze = File.ReadAllText(Path.Combine(spiel, "StadtFlaeche.Netze.cs"));
        Assert.Contains("if (TeilprobeWeg(netz.Teil))", netze, StringComparison.Ordinal);
        Assert.Contains("if (TeilprobeWeg(teil))", netze, StringComparison.Ordinal);
        Assert.Contains("if (TeilprobeWeg(netz.Teil))", File.ReadAllText(Path.Combine(spiel, "StadtFlaeche.Instanzen.cs")), StringComparison.Ordinal);
        var probe = File.ReadAllText(Path.Combine(spiel, "StadtFlaeche.Teilprobe.cs"));
        // nur der Teil (1 Boden, 2 Haus, 3 Baum), nie das volle Programm (0)
        Assert.Contains("private bool TeilprobeWeg(ShaderTeil teil) => _teilprobeOhne > 0 && (int)teil == _teilprobeOhne;", probe, StringComparison.Ordinal);
        // nur in den eigenen Bildspeicher (das gezeigte Bild bleibt), danach zurueck auf das Ziel
        Assert.Contains("binden(GlFramebuffer, _bildFb);", probe, StringComparison.Ordinal);
        Assert.Contains("binden(GlFramebuffer, _zielFb);", probe, StringComparison.Ordinal);
        // nach allen Zaehlern des Bilds (die D1-Zaehlung des Start-Tests bleibt gleich)
        var zeichnen = File.ReadAllText(Path.Combine(spiel, "StadtFlaeche.Zeichnen.cs"));
        Assert.True(zeichnen.IndexOf("TeilprobeNachBild(gl);", StringComparison.Ordinal) > zeichnen.IndexOf("LetzteStadtAufrufe = _festAufrufe;", StringComparison.Ordinal));
    }

    /// <summary>
    /// Sammelliste 529 (Lenovo A 1.53.3: Anteile Boden/Haeuser/Baeume je 0.0 ms, Rest 158.6 ms): jede Messung zeichnet innerhalb
    /// ihrer Zeitabfrage fertig (glFinish vor glEndQuery); Kachel-Grafikkarten zeichnen sonst erst beim Abschicken. Die echten
    /// Anteile (llvmpipe mit Texturen, Foto-Werkzeug) stehen in Meldung B-16.
    /// </summary>
    [Fact]
    public void JedeMessung_FertigInnerhalbDerAbfrage()
    {
        var probe = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.Teilprobe.cs"));
        var schleife = probe[probe.IndexOf("beginn(GlTimeElapsed,", StringComparison.Ordinal)..];
        schleife = schleife[..(schleife.IndexOf("ende(GlTimeElapsed);", StringComparison.Ordinal) + 1)];
        Assert.Contains("SzeneZeichnen(_glSchicht!, _lage);", schleife, StringComparison.Ordinal);
        Assert.True(schleife.IndexOf("fertig();", StringComparison.Ordinal) > schleife.IndexOf("SzeneZeichnen(", StringComparison.Ordinal),
            "glFinish muss zwischen Zeichnen und Ende der Zeitabfrage stehen");
        // glFinish nur in der Schleife (vor dem Zeichnen: das Loeschen zaehlt nicht mit; vor dem Ende der Abfrage); A 1.53.3 rief es
        // einmal nach allen Abfragen, das ist entfallen
        var schleifeGanz = probe[probe.IndexOf("for (var runde = 0;", StringComparison.Ordinal)..probe.IndexOf("finally", StringComparison.Ordinal)];
        Assert.Equal(2, schleifeGanz.Split("fertig();").Length - 1);
        Assert.Equal(2, probe.Split("fertig();").Length - 1);
        // dazu die Wandzeit bis glFinish als zweite Messung derselben Bilder
        Assert.Contains("Teilprobe.WandAnhang(wand[0], wand[1], wand[2], wand[3])", probe, StringComparison.Ordinal);
    }

    [Fact]
    public void WandAnhang_AnteileUndRest()
    {
        Assert.Equal("; Wandzeit bis glFinish: ganzes Bild 40.0 ms; Anteil Boden 10.0, Häuser 6.0, Bäume 4.0, Rest 20.0 ms",
            Teilprobe.WandAnhang(40.0, 30.0, 34.0, 36.0));
        Assert.Contains("Anteil Boden 0.0,", Teilprobe.WandAnhang(5.0, 5.4, 5.0, 5.0), StringComparison.Ordinal);
    }
}
