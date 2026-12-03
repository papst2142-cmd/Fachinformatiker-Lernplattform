using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 491 (Weisungen P12-515/P12-516, P12-548 Punkt 1): „Spiel betreten“ dauert auf Tablets 2 bis 6 s. Damit der
/// Testbericht zeigt, welcher Teil die Zeit braucht, steht im Kopf von spiel_bilder.log eine Zeile mit Teilzeiten je Schritt des
/// Blocks im Oberflaechen-Faden und dem groessten Stueck dort (nur Angabe). Seit A 1.41.0 endet der Messpunkt am ersten
/// Stadt-Bild nach dem Spielstand.
/// </summary>
public class SpielBetretenTeileTests
{
    private static readonly Messpunkte.BetretenZeiten Voll = new()
    {
        AmFenster = 12.2,
        GlBeginn = 40.4,
        GlMs = 220.6,
        Geladen = 900.2,
        TafelGebaut = 930,
        Einsetzen = 930.4,
        Eingesetzt = 970,
        Gezeigt = 990,
        Angeordnet = 1010,
        VorladenBeginn = 969.6,
        VorladenFertig = 1300,
        ErstesBild = 1319.6,
        GroesstesStueckMs = 45.4,
        GroesstesStueckAb = 950,
    };

    [Fact]
    public void Zeile_MitAllenTeilen()
    {
        Assert.Equal("Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster 12, OpenGL-Start 40 bis 261 (Shader und Grundnetze 221), "
            + "Spielstand geladen 900, Tafel gebaut 930, Einsetzen 930 bis 970, Tafel gezeigt 990, erste Anordnung 1010, Vorladen 970 bis 1300, "
            + "erstes Stadt-Bild 1320; groesstes Stueck im Oberflaechen-Faden 45 ms ab 950 (ohne Abschnitt)",
            Messpunkte.BetretenTeile(Voll));
        Assert.EndsWith("; ausgelassene Takte 3 seit 1320 ms", Messpunkte.BetretenTeile(Voll with { Systemwerte = "ausgelassene Takte 3 seit 1320 ms" }), StringComparison.Ordinal);
    }

    [Fact]
    public void Zeile_NenntAbschnittDesGroesstenStuecks()
    {
        // Welle Ruckeln 2 (Weisung P12-582 Punkt 1/8): das groesste Stueck sagt, in welchem Schritt es lag (A9+: 1017 ms ohne Angabe)
        Assert.EndsWith("groesstes Stueck im Oberflaechen-Faden 45 ms ab 950 (in Ortsliste)",
            Messpunkte.BetretenTeile(Voll with { GroesstesStueckIn = "Ortsliste" }), StringComparison.Ordinal);
        // ohne Stueck kein Zusatz (keine erfundene Angabe)
        Assert.EndsWith("groesstes Stueck im Oberflaechen-Faden ? ms ab ?",
            Messpunkte.BetretenTeile(Voll with { GroesstesStueckMs = null, GroesstesStueckAb = null, GroesstesStueckIn = "Ortsliste" }), StringComparison.Ordinal);
    }

    [Fact]
    public void Zeile_FehlendeTeile_MitGegenprobe()
    {
        // Spielstand noch nicht da, OpenGL unbekannt: die Zeile sagt es, statt eine Zahl zu erfinden
        Assert.Equal("Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster ?, OpenGL-Start ? bis ? (Shader und Grundnetze ?), "
            + "Spielstand geladen noch nicht, Tafel gebaut nein, Einsetzen ? bis ?, Tafel gezeigt nein, erste Anordnung nein, Vorladen ? bis ?, "
            + "erstes Stadt-Bild 5969; groesstes Stueck im Oberflaechen-Faden ? ms ab ?",
            Messpunkte.BetretenTeile(new() { ErstesBild = 5969 }));
        Assert.Contains("erstes Stadt-Bild ?", Messpunkte.BetretenTeile(Voll with { ErstesBild = double.NaN }), StringComparison.Ordinal);
        Assert.Contains("am Fenster ?", Messpunkte.BetretenTeile(Voll with { AmFenster = -1 }), StringComparison.Ordinal);
        Assert.DoesNotContain(";  ", Messpunkte.BetretenTeile(Voll with { Systemwerte = "" }), StringComparison.Ordinal);
        Assert.Equal(Messpunkte.BetretenTeile(Voll), Messpunkte.BetretenTeile(Voll with { Systemwerte = "" }));
    }

    [Fact]
    public void Zeile_SeiteVorDemStadtBildVerlassen()
    {
        // ganzer Start-Test (Fund A 1.41.0): die Layoutpruefung verliess das Spiel vor dem Stadt-Bild, der Wert lag bei 114869 ms
        Assert.EndsWith("; Seite vor dem Stadt-Bild verlassen bei 1200 (kein Messpunkt); ausgelassene Takte 3",
            Messpunkte.BetretenTeile(Voll with { Verlassen = 1199.6, Systemwerte = "ausgelassene Takte 3" }), StringComparison.Ordinal);
        Assert.DoesNotContain("verlassen", Messpunkte.BetretenTeile(Voll), StringComparison.Ordinal);
    }

    [Fact]
    public void Spielseite_KeinMesspunktNachVerlassen()
    {
        var seite = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.cs").ReplaceLineEndings("\n");
        var bedingung = seite.IndexOf("if (_betretenVerlassen == 0)", StringComparison.Ordinal);
        var messpunkt = seite.IndexOf("Punkt.SpielBetreten, ErstesBildMs.Value);", StringComparison.Ordinal);
        Assert.True(bedingung > 0 && messpunkt > bedingung && messpunkt - bedingung < 200, "Messpunkt nur ohne Verlassen");
        var abhaengen = seite.IndexOf("DetachedFromVisualTree += (_, _) =>", StringComparison.Ordinal);
        var merken = seite.IndexOf("if (ErstesBildMs is null && _betretenVerlassen == 0)", StringComparison.Ordinal);
        Assert.True(abhaengen > 0 && merken > abhaengen && merken - abhaengen < 400, "Abhaengen vor dem Stadt-Bild gemerkt");
        // Start-Test Teil spiel (A 1.41.0): kurzes Ab- und Anhaengen beim Neu-Einrichten von OpenGL (190 ms) ist kein Verlassen,
        // 114 s fern vom Spiel (ganzer Lauf) schon
        Assert.Contains("_abgehaengtAb = Stopwatch.GetTimestamp();", seite, StringComparison.Ordinal);
        Assert.Contains("Stopwatch.GetElapsedTime(_abgehaengtAb, _angehaengt).TotalMilliseconds > VerlassenAbMs", seite, StringComparison.Ordinal);
        Assert.Contains("public const double VerlassenAbMs = 1000;", seite, StringComparison.Ordinal);
        Assert.Contains("AmFenster = AbGebaut(_ersteMalAngehaengt),", seite, StringComparison.Ordinal);
        var w3 = Quelle("src", "Lernplattform.App", "Messung", "AutoMessung.P11W3.cs");
        Assert.Contains("if (!((Spiel.SpielSeite)seite).BetretenVerlassen)", w3, StringComparison.Ordinal);
    }

    private static string Quelle(params string[] teile)
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return File.ReadAllText(Path.Combine([ordner!.FullName, .. teile]));
    }

    [Fact]
    public void Spielseite_SchreibtDieZeileNachStadtBildUndTafel()
    {
        var seite = Quelle("src", "Lernplattform.App", "Spiel", "SpielSeite.cs").ReplaceLineEndings("\n");
        var messpunkt = seite.IndexOf("Punkt.SpielBetreten, ErstesBildMs.Value);", StringComparison.Ordinal);
        // Welle Ruckeln 2 (Weisung P12-582 Punkt 8): nach dem Messpunkt wird nur versucht abzuschliessen; geschrieben wird die Zeile
        // erst, wenn auch die Tafel steht (Tab 12 Pro: das erste Stadt-Bild kam mitten im Einsetzen, „bis ?“ und „Tafel gezeigt
        // nein“). Gegenprobe: die Zeile steht nicht mehr direkt am Messpunkt
        var abschliessen = seite.IndexOf("BetretenAbschliessen(false);", StringComparison.Ordinal);
        Assert.True(messpunkt > 0 && abschliessen > messpunkt && abschliessen - messpunkt < 200, "Abschliessen direkt nach dem Messpunkt");
        var methode = seite.IndexOf("private void BetretenAbschliessen(bool ende)", StringComparison.Ordinal);
        var teile = seite.IndexOf("Messpunkte.BetretenTeile(", StringComparison.Ordinal);
        var warten = seite.IndexOf("var fertig = !_mitTafel || _gezeigt != 0 || ende;", StringComparison.Ordinal);
        Assert.True(methode > 0 && warten > methode && teile > warten && teile - methode < 1500, "Zeile erst nach dem Warten auf die Tafel");
        Assert.True(teile - messpunkt > 600, "Gegenprobe: Zeile nicht mehr direkt am Messpunkt");
        var gezeigt = seite.IndexOf("_gezeigt = Stopwatch.GetTimestamp();\n        BetretenAbschliessen(true);", StringComparison.Ordinal);
        Assert.True(gezeigt > 0, "am Ende des Ladens abschliessen");
        Assert.Contains("public const double BetretenWartenMs = 15000;", seite, StringComparison.Ordinal);
        Assert.Contains("_spielDa = Stopwatch.GetTimestamp();", seite, StringComparison.Ordinal);
        // P12-548 Punkt 1: erst das Bild nach dem Spielstand und nicht das Himmel-Bild des Vorladens (Gegenprobe: die alte Bedingung
        // "if (ErstesBildMs is null)" allein zaehlte das Himmel-Bild, das an S24, PC und Mac vor dem Spielstand kam)
        var bedingung = seite.IndexOf("if (ErstesBildMs is null && _spielDa != 0 && !Flaeche.LaedtVor)", StringComparison.Ordinal);
        Assert.True(bedingung > 0 && messpunkt > bedingung && messpunkt - bedingung < 400, "Messpunkt nur am Stadt-Bild nach dem Spielstand");
        Assert.DoesNotContain("if (ErstesBildMs is null)\n", seite.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("Flaeche.BetretenZeile = teile;", seite, StringComparison.Ordinal);
    }

    [Fact]
    public void Kopf_BehaeltDieZeileBeiNeuemOpenGl()
    {
        // P12-548 Punkt 1 (Fund P12-338, Tab A9+): das Neu-Einrichten von OpenGL schreibt den Kopf neu; die Zeile muss darin bleiben
        var flaeche = Quelle("src", "Lernplattform.App", "Spiel", "StadtFlaeche.cs").ReplaceLineEndings("\n");
        var kopf = flaeche.IndexOf("Zeiten.Kopf = \"Grafik: \"", StringComparison.Ordinal);
        var zeile = flaeche.IndexOf("(BetretenZeile.Length > 0 ? \"\\n\" + BetretenZeile : \"\")", StringComparison.Ordinal);
        Assert.True(kopf > 0 && zeile > kopf && zeile - kopf < 600, "Kopf haengt die Zeile wieder an");
    }
}
