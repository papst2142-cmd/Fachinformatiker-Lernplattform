using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 Welle 1 (Weisungen GP-57/GP-58, Kurzplan GP-44 A1 bis A3): der Spielkern im Godot-Teil (<see cref="SpielAnbindung"/>)
/// spielt mit dem echten Spielstand aus lernplattform.db und schreibt genau dieselben Spielereignisse wie die bisherige Spielseite
/// (gleiche Kern-Objekte, gleiche Reihenfolge). Prueft Nicos Ziel "der Spielstand ist derselbe wie im alten Spiel": nach dem Ende
/// liest ein neuer Leser (wie die App) Uhr, Ort und Ereignisse unveraendert; ohne Figur, mit anderer Fachrichtung oder in einer
/// Paket-Stadt schreibt der Godot-Teil nichts.
/// </summary>
public sealed class GodotSpielAnbindungTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    /// <summary>Die Daten wie im Godot-Teil (dort eingebettet mit denselben Namen), einmal je Testlauf.</summary>
    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    private static PyObjekt Aussehen() => new() { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } };

    /// <summary>Neuer Spielstand mit Figur auf Platz 1 (wie "Figur anlegen" der App), alle Schritte geschrieben.</summary>
    private static void FigurAnlegen(string ordner)
    {
        var a = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", Aussehen(), Core.Spiel.Ereignisse.Normal);
        a.Beenden();
    }

    private static List<string> Ereignisse(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        // ohne Zeitstempel und Kennungen: Art und Daten in fester Reihenfolge
        b.CommandText = "SELECT typ, daten FROM spiel_ereignisse ORDER BY id";
        var liste = new List<string>();
        using var r = b.ExecuteReader();
        while (r.Read())
        {
            liste.Add(r.GetString(0) + "|" + r.GetString(1));
        }
        return liste;
    }

    private static string Lage(StadtSpiel s) =>
        string.Create(CultureInfo.InvariantCulture, $"{s.Jetzt.Ort} {s.Kopfzeile} {s.FigurX:0.000} {s.FigurZ:0.000}");

    [Fact]
    public void OhneFigur_NurAnsehen_SchreibtNichts()
    {
        using var ordner = new TempOrdner();
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.Spiel);
        Assert.Equal(SpielAnbindung.GrundOhneFigur, a.NurAnsehen);
        Assert.False(a.Takt(0.1, 1, 0, 0));
        Assert.False(a.Tippen(10, 10));
        a.Beenden();
        Assert.Empty(Ereignisse(ordner.Pfad));
    }

    /// <summary>Die Spielaufgaben von FIAE wie im Paket (Quelle des Pakets lernen_ae), dazu die Zahl, die die App uebergibt.</summary>
    private static readonly byte[] AeSpiel = File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "inhalte_csharp", "spiel_fr", "ae", FachrichtungsSpiel.Datei));

    private static readonly int AeZahl = FachrichtungsSpiel.Lesen(AeSpiel, "ae").Wert!.Aufgaben.Count;

    /// <summary>Optionen &gt; Ausbildung auf FIAE, dann Figur auf Platz 1 dieser Fachrichtung (wie die App), alles geschrieben.</summary>
    private static void FigurAnlegenAe(string ordner)
    {
        var schreiber = new LernstandSchreiber(new Lernstand(Path.Combine(ordner, Lernstand.DateiName)));
        Assert.True(Core.Pruefung.Ausbildung.Waehlen(schreiber, "ae"));
        FigurAnlegen(ordner);
    }

    /// <summary>Legt spiel.json wie die Paket-Ablage der App ab (Ordner lernen_ae/&lt;stand&gt;/).</summary>
    private static void AePaketAblegen(string ordner, long stand, byte[] inhalt)
    {
        var datei = Path.Combine(ordner, "pakete", "lernen_ae", stand.ToString(CultureInfo.InvariantCulture), FachrichtungsSpiel.Datei);
        Assert.Equal(datei, Path.Combine(new Core.Pakete.PaketAblage(ordner).Ordner, "lernen_ae", stand.ToString(CultureInfo.InvariantCulture),
            FachrichtungsSpiel.Datei));
        Directory.CreateDirectory(Path.GetDirectoryName(datei)!);
        File.WriteAllBytes(datei, inhalt);
    }

    /// <summary>
    /// Nicos Ziel "jede Fachrichtung spielt im Godot-Teil wie in der App": FIAE mit angenommenem Paket spielt genau den
    /// Spielinhalt, den die App baut (gemeinsame Aufgaben plus die Aufgaben des Pakets, <see cref="FachrichtungsSpiel.InhaltFuer"/>).
    /// </summary>
    [Fact]
    public void AndereFachrichtung_MitPaket_SpieltDieAufgabenDerApp()
    {
        using var ordner = new TempOrdner();
        FigurAnlegenAe(ordner.Pfad);
        AePaketAblegen(ordner.Pfad, 8, AeSpiel);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren,
            pakete: new Dictionary<string, SpielPaket> { ["ae"] = new(8, AeZahl) });
        Assert.Null(a.NurAnsehen);
        Assert.NotNull(a.Spiel);
        Assert.Equal("ae", a.Verwaltung.Fachrichtung);
        var app = FachrichtungsSpiel.InhaltFuer(Grundlage.Value.Stadt.Inhalt, "ae", FachrichtungsSpiel.Lesen(AeSpiel, "ae").Wert);
        Assert.Equal(PythonJson.Standard(app["aufgaben"]), PythonJson.Standard(a.Verwaltung.SpielInhalt["aufgaben"]));
        Assert.True(SpielDaten.Liste(a.Verwaltung.SpielInhalt["aufgaben"]).Count
            > SpielDaten.Liste(Spielstaende.InhaltFuer(Grundlage.Value.Stadt.Inhalt, "ae")["aufgaben"]).Count);
        a.Beenden();
    }

    /// <summary>Ohne angenommenes Paket spielt FIAE wie in der App mit den gemeinsamen Aufgaben (kein Grund zum Ansehen).</summary>
    [Fact]
    public void AndereFachrichtung_OhnePaket_SpieltGemeinsameAufgaben()
    {
        using var ordner = new TempOrdner();
        FigurAnlegenAe(ordner.Pfad);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.NurAnsehen);
        Assert.NotNull(a.Spiel);
        Assert.Equal(PythonJson.Standard(Spielstaende.InhaltFuer(Grundlage.Value.Stadt.Inhalt, "ae")["aufgaben"]),
            PythonJson.Standard(a.Verwaltung.SpielInhalt["aufgaben"]));
        a.Beenden();
    }

    /// <summary>
    /// Nie still andere Aufgaben: hat die App ein Paket angenommen, das der Godot-Teil nicht genauso liest (Datei fehlt, andere
    /// Zahl, kaputter Aufbau), schaut er nur zu, schreibt nichts und nennt den Grund in fehler.log.
    /// </summary>
    [Theory]
    [InlineData("fehlt")]
    [InlineData("zahl")]
    [InlineData("kaputt")]
    public void AndereFachrichtung_PaketNichtGleich_NurAnsehen_SchreibtNichts(string fall)
    {
        using var ordner = new TempOrdner();
        FigurAnlegenAe(ordner.Pfad);
        if (fall != "fehlt")
        {
            AePaketAblegen(ordner.Pfad, 8, fall == "kaputt" ? "{\"format\": 1"u8.ToArray() : AeSpiel);
        }
        var vorher = Ereignisse(ordner.Pfad);
        var log = Path.Combine(ordner.Pfad, "fehler.log");
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, fehlerLog: log, sperre: Vorgaenge.Sperren,
            pakete: new Dictionary<string, SpielPaket> { ["ae"] = new(8, fall == "zahl" ? AeZahl + 1 : AeZahl) });
        Assert.Null(a.Spiel);
        Assert.Equal(SpielAnbindung.GrundFachrichtung, a.NurAnsehen);
        Assert.False(a.Takt(0.1, 1, 0, 0));
        a.Beenden();
        Assert.Equal(vorher, Ereignisse(ordner.Pfad));
        Assert.Contains("Spielaufgaben ae Stand 8 laden nicht", File.ReadAllText(log), StringComparison.Ordinal);
    }

    /// <summary>Die Uebergabe traegt die Paket-Staende hin und zurueck; ungueltige Eintraege fallen weg.</summary>
    [Fact]
    public void Uebergabe_SpielPakete_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-09", "PC", "1.56.0")
        {
            SpielPakete = new Dictionary<string, SpielPaket> { ["ae"] = new(8, 12), ["dv"] = new(3, 5) },
        };
        var zurueck = Uebergabe.Lesen(u.Json())!;
        Assert.Equal(u.SpielPakete.OrderBy(e => e.Key), zurueck.SpielPakete.OrderBy(e => e.Key));
        Assert.DoesNotContain("spiel_pakete", new Uebergabe("mittel", "2026-12-09", "PC", "1.56.0").Json(), StringComparison.Ordinal);
        var o = System.Text.Json.Nodes.JsonNode.Parse(u.Json())!.AsObject();
        o["spiel_pakete"]!["si"] = new System.Text.Json.Nodes.JsonObject { ["stand"] = 1, ["aufgaben"] = 1 };
        o["spiel_pakete"]!["dv"]!["aufgaben"] = 0;
        Assert.Equal(["ae"], Uebergabe.Lesen(o.ToJsonString())!.SpielPakete.Keys);
    }

    /// <summary>
    /// Gegenprobe zur bisherigen Spielseite: derselbe Weg einmal ueber die Anbindung (Takt je Bild wie der Godot-Teil), einmal ueber
    /// <see cref="StadtSpiel"/> direkt wie <c>SpielSitzung</c>/<c>StadtFlaeche</c> der App. Gleiche Ereignisse, gleiche Lage.
    /// </summary>
    [Fact]
    public void Gehen_GleicheEreignisseWieBisherigeSpielseite_NeuGelesenGleicherStand()
    {
        using var godot = new TempOrdner();
        using var app = new TempOrdner();
        FigurAnlegen(godot.Pfad);
        FigurAnlegen(app.Pfad);

        var a = SpielAnbindung.Oeffnen(godot.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.NurAnsehen);
        var spiel = a.Spiel!;
        var ziel = spiel.Szene.Orte.First(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Id;
        Assert.Equal(StadtGrund.Ok, spiel.GeheZu(ziel));
        var bilder = 0;
        while (a.Takt(1 / 30.0, 0, 0, 0))
        {
            Assert.True(++bilder < 30 * 600, "Weg endet nicht");
        }
        Assert.Equal(ziel, spiel.Jetzt.Ort);
        var lageGodot = Lage(spiel);
        a.Beenden();

        // die App: eigene Verwaltung und Schlange wie SpielSitzung, StadtSpiel wie SpielSitzung.Neu
        var g = Grundlage.Value;
        var schlange = new Spielschlange();
        var verwaltung = new Spielverwaltung(new LernstandSchreiber(new Lernstand(Path.Combine(app.Pfad, Lernstand.DateiName))), "PC",
            g.Stadt.Inhalt, sperre: Vorgaenge.Sperren, schlange: schlange);
        var appSpiel = new StadtSpiel(g.Stadt, verwaltung.Ablauf!, g.Grafik, g.Innenraeume, g.Geschaefte, g.Feste);
        Assert.Equal(StadtGrund.Ok, appSpiel.GeheZu(ziel));
        while (appSpiel.Fortschreiten(1 / 30.0))
        {
        }
        Assert.Equal(lageGodot, Lage(appSpiel));
        schlange.Leeren();

        Assert.Equal(Ereignisse(app.Pfad), Ereignisse(godot.Pfad));
        Assert.Contains(Ereignisse(godot.Pfad), e => e.StartsWith(Stadt.Gegangen + "|", StringComparison.Ordinal));

        // neu gelesen (wie die App nach dem Ende der Runde): gleiche Uhr, gleicher Ort
        var neu = SpielAnbindung.Oeffnen(godot.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Equal(lageGodot, Lage(neu.Spiel!));
        Assert.Equal(0, a.Schreibfehler);
    }

    /// <summary>Frei gehen (Taste/Stick) ueber die Anbindung: die Figur bewegt sich, der Halt schreibt "gelaufen" wie die App.</summary>
    [Fact]
    public void FreiGehen_BewegtFigur_HaltSchreibtGelaufen()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        var s = a.Spiel!;
        var vorher = (s.FigurX, s.FigurZ);
        var zahl = Ereignisse(ordner.Pfad).Count;
        // in alle vier Richtungen probieren, bis eine frei ist (Start vor der Haustuer)
        foreach (var (vor, seit) in new[] { (1d, 0d), (-1d, 0d), (0d, 1d), (0d, -1d) })
        {
            for (var i = 0; i < 30; i++)
            {
                a.Takt(1 / 30.0, vor, seit, 0);
            }
            if ((s.FigurX, s.FigurZ) != vorher)
            {
                break;
            }
        }
        Assert.NotEqual(vorher, (s.FigurX, s.FigurZ));
        for (var i = 0; i < 30; i++)
        {
            a.Takt(1 / 30.0, 0, 0, 0);
        }
        a.Beenden();
        var neu = Ereignisse(ordner.Pfad).Skip(zahl).ToList();
        Assert.Contains(neu, e => e.StartsWith(Stadt.Gelaufen + "|", StringComparison.Ordinal) || e.StartsWith(Stadt.Gegangen + "|", StringComparison.Ordinal));
    }

    /// <summary>Die App baut den Spielinhalt mit demselben Rezept (eine Stelle, kein zweiter Nachbau).</summary>
    [Fact]
    public void App_NutztDasselbeRezept()
    {
        var start = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielStart.cs"));
        Assert.Contains("GodotTeil.SpielGrundlage.Inhalt(", start, StringComparison.Ordinal);
        Assert.DoesNotContain("SpielInhalt.Laden(", start, StringComparison.Ordinal);
    }
}
