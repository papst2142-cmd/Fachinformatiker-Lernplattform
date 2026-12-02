using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Welle Grafik G2a (A 1.44.0, Weisung P12-567, Nico 1a): ein Bild der 3D-Flaeche ist getrennt in Rechnen (Spiel-Lage, Kamera,
/// Darstellung; ohne Grafikkarte) und Zeichnen (nur aus der fertigen Lage, nur ueber die Zeichen-Schicht). Die Tests lesen den
/// Quelltext: im Rechnen kein GL, im Zeichnen kein direkter GL-Aufruf und kein Zugriff auf Spiel oder Flaeche, und das Bild ruft
/// die Teile in dieser Reihenfolge. Je Regel eine Gegenprobe mit dem Stueck, das sie verbietet.
/// </summary>
public class ZeichenSchichtTests
{
    private static string Spielordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");

    private static string Lies(string datei) => File.ReadAllText(Path.Combine(Spielordner, datei));

    /// <summary>Stellen mit Grafikkarte: GL-Zugang, GL-Aufruf, GL als Argument, GL-Konstanten, Netze laden.</summary>
    internal static List<string> GlStellen(string quelltext) =>
        [.. Regex.Matches(OhneKommentare(quelltext), @"GlInterface|Avalonia\.OpenGL|\bgl\.\w+|[(,]\s*gl\s*[,)]|GlConsts|GL_\w+|GlNetz\.Laden\w*")
            .Select(m => m.Value)];

    /// <summary>Stellen im Zeichnen-Teil, die nicht aus der Lage oder der Schicht kommen (Spiel, Kamera, Felder der Flaeche).</summary>
    internal static List<string> FremdeStellen(string quelltext) =>
        [.. Regex.Matches(OhneKommentare(quelltext), @"\b_\w+|\bAktuelleKamera\b|\bthis\b|\bspiel\b|\bkamera\b")
            .Select(m => m.Value)];

    private static string OhneKommentare(string quelltext) =>
        Regex.Replace(quelltext, @"//[^\n]*", "");

    [Fact]
    public void Rechnen_OhneGrafikkarte()
    {
        var stellen = GlStellen(Lies("StadtFlaeche.Rechnen.cs"));
        Assert.True(stellen.Count == 0, "Rechnen mit Grafikkarte: " + string.Join(", ", stellen));
        // Gegenprobe: so stand es vor G2a mitten im Rechnen (Uebergang fertig mit Freigeben)
        Assert.NotEmpty(GlStellen("if (u.Fertig) { UebergangAbschliessen(gl); }"));
        Assert.NotEmpty(GlStellen("_decke = (innen, GlNetz.Laden(gl, innen.IchHuelle()));"));
    }

    [Fact]
    public void Zeichnen_NurUeberDieSchicht_UndNurAusDerLage()
    {
        var quelle = Lies("StadtFlaeche.BildZeichnen.cs");
        var gl = GlStellen(quelle);
        Assert.True(gl.Count == 0, "Zeichnen ruft die Grafikkarte direkt: " + string.Join(", ", gl));
        var fremd = FremdeStellen(quelle);
        Assert.True(fremd.Count == 0, "Zeichnen liest ausser der Lage: " + string.Join(", ", fremd));
        Assert.Contains("IZeichenSchicht s, BildLage l", quelle, StringComparison.Ordinal);
        // Gegenproben: direkter GL-Aufruf und Spielzustand im Zeichnen
        Assert.NotEmpty(GlStellen("gl.Uniform1f(_ortDurch, 1f);"));
        Assert.NotEmpty(FremdeStellen("var blick = MathF.Atan2(_spiel.FigurX - person.X, _spiel.FigurZ - person.Z);"));
    }

    [Fact]
    public void Bild_RechnetErst_ZeichnetDann()
    {
        var quelle = OhneKommentare(Lies("StadtFlaeche.Zeichnen.cs"));
        var anfang = quelle.IndexOf("var nachLaden = _uhr.Elapsed.TotalSeconds;", StringComparison.Ordinal);
        var ende = quelle.IndexOf("LetzteZeichenaufrufe = _aufrufe;", StringComparison.Ordinal);
        Assert.True(anfang > 0 && ende > anfang);
        var teil = quelle[anfang..ende];
        int Stelle(string text)
        {
            var i = teil.IndexOf(text, StringComparison.Ordinal);
            Assert.True(i >= 0, "fehlt: " + text);
            return i;
        }
        var reihe = new[] { Stelle("SpielLageRechnen("), Stelle("KameraRechnen("), Stelle("DarstellungRechnen("), Stelle("BildZeichnen(") };
        Assert.Equal(reihe.Order(), reihe);
        // Welle Grafik G2b: Rechnen (vorn, Oberflaeche) endet vor dem Zeichnen (hinten, Zeichen-Strang); im Rechnen kein GL
        var hinten = Stelle("private void BildHinten(GlInterface gl, int fb)");
        Assert.True(Stelle("DarstellungRechnen(") < hinten && hinten < Stelle("BildZeichnen("));
        Assert.Empty(Regex.Matches(teil[..hinten], @"\bgl\b"));
        // zwischen Rechnen und Bild nur die Abfrage der Genauigkeit (erstes Bild) und die Uebergabe des GL-Zugangs an die Schicht
        var vorBild = teil[(hinten + "private void BildHinten(GlInterface gl, int fb)".Length)..Stelle("BildZeichnen(")];
        Assert.Equal(["gl", "gl"], Regex.Matches(vorBild, @"\bgl\b").Select(m => m.Value).ToList());
        Assert.Contains("GenauigkeitMelden(gl, fb);", vorBild, StringComparison.Ordinal);
        Assert.Contains("_glSchicht.Gl = gl;", vorBild, StringComparison.Ordinal);
    }

    [Fact]
    public void Schicht_HatJedeMethodeDerSchnittstelle()
    {
        var schnittstelle = Lies("StadtFlaeche.ZeichenSchicht.cs");
        var schicht = Lies("StadtFlaeche.GlSchicht.cs");
        var namen = Regex.Matches(schnittstelle, @"^\s+(?:void|GlNetz)\s+(\w+)\(", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
        Assert.True(namen.Count >= 25, "Schnittstelle zu klein: " + namen.Count);
        foreach (var name in namen)
        {
            Assert.Matches(new Regex(@"public\s+(?:void|GlNetz)\s+" + name + @"\("), schicht);
            // jede Methode der Schnittstelle wird im Zeichnen auch gerufen
            Assert.Contains("s." + name + "(", Lies("StadtFlaeche.BildZeichnen.cs"), StringComparison.Ordinal);
        }
    }
}
