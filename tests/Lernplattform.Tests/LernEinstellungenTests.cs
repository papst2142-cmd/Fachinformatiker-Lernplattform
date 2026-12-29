using System.Text.RegularExpressions;
using Lernplattform.Core.Design;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W11, Umbau U1 (Plan GU-79 Abschnitt 6 "Einstellungen"): die Lern-Oberflaeche in Godot liest die Farbwelt selbst.
/// Abnahmesaetze: (1) die Uebergabe der App gilt immer zuerst; (2) die Probe-Schalter bleiben wie bisher; (3) ohne beides gilt die
/// Farbwelt aus <c>einstellungen.json</c> im Datenordner, gleich geprueft wie in der App; (4) ohne Datei, bei defekter Datei oder
/// ungueltigen Werten wie bisher bzw. die Vorgabe der App; (5) die Datei wird nie geschrieben, auch nicht bei Defekt.
/// </summary>
public sealed partial class LernEinstellungenTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "lern_einst_" + Guid.NewGuid().ToString("N"));

    public LernEinstellungenTests() => Directory.CreateDirectory(_ordner);

    public void Dispose() => Directory.Delete(_ordner, true);

    private string Datei(string inhalt)
    {
        var pfad = Path.Combine(_ordner, "einstellungen.json");
        File.WriteAllText(pfad, inhalt);
        return pfad;
    }

    [Fact]
    public void Uebergabe_GiltZuerst()
    {
        Datei("""{"darstellung": "dunkel"}""");
        var w = LernEinstellungen.Farbwahl(["--dunkel"], $"{Farbwelt.Hell}|{Farbwelt.Grundfarben[1].Id}|{Farbwelt.Hintergruende[1].Id}", _ordner);
        Assert.Equal((Farbwelt.Hell, Farbwelt.Grundfarben[1].Id, Farbwelt.Hintergruende[1].Id, "app"), (w.Darstellung, w.Grundfarbe, w.Hintergrund, w.Quelle));
    }

    [Fact]
    public void Schalter_VorDatei()
    {
        Datei("""{"darstellung": "dunkel"}""");
        Assert.Equal(Farbwelt.Hell, LernEinstellungen.Farbwahl(["--hell"], null, _ordner).Darstellung);
        Assert.Equal(Farbwelt.Dunkel, LernEinstellungen.Farbwahl(["--dunkel"], "", _ordner).Darstellung);
    }

    [Fact]
    public void Datei_WieInDerApp()
    {
        var einst = new Core.Daten.Einstellungen(_ordner);
        // dieselben Schluessel wie die App: ueber die App-Klasse schreiben, dann in Godot lesen
        Assert.True(einst.Aendern(w =>
        {
            w[Core.Daten.Einstellungen.DarstellungSchluessel] = Farbwelt.Dunkel;
            w[Core.Daten.Einstellungen.GrundfarbeSchluessel] = Farbwelt.Grundfarben[^1].Id;
            w[Core.Daten.Einstellungen.HintergrundSchluessel] = Farbwelt.Hintergruende[^1].Id;
        }));
        var gelesen = einst.Laden();
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("datei", w.Quelle);
        Assert.Equal(Core.Daten.Einstellungen.Darstellung(gelesen), w.Darstellung);
        Assert.Equal(Core.Daten.Einstellungen.Grundfarbe(gelesen), w.Grundfarbe);
        Assert.Equal(Core.Daten.Einstellungen.Hintergrund(gelesen), w.Hintergrund);
        Assert.Equal(Farbwelt.Dunkel, w.Darstellung);
    }

    [Fact]
    public void OhneDatei_VorgabeDerApp()
    {
        // EE-W49 (A 1.68.2, 1:1 wie die App): ohne einstellungen.json startet das Programm wie die App mit deren Vorgaben (Dunkel), vorher Hell
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        var app = new System.Text.Json.Nodes.JsonObject();
        Assert.Equal((Core.Daten.Einstellungen.Darstellung(app), Core.Daten.Einstellungen.Grundfarbe(app), Core.Daten.Einstellungen.Hintergrund(app), "vorgabe"),
            (w.Darstellung, w.Grundfarbe, w.Hintergrund, w.Quelle));
        Assert.Equal((Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund), (w.Darstellung, w.Grundfarbe, w.Hintergrund));
    }

    [Fact]
    public void DefekteDatei_VorgabeUndNichtsGeschrieben()
    {
        var pfad = Datei("{kaputt");
        var vorher = File.ReadAllBytes(pfad);
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("vorgabe", w.Quelle);
        Assert.Equal(Farbwelt.Dunkel, w.Darstellung);   // wie die App bei defekter Datei (Vorgabe)
        Assert.Equal(vorher, File.ReadAllBytes(pfad));
        Assert.Equal(["einstellungen.json"], Directory.GetFiles(_ordner).Select(Path.GetFileName));
    }

    [Fact]
    public void UngueltigeWerte_VorgabeDerApp()
    {
        Datei("""{"darstellung": "lila", "grundfarbe": 5}""");
        var w = LernEinstellungen.Farbwahl([], null, _ordner);
        Assert.Equal("datei", w.Quelle);
        Assert.Equal(Farbwelt.Dunkel, w.Darstellung);   // Vorgabe der App (Einstellungen.Darstellung)
        Assert.Equal(Farbwelt.StandardGrundfarbe, w.Grundfarbe);
    }

    // EE-W11 U1, Schriftgroesse aus den Einstellungen. Abnahmesaetze: (6) die Schriftstufe kommt aus einstellungen.json, gleich geprueft
    // wie in der App, Faktor wie Zustand.SchriftFaktor; (7) der Probe-Schalter --schrift geht vor, aber nur mit gueltiger Stufe;
    // (8) ohne Datei oder bei Defekt "normal" (Faktor 1, alles wie bisher), nichts geschrieben; (9) die Groessen rechnen wie
    // Schrift.Anwenden der App (Groesse x Faktor, Ueberschriften mit derselben Obergrenze), nur auf ganze Punkte gerundet.

    [Fact]
    public void Schrift_AusDerDatei()
    {
        var einst = new Core.Daten.Einstellungen(_ordner);
        Assert.True(einst.Aendern(w => w[Core.Daten.Einstellungen.SchriftSchluessel] = "extra_gross"));
        var w = LernEinstellungen.Schriftwahl([], _ordner);
        Assert.Equal(("extra_gross", 1.6, "datei"), (w.Stufe, w.Faktor, w.Quelle));
        foreach (var stufe in Core.Daten.Einstellungen.Schriftgroessen)
        {
            Datei($$"""{"schriftgroesse": "{{stufe}}"}""");
            Assert.Equal(GodotTeil.TafelModell.TafelSitzung.SchriftFaktor(stufe), LernEinstellungen.Schriftwahl([], _ordner).Faktor);
        }
    }

    [Fact]
    public void Schrift_SchalterVorDatei_NurGueltig()
    {
        Datei("""{"schriftgroesse": "gross"}""");
        Assert.Equal(("riesig", "schalter"), (LernEinstellungen.Schriftwahl(["--schrift", "riesig"], _ordner).Stufe, LernEinstellungen.Schriftwahl(["--schrift", "riesig"], _ordner).Quelle));
        Assert.Equal(("gross", "datei"), (LernEinstellungen.Schriftwahl(["--schrift", "winzig"], _ordner).Stufe, LernEinstellungen.Schriftwahl(["--schrift", "winzig"], _ordner).Quelle));
        Assert.Equal("datei", LernEinstellungen.Schriftwahl(["--schrift"], _ordner).Quelle);
    }

    [Fact]
    public void Schrift_OhneDateiOderDefekt_Normal()
    {
        Assert.Equal(("normal", 1.0, "vorgabe"), Tupel(LernEinstellungen.Schriftwahl([], _ordner)));
        var pfad = Datei("{kaputt");
        Assert.Equal(("normal", 1.0, "vorgabe"), Tupel(LernEinstellungen.Schriftwahl([], _ordner)));
        Assert.Equal("{kaputt", File.ReadAllText(pfad));
        Datei("""{"schriftgroesse": 3}""");
        Assert.Equal(("normal", 1.0, "datei"), Tupel(LernEinstellungen.Schriftwahl([], _ordner)));
        Assert.Equal(["einstellungen.json"], Directory.GetFiles(_ordner).Select(Path.GetFileName));
    }

    private static (string, double, string) Tupel(LernSchriftwahl w) => (w.Stufe, w.Faktor, w.Quelle);

    [GeneratedRegex("""Hoechstens = new Dictionary<string, double>\(StringComparer.Ordinal\)\s*\{(?<t>[^}]*)\}""")]
    private static partial Regex HoechstensApp();

    [GeneratedRegex("""Grundgroessen = new Dictionary<string, double>\(StringComparer.Ordinal\)\s*\{(?<t>[^}]*)\}""")]
    private static partial Regex GrundgroessenApp();

    private static Dictionary<string, int> Werte(Regex muster)
    {
        var m = muster.Match(File.ReadAllText(Path.Combine(Pfade.Wurzel, "src/Lernplattform.App/Design/Schrift.cs")));
        Assert.True(m.Success);
        return Regex.Matches(m.Groups["t"].Value, """\["(?<n>\w+)"\] = (?<w>\d+)""").ToDictionary(x => x.Groups["n"].Value, x => int.Parse(x.Groups["w"].Value));
    }

    [Fact]
    public void Schrift_GroessenWieDieApp()
    {
        // Obergrenzen der App (Schrift.Hoechstens, nach Namen) = Obergrenzen hier (nach Grundgroesse)
        var grund = Werte(GrundgroessenApp());
        var grenzen = Werte(HoechstensApp());
        Assert.Equal(grenzen.ToDictionary(g => grund[g.Key], g => g.Value).OrderBy(x => x.Key), LernEinstellungen.Hoechstens.OrderBy(x => x.Key));
        foreach (var stufe in Core.Daten.Einstellungen.Schriftgroessen)
        {
            var f = GodotTeil.TafelModell.TafelSitzung.SchriftFaktor(stufe);
            foreach (var (name, g) in grund)
            {
                // Formel von Schrift.Anwenden: Ueberschriften max(g, min(grenze, g x f)), sonst g x f
                var app = grenzen.TryGetValue(name, out var grenze) ? Math.Max(g, Math.Min(grenze, g * f)) : g * f;
                Assert.True(Math.Abs(LernEinstellungen.Groesse(g, f) - app) <= 0.5, $"{stufe} {name}: {LernEinstellungen.Groesse(g, f)} gegen {app}");
            }
        }
        // Normal = unveraendert (bisherige Bilder bleiben gleich)
        Assert.All(grund.Values, g => Assert.Equal(g, LernEinstellungen.Groesse(g, 1.0)));
        Assert.Equal(46, LernEinstellungen.Mitwachsen(46, 1.0));
        Assert.Equal(74, LernEinstellungen.Mitwachsen(46, 1.6));   // 73,6
        Assert.Equal(28, LernEinstellungen.Groesse(18, 2.0));      // Gross hoechstens 28
        Assert.Equal(28, LernEinstellungen.Groesse(14, 2.0));
    }
}
