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
        Assert.Contains("JedesProgramm(NachwaermSkala);", n, StringComparison.Ordinal);
        Assert.Contains("_nachwaermListe.Add((m, art, skala));", n, StringComparison.Ordinal);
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

    /// <summary>
    /// A 1.67.9 (Weisung GU-45br): die Durchsicht-Variante ohne discard liegt in Godots Durchgang fuer Durchsichtiges und hat keine
    /// Vorpass-Zeile; das Nachwaermen der Tiefen-Fassungen (A 1.66.1, GU-28 Punkt 1a, mit Begleiter) und der Wege ist entfallen.
    /// Die Durchsicht-Variante selbst wird weiter bei 100 % nachgewaermt; erst wenn alles Bewegte gebaut ist.
    /// </summary>
    [Fact]
    public void Nachwaermen_DurchsichtBei100_OhneTiefenFassungen()
    {
        var n = Lesen(Ordner + "Haupt.Nachwaermen.cs");
        Assert.Contains("_nachwaermListe.Add((d, NachwaermArt.Netz, 1f));", n, StringComparison.Ordinal);
        Assert.DoesNotContain("VorpassFuerDurchsicht", n, StringComparison.Ordinal);
        Assert.DoesNotContain("_nachwaermBegleiter", n, StringComparison.Ordinal);
        Assert.DoesNotContain("JedesProgramm(1f);", n, StringComparison.Ordinal);
        Assert.Contains("SzeneMaterialien(this, Fremd);", n, StringComparison.Ordinal);
        Assert.Contains("UseCustomData = daten, UseColors = daten", n, StringComparison.Ordinal);
        Assert.Contains("if (_nachwaermNr < 0 && _bewegtAufbau < BewegtTeile)", n, StringComparison.Ordinal);
    }

    /// <summary>A 1.66.1 (GU-28 Punkt 3): Start-Test-Schritt "Durchsicht" mit Grenzen, Runde wie am Lenovo und Gegenproben.</summary>
    [Fact]
    public void StartTest_Durchsicht_WieAmLenovo_MitGegenproben()
    {
        var p = Lesen(Ordner + "Haupt.DurchsichtProbe.cs");
        Assert.Contains("public const double DpErstesZuschlagMs = 100;", p, StringComparison.Ordinal);
        Assert.Contains("public const double DpMitFaktor = 1.25;", p, StringComparison.Ordinal);
        Assert.Contains("Grenze: Durchsicht erstes Bild", p, StringComparison.Ordinal);
        Assert.Contains("Grenze: Durchsicht Mitte mit", p, StringComparison.Ordinal);
        var m = Lesen(Ordner + "Haupt.StartMessung.cs");
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(m, "\\(\"Durchsicht\", SmDurchsichtStarten, SmDurchsichtFertig\\)").Count);
        var d = Lesen(Ordner + "Haupt.Durchsicht.cs");
        Assert.Contains("if (_durchErzwungen is { } erzwungen)", d, StringComparison.Ordinal);
        var s = Lesen("werkzeuge/godot/startmessung.sh");
        Assert.Contains("printf '[rendering]\\n\\ndriver/depth_prepass/enable=false\\n' > \"$p/override.cfg\"", s, StringComparison.Ordinal);
        Assert.Contains("mali durchsicht_mali --durchsicht-abstand\n", s, StringComparison.Ordinal);
        Assert.Contains("mali durchsicht_mali_gegenprobe --ohne-nachwaermen\n", s, StringComparison.Ordinal);
        Assert.Contains("mali durchsicht_mali_discard --durch-discard\n", s, StringComparison.Ordinal);
        Assert.Contains("grep -aqE \"^DURCHSICHT Weg ohne discard .*Treiber opengl3.*Vorpass aus\" \"$aus/$f.log\"", s, StringComparison.Ordinal);
        Assert.Contains("for f in startmessung startmessung2 startmessung3 pruefzeilen durchsicht_mali; do", s, StringComparison.Ordinal);
        Assert.Contains("\"Grenze: Durchsicht erstes Bild\" \"Grenze: Durchsicht Mitte mit\"; do", s, StringComparison.Ordinal);
        Assert.Contains("grep -q \"Grenze: Durchsicht erstes Bild\" \"$aus/durchsicht_mali_gegenprobe.txt\"", s, StringComparison.Ordinal);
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
