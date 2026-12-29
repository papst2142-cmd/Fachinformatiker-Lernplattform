using System.Text.RegularExpressions;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): die 3D-Ansicht in Godot laeuft in der Werkzeug-APK als Activity
/// "Ansicht" im Prozess ":ansicht". Android baut im Container und im Werkzeug-Testjob nicht; diese Tests halten die Teile zusammen,
/// die nur der Android-Bau und die Emulator-Probe verbinden (Activity-Name in Manifest, Java und C#, Java-Name der Application,
/// Export-Presets, Rueckweg ueber ende.txt), und pruefen die Austausch-Logik in Stadtbau.Core. Gegenproben: ohne Schalter kein
/// Austausch-Ordner, ein falscher Name macht den Vergleich rot.
/// </summary>
public class GodotAnsichtAndroidTests
{
    private static string Datei(string pfad) => File.ReadAllText(Path.Combine(Daten.Wurzel, pfad));

    private const string Godot = "src/Stadtbau.Android/Godot/";

    [Fact]
    public void Activity_InManifestJavaUndStart_GleicherName()
    {
        var manifest = Datei(Godot + "AndroidManifest.Ansicht.xml");
        var start = Datei("src/Stadtbau.Android/GodotAnsichtStart.cs");
        var java = Datei(Godot + "java/io/github/papst2142cmd/stadtbau/ansicht/Ansicht.java");
        const string name = "io.github.papst2142cmd.stadtbau.ansicht.Ansicht";
        Assert.Contains("android:name=\"" + name + "\"", manifest, StringComparison.Ordinal);
        Assert.Contains("android:process=\":ansicht\"", manifest, StringComparison.Ordinal);
        Assert.Contains("\"" + name + "\"", start, StringComparison.Ordinal);
        Assert.Contains("package io.github.papst2142cmd.stadtbau.ansicht;", java, StringComparison.Ordinal);
        Assert.Contains("public class Ansicht extends GodotActivity", java, StringComparison.Ordinal);
        // der Prozessname steht in App (Warten) und Java (kein .NET im Prozess) gleich
        Assert.Contains("\":ansicht\"", start, StringComparison.Ordinal);
        Assert.Contains("\":ansicht\"", Datei(Godot + "java/io/github/papst2142cmd/stadtbau/ansicht/AnsichtApp.java"), StringComparison.Ordinal);
        // Gegenprobe: der Name des Godot-Spiels der Lernplattform kommt im Werkzeug nicht vor
        Assert.DoesNotContain("lernplattform.spiel", manifest + start + java, StringComparison.Ordinal);
    }

    /// <summary>
    /// EE-W40 (werkzeug android, Lauf 52351188591, Konfig-Probe ohne ONCREATE 1): NachVorn (aus OnResume) darf das Fenster erst nach
    /// vorn holen, wenn Starten es mit seinen Angaben gestartet hat. Stand <c>_laeuft = true</c> vor dem Start, legte NachVorn das Fenster
    /// manchmal ohne Angaben an (Systemprotokoll: erst START ohne Zusatz, dann der echte Start nur noch "delivered to top", result code=3).
    /// </summary>
    [Fact]
    public void NachVorn_ErstNachDemStartMitAngaben()
    {
        var start = Datei("src/Stadtbau.Android/GodotAnsichtStart.cs");
        var werkzeug = start[start.IndexOf("public static void Werkzeug(", StringComparison.Ordinal)..start.IndexOf("private static string[] Zusatz(", StringComparison.Ordinal)];
        Assert.DoesNotContain("_laeuft = true", werkzeug);
        var starten = start[start.IndexOf("private static async Task<int> Starten(", StringComparison.Ordinal)..];
        var aufruf = starten.IndexOf("app.StartActivity(i);", StringComparison.Ordinal);
        var setzen = starten.IndexOf("_laeuft = _werkzeug;", StringComparison.Ordinal);
        Assert.True(aufruf > 0 && setzen > aufruf, "Starten setzt _laeuft erst nach StartActivity mit den Angaben");
        Assert.Contains("if (!_laeuft)", start[start.IndexOf("public static void NachVorn(", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void AnsichtApp_ErbtVonDerApplicationDesWerkzeugs_WieGodotTargetsPrueft()
    {
        var app = Datei(Godot + "java/io/github/papst2142cmd/stadtbau/ansicht/AnsichtApp.java");
        var targets = Datei(Godot + "Godot.targets");
        var crc = Regex.Match(app, @"extends (crc64[0-9a-f]{16})\.Application").Groups[1].Value;
        Assert.Equal("crc64bf3dfbb94ba4d85e", crc);
        Assert.Contains("android/src/" + crc + "/Application.java", targets, StringComparison.Ordinal);
        // die Lernplattform hat einen anderen Java-Namen (anderer Namensraum); gleich waere ein kopierter Fehler
        Assert.DoesNotContain("crc64272efab7de660d22", app + targets, StringComparison.Ordinal);
        Assert.Contains("<Import Project=\"Godot/Godot.targets\" />", Datei("src/Stadtbau.Android/Stadtbau.Android.csproj"), StringComparison.Ordinal);
    }

    [Fact]
    public void AnsichtActivity_InDerGroesseAenderbar_SonstKommtDieDichteNieAn()
    {
        // Lauf 1722: mit resizeableActivity="false" und fester Ausrichtung friert Android Dichte und Groesse ein (Kompatibilitaetsmodus),
        // Fenster.Dichte.cs folgte der Anzeigegroesse am Tablet nie; configChanges density muss bleiben (kein Neuanlegen)
        var manifest = Datei(Godot + "AndroidManifest.Ansicht.xml");
        var ansicht = Regex.Match(manifest, @"<activity\s+android:name=""io\.github\.papst2142cmd\.stadtbau\.ansicht\.Ansicht""(.*?)/>", RegexOptions.Singleline);
        Assert.True(ansicht.Success, "Activity Ansicht fehlt");
        Assert.Contains("android:resizeableActivity=\"true\"", ansicht.Groups[1].Value, StringComparison.Ordinal);
        Assert.Matches(@"android:configChanges=""[^""]*\bdensity\b", ansicht.Groups[1].Value);
    }

    [Fact]
    public void GodotBibliothek_BringtIhreAndroidXAbhaengigkeitenMit_OhneAvalonia()
    {
        // Lauf 1721: seit T7 ohne Avalonia.Android fehlte androidx.fragment (GodotActivity erbt von FragmentActivity), javac brach ab.
        // Die Abhaengigkeiten aus Godots build.gradle muessen direkt am Godot-Teil der Werkzeug-APK haengen, nicht an einem Fremdpaket.
        var targets = Datei(Godot + "Godot.targets");
        var gruppe = Regex.Match(targets, @"<ItemGroup Condition=""'\$\(GodotAar\)' != ''"">(.*?)</ItemGroup>", RegexOptions.Singleline);
        Assert.True(gruppe.Success, "ItemGroup mit GodotAar fehlt");
        Assert.Contains("<PackageReference Include=\"Xamarin.AndroidX.Fragment\" />", gruppe.Groups[1].Value, StringComparison.Ordinal);
        Assert.Contains("<PackageReference Include=\"Xamarin.AndroidX.DocumentFile\" />", gruppe.Groups[1].Value, StringComparison.Ordinal);
        var versionen = Datei("Directory.Packages.props");
        Assert.Contains("<PackageVersion Include=\"Xamarin.AndroidX.Fragment\" Version=\"1.8.9.2\" />", versionen, StringComparison.Ordinal);
        Assert.Contains("<PackageVersion Include=\"Xamarin.AndroidX.DocumentFile\" Version=\"1.1.0.3\" />", versionen, StringComparison.Ordinal);
        // Die Lizenzliste der Lernplattform enthielt diese Pakete nur, solange die Lernplattform-APK sie selbst mitbrachte. Seit dem
        // einen Programm (A 1.67.10) liefert die Lernplattform AndroidX aus Godots Bauvorlage (eigener Eintrag), die Xamarin-Pakete nur
        // noch das Werkzeug; dessen Liste erzeugt baue_stadtbau.sh beim Bau aus den Paketen (jede Datei braucht einen Bestandteil).
        var hinweise = Datei("THIRD_PARTY_NOTICES.txt");
        Assert.Contains("- AndroidX (Android Jetpack) (aus der Godot-Bauvorlage 4.8", hinweise, StringComparison.Ordinal);
        Assert.DoesNotContain("- Xamarin.AndroidX.Fragment (", hinweise, StringComparison.Ordinal);
    }

    [Fact]
    public void ExportPresets_AndroidNurArm64_EmulatorNurX86_64()
    {
        var cfg = Datei("src/Stadtbau.Godot/export_presets.cfg");
        string Optionen(string name)
        {
            var m = Regex.Match(cfg, @"\[preset\.(\d+)\]\s+name=""" + Regex.Escape(name) + @"""");
            Assert.True(m.Success, "Preset fehlt: " + name);
            var n = m.Groups[1].Value;
            var start = cfg.IndexOf("[preset." + n + ".options]", StringComparison.Ordinal);
            var ende = cfg.IndexOf("[preset.", start + 10, StringComparison.Ordinal);
            return ende < 0 ? cfg[start..] : cfg[start..ende];
        }
        var android = Optionen("Android");
        var emulator = Optionen("Android Emulator");
        Assert.Contains("architectures/arm64-v8a=true", android, StringComparison.Ordinal);
        Assert.Contains("architectures/x86_64=false", android, StringComparison.Ordinal);
        Assert.Contains("architectures/arm64-v8a=false", emulator, StringComparison.Ordinal);
        Assert.Contains("architectures/x86_64=true", emulator, StringComparison.Ordinal);
        // nie C#-Quelltext in der APK (einbauen.sh bricht sonst ab, Sammelliste 542)
        Assert.Contains("dotnet/include_scripts_content=false", android, StringComparison.Ordinal);
        Assert.Contains("dotnet/include_scripts_content=false", emulator, StringComparison.Ordinal);
    }

    [Fact]
    public void Rueckweg_ZurueckTasteSchreibtEnde_UndJavaWartetAufDieselbeDatei()
    {
        var godot = Datei("src/Stadtbau.Godot/src/Ansicht.Austausch.cs");
        Assert.Contains("NotificationWMGoBackRequest", godot, StringComparison.Ordinal);
        Assert.Contains("GodotAnsicht.EndeSchreiben", godot, StringComparison.Ordinal);
        var java = Datei(Godot + "java/io/github/papst2142cmd/stadtbau/ansicht/Ansicht.java");
        Assert.Contains("\"" + GodotAnsicht.EndeDatei + "\"", java, StringComparison.Ordinal);
        Assert.Contains("\"" + GodotAnsicht.AustauschSchalter + "\"", java, StringComparison.Ordinal);
        // die Probe-Zeit beginnt erst mit der fertigen Stadt (Aufruf nach NochAmRechnen in _Process)
        var haupt = Datei("src/Stadtbau.Godot/src/Ansicht.cs");
        Assert.True(haupt.IndexOf("EndeNachPruefen();", StringComparison.Ordinal) > haupt.IndexOf("if (NochAmRechnen())", StringComparison.Ordinal));
    }

    [Fact]
    public void Austausch_DatenordnerAusDerBefehlszeile_UndEndeDatei()
    {
        var o = Daten.NeueAblage();
        var a = GodotAnsicht.Argumente(o, "p.fisbau");
        Assert.Equal(o.Wurzel, GodotAnsicht.DatenAus(a));
        // Gegenprobe: ohne --daten (oder ohne Wert dahinter) kein Ordner
        Assert.Null(GodotAnsicht.DatenAus(["--", "--projekt", "p.fisbau"]));
        Assert.Null(GodotAnsicht.DatenAus(["--", "--daten"]));
        var ordner = GodotAnsicht.AustauschOrdner(o.Wurzel);
        Assert.Equal(Path.Combine(o.Wurzel, "ansicht_austausch"), ordner);
        Assert.False(File.Exists(Path.Combine(ordner, GodotAnsicht.EndeDatei)));
        GodotAnsicht.EndeSchreiben(ordner, 1234);
        Assert.Equal("1234", File.ReadAllText(Path.Combine(ordner, GodotAnsicht.EndeDatei)));
        Assert.False(File.Exists(Path.Combine(ordner, GodotAnsicht.EndeDatei + ".neu")));
        // ein zweites Ende ersetzt das erste
        GodotAnsicht.EndeSchreiben(ordner, 5678);
        Assert.Equal("5678", File.ReadAllText(Path.Combine(ordner, GodotAnsicht.EndeDatei)));
        // die Befehlszeile des PCs nennt keinen Austausch (dort wartet das Werkzeug auf das Prozessende)
        Assert.DoesNotContain(GodotAnsicht.AustauschSchalter, a);
    }
}
