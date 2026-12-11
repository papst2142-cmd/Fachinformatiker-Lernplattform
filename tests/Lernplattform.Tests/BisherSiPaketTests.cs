using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Bau;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Projekt;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.30.0 (Sammelliste 484, Weisungen P12-483/P12-485/P12-487, Nico alle a): die App bringt FISI nicht mehr selbst mit,
/// die FISI-Eintraege kommen als Fachrichtungs-Paket lernen_si. Abnahmesaetze in eigenen Worten (Kurzplan P12-309, Nachtrag P12-311):
/// (g) die gebaute App enthaelt an keiner Stelle einen FISI-Eintrag, weder aus inhalte/ noch aus inhalte_csharp/lernen (Gegenprobe:
/// ein hineingelegter FISI-Eintrag wird gefunden); (h) App + lernen_si zeigt FISI genau wie heute (gleicher Abdruck), App + lernen_ae
/// zeigt FIAE genau wie heute und braucht lernen_si nicht; (i) jede Stelle (Nummer) ist mit und ohne lernen_si gleich, die
/// gemeinsamen Inhalte stehen ohne Paket an ihrer Stelle; dazu die Bereinigung nur mit lernen_si (Datenverlust-Regel P12-311) und
/// die Stellen-Datei gleich der Rechnung aus einteilung_bisher.json.
/// </summary>
public sealed class BisherSiPaketTests
{
    private const string App = "A 1.59.0";

    private static readonly string Lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
    private static readonly string Echt = Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "pakete_echt");

    private static readonly Dictionary<string, int> SiStand = new(StringComparer.Ordinal) { ["si"] = 3, ["ae"] = 9, ["dpa"] = 6, ["dv"] = 6 };

    private static Func<string, byte[]?> RepoLernen => name =>
        Path.Combine(Lernen, name + ".json") is var pfad && File.Exists(pfad) ? File.ReadAllBytes(pfad) : null;

    private static byte[] RepoBisher(string name) => File.ReadAllBytes(Path.Combine(Pfade.Inhalte, name + ".json"));

    /// <summary>Stellen der FISI-Eintraege je bisheriger Liste (werkzeuge/bau/bisher_si_stellen.json, wie der Bau sie liest).</summary>
    private static readonly Lazy<Dictionary<string, HashSet<int>>> Stellen = new(() =>
        LernenTeiler.BisherStellen(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "werkzeuge", "bau", "bisher_si_stellen.json"))));

    /// <summary>Die bisherigen Dateien, wie der Bau der App sie einbettet (LernenTeile.targets, Ziel BisherSchneiden).</summary>
    private static readonly Lazy<Dictionary<string, byte[]>> BisherBau = new(() => LernenTeiler.BisherListen.ToDictionary(
        l => l[0], l => LernenTeiler.BisherSchneiden(RepoBisher(l[0]), l[0], l[1], Stellen.Value[l[0]]), StringComparer.Ordinal));

    /// <summary>Lern-Dateien wie der Bau der App (alle vier Fachrichtungen nur im Paket).</summary>
    private static readonly Lazy<Dictionary<string, byte[]>> LernenBau = new(() => LernenTeiler.Teilen(n => RepoLernen(n)!, LernenTeiler.NurImPaket));

    private static LernenOrdner AppOrdner() => new(
        n => LernenBau.Value.TryGetValue(LernenTeiler.Ganz + n + ".json", out var b) ? b : RepoLernen(n),
        n => LernenBau.Value.TryGetValue(n, out var b) ? b : null)
    {
        BisherLesen = n => BisherBau.Value.TryGetValue(n, out var b) ? b : null,
    };

    private static byte[] AppBisher(string name) => BisherBau.Value.TryGetValue(name, out var b) ? b : RepoBisher(name);

    private static Lerninhalte AppLaden(LernenOrdner ordner, IReadOnlyCollection<string> frs) =>
        Lerninhalte.MitLernen(Lerninhalte.Laden(AppBisher), ordner, frs);

    private static Lerninhalte RepoLaden(IReadOnlyCollection<string> frs) =>
        Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), new LernenOrdner(RepoLernen), frs);

    private static FachrichtungsInhalt Paket(string fr, LernenOrdner app)
    {
        var datei = Path.Combine(Echt, Core.Pakete.Paket.Dateiname(FachrichtungsPaket.Kennung(fr), SiStand[fr]));
        var ergebnis = Core.Pakete.Paket.PruefenArchiv(File.OpenRead(datei), App, app);
        Assert.True(ergebnis.Gut, fr + ": " + ergebnis.Grund);
        return ergebnis.Lernen!;
    }

    private static IReadOnlyList<ProjektFrage> Fachfragen(byte[] datei)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "bisher_si_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            File.WriteAllBytes(Path.Combine(tmp, Lerninhalte.FachgespraechDatei + ".json"), datei);
            return Fachgespraech.Laden(tmp);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    private static List<string> Abdruck(Lerninhalte alle, string fr, IReadOnlyList<ProjektFrage> fachfragen)
    {
        var sicht = alle.Fuer(fr);
        static IEnumerable<string> S(IEnumerable<Lerninhalt> l) => l.Select(e => e.Nummer.ToString(CultureInfo.InvariantCulture) + "|"
            + e.Zugehoerigkeit + "|" + e.Daten.ToJsonString());
        return [.. S(sicht.Karteikarten), .. S(sicht.Quizfragen), .. S(sicht.Ap2Szenarien), .. S(sicht.Testprojekte), .. S(sicht.Ap1Szenarien),
            .. sicht.FachgespraechFuer(fachfragen, fr).Select(f => f.Id + "|" + f.Frage + "|" + f.Hinweis),
            "quiz-datei " + sicht.AnzahlQuizfragenDatei];
    }

    private static JsonArray Liste(JsonNode wurzel, string? feld) => feld is null ? wurzel.AsArray() : wurzel[feld]!.AsArray();

    /// <summary>Stellen mit einem FISI-Eintrag (kein Platzhalter) in einer bisherigen Datei laut einteilung_bisher.json.</summary>
    private static List<int> FisiStellen(byte[] datei, string name, string? feld)
    {
        var einteilung = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Lernen, "einteilung_bisher.json")))![name]?.AsObject();
        var schluessel = name switch
        {
            "karteikarten" or "quizfragen" => "q",
            "fachgespraech" => "id",
            _ => "title",
        };
        var liste = Liste(JsonNode.Parse(datei)!, feld);
        var stellen = new List<int>();
        for (var i = 0; i < liste.Count; i++)
        {
            var e = liste[i]!.AsObject();
            if (Lerninhalte.IstPlatzhalter(e))
            {
                continue;
            }
            var wert = einteilung?[(string)e[schluessel]!] is JsonValue v ? (string?)v : null;
            if ((wert ?? "si") == "si")
            {
                stellen.Add(i);
            }
        }
        return stellen;
    }

    // ---- (g) die gebaute App enthaelt keinen FISI-Eintrag ----------------------------------------------------------------------

    [Fact]
    public void G_AppOhneFisi_NurPlatzhalterAnDenStellen_Gegenprobe()
    {
        var targets = File.ReadAllText(Path.Combine(Pfade.Wurzel, "werkzeuge", "bau", "LernenTeile.targets"));
        Assert.Contains("<LernenNurImPaket>ae;dpa;dv;si</LernenNurImPaket>", targets, StringComparison.Ordinal);
        Assert.Contains("BisherSchneidenBauen", targets, StringComparison.Ordinal);
        var csproj = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Lernplattform.App.csproj"));
        foreach (var name in LernenTeiler.BisherListen.Select(l => l[0]))
        {
            Assert.Contains("inhalte\\" + name + ".json", csproj, StringComparison.Ordinal);
        }
        var platzhalter = 0;
        foreach (var l in LernenTeiler.BisherListen)
        {
            var (name, feld) = (l[0], l[1]);
            var quelle = Liste(JsonNode.Parse(RepoBisher(name))!, feld);
            var app = Liste(JsonNode.Parse(BisherBau.Value[name])!, feld);
            Assert.Equal(quelle.Count, app.Count);
            Assert.Empty(FisiStellen(BisherBau.Value[name], name, feld));
            Assert.Equal(FisiStellen(RepoBisher(name), name, feld), Stellen.Value[name].Order());
            for (var i = 0; i < quelle.Count; i++)
            {
                if (Stellen.Value[name].Contains(i))
                {
                    Assert.Equal("{\"fachrichtung\":\"si\",\"im_paket\":true}", app[i]!.ToJsonString());
                    platzhalter++;
                }
                else
                {
                    Assert.True(JsonNode.DeepEquals(quelle[i], app[i]), name + " Stelle " + i);
                }
            }
        }
        // P12-311: 481 Karten, 559 Quizfragen, 330 AP2-Szenarien, 50 Projektarbeiten, 18 Fachgespraech-Fragen
        Assert.Equal(481 + 559 + 330 + 50 + 18, platzhalter);
        // inhalte_csharp/lernen: kein si-Eintrag in den ganzen Dateien, kein Teil fuer si
        foreach (var name in LernenTeiler.GanzDateien)
        {
            var liste = Liste(JsonNode.Parse(LernenBau.Value[LernenTeiler.Ganz + name + ".json"])!,
                name == Lerninhalte.FachgespraechDatei ? "fragen" : name == EchtSaetze.DateiName ? "saetze" : null);
            Assert.DoesNotContain(liste, e => (string?)e!["fachrichtung"] == "si" && e!["im_paket"] is null);
        }
        Assert.DoesNotContain(LernenBau.Value.Keys, k => k.Contains(".si.", StringComparison.Ordinal));
        Assert.True(AppOrdner().Fehlt("si"));
        // Gegenprobe: ein FISI-Eintrag zurueck an seine Stelle wird gefunden
        var karten = JsonNode.Parse(BisherBau.Value["karteikarten"])!.AsArray();
        var stelle = Stellen.Value["karteikarten"].Min();
        karten[stelle] = JsonNode.Parse(RepoBisher("karteikarten"))!.AsArray()[stelle]!.DeepClone();
        Assert.Equal([stelle], FisiStellen(Encoding.UTF8.GetBytes(karten.ToJsonString()), "karteikarten", null));
    }

    // ---- (h) App + Paket = heute ---------------------------------------------------------------------------------------------

    [Fact]
    public void H_AppPlusLernenSi_GleichHeute_FisiUndFachgespraech()
    {
        var app = AppOrdner();
        var si = Paket("si", app);
        Assert.Equal(LernenTeiler.BisherListen.Select(l => l[0]).Order(StringComparer.Ordinal), si.Bisher.Keys.Order(StringComparer.Ordinal));
        var mit = app.MitPaketen([si]);
        Assert.False(mit.Fehlt("si"));
        var heuteFragen = Fachgespraech.Laden(Pfade.Inhalte);
        var appFragen = Fachfragen(BisherDateien.Fuellen(AppBisher(Lerninhalte.FachgespraechDatei), Lerninhalte.FachgespraechDatei, si));
        Assert.Equal(heuteFragen.Select(f => f.Id + "|" + f.Frage), appFragen.Select(f => f.Id + "|" + f.Frage));
        Assert.Equal(Abdruck(RepoLaden(["si"]), "si", heuteFragen), Abdruck(AppLaden(mit, ["si"]), "si", appFragen));
        // die Datei mit Platzhaltern gefuellt = Repo Byte fuer Byte gleich im Inhalt (jede Liste)
        foreach (var l in LernenTeiler.BisherListen)
        {
            var gefuellt = BisherDateien.Fuellen(AppBisher(l[0]), l[0], si);
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(RepoBisher(l[0])), JsonNode.Parse(gefuellt)), l[0]);
        }
        // Gegenprobe: ohne Paket fehlt FISI, der Abdruck ist anders
        Assert.NotEqual(Abdruck(RepoLaden(["si"]), "si", heuteFragen),
            Abdruck(AppLaden(app, ["si"]), "si", Fachfragen(BisherDateien.Fuellen(AppBisher(Lerninhalte.FachgespraechDatei), Lerninhalte.FachgespraechDatei, null))));
    }

    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void H_AnderePakete_BrauchenLernenSiNicht(string fr)
    {
        var app = AppOrdner();
        var mit = app.MitPaketen([Paket(fr, app)]);
        Assert.True(mit.Fehlt("si"));
        var heuteFragen = Fachgespraech.Laden(Pfade.Inhalte);
        var appFragen = Fachfragen(BisherDateien.Fuellen(AppBisher(Lerninhalte.FachgespraechDatei), Lerninhalte.FachgespraechDatei, null));
        Assert.Equal(Abdruck(RepoLaden(["si", fr]), fr, heuteFragen), Abdruck(AppLaden(mit, ["si", fr]), fr, appFragen));
    }

    // ---- (i) Stellen bleiben -------------------------------------------------------------------------------------------------

    [Fact]
    public void I_JedeStelleMitUndOhneLernenSiGleich()
    {
        var app = AppOrdner();
        var ohne = AppLaden(app, ["si"]);
        var mit = AppLaden(app.MitPaketen([Paket("si", app)]), ["si"]);
        var heute = RepoLaden(["si"]);
        foreach (var art in new[] { InhaltArt.Karteikarte, InhaltArt.Quizfrage, InhaltArt.Ap2Szenario, InhaltArt.Testprojekt })
        {
            static Dictionary<int, string> Nummern(Lerninhalte l, InhaltArt a) =>
                Alle(l, a).Where(e => !e.ImPaket).ToDictionary(e => e.Nummer, e => e.Daten.ToJsonString());
            var h = Nummern(heute, art);
            Assert.Equal(h, Nummern(mit, art));
            var o = Nummern(ohne, art);
            Assert.All(o, x => Assert.Equal(h[x.Key], x.Value));
            if (art is InhaltArt.Karteikarte or InhaltArt.Quizfrage)
            {
                Assert.NotEmpty(o);
            }
            Assert.Equal(Alle(heute.Bisher, art).Count, Alle(ohne.Bisher, art).Count);
        }
        // AP2-Szenarien 0-329 und Projektarbeiten 0-49 sind ohne Paket feste Luecken (P12-311)
        Assert.All(Enumerable.Range(0, 330), i => Assert.True(ohne.Bisher.Ap2Szenarien[i].ImPaket, "AP2 " + i));
        Assert.All(Enumerable.Range(0, 50), i => Assert.True(ohne.Bisher.Testprojekte[i].ImPaket, "Projekt " + i));
    }

    private static IReadOnlyList<Lerninhalt> Alle(Lerninhalte l, InhaltArt art) => art switch
    {
        InhaltArt.Karteikarte => l.Karteikarten,
        InhaltArt.Quizfrage => l.Quizfragen,
        InhaltArt.Ap2Szenario => l.Ap2Szenarien,
        _ => l.Testprojekte,
    };

    // ---- Bereinigung nur mit lernen_si (Datenverlust-Regel P12-311 Abschnitt 2) ---------------------------------------------

    [Fact]
    public void Bereinigung_NurMitLernenSi_Gegenprobe()
    {
        var app = AppOrdner();
        Assert.False(FachrichtungsPaket.BereinigungMoeglich(app));
        Assert.True(FachrichtungsPaket.BereinigungMoeglich(app.MitPaketen([Paket("si", app)])));
        Assert.False(FachrichtungsPaket.BereinigungMoeglich(app.MitPaketen([Paket("ae", app)])));
        // Gegenprobe: das Repo (alles eingebaut) und der Ordner ohne bisherige Dateien kennen keine Luecke
        Assert.True(FachrichtungsPaket.BereinigungMoeglich(new LernenOrdner(RepoLernen)));
        // der Grund der Regel: ohne Paket steht an einer FISI-Stelle kein Titel (die Bereinigung verglaeche ihn)
        var ohne = AppLaden(app, ["si"]);
        Assert.Null(ohne.Bisher.Ap2Szenarien[0].Daten["title"]);
    }

    // ---- Stellen-Datei gleich der Rechnung -----------------------------------------------------------------------------------

    [Fact]
    public void StellenDatei_GleichDerRechnungAusDerEinteilung()
    {
        var datei = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "werkzeuge", "bau", "bisher_si_stellen.json")))!.AsObject();
        foreach (var l in LernenTeiler.BisherListen)
        {
            var soll = FisiStellen(RepoBisher(l[0]), l[0], l[1]);
            Assert.Equal(soll, datei[l[0]]!.AsArray().Select(n => (int)n!));
        }
        Assert.Equal(LernenTeiler.BisherListen.Select(l => l[0]).Prepend("_hinweis").Order(StringComparer.Ordinal),
            datei.Select(p => p.Key).Order(StringComparer.Ordinal));
    }
}
