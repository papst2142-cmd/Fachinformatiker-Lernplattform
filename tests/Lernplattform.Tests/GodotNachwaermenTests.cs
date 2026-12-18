namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-25 F2 = a, Spitze Stadt 1 Messung 1): Quelltext-Pruefung des Nachwaermens nach der ersten Tafel
/// (<c>Haupt.Nachwaermen.cs</c>): Durchsicht-Varianten bei 100 %, mit Anpassung jedes Programm bei 75 % (der Aufloesung, auf die die
/// Anpassung senkt), je Bild genau ein Programm, unsichtbar in einer eigenen kleinen Ansicht; dazu das gemeinsame Shader-Objekt fuer
/// Bewegtes und Instanz-Saetze und die Pruefung im Start-Test. Die Zeiten belegt der Start-Test (startmessung.sh).
/// </summary>
public sealed class GodotNachwaermenTests
{
    private static string Lesen(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, pfad));

    private const string Ordner = "src/Lernplattform.Godot/src/";

    [Fact]
    public void Nachwaermen_LaeuftJeBild_NachDemVorwaermSchritt()
    {
        var h = Lesen(Ordner + "Haupt.cs");
        var vor = h.IndexOf("VorwaermSchritt();", StringComparison.Ordinal);
        var nach = h.IndexOf("NachwaermSchritt();", StringComparison.Ordinal);
        Assert.True(vor > 0 && nach > vor, "NachwaermSchritt muss je Bild nach VorwaermSchritt laufen");
        var n = Lesen(Ordner + "Haupt.Nachwaermen.cs");
        // erst wenn vorgewaermt ist und das Spiel laeuft (nach der ersten Tafel, nicht in "Start bis erste Tafel")
        Assert.Contains("if (_nachwaermFertig || _vorwaermen >= 0 || _d is null || _netzKnoten is null || !_anpassungGeprueft)", n, StringComparison.Ordinal);
        // je Bild genau ein Programm
        Assert.Contains("var (material, art, skala) = _nachwaermListe[_nachwaermNr++];", n, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(n, @"_nachwaermNr\+\+"));
        // Gegenproben
        Assert.Contains("!Arg(\"--ohne-nachwaermen\")", n, StringComparison.Ordinal);
        Assert.Contains("VorwaermExtraAn", n, StringComparison.Ordinal);
    }

    [Fact]
    public void Nachwaermen_DurchsichtBei100_UndMitAnpassungAllesBei75()
    {
        var n = Lesen(Ordner + "Haupt.Nachwaermen.cs");
        Assert.Contains("private const float NachwaermSkala = 0.75f;", n, StringComparison.Ordinal);
        Assert.Contains("_nachwaermListe.Add((d, NachwaermArt.Netz, 1f));", n, StringComparison.Ordinal);
        Assert.Contains("foreach (var quelle in _stadtTeileMat.Distinct())", n, StringComparison.Ordinal);
        Assert.Contains("if (_anpassung.An)", n, StringComparison.Ordinal);
        Assert.Contains("_nachwaermListe.Add((m, art, NachwaermSkala));", n, StringComparison.Ordinal);
        Assert.Contains("foreach (var m in _materialien.ToList())", n, StringComparison.Ordinal);
        Assert.Contains("[ShaderFuer(true, t, true), ShaderFuer(true, t), _instanzTeile[t]]", n, StringComparison.Ordinal);
        Assert.Contains("InnenMaterial(0f)", n, StringComparison.Ordinal);
        Assert.Contains("InnenMaterial(1f)", n, StringComparison.Ordinal);
        // die Anpassung senkt nur auf 75 % (sonst waere die Fassung fuer eine andere Aufloesung noetig)
        var a = Lesen(Ordner + "Logik/AnpassungGodot.cs");
        Assert.Contains("75 % bei Last oder Waerme", a, StringComparison.Ordinal);
    }

    [Fact]
    public void Nachwaermen_Unsichtbar_EigeneAnsicht_HilfsnetzWeitUeberDerStadt()
    {
        var n = Lesen(Ordner + "Haupt.Nachwaermen.cs");
        Assert.Contains("new SubViewport", n, StringComparison.Ordinal);
        Assert.Contains("World3D = vp.World3D,", n, StringComparison.Ordinal);
        Assert.Contains("private const float NachwaermHoehe = 2000f;", n, StringComparison.Ordinal);
        Assert.Contains("Far = 60f", n, StringComparison.Ordinal);
        // keine Sichtbarkeit der Stadt umschalten (Spielbild unveraendert)
        Assert.DoesNotContain(".Visible = ", n, StringComparison.Ordinal);
        Assert.Contains("_nachwaermAnsicht?.QueueFree();", n, StringComparison.Ordinal);
    }

    [Fact]
    public void BewegtFest_TeiltDasShaderObjekt_WennDerTextGleichIst()
    {
        var s = Lesen("src/Lernplattform.GodotEngine/StadtBild.Sparen.cs");
        Assert.Contains("_bewegtFest[1][t] = Gleich(FestShader(_instanzTeile[t], texAn, false, true, false), _instanzFest[1][t]);", s, StringComparison.Ordinal);
        Assert.Contains("_bewegtFest[0][t] = Gleich(FestShader(_instanzTeile[t], texAn, false, false, false), _instanzFest[0][t]);", s, StringComparison.Ordinal);
        Assert.Contains("private static Shader Gleich(Shader neu, Shader vorhanden) => string.Equals(neu.Code, vorhanden.Code, StringComparison.Ordinal) ? vorhanden : neu;", s, StringComparison.Ordinal);
        // die Instanz-Fassungen muessen vorher stehen
        Assert.True(s.IndexOf("_instanzFest[0][t] = FestShader(", StringComparison.Ordinal) < s.IndexOf("_bewegtFest[0][t] = Gleich(", StringComparison.Ordinal));
    }

    [Fact]
    public void StartTest_VerlangtNachwaermen_UndVorherOhne()
    {
        var s = Lesen("werkzeuge/godot/startmessung.sh");
        Assert.Contains("for f in messung messung2 messung3 pruefzeilen; do", s, StringComparison.Ordinal);
        Assert.Contains("echo \"FEHLER: Nachwaermen in Runde $f nicht gelaufen\"; ok=0; continue", s, StringComparison.Ordinal);
        Assert.Contains("grep -aq \"^GPBERICHT nachwaermen fertig\" \"$aus/vorher.log\" 2>/dev/null && { echo \"FEHLER: Runde vorher mit Nachwaermen (Gegenprobe wirkt nicht)\"; ok=0; }", s, StringComparison.Ordinal);
        var n = Lesen(Ordner + "Haupt.Nachwaermen.cs");
        Assert.Contains("$\"GPBERICHT nachwaermen fertig programme=", n, StringComparison.Ordinal);
    }
}
