using System.Text.Json.Nodes;
using Lernplattform.Core.Design;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Optionen &gt; „Probe: Lernen in Godot (Messung)“ gibt dem Godot-Teil in der
/// Uebergabe die Farbwelt der App mit (lern_probe). Abnahmesaetze: (1) ohne Probe steht nichts in der Datei und das Spiel startet
/// wie immer; (2) mit Probe kommt die Farbwelt unveraendert an; (3) die Farbwelt "darstellung|grundfarbe|hintergrund" ergibt in
/// Godot dieselben Farben wie in der App (gleicher Core, gleiche Rechnung).
/// </summary>
public sealed class GodotLernProbeTests
{
    [Fact]
    public void Uebergabe_OhneProbe_NichtsInDerDatei()
    {
        var u = new Uebergabe("mittel", "2026-12-24", "Handy", "1.67.4");
        Assert.DoesNotContain("lern_probe", u.Json());
        Assert.Equal("", Uebergabe.Lesen(u.Json())!.LernProbe);
    }

    [Fact]
    public void Uebergabe_MitProbe_HinUndZurueck()
    {
        var farbwelt = string.Join("|", Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        var u = new Uebergabe("mittel", "2026-12-24", "Handy", "1.67.4") { LernProbe = farbwelt };
        var gelesen = Uebergabe.Lesen(u.Json())!;
        Assert.Equal(farbwelt, gelesen.LernProbe);
        Assert.False(gelesen.Anordnen);
    }

    [Theory]
    [InlineData("dunkel")]
    [InlineData("hell")]
    public void Farbwelt_AusDerUebergabe_GleichWieApp(string darstellung)
    {
        foreach (var g in Farbwelt.Grundfarben)
        {
            foreach (var h in Farbwelt.Hintergruende)
            {
                var text = string.Join("|", darstellung, g.Id, h.Id);
                var t = text.Split('|');
                Assert.Equal(Farbwelt.Berechne(darstellung, g.Id, h.Id).Hell, Farbwelt.Berechne(t[0], t[1], t[2]).Hell);
                Assert.Equal(3, t.Length);
                Assert.DoesNotContain('|', g.Id + h.Id);
            }
        }
    }

    /// <summary>
    /// A 1.67.6 (Weisung EE-W8 A4, Messwerte gehen nie verloren): die Lern-Probe schreibt ihre Messzeile laufend neu. Abnahmesatz:
    /// je Lauf steht genau eine Zeile im Bericht (die neueste), fremde Zeilen bleiben unveraendert und in ihrer Reihenfolge, ein
    /// zweiter Lauf bekommt eine eigene Zeile, und die Grenze von <see cref="GodotStartLog.ZeilenMax"/> Zeilen gilt weiter.
    /// </summary>
    [Fact]
    public void StartLog_Ersetzen_EineZeileJeLauf()
    {
        using var temp = new TempOrdner();
        GodotStartLog.Anhaengen(temp.Pfad, "Start 1");
        GodotStartLog.Ersetzen(temp.Pfad, "\"lauf\":\"7\"", "Lern-Probe {\"lauf\":\"7\",\"stand\":\"laufend\",\"n\":1}");
        GodotStartLog.Anhaengen(temp.Pfad, "Start 2");
        GodotStartLog.Ersetzen(temp.Pfad, "\"lauf\":\"7\"", "Lern-Probe {\"lauf\":\"7\",\"stand\":\"laufend\",\"n\":2}");
        GodotStartLog.Ersetzen(temp.Pfad, "\"lauf\":\"7\"", "Lern-Probe {\"lauf\":\"7\",\"stand\":\"ende\",\"n\":3}\nmehr");
        GodotStartLog.Ersetzen(temp.Pfad, "\"lauf\":\"8\"", "Lern-Probe {\"lauf\":\"8\",\"stand\":\"laufend\"}");
        var zeilen = File.ReadAllLines(Path.Combine(temp.Pfad, GodotStartLog.DateiName));
        Assert.Equal(["Start 1", "Lern-Probe {\"lauf\":\"7\",\"stand\":\"ende\",\"n\":3} | mehr", "Start 2", "Lern-Probe {\"lauf\":\"8\",\"stand\":\"laufend\"}"], zeilen);
        for (var i = 0; i < GodotStartLog.ZeilenMax + 3; i++)
        {
            GodotStartLog.Ersetzen(temp.Pfad, "lauf " + i, "lauf " + i);
        }
        Assert.Equal(GodotStartLog.ZeilenMax, File.ReadAllLines(Path.Combine(temp.Pfad, GodotStartLog.DateiName)).Length);
    }

    /// <summary>
    /// A 1.67.6 (Weisung EE-W8 A5, Scrollen hakelt): Bildzeiten beim Bildlauf. Abnahmesatz: Bilder ohne Bildlauf zaehlen nicht,
    /// Bilder mitten im Bildlauf ohne Bewegung (Haenger) zaehlen als Stillstand, nach <see cref="RollMessung.NachlaufS"/> ohne
    /// Bewegung zaehlt nichts mehr; Mittel, Median, 95 %, Hoechstwert und die Zahl langer Bilder stimmen.
    /// </summary>
    [Fact]
    public void RollMessung_ZaehltNurBilderDesBildlaufs()
    {
        var m = new RollMessung();
        m.Bild(0, 0.016);   // erstes Bild: nur Lage merken
        for (var i = 0; i < 10; i++)
        {
            m.Bild(0, 0.016);   // kein Bildlauf
        }
        Assert.Equal(0, m.Bilder);
        var lage = 0;
        for (var i = 0; i < 18; i++)
        {
            lage += 10;
            m.Bild(lage, 0.016);
        }
        m.Bild(lage, 0.060);   // Haenger mitten im Bildlauf: zaehlt
        lage += 30;
        m.Bild(lage, 0.016);
        for (var i = 0; i < 20; i++)
        {
            m.Bild(lage, 0.016);   // Nachlauf 0,15 s: neun Bilder zaehlen noch
        }
        var zeile = new JsonObject();
        m.Eintragen(zeile);
        Assert.Equal(18 + 1 + 1 + 9, (int)zeile["rollen_bilder"]!);
        Assert.Equal(1 + 9, (int)zeile["rollen_stillstand"]!);
        Assert.Equal(18 * 10 + 30, (long)zeile["rollen_px"]!);
        Assert.Equal(30, (int)zeile["rollen_sprung_max_px"]!);
        Assert.Equal(60.0, (double)zeile["rollen_ms_max"]!);
        Assert.Equal(16.0, (double)zeile["rollen_ms_median"]!);
        Assert.Equal(1, (int)zeile["rollen_ueber_50ms"]!);
        Assert.Equal(1, (int)zeile["rollen_ueber_25ms"]!);
        var leer = new JsonObject();
        new RollMessung().Eintragen(leer);
        Assert.Equal(0, (int)leer["rollen_bilder"]!);
        Assert.False(leer.ContainsKey("rollen_ms_max"));
    }
}
