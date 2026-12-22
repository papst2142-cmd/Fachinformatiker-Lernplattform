using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.3.2 / S 0.61.1 (Weisung P12-350, Sammelliste 434 und 435): Lernplattform und Werkzeug behandeln am Handy dieselben
/// Konfigurationswechsel selbst (426) und geben eine reine Dichte-Aenderung sofort an Avalonia weiter (<c>Dichte.cs</c>, eine
/// Datei fuer beide Programme). Die Wirkung am Geraet belegt die Konfig-Probe im Emulator (Job android); dieser Test haelt fest,
/// dass beide Activities gleich bleiben, auch wenn spaeter nur eine geaendert wird.
/// </summary>
public class AndroidKonfigurationTests
{
    private static string Lesen(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, .. teile]));

    private static string[] Wechsel(string quelle)
    {
        var m = Regex.Match(quelle, @"ConfigurationChanges\s*=\s*(?<w>[^)\]]*)\)\]");
        Assert.True(m.Success, "ConfigurationChanges nicht gefunden");
        return Regex.Matches(m.Groups["w"].Value, @"ConfigChanges\.(\w+)").Select(t => t.Groups[1].Value).Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public void BeideActivities_GleicheKonfigurationswechsel_MitDichte()
    {
        var lp = Wechsel(Lesen("src", "Lernplattform.Android", "MainActivity.cs"));
        var wz = Wechsel(Lesen("src", "Stadtbau.Android", "MainActivity.cs"));
        Assert.Equal(["Density", "Keyboard", "KeyboardHidden", "Orientation", "ScreenLayout", "ScreenSize", "SmallestScreenSize", "UiMode"], lp);
        Assert.Equal(lp, wz);
    }

    [Fact]
    public void BeideProgramme_ZiehenDieDichteNach()
    {
        // Lernplattform: die Activity gibt eine reine Dichte-Aenderung an Avalonia weiter (434)
        var lp = Lesen("src", "Lernplattform.Android", "MainActivity.cs");
        var m = Regex.Match(lp, @"public override void OnConfigurationChanged\([^)]*\)\s*\{(?<k>[^}]*)\}");
        Assert.True(m.Success, "OnConfigurationChanged fehlt");
        // die Rueckmeldung an Avalonia gilt in jeder Fassung, nicht nur in der Probe-APK
        var vorProbe = m.Groups["k"].Value.Split("#if")[0];
        Assert.Contains("base.OnConfigurationChanged(newConfig);", vorProbe);
        Assert.Contains("Dichte.Nachziehen(this, newConfig, _dichte)", vorProbe);
        Assert.Matches(@"base\.OnCreate\(savedInstanceState\);\s*_dichte = Resources\?\.Configuration\?\.DensityDpi \?\? 0;", lp);

        // Werkzeug (S 0.84.0, Teil T7): das Fenster ist das Godot-Fenster (Activity "Ansicht"), die Start-Activity zeigt nichts und
        // braucht Dichte.cs nicht mehr. Dort zieht Fenster.Dichte.cs die Skalierung nach (435); die Activity nimmt den Wechsel
        // selbst an (configChanges density) und ist in der Groesse aenderbar, sonst friert Android die Dichte ein (Lauf 1722).
        // Die Wirkung belegt die Konfig-Probe im Emulator (werkzeuge/stadtbau/ansicht_emulator.sh, Lauf 1723 gruen).
        Assert.DoesNotContain(@"Lernplattform.Android\Dichte.cs", Lesen("src", "Stadtbau.Android", "Stadtbau.Android.csproj"), StringComparison.Ordinal);
        var fenster = Lesen("src", "Stadtbau.Godot", "src", "Flaeche", "Fenster.Dichte.cs");
        Assert.Matches(@"if \(neueDichte && Wert\(""--skalierung""\) is null && !Schalter\(""--dichte-gegenprobe""\)\)\s*\{\s*_buehne\.Skala = SkalaDesBildschirms\(\);", fenster);
        Assert.Contains("DichteFolgen(delta);", Lesen("src", "Stadtbau.Godot", "src", "Flaeche", "Fenster.Tablet.cs"), StringComparison.Ordinal);
        var manifest = Lesen("src", "Stadtbau.Android", "Godot", "AndroidManifest.Ansicht.xml");
        Assert.Matches(@"android:configChanges=""[^""]*\bdensity\b", manifest);
        Assert.Contains("android:resizeableActivity=\"true\"", manifest, StringComparison.Ordinal);
    }
}
