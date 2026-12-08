using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// Update "Pruefung 2026" (A 1.54.0, Weisungen L-05/L-06/L-29, Loeschliste Fi anlagen/L-05_Loeschliste_Pruefung_2026.md).
/// Abnahmesaetze: (1) die heutige Datei ist die Datei vor dem Update (<see cref="EchtTestDatei.Vor2026"/>, bytegleich Format 6)
/// ohne genau die Saetze S1-S4 der Loeschliste (Stelle, Kennung, Fassung, hash16 je Eintrag) und mit den 30 Saetzen 2026 hinten,
/// gleich den Quelldateien in werkzeuge/inhalte/saetze_2026; (2) die App bietet je Fachrichtung FISI, FIDP, FIDV und Bereich
/// genau die fuenf Saetze 2026 an, FIAE und AP1 wie vorher; (3) jeder geloeschte Satz steht in der Loeschliste der App
/// (ein offener Lauf endet), keiner wird mehr angeboten.
/// </summary>
public class EchtPruefung2026Tests
{
    private static readonly string Quelle = Path.Combine(Pfade.Wurzel, "werkzeuge", "inhalte", "saetze_2026");

    private static List<LerninhalteTests.Geloescht> Weg() =>
        [.. LerninhalteTests.GeloeschtListe().Where(g => g.Datei == EchtSaetze.DateiName && g.Weisung == EchtTestDatei.Loeschung2026)];

    private static string Hash16(JsonNode satz) => EchtL0Tests.Hash16(satz);

    private static readonly string[] Neu = [.. new[] { "si", "dpa", "dv" }.SelectMany(fr => new[] { "b1", "b2" }
        .SelectMany(b => Enumerable.Range(21, 5).Select(n => fr + "_" + b + "_" + n)))];

    [Fact]
    public void HeutigeDatei_GleichVorherOhneLoeschungPlusSaetze2026()
    {
        var vorher = JsonNode.Parse(EchtTestDatei.Vor2026)!.AsObject();
        var heute = JsonNode.Parse(File.ReadAllBytes(EchtTestDatei.Datei))!.AsObject();
        Assert.Equal(6, (int)vorher["format"]!);
        Assert.Equal(7, (int)heute["format"]!);
        var alt = vorher["saetze"]!.AsArray();
        var weg = Weg();
        Assert.Equal(34, weg.Count);
        foreach (var g in weg)
        {
            var satz = alt[g.Stelle]!;
            Assert.Equal(g.Kennung, (string)satz["kennung"]!);
            Assert.Equal(g.Fassung, satz["fassung"] is { } f ? (long)f : 1L);
            Assert.Equal(g.Hash16, Hash16(satz));
        }
        // S1: drei alte Fassungen; S2-S4: alle FISI/FIDP/FIDV-Saetze vor 2026
        Assert.Equal(3, weg.Count(g => g.Grund.StartsWith("S1:", StringComparison.Ordinal)));
        Assert.Equal(11, weg.Count(g => g.Grund.StartsWith("S2:", StringComparison.Ordinal)));
        Assert.Equal(10, weg.Count(g => g.Grund.StartsWith("S3:", StringComparison.Ordinal)));
        Assert.Equal(10, weg.Count(g => g.Grund.StartsWith("S4:", StringComparison.Ordinal)));
        var stellen = weg.Select(g => g.Stelle).ToHashSet();
        var neue = Neu.Select(k => JsonNode.Parse(File.ReadAllBytes(Path.Combine(Quelle, k + ".json")))!["saetze"]![0]!.DeepClone());
        var soll = new JsonArray([.. alt.Select((s, i) => (s, i)).Where(p => !stellen.Contains(p.i)).Select(p => p.s!.DeepClone()), .. neue]);
        Assert.True(JsonNode.DeepEquals(soll, heute["saetze"]), "heutige Saetze sind nicht die alten ohne L-05 plus die Saetze 2026");
        // Gegenprobe: um eine Stelle verschoben passt der Hash nicht mehr
        Assert.Contains(weg, g => Hash16(alt[g.Stelle + 1]!) != g.Hash16);
    }

    [Fact]
    public void App_JeBereichDieFuenfSaetze2026_FiaeUndAp1WieVorher()
    {
        var heute = EchtTestDatei.AppHeute();
        var vorher = EchtTestDatei.AppVor2026();
        Assert.Empty(heute.Fehler);
        foreach (var fr in new[] { "si", "dpa", "dv" })
        {
            foreach (var b in new[] { EchtSaetze.B1, EchtSaetze.B2 })
            {
                Assert.Equal(Enumerable.Range(21, 5).Select(n => fr + "_" + b + "_" + n), heute.Fuer(b, fr).Select(s => s.Kennung));
                Assert.All(heute.Fuer(b, fr), s => Assert.Equal("2026", s.Aufbau));
            }
        }
        foreach (var b in new[] { EchtSaetze.B1, EchtSaetze.B2 })
        {
            Assert.Equal(vorher.Fuer(b, "ae").Select(s => (s.Kennung, s.Fassung)), heute.Fuer(b, "ae").Select(s => (s.Kennung, s.Fassung)));
        }
        foreach (var f in Fachrichtung.Alle)
        {
            Assert.Equal(vorher.Fuer(EchtSaetze.Ap1, f.Id).Select(s => (s.Kennung, s.Fassung)), heute.Fuer(EchtSaetze.Ap1, f.Id).Select(s => (s.Kennung, s.Fassung)));
        }
        // Gegenprobe: vorher bot die App die alten Saetze an
        Assert.NotNull(vorher.Satz("si_b1_01"));
        Assert.Null(heute.Satz("si_b1_01"));
    }

    [Fact]
    public void JederGeloeschteSatz_InDerLoeschlisteDerApp_KeinerAngeboten()
    {
        var heute = EchtTestDatei.AppHeute();
        var app = EchtTestDatei.Geloescht();
        foreach (var g in Weg())
        {
            Assert.Contains((g.Kennung!, (int)g.Fassung!.Value), app);
            Assert.True(heute.IstGeloescht(g.Kennung!, (int)g.Fassung.Value), g.Kennung);
        }
        Assert.All(heute.Saetze, s => Assert.False(heute.IstGeloescht(s.Kennung, s.Fassung), s.Kennung));
        // Gegenprobe: die neue Fassung 2 von alle_ap1_03 bleibt angeboten, nur Fassung 1 ist geloescht
        Assert.True(heute.IstGeloescht("alle_ap1_03", 1));
        Assert.False(heute.IstGeloescht("alle_ap1_03", 2));
    }

    /// <summary>
    /// K5 (Sammelliste 467, Loeschliste L-05 K2): die vier Pakete des neuen Stands tragen im Kopf die Kuerzel der IHK wie die App
    /// (FISI/FIAE/FIDP/FIDV); Gegenprobe: der vorige Stand von FIAE (lernen_ae_7) hatte noch das alte Kuerzel.
    /// </summary>
    [Theory]
    [InlineData("si", 2)]
    [InlineData("ae", 8)]
    [InlineData("dpa", 5)]
    [InlineData("dv", 5)]
    public void K5_PaketkoepfeMitIhkKuerzel(string fr, int stand)
    {
        static JsonNode Kopf(string fr, int stand)
        {
            var pfad = Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "pakete_echt", "lernen_" + fr + "_" + stand + ".fipaket");
            using var zip = System.IO.Compression.ZipFile.OpenRead(pfad);
            using var leser = new StreamReader(zip.GetEntry("paket.json")!.Open());
            return JsonNode.Parse(leser.ReadToEnd())!;
        }
        var kuerzel = Lernplattform.Core.Texte.PaketTexte.Fr(fr);
        Assert.Equal("Fachrichtungs-Paket " + kuerzel, (string)Kopf(fr, stand)["name"]!);
        Assert.StartsWith("Lerninhalte der Fachrichtung " + kuerzel + ":", (string)Kopf(fr, stand)["text"]!, StringComparison.Ordinal);
        Assert.Equal("Fachrichtungs-Paket AE", (string)Kopf("ae", 7)["name"]!);
    }
}
