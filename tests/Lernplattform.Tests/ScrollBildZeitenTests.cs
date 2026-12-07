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
