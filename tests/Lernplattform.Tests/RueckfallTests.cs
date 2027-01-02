using System.Text.RegularExpressions;
using Lernplattform.Core.Diagnose;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.69.1 (Fehler-Patch, Weisung EE-W62g "Rueckfall-Tests fuer Uraltfehler", EE-W62i Auflage 2): je Fund, der mit dem Umzug nach
/// Godot (A 1.68.0) zurueckkam oder schon lange bestand, ein Test, der mit dem alten Verhalten rot ist (Gegenprobe im Test selbst).
/// Die Liste aller frueher behobenen Fehler der alten App, die beim Umzug verloren gehen konnten, steht mit der Pruefung je Eintrag
/// in der Meldung EE-39b (Anlage Rueckfall-Liste).
/// </summary>
public sealed class RueckfallTests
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

    /// <summary>
    /// F1 (Rueckfall seit A 1.68.0, alte App: ShortEdges): beide Android-Vorlagen zeichnen bis an den Rand, damit der Streifen neben
    /// der Kamera-Aussparung den Hintergrund der App zeigt und nie den weissen Fenstergrund. Gegenprobe: die Vorlage bis A 1.69.0.
    /// </summary>
    [Fact]
    public void F1_Android_ZeichnetBisAnDenRand()
    {
        static int An(string cfg) => Regex.Matches(cfg, @"^screen/edge_to_edge=true$", RegexOptions.Multiline).Count;
        var cfg = Lies("src", "Lernplattform.Godot", "export_presets.cfg");
        Assert.Equal(2, An(cfg));
        Assert.DoesNotMatch(new Regex(@"^screen/edge_to_edge=false$", RegexOptions.Multiline), cfg);
        var alt = cfg.Replace("screen/edge_to_edge=true", "screen/edge_to_edge=false", StringComparison.Ordinal);
        Assert.Equal(0, An(alt));
    }

    /// <summary>
    /// F1: die eine Stelle fuer den sicheren Rand: mit Leisten und Aussparung (S24 quer, Loch links 136 px, Navigation rechts 63 px)
    /// haelt die Lernplattform genau diesen Abstand; das Spiel zeichnet bis an den Rand. Gegenprobe: ohne sichere Flaeche kein Rand.
    /// </summary>
    [Fact]
    public void F1_SichererRand_LernenJa_SpielNein()
    {
        var fenster = new Flaeche(0, 0, 2340, 1080);
        var sicher = new Flaeche(136, 0, 2340 - 136 - 63, 1080);
        Assert.Equal((136.0, 0.0, 63.0, 0.0), GeraetAnsicht.Raender(Bereich.Lernen, fenster, sicher));
        Assert.Equal((0.0, 0.0, 0.0, 0.0), GeraetAnsicht.Raender(Bereich.Spiel, fenster, sicher));
        Assert.Equal((0.0, 0.0, 0.0, 0.0), GeraetAnsicht.Raender(Bereich.Lernen, fenster, new Flaeche(0, 0, 0, 0)));
    }

    /// <summary>F2 (seit A 1.68.0): waehrend ein Arkade-Spiel laeuft, laesst die Wurzel Maus und Finger durch; Gegenprobe faengt.</summary>
    [Fact]
    public void F2_WurzelDurchlaessigNurImSpiel()
    {
        Assert.True(EingabeWeg.WurzelDurchlaessig(spielLaeuft: true, gegenprobe: false));
        Assert.False(EingabeWeg.WurzelDurchlaessig(spielLaeuft: false, gegenprobe: false));
        Assert.False(EingabeWeg.WurzelDurchlaessig(spielLaeuft: true, gegenprobe: true));
        var quelle = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Arkade.cs");
        Assert.Contains("WurzelFuerSpiel(laeuft: true);", quelle, StringComparison.Ordinal);
        Assert.Contains("WurzelFuerSpiel(laeuft: false);", quelle, StringComparison.Ordinal);
    }

    /// <summary>
    /// F9: am Handy im Hochformat wird vor dem Bau eines Spiels auf das quer gemeldete Fenster gewartet; PC, Tablet und ein schon
    /// queres Fenster warten nie. Gegenprobe (Stand bis A 1.69.0) wartet nie.
    /// </summary>
    [Fact]
    public void F9_SpielErstNachDemDrehen()
    {
        Assert.True(EingabeWeg.QuerAbwarten(android: true, tablet: false, 1080, 2340, gegenprobe: false));
        Assert.False(EingabeWeg.QuerAbwarten(android: true, tablet: false, 2340, 1080, gegenprobe: false));
        Assert.False(EingabeWeg.QuerAbwarten(android: true, tablet: true, 800, 1280, gegenprobe: false));
        Assert.False(EingabeWeg.QuerAbwarten(android: false, tablet: false, 720, 1280, gegenprobe: false));
        Assert.False(EingabeWeg.QuerAbwarten(android: true, tablet: false, 1080, 2340, gegenprobe: true));
        Assert.True(EingabeWeg.IstQuer(2340, 1080));
        Assert.False(EingabeWeg.IstQuer(1080, 1080));
    }

    /// <summary>
    /// F4 (Rueckfall seit A 1.68.0): die Messdateien des Lernteils schreibt das Godot-Programm (bis A 1.69.0 nur die alte App, der
    /// Bericht zeigte alte Werte). Gegenprobe: ohne die neue Stelle schreibt im Godot-Programm niemand die Dateien.
    /// </summary>
    [Fact]
    public void F4_GodotSchreibtDieMessdateienDesLernteils()
    {
        var godot = Directory.GetFiles(Path.Combine(Wurzel(), "src", "Lernplattform.Godot"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + ".godot" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToDictionary(f => f, File.ReadAllText);
        static bool Schreibt(IReadOnlyDictionary<string, string> dateien, string name) =>
            dateien.Values.Any(t => t.Contains(name + ".DateiName", StringComparison.Ordinal) && t.Contains("File.WriteAllText", StringComparison.Ordinal));
        Assert.True(Schreibt(godot, nameof(ScrollBildZeiten)));
        Assert.True(Schreibt(godot, nameof(SeitenwechselZeiten)));
        var ohne = godot.Where(p => !p.Key.EndsWith("LernMessung.cs", StringComparison.Ordinal)).ToDictionary(p => p.Key, p => p.Value);
        Assert.False(Schreibt(ohne, nameof(ScrollBildZeiten)));
        Assert.False(Schreibt(ohne, nameof(SeitenwechselZeiten)));
    }

    /// <summary>
    /// F5 / P12-506 (Rueckfall seit A 1.68.0): ein Tablet ist im Bericht ein Tablet. Lenovo TB311FU (1280 x 800, Dichte 240 = 533 dp,
    /// Dichte 213 = 601 dp), Tab A9+ (1920 x 1200, 240 = 800 dp); S24 Ultra (384 dp) bleibt Handy. Gegenprobe: ohne Haken (Stand
    /// bis A 1.69.0) war jedes Android-Geraet "Handy"; mit der alten Grenze 600 dp war das Lenovo bei Dichte 240 ein "Handy".
    /// </summary>
    [Fact]
    public void F5_TabletIstTablet_HandyBleibtHandy()
    {
        int? Dp(string zeilen, int b, int h, int dpi) => GeraetAngaben.KleinsteBreiteDp(GeraetAngaben.Lesen(zeilen), b, h, dpi);
        Assert.Equal("Tablet", Hardware.GeraetArt(false, Dp("sw_dp=533\n", 0, 0, 0)));
        Assert.Equal("Tablet", Hardware.GeraetArt(false, Dp("", 1280, 800, 240)));
        Assert.Equal("Tablet", Hardware.GeraetArt(false, Dp("", 1280, 800, 213)));
        Assert.Equal("Tablet", Hardware.GeraetArt(false, Dp("sw_dp=800\n", 1920, 1200, 240)));
        Assert.Equal("Handy", Hardware.GeraetArt(false, Dp("sw_dp=384\n", 1080, 2340, 450)));
        Assert.Equal("Handy", Hardware.GeraetArt(false, null));                 // Gegenprobe: kein Haken
        Assert.Equal(GeraetAnsicht.TabletAbDp, Hardware.TabletAbDp);            // eine Regel fuer Ansicht und Bericht
        var w = GeraetAngaben.Lesen("hersteller=LENOVO\nmodell=TB311FU\nrelease=14\napi=34\nsoc_hersteller=Mediatek\nleer=\n");
        Assert.Equal("LENOVO", GeraetAngaben.Text(w, "hersteller"));
        Assert.Equal(34, GeraetAngaben.Zahl(w, "api"));
        Assert.Null(GeraetAngaben.Text(w, "leer"));
        var quelle = Lies("src", "Lernplattform.Godot", "Lernen", "LernProgramm.cs");
        Assert.Contains("GeraetGodot.Einrichten();", quelle, StringComparison.Ordinal);
    }

    /// <summary>
    /// F6 (seit A 1.58.1): die Kopfzeile der Stadt bekommt die Dreiecke aus Godot, nie fest 0. Gegenprobe: die Zeile bis A 1.69.0.
    /// </summary>
    [Fact]
    public void F6_DreieckeNieFestNull()
    {
        var quelle = Lies("src", "Lernplattform.Godot", "src", "Haupt.SpielHud.cs");
        var alt = new Regex(@"hud\.Kopf\(spiel, \(bilder, 0, aufrufe\)");
        Assert.DoesNotMatch(alt, quelle);
        Assert.Contains("RenderingInfo.TotalPrimitivesInFrame", quelle, StringComparison.Ordinal);
        Assert.Matches(alt, "HudKopfSetzen(hud.Kopf(spiel, (bilder, 0, aufrufe), HudGrafik()));");
        Assert.Contains("Dreiecke", Lernplattform.Core.Spiel.Probe.Leistungsanzeige.Zeile(60, 123_456, 30), StringComparison.Ordinal);
        Assert.Contains("TotalPrimitivesInFrame", Lies("src", "Lernplattform.Godot", "Lernen", "LernMessung.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Fund Teil 81 (falsches Gruen der Proben): die Probe <c>--arkade-start</c> startet ein Spiel auf demselben Weg wie der Knopf
    /// "Spielen" (<c>SpielStartenMitHinweis</c>: Ladehinweis, am Handy erst quer, Startaufrufe). Bis 1.69.1 rief sie
    /// <c>SpielStarten_</c> direkt, dann pruefte keine Probe Fehler 9 (Tafel vor dem Querdrehen) und F10 (Aufrufe beim Laden).
    /// Gegenprobe: der alte Aufruf ist rot.
    /// </summary>
    [Fact]
    public void ArkadeProbe_GehtDenWegDesKnopfs()
    {
        static bool Richtig(string quelle)
        {
            var m = Regex.Match(quelle, @"private async Task ArkadeProbe\([^)]*\)\s*\{(?<rumpf>[\s\S]*?)if \(_arkadeLaeuft is not");
            return m.Success && m.Groups["rumpf"].Value.Contains("await SpielStartenMitHinweis(spiel, ArkadePakete());", StringComparison.Ordinal)
                && !m.Groups["rumpf"].Value.Contains("SpielStarten_(", StringComparison.Ordinal);
        }
        var quelle = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Arkade.cs");
        Assert.True(Richtig(quelle));
        Assert.Contains("knopf.Pressed += () => _ = SpielStartenMitHinweis(spiel, pakete);", quelle, StringComparison.Ordinal);
        var alt = quelle.Replace("await SpielStartenMitHinweis(spiel, ArkadePakete());", "SpielStarten_(spiel, ArkadePakete());", StringComparison.Ordinal);
        Assert.False(Richtig(alt));
    }

    /// <summary>
    /// Rueckfall seit A 1.68.0 (Fund Teil 82, EE-W62i Auflage 2): die alte App schaltete mit der Taste „Vollbild ein und aus“ (Standard
    /// F11) auf jeder Seite um und speicherte wie der Schalter (MainView, Phase 8 W8). Godot hatte dafuer keinen Empfaenger. Jetzt haengt
    /// <c>VollbildTaste</c> an der Wurzel (gilt in Lernen, Stadt und Arkade-Spiel), wird beim Lern-Start angemeldet, schaltet ueber
    /// <c>LernVollbild.Umschalten</c> (speichert ueber <c>Zustand.Aendere</c>), ein belegter Controller-Knopf wirkt gleich, und die
    /// Tastenbelegung gilt schon beim Lern-Start. Gegenprobe: ohne Anmeldung ist der Test rot.
    /// </summary>
    [Fact]
    public void Vollbildtaste_InJedemBereich()
    {
        static bool Richtig(string eingabe, string vollbild, string controller) =>
            eingabe.Contains("VollbildTaste.Anmelden(GetTree().Root)", StringComparison.Ordinal)
            && eingabe.Contains("Tastenbelegung.Aktuell = Tastenbelegung.Lesen(werte);", StringComparison.Ordinal)
            && Regex.IsMatch(vollbild, @"class VollbildTaste : Node[\s\S]*ProcessMode = ProcessModeEnum.Always[\s\S]*_UnhandledInput[\s\S]*LernVollbild.Umschalten\(\)")
            && Regex.IsMatch(vollbild, @"public static void Umschalten\(\)[\s\S]*Zustand.Aendere\(w => VollbildWahl.Wert\(w, neu\)\)[\s\S]*DauerhaftSetzen\(neu\)")
            && Regex.IsMatch(controller, @"case Tastenbelegung.Vollbild when gedrueckt:\s*//[^\n]*\n\s*GodotLernen.LernVollbild.Umschalten\(\);");
        var eingabe = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Eingabe.cs");
        var vollbild = Lies("src", "Lernplattform.Godot", "Lernen", "LernVollbild.cs");
        var controller = Lies("src", "Lernplattform.Godot", "src", "Haupt.Controller.cs");
        Assert.True(Richtig(eingabe, vollbild, controller));
        Assert.False(Richtig(eingabe.Replace("VollbildTaste.Anmelden(GetTree().Root)", "", StringComparison.Ordinal), vollbild, controller));
        Assert.False(Richtig(eingabe, vollbild, controller.Replace("case Tastenbelegung.Vollbild when gedrueckt:", "", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Rueckfall seit A 1.68.0 (Fund Teil 82): Strg+F oeffnete in der alten App auf jeder Lernseite die Suche (MainView), ausser ein
    /// Fenster oder der Rundgang war offen. Jetzt derselbe Weg wie die Lupe (<c>Oeffnen("search")</c>). Gegenprobe: ohne Aufruf rot.
    /// </summary>
    [Fact]
    public void StrgF_OeffnetDieSuche()
    {
        static bool Richtig(string eingabe, string rahmen) =>
            Regex.IsMatch(eingabe, @"LernRahmen.IstSuchTaste\(e\) && _lernSeite is LernRahmen rahmen && rahmen.IsVisibleInTree\(\) && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null\)\s*\{[^}]*rahmen.SucheOeffnen\(\);")
            && rahmen.Contains("Keycode: Key.F, CtrlPressed: true", StringComparison.Ordinal)
            && rahmen.Contains("public void SucheOeffnen() => Oeffnen?.Invoke(\"search\");", StringComparison.Ordinal);
        var eingabe = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Eingabe.cs");
        var rahmen = Lies("src", "Lernplattform.Godot", "Lernen", "LernRahmen.cs");
        Assert.True(Richtig(eingabe, rahmen));
        Assert.False(Richtig(eingabe.Replace("rahmen.SucheOeffnen();", "", StringComparison.Ordinal), rahmen));
    }

    /// <summary>
    /// Rueckfall durch F1 (Fund Lauf 53192966531, handy_emulator S24 gedreht: Seite unter der Navigationsleiste): bis A 1.69.0 polsterte
    /// Godot selbst bei jeder Aenderung der Einsaetze (edge_to_edge=false); seit edge_to_edge=true folgt der Rand der Lernplattform der
    /// sicheren Flaeche nur, wenn LernGeraet sie beobachtet (nicht nur bei neuer Fenstergroesse), und der Waechter prueft erst, wenn die
    /// Container neu geordnet sind. Gegenprobe: ohne Beobachtung oder mit Pruefen im selben Bild rot.
    /// </summary>
    [Fact]
    public void RandFolgtDerSicherenFlaeche()
    {
        static bool Richtig(string g) =>
            g.Contains("wurzel.GetTree().ProcessFrame += Beobachten;", StringComparison.Ordinal)
            && Regex.IsMatch(g, @"private static void Beobachten\(\)[\s\S]*DisplayServer.GetDisplaySafeArea\(\) != _sicher\)\s*\{\s*Nachfuehren\(\);")
            && Regex.IsMatch(g, @"var s = DisplayServer.GetDisplaySafeArea\(\);\s*_sicher = s;")
            && Regex.IsMatch(g, @"RandSetzen\(w\);\s*//[^\n]*\n\s*PruefenNachBild\(w, nr\);")
            && Regex.IsMatch(g, @"PruefenNachBild\(Control w, int nr\)[\s\S]*ProcessFrame\);[\s\S]*ProcessFrame\);[\s\S]*Pruefen\(w, ""nachgefuehrt""\);");
        var geraet = Lies("src", "Lernplattform.Godot", "Lernen", "LernGeraet.cs");
        Assert.True(Richtig(geraet));
        Assert.False(Richtig(geraet.Replace("wurzel.GetTree().ProcessFrame += Beobachten;", "", StringComparison.Ordinal)));
        Assert.False(Richtig(Regex.Replace(geraet, @"PruefenNachBild\(w, nr\);", "Pruefen(w, \"nachgefuehrt\");")));
    }

    /// <summary>
    /// A 1.69.1 (Lauf 53198656082, S24 quer: Waechter schnitt=7, Karten des Startbildschirms 998 statt 944 Bildpunkte hoch, Ende unter
    /// der Navigationsleiste): der Startbildschirm liegt wie die Arkade-Liste in einem Bildlauf (ScrollContainer, Leiste ueber dem
    /// rechten Rand), reicht der Platz nicht, rollt er statt ueber den sicheren Rand zu ragen. Gegenprobe: ohne Bildlauf rot.
    /// </summary>
    [Fact]
    public void Startbildschirm_RolltStattUeberDenRandZuRagen()
    {
        static bool Richtig(string g) =>
            Regex.IsMatch(g, @"private Control StartBildschirm\([\s\S]*?var rollen = new ScrollContainer \{ HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled \};\s*flaeche.AddChild\(rollen\);\s*rollen.AddChild\(mitte\);\s*AppStil.RandNebenLeiste\(rollen, mitte\);");
        var start = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.cs");
        Assert.True(Richtig(start));
        Assert.False(Richtig(Regex.Replace(start, @"flaeche.AddChild\(rollen\);\s*rollen.AddChild\(mitte\);", "flaeche.AddChild(mitte);")));
    }

    /// <summary>
    /// Layoutpruefung Lauf 53265278592 (schmal 384x832 ab Schrift "gross", Regel 6): seit der Startbildschirm rollt, lag das X
    /// "Programm beenden" oben rechts mit 2 Bildpunkten unter seiner Scrollleiste. Bei sichtbarer Leiste rueckt es links neben sie.
    /// Gegenprobe: ohne das Nachfuehren rot (die Layoutprobe mit --leiste-alt zeigt den Fund).
    /// </summary>
    [Fact]
    public void StartBeenden_LiegtNieUnterDerScrollleiste()
    {
        static bool Richtig(string g) =>
            Regex.IsMatch(g, @"huelle.AddChild\(BeendenKnopf\(rollen\)\);")
            && Regex.IsMatch(g, @"private Button BeendenKnopf\(ScrollContainer rollen\)[\s\S]*?var leiste = rollen.GetVScrollBar\(\);\s*void Lage\(\) => k.OffsetRight = leiste.Visible && !AppStil.LeisteAltFuerGegenprobe \? -leiste.Size.X : -4;\s*leiste.VisibilityChanged \+= Lage;\s*leiste.Resized \+= Lage;\s*Lage\(\);");
        var start = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.cs");
        Assert.True(Richtig(start));
        Assert.False(Richtig(start.Replace("leiste.VisibilityChanged += Lage;", "")));
    }

    /// <summary>
    /// Funktionsprobe Lauf 53222447574 (Optionen, Schalter Vollbild): die Karte Vollbild meldet sich am statischen Ereignis
    /// <c>LernVollbild.Geaendert</c> an und beim Verlassen des Baums wieder ab; sonst rief jeder Wechsel (Schalter oder F11) die
    /// freigegebene Optionen-Seite einer frueheren Oeffnung auf (ObjectDisposedException). Die Update-Suche zeigt nach dem Warten nichts
    /// mehr, wenn die Seite inzwischen verlassen wurde. Gegenprobe: ohne Abmelden oder ohne Pruefung rot.
    /// </summary>
    [Fact]
    public void OptionenSeite_MeldetSichBeimVerlassenAb()
    {
        static bool Richtig(string aussehen, string updates) =>
            Regex.IsMatch(aussehen, @"LernVollbild.Geaendert \+= Neu;\s*panel.TreeExiting \+= \(\) => LernVollbild.Geaendert -= Neu;")
            && !aussehen.Contains("LernVollbild.Geaendert += () =>", StringComparison.Ordinal)
            && Regex.IsMatch(updates, @"await UpdateDienst.VonHandAsync\(\);\s*//[^\n]*\n\s*if \(!IsInstanceValid\(knopf\) \|\| !IsInstanceValid\(zeile\)\)\s*\{\s*return;");
        var aussehen = Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "OptionenSeite.Aussehen.cs");
        var updates = Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "OptionenSeite.Updates.cs");
        Assert.True(Richtig(aussehen, updates));
        Assert.False(Richtig(aussehen.Replace("panel.TreeExiting += () => LernVollbild.Geaendert -= Neu;", "", StringComparison.Ordinal), updates));
        Assert.False(Richtig(aussehen, updates.Replace("!IsInstanceValid(knopf) || !IsInstanceValid(zeile)", "false", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Funktionsprobe (EE-W62f "jede Funktion", lokal 02.01.): drei blinde Stellen der Probe, die Knoepfe als "ohne Wirkung" zaehlten,
    /// obwohl sie wirken. (1) "Rundgang starten" legt eine eigene Ebene an die Wurzel, sie muss nach dem Knopf zu (sonst fingen
    /// help 1-13 keinen Klick). (2) Die Wahl einer Pillen-Reihe zeigt sich nur in der Farbe, sie gehoert zum Abdruck. (3) Ohne
    /// FISI-Paket zeigt FISI nur Platzhalter: ein Durchgang laeuft mit dem Paket im Datenordner. Gegenprobe: ohne je eine Stelle rot.
    /// </summary>
    [Fact]
    public void Funktionsprobe_SiehtJedeWirkung()
    {
        static bool Richtig(string probe, string skript) =>
            Regex.IsMatch(probe, @"private static void Aufraeumen\(SceneTree baum\)\s*\{(\s*//[^\n]*)*\s*RundgangEbene.Offen\?.Ueberspringen\(\);")
            && Regex.IsMatch(probe, @"case PillenReihe r when r.IsVisibleInTree\(\):\s*wahl.Append\(r.Wert\)")
            && probe.Contains("if (a.Wahl != b.Wahl)", StringComparison.Ordinal)
            && skript.Contains("paket_release.py lernen-bauen lernen_si", StringComparison.Ordinal)
            && Regex.IsMatch(skript, @"for art in ohne_paket mit_paket controller; do")
            && skript.Contains("unzip -q \"$DATEI\" -d \"$d/pakete/lernen_si/$STAND\"", StringComparison.Ordinal);
        var probe = Lies("src", "Lernplattform.Godot", "Lernen", "FunktionsProbe.cs");
        var skript = Lies("werkzeuge", "godot", "gesamtpruefung_funktion.sh");
        Assert.True(Richtig(probe, skript));
        Assert.False(Richtig(probe.Replace("RundgangEbene.Offen?.Ueberspringen();", "", StringComparison.Ordinal), skript));
        Assert.False(Richtig(probe.Replace("if (a.Wahl != b.Wahl)", "if (false)", StringComparison.Ordinal), skript));
        Assert.False(Richtig(probe, skript.Replace("ohne_paket mit_paket controller", "ohne_paket", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Weisung EE-W62k (Controller ueberall): (1) Kacheln, Listen- und Antwortzeilen loesen mit <c>ui_accept</c> aus (Controller "Handeln",
    /// Enter, Leertaste) ueber <c>Klickflaeche</c>, nicht mit einer eigenen Tastenabfrage (Fund: Kacheln "Lernen" nahmen den Fokus, A wirkte
    /// nicht); (2) "hoch"/"runter" ohne Ziel im sichtbaren Teil fuehrt den Fokus zum naechsten Feld der Liste (Fund: Dashboard
    /// "Vorheriger Monat" nie erreichbar); (3) die Funktionsprobe hat den Controller-Durchgang und seine Gegenprobe. Gegenprobe: ohne je
    /// eine Stelle rot.
    /// </summary>
    [Fact]
    public void Controller_BedientJedeFlaeche()
    {
        static bool Richtig(string klick, string lernen, string liste, string wiso, string fokus, string eingabe, string skript) =>
            klick.Contains("e.IsActionPressed(\"ui_accept\")", StringComparison.Ordinal)
            && lernen.Contains("Klickflaeche.Bedienbar(kachel,", StringComparison.Ordinal) && !lernen.Contains("Key.Enter", StringComparison.Ordinal)
            && liste.Contains("Klickflaeche.Bedienbar(zeile,", StringComparison.Ordinal) && !liste.Contains("Key.Enter", StringComparison.Ordinal)
            && wiso.Contains("Klickflaeche.Bedienbar(rahmen,", StringComparison.Ordinal)
            && fokus.Contains("foreach (var c in Felder(wurzel))", StringComparison.Ordinal)
            && Regex.IsMatch(eingabe, @"if \(WeiterRollen\(e\)\)\s*\{\s*GetViewport\(\).SetInputAsHandled\(\);")
            && skript.Contains("--funktionsprobe-controller \\\n    --eingabeprobe-ohne-loesung", StringComparison.Ordinal);
        var t = (Lies("src", "Lernplattform.Godot", "Lernen", "Klickflaeche.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "LernenSeite.cs"),
            Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "ListenTeil.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "Wiso2026Teil.cs"),
            Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Fokus.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Eingabe.cs"),
            Lies("werkzeuge", "godot", "gesamtpruefung_funktion.sh"));
        Assert.True(Richtig(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6, t.Item7));
        Assert.False(Richtig(t.Item1.Replace("ui_accept", "ui_select", StringComparison.Ordinal), t.Item2, t.Item3, t.Item4, t.Item5, t.Item6, t.Item7));
        Assert.False(Richtig(t.Item1, t.Item2.Replace("Klickflaeche.Bedienbar(kachel,", "//", StringComparison.Ordinal), t.Item3, t.Item4, t.Item5, t.Item6, t.Item7));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6.Replace("if (WeiterRollen(e))", "if (false)", StringComparison.Ordinal), t.Item7));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6, t.Item7.Replace("--eingabeprobe-ohne-loesung", "", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Weisung EE-W62k Punkt 1/4 (Nico 01.01. 11:45 "ob mit Controller"): im echten Programm ist alles per Controller bedienbar.
    /// Hoch/runter bleibt in einer Bildlauf-Liste, solange dort noch ein Feld kommt ("Mein Projekt" unten in der Seitenleiste),
    /// links/rechts bleibt in der Reihe (Pfeil "→" unter der Projektliste), ein
    /// offenes Fenster oder der Rundgang haelt den Fokus (die Seite darunter ist gesperrt), B schliesst die Arkade-Liste, und die Probe
    /// im echten Programm (Hauptweg) laeuft in der Gesamtpruefung mit Gegenprobe. Gegenprobe: ohne einen der Teile rot.
    /// </summary>
    [Fact]
    public void Controller_ImEchtenProgramm()
    {
        static bool Richtig(string start, string fokus, string eingabe, string probe, string skript) =>
            Regex.IsMatch(start, @"if \(ListeZuerst\(e\)\)[^\n]*\n\s*\{\s*GetViewport\(\).SetInputAsHandled\(\);\s*return;")
            && start.Contains("        FokusSperre();", StringComparison.Ordinal)
            && start.Contains("else if (ControllerProbe)", StringComparison.Ordinal)
            && Regex.IsMatch(fokus, @"Seiten.Dialoge.Offen > 0 \|\| RundgangEbene.Offen is not null\);\s*var soll = gesperrt \? FocusBehaviorRecursiveEnum.Disabled")
            && fokus.Contains("if (godot is not null && s.IsAncestorOf(godot))", StringComparison.Ordinal)
            && Regex.IsMatch(fokus, @"if \(InDerReihe\(e\)\)\s*\{\s*return true;")
            && eingabe.Contains("(ArkadeSichtbar && _arkadeLaeuft is null)", StringComparison.Ordinal)
            && probe.Contains("Schritt(\"leiste_erreichbar\"", StringComparison.Ordinal) && probe.Contains("Schritt(\"start_erreichbar\"", StringComparison.Ordinal)
            && skript.Contains("LERNPLATTFORM_CONTROLLER_PROBE=1", StringComparison.Ordinal)
            && skript.Contains("[ \"$art\" = gegenprobe ] && ZUSATZ=\"-- --eingabeprobe-ohne-loesung\"", StringComparison.Ordinal);
        var t = (Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Fokus.cs"),
            Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Eingabe.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.ControllerProbe.cs"),
            Lies("werkzeuge", "godot", "gesamtpruefung_funktion.sh"));
        Assert.True(Richtig(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5));
        Assert.False(Richtig(t.Item1.Replace("if (ListeZuerst(e))", "if (false)", StringComparison.Ordinal), t.Item2, t.Item3, t.Item4, t.Item5));
        Assert.False(Richtig(t.Item1.Replace("        FokusSperre();", "", StringComparison.Ordinal), t.Item2, t.Item3, t.Item4, t.Item5));
        Assert.False(Richtig(t.Item1, t.Item2.Replace("if (InDerReihe(e))", "if (false)", StringComparison.Ordinal), t.Item3, t.Item4, t.Item5));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3.Replace("(ArkadeSichtbar && _arkadeLaeuft is null)", "false", StringComparison.Ordinal), t.Item4, t.Item5));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5.Replace("LERNPLATTFORM_CONTROLLER_PROBE=1", "", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Weisung EE-W62k, Fund Gesamtpruefung Lauf 53246676666 (Optionen per Controller 80 von 127 nicht erreicht): ein waagerechter
    /// Regler und ein Textfeld geben hoch/runter des Controllers an die Fokus-Fuehrung der Liste (sonst sprang "hoch" am oberen Rand in
    /// die Kopfleiste, aus dem hohen Ergebnisfeld der Sicherungspruefung ging es nicht hinaus), der Farbregler
    /// laesst sich mit dem Steuerkreuz links/rechts verstellen, die Pfeile des Zahlfelds (Tagesziel) nehmen den Fokus, und die
    /// Funktionsprobe verstellt Regler wie ein Mensch mit links/rechts. Gegenprobe: ohne einen der Teile rot.
    /// </summary>
    [Fact]
    public void Controller_ReglerUndZahlfeld()
    {
        static bool Richtig(string fokus, string farbe, string teile, string probe) =>
            fokus.Contains("return senkrecht ? feld is not HSlider : feld is not VSlider;", StringComparison.Ordinal)
            && fokus.Contains("|| BrauchtSelbst(feld, e, senkrecht: true))", StringComparison.Ordinal)
            && fokus.Contains("|| BrauchtSelbst(feld, e, senkrecht: false))", StringComparison.Ordinal)
            && fokus.Contains("return !senkrecht || e is InputEventKey;", StringComparison.Ordinal)
            && fokus.Contains("return !senkrecht && e is InputEventKey;", StringComparison.Ordinal)
            && farbe.Contains("case InputEventJoypadButton or InputEventJoypadMotion when e.IsActionPressed(\"ui_left\", true) || e.IsActionPressed(\"ui_right\", true):", StringComparison.Ordinal)
            && teile.Contains("CustomMinimumSize = new Vector2(33, 0), FocusMode = FocusModeEnum.All,", StringComparison.Ordinal)
            && probe.Contains("k is Seiten.FarbRegler ? JoyButton.DpadRight : JoyButton.A", StringComparison.Ordinal);
        var t = (Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Fokus.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "FarbRegler.cs"),
            Lies("src", "Lernplattform.Godot", "Lernen", "Seiten", "OptionenTeile.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "FunktionsProbe.cs"));
        Assert.True(Richtig(t.Item1, t.Item2, t.Item3, t.Item4));
        Assert.False(Richtig(t.Item1.Replace("feld is not HSlider", "true", StringComparison.Ordinal), t.Item2, t.Item3, t.Item4));
        Assert.False(Richtig(t.Item1.Replace("return !senkrecht && e is InputEventKey;", "return true;", StringComparison.Ordinal), t.Item2, t.Item3, t.Item4));
        Assert.False(Richtig(t.Item1, t.Item2.Replace("case InputEventJoypadButton or InputEventJoypadMotion", "case InputEventJoypadButton", StringComparison.Ordinal), t.Item3, t.Item4));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3.Replace("FocusMode = FocusModeEnum.All,", "FocusMode = FocusModeEnum.None,", StringComparison.Ordinal), t.Item4));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3, t.Item4.Replace("JoyButton.DpadRight : JoyButton.A", "JoyButton.A : JoyButton.A", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Weisung EE-W62k, Fund Controller-Bilder: Felder ohne eigenen Fokusring (Seitenleiste, Klappkarten, Auswahlkreise, Schalter)
    /// bekommen nach Controller oder Tastatur den Ring der App von einer Ebene ueber allem (<c>FokusRahmen</c>), nach Maus oder Finger
    /// nicht, nie ueber einem laufenden Arkade-Spiel; die Controller-Probe im echten Programm prueft ihn (Schritt "fokus_ring").
    /// Gegenprobe: ohne Ebene, ohne Bedingung oder ohne Probe-Schritt rot.
    /// </summary>
    [Fact]
    public void Controller_FokusRingUeberall()
    {
        static bool Richtig(string fokus, string rahmen, string probe) =>
            fokus.Contains("ebene.AddChild(new FokusRahmen(() => _palette, () => !_zeigerZuletzt && _arkadeLaeuft is null && IsVisibleInTree()));", StringComparison.Ordinal)
            && rahmen.Contains("!c.HasThemeStylebox(\"focus\") || c.GetThemeStylebox(\"focus\") is StyleBoxEmpty;", StringComparison.Ordinal)
            && rahmen.Contains("DrawStyleBox(AppStil.FokusRing(_palette(), flaeche), _lage);", StringComparison.Ordinal)
            && probe.Contains("Schritt(\"fokus_ring\"", StringComparison.Ordinal);
        var t = (Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Fokus.cs"), Lies("src", "Lernplattform.Godot", "Lernen", "FokusRahmen.cs"),
            Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.ControllerProbe.cs"));
        Assert.True(Richtig(t.Item1, t.Item2, t.Item3));
        Assert.False(Richtig(t.Item1.Replace("!_zeigerZuletzt && ", "", StringComparison.Ordinal), t.Item2, t.Item3));
        Assert.False(Richtig(t.Item1, t.Item2.Replace("DrawStyleBox(AppStil.FokusRing", "DrawRect(AppStil.FokusRing", StringComparison.Ordinal), t.Item3));
        Assert.False(Richtig(t.Item1, t.Item2, t.Item3.Replace("Schritt(\"fokus_ring\"", "Schritt(\"x\"", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Alte App P8-56 (<c>MainView.EscVollbild</c>), Weisung EE-W62j F4 a: im Vollbild verlaesst Escape zuerst das Vollbild, in
    /// Lernteil und Arkade-Liste vor dem Zurueckblaettern, in der Stadt vor dem Weg zum Home-Bildschirm; waehrend ein Arkade-Spiel
    /// laeuft, bleibt Escape beim Spiel (Pause). Gegenprobe: ohne die Abfrage im Lern-Start oder in der Stadt rot.
    /// </summary>
    [Fact]
    public void EscImVollbild_VerlaesstErstDasVollbild()
    {
        static bool Richtig(string vollbild, string eingabe, string hud) =>
            Regex.IsMatch(vollbild, @"public static bool EscImVollbild\(InputEvent e\) =>\s*Dauerhaft && !GodotSpiel.Haupt.EingabeOhneLoesung\s*&& e is InputEventKey \{ Pressed: true, Echo: false, Keycode: Key.Escape")
            && Regex.IsMatch(eingabe, @"if \(LernVollbild.EscImVollbild\(e\) && _arkadeLaeuft is null && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null\)\s*\{[^}]*LernVollbild.Umschalten\(\);[^}]*return;\s*\}\s*if \(e.IsAction\(""ui_cancel""\)\)")
            && Regex.IsMatch(hud, @"GodotLernen.LernVollbild.EscImVollbild\(k\)\)\s*\{[^}]*GodotLernen.LernVollbild.Umschalten\(\);[^}]*return;\s*\}\s*if \(k is \{ Pressed: true, Echo: false, Keycode: Key.Escape \} && _anordnen is null\)");
        var vollbild = Lies("src", "Lernplattform.Godot", "Lernen", "LernVollbild.cs");
        var eingabe = Lies("src", "Lernplattform.Godot", "Lernen", "LernStart.Eingabe.cs");
        var hud = Lies("src", "Lernplattform.Godot", "src", "Haupt.SpielHud.cs");
        Assert.True(Richtig(vollbild, eingabe, hud));
        Assert.False(Richtig(vollbild, eingabe.Replace("LernVollbild.EscImVollbild(e) && ", "false && ", StringComparison.Ordinal), hud));
        Assert.False(Richtig(vollbild, eingabe, hud.Replace("GodotLernen.LernVollbild.EscImVollbild(k)", "false", StringComparison.Ordinal)));
    }
}
