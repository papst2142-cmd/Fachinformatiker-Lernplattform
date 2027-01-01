namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W15 Antwort 4: die Zusage im Eintrag Optionen &gt; „Arkade“ („Lernstand bleibt unberuehrt“) mit Test belegen. Abnahmesaetze:
/// (1) kein Teil des Arkade-Wegs (Lader, Kontext, Spiele der Grundlage, Haken der Lern-Oberflaeche, Android-Kopie) oeffnet den Lernstand
/// oder kennt die Lernstand-Datei; (2) die Lern-Oberflaeche, in der die Arkade-Liste steht, liest den Lernstand nur als Kopie unter tmp
/// (genau eine Stelle oeffnet ihn, und zwar die Kopie); (3) die Spielstaende der Arkade liegen unter <c>user://arkade/</c>, nicht im
/// Datenordner der App; (4) aus der App geht der Godot-Teil bei lern_probe/arkade in die Lern-Oberflaeche, bevor der Spielstand
/// (<c>SpielAnbindung</c>, schreibt lernplattform.db) geoeffnet wird. Den Lauf selbst belegt die Probe
/// <c>werkzeuge/godot/arkade_lernstand.sh</c> (Weg wie aus der App, Pruefsumme und Aenderungszeit vorher/nachher, mit Gegenprobe).
/// </summary>
public sealed class ArkadeLernstandTests
{
    private static readonly string Wurzel = WurzelSuchen();

    private static string WurzelSuchen()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props")))
        {
            d = d.Parent;
        }
        return d!.FullName;
    }

    private static string Godot(string pfad) => Path.Combine(Wurzel, "src", "Lernplattform.Godot", pfad);

    /// <summary>Alle Dateien des Arkade-Wegs: die Grundlage und die Spiele unter src/Arkade, dazu die Haken der Lern-Oberflaeche.</summary>
    public static IEnumerable<string> ArkadeWeg() =>
        Directory.EnumerateFiles(Godot(Path.Combine("src", "Arkade")), "*.cs", SearchOption.AllDirectories)
            .Concat(new[] { "LernArkadeStart.cs", "LernStart.Arkade.cs", "ArkadeApk.cs" }.Select(n => Godot(Path.Combine("Lernen", n))))
            .Order(StringComparer.Ordinal);

    [Fact]
    public void ArkadeWeg_OeffnetKeinenLernstand()
    {
        var dateien = ArkadeWeg().ToList();
        Assert.True(dateien.Count > 20, "Arkade-Weg zu klein gefunden: " + dateien.Count);
        string[] verboten = ["new Lernstand(", "LernstandSchreiber", "Lernstand.DateiName", "lernplattform.db", "Ablage.Datenordner", "SpielAnbindung", "Spielschlange"];
        var funde = new List<string>();
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(datei);
            Assert.True(File.Exists(datei), datei);
            funde.AddRange(verboten.Where(v => text.Contains(v, StringComparison.Ordinal)).Select(v => Path.GetRelativePath(Wurzel, datei) + ": " + v));
        }
        Assert.Empty(funde);
    }

    [Fact]
    public void LernOberflaeche_LiestLernstandNurAlsKopie()
    {
        var lernen = Directory.EnumerateFiles(Godot("Lernen"), "*.cs").ToDictionary(d => Path.GetFileName(d), File.ReadAllText);
        var oeffnen = lernen.Where(e => e.Value.Contains("new Lernstand(", StringComparison.Ordinal)).Select(e => e.Key).ToList();
        Assert.Equal(["LernDaten.cs"], oeffnen);
        var daten = lernen["LernDaten.cs"];
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(daten, @"new Lernstand\("));
        Assert.Contains("var stand = new Lernstand(kopie);", daten, StringComparison.Ordinal);
        Assert.Contains("Path.Combine(Path.GetTempPath(), \"lernprobe_\"", daten, StringComparison.Ordinal);
        Assert.Contains("File.Copy(quelle + endung, kopie + endung, true);", daten, StringComparison.Ordinal);
        // die Uebung bekommt keinen Schreiber (dritter Wert null): Antworten werden nirgends gespeichert
        Assert.Contains("new Uebung(inhalte, () => buch, null,", daten, StringComparison.Ordinal);
        Assert.DoesNotContain(lernen, e => e.Value.Contains("SpielAnbindung", StringComparison.Ordinal));
    }

    [Fact]
    public void ArkadeSpielstaende_ImEigenenOrdner()
    {
        var start = File.ReadAllText(Godot(Path.Combine("Lernen", "LernArkadeStart.cs")));
        Assert.Contains("Speicherort = $\"user://arkade/{spiel.Kennung}/\"", start, StringComparison.Ordinal);
        var apk = File.ReadAllText(Godot(Path.Combine("Lernen", "ArkadeApk.cs")));
        Assert.Contains("public const string Ziel = \"user://arkade_pakete\";", apk, StringComparison.Ordinal);
    }

    [Fact]
    public void AusDerApp_LernOberflaeche_VorDemSpielstand()
    {
        var haupt = File.ReadAllText(Godot(Path.Combine("src", "Haupt.cs")));
        var ready = haupt.IndexOf("public override void _Ready()", StringComparison.Ordinal);
        var weiche = haupt.IndexOf("if (!_lernstartGezeigt && LernProbeGewuenscht())", ready, StringComparison.Ordinal);
        var szene = haupt.IndexOf("\"res://Lernen/LernStart.tscn\");", weiche, StringComparison.Ordinal);
        var zurueck = haupt.IndexOf("return;", szene, StringComparison.Ordinal);
        var austausch = haupt.IndexOf("AustauschStart()", ready, StringComparison.Ordinal);
        Assert.True(ready >= 0 && weiche > ready && szene > weiche && zurueck > szene, "Weiche zur Lern-Oberflaeche in Haupt._Ready nicht gefunden");
        Assert.True(austausch > zurueck, "Weiche muss vor AustauschStart und dem Aufbau der Stadt stehen");
        Assert.DoesNotContain("SpielAnbindung", haupt[ready..zurueck], StringComparison.Ordinal);
    }

    /// <summary>
    /// A 1.69.1 (Weisung EE-W62j F1 a): die Probe nimmt genau die zwei Messdateien des Lernteils aus, ihre Namen aus den Konstanten
    /// (kein fest geschriebener Name, keine weitere Ausnahme); die Lernstand-Datei und die Einstellungen sind nie darunter.
    /// </summary>
    [Fact]
    public void Probe_NimmtNurDieZweiMessdateienAus()
    {
        var skript = File.ReadAllText(Path.Combine(Wurzel, "werkzeuge", "godot", "arkade_lernstand.sh"));
        Assert.Contains("Diagnose/ScrollBildZeiten.cs", skript, StringComparison.Ordinal);
        Assert.Contains("Diagnose/SeitenwechselZeiten.cs", skript, StringComparison.Ordinal);
        Assert.Contains("[ \"${#MESS[@]}\" = 2 ]", skript, StringComparison.Ordinal);
        Assert.Contains("if [ \"$f\" = \"${MESS[0]}\" ] || [ \"$f\" = \"${MESS[1]}\" ]; then continue; fi", skript, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(skript, "continue"));
        foreach (var name in new[] { Core.Diagnose.ScrollBildZeiten.DateiName, Core.Diagnose.SeitenwechselZeiten.DateiName })
        {
            Assert.DoesNotContain(name, skript, StringComparison.Ordinal);
            Assert.NotEqual(Core.Daten.Lernstand.DateiName, name);
            Assert.NotEqual(Core.Daten.Einstellungen.DateiName, name);
        }
    }
}
