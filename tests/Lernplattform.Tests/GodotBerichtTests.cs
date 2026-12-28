using Lernplattform.Core.Diagnose;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GP-50 (Nico 09.12.2026, Test von A 1.55.0): Fund 1 Fenster und Vollbild wie die App, Fund 4 Werte des Godot-Teils
/// im Problembericht (Format wie spiel_bilder.log, Test mit echtem Godot-Log), Fund 6 Zeiten je Abschnitt eines Starts.
/// In der Sammlung "Haenger", weil der Problembericht-Test den prozessweiten Haken <see cref="Problembericht.GodotZeilen"/> setzt.
/// </summary>
[Collection("Haenger")]
public class GodotBerichtTests
{
    private static string Testdaten(string name) =>
        Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "godot", name);

    // ---------------- Fund 1: Fenster und Vollbild ----------------

    /// <summary>Lage und Vollbild gehen ueber uebergabe.json an den Godot-Teil und kommen unveraendert zurueck.</summary>
    [Fact]
    public void Uebergabe_FensterUndVollbild_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-09", "PC", "1.55.2") { Vollbild = true, Fenster = new FensterLage(1920, 0, 2560, 1440) };
        var zurueck = Uebergabe.Lesen(u.Json());
        Assert.NotNull(zurueck);
        Assert.True(zurueck.Vollbild);
        Assert.Equal(new FensterLage(1920, 0, 2560, 1440), zurueck.Fenster);
        // alte Uebergabe ohne die Felder: Fenster wie bisher (kein Vollbild, keine Lage)
        var alt = Uebergabe.Lesen("""{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"1.55.0"}""");
        Assert.NotNull(alt);
        Assert.False(alt.Vollbild);
        Assert.Null(alt.Fenster);
    }

    /// <summary>Startargumente: Vollbild = Lage und --fullscreen; Fenster = Lage und Groesse des App-Fensters; ohne Lage nichts.</summary>
    [Fact]
    public void Startargumente_WieDieApp()
    {
        Assert.Equal(["--position", "1920,0", "--fullscreen"],
            FensterLage.Startargumente(new Uebergabe("mittel", "d", "PC", "v") { Vollbild = true, Fenster = new FensterLage(1920, 0, 2560, 1440) }));
        Assert.Equal(["--position", "100,80", "--resolution", "1280x800"],
            FensterLage.Startargumente(new Uebergabe("mittel", "d", "PC", "v") { Fenster = new FensterLage(100, 80, 1280, 800) }));
        Assert.Empty(FensterLage.Startargumente(new Uebergabe("mittel", "d", "PC", "v")));
        Assert.Empty(FensterLage.Startargumente(null));
    }

    /// <summary>Nicos PC hat drei Bildschirme: der Godot-Teil nimmt den Bildschirm, auf dem die Mitte des App-Fensters liegt.</summary>
    [Fact]
    public void Bildschirm_DreiSchirme_MitteEntscheidet()
    {
        FensterLage[] schirme = [new(0, 0, 1920, 1080), new(1920, 0, 2560, 1440), new(4480, 0, 1920, 1080)];
        Assert.Equal(1, new FensterLage(1920, 0, 2560, 1440).Bildschirm(schirme));
        Assert.Equal(2, new FensterLage(4600, 100, 1280, 800).Bildschirm(schirme));
        // Mitte ausserhalb aller Schirme: groesste Ueberschneidung
        Assert.Equal(0, new FensterLage(-1000, 100, 1600, 800).Bildschirm(schirme));
        Assert.Equal(-1, new FensterLage(-5000, -5000, 100, 100).Bildschirm(schirme));
        Assert.Null(FensterLage.Lesen("1,2,0,5"));
        Assert.Null(FensterLage.Lesen("kaputt"));
    }

    // ---------------- Fund 4: Bildzeiten des Godot-Teils ----------------

    /// <summary>Format wie spiel_bilder.log: je 10 s eine Zeile, Ruckler je Minute, GC; ein Ruckler = Bild einen Takt laenger als die Mitte.</summary>
    [Fact]
    public void BildLog_RucklerUndFormat()
    {
        var log = new GodotBildLog();
        log.Kopf.Add("Godot-Teil 4.6.3");
        var t = 0.0;
        for (var i = 0; i < 1300; i++)
        {
            // 60 Bilder je Sekunde, jedes 100. Bild doppelt so lang (= ein Ruckler)
            var abstand = i % 100 == 99 ? 33.4 : 16.7;
            t += abstand / 1000;
            log.Aufnehmen(t, abstand, 1, 4, 6, i == 500 ? 1 : 0, 0, 0, 1000, 16.7);
        }
        var text = log.Text();
        // Kopf (Godot-Version) vor den Probe-Zeilen und den Bildzeiten je 10 s
        Assert.InRange(text.IndexOf("Godot-Teil 4.6.3", StringComparison.Ordinal), 1, text.IndexOf("Ruckler je Minute:", StringComparison.Ordinal));
        Assert.Contains("Ruckler je Minute:", text, StringComparison.Ordinal);
        Assert.Contains("Speicherbereinigungen im ganzen Lauf (Stufe 0/1/2): 1/0/0", text, StringComparison.Ordinal);
        Assert.True(log.Ruckler >= 5, "Ruckler: " + log.Ruckler);
        Assert.InRange(log.RucklerJeMinute, 30, 40);
    }

    /// <summary>Nicht mehr als <see cref="GodotStartLog.ZeilenMax"/> Starts, die aeltesten fallen weg, eine Zeile je Start.</summary>
    [Fact]
    public void StartLog_HoechstensZeilenMax()
    {
        using var temp = new TempOrdner();
        for (var i = 0; i < GodotStartLog.ZeilenMax + 5; i++)
        {
            GodotStartLog.Anhaengen(temp.Pfad, "Start " + i + "\nzweite Zeile");
        }
        var zeilen = File.ReadAllLines(Path.Combine(temp.Pfad, GodotStartLog.DateiName));
        Assert.Equal(GodotStartLog.ZeilenMax, zeilen.Length);
        Assert.Equal("Start 5 | zweite Zeile", zeilen[0]);
        var z = new StartZeiten();
        z.Merken("bereit", 812.4);
        z.Merken("bereit", 900);
        z.Merken("erstes Stadtbild", 23456);
        Assert.Equal("bereit 812, erstes Stadtbild 23456", z.Zeile());
    }

    /// <summary>
    /// Test mit echtem Godot-Log (Start-Test des Godot-Teils, Linux, Xvfb): der Abschnitt "Godot-Teil" steht im Problembericht
    /// nach spiel_bilder.log, mit Grafikweg, Starts mit Zeiten je Abschnitt und den Bildzeiten; ohne Haken (G38) fehlt er.
    /// </summary>
    [Fact]
    public void Problembericht_GodotAbschnitt_MitEchtemLog()
    {
        using var temp = new TempOrdner();
        var ordner = Path.Combine(temp.Pfad, "godot");
        Directory.CreateDirectory(ordner);
        File.Copy(Testdaten("godot_bilder.log"), Path.Combine(ordner, GodotBildLog.DateiName));
        File.Copy(Testdaten("godot_start.log"), Path.Combine(ordner, GodotStartLog.DateiName));
        string Bericht() => Problembericht.Bauen(null, "A", "PC", [], new DateTime(2026, 12, 9, 8, 0, 0), temp.Pfad, Path.Combine(temp.Pfad, "update.log"));
        var vorher = Problembericht.GodotZeilen;
        try
        {
            Problembericht.GodotZeilen = null;
            Assert.DoesNotContain(Problembericht.GodotTitel, Bericht(), StringComparison.Ordinal);
            Problembericht.GodotZeilen = () => GodotBerichtTeil.Zeilen(ordner, "Grafikweg: OpenGL (gemessen)");
            var text = Bericht();
            var ab = text.IndexOf(Problembericht.GodotTitel, StringComparison.Ordinal);
            Assert.True(ab > 0);
            var teil = text[ab..];
            Assert.Contains("Grafikweg: OpenGL (gemessen)", teil, StringComparison.Ordinal);
            Assert.Contains("Starts des Godot-Teils", teil, StringComparison.Ordinal);
            Assert.Contains("erstes Stadtbild", teil, StringComparison.Ordinal);
            Assert.Contains("Godot 4.6.3", teil, StringComparison.Ordinal);
            Assert.Contains("Fenster:", teil, StringComparison.Ordinal);
            Assert.Contains("Ruckler je Minute:", teil, StringComparison.Ordinal);
            Assert.Contains("Speicherbereinigungen im ganzen Lauf", teil, StringComparison.Ordinal);
            Assert.Contains("Abstand", teil, StringComparison.Ordinal);
        }
        finally
        {
            Problembericht.GodotZeilen = vorher;
        }
        // ohne Ordner: nur die Grafikweg-Zeile, ohne Bildzeiten ein klarer Satz
        Assert.Equal(["x"], GodotBerichtTeil.Zeilen(Path.Combine(temp.Pfad, "fehlt"), "x"));
        using var leer = new TempOrdner();
        Assert.Contains(GodotBerichtTeil.Zeilen(leer.Pfad, "x"), z => z.StartsWith("Bildzeiten des Godot-Teils: noch keine", StringComparison.Ordinal));
    }

    // ---------------- GP-51 Punkt 4: nur der Release-Export wird ausgeliefert ----------------

    /// <summary>
    /// Nicos PC zeigte im Bild "(DEBUG)" nur, weil die Bau-Bilder mit dem Godot-Editor entstehen. Ausgeliefert wird nur der
    /// Release-Export (Titel ohne "(DEBUG)"): export.sh und der Godot-Lauf exportieren nur mit --export-release und laden nur
    /// Release-Vorlagen; der Godot-Teil meldet beim Start "BAU release", das prueft CI am Paket (Windows) und im Emulator.
    /// </summary>
    [Fact]
    public void Export_NurRelease()
    {
        string Lesen(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, .. teile]));
        var export = Lesen("werkzeuge", "godot", "export.sh");
        var lauf = Lesen(".github", "workflows", "godot_spiel.yml");
        foreach (var text in new[] { export, lauf })
        {
            Assert.Contains("--export-release", text, StringComparison.Ordinal);
            Assert.DoesNotContain("--export-debug", text, StringComparison.Ordinal);
            Assert.DoesNotContain("--export-pack", text, StringComparison.Ordinal);
        }
        Assert.DoesNotContain("_debug", string.Join("\n", export.Split('\n').Where(z => z.Contains("templates/", StringComparison.Ordinal))), StringComparison.Ordinal);
        Assert.Contains("^BAU release ", lauf, StringComparison.Ordinal);
        foreach (var skript in new[] { "emulator.sh", "programm_emulator.sh" })
        {
            Assert.Contains("set(bau) == {\"release\"}", Lesen("werkzeuge", "godot", skript), StringComparison.Ordinal);
        }
        Assert.Contains("\"BAU \" + BauArt()", Lesen("src", "Lernplattform.Godot", "src", "Haupt.Austausch.cs"), StringComparison.Ordinal);
    }
}
