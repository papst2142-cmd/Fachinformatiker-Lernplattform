using System.Text.RegularExpressions;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 Schritt 1 (WG-08 Abschnitt 3, "Gegenliste Bedienung"; Nico P12-996 Frage 1 = a, gleiche Woerter): jeder Text, den das
/// bisherige Werkzeug in den Leisten der 3D-Teile zeigt (Katalog links <c>KarteBauen</c>, Leisten der 3D-Ansicht <c>DreiBauen</c>),
/// kommt im Godot-Werkzeug vor; seit Schritt 2/3 auch jeder Text des Editors „Gebäude entwerfen“ (<c>EntwurfAnsicht.cs</c>,
/// <c>Hauptansicht.Entwurf.cs</c>) und des Innenraums in 3D (<c>Hauptansicht.Innen3D.cs</c>). Ausnahmen nur in den festen Tabellen: <see cref="Fest"/> (begruendet, bleibt) und <see cref="NochOffen"/>
/// (folgt in diesem Patch; die Liste darf nur kleiner werden, der Test zeigt jeden Eintrag, der schon da ist).
/// </summary>
public class GodotGegenlisteTests
{
    /// <summary>Feste, begruendete Ausnahmen.</summary>
    internal static readonly Dictionary<string, string> Fest = new(StringComparer.Ordinal)
    {
        ["FigurLaufen"] = "Nico 17.12.2026 (P12-996): keine Figur im Werkzeug, freie Kamera ueberall",
        ["ProbeLaufenHinweis"] = "Hinweis zu „Figur laufen lassen“ (P12-996)",
        ["Ansicht3D"] = "Name der Ebene fuer den Screenreader der Avalonia-Ansicht; das Godot-Fenster ist die 3D-Ansicht",
        ["Ok"] = "Knopf im Hilfe-Fenster (Godot: eigener Knopf des Fensters)",
        ["Vorschau"] = "Ueberschrift der Gruppe; die Wahl Tag/Nacht, Jahreszeit, Fest steht im Godot-Werkzeug in der Kopfzeile (S 0.82.0)",
        ["Jahreszeit"] = "Beschriftung der Wahl; Godot-Kopfzeile zeigt die Wahl selbst (S 0.82.0)",
        ["Fest"] = "Beschriftung der Wahl; Godot-Kopfzeile zeigt die Wahl selbst (S 0.82.0)",
        ["KeinFest"] = "Eintrag der Wahl kommt im Godot-Werkzeug aus GodotAnsicht.Feste (S 0.82.0)",
        ["Innen3DFigurTipp"] = "Tipp am Knopf „Figur laufen lassen“ im Innenraum (P12-996: keine Figur)",
        ["Ansicht3DOhneGrafik"] = "Meldung der Avalonia-Ansicht ohne 3D-Grafik; das Godot-Fenster startet nur mit Grafik (sonst bleibt die bisherige Ansicht)",
        ["EntwurfStelle"] = "steht in EntwurfAnsicht.cs nur im Kommentar (der Text kommt aus EntwurfAblauf in Stadtbau.Core)",
    };

    /// <summary>Folgt in S 0.83.0 (Schritt 1, zweiter Teil): darf nur kleiner werden.</summary>
    internal static readonly string[] NochOffen = [];

    /// <summary>
    /// Fester Sollwert seit S 0.84.0 (die Quellen gibt es nicht mehr): jeder Text der alten 3D-Leisten (<c>DreiBauen</c>), des Editors
    /// „Gebäude entwerfen“ (<c>EntwurfAnsicht.cs</c>, <c>Hauptansicht.Entwurf.cs</c>) und des Innenraums in 3D
    /// (<c>Hauptansicht.Innen3D.cs</c>), ausgelesen aus Stand 7858ee9 vor dem Entfernen. Nie kuerzen.
    /// </summary>
    internal static readonly string[] AltesDrei =
    [
        "Abbrechen", "Ansicht3D", "Ansicht3DFehler", "Ansicht3DHinweis", "Ansicht3DOhneGrafik", "BlueprintName", "BlueprintNameHinweis",
        "BlueprintNurHaus", "EntwurfAllesGut", "EntwurfAlsEingang", "EntwurfAuswahl", "EntwurfDrehen", "EntwurfEbene", "EntwurfFrage",
        "EntwurfGanzZeigen", "EntwurfGrenzText", "EntwurfGrenzen", "EntwurfGruppeWaende", "EntwurfHinweis", "EntwurfHoeher", "EntwurfIstEingang",
        "EntwurfKameraDrehen", "EntwurfKopieren", "EntwurfLoeschen", "EntwurfNachNord", "EntwurfNachOst", "EntwurfNachSued", "EntwurfNachWest",
        "EntwurfNacht", "EntwurfNeu", "EntwurfNichtsGewaehlt", "EntwurfNord", "EntwurfOst", "EntwurfPruefungen", "EntwurfRaster", "EntwurfSpeichern",
        "EntwurfStelle", "EntwurfSued", "EntwurfTeilStelle", "EntwurfTeile", "EntwurfTiefer", "EntwurfTitel", "EntwurfTitelNeu", "EntwurfVerwerfen",
        "EntwurfVorschlagNeuTipp", "EntwurfWeiter", "EntwurfWest", "EntwurfZurueck", "EntwurfZurueckFrage", "EtagenVorschlagNeu", "FarbeKnopf",
        "Fest", "FigurLaufen", "Flacher", "GanzeStadt3DTipp", "GanzeStadtZeigen", "GebaeudeEntwerfen", "GrenzenGesamt", "GrenzenMessen", "Hilfe3D",
        "Hilfe3DKnopf", "Hilfe3DTipp", "Innen3DBaut", "Innen3DEtage", "Innen3DEtageTipp", "Innen3DFehler", "Innen3DFigurTipp", "Innen3DHinweis",
        "Innen3DImmerHell", "Innen3DKnopf", "Innen3DTipp", "Innen3DZurueck", "Innen3DZurueckTipp", "Jahreszeit", "KeinFest", "KippenTipp", "Nacht",
        "Ok", "ProbeLaufenHinweis", "RasterFehler", "SeiteName", "Speichern", "Steiler", "Tag", "TippEntwurfDrehen", "TippEntwurfEbene",
        "TippEntwurfEbeneWechseln", "TippEntwurfEingang", "TippEntwurfKamera", "TippEntwurfKopieren", "TippEntwurfLoeschen", "TippEntwurfNacht",
        "TippEntwurfPfeile", "TippEntwurfRaster", "TippEntwurfSpeichern", "TippEntwurfZurueck", "Vergroessern", "Verkleinern", "Vorschau", "ZoomTipp",
    ];

    private static HashSet<string> TexteIn(string code) => [.. Regex.Matches(code, @"Texte\.([A-Z]\w+)").Select(m => m.Groups[1].Value)];

    private static string Abschnitt(string code, string von, string bis)
    {
        var a = code.IndexOf(von, StringComparison.Ordinal);
        var b = code.IndexOf(bis, a + 1, StringComparison.Ordinal);
        Assert.True(a >= 0 && b > a, "Abschnitt nicht gefunden: " + von);
        return code[a..b];
    }

    [Fact]
    public void JederTextDerAlten3DTeile_KommtImGodotWerkzeugVor()
    {
        // S 0.84.0: das alte Fenster (src/Stadtbau.App) ist geloescht; verglichen wird mit seiner Fassung S 0.83.0 (Kopie in Testdaten)
        var alt = File.ReadAllText(Path.Combine(Daten.Wurzel, "tests", "Stadtbau.Tests", "Testdaten", "altes_werkzeug_S0830", "Hauptansicht.cs.txt"));
        var soll = TexteIn(Abschnitt(alt, "    private Control KarteBauen()", "        var vollerKatalog"));
        soll.UnionWith(AltesDrei);
        soll.UnionWith(TexteIn(Abschnitt(alt, "    private WrapPanel ZiehenBaustein()", "    internal string AussenHinweisText")));
        var huegel = File.ReadAllText(Path.Combine(Daten.Wurzel, "tests", "Stadtbau.Tests", "Testdaten", "altes_werkzeug_S0830", "Hauptansicht.Huegel.cs.txt"));
        soll.UnionWith(TexteIn(Abschnitt(huegel, "    private Control HuegelGrundBauen()", "    private static string PinselName")));
        soll.UnionWith(TexteIn(Abschnitt(huegel, "    private Control PinselBaustein()", "    private void PinselGroesseSchritt")));
        var godot = string.Concat(Directory.GetFiles(Path.Combine(Daten.Wurzel, "src", "Stadtbau.Godot", "src"), "*.cs").Order().Select(File.ReadAllText));
        var da = TexteIn(godot);
        var fehlt = soll.Where(t => !da.Contains(t) && !Fest.ContainsKey(t) && !NochOffen.Contains(t)).Order().ToList();
        Assert.Empty(fehlt);
        // eine Ausnahme, die schon da ist, muss aus der Liste (die Liste wird nur kleiner)
        Assert.Equal([], NochOffen.Where(da.Contains).ToList());
        Assert.Equal([], Fest.Keys.Where(da.Contains).ToList());
        // Gegenprobe: ohne die Godot-Quellen fehlen die Texte (der Vergleich sieht sie)
        Assert.True(soll.Count(t => !Fest.ContainsKey(t) && !NochOffen.Contains(t) && !TexteIn("").Contains(t)) > 40);
        Assert.Contains("Steiler", soll);
        Assert.Contains("StrasseZiehen", soll);
        Assert.Contains("EntwurfZurueck", soll);
        Assert.Contains("Innen3DZurueck", soll);
    }
}
