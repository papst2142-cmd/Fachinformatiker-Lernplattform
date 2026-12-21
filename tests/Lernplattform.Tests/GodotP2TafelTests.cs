using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 (Weisung GP-59 Punkte 1b und 4b, Teil P2-C): die Spiel-Tafel im Godot-Teil ist die Tafel des alten Spiels. Geprueft wird
/// Nicos Ziel "dieselbe Tafel, dieselben Beschriftungen, derselbe Ablauf der Figur-Anlage": (1) jede Beschriftung der App-Tafel steht
/// auch in der Godot-Tafel (bis auf eine feste Liste rein technischer Zeichenketten), (2) die Figur-Anlage ueber die Godot-Tafel legt
/// denselben Spielstand an wie die App (gleiche Ereignisse in gleicher Reihenfolge, danach spielbar), (3) die Schriftstufen haben
/// dieselben Faktoren wie in der App.
/// </summary>
public sealed partial class GodotP2TafelTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    [GeneratedRegex("""(?<![\w@$])"((?:[^"\\\n]|\\.)*)"(?!")""")]
    private static partial Regex Zeichenkette();

    [GeneratedRegex(@"(?m)^\s*//[^\n]*")]
    private static partial Regex Kommentarzeile();

    [GeneratedRegex(@"\\u([0-9a-fA-F]{4})")]
    private static partial Regex Unicode();

    private static HashSet<string> Zeichenketten(IEnumerable<string> dateien)
    {
        var menge = new HashSet<string>(StringComparer.Ordinal);
        foreach (var datei in dateien)
        {
            var text = Kommentarzeile().Replace(File.ReadAllText(datei), "");
            foreach (Match m in Zeichenkette().Matches(text))
            {
                var wert = Unicode().Replace(m.Groups[1].Value, u => ((char)Convert.ToInt32(u.Groups[1].Value, 16)).ToString());
                menge.Add(wert.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal));
            }
        }
        return menge;
    }

    /// <summary>
    /// Zeichenketten der App-Tafel, die in der Godot-Tafel fehlen duerfen: Spaltenangaben und Ressourcennamen von Avalonia, die
    /// Godot anders zeichnet (Grid-Spalten, Pinsel, Symbol-Pfade, die Godot als Symbol mit Haken/Kreuz zeichnet). Keine Beschriftung.
    /// </summary>
    private static readonly string[] NurApp =
    [
        "Auto,*,Auto", "Auto,Auto", "Hex.", "Pinsel.bg", "Pinsel.text", "Schrift.Normal", "VerlaufW.", "chevron_right",
        "M12 2C6.47 2 2 6.47 2 12s4.47 10 10 10 10-4.47 10-10S17.53 2 12 2zm5 13.59L15.59 17 12 13.41 8.41 17 7 15.59 10.59 12 7 8.41 8.41 7 12 10.59 15.59 7 17 8.41 13.59 12 17 15.59z",
        "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z",
    ];

    /// <summary>Dateien der App-Tafel ohne Gegenstueck im Godot-Teil: Probe (Start-Test der App), Formen und Kopfzeile (Avalonia-Zeichnen).</summary>
    private static readonly string[] OhneGegenstueck = ["SpielTafel.Probe.cs", "Formen.cs", "KopfZeile.cs"];

    [Fact]
    public void Beschriftungen_WieDieAppTafel()
    {
        // A 1.67.0: Kopie der geloeschten App-Tafel vom Stand A 1.66.3 (gleiche Dateien, Endung .txt)
        var app = Directory.GetFiles(Path.Combine(AltesSpiel.Ordner, "Tafel"), "*.cs.txt")
            .Where(d => !OhneGegenstueck.Contains(Path.GetFileName(d)[..^4], StringComparer.Ordinal)).ToList();
        var godot = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Logik"), "Tafel*.cs");
        Assert.True(app.Count >= 14, "App-Tafel nicht gefunden: " + app.Count);
        var fehlt = Zeichenketten(app).Except(Zeichenketten(godot)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(NurApp.Order(StringComparer.Ordinal), fehlt);
    }

    /// <summary>Die Liste der App-Dateien ohne Gegenstueck ist nicht veraltet (die Dateien gibt es noch).</summary>
    [Fact]
    public void OhneGegenstueck_GibtEsInDerApp()
    {
        foreach (var datei in OhneGegenstueck)
        {
            Assert.True(File.Exists(AltesSpiel.Pfad("Tafel/" + datei)), datei);
        }
    }

    private static List<string> Ereignisse(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        b.CommandText = "SELECT typ, daten FROM spiel_ereignisse ORDER BY id";
        var liste = new List<string>();
        using var r = b.ExecuteReader();
        while (r.Read())
        {
            liste.Add(r.GetString(0) + "|" + r.GetString(1));
        }
        return liste;
    }

    private static Button KnopfMit(Tafel t, string text) =>
        Baum.Knopf(t.Teile, text) ?? throw new InvalidOperationException("Knopf fehlt: " + text + " | " + string.Join(" / ", t.Teile.SelectMany(Baum.Texte)));

    /// <summary>
    /// Platzwahl, "Starten", Name eintippen, "Los geht's": wie in der App. Danach hat Platz 1 eine Figur "Nico", der Kern oeffnet neu
    /// (vorher nur ansehen, jetzt spielbar), und die Ereignisse sind dieselben wie beim Anlegen ueber die Spielverwaltung mit dem
    /// Aussehen, das die Tafel vorschlaegt (ein Durchgang, ein Profil, sonst nichts).
    /// </summary>
    [Fact]
    public void FigurAnlage_LegtDenSpielstandWieDieAppAn()
    {
        using var ordner = new TempOrdner();
        var kern = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Equal(SpielAnbindung.GrundOhneFigur, kern.NurAnsehen);
        var sitzung = new TafelSitzung(kern, Grundlage.Value, ordner.Pfad);
        var neuOeffnen = 0;
        sitzung.NeuOeffnen += () => neuOeffnen++;
        var tafel = new Tafel(sitzung, () => { });
        tafel.Gezeigt();
        var texte = tafel.Teile.SelectMany(Baum.Texte).ToList();
        Assert.Contains(Spielstaende.Titel, texte);
        Assert.Equal(3, texte.Count(x => x == "Starten"));

        KnopfMit(tafel, "Starten").Klick!();
        texte = [.. tafel.Teile.SelectMany(Baum.Texte)];
        Assert.Contains("EINMALIG", texte);
        Assert.Contains("DEINE SPIELFIGUR", texte);
        var name = tafel.Teile.SelectMany(Baum.Alle).OfType<TextBox>().Single();
        name.Eintippen("Nico");
        KnopfMit(tafel, "Los geht's").Klick!();
        Assert.Equal(1, neuOeffnen);
        var stand = kern.Verwaltung.Stand;
        Assert.Equal("Nico", stand.Profil?["name"]?.ToString());
        var aussehen = (PyObjekt)stand.Profil!["aussehen"]!;
        kern.Beenden();
        var godot = Ereignisse(ordner.Pfad);

        // derselbe Spielstand ueber die Spielverwaltung (wie "Figur anlegen" der App)
        using var vergleich = new TempOrdner();
        var a = SpielAnbindung.Oeffnen(vergleich.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", aussehen, Core.Spiel.Ereignisse.Normal);
        a.Beenden();
        Assert.Equal(Ereignisse(vergleich.Pfad), godot);

        // danach spielbar (nicht mehr nur ansehen)
        var neu = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(neu.NurAnsehen);
        Assert.NotNull(neu.Spiel);
        neu.Beenden();
    }

    /// <summary>Die Godot-Tafel schreibt nie in einstellungen.json (das macht nur die App).</summary>
    [Fact]
    public void Sitzung_SchreibtKeineEinstellungen()
    {
        using var ordner = new TempOrdner();
        var kern = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        var sitzung = new TafelSitzung(kern, Grundlage.Value, ordner.Pfad);
        Assert.False(sitzung.Aendere(w => w["test"] = 1));
        kern.Beenden();
        Assert.False(File.Exists(Path.Combine(ordner.Pfad, "einstellungen.json")));
    }

    [GeneratedRegex("""SchriftFaktor\(string id\) => id switch\s*\{(?<t>[^}]*)\}""")]
    private static partial Regex FaktorTabelle();

    private static string Tabelle(string datei)
    {
        var m = FaktorTabelle().Match(File.ReadAllText(Path.Combine(Pfade.Wurzel, datei)));
        Assert.True(m.Success, datei);
        return Regex.Replace(m.Groups["t"].Value, @"\s+", " ").Trim();
    }

    /// <summary>Schriftstufen wie die App (Zustand.SchriftFaktor), damit die Tafel bei "gross" usw. gleich umbricht.</summary>
    [Fact]
    public void Schriftfaktor_WieDieApp()
    {
        Assert.Equal(Tabelle("src/Lernplattform.App/Programm/Zustand.cs"), Tabelle("src/Lernplattform.Godot/src/Logik/TafelSitzung.cs"));
        Assert.Equal(1.6, TafelSitzung.SchriftFaktor("extra_gross"));
        Assert.Equal(1.0, TafelSitzung.SchriftFaktor("normal"));
    }

    private static PyObjekt Aussehen(string frisur, string oberteil) =>
        new() { { "haut", "hell" }, { "frisur", frisur }, { "haarfarbe", "rot" }, { "oberteil", oberteil }, { "kreis", "cyan" } };

    /// <summary>Eine Figur-Quelle (Frage 2a aus GP-49): Kapselfarben aus demselben Figurbild wie die Tafel.</summary>
    [Fact]
    public void Kapsel_FarbenAusDemFigurbild()
    {
        var bild = SpielBilder.Avatar(Aussehen("kurz", "pink"));
        var (koerper, kopf, haar) = FigurAnlageFarben.Kapsel(Aussehen("kurz", "pink"));
        Assert.Equal("#F472B6", koerper);
        Assert.Contains(bild, t => t.Art == "oval" && t.Farbe == kopf);
        Assert.NotEqual(kopf, haar);
        Assert.Contains(bild, t => t.Farbe == haar);
        Assert.Equal("#22D3EE", FigurAnlageFarben.Kapsel(Aussehen("locken", "cyan")).Koerper);
        Assert.Equal(haar, FigurAnlageFarben.Kapsel(Aussehen("locken", "cyan")).Haar);
        // ohne Haar: Haar = Kopf
        var glatze = FigurAnlageFarben.Kapsel(Aussehen("glatze", "gruen"));
        Assert.Equal(glatze.Kopf, glatze.Haar);
        // ohne Aussehen: Vorgabe wie in der App, ohne Fehler
        Assert.StartsWith("#", FigurAnlageFarben.Kapsel(null).Koerper, StringComparison.Ordinal);
    }

    /// <summary>
    /// Handlung "lernen" (Schreibtisch/Lernplatz) nimmt den Weg in den Lernteil wie die App (SpielWege.Karten ohne Fachbereich und
    /// Thema); im Godot-Teil beendet dieser Weg die Runde und die App oeffnet die Karteikarten (Haupt.LernWege, GP-P2).
    /// </summary>
    [Fact]
    public void Lernen_NimmtDenWegInDenLernteil()
    {
        using var ordner = new TempOrdner();
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", Aussehen("kurz", "cyan"), Core.Spiel.Ereignisse.Normal);
        a.Beenden();
        var kern = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.NotNull(kern.Spiel);
        var wege = new List<string>();
        var tafel = new Tafel(new TafelSitzung(kern, Grundlage.Value, ordner.Pfad), () => { },
            new SpielWege((fach, thema) => wege.Add("karten|" + fach + "|" + thema), t => wege.Add("treffer|" + t.Titel)));
        tafel.AktionAusfuehren("lernen");
        kern.Beenden();
        Assert.Equal(["karten||"], wege);
    }
}
