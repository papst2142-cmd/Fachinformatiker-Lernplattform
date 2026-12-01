using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.70.0 (Weisung P12-497, Nico P12-504: Entwurf E497 frei, Antwort 2a und 3a zu P12-321). Abnahmesaetze:
/// (1) Werkzeug = Spiel je Fachrichtung: die Quests, die ein Spielstand einer Fachrichtung mit ihrem Paket spielt, stehen im
/// Werkzeug genau so (gleiche Kennungen, gleiche Reihenfolge) unter dem Filter dieser Fachrichtung; FISI bleibt genau wie heute.
/// (2) Jede Quest traegt die Marke ihrer Fachrichtung (gemeinsame „alle“), Paket-Quests sind nur lesbar (Paket = true).
/// (3) Das Werkzeug laedt die Pakete selbst aus einer Quelle (hier ein Ordner wie im Start-Test, sonst die Releases vP…) in
/// seinen Datenordner und liest den Abschnitt spiel mit demselben Leser wie das Spiel; ein fehlerhaftes Paket wird nicht genommen.
/// (4) „An CC senden“ legt die Hardware als Textdatei mit dem Namen der Stadt-Datei und „_hardware.txt“ daneben.
/// </summary>
public class FachrichtungsQuestsTests
{
    private static PyObjekt Inhalt => Daten.Spiel.Inhalt;

    /// <summary>Eine Aufgabe der Fachrichtung in einer der vier neuen Formen (Luecke) oder als Auswahl.</summary>
    internal static PyObjekt Aufgabe(string fr, string name, bool luecke)
    {
        var vorbild = SpielDaten.Liste(Inhalt["aufgaben"]).Select(SpielDaten.Objekt)
            .First(a => Py.Str(SpielDaten.Get(a, "cat", "")) == Spielstaende.Gemeinsam && !Py.Hat(a, "vorlage") && !Py.Hat(a, "gruppe")
                && Py.Str(a["typ"]) == "auswahl");
        var q = (PyObjekt)Py.Kopie(vorbild)!;
        Py.Setzen(q, "id", fr + ":" + name);
        Py.Setzen(q, "titel", "Probe " + fr + " " + name);
        q.RemoveAll(e => e.Key == "nach");
        if (luecke)
        {
            q.RemoveAll(e => e.Key is "optionen" or "antwort");
            Py.Setzen(q, "typ", Aufgabenformen.Luecke);
            Py.Setzen(q, "code", new List<object?> { "decimal Brutto(decimal netto, decimal satz)", "{", "    if (netto [[1]] 0)",
                "        throw new ArgumentException();", "    return netto * (1 + satz [[2]] 100);", "}" });
            Py.Setzen(q, "luecken", new List<object?>
            {
                new PyObjekt { { "optionen", new List<object?> { "<", ">", "==" } }, { "antwort", "<" } },
                new PyObjekt { { "optionen", new List<object?> { "*", "/", "-" } }, { "antwort", "/" } },
            });
        }
        return q;
    }

    internal static byte[] SpielJson(string fr, params PyObjekt[] aufgaben) =>
        Encoding.UTF8.GetBytes(PythonJson.Text(new PyObjekt
        {
            { "format", 1L }, { "fachrichtung", fr }, { "aufgaben", aufgaben.Cast<object?>().ToList() },
        }));

    /// <summary>Ein Fachrichtungs-Paket (.fipaket) ohne Lerninhalte, mit Abschnitt spiel (null = ohne).</summary>
    internal static byte[] Paket(string fr, long stand, byte[]? spiel)
    {
        var listen = new JsonObject();
        foreach (var name in FachrichtungsPaket.Listen)
        {
            listen[name] = new JsonArray();
        }
        var dateien = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [FachrichtungsPaket.LernenDatei] = Encoding.UTF8.GetBytes(new JsonObject { ["format"] = 1, ["fachrichtung"] = fr, ["listen"] = listen }.ToJsonString()),
            [FachrichtungsPaket.SaetzeDatei] = Encoding.UTF8.GetBytes(new JsonObject { ["format"] = 6, ["saetze"] = new JsonArray() }.ToJsonString()),
        };
        if (spiel is not null)
        {
            dateien[FachrichtungsSpiel.Datei] = spiel;
        }
        var angaben = new JsonObject();
        foreach (var (name, inhalt) in dateien.OrderBy(d => d.Key, StringComparer.Ordinal))
        {
            angaben[name] = new JsonObject { ["groesse"] = inhalt.LongLength, ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(inhalt)) };
        }
        var kopf = new JsonObject
        {
            ["format"] = 1, ["art"] = Lernplattform.Core.Pakete.Paket.ArtLernen, ["kennung"] = FachrichtungsPaket.Kennung(fr),
            ["name"] = "Probe " + fr, ["stand"] = stand, ["braucht_app"] = "A 1.0.0", ["text"] = "", ["dateien"] = angaben,
        };
        dateien[Lernplattform.Core.Pakete.Paket.KopfDatei] = Encoding.UTF8.GetBytes(kopf.ToJsonString());
        using var m = new MemoryStream();
        using (var zip = new ZipArchive(m, ZipArchiveMode.Create, true))
        {
            foreach (var (name, inhalt) in dateien)
            {
                using var s = zip.CreateEntry(name).Open();
                s.Write(inhalt);
            }
        }
        return m.ToArray();
    }

    private static List<string> SpielQuests(PyObjekt inhalt) =>
        [.. SpielDaten.Liste(inhalt["aufgaben"]).Select(SpielDaten.Objekt).Where(a => !Py.Hat(a, "vorlage")).Select(a => Py.Str(a["id"]))];

    private static FachrichtungsSpiel.Abschnitt Abschnitt(string fr)
    {
        var (a, gruende) = FachrichtungsSpiel.Lesen(SpielJson(fr, Aufgabe(fr, "luecke", true), Aufgabe(fr, "auswahl", false)), fr);
        Assert.Empty(gruende);
        return a!;
    }

    [Fact]
    public void JeFachrichtung_WerkzeugGleichSpiel_FisiWieHeute()
    {
        var aussen = new PyObjekt { { "stadtdaten", new PyObjekt() } };
        var abschnitte = FachrichtungsSpiel.Fachrichtungen.Select(Abschnitt).ToList();
        var alle = QuestDaten.Alle(Inhalt, aussen, abschnitte);
        foreach (var abschnitt in abschnitte)
        {
            var fr = abschnitt.Fachrichtung;
            var spiel = SpielQuests(FachrichtungsSpiel.InhaltFuer(Inhalt, fr, abschnitt));
            Assert.Equal(spiel, alle.Where(q => QuestDaten.GiltFuer(q, fr)).Select(q => q.Id).ToList());
            Assert.Contains(fr + ":luecke", spiel);
            // Gegenprobe: ohne Paket fehlt die Paket-Quest im Werkzeug wie im Spiel
            Assert.DoesNotContain(fr + ":luecke", QuestDaten.Alle(Inhalt, aussen).Select(q => q.Id));
        }
        // FISI: genau die Quests des Spielstands FISI, die Paket-Quests nie
        Assert.Equal(SpielQuests(Inhalt), alle.Where(q => QuestDaten.GiltFuer(q, Spielstaende.Fisi)).Select(q => q.Id).ToList());
        Assert.Equal(QuestDaten.Alle(Inhalt, aussen).Select(q => q.Id), alle.Where(q => !q.Paket).Select(q => q.Id));
    }

    [Fact]
    public void Marken_JeQuest_PaketNurLesen()
    {
        var alle = QuestDaten.Alle(Inhalt, new PyObjekt { { "stadtdaten", new PyObjekt() } }, [Abschnitt("ae")]);
        Assert.All(alle.Where(q => q.Paket), q => Assert.Equal("ae", q.Fachrichtung));
        Assert.All(alle.Where(q => q.Paket), q => Assert.True(q.Bestand));
        Assert.Equal(2, alle.Count(q => q.Paket));
        var gemeinsam = alle.Where(q => !q.Paket && Py.Str(SpielDaten.Get(q.Daten, "cat", "")) == Spielstaende.Gemeinsam).ToList();
        Assert.NotEmpty(gemeinsam);
        Assert.All(gemeinsam, q => Assert.Equal(QuestDaten.AlleFachrichtungen, q.Fachrichtung));
        Assert.All(alle.Where(q => !q.Paket).Except(gemeinsam), q => Assert.Equal(Spielstaende.Fisi, q.Fachrichtung));
        // Zaehlen: FISI mit den gemeinsamen, die Summe ergibt alle Quests
        var je = FachrichtungsQuests.Zaehlen(alle);
        Assert.Equal(["si", "ae", "dpa", "dv"], je.Select(j => j.Fachrichtung));
        Assert.Equal(alle.Count, je.Sum(j => j.Anzahl));
        Assert.Equal(2, je.Single(j => j.Fachrichtung == "ae").Anzahl);
        Assert.Equal("6 von 412 Quests (Fachrichtung FIAE: 5 aus dem Paket, 1 gemeinsam)", Texte.FrTreffer(6, 412, "ae", 5, 1));
        Assert.Equal("412 Quests · FISI 188 · FIAE 152 · FIDP 36 · FIDV 36",
            Texte.FrTrefferAlle(412, 412, [("si", 188), ("ae", 152), ("dpa", 36), ("dv", 36)]));
        Assert.Equal("FIAE · Anwendungsentwicklung", Texte.FrFilterEintrag("ae"));
        Assert.Equal("Lücke füllen", Texte.QuestTypName(Aufgabenformen.Luecke));
    }

    [Fact]
    public async Task LadenAusQuelle_LesenWieSpiel_FehlerhaftesPaketNichtGenommen()
    {
        var wurzel = Path.Combine(Path.GetTempPath(), "fq_" + Guid.NewGuid().ToString("N"));
        var quelle = Path.Combine(wurzel, "quelle");
        Directory.CreateDirectory(quelle);
        try
        {
            File.WriteAllBytes(Path.Combine(quelle, "lernen_ae_7.fipaket"), Paket("ae", 7, SpielJson("ae", Aufgabe("ae", "luecke", true))));
            File.WriteAllBytes(Path.Combine(quelle, "lernen_dv_2.fipaket"), Paket("dv", 2, null));
            // Gegenprobe: ein Paket mit kaputtem Abschnitt (Kennung ohne Vorsatz der Fachrichtung)
            var kaputt = Aufgabe("dpa", "x", false);
            Py.Setzen(kaputt, "id", "ohne-vorsatz");
            File.WriteAllBytes(Path.Combine(quelle, "lernen_dpa_3.fipaket"), Paket("dpa", 3, SpielJson("dpa", kaputt)));
            var daten = Path.Combine(wurzel, "daten");
            var ablage = FachrichtungsQuests.Ablage(daten);
            Assert.Empty(FachrichtungsQuests.Lesen(ablage, FachrichtungsQuests.App).Abschnitte);
            var verwaltung = new PaketVerwaltung(ablage, () => new OrdnerQuelle(quelle), FachrichtungsQuests.App);
            var (geladen, gruende) = await FachrichtungsQuests.AktualisierenAsync(verwaltung, TestContext.Current.CancellationToken);
            Assert.Equal(["FIAE Stand 7", "FIDV Stand 2"], geladen);
            Assert.Single(gruende);
            Assert.StartsWith("FIDP: ", gruende[0], StringComparison.Ordinal);
            Assert.True(Directory.Exists(Path.Combine(daten, PaketAblage.OrdnerName, "lernen_ae", "7")));
            var (abschnitte, lesefehler) = FachrichtungsQuests.Lesen(ablage, FachrichtungsQuests.App);
            Assert.Empty(lesefehler);
            Assert.Equal(["ae"], abschnitte.Select(a => a.Fachrichtung));
            Assert.Equal(["ae:luecke"], abschnitte[0].Aufgaben.Select(a => Py.Str(a["id"])));
            // derselbe Leser wie im Spiel: gleicher Abschnitt
            Assert.Equal(PythonJson.Standard(abschnitte[0].Aufgaben[0]),
                PythonJson.Standard(FachrichtungsSpiel.Lesen(SpielJson("ae", Aufgabe("ae", "luecke", true)), "ae").Wert!.Aufgaben[0]));
            // zweites Mal: nichts Neues zu laden
            var (nochmal, _) = await FachrichtungsQuests.AktualisierenAsync(verwaltung, TestContext.Current.CancellationToken);
            Assert.Empty(nochmal);
        }
        finally
        {
            Directory.Delete(wurzel, true);
        }
    }

    [Fact]
    public void App_IstPaketversionDesKerns()
    {
        Assert.Matches(@"^1\.0\.0-a\.\d+\.\d+\.\d+$", FachrichtungsQuests.App);
        Assert.NotNull(Lernplattform.Core.Update.UpdateVersion.Lesen(FachrichtungsQuests.App));
    }

    [Fact]
    public void Hardware_TextdateiNebenDerStadt_OhneGeheimes()
    {
        var zeit = new DateTimeOffset(2026, 12, 1, 9, 30, 5, TimeSpan.FromHours(1));
        Assert.Equal("stadtbau/2026-12-01_093005_Tablet_S" + Werkzeug.Version + "_hardware.txt", Projekt.HardwareName(zeit, "Tablet", 1));
        Assert.Equal("stadtbau/2026-12-01_093005_PC_S" + Werkzeug.Version + "_2_hardware.txt", Projekt.HardwareName(zeit, "PC", 2));
        var angaben = new Hardware.Angaben("Samsung", "SM-X610", "Android 16 (API 36)", "Prozessor von nico-pc", 8, 8, "arm64",
            8L << 30, 3L << 30, 20L << 30, "OpenGL ES 3.2", "2560 × 1600", null, null);
        var text = Encoding.UTF8.GetString(Projekt.HardwareText(angaben, "Tablet", ["nico-pc"]));
        Assert.StartsWith(Werkzeug.Kennzeile + " · Tablet\n\n" + Hardware.Titel + "\n", text, StringComparison.Ordinal);
        Assert.Contains("Hersteller und Modell: Samsung SM-X610", text, StringComparison.Ordinal);
        Assert.DoesNotContain("nico-pc", text, StringComparison.Ordinal);
        Assert.Contains(Hardware.Entfernt, text, StringComparison.Ordinal);
        // derselbe Weg wie die Stadt-Datei (hier ein Testweg)
        string? name = null;
        string? nachricht = null;
        var e = Projekt.HardwareSenden([1, 2], zeit, "PC", (d, n, m) =>
        {
            name = n(1);
            nachricht = m;
            return new VersandErgebnis(VersandArt.Gesendet, name, 201);
        });
        Assert.Equal(VersandArt.Gesendet, e.Art);
        Assert.Equal(Projekt.HardwareName(zeit, "PC", 1), name);
        Assert.Equal("Stadtbau " + Werkzeug.Anzeige + " PC Hardware", nachricht);
    }
}
