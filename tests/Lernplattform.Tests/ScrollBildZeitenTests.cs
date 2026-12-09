using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.53.1 (Weisung P12-696): Bildzeiten beim Scrollen ausserhalb des Spiels (lernteil_bilder.log) im Problembericht,
/// wie spiel_bilder.log im Spiel: Mitte/95 %/hoechster Abstand, Speicherbereinigungen und die langsamsten Bilder mit Ort.
/// </summary>
public class ScrollBildZeitenTests
{
    [Fact]
    public void Fenster_MitteHoechsterLangsamUndOrt()
    {
        var z = new ScrollBildZeiten { Kopf = "Skalierung 2" };
        // erstes Bild nach der Pause zaehlt nicht
        Assert.False(z.Bild(1.0, null, "FrageSeite", 0, 0, 0, 0));
        var t = 1.0;
        for (var i = 0; i < 18; i++)
        {
            t += 0.0167;
            z.Bild(t, 16.7, "FrageSeite", 0, 0, 0, 2048);
        }
        z.Bild(t + 0.05, 50.0, "FrageSeite", 1, 0, 0, 4096);
        z.Bild(t + 0.09, 40.0, "FrageSeite", 0, 0, 0, 1024);
        Assert.Equal(20, z.Gesamt);
        var text = z.Text();
        Assert.Contains("Skalierung 2\nBilder gesamt: 20\n", text, StringComparison.Ordinal);
        Assert.Contains("Scrollen FrageSeite: 20 Bilder, Abstand 16,7/50,0/50,0 ms, GC 1/0/0,", text, StringComparison.Ordinal);
        Assert.Contains(", 2 langsam", text, StringComparison.Ordinal);
        // langsamste zuerst, mit Ort und Speicherbereinigung
        var a = text.IndexOf("FrageSeite: 50,0 ms (GC 1/0/0, 4 KB)", StringComparison.Ordinal);
        var b = text.IndexOf("FrageSeite: 40,0 ms (GC 0/0/0, 1 KB)", StringComparison.Ordinal);
        Assert.True(a > 0 && b > a, text);
        // Kontrollfehler: ohne langsame Bilder keine Liste
        var ruhig = new ScrollBildZeiten();
        ruhig.Bild(1, 16.7, "X", 0, 0, 0, 0);
        Assert.DoesNotContain("Langsamste", ruhig.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void NeuesFensterNachZehnSekunden_UndDateiGrenze()
    {
        var z = new ScrollBildZeiten();
        z.Bild(0, 16, "A", 0, 0, 0, 0);
        Assert.True(z.Bild(ScrollBildZeiten.FensterSekunden + 1, 17, "B", 0, 0, 0, 0));
        var text = z.Text();
        Assert.Contains("00:00:00 Scrollen A: 1 Bilder", text, StringComparison.Ordinal);
        Assert.Contains("00:00:11 Scrollen B: 1 Bilder", text, StringComparison.Ordinal);
        for (var i = 2; i < 2000; i++)
        {
            z.Bild(i * (ScrollBildZeiten.FensterSekunden + 1), 30, "Lange", 0, 0, 0, 0);
        }
        var voll = z.Text();
        Assert.True(Encoding.UTF8.GetByteCount(voll) <= ScrollBildZeiten.DateiMax);
        // aelteste Fenster fallen weg, die neuesten bleiben
        Assert.DoesNotContain("Scrollen A:", voll, StringComparison.Ordinal);
        Assert.Contains("Bilder gesamt: 2000", voll, StringComparison.Ordinal);
    }

    [Fact]
    public void ImProblembericht_NurWennVorhanden()
    {
        using var temp = new TempOrdner();
        var ohne = Problembericht.Bauen(null, "A 1.53.1", "Handy", [], DateTime.Now, temp.Pfad, Path.Combine(temp.Pfad, "update.log"));
        Assert.DoesNotContain(ScrollBildZeiten.DateiName, ohne, StringComparison.Ordinal);
        var z = new ScrollBildZeiten();
        z.Bild(1, 16.7, "LernSeite", 0, 0, 0, 0);
        File.WriteAllText(Path.Combine(temp.Pfad, ScrollBildZeiten.DateiName), z.Text());
        var mit = Problembericht.Bauen(null, "A 1.53.1", "Handy", new JsonObject(), DateTime.Now, temp.Pfad, Path.Combine(temp.Pfad, "update.log"));
        Assert.Contains("--- lernteil_bilder.log ---\nBildzeiten beim Scrollen", mit, StringComparison.Ordinal);
    }

    /// <summary>
    /// Weisung L-49 (Plan B): langsame Bilder nennen, was im Oberflaechen-Faden dazwischen lief (Layout, Arbeit, Ereignisse);
    /// lange Arbeit steht ab 50 ms in einem eigenen Abschnitt, auch ohne Scrollen; die Zeile zum Bildtakt steht im Kopf.
    /// </summary>
    [Fact]
    public void LangsameBilderMitTeilen_UndLangeArbeit()
    {
        var z = new ScrollBildZeiten { Kopf = "Skalierung 1", Takt = "Taktgeber SleepLoopRenderTimer · Windows-Uhr: Takt 15,6 ms" };
        var stand = z.Stand;
        z.Bild(1, 16, "RechnerSeite", 0, 0, 0, 0);
        z.Bild(2, 80, "RechnerSeite", 0, 0, 0, 2048, "Layout 64 ms; Arbeit: Rechner-Karte raid");
        z.Bild(3, 30, "RechnerSeite", 0, 0, 0, 1024);
        Assert.True(z.Stand > stand);
        // Kontrollfehler: unter 50 ms keine lange Arbeit
        Assert.False(z.Arbeit(2, "Notizblock Liste", ScrollBildZeiten.ArbeitAbMs - 1));
        var ohne = z.Text();
        Assert.DoesNotContain("Längste Arbeit", ohne, StringComparison.Ordinal);
        Assert.True(z.Arbeit(4, "Vorbauen calc bauen", 120));
        Assert.True(z.Arbeit(5, "Notizblock aufbauen", 60));
        var text = z.Text();
        Assert.Contains("Skalierung 1\nTaktgeber SleepLoopRenderTimer · Windows-Uhr: Takt 15,6 ms\nBilder gesamt: 3\n", text, StringComparison.Ordinal);
        Assert.Contains("  00:00:02 RechnerSeite: 80,0 ms (GC 0/0/0, 2 KB; Layout 64 ms; Arbeit: Rechner-Karte raid)", text, StringComparison.Ordinal);
        // ohne Teile wie bisher
        Assert.Contains("  00:00:03 RechnerSeite: 30,0 ms (GC 0/0/0, 1 KB)\n", text, StringComparison.Ordinal);
        var a = text.IndexOf("Längste Arbeit im Oberflächen-Faden (über 50 ms, auch ohne Scrollen):", StringComparison.Ordinal);
        var b = text.IndexOf("  00:00:04 Vorbauen calc bauen: 120,0 ms", StringComparison.Ordinal);
        var c = text.IndexOf("  00:00:05 Notizblock aufbauen: 60,0 ms", StringComparison.Ordinal);
        Assert.True(a > 0 && b > a && c > b, text);
        Assert.DoesNotContain("Notizblock Liste", text, StringComparison.Ordinal);
        // hoechstens LangsamHoechstens lange Arbeiten, die laengsten bleiben
        for (var i = 0; i < 30; i++)
        {
            z.Arbeit(10 + i, "Stueck " + i, 51);
        }
        var voll = z.Text();
        Assert.Contains("Vorbauen calc bauen: 120,0 ms", voll, StringComparison.Ordinal);
        var abschnitt = voll[voll.IndexOf("Längste Arbeit", StringComparison.Ordinal)..].Split('\n').Skip(1).Where(l => l.Length > 0).ToList();
        Assert.Equal(ScrollBildZeiten.LangsamHoechstens, abschnitt.Count);
    }

    [Fact]
    public void WindowsUhrText()
    {
        Assert.Equal("Windows-Uhr: Takt 15,6 ms (möglich 0,5 bis 15,6 ms)", Hardware.WindowsUhrText((15.625, 15.625, 0.5)));
        Assert.Equal("", Hardware.WindowsUhrText(null));
        // ausserhalb von Windows weder Uhr noch Bildschirmliste
        if (!OperatingSystem.IsWindows())
        {
            Assert.Null(Hardware.WindowsUhr());
            Assert.Equal("", Hardware.WindowsBildschirmeText(IntPtr.Zero));
        }
    }

    /// <summary>
    /// Weisung L-49: die Teile messen wirklich (Quelltext): benannte Arbeit an den Stellen aus Meldung L-24, Layout im Bild,
    /// Vorbauen nur in Ruhe und in Stuecken, Notizblock und Karteikarten als benannte Arbeit, Bericht nach dem Bild.
    /// </summary>
    [Fact]
    public void App_MisstArbeitUndBautInStuecken()
    {
        string Lies(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, "src", "Lernplattform.App", .. teile]));
        var scroll = Lies("Programm", "ScrollMessung.cs");
        Assert.Contains("oben.LayoutUpdated += BeiLayout;", scroll, StringComparison.Ordinal);
        Assert.Contains("OberflaechenArbeit.Abholen(langsam)", scroll, StringComparison.Ordinal);
        Assert.Contains("Zeiten.Takt = TaktText(oben);", scroll, StringComparison.Ordinal);
        var haupt = Lies("Views", "MainView.axaml.cs");
        Assert.Contains("await Programm.Vorbauen.RuheAbwartenAsync();", haupt, StringComparison.Ordinal);
        Assert.Contains("optionen!.GruppeBauen()", haupt, StringComparison.Ordinal);
        Assert.Contains("rechner.Vorvermessen(teil, groesse);", haupt, StringComparison.Ordinal);
        Assert.Contains("Programm.OberflaechenArbeit.Ereignis(", haupt, StringComparison.Ordinal);
        var notiz = Lies("Views", "NotizblockSeite.cs");
        Assert.Contains("OberflaechenArbeit.Messen(\"Notizblock aufbauen\")", notiz, StringComparison.Ordinal);
        // Weisung L-55: Liste, Uebersicht und Liste fuer den Suchtext rechnet der Hintergrund, nicht der Oberflaechen-Faden
        Assert.Contains("new Vorab(notiz.Eintraege(b), notiz.Uebersicht(b), notiz.Eintraege(b, FragenStatus.Alle))", notiz, StringComparison.Ordinal);
        Assert.Contains("foreach (var eintrag in vorab.Alle)", notiz, StringComparison.Ordinal);
        Assert.DoesNotContain("var alle = _notiz.Eintraege(buch, FragenStatus.Alle);", notiz, StringComparison.Ordinal);
        Assert.Contains("OberflaechenArbeit.Messen(\"Dashboard aufbauen\")", Lies("Views", "DashboardSeite.cs"), StringComparison.Ordinal);
        var karten = Lies("Views", "KarteikartenSeite.cs");
        Assert.Contains("OberflaechenArbeit.Messen(\"Karteikarten aufbauen\")", karten, StringComparison.Ordinal);
        var diagnose = Lies("Views", "DiagnoseTeil.cs");
        Assert.Contains("await OberflaechenArbeit.NachDemBildAsync(_bericht);", diagnose, StringComparison.Ordinal);
        Assert.Contains("OberflaechenArbeit.Messen(\"Problembericht ins Textfeld\")", diagnose, StringComparison.Ordinal);
    }

    /// <summary>Die App misst wirklich: Klassen-Handler auf ScrollChanged, Start beim Programmstart, Datei im Bericht-Schluessel.</summary>
    [Fact]
    public void App_MisstBeimScrollen()
    {
        string Lies(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, "src", "Lernplattform.App", .. teile]));
        Assert.Contains("ScrollViewer.ScrollChangedEvent.AddClassHandler<ScrollViewer>(", Lies("Programm", "ScrollMessung.cs"), StringComparison.Ordinal);
        Assert.Contains("RequestAnimationFrame(", Lies("Programm", "ScrollMessung.cs"), StringComparison.Ordinal);
        Assert.Contains("Programm.ScrollMessung.Einschalten();", Lies("App.axaml.cs"), StringComparison.Ordinal);
        Assert.Contains("Path.Combine(ordner, ScrollBildZeiten.DateiName)", Lies("Views", "DiagnoseTeil.cs"), StringComparison.Ordinal);
    }
}
