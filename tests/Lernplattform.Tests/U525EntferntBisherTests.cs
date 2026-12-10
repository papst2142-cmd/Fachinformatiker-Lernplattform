using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;

namespace Lernplattform.Tests;

/// <summary>
/// U525 Einmischen (P12-819 Punkt 3, Plan U525-11 Schritt 4): FISI- und AP1-Stellen der bisherigen Inhalte, die eine Uebungsaufgabe
/// 2026 ersetzt, stehen in inhalte_csharp/lernen/entfernt_bisher.json; inhalte/ bleibt bytegleich. Abnahmesaetze: der Lader macht
/// daraus Platzhalter "entfernt" (Stelle bleibt, Nummern gleich, nie sichtbar, keine Teile, kein Inhaltsfehler); das Spiel (Bisher)
/// sieht sie unveraendert; ein anderer Titel, eine doppelte oder fehlende Stelle ist ein klarer Fehler; ein Platzhalter "im_paket"
/// bleibt; die Bereinigung findet mit den Marken genau dieselben Zeilen (Gegenprobe ohne Marken). Nur Testdaten (A3).
/// </summary>
public sealed class U525EntferntBisherTests : IDisposable
{
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "u525_bisher_" + Guid.NewGuid().ToString("N"));

    public U525EntferntBisherTests() => Directory.CreateDirectory(_tmp);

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

    private static readonly Lazy<Lerninhalte> Bisher = new(() => Lerninhalte.Laden(Pfade.Inhalte));

    /// <summary>Die ersten <paramref name="n"/> FISI-Stellen (Einteilung si) in inhalte/szenarien_ap2.json.</summary>
    private static List<int> SiStellen(int n)
    {
        var alle = U525EntferntTests.Laden(Repo(null), "ae");
        var si = alle.Ap2SzenarienFuer("si");
        return [.. si.Where(e => e.Nummer <= Bisher.Value.Ap2Szenarien.Count).Select(e => e.Nummer - 1).Take(n)];
    }

    private static Func<string, byte[]?> Repo(byte[]? entfernt) => name =>
        name == Lerninhalte.EntferntBisherDatei ? entfernt
        : Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen", name + ".json") is var pfad && File.Exists(pfad) ? File.ReadAllBytes(pfad) : null;

    private static byte[] Datei(IEnumerable<(string Datei, int Stelle, string? Hash)> eintraege)
    {
        var liste = new JsonArray();
        foreach (var (datei, stelle, hash) in eintraege)
        {
            var titel = (datei == "szenarien_ap2" ? Bisher.Value.Ap2Szenarien : Bisher.Value.Ap1Szenarien)[stelle].Titel ?? "";
            liste.Add(new JsonObject
            {
                ["datei"] = datei, ["stelle"] = stelle, ["titel_hash16"] = hash ?? Lerninhalte.TitelHash16(titel),
                ["kennung"] = "probe_" + datei + "_" + stelle,
            });
        }
        return Encoding.UTF8.GetBytes(new JsonObject { ["_hinweis"] = "Probe", ["eintraege"] = liste }.ToJsonString());
    }

    [Fact]
    public void Lader_SiUndAp1_StelleBleibt_NieSichtbar_SpielUnveraendert_GegenprobeOhneDatei()
    {
        var si = SiStellen(3);
        var ap1 = new[] { 0, 2 };
        var datei = Datei([.. si.Select(s => ("szenarien_ap2", s, (string?)null)), .. ap1.Select(s => ("szenarien_ap1", s, (string?)null))]);
        var vorher = U525EntferntTests.Laden(Repo(null), "ae");
        var nachher = U525EntferntTests.Laden(Repo(datei), "ae");
        Assert.Equal(si.Count + ap1.Length, nachher.EntferntBisher.Count);
        Assert.Empty(vorher.EntferntBisher);

        // Gesamtlisten: gleiche Laenge und Nummern, Platzhalter genau an den Stellen
        foreach (var (liste, liste0, stellen) in new[] { (nachher.Ap2Szenarien, vorher.Ap2Szenarien, si.ToArray()), (nachher.Ap1Szenarien, vorher.Ap1Szenarien, ap1) })
        {
            Assert.Equal(liste0.Select(e => e.Nummer), liste.Select(e => e.Nummer));
            Assert.Equal(stellen, Enumerable.Range(0, liste.Count).Where(i => liste[i].Entfernt));
            Assert.All(stellen, s => Assert.Null(Kriterien.Teile(liste[s])));
            Assert.All(stellen, s => Assert.Equal(liste0[s].Zugehoerigkeit, liste[s].Zugehoerigkeit));
            // Gegenprobe: ohne Datei war dort eine echte Aufgabe mit Teilen
            Assert.All(stellen, s => Assert.False(liste0[s].Entfernt));
        }
        var siListe = nachher.Ap2SzenarienFuer("si");
        Assert.Equal(vorher.Ap2SzenarienFuer("si").Count, siListe.Count);
        Assert.Equal(si, Enumerable.Range(0, siListe.Count).Where(i => siListe[i].Entfernt));

        // Sicht: FISI ohne die drei, jede Fachrichtung ohne die zwei AP1 (Gegenprobe: vorher mit ihnen)
        Assert.Equal(vorher.Fuer("si").Ap2Szenarien.Count - si.Count, nachher.Fuer("si").Ap2Szenarien.Count);
        foreach (var fr in new[] { "si", "ae" })
        {
            Assert.Equal(vorher.Fuer(fr).Ap1Szenarien.Count - ap1.Length, nachher.Fuer(fr).Ap1Szenarien.Count);
            Assert.DoesNotContain(nachher.Fuer(fr).Ap1Szenarien, e => ap1.Contains(e.Nummer - 1));
        }

        // Spiel: Bisher ohne Marken (gleiche Titel an allen Stellen)
        Assert.Equal(vorher.Bisher.Ap2Szenarien.Select(e => e.Titel), nachher.Bisher.Ap2Szenarien.Select(e => e.Titel));
        Assert.Equal(vorher.Bisher.Ap1Szenarien.Select(e => e.Titel), nachher.Bisher.Ap1Szenarien.Select(e => e.Titel));
        Assert.DoesNotContain(nachher.Bisher.Ap2Szenarien, e => e.Entfernt);

        // Inhaltspruefung: kein neuer Fehler (die entfernten fallen nur weg)
        Assert.Subset(InhaltePruefung.Pruefen(vorher).ToHashSet(), InhaltePruefung.Pruefen(nachher).ToHashSet());

        // nachgeladene Fachrichtung behaelt die Marken
        var mitDv = nachher.MitFachrichtung("dv");
        Assert.Equal(si, Enumerable.Range(0, mitDv.Alle.Ap2Szenarien.Count).Where(i => mitDv.Alle.Ap2Szenarien[i].Entfernt).Take(si.Count));
    }

    [Fact]
    public void Lader_FehlerKlar_AndererTitel_Doppelt_HinterDemEnde_FalscheDatei()
    {
        var s = SiStellen(1)[0];
        var falsch = Datei([("szenarien_ap2", s, "0000000000000000")]);
        var e1 = Assert.Throws<InvalidDataException>(() => U525EntferntTests.Laden(Repo(falsch), "ae"));
        Assert.Contains("anderer Titel", e1.Message, StringComparison.Ordinal);
        var doppelt = Datei([("szenarien_ap2", s, null), ("szenarien_ap2", s, null)]);
        Assert.Contains("doppelt", Assert.Throws<InvalidDataException>(() => U525EntferntTests.Laden(Repo(doppelt), "ae")).Message, StringComparison.Ordinal);
        var ende = Encoding.UTF8.GetBytes("""{"eintraege": [{"datei": "szenarien_ap1", "stelle": 99999, "titel_hash16": "x", "kennung": "k"}]}""");
        Assert.Contains("gibt es nicht", Assert.Throws<InvalidDataException>(() => U525EntferntTests.Laden(Repo(ende), "ae")).Message, StringComparison.Ordinal);
        var datei = Encoding.UTF8.GetBytes("""{"eintraege": [{"datei": "karteikarten", "stelle": 0, "titel_hash16": "x", "kennung": "k"}]}""");
        Assert.Throws<InvalidDataException>(() => U525EntferntTests.Laden(Repo(datei), "ae"));
        var ohneStelle = Encoding.UTF8.GetBytes("""{"eintraege": [{"datei": "szenarien_ap1", "stelle": -1, "titel_hash16": "x", "kennung": "k"}]}""");
        Assert.Throws<InvalidDataException>(() => U525EntferntTests.Laden(Repo(ohneStelle), "ae"));
        // Gegenprobe: dieselbe Stelle mit richtigem Hash laedt
        Assert.Single(U525EntferntTests.Laden(Repo(Datei([("szenarien_ap2", s, null)])), "ae").EntferntBisher);
    }

    [Fact]
    public void Markieren_PlatzhalterImPaketBleibt_GegenprobeEchterEintrag()
    {
        var imPaket = new Lerninhalt(InhaltArt.Ap2Szenario, 1, new JsonObject { ["fachrichtung"] = "si", ["im_paket"] = true });
        var echt = Bisher.Value.Ap2Szenarien[1];
        var eintraege = new[]
        {
            new Lerninhalte.EntferntBisherEintrag("szenarien_ap2", 0, "0000000000000000", "k0"),
            new Lerninhalte.EntferntBisherEintrag("szenarien_ap2", 1, Lerninhalte.TitelHash16(echt.Titel ?? ""), "k1"),
        };
        var ergebnis = Lerninhalte.EntferntMarkieren([imPaket, echt], "szenarien_ap2", eintraege);
        Assert.Same(imPaket, ergebnis[0]);
        Assert.True(ergebnis[1].Entfernt);
        Assert.Equal(echt.Nummer, ergebnis[1].Nummer);
        // andere Datei: unveraendert
        Assert.Same(echt, Lerninhalte.EntferntMarkieren([imPaket, echt], "szenarien_ap1", eintraege)[1]);
    }

    /// <summary>
    /// Bereinigung (Bereinigung.cs unveraendert): sie vergleicht Titel an FISI-Stellen. Mit den FISI-Marken findet sie genau dieselben
    /// falsch gebuchten Zeilen von FIAE/FIDP/FIDV wie ohne (Gegenprobe: alle Funde liegen auf entfernten FISI-Stellen, ohne Marken
    /// dieselben); eine FISI-Zeile auf einer entfernten Stelle wird nie umgeschrieben. Die Marken koennten das Ergebnis nur bei gleichem
    /// Titel von FISI und Fachrichtung an derselben Stelle aendern: das gibt es in den echten Dateien nicht.
    /// </summary>
    [Fact]
    public void Bereinigung_Si_GleicheFunde_MitUndOhneMarken()
    {
        var si = SiStellen(6);
        var datei = Datei(si.Select(s => ("szenarien_ap2", s, (string?)null)));
        var vorher = U525EntferntTests.Laden(Repo(null), "ae").MitFachrichtung("dpa").MitFachrichtung("dv");
        var nachher = U525EntferntTests.Laden(Repo(datei), "ae").MitFachrichtung("dpa").MitFachrichtung("dv");
        var siVorher = vorher.Ap2SzenarienFuer("si");
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var liste = vorher.Ap2SzenarienFuer(fr);
            Assert.DoesNotContain(Enumerable.Range(0, Math.Min(liste.Count, siVorher.Count)),
                i => (siVorher[i].Titel ?? "") == (liste[i].Titel ?? ""));
        }
        var pfad = Path.Combine(_tmp, "bereinigung.db");
        var lernstand = new Lernstand(pfad);
        var n = 0;
        foreach (var fr in new[] { "ae", "dpa", "dv", "si" })
        {
            var liste = vorher.Ap2SzenarienFuer(fr);
            foreach (var index in si.Take(2))
            {
                var zeit = $"2026-01-0{1 + n / 9}T1{n % 9}:00:00";
                n++;
                var quelle = fr == "si" ? "ap2" : "ap2_" + fr;
                var daten = new JsonObject { ["aufgaben"] = new JsonArray(new JsonObject { ["quelle"] = quelle, ["index"] = index }) };
                Assert.True(lernstand.Schreiben("INSERT INTO pruefungen (timestamp, utc_offset, art, punkte, note, dauer, daten, uid)"
                    + " VALUES ($z, 60, 'x', 50.0, 'x', 60, $d, $u)", ("$z", zeit), ("$d", daten.ToJsonString()), ("$u", "p" + zeit)));
                Assert.True(lernstand.Schreiben("INSERT INTO scenario_events (timestamp, utc_offset, scenario_index, title, theme, correct, uid)"
                    + " VALUES ($z, 60, $i, $t, $th, 1, $u)", ("$z", zeit), ("$i", (long)index), ("$t", liste[index].Titel ?? ""),
                    ("$th", liste[index].SzenarioThema ?? ""), ("$u", "s" + zeit)));
            }
        }
        var ohne = Bereinigung.Suchen(lernstand, vorher);
        var mit = Bereinigung.Suchen(lernstand, nachher);
        // drei Fachrichtungen je zwei falsch gebuchte Zeilen, FISI-Zeilen nie
        Assert.Equal(6, ohne.Count);
        Assert.Equal(ohne, mit);
        Assert.All(mit, f => Assert.Contains((int)f.Alt, si));
        Assert.All(si.Take(2), s => Assert.True(nachher.Ap2SzenarienFuer("si")[s].Entfernt));
    }
}
