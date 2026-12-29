using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.2 (Weisung EE-W46, Nico 29.12.2026 10:22). Abnahmesaetze:
/// (a) Das eine Programm traegt auf allen Systemen unser bisheriges Symbol, nie Godots Roboter: project.godot nennt das Projekt-Symbol
/// (Fenster, Taskleiste, Dock), es ist bytegleich das Symbol der App; Windows schreibt unsere icon.ico in Spiel.exe
/// (modify_resources), Android hat Startsymbol, adaptives Symbol und Themen-Symbol aus unseren Bildern, der Mac unser Symbol im
/// Buendel. Der Waechter in den Paketen ist werkzeuge/godot/symbol_pruefen.py (CI, Gegenproben im Selbsttest).
/// (b) Am Handy rechnen die Lernseiten des Programms mit der Dichte des Geraets (wie die alte App), am PC weiter mit 1; Stadt und
/// Arkade-Spiele bleiben bei Skala 1.
/// </summary>
public sealed class GodotSymbolTests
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

    private static string Godot(string pfad) => Path.Combine(Wurzel(), "src", "Lernplattform.Godot", pfad);

    private static string ResPfad(string res) => Godot(res["res://".Length..]);

    /// <summary>Abschnitt eines Presets (vom Kopf bis zum naechsten [preset.), Optionen eingeschlossen.</summary>
    private static string Preset(string name)
    {
        var s = File.ReadAllText(Godot("export_presets.cfg"));
        var kopf = s.IndexOf("name=\"" + name + "\"", StringComparison.Ordinal);
        Assert.True(kopf > 0, "Preset fehlt: " + name);
        var optionen = s.IndexOf(".options]", kopf, StringComparison.Ordinal);
        var ende = s.IndexOf("\n[preset.", optionen, StringComparison.Ordinal);
        return s[kopf..(ende < 0 ? s.Length : ende)];
    }

    private static string Wert(string text, string schluessel)
    {
        var zeilen = text.Split('\n').Where(z => z.StartsWith(schluessel + "=", StringComparison.Ordinal)).ToList();
        Assert.True(zeilen.Count == 1, $"{schluessel} steht {zeilen.Count} mal");
        return zeilen[0][(schluessel.Length + 1)..].Trim().Trim('"');
    }

    [Fact]
    public void ProjektSymbol_IstUnserSymbol_Bytegleich()
    {
        var symbol = Wert(File.ReadAllText(Godot("project.godot")), "config/icon");
        Assert.Equal("res://bilder/symbol.png", symbol);
        Assert.Equal(File.ReadAllBytes(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Assets", "icon.png")), File.ReadAllBytes(ResPfad(symbol)));
        // ohne .import-Datei bekaeme das Bild bei jedem Import eine neue Kennung (Godot-Paket nicht mehr bytegleich zwischen Bauten)
        Assert.True(File.Exists(ResPfad(symbol) + ".import"));
    }

    [Fact]
    public void Windows_SchreibtUnserSymbolInSpielExe()
    {
        var w = Preset("Windows");
        Assert.Equal("true", Wert(w, "application/modify_resources"));
        var ico = Wert(w, "application/icon");
        Assert.Equal(File.ReadAllBytes(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Assets", "icon.ico")), File.ReadAllBytes(ResPfad(ico)));
    }

    [Theory]
    [InlineData("Android")]
    [InlineData("Android Emulator")]
    public void Android_AlleStartsymboleAusUnserenBildern(string preset)
    {
        var a = Preset(preset);
        foreach (var schluessel in (string[])["launcher_icons/main_192x192", "launcher_icons/adaptive_foreground_432x432",
                     "launcher_icons/adaptive_background_432x432", "launcher_icons/adaptive_monochrome_432x432"])
        {
            var pfad = Wert(a, schluessel);
            Assert.StartsWith("res://bilder/symbol", pfad, StringComparison.Ordinal);
            Assert.True(File.Exists(ResPfad(pfad)), pfad);
        }
        Assert.Equal("res://bilder/symbol.png", Wert(a, "launcher_icons/main_192x192"));
    }

    [Theory]
    [InlineData("macOS arm64")]
    [InlineData("macOS x86_64")]
    public void Mac_UnserSymbolImBuendel(string preset) =>
        Assert.Equal("res://bilder/symbol.png", Wert(Preset(preset), "application/icon"));

    /// <summary>Gegenprobe: der Stand bis A 1.68.1 (kein Projekt-Symbol, Windows ohne eigene Ressourcen) faellt hier auf.</summary>
    [Fact]
    public void Gegenprobe_AlterStand_WaereRot()
    {
        var alt = "config/name=\"Fachinformatiker Lernplattform Spiel\"\nconfig/version=\"1.55.0\"\n";
        Assert.ThrowsAny<Exception>(() => Wert(alt, "config/icon"));
        Assert.NotEqual("true", Wert("application/modify_resources=false\n", "application/modify_resources"));
    }

    [Fact]
    public void Skala_HandyNachDichte_PcEins_ProbeAusAppWieBisher()
    {
        // Handy mit 420 dpi (Dichte 2,625): rund 411 Punkte breit statt 1080 -> Karten (mind. 240) untereinander
        Assert.Equal(2.625, LernSkala.Waehlen(false, "Android", 420, null));
        Assert.Equal(1.5, LernSkala.Waehlen(false, "Android", 240, null));   // Tablet wie Nicos Lenovo
        Assert.Equal(1, LernSkala.Waehlen(false, "Android", 0, null));
        // PC unveraendert 1, auch bei 144 dpi; Probe-Schalter --skala gilt weiter
        Assert.Equal(1, LernSkala.Waehlen(false, "Windows", 144, null));
        Assert.Equal(1, LernSkala.Waehlen(false, "Linux", 96, null));
        Assert.Equal(2, LernSkala.Waehlen(false, "Linux", 96, "2"));
        // Lern-Probe aus der alten App: Geraet wie seit A 1.67.4 (PC in Vierteln, mindestens 1)
        Assert.Equal(1.5, LernSkala.Waehlen(true, "Windows", 144, null));
        Assert.Equal(1, LernSkala.Waehlen(true, "Windows", 72, null));
        Assert.Equal(2.625, LernSkala.Waehlen(true, "Android", 420, "1"));
    }

    [Fact]
    public void Skala_StadtUndArkadeMitEins_LernseitenZurueck()
    {
        var stadt = File.ReadAllText(Godot("Lernen/LernStart.Stadt.cs"));
        var arkade = File.ReadAllText(Godot("Lernen/LernStart.Arkade.cs"));
        // Stadt: vor dem Laden Skala 1, beim Rueckweg wieder die der Lernseiten
        Assert.True(stadt.IndexOf("SkalaFuer(fremd: true)", StringComparison.Ordinal) < stadt.IndexOf("baum.Root.AddChild(szene.Instantiate())", StringComparison.Ordinal));
        Assert.Contains("SkalaFuer(fremd: false)", stadt[stadt.IndexOf("private void StadtZurueck(", StringComparison.Ordinal)..], StringComparison.Ordinal);
        // Arkade: vor dem Start 1, im Rueckweg und bei Fehlstart wieder zurueck
        var start = arkade[arkade.IndexOf("private void SpielStarten_(", StringComparison.Ordinal)..];
        Assert.True(start.IndexOf("SkalaFuer(fremd: true)", StringComparison.Ordinal) < start.IndexOf("SpielStarten?.Invoke", StringComparison.Ordinal));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(start, @"SkalaFuer\(fremd: false\)"));
    }
}
