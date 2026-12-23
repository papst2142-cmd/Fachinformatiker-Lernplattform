using System.Text.RegularExpressions;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.84.0 (Meldung GU-55, Weisung GU-45q): beim Umzug des Werkzeugs nach Godot verschwindet keine Funktion still. Jeder Textbaustein,
/// den das alte Fenster (S 0.83.0) benutzt hat, kommt im neuen Fenster vor oder steht hier mit Grund.
/// </summary>
public partial class TextbausteineTests
{
    private const string EinFenster = "die Wahl zwischen altem und neuem 3D-Fenster gibt es nicht mehr, 3D steht im selben Fenster";
    private const string Leiste = "die Knoepfe stehen einzeln im Bild und verdecken nichts, es gibt keine Leiste zum Einklappen";
    private const string Kamera = "statt der Karte „Ansicht“ stehen + − und „Ganze Stadt“ unten im Bild";
    private const string Vorschau = "statt drei Auswahlfeldern der Knopf „Sommer, Tag ▾“ unten im 3D-Bild (GodotAnsicht.Jahreszeiten, Feste)";
    private const string NurKarte = "der Knopf ist in 3D weg statt nur eine Meldung zu zeigen";
    private const string OhneFigur = "keine Figur im Werkzeug (Weisung P12-996)";

    private static readonly Dictionary<string, string> Weg = new()
    {
        ["Ansicht3DOhneGrafik"] = EinFenster,
        ["AnsichtGodotFehler"] = EinFenster,
        ["AnsichtGodotFertig"] = EinFenster,
        ["AnsichtGodotLaeuft"] = EinFenster,
        ["AnsichtNichtVerfuegbar"] = EinFenster,
        ["AnsichtText"] = EinFenster,
        ["AnsichtWahl"] = EinFenster,
        ["EntwurfStelle"] = "steht in Stadtbau.Core (Fundtexte des Entwurfs), das neue Fenster zeigt sie unveraendert",
        ["FarbeKnopfTipp"] = "„Farbe“ steht offen rechts in der Auswahl",
        ["FarbeZu"] = "„Farbe“ steht offen rechts in der Auswahl",
        ["Fest"] = Vorschau,
        ["FigurLaufen"] = OhneFigur,
        ["GrenzenAufklappen"] = "der Knopf heisst jetzt „Grenzen n %“ (GrenzenProzent)",
        ["GrenzenAufklappenTipp"] = "der Knopf heisst jetzt „Grenzen n %“ (GrenzenProzent)",
        ["GrenzenEinklappenTipp"] = "der Knopf heisst jetzt „Grenzen n %“ (GrenzenProzent)",
        ["GrenzenLiveName"] = "der Knopf „Grenzen n %“ traegt den Namen fuer den Screenreader selbst",
        ["GrenzenNochNicht"] = "„Grenzen messen“ antwortet in der Meldezeile",
        ["Innen3DFigurTipp"] = OhneFigur,
        ["Jahreszeit"] = Vorschau,
        ["KameraAufklappen"] = Kamera,
        ["KameraAufklappenTipp"] = Kamera,
        ["KameraEinklappen"] = Kamera,
        ["KameraEinklappenTipp"] = Kamera,
        ["KameraKarte"] = Kamera,
        ["KeinFest"] = Vorschau,
        ["LeisteAufgeklapptAnsage"] = Leiste,
        ["LeisteAufklappen"] = Leiste,
        ["LeisteAufklappenText"] = Leiste,
        ["LeisteAufklappenTipp"] = Leiste,
        ["LeisteEingeklapptAnsage"] = Leiste,
        ["LeisteEinklappen"] = Leiste,
        ["LeisteEinklappenTipp"] = Leiste,
        ["LeisteWerkzeuge"] = "Maßband, Notiz, Plätze und Stadtteil-Namen stehen unter „Wählen ▾“",
        ["NotizNurDraufsicht"] = NurKarte,
        ["NurHandy"] = "das neue Fenster laesst sich auch in Handy-Groesse bedienen",
        ["NurHandyText"] = "das neue Fenster laesst sich auch in Handy-Groesse bedienen",
        ["PlaetzeNurDraufsicht"] = NurKarte,
        ["ProbeLaufenHinweis"] = OhneFigur,
        ["ProjektTitel"] = "oben steht nur noch der Name des Projekts",
        ["SpeicherStand"] = "heisst jetzt GespeichertKurz",
        ["SpielMenueAuf"] = "die drei Seiten stehen in der Kopfzeile, keine Seitenleiste",
        ["SpielMenueZu"] = "die drei Seiten stehen in der Kopfzeile, keine Seitenleiste",
        ["SpielRaum3DKnopf"] = "„Raum | 3D“ in der Kopfzeile gilt auch fuer Raeume des Spiels",
        ["StadtteilNamenNurDraufsicht"] = NurKarte,
        ["Vorschau"] = Vorschau,
    };

    [GeneratedRegex(@"\bTexte\.(\w+)")]
    private static partial Regex Baustein();

    private static HashSet<string> Benutzt(IEnumerable<string> quellen) =>
        [.. quellen.SelectMany(q => Baustein().Matches(q).Select(m => m.Groups[1].Value))];

    private static IEnumerable<string> Quellen() =>
        from ordner in new[] { "Stadtbau.Flaeche", "Stadtbau.Godot" }
        let wurzel = Path.Combine(Daten.Wurzel, "src", ordner)
        from datei in Directory.EnumerateFiles(wurzel, "*.cs", SearchOption.AllDirectories)
        let teile = Path.GetRelativePath(wurzel, datei).Split(Path.DirectorySeparatorChar)
        // der Start-Test zaehlt nicht als Oberflaeche
        where !teile.Any(t => t is "obj" or "bin" or ".godot" or "Messung")
        select File.ReadAllText(datei);

    private static List<string> Fehlend(IEnumerable<string> alt, IEnumerable<string> quellen)
    {
        var neu = Benutzt(quellen);
        return [.. alt.Where(t => !neu.Contains(t) && !Weg.ContainsKey(t))];
    }

    private static string[] Alt() => File.ReadAllLines(Path.Combine(Daten.Wurzel, "tests", "Stadtbau.Tests", "Testdaten", "textbausteine_S0.83.0.txt"));

    [Fact]
    public void JederAlteTextbaustein_StehtImNeuenFenster_OderHatEinenGrund()
    {
        Assert.Equal(1067, Alt().Length);
        Assert.Empty(Fehlend(Alt(), Quellen()));
    }

    [Fact]
    public void Ausnahmen_SindNoetig()
    {
        var neu = Benutzt(Quellen());
        Assert.DoesNotContain(Weg.Keys, neu.Contains);
        Assert.Empty(Weg.Keys.Except(Alt()));
    }

    [Fact]
    public void Gegenprobe_FehlenderBaustein_FaelltAuf() =>
        Assert.Equal(["Rueckgaengig"], Fehlend(["Rueckgaengig", "NurHandy", "Speichern"], ["Melden(Texte.Speichern);"]));
}
