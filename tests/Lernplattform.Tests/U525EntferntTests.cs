using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Pruefung;

namespace Lernplattform.Tests;

/// <summary>
/// U525 Bau (Plan U525-11 Schritte 5, 6, 8 mit Fassung 2 aus U525-12): eine alte Aufgabe, die eine Uebungsaufgabe 2026 ersetzt, wird
/// zum Platzhalter <c>{"fachrichtung": "ae", "entfernt": true}</c>. Abnahmesaetze: (5) die Stelle bleibt (Nummer aller anderen
/// gleich), der Eintrag ist nie sichtbar, nie angeboten, hat keine Aufgabenteile und wird nicht als Inhaltsfehler gemeldet; die
/// Gesamtliste behaelt ihn, nur die Sicht laesst ihn weg; (6) der Abgleich meldet fuer ihn keine fehlende Fachrichtung (Gegenprobe:
/// Platzhalter "im_paket" ohne Paket meldet weiter); (8) die Probeklausur alter Form und das Ueben je Teil ziehen ihn nie; Bereinigung
/// sieht dieselben Stellen wie vorher (Bereinigung.cs unveraendert). Nur Testdaten (A3).
/// </summary>
public sealed class U525EntferntTests : IDisposable
{
    private static readonly string Lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "u525_entfernt_" + Guid.NewGuid().ToString("N"));

    public U525EntferntTests() => Directory.CreateDirectory(_tmp);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_tmp, true);
        }
        catch (IOException)
        {
        }
    }

    private static Func<string, byte[]?> Repo => name =>
        Path.Combine(Lernen, name + ".json") is var pfad && File.Exists(pfad) ? File.ReadAllBytes(pfad) : null;

    private static readonly Lazy<Lerninhalte> Bisher = new(() => Lerninhalte.Laden(Pfade.Inhalte));

    /// <summary>Stellen (ab 0, in szenarien_ap2.json) der ersten <paramref name="n"/> Eintraege von <paramref name="fr"/>.</summary>
    internal static List<int> Stellen(string fr, int n)
    {
        var liste = JsonNode.Parse(Repo("szenarien_ap2")!)!.AsArray();
        return [.. Enumerable.Range(0, liste.Count).Where(i => (string?)liste[i]!["fachrichtung"] == fr).Take(n)];
    }

    /// <summary>App-Dateien, in denen die Stellen <paramref name="stellen"/> von szenarien_ap2.json Platzhalter sind (Wert <paramref name="feld"/> = true).</summary>
    internal static Func<string, byte[]?> MitPlatzhalter(IEnumerable<int> stellen, string feld = "entfernt")
    {
        var liste = JsonNode.Parse(Repo("szenarien_ap2")!)!.AsArray();
        foreach (var i in stellen)
        {
            liste[i] = new JsonObject { ["fachrichtung"] = (string?)liste[i]!["fachrichtung"], [feld] = true };
        }
        var bytes = Encoding.UTF8.GetBytes(liste.ToJsonString());
        return name => name == "szenarien_ap2" ? bytes : Repo(name);
    }

    internal static Lerninhalte Laden(Func<string, byte[]?> lernen, string fr) =>
        Lerninhalte.MitLernen(Bisher.Value, new LernenOrdner(lernen), ["si", fr]);

    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void S5_Entfernt_StelleBleibt_NieSichtbar_KeineTeile_KeinInhaltsfehler(string fr)
    {
        var stellen = Stellen(fr, 3);
        var vorher = Laden(Repo, fr);
        var nachher = Laden(MitPlatzhalter(stellen), fr);
        var gesamtVorher = vorher.Ap2SzenarienFuer(fr);
        var gesamt = nachher.Ap2SzenarienFuer(fr);

        // Gesamtliste: gleiche Laenge, gleiche Nummern, an den Stellen der Platzhalter
        Assert.Equal(gesamtVorher.Count, gesamt.Count);
        Assert.Equal(gesamtVorher.Select(e => e.Nummer), gesamt.Select(e => e.Nummer));
        var bisher = Bisher.Value.Ap2Szenarien.Count;
        var entfernt = gesamt.Where(e => e.Entfernt).ToList();
        Assert.Equal(stellen.Select(s => bisher + s + 1), entfernt.Select(e => e.Nummer));
        Assert.All(entfernt, e => Assert.False(e.SichtbarFuer(fr)));
        Assert.All(entfernt, e => Assert.Null(Kriterien.Teile(e)));
        // die uebrigen unveraendert (gleicher Titel an gleicher Stelle)
        for (var i = 0; i < gesamt.Count; i++)
        {
            if (!gesamt[i].Entfernt)
            {
                Assert.Equal(gesamtVorher[i].Titel, gesamt[i].Titel);
            }
        }

        // Sicht: ohne die entfernten, Gegenprobe vorher mit ihnen
        var sicht = nachher.Fuer(fr).Ap2Szenarien;
        var sichtVorher = vorher.Fuer(fr).Ap2Szenarien;
        Assert.Equal(sichtVorher.Count - stellen.Count, sicht.Count);
        Assert.All(entfernt, e => Assert.DoesNotContain(sicht, s => s.Nummer == e.Nummer));
        Assert.All(entfernt, e => Assert.Contains(sichtVorher, s => s.Nummer == e.Nummer));

        // Inhaltspruefung: der Platzhalter ist kein Fehler (gleiche Meldungen wie ohne ihn bis auf die der entfernten Eintraege)
        var meldungen = InhaltePruefung.Pruefen(nachher);
        Assert.DoesNotContain(meldungen, m => entfernt.Any(e => m.Contains($"Nr. {e.Nummer}:", StringComparison.Ordinal)));
        Assert.Subset(InhaltePruefung.Pruefen(vorher).ToHashSet(), meldungen.ToHashSet());
    }

    [Fact]
    public void S5_Lader_PlatzhalterBleibtUnveraendert_GegenprobeOhneFeldWirdUmgewandelt()
    {
        var mit = Encoding.UTF8.GetBytes("""[{"fachrichtung": "ae", "entfernt": true}]""");
        var eintrag = Assert.Single(Lerninhalte.LadeListe(mit, "szenarien_ap2"));
        Assert.True(Lerninhalte.IstEntfernt(eintrag));
        Assert.Equal("""{"fachrichtung":"ae","entfernt":true}""", eintrag.ToJsonString());
        // Gegenprobe: "entfernt": false ist kein Platzhalter, der Lader wandelt um und meldet den fehlenden Fachbereich klar
        var ohne = Encoding.UTF8.GetBytes("""[{"fachrichtung": "ae", "entfernt": false}]""");
        Assert.Throws<InvalidDataException>(() => Lerninhalte.LadeListe(ohne, "szenarien_ap2"));
    }

    [Fact]
    public void S8_ProbeklausurUndUeben_ZiehenEntfernteNie_GegenprobeVorher()
    {
        const string fr = "ae";
        var stellen = Stellen(fr, 200);
        var vorher = new KlausurInhalte(Laden(Repo, fr));
        var nachher = new KlausurInhalte(Laden(MitPlatzhalter(stellen), fr));
        var quelle = "ap2_" + fr;
        var liste = nachher.Quelle(quelle);
        var entfernt = Enumerable.Range(0, liste.Count).Where(i => liste[i].Entfernt).ToHashSet();
        Assert.Equal(stellen.Count, entfernt.Count);
        foreach (var bereich in new[] { "b1", "b2" })
        {
            var art = nachher.Art(Fachrichtung.Nach(fr).Bereich(bereich).Art)!;
            foreach (var thema in art.Themen!.SelectMany(w => w))
            {
                var nutzbar = nachher.Nutzbar(quelle, thema);
                Assert.DoesNotContain(nutzbar, entfernt.Contains);
                // Gegenprobe: vorher waren die Stellen nutzbar (dieselben Indizes, nur ohne die entfernten)
                Assert.Equal(vorher.Nutzbar(quelle, thema).Where(i => !entfernt.Contains(i)), nutzbar);
            }
        }
        Assert.Contains(entfernt, i => vorher.Teile(quelle, i) is not null);
        Assert.All(entfernt, i => Assert.Null(nachher.Teile(quelle, i)));
    }

    [Fact]
    public void S6_FehlenNachAbgleich_EntferntMeldetNichts_GegenprobeImPaket()
    {
        const string fr = "ae";
        var stelle = Stellen(fr, 1)[0];
        var pfad = Path.Combine(_tmp, "lernplattform.db");
        {
            var lernstand = new Lernstand(pfad);
            Assert.True(lernstand.Schreiben("INSERT INTO scenario_events (timestamp, scenario_index, title, theme, correct) VALUES ($z, $i, 'alt', 'x', 1)",
                ("$z", "2026-12-10T09:00:00"), ("$i", (long)(Bisher.Value.Ap2Szenarien.Count + stelle))));
        }
        var lernstand2 = new Lernstand(pfad);
        var entferntOrdner = new LernenOrdner(MitPlatzhalter([stelle]));
        var entfernt = Lerninhalte.MitLernen(Bisher.Value, entferntOrdner, ["si", fr]);
        Assert.Empty(FachrichtungsPaket.FehlenNachAbgleich(lernstand2, entfernt, entferntOrdner, "si"));
        // Gegenprobe: dieselbe Stelle als Platzhalter "im_paket" ohne Paket meldet FIAE
        var paketOrdner = new LernenOrdner(MitPlatzhalter([stelle], "im_paket"));
        var imPaket = Lerninhalte.MitLernen(Bisher.Value, paketOrdner, ["si", fr]);
        Assert.Equal([fr], FachrichtungsPaket.FehlenNachAbgleich(lernstand2, imPaket, paketOrdner, "si"));
    }

    /// <summary>
    /// Bereinigung (Bereinigung.cs unveraendert, Antwort Chat U525-11 Frage 1 = a): mit entfernten Eintraegen sieht sie dieselben
    /// Stellen; eine alte falsch gebuchte Zeile einer NICHT entfernten Aufgabe wird gleich gefunden; Gegenprobe: eine Zeile mit dem
    /// Titel der entfernten Aufgabe auf ihrer Stelle wird nicht mehr gefunden (der Platzhalter hat keinen Titel, im Zweifel nichts aendern).
    /// </summary>
    [Fact]
    public void S5_Bereinigung_GleicheStellen_EntfernteNieBerichtigt()
    {
        const string fr = "ae";
        var stellen = Stellen(fr, 2);
        var vorher = Laden(Repo, fr);
        var nachher = Laden(MitPlatzhalter([stellen[0]]), fr);
        var liste = vorher.Ap2SzenarienFuer(fr);
        var si = vorher.Ap2SzenarienFuer("si");
        // zwei Stellen der FIAE-Liste, deren FISI-Szenario an derselben Stelle anders heisst
        var weg = Enumerable.Range(0, liste.Count).First(i => i < si.Count && liste[i].Nummer - 1 == Bisher.Value.Ap2Szenarien.Count + stellen[0]
            && (si[i].Titel ?? "") != (liste[i].Titel ?? ""));
        var bleibt = Enumerable.Range(0, liste.Count).First(i => i != weg && i < si.Count && liste[i].Nummer - 1 != i
            && (si[i].Titel ?? "") != (liste[i].Titel ?? ""));
        var pfad = Path.Combine(_tmp, "bereinigung.db");
        var lernstand = new Lernstand(pfad);
        foreach (var (index, zeit) in new[] { (weg, "2026-01-01T10:00:00"), (bleibt, "2026-01-01T11:00:00") })
        {
            var daten = new JsonObject { ["aufgaben"] = new JsonArray(new JsonObject { ["quelle"] = "ap2_" + fr, ["index"] = index }) };
            Assert.True(lernstand.Schreiben("INSERT INTO pruefungen (timestamp, utc_offset, art, punkte, note, dauer, daten, uid)"
                + " VALUES ($z, 60, 'softwareprodukt', 50.0, 'x', 60, $d, $u)", ("$z", zeit), ("$d", daten.ToJsonString()), ("$u", "p" + zeit)));
            Assert.True(lernstand.Schreiben("INSERT INTO scenario_events (timestamp, utc_offset, scenario_index, title, theme, correct, uid)"
                + " VALUES ($z, 60, $i, $t, $th, 1, $u)", ("$z", zeit), ("$i", (long)index), ("$t", liste[index].Titel ?? ""),
                ("$th", liste[index].SzenarioThema ?? ""), ("$u", "s" + zeit)));
        }
        var funde = Bereinigung.Suchen(lernstand, nachher);
        var fund = Assert.Single(funde);
        Assert.Equal((bleibt, liste[bleibt].Nummer - 1), ((int)fund.Alt, fund.Neu));
        // Gegenprobe: ohne Platzhalter findet sie beide (die Stellen sind dieselben)
        Assert.Equal(2, Bereinigung.Suchen(lernstand, vorher).Count);
    }
}
