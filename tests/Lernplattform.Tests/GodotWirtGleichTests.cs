using System.Text.RegularExpressions;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.3 (Weisung EE-W50 Punkt 4, Ursache Meldung EE-36): Fehlerart "Verhalten des alten Wirts still nicht uebernommen". Seit
/// A 1.68.0 ersetzt der Godot-Teil MainView und die Seiten der App. Durchgerutscht sind Dinge, die die App am Wirt (MainView) bzw. an
/// einer Seite tut und die im Godot-Teil nur als Vermerk ("folgen mit U4") oder gar nicht standen: die Hinweiskarten der Startseite,
/// der Wechsel der Fachrichtung ohne Neustart (niemand hoerte auf Zustand.AusbildungGeaendert/InhalteGeaendert), das Neurechnen
/// nach einem Abgleich (AbgleichDienst.Fertig) und Optionen-Treffer der Suche. Der Godot-Teil laeuft ohne Godot nicht, darum
/// lesen diese Waechter den Quelltext beider Seiten; jeder hat eine Gegenprobe mit dem Stand A 1.68.2 (ohne die neuen Dateien bzw.
/// Zweige rot).
/// </summary>
public class GodotWirtGleichTests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    private static string Lesen(string pfad) => File.ReadAllText(Path.Combine(Wurzel(), pfad));

    private static readonly Regex Anmeldung = new(@"\b(Zustand|AbgleichDienst|UpdateDienst|VerknuepfungDienst)\.(\w+) \+=", RegexOptions.Compiled);

    private static HashSet<string> Anmeldungen(IEnumerable<string> dateien) =>
        [.. dateien.SelectMany(d => Anmeldung.Matches(Lesen(d)).Select(m => m.Groups[1].Value + "." + m.Groups[2].Value))];

    /// <summary>Die Dateien des Godot-Teils, die MainView der App ersetzen (Start, Seitenwahl, Rahmen).</summary>
    private static IEnumerable<string> GodotWirt(params string[] ohne)
    {
        var lernen = Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen");
        return Directory.GetFiles(lernen, "LernStart*.cs").Concat(Directory.GetFiles(Path.Combine(lernen, "Seiten"), "Seiten*.cs"))
            .Append(Path.Combine(lernen, "LernRahmen.cs"))
            .Where(d => !ohne.Contains(Path.GetFileName(d)))
            .Select(d => Path.GetRelativePath(Wurzel(), d));
    }

    private static readonly string[] MainView = ["src/Lernplattform.App/Views/MainView.axaml.cs"];

    [Fact]
    public void JedesEreignisDesWirts_HatImGodotTeilEinenHoerer()
    {
        var app = Anmeldungen(MainView);
        Assert.Contains("Zustand.AusbildungGeaendert", app);   // die Liste ist nicht leer gelesen
        var fehlt = app.Except(Anmeldungen(GodotWirt())).Order().ToList();
        Assert.True(fehlt.Count == 0, "MainView der App hoert auf, der Godot-Teil (LernStart, Seitenwahl, LernRahmen) nicht: " + string.Join(", ", fehlt));
    }

    [Fact]
    public void Gegenprobe_StandA1682_OhneSeitenSicht_Rot()
    {
        var fehlt = Anmeldungen(MainView).Except(Anmeldungen(GodotWirt("Seiten.Sicht.cs"))).Order().ToList();
        Assert.Equal(["AbgleichDienst.Fertig", "Zustand.AusbildungGeaendert", "Zustand.InhalteGeaendert"], fehlt);
    }

    private static HashSet<string> KartenNamen(string code) =>
        [.. Regex.Matches(code, "karte\\.Name = \"(\\w+)\"").Select(m => m.Groups[1].Value)];

    private static string GodotDashboard(bool mitHinweiskarten) =>
        string.Concat(Directory.GetFiles(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen/Seiten"), "DashboardSeite*.cs")
            .Where(d => mitHinweiskarten || !d.EndsWith("DashboardSeite.Fachrichtung.cs", StringComparison.Ordinal))
            .Select(File.ReadAllText));

    [Fact]
    public void JedeBenannteKarteDerStartseite_GibtEsImGodotTeil()
    {
        var app = KartenNamen(Lesen("src/Lernplattform.App/Views/DashboardSeite.cs"));
        Assert.Equal(["FachrichtungFehlt", "FachrichtungOffen", "FachrichtungsHinweis"], app.Order());
        var godot = GodotDashboard(true);
        var fehlt = app.Where(n => !godot.Contains('"' + n + '"', StringComparison.Ordinal)).ToList();
        Assert.True(fehlt.Count == 0, "Karten der Startseite fehlen im Godot-Teil: " + string.Join(", ", fehlt));
    }

    [Fact]
    public void Gegenprobe_StartseiteOhneHinweiskarten_Rot()
    {
        var godot = GodotDashboard(false);
        Assert.All(KartenNamen(Lesen("src/Lernplattform.App/Views/DashboardSeite.cs")),
            n => Assert.DoesNotContain('"' + n + '"', godot, StringComparison.Ordinal));
    }

    /// <summary>Faelle eines switch (case X:) zwischen <paramref name="anfang"/> und dem ersten "default:" danach.</summary>
    private static HashSet<string> Faelle(string code, string anfang)
    {
        var a = code.IndexOf(anfang, StringComparison.Ordinal);
        Assert.True(a >= 0, anfang + " fehlt");
        var b = code.IndexOf("default:", a, StringComparison.Ordinal);
        return [.. Regex.Matches(code[a..b], @"case ([\w.]+):").Select(m => m.Groups[1].Value.Split('.')[^2] + "." + m.Groups[1].Value.Split('.')[^1])];
    }

    [Fact]
    public void JedeArtVonSuchtreffern_OeffnetImGodotTeil()
    {
        var app = Faelle(Lesen(MainView[0]), "switch (treffer.Art)");
        Assert.Contains("Optionen.SucheArt", app);
        var godot = Faelle(Lesen("src/Lernplattform.Godot/Lernen/Seiten/Seiten.cs"), "switch (treffer.Art)");
        var fehlt = app.Except(godot).Order().ToList();
        Assert.True(fehlt.Count == 0, "Suchtreffer dieser Art oeffnen im Godot-Teil nichts (SEITEN fehlt Treffer): " + string.Join(", ", fehlt));
    }

    /// <summary>
    /// Vermerke "folgt mit ..."/"folgen mit ..." im Lernteil des Godot-Teils sind verschobene Arbeit ohne Nummer; sie verschwanden aus
    /// dem Blick (Hinweiskarten "folgen mit U4", A 1.68.0 bis 1.68.2). Erlaubt nur mit einer Sammelliste-Nummer in derselben Zeile.
    /// </summary>
    [Fact]
    public void KeinVerschobenerVermerkOhneSammellisteNummer()
    {
        var funde = new List<string>();
        foreach (var datei in Directory.GetFiles(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen"), "*.cs", SearchOption.AllDirectories))
        {
            var zeilen = File.ReadAllLines(datei);
            for (var i = 0; i < zeilen.Length; i++)
            {
                if (VerschobenOhneNummer(zeilen[i]))
                {
                    funde.Add(Path.GetFileName(datei) + ":" + (i + 1) + " " + zeilen[i].Trim());
                }
            }
        }
        Assert.True(funde.Count == 0, "Verschobene Arbeit ohne Sammelliste-Nummer:\n" + string.Join("\n", funde));
    }

    private static bool VerschobenOhneNummer(string zeile) =>
        Regex.IsMatch(zeile, @"\bfolg(t|en) (mit|spaeter|später)\b", RegexOptions.IgnoreCase) && !Regex.IsMatch(zeile, @"Sammelliste \d+|SL \d+");

    [Fact]
    public void Gegenprobe_VermerkDesStandsA1682_WirdErkannt()
    {
        Assert.True(VerschobenOhneNummer("/// Hinweiskarten (Fachrichtungs-Paket) folgen mit U4 (Pakete)."));
        Assert.True(VerschobenOhneNummer("/// und Optionen folgen mit ihren Seiten (bis dahin Zeile \"SEITEN fehlt\")."));
        Assert.False(VerschobenOhneNummer("// folgt mit Sammelliste 654"));
    }

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 4b): die App legt die Scrollleiste einer Seite ueber den rechten Rand, Godot daneben. Jede Lernseite, die
    /// selbst ein ScrollContainer mit einem Rand ("rand") ist, gleicht das aus (AppStil.RandNebenLeiste bzw. das aeltere RandRechts);
    /// bis A 1.68.2 fehlte es auf neun Seiten (Karten 6 schmaler, Fortschritt am Tablet zwei statt drei Kacheln je Reihe).
    /// </summary>
    [Fact]
    public void JedeRollendeSeite_GleichtDieScrollleisteAus()
    {
        var seiten = RollendeSeiten(d => Lesen(d));
        Assert.True(seiten.Count >= 14, "zu wenige rollende Seiten gefunden: " + seiten.Count);
        var fehlt = seiten.Where(s => !Ausgeglichen(s.Text)).Select(s => s.Datei).ToList();
        Assert.True(fehlt.Count == 0, "Seiten ohne Ausgleich der Scrollleiste: " + string.Join(", ", fehlt));
    }

    [Fact]
    public void Gegenprobe_FortschrittOhneAusgleich_WirdErkannt()
    {
        var seiten = RollendeSeiten(d => d.EndsWith("FortschrittSeite.cs", StringComparison.Ordinal)
            ? Lesen(d).Replace("AppStil.RandNebenLeiste(this, rand);", "", StringComparison.Ordinal) : Lesen(d));
        Assert.Equal(["FortschrittSeite.cs"], seiten.Where(s => !Ausgeglichen(s.Text)).Select(s => s.Datei));
    }

    private static List<(string Datei, string Text)> RollendeSeiten(Func<string, string> lesen) =>
        [.. Directory.GetFiles(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen"), "*.cs", SearchOption.AllDirectories)
            .Select(d => (Datei: Path.GetFileName(d), Text: lesen(Path.GetRelativePath(Wurzel(), d))))
            .Where(s => Regex.IsMatch(s.Text, @"class \w+ : ScrollContainer") && s.Text.Contains("AddChild(rand);", StringComparison.Ordinal))];

    private static bool Ausgeglichen(string text) =>
        text.Contains("RandNebenLeiste(this, rand", StringComparison.Ordinal) || text.Contains("void RandRechts()", StringComparison.Ordinal);
}
