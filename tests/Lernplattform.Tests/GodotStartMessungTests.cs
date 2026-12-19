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

    /// <summary>GU-17: Nicos Grenzen; knapp darunter gruen, knapp darueber rot (je Grenze eine Gegenprobe), fehlender Wert rot.</summary>
    [Fact]
    public void Grenzen_GU17_JeGrenzeRotUeberUndGruenDarunter()
    {
        StartMessung Mit(double stadt, double tafel, double hoechst, double mitte, string vorsatz = "")
        {
            var m = new StartMessung();
            m.Punkt(vorsatz + "Start bis Stadt gerechnet", stadt);
            m.Punkt(vorsatz + "Start bis erste Tafel", tafel);
            m.Bild("G", hoechst);
            m.Bild("G", mitte);
            m.Bild("G", mitte);
            return m;
        }
        var gut = Mit(2_000, 6_000, 400, 100);
        gut.GrenzenPruefen("", true, "G");
        Assert.True(gut.Gruen, string.Join(" | ", gut.Fehler));
        var faelle = new (StartMessung M, string Text)[]
        {
            (Mit(2_001, 6_000, 400, 100), "Grenze: Start bis Stadt gerechnet 2001 ms ueber 2000 ms"),
            (Mit(2_000, 6_001, 400, 100), "Grenze: Start bis erste Tafel 6001 ms ueber 6000 ms"),
            (Mit(2_000, 6_000, 400.2, 100), "Grenze: G hoechstes Einzelbild 400.2 ms ueber 400 ms"),
            (Mit(2_000, 6_000, 400, 100.2), "Grenze: G Mitte je Bild 100.2 ms ueber 100 ms"),
        };
        foreach (var (m, text) in faelle)
        {
            m.GrenzenPruefen("", true, "G");
            Assert.False(m.Gruen);
            Assert.Contains(text, m.Fehler);
        }
        // Testkarte: Vorsatz, ohne erste Tafel; fehlende Werte sind rot
        var tk = Mit(2_500, 99_999, 400, 100, "Testkarte: ");
        tk.GrenzenPruefen("Testkarte: ", false, "G");
        Assert.Equal(["Grenze: Testkarte: Start bis Stadt gerechnet 2500 ms ueber 2000 ms"], tk.Fehler);
        var leer = new StartMessung();
        leer.Punkt("etwas", 1);
        leer.GrenzenPruefen("", true, "G");
        Assert.Contains("Grenze: Messpunkt fehlt: Start bis Stadt gerechnet", leer.Fehler);
        Assert.Contains("Grenze: Bildreihe fehlt: G", leer.Fehler);
        // Gegenprobe des CI-Laufs (ein Hundertstel): alle vier rot
        var gp = Mit(671, 3_205, 236, 37);
        gp.GrenzenPruefen("", true, "G", faktor: 0.01);
        Assert.Equal(4, gp.Fehler.Count);
        // GU-23: Runde mit laufenden Pruefzeilen (Stadt frisch gerechnet): nur die Gehen-Grenzen zaehlen; Gegenprobe Gehen zu langsam
        var nurGehen = Mit(9_000, 15_000, 400, 100);
        nurGehen.GrenzenPruefen("", true, "G", nurGehen: true);
        Assert.True(nurGehen.Gruen, string.Join(" | ", nurGehen.Fehler));
        var nurGehenRot = Mit(9_000, 15_000, 401, 100);
        nurGehenRot.GrenzenPruefen("", true, "G", nurGehen: true);
        Assert.Equal(["Grenze: G hoechstes Einzelbild 401.0 ms ueber 400 ms"], nurGehenRot.Fehler);
    }
}
