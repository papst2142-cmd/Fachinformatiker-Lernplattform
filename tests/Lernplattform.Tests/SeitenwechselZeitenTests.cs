using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 545 (Weisung L-45 Punkt 3d): jeder Seitenwechsel steht im Problembericht mit der Zeit bis zum ersten Bild,
/// getrennt vom Scrollen, mit seinen Teilen (Bauen, Ersetzen, Aufrufe, Rest, Layout, Bild) und Speicherbereinigungen.
/// </summary>
public class SeitenwechselZeitenTests
{
    private static SeitenwechselZeiten.Wechsel W(string nach, bool erstes, double bild, string von = "dashboard") =>
        new(1, von, nach, erstes, Bauen: erstes ? 40 : 0, Ersetzen: 60, Aufrufe: 70, Zeige: 75, Layout: 90, Bild: bild,
            Gc0: 1, Gc1: 0, Gc2: 0, Bytes: 2048 * 1024, AlteSeite: "OptionenSeite");

    [Fact]
    public void Teile_SindDauernUndSummierenZurBildzeit()
    {
        var t = SeitenwechselZeiten.Teile(W("notebook", true, 120));
        // 40 + 20 + 10 + 5 + 15 + 30 = 120
        Assert.Equal("Bauen 40 + Ersetzen 20 (alte Seite OptionenSeite) + Aufrufe 10 + Rest 5 + Layout 15 + bis Bild 30; GC 1/0/0, 2048 KB", t);
    }

    [Fact]
    public void Teile_MitGcPause_NenntDiePause()
    {
        // Weisung L-60: die Zeit, in der die Speicherbereinigung alle Faeden anhielt, steht mit Namen in der Zeile;
        // Gegenprobe: ohne Angabe (-1, aeltere Messung) fehlt sie wie bisher
        var t = SeitenwechselZeiten.Teile(W("notebook", true, 120) with { GcPause = 12.4 });
        Assert.EndsWith("; GC 1/0/0, 2048 KB, Pause 12 ms", t);
        Assert.DoesNotContain("Pause", SeitenwechselZeiten.Teile(W("notebook", true, 120)));
    }

    [Fact]
    public void Teile_MitTaktUndElementen_TeiltBisBildAuf()
    {
        // Weisung L-65 (L-30): ab Ende des Zeigens (75) erster Bildtakt 95, letztes Layout im Takt 105, Bild 120:
        // Takt 20 + Layout im Takt 10 + Zeichnen 15 = Layout 15 + bis Bild 30; neu eingehaengte Seite mit Elementzahl.
        // Gegenprobe: ohne Angaben (aeltere Messung) bleibt die Zeile wie bisher
        var t = SeitenwechselZeiten.Teile(W("settings", false, 120) with { Takt = 95, LayoutLetztes = 105, Elemente = 4321 });
        Assert.Equal("Bauen 0 + Ersetzen 60 (alte Seite OptionenSeite), eingehaengt 4321 Elemente + Aufrufe 10 + Rest 5 + Layout 15"
            + " + bis Bild 30 (ab Zeigen: Takt 20, Layout im Takt 10, Zeichnen 15); GC 1/0/0, 2048 KB", t);
        var ohneLayout = SeitenwechselZeiten.Teile(W("settings", false, 120) with { Takt = 95 });
        Assert.Contains("(ab Zeigen: Takt 20, Layout im Takt 0, Zeichnen 25)", ohneLayout);
        var alt = SeitenwechselZeiten.Teile(W("settings", false, 120));
        Assert.DoesNotContain("Takt", alt);
        Assert.DoesNotContain("eingehaengt", alt);
    }

    [Fact]
    public void JeSeite_ErstesOeffnenUndLangsamsterGebauterWechsel()
    {
        var z = new SeitenwechselZeiten();
        z.Neu(W("notebook", true, 200));
        z.Neu(W("notebook", false, 50, "calc"));
        z.Neu(W("notebook", false, 90, "settings"));
        z.Neu(W("calc", true, 80));
        var zeilen = z.JeSeite();
        Assert.Equal(2, zeilen.Count);
        Assert.StartsWith("Seitenwechsel nach notebook: erstes Oeffnen 200 ms (Bauen 40", zeilen[0], StringComparison.Ordinal);
        Assert.Contains("gebaut 2x, Mittel 70 ms, hoechstens 90 ms von settings (", zeilen[0], StringComparison.Ordinal);
        Assert.StartsWith("Seitenwechsel nach calc: erstes Oeffnen 80 ms", zeilen[1], StringComparison.Ordinal);
        Assert.DoesNotContain("gebaut", zeilen[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Text_HoechstensDateiMax_NeuesteBleiben()
    {
        var z = new SeitenwechselZeiten { Kopf = "4 Kerne" };
        for (var i = 0; i < 500; i++)
        {
            z.Neu(W("seite" + (i % 30), i < 30, 10 + i));
        }
        var text = z.Text();
        Assert.True(Encoding.UTF8.GetByteCount(text) <= SeitenwechselZeiten.DateiMax);
        Assert.Contains("Wechsel gesamt: 500", text, StringComparison.Ordinal);
        Assert.Contains(": 509 ms (", text, StringComparison.Ordinal);   // der letzte Wechsel steht drin
        Assert.Contains("Seitenwechsel bis zum ersten Bild der neuen Seite (getrennt vom Scrollen", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ImProblembericht_NurWennVorhanden()
    {
        using var temp = new TempOrdner();
        var ohne = Problembericht.Bauen(null, "A 1.55.3", "Tablet", [], DateTime.Now, temp.Pfad, Path.Combine(temp.Pfad, "update.log"));
        Assert.DoesNotContain(SeitenwechselZeiten.DateiName, ohne, StringComparison.Ordinal);
        var z = new SeitenwechselZeiten();
        z.Neu(W("dashboard", true, 351, "learn"));
        File.WriteAllText(Path.Combine(temp.Pfad, SeitenwechselZeiten.DateiName), z.Text());
        var mit = Problembericht.Bauen(null, "A 1.55.3", "Tablet", new JsonObject(), DateTime.Now, temp.Pfad, Path.Combine(temp.Pfad, "update.log"));
        Assert.Contains("--- seitenwechsel.log ---\nSeitenwechsel bis zum ersten Bild", mit, StringComparison.Ordinal);
        Assert.Contains("learn -> dashboard (erstes Oeffnen): 351 ms", mit, StringComparison.Ordinal);
    }

    /// <summary>Die Datei schreibt die App nach jedem Wechsel: sie darf den Ordner-Abdruck nicht aendern (wie lernteil_bilder.log).</summary>
    [Fact]
    public void OrdnerAbdruck_ZaehltSeitenwechselNicht()
    {
        using var temp = new TempOrdner();
        File.WriteAllText(Path.Combine(temp.Pfad, "lernplattform.db"), "db");
        var vorher = OrdnerAbdruck.Abdruck(temp.Pfad);
        File.WriteAllText(Path.Combine(temp.Pfad, SeitenwechselZeiten.DateiName), "Wechsel gesamt: 1");
        Assert.Equal(vorher, OrdnerAbdruck.Abdruck(temp.Pfad));
        Directory.CreateDirectory(Path.Combine(temp.Pfad, "pakete"));
        File.WriteAllText(Path.Combine(temp.Pfad, "pakete", SeitenwechselZeiten.DateiName), "x");
        Assert.NotEqual(vorher, OrdnerAbdruck.Abdruck(temp.Pfad));
    }

    /// <summary>Die App misst wirklich: Beginn und Gezeigt um MainView.Zeige, Scroll-Messung laesst Wechsel-Bilder aus.</summary>
    [Fact]
    public void App_MisstJedenWechsel()
    {
        string Lies(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, "src", "Lernplattform.App", .. teile]));
        var main = Lies("Views", "MainView.axaml.cs");
        var beginn = main.IndexOf("Programm.SeitenwechselMessung.Beginn(", StringComparison.Ordinal);
        var zeige = main.IndexOf("Zeige(id);", beginn, StringComparison.Ordinal);
        var gezeigt = main.IndexOf("Programm.SeitenwechselMessung.Gezeigt(", zeige, StringComparison.Ordinal);
        Assert.True(beginn > 0 && zeige > beginn && gezeigt > zeige);
        Assert.Contains("SeitenwechselMessung.Laeuft ? null", Lies("Programm", "ScrollMessung.cs"), StringComparison.Ordinal);
        // die Anzeige in den Optionen baut den Bericht nicht bei jedem Seitenwechsel neu (Schluessel ohne seitenwechsel.log);
        // Kopieren und Senden bauen ihn frisch (BerichtText), dort steht die Datei immer drin
        var diagnose = Lies("Views", "DiagnoseTeil.cs");
        Assert.DoesNotContain("Path.Combine(ordner, SeitenwechselZeiten.DateiName)", diagnose, StringComparison.Ordinal);
        Assert.Contains("KopierenAsync(await Task.Run(BerichtText))", diagnose, StringComparison.Ordinal);
        Assert.Contains("Programm.SeitenwechselMessung.JeSeite()", Lies("Messung", "Messwerte.cs"), StringComparison.Ordinal);
    }
}
