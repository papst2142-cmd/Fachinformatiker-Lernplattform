using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// Pruefung 2026 (L-A A4, Nico Bild-OK L-28): der Probesatz <see cref="EchtProbesatz2026"/> fuer den Start-Test. Abnahmesaetze:
/// (1) er laedt im Format 7 ohne eine Meldung der Ladepruefung, Aufbau 2026, FISI Bereich 1; (2) jede neue Form steht genau an der
/// Stelle, die der Start-Test antippt (sonst prueft er ins Leere); (3) seine Kennung gibt es in keinem echten Satz (er wird nie
/// angeboten); (4) Gegenprobe: derselbe Satz ohne die Datenbank-Anlage wird von der Ladepruefung abgewiesen.
/// </summary>
public sealed class EchtProbesatz2026Tests
{
    private static EchtBestand Bestand() => EchtSaetze.Laden(EchtProbesatz2026.Datei());

    private static EchtTeil Teil(EchtSatz s, (int Aufgabe, string Teil) wo) => s.Aufgaben[wo.Aufgabe - 1].Teile.Single(t => t.Nr == wo.Teil);

    [Fact]
    public void Laedt_ImFormat7_OhneMeldung()
    {
        var b = Bestand();
        Assert.Empty(b.Fehler);
        var s = Assert.Single(b.Saetze);
        Assert.Equal(EchtProbesatz2026.Kennung, s.Kennung);
        Assert.True(s.Neu2026);
        Assert.Equal(("si", EchtSaetze.B1), (s.Fachrichtung, s.Bereich));
        Assert.Equal(7, (int)JsonNode.Parse(EchtProbesatz2026.Datei())!["format"]!);
    }

    [Fact]
    public void NeueFormen_AnDenStellenDesStartTests()
    {
        var s = Assert.Single(Bestand().Saetze);
        Assert.Equal(EchtSaetze.FormSql, Teil(s, EchtProbesatz2026.Sql).Antwort.Form);
        Assert.NotNull(Teil(s, EchtProbesatz2026.Sql).Antwort.SqlDatenbank);
        Assert.Equal(EchtSaetze.FormAchsen, Teil(s, EchtProbesatz2026.Achsen).Antwort.Form);
        var netz = Teil(s, EchtProbesatz2026.Netzplan).Antwort;
        Assert.Equal(EchtSaetze.FormNetzplan, netz.Form);
        Assert.Equal(["A", "B", "C", "D"], netz.Projektnetz!.Vorgaenge.Select(v => v.Id));
        Assert.Equal("zeichnen", netz.Projektnetz.Modus);
        var epk = Teil(s, EchtProbesatz2026.Epk);
        Assert.Equal(EchtZeichnung.Epk, epk.Antwort.Diagramm);
        Assert.Contains(epk.Anlagen, a => s.Anlage(a)?.Notation == EchtZeichnung.Epk);
        var seq = Teil(s, EchtProbesatz2026.Sequenz).Antwort;
        Assert.NotNull(seq.Sequenz);
        Assert.True(seq.SequenzVorgabe!.Teilnehmer.Count >= 3, "der Start-Test zieht zwischen drei Lebenslinien");
        var rel = Teil(s, EchtProbesatz2026.Relational).Antwort;
        Assert.Equal(EchtSaetze.FormRelational, rel.Form);
        Assert.Equal("Tierhalter", Assert.Single(rel.RelationalVorgabe).Name);
        Assert.Equal(EchtSaetze.FormSkizze, Teil(s, EchtProbesatz2026.Skizze).Antwort.Form);
    }

    [Fact]
    public void Kennung_InKeinemEchtenSatz()
    {
        var echt = JsonNode.Parse(File.ReadAllBytes(EchtTestDatei.Datei))!["saetze"]!.AsArray().Select(x => (string?)x!["kennung"]).ToHashSet();
        Assert.DoesNotContain(EchtProbesatz2026.Kennung, echt);
        foreach (var datei in Directory.GetFiles(EchtTestDatei.Ordner, "*.json"))
        {
            Assert.DoesNotContain("\"" + EchtProbesatz2026.Kennung + "\"", File.ReadAllText(datei), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Gegenprobe_OhneDatenbankAnlage_Abgewiesen()
    {
        var datei = JsonNode.Parse(EchtProbesatz2026.Datei())!.AsObject();
        var anlagen = datei["saetze"]![0]!["anlagen"]!.AsArray();
        anlagen.Remove(anlagen.Single(a => (string?)a!["art"] == "datenbank"));
        var b = EchtSaetze.Laden(Encoding.UTF8.GetBytes(datei.ToJsonString()));
        Assert.Empty(b.Saetze);
        Assert.NotEmpty(b.Fehler);
    }
}
