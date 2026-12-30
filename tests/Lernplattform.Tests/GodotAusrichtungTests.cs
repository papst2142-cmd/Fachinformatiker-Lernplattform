using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.2 (Weisungen EE-W49/EE-W49a, Nico 29.12.2026 12:12/12:16; Ursache Meldung EE-34a, Waechter-Zusage Abschnitt 4).
/// Abnahmesaetze:
/// (1) Die Lernplattform laeuft am Handy wie bis A 1.67.x: sie folgt dem Geraet (hochgehalten Hochformat), Systemleisten sichtbar.
/// (2) Stadt und Arkade laufen quer im Vollbild; der Rueckweg gibt der Lernplattform ihre Ausrichtung zurueck (ohne Neustart der Szene).
/// (3) Tablet = wie der PC quer; das Werkzeug bleibt fest quer; der PC ist unveraendert.
/// (4) Kein Text und kein Knopf liegt unter der Kamera-Aussparung oder unter einer sichtbaren Systemleiste.
/// Gegenproben: der Stand bis A 1.68.1 (orientation=4, Vollbild fuer alles) wird rot; ein Knopf unter der Aussparung wird rot.
/// Am Geraet prueft dasselbe die Emulator-Probe werkzeuge/godot/handy_emulator.sh (Zeilen GERAET/AUSSPARUNG, dumpsys).
/// </summary>
public sealed class GodotAusrichtungTests
{
    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props")))
        {
            d = d.Parent;
        }
        return d!.FullName;
    }

    private static string Lies(params string[] teile) => File.ReadAllText(Path.Combine([Wurzel(), .. teile]));

    // Geraete wie in der Emulator-Probe: Galaxy S24 Ultra (FHD+ 1080 x 2340, 450 dpi = 384 x 832 Punkte), Lenovo TB311FU
    // (1280 x 800, Dichte 213 oder 240), Galaxy Tab A9+ (1920 x 1200, 240), kleines Handy (720 x 1600, 320)
    [Theory]
    [InlineData(1080, 2340, 450, false)]
    [InlineData(2340, 1080, 450, false)]
    [InlineData(720, 1600, 320, false)]
    [InlineData(1440, 3120, 600, false)]
    [InlineData(800, 1280, 213, true)]
    [InlineData(1280, 800, 240, true)]
    [InlineData(1200, 1920, 240, true)]
    public void Geraet_HandyOderTablet(int b, int h, int dpi, bool tablet)
    {
        Assert.Equal(tablet, GeraetAnsicht.IstTablet(b, h, dpi));
    }

    [Fact]
    public void Ausrichtung_JeBereich_WieDieAlteApp()
    {
        // alte App: Lernteil RequestedOrientation = Unspecified (-1), Spiel SensorLandscape (6)
        Assert.Equal(-1, GeraetAnsicht.Ausrichtung(Bereich.Lernen, tablet: false));
        Assert.Equal(6, GeraetAnsicht.Ausrichtung(Bereich.Spiel, tablet: false));
        Assert.Equal(6, GeraetAnsicht.Ausrichtung(Bereich.Lernen, tablet: true));
        Assert.Equal(6, GeraetAnsicht.Ausrichtung(Bereich.Spiel, tablet: true));
        // Leisten: im Spiel immer aus, in der Lernplattform nur mit dem Schalter "Vollbild"
        Assert.False(GeraetAnsicht.LeistenAus(Bereich.Lernen, vollbildSchalter: false));
        Assert.True(GeraetAnsicht.LeistenAus(Bereich.Lernen, vollbildSchalter: true));
        Assert.True(GeraetAnsicht.LeistenAus(Bereich.Spiel, vollbildSchalter: false));
    }

    /// <summary>Was project.godot und die Android-Presets am Start erlauben muessen (Lernplattform am Handy hoch, Leisten sichtbar).</summary>
    private static List<string> ProjektFehler(string projekt, string presets)
    {
        var fehler = new List<string>();
        var ausrichtung = projekt.Split('\n').FirstOrDefault(z => z.StartsWith("window/handheld/orientation=", StringComparison.Ordinal))?.Trim();
        if (ausrichtung != "window/handheld/orientation=6")
        {
            fehler.Add("Startausrichtung muss dem Geraet folgen (6), ist: " + (ausrichtung ?? "nicht gesetzt (Godot: quer)"));
        }
        if (projekt.Contains("window/size/mode.android=3", StringComparison.Ordinal) || projekt.Contains("window/size/mode.android=4", StringComparison.Ordinal))
        {
            fehler.Add("Vollbild fuer das ganze Programm am Handy (mode.android)");
        }
        if (presets.Contains("screen/immersive_mode=true", StringComparison.Ordinal))
        {
            fehler.Add("Android-Preset startet im Vollbild (immersive_mode=true)");
        }
        return fehler;
    }

    [Fact]
    public void Projekt_StartetNichtFestQuer_UndNichtImVollbild_MitGegenprobe()
    {
        var projekt = Lies("src", "Lernplattform.Godot", "project.godot");
        var presets = Lies("src", "Lernplattform.Godot", "export_presets.cfg");
        Assert.Empty(ProjektFehler(projekt, presets));
        // Gegenprobe: der Stand bis A 1.68.1 (Commit acf687e) faellt durch
        var alt = projekt.Replace("window/handheld/orientation=6", "window/handheld/orientation=4", StringComparison.Ordinal)
            .Replace("window/size/mode.android=0", "window/size/mode.android=3", StringComparison.Ordinal);
        var altPresets = presets.Replace("screen/immersive_mode=false", "screen/immersive_mode=true", StringComparison.Ordinal);
        Assert.Equal(3, ProjektFehler(alt, altPresets).Count);
    }

    [Fact]
    public void Werkzeug_BleibtFestQuer()
    {
        Assert.Contains("window/handheld/orientation=4", Lies("src", "Stadtbau.Godot", "project.godot"), StringComparison.Ordinal);
    }

    [Fact]
    public void Bereichswechsel_AnAllenStellen()
    {
        // Lernplattform beim Start, Stadt/Arkade beim Betreten und Verlassen (eine Stelle: SkalaFuer), Stadt auch ohne Lern-Start
        var start = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.cs");
        Assert.Contains("LernGeraet.Setzen(GodotTeil.Bereich.Lernen, this);", start, StringComparison.Ordinal);
        Assert.Contains("LernGeraet.Setzen(fremd ? GodotTeil.Bereich.Spiel : GodotTeil.Bereich.Lernen, this);", start, StringComparison.Ordinal);
        var stadt = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Stadt.cs");
        Assert.Contains("SkalaFuer(fremd: true)", stadt, StringComparison.Ordinal);
        Assert.Contains("SkalaFuer(fremd: false)", stadt, StringComparison.Ordinal);
        var arkade = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Arkade.cs");
        Assert.Contains("SkalaFuer(fremd: true)", arkade, StringComparison.Ordinal);
        Assert.Contains("SkalaFuer(fremd: false)", arkade, StringComparison.Ordinal);
        Assert.Contains("GodotLernen.LernGeraet.Setzen(GodotTeil.Bereich.Spiel, null);", Lies("src", "Lernplattform.Godot", "src", "Haupt.cs"), StringComparison.Ordinal);
        // die Ausrichtung kommt aus GeraetAnsicht (keine feste Zahl im Godot-Teil) und geht ueber das Plugin (UNSPECIFIED wie die alte App)
        var geraet = Lies("src", "Lernplattform.Godot", "Lernen", "LernGeraet.cs");
        Assert.Contains("GeraetAnsicht.Ausrichtung(bereich, Tablet)", geraet, StringComparison.Ordinal);
        Assert.Contains("Plugin?.Call(\"ausrichtung\", ausrichtung)", geraet, StringComparison.Ordinal);
        var java = Lies("src", "Lernplattform.Godot", "android_plugin", "java", "io", "github", "papst2142cmd", "lernplattform", "LernUpdate.java");
        Assert.Contains("a.setRequestedOrientation(wert)", java, StringComparison.Ordinal);
        Assert.Contains("public String flaeche()", java, StringComparison.Ordinal);
        // A 1.68.3 (EE-W51 Fund 1): durchscheinend je Bereich aus GeraetAnsicht, ueber das Plugin (Activity.setTranslucent)
        Assert.Contains("Plugin?.Call(\"durchscheinend\", GeraetAnsicht.Durchscheinend(bereich) && !Arg(LeistenAltGegenprobe))", geraet, StringComparison.Ordinal);
        // Lauf 52709745110 (DIAG): setTranslucent machte den Starter sichtbar, die Taskleiste zeichnete dann ihren hellen Grund
        Assert.DoesNotContain("a.setTranslucent(", java, StringComparison.Ordinal);
        Assert.DoesNotContain("PixelFormat.TRANSLUCENT)", java, StringComparison.Ordinal);
        // Lauf 52702738235 (DIAG): Godots Einsatz-Behandlung verhindert die Farb-Views des DecorView; der Fenstergrund zeichnet darum die
        // Leisten schwarz und den Rest weiss wie die alte App (nie leer: Ersatzgrund #1A1B21, nie durchsichtig: Starter scheint durch)
        Assert.Contains("w.setBackgroundDrawable(new LeistenGrund(w.getDecorView()));", java, StringComparison.Ordinal);
        Assert.Contains("WindowInsets.Type.statusBars()", java, StringComparison.Ordinal);
        Assert.Contains("WindowInsets.Type.navigationBars()", java, StringComparison.Ordinal);
        Assert.DoesNotContain("w.setBackgroundDrawable(null);", java, StringComparison.Ordinal);
        Assert.DoesNotContain("ColorDrawable(0x00000000)", java, StringComparison.Ordinal);
        Assert.Contains("w.setNavigationBarColor(0xFF000000);", java, StringComparison.Ordinal);
        Assert.Contains("w.setStatusBarColor(0xFF000000);", java, StringComparison.Ordinal);
        Assert.Contains("w.setBackgroundDrawable(_hintergrund);", java, StringComparison.Ordinal);
    }

    [Fact]
    public void Tastatur_ErreichtDenRahmen_InDerAppUndInDerSeitenProbe()
    {
        // EE-W51 Fund 2 (Lauf 52677209037): die Bildschirmtastatur wirkt nur ueber _lernSeite (LernRahmen.TastaturSetzen); die
        // Seiten-Probe und ein neu gebauter Rahmen (Schrift/Farbe) muessen dort stehen, sonst prueft die Probe einen anderen Weg als die App
        var start = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.cs");
        Assert.Contains("if (_lernSeite is LernRahmen rahmen)", start, StringComparison.Ordinal);
        Assert.Contains("rahmen.TastaturSetzen(hoehe / GetWindow().ContentScaleFactor);", start, StringComparison.Ordinal);
        var probe = start.IndexOf("SeitenProbe.Bauen(seitenId", StringComparison.Ordinal);
        Assert.True(probe > 0);
        var zuweisung = start.IndexOf("_lernSeite = rahmen;", probe, StringComparison.Ordinal);
        Assert.True(zuweisung > probe && zuweisung < start.IndexOf("AddChild(rahmen);", probe, StringComparison.Ordinal));
        var hauptweg = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Hauptweg.cs");
        Assert.Contains("_lernSeite = neu;", hauptweg, StringComparison.Ordinal);
        Assert.Contains("_tastatur = -1;", hauptweg, StringComparison.Ordinal);
    }

    [Fact]
    public void Tastatur_DecktZu_RahmenBleibtWieInDerAltenApp()
    {
        // EE-W51 Fund 2 (Lauf 52738716710, Tor UEBER_TASTATUR lenovo 4,62 %): die alte App verkleinert bei offener Bildschirmtastatur
        // nichts, die Tastatur deckt Seite und untere Leiste zu. Bis 35cc41c endete die Seite an der Oberkante der Tastatur
        // (Platzhalter), der Inhalt lief ueber und Godot zeigte am Tablet die Scrollleiste. Der Platzhalter wirkt nur noch in der
        // Gegenprobe --leiste-ueber-tastatur, die untere Leiste haengt nur am Aufbau (schmal), nie an der Tastatur
        var rahmen = Lies("src", "Lernplattform.Godot", "Lernen", "LernRahmen.cs");
        Assert.Contains("_tastaturPlatz.Visible = hoehe > 0 && LeisteUeberTastaturFuerGegenprobe;", rahmen, StringComparison.Ordinal);
        Assert.Contains("private void UntereLeisteSetzen() => _untereLeiste.Visible = !Breit;", rahmen, StringComparison.Ordinal);
        // keine zweite Stelle, die den Platzhalter einschaltet
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(rahmen, @"_tastaturPlatz\.Visible\s*="));
    }

    [Fact]
    public void Durchscheinend_NurInDerLernplattform_WieDieAlteApp()
    {
        Assert.True(GeraetAnsicht.Durchscheinend(Bereich.Lernen));
        Assert.False(GeraetAnsicht.Durchscheinend(Bereich.Spiel));
        // Bezug: die Activity der alten App ist ab Android 12 durchscheinend (Thema MyTheme.Main)
        var stil = Lies("src", "Lernplattform.Android", "Resources", "values-v31", "styles.xml");
        Assert.Contains("<item name=\"android:windowIsTranslucent\">true</item>", stil, StringComparison.Ordinal);
        Assert.Contains("<item name=\"android:windowBackground\">@null</item>", stil, StringComparison.Ordinal);
        Assert.Contains("parent=\"@style/Theme.AppCompat.NoActionBar\"", stil, StringComparison.Ordinal);
    }

    // S24 Ultra hoch: 1080 x 2340, Kamera-Loch oben in der Mitte, Statusleiste 110, Navigationsleiste 132
    private static readonly Flaeche Bildschirm = new(0, 0, 1080, 2340);
    private static readonly Flaeche Loch = new(505, 30, 70, 70);

    [Fact]
    public void Aussparung_KnopfDarunter_IstRot_UndMitSichererFlaecheGruen()
    {
        var sperr = GeraetAnsicht.Sperrflaechen(Bildschirm, [Loch], 0, 110, 0, 132);
        Assert.Equal(3, sperr.Count);
        // Vollbild ohne Rand (Stand bis A 1.68.1): Kopfleiste ab Bildpunkt 0, Titel und Knopf unter dem Loch
        var ohneRand = new List<(string, Flaeche)>
        {
            ("Hintergrund", Bildschirm),
            ("Label:Fachinformatiker", new Flaeche(40, 20, 800, 60)),
            ("Button:Suche", new Flaeche(480, 10, 120, 100)),
            ("Button:Weiter", new Flaeche(40, 2280, 300, 60)),
        };
        var funde = GeraetAnsicht.Schnitte(ohneRand, sperr, Bildschirm);
        Assert.Equal(["Label:Fachinformatiker", "Button:Suche", "Button:Weiter"], funde.Select(f => f.Name));
        // mit sichtbaren Leisten liegt Godots Bild zwischen den Leisten: alles darin ist frei
        var ansicht = new Flaeche(0, 110, 1080, 2340 - 110 - 132);
        var mitRand = new List<(string, Flaeche)>
        {
            ("Hintergrund", ansicht),
            ("Label:Fachinformatiker", new Flaeche(40, 130, 800, 60)),
            ("Button:Suche", new Flaeche(480, 120, 120, 100)),
            ("Button:Weiter", new Flaeche(40, 2140, 300, 60)),
        };
        Assert.Empty(GeraetAnsicht.Schnitte(mitRand, sperr, ansicht));
    }

    [Fact]
    public void Aussparung_NachBildpunktRundung_BeruehrenIstFrei_EinBildpunktDarunterRot()
    {
        // Lauf 52513240831 (S24, Navigationsleiste ab 1852): Inhalt einer Bildlaufflaeche endet rechnerisch bei 1852,0001 (Godot-
        // Einheiten mal Skalierung); gezeichnet wird er nur bis 1851, er beruehrt die Leiste nur. Ein ganzer Bildpunkt darunter bleibt rot.
        var bild = new Flaeche(0, 0, 1080, 1920);
        var sperr = GeraetAnsicht.Sperrflaechen(bild, [new Flaeche(0, 0, 408, 408)], 0, 408, 0, 68);
        var ansicht = new Flaeche(0, 408, 1080, 1444);
        var beruehrt = new List<(string, Flaeche)> { ("HFlowContainer", new Flaeche(45, 897.0002, 990, 955.0001)) };
        Assert.Empty(GeraetAnsicht.Schnitte(beruehrt, sperr, ansicht));
        var darunter = new List<(string, Flaeche)> { ("HFlowContainer", new Flaeche(45, 897, 990, 956)) };
        Assert.Equal(["HFlowContainer"], GeraetAnsicht.Schnitte(darunter, sperr, ansicht).Select(f => f.Name));
        var halb = new List<(string, Flaeche)> { ("Button:Weiter", new Flaeche(45, 1800, 300, 52.6)) };
        Assert.Single(GeraetAnsicht.Schnitte(halb, sperr, ansicht));
    }

    [Fact]
    public void Raender_ImVollbild_AusDerSicherenFlaeche_ImSpielNie()
    {
        var fenster = new Flaeche(0, 0, 1080, 2340);
        var sicher = new Flaeche(0, 100, 1080, 2240);   // Godot im Vollbild: Flaeche ohne Aussparung (oben 100)
        Assert.Equal((0, 100, 0, 0), GeraetAnsicht.Raender(Bereich.Lernen, fenster, sicher));
        Assert.Equal((0, 0, 0, 0), GeraetAnsicht.Raender(Bereich.Spiel, fenster, sicher));
        // quer: Aussparung links
        Assert.Equal((100, 0, 0, 0), GeraetAnsicht.Raender(Bereich.Lernen, new Flaeche(0, 0, 2340, 1080), new Flaeche(100, 0, 2240, 1080)));
    }

    [Fact]
    public void Plugin_Zeile_WirdGelesen()
    {
        var w = GeraetAnsicht.Lesen("gewuenscht=-1 dreh=0 bildschirm=0,0,1080,2340 ansicht=0,110,1080,2098 leisten=0,110,0,132 status=ja navigation=ja aussparung=505,30,70,70;0,0,10,10");
        Assert.Equal("-1", w["gewuenscht"]);
        Assert.Equal(new Flaeche(0, 110, 1080, 2098), GeraetAnsicht.Rechtecke(w["ansicht"]).Single());
        Assert.Equal(2, GeraetAnsicht.Rechtecke(w["aussparung"]).Count);
        Assert.Empty(GeraetAnsicht.Rechtecke(GeraetAnsicht.Lesen("aussparung=").GetValueOrDefault("aussparung")));
    }
}
