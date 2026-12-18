using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>Umstieg Godot (L11): Logik des Godot-Start-Tests (Messpunkte, Bildreihen, Layoutpruefung der Tafel) mit Gegenproben.</summary>
public sealed class GodotStartMessungTests
{
    private static StartMessung.Teil Text(string t, float x0, float x1, float rahmen1 = 700, float breite = 0) =>
        new("Text", t, x0, 100, x1, 120, 20, rahmen1, breite);

    [Fact]
    public void Layout_ImRahmen_OhneFunde()
    {
        var m = new StartMessung();
        m.Punkt("Tafel Uebersicht", 120);
        Assert.Empty(m.Layout("Uebersicht", [Text("Konto", 20, 120, breite: 80), Text("Rand", 600, 700.4f)], null));
        Assert.True(m.Gruen);
        Assert.Contains("MESSPUNKT Tafel Uebersicht: 120 ms", m.Bericht(), StringComparison.Ordinal);
        Assert.EndsWith("STARTMESSUNG gruen\n", m.Bericht(), StringComparison.Ordinal);
    }

    [Fact]
    public void Layout_Gegenproben_RagtUeberRand_Abgeschnitten_UnterLeiste()
    {
        var m = new StartMessung();
        m.Punkt("x", 1);
        // ragt rechts 1 Punkt ueber den Rand (mehr als die Toleranz 0,5)
        Assert.Single(m.Layout("A", [Text("zu breit", 600, 701)], null));
        // Text ohne Umbruch braucht mehr Breite als das Teil
        Assert.Single(m.Layout("B", [Text("abgeschnitten", 20, 100, breite: 110)], null));
        // Text unter der Scrollleiste (Leiste 690..700, Text bis 695)
        Assert.Single(m.Layout("C", [Text("unter Leiste", 600, 695)], (690, 0, 700, 800)));
        // leerer Text unter der Leiste zaehlt nicht
        Assert.Empty(m.Layout("D", [Text("", 600, 695)], (690, 0, 700, 800)));
        Assert.Equal(3, m.Fehler.Count);
        Assert.False(m.Gruen);
        Assert.Contains("FEHLER: Layout A: Text 'zu breit' ragt ueber den Rand", m.Bericht(), StringComparison.Ordinal);
        Assert.EndsWith("STARTMESSUNG rot\n", m.Bericht(), StringComparison.Ordinal);
    }

    [Fact]
    public void Ohne_Messpunkt_Oder_MitUngueltigemWert_Rot()
    {
        Assert.False(new StartMessung().Gruen);
        var m = new StartMessung();
        m.Punkt("a", double.NaN);
        Assert.False(m.Gruen);
        Assert.Single(m.Fehler);
    }

    [Fact]
    public void Bildreihe_Median_95_Hoechstwert()
    {
        var m = new StartMessung();
        for (var i = 1; i <= 100; i++)
        {
            m.Bild("Gehen", i);
        }
        var r = m.Reihe("Gehen")!.Value;
        Assert.Equal((100, 51.0, 95.0, 100.0), r);
        Assert.Null(m.Reihe("fehlt"));
        Assert.Contains("BILDREIHE Gehen: 100 Bilder, Median 51.0 ms, 95 % 95.0 ms, Hoechstwert 100.0 ms", m.Bericht(), StringComparison.Ordinal);
    }
}
