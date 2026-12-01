using System.IO.Compression;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-498 Punkt 4 / P12-510: die FIAE-Spielaufgaben (Quelle <c>inhalte_csharp/spiel_fr/ae/spiel.json</c>, im Paket
/// <c>lernen_ae_7</c> als Abschnitt spiel). Abnahmesaetze: (1) die Quelle besteht die Ladepruefung des Spiels mit den
/// FIAE-Lerninhalten ohne einen Fund (Gegenprobe: ein kaputter Eintrag wird gefunden); (2) genau 150 Auftraege, 130 Vorlagen und
/// 50 Zwischenfaelle, alle mit Kennung <c>ae:</c>, die Kampagne als Kette von 18 Auftraegen; (3) das echte Paket traegt die Quelle
/// bytegleich und ist gut; (4) ein FIAE-Spielstand bekommt die Aufgaben dazu, FISI bleibt genau gleich.
/// </summary>
public class FiaeSpielaufgabenTests
{
    private static readonly string Quelle = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "spiel_fr", "ae", "spiel.json");
    private static readonly string EchtPaket = Path.Combine(Pfade.Wurzel, "tests/Lernplattform.Tests/Testdaten/pakete_echt/lernen_ae_7.fipaket");

    /// <summary>Lerninhalte wie in einem FIAE-Spielstand: inhalte/ plus die FIAE-Eintraege aus inhalte_csharp/lernen.</summary>
    private static readonly Lazy<Lerninhalte> LernenAe = new(() =>
    {
        var ordner = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
        return Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte),
            n => File.Exists(Path.Combine(ordner, n + ".json")) ? File.ReadAllBytes(Path.Combine(ordner, n + ".json")) : null, ["ae"]);
    });

    private static FachrichtungsSpiel.Abschnitt Lesen(byte[] bytes)
    {
        var (wert, gruende) = FachrichtungsSpiel.Lesen(bytes, "ae");
        Assert.Empty(gruende);
        return Assert.IsType<FachrichtungsSpiel.Abschnitt>(wert);
    }

    [Fact]
    public void Quelle_LadepruefungOhneFund_MitGegenprobe()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        Assert.Empty(FachrichtungsSpiel.Pruefen(SpielInhaltTests.Inhalt, abschnitt, LernenAe.Value));
        // Gegenprobe: dieselbe Quelle mit einem angehaengten Auftrag unbekannten Typs wird gefunden
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllBytes(Quelle))!.AsObject();
        var kaputt = json["aufgaben"]![0]!.DeepClone().AsObject();
        kaputt["id"] = "ae:gegenprobe";
        kaputt["typ"] = "gibtsnicht";
        json["aufgaben"]!.AsArray().Add(kaputt);
        var schlecht = Lesen(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Contains(FachrichtungsSpiel.Pruefen(SpielInhaltTests.Inhalt, schlecht, LernenAe.Value),
            f => f.Contains("ae:gegenprobe", StringComparison.Ordinal) && f.Contains("unbekannter Typ", StringComparison.Ordinal));
    }

    [Fact]
    public void Quelle_ZahlenJeArt_KennungAe_KampagneAlsKette()
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Quelle));
        var w = doc.RootElement;
        Assert.Equal(150, w.GetProperty("aufgaben").GetArrayLength());
        Assert.Equal(130, w.GetProperty("aufgaben_vorlagen").GetProperty("vorlagen").GetArrayLength());
        Assert.Equal(50, w.GetProperty("zwischenfaelle").GetArrayLength());
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        // aufgeloest: 150 Auftraege und 349 Vorlagen-Varianten
        Assert.Equal(499, abschnitt.Aufgaben.Count);
        Assert.Equal(50, abschnitt.Zwischenfaelle.Count);
        Assert.All(abschnitt.Aufgaben.Concat(abschnitt.Zwischenfaelle), a => Assert.StartsWith("ae:", Py.Str(a["id"]), StringComparison.Ordinal));
        // Kampagne: 18 Auftraege ae:kmp-<phase>-..., 6 Phasen, jeder ab dem zweiten folgt genau dem vorigen
        var kampagne = abschnitt.Aufgaben.Where(a => Py.Str(a["id"]).StartsWith("ae:kmp-", StringComparison.Ordinal)).ToList();
        Assert.Equal(18, kampagne.Count);
        Assert.Equal(6, kampagne.Select(a => Py.Str(a["id"])[7]).Distinct().Count());
        Assert.False(Py.Hat(kampagne[0], "nach"));
        for (var i = 1; i < kampagne.Count; i++)
        {
            Assert.Equal(Py.Str(kampagne[i - 1]["id"]), Py.Str(kampagne[i]["nach"]));
        }
    }

    [Fact]
    public void EchtesPaket_TraegtQuelleBytegleich_UndIstGut()
    {
        using var zip = ZipFile.OpenRead(EchtPaket);
        var eintrag = zip.GetEntry(FachrichtungsSpiel.Datei);
        Assert.NotNull(eintrag);
        using var ms = new MemoryStream();
        using (var s = eintrag.Open())
        {
            s.CopyTo(ms);
        }
        Assert.Equal(File.ReadAllBytes(Quelle), ms.ToArray());
        var dateien = zip.Entries.ToDictionary(e => e.FullName, e =>
        {
            using var m = new MemoryStream();
            using var s = e.Open();
            s.CopyTo(m);
            return m.ToArray();
        });
        Assert.Null(FachrichtungsPaket.Lesen(dateien, "ae", 7).Grund);
        // Gegenprobe: dasselbe Paket mit verdorbener spiel.json ist ungueltig
        dateien[FachrichtungsSpiel.Datei] = Encoding.UTF8.GetBytes("{kaputt");
        Assert.NotNull(FachrichtungsPaket.Lesen(dateien, "ae", 7).Grund);
    }

    [Fact]
    public void Spielstand_FiaeBekommtAufgaben_FisiGleich()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        var inhalt = SpielInhaltTests.Inhalt;
        int Zahl(PyObjekt i, string liste) => SpielDaten.Liste(i[liste]).Count;
        var ae = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", abschnitt);
        var aeOhne = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", null);
        Assert.Equal(Zahl(aeOhne, "aufgaben") + 499, Zahl(ae, "aufgaben"));
        Assert.Equal(Zahl(aeOhne, "zwischenfaelle") + 50, Zahl(ae, "zwischenfaelle"));
        // FISI und eine andere Fachrichtung bleiben genau wie ohne Abschnitt
        Assert.Equal(PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, Spielstaende.Fisi, null)),
            PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, Spielstaende.Fisi, abschnitt)));
        Assert.Equal(PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, "dv", null)),
            PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, "dv", abschnitt)));
    }
}
