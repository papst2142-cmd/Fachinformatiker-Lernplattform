using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Projekt;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;
using Lernplattform.Core.Zufall;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 9 W2 (Weisung P9-5, Plan Phase 9 Abschnitte 5 und 12.1): Ordner inhalte_csharp/lernen mit
/// Ladepruefung (Meldungen gleich dem unabhaengigen Skript werkzeuge/vergleich/pruefe_lerninhalte.py,
/// Vergleichswerte G52), Einteilung der bisherigen Inhalte (einteilung_bisher.json), Sicht je
/// Fachrichtung, Klausur b1/b2 fuer FIAE mit Probe-Inhalten, "FISI unveraendert", "Wechsel ohne Verlust"
/// und Abgleich zweier Geraete mit verschiedener Wahl. Nur Testdaten (A3).
/// </summary>
public class LerninhalteTests
{
    private static readonly JsonElement G52 = VergleichsHilfe.Lade("lerninhalte_pruefung.json");
    private static readonly string Lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
    private static readonly string Probe = Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "probe");

    /// <summary>Datei aus dem ersten Ordner, der sie hat (Name ohne ".json"), sonst null.</summary>
    internal static Func<string, byte[]?> Ordner(params string[] ordner) => name =>
        ordner.Select(o => Path.Combine(o, name + ".json")).FirstOrDefault(File.Exists) is { } pfad ? File.ReadAllBytes(pfad) : null;

    /// <summary>
    /// A 1.18.0 (L0): der Stand vor dem Loeschen (<see cref="L0Vorher"/>); die Zaehltests der Wellen davor beschreiben die
    /// Stellen in den Dateien vor L0 und rechnen darauf, <see cref="L2_SichtbareZahlen_VorUndNachL0Gleich"/> prueft heute.
    /// </summary>
    private static Lerninhalte VorL0() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), L0Vorher.Ordner());

    /// <summary>A 1.24.0 (Weisung P12-477): heutiger Stand ohne die seit A 1.24.0 angehaengten Eintraege (<see cref="L0Vorher.OrdnerVorP477"/>).</summary>
    private static Lerninhalte VorP477() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), L0Vorher.OrdnerVorP477());

    /// <summary>A 1.25.0 (Weisung P12-477): Stand A 1.24.0, ohne die FIDV-Pruefungsaufgaben (<see cref="L0Vorher.OrdnerVorFidv"/>).</summary>
    private static Lerninhalte VorFidv() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), L0Vorher.OrdnerVorFidv());

    /// <summary>A 1.26.0 (Weisung P12-479): Stand A 1.25.0, ohne die FIAE-Pruefungsaufgaben (<see cref="L0Vorher.OrdnerVorFiae"/>).</summary>
    private static Lerninhalte VorFiae() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), L0Vorher.OrdnerVorFiae());

    /// <summary>Immer frisch geladen: MitLernen setzt die Zugehoerigkeit der bisherigen Eintraege.</summary>
    private static Lerninhalte Echt() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), Ordner(Lernen));

    private static Lerninhalte MitProbe() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), Ordner(Probe, U525Vorher.Ordner));

    /// <summary>U525 (P12-819): Stand vor dem Einmischen der Uebungsaufgaben 2026 (<see cref="U525Vorher"/>); die Zaehl- und Sichttests der Wellen davor rechnen darauf.</summary>
    private static Lerninhalte EchtVorU525() => Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), U525Vorher.Lesen);

    private static List<string> Texte(JsonElement liste) => [.. liste.EnumerateArray().Select(e => e.GetString()!)];

    // -- Ladepruefung (G52) --------------------------------------------------------------------

    [Fact]
    public void EchteUndProbeOhneMeldung_GleichSkript()
    {
        Assert.Equal(Texte(G52.GetProperty("echt")), InhaltePruefung.PruefenLernen(Echt()));
        Assert.Empty(InhaltePruefung.PruefenLernen(Echt()));
        Assert.Equal(Texte(G52.GetProperty("probe")), InhaltePruefung.PruefenLernen(MitProbe()));
        Assert.Empty(InhaltePruefung.PruefenLernen(MitProbe()));
    }

    public static TheoryData<string> Faelle()
    {
        var daten = new TheoryData<string>();
        foreach (var fall in FaelleDatei()["faelle"]!.AsArray())
        {
            daten.Add(fall!["name"]!.GetValue<string>());
        }
        return daten;
    }

    private static JsonNode FaelleDatei() => JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "faelle.json")))!;

    /// <summary>Jeder Fehlerfall (Aenderung an einer Kopie der Probe) liefert genau die Meldungen des Skripts, mindestens eine.</summary>
    [Theory]
    [MemberData(nameof(Faelle))]
    public void Fehlerfall_GleichSkript(string name)
    {
        var fall = FaelleDatei()["faelle"]!.AsArray().Single(f => f!["name"]!.GetValue<string>() == name)!;
        var dateien = new Dictionary<string, JsonNode>();
        JsonNode Datei(string n) => dateien.TryGetValue(n, out var d) ? d
            : dateien[n] = JsonNode.Parse(Ordner(Probe, Lernen)(n) ?? throw new InvalidOperationException(n))!;
        foreach (var aenderung in fall["aenderungen"]!.AsArray())
        {
            var teile = aenderung!.AsArray();
            JsonNode ziel = Datei(teile[0]!.GetValue<string>());
            var pfad = teile[1]!.AsArray();
            for (var i = 0; i < pfad.Count - 1; i++)
            {
                ziel = Schritt(ziel, pfad[i]!)!;
            }
            var letzter = pfad[^1]!;
            var art = teile[2]!.GetValue<string>();
            var wert = teile[3]?.DeepClone();
            if (ziel is JsonArray liste)
            {
                var index = letzter.GetValue<int>();
                if (art == "setze") { liste[index] = wert; } else { liste.RemoveAt(index); }
            }
            else
            {
                var schluessel = letzter.GetValue<string>();
                if (art == "setze") { ziel.AsObject()[schluessel] = wert; } else { Assert.True(ziel.AsObject().Remove(schluessel), schluessel); }
            }
        }
        var lesen = Ordner(Probe, Lernen);
        var inhalte = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte),
            n => dateien.TryGetValue(n, out var d) ? Encoding.UTF8.GetBytes(d.ToJsonString()) : lesen(n));
        var soll = Texte(G52.GetProperty("faelle").GetProperty(name));
        Assert.NotEmpty(soll);
        Assert.Equal(soll, InhaltePruefung.PruefenLernen(inhalte));
    }

    private static JsonNode? Schritt(JsonNode knoten, JsonNode teil) =>
        knoten is JsonArray liste ? liste[teil.GetValue<int>()] : knoten.AsObject()[teil.GetValue<string>()];

    [Fact]
    public void AlleFehlerfaelleAuchImSkript()
    {
        Assert.Equal(FaelleDatei()["faelle"]!.AsArray().Select(f => f!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal),
            G52.GetProperty("faelle").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void KaputteLernenDatei_BisherigeBleiben()
    {
        var fehler = new List<Exception>();
        var lesen = Ordner(Probe, Lernen);
        var inhalte = Lerninhalte.MitLernenSicher(() => Lerninhalte.Laden(Pfade.Inhalte),
            n => n == "karteikarten" ? Encoding.UTF8.GetBytes("[{\"cat\": \"gibtsnicht\", \"q\": \"x\"}]") : lesen(n), fehler.Add);
        Assert.Single(fehler);
        var vorher = Lerninhalte.Laden(Pfade.Inhalte);
        Assert.Equal(Schluessel(vorher.Karteikarten), Schluessel(inhalte.Fuer("si").Karteikarten));
        Assert.Equal(Schluessel(vorher.Quizfragen), Schluessel(inhalte.Fuer("si").Quizfragen));
        Assert.Empty(inhalte.Fuer("ae").Karteikarten);     // ohne Einteilung gilt si
        Assert.Empty(InhaltePruefung.PruefenLernen(Lerninhalte.MitLernenSicher(() => Lerninhalte.Laden(Pfade.Inhalte), Ordner(Lernen), fehler.Add)));
        Assert.Single(fehler);
    }

    // -- Einteilung und Sicht ------------------------------------------------------------------

    private static int Fachfragen(Lerninhalte inhalte, string fr) => inhalte.FachgespraechFuer(Fachgespraech.Laden(Pfade.Inhalte), fr).Count;

    [Theory]
    [InlineData("echt")]
    [InlineData("probe")]
    public void SichtJeFachrichtung_GleichSkript(string welche)
    {
        var alle = welche == "echt" ? Echt() : MitProbe();
        foreach (var fr in Fachrichtungen.Werte)
        {
            var soll = G52.GetProperty("sichten").GetProperty(welche).GetProperty(fr);
            var sicht = alle.Fuer(fr);
            Assert.Equal(fr, sicht.Sicht);
            Assert.Equal(soll.GetProperty("karteikarten").GetInt32(), sicht.Karteikarten.Count);
            Assert.Equal(soll.GetProperty("quizfragen").GetInt32(), sicht.Quizfragen.Count);
            Assert.Equal(soll.GetProperty("szenarien_ap1").GetInt32(), sicht.Ap1Szenarien.Count);
            Assert.Equal(soll.GetProperty("szenarien_ap2").GetInt32(), sicht.Ap2Szenarien.Count);
            Assert.Equal(soll.GetProperty("projektarbeiten").GetInt32(), sicht.Testprojekte.Count);
            Assert.Equal(soll.GetProperty("fachgespraech").GetInt32(), Fachfragen(alle, fr));
        }
    }

    [Fact]
    public void Einteilung_ZaehlungGleichSkript_JederBisherigeGenauEinmal()
    {
        var alle = Echt();
        var e = alle.Einteilung;
        foreach (var art in G52.GetProperty("einteilung").EnumerateObject())
        {
            foreach (var wert in art.Value.EnumerateObject())
            {
                Assert.Equal(wert.Value.GetInt32(), e.Anzahl(art.Name, wert.Name));
            }
        }
        var bisher = alle.Bisher;
        var schluessel = new Dictionary<string, List<string>>
        {
            [Einteilung.Karteikarten] = [.. bisher.Karteikarten.Select(k => k.Frage!)],
            [Einteilung.Quizfragen] = [.. bisher.Quizfragen.Take(bisher.AnzahlQuizfragenDatei).Select(q => q.Frage!)],
            [Einteilung.QuizErzeugt] = [.. bisher.Quizfragen.Skip(bisher.AnzahlQuizfragenDatei).Select(q => q.Frage!)],
            [Einteilung.Ap1] = [.. bisher.Ap1Szenarien.Select(s => s.Titel!)],
            [Einteilung.Ap2] = [.. bisher.Ap2Szenarien.Select(s => s.Titel!)],
            [Einteilung.Projekte] = [.. bisher.Testprojekte.Select(s => s.Titel!)],
            [Einteilung.Fachgespraech] = [.. Fachgespraech.Laden(Pfade.Inhalte).Select(f => f.Id)],
        };
        Assert.Equal(Einteilung.Arten.Order(StringComparer.Ordinal), schluessel.Keys.Order(StringComparer.Ordinal));
        foreach (var (art, liste) in schluessel)
        {
            // jeder Schluessel der Datei gibt es in inhalte/ (keine Leichen), Werte nur si oder gemeinsam
            Assert.All(e.Schluessel(art), s => Assert.Contains(s, liste));
            Assert.Equal(liste.Distinct().Count(), e.Anzahl(art, "si") + e.Anzahl(art, "gemeinsam"));
            Assert.Equal(e.Schluessel(art).Count, e.Anzahl(art, "si") + e.Anzahl(art, "gemeinsam"));
        }
        // AP2-Szenarien und Testprojekte nie gemeinsam: die FISI-Klausur nimmt Ap2SzenarienFuer("si"), ihre gespeicherten
        // Indizes (aufgaben[].index) blieben sonst nicht stabil (Gegenpruefung W2)
        Assert.Equal(0, e.Anzahl(Einteilung.Ap2, Fachrichtungen.Gemeinsam));
        Assert.Equal(0, e.Anzahl(Einteilung.Projekte, Fachrichtungen.Gemeinsam));
        Assert.Equal(bisher.Ap2Szenarien.Count, alle.Ap2SzenarienFuer("si").Count);
        // erzeugte Subnetz-Aufgaben (nicht in quizfragen.json) sind gemeinsam (Weisung P9-6), alle 54 mit Eintrag
        var erzeugt = alle.Quizfragen.Skip(bisher.AnzahlQuizfragenDatei).Take(bisher.Quizfragen.Count - bisher.AnzahlQuizfragenDatei).ToList();
        Assert.Equal(54, erzeugt.Count);
        Assert.All(erzeugt, q => Assert.Equal(Fachrichtungen.Gemeinsam, q.Zugehoerigkeit));
    }

    [Fact]
    public void EinteilungDatei_ErzeugerStehtFest()
    {
        var text = File.ReadAllText(Path.Combine(Lernen, "einteilung_bisher.json"));
        Assert.Contains("werkzeuge/inhalte/einteilen.py", text);
        Assert.EndsWith("}\n", text);
        Assert.DoesNotContain("\r", text);
    }

    // -- FISI: bisherige Inhalte unveraendert, neue nur angehaengt (seit A 0.53.0, Weisung P12-97) ---------------------

    [Fact]
    public void SiBisherigeUnveraendert_NeueSiInhalteNurAngehaengt()
    {
        var alle = EchtVorU525();
        var vorher = Lerninhalte.Laden(Pfade.Inhalte);
        foreach (var fr in new string?[] { "si", null, "xx" })
        {
            var si = alle.Fuer(fr);
            Assert.Equal("si", si.Sicht);
            // Karten und Fragen: die bisherigen genau gleich und vorn, dahinter nur Eintraege mit fachrichtung "si"
            foreach (var (alt, neu, zahl) in new[] { (vorher.Karteikarten, si.Karteikarten, 1019), (vorher.Quizfragen, si.Quizfragen, 1561) })
            {
                Assert.Equal(Schluessel(alt), Schluessel(neu.Take(alt.Count)));
                Assert.Equal(alt.Count + zahl, neu.Count);
                Assert.All(neu.Skip(alt.Count), e => Assert.Equal("si", e.Daten["fachrichtung"]!.GetValue<string>()));
            }
            Assert.Equal(Schluessel(vorher.Ap1Szenarien), Schluessel(si.Ap1Szenarien));
            Assert.Equal(Schluessel(vorher.Ap2Szenarien), Schluessel(si.Ap2Szenarien));
            Assert.Equal(Schluessel(vorher.Testprojekte), Schluessel(si.Testprojekte));
            Assert.Equal(vorher.ThemenReihenfolge, si.ThemenReihenfolge.Take(vorher.ThemenReihenfolge.Count));
            Assert.True(JsonNode.DeepEquals(vorher.Rahmenplan, si.Rahmenplan));
            Assert.Equal(vorher.Ap2SzenarienJeBlock(), si.Ap2SzenarienJeBlock());
        }
        // Gegenprobe: die Probe-Inhalte (FIAE, FIDP, FIDV ohne neue FISI-Eintraege) aendern an FISI nichts
        var probeSi = MitProbe().Fuer("si");
        Assert.Equal(Schluessel(vorher.Karteikarten), Schluessel(probeSi.Karteikarten));
        Assert.Equal(Schluessel(vorher.Quizfragen), Schluessel(probeSi.Quizfragen));
        Assert.Equal(Schluessel(vorher.Ap2Szenarien), Schluessel(probeSi.Ap2Szenarien));
        Assert.Equal(Schluessel(vorher.Testprojekte), Schluessel(probeSi.Testprojekte));
        Assert.Equal(vorher.ThemenReihenfolge, probeSi.ThemenReihenfolge);
        Assert.Equal(vorher.InhalteJeFachbereich(), probeSi.InhalteJeFachbereich());
        Assert.Equal(FachrichtungTexte.Zaehlteil(vorher, "si").Split('\n')[2..], FachrichtungTexte.Zaehlteil(probeSi, "si").Split('\n')[2..]);
    }

    private static List<string> Schluessel(IEnumerable<Lerninhalt> liste) =>
        [.. liste.Select(e => e.Nummer.ToString(CultureInfo.InvariantCulture) + "|" + e.Daten.ToJsonString())];

    [Fact]
    public void Dashboard_SiGleichBisher_AeZaehltNurDieSicht()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, "voll.db");
        File.Copy(Pfade.Vergleich("testdaten.db"), pfad);
        var heute = new DateOnly(2026, 10, 20);
        var ziel = Einstellungen.Ziel(new JsonObject());
        string Lies(Lerninhalte inhalte) => JsonSerializer.Serialize(
            DashboardWerte.Lesen(pfad, heute, new DashboardInhalte(inhalte), ziel, null, Path.Combine(ordner.Pfad, "fehler.log")));
        var alle = EchtVorU525();
        // FISI wie Python mit den bisherigen Inhalten (die Probe-Inhalte haben keine neuen FISI-Eintraege); seit A 0.53.0
        // (Weisung P12-97) zaehlt die echte FISI-Sicht die angehaengten FISI-Inhalte mit (Gegenprobe: mehr Inhalte)
        Assert.Equal(Lies(Lerninhalte.Laden(Pfade.Inhalte)), Lies(MitProbe().Fuer("si")));
        long Gesamt(Lerninhalte inhalte) => DashboardWerte.Lesen(pfad, heute, new DashboardInhalte(inhalte), ziel, null, Path.Combine(ordner.Pfad, "fehler.log")).InhalteGesamt;
        Assert.Equal(Gesamt(Lerninhalte.Laden(Pfade.Inhalte)) + 1019 + 1561, Gesamt(alle.Fuer("si")));
        var ae = alle.Fuer("ae");
        var aeInhalte = new DashboardInhalte(ae);
        var werte = DashboardWerte.Lesen(pfad, heute, aeInhalte, ziel, null, Path.Combine(ordner.Pfad, "fehler.log"));
        // Seitenleiste (LERNSTATUS) zaehlt wie die Kachel nur die Sicht
        Assert.Equal((werte.Bearbeitet, werte.InhalteGesamt), Lernstatus.Lesen(pfad, aeInhalte));
        var siInhalte = new DashboardInhalte(alle.Fuer("si"));
        Assert.True(Lernstatus.Lesen(pfad, siInhalte).Bearbeitet > werte.Bearbeitet);
        Assert.Equal(ae.InhalteJeFachbereich().Values.Sum(), werte.InhalteGesamt);
        Assert.All(werte.Kennzahlen, k => Assert.InRange(k.Wert, 0, k.Gesamt));
        Assert.Contains(werte.Kennzahlen, k => k.Gesamt == ae.Karteikarten.Count);
    }

    // -- Runde 1 FIAE (W3, Weisung P9-8), FIDP (W4, Weisung P9-10) und FIDV (W5, Weisung P9-11) ------

    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void Runde1_ZahlenJeArt_AndereSehenNichtsDavon(string eigen)
    {
        var alle = VorP477();   // Stand bis A 1.22.1 (FIDP-Pruefungsaufgaben A 1.24.0 siehe DpaPruefung477_...)
        // Runde 1 = die ersten 900 Karten und 1 110 Fragen in inhalte_csharp/lernen/ (je Fachrichtung 300 und 370);
        // FIAE Runden 2 bis 4 (Phase 10 W2) haengen dahinter an und zaehlen hier nicht
        Assert.Equal(300, NeueEintraege(alle.Karteikarten).Take(900).Count(e => e.Zugehoerigkeit == eigen));
        Assert.Equal(370, QuizDatei(alle, 0, 1110).Count(e => e.Zugehoerigkeit == eigen) + (eigen == "ae" ? Ausgeschlossen(alle, 0, 1110) : 0));
        Assert.Equal(330, alle.Ap2Szenarien.Count(e => e.Zugehoerigkeit == eigen));
        Assert.Equal(330, alle.Ap2SzenarienFuer(eigen).Count);
        var eigeneThemen = alle.NeueThemen.Where(p => p.Value == eigen).Select(p => p.Key).ToList();
        Assert.Equal(11, eigeneThemen.Count);
        foreach (var fr in new[] { "si", "ae", "dpa", "dv" }.Where(f => f != eigen))
        {
            var sicht = alle.Fuer(fr);
            Assert.DoesNotContain(sicht.Karteikarten, e => e.Zugehoerigkeit == eigen);
            Assert.DoesNotContain(sicht.Quizfragen, e => e.Zugehoerigkeit == eigen);
            Assert.DoesNotContain(sicht.Ap2Szenarien, e => e.Zugehoerigkeit == eigen);
            Assert.Empty(sicht.ThemenReihenfolge.Intersect(eigeneThemen));
            Assert.DoesNotContain(alle.Ap2SzenarienFuer(fr), e => e.Zugehoerigkeit == eigen);
        }
        var sichtEigen = alle.Fuer(eigen);
        Assert.Equal(alle.Karteikarten.Count(e => e.Zugehoerigkeit == eigen), sichtEigen.Karteikarten.Count(e => e.Zugehoerigkeit == eigen));
        Assert.All(eigeneThemen, t => Assert.Contains(t, sichtEigen.ThemenReihenfolge));
        // je Thema der Pruefungsbereiche mindestens 40 Aufgaben (165 je Bereich)
        foreach (var rolle in new[] { "b1", "b2" })
        {
            var themen = alle.RahmenplanZusatz["pruefungsbereiche"]![eigen]![rolle]!["themen"]!.AsArray().Select(t => t!.GetValue<string>()).ToList();
            Assert.Equal(165, sichtEigen.Ap2Szenarien.Count(s => themen.Contains(s.SzenarioThema!)));
            Assert.All(themen, t => Assert.True(sichtEigen.Ap2Szenarien.Count(s => s.SzenarioThema == t) >= 40, t));
        }
    }

    [Fact]
    public void Runde1Dpa_AeBleibtWieW3()
    {
        // W4 (Weisung P9-10): die Sicht FIAE zaehlte nach W3 1 084 + 300 Karten, 1 615 + 370 Fragen, 330 AP2; seit
        // Phase 10 W2 (Weisung P10-1) kommen genau 1 200 Karten und 1 750 Fragen dazu, die AP2-Szenarien bleiben
        var ae = VorP477().Fuer("ae");
        Assert.Equal(1384 + 1200, ae.Karteikarten.Count);
        Assert.Equal(1985 + 1750, ae.Quizfragen.Count);
        Assert.Equal(330, ae.Ap2Szenarien.Count);
        Assert.Equal(ae.Ap2Szenarien.Count, ae.Ap2Szenarien.Count(s => s.Zugehoerigkeit == "ae"));
    }

    [Fact]
    public void Runde1Dv_AeUndDpaBleibenWieW4()
    {
        // W5 (Weisung P9-11): die Sichten FIDP und FIDV zaehlen genau wie nach W4/W5 (1 084 + 300 Karten,
        // 1 615 + 370 Fragen, 330 eigene AP2); FIAE dazu mit den Runden 2 bis 4 (Phase 10 W2: +1 200 / +1 750),
        // FIDP ebenso (Phase 10 W3), FIDV ebenso (Phase 10 W4)
        var alle = VorP477();
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var sicht = alle.Fuer(fr);
            var dazu = (Karten: 1200, Fragen: 1750);
            Assert.Equal(1384 + dazu.Karten, sicht.Karteikarten.Count);
            Assert.Equal(1985 + dazu.Fragen, sicht.Quizfragen.Count);
            Assert.Equal(330, sicht.Ap2Szenarien.Count);
            Assert.Equal(330, sicht.Ap2Szenarien.Count(s => s.Zugehoerigkeit == fr));
            Assert.Equal(300 + dazu.Karten, sicht.Karteikarten.Count(e => e.Zugehoerigkeit == fr));
        }
    }

    // -- FIAE Runden 2 bis 4 (Phase 10 W2, Weisung P10-1) -------------------------------------------

    [Fact]
    public void AeRunden2bis4_ZahlenJeArt_AndereBleibenGleich()
    {
        var alle = VorL0();   // Stellen vor L0 (A 1.18.0)
        // die neuen Eintraege haengen hinter Runde 1 an (900 Karten, 1 110 Fragen) und gehoeren alle zu FIAE
        // (Phase 10 W3 haengt FIDP dahinter an)
        Assert.Equal(1200, NeueEintraege(alle.Karteikarten).Skip(900).Take(1200).Count());
        Assert.All(NeueEintraege(alle.Karteikarten).Skip(900).Take(1200), e => Assert.Equal("ae", e.Zugehoerigkeit));
        Assert.Equal(1750, QuizDatei(alle, 1110, 1750).Count() + Ausgeschlossen(alle, 1110, 1750));
        Assert.All(QuizDatei(alle, 1110, 1750), e => Assert.Equal("ae", e.Zugehoerigkeit));
        Assert.Equal(50, alle.Testprojekte.Count(e => e.Zugehoerigkeit == "ae"));
        Assert.Equal(18, alle.NeueFachfragen.Take(18).Count());
        Assert.All(alle.NeueFachfragen.Take(18), f => Assert.Equal("ae", f.Zugehoerigkeit));
        // Sicht FIAE: 2 584 Karten, 3 735 Fragen, 50 Testprojekte, 42 + 18 Fachgespraech-Fragen
        var ae = alle.Fuer("ae");
        Assert.Equal(2584, ae.Karteikarten.Count);
        Assert.Equal(3735, ae.Quizfragen.Count);
        Assert.Equal(50, ae.Testprojekte.Count);
        Assert.All(ae.Testprojekte, e => Assert.Equal("ae", e.Zugehoerigkeit));
        Assert.Equal(60, Fachfragen(alle, "ae"));
        // FISI, FIDP und FIDV sehen nichts davon; FISI zaehlt wie vor der Welle (FIDP siehe Phase 10 W3, FIDV Phase 10 W4)
        var si = alle.Fuer("si");
        Assert.Equal((1565, 2174, 50, 60), SiOhneAuffuellen(alle));
        Assert.DoesNotContain(si.Testprojekte, e => e.Zugehoerigkeit == "ae");
        Assert.DoesNotContain(alle.Fuer("dv").Karteikarten, e => e.Zugehoerigkeit == "ae");
        Assert.DoesNotContain(alle.Fuer("dv").Testprojekte, e => e.Zugehoerigkeit == "ae");
        Assert.DoesNotContain(alle.Fuer("dpa").Karteikarten, e => e.Zugehoerigkeit == "ae");
        Assert.DoesNotContain(alle.Fuer("dpa").Testprojekte, e => e.Zugehoerigkeit == "ae");
    }

    // -- FIDP Runden 2 bis 4 (Phase 10 W3, Weisung P10-2) ------------------------------------------

    [Fact]
    public void DpaRunden2bis4_ZahlenJeArt_AndereBleibenGleich()
    {
        var alle = VorL0();   // Stellen vor L0 (A 1.18.0)
        // die neuen Eintraege haengen hinter FIAE Runden 2 bis 4 an (2 100 Karten, 2 860 Fragen) und gehoeren alle zu FIDP
        // (Phase 10 W4 haengt FIDV dahinter an)
        Assert.Equal(1200, NeueEintraege(alle.Karteikarten).Skip(2100).Take(1200).Count());
        Assert.All(NeueEintraege(alle.Karteikarten).Skip(2100).Take(1200), e => Assert.Equal("dpa", e.Zugehoerigkeit));
        Assert.Equal(1750, QuizDatei(alle, 2860, 1750).Count() + Ausgeschlossen(alle, 2860, 1750));
        Assert.All(QuizDatei(alle, 2860, 1750), e => Assert.Equal("dpa", e.Zugehoerigkeit));
        Assert.Equal(50, alle.Testprojekte.Count(e => e.Zugehoerigkeit == "dpa"));
        Assert.Equal(18, alle.NeueFachfragen.Skip(18).Take(18).Count());
        Assert.All(alle.NeueFachfragen.Skip(18).Take(18), f => Assert.Equal("dpa", f.Zugehoerigkeit));
        Assert.Equal(Enumerable.Range(1, 18).Select(i => "dpa" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture)), alle.NeueFachfragen.Skip(18).Take(18).Select(f => f.Frage.Id));
        // Sicht FIDP: 2 584 Karten, 3 735 Fragen, 50 Testprojekte, 42 + 18 Fachgespraech-Fragen
        var dpa = alle.Fuer("dpa");
        Assert.Equal(2584, dpa.Karteikarten.Count);
        Assert.Equal(3735, dpa.Quizfragen.Count);
        Assert.Equal(50, dpa.Testprojekte.Count);
        Assert.All(dpa.Testprojekte, e => Assert.Equal("dpa", e.Zugehoerigkeit));
        Assert.Equal(60, Fachfragen(alle, "dpa"));
        // FISI, FIAE und FIDV sehen nichts davon; FISI und FIAE zaehlen wie vor der Welle (FIDV siehe Phase 10 W4)
        var si = alle.Fuer("si");
        Assert.Equal((1565, 2174, 50, 60), SiOhneAuffuellen(alle));
        Assert.DoesNotContain(si.Testprojekte, e => e.Zugehoerigkeit == "dpa");
        var ae = alle.Fuer("ae");
        Assert.Equal((2584, 3735, 50, 60), (ae.Karteikarten.Count, ae.Quizfragen.Count, ae.Testprojekte.Count, Fachfragen(alle, "ae")));
        Assert.DoesNotContain(ae.Karteikarten, e => e.Zugehoerigkeit == "dpa");
        Assert.DoesNotContain(ae.Testprojekte, e => e.Zugehoerigkeit == "dpa");
        Assert.DoesNotContain(alle.Fuer("dv").Karteikarten, e => e.Zugehoerigkeit == "dpa");
        Assert.DoesNotContain(alle.Fuer("dv").Testprojekte, e => e.Zugehoerigkeit == "dpa");
    }

    // -- FIDV Runden 2 bis 4 (Phase 10 W4, Weisung P10-6) -------------------------------------------

    /// <summary>
    /// Weisung P10-9: Kein Testprojekt nennt mehr Projektumfang, als die Ausbildungsverordnung seiner Fachrichtung erlaubt
    /// (Grenze aus <see cref="Fachrichtung.ProjektStunden"/>: si, dpa, dv 40, ae 80). Geprueft werden alle Texte eines Projekts,
    /// die "Projektumfang" mit einer Stundenzahl nennen; die FISI-Projekte aus inhalte/ gehoeren zu si.
    /// </summary>
    [Fact]
    public void Testprojekte_ProjektumfangHoechstensWieFachrichtung()
    {
        var umfang = new System.Text.RegularExpressions.Regex(@"Projektumfang[^.;]*?(\d+)\s*(?:Stunden|h\b)");
        var projekte = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Inhalte, "projektarbeiten.json")))!.AsArray()
            .Select(e => (Fr: "si", E: e!))
            .Concat(JsonNode.Parse(File.ReadAllBytes(Path.Combine(Lernen, "projektarbeiten.json")))!.AsArray()
                .Select(e => (Fr: (string)e!["fachrichtung"]!, E: e!)))
            .ToList();
        var gefunden = new Dictionary<string, int>();
        foreach (var (fr, e) in projekte)
        {
            var grenze = Fachrichtung.Nach(fr).ProjektStunden;
            Assert.Equal(fr, Fachrichtung.Nach(fr).Id);
            var texte = e.AsObject().SelectMany(p => p.Value is JsonArray a ? a.Select(x => x?.GetValue<string>() ?? "") : p.Value is JsonValue v && v.TryGetValue<string>(out var t) ? [t] : []);
            foreach (var text in texte)
            {
                foreach (System.Text.RegularExpressions.Match m in umfang.Matches(text))
                {
                    var stunden = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    Assert.True(stunden <= grenze, $"{fr}: \"{(string)e["title"]!}\" nennt {stunden} Stunden Projektumfang, erlaubt sind hoechstens {grenze}");
                    gefunden[fr] = gefunden.GetValueOrDefault(fr) + 1;
                }
            }
        }
        // die Pruefung muss die Angaben wirklich finden (sonst waere sie still gruen): alle 50 FIDP- und alle FIDV-Projekte nennen einen Umfang
        Assert.Equal(50, gefunden.GetValueOrDefault("dpa"));
        Assert.True(gefunden.GetValueOrDefault("dv") >= 50, "dv: " + gefunden.GetValueOrDefault("dv"));
    }

    [Fact]
    public void DvRunden2bis4_ZahlenJeArt_AndereBleibenGleich()
    {
        var alle = VorL0();   // Stellen vor L0 (A 1.18.0)
        // die neuen Eintraege haengen hinter FIDP Runden 2 bis 4 an (3 300 Karten, 4 610 Fragen) und gehoeren alle zu FIDV
        Assert.Equal(1200, NeueEintraege(alle.Karteikarten).Skip(3300).Count());
        Assert.All(NeueEintraege(alle.Karteikarten).Skip(3300), e => Assert.Equal("dv", e.Zugehoerigkeit));
        Assert.Equal(1750, QuizDatei(alle, 4610, 1750).Count() + Ausgeschlossen(alle, 4610, 1750));
        Assert.All(QuizDatei(alle, 4610, 1750), e => Assert.Equal("dv", e.Zugehoerigkeit));
        Assert.Equal(50, alle.Testprojekte.Count(e => e.Zugehoerigkeit == "dv"));
        Assert.Equal(54, alle.NeueFachfragen.Count);
        Assert.All(alle.NeueFachfragen.Skip(36), f => Assert.Equal("dv", f.Zugehoerigkeit));
        Assert.Equal(Enumerable.Range(1, 18).Select(i => "dv" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture)), alle.NeueFachfragen.Skip(36).Select(f => f.Frage.Id));
        // Sicht FIDV: 2 584 Karten, 3 735 Fragen, 50 Testprojekte, 42 + 18 Fachgespraech-Fragen
        var dv = alle.Fuer("dv");
        Assert.Equal(2584, dv.Karteikarten.Count);
        Assert.Equal(3735, dv.Quizfragen.Count);
        Assert.Equal(50, dv.Testprojekte.Count);
        Assert.All(dv.Testprojekte, e => Assert.Equal("dv", e.Zugehoerigkeit));
        Assert.Equal(60, Fachfragen(alle, "dv"));
        // FISI, FIAE und FIDP sehen nichts davon und zaehlen wie vor der Welle
        var si = alle.Fuer("si");
        Assert.Equal((1565, 2174, 50, 60), SiOhneAuffuellen(alle));
        Assert.DoesNotContain(si.Testprojekte, e => e.Zugehoerigkeit == "dv");
        foreach (var fr in new[] { "ae", "dpa" })
        {
            var sicht = alle.Fuer(fr);
            Assert.Equal((2584, 3735, 50, 60), (sicht.Karteikarten.Count, sicht.Quizfragen.Count, sicht.Testprojekte.Count, Fachfragen(alle, fr)));
            Assert.DoesNotContain(sicht.Karteikarten, e => e.Zugehoerigkeit == "dv");
            Assert.DoesNotContain(sicht.Quizfragen, e => e.Zugehoerigkeit == "dv");
            Assert.DoesNotContain(sicht.Testprojekte, e => e.Zugehoerigkeit == "dv");
        }
    }

    /// <summary>
    /// L2 (Weisung P12-424): nach dem Loeschen sieht jede Fachrichtung genau so viele Inhalte je Art wie vorher (die geloeschten
    /// Eintraege waren ausgeblendet), und jeder sichtbare Eintrag ist derselbe (gleiche Reihenfolge, gleiche Frage).
    /// </summary>
    [Fact]
    public void L2_SichtbareZahlen_VorUndNachL0Gleich()
    {
        var vorher = VorL0();
        var heute = VorP477();   // nach L0, ohne die seit A 1.24.0 angehaengten Eintraege
        Assert.Equal(128, vorher.Ausschluss.Count);
        Assert.Empty(heute.Ausschluss);
        foreach (var fr in Fachrichtungen.Werte)
        {
            Assert.Equal(Groesse(vorher, fr), Groesse(heute, fr));
            var (v, h) = (vorher.Fuer(fr), heute.Fuer(fr));
            Assert.Equal(v.Karteikarten.Select(e => e.Frage), h.Karteikarten.Select(e => e.Frage));
            Assert.Equal(v.Quizfragen.Select(e => e.Frage), h.Quizfragen.Select(e => e.Frage));
            Assert.Equal(v.Testprojekte.Select(e => (e.Nummer, e.Frage)), h.Testprojekte.Select(e => (e.Nummer, e.Frage)));
        }
        Assert.Equal((2584, 3735), (heute.Fuer("si").Karteikarten.Count, heute.Fuer("si").Quizfragen.Count));
    }

    // -- FIDP Pruefungsaufgaben (A 1.24.0, Weisung P12-477) ------------------------------------------

    /// <summary>
    /// Weisung P12-477: FIDP bekommt 60 Karteikarten, 80 Quizfragen und 20 AP2-Uebungsszenarien (je Pruefungsbereich 10), alle
    /// hinten angehaengt und alle zu FIDP. Die Sicht FIDP waechst genau um diese Zahlen; FISI, FIAE und FIDV bleiben gleich
    /// und sehen nichts davon; alles davor bleibt in derselben Reihenfolge.
    /// </summary>
    [Fact]
    public void DpaPruefung477_ZahlenJeArt_AndereBleibenGleich()
    {
        var vorher = VorP477();
        var heute = VorFidv();   // Stand A 1.24.0 (FIDV-Pruefungsaufgaben A 1.25.0 siehe DvPruefung477_...)
        var neu = (Karten: heute.Karteikarten.Skip(vorher.Karteikarten.Count).ToList(),
            Fragen: heute.Quizfragen.Skip(vorher.Quizfragen.Count).ToList(),
            Ap2: heute.Ap2Szenarien.Skip(vorher.Ap2Szenarien.Count).ToList());
        Assert.Equal((60, 80, 20), (neu.Karten.Count, neu.Fragen.Count, neu.Ap2.Count));
        Assert.All(neu.Karten.Concat(neu.Fragen).Concat(neu.Ap2), e => Assert.Equal("dpa", e.Zugehoerigkeit));
        Assert.Equal(vorher.Karteikarten.Select(e => e.Frage), heute.Karteikarten.Take(vorher.Karteikarten.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Quizfragen.Select(e => e.Frage), heute.Quizfragen.Take(vorher.Quizfragen.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Ap2Szenarien.Select(e => e.Frage), heute.Ap2Szenarien.Take(vorher.Ap2Szenarien.Count).Select(e => e.Frage));
        var (k, f, a2, a1, p, g) = Groesse(vorher, "dpa");
        Assert.Equal((k + 60, f + 80, a2 + 20, a1, p, g), Groesse(heute, "dpa"));
        Assert.Equal((2644, 3815, 350), (heute.Fuer("dpa").Karteikarten.Count, heute.Fuer("dpa").Quizfragen.Count, heute.Fuer("dpa").Ap2Szenarien.Count));
        foreach (var fr in new[] { "si", "ae", "dv" })
        {
            Assert.Equal(Groesse(vorher, fr), Groesse(heute, fr));
            var sicht = heute.Fuer(fr);
            Assert.Equal((2584, 3735), (sicht.Karteikarten.Count, sicht.Quizfragen.Count));
            Assert.DoesNotContain(sicht.Karteikarten, e => neu.Karten.Contains(e));
            Assert.DoesNotContain(sicht.Quizfragen, e => neu.Fragen.Contains(e));
            Assert.DoesNotContain(sicht.Ap2Szenarien, e => neu.Ap2.Contains(e));
        }
        // nur bisherige FIDP-Themen; je Pruefungsbereich 10 neue AP2-Szenarien
        var dpa = heute.Fuer("dpa");
        Assert.All(neu.Karten.Concat(neu.Fragen), e => Assert.Contains(dpa.Themen[e.Fachbereich!], t => t.Id == e.Thema));
        foreach (var rolle in new[] { "b1", "b2" })
        {
            var themen = heute.RahmenplanZusatz["pruefungsbereiche"]!["dpa"]![rolle]!["themen"]!.AsArray().Select(t => t!.GetValue<string>()).ToList();
            Assert.Equal(10, neu.Ap2.Count(s => themen.Contains(s.SzenarioThema!)));
        }
    }

    /// <summary>
    /// Weisung P12-477 (A 1.25.0): FIDV bekommt ebenso 60 Karteikarten, 80 Quizfragen und 20 AP2-Uebungsszenarien (je
    /// Pruefungsbereich 10), hinter den FIDP-Pruefungsaufgaben angehaengt und alle zu FIDV. Die Sicht FIDV waechst genau um
    /// diese Zahlen; FISI, FIAE und FIDP bleiben gleich und sehen nichts davon; alles davor bleibt in derselben Reihenfolge.
    /// </summary>
    [Fact]
    public void DvPruefung477_ZahlenJeArt_AndereBleibenGleich()
    {
        var vorher = VorFidv();
        var heute = VorFiae();   // Stand A 1.25.0 (FIAE-Pruefungsaufgaben A 1.26.0 siehe AePruefung477_...)
        var neu = (Karten: heute.Karteikarten.Skip(vorher.Karteikarten.Count).ToList(),
            Fragen: heute.Quizfragen.Skip(vorher.Quizfragen.Count).ToList(),
            Ap2: heute.Ap2Szenarien.Skip(vorher.Ap2Szenarien.Count).ToList());
        Assert.Equal((60, 80, 20), (neu.Karten.Count, neu.Fragen.Count, neu.Ap2.Count));
        Assert.All(neu.Karten.Concat(neu.Fragen).Concat(neu.Ap2), e => Assert.Equal("dv", e.Zugehoerigkeit));
        Assert.Equal(vorher.Karteikarten.Select(e => e.Frage), heute.Karteikarten.Take(vorher.Karteikarten.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Quizfragen.Select(e => e.Frage), heute.Quizfragen.Take(vorher.Quizfragen.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Ap2Szenarien.Select(e => e.Frage), heute.Ap2Szenarien.Take(vorher.Ap2Szenarien.Count).Select(e => e.Frage));
        var (k, f, a2, a1, p, g) = Groesse(vorher, "dv");
        Assert.Equal((k + 60, f + 80, a2 + 20, a1, p, g), Groesse(heute, "dv"));
        Assert.Equal((2644, 3815, 350), (heute.Fuer("dv").Karteikarten.Count, heute.Fuer("dv").Quizfragen.Count, heute.Fuer("dv").Ap2Szenarien.Count));
        foreach (var fr in new[] { "si", "ae" })
        {
            Assert.Equal(Groesse(vorher, fr), Groesse(heute, fr));
            var sicht = heute.Fuer(fr);
            Assert.Equal((2584, 3735), (sicht.Karteikarten.Count, sicht.Quizfragen.Count));
            Assert.DoesNotContain(sicht.Karteikarten, e => neu.Karten.Contains(e));
            Assert.DoesNotContain(sicht.Quizfragen, e => neu.Fragen.Contains(e));
            Assert.DoesNotContain(sicht.Ap2Szenarien, e => neu.Ap2.Contains(e));
        }
        // FIDP bleibt auf dem Stand A 1.24.0
        Assert.Equal(Groesse(vorher, "dpa"), Groesse(heute, "dpa"));
        Assert.Equal((2644, 3815, 350), (heute.Fuer("dpa").Karteikarten.Count, heute.Fuer("dpa").Quizfragen.Count, heute.Fuer("dpa").Ap2Szenarien.Count));
        Assert.DoesNotContain(heute.Fuer("dpa").Karteikarten, e => neu.Karten.Contains(e));
        Assert.DoesNotContain(heute.Fuer("dpa").Quizfragen, e => neu.Fragen.Contains(e));
        Assert.DoesNotContain(heute.Fuer("dpa").Ap2Szenarien, e => neu.Ap2.Contains(e));
        // nur bisherige FIDV-Themen; je Pruefungsbereich 10 neue AP2-Szenarien
        var dv = heute.Fuer("dv");
        Assert.All(neu.Karten.Concat(neu.Fragen), e => Assert.Contains(dv.Themen[e.Fachbereich!], t => t.Id == e.Thema));
        foreach (var rolle in new[] { "b1", "b2" })
        {
            var themen = heute.RahmenplanZusatz["pruefungsbereiche"]!["dv"]![rolle]!["themen"]!.AsArray().Select(t => t!.GetValue<string>()).ToList();
            Assert.Equal(10, neu.Ap2.Count(s => themen.Contains(s.SzenarioThema!)));
        }
    }

    /// <summary>
    /// Weisung P12-479 (A 1.26.0): FIAE bekommt ebenso 60 Karteikarten, 80 Quizfragen und 20 AP2-Uebungsszenarien (je
    /// Pruefungsbereich 10), hinter den FIDV-Pruefungsaufgaben angehaengt und alle zu FIAE. Die Sicht FIAE waechst genau um
    /// diese Zahlen; FISI, FIDP und FIDV bleiben gleich und sehen nichts davon; alles davor bleibt in derselben Reihenfolge.
    /// </summary>
    [Fact]
    public void AePruefung477_ZahlenJeArt_AndereBleibenGleich()
    {
        var vorher = VorFiae();
        var heute = EchtVorU525();
        var neu = (Karten: heute.Karteikarten.Skip(vorher.Karteikarten.Count).ToList(),
            Fragen: heute.Quizfragen.Skip(vorher.Quizfragen.Count).ToList(),
            Ap2: heute.Ap2Szenarien.Skip(vorher.Ap2Szenarien.Count).ToList());
        Assert.Equal((60, 80, 20), (neu.Karten.Count, neu.Fragen.Count, neu.Ap2.Count));
        Assert.All(neu.Karten.Concat(neu.Fragen).Concat(neu.Ap2), e => Assert.Equal("ae", e.Zugehoerigkeit));
        Assert.Equal(vorher.Karteikarten.Select(e => e.Frage), heute.Karteikarten.Take(vorher.Karteikarten.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Quizfragen.Select(e => e.Frage), heute.Quizfragen.Take(vorher.Quizfragen.Count).Select(e => e.Frage));
        Assert.Equal(vorher.Ap2Szenarien.Select(e => e.Frage), heute.Ap2Szenarien.Take(vorher.Ap2Szenarien.Count).Select(e => e.Frage));
        var (k, f, a2, a1, p, g) = Groesse(vorher, "ae");
        Assert.Equal((k + 60, f + 80, a2 + 20, a1, p, g), Groesse(heute, "ae"));
        Assert.Equal((2644, 3815, vorher.Fuer("ae").Ap2Szenarien.Count + 20), (heute.Fuer("ae").Karteikarten.Count, heute.Fuer("ae").Quizfragen.Count, heute.Fuer("ae").Ap2Szenarien.Count));
        Assert.Equal((2584, 3735), (heute.Fuer("si").Karteikarten.Count, heute.Fuer("si").Quizfragen.Count));
        foreach (var fr in new[] { "si", "dpa", "dv" })
        {
            Assert.Equal(Groesse(vorher, fr), Groesse(heute, fr));
            var sicht = heute.Fuer(fr);
            if (fr != "si")
            {
                Assert.Equal((2644, 3815, 350), (sicht.Karteikarten.Count, sicht.Quizfragen.Count, sicht.Ap2Szenarien.Count));
            }
            Assert.DoesNotContain(sicht.Karteikarten, e => neu.Karten.Contains(e));
            Assert.DoesNotContain(sicht.Quizfragen, e => neu.Fragen.Contains(e));
            Assert.DoesNotContain(sicht.Ap2Szenarien, e => neu.Ap2.Contains(e));
        }
        // nur bisherige FIAE-Themen; je Pruefungsbereich 10 neue AP2-Szenarien
        var ae = heute.Fuer("ae");
        Assert.All(neu.Karten.Concat(neu.Fragen), e => Assert.Contains(ae.Themen[e.Fachbereich!], t => t.Id == e.Thema));
        foreach (var rolle in new[] { "b1", "b2" })
        {
            var themen = heute.RahmenplanZusatz["pruefungsbereiche"]!["ae"]![rolle]!["themen"]!.AsArray().Select(t => t!.GetValue<string>()).ToList();
            Assert.Equal(10, neu.Ap2.Count(s => themen.Contains(s.SzenarioThema!)));
        }
    }

    // -- FISI auffuellen (Weisung P12-97, Nico 08.11.2026 20:54 MEZ, Sammelliste 243) -------------

    /// <summary>
    /// Weisung P12-97: Systemintegration bekommt so viele Karteikarten und Pruefungsfragen wie FIAE, FIDP und FIDV. Die neuen
    /// FISI-Eintraege haengen hinter FIDV an (4 500 Karten, 6 361 Fragen in der Datei) und gehoeren alle zu si; in der Sicht FISI
    /// ist danach jede Art genau so gross wie bei FIAE, FIDP und FIDV. FIAE, FIDP und FIDV sehen nichts davon und bleiben gleich.
    /// </summary>
    [Fact]
    public void SiAuffuellen_ZahlenJeArt_AndereBleibenGleich()
    {
        var alle = VorL0();   // Stellen vor L0 (A 1.18.0)
        Assert.Equal(1019, NeueSi(alle.Karteikarten, alle.Bisher.Karteikarten.Count).Count());
        Assert.Equal(1019, alle.Karteikarten.Skip(alle.Bisher.Karteikarten.Count + 4500).Count());
        Assert.All(alle.Karteikarten.Skip(alle.Bisher.Karteikarten.Count + 4500), e => Assert.Equal("si", e.Zugehoerigkeit));
        Assert.Equal(1561, QuizDatei(alle, 6361, 1561).Count() + Ausgeschlossen(alle, 6361, 1561));
        Assert.Equal(1561, NeueSi(alle.Quizfragen, alle.Bisher.Quizfragen.Count).Count());
        Assert.All(QuizDatei(alle, 6361, 1561), e => Assert.Equal("si", e.Zugehoerigkeit));
        // Sicht FISI: 2 584 Karten, 3 735 Fragen, 50 Testprojekte, 60 Fachgespraech-Fragen, wie jede andere Fachrichtung
        var si = alle.Fuer("si");
        Assert.Equal((2584, 3735, 50, 60), (si.Karteikarten.Count, si.Quizfragen.Count, si.Testprojekte.Count, Fachfragen(alle, "si")));
        Assert.True(JedeArtGleichGross(alle), Groessen(alle));
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var sicht = alle.Fuer(fr);
            Assert.Equal((2584, 3735, 50, 60), (sicht.Karteikarten.Count, sicht.Quizfragen.Count, sicht.Testprojekte.Count, Fachfragen(alle, fr)));
            Assert.DoesNotContain(sicht.Karteikarten, e => e.Zugehoerigkeit == "si");
            Assert.DoesNotContain(sicht.Quizfragen, e => e.Zugehoerigkeit == "si");
        }
        // die neuen FISI-Eintraege nutzen nur bisherige Themen der Sicht FISI (keine neuen Themen noetig)
        Assert.All(NeueSi(alle.Karteikarten, alle.Bisher.Karteikarten.Count).Concat(NeueSi(alle.Quizfragen, alle.Bisher.Quizfragen.Count)),
            e => Assert.Contains(si.Themen[e.Fachbereich!], t => t.Id == e.Thema));
    }

    /// <summary>Gegenprobe zu <see cref="SiAuffuellen_ZahlenJeArt_AndereBleibenGleich"/>: fehlt der Sicht FISI ein Eintrag, ist sie nicht mehr gleich gross.</summary>
    [Theory]
    [InlineData("karteikarten")]
    [InlineData("quizfragen")]
    public void SiAuffuellen_EinEintragWeniger_NichtGleichGross(string datei)
    {
        var lernen = L0Vorher.OrdnerVorP477();   // A 1.24.0: letzter FISI-Eintrag = Ende des Stands A 1.22.1
        byte[]? OhneLetzten(string name)
        {
            var inhalt = lernen(name);
            if (name != datei || inhalt is null)
            {
                return inhalt;
            }
            var liste = JsonNode.Parse(inhalt)!.AsArray();
            Assert.Equal("si", (string?)liste[^1]!["fachrichtung"]);
            liste.RemoveAt(liste.Count - 1);
            return Encoding.UTF8.GetBytes(liste.ToJsonString());
        }
        var weniger = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), OhneLetzten);
        Assert.False(JedeArtGleichGross(weniger), Groessen(weniger));
        Assert.True(JedeArtGleichGross(VorP477()));
    }

    // -- Sammelliste 248: Verneinung in Grossschrift in Antworten (Weisung P12-106, Nico 09.11.2026 05:22 MEZ) ----

    /// <summary>
    /// Sammelliste 248: Wort einer Verneinung in Grossschrift in einer Antwort-Option ("NICHT", "KEIN", "NUR" ...). Die
    /// Grossschrift hebt die Option hervor und verraet beim Lernen die Loesung. In der Frage bleibt Grossschrift erlaubt.
    /// Gleiche Regel wie pruefe_modul.py (Werkzeug der Inhalte-Wellen).
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex Verneinung =
        new(@"\b(NICHT|KEINEN|KEINEM|KEINER|KEINES|KEINE|KEIN|NIE|NIEMALS|NUR|OHNE)\b");

    /// <summary>
    /// Feste Ausnahmen: Boolesche Logik, dort ist die Grossschrift der Fachbegriff (Gatter, De Morgan, Pseudocode mit
    /// UND/ODER). Je Eintrag Quelle ("inhalte/..." = bisherige Inhalte, "lernen/..." = inhalte_csharp/lernen), Stelle in
    /// der Datei (ab 0) und genau der Text der Option. Nur mit Weisung erweitern.
    /// </summary>
    private static readonly (string Quelle, int Stelle, string Option)[] VerneinungLogik =
    [
        ("inhalte/quizfragen", 1415, "wenn NICHT stammkunde UND bestellwert > 500"),
        // A 1.18.0 (L0): Stellen nach dem Loeschen (vorher 3205, 4893, 4910; L0Vorher.StelleHeute)
        ("lernen/quizfragen", 3204, "NICHT-Gatter"),
        ("lernen/quizfragen", 4892, "NICHT"),
        ("lernen/quizfragen", 4909, "NICHT"),
        ("lernen/karteikarten", 3508, "NICHT (A UND B) = NICHT A ODER NICHT B"),
        ("lernen/karteikarten", 3508, "NICHT (A UND B) = NICHT A UND B ODER A UND NICHT B"),
        ("lernen/karteikarten", 3508, "NICHT (A UND B) = A ODER B"),
        ("lernen/karteikarten", 3508, "NICHT (A UND B) = NICHT A ODER B"),
    ];

    /// <summary>Quelle und Stelle eines Eintrags (siehe <see cref="VerneinungLogik"/>).</summary>
    private static (string Quelle, int Stelle) QuelleUndStelle(string art, int nummer, int basis) =>
        nummer <= basis ? ("inhalte/" + art, nummer - 1) : ("lernen/" + art, nummer - 1 - basis);

    /// <summary>
    /// Optionen mit Verneinung in Grossschrift: (Quelle, Stelle, Option), ohne die festen Ausnahmen. vorL0: die Inhalte sind
    /// der Stand vor dem Loeschen (<see cref="L0Vorher"/>), die Ausnahmen werden mit der Stelle von heute verglichen.
    /// </summary>
    private static List<(string Quelle, int Stelle, string Option)> GrossschriftVerneinungen(Lerninhalte sicht, Lerninhalte alle, bool vorL0 = false)
    {
        var funde = new List<(string, int, string)>();
        foreach (var (art, liste, basis) in new[] { ("karteikarten", sicht.Karteikarten, alle.Bisher.Karteikarten.Count),
                     ("quizfragen", sicht.Quizfragen, alle.Bisher.Quizfragen.Count) })
        {
            var weg = vorL0 ? L0Vorher.GeloeschteStellen(art) : [];
            foreach (var e in liste)
            {
                var (quelle, stelle) = QuelleUndStelle(art, e.Nummer, basis);
                var heute = vorL0 && quelle.StartsWith("lernen/", StringComparison.Ordinal) ? L0Vorher.StelleHeute(weg, stelle) ?? -1 : stelle;
                foreach (var o in e.Optionen.Where(o => Verneinung.IsMatch(o)))
                {
                    if (!VerneinungLogik.Contains((quelle, heute, o)))
                    {
                        funde.Add((quelle, stelle, o));
                    }
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Sammelliste 248: keine Antwort-Option einer Fachrichtung (bisherige Inhalte und inhalte_csharp/lernen, ohne die
    /// ausgeschlossenen alten Fassungen) traegt eine Verneinung in Grossschrift; ausgenommen nur die 8 festen
    /// Logik-Optionen (FIDP, FIDV und eine Pseudocode-Option der bisherigen Inhalte), und die stehen wirklich so da.
    /// </summary>
    [Fact]
    public void Optionen_OhneGrossschriftVerneinung()
    {
        var alle = Echt();
        var funde = GrossschriftVerneinungen(alle, alle);
        Assert.True(funde.Count == 0, string.Join("\n", funde.Take(20)));
        foreach (var fr in Fachrichtungen.Werte)
        {
            var sicht = alle.Fuer(fr);
            Assert.Empty(GrossschriftVerneinungen(sicht, alle));
        }
        // jede Ausnahme steht genau so an ihrer Stelle und ist Logik (Gatter, De Morgan, Pseudocode mit UND/ODER)
        foreach (var (quelle, stelle, option) in VerneinungLogik)
        {
            var (art, basis) = quelle.EndsWith("karteikarten", StringComparison.Ordinal)
                ? (alle.Karteikarten, alle.Bisher.Karteikarten.Count) : (alle.Quizfragen, alle.Bisher.Quizfragen.Count);
            var name = quelle.EndsWith("karteikarten", StringComparison.Ordinal) ? "karteikarten" : "quizfragen";
            var e = Assert.Single(art, x => QuelleUndStelle(name, x.Nummer, basis) == (quelle, stelle));
            Assert.Contains(option, e.Optionen);
            Assert.True(option == "NICHT" || option.EndsWith("-Gatter", StringComparison.Ordinal) || option.Contains(" UND ", StringComparison.Ordinal)
                || option.Contains(" ODER ", StringComparison.Ordinal), option);
            Assert.True(quelle.StartsWith("inhalte/", StringComparison.Ordinal) || e.Zugehoerigkeit is "dpa" or "dv", option);
        }
    }

    /// <summary>
    /// Gegenprobe zu <see cref="Optionen_OhneGrossschriftVerneinung"/>: ohne die Ausschluesse aus Sammelliste 248 zieht das
    /// Programm die alten Fassungen und die Regel findet genau die 157 Optionen; eine neue Option "... NICHT ..." ist rot,
    /// ohne die feste Liste sind auch die 8 Logik-Optionen rot.
    /// </summary>
    [Fact]
    public void Optionen_OhneGrossschriftVerneinung_Gegenprobe()
    {
        // A 1.18.0 (L0): die alten Fassungen sind geloescht; gerechnet wird auf dem Stand vor L0 (L0Vorher)
        var ohne248 = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), OhneAusschluss248());
        var funde = GrossschriftVerneinungen(ohne248, ohne248, vorL0: true);
        Assert.Equal(157, funde.Count);
        Assert.All(funde, f => Assert.StartsWith("lernen/", f.Quelle));
        // ohne die feste Liste waeren auch die 8 Logik-Optionen ein Fund
        var alle = Echt();
        Assert.Equal(VerneinungLogik.Length, alle.Karteikarten.Concat(alle.Quizfragen).SelectMany(e => e.Optionen).Count(o => Verneinung.IsMatch(o)));
        Assert.Matches(Verneinung, "Der Router ist NICHT erreichbar");
        Assert.Matches(Verneinung, "KEINE Route zurueck");
        Assert.DoesNotMatch(Verneinung, "Der Router ist nicht erreichbar");
        Assert.DoesNotMatch(Verneinung, "Nichtig, Keinesfalls, Nurse");
    }

    /// <summary>
    /// inhalte_csharp/lernen ohne die Ausschluesse aus Sammelliste 248 (alte Fassungen wieder gezogen); seit A 1.18.0 der
    /// Stand vor dem Loeschen (<see cref="L0Vorher"/>), weil die alten Fassungen geloescht sind.
    /// </summary>
    private static Func<string, byte[]?> OhneAusschluss248()
    {
        var lernen = L0Vorher.Ordner();
        return name =>
        {
            var inhalt = lernen(name);
            if (name != Lerninhalte.AusschlussDatei || inhalt is null)
            {
                return inhalt;
            }
            var wurzel = JsonNode.Parse(inhalt)!.AsObject();
            var eintraege = wurzel["eintraege"]!.AsArray();
            foreach (var e in eintraege.Where(e => ((string)e!["grund"]!).StartsWith("Sammelliste 248", StringComparison.Ordinal)).ToList())
            {
                eintraege.Remove(e);
            }
            return Encoding.UTF8.GetBytes(wurzel.ToJsonString());
        };
    }

    /// <summary>
    /// Weisung P12-106: Optionen, die die Gegenpruefung umformuliert hat, weil sie auch klein geschrieben die Loesung
    /// verrieten (Datei, Stelle der neuen Fassung ab 0, Nummer der Option ab 0). Alle anderen gleichen der alten Fassung
    /// bis auf die Gross-/Kleinschreibung.
    /// </summary>
    private static readonly (string Datei, int Stelle, int Option)[] Umformuliert248 = [("quizfragen", 7963, 3), ("quizfragen", 7976, 2)];   // Stellen vor L0

    /// <summary>
    /// Weisung P12-106 (Sammelliste 248): 127 FISI-Eintraege (47 Karten, 80 Fragen) haben eine neue Fassung am Ende der
    /// Datei, die alte steht in ausschluss.json. Die neue Fassung gleicht der alten bis auf die Gross-/Kleinschreibung
    /// der Optionen (und damit von "a") und die zwei Optionen in <see cref="Umformuliert248"/>; die Zahlen je
    /// Fachrichtung bleiben gleich (+127 angehaengt, -127 ausgeschlossen).
    /// </summary>
    [Fact]
    public void Grossschrift248_NeueFassungAngehaengt_AlteAusgeschlossen_ZahlenGleich()
    {
        // A 1.18.0 (L0): die alten Fassungen sind geloescht (geloescht.json); geprueft wird der Stand vor L0 (L0Vorher),
        // dazu, dass genau diese 127 alten Fassungen geloescht sind und die Zahlen heute gleich bleiben
        var alle = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), L0Vorher.Ordner());
        // Eintrag 0 ist Sammelliste 181 (quizfragen 231), danach folgen die 127 aus Sammelliste 248
        Assert.Equal(("quizfragen", 231), (alle.Ausschluss[0].Datei, alle.Ausschluss[0].Stelle));
        var aus = alle.Ausschluss.Skip(1).ToList();
        Assert.Equal(127, aus.Count);
        foreach (var (datei, anzahl, bisher, offen) in new[]
                 {
                     ("karteikarten", 47, alle.Bisher.Karteikarten.Count, alle.Karteikarten),
                     ("quizfragen", 80, alle.Bisher.Quizfragen.Count, alle.Quizfragen),
                 })
        {
            var roh = JsonNode.Parse(L0Vorher.Datei(datei))!.AsArray();
            var alte = aus.Where(a => a.Datei == datei).Select(a => a.Stelle).Order().ToList();
            Assert.Equal(anzahl, alte.Count);
            Assert.Equal(alte, GeloeschtListe().Where(g => g.Datei == datei && g.Grund.Contains("Sammelliste 248", StringComparison.Ordinal))
                .Select(g => g.Stelle).Order());
            for (var i = 0; i < anzahl; i++)
            {
                var alt = roh[alte[i]]!.AsObject();
                var neu = roh[roh.Count - anzahl + i]!.AsObject();
                Assert.Equal("si", (string?)alt["fachrichtung"]);
                Assert.Equal(alt.Select(p => p.Key), neu.Select(p => p.Key));
                foreach (var (feld, wert) in alt.Where(p => p.Key is not ("options" or "a")))
                {
                    Assert.True(JsonNode.DeepEquals(wert, neu[feld]), datei + " " + alte[i] + " " + feld);
                }
                var ao = alt["options"]!.AsArray().Select(o => (string)o!).ToList();
                var no = neu["options"]!.AsArray().Select(o => (string)o!).ToList();
                Assert.Equal(ao.Count, no.Count);
                var stelleNeu = roh.Count - anzahl + i;
                Assert.True(ao.Zip(no).Select((p, k) => (p, k)).All(x => Umformuliert248.Contains((datei, stelleNeu, x.k))
                    ? !string.Equals(x.p.First, x.p.Second, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(x.p.First, x.p.Second, StringComparison.OrdinalIgnoreCase)), datei + " " + alte[i]);
                Assert.Contains(ao, o => Verneinung.IsMatch(o));
                Assert.DoesNotContain(no, o => Verneinung.IsMatch(o));
                Assert.Equal(ao.Count(o => Verneinung.IsMatch(o)), ao.Zip(no).Count(p => p.First != p.Second && Verneinung.IsMatch(p.First)));
                Assert.Equal(ao.IndexOf((string)alt["a"]!), no.IndexOf((string)neu["a"]!));
                // gezogen wird nur die neue Fassung
                Assert.DoesNotContain(offen, e => e.Nummer - 1 - bisher == alte[i]);
                Assert.Contains(offen, e => e.Nummer - 1 - bisher == roh.Count - anzahl + i);
            }
        }
        Assert.True(JedeArtGleichGross(alle), Groessen(alle));
        Assert.Equal((2584, 3735), (alle.Fuer("si").Karteikarten.Count, alle.Fuer("si").Quizfragen.Count));
        // heute: dieselben Zahlen ohne Ausschluss (geloescht statt ausgeblendet)
        var heute = VorP477();
        Assert.Empty(heute.Ausschluss);
        Assert.True(JedeArtGleichGross(heute), Groessen(heute));
        Assert.Equal((2584, 3735), (heute.Fuer("si").Karteikarten.Count, heute.Fuer("si").Quizfragen.Count));
    }

    /// <summary>
    /// Gegenprobe zu <see cref="Grossschrift248_NeueFassungAngehaengt_AlteAusgeschlossen_ZahlenGleich"/>: ohne die
    /// Ausschluesse zaehlt FISI 127 Eintraege mehr (alte und neue Fassung) und ist nicht mehr gleich gross wie FIAE, FIDP und FIDV.
    /// </summary>
    [Fact]
    public void Grossschrift248_OhneAusschluss_SiZuGross()
    {
        var ohne = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), OhneAusschluss248());
        Assert.Equal((2584 + 47, 3735 + 80), (ohne.Fuer("si").Karteikarten.Count, ohne.Fuer("si").Quizfragen.Count));
        Assert.False(JedeArtGleichGross(ohne), Groessen(ohne));
        Assert.Equal((2584, 3735), (ohne.Fuer("ae").Karteikarten.Count, ohne.Fuer("ae").Quizfragen.Count));
    }

    /// <summary>Weisung P12-97: hat die Sicht FISI bei jeder Art genau so viele Inhalte wie FIAE, FIDP und FIDV?</summary>
    private static bool JedeArtGleichGross(Lerninhalte alle) =>
        Fachrichtungen.Werte.Select(fr => Groesse(alle, fr)).Distinct().Count() == 1;

    private static (int Karten, int Fragen, int Ap2, int Ap1, int Projekte, int Fachfragen) Groesse(Lerninhalte alle, string fr)
    {
        var s = alle.Fuer(fr);
        return (s.Karteikarten.Count, s.Quizfragen.Count, s.Ap2Szenarien.Count, s.Ap1Szenarien.Count, s.Testprojekte.Count, Fachfragen(alle, fr));
    }

    private static string Groessen(Lerninhalte alle) =>
        string.Join("; ", Fachrichtungen.Werte.Select(fr => fr + " " + Groesse(alle, fr)));

    /// <summary>Weisung P12-97: die neuen FISI-Eintraege aus inhalte_csharp/lernen (hinter den bisherigen Inhalten).</summary>
    private static IEnumerable<Lerninhalt> NeueSi(IEnumerable<Lerninhalt> liste, int bisher) =>
        liste.Where(e => e.Zugehoerigkeit == "si" && e.Nummer > bisher);

    /// <summary>
    /// Sicht FISI ohne die Eintraege aus Weisung P12-97 (Karten, Fragen, Testprojekte, Fachgespraech): so zaehlten die
    /// Wellen davor, die FISI unveraendert lassen mussten.
    /// </summary>
    private static (int, int, int, int) SiOhneAuffuellen(Lerninhalte alle)
    {
        var si = alle.Fuer("si");
        return (si.Karteikarten.Count - NeueSi(si.Karteikarten, alle.Bisher.Karteikarten.Count).Count(),
            si.Quizfragen.Count - NeueSi(si.Quizfragen, alle.Bisher.Quizfragen.Count).Count(),
            si.Testprojekte.Count, Fachfragen(alle, "si"));
    }

    /// <summary>
    /// Phase 11 FW5b (Sammelliste 181): Quizfragen aus inhalte_csharp/lernen/quizfragen.json an den Stellen von
    /// <paramref name="von"/> bis vor von + anzahl (ab 0, ueber die Nummer). Ein ausgeschlossener Eintrag fehlt (siehe
    /// <see cref="Ausgeschlossen"/>), die Stellen der anderen bleiben; spaeter angehaengte liegen ausserhalb.
    /// </summary>
    private static IEnumerable<Lerninhalt> QuizDatei(Lerninhalte alle, int von, int anzahl)
    {
        // Weisung P12-97: seit FISI aus inhalte_csharp/lernen angehaengt wird, zaehlt die Basis nur die bisherigen Fragen
        var basis = alle.Bisher.Quizfragen.Count;
        return alle.Quizfragen.Where(e => e.Nummer - 1 - basis >= von && e.Nummer - 1 - basis - von < anzahl);
    }

    /// <summary>Phase 11 FW5b: ausgeschlossene Quizfragen an diesen Stellen der Datei (inhalte_csharp/lernen/ausschluss.json).</summary>
    private static int Ausgeschlossen(Lerninhalte alle, int von, int anzahl) =>
        alle.Ausschluss.Count(a => a.Datei == "quizfragen" && a.Stelle >= von && a.Stelle - von < anzahl);

    /// <summary>Nur die Eintraege aus inhalte_csharp/lernen/ (die bisherigen sind si oder gemeinsam), in Dateireihenfolge.</summary>
    private static IEnumerable<Lerninhalt> NeueEintraege(IEnumerable<Lerninhalt> liste) =>
        liste.Where(e => e.Zugehoerigkeit is "ae" or "dpa" or "dv");

    // -- Klausur FIAE mit Probe-Inhalten ---------------------------------------------------------

    [Fact]
    public void KlausurAeDpaDv_EchtSpielbar_MitProbeVierAufgaben()
    {
        // W3 (Weisung P9-8) FIAE, W4 (Weisung P9-10) FIDP, W5 (Weisung P9-11) FIDV: eigene AP2-Szenarien, alle spielbar
        // (der Hinweis "noch keine Aufgaben" kommt bei keiner Fachrichtung mehr)
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var echt = new KlausurInhalte(EchtVorU525().Fuer(fr));
            foreach (var art in Fachrichtung.Nach(fr).Bereiche.Where(b => b.Rolle is "b1" or "b2"))
            {
                Assert.True(echt.Spielbar(art.Art), fr + " " + art.Art);
                Assert.Equal(4, echt.Art(art.Art)!.Themen!.Count);
            }
        }
        foreach (var (fr, arten) in new[] { ("ae", new[] { "softwareprodukt", "algorithmen" }), ("dpa", new[] { "prozessanalyse", "datenqualitaet" }), ("dv", new[] { "diagnose", "betrieb" }) })
        {
            var echt = new KlausurInhalte(EchtVorU525().Fuer(fr));
            foreach (var art in arten)
            {
                var zustand = KlausurTests.AlterLauf(echt, art);
                var aufgaben = zustand["aufgaben"]!.AsArray();
                Assert.Equal(4, aufgaben.Count);
                Assert.All(aufgaben, a => Assert.Equal("ap2_" + fr, a!["quelle"]!.GetValue<string>()));
                for (var n = 0; n < aufgaben.Count; n++)
                {
                    var details = Klausur.Details(echt, zustand, n);
                    Assert.NotNull(details);
                    Assert.Equal(25, details!.Teile.Sum(t => t.Punkte));
                }
            }
        }
        var probe = new KlausurInhalte(MitProbe().Fuer("ae"));
        Assert.False(probe.Spielbar("prozessanalyse"));
        foreach (var art in new[] { "softwareprodukt", "algorithmen" })
        {
            Assert.True(probe.Spielbar(art), art);
            var zustand = KlausurTests.AlterLauf(probe, art);
            var aufgaben = zustand["aufgaben"]!.AsArray();
            Assert.Equal(4, aufgaben.Count);
            Assert.All(aufgaben, a => Assert.Equal("ap2_ae", a!["quelle"]!.GetValue<string>()));
            for (var n = 0; n < aufgaben.Count; n++)
            {
                Assert.NotNull(Klausur.Details(probe, zustand, n));
            }
        }
        // FISI-Klausur bleibt wie heute
        Assert.True(new KlausurInhalte(MitProbe().Fuer("si")).Spielbar(Klausur.Konzeption));
        Assert.Equal("ap2", Klausur.Art(Klausur.Konzeption)!.Quelle);
    }

    // -- Szenarien: gespeicherte Position = Nummer - 1 -----------------------------------------

    [Fact]
    public void Szenarien_PositionUeberNummer_SiIdentisch_AeNurEigene()
    {
        var alle = MitProbe();
        var si = alle.Fuer("si");
        var ablaufSi = new Szenarioablauf(Quellen.Ap2, si.Ap2Szenarien, () => new StatusBuch(new Antwortbuch()), null);
        for (var i = 0; i < si.Ap2Szenarien.Count; i++)
        {
            Assert.Equal(i, ablaufSi.Position(i));
        }
        var ae = alle.Fuer("ae");
        var ablaufAe = new Szenarioablauf(Quellen.Ap2, ae.Ap2Szenarien, () => new StatusBuch(new Antwortbuch()), null);
        Assert.Equal(8, ae.Ap2Szenarien.Count);
        Assert.Equal(-1, ablaufAe.Position(0));                       // FISI-Szenario: in der Sicht FIAE nicht zu sehen
        Assert.Equal(0, ablaufAe.Position(si.Ap2Szenarien.Count));     // erstes angehaengtes = erstes der Sicht FIAE
        Assert.Equal(si.Ap2Szenarien.Count + 1, ae.Ap2Szenarien[0].Nummer);
    }

    // -- Nur anhaengen -------------------------------------------------------------------------

    /// <summary>
    /// SHA-256 (erste 16 Zeichen) jedes Eintrags in inhalte_csharp/lernen, in Reihenfolge. Neue Inhalte
    /// werden hier angehaengt; ein geaenderter oder geloeschter Eintrag macht den Test rot.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> Eingetragen = new Dictionary<string, string[]>
    {
        ["karteikarten"] =
        [
            "b65357e6530a687d", "2d8af9e3645f6e20", "72e2cbeeeb9fcfb9", "187802f62df9e081", "79ce657c0b025c60", "3b07978c6c6f2c0d",
            "bd1f18f37e2b6748", "366ebe8f63e43961", "a653326428469c03", "34dc64876f48118a", "bb6ddf23487ea0b9", "a09e48d500aa8ad8",
            "16234337726932c7", "113d0c7a3106f09d", "a55eb7f37f4935b0", "188c176113e62e14", "6e1f2e871ddd4add", "1cad67fc4912f98c",
            "7ca97e6ab71f3dea", "6c443afaa3ed8a29", "3e94df7405e59864", "254b9764b86acf72", "2bdf11eed99d3e31", "6f2b9904c55d78dd",
            "6a3e65315bc2fb4f", "06a35e34cdeb4faf", "8a1e0baac745b464", "a5a8f1561c1457e6", "dcb42043f8192cac", "6e76f13358acd15d",
            "2da693da94aae388", "f018b44de4ccfc74", "e23da9117cb8104d", "12e768d57910cbfa", "f5fa83ceef7aaa50", "f085290fbc2a8122",
            "88302cc83eb738d2", "35f5a06e6db2b144", "1e5b45ad719b3ecd", "484dbc63c3fc388d", "54fac6069c736853", "7c89630ad263f0cb",
            "5724b93ddcf52090", "35c0f8b276eaadab", "d168fda460181a9d", "10398b90a1dcdc02", "b62f641838104107", "603231b0811c3c61",
            "de79ec2cb3885c37", "a233440e7e88e46e", "aef3ec05efbfb58a", "fad71483362a6dd4", "4fd18c0620306b72", "4b8747f0cd02c2fa",
            "03a8e168dc1609e0", "e2968714eeb34fa1", "90e406767b4bfe32", "4145ad9d60b963f0", "706c7ade767e1247", "1a1ce58c8e41d75b",
            "a15b3342ded33d73", "c9cdf11b047883a0", "d2d513a71ae28410", "4ae8853b4ed284df", "fd9f0a5b7ea0d6a7", "4cdf782a4e92e812",
            "768a7a656aea59c8", "9832803df0c19807", "2e5dfdf1112a76d5", "19025b627b21162d", "9a60da5218d19f04", "93866ff1d6412d73",
            "5aae961cc53a6717", "74a8972104799a0a", "d7e9cb561020d337", "35332c0a92428c1f", "d57e1abdbd4d06e2", "92393fb9dae97ffe",
            "5c06642e709e4e57", "2c405b8311149b54", "62ca0c33220ed206", "df311549e3f41b67", "fc947799e397a832", "c883d0c17aa43a47",
            "ca30634ad2275aec", "a43e476aa0707453", "5ce90bfe4c141307", "5f35a30348522da7", "cc5f20c9b5773289", "019ab7cce123fe76",
            "493ed80d9374baf9", "98675755b6c09a2c", "76f9f07ec17f5d67", "6084d8394007a2de", "5681dd4782e326bc", "f36f192c1bbe8ca5",
            "1a7f10894386c532", "7816e1471da38cab", "80dd247c18981018", "fc9c92aa14d59013", "0d41de31090057cf", "fd735e8bb5cfc147",
            "1cc6e10cfdb0eb4c", "d88c39d556c5a3bf", "20fce66b0d98977f", "26fb483889df5e11", "0abf6b197b94afca", "667f4d6ff05de6dd",
            "0479953659645888", "4430a3fbb00cbba7", "c6428f4ae1e8e1e1", "6cb535e79e3f7b99", "11479b4dcdd2d182", "39cf237aa68e5c8e",
            "fa0e100b60301ea8", "bbd0299565e1d2a7", "bd394e54d445bfa8", "fac6682d0345302c", "a1ed678396ac9cd0", "e91c5bd3c72b946f",
            "70ca2ed7dfd5dd64", "c9924772b5aba1e0", "877e064ab5aa50b2", "e9d0989d82de848d", "2bc3d92c6f0dc63a", "231863b0e97ad19a",
            "f94b3f02c8aa748e", "339c718371eb2aff", "7a27cc667c5e948c", "3941401b90a68efa", "cd005f862a356421", "3c0b60eefaed32fa",
            "15a93927f85f43f2", "fd2d9e7c0f0f753c", "28ea0864ed08bc6d", "558b8697024b35b4", "33cabe45aa644c14", "0a5855c807e60553",
            "7329bc7de1673567", "6ec851118f13898e", "351153881d200729", "ef85ce4a54e49eb9", "00124cac16ddf3ae", "79046b6b53a582b5",
            "3eebf75cdf2854c0", "f7271f354c008e46", "75538c736df67d13", "66cad0b33a66944a", "1dfaacea30cf151b", "da1851c3c77950a7",
            "e0abee156e8709da", "5cee70f06ed9c873", "109f761e2803e44d", "bf7d0094dd6fe3fa", "f70967095ee75262", "26a91d9767657a7c",
            "4847aa4341cbd9bc", "48289de20300e4fc", "9e53c48ac1283f38", "7fd4e2869a3b2528", "39204c245db91824", "5a28d66af76d009b",
            "5a824c9957f6868a", "239f0993f60f0095", "50cf89a104aa0695", "33dd678f304b5d9f", "52cf253977682a76", "ab9beb13af79d542",
            "91554f4561c4f679", "6429330955d0f73d", "f94d114838462cf4", "c32004de75208056", "2cbf6211cbcc5758", "b8de8ce55ace698b",
            "12300604cc32047f", "f2c60ebac64bf765", "97605559dc41d61f", "0feb3ac72d5118aa", "d2c9e241cfa9e70f", "3dec010e150504d0",
            "6d65af9486c3dcf4", "3d1915df2a71b75b", "b904c3dcda0f55df", "37e8f101c9ceb70d", "c1a6aa7403f6e928", "6ebf5d9357134324",
            "088cd8ed5ed0a37c", "9c23bdce6c378d19", "b0dba52b7d2c3961", "445aaaa3bea68748", "c20b575cfe27b557", "5096d3d91ea753bd",
            "832d3d7ffe6e4f9b", "978ba26974af036d", "10694b4325834697", "3a45565d6aa82d7a", "3824c09c97ee2c82", "337a4f869949a61f",
            "fa9da03a87d3b8f6", "7fe6d5d3f3dc066a", "7371880c085d591d", "e7b5782d8507cd83", "8c6e94ba46984055", "3ac8ce30fe4c5d4f",
            "a27dbcc6f5e49c1e", "c26bec6a9687bd96", "4f89638466dc0296", "5fe65859dac2f964", "2dd2d076baf6a7f9", "51651aa3f552eadb",
            "e7de1ed8f74ef606", "3175cc71ed5ced2a", "d12ee605199507ba", "579b2d5ded7a2b62", "a6a1030143efabfe", "faa7cd6204e36c2d",
            "2118dd6981d223d9", "29c094ddf5203b60", "cbde9027897abed3", "9fc94b010e723b61", "661c3e861bf39c5b", "27836b7e38f2f659",
            "3833a2c23ecaa20b", "e0cc18dd61ca6cad", "548564c21dc57b91", "699386826d302151", "2bb7a0c714599a32", "4f6ab9e3597f852c",
            "3c515b4cc0ccaa13", "445d034dcd4d2f42", "c7c3b6418f8f6fb1", "f55e54e555ed1bf4", "bb768eab902b393d", "c57ef1b12d126271",
            "f84ab56b1d88dfc4", "c5e5452962f18c35", "7ba38146a3119502", "aa4f40335f5b72d0", "99096fdefdca02c1", "1bd2a114a81e657f",
            "f1423e525f0f67ac", "8cb4b1e69f4c69ea", "3b22778c726aba13", "8f16466642d79bfc", "b35cd95969b450a2", "2090537de10d545f",
            "837ccad3d092d1b2", "71aa074c4c6a9cfa", "e4dcf957f0fc7f65", "dd9a37dbb8965f32", "56960f7af6aa9e7f", "606c95436fc1c869",
            "4930400bbab45cdf", "8c1cac4c806cb950", "db79e17b5527fec2", "82219914d04ee515", "22c5f83456915ec3", "51742d1c52a271d1",
            "bbe438c87ad947b4", "2f26fa2b09cfaea5", "698f33ef51aad276", "99a193a5a7122aa5", "909d2667e0439bd3", "328965f0da123dbd",
            "80f395f1cd251049", "32617ec7c6632fdb", "ea7f75cac286dfb8", "5608ea07a746c490", "255c19e760815b53", "77cde447be179792",
            "0998835f54ec98d8", "8a02bccfd7ae8ece", "ff55ec1ddc001004", "b19acf7077da4873", "c8cb597275f8bae5", "841d534d12ee7950",
            "5595d345e2a46a01", "366a34341ff26493", "335fe9e0645f0d84", "943941e26947af57", "c75f943bbee95ea6", "586481a17305fb3a",
            "a1c31aa0908d960d", "8de81c54c8afb2ce", "b1f7aed376ee30ea", "3af990efaf31c822", "f94fb8618153c94d", "0495c02e31e75f92",
            "f7c6d674bdea59d7", "c8f5c86525cd4faa", "0896b8ce594b395d", "8e187c10fcd0fef6", "e040633040f05821", "ca2dd0701339aefe",
            "1c86e3a2a6af0967", "b27731ceb248bb25", "c671c9f46c8a4c25", "6cb218094f899a35", "49453c7bde6e9316", "c7b24ad3cd6997a4",
            "1ba2544710128a28", "dbc247129aeb5b92", "182484ac80c7f561", "5d1be974d9f6f3f7", "05c6b3127551e3a4", "386f7f7136a84a0d",
            "eae477090dce5742", "5dee16e60fd0a716", "32bbb362b4a0513d", "ceac7cb3d8b4b745", "69493e0558750f5f", "0bded2072f7db020",
            "5c6e65986fe61498", "086cfb8a013f5f10", "08d41182771239ad", "e4318e6a76d20c00", "aa70c4ea74544d5b", "535bed655eb852df",
            "e5acc0181bd5cddc", "0466ce9dffa44916", "5c5e5af0ca1bfcba", "040ce34a237aacde", "4df8f9509e1a2152", "9c1fda105e635887",
            "c2c2a9afb7f05d17", "50067cf282b52260", "527d024be3efea78", "996b0ea7e2a09d97", "0a9d2b00b1080eda", "ec3dd62541a59690",
            "6cc2f885375128a1", "a12531ad94f268aa", "dfcc26433d919fa0", "04b00ecdf59b770b", "d0103790d510239c", "88bdc65c9f74a4c8",
            "6448b77c1549f9b5", "1ff280061d40a223", "9d7712a113f80ced", "24121a2a1ad46d81", "5649daab05a013d1", "569067c72fb5347f",
            "a22e8a33232b305d", "c4ae0b017056fd64", "464a05a5f8cdc1aa", "04ffdcebbd6b190b", "a6ae35ccdcd951eb", "fec3e8938039783f",
            "b884952e1ebeff9e", "3cc077bad888ec01", "e61b857724624ec8", "091f55629b6bc55f", "d8146ef87baed3be", "8f655063d49e25f6",
            "4f9d9c751ab10da3", "3a89274ec0a2dc48", "3d72b91c6930c5f1", "37ffaf9960765100", "a911b54ff1c85bd1", "fadd783a3e8fea3a",
            "941aa27a5de4a9e5", "b6bcd61e3daa631e", "75a508189d099e3f", "24ca63134797cd75", "bfb834131348311b", "f86152e5e5ea60c5",
            "1e7145aa9651e973", "ff527dcd46627c33", "1f0baa385ef81093", "d8c5628a356dbe6e", "b9f3cc77b7e02e29", "b79fa9a8377fce7a",
            "d02ed513521e6448", "f21735be7a0dc184", "acd300a7c0d8edb3", "3ea3ea49e13fc1ce", "32021a0d71dd7c4a", "ca2ab30e742d4967",
            "045067c724b1ab84", "e4d418fdacca6492", "b1fa1f522b9d5890", "1d7ea19a50907db3", "11eefdcaa46cb4a0", "1ae5de4380e756c5",
            "ecda898af6a09fd8", "0e8302d618c21f6b", "df0faf00b25c45e0", "4b315c0cd635c42d", "275bc4b5e8a95e65", "23d07d93e1f1ade2",
            "ee3b7603c5e383a2", "ffed884edec3b0a3", "537d95d3c9a82dcb", "3dfa654e13ed3b9e", "211432b05a5af1e8", "4bf24142cbb68c77",
            "5a837dd2dbcfd79d", "a8b7bdd1b2e8248a", "93836e0155b78bc2", "8c1c6c1ae15e6b2a", "213301211be79991", "450754509835f2a7",
            "d44b681c98bd90b8", "4fbf089ccbfc549f", "5e07b6b5bdce2171", "21d8a1e4b15bb8f5", "ec99d8bdcb99abef", "42067a34d5973439",
            "55fb0150e90be997", "e4ff2f2b05446eaa", "9bb70cdf717c6ca8", "0334abb703672cfe", "2091e21133129041", "0bffdb52c2b48e82",
            "ee9eca234564c979", "5f56a46a93be78a4", "b40702bd275abaab", "52c781610706fb56", "ef2849115f5545ca", "cc0ee29bb4ab4287",
            "afc28dd4a3772320", "3b22982eeb61dbea", "f1bdac9026e1f2d0", "2047dce5a0f75b91", "0097bc61a38ac81f", "5cc1f2beb4404485",
            "0bfad73f1a81d73c", "522ed6be585a1410", "f65a09c4206c6b64", "4cead4efb8d17ddf", "e7c393b3a19efed6", "c9db7632e1abaa2f",
            "5d0863eb687f0a7d", "739e2b9a3ac1952b", "47ac66811768ab08", "258fff2de523a491", "ce50d0848cac385c", "689ba3b3b3440411",
            "b69a587354543432", "390233bba4430bb8", "38f883b371e1d00e", "1bcc294764044f8f", "3e710edc79948dd1", "399663bf6bb59727",
            "1a27300835ba528b", "d2830c078427d369", "c25b0e080d0b669a", "bc6dec9d3c79cd9d", "abc0cee9cfbc98c4", "e49e6baf75871ebb",
            "5fca4b78fd2612c1", "d73a78daad9c355b", "591b0c3abb9fb290", "271657a9259f2c8d", "652743a439639db6", "c182d1ea9eb5478c",
            "6faa42b4bafb055d", "1906c72ebd5030d1", "f76a2688f0d4558e", "699af82d48450ac8", "f3e7d51dc10445c6", "8c151e7762549673",
            "91b8f90c02febfeb", "b6b7c2fc621639bf", "05c0fd30717ca9ae", "7ab8b0ea229c1fcf", "eaae90e5268ec17c", "ab195374d2d61bfc",
            "89c0d6ed69909812", "030a485b71d9291b", "402ea1dbe69d7a77", "8626d717991e304d", "b11aeda74abbb7de", "ec317005c8830485",
            "8be0bceeb7dbee9c", "f9e8c8fbea772569", "a30854588a7d2804", "4775a57bc92d0cd3", "f5b54178af9f8d49", "fb8b63a1ec5e2bca",
            "23003c2894cc8ed7", "620aa28b851716fd", "e85daaf594498302", "e446da9c33066e92", "5168d04bc93309c2", "2c4d1ff889de7d69",
            "11ed278d99d96d7e", "a94fe8d9f8c44eea", "e1e7a742826501cb", "2e79642d2e47d3ee", "f56b776db30a2c4f", "a69ab145d798b05f",
            "513a91d41167e292", "1ae8b94b927a4d30", "7e883fbe264c1c84", "105dbe2a1144749f", "63158f415308faae", "fda051d814882464",
            "ec62e2aba171ee4e", "139908f1595922d1", "612a77fc6c4f5b82", "e06efa63546b3b64", "5b4713eaaa778592", "f102c3b20ab35c52",
            "b0b2e5fa344362c3", "740c710576e59dee", "7957e05691318086", "0b08a5eda88a955a", "083023d8a37e5caa", "b6fb53d847034149",
            "17aa9c4a2ac98112", "a787c81559b9ab23", "03c640b0442cc65f", "46709dfb2ae3b7f7", "7131adbd7ef94977", "272f58f7a77a8623",
            "28f9344a1d8a9b99", "bd64d3aebf81ee5d", "4c46537b840cf8f4", "6049bf9614cf2a94", "a4fce010df705498", "e23528bc778648c3",
            "a7026ec9c44776e8", "5a04063a31e8d1bc", "3bb477a14309a28b", "29432373454919b6", "bb6954dc2891cbeb", "b92f6d078b8e64ba",
            "7a0371761ed4ede3", "adb57d2e74620462", "72b960068db981e7", "e550156b82e1bb19", "2424fb0c3d006d37", "098f2d52b76ac2c7",
            "cbc366b5e52f4833", "9a445f3cdd7f1a5f", "365d1789fc21632a", "1fb47977e5d4023a", "c4aa7ff129b2ed97", "bda7355bea9eb889",
            "019e82ab6dac8cf4", "c14a76de0f0e1885", "a885618388d66ed6", "0fca7a479ceb3dec", "7ca01e96dafb1f90", "498052d84a557cdb",
            "79f31862b0df09da", "792baa3a43731a83", "e913f9cd84d70a6d", "47ba54bc79c2f1b9", "fdae3f02a1a2f777", "182689ef9bb674ba",
            "5d7f57e2de80143d", "468e602ac1d7e747", "7f285addb55c3e83", "87551f92b19fab2d", "847e880b6bfda181", "0321e0062e7b4bbd",
            "3a8b671186d4d18a", "f3a054b4a1a0a706", "f2a2ffc79372ef40", "9385a48cd0b29568", "eb7475360d1aea9e", "479aed7c392b31cc",
            "007052724d54894d", "e9e7e3b2b8b6c23b", "279efb7963eba618", "c85bc297ebd1632a", "feadc541b8a4360d", "b876c8079e48812c",
            "48910c91002a4ab6", "fa5fcd82e1fcb074", "c88675c84e5f68f6", "1b19e65fee307ef3", "2272ab8795e6cfbe", "7e2b21d50200cc5d",
            "7f1092ceb26ebf09", "01f82445798c5dd0", "250bdf467974fc9d", "0a761240eb883538", "ed2b7b5302a9405d", "123ae26a33bcd8d1",
            "6abdc9648952e19c", "c85f9609c39121ff", "60a7581396a0a80d", "313ca843d50d3fe0", "58db33840ff4bbaf", "1fbdf53df44e160e",
            "1c211e5bdd0f9893", "6330fe9918351bb1", "f453432115bbfe63", "3a898db99a65010b", "2ee5dadb1bd220d8", "671b8efae467761b",
            "c1c04ab73a2e0fa8", "5c01dc9a2919207a", "a1d26f5185f81038", "346545a05b7bbd90", "697ba97857872aad", "785c7eb28ae9dde6",
            "ed0877df855f0055", "c758383c7cfb7f5a", "e4360427daf6516e", "366e1b3ae3437052", "c44ffd558794ec51", "6ef08bf2b2c5855e",
            "e2bc6202814ccdad", "5119bf118f8ba189", "48b8827152db9594", "20a68be6d45d909d", "dcfb3008c35dab31", "1df3051ba2a8dbfc",
            "dbb02103df099aea", "35a99a91f9fee0db", "ee4f43b62e14b4c3", "3300df7a4329d5a0", "046b70a5e3d82e20", "ac8e29864701fc0d",
            "8991f6c8fa7ca586", "fa2267568a0e5eb0", "1071698abd3b7fe3", "011543c0993d0ab5", "c9b1af83256ab31b", "41432c257f8dbe9d",
            "a68b3d36fefef668", "ffed12a5d275f539", "1a1207091441fa7c", "88520b75c05173f1", "2be31eb9cef51005", "92d32e5a0c7503ce",
            "f5b7dfc6139bd231", "867b41b1fe3f5d6e", "b79dae113bb410b5", "5efd7397150b7ac0", "1f584b6f95672f00", "ed9c92173226a4fc",
            "4aea7c961d691a5f", "1f7143f248dad233", "420619c3d00e41c6", "31a4c340479f131b", "331e67ad7709a818", "ba3e294968c238a4",
            "fcd0956c0d21f75b", "23d5ea5dee6dafbc", "46dafcddf523f629", "e68c4af04e77ee48", "cf179a3cee74b3f0", "e26b86f806d92577",
            "d8158d1ccc2350d2", "de30a441308542d4", "3e58a6673d90f6f3", "ac2d49dd86ef9139", "ab9b7d80ec8787a1", "4f9bcb3783ffdaf0",
            "79d02640b6e5a1c4", "119b22f37b85a4c3", "4957524ad91e3641", "ac77fbc7376e0ede", "19ff57509a954786", "c380953cdace18c7",
            "11d89e3e503851f9", "94eaf6ebe43f6c7b", "e04300c397210bfd", "72fdbb0dd85be2ab", "a69a097a2d6224f2", "98fa6a7cfef4f535",
            "66f9b8c158634d66", "6636a1a59e57ed26", "b49c4ea992e03c9b", "6016a0cdcb2c99b3", "f854fbdd3d6c5a4b", "55d023de635b33b7",
            "eb42a9ab55e6c388", "8b52e84c0f5f0de4", "2e41320c8615e718", "86ca109655671faf", "1e3c3232ce7d828c", "dd566267e7783b4b",
            "967caa6d6a4103b1", "5f9ef95ded172dbe", "17a84f2954b7119b", "e2b48810dfc6a06f", "209441edbdd62733", "a795b31f970e5f7b",
            "cbceb46a52614766", "5790d2d5af8b496a", "5a585b455c0a0c17", "70ab188e72f5d42a", "1a4754f61cf7bf25", "8d47d6d46549701b",
            "cb2f044a30416faf", "57e5dac8e73dadf4", "58eb62570fdac47a", "3401fb615ed3df97", "b46bcfee10315ecf", "0072b1d0b8e159b5",
            "e8fbdf8ec3faf562", "f70031a01545128d", "e4dbccbc593daa21", "c45799514e5aab5e", "6592157e4f8ceb06", "e767d19b7b58a1bf",
            "5c0bac11e85bd5a8", "9b991ecdc7400889", "e8c6e0008dc3a8a9", "d7f5be7859651ccb", "8342806c06a4639e", "563bbfa7473f560e",
            "2960df1c2c148df0", "c5908a989c49c58e", "3787863e4abe14e0", "7257ff0d70d85ab3", "a8b9fda33b5b0ebc", "204a3eb249954fd1",
            "b3820721ed65d984", "e9d459f60461ac6d", "8addcc12b0b5343b", "d16dc6a3ad93884a", "6b890763ff45f437", "51f78604c42f7c29",
            "b5be707b0cec3472", "baf711447bdc31ce", "95c0b32cb574c562", "338ec51048164c3b", "edafab8d3661c4e7", "24ad0d5bd96ab100",
            "cbb52e6dc1eba18f", "ea28dbe27f97b1be", "7561db5bcb6b4dad", "34226cf4f0586441", "84aab13d8a336fdf", "092af5344d48915d",
            "3259a42c87b88ace", "c407afd34f300cac", "e43f30c8ae62d88f", "4c2f3069fec47fe4", "c0ecd118e2f7d0c6", "b78bf729720fde55",
            "e2b6a92499b5d9ad", "d41786960fc66b7d", "72323db269db1f39", "6523000e98697c6b", "1b12b2f5c8c429dc", "70a9925d804fe29e",
            "d46dfe9c4e3b7841", "aaf855f8c609ce04", "8d21f7cf7d6f11f3", "8f39a4c5ce906550", "6f1c0e3bc38b1118", "526a2c35d131f785",
            "0052b3218f37d727", "5520ddbca7d35c45", "4c41a206aa15d4dd", "644a0657c7048acd", "61ebea8342cb31f1", "2bb18008af43f706",
            "4627fedd1754937f", "905540b1e9d9f55e", "212bfbbe4a1a933d", "6e6f0309ba16cdcf", "843e5a6cd2676534", "e3f239d08cb4f1c9",
            "9ea7d50df88d0db2", "fb52787f4d2a6652", "e3cdbd3b0fffbf9e", "4f795bf9e936f60b", "13e5c3c17dc55d85", "b67db6c423ea6e77",
            "c2a1de4bb755d59f", "eb026258235dbef5", "681ae90f6e18b3ba", "85774100484f6052", "a50589626c209307", "a43f9bf5c57bbe7c",
            "5cc60e72cdd85f5e", "8238a65359147546", "dcc6ae43cc943693", "aeba53e0df441fd9", "5c3534e3cc43042a", "09936f410ee7e7fb",
            "e65640c9c8919114", "34337aa54e48ced3", "bbc01d13b0ec7d74", "adceca515784ab0e", "5340585bbd39f985", "c6d85a49f258d517",
            "e594e852af0c0b42", "264bb5132e02e903", "d5b86b73cae55c6f", "dc86232483946912", "d492786c6e3762b6", "da521df815aec34a",
            "3e51a2896e500956", "4d18015d4cb540f7", "995168ca01c2d26b", "7184ba4a615f5eec", "e80336e58ad41c83", "bbbeae9ac54cf611",
            "96c19f10d9f9d084", "88264766e1a508b7", "5c3204d256b6e0b9", "858019dd83118518", "aec9ab0633fbefa4", "5632cb2c020263dd",
            "01eae7162064517e", "bd6264ecb758ba80", "f0abda8784cd2707", "6de30ae4a0511923", "31e27cc1e0b8044f", "e61a82fd5c85bd12",
            "7017ebed008ff3fd", "309b9cc304f8164d", "a0b021aa196d4591", "52ea8438722cbd47", "cb8b82004576126a", "7f17d36f79ff971d",
            "cd5c2400b21604ba", "bde292548fc539ab", "ed43b20959cb6ba0", "2002c88171a287cd", "06cfd75a28994213", "79fdbb04ea11b66e",
            "28e5401776659e81", "8b44485775fff671", "304ac44f18b55fc9", "e5cde4e690f525d8", "c4c78b33a41f3c72", "3d0471a03041b9e7",
            "98595f5af2a18261", "89052922c76b7759", "c880bdf16af03983", "e7cccd211cde49e6", "627cd2061489f3e9", "c2c4a35f8933a263",
            "a9d7bafd964288b5", "543e498e7b51b7e2", "ddd555434f2371c4", "9f690e5b5a01f0b0", "c8e243730150c5a1", "ade090734a3b18dc",
            "4cc456016b4be9f8", "7e6c3c46585e2452", "1d46054b473675a2", "2bce4d50c29dcf56", "797ea25d489fa7e2", "fc0dd914a61c476a",
            "e4608bebe36937dd", "fa3ec6aed0799ef6", "ead17f77d5644052", "9a786eda53909239", "965e9130b08649d6", "042a7b3040fa683a",
            "55402ddf386abfa6", "d35ed23486bda474", "282ea65e9a9bb331", "cb3e8c70815b666f", "991b495d673d58a6", "11bdfe3193b442e3",
            "94c55c68afce4bfe", "b88733fa417e8e1c", "a36c58af3b50fed7", "213a316710925b6c", "c9230277be5bbd80", "811418429192ee00",
            "8ddd370897add1e0", "7e5140221de6f90c", "50570c3e8d04f75b", "af8ef485053b60cc", "10192624e9402015", "7bb37b13ec6868b6",
            "b3015bf496ed3d5b", "618b886a8c7a4f8a", "6f93e09594a788d6", "d0c1e4e8dc18264d", "879ccb2ee6cfa1ca", "78b1f47ab6f7d9c2",
            "b9f6754b5d85d8e0", "3a43782dec30a3fe", "492bca001a41f913", "3e7f5a46d8c881a1", "08faf37889bbafd4", "b2e150fc323d7b76",
            "6ed9f510ba5f7a36", "3a6e12000d1e005b", "0601d4bf22ddf4ea", "5fdf5d525a297633", "d3e23e06e94aae96", "87ec5934d56aad7f",
            "2ccf0c9291ae9d0f", "52e60e2833d02dd5", "bab61ec6234fc969", "0d8d2f1aae1787b9", "6b3b25093db6ff73", "d32d599acd3a47a3",
            "020ac6d956868b9f", "b3e54d12fe3d2ee0", "322d2a03cb415b42", "4e4c33396b9bbe11", "b6af17fa0147fa92", "bfd2bbd99ddd9d33",
            "0f78d556f80e29ff", "a3ea62ae2599b80b", "d05eff1859e22c6c", "f42e3a733cd3e821", "a1f58071e7f8e69b", "5a7eb26414cc9013",
            "a336fa0a8fa1f139", "8e7c2f49c007f60b", "54ab42dcee94f750", "3eae545c8e34e758", "b05f14093e0b384e", "73f39eccd0bd7ac8",
            "b840cea890001ec4", "1cbbf42df3f80978", "b01728700a8ae59f", "f2fb0f1faf329e59", "dbd9beb97b269a7c", "d6daa5b55b01f26c",
            "3a1bc77ebdd62008", "52747783309964b8", "2c3ecd75e786a019", "9b635bcdd93af62f", "a8ce2ef3ec3553c7", "9ee9ffb9fa913f55",
            "06f07bbea0d966f8", "abb2bd2ac4991bbc", "b72135719e238255", "8f6d7e7ad5de42fa", "285b4e0b1b91dda9", "8adaed770dd98d97",
            "9a850625fd6ae075", "b807179fe1379cee", "f8684e7ddd19aad7", "431b57c3ca4276a1", "e426cc46d6ad376a", "75055642c5f89cf2",
            "f13c596f78404b5a", "7ab98c0f9a34cffc", "8f76812fb69547a8", "a67c970a518d5636", "743cbd11fd847cd1", "bdf5fcd5cc21f25f",
            "a87400c951754e4d", "41234aae725f54dd", "09b8bebdcdbd0de9", "02a40a82c29dd491", "1e64e1aa42ef5337", "7e30fd0c15e9da89",
            "f92d0381893ae14c", "8a6144563d2048cd", "797e19a8eefddc96", "dd0efac12934f51d", "2a426d53acab4432", "1e0ced4c7ab53c6a",
            "aec3cae4c6aa5cd1", "1404e8ba89492980", "ce72a5c411b1c0fb", "9424163a152932d9", "6f77c8dc0987026c", "7790cd2c11307327",
            "44636d99add5b57f", "fca2ebd79e2c2326", "093ccbec1f622bbd", "32a6141763e0d4da", "5a0e222ac1d16d67", "72a2955ee793690d",
            "69a5156991166087", "1d0bebdc463410ea", "60881a90496a28e1", "5514f0266353c0a4", "5741eeb620e8d538", "a132c6b3e1c59b9f",
            "4fd9931cfbde1472", "3eb3cd1e220e5d30", "ea64b8766d413609", "3d20b195f1cd37cc", "aa08c3b341bdb000", "9811589ea2fb1ea7",
            "7c6d53bec47420cf", "ef9049ebf3508a6f", "b4052d41dada5154", "57a8649b2df993d6", "19306ffa251eae60", "1461dac049153e3d",
            "db2d80dbab7efcad", "dd73b1d318e4c5a5", "b7a3038ec9f1d057", "44079a29abe6d7ec", "deb95bb0062093e0", "45bcca7d20a444db",
            "b44d364b033ddcfc", "b758976e5237188f", "fba977696369a15b", "13151e6286962c17", "77fa2762c2b54fc8", "f4796eb3c7e14efd",
            "e39035dfd08c3cb1", "afb7de7ef631e91f", "27ca1304eea75bd0", "8ec506dc93cbcfb3", "6061800be6d4a1a3", "597e8a479dc6c88b",
            "6c8907cc1baf249c", "1e1ff34a4cf5590f", "9be897d320ce2642", "df9f11930b73d563", "6250a9636473cbe2", "3953fabac5d8af47",
            "5075d367d39ccefc", "d08df229104f4885", "efa7201eb19b5744", "8570d75f18f38c98", "cfc2cda592e2177a", "fe5cb71cdc3d4d5c",
            "2d46423ab11cec06", "1e4dc177c93450a6", "f388aa038499b313", "6c7ce514ac27906f", "ebd13a9583979eaa", "2ca0769264654118",
            "693007fa601e7ddf", "e8f48eebccd5784f", "f27d835a500b5032", "c36421ba53e5073e", "b447595378672d41", "49538302904edb2e",
            "6ea3bd69fcb1d04e", "ccf5453379c30058", "f258ad4fb62f727c", "bac387e8449c3175", "62061c1baca4bb3c", "c423beeaf4cf7327",
            "70e57af34e90c827", "651790a944b3643a", "e0af7bf264f5c222", "0fcd018841416d15", "5e297f76ae998db5", "2050c093c673fce7",
            "afff63d7c54f1a1e", "53be71c9ffceff03", "b7b231d67973cf4d", "76578c213d1fb37e", "426a74e01f13804c", "aaa86071349f634c",
            "a60705799fd22d27", "7c808b6de271b130", "20b8420b12347267", "5cccf9d8e877312d", "e606a5a31c8a4e72", "1a4f6345627f96e6",
            "6078c62a255ed76c", "12b652965f8845cd", "3bd9d8424179abe3", "095491668c93aa4f", "efaf0e41143404aa", "0ee360ca89dce352",
            "7759a87262ac7c33", "3cfe77fc74a38b36", "edbc2005bc025fb5", "d304e380869d7d35", "fd76ee5e6d9a8f9f", "6a8719bfc43d6e9b",
            "7c45fcc9b2b50508", "e30ad137c2bcc679", "0e4d1d26e2c2acc3", "0b4e176c9720e4d6", "6b3cc22aecc77dd6", "af357b164c2ed949",
            "69ad9329fd50b3b6", "2187e624de2ab32d", "31d6a0834a92e8f5", "3e1f2786bb4528cf", "12329f138bb03d2b", "2c4dee283a31a2c5",
            "be7e27f5d898e22e", "e902d088d567195b", "dba299902b8f94a9", "159338aa6b75808c", "67a6cc4abc2e442a", "63fe8a8aa3376729",
            "9b9398fb431e55b6", "8668191ce7bb15e7", "f9cd2fe7a0228cd1", "a209190bf0d6f082", "ff53db41e4a778fd", "41c931b3fdf468fc",
            "7d987a2a370d400f", "07115f6f3f26a56e", "e547e69c82804239", "5b8b7753c2e3fccd", "4cf569272e65455d", "8d8cd74d569cfc0c",
            "d414e7f50055fae2", "52588d5cc36a8002", "6f239d9a9f7df6a9", "8e978faa6f0f6644", "21f524c19bcc852d", "1a4c7957b0e9093f",
            "83812057a5c0bb24", "753ab94a2d44de90", "0c5521869cfb8f9d", "516046e41cfce308", "0881393cf09a995a", "5984cf4124ade639",
            "99556b7c8ed262d8", "279387c69487c951", "42fd6969333ae409", "78dcbc5b7c7c3f58", "ade947100b0d9084", "18e6c8cd8f3979c6",
            "1c58fd922f78490b", "725cc4f622305943", "f7df8a9ce1b149f3", "3259ce61cea712b1", "865f3950682f11bb", "ac07a2c618dddc47",
            "04a8b77dc8f1134e", "11d7a003ecc78efa", "c11a306c64a09c27", "e118492221624a24", "5457008c5ff7341e", "a910e50484431799",
            "206cd1197c8c4a66", "bfc59144e5a30c56", "a1dc64c351ef754c", "549ee3fdcfc658bb", "56e453f2af84afd9", "1cc2b3ae0819cb99",
            "2e441c598f7796bc", "8a7c328a557280dc", "37152a3d6a618f62", "0340fe3633175337", "7981fd7526656af9", "a2e33fb47893dba9",
            "f1f2b101e8979bf2", "f36c91ed271e105c", "6abc9498f9a2e730", "a3b5e2ee91e234d5", "dcd67584517a350a", "2f407646709f7fe2",
            "580fc089c784bd4a", "51a0737388cb6a91", "25d74297451fbd03", "3ac645fce6cebd24", "a8d6981704433520", "f02e2af8df5459a4",
            "c8d71d2c4f2706d1", "05c585e4f1bc04ae", "780b3ac3bea69218", "2c9208f696bd7c4a", "94a16907b5dfe4b4", "93e829865586b59c",
            "1b3ec6f93f902a16", "c4eb505884fb54fa", "b08fffbd86f0a4bb", "35a87c50e313ecbe", "e72ffc0995fcda8d", "b4b55408cbd9f623",
            "656a057807fbcb42", "af3980d8ec680149", "08288c8213502b8e", "42c9a3aa863999d8", "f2585524b3439aa6", "c904c03925a15f1c",
            "bd93c82915f39564", "0091c2faba560517", "415ecd4668363efe", "235cec31be61eb71", "b68cc3e6c2b190f5", "f1b8f57d9cb5df45",
            "ba3e3344c52aa710", "cecd25264abe2a54", "a841321fa3a21fac", "691365b1939c87bf", "a0651d6ec4ad488c", "fcdcbe022f7d01ec",
            "09ea6df536198799", "349dc1c6781cb2d6", "566b73865a92869c", "2e34919aa1a8b588", "fe3c1ce1fa087be9", "25ce7733e31311c6",
            "646cec287e9ab25b", "a319aff6d928b4fe", "ea4c521ba0c91ad6", "df0af3c93089b86d", "0c9d9a0cbd13c510", "b067c51d2938873b",
            "f5a4699422c0634f", "0fa79537a2a95c3c", "0ecd354495a6222b", "33a2f3c9f90edb3d", "5ea903a9ffff0156", "543301c57fe34a9d",
            "14dd0079a49aae7b", "7b7c39d6c7b02124", "b98c66db97037f91", "283fdfd4f2b672f0", "ad472e02a6a6eb58", "99f834b3ffaecd5d",
            "0218ef311e6ee695", "929ec02750ac6fd4", "5703ef93ffe8e3a0", "e1bf50fcb2df08a6", "c4003937b8245846", "6ea7e56f6e3d39b9",
            "560b2e3ea18f2091", "2cd05b38a5b4a540", "e601b7072af6e965", "8cee7947e4bec1df", "709631035b11d832", "bf23e970c9f125a5",
            "a8a25e69eeb5a887", "9a9ba6ef393bbca9", "4464343e7b13e991", "9f7d52331a1e3ee2", "4466c2d392846d38", "8527f2b68efdf7a2",
            "da17f311f860657c", "d9559f59e27b93a8", "0ebd41272cfc8010", "edaa9e08d71191a1", "6d475f94fc44ab98", "e50dfd3057bd1409",
            "14473973172f6610", "82f6c9dd4abd5641", "04525aca9299670e", "523433031d8529f9", "752fce773c7364f5", "5c9e9d1d2e7dd19f",
            "c9acdf33974bd63c", "0614fcae582b2b16", "75e04c4b86fa2c5d", "3a91be49c771400e", "356ed58f568f3118", "b554537fe2ae24db",
            "1d5d5c27239a9213", "e4c6bbc781199532", "b027d391b650cc85", "3b90a82cbfa56330", "c219485375d3cc73", "7048598e8b71ae6a",
            "373ecbb831ad14a7", "cd5ffa233b6c7202", "3b431161f8e51d17", "c890c9fa682b5300", "ae03bfeff79e2daa", "90d0c7333b22d345",
            "50677ce3dd0a9687", "d30e02640c5cfcca", "072513b6d474726d", "2579d56b638599e0", "83739e6b3c95461c", "c72524bc76b2c8a1",
            "b99f7955b0b17760", "b0e737a6612e6801", "583781922d217804", "1ca5c2f88259cdc5", "b4083f5d91d41c21", "c1fbe9d9ddcf8964",
            "4ae8048cb14b827d", "7841d20bf65c85cb", "ea5cc000e605ec80", "197efe45c8b1ff40", "d1e7ebf2d8c653ad", "91808598ba7cc940",
            "889a68662d7d9ca0", "5f264b29cbae2223", "cc4b03fc87a152f4", "d786b2afa27d31b5", "138e960058fd8250", "314c0508490b49c3",
            "0f8df33c84d02034", "579453342c1c74ee", "1faff4e96a02e877", "5c1442d35d52ed07", "e5ed9ec0e827394a", "cd5259af24981395",
            "c74eff5eb99486fe", "623fdbcb55baaa40", "4b23005299c60eb8", "62a31215b34077c3", "442059d8001a92a5", "03f923526ee0becb",
            "8bb69de35840c988", "698e5582fe275332", "9cd686901d2f3782", "117c218140f59595", "14e0bde52d77fc4e", "541c88405f776778",
            "f78f06265061d861", "a08fbcf25ba408de", "b8aca0e6b822d892", "1d382b7a85388977", "98d44a1e9844e5f9", "9327ac5807b5575d",
            "57ce5eb417920baa", "966e96941a907439", "ae34562b6d885917", "52175b1c49f28049", "f08bb34df551bee0", "caf984fcd873cbcd",
            "b8883006405a90db", "9e0acd6bbd7e1e12", "f92bcfa1886528f9", "dd91e70df0031370", "7a2db031dfac5c85", "cb3c07ba3bcf4776",
            "611e4561508f9dc4", "da89dd11335f464b", "5ec7b99c873c9303", "d9a88f9e196f9fd2", "9e85f024cc6db11e", "610a005d48b860d5",
            "cfaa7b7d921c17e5", "192d349554ca2ed4", "7c98336628ceba66", "6d75eae3e550cb45", "0b82c6ef7205d8c7", "f109852e286b4e57",
            "491b061c4c23905b", "5b3ee1595c352a80", "3167283aa67c9bc9", "adae14ff47ba0188", "28f576a0109d6df6", "80867595651817a2",
            "aa4b39a96e64cee5", "4b719f528d9e2420", "b3572f72878ff144", "d41fea7a980b6474", "09fe00bbf1ad5f4f", "b0e8a852454c1118",
            "b34156467cef2e94", "a1204deb26a3a388", "99d8288735e6200d", "deebe3825843f818", "6e2a194f8a4e67df", "d24272878618df23",
            "5cc6531b1a241bb6", "2ffde1e79cfd16ea", "171542cef53235b4", "d7bdb54ae2fd5a80", "3a5285d1c31b9347", "99a0cd5260980509",
            "f6c3c7f8552bb133", "a2ef3c0da92772a7", "6e3b4c56b095feb0", "de4687fd16b258bc", "836d97bb352aceae", "47eda32723bcb71f",
            "f9ddae51b3a7f83c", "e6ed6aaef4ce6aec", "beaa851e7c713b5d", "33c195a8f0b86b1c", "873adae24bb2160f", "dbbc13e5c2c515c6",
            "895fed11a3a2383f", "2dd3f36a7ca7e2d5", "0f9c11040ee6bba7", "0ebc8c50d1623f41", "db2d49c2eeed0c3f", "2d4387a4fd834303",
            "0999519094144c16", "2ebdd54e88fcd8f7", "ecc92f88628cf1a4", "4a482dc47c332f74", "f7a3d2e353e8bd01", "31a0a1f0c12346d8",
            "3fe9370a777f7742", "baee60bf4b99f7c2", "c9b5e250dc05baf9", "9d63815657046ab3", "c0a6db68fbc348a8", "a3166a510a484909",
            "db9255d8e7f2e0ef", "7bbd9f3424b135a2", "529067b198d408dc", "ee08e101d7310e60", "0b336f81b6913b7e", "b612f510d11260b7",
            "6d206d7bf08e82fd", "188795d61650c75a", "bd69137ddd339b23", "e038997af467f836", "44e63cdb50fa3118", "ac1d1f31a69d9afd",
            "b1a6e33d1fe7e1ae", "2a8822e3d2ad68a1", "ef27e049ae77b535", "b28d01fcf02dbffc", "ecac1a6941e7604a", "ff295679d38f1c61",
            "f2a363842ee9bdb7", "0ead07d93fcd727c", "403e863c5b8dd893", "0b5f0c1a81f307b1", "b9463166d7be9778", "ac2c6876ad8953ac",
            "c990dd5207f53d0a", "28d3d5ac97647d3b", "2bddaaf5d0991f59", "bd6d34e4af2a10d2", "a54471e7b303c628", "62f76ef4299609f5",
            "5d1a369a55c264c6", "43373005e6a45e8b", "df60d6dd967b95a0", "80c586e0b146ee52", "b3cf88a59559bd7c", "83c9c27b5385e4ea",
            "6005eacb2306b363", "2ee708e9ffbee1cf", "1e8e16ce6d62c021", "ee51577c3933dc74", "d027ee810048b6bb", "58e3f1d8f497a903",
            "067820058a9af5c6", "0bc3c3531dc91e9d", "c7df30b7399f08ac", "b9bfd13986267642", "bcbd897cec69deb7", "9682e8b68e15a160",
            "4817f8468529daaf", "3c7efce290d7ac1f", "bba5bb3ffa057eda", "ce6b11993c6d2d00", "b49435e741f520fe", "bf163275468f80dc",
            "f2d20e7686dabd63", "5320a7718ecb0449", "939481acff0af044", "bb57f3c1efdbbf77", "b5928c3c28e59561", "dcfc6b62f990e8b5",
            "a444691d7d098b4b", "40465f8017e6fb51", "52e0f2778f272431", "8436c696e375817f", "3911298b8dd168f5", "91dba8097e7a5768",
            "10470aee5983ad38", "ddad5f5618e9e5ad", "93db1f62dc464ced", "c797b133df551781", "4ab6f77daa39cd11", "1833855a0b379800",
            "17870a94809dfc8c", "2e6e025bce8c5dfd", "8746194933cc34c1", "f007282ad095cfd4", "18ae09e72cf1b7f0", "3a464ca66264e13f",
            "55c059c15e588abb", "7012af92d1ff2a49", "921f7d351a493109", "8b6a924bf9e0dff8", "8cfe5772893c4881", "5f7395e89c2a54f4",
            "e715c40fde47f93d", "68d5df9be21720bf", "e9157accf0f86a51", "0a94b59edfb5e236", "bb3e752214c4d1e1", "5911bc3b7b15713b",
            "9e84e4ccfad02f8f", "12c95fb94e9fb880", "d579654f68e40ae4", "a95207c4bce4aa06", "673c0a241a85219f", "2867e798d588ebc1",
            "1cd3715058a8cae6", "efe92d28f543f5aa", "0533895fa8c8f3d4", "6c3b583bf651d2fb", "05b311381cdc6aa6", "04d05cb1dac92114",
            "7b9ead153d61900e", "d7e5c7922ef100df", "30453cf067bd47e7", "d5c7c0dd0d84676d", "23578301daaa3e95", "8b3fd7cac84f5849",
            "c3d75a5026769fc8", "94c0a6cc179804e1", "7e64b80866319573", "a1258fcae1488ad7", "9983fbab29c73714", "08a30d935d11401c",
            "ee86c10792d1f62e", "db41f866b54bce34", "fbbb12ec473a77fb", "56f15bed58777a88", "45d2d93dfd64d743", "3542a52dcd34b202",
            "5385dbe49f1cef69", "7c113c47a0fa70f8", "efde7fe838fca1e9", "1aea2c678e23d682", "80201f419e28493e", "1317295634407a07",
            "322e8199cc27c0b2", "158587d6b44ee2b4", "b05a6a12c774603f", "7bac6132a903c34d", "82adda3c62439f7a", "f8a71760d94b636f",
            "aea3aa9dc3addcaa", "6ea9743956b6dee9", "eb9ed0b2dbb6149f", "7a6a066097f4c817", "626f891b182de51d", "acf15681a4d50963",
            "823e78a74e564a56", "dfbce5e4ddf16cdf", "c114c16d50f6a88f", "ddfa7069e53722ec", "524dc78fb8f14a3a", "cb6f4459524264e9",
            "949c87e7f65c087a", "0c3398e1636f039a", "35c9228022451209", "73ed49a3cfc1072a", "d3cb8eda265a3a0c", "b09de41ada493dcc",
            "e3be8aa5ae03b887", "214025fae14d29a6", "1af4f8543225fda3", "76d1111fc7f05b4b", "421d09df40f3e47c", "da5143624b84ab6e",
            "5cd7de9c13f7c148", "3791eb1f385582ee", "02b911bc6bb0c1b6", "44b0a88eafa6e962", "dc11a27189d2e823", "2b991667f1d3d6c6",
            "1cc2ff6a97535a5a", "dc94fe849a77ce42", "ae8ec187ae923e1b", "1e081c6e696953cf", "c469d2eecb5e0e18", "587741497ab63ec4",
            "c24b21b30c8830a9", "bb5e4c0594cebea3", "23e5b34003ea3804", "11add1cc4602c070", "2cc37c45d686abd6", "c496a562ff4cbee0",
            "8ef078deaf1d23cb", "26f2a50e5facd012", "cb1082e91703ea00", "b7fbc7f8c36d3476", "9394ad1339c3c731", "88f273a95ea199b9",
            "17cf8c613abe4ffa", "23d5f2e090782231", "e2064bfb56760c93", "171f05a77b97a3d8", "319f07bacb7775b8", "351ae909e4201e74",
            "136116c2be2fc8d2", "8e59f10db2f700d9", "7fbaf0f5b8c2d1c0", "e5def52bc5c2fe3b", "6a23ac2c635fceb4", "3c52f90f16f1f573",
            "b35b72b142d465b9", "e1a89c70ca5ba35e", "131ff45e510b0ba8", "a7b5db2554f98f6b", "f64bfc8cafe6e4c7", "9007e1f8469287b2",
            "7e9adb00c36153a6", "7d29e2a4615dca2d", "a8e13e3c32b8b710", "8c782b27336bb664", "ce7b6f58661975c3", "34f65bdcda0a6de7",
            "5356b76dc3e87a1e", "9631067fc929a0f4", "bdfc4107f72e738d", "1750460be4181464", "ccc319daa6891d18", "5204921a1d30e443",
            "2c196e4dd55504bd", "f39e278502fc294d", "39f6ac46a914b439", "9735b35fb758253b", "a1c79f17653dd0b8", "dd99dfeac90a84ad",
            "74c577dd3c9a9b26", "6e5f799285f05051", "fff9892f5ac35546", "98d27b2679480fcf", "84b459ab8f9548db", "513bc715081b28fe",
            "a6c6d0bda4002d4a", "176215e292ca1fa3", "2ab6cfa048f19558", "3422bfc989517589", "c15753bd234bb65b", "47075163a5887519",
            "6ab7b2095eedc090", "f0ecf2ef364b6800", "9c5c1f3bd463413c", "130dc0ba60fe8ded", "fff052c5fc07b99b", "d3f2871cec1f83a8",
            "7559d7376f68b57b", "325c2ed191afa8db", "ff25ddabb43fff26", "2772cb77ca709420", "7704755a55cf29c2", "536d98a1b6659366",
            "dba731fe1d095dec", "223759b4e8ffa4fe", "482bd39dff8771ea", "7e6bc739864d7ea1", "3ab1d75d43177dc5", "98a5c3c55ac38e70",
            "7346483e9a677c7e", "f713e97d94c1cf0a", "996d2a66ddea8257", "b030521ec5f4ec98", "22415afbbc499bf1", "665b8d6c56d2c921",
            "fde6b257a5c06356", "a066a2f529d44dbf", "771dc32815dc7e3a", "26f9d29f4b0eba18", "649f9e6479ecb1a2", "e2c0398aceb67b0a",
            "9c5b2a29f5cc1916", "21edca3efbf94ae3", "ba0a86bb2fd7bff3", "73f58d06df94bbd8", "f634e887bbccb6ba", "a91c6ab422dddce7",
            "d5f5dd399147a7a5", "8746174f0b3cb79d", "395e8717249179f7", "a59f9d51494a9c7c", "77e26c1a41c48943", "820ec8a9bb710f7f",
            "aa423f7a295527ba", "caf874717b3c086d", "9f062e7db9adfd30", "1e5fdc07611a21bf", "fa1c652d97c2f76a", "33ce0d82ad2cd8d2",
            "e426f88d9c986357", "c5f3f8e1b8fe9ac7", "c168dd90377e8085", "fe79570abbdd23a1", "71fd2cd424f589f1", "20d1f1928b9d5a6e",
            "c5bd4490221cc5b7", "c8f9dbb2cd2ecb1d", "eb6e437da698e591", "c36725c10baf8fe1", "28cc6d7a3303fb4b", "52b97b907ac24a17",
            "818eaa970be137c7", "2fe807a5598abe82", "619b6a06bad15256", "bdc836a1ee45e1ab", "453493e91fe0331c", "73025bdfc573fb94",
            "5df9e28531ca69c7", "1d65b9dc8832fbf0", "8651d29f28a3c22e", "6ec658ee9efab060", "2b8a9d7f607dac2e", "91fe01f0fcbc0c6d",
            "73b44feeeb237b4f", "6f5d342eb1813c38", "8f0a0a9de1f244d8", "ab0cba0a37984b46", "b67fcbfbe7176ee3", "e4a3c70a3ddfec71",
            "eb76c9b4b13c6373", "2d2e554fce9122a1", "4fe636b5445fc1dd", "1ab193afbc81c68e", "a1c8ef5a6f3e9ba8", "80f8e20c78ba7f9b",
            "cffe828594da7abb", "a3e07007b7b8a9b6", "d0780d8925775056", "51b1985471a11ff7", "33271943a04a7d8c", "2b605143f83b472b",
            "55fe0e1d3885a2e3", "81dc8648f67d6e68", "fcca0f06f8406216", "f5bb963f33202aba", "97490e4392ede3c4", "0d22ac46639099b3",
            "e64e9a4b5a88de70", "b4587ac0e60dbee2", "79dd0655515461d0", "38d6859dac3af637", "8fabf1b4e516d7d0", "58000b850cda83dc",
            "ffcf0c2c61d23ded", "c1ff2c948f0ddd45", "4b00de3ab3adf8cd", "23aa6449a026d8e3", "09a8d11a12988cb9", "93422e552e93e32d",
            "f357460af5497dbb", "397f3df5ed73d256", "10bf98cd3bb1a296", "25caf801af9381d1", "a9beb87416be810e", "2bfeaf3c98a25ea6",
            "08422dea2ffbfa99", "c6bb06feb5153858", "2b025642d790ea8d", "973fffb54fbf491b", "94e03a151ff3d329", "a849a48bfc7fa874",
            "62982d4ecaa1e698", "1d5a9f1df0514239", "099f472c5fb91faf", "6b9fc166a0d3b3cf", "e3875fb5ee5fb666", "7e15195f73f1591a",
            "c41fae75a199a226", "db9950bc341ae53d", "6f1e0723f1d09311", "92312c6a2c088122", "4a39f495dca35a05", "37bcb6d2d0192b61",
            "6cea197d17b2b748", "e003baf97aeb0aba", "2dcf934bc39358ed", "ac84576f14401908", "a6ae5115624afc0f", "6c21bf71b8784fc0",
            "a33af5f615b67e8f", "dec746686b9760f8", "0f6a7670c3ed0d94", "dd77cada63269de1", "b53fec50ca5534e5", "cd31eee097689af8",
            "645dd7678ad62f98", "9eeb77109c74e29b", "1599e898a923318d", "1cfd344b5794f513", "dc8b89436fe7803a", "ee9ae0c5ba4f970c",
            "eeecebefa6ce5561", "a26a5cfc526e3da0", "b612700442023da3", "7d9bf0169178be76", "652f227036fb049e", "7695854a21f5d405",
            "2c9abb2d181f3b8d", "fb40fe8b0a0a3b2c", "88bd668052a92e1a", "5ff6879ec62bc8c0", "825abec9b2679479", "91592e76c61c0e27",
            "cd8f5b8f552bf150", "faf85d350e262d5e", "848281be147745bf", "407d3f08804f2758", "24cd86f4eaabce45", "e23c915ce4b35052",
            "2c4cdebf47314d25", "328a8c23f8c5d2c7", "e5f439b83a6c54eb", "c091fc401f95a7f3", "9cd6679f0bfa2163", "6e3f9c94fd05d6c8",
            "bec26b7bd9eae1c8", "fcf0eb1705dd3540", "9d6b8d2b330e1fbe", "eac0218348cc2d1c", "4b3f1a062d09ccac", "c5853120d1077020",
            "3c9a946901702bd2", "c938b95843aec9c6", "faaef3b2b4aea7f2", "8e3e99523bd93e4e", "add959a3bee78e0e", "681659de5672fb9c",
            "0ae508f74eff1485", "0a327733b3eb7037", "acc3cb9f1469041b", "c862132c173c0b12", "721db4ffa03ea4a2", "efa514665f0a08df",
            "0af6664af5d29fce", "fd5710274d913e99", "ea3a7248c36a56e5", "35fdb976e31383ed", "aff930cd6c8b42dc", "834cf8538680ab08",
            "fa137d0e884d0b5a", "ce9b94ffde491569", "2af8ca1e402922f5", "6024e247f924be11", "d4ce03e57ab8a38e", "75e64811b137e2ff",
            "1e84b0dc1b329a3d", "a6222b4e1f310b6b", "9ee829026696f7ee", "07c3361c28214b84", "2fc9055eb97567d2", "8f7c0e06f09f954c",
            "18dc661122b9fa7c", "04189b1de4fd49f1", "fbe4ced74bd90d26", "008db66b5263dbfe", "cf1a1e74bfa809db", "1d2b0482a6503414",
            "41389dd4c23d8a38", "702248134fb2df0b", "8a424dd186f3ddb4", "b99fa9fd37a1204c", "4f9375cbe91cecd3", "9e61144e045654de",
            "a290005e761a6538", "1a2fb7f9acf432e8", "1a7703a74810ba60", "681821771753db23", "b33b623ba4cbbe7c", "96063545d78170e7",
            "703fb954da213cb9", "0f8a857805e2c124", "e7993ca5d18049f3", "5686b4b33878c6a5", "370f0974d51a58a5", "7e03586b6620bc8a",
            "e12a9f49220f0b1e", "aa9c28df38473a62", "2b5758b4e1377f4b", "0aa13d01c23175c4", "a574d22c8d91d2e2", "0382ddc347c54088",
            "b38d3c1beb53c1f3", "4fdfba7d3b950638", "b19f71fbed08f389", "c9076fb721e35719", "299f47321846726b", "c854bcd1542fd266",
            "f2e390abc1194201", "105147b7b8208303", "3dbe64c2809467d7", "49cd996c9a2f041f", "68d7707dbe4dcbd2", "dcdd950b3966543f",
            "fee08121b3bda117", "7219cfd2c15f7526", "07a899683540bdf3", "79ea1c389605da2f", "da8f391d9488a141", "a4148e166228b08c",
            "06d714ab9d5cc299", "3f91b6ef4fa2f6d5", "9702e4d755b1745a", "ed49296735bd1428", "c2a3bd63065f36dd", "c4065960ef05167e",
            "17e79983a649bad8", "367620b6cffb8d5f", "f09a78834b7f9d99", "354af1af094a974a", "e9e3b22e90f1e394", "fe90636e23cf0a7f",
            "a9ecf708419d8ce3", "43bdc7d356511ef4", "5a3a57b89a8d5224", "2f168ae732537099", "7626bdaf492636ea", "532d51c33e83e630",
            "de0a09ab9df30ff5", "40e4928b583581a2", "18d93dbf649ffaca", "3c8818563ad4c36b", "a0b9efbaa3829dab", "661e769c87bd4d73",
            "275529cadac84c63", "a4f95c2c51876918", "f91b089af1bd65b6", "de2eedf4e3bbd030", "8bdc47667d30f0a8", "503ce69ed795a6c0",
            "b5645e8efa5489ee", "1cd157c00a292948", "e9e7d89ee6be42e3", "6908045da7c68428", "70819d2e457f4b04", "4c8d5c60543b2b26",
            "245f0cfd0f251fbb", "649e89737abc1373", "f24664ef3a1f9d95", "8c970290fdcaf7d5", "755d9a66d81d2322", "466de440bf6058d0",
            "da4638b50607877e", "cd0fac4bf4081660", "c74d8d05707f94d3", "6e884326ce69833b", "2f875324e91c3672", "fe4ac27202b8f355",
            "0817562ae57eb59e", "0c9ea8ffa5701353", "88731ba7947ef749", "b8d2d7af002d2216", "eb27b06935105b40", "6a19ca6caccb9f0a",
            "92896fb7df867511", "65ce86b3a181a2db", "0a12ec83dbf8a282", "b21f773b8a83cf64", "e97692a091c6bf3e", "8a0d79d30572704c",
            "f8ee5939fb78d5cc", "197aae24512caea7", "1bd326468a27736d", "c8a3bfdc11b882c0", "9587b05ccd14d49e", "9108e9e30cc84569",
            "455af46a0df2afc7", "37a8886a502b4ba1", "c58f1b557dfa85ea", "bd279118a0fe0957", "c65a8ac3fd156152", "c686218c1fc857f3",
            "672addb180bbd758", "021011e82a3af063", "27cbd36184ec1a83", "701f5082a74c8b98", "b8e29c9215c8e28a", "6073785bc358ada4",
            "5bb1e44788003ca4", "6778292864a232e9", "8da62fdc61731536", "8171cc8722988271", "9a8a58ad979c2b34", "42e3f0528fc3a86b",
            "6869324cdc63ecd7", "4a22dc14441370de", "07022d82d76fb9e0", "8f0744f90aafa486", "47c720e932da4169", "032a283b95977c86",
            "fe253b067ab7e771", "737b84d8a7d836c2", "3f2237b9a0b1f5f0", "ed4992ae477022b5", "530476c119beb152", "feb6876081c286d4",
            "a637b402babbe660", "18c2b2304e13b194", "260edd5de9e7bd64", "20497cc388d51680", "37c90c99c666139a", "9e9ede77ef71325b",
            "8c97a4a857bbbff2", "966399fa6328092d", "59c30969d00a4ce0", "70d5d377e6784617", "2de098c69492daff", "0ce92aecd0611eac",
            "bcdea9bda6115970", "35f33f2eab037c4d", "c638bd3a78024e3b", "3a43724f2326286d", "407b57e4544f7583", "83cc0aaaf2460c68",
            "3a58c1fe2c590742", "b058683ce454737f", "d447cda110d83f09", "6334a2feeb37e1cf", "f786f49a45373cd4", "6725d89fd695d8f6",
            "3e07017175db517f", "9e7848e8efc870f2", "f73c2718277a315d", "28d01135e817f1ff", "e9249df2ea7b40f8", "8f785ff2ebe17696",
            "db3ef96337d9dc50", "eada4f76ca9dd84d", "56b079c18ab13ed0", "157caba693271d02", "4fb56c62ff3dd65b", "488a26555494a1e2",
            "70df4e2e281fd3d4", "834c7a5e03dee0c1", "dbf072737b27bd71", "46a6f33158ad7aac", "91dddd5d9a80e76c", "14af926a21002021",
            "7ec1049eda261919", "90d445ef88925757", "71c8e2e45086c366", "76068f8dc6260c59", "b97e7ee9b945bb4e", "a66ee7b6f7660c4f",
            "5d5b0655a1131187", "768fb8643a115351", "ee6069533f9368f0", "83e78dc7cd60d3ec", "9f527d1222cb2561", "9e4bc4d0fdf8c3c8",
            "c69be32126d39be9", "0a0db53d40749aa0", "0055ee1aeea68121", "0c84737b7a5a0947", "457cd0fe3380f3c5", "345936ffd8da95e9",
            "11218cbb5586a79f", "d8bace7d6959eaf3", "5ac8bb9e9e04e92a", "f50e4f2979ec7fa7", "cd46380bc03b8a40", "5187aa6959b3fd19",
            "88229b24bb81e6b2", "e8837b7c2ee47d89", "45a2fd6830219d80", "955b729a72fc3527", "704f356ee15290a3", "b9c29b57d026f1b4",
            "3257a21cfc038a95", "79ce40ca2838b59d", "37021fd1b017bb16", "b753b5df1177846d", "25da028636b85417", "e4188ea80e3d4d1c",
            "5f8b28e45988898f", "3e819ff3ef9b8f92", "f2f39465fd737754", "1331ef616fdbb473", "c79ee55a2d2d8f84", "b70faec5936d038f",
            "2610454b79f63942", "4cb684bc7839ae70", "9684200ad2d999cd", "21254744c28a780e", "c5cca42b9096be9c", "8b5acf36f532a6d3",
            "6f4cddae0edffdec", "5a74394695f02057", "67eb0efcb56b761f", "cf838651e2b24c61", "55a2a75c8212831f", "f5312aa7a57eea12",
            "deedf6025ba5a77d", "99f48a9819b309a8", "44a98529c8ceb2a0", "866ad2b62cb352c3", "32d8fb585a5f4b57", "607cb19292b1e75f",
            "d67277c60700cc8d", "1067b3e3dd5b3965", "f674516b2734a5f2", "2908db4ca18ff439", "b221af56ae81574f", "b6452f3e2bd6133e",
            "07defd0a98db72a1", "643a0ba94e4c023e", "6379941c57191825", "32f6a6ef6af4366b", "e6e544549182b150", "7821b10bf3f6bcbd",
            "b56a41f0eb5414bf", "092990fd7c8c7ea8", "c03c591e488bf161", "9e7b2c00a84f777f", "1e0f1731e4f7cb13", "d65a267ce60f158a",
            "ebf39b0ba28178a5", "6cfd785075a1b5ed", "84a58e7dbd4587d0", "a38dad3ceb419b9d", "ddbc37b211bc1448", "4c02f4cf4bd56fe3",
            "8a350c7aca63e7a9", "4be2d1bae8927695", "64dc7edf6583a40c", "1f33a11a2e0a2633", "d971333d41bb9fcc", "b8fd41ff487ecd24",
            "8711c6d565c2c902", "3a183ba4019ae81b", "e0fcc9f714e4b482", "c2a721207eb57959", "fed2b63efd3baed3", "ddc2eb496fdb327e",
            "aa02dd70cc99763d", "939ec6ebcb95185a", "4db60f809e479517", "0b05d0e0986b4513", "6bb77d526d16b5cb", "6e309ded07fb8fc7",
            "e6b0c7140e5efe6f", "19422dbf7571cfa9", "70af80cb77026120", "68f2d73a4857e98b", "a460f606e8145f7d", "eef1576a0556cc2e",
            "f6f4bcf36f4ad7eb", "66fa552f8295650d", "2005c8cc8b554c98", "26e4eee585aa7b22", "1a7bf5a429b2d658", "2e96dfb5b663553e",
            "0e8a9469a17e9390", "51c50a27470ed70a", "847c585d47ef90a6", "68c48ac963726f15", "567b72cda5e61392", "e22ae02d67c8d571",
            "bfa6123a8d2bf3d5", "cc3232b64f53bace", "e96e20816bdc89c8", "c63cc5c3f5e14f6c", "bb10d2c859accfc2", "29188a9993da8b6a",
            "9e263fcd6d1bcffe", "d624b85a686cacac", "972b2dacf24c2fad", "f56c705c69e0ab42", "447aee1de14d8901", "d99d108b9c621485",
            "18c655bdb0926906", "116291f95edbac0c", "3dcba12291b0bb64", "93eda2f03253584c", "36ab9e7579acc7ef", "f0713d5bb6fda2aa",
            "5176a89ab5b859f4", "68a2d3f97df3b5ab", "806b3668badc568b", "4e1ec9cd52273a0d", "ecaee8620e9fecd2", "efa41d3bc1315519",
            "1f0a07027197e3a5", "163e4294611dcca3", "303b4e0691dca59b", "d03599a27445dc9a", "28e63758f293d234", "eb09bfcb4058f535",
            "90bd3f55f6fb62ee", "ed20fd2d500849a0", "b5a1eca7a7ca1358", "f1a21188480e12ae", "dee84ee1a02c0f97", "df51f4b07bd94656",
            "42492a52fe0a51fc", "4d93a65ad25f3cb5", "f4da44d315ab29ae", "c7349858baf49534", "8b9e0ca16292ec3c", "214a82304da04ef4",
            "ca1dd60cc5789fb9", "d888f844588a9c85", "f962aa2bed9969b9", "5b395f21e643227a", "77a9d76043cdf744", "0fc45de7ac4815cd",
            "244652fa7ab586a6", "9581f9ce953b5354", "d330feeb15b6c0c4", "d8a8e70b3057c2a6", "12670128d9e89f57", "903d4dbbcecc9455",
            "16056ab5fae61dc5", "350c0616f34bb59c", "3915d061462cd28d", "44d6b546f1eda23b", "8eb66b89c1fff2eb", "4611ffab360dac34",
            "646fbb20537b6625", "348edd880957580a", "b356eba07e9d6aa0", "f1ded55858e7537f", "e3070e5a0ddc8bf7", "74f73b35776c8236",
            "499a733f39f91cbd", "117f3369ea2a6b64", "09ebc30c85e0429a", "e34d57b76f704b40", "c97c08cf59979f17", "030e4d56e7f097b6",
            "6d74b910df7840a3", "56db72f1924e32f2", "516002abd1968892", "ddac1ae35703af52", "7ff5296487ac7e48", "192af7d54dbe18b6",
            "b58e4b20e60eaa7b", "01636042b0a00a76", "e53ad3b77413b3cc", "72366fc17427cd84", "75abda07c0b83b07", "9699a65ecfcfa114",
            "a2d64a520fde3865", "499ff4366fafe94b", "bb92281f1cbe4d83", "15099b850cbb6306", "8389cfb48061e82e", "76c0bd454f64b2d6",
            "b821af630217fafd", "866ae70580899903", "553abed2fcfcea8e", "1473829ed1c54536", "21fcf2bc38c721be", "ccf2765228f08d17",
            "59a43c72f32a9811", "15171eb208d2f627", "c38ef393ddd4595a", "a4e74f78efd3cdd5", "c4ca4e2d2b09e4a6", "cdd5ef4ef6d3210e",
            "056c8b98cc961fc6", "6c87e1c0a06e31c3", "bb50bdff57aa391b", "76e93f7fa952dbc9", "984dd0ea8e6b7521", "600c759a291e6871",
            "c94e0a84de999945", "71b9aaae8b1baf18", "0426687b7b6d6be9", "96efbe8216909ef6", "cdc87ac89a899716", "53246244480eeae3",
            "b90e507ff596a33c", "e2f8080aeadfd4b3", "2702f3ec45eb9fb6", "3c59c206cb36d38c", "bb93f3edec765dd7", "89947aefb4934a31",
            "0f0c4c56b1f416de", "835b2bbab8999a20", "2837a907e5eb7e27", "d646f125d37ae0fd", "fbc5bd8e7fdb998e", "6dfe02ea8d3e7e0d",
            "7ed20c0c0e19ceeb", "0aaef36d07cd7650", "9e56dfd1bb898983", "9ce3e4a488a119e4", "e59b21b88957b4f2", "a758fc26e74b69a3",
            "21d7e92143721787", "7373e810a09d8941", "81def84206dd8c22", "cfab1d584ffd87aa", "48317c9e3a395bc5", "774649c8c5d9e75d",
            "c4783ce1faaf056c", "c22243716c3a1e89", "4e373c7dd9d648ad", "978714a1e3911931", "d4a9d52db763b944", "a9ba4ea36ee91732",
            "c3905270f65c86e3", "d656f749a127322d", "ae85710402e9c8b8", "f22f3fe168245e4c", "b4dc8b04b3cfbdb5", "c2905e562a1ab343",
            "6732fa889caabe74", "c5fbde3ee99be385", "4da50b2ae8425926", "9088a02f6d8d1064", "d88c02e8d5f9f5a0", "e2673afd18a42293",
            "bfae8b4ffac6889a", "4a27ba4f8f451fab", "affb21beffbf0de3", "bdcf1ae5a2845a5d", "baf8af9e7d910fe3", "10dfafb4e8f6ce2f",
            "cf01a7489b6e8104", "a9d80bd02e6c56f5", "f43bf99d2299180d", "ec36d86510d8300c", "af5bd891fbfbf0c0", "eeac0cbc146f21f8",
            "97e43b0009699d1f", "a225259065aec48a", "05d94c0000043489", "b7f431bd1b58e471", "1d2f3c61b23cafa7", "58531f56bb6ff2da",
            "a510126d43f7c1cf", "2c158edce292cf31", "ee1f9ec08a4982d0", "4bccced6deac1d1c", "a925d60ec40d166b", "b65c7c5caadfa953",
            "4af572ccd96d70d5", "51896eb9b77a6020", "9e99dea106798c17", "b55763b1d513aaad", "b8de20783aec4d76", "d9c0f27879640dad",
            "1b67eb1f9d910552", "b6d6862865a7ef7d", "432bb6d1d18be53f", "61b2cf407d038b97", "e9fc656fd92f6df2", "e91aa14a2f597e1a",
            "eceeb1224097d2ae", "7c18944a7fd67a65", "0a6e4253f4bb6472", "681735e7bf5b7465", "64d0bc4b0d3822fb", "a834e71dd10ef7a4",
            "702ce5e027418a5f", "e3d001a3bab7d932", "1de55bc5a54940c7", "2111d18b6e21dc80", "adb032aec335e5d6", "27999ec92021f315",
            "7de69fbccd5d692c", "4029c9aef2eab140", "d121d73c0981147f", "9c76e638b4771eb5", "a79d3c17961b186e", "a8b46600a78155f1",
            "a3801e9aa742282f", "a098f25119841c7a", "d14c40a5f135be2e", "042a8eadfa3d372d", "fd180c150f487f8e", "7a4f1396c3e50316",
            "3e01d5939af12a26", "20d72ec5c84a2f58", "b2adf962c75b4231", "85496ce68bfc5c67", "614f9a409622d9de", "54faf7873f4ee074",
            "1d8ef3d973f23036", "2fbb1fc106ffe731", "cfda58d372a356ce", "c92c1f2e198e2426", "53e4e472bef040bd", "91f0882e197229de",
            "48b118c724ebae43", "de32a31e3800cac9", "16532facc5ddee43", "1d9292d393b0d841", "046a7b340c00db9d", "3445fb281c83dc6c",
            "8eb1867578c5b808", "f9b4d2fc59fbf048", "fdfbf5cbe8459243", "feb790816150bfca", "5e07a002b53f544c", "2252417b735edadf",
            "025807c4a9417849", "fb3526f4def3063e", "b6be72003b59b61d", "f0de90f5bcf7df4e", "86efffde2723cc41", "4a51408a73164872",
            "d13f42c81134b907", "7aeaea452081771e", "304aaaa88e68fafa", "669f3c24a3048955", "5fcb8503c3ccba8f", "e1d81949ab2160ef",
            "55dc681ef8685d38", "15e6847b9fd5390d", "62fde3fb7ceb0f53", "c3616f84c4936387", "d5bed2f77f78b8aa", "edcc9b4e9d7b2845",
            "844eaf984d376407", "265a9f8861738f08", "aa276b3ad5846b8b", "2568de6b12af3e1b", "75e355b91b43e34f", "1c46fa025a0e6136",
            "6a29f2b9247902ee", "a6000ee4d6b331a2", "77e7cebc2b11bfef", "1d5bdc139b15bca6", "a4f7d81366574442", "79492b54f923e988",
            "9cc8cbf25c984940", "ee8aff5270bdea49", "9a1540ff42185e8b", "0d52cdab38999c20", "0c9dc365ea300ee5", "5e6cb0f87d4718c8",
            "228dc10cae03deb3", "6e1bc6434c273d8f", "d3bd1d88250b33e1", "f080c3ad1aadeda6", "5bcd68b9ccd83224", "e8a0e23cf7d7a4b7",
            "d9a8637234836f9c", "5f133e9f6b5ff131", "376d8ac0aeccf5ce", "811e3d507e7803a5", "a33438cad6397d55", "cac62bdb5c322c7d",
            "927304321adb097f", "667e61a3ffc45ea9", "b8f8197c9b180fc2", "d6279e541930e070", "581008c85bab548e", "c8054cfedf7d8770",
            "2acea654fdc96b56", "ac851bfd64f60359", "e4ce3b61109cb929", "902775375d7e15d6", "c954e31f59a377be", "45fd67fcaa6713df",
            "0ba869ce325ad453", "e34c1d71c9c0bd27", "396efa15c584665a", "66e641e52edc40df", "b23c115ce89f9f95", "7c30a7fd8e92e5ca",
            "29342f622ed772ba", "eb8c723f8b98b8b5", "a6f270a79bcaf9d3", "eac8652a1499a439", "a8e133320df02cbc", "7b62c50f578fc200",
            "8f5d2eae0b9a5476", "4127e4d6ddf18e2b", "47f56c48004fb6f2", "feca4e07c87a54d0", "6596b54703721ed4", "2c195b2df56b8f24",
            "216f3346d7f63ad8", "6d4b107194293ae2", "2682dc7ed36cd1c8", "bf26dac472e3ef62", "c53a4409e4f78a68", "edc51cec423af9f4",
            "8f261d59f68ed735", "7adbb0f8d0cd567c", "f5164e7fa0484842", "fc0ddfec5ad94969", "eee24ebb54f2139c", "6d36d8c58565bed7",
            "f56c4db2589a0f1e", "cce482aee2de287a", "9860c585d5c2169d", "5fa5f42615d7f1f0", "7a69e3f2f44b49c3", "4789657ece6e0c97",
            "cf93adc950197bf7", "81ce477cf46507b4", "d603252b8424effb", "22638d39ba4e643f", "3e881ffed978b2c0", "8414b1a86754be07",
            "677f713a06291cf9", "a06fe605788d8a1a", "531f2c388be935e8", "43478f0570b42c1e", "1e332729db322c49", "6fa2a68724a03ab3",
            "0539591d7e63f3f4", "520b29206e167e6a", "3b102d36a3e8fa48", "a1c819eb7da9198d", "2296e78418da1a8d", "369c75b0a7f90ee2",
            "53c0886bed9b8f42", "1c079143ce03ce3f", "f2a51a0cbc61b295", "cb0ee7739ddce08d", "9e0bd6d824f98222", "284aa6db64e9202b",
            "7d0cf1f1fc7803a2", "7e2d70d0ed619d0d", "d962e9c56e7e5dc5", "bbcc6f2466065b7c", "98d03d3458d72f9b", "ae334713e844d58d",
            "bdf2bb473e261cc9", "9832dc89acaf83c7", "de728cc7a6c8eb6a", "4f82f3231fa8a0f3", "b61f8b29e66583f0", "37fc9feac92f5427",
            "2b167d8ccc399401", "12504936ededcb78", "a4ed4577b3002282", "f3b74fc5032e5825", "c93164de1d75c053", "e1e2cced5349aa86",
            "89454abf568e33b7", "a038e0c0632bef24", "5b72ec1c6b05934d", "53e4a3df87054a04", "bd38ad08f68f33f9", "ef2a5bd862058eab",
            "3b83b7902ff9a760", "d460f6cad0dc2376", "11a1e48e23313d15", "4c1dbdc0fe327b18", "529f527b47dec46c", "7c6e386ef2102e97",
            "f8c30a4dc22f7d22", "89c70b4b0321ac78", "3f3d534a57f45ea5", "b4c4970c324a5d07", "07ee3359a4662728", "f05e86191b2fc628",
            "324c77e848c6103e", "47bb447773efdbe9", "d26444029f3820dd", "7ac34116285c622b", "ceed406159a86e9b", "854d73faa2b3c893",
            "5f670ee291252032", "246d9d4107eec43e", "1f67dcb85642267f", "13160dc3ddc67847", "959b1597df2b1129", "1baca49b769cd04b",
            "daccf602d3375689", "3477b58a4f6f8b0a", "56e416f0223aef2d", "3771b755d028aaef", "e0b22c606d29d3aa", "b080a87c05457320",
            "bd9214ec59070176", "c78e4ed5d3767e0a", "2b1026d56fa66bfa", "796d5b621b8d8f4b", "266bbc88b9ce08df", "3bdfdc458c65032f",
            "f2fbe2d546064e0c", "5adad2d22e3d7547", "9da83327755ed4e1", "2de9ff119516315c", "3998ba6afe37957c", "79c03c9e7bc8ddaa",
            "68dacf81a7f59e8b", "ed04017aa8862e57", "54655f376fb69f68", "e35bf43b515399e5", "eee3f74f7d45d5a9", "c14c078947453218",
            "252fb883d62dac1e", "79b72ddedad393d4", "1e8be691e67a6049", "246d31990379960e", "f2efd6a82c42b2bf", "bf357b83a507a2a7",
            "247e772ba6211212", "bb623404526d4b2b", "8c26756061aa7d50", "d9d07460021761a0", "16362ed9012273f0", "7b077b7b4a422a4b",
            "2dd60498434acf53", "5ca99df821d52340", "b77ac94737c66ac7", "dca864e0f83a64b2", "ecce373a1eaec52d", "68ec1f4f928ef63d",
            "06ac425947814ed2", "b84422e357f646f7", "6d81d820f2da14e1", "c96134db789066e5", "b31537e065c4848b", "736ff05fa523e482",
            "1dff225168b9acdd", "777fc08127237f98", "46311badf7e90d90", "fa1654b311831969", "6341bcdb5c70dc46", "bb5d9311be21f5f0",
            "9fbe232f0feb679f", "a5d1f3f84fa457da", "8faab3bd75644414", "3d41aed3c06d6654", "f24c1fd0d9284b6d", "04e0cc5bbf2155ee",
            "0af37e8a5686e19e", "43b565f1b2775c8b", "f5a9ae07d4f303ba", "b692eefe4dad41a9", "abb58feea782e2f8", "66b2d14bc31f0933",
            "adbf855531fc4a2e", "1971699a83407bcb", "c42907eaf09a70bd", "bb77bba03bdede39", "f7cd3d20092dcd95", "efd6e5746c6674b7",
            "65e45f84d7eb10d5", "9058c1868915a4e1", "c0f7737efa3cace8", "9786afff215c2cf8", "b2d6adf3456ea2cf", "77171aaf3534e6e6",
            "4bcd028ebe662a20", "66e493aa67d2a7a9", "567f0a1c6daa832a", "b148a4c592cc80c6", "3a98d2f7e0ff68fb", "518089dd7489787e",
            "f2e27acaba6d8b5c", "c83a9e6881cebf56", "e490e390f3fd6d95", "bdb78d0d61a826d1", "771f997c781333ca", "59e8496f920cc696",
            "a69d1828f74e8165", "5e97759c9ec81433", "57e40617b06fea67", "e591bf27915ebf75", "87473980cf3898a2", "8e46d488f9bf8109",
            "87dfe62859415155", "4c0db4320906050c", "79703a1650838a60", "0d6da5b47680bc4f", "1fc6d431f6bf8aad", "4a334904c1fa4ff6",
            "52d6f020d9b714a3", "64af201d09a45d52", "9bf80696c1996427", "aab670c61f8d74ec", "19bb8c61f7f52111", "db8b4a9cefa5e373",
            "b657d8cdc23c65e9", "ba729dad3d04029f", "c8e623d4bacc72ad", "4c84cded9a68ec99", "3ef4b6041f729802", "707edabb1b0dca35",
            "ef4d1cdcfa3546e2", "bffe5de048ac7660", "bbf8ac08223d658a", "532112843df2a439", "bd47f28dfe964fe8", "bcc59a1b09e8db68",
            "3edeeb1afcd034c6", "062f6a989c1d0a26", "08c55e917c455ccd", "f85b32ff7e3687e4", "d50b4b77923bfacd", "0929a5e216d7283d",
            "dc5a0fac64a971d0", "3a7ff4415c0d3f61", "0c799f3c3a68db70", "251a5d1a07c679a2", "b3c76155fe2ddae4", "dc77bdf9166f865b",
            "4a6db1433b5e5ace", "6c1bf428b476962a", "415c14535b157220", "7d13c02888ea2adb", "eb0fccb3c9698c94", "647efed05c27bcce",
            "ab706b6581aa7597", "a812b32900dba179", "b07dee073abaf439", "286c575a2df9a3be", "5520fea3227d79f8", "77def3dae05aa9e3",
            "e8883454675bdad6", "7fe1b9047762e833", "544ccf66b85031fc", "e5949eab8f055bbf", "d507ebc1c9e31b31", "42157a0164ab1328",
            "f82f976f331ad30c", "a0862d0806e2a230", "9af8aa00ff41023d", "8c70c2c6e7256135", "b093b9f0e43ad36d", "a656892c0522ed2c",
            "e681dce9ceabafd3", "16b7edbd41b70224", "dd44421662cfd80c", "25ba3c769760907e", "990a4b4a4d4313de", "c3bb4e6f9e5f035f",
            "754b248c610ff1cb", "7c5d0202043fc7cd", "080203ce841f2bc8", "428bb241cfe569ca", "a41fedc6cbf34094", "647433a0ddb883de",
            "49ab6c00c9df5412", "f7bbd337e7121e8b", "eb0b97b4fcb51f12", "93df1c1f13c90957", "60644dd52e865eb3", "fcd99e1dc11b51c0",
            "8e3538e717509d51", "6fba665f322d8e9c", "603249cb788647f6", "514ea0cfd3230693", "82693e2d6b636ba3", "6d5aea384103194c",
            "497617dec3f87e4d", "317eed8969d3529f", "919c0d4b828dcca7", "12156787f275241d", "196f72cccd023751", "efb3e5a5ea8bece5",
            "be14da036ecbaee3", "6d943abeadf0c1a9", "4298a96b3b8ab938", "e614ef3c99cf1c5a", "5b36c8b82310c07e", "6e8d369cc7b7ea7d",
            "bc18154ef46b900a", "01197e5f85c5e659", "3b7e9fbafa8f8161", "0b809e30d3989ec8", "27deb79d92e00b17", "f0b23d5e00e41bc2",
            "339eebc9dfdaa1b2", "b58fa751278dde47", "10ae844a40190dea", "b7c637bcaf8c9cf0", "0689d0c90153c8f8", "0873e46dc4dab78f",
            "649806c622c462ae", "beebf3de3576573d", "40d31303f39db804", "f3db973025d4084e", "a540cb41d3f5d4a0", "4edb5b5748027386",
            "946c30feeb7a090b", "46352f1251f35abf", "6cd3eba169922b3b", "e1abd5f76a7283eb", "4657172c381da956", "ec579dab176a7679",
            "f88faad213e5c4ef", "eca4dc680cc274da", "91e5dbe3429339f8", "106698a88e1d533e", "9b1b83d464d4ad14", "6b57ec4011f959ab",
            "f365259822d1084d", "0bce21414505c09b", "d7bb17875e01c3bf", "d7dd9285ec728a6d", "4c3841b9e73d3ab8", "d248739b0f88490d",
            "7ee805208e55e272", "e48e05c4882be9a2", "158e1cd5680e2015", "a6505fb7ce39ed56", "af0fb06a3baa620f", "3f2d98c7bb54bd43",
            "7eea59d156e7e5a0", "06c6653ee8bd93a2", "67e0518d0b222ddd", "a1f185ba4ea8a178", "16da23689ff94442", "d4a93c30b83ba7f4",
            "f80ba6f627eb35e2", "149194fc58697515", "274487fa392811d5", "e34b92167ff0dd18", "590e80d5e6c981a1", "bf2621939f304928",
            "e6701ca6ae53ddce", "1700af00cbdcdc6a", "bb6edbf62e99640a", "6eebd77c33443ee4", "8520468972ab408d", "b5f284e7ff7924ac",
            "0f7221f45366e257", "ad7072db0e15597a", "ea39655e656f0e6f", "6667ba4c7e856935", "c26872c5eabd6f66", "82bf9b0cc2811d61",
            "4e0fb09f7c2f7a2e", "eedb2f90e52bb1f8", "c2c90ab829cac54b", "61999045c53eae6e", "d4811db14d4daaf9", "ffe092e6c16b6599",
            "7d9eb4fb79d7a9f0", "cd2d72a1eb746914", "64e4561a4fc7dd9f", "de085317ec411512", "96b975b96037ccdd", "59301d6ce06d454b",
            "d659b5a47951f50f", "9ba0e28f01059b5d", "42f8ac5e5691467f", "a69a33a228bd9798", "511cc213e0d1b4de", "a8c296db4ef888f2",
            "f0785a55bb573fdb", "8c11c11aba3acbac", "2c6e4155b5362087", "7e547a2f7ed11fcf", "122b73598a5f2f24", "ccf2e493a5dd72bd",
            "5ce55f01f31a51cb", "eee1ea798ed7af98", "516d037f418d6bc5", "76f59632ae68cf27", "d46e91fd81cab8de", "1030b1f6d1051db2",
            "f1195a5b9b3cc292", "99d81364d7cc6964", "53f5a8d04e6ba9f4", "97dd3f4d38e49ebd", "53a1c4821d154ae3", "513d37909df03016",
            "93900310cc5e7bc4", "dbf320b692930cff", "3aa0691edfed6bd9", "0337d6ac9a145dda", "255e934176afa4e9", "dbfe358ed407be07",
            "e3f8cd817de24f54", "13a34738b0ec44ad", "440bc68977fb4393", "314624caea8d24cf", "e3a5912e4a2173e5", "b392d15417c2b858",
            "82181ac664f1f127", "dd6038bda5d3f9b0", "66222dc528d9255b", "e6fb8aaaabb40f7f", "917638ab41a9f6d5", "9538a91cc78001d3",
            "ae6a754347092107", "3a84e3c6b27eebd4", "783c614bf81d7502", "e86b157a5c5a71a8", "8e64633cedda1987", "2942c30b3a693ffd",
            "6a40608743fa6cba", "541bb28fe89a730d", "7409f66f79adfcae", "79fbae2cab79a0cb", "6e1896e13248f050", "e46f1a6898a77234",
            "6b0eda25cd175310", "0ac37806ae9c7ee1", "9d66cfb8de0a7386", "4c3c76f0fad65edb", "0d46fb68c769d343", "8cf932f3b2c5e20a",
            "82242e6a768f0a28", "d0d76bb9bd189323", "45c3ab1cf11fccd0", "9fdd54a50c2284dd", "19b8d9ed987aed2c", "ae4ad2b94bbb9a0e",
            "81cdffd73bb08618", "025999813c4e80ab", "708094e82d0fb717", "1142c28992c5785a", "8d75187936424975", "eeb13488462d8265",
            "615e9eb5a0ce6112", "84cd33c12faf1ee9", "79522826b82e2357", "57c4e98305187a65", "50adcc54e76f514f", "aecaf91452fbced6",
            "fdf86158c27ea9c5", "1ab574b800ae3f33", "980dcf2dee1115de", "397603eb0b9a70db", "57594e6561e67799", "6f0c8228ae39fec7",
            "ed0759093970efb8", "08cbe6b914526e52", "60ca9b148afb83d3", "6cd2f28464875878", "df345795462be881", "c22ce43f2ce18c4d",
            "aa532a7bdde1fa29", "39e4ffe2df7051ac", "dc04f3374f8a7b29", "9e7f044e5ea4b4c6", "b9bc23ed9923ba10", "ba95a09e3c1179e9",
            "3a7aa307d41fa681", "65c12b9a21a50f8b", "bd6f4ce453778cc8", "75d5e188799a6ed6", "a5968beb4530ae41", "c53faefff1574e25",
            "a7024b689d696867", "ce1edf284e1fb775", "d60f8f8050b4a2b0", "f013b917b50c4490", "3c6b67f899924011", "b99cece497c4c4c8",
            "36725f86d8b3f825", "5eb05d7d7ee4e8b9", "55f6fb6270a03b02", "98abc18034c504e8", "066c614ed0e11a20", "3b69662e3a8fd4f4",
            "88ba5e15ba53ce49", "aa076918af954350", "aa93c682a524a2e3", "77b1aa6d48e9c6a0", "d63c23a087cc8ed6", "e7027f0dddf96b00",
            "f7272aa88e0f7405", "843810914341ad3f", "fbd10bf39c75ea41", "8a7bf5d8a2054199", "1e1bb98be1c23301", "411e8870311e66a2",
            "b6bf322309c04bc9", "bafe6ad25a178b46", "199f790864a89442", "06430133948068ce", "3fd1e549647b36ed", "aac70f6bdede811e",
            "7eb22fb951c2056b", "db82b41d0c25bda2", "323ae60d62828f7b", "715e10d364ced485", "8c1cbdcad5b68609", "03cbe1a358a03b84",
            "ca685c3a5d8b2814", "1c9f2745a04d9df9", "396ab74a57cc83d6", "ca8666283ae70e41", "a2d342bbb2580922", "3eeb662d3ac85555",
            "788fe1ab190b57d4", "bfe13b6c1b157fc6", "09aa20ff9aa6d833", "07bff86fe92896af", "40856f64306193c8", "baadb0380047e568",
            "746dbaddc514419c", "937083ce5df47b14", "1a699000f7125d47", "5caef93d2e9d46ce", "3d52d3823c48cb62", "ad08c019d38f8d0c",
            "a018943da7e9a020", "f05cb6d25b72e99b", "09e86f216403b9ec", "3026e6b6e448e27d", "fa2356d144047740", "b0a18d35c0398732",
            "bc87a633f4d31c7b", "7fe5f0d77d277e3b", "ab91d3bb7a98e653", "421733a6cab4a30c", "0408feaf373d0b10", "f5231d22c410c558",
            "498a6073bd29ed05", "234d155aebd384e9", "d8055dd78664eb78", "62f1d4e0673b11bb", "89ef7de22f1c38a1", "4ddba4382e1234e2",
            "4b721467b917ba79", "36f028709d6e68eb", "83299f6896cc9be8", "d85e8a2a976069d1", "9006bae0ba698615", "923c596a0ba1efff",
            "82830f44aec6d4c0", "3dd7eaf50bfdedf6", "fc12558f67f0100f", "f228a03a786547ae", "299c2721f99574e9", "684768e1100be365",
            "1c8b60f4d323a695", "27fd31a9006128fc", "d6aa725d22d0942b", "bb992bfb3228317f", "348b0de8e53267e8", "a126fb0e7d82aecd",
            "1f126ae9700ad096", "9786bffa8010f799", "0da56769792adc3d", "7d22846c37ca4f89", "36c6c4da1aeed083", "214526c9e78184e2",
            "b30f1f0b4090a5f0", "9105e8979efda7c9", "59d168920a868107", "26cbc036141ee631", "3580f22a71b74c41", "31329d0263bd5143",
            "e5a50e4fe2407129", "bc080ff25a2eade4", "3102d16519d26de7", "8a1096071cf69296", "fdefe6eb83b9ef2f", "713a6dc5f22b1ced",
            "7ce7d2b4e6d4d22d", "7d4d208ef53397e0", "b05b93e675b7ae28", "4bd454ddfc5323ac", "22d5bd786a9ad838", "370cd8428786e7de",
            "716080d859d65249", "644f065b0bebf71f", "030ccb7b69264938", "fdc6a9781376bbdc", "cf4f2704a66db487", "ba83af46e83de38e",
            "bbbd02bdfa922b75", "b9e2d33bd25e741b", "c5353f4dfab46e30", "111b49cff58a78a8", "5e67137befda0cea", "2f77e5ebb978f62f",
            "e781768e194eb19d", "e10796d96000da91", "9dbe8d08918505fe", "f1ee3d9b06be3fd1", "a125002dda3f4274", "24ec25d57524c889",
            "c253934add643e7b", "09e52bbb099d93a4", "8502d6cca9682dfa", "6654c3757aaaf95c", "ad342b1dd6be92ff", "de4f2d8d68e68651",
            "50e82ef16f04c5eb", "27d608b32230764f", "13ee992c849f8dda", "c196473612a51c74", "0fa677cfe3a3d5b1", "a04a4e0fdc39708f",
            "01b614691a0a9cf3", "7a0cc04a27ab9d9f", "d9283fa2b6d1fa25", "9887c897b0a1ca27", "f02e2958c900b5d9", "fd54560b989a6ffe",
            "00e97b033e7ef633", "2a1c7c63ae9308aa", "795234f9d6c08b5d", "8996a200094cabe6", "53baf2110fa81f29", "e9afcc451de58169",
            "556d41d1c3380eab", "6ecd5ad612521363", "1c35194476cce280", "0d2414a0269d267d", "34cc7a3c357a9ffa", "6f1a769df95d90d8",
            "a4f79456c4111edb", "689ca487efaae916", "637d23d91022322e", "c2a4fb081e58021e", "79d678006446fc3c", "91b656622eb91b5f",
            "bb4fbb59be988943", "fe06a365835ce1ed", "ca550bd8863456fc", "1e2ebfd0fadf9e43", "c23cda40720f6748", "2c4d99b94d84cd5a",
            "9073256d8f038021", "4b056823134dcf8e", "f7447e832646a9fd", "eadd5eba3f4cca6b", "26f88433f76157ad", "1504bf42a9314286",
            "6b9a791fbc5684fb", "599adea17ac1690f", "061d3b104bd55f9f", "61e37f2d02404197", "7694b5cb41769bc0", "c886b25b6153f881",
            "6b3d83778f0da628", "78d9d819b1f685ab", "433823b9797cce3a", "38bd35b74927693c", "7fac715128fd38b7", "21959155985642c5",
            "5055bbddb8e1fba5", "89ba2e7fc7445850", "d9f49e0e78b24e9f", "732bfbaf6de31399", "720496ff24fd0a91", "c1ff03ef17ff9790",
            "eea76be17b355c0d", "ea9c4bf627d27b08", "a3499baa8d0e9dba", "65ad4555d8fa1283", "526942d298f432a2", "b3d230f103d219f7",
            "9ede8169389a3407", "8921b225850257b7", "57feb63425524bad", "db9ce633b7c9f1ac", "b427b539a8cbcd5b", "576d9a53ffa3943b",
            "955caa3fae5b8102", "8a3623738942aa29", "e44d5e1d035917c2", "990cdadd33fffe7d", "dd23b106998f428f", "3b0a9609f2351d4e",
            "a4761284ddffb2ac", "25b649130858dcbd", "3a404f0ab1c11d28", "228366df16aed662", "7caceb87d4af0b4b", "5b90e2c3b06a5857",
            "df4d80a35b88ec37", "4dc0a754c007b3f3", "cf2c21dece3680c9", "c5ddeea7346c889d", "9eaa7758387eb16d", "4f9f33bd7430f1ac",
            "1dd0ede728e2261f", "f77756e4f3d50ebb", "79b5a47f7192e751", "eda8422c5fff02be", "d5344bb1066c73da", "fa3c73e5a342cb84",
            "2c202a2f04aef54c", "9b969aedaaf4740d", "96c566948d5a1a51", "6677a9ec0464583b", "b521dab2a0040757", "1abf1ac024420c32",
            "9adef5b8b4fdd801", "94e4b3cc8d40efe5", "3a8449e623534435", "a9b08b83b78add65", "6db53e3870f21078", "f68e124d79dcecca",
            "3bc8fc4d3ad4b3bb", "a51dfa928aab6e7f", "f553e99b31e1cbe4", "151ef5a69ec30f11", "0f1f40303bd2eac7", "3ff71acca658bc69",
            "c6042e928d4fbbc5", "ace604adf48abdb1", "e6e07116fd20c09f", "069c8342b5657897", "49a7e84a0786075c", "568e5b70e61529f1",
            "adb4e5572f8d2a06", "ab132b452ca15f08", "b2e98c9f0924adeb", "80d953f5b9fa0811", "1a294b5afec836d1", "675c026f06d7b271",
            "934248b6e419be1b", "ada412ae79e7e16a", "dc89e23ad093550c", "d498445d32f66491", "a12b9c921a993274", "43a562c9b8b496fe",
            "a49b15d433a55d7b", "6cee621a22d25d31", "ce4b9b747be85493", "ce241cef6c0c2dcc", "4d9dc722bd2ea158", "7308a50955a69241",
            "77ed916319268eab", "ddd2d77b4d4ece7d", "22533e70bc916825", "ddd7a7f2a69fbf49", "5364a7207c3c3b06", "28528a452a814f97",
            "d095515b10b2ea49", "7df99c5cdfc226ab", "9acf026d5e78e37b", "9e5da00e85487283", "3f779696ae0a6eeb", "9811fb16058b31c5",
            "32a6b14bd62df5bb", "d12810d15c7608ff", "f1a4b7a85acb0034", "bfb4dbb2c3a09656", "8470033b7c923f0c", "bb4c81446108ba5b",
            "f92f4a163c0bfaba", "1c88a1074ddbde6e", "f16422f852d931b9", "24c9f2350cac1c58", "c09d850dcbb1f008", "c578cee61094ed9e",
            "973ad24c382ca80a", "9c1312e0eccf818c", "08c737ca053bec48", "a6f0f13facb9eceb", "e50e796202904b5f", "1f37e36fb8ef6a7a",
            "f9f4990d3724f71f", "fa0753a0b680c601", "67308daffd262e8a", "612a4e037e76361a", "73f9012272368a29", "e996b78b8b128a67",
            "a3f9ece0054a5793", "f74d3e01b83932d8", "06f781b6734490f5", "c37ab7cba85dbc3d", "49a75e1845949324", "545a96441cba6671",
            "f5c7b4232552422e", "cefc6d4a7e64865c", "0113a2558ca78a6e", "550d3e12acd03238", "9d6db6445ece552d", "6da9fdcdbf7a6971",
            "bed746c661834271", "cbec55a46dbc0dff", "8351d89fceefbec8", "0eff380c4af5122d", "a118d5c468e75648", "650e856f609c2155",
            "1f99da7b1b94323c", "61c3967137067f6c", "7c09fc92d309a7fc", "28acf936677389ee", "72b1e8ba61a0f5c9", "4e02cdf88a458263",
            "0381c597d25567ac", "09194df0f55a0252", "77d0214ec2c37145", "c7341248f19102a6", "9be5fb3a8c7d1e16", "ba6210a21fee9b75",
            "03be0bad3a19b798", "71dcbe676a9b4f0c", "61fa6740f675171e", "9b28f79c9538e236", "b7b2832a2be511a1", "1e0853df8a8728fc",
            "1b0d4c848f4db38a", "e22e7434edbdfde6", "20d948eabe113e0d", "6e19df5c24a7e626", "6fe1ff299e3f1c5f", "2e00bd68415e1456",
            "1b4e21b0e880d625", "c0b333eb0f2803ab", "4b772432da157618", "223248d2ceafa477", "24d8d3155ac1ad32", "1141d98d098cff85",
            "fa93d2a3ca5fce38", "21816dbfacb98927", "60041040b33e0328", "2c0b903137cd1577", "79f96e535c0fc324", "ab1b2eb3e796b956",
            "174fe1fc4861715e", "0c2d8fc372663b0a", "1c3e849a634590ec", "cf2efac4d427a98a", "a203d0c483745a55", "ba41ecb1087a5cda",
            "b546de7f84f8bbc4", "ad507187b91d5ef6", "5c86de868981c4fd", "e7c9889009b02e22", "c9c1169c7ded820c", "a47c0bd47a684833",
            "c6c45f868e1b3e08", "2f314114cc58308e", "e8569c20ba659468", "295c8d27073c7666", "53defc673abff194", "6fb4e9f4ec5ea3ff",
            "ac7a71903fbc4a67", "dd36949560f7d633", "7989b40f144fd94f", "712f9313cbbd307f", "fd902ab244fc7713", "e960cf8c21c9537e",
            "1d49bc7360fd15b1", "91800b7e08d1533f", "b10570de43320246", "c04333013d21aab7", "d6237fdc73d111dc", "5506973cc6d0a45c",
            "9e6c728a84e72cd5", "d59336aa0df6e594", "60384a5c18824d7c", "166a8ad87e87ef22", "f32b491208929b70", "5090acfc788ee11c",
            "ae4eb71c4ea81833", "8f0fca4acb517376", "8a82a01bf5502015", "e14420b4ffe0123f", "0b59532f88be661c", "852e8cbbfc02560f",
            "8982aa57992fe576", "bf735052374f427d", "2306a5c33974018d", "9aa13afe24c1cb10", "4dc0ad38b045da92", "587a4abb2ff44104",
            "c30f51df62453d05", "77f03c04fceaca12", "0324bd1700d8fd83", "7b1b6a2665392413", "dae25d48ae5afa4a", "911eba93e115d8e7",
            "650da701512144ef", "ab25a538193ffbac", "ab29f38e2a7f95b1", "bdf4cf585db5d6e2", "e2d6f4bb7812fe13", "6c623ed81f58feba",
            "92416621a008518c", "74a3aae4a569f4e0", "666e753c827e35eb", "1a9eb2ba15b6bc30", "033dac6cf190058e", "3c690149792464ec",
            "7e75c21ba2762df7", "ca147c9327fef183", "01a99b3cbe499d3a", "4e0c2e262b76861a", "e3229ca992aabec4", "eb1325467be2125c",
            "1eef181fb2485c94", "5df610d00413468e", "28ff7c4e32519e88", "1886def38854b256", "7cadc54a1dee48f1", "4c0d6f446b69ded3",
            "218ce5ff5415e723", "c5230f2c1cfb21b1", "ea595a84ebaa2687", "799eea267d03ecea", "849f6529186564f8", "408613b997d0b523",
            "5e0e38af4fd50f3a", "ab718d012d6b4612", "455e3e4c99e65aa6", "03ad3debd220b557", "4117e23cbd14012c", "8af1d44377ab1e95",
            "a909e3a4ddc1d6a6", "fccd03739b9b365f", "135b5000c6f5bcae", "61715b7bd55a1f81", "72e9c5682ffb9573", "aab264766cef300b",
            "ec0b79760a0ea9ef", "75e70b228c8fd147", "6e9f668f714fd2ea", "ec79aa43b2686f2e", "9a0d6a0eec8e487a", "d70fb83ba27b5696",
            "fdf9690c33d21719", "9bab7fb668313e12", "f0bacc08ee42ff4e", "1503d356c6c4795b", "698e4855838048d1", "56f40704df9a8ab0",
            "2d1295b0a2430c23", "29aa2cb35822ac59", "158a595301e4cf27", "4fb80ce01a7ae612", "fa8b453636a697e5", "e7b73a2e8a202a94",
            "710e609b2799260f", "bc14564fb08502a4", "48f4ef8cdcfde72a", "6ea80532cd114731", "096298d48879981b", "a2015826087fb84e",
            "0b778fb7cb065aa1", "d5b036a5efc788a5", "c06612668ed70d87", "44afd3ebbe65b77b", "990d2f06444c1186", "1abf16d3a963653e",
            "039d6620481cd47a", "62782e2d48edfb8c", "2e2a99d3411de02f", "e27ebed8ac7e96e8", "88d541034c270fb6", "261d67eae3da552a",
            "5dd4bcd3211d89e4", "4369937a679c4614", "9fae28e866d05fda", "2d0a1cc2517fc08a", "9815f6971d1bccca", "97d2cc1b74b63cc9",
            "09adeec6cfe0c54d", "8a0d8a858b4f61a2", "e0b0c4ecfeeafb39", "5de03452274f6303", "6986c2b07360472f", "b940784f2e22525b",
            "3c94d37383fc57b7", "3b735c7430ca06aa", "a20bf5f342687c2f", "6377e8f55c01d8c6", "4135af73ae87aa66", "ee972ff0af5d7444",
            "95d912d922ddcae3", "26758ea8f802bd21", "c97170f83fa26f36", "4e3c11fd0b12c98b", "b1c927cd168233dd", "cc7407d1b70269b0",
            "ac71b9740cc20fb4", "0cc478da23c689a5", "44e6dbb40ed06bd8", "9bf4c11b76e6fd9e", "57db592baca015bf", "8a3007d04a805437",
            "a4a866862a757878", "80c558d0c880eb28", "3efb56315a3d0b09", "af45d17c61c2bad1", "dafd5435edfca554", "dab4e063342e4231",
            "7dceb8031acd677d", "ee837610f29ddce0", "9e3ff3db29218c0c", "2710643a72c97438", "3bd64356052aa1f2", "452cb759ffc4ddde",
            "67bf1fc836dfb2da", "2b304e104f8cb9dc", "33836a83a891c58f", "1a049f7acff291d6", "88d7f506661b747e", "43f024fe0610a27e",
            "25b38d27fff2dc2b", "3a741c49b19aa6ed", "b8d206711206a177", "8000f46625de5dd9", "db5d759bd6b24fe2", "a28eb66935421794",
            "cafa53aaa766869c", "6f4296cc9d20c3a7", "1d73df3229d887bf", "3d358cede193bb30", "3220f8075085898f", "f76633b67c49f312",
            "7b305d078ae40c54", "144f6a39f4ebecb5", "337cc0c18e2d79a3", "8072f4c104dcd823", "617606b8d4818c80", "fa7202e48c62cbdf",
            "66429f56759456b9", "17d5eb8df33f65a0", "70147f382a8bab9e", "fc69b92a349247fd", "0a8bc10d23386bd8", "2b59437ecff3dce3",
            "d90c1c6b373edf24", "fdc5e10fffba954c", "080e20cd7926b4e2", "caf341cf87db1f49", "678d1597af3e6d48", "df7fc21da930b043",
            "c3e13d079f1b1743", "0313d28bb664302d", "10a13e3cc69cd134", "a3e417f43c1ab7dc", "68f83ff3764f5ad1", "fccb3c4e63f97b07",
            "77078eec8363a369", "2e94f37a36a10e78", "c3bb327b0c726137", "305921aa2fd3f454", "497f03151ae41c4b", "d87b4221b5b1cdd8",
            "7aecdf88d51111bc", "a758811349e65bbb", "01fd3581d095db3d", "1509872e4459b71f", "76e485297f479fc5", "d29a13c6ddd543af",
            "9e511d4b8883e488", "a68caf6a0c1421ad", "dec42ac6ede74e5e", "e86f50a4accaa646", "5e98636e1988eb02", "5f64369f99c476ed",
            "d0c1221744348dc9", "7de42b2c10e60a7a", "cc60a78890687a30", "cc2c7fd97097d82e", "99f30d45a4f0a385", "ebe3d63cfc8a6132",
            "19f8f9639f975cd7", "10c0500d462b25df", "aa093554f6d70386", "cf2dfdfe9e5029b3", "0ed6625a9485cf57", "ec09995af19c85ce",
            "8c74d67d1a1fa369", "93c14393b09e164e", "65ad40d1ff797433", "65abadf5b88e5af2", "a014ca210ef0bc6f", "c51934b67a90e1b2",
            "73bb915c359291c9", "946b23baef105b94", "9f0752a56ec01523", "c0ce1b925e7b55fe", "d7c82df1fe04914e", "e18ed6a0088cf4c3",
            "f52baad0bb63a7c8", "66de6ee6e9fba694", "0c7e7ecb8306b888", "a7eba551c7fa80b0", "f685d04b0d5f3ebc", "da779638c2e58314",
            "c6135bdba529910c", "9e6fe95f93bc58e4", "f74d0671a35e87ed", "3c584672fc215148", "11245f70e46e7194", "67e6e325605b89cb",
            "710b846b66672be6", "4a21e55cfa9efc01", "d3ada1f40d4b9300", "aa4488c3a5214cd1", "36914705e8ea2cea", "92b745c76f49352b",
            "91133cb92a05145f", "5685103c757cd415", "857b9141d86a6934", "3056f29137cf0852", "d996ca51d2b1dde5", "0fc67700f59b4f08",
            "c37328559fcdc3cb", "c447fa3c3090bc58", "1bee7264e1fcdfa6", "2ba7bdb3c11acc39", "0881ca5ec5d9eaeb", "74fd627717c69b55",
            "ec65465ed54603b1", "cbc949dda705e6e0", "8bc94241d62c99ec", "88b4f894a477aee8", "7855d21110656ec8", "8958b233ca8f21ad",
            "fbbd38c759d9b176", "5f01bd81c984ce47", "0f3aeb060666cb61", "f4bd6803823ee70f", "62c49b4c47d05a97", "7485f4e64689b1d4",
            "d87250a084eedd9a", "d4a523a026ca7111", "d9df067d38ea0da0", "0a57c5ae37095f61", "8f304d062c58a9ae", "09671df9dda2a443",
            "84d6ac6430873c89", "8c4abf438c3297a1", "3fcaef669a468245", "35bbe107164f6c21", "27036a1de367bd72", "e91b9704046a734f",
            "501ffbd7336b2f6a", "1e34369d27cd0dae", "7dfc2a9889402dc2", "25c1732a1ac82517", "2285790995e706a0", "df31f86101d60da0",
            "285de82d471ac265", "27afa904df5bfbff", "0db09f65f45caf72", "955ee6b4de0f0de7", "aeebb964ec8f2da6", "6bd67241db656c7d",
            "6357f94a8bbdae8a", "a441a9ea7d0c9a23", "bc73281912d9d189", "27fa51b3884f4ec2", "4d30fcbeff4a7696", "cf70a976156694c7",
            "157f13c9c6c9a859", "657ab72851d5af1d", "ac42615c16ebbb0b", "fc9670de33a1f89e", "fa68ce9f1367067e", "3d57a76222f69af3",
            "6eae8fa34b110b9c", "3cc266a7419b1e6a", "d4cf0f583c27fae6", "7446cc6f7a0ad70d", "ebf57f2d97bf5d77", "a341a249bda803ee",
            "b8aecbfcc291bed0", "aefc4bf160b0266a", "684cd1abb73416d9", "07230449717901fb", "69a7fb77434a9b74", "7584133a39b2f0a4",
            "6c91a0429869ab80", "74c8040d52c0b28a", "83894a4b71c5b15c", "18bc9c037561f4e7", "e2f59f6549173027", "76997fb85bc697df",
            "f1e643f00552bf34", "6e1b1cb0f3195f49", "b91c115ddba6bebf", "4696f4736c03171c", "8a9f10d12a1aff0d", "fabde88c82be1b78",
            "78a629bab420d6b1", "cc4329fd63b08bf2", "22d89f469b32a615", "a879d1e505286b0c", "c3623eddef89cc09", "805a4d3d5035a6ff",
            "9180b147c587958a", "34d3ed1ca7ad0910", "546f61f2fad4aab7", "d0b791c20948c6ed", "e3b444902e7f522d", "6c99c5b04b2d8d16",
            "e70355be0b230953", "f6d1203526b08539", "83dd91c84fcacf4d", "d96147830a2b0fc3", "f0931b11e580ddb2", "104bcc934662e636",
            "5b4d94996dd43cde", "7b32c7dc8284c139", "0eb6dece0800fbb3", "1ada52b886ad6a60", "b6b22712f6a7692b", "9cb3bbae85418050",
            "984bdde1fe79c33e", "772ee1c1166e5e0e", "fb6cafc8773fa3be", "326987b92b8d73f4", "efd6d6d7b3a6fcc3", "c179eacfbc3798ba",
            "4ed4aa3cefa7e1cd", "efdbd21f520105ed", "a4a2746918894c3b", "bc28fd656df05bb6", "0ca1632f19809e8f", "0dd5fddd86e20437",
            "27297f43c2f0ff28", "2dbcb8c58391848f", "a20558bd10fad2c8", "3c8cad0b464d11b4", "41d94d2977248b45", "dbed50d9b609ecdc",
            "f1cd6f61d7009887", "ef93e09119b0c6c1", "a27095eaf4290b43", "cdf5fc007d9b60db", "18ba54bafe114b16", "7e6c6c779732be7b",
            "31af2738e3397362", "efa63bb927e87ed0", "033026182d19159e", "ca67dc475915361f", "193b46ee46d79e3c", "124383600988a02d",
            "f80413fc59c31ce3", "b91c2ea59c6df14a", "399d3ada93251ff5", "f3a1c71e5667ffdc", "750a3503c76d063e", "535cf621a353dfcc",
            "4e0312c165e062e0", "f95d6d95b0a16efc", "2b332a4e5be443a4", "84b20333a167d4bd", "328909e182894c81", "76bc3bc096a8c7d1",
            "bc8a8dccd3de42de", "6ade01e2c2d49de3", "786fa9f865749ca4", "80b036b598449141", "b463b60c6cf03abb", "ec073f66b5d692c5",
            "7de0a44ed296f130", "b1900b39fa25059c", "63d993ae85da752b", "5c7005eaaa72deb5", "52f586db76672876", "1a511b6e441a31a6",
            "75ce239ad84da661", "4aef9f1be25b0d18", "4939371911f7ae1c", "4bdfacefbf8a5cd4", "de998a8bf4a020d1", "7131ae184cfe06dd",
            "46d2e60dc90e54bf", "aff71f61eab9e4e6", "9495ebc24797dc87", "55e9c207cbb508d1", "1a33e1523c98669b", "4759e9cb09db1c2e",
            "6dda916048c16233", "d034cbbd179fe42f", "ea9dd953ba3a1bba", "b1ffc3e267f931bd", "ba9873f3d9efe704", "61d86086bf844b00",
            "f39beeaa397a530c", "af8f5a076c614265", "6b60d046cdcde889", "e9372cf755345159", "7a1d076005bc0e73", "623364ce16c4713d",
            "6276268a522ef85e", "d596386de5fa30c4", "e4e44a7ad4503679", "6ff9aa03bca7fcdb", "d967aeb3b2e4912d", "73df82d2d2f68d77",
            "89b09bf88234bc9f", "002eb26a7b6ef67d", "acfb966a700aec5d", "302100ba3c2add48", "402e90d7163fa4c4", "ad64118264ffbbce",
            "b00cb8077ca0d8a1", "c422ba7b139b0bc2", "455e4739bb9d970a", "555e498fbcaf4a6f", "3c98b6ef209659da", "3b327da0b9302904",
            "12d28f9574e10828", "d00b9ad377dcb67a", "1f9ed653ae2e8502", "e9d63dbf31eb5399", "5e94b58dc5cf5c31", "1b6b89186f2e63b9",
            "c1ff6168ba922b14", "446ed7bde1864bd7", "43c9274ad495c0ac", "d643e303d6fbcc8b", "641d1e2522da966b", "ffac7fa41049c006",
            "667797132f7fe914", "6c8e618fb63ed2a9", "1d6ce291e9ae9b8a", "54e2ee1661d52f61", "cc93b65f8e5c12f2", "2040c45c74157a29",
            "858fc19efc8a0478", "8c9e703aeb6520b6", "e4edf80820725519", "adadd8f35f6ed317", "cd39852dd7718bc4", "b07fcc6ad348ee37",
            "b68e2637b4b57afd", "978c915b2c1eef32", "88693cc406ba93c5", "ae30816015f3ae11", "bf0636e34727dcff", "b3a5ea3d783cc4a1",
            "c43a9fc57b62f1ec", "269c51cc384e5fe7", "d5393aa1655d1b67", "4c495579572ac8e0", "5ff42e77873e3b54", "5a97a136135f7faa",
            "57f15073f3d4672e", "26f5b453b73158eb", "8574ab549020ae3a", "d7d182ae80bf9858", "46cace78f1234146", "0f133dde5657c44b",
            "9815e8f5be5db7b2", "10521b1b88aba91f", "559833e235e99fae", "67ce085d47772d02", "e2b51f308b99b6e7", "6a0f152e5bd2de17",
            "f8798922bebc9b8d", "13914841391669b8", "e4810cfd1f678f96", "5e45595c8e9b25d1", "4c4bba98823d6392", "b7c68310d03a7b80",
            "17fe70bd689c4ebb", "784d88784de157a8", "6942b9e8d3afe401", "2ea03394094bb212", "4fa04e92de2af022", "00242b3762ea3655",
            "ee4775bd6fb8e523", "f8f14aaf12bc29a0", "afdfd7021da7fd51", "7c878d2f411e3de8", "278816d197f2ef58", "87082625838e7bdb",
            "4d0cc176bf18578b", "641e9b8cdd467982", "b9f95813be0c10e5", "cd911ba2e5f88d3e", "9c320beff1375c41", "a5ccb84a3912fbda",
            "64a5e7e35e6e58e5", "35ab68835d843e00", "67782e01b463ac5c", "37b0781ccf9749ab", "1d2eefc6d826381f", "7e1f82569269008c",
            "e6f63aaf63320ec9", "49390918cf423415", "5b1c0fc2567be47c", "dd04bfddfc2415c2", "30897c77ca29db58", "6568d42b4069c293",
            "e3bb957252405d13", "e03edcbfb826a0dd", "a94f6b299fc010c0", "ce3e2eeb1221baff", "bb7d7f0318b607b3", "98f8459cdd8ba2b3",
            "d8ede5adc79dd644", "aebc7d3cb438e25a", "27b9bcdcccf46003", "d0b5212fe8a886e9", "5bef95afcc7cc11d", "e1b688632029b9ca",
            "8d7ff2f610acb4d5", "a17a74c8a26d0dd8", "5f63e77b493e3333", "7d24e051048cfe32", "77c0c639e2fa5278", "8a9cb9188fb9fb6d",
            "6b7bf8ecca6ab71b", "6f42a15bc1b3bada", "3add06b0a8f43b21", "a25095ff493ed0b0", "34d1462530f362cb", "3fe06024d39966bf",
            "2a5b40b1f039e12a", "abfebf3339f019a6", "d7ccccdafbb3a13a", "c1b3af4272200cb6", "e1e6ad76b70351e1", "77d4107ea4175360",
            "8fbb99d543f63ee7", "6b63e0adbbcf7575", "16d2670f6776c3cd", "b0692fbff4f811a1", "210a334a48ecc9a2", "9a6294913591cd6f",
            "040ce3d261b2d719", "024f4ec24a2b8f95", "4783274a07071cf0", "82b96b4d41ebd144", "70132ebd3da4cc9d", "9920d55d9be1aff3",
            "6ebf8b9c3be0d28a", "0f1a57e1f99aab8f", "3188485c74dda916", "977cb8fbe6100358", "c9c0fe91a2ec6b22", "41766c3d88719657",
            "a289911cf808fa09", "2d0302d702256891", "4cfd80540bb4f81c", "e03de79659922929", "df4f2fd7480b90f2", "7503bd975389d303",
            "97dba185dab07845", "1f7e5c1251c30963", "e358f127125beb18", "c65bba3c858f4a7c", "4eab4facfae0fea9", "f2d75e7819c627da",
            "6582cd1e88682eb8", "a974274d65822c45", "be3f2aca9dee47e3", "9b6d660de7aa5a03", "be4196c1160b49cb", "5fa8f647b9d585fd",
            "8f47775e3a2394e0", "85fd34735ab3ac3b", "0269ef18d95a27a9", "04e0e988141046c7", "6646c22dced179f7", "1d9175f1e46117d0",
            "03624ba9b7509626", "7a744b9db038db76", "3824153bd92f996e", "950faaefb02c708d", "b665583c8af2905e", "2820267c38a038f8",
            "5a0ba3269dd58a6f", "eeb47d033850d1dd", "2c9610067d2c28da", "ab4dd728e3b9483e", "74b11fe180ed42b5", "e118a2b9ca1a430f",
            "d6b31ae50fd660eb", "49c07eee7da18a53", "58473745710ad51f", "6d43e3220adf7ee4", "9cb1aeb250773bd5", "571a2dcc5366e3da",
            "e54c0e5debba1dce", "e2eb841bb6a5a33c", "431d9ef4b84c24b0", "2240488fcffe0fb5", "0b2ab02abf57235c", "05a00e90f84e2000",
            "3d6e5574264be7d4", "566aa531e9e604ee", "4cef4478beb4006b", "2c926c3f9bc2279f", "11cfcd857ef8de49", "168c977f6300663a",
            "1f7d93060f485e2a", "52c8b24f32c3699f", "e5f1316e08a02ec4", "1d499d57ad3f61e5", "64c2980b9e3f8014", "84d23493764b3178",
            "735ae2cf67185475", "b6f718bb319a40f4", "1b06be767eea3b62", "46e622f747663146", "58b6554576027b97", "7b2f34cd5ef5247e",
            "7fdb9fb64ddff4a4", "b3a1db643c069412", "6dbfe42545df83be", "bad9de770ce6290f", "d7beaa08c2bd2e06", "a59fd7f01563ed83",
            "45b42f36853a9949", "384305169e682d45", "ff7b2d42ff24b653", "f2aba6ef8cd68fa3", "4b527fd56ccd1129", "9037268589499d97",
            "5ef569c1bfcaeb73", "b39feb1fdcadffb5", "9d9e4ce0fa091067", "4263242b3452e13b", "c552f5674d11fc1f", "913c837b45f3bec2",
            "b2faa3b34e157415", "ef19e8a4479bfe26", "73e19861722873e6", "a829109f55e0416e", "06ab4f8776426cee", "05b2517e1642f064",
            "d71f3a5325ea9fa9", "9cd88395754f0555", "a75e67b1aa72a919", "e0f4bdb49fef1c71", "c30519798ef090ab", "295f48548a76b616",
            "d6048f695e8ccd59", "d1944f024a118c82", "bea817dcdcbf1d91", "9c1c05608eaa05d4", "a4daa9447be96993", "48bcecdc64823ffb",
            "3594a0b5f7a6f970", "cad50581eb7490d6", "8879ac40b9cc82b0", "512e854ea006e55c", "06661b1c97deb44a", "c2d55c7a11472bdb",
            "11ae84686bfc5814", "a19026bd38de72b9", "5965e135286a804b", "c28fe3e71fbdb12c", "698d956cd9bcb143", "7e931a806182cd9b",
            "0e7f2fdad449b390", "ee9bd8185ba168b7", "a2447dbffc83c85d", "91ef4cd3562b9be9", "a37286407f0b4770", "c27c253a0ae11e5b",
            "4ef8894ac6333cd1", "b26bd3c091a2ca64", "3a9bcdc695bf49e1", "4f3c439480398002", "298b37c18073657c", "06ae4ad1edb971aa",
            "c35003cdae1fdc97", "346161d39440d7fe", "ad0542fbda96978c", "5ba84ebd292967be", "de6c2cd67b48f788", "4f22a0fca5ce91b6",
            "e70891f2e0ad1c3e", "46fa9a7a5e5e96b4", "fadc25a28469644e", "a7834c09739e5570", "11a112e6a4336bae", "161cf44f33445ef2",
            "acb827b79cb935e0", "0e2bf76fca50f476", "a73a313d7fb15540", "d20c26b55327e5d6", "9f05876fcbfce5d8", "1ce72301d650d5ca",
            "6ff37f749e43cd2c", "c56c7cd2c9a94201", "49e654bcb32dc11d", "e03168c5f693937f", "35835041703cc213", "f38b9c0cb84b41b6",
            "29b615792a9122e5", "beb4e58788a35a3a", "e2757abca49ee0f5", "2ada03b8b6019d59", "e0988f3a3e95dcce", "1b6313db3344d99a",
            "af749705cfe472e8", "4e6f4ae64b141d3a", "63f4f7b1a40da323", "fa3969230d59d4c0", "f092eb7ced468594", "45646f2f01e1ca44",
            "996ce134fe54a475", "823d83169e05ece2", "e74e01fd113de822", "6d691aaf58bbfd50", "3faa788a20369705", "dfe3c5f6357f301d",
            "91cbf9da90219320", "f99c6befddf36df9", "1f001be45119a758", "ebe72f5489757682", "ab3abb13a43b5a8f", "81c92ee1391c0b7e",
            "0a2d39ba688cb60a", "d38a53b563b4391a", "83f4ecd8f7a86528", "66b7090a591e546a", "3c363a5ab191e99f", "c590467645531402",
            "51b5a11ecb83d153", "7102f0c6189bc61d", "02be681f1f3deb3c", "6f7508cdc2e4c4d3", "49010249507d4291", "85bf9f13a14ca27a",
            "79090b458c017e5e", "c6c3773fb9df6c6f", "b50d66372ba6bd4f", "bf49c4ba140202b7", "6eee15e592127a8d", "dc1805fdbe395556",
            "dab5adae3ad40b98", "0fe86a233ef0a848", "90945ab949154598", "fc66c0b4068daddf", "ef79ecfb727ca1bc", "f7425a9427db217a",
            "dfb14fbc088abe61", "f5add189c6a5db45", "7ac3922c28c8afa3", "d3292b94fc574993", "edc45e367d98276e", "2dcfaa3ba6724702",
            "de18357666888d33", "6c8e78f01b4925f4", "32659d7cc9b6fe1d", "e060c84fc7e419c4", "61a938036768b11e", "6c659b76e7b20707",
            "0ac1600a226740db", "723744cf9e012218", "ecbaa374074943e9", "ef1eb0102b7ca967", "5b56f82f1435ec4e", "6fb8a39719cc8341",
            "faf132ee15e48b2a", "c3da12fd2303686b", "2a2a4715cd330963", "1c22b21698dcd8c5", "307a85f0378760cd", "04b249894c55cf92",
            "6d9fc672c1b01d7f", "16cf025f186daa45", "4a577229f3975290", "bc4f5c28f8d4f9dd", "84e9cce981dbb7d9", "acab501df99b9961",
            "89927b3622033141", "1e52a0ba3f7f5aec", "9a08a061a31daf5a", "45365537de263a00", "f9c5c437ca13c14d", "12765c45b164c826",
            "63f63c1e41662be2", "d26d6c8aa949ea71", "d0972f1c4248dc2a", "592161a230b2a223", "364a0c9bb7503c9e", "83fa1628bcbff443",
            "b86ac00640ec5e94", "2e009d71e034bcac", "82f293efc131c6e3", "6c10777e618372ef", "97e6aa9a3dfe196d", "c80adef47da8c86d",
            "8bad5d7cff3fbdea", "29a81e81f59befde", "38e5fd7b39986fe3", "7747e79e15f4e7cb", "d38dbdd63a16ee7c", "4f3434599466b273",
            "452fed2714c5f446", "bc1f1ebece269aa8", "52f0f77ac11a5b80", "200d905ff7386094", "18af5383baa53e28", "df2e4198e450a843",
            "805d86bd1b19697f", "7f2c5f7c1f36ba04", "10eab1b5aa3117cc", "196d0049c2abe382", "d4b8d667aaeea0d7", "c1be577b51adc566",
            "009744d44d69f743", "9d224c3d0d0222fa", "19b376f206189f5a", "aabbc895487a155f", "87ae60bab9d5034d", "9b7e90933885146a",
            "87cb36ed1c50340a", "b4642d98bd3a3f0c", "a7b11054deaaa799", "10ea500d4b19b97d", "0bf79690b14e6b9b", "e07bd5d9e04ab59b",
            "86ffcedcea6ed4a6", "b04bdc6d337f8b36", "c69f487ef5e36fa2", "8e1b39d0ae0ec493", "79ae6a7242d847a4", "34048dd546e3110e",
            "2714c5ff7f21055e", "5d70aba874427c15", "ca94bdaa6aebff8a", "495ef2eced25a734", "a6923f98a7750146", "b1bfc58a7e3654e0",
            "ff8d77995ebd0be5", "fcf55240c60b4955", "d62df064fd97c432", "7f786ceedc4357f5", "e1b88f52d80855c1", "6ca61f33d32d2a81",
            "c8a0051069588e8b", "03b9c2e74d91508c", "aff5a63e6e85356c", "247c0da1e94a38e5", "ce0b816f9fd6d730", "af8effdb14ca361c",
            "285980d33aa54147", "c31cf4973915b84e", "d81ef917f2a99946", "63ce41eab79811ed", "9257713b84a669ab", "0e673cc6a970c76c",
            "5f6c5b1231cd7e73", "6067e6d6bcd3f34f", "31af58a3bdcb2eb2", "46e7cd30b42c6456", "0363e4268e2401c4", "2ed4dbc827627797",
            "d42ce6a664476b3e", "293523b01e7bf743", "b664fabda3daf5f5", "4de5a68ab34b6366", "376cb18f4deb863e", "0231428bff629db9",
            "1dd643d31d87c6c1", "0ca921434e524d8c", "4def51cee713fc90", "02f3030bedf8c166", "e5ffa48789832032", "ce615891f00f3f1e",
            "ba5d2d925488297d", "d3fe7bb18d0539f3", "68831b3a39735ce4", "0a70a53d44a1d9d4", "a9f228d1fe544cfd", "23b3a5311aac24d4",
            "6922612aa29099a6", "33143231504bd810", "9b4453c82a5dbf0d", "7c6aa78fc0b3077f", "e6a0b6d86aab27e8", "3b642410389bf5ba",
            "7202184295132a3a", "dc3b3bef57dc9a93", "7f4ca72c361da647", "8c03f093d4b48f15", "4b4f8429d6fe013a", "fc294dc68e025ca6",
            "9110a3fc7cfc0ca6", "83eaad9382644865", "f7175b538e21bbc8", "ae8f27155d11113f", "a09c84a939c72e14", "0974ba0bb322233f",
            "f363d0dae34da703", "801433b37a158ab3", "0595e1cb1af98ccd", "d331524298bfd565", "9fb522ff5d0aa70f", "d8ec7957921ae3e5",
            "ee91b42d2b244adc", "969f27a673484e95", "dbc9c4c6647c97a4", "9c69db50abfd6b96", "a8389c582c23b7e5", "68620bd44f2d824d",
            "183b7b9198d43065", "283062663fe253a7", "c82dec15572be17a", "460358f5f9540cf0", "23bb70c205d60c31", "52ad42132cf567e8",
            "68cb05689c1441bc", "d51072ee0dad0e10", "9bb67d167f0219bd", "1ab4cd66ff3b9c81", "64078de1b6090ee8", "131da854561dc2d4",
            "c8ffead823518073", "dafa29641ac50606", "cac2f6b379c6af15", "6b88f9d4daf30bd4", "35bee5c3acff4e55", "308c050809e3ac7a",
            "f06bf247c1d0043b", "c3db4832563841f9", "56412ce4d0046eca", "3e2b057876edbd41", "c906187fb0460b86", "ea9777a60af7c0a8",
            "41f704cc30b18003", "a4b0d3abe7098d80", "a831aafc68297da5", "63b2fdb4a866eb96", "773b52de96a75e15", "9ea01399b9e0efa4",
            "3975ab307fe8c764", "088830c5cddbcb16", "24927ce359d34beb", "a77cb838f613a509", "03c050150ccb5401", "58a0f56a81a42c12",
            "f90e366e769f0876", "f8c65ff9f9196dc9", "184288f92e6470ac", "9eb82da3ceb06e11", "973b6cefaad83e77", "4b030ca327f185a8",
            "29c1865a0b9ff177", "c7a9022caaf4a3ab", "b691abf095e08e80", "2d4a2062ad244038", "afb99a24369c3cc1", "03b7630c28b0aa10",
            "4419a7167c570317", "0669018b69906422", "df0a15d60f30a037", "07d2938233cc896b", "832e29ae9b6930b7", "e0d1ce7e98265eaf",
            "bfe79f3556e30b09", "befc80cfa129cd68", "2766593a5e280791", "1ea8e2f68a04e305", "b2b511922fc447a7", "566f20acf7c6b3ed",
            "dc0245f13e887d51", "03fd1b8d8ed0aad1", "2538518a773f29f2", "b59da5d4e86d85f3", "6c6a0813146a36f0", "6eeed8e6f9d4888f",
            "3669caf970d326f2", "acf6e829aaf3f69a", "3fc4163bc8868491", "f6895abb12ddfa97", "e1fd7e0105543ae5", "6d5e0a54871288d4",
            "6d4a5d147ababb3a", "9269b84961aaec26", "15fbc2b81b5469d4", "7f5d9704c0125ed4", "d774a772e1c1b81a", "67e15679d74d29ce",
            "9ee00cb641410d5d", "ac6b1eab4b0bedb5", "5d536fd166a21525", "fee02989c2b17c08", "bf6e937bc773efb8", "c90413ed90047740",
            "d6b728e46b6fddda", "4208e3d4b33a648b", "52937e2f32a8954b", "7a7f79e6ba84a158", "c930feff60b83914", "943c273215a6a666",
            "82fdd00fde518aa4", "53d656ab4f7f5156", "ec4274b0d046abda", "9962fff8ceeea50e", "ede722b8284810a8", "7aa6b32558436d16",
            "47cef85860af8103", "998bae0e196f703c", "d794d04c439e9f38", "e299191a40b1b961", "8982960af4c4e596", "215a44a5b98068f2",
            "6d58c7bda7eb853e", "da1dbcc38dc18017", "4487ed9f289b384e", "c90a5b7248dad623", "ca4ad392b905561a", "ad6cfa69be445b8e",
            "8e74737baf428313", "f494207499ac9803", "731951096ea74286", "4a988a245b7a1fb5", "b2d5e55dbe62e2cb", "205f16d1c053ce31",
            "bbfddbf92baabb1e", "a8541f59835d1694", "411d63fe33070e5e", "0853c15abd0ffcbc", "6dda3fd31cae75bc", "e1a06a172e33e40e",
            "c47be9bc8d9c8951", "b4a17d26d5d31d0c", "984eee4fb934b612", "77312dbcc5f027dc", "0eddd9f5e8a913f9", "dc817c09c543ad1b",
            "0f3d99ca44a40880", "638d6a3a82e1f476", "b120fc8f6ef4c53f", "146f1504c07291ea", "2d2976f7dded1711", "3f67ac7105de19d3",
            "2ef5fbfad926af92", "6c5f8bd2ad56fb28", "bfa5b70720a4e7b4", "731fe12a17df2a94", "71d385996d872168", "ca7258d4ab4eb513",
            "b0040197d9e0efb0", "1d6b5ac9d9d0c5cd", "beedbec22b663636", "98fc610f799eea86", "963a62956088b584", "dc283708231406b9",
            "75cbbabebdfe3cf1", "88d7ddaf3d270999", "bd9f5fe644884470", "35b0e039435041f5", "b4d9d3d5f979ece8", "fc304d2fa1d053d2",
            "68772032b2fe01be", "265fe1d33bd838e2", "60c589313969b065", "28726c68831f9b58", "cf3f6496997f3f5c", "557b8926417f7ee8",
            "f4ccc3d687d37685", "5708abcbb82dfbb2", "6e4ad3c67fc29e8d", "b5d8ad4ad12fb4fe", "6c53a127090e6825", "5cc839c6db6c0c6e",
            "025b422459a40410", "7347f76bbc0cfe55", "a8fc48a780a5e6b7", "512f3340139a844c", "28de3f92187927a6", "1b001bd6097baa86",
            "2014b72070a57178", "129b493a15d863a0", "363a4dc0acba63db", "d553feaf869ef2d2", "9b34f2fc6940457f", "735e438da2bcf470",
            "843345be3086ee42", "be9c82a793b6ec85", "8f198754064a5180", "38c4fd063bde7d04", "c57b0dcf45ff5fd6", "993cbd9357ed6f90",
            "dda6b8fc2e4b2170", "f65ebbb85ef8faaa", "da56e30a11f26b90", "a85ce187717ca217", "e2c93ee5779d218e", "820eb65e041e272b",
            "1c0eba8e26d736bb", "b709c5efa84140af", "dd72c2b3f9a2a5bb", "a7df89dd91fda591", "0b39a85fd3c3cc89", "cdc1103f0b122f2f",
            "435f187ebc916815", "b703b15ade2a9a13", "9256184b362fdd3e", "822e9366f7cac7b8", "7e1c1690f30761cb", "e02c7fd50e553e4e",
            "92092192f5c031c3", "090cf69c2785875e", "557a3548d64655ea", "47197f561e459f26", "7b17783df8901ded", "8575f907697b007d",
            "98635d6a43d36461", "464af65ab645418c", "6e269421ecf9fa85", "157103f08b0fa73e", "3645514823d7585f", "5cc2141368b060f6",
            "ecbe78391872bb30", "f644144da21cc50c", "bc0c6150945a91c3", "d9ad369e1f6ff74b", "42b2d5549133164f", "9b5d7fe028c739c8",
            "c7fee9011025f4ca", "b215519f75f345a6", "cab2969ab3ce6117", "734dab8e66388d6f", "3932c0800a8de2a8", "352fd40ad5009363",
            "2ba4c6cd1b69a1cc", "75c5b3ec4ae442e7", "895b664b0cc1033e", "5ed6df50a6acb1f6", "70efc221a0defff7", "773ad457a900fe51",
            "78dcc7f6dc6ab438", "a519176c788fea56", "dabbcb1eb607c910", "32489321e94a7db6", "77925b0d9c44d9cb", "de5cdb5c9a8788ec",
            "e073383cac20ddb1", "ff80d21cabbb422c", "4f76453c1f72831e", "16598736f8b56f2b", "86d206713a3496e2", "fbfc270eba1c06ef",
            "3fc3d27e801927fd", "6bb0c0bf678be023", "c966c100a42f666d", "5459e8f627dfa61d", "7d7ee1319387310e", "a7b93244a5f6206b",
            "47bfe1f823bf671b", "21056dd0d561edf1", "de95fd1344d418e2", "7c8b29578b0e8707", "8a6357f969be30c3", "868afd19ff6f9002",
            "bb96521c5cabf68b", "cb102ab1c89d4c4d", "d6fcc744c8263e0f", "739b32908aaef525", "2fe3d7eeb113adf3", "5618d61a99a17318",
            "f55bfae05e7226bf", "90e89fea315f577e", "006792364c777f5c", "38ccd6860180de17", "35e62211d5538a88", "033cc40e628a9207",
            "3805dd2300147ec4", "f6fb22fb18ec20d5", "06682cb5b2681f37", "b3bb556ecb69d0d8", "cc16c293759169c3", "42a86629baafa7ec",
            "72587ff88e9e2f8a", "793a27d1deb8a1f6", "0eece7362845dbeb", "e766ee935c1902a5", "61333f95c0d40bf9", "c559dde5f3cc3a82",
            "6eec49dcec1ab31e", "e39605c3fa2147a5", "c620423f90aa46b3", "ea668ccf1fcc6aed", "98002868639adddd", "516fce98a89d7f26",
            "2e364d1c450b14f7", "cbf8ded35fe62b9d", "59e8e4e4302c5baa", "eead0ae941e49d1f", "76e2b01e878757da", "0aedcc40e5dc5953",
            "3fb8e731ea4ddda0", "037cee448b80e33c", "b2b5e7dbc94e737e", "b17ac6828a442479", "06f653a582950dba", "fe9068e1c4874546",
            "c189d8e3dca3042c", "7c4f961addba4967", "1b6023aed10b3dfe", "c63964ee88ecfdcf", "2a7fe610a561d621", "19653c32b8098d93",
            "5ede616a64adf1e6", "8704cd30ca156738", "40e610ed2f5fa5ef", "6a1dd1045bc8b8fe", "76345175590207f6", "e7c8cd638508c0c2",
            "7a2768b6ddd786c8", "aaef62553db283ae", "27bb6596f8d6cac9", "866aa28b6adac7ad", "46dabd0dc1888b3a", "76e5b65608e414bc",
            "12af067fdca4c3de", "0798233f22c2dd5f", "5e22ed7f05eeaf2b", "19b6ca7d495bfc51", "fce6556a724600b6", "97718da26f4dee40",
            "1f36af2fa05d96e8", "ef36ecbe11e90139", "1d51a1085d4462eb", "366c30d05b0a001a", "8c97483ee15953f9", "4c2105067ac16f97",
            "301e363e79fc44ee", "5863b9f2a0fed748", "382eb45b371e54b3", "92b115096e75d770", "45500e678d85e8da", "f2eea708dbcc6d46",
            "b90b59dc0c9c52a8", "180ff44736ef954f", "5eeb9271ba0628e1", "b0861ea78f7044ed", "708678fda671390a", "fd23b4cc35ea3118",
            "9fbefdc308cfca79", "d798ff3018210ace", "4fcc5c58b565cc22", "8415b3e048177d42", "b301eefb6ea1e30c", "74115c6fe23beb40",
            "cf5560b492273dbb", "68756cb68411cef9", "847ba8a861b8b15b", "9912962d1b0cae65", "c0d09aaf82a08577", "d81f234f42dba047",
            "34436106ed1bd66b", "0d9ccac59cbae3c5", "f1fffa237eb19ea8", "4874737230618a7f", "517831c8b4ad4cdc", "bbe241daf7ef7296",
            "9bbb57f7ff8a0fc3", "e9fda4642901b0da", "220b614577c0188f", "3adf7b76fe0b6dbf", "5f625f156af111da", "382b3c6e01c65940",
            "440aa96f1c7e8f96", "84b8b2f029ffc92a", "250730c9793528d9", "6a427e6ee38fb360", "23e32a617ed4c102", "d268aeab50d0a846",
            "5ff989eef31d9224", "128ca15c53d08b5d", "61efc8586f1b8d5c", "507cebd778db2a4b", "05f5b99abf6ffc23", "afb31fda78c787cb",
            "2c646c497d946292", "62ea993746bcd576", "2a300e21d985235c", "b178691019689aad", "25869105eb2c1506", "c59676d1450af06c",
            "5b5fe0d06fc2a2d3", "0a1caa09a62b5fae", "f07c57cb0e9ec77f", "4c39b22372bb8e0b", "dc67d67fc013b274", "f62d7122206de398",
            "89a9c0cc10b00ced", "0e44a9cfa30a13c7", "7df626208695925f", "f048df19fa1a244f", "2451d821d4dc585a", "30ea7ea6e2e3338a",
            "371ad62a9f9668d8", "4e5702924a6bc710", "4b26d3feb827a19a", "784e8255c1812b11", "294c908fddf343a7", "fc0562fa5f8421d0",
            "4905d91dae0971d5", "5b0667eb45dd0038", "523282adbc5ee03a", "8a990e01fb4b4a39", "3005bef47cbf158d", "f278294269b4b283",
            "dcd77da060a2b35a", "aa60a67d27b6c0a0", "a4d530b53e0a7371", "b9983040855bf35d", "a0c8ce042d18d0f0", "4b81081457df394b",
            "cfb4b1df243680e5", "e327897e4c4074ae", "6bf4c242e23b09bd", "152e859adce6d411", "2d65bc050dfaa71b", "f3e8047144ae86c7",
            "ae45d4cfb18bb6ce", "87d2a8c549248fe3", "ffcad024d072ad96", "b329da7f67d9be6e", "d3b57e93a81b4cb7", "f6a4bf7050ebc29d",
            "5d63da50ddd19024", "a6ea178e8bf26800", "6374f07c00530c29", "4926b00f73b7c0ed", "bb05d60aa8c3e459", "0cb9cfef28ee608d",
            "f3f52a024662615d", "6199d2e2a985e7f2", "721da053d1d72d56", "b76a850c45fa0f03", "393aa92de7d41b7c", "4ded5c8abbbfae0f",
            "ae494949d5d94f5f", "806c9d4c357bf9f7", "3f403267c40327f8", "f61526bd212f7a88", "0b573219b0cb71ee", "353d82f15b4325c0",
            "e65f27512c3e5da3", "ee3251232a729ffd", "6be194aeb2473ec3", "ee83f5064173296f", "4c50c34b2e9e260c", "af9b3e28ffc135ba",
            "76216b633978009e", "0e22d0ba37085c84", "52646f7c649fc08b", "61e42f14afc6c03f", "b65226f3e45cc4b4", "3f25c39d1e2e3d31",
            "58bd6567f75ae92a", "b56e472a31ad8dbc", "52f5fda8c0507c10", "5ecb8646b2021ccb", "6bb4f5a7721ad28e", "368dae1f7c115d60",
            "ad07948d1318f4bb", "18c3b25c3414dcf4", "4be53b874e0b448f", "b4653b83e7700f6a", "a0683e93bdf2e26c", "6522c46844a063d4",
            "d126a61ab9a6c8bc", "252e82457fe5bfae", "f6656b0c6bc1bc0c", "167dee580080cbd6", "3dd9b4affcb67948", "24b8c143f8d16335",
            "3cf4a6cc53558c86", "cbf96c2b744b48e1", "84f9c2c49294a132", "38920bfb4dc36ddf", "9bbfe88d0823bf8c", "49f4d426556b9b9f",
            "9101b5a3a0fc2d30", "7ae1a47224538cd3", "70cbd6168cc91722", "1f78af7adf6de88c", "6eef915c449d0e7c", "a03a388a87d01a42",
            "1579421d49d1d816", "46824d8b39a3a5f3", "57cc952823190e4d", "e459fada33f457f0", "fced292575e54413", "a92cbca8cb322f45",
            "14417d2a3c8f4346", "99ce5c3ff929a2cd", "8b776bd9a337696f", "9e92c6c3e6e21b63", "33dd485ccc120901", "c056f9c97221199f",
            "55696a0bbc699003", "f2f8e1f027a60c76", "858edba7d37644e5", "71cbfdf21c78299c", "e0e46737150b75e5", "9cee6a81e74c2b2c",
            "689ec7d7577c7d12", "c9b2f4fd387a793d", "8ef31aca2304b63d", "3d8ea57b26ec6e93", "40832824deec288f", "820c03d27bceaab0",
            "1515d9bd3b4f17c0", "bea52e8a50be57c2", "72463133e685656b", "eec98a4515807c2e", "2e64c3412b093254", "0c90063a338d3998",
            "01bba30cd8554deb", "7a25c9112f6166f1", "2a572a1450bea8ee", "509b270b7c8a9c90", "a0e7ccbd324ac18e", "5e5e1058a0b5aaea",
            "44f46bf609091cee", "1cb1946e5b24973c", "bd6d6213b9ecc116", "6aad61e4dbe35239", "2fa758be1146c483", "c8587cddf69fa6b3",
            "c8783ab3b9658086", "04f0d3b5fe9ea29c", "991235967164e354", "289d06ca4a870e90", "4de7df2fe4a52848", "140e2c46c15666c5",
            "448c68fed6dcf9ca", "e92b0c87c2277954", "892abd62c588bf04", "e89a24cac78ae729", "1d31e1474e74e5b4", "0a1bdf68e8fed8cb",
            "9891ff6eab641b73", "3bc43a24728f8d5f", "323bdfc9e57ad8d3", "b332998977638722", "17dde983de06f0a3", "ef744944fd1c2051",
            "c80073ca62064665", "a5611c2194e344fc", "b7e07666649a4ad3", "b97f647f271c3858", "e28d075f818e466d", "4309199915326700",
            "a7061e05a267ce85", "ffcafa357bbb9d9b", "a019debb84f2f839", "d4ec3c0affb5297a", "872a1bf740ba0211", "4030e523a72f603f",
            "65054874f168c192", "b84a66705ed4842e", "0905f1b6a418c18c", "8841d59b7b2f660f", "f85605d2be6c144c", "15127678b4a87aba",
            "6e4248c33e224743", "fb25e8c39553283a", "93db5f28da8ce5b3", "9e6570f1ed0784b7", "208f2f0265a1088c", "694ca1677fd33fd7",
            "4b5b01e9d7bef69d", "4160f1ddff2b1bb9", "c6144ac8a860a519", "c83d7b0cfc3eb549", "aa22f976921adf70", "3aaad3ecbfed90e6",
            "593a6e45006b44c8", "e4b7f609443b1e3d", "7589d6cc0bbcf1ce", "26e451d01f4a0638", "ab3affc64e257726", "9f029887f2bdb421",
            "4772dc17850d3861", "ec2d10e82d006d49", "111a66a8f6fa909c", "f1db9c9a12bb0967", "3839c541b70fae7c", "4be9f45471e971ff",
            "7d6cbf04b1fc5c73", "d751dc42d4f4d7bb", "b7c3ce9f41d51de1", "daafffbe0b8ded70", "2f7a8692a5f3ecda", "e21c98f710387af7",
            "adc3e6db89b6bc27", "e594d49c2164ccec", "73d5a610ca4c25a9", "d3848432a730318a", "7359d49289deaa42", "636a00c73008c37f",
            "62acaf46a6ff96a1", "32f368c80fd9029f", "01be703edf14a217", "88d4c7a9620f94ff", "593453a8c9c68d80", "975f890daa9ccde7",
            "e5da554b74f696ce", "261f06488b5f6aac", "8623e4c972c09f7e", "0234ae3d7f887b9e", "b11e4db303a4849f", "709946e5d1db9d98",
            "2774fa3113348793", "588c43ccad0a134b", "425a73dd1c3c4430", "7cace56dbbb96f23", "6e6325d1b4c8b943", "3487cda867d476a3",
            "276849a18b244220", "8831b792b15fd21a", "66e6799de8655b6e", "e7a426ddede95f4d", "632faec1b115390c", "616bdec0409d948b",
            "95b19e4bc9ff17c1", "43fe1742f93466b0", "0b18d4582b244410", "9b6aac6cb24cc776", "071b37e4ef2e639e", "d328987b59ff2f98",
            "84cf65318050880a", "65dc63ecaec41e17", "381d4e69f9d66243", "e7fa1b4161188f54", "5075adaa2414044e", "b2ea390d863fe0d3",
            "6940ac3aaf9b1834", "4959c4113430d437", "dcdefcc76d8c6480", "98910fac7ce07e7b", "6370ab49c336876d", "7eab894308a8b39e",
            "d8111daac4cf917a", "715dfc978b6c6c7d", "6e3cd6929fcce7c5", "56e2fbc896023480", "c275b49ebe19a397", "f6eb7ef62f72dcda",
            "ab00b2794da45560", "268b35852be86efc", "7f8a336fba0fab79", "a984c6d7cb2b31bf", "ca9bb676e43916a3", "554136ee6a459aad",
            "4649826b11686213", "ce52035cebd2509d", "91b0a1f2ed366609", "5be99a40b75f15fb", "20364ac23c9c27da", "a7e3a01b9e69b20a",
            "a950a9e52ac2a025", "a1ecccb60a7b9e28", "9ec7d24df2700180", "643e37a53ebfd388", "70c007539dd3199e", "ec9423a36f01b448",
            "29fdc122139c5763", "078fa6ac10cc1545", "13ddadd0c9242632", "7dbaae92d4039270", "7081f367ba1287d7", "190d93ef2bd2dc70",
            "e60f4dc60fbcc484", "8d506d08c3a3bf72", "21686aadfe5c7617", "0a6df19d7df74796", "cbe94c80c8a217ca", "6069864d41e767c3",
            "7b37cd7b2cbc4119", "9f626f586573ec51", "f430ef69aae92a3b", "75c983f99ec0858a", "bc0d29c45942a3bc", "b55acfd758f732c6",
            "215a43eb714d4ea6", "f8f7896ea4655257", "7caf703a1474dfcb", "7535478bd87286c0", "934a5ecd37f213b5", "33a88ea3bea9ec95",
            "5240304b8a1b5ece", "14204f31a491f90a", "883eaa5d6c27b7d0", "4384b160e06d684b", "bda1faf672168185", "795ce38a7dd122af",
            "3f35c3fd962db805", "84e860906aa73c33", "8eec9f637554566a", "c47d37a7f397a42d", "e64ca993729a7f76", "9efd5040279fb43c",
            "d2759c397949f21b", "81d6729822b6892b", "184f39831a94952d", "d95a87ebc7831f7a", "925a58c241170b1d", "3ddb3a6e6cb13f01",
            "cbf2da75087723d0", "661d767bd05f3dae", "62ea3a7da9ea9dec", "dbba11bd89016f8e", "4625dfa9703d6e34", "d584137f348db717",
            "6e41959ff0eb0fcc", "d8dc3666eaf0fb4e", "00c4ace2f84588dc", "0e5fa6e36a343b5d", "4b22ae248120085f", "a0a3bd10a879246e",
            "449dd2b2276c7580", "3e20ab034dfe5724", "e5cc1f8526db6817", "aa8f0a3dcb09d8d2", "05bb2c0b8d59da89", "a2dbae284782bc8a",
            "c7af344043e0c906", "c0d93537854242bb", "927283e0c3b21ba9", "b5f69406a71ceb06", "ae3ff22ffb0a113f", "daf5969c15a35f83",
            "031c2a910284daaf", "5f4b357a961ca8ac", "0101618844d3a5d6", "2227a489588dc52f", "1d7c92f1c5e187cc", "f00c4e14eb570743",
            "4530228b0833b238", "02735bf08519614e", "8ef7dc5caab11a85", "3c708b027accf8db", "f29d4ccba53748de", "d3692a4d875e2f92",
            "86400a2cf55964e3", "150292e279751de1", "ea109583ab052a5c", "cdc40e87e0eab673", "3e2c1347d5d6a415", "9601616b5f35c100",
            "14e601639363641e", "8ce682438412bc99", "f1851163780e0105", "8a7219d9f8e5b170", "c8389e7cd8e13481", "ea81c31f788442cf",
            "5f9ae32126ebfc83", "e5da2b1b44393bfd", "262c1400f4e5e026", "aeb1b00e31038627", "b7a734bf970c47f9", "0c389058568964be",
            "1806f1c3c48a3595", "07c5a57876ae3982", "19c6fff0eb973c8b", "0d8343f82eb8e91c", "70fe40b9cabc9ff0", "8f94ea51450faad9",
            "81b9bbb8fc1d8b86", "69c0eb5537a56c95", "09d44101dfe02a3f", "36b92403d30d213c", "eb1de69cb79216c2", "c08d0a41a9eb1a7f",
            "3f7b8485e41833f9", "4af17bc81875ff7f", "8a2b8e4c1963f24e", "ca0a7189117229d4", "ea28667afafacf38", "5f6b5b424915fec8",
            "e591d30002a98618", "621b28bc54801c21", "da81142263cf89e4", "8df9e954283537f7", "1d600b3cdb87052f", "2e82b62cd4f47537",
            "4c09d91804b8cad4", "de1f4030c50b9d27", "0904d17c92253fbd", "7d128be9852ec8ec", "183c4fdf76467141", "5511a9b2b33e3944",
            "2e7efd01b2170131", "5aa2d0c9f8c4defe", "8cebc1105644441e", "6975be0894616a93", "bd0e4cbb77131ac9", "06da891722c90073",
            "cd71f2463fd03e1c", "97eb1eb03c0885d2", "4074ec77e15eb0d2", "5f97951c23822caf", "a962c6dbdc2afb22", "2a14bf5fa01e05c1",
            "6875305a8521c57b", "75608899ebfbcbc5", "4e43d647f2de3376", "ebe710f30f46458b", "eee7ebf48b4f6354", "ab42059580a62cad",
            "31019b9a6b52860d", "376405df9b998efa", "ca51de5376b692e4", "5016525402049f61", "10e33d3df246ff3d", "7583279e94bcdf5d",
            "0566c6b59a82f0c8", "37972b3beab93834", "fb1b6346524c6773", "e00c1e6e94e4f68f", "2023240430286378", "32ccaeb99f8d714b",
            "c0ec295cc249f730", "ebe5274c95ad1b05", "6d9a00286d324a9c", "10312450bc765734", "b9e4f9dca4f94e2a", "409d5e6ce60de73f",
            "5ba18589d3bfbe72", "879602c224bdf9e3", "256902f46b0f0f04", "77c103f3243532d7", "25b9f872f9e456ae", "cc971e0d21b75738",
            "bfe4c7833a5945cd", "055d0df0489412d6", "2844f5334ea41133", "31413899285c19fc", "3704cc9d24008ca0", "bf563a6125065b7a",
            "0aa605b72d82a9de", "8e3602cad02599ee", "12ace8c026ee3aff", "9b3a65a35f2feae5", "0cf8d366922dedf2", "6847d8274a4aaa46",
            "8149ac5fcbbdd388", "443c7773c5446f66", "bf5c1e0cabbde8b4", "c172a870626258ec", "8ccd4165588e1695", "b04ddcd8c48e3b17",
            "7a936915aea346f1", "1955025e77fd18c5", "8aade06e98e00d7b", "53a71ecf8cbd50bf", "276b91be61b94708", "48850b59d17245cf",
            "109a884dd85bfbd9", "1cbafc2dbb44ad3a", "fd0b20aaee0cdf29", "5a20dd68a4501e78", "a1d2e45c1475f87f", "3409b793f5722cea",
            "5feda5cf57e77e05", "33824f8b79ecc714", "bc2ac9c66e076935", "abb3ea9ac3ccb3a2", "776fc3a04005e9eb", "294522f3acca737f",
            "f05aeef90512e302", "6855b2718c41960c", "dd3bc43dd97cd0ae", "1d037539a8015a23", "eaf880917b5a8362", "5b938254b0c976c3",
            "ecf289c9448ec89d", "ed5a08a51e6b9047", "b7bada6a6ce5bc1d", "35a13f25eeea964e", "02290054c4759872", "7b41a747cb86cf22",
            "d6e843cb561f1229", "e8b995431aab0fea", "522850e769a981be", "c9c2f73ce5fb7c65", "28823a5a5aa67ae4", "88d18f13fa787db2",
            "9d14461738671a1a", "098dfbdc1fc6fb28", "30be559d2397ee3d", "6ed7d68ca0937cf5", "45fe8c0d7d72bd4a", "e5e1f88f0f3762b5",
            "b03df033800e564a", "970c2f47541d8c22", "0faf105d8d98c6d6", "32503b5a67239bda", "06ef97efa7d81c98", "8c2df6017efbd1aa",
            "f61040a2de6a1359", "a7beb917b382fae2", "2731945eb042c5f9", "f2b9c8fdfbe8c19a", "8429177c6a28079b", "a866e8f367498fce",
            "4368bd27c57af4a1", "57745c85ba68ff83", "d7505217291ef761", "086080c827df591c", "63e4d00abf7764ad", "70b89492eee70f3a",
            "54e0bb5a5bfcf01f", "7ffb1148991fc545", "919794862515e2ad", "d8a27affd33de223", "58a2ca2813b00936", "75c31120cc442849",
            "ced12c964655c59d", "68e1807d9cf1a5bb", "42ab22584d786549", "121e37d74ba27f19", "6eed6b1b488d8796", "2596e35ece9aa230",
            "3a2213e5759d3282", "8ef767a9e7993d7e", "b997e42a4633f12b", "3b4bde529c074155", "32018109692d86ff", "f9610b1b29d830a5",
            "c8436b9dff18d3ca", "7a8d736742201fb4", "d1a07226bcd718ac", "4e50ae81b684f7eb", "d66e2a7cad7fbeec", "73aa8f09f3ed5b00",
            "350433ae4a869d52", "d00f34efe6126b5f", "5b5a39d2ffdc8dcd", "5f2505bbf0721f84", "4d07a42a6e526431", "da1eef4989f2e48a",
            "5639db7c35274e44", "65a588afc53e96f3", "868b546f0567bc40", "e25048ee01b76ab3", "a7b282759fc18239", "796d688fae3ffef1",
            "ce67866a7c1bb9de", "5d04d04ce07e6c9e", "ebb0cdddad490e47", "c0077c86b360ab8a", "f40c9ec92a349e5c", "d78c1554de7d2e0d",
            "f076ba6fa08c86bb", "df4fffb9720684fd", "3c44937c2385a44f", "86ae60bde8158aab", "950e0c8a0d75dedb", "8326b800ceefbe45",
            "45904b36d28dc14e", "7ae3c86a18e961e5", "0f675c9d82a153dd", "b0e0cb1a65cafd1e", "441f65ff8ce7ceb4", "579d3796a57a6ba4",
            "8092dfb4a664ca2c", "f6f5aede2e5fee1c", "ffe251f12b96c243", "62e99a4641e0717b", "232ac995bb26faaf", "371490210ee5a9d0",
            "026d93a1efc14e2a", "1f934c6e92d237cb", "d25622f817d1888e", "5161a53e0d891187", "632f2f337f957bf5", "d518413c60e19d08",
            "03a8d41c6b0b9555", "9c3ab9d2394b1404", "1d9bab475fbf5ca5", "82dd18a667b3eb75", "78e5bdfbe2e2172f", "b5c511c48f1c9828",
            "4fc963eee8572c27", "8a8d6577bef5cfe4", "e3897fe1e653c8e6", "cfcd726679b12e88", "f38d2d1a4de99a4e", "a75ba32a555072df",
            "a0f41aa11d7fa725", "48c1e68582f268a6", "b5825dbc3357a805", "a5f8e66cb708587b", "88628d636fd6b543", "79347e46fb238e42",
            "ddd6e9bee004ffc4", "143a51fd114942da", "06ca14f3a17c9127", "4ed70b6e9568a573", "c14c745791315731", "fbc99dce7dea1781",
            "a85e44d9b0ce95c9", "c833863a407469e3", "bf292463ae2cabfe", "ec5bd67265b3355b", "fc7ba53e8d149199", "c286e6db2bebc32a",
            "f7200fd0090202df", "b49854bccbfd587f", "037d40bfb8eae0f2", "883a6c90fa6cfcab", "5cc75acbe418a228", "25daf9b133c74792",
            "7ca41e2a533463d9", "b2159226f7f644cf", "461a4715677197b2", "6b7a324cc531058e", "e818c1fa4e28c637", "b06149a2c4eef7a0",
            "74f6ffa0512cc206", "7a005a0945d09eaf", "6805cd848b9874f6", "62fa92d6c35c5f20", "d6b57e8df261aa45", "9b52a5f87e8a136d",
            "3c12026262c8be54", "2a035a9c36d19d72", "02dc9ec60c8c8420", "eed480806a4cc064", "a5e6e781abc3e1e0", "4cfd2406d773d185",
            "9860dd5df6faa9b3", "ee0058eb222f254a", "745d336c3216bc41", "a13a6def4f778cef", "7224ca0e430e68c5", "92d7a9f418a497ce",
            "f7ade0a3f0e4cb68", "5309d277d3faf78b", "33b5b1e11a520366", "2a97d8a6ed308f40", "35cb7dacc53f1ed0", "8d171adf9a711c48",
            "66613b63d7e2df99", "7a2365a52dd6b0ea", "f94c67f717419ff4", "218eb16c79578fca", "94aecc2ca8810fba", "83b529ae605aa606",
            "45b7fb7383b09ea1", "29d850b882487bd6", "c517cea3194f5247", "75bd50ab7df13d42", "bdf6954d1c3b1a82", "3f45221777e45f35",
            "2263e9eef42e70dc", "a1c5714fdbacc1ec", "aa470dfce312af46", "eeda6c6295e32c3a", "7e8904b2eae60947", "bf9e7cfcfa89a87b",
            "6b9e01883f458ee0", "ee4be8f70984f932", "938d98ae620773be", "5c8f6fcaa2beaff5", "fcd7e542fb600515", "9381f473e2b054f7",
            "4b0bc2c9fff4d498", "c6a986734e09d8c4", "56c3d2b33eb3fdee", "0be3084cbb46c3ba", "2aa95f03a8854a6f", "4b0131b8dfebaf48",
            "f7244a3d02dad381", "fe818b47d9c02e07", "e1101b95eb5c8391", "36cb127c75b062a2", "5bf80ac834b35d2b", "5a4d7a9cf9a52af2",
            "eb4585e2fb33804a", "45ad7fe774a92a39", "79da2a6d03a6185b", "727af96be94f8f39", "6d813588bf7280bc", "eb669715cd73cceb",
            "7c686d6688b6b689", "844c989a5536b27b", "34c9f4a9216bdecc", "e9fc8f92766106e6", "6c85996fe89d1067", "cdffb988f1df62cc",
            "cecfa098d48c2ad0", "a899f8b88aacd817", "247d9ebdc7485460", "6f10bb6df7b07dc2", "727d93f19675a031", "b2a67e09cc1c241a",
            "1fbf5002cdc1d8d8", "483d9aecf465b438", "e399f94915e4da8b", "7a9133c6c6825ab3", "66cc355ff49804db", "f8d7cbbac6b35bd8",
            "611b2a5005266574", "3b21cd83c4d0eff5", "9abf711d361164a2", "ff49523b79c1cd08", "086b468d04481a6b", "288f41c907fe81f9",
            "26d514bbf20bc196", "a84cf5053ad179ed", "1633beaa1a46fd8d", "e5d7b4ca1bf250bd", "22b44b4d0c2ca88a", "74e95a3e55fd2541",
            "563dd248812f196a", "a098f8efb074b6c0", "9af4db284a889504", "bd95f27e3646b6f9", "0c87007aca7c8343", "f5d94afd50be7fae",
            "78fb60c299d26152", "de7ce404d5b93021", "808a31339017102c", "3f9307ad35a3cb1a", "2f247dd1de8a609e", "08446b59b475176d",
            "ca54c547fec69a8c", "5764f0ce060e6f2c", "514eacce7cd398f0", "7652f12b3e0a9b0a", "ef240dd4d0509134", "7eac9a9421df03f8",
            "490c4df988e9fcf6", "97236a4080a11867", "8fa81a1cb98cb62e", "3401709747422ccc", "f9a3b3d6f66b2e3e", "3ae85454744c8081",
            "bf1d947c9872f98d", "211724b5a4a853aa", "38823e70500c4c96", "105db50c873331d2", "cfec0e7ef6be0c90", "2022c91ee4d83590",
            "9ece4b40524cbcf9", "5d44781c1c34104b", "0d1fa03cac2388c9", "4b1a3d5e92a5cede", "c14b67a26a38e1f1", "cc8effc05d53ec18",
            "236f6c7422d68308", "e7f24f3e1843eca6", "b13ac3ed0587bc53", "3ef86a2a331faf56", "af90024faf98b2ba", "d7f0fc5d0c2e715b",
            "a025aee8f8f08e1f", "7da9f9833f66bf9b", "9f669ad598f900a3", "55ccfa04e659b6f1", "2c77e5c8b1957b49", "9b09391b1e3ceed7",
            "7f0f8ac39ef5f20e", "af8e94ad2b48a695", "52aaf1e10b260286", "7fc3ec914345347f", "20356c82dc8a0f22", "39d90fc49551c0c4",
            "349e28fc4878bc71", "fbaef700edad6d68", "ec6e277531f93d0d", "c30ef548f9063bb0", "1ea4542e32414075", "0efb25a783c3a06b",
            "31fa0594c725b2e6", "93e43538561651ec", "9dd7b706fd67c431", "756f10cc5b3678ab", "455f7542cacd32ad", "a4c4b9472aee9f78",
            "f616e6164d229b18", "c4ae8fadaaf3abbf", "ee3061bd90b88abc", "8a9641232fcfc02e", "18dad2885b168a71", "f5e3a5a8c91f8feb",
            "ae30d4809a3f966e", "62f31b463b935d16", "6a0e11c18bcdeb6f", "6b374e06f17dfbf7", "1ab69271f31572d6", "5dfeb957179360ca",
            "274d8db615258744", "444807cefa0799c0", "08ca6ed5b85bb1ca", "601d58c1e519d63b", "83684750fc40339a", "a150425442b44a60",
            "a7c823230a4193a0", "64a225884c4c0bf6", "7ee11ea84238a6db", "353bad617e884ac5", "c7ba25d913466344", "bf4bd200f93225fc",
            "0265d5e8e4c3d37f", "52a64df027b81111", "79a2630cabcc7f31", "ebd7627868cefad8", "4724d0c3c44f1355", "f1dc7ff2edb48134",
            "13632ec2dfaa87a3", "7ba727503a7d6ee2", "6239cff8195bef84", "623087ee63c6272b", "7b91878c7c4d9a68", "55b5564c35979a41",
            "79a8fe03d7bf5480", "85f4623c26f38d94", "7888e3c547489cd3", "ec4e41488cdbc0ca", "4ac1603812ec8e22", "b44be02f593dc29e",
            "d3faf431530df6c3", "3788ede1ddd9e59f", "50084576d7e25055", "1900e1094bc0a936", "9d5ba82e8bbe040a", "ed0505975d8b4753",
            "d4710ac66977afbe", "be0a40c4b4f14d23", "e16d4ae26874f58c", "3375d3b396782ec1", "dad172d5581f6a81", "12254900226262b3",
            "1860c033bb5d2243", "62aed21258d179b1", "c22f70eaabc398f6", "d9eb204656a0965c", "7ce55a494691eba7", "f68466f9658d8344",
            "06f17fa0a9310277", "c77d531b2b6ee0a8", "8223c8efb2136111", "6273c4552f9ec94c", "6928d143a52ccec4", "27afad527e634a29",
            "3a4e86f928af594f", "e77d3de6a267beb1", "53c2ec9c8ac965e2", "58777b4b1b33123e", "10427486aad252b1", "ab81c16ef5be7699",
            "8c8a3988e80b853c", "49c750c13c2ad0ad", "3da4d097ce38938b", "11da99473e5effe2", "4b5847e6976f7cbc", "9372b5ca77d482d3",
            "6f298cf572e4fee6", "f89459285de762df", "444160312493fe4a", "2473df21239f987e", "5b4e6735fd3e0b81", "6da0566686935f44",
            "eb274c07ef6d11b9", "18cac576c0bce081", "f854c74900d2abca", "541851200862504e", "ec32d2ccdb12ad0b", "b7dfa4a06fc74d06",
            "87c78efe0d8d17f3", "5db97815e362b9c7", "4dafad8c607600a4", "4fdc12b57d682b86", "e742b665b769730d", "3b6b61773aee7088",
            "2820f93c782eff39", "81a07535240aad4f", "d8e3394c470a9eb4", "3e773aaff7e4a947", "20e3a4ac9f1d923c", "50d98a461101c863",
            "b058056e8be006cd", "87e6c575a6890929", "083d84f75f3ef545", "d823d9b7aa8fe600", "a1b7ca3f4db61c6b", "af388b69d931624f",
            "4aaf8633c3871785", "6f28f7c073ee0959", "de306c2a301b3d52", "51affa28ca17a6b3", "be4b96f1156f553e", "7366ccc8bc3cf5be",
            "3f82a9bac89bcec8", "1469d9eb2b42460c", "df56cb2322bff71e", "8060634d5c284a68", "9a64d79b9134e7e3", "6bebcdcd7d16d6d6",
            "3140065da7c63d94", "2fb61ce3eef4dec2", "73cc43342b6e1d83", "e91a6ac7fb467667", "ca39532b3377ebf9", "ab2bf52750e26227",
            "e109ad2f4f5d59eb", "25740d493f6ecde8", "826b43b5be7d3f2f", "4dcd1627103e7bac", "83263cec0a2b3ccc", "d322fa9de1513eeb",
            "efbe77ca546ac4b5", "646648c93c61739a", "2f0d29ca125af8a7", "64a1fec0c98d0633", "0702c783335485f5", "004d697bde452da3",
            "a3038ffbb89f9af0", "57045b8f10c0e4dd", "d1b21deead2629ce", "512b598c6a989db6", "8d867811ed6e7d64", "b72e8dc64505a71c",
            "b73ac77fdbf0cc5f", "0d887ce17d680fb6", "b020ffe9c27434d7", "17fb083a104865b0", "d66ae810228fde9f", "15ad0b2ad187b9c4",
            "2ebc66ef33f11124", "40dc21ff7f2b023f", "f14d2616b4dabcf4", "14e28c9b2b2983e2", "714947407d4435d8", "ca061817ecc189fb",
            "af95ef358b13123e", "fe8f10dee513be57", "bcc4da41a6c45768", "851b3a9b0cad787c", "284013584f623de8", "47cf5006e8efb091",
            "f64c26a5f225579d", "7be90ba83cd71220", "92754abda43252d4", "2a73fa6fc41f6f31", "4bad0ae48c57ac25", "b0aa27e54f2112bf",
            "cea33ef153cd0528", "5f1d7071d75b0ab5", "a9e2ce8a0a57d66c", "7644b8614feff235", "4609ffcd1c1ca73b", "a94fdc701cc1ff0b",
            "4cad5ff7f25fef8e", "664cc1c2d0baf9d3", "081b1e1285a8b1a5", "74ad3c765153f0ba", "5f09f013af70c84e", "6b53a23a309e6e25",
            "fd819e2aece7c08e", "218a266858aea242", "c96931eb449bbfbb", "7b6dd04f2352b8d9", "6ee9ee21e0a0c73b", "d1dc47fc6ae3d743",
            "827181892a74fd41", "a5ddac11a721349d", "d2d7f26bd62d10fb", "51558fc6259e3f55", "ebb58640a85bf12a", "4e3c124a84e7bc9d",
            "9af63afb52fb4f2b", "7015ee3edb0111a1", "95c25ece847b5e40", "2992dd06dfee9ef2", "18d0a69cd4b25167", "df3b34079d036533",
            "dddb65f79add8cb4", "2a49f4bdd618c4a2", "9a86a3b779d7f383", "f5e480f733268a0e", "ad37481efbe0e20e", "f76f9a99dfe8b2e5",
            "001ba30e171b9417", "dbd89959c3500715", "a8c73c73958c81f0", "cecb101d3bb9e586", "32fc6ce45f3fd447", "88f741722739a2a3",
            "7239669659c73bc2", "485cb5252d46a784", "41b867896e14aa70", "c087bd16be53b416", "5887c035111e24f7", "8eb7ce3a3445565f",
            "4ba52a3b2846d923", "121eca4a4e6a2129", "0e14017f1af99c7f", "05d51459a323c6bc", "bde4a5f7c0387813", "92e29497b8b0b8b7",
            "4e390c1c8269b527", "46074f9e2ed17000", "060af9fdc358ed93", "23bfca50b1d1ad15", "6575e05a45ea0875", "44d14858ae0d0937",
            "4c2c96002db355ee", "93f5b34788f01b56", "364f8f345eb6e63b", "0a44709ae1da6f24", "6ded2803f424cbfa", "6f82f9dbd526c104",
            "458096dab9986352", "a82e66c0e6129e8e", "f90d95861ee88dc7", "d56b7e81d00bce9b", "d008dcecef732e1f", "0d0a0cf5673e6c58",
            "93ef85f485397ca2", "84e7f75262158dc8", "ef459ce7314de340", "e77e703e655f8bdd", "67827977fe2c16ea", "04a0b0af721f719b",
            "3e876420414ca8cb", "e66f2df7a90d5d35", "5c4cebbc5000d375", "e22bce8b09a89ef7", "0bf297fcc46d36c9", "4ab203875620af3c",
            "5421e6e20fe128c6", "650b126a7eb623b1", "0fcaa7522691d429", "028dd1827ea517cf", "b7480011249b5a5c", "7d7fb2df8c610089",
            "c9c55f9db80d9141", "a532ad40d08dff6e", "bf2b6309c3686028", "af314c71e53b7ef4", "1c8a82449955440c", "a2965516ac23bb65",
            "b9c6ce3b075b349b", "292a212029cdde3e", "a99ef59fe4137a28", "d9e55cef24ac1744", "1669b63913619017", "d4e1d0c7124efa21",
            "23604057b475ce7a", "95bc93eb159f476e", "6ba0a19c30b21753", "e4aaa44112633eec", "503b5d183256f7fc", "3e34e9787541040d",
            "2680160dd19f4cc1", "1b51b8671d8a7399", "11ec24b09cb77b2b", "3963a46f3876f5de", "12f999ea28538ccb", "fd60342af3e8a3d6",
            "e6325ce04b490dc2", "dc3e717f4f5ab936", "a83ea53dfad454f2", "c00ba55cb1e77a20", "3b18f554055665c6", "bdf44dd4da8396ed",
            "285bfefcb719ab2c", "9d72cc5d912cfa46", "cdf12412828dd41d", "54946cd297d78686", "3990db55118b6b93", "f448507898b95511",
            "c236595c2ed84b02", "47758cb20c56558e", "177c71dcbd87ee5f", "c3a20687aa8be287", "671b49dd221a1a15", "9e7d6856c0b24608",
            "f2a48559957fbf5a", "ea03c92d481f3737", "78a0cabacafdaa34", "29516f087ecdb8ca", "d628ce5d4ec51438", "f7ccbf8c4f66ce9d",
            "b60a750a4c72aa91", "102f940d6804a50b", "6aa268eb4bafdccb", "86c63d6ad5e4e967", "34fbfe2085019463", "cef1b97c54e49fb6",
            "b8f7a46b41c1fdec", "8f4f5d3e22349dca", "f627d36a8f533d73", "d30583b683d755b1", "12eb19a2ebf50ef3", "3a2325b3f27682cc",
            "e495971157cd388a", "7a66e8bc1a8796c8", "9be9a9b7413ae63d", "7a35483a983a9953", "7d9364a69fb73e46", "d5ef6dbe90b88a2d",
            "8c0886a8dc13c7a4", "a8f66984e2f3aa09", "9abca6c2ff617262", "206bedc38ab35559", "ddb4ba463b9700d9", "5cd20bcacd67ac79",
            "10937e95cb2f297b", "ada95089595e38c2", "772db09869045ec5", "b64acf0a3d2aa83e",
        ],
        ["quizfragen"] =
        [
            "283a0c26114673e4", "91b2f5fe48fc146a", "0fff4054e3ecaa4b", "e6f099b483d5697d", "bfd42de9a5221de7", "321ae594e32a24f5",
            "cac6d9e3b76c9357", "256280bdd87904fe", "750a8eb9361db347", "3e40e48f7ef35220", "2a4b06527a1393d2", "bf6248b6002868e4",
            "dac7dde3fb3f7fe4", "30125f079a648758", "3027f35d2b63497c", "ad231f86817329c7", "e3c016980629bbb9", "1caaf0af6c267091",
            "63270ff255bb35a6", "7955ac69e29672b3", "b7dc174c35499641", "1c49e18d771bf362", "dac18eda3155ef27", "169ead65edd847b5",
            "47b1f26045ba17ea", "f9bfc4de1dd594c2", "64697dc0c82df228", "377de66047f7e4d2", "5c8021c4ba3c6f1a", "de4783b707f53909",
            "1b074211774f58f5", "5256744d5403cf3c", "0a42a09ddb0adc79", "7da1f44ca7383e78", "d48ed01ea703cb8f", "818d08e3f0b2907a",
            "7254789a23fda9ff", "59c9f754256edb4b", "4c3442ff5d8d41a0", "e176e70df10958e5", "67c3ea342be5f1b5", "bf113c5cd0f286e6",
            "04b3cd0f055dffb8", "a27befef187a0941", "71406a87ab9b418c", "afbe7af00aa584b8", "bbf114e313cc212b", "d12a189c73ec7349",
            "d4ccdcab61ac9f2c", "2f1e6a2827f45dc9", "0cc8f51cc40e8a5e", "d25193dbc56b278a", "14d7202e4c4d14c3", "eade716c0d75b937",
            "7b3239b137971dbd", "d0c5aa30a423b310", "305814f9df398aa6", "f5e343df4b10225f", "d76bf905f6fd491c", "12b97d7a8ede61de",
            "6962ea0a943af907", "16daf8153a68ca05", "6630e5679b306252", "8ffd16d74dadb653", "438b06f16108eb4f", "09d751dd167f5904",
            "770df32fe8b01bd4", "66689b7454915f18", "638125efbadbcf2a", "c9c6fd5f253ccc53", "feaa708077de13e6", "fde281a9a8b4ff04",
            "1af37b19fb822e4b", "52cca7cbc916717d", "bf9dbe42ffd2a1e8", "df540c9d87cd8b1c", "b557a733c499a32c", "e93504307bf7fac1",
            "d0bda0c7d1f221a0", "d5e2b249a6aac9b6", "86ee8c4767f5f761", "eae72e2f22ad0bcd", "84957440d2c91223", "51aa17393f30e38b",
            "c8339ebd18846b38", "c37864137eba1b3e", "60a019ee55209580", "ad2a4ca8f97d3d3a", "65354bb523edcf7e", "3534c801644b5c2a",
            "470064c219922dda", "a8a3a49ca61e3fef", "58c6999f0b7b2e00", "2c2d1c2b31a09091", "ce9f79f2bab3504e", "a93f801151309aef",
            "fc70baf48b64923d", "dcb3595131fdb2b8", "847226a832a6eccd", "d8704191af1f772d", "6804906e8c85a5ef", "e9f47635c3c525fe",
            "9278bdda98d6d36d", "884e4565f22e0d06", "e368ce997ebd223d", "f68ddf8b3d33513b", "201a596b0cd392df", "0533a5fbcb9a85ab",
            "ce451cf65cdb73ab", "7ce757237ac59730", "73d6990eb79a941f", "7ceffdf1558f9926", "30530c6783390208", "4e64e9f51d094a6a",
            "fa579a9fa3fd732a", "99d9a96ae94f018e", "1eb703c64d3ef5c2", "0533e731fd34179c", "ef87291cd76740de", "ececb333625bcd0a",
            "cc3a114a0c91822e", "44bc4616bb48a732", "c0301379a00d5ca5", "6446493f4136a19b", "8865a9eed93558a0", "add025aac47571c8",
            "866096ee20692feb", "06c61c254fd51b4a", "648592fd4864d92a", "545213c184793202", "98f6d386884de337", "90a3e4661f5d7f97",
            "dd7b1add1fb21a86", "a2aa18ba90cf69fb", "ec31f734da414055", "1bcdebe0ae6adbb2", "aafa906f2e9350e6", "8d3367f8c786cf55",
            "2439794c0574cd71", "afd2d44dfff3a4c5", "1b6df1f22b58520f", "fd6439df72acc74f", "24b6d3de121f1c3e", "f77a527673025530",
            "ecd81e87ecc21efa", "22628118c403aa7f", "93c3d3c6ad78aadc", "df124b6b297c121a", "b644e31b01b5045c", "edca065f1f904ac1",
            "bf3545ea8d96f18f", "90f22d8cf43d0a07", "57fba2d26ede8606", "72b5c58c86647ee5", "0dd4a387d44f0ddc", "0cc251da30a908ea",
            "fdda572df7322600", "f10bb1e48b2a2be4", "95a6527fc98d6f8c", "6de98d02f7c5e5ff", "47bcba8ad5101ce2", "c6d5107eca8aec57",
            "6eb3a51a59a4465b", "98836252fbc7b937", "e3dc0681f29d246a", "2e5cf207fe085aa5", "db8a86a079ac246d", "99e587a87c4649e5",
            "e60aef0fd43b4b6c", "e1a17846a9fdb56b", "a631da71060543f6", "9767610c6981820b", "38856ca273495d97", "d80377498a9e6e4b",
            "f8f63691c2ab7171", "10e300291abd8672", "94e49e6efe253cc4", "1a6632f29b3f0fdd", "2fee73d73e8c41b0", "2145d595a6d06409",
            "007f86f06346163e", "9beffa61f2ae8622", "b395b9d2e2f01dbb", "540dd79c96bcfce0", "bc2bd54dbb8a8132", "0b2a551ec3df2562",
            "c513d188618bacb9", "a9901b619da2d2e6", "687483b86444b652", "cba8ec315ffa4a29", "ce909c22e4554d6c", "19730b959219d519",
            "710fa9a0e8d58879", "014f43704bf34cc3", "26a4d321f0688aab", "b090e1bc6004af56", "575cccfe7ddad52a", "c35fe9dd2e429b9e",
            "10f371a04520d1e3", "c20b201b68ff5339", "72e9e47a0782507a", "0dd7b3f86d6d44b0", "de3a0a508e631d23", "06df456396ad12ef",
            "bc73c145a05bf283", "51593fbce9db6d46", "fb809ca327354ab2", "12fb72f98bc824d5", "fceef173cf7e3dbc", "e1372cae335f152f",
            "ca304bc754c6f636", "436b1c6871548b72", "25b0c4872f9be2df", "001ba33543de7973", "afb51f260da0d8c4", "013ab60a28aa1260",
            "94b4998bea72bfe3", "bd04fbc4d1a9dfa8", "0efbff2213ca588f", "0bdf3e3cb53dae04", "906935e57b5a15f0", "22f6726107bb732a",
            "8bceebf880785f8a", "fdd302801310f580", "56a78a05407d1656", "1f4594581f8d88e3", "5b869c01ee68d083", "4f6ae2bff00a0d3c",
            "7ae039dcdb277ae7", "83a00cd29a521050", "701888e05a5761c1", "30814d8c65a78160", "a9e557572bd9d329", "47f59eeb685e9565",
            "494c166142a6256f", "6ac7de9eca4919c4", "bad445e0aaf52a34", "29b97559ab72075a", "7f96ecd164d07411", "07f6fd81c42abd9a",
            "61438c83a468c3bd", "a5ba010df955d37d", "211f9af37b756900", "5c62c5d6154c6337", "6241248176f11bbe", "44a1f61ad02b7308",
            "41bac61a2752e7d6", "8bf3aac62cc68c1d", "8872b81da2f8ec41", "9fafd35a8462db02", "d14434204854e949", "72820474b9125c03",
            "c3cd67681ff2009d", "ad86ddb24ac51e34", "1559208c871b4cf3", "d399559c7d014125", "e4e35961fa321d28", "411c3fb1bb27680d",
            "6a0782ff04ba0f51", "bd7c91c318bd168e", "1e7e4b76cc9d5e68", "8046b9ff7bdc68de", "456f13fe84ee39d9", "da2f960f6cbb6740",
            "bc72db5538f189f8", "a4da59ec88023431", "f36482de11d2c2d1", "342b16e811212922", "bcacb88598b389ac", "ebe8aa319bedba3e",
            "4aaee3d69615d7ad", "c9efd69cb92e0863", "e85b1f3702e72b90", "c61563edbf47c8bf", "8ce46376f4b07966", "3623d45fb7b7c3d7",
            "279b728c87fa8293", "64f28b58c44239ba", "706b54d18327d69c", "415d7366fddfc746", "5d6d79de346cea41", "ead15c9cff0f2da3",
            "c434818d19f6976c", "d1400004140b247f", "6bc07163b5ead5f4", "bb66ac58373d62bf", "456866c67accfc3a", "13a5bbac75f41e54",
            "30d64bddb24971be", "b1231b92ef26d31d", "bad81a04fbe1cc7c", "90f1412b8ef6284a", "183cf1c86e285d6c", "5d95b73e50b9c5ae",
            "0d6bda093be0594d", "3b4b46b625b96207", "1aabe7b14f3f996e", "d4380d4d5344f5e3", "47d588b6b62d4662", "c71d61edc5bf64f7",
            "9b772acaab4c138a", "2bbe3c52d4a2d1f9", "85c81c890d475d30", "cfa471568acc545f", "e685da49a6d14561", "20f2ec5201dc8795",
            "b47adb048f1a6cbc", "9fd11c18d359edcf", "b466c03e335b3cd9", "2f83095dff492ec1", "dff388a2a372c022", "299572f3b3a0d28e",
            "2b7db64f9460eb4a", "89bee09d12076e66", "bb27ec9e044b9a79", "08c39e436cc603bc", "5b59c9157b746f6e", "839ad09c41555017",
            "3f532ed3f765d1ca", "9b5d7e5b9bcf6bb4", "5f0f232ccddd8c28", "7560e0fd8ee1352f", "0561dd900a52eba3", "a9b65a1e6e0162f9",
            "4ed47baadc2c670e", "0406f57201b83fc2", "4f4ca909cb60c3ab", "4f6389f4a805e86a", "e30241d020e0104d", "28ecff608ffa3388",
            "0ffa8c3b9ca7d8f7", "95ca4aba5e46028f", "56f6fe0e653b9a28", "50a584a5f356857d", "8503ced13bf5a209", "86b7246ca0e85b20",
            "7a4e316e701e2932", "d4968d49d5ab54d5", "8d4402c47c90ae24", "4583d8f313b13110", "885fe1d0d166566d", "a1731070527253a6",
            "c3f8b14ba382c2ad", "d70417296b18cfa4", "b8efb6edd508e8e2", "88d11a20e1ac3f5e", "772cff014988e050", "1cebe42f51c40479",
            "93dac00a117720cf", "e0e21c0289d9adb7", "7f8b5c1c5b932a77", "ff27badc28c9fe2a", "46079e379463defb", "9efe27a7ee5457b2",
            "aa277860d4ee8cb1", "3a55115e335a5f09", "764a70131fbc6bf0", "be25037b42978b0d", "89b1439cfe36267b", "4aa63f2c2b5af94f",
            "571680c57af62c7f", "26bad554e6fa4c3f", "0432ca3dccb083ba", "cb9b3bb2a8823480", "5ca8c1f6618f505d", "7b255a17cfb7de8b",
            "73f632ce9dece9f6", "c643387652759c77", "da560815745e8f08", "ad0777ce78e7c413", "2e9ecce9bd38ecd0", "ec7d915de38b9647",
            "5994e072eb411891", "74c11314212b212f", "03294d0cb241efe8", "0b6cb2308e065ea1", "981b7f34a5562220", "18e66cc342a44d24",
            "d6caab64428405dd", "4a424d6f1480b7af", "00f94ea90c16a091", "08e506c48a54179f", "e821f7bf43d7d600", "2a5b5591458abd63",
            "fe058181c09b2334", "7b850ef78c046ee8", "fe091e000b789d0f", "c677784bb569ea75", "97bb779e64b6b69b", "05abac98388d68a8",
            "b3dd2859e4adfa38", "0aed7f0624423fbe", "32354483aa252f16", "059461ef47759f45", "e206e1b4f1aae1ee", "e6ced54009dc624f",
            "03a16ca67b6dfeae", "fc3f1ea6ba3f1317", "99fba378be10cb63", "25e02b4b2233cac2", "0ae18841d39722d0", "59d580882864b67f",
            "aff631072ba0786c", "1d79bbd21abe645a", "2ce64e2637f1dd90", "5050c2b3ceb86320", "a01266ddbf032eb2", "8620afb6cadb77d5",
            "f9c4d3eda5c5a9ca", "6ce696c0c5cd7a30", "3cbdf135090bf5a4", "3e7df379ccc8f910", "a41226e5543d1a1c", "b3bb3ca9b0fb64f1",
            "f75848549a9766eb", "4ad8db56a7c617a3", "eac9be399c03f523", "de558d5626d05249", "16ce736bcb3db34e", "6a45e5454a9a7070",
            "505aaf76c33c66ab", "7074259ca5818cbd", "e82c6a934ac426f8", "efc7197a4d551a2f", "14c8284cb1caf272", "8601a6be4efe9e19",
            "af170a271e2b7b86", "843c454fe15af5dc", "ecaaa84f2ca5c101", "077af02ecdfcb3eb", "2af2f6f6bd39ffb1", "7aa6c31c75305b4d",
            "5f90875b7a349b6d", "314e0b6676f6d707", "69f72193a2a93d62", "dc9be0194003bd2b", "6eabb0da33302119", "f8479bbf16fd6f98",
            "15df67718ab0b915", "2d0accc170c68efb", "447d2663afa673df", "b1be953fc4daf770", "78f13f3e11ea4f64", "27ec86e5bf008081",
            "722dd1c220a90efd", "2de4e0cef0617840", "56f96db524096e66", "3dc3c06b818169f3", "4d66f68f96a9cf27", "b7103a2eb0305a5b",
            "6ac337d0bad17acf", "ca259d90159c102d", "1dbad587b1f2b10b", "f7403637235dd3b3", "da933d2a522de38b", "e5e5c9ae37f8b1c6",
            "835a6f347077970c", "fb313bee1e51697f", "3d17258d63ce83f8", "a7b27074c9c580ca", "3e9d39ef0816d81c", "876233d0c355be47",
            "93aabaea7fbb3e5b", "aa2f0274a5f0cd29", "6b9f22b98290dfa6", "2186b6e9995c5640", "999b26a3ee095b2e", "dcd300f6b15df464",
            "c0425d58cd89336b", "1a597f42b43028dc", "4c7fe234ddf2497b", "a2153d2b7fb28689", "5faa2c6d997c085f", "ade74cc9e1c8e47f",
            "352cedde2176499b", "4e132b0e80cfd327", "50c8c578311a097b", "dcf671ab56b26d51", "a35880d6f9ef7af2", "71ed5c78cc859249",
            "78aeab17aaf643e7", "e285728c03525c60", "ff82f711caf3e1c2", "ded4c32f1fc7248c", "4a561506750df484", "aeb366b6076d50d2",
            "6670b30b4f295821", "d31af853075cb634", "746b3bdd92b3cced", "5a752760f9050767", "a5f215906774613b", "75cea13d11c0b8d5",
            "a9fd5599aa15eca6", "f2c35edb48817713", "2c3d41a834f42831", "4de19b213f7d0f13", "5748243f72321e85", "5889eabf684f0d46",
            "a3193f8a34221cec", "4d53268e4e446ad4", "ec19f659f6d7bb92", "f5340e07aae53e23", "c72f0a92dda58b89", "77b1b8f119ee6589",
            "6ab013d83cf45203", "2d147435af45c962", "45946ae463b23e02", "08c57ca6a4294e14", "694b7058eeee10bb", "6a4548d06fee6ce0",
            "d8190771ebc924e7", "03a0c1d7a96b9cb0", "9b214d9016ff279d", "66d83b2790fb2491", "1f723dd3e7e608ff", "5112c96e54878aad",
            "e8260753a4248790", "211970f645c4ac84", "bb81824a2b4a24b9", "89d69bb56c3ad4c9", "f4f04d5037e5e190", "6985cd36ab2ae280",
            "6a93a798dd933ce8", "fa25246a18a02f38", "bf88360ced8cac97", "369de68320e5d7a3", "9a9be0bc8735c4a4", "072ac9d921abb517",
            "281923ef4361fc17", "f86899e8a0f3b4eb", "26cd98c5a11e5dc7", "38755012eeea30cf", "56162ee59c9a773d", "371a11d821a41c97",
            "ae622573ea4a7e8b", "efc38d5e0eccec81", "ce6a611416585bba", "5a4572cc735a35cf", "87b669ad9a61d295", "7f2bfc1ca75ea538",
            "3b4f7bdfcbb94810", "8b7a02fb9c65b679", "35e1dc537b99d235", "df5b91bbaa7ab48f", "01430f599fa51863", "0e082fc683ecdc7f",
            "4ca2369a25391496", "2e8dbf34c0ce23d6", "b2466b753827bd62", "b9e9308363e67019", "c060682c631e9e89", "d3134185a2f3d4aa",
            "5451db6f2deb392a", "d640ec3ccb15317e", "8bc09f554824e93a", "483fb3556981b026", "77561a8b54f3ea0c", "1786fac5e994993b",
            "a5063041767e5d2e", "cc367fc143cb17e7", "404422046c3657b8", "4584ba9cd3d296b4", "ff422117784b8f8e", "167aaa3aa695d042",
            "7585e64032cf76cc", "78f7409b55a01eb8", "fb965dae5e7e3d89", "977b1cbfa94bb808", "d3ff3e9bd725a3ab", "bf657c77c5e61b3c",
            "4a768b933671cacc", "ce5b294bde1bae35", "80e247e4ac02c062", "5eaa438ceaa7ad25", "1fb3b5dddb6d1ba8", "54ea9f992f443df6",
            "c8a00401ba82ba8c", "26c3ba17f86f4832", "04b6e994cf5f12cd", "0fab19abd85cc44e", "3146911a751107d4", "a066bf7fcdc196f1",
            "53b37320b4b8d9ca", "4412dcc7438336aa", "2c6e7fc9882b45a3", "e65c44d19351a5ba", "d022901f28936960", "ee74f95e22b3fb0c",
            "9046ed81f5b8aa02", "affa554ded9645bd", "2e175ec661aa154f", "a59cb9a514e96f1f", "9d5d93b99bbccd38", "e1412db56ae8d1a0",
            "6eb82d96707c50d2", "a336bf8c83030ca7", "69986f35f70f18f1", "abf03ebcee0a55e8", "a446db32b6c2d3b2", "56f630c7e3f5e826",
            "0312798e1a7b1568", "c6dfcd4d8c571d44", "2b6f0de110f2cc2e", "4fa42167a5c40a29", "732e249fdc96f59b", "0e7d6857f9a76a06",
            "a3fa227fd862ec91", "2d5cc076020c73d8", "4f09acd934f952d6", "ecf8fc471218da92", "4321ca9fd1df5354", "69ed288226202625",
            "4a2ee8a67894f750", "3241f38bf09aa5cf", "01c9f251dcfa5576", "42c41edb731b0c61", "30f03fdb291efc67", "96cf709b3b0ebbc9",
            "e7fb01e21e8ea29c", "f31e56f7cad885de", "91ceef78a4958019", "b962168b2efb895c", "a334d95ea1bdffe2", "1f6dcab6b12aa81f",
            "0475bf781c7b82a3", "929c238b9cef4028", "e1c53a9dc515d964", "0a2d18e324ae25a6", "c0b3531a22720955", "bdd1d6064ec05033",
            "8a1a32ad80ce24dc", "71edb49fbd364e41", "cbb1b88beccd47b8", "60fd4f0c5a5ae629", "88e91445ff4a5c58", "ab8e7045cf2d2c1b",
            "26b729cfba252f84", "9ed331fe796703b0", "1644d6f31ade8f24", "4e7f374caaeece1f", "d6efdb12111bdcdc", "73ccd45dae73754c",
            "fe51afa3edb2aaa6", "6c0079962738c476", "395e171a73e9beaa", "e6dbf47e6f713546", "5ff48894c6273f74", "05a1cc853cd2049e",
            "b5e5c3000756ac07", "29aaa312d4700436", "a566a7b141e7faef", "9fc984ca2689ae2a", "0777ef5cd97680a0", "d6b50a131198cde0",
            "e9001defb87a192c", "da89b958abad8001", "2b43c53a0759f44a", "c30c81a4502d5b6c", "7558d33e42beb7bd", "25b72d4e01082364",
            "6ec2055986b392c3", "7d3a99338536fc3f", "1692a6c437619b79", "4cda5bee559231c6", "d77910f18db4a474", "5721e8122670f343",
            "86ddc684db2379be", "aa63a0a4c2ee3887", "d93c5d8fbb923f98", "424600628b6ec676", "784cf070251ce60c", "2a4c2e7d16700447",
            "ecfc2dcd0a426938", "ad80ac785db81f78", "64c1cbe17c47b967", "3fb6ee1e0f1c4900", "10d8ba340e3403cb", "df45c78ce41c949a",
            "46dab552e2e7acaa", "3534e4ff78bcbdc0", "3659e7294b7551e0", "be798fded2218ae8", "2541b2dc1faf1d25", "20d5c417abaa3c47",
            "2b6873debddfaabe", "9907c2d8cef8e060", "a490d62c301aa426", "774140d1e847e491", "fc2df1b09b4600a1", "3095f34911c5eb96",
            "c2cea9b08dd5f01a", "ef6714bbc6d4a655", "5472d1050f0879e5", "952a709bd5f829e8", "1095d332ae02479a", "667a6296e6ac309a",
            "1329ef1cc1c637da", "caf9602e4d4b1745", "cb94c8849b8a9507", "9331cca1e49ffa4e", "a0ef09623286cef3", "53a99971046c292a",
            "240bbf874884ad92", "d0e30f81af349083", "8f89322b11b3d0ff", "5cbfa21f9971462e", "7772f2b29e384f58", "e1d4b673892d6620",
            "30606cb551fc84c2", "1017fa473ec80fbc", "42c25a090ca2e3f9", "5138692e0c967722", "ef7fcfa7da34fced", "4d83b9865606521d",
            "1d57adfc70816c38", "3f6d28976078f2a9", "4b324b122cea0a67", "86c0c9de665b5f6b", "4dd6effafa3758f5", "bfb7bcccc9c36e63",
            "7263eaeb0fa4e113", "7e4162d501783d45", "9fe3d71449d4cff7", "97e939153eb417ea", "0549569e32b1862c", "9a70227d8c36774d",
            "fe5d093cf650bf23", "f04385ee80e361e9", "abd9ecc8d5d0f688", "3d579579929537e0", "c8f1c084ed5f6c50", "0159f0237085738b",
            "7a62b183236d7736", "8eb689bc69441fd5", "e0d05aaef39b463a", "81df02b6c5a087fd", "bffc3ca2a9b81e5f", "af5d562be0e1d0a0",
            "efcf62f8dd11bbe8", "6da0c9d7603bb78f", "4253db59c1f17c5d", "6ff147e8eabb017c", "c95a78b8fb93e842", "de6d1f34be523850",
            "438db4ad5e59c4e0", "4e7835906ce2a682", "998250589bd2f74d", "5862fc4b9a611b33", "8d3435de49861df6", "46843b76cf8fbfee",
            "eca7096fb896878c", "2fe67a3ee8066445", "fd3f73f898b993be", "d69f0cb2f5eed2ae", "30e83f12c52cad42", "a992897ec2f334b2",
            "b227ed22b2d68224", "a8853346f5c24e1c", "c8d829be889f7e43", "a29b0a2fbaab17ef", "8b6e41a3ee104a16", "578740400146a1fc",
            "e88f2c07f04c8c4b", "c27d12cef857c471", "804219cad3209926", "16cb3c8064bc4d0a", "87f0b6c024d3eb51", "c410da7026dd3b69",
            "b721cffa64b05c50", "99b1595ef9042c1f", "2f49afe1793bb702", "7374bb3744459073", "95b0f127acc30bb3", "28fb46f045efaa71",
            "8671c2ee14c68bb5", "054bdf2c4ed4104f", "3cb76738616394e4", "27eb1da82ce47149", "302770728544366a", "b089250784dc0efa",
            "4caa9bc12763aed1", "a4ce5b35e222728f", "fdb6b4247cf16c3c", "78a64ee7b34d07fa", "ecabcb6191f3411f", "9b7160bb22f24228",
            "7d5ea4c25928bc23", "e13c7ff99747c390", "e4c9c0f123485470", "57afaede6a173c04", "1c8a69ec2481fac5", "0fc22568fa749951",
            "87b41a1f1943d4f0", "c9b08fa24b152c5b", "fe80b8752b2bec59", "aab3df111a765c9f", "549354edb2b673a9", "8ec7ca6a1e498478",
            "09ba0f5512ed0fc6", "ebc2fc51b732bb64", "feeda5407ec4f435", "db53b8db93e455ba", "5a258f68f3288d90", "2404a167f677ef07",
            "5e8a02e2586c2c11", "a9f482cfe8349e69", "5c0b8dda06a270e7", "aafb8629d1c1ba84", "1823f5bf3b1f572d", "69b7ee346d5eb9aa",
            "16373af656e58dff", "7d6ac54d5ca8f853", "334b0feefd234bae", "7289ae30bb59b98c", "d1b845aea9cafc34", "9ec92107acc805e7",
            "ec146dcf9a835a99", "9416d789a60092ab", "31a7d664f8fc918c", "4d92a2438e4c0b36", "b2b3f340f5939426", "7899b93a00917b7b",
            "3c66f48b985940b4", "f8c8e6ff3402527c", "1ffc1cb2211d8e54", "52fe81dabd11f007", "83e9d6a97594e416", "0e82ee4ee0b3cc75",
            "75dbbdd50b782ac6", "3f0d0618e0b6cd8d", "87e935d1f84d0365", "4349cfb569df9a48", "0a4a7f058f194ab8", "dae3fa0e7598e89a",
            "188d574ed4a8871a", "154c74b0fc76244e", "69cbe64724a3c654", "6d941056dec8f459", "865fd67f9a27831d", "256db0564a80a1b1",
            "dcfbc460b475adce", "9acb87ad3de500e4", "f880f7fdd435e1f3", "753a103fe148f09f", "36c6845f6af1125d", "9fb0673e69ed5bf6",
            "49a9d816dc36615b", "c734f93af6bcd250", "2da1cbd5641f2f6d", "f2b99f16b5aaeb58", "9d99f07236887676", "55b399ca7508012c",
            "f48030c44310111c", "1d5576469f7819bc", "9e6fc4adf0f40218", "1720d904e8d3138e", "d846a69a2d658202", "b0c9f2126a96fec6",
            "706904a0cc5b9be0", "663a3b134293b77a", "ce4f55221b2baee3", "70a2b7cfb14ff5c7", "2aa4419071242da1", "742106300b037529",
            "e83f46048192a530", "1ea174b31c5f482d", "9243b74ffd2f2293", "2a8768e5d19f696d", "f70d92b5bcfe2670", "98f8f175ab56c3b8",
            "3fdfae91f8c9c1d0", "21a7ae0e8b0d2665", "5b992b3ae7673af4", "e48ae5f121d6f306", "297b54818ba43818", "2748ba77b36f71b6",
            "c7640fc36f51ef06", "d490884a4c247f56", "9c0f355423378c1e", "6379deb14afae5cd", "5ce0560fe7ade1d4", "84ff130863b9385c",
            "443cc37c160b862c", "3e765ccc401bfab1", "cad2f0578f392a52", "44cb93f76ae912c1", "db33972064bb017a", "12ccdeb323076221",
            "ac95be8159c350ce", "00a29fdb4ed969de", "e3c454717ef1cb03", "3da2b516d5e4b4ef", "e2d5692cc6386868", "6882c2f86873fff8",
            "da00c74b641ef2c5", "6f9c8237804c4672", "1d45071891846f7a", "1eb4e4aa759e08cf", "9c89ecf8d87e298e", "8d8701296ec446b9",
            "390ff11417f14f36", "2fda18f315861a6a", "655d05b3811c3fa2", "68cd36220ca5cea2", "620efbf8463191b0", "36224ef9eb291afd",
            "b66c7a77b3df43b4", "2e587dbd5caaefe7", "6a2c04810b7dcc69", "76ff50e411badf7a", "7aac3f892b172928", "8a6bbdcb3382a5b7",
            "74c47dd7308c044a", "f5028acd670c33ab", "20d18f32fc55bc0a", "6700a28c72a0984d", "9438bf58cd1f0521", "43fc103853c2a1ed",
            "19e672b45f7d2ad8", "25f6fd2305795360", "a4babe8d9b6c27d4", "af0b88599bb4904c", "137859f0b36b998d", "4110aaab1b2a4aa8",
            "b2566491f6be4077", "dec601ca52513dac", "b0e77cbd779e973e", "25d46117813993c7", "06d54f3e316c5a7a", "cb5614ad99f5758a",
            "34754f29cd76abeb", "0c31512d1b49a4fd", "acfd8a72dbb08cfd", "671834040624fa8a", "456b317d29af0666", "34d6d8000b318539",
            "c27caf48808a9bcf", "8c6c39044af5cf45", "ae8621509448b0f7", "b669a3b66fc3cc95", "fbebf6f24c402a78", "fbafd9dc745f8f69",
            "abe52a191fdfb1d4", "434129885ff401cc", "4a728c9e3369e14f", "95b24b7f21119634", "440c9eae79c7f4d1", "29fa2e6661875172",
            "34e071164a653d8e", "de15cb7f03739960", "4cb6eb2b9b03d305", "613c723478f16685", "9c331fdff9f496c0", "1cd0dc8f6aa905d7",
            "fd9030dcfa0ed098", "e529a63f654d4fae", "c2caa0caf1e9a8eb", "40c3ce190e74f866", "7f335631d8dda74e", "e9d91c320a4b9622",
            "97471594ef153ea6", "a1bbaad2e9bb0280", "c684f4ad10313a1d", "47010b1709ff6cc4", "8e961462016c4996", "b9503416b33d1290",
            "106e68bcec8f5668", "53c1bacb9edc4d4c", "8eb3e506c3d2104a", "d309831bc45bcb97", "d92dff09494e0571", "ece182b27b29a84a",
            "bc48ddf9e7f6359c", "fbbd199f1e4beb44", "d2d7a1866b60bdaa", "92b0f97f0b0e3485", "f84a0908d59349e6", "bc872b46df50a208",
            "443eadfa0ec50957", "d142cfbdff6ae282", "dd21409aff0a8b26", "8165939eb25dd97c", "2730d6d5c8c202d3", "5a5a4fa513117fba",
            "d1578cd3067325e5", "2843e06b37660d28", "6105453b8574cb66", "bcba27a1b118d89a", "ad7e1bc2d7bee805", "a6368267c251379e",
            "82e16a52b26d3d65", "98f3a9d94238c9ab", "f108047a51d4d267", "3d455f5a2af64572", "528ba1089ef2770c", "f2d11fa447722f73",
            "7357700b48354684", "ef95d256487eda2a", "8769174540049a0c", "571cd002dbce972d", "f13c8a3ed4b5e935", "876e81bdbdbc6127",
            "e00e378e328474d9", "54c7ce845eaeff19", "0621c3c71562eade", "0f426117331f7294", "f5bb542a3c13d527", "c942284db39af422",
            "931fec0f09066fb4", "89d28c121e6b8dec", "616b35abed4379bf", "cda8f82c6e0df4b4", "d101503299fcc739", "d3d5fcae6aa6fa91",
            "beeec0db9cc5c731", "4017f7f21ee7802a", "cdf8157d17888c8f", "3d5be73f75280e74", "c8b7417fbbcabc2a", "99269e99c165cb93",
            "cbbcf1dbf76666be", "bda82656806f39f5", "0a031033e2ad0a72", "3a3ddcd9fa5d9895", "fd7db0213f5a3409", "58b673b69ae9b300",
            "476fdc0d5901ba67", "4bba47086f07fc1e", "e65b9b22f3556c6c", "3bf3ac45cd5b2ea4", "72815ffe7b890d98", "cfbed863089f5c67",
            "420b777801d2766d", "d7c9476605e3891e", "e58d987450c2ba10", "8539adf30fad526f", "3dcf92595093298b", "109bfe060ee74252",
            "f6722544483fedfc", "021e4bf709687a36", "f08918d4c3d85336", "1568652c380f0010", "278ab679537bc36a", "1e09f992b786a90c",
            "c6214a0a196434ff", "f33862b9f5f2930e", "28c4437bb1e45f30", "dd5a240a1b7b25c7", "e37da0476da488bf", "8574291891e04e4e",
            "7673a6cb62307687", "68fcbd1ac3dfa866", "1213e2714d1e6a71", "2cf7538b4f88cf42", "0f717c9cd6e35a65", "9b8ffcecf2cbecde",
            "672ffd8f22b257b9", "bc64a18f0cb85095", "10237bc5779f521e", "1645cf94e5afff85", "bf26a4cf03b2808e", "432b6d0cd5d43c83",
            "9301bd95541764b6", "4179bd1a30987f55", "9c6c46f658fcb894", "456587d20877343d", "f52d3c4f69234d5b", "30f8badae2359003",
            "de6b87235377dfb2", "cf1644bf9bc27291", "4b8655d93726e61e", "0684bd79e1cea3b2", "cd1375383fd820cf", "d64593ad3f70eae8",
            "fe59c138acd27578", "4d121ddd091a6245", "55b14deaa3453b9b", "bcdfe6d8e780f8db", "b2c2a6ee7d6a070f", "8d8348e2cc80efd0",
            "6dcba5a3640e2dc8", "f70263ccace8acf9", "2f7475d1898a1ed6", "6ca3c66830634bf0", "8bfd12e7e229d9e4", "72c7361ebe629187",
            "9abec21268fc373f", "33c704aa8fc4b29e", "614d46ee8313d1f2", "bc64fa1c80817654", "418de7e209977756", "5404c93fc9d790ef",
            "38dc42d6ff484ea7", "ec6386a5bd62fef5", "9fb13e79c477542c", "5d88786b5aa4d92f", "a1a1ea17a2d27111", "a1bbec6a1a08eeb7",
            "fd3bb9151fe26c71", "51e0493547be7783", "334247b7d876e6cc", "e4b0ad1e19db729c", "d27278bbc53f9dda", "bb9d0251b98e45a9",
            "7cfaacbadc9811b7", "d704fdcc3ea7b302", "3ea0a3f4650bf68b", "37508622861855ab", "a78c82c2df6f9b7c", "ea7749a4b6b1d82d",
            "eaa3dbd09d3f5453", "47acfefcc3bf1c59", "cdc5cab0fd1606af", "9dbc5cf81295c410", "df831133a1f3dacb", "e532559c07015bde",
            "731db09fc2b6ea82", "f199e62a2de4ab9c", "34f99361b224110b", "6cbbfdcb673c8aa4", "31388b7b9ae8c4d2", "5c4404ca3aff5896",
            "0d179c37667d55e6", "7612f82551a16e3a", "522781a2f65ce968", "d86d4add82e97031", "3b68a3784e59b085", "67a334b7fffe4890",
            "832a444eaa3c8afd", "9acaa781d118c525", "b9af5697c9403fad", "484f876c98fb9178", "6617092f2ea41233", "580bedec3ffe69a7",
            "d28c7afebe3f2584", "a114f7f88df89751", "07367f0a9e6f6840", "5f1d54d0563a4aa1", "934d730947cfaac3", "92022dec11e945ab",
            "af4fdd4bcbaa253e", "1b07cbc203435c19", "59d0ec50b67a5e4d", "1cce1a19579d351c", "ff5527af66f44324", "15c4b741962b08f5",
            "a28456dc3528068d", "11b23adc7a067e14", "6eac5b844b007972", "50dcac522d2f253c", "e83b43e259c7e295", "33b5bafb9ebfcc99",
            "4f34a1dcab8292e7", "455a29065577684c", "34719e13cd390fa1", "32979f2fb0c8d053", "7600cd4642101ab9", "62ae6e2f77615dcb",
            "4c4b9d8245a9659c", "dd62d9f462bd2f6d", "24921e5cc8997231", "a078d9098ce5f93e", "cc5e45059f989a4f", "6629c851712c5b61",
            "2d1563d01f7ba78e", "c3c5ee4611a28c16", "09e6695c4345c089", "36b846a2be07e1e6", "4ee29ea2d5041fac", "2e359e3b7bf1aa1b",
            "0a5a14f4f06ed863", "676ddf7775dbd69f", "e15878885c60f4a6", "1aed8128886ec886", "f0e82df84ecd8100", "59bcb3b91ef6b6e4",
            "9b75017f513b55d4", "5be89dc0b4545705", "a7bedda86f39d3d3", "ffba89131bed9180", "697d59bb64c04fb2", "b6925972dab88be3",
            "fab8917ba6a98833", "9b48ad14907380d2", "2eef6714f345fec7", "5ade12e27afc54b5", "28acd345d79d6336", "9c85a70ca7e73dae",
            "c6a35cae98e707b2", "2e6ec5a56c69bbbb", "eb1a0d8af1991d34", "2e2ebc3ee13f72f5", "11eef797b5a3b8f1", "bdc89bfdc234d361",
            "5bcffd8aea74e67d", "b9ffe1538861f907", "30a76ed23c547b2f", "66231cea3b0ecad3", "4598907bedf960a4", "6da8fc18ba1f3365",
            "dd177d39eead4ce8", "df9fa970dc350a2e", "fb34aa8c1bb42c2b", "c82cb86c2b3cfc02", "203aee223e2aaa1e", "78f523ac95252de6",
            "0499f5e0707fbc89", "8b91f18f014d8aaf", "0044df31f71727e6", "499dc6fa4cb1c05d", "e36288a910e9ef01", "f8d3d1d184d7685a",
            "0e6498687eeb616b", "f0358b33fbc7b314", "39e2199d5b1b50d7", "47ef1e0993ef993b", "291e91801847cc3e", "6a93f8c6b8b052d3",
            "06857ca22d428b65", "6a542bf07a7ef051", "6e76beb774206829", "5c338b52863fc60b", "211eb072b183847a", "144a3093ff3ba618",
            "9d64017fb3a28904", "57c039927ce6c7f0", "6dcb898ceb74bcc8", "8f11735fbe2ade33", "9e41b4e8bc2cbe95", "31a9c6f6d7c891fd",
            "5ddfd9af79df32f7", "88e77e36e3e852de", "694f1fb5122724c7", "24ddab2d2a4c5c23", "6239621e82dfac56", "d6d22d1a1e2de18e",
            "611e11ad35ab38e6", "07c186b6d9350dcf", "af1164599a027843", "b606869ae639cd68", "71a78791f2101cd7", "1030f21edf364ac7",
            "c962663e7093e92d", "75260ca4731dae16", "2fc22e7029f0d971", "248d3ba609e06014", "d36bee9997cb1090", "9816e103f3552334",
            "995ebcf25988600b", "cb15d6db18ae09fe", "0c68df5816aad981", "f21e2d0f76559937", "4e7aab5e4b49d9d1", "21a643e465c296bb",
            "7e4556dcdbb00e81", "da91ebc3b12cce00", "971477259ad3af8f", "d1a1a55a6ca8418f", "04576ebcb68ea783", "044d66e4b81dec5a",
            "136f02eebc6ac2c6", "78c73d65443de1ba", "f2ecffbc09c8ccdf", "7c7878e590e48909", "c9ba82704e03e9c8", "2beee2a998d329dc",
            "7cd0dc43e01880e0", "04f9419fc66c657c", "e107cc4ef8bd8f08", "c6d43a522519f56b", "3f520bcd872ef29b", "4feeaab119a6f69d",
            "54dec8cb13288929", "159e9bf314dd5631", "8a8cdf0f93b4d878", "89cc7098c4b0d284", "6934e02f186e49b9", "250a0a7c8aeeac9d",
            "b163222a5a7f2bfc", "8a7ee45472740f4f", "db563c51ab2d90a0", "6905054f7b7a853c", "9ec2bcc156b8faec", "7037d18b47cb0bcb",
            "4851aabf2e8956fd", "df1f7266be6a7cf8", "b948606461eac13e", "10134ecec6f4a62b", "3b0042ecee31b545", "7d28f604304dfed3",
            "1820a27c41b09c02", "2375d942e08e87ea", "d4f34e76891b79d9", "69aa54a193ae5a20", "76ef964205219ab2", "e0fe51b29b37526e",
            "7633500eaca2ec86", "0fcc4f180bd9ed38", "9e9ea361bd958eb7", "b6925e4483609b38", "eae5923c0ed60d40", "f3f3f9b9161444e4",
            "5ec6c8f3ee52c60f", "24f22fd1d0d40e3a", "d004a0b84b02a5d5", "fbd8d8f66e058652", "acf83a8dab86b6f5", "656216a07a17e10f",
            "4d976ea926dc0561", "ad7f43cd783a8fff", "d708b84e69a1883b", "7a98df5ec8f94436", "a48a76272ee6482a", "13390485b353503a",
            "1dabd012ee62e044", "814a683b943a775b", "7ada5f8961c91183", "e2776e7f2b64aeb6", "705a345ede786675", "15a13b7fe0f440c9",
            "2c6b5fdfa4665fca", "3efc04cfb12b1a86", "228c2eb70ce06d09", "84cea1684f198521", "1621f6a19e928d25", "446c0d142dbc9049",
            "d5e7ed5a7fececc3", "d60ba15e40dcc486", "0c2f38105e68fcdc", "e685564d1ec59b27", "fa00afae8abd7a54", "e804678c2558bdeb",
            "c6d19b37f723a81b", "ccd431ac8c27ca8c", "a59e63a97a44c4a4", "3a1ddd9b9c1150d7", "b3c5bcbe7810f434", "47aca4195a0162b0",
            "62feefd74b332cbb", "4167240aa3d3c63f", "6958ac41ead3827f", "5ef659e260423dc5", "1827ea47244dd221", "f82e7ac8b14ef223",
            "f56e26ba0f9adf7f", "4bda381c523ad517", "ba0e12b0e451d3c5", "8e9f464462a04da1", "b80dcf52dad090ef", "092c8e0d9b42e28c",
            "c7883cf897e1cd5f", "7a5fad32e860f78c", "c1080bd89eee9fee", "0fe3022448d2bc1a", "fb1d51c55a0f4dc0", "e929509e30af6af8",
            "cc950c045653aed6", "e33922d53b28e256", "176c97a26945c0cd", "5943ffad5e2b0515", "62a3eaa61627e4ad", "aba6ac0253bd5adb",
            "9151df15130b21cf", "95b2de9385c8a5fc", "ee0358585ea6a28b", "66ee04862441c10b", "bf16bebe2cbf555e", "65b7e53777eb266f",
            "1d84c736732eea15", "c349b677c8ef9bd1", "759975ae16d895e8", "a98c9ca2e3204b71", "0a1945aea9ae4aa4", "2a65a575d50a331b",
            "b1f294184c9173d3", "fbcadbda4b797268", "6d7fb4099cb9ef27", "02f746a47d908ae2", "f441131ac5a9276f", "ab09eb5aa4bb3a11",
            "b884832cb8f163fb", "4b366d33c3c1cadf", "80ba06e9ed40ee81", "f951f6ed2f69afc5", "4d0742a55679278b", "351feda92b3c38cf",
            "d41cdb12baab8305", "db607720964b56c7", "6aaec210c98eeb4a", "3d1f3604b28367b1", "619c451638d80466", "3f03585bd0bfb47c",
            "c07156bfc297af0f", "5cad9e942ec3d583", "6c477ecd963f39ad", "68589cb5a921821d", "ca5ef89a40d4a959", "027f3ebfb19fde1d",
            "9feaf726d9288a82", "23de356e2a29d533", "18ce85b1a141707c", "43ce77cf1c70df2f", "77fa140e570ec99b", "e1ba3d536ffbee7a",
            "d2e7edac505ed88f", "b98ef632554340b4", "b88488a80ba032fb", "4ed27ce9b604cf18", "58d6bf1cffac9564", "595bace336ecab66",
            "216ab6f303f15a35", "5525ddd3e57f013d", "dac524b9931e69ea", "9c91cbe2ba7b7a8c", "912eaff66f5aacea", "35619a369bd4b562",
            "ede12e0ec20d4a50", "9869ec9648f4778a", "2f9dda69b8301367", "488c97468ce9dd09", "a38f7b657999740b", "6f0b56195b9d8fa5",
            "9b65f017161f8e8c", "3892c48832baea7a", "097b2f60488b0a49", "d4e009226e3f9816", "91dfd72a53fa763c", "1ab98cf261bf46fc",
            "eb86e6020a79b3e1", "a9a7ea01b975dba9", "5a7583a157a96f70", "c493623e5cb8841a", "aa4949ceba53623f", "87f8fcb83a620ffb",
            "71e7480121bfecd3", "b852573fce751a46", "c6e0f1e67b39836f", "ede611c5c895f5e3", "9ad74d11ff5ef2cf", "d42a6bab6631e045",
            "ca3dfa526f32ad41", "b2e0049b8693dc07", "d1c7adcd8c42257f", "dad03387f42a8f51", "fe98638250a96b86", "651fa19bad475532",
            "bfe7a08a4baf6122", "21e4a1ccbd28f8e8", "283bf8702857b2c0", "62ee9b748c7a7204", "7db480536a0ab9ff", "491815fd69f6cc52",
            "b2ac1ae66cf9b8dd", "6a1ba060e10f8c49", "43212f4460e0f512", "8869ace3a31a77e2", "d00ee9ff847cb808", "29d66ecbc64e8dcc",
            "67726174b96a2a49", "5add0185c54bcfe9", "bb6295bf19e36dc7", "b37ef7266f268665", "9f2f769e473883d6", "2e256165610989b2",
            "2ff9c21e0a0efbd4", "ca3f464265cfc969", "be40aa99472b3984", "143ab283ee2a68de", "9382966c0a899a4f", "af63c95e37aee2dd",
            "23ba67a0e4fadd3c", "134528f78af2bd56", "b2673df4aac6a8c3", "058a6e7d888d33c4", "d10f9090348a5b63", "36173379b2a3c253",
            "9843e3f74730ef3d", "d0afcd8add435b0e", "856a91a438bbf31f", "c1aad8440405dce3", "50bbd5bd6b71ceac", "1c4419a07d409e45",
            "1195c2184a3f3690", "1697599c62bd13cf", "467347a03a0ace43", "f984900ed21716c7", "84aff0f44aeedf0d", "15a9880c3e5f9ab2",
            "785f393385103d25", "c7efdc1b192a92a5", "9193323018667a33", "39d402eb94dd400a", "dcae74a79a0cf872", "3ec021dc99bb76b6",
            "0317c300a94ef4ca", "0621b14be7565903", "4044fbd46461caf1", "d9823b57e11ad691", "f1d20fb70b5e339c", "bb5ed85fc47cf07c",
            "b631d6baaf5ffb43", "c7652a9a67d196f3", "2bf8d3816a9fd18e", "3570b1a12f5c4a24", "6d1a6b2537c8d354", "471388947a88bb83",
            "bd12c2a1a0757cb3", "30848d9eb49519d5", "e528112e782e6f29", "f2ae616c571091ad", "409fb568a214f15c", "98de251177368c4b",
            "cb4f08f78ec031ae", "8af362bd8e8dc532", "28d9cd20036ddc19", "f1eb04cb19ddc832", "b1dc28080b1ba8d8", "929625541d912184",
            "92b6396c5324fccf", "92481d9ea3ce6398", "9f9dd675354392a3", "7f6d86e2a680fac1", "9b6ba7feb7f51fb1", "b550cb2783f96002",
            "cbf46a116aff623a", "9b033f0b1d620025", "8486bb7321e921df", "b5dbd5c3c54010c3", "cc11ce797484b2c1", "fb02d7b593e3ffdd",
            "374f19fb5876688d", "d6b7a273161a80b4", "37cb8f48ae9a93a9", "7418daefd8f6187c", "5940488a9d7bfa87", "f633e4298e849be1",
            "bbc67a36676f40a4", "814519ba48490fb1", "2e5218f9808537ab", "db11a718de6ec62d", "aab04f7640222e91", "2eee868d7b81c45c",
            "2987cd19779652a7", "1afb60f21d6797ae", "b79de0169ccc8055", "50a62d04d2a24932", "afa266d8d066003e", "a1fd8b4080255f30",
            "ed68190e321aa23f", "9c861f25a0fd6127", "a828d016d13045fb", "601e7d13aa4d621b", "09d87a545ef40189", "030e82dccda59ec0",
            "a2427fe86e5e9e16", "d34b26983b1fbe1b", "c178c03920b72dc9", "fe12b5389e86541c", "3b9fa32b29164d30", "d02622a5ded6ac6e",
            "358bcee375bc55d2", "f6f108967432d756", "bf4e3510ffb8f823", "7057248dc7e809f0", "15e531df22592fb4", "7c5b0c304c4d0cbf",
            "6370d98767e9916e", "929199498df6a321", "9a02e24e32b17741", "22cd7a33e03fe111", "dc54743000ed9989", "b1de021e687d2f83",
            "f208c7d2d6785761", "5897b0d923c99ae8", "acd29001ad8496b4", "0d0162b0153bb60a", "ce4729ffddb47004", "5987cd2946fc7ef2",
            "7a90e69f95ab890b", "e78d7b9e765081ac", "1bbe700e1df423b0", "acf96b99139dc7ee", "e35b0deb1bc74aab", "e17a513a556ee2c9",
            "688ef5c8e6337e08", "b4e34c02b045bee9", "7d4fe06bd3ebe29c", "6e8f543e823eda12", "dcdd95f823267f75", "0d5a7f3703cddf5b",
            "eca9d403329cacc8", "855ae758b353990d", "155d0130ced2e9e3", "bd2f20bfbe414da4", "9ac94dab3b71e243", "76bd28b4a42b4c55",
            "d5d73c3a9929793e", "9e7c1722c48324bd", "3591b1898eaed2e8", "39fb337375ed6cb2", "5537f24a1599be33", "f2064951014ddc90",
            "705ca10e56f972e6", "2eb975e5eb1a28f5", "59a5c07db4be44a0", "e31f16b5da7aba39", "aff42e1d7d61ea61", "783f8e65e6fe8646",
            "2b55b8f3f1a5a6d1", "e6460e2b270bcb02", "efd3acadf0178f4d", "9ee0169b7dbe0940", "49230e15bb95c6af", "163c4764523ac85c",
            "df03d02cf2e8615f", "7f42f9e7c3a62429", "81a4c24fd8462309", "73393245f5cb1457", "34d107bc18578151", "0691e092a77b2fc8",
            "de11dc4d4fc4e135", "e0c542900904247d", "633f05a47082277e", "eaf4170d435c1617", "c398a7c46146fe0f", "51ec77ac3165c2e7",
            "04eb42882e2892f0", "7d6f6e404cd7627a", "cb6475a518ca99f5", "75aeb5e5af5de280", "247e4ae7db4f3ade", "e900f64111d9696c",
            "864c805304624b09", "597f53049282e97e", "b11e3e0e3f55fa83", "ad72a20e2073f9e6", "df8de43002d53133", "e2c950da8f579cf5",
            "d616d084a1615046", "cf9af57591384740", "2f9133711c51dab2", "3d410f2ed4ab9c6e", "80c1da0987873003", "5b42d21d41743a0e",
            "339f93a049f1f9b5", "40944b50593076c0", "389770458cb93fbf", "f5beab9ccedbd5fc", "13c1de110541cb84", "1866596454ae366f",
            "37e959132c2e7c96", "b85c81c2eada832f", "c1ded4f4cf70e6ce", "43c29370fe70e38c", "84ee8651e4a91204", "97de9dbc3697510f",
            "3502739785303e64", "7f2df4434809a991", "7de49cc8518099f5", "9483cfed1da95aee", "485d4ebdc0ff6e4c", "a900c334dee20699",
            "63009251721168e7", "25aeebff4500bebb", "dfff99ac30558d31", "d8fb2b48e0b20184", "9185bf41450d5574", "58ac7d8629d632b3",
            "f34d2ac642e3ec01", "d0a88d337d03e5e3", "a461293da8f7783a", "0203ef5a162ba916", "5e1a2e6ef00c1ae8", "9a67f62034d65368",
            "d4155ee32991da5b", "e8ecace5a9d56947", "6f4e76c8bf07d5c1", "05d8e1384b251be6", "1f66767b9bfd4849", "20998d61d4305b07",
            "29f17edbef501db5", "7ba446e114628ed2", "e53ba20b5728b93a", "44d1a508e43f07f6", "47e76c0227aeb380", "78436a0e80ea6856",
            "0c3d6b3af4247f92", "ac89c37b0a95d932", "d57480a03c82e3a9", "4b3ff2dcaebdb8ad", "3c0452bd1d67f643", "6049797696aa4fbb",
            "84486c6de55a4da3", "ea8e280c018861fc", "b3aab0d99038bc6a", "9438ebdb5a269298", "93ba51c6630c6a5b", "40fc9ef2015df9cc",
            "283a2dec894f6ae6", "571bf92d05ce1746", "96ac82c6f11af3fa", "82344aff3c7d31f0", "8f3377cba704a702", "0f6c80ef8da6f90f",
            "7769681b8c7c348b", "f0af6bf21d22cf76", "b26f0c876bbdd100", "390ebab0b2d04982", "96d35f298f4dc08d", "c26fb72a6c44c844",
            "dbf7d2face047b32", "1cb57b38131ae976", "f1b71707a81f2f2a", "61ccc31564b25e92", "b618f7d108c67ad7", "3406910470d388bf",
            "a452345f38bfd75d", "f8e03ca69d798a9d", "aaaed36d4a623c3d", "b8aad85a0fab38de", "43ec4d54e6a48e03", "9b6d335963eeb393",
            "8a649d1564518534", "cf2d5ef78361f5f7", "cd1e466b61d3d711", "42036ac805a24466", "8ee4b067974cf5da", "c3fd93879602b08f",
            "f4d3ed2b181c7e5c", "178a632df5bd96c5", "6e43007127bdee9d", "9f0ec407fd6c17c0", "66d504da2f8ed794", "2fae43dc1dc3dc73",
            "f912bdfa471d1ed8", "22102c429b68f57c", "5d0fe64c91eec3e4", "1eb97531d0d4af4a", "fa49ad29062976bd", "b5d1ae63eb55e670",
            "e82567eb03c5eccf", "16d5a036d7f9d115", "1e7df22202b70a3c", "5f613c639611a894", "45367cfe2a8f9646", "22b5651ab06b3a58",
            "bb2b91e904b56022", "9b35a39365a47db9", "2303159e22fdcc57", "71a4431f5b1fa086", "e45cef145bef8d6d", "ecb60e240bf30b70",
            "f34f56fdaf7461fb", "3f7990621b6327be", "b3bff49e83af6be0", "3d6aa3c1201400f4", "fd305eef5646eba6", "f954ad1904c834d0",
            "c33698d972d8ed40", "1abf47b50cf52e94", "6e5ce4f63ffcc576", "70021e7a020d805b", "00c280c7f39ac172", "f17c234a1b125334",
            "efcd1790f917f38f", "effee70d817d42d2", "48fd31f243626011", "40636cf8f06c3277", "e3191712cd011d40", "7feae0a03c67983e",
            "db01f9d08d2895d1", "f18f4339ea0a4cc5", "ca42da6f6b1d0b70", "d958bf04fc64025b", "72b6c6cc85c5dc08", "f052ac512d5cee2d",
            "8c55951d53f41c00", "6971d90ebb38186d", "fc1dc2ce86bca198", "df87efd1704b369e", "7776fb8dc04e5c52", "0fd95d8952045ce5",
            "8ea0fdde52f4fe6c", "6327566ce5d8e686", "1b8aa9f5d75d02f7", "a8e66c86db3781b6", "110569f35c9cc2d5", "e2162178f91a0a03",
            "0718fabd936ff42f", "70fcc13214804c94", "b409737c547759d1", "e5cb5fdcb7f4d5ae", "8e0e6ae438217604", "a51dbd55c587a356",
            "cad6a6f6c01edadc", "067174a3b0077453", "f9567e471d22bda2", "8269d40a990e35d4", "8a659fff46982fd2", "e3f8b1869a999aa5",
            "f42582675ac57a1a", "5518f5c9239044e9", "e42243d2da3ca715", "8732a3af4e72374d", "891c9a6bcca50083", "a4258d9be057e6c7",
            "bb37ba3cd2b60ed3", "d7e33359c22b7a6a", "fd5c0c2b79b89394", "f63f257b4fa42be8", "38afefaacb0cb195", "96a710ad4f42b5da",
            "636f061e9dbeb393", "21100d3e99fc8077", "9ad7fc848309b19b", "595e229a0fb549b7", "1ada3e9ea5b0a44f", "e26d3dfee4a0d094",
            "00d7c0449264cc87", "b24b9e1eb4d063f9", "fe3e7c876e3a2805", "6543c5420bbb0872", "89b82d1e6c90113d", "15638b509de53cc6",
            "44df5b3cfc7d0da5", "40e2a4fd03f7ba9c", "678246fe80281f12", "cd05e3cb88a5012e", "e9da0b098447296a", "99b50a697a418580",
            "79503ef119dd65c9", "00d37167d40b046f", "24834de447191314", "4dcb3a6a0b4145e0", "42b53fa239e20d3d", "d1ffde2b6409c340",
            "f9d0c25f3ce5423b", "a573b7eba0e254d6", "f710531e75a02d33", "e6e758622ad11e0c", "67f6dd36042743df", "1c07ece2a5015acc",
            "c4e70a08fc906ade", "a7ccbd7e8d618ecf", "4e157f1595c8d922", "9cba5dcee3f69a28", "36a42029d9b89750", "e51b527ef1308ba1",
            "b4c2e99d1a12624b", "e21d35e77b304a53", "df293724313ad241", "83acb4cdb956d4cd", "17ad5cc8a0153912", "975078cb0db24a56",
            "7850f42e090a3455", "df87b6000bfda166", "31738419b3c2dd1f", "aa07ae5a2c361961", "3fd83d48a8f4127d", "7625f14fdf6d3887",
            "3ecdb14939d921fe", "318e7e11a481b692", "135ce11f1464a710", "b37befbecbb60dc7", "44682e312472f45a", "8da0014a0dfa14bd",
            "1a2af9fcac328a55", "476b68bb357a0a8e", "2d1c77b5afc3e014", "57c03f4a0db8e29a", "c3b57b6bda4c2786", "e3151ca2f59c16a2",
            "88a79948b3d4c84f", "7d020722a350062b", "0278a4c3777ecd1e", "79b3ee585a2817fa", "c89098c20243fce1", "e2f7a587f1a930de",
            "ad517fac7bf2011f", "c739e9ef5c1dc217", "49a024530978bf78", "56ecd81d64fa5f96", "2a86fd4d94910c71", "7654064ea6e9b6d0",
            "11477fe150986fc3", "1a13b25fc61bb472", "96e69866f5b22829", "b1a92cf1d4549e5f", "5e345c4b81db976d", "6557e3fcfeebac7c",
            "6a3ab8c29deb33d1", "31ba7fa932201b26", "20560c12d881fef3", "04b23abf7089c280", "a88c09c8cbc50d21", "85e2c520f7ff55a2",
            "01777a3cf5ba4f60", "0af461f3067fc0cd", "88d433cd92064c35", "75a2d44e69ed85af", "e396ec595c256f25", "163f29130954e5f5",
            "6b6116032e39c00d", "e406fa1d54bc546e", "8ae9a7401081a468", "5f65cfaad1556680", "01bf4c011533da8a", "7384180e4c8444c6",
            "20581f565c4aed27", "facf907143488e7e", "784fb917d95663aa", "8c0ee8f581dd7b2f", "6b8ba24fddac2b23", "3bb01dded663cc47",
            "57df85cfd915074c", "04b7e4576963cb31", "f7090fcddd831789", "6a881a1ea2d8b605", "0f9920d2fca4338c", "0b3a085fc04b8ec7",
            "10cc04ab1be34557", "078fb45da3c8f0ba", "201817459c457338", "53ce6d5f75e205d1", "c9d8f3d4eee9dfb1", "47888a3f138d4431",
            "ba18384255f9ce9c", "6cd840a5a5b7e3c3", "dba37effd12bb563", "0866ad09687d1277", "d5e48cb34d91b013", "0e8a37bbc8ba3b40",
            "3f2b12df2d1151bf", "6eef343f0299bf43", "1dd05f8b935f7d02", "6aad4736b132f989", "c1d38f4803879745", "9942682f46352c83",
            "68c099646c910d01", "17330084c84ec3ae", "27d97ab6d9dee7f5", "fd122ed6680115f9", "2cf59a59a89cc3bd", "2dec4c4ba6f6b8e5",
            "9b5d6b0a1cc19bae", "87252114dd4b40b2", "b236cb4b996abccd", "5ff484e3e8b06f27", "c862d7809c712be5", "a1e2312e9a1e1537",
            "66744b1d2ccc25e0", "5542dae76ddfcd94", "d009369355131fa5", "d2bf63d996fa9554", "0c81bacd2a79db7f", "1a170804f09c1b3a",
            "1d1e2d200baea071", "ba3eaaeb6cf45fc9", "b8e71551d2b6ab6e", "1ef163e40a4dfea1", "f22ccb513fb2d57f", "e1d090ad9d0d63e8",
            "19a13445772e0d5b", "77c7449171e91858", "62b56d5bc5ee4ee2", "c78006bd449c4c56", "6a66dd4e34aac4c5", "33c39a8eeb553718",
            "883c19e7f8ea75f2", "58e3dd99b6410ce6", "c62fc92ac1bb803e", "f168d56d533796ee", "99f95fe9341a212a", "46eededcd7bb2358",
            "4d25908a29ae8e05", "9b8857b433fff035", "47cb285a48ade98a", "35fcac1f1694c76b", "c9ff9c92b1bd9479", "6fa58643d0928e60",
            "9ca4e005f104bd49", "cab809748fc6858a", "e48a06085df018b3", "52fb1e5db5c895a3", "4f7d88b93a88e5de", "1e39d4e27f6f056a",
            "c0a65ebf36c454a6", "e0eae5d5e578042e", "c06c144097506b6a", "0bad6a5810c1331f", "5cb4f95d03b62b5a", "62a2a9303d290a25",
            "95a0e2122d200e6b", "ba2b3991e222fcd5", "adb7c2e64057143b", "ba8618747950b8a1", "4347e92b9b593453", "6e55190607ae7464",
            "37d0ed1dfc554709", "92a57db8cb4df56c", "84a85e2853defd44", "c77a7c9e96535ae0", "ab85cfd9553b3338", "7457cd66379b9dcc",
            "96832d4eaaed38c4", "042a44853435032a", "724925928291da56", "ce27d194963d1d16", "93db1b09606ed835", "b509cdf1a4c45d78",
            "570c26f6ee7ee106", "f07309b7f10df2f5", "ff43ad7847931387", "9bfa4e47573d3ba9", "19eceb1bb5b5de3c", "268a92741aff2b6d",
            "1434a5ef12e45229", "a9bb50f998761abe", "c990abfd81cb2711", "0ceaeb48daa4fbd1", "7bf8f14a494d1c34", "f1a9dd2f24aa7216",
            "7f4a159f28a002f7", "3ad739fd91fa7926", "39f8bd0f1a07214d", "6ec228f997120598", "ef20b577f5e1f3ad", "6dfab813b314dd5e",
            "ce09229183fb570c", "2255730074fee2f8", "8e6df202d4f8d771", "5eabafb172db80aa", "6b69367e44a939c5", "2188e89937151362",
            "f3ee791a4d66d0c5", "2ebd1aca0ca46833", "f0dee7da2f40e023", "a9fa35f8e445cf0c", "f1cc8c3a1917d2cb", "904c935fa3137863",
            "a4f6a8276e9f913c", "83662041133900d5", "4d59f9c47a1b49ae", "08ba0ed1bebe5a2d", "8278deefd70742a2", "f49e43a627017cec",
            "e0727166acae1fae", "1480cf7efa64ce3a", "bfeef1d2ad711e4a", "33bc6a101c8818bd", "ee99de1800b87a47", "51634f99de99d026",
            "ae668a9b25cf5874", "6ef873aa47147c29", "bc371fc4e751357a", "6b0e9814c6286751", "72d1f21da3a80807", "fe4489fe1a6e4c16",
            "9acda118ef114b7f", "90434e2558ac1b0e", "a792aa3bd6c3ddcd", "7129caaf77da24c7", "72c88e9a87bd4506", "089547d84f6c53a2",
            "bbe0c6fd4263ca3e", "e45bb099bcfd3bd3", "5c1c7de555d7d79b", "b40b849419fb6cc9", "26d66db9b851d147", "2aad03bb6b533677",
            "18dcef95bde2d36e", "cd87ad560d5f6a84", "76e456f5cd6c97a8", "8fd42a34cdb057dc", "e5ffab5be82431c6", "e07fb53138aabc52",
            "351f922ef9b528e2", "7877e6d7e8bff069", "8ca54dfe89174d45", "a00c0a50159e2a75", "571804b8a6ec81ce", "d2fdc5779ccc2043",
            "c13fb328615b329e", "05571e3bdbf9782f", "dbecac2a40ce66c6", "0fb84b0f2410d58e", "6e78093ce89dc400", "42798d612729ea94",
            "29b6270b6a7bd46f", "03c40f0460f16b42", "6d2ef67eb33bee47", "1d62fc0c4f3d70a7", "c74a74a0019b3042", "de0d5f744ca4b012",
            "0f0dc2a766f293ad", "b73abe8e2fb342c4", "06549ed5dc334bed", "bc6786dfe802cb13", "eeee4b0c40500338", "8d3af2c10fc0cbba",
            "b8b7ebe6703fb9f7", "7718c2ea1901bb03", "9bf2aa726d17a904", "645d4f6c644fcb44", "2e0825a251bc6f8c", "f137ceb1adb2f917",
            "39e14ff3458a3c9d", "597b37804d2a50b7", "97e296795ea026cb", "5869ceacc9c653aa", "fb14d3105054c8d7", "f06932fc264c7403",
            "0e5e50f9278865c8", "5e7f02833d730972", "17132bad2912e01c", "fcfffa434f105cd1", "448fe507d2f68de7", "be57cf769d290c42",
            "f0e4ff6076417e02", "ba6490904fd1de05", "43ef344fc6cbe315", "7d7ea7d8ae972c2e", "63ed081bdab03956", "0f74aa7c07541027",
            "189cc0ca32875827", "efd5817feb0cc87e", "6f2511b4afef22d4", "b67f7e5a4eba9337", "becc2df184ebadaa", "f05d414ef1b45321",
            "0c0e311a6198a8d8", "fe615cb55a2c5d8b", "455a1f5e28b14f4a", "c0d40f1d27f5fb62", "9e918a7f76a0053b", "6654b795ae2e7cab",
            "cc65b6e9d9850719", "04e325948c292000", "d05f0b74be2b168d", "bcf078dccb593f6b", "d7e5312444c22386", "1246c70902e14df0",
            "f309146214c881db", "fff3b18006db5f4c", "ffb29d4a5b75e6b1", "05de0e271c2489b4", "350fcfdcd860d6a9", "26a8c715fe08ae89",
            "d5b290004e3984e8", "da9a5cea26d7a9a9", "cbf5d7819482c594", "2d15dafd77f51e99", "1563e7b6de8e7d80", "12f59752e2f3a340",
            "45f2d452a78a748a", "f2e492d8aed31fc7", "8dd62ff7c7522467", "dd7dc40484373a79", "9bca02cc75adb0f5", "a8a9478be0ce83a1",
            "8b21ec1f971b7d8f", "f0cdaaaa9c60fd98", "064d0c85ec9aa6fe", "9835f6d43ec67d35", "4592ec9a3a6df5f5", "af858ca2b3c1a13c",
            "9db49dc797a0a37f", "68443ad7ab80814e", "1d1de014b5397c10", "e541830b48fa3c0f", "e7e9f8ade57652d1", "0cf38c54bd2e714b",
            "92c689270b55af74", "353531e0a5709d23", "61ecd1d6b742c2c2", "a53521d19206dbdc", "21888a51f9f48cbd", "ff7d9b883ad56ead",
            "01fb47c19c4a4bae", "cdb0c0d07f31aea0", "afd5f608dbe1635c", "69c6951ed8e225c5", "614883a149943939", "114491f798ea0cc1",
            "ab9ac19ef4de2831", "397a87f9c03eb274", "379287841e7118ce", "7aabba605eceb136", "6b95eb710f2724f3", "bc15efe5e9ffc204",
            "a89316b0e8c1c48b", "397913641c20d5b9", "38c660a1426dff88", "b2775343ed200538", "73bf59c187ecd28a", "ade28f369b630092",
            "618702cd2fc0671b", "f43eccae902d7239", "748eba2529cea590", "677bc77e6df97a57", "d378fe13964207f0", "b5903b36ad668741",
            "a2df7466e6a629f9", "04b1572d4835a1be", "4046a80a24b62841", "e417675cd9eaa99d", "a9283d36d2b13ae2", "c5bd467fa6676835",
            "4b6bf7c8d43b84f9", "890df3057596e4c8", "284434b7bcb21f90", "a068569d73920be1", "19d7bba8795ef0fe", "da23953fba735804",
            "23ab3b00f1f40fc9", "d742688dd8eb634a", "f025de8f50f9018f", "6bb8d99fe06d2b42", "dc779db82b590e08", "338bc41c220869af",
            "1849fc6b0fec06c1", "d2421ebbe464df9e", "ec24680409852ec5", "774d877fcc4b2ff1", "997c08b90ca91b8a", "b262bb83142193ef",
            "4f65db32514163ff", "efcbd5838c4886db", "9dff36a7c3233886", "8af8e5c3be332309", "52d3c8a801528d17", "593bbb8c35ff2475",
            "d67e18eed1bb17d1", "b12ece9585dcbcb1", "9daeb07833d7d254", "6c8e050c8b17881f", "d9407ca5c0df410f", "0ca4ee8c318e2896",
            "e1c6cf6ee31ec726", "69b3ccfdc7871b70", "904f875717c888a9", "dd8a745bf6d18915", "3ac797a5601a8e5a", "7468a717e6379eeb",
            "713005d520cee581", "f4fc9f491c8981ec", "56a02b3a30f7fcf5", "f732c401d90e59c1", "4cb2453acaf3757a", "f929566ee79d8543",
            "8208f6875b3271cd", "1857028018a30e95", "feb504f0f20a223f", "8543caa42c626dc0", "6cc86944f0ba9aa1", "6d54f4fa48be18ae",
            "7301d3369af1ec98", "63602f9147c24dd1", "e523d6917896fc4e", "bf845b7c4743d1fe", "52d00a1a3960df22", "ffe7c133647294b4",
            "77369d379f8e48fb", "34af11c7e2d6f374", "979738c0eb11c269", "5e6f501706f325ae", "ff7ac5eef75148b6", "dd5c9f7154ded9f2",
            "586929a3d6e44817", "2680b2e2f2dfc9c7", "2c73c88d3ebad144", "2b9baa7e3580071d", "3138680d0c3d8169", "010991d108aa6d2d",
            "dfd9d918a3af622b", "95e86672a3c6eb2a", "6d59299bd937397e", "3b52a0f9ba0d196e", "bdef6958622a2e44", "f8e4600b22d49296",
            "c5c0162d90c1e8ec", "91d2bd5e2bf8a4c3", "e2eb9a9e845ae6e5", "4d33f1cceb237105", "63526070b5589b5e", "d65654bb592670a9",
            "4481469fa1aab32a", "a552dfaaaff72448", "4257f5f68a609889", "75b72f0f02544616", "2094c3db6df47a88", "7fee0d0c4fe5cad8",
            "0149e5c1ea7e8298", "4d8d93d856835f8d", "9ce9225be00e12c1", "99ede7664657230e", "c5cafe68f1cb34a5", "05c77fd3ab258637",
            "d690d3e72a755f92", "7cc84ee112f7b9e9", "e850722dc8b30520", "084f3430802cda37", "a8d07127a4c2f787", "ef9fb29c770998e9",
            "7abffd68fa06bb38", "afed16d2241e1956", "fd39cf6632e198c6", "a72dff804f46fb00", "c64ad39689a0592a", "b757142fbb699eb2",
            "1449786783e80062", "8326eaf4f22bd53e", "2fef8aa182b2c6e5", "0f3de684644ef743", "759d6edc03f5223d", "3be8d9ab334042ab",
            "58fbd7aefc0b298e", "13fb4e4ba6a86a8c", "997aa9b450ff0129", "00dcb729afc1b929", "0fef14621b8f41f3", "23a67e5a7c353462",
            "93c206afa2d3e2b9", "17279f96b2cbcd48", "dafffebb1dd27563", "ad017b838b8450e9", "7705eca1ce83bfb8", "c850f9c299419dd6",
            "3cfb06c5a6b394a1", "7ded7db865df366b", "8e7cf7ca3e18f8c0", "452ce34e0b8ecf4b", "7321f7be7fc3bcf6", "d9fee94a286f86f0",
            "2efdd2288a8a76c1", "01c6afde8dafbc80", "2ce7075291a0a3d1", "1289175d47da5a17", "749003e4933eceda", "583fc701d98badf9",
            "b7b75e1055ba241f", "caf6a2962f830373", "9881aeca741aea80", "36ce933684522b23", "78fce01ed0949a15", "fee397c986256833",
            "5642e171729679bb", "4f09210557e3a9bb", "5ccacc0a45a1be60", "0ff635df11b6388f", "ac580651ddbeb51a", "301788bcce12a80d",
            "d4bbbadf08e95729", "0f61c2506bb05c87", "82a0247bb32131e9", "b68d43b6a2b492dd", "cf9b5870f035e2f3", "30e2fc33cd05b72d",
            "2642df5b0c74ff36", "f87cb2b023da4b48", "bd190d319ae25426", "b25940e8961e1b4f", "615566f1aa143735", "c5b00ada0b9bb23b",
            "e9c9ceba146844dc", "d272d60a9eebe336", "0c7958d54edddada", "8e276130e5525d22", "7720a6dcbf45c6e0", "78b69db96c3304fa",
            "e4f34eea2fadef5b", "412ce057db192eb4", "f7ed42ddf5f22a93", "e7be4d75e328207c", "299ab244d71ba2f7", "b94f7b62b75229ce",
            "fbca3aa89a725681", "680f4468fe24e566", "d5a0855142bab533", "fd417c2b4c7f194d", "f1ecaf635c5bf308", "ddbbd9c6115161df",
            "5a096efb29dff370", "0ae95f1b56e90c96", "cd78afbab0ade1ea", "f53c3280eb0593ac", "a01d0394794d7ebe", "ddb8ce427dc07874",
            "fe0ee771e5943662", "2518537f675cd7c1", "4dc02200cb2d12e9", "580bd1beb8d8229a", "033cdad982a7a5af", "8352a0ff20678d6d",
            "52ac3318013ff75d", "1babae5db8161320", "b66734bcf134aba6", "d02719832ebbb1eb", "c37bfe66117c9b26", "ff934b0c65d4ff41",
            "ff92b57f1e731ec7", "754fa18bfd888227", "7ac344e6fdd0ab9c", "349a622f55a49042", "0f398931e29916d8", "8af67a3f60d73ca2",
            "7c6a43b4b9c94c65", "453a65a79e8a78c0", "7d1a78764648a262", "adc9c98beadf9b11", "5b452fff05da92f5", "745e96e891023913",
            "12d744f3e4fbe60a", "14e0733344368b64", "7c41a62d90321ba4", "8953e7cad5f2cd6a", "b21774ef47a93188", "434fc3e4ea6dc719",
            "6afb20d773e6f047", "b6daa9828799104e", "9088d8b7e8a2d0f6", "eabc2442b5c5bc96", "28b50e66726944c6", "34d7576267e1e597",
            "7276aecb8712fa2b", "45797a6af43f495d", "52957e1a33324441", "c0ed0a021478308d", "07f4cd93b89a8861", "868e34d7fd363c12",
            "d88978472e3863cd", "7c5bf9dbc5501e24", "fa50171ddb31e59f", "2fbb7838ef5ef2dd", "e634f155742d964f", "aad34fb029e41e22",
            "6b43953335179c63", "3933e4521b9423c7", "e113aac336be7c69", "bd28a1373e73a126", "3dd6a8034a657340", "eabb8f35696f05f8",
            "39d724e9781f68b0", "f263dabd72081a74", "13d2cb0e01b5c6ee", "bc3150713f858bd5", "7b2ab1a1a42f14e1", "87f816e5ee55567d",
            "465f97107f23e4e4", "658d01c0e43db3bc", "f044a609c0441178", "d4cb827023d7de17", "b5e4f16a9766bfa7", "e41266573e4e8be4",
            "8e381263468f1884", "94a43426a973e522", "de3c3e7ef0562a05", "2ced58e261378749", "a975ff5fd6a844ec", "606dce7d939fab41",
            "3db4f23706228b66", "8cd0840b4715b201", "c92982beb828fc76", "627d23d737308032", "b107d8969416f57e", "6a1a95e6236674b5",
            "c77f200606404496", "e7603d7b57dec5a6", "3defca3c57f8cb06", "16f43b52a8fa6ecc", "e3f151921cc549f9", "39dd290614c9138d",
            "05cc15086465d210", "2d930494ea983b56", "34351de5551d5573", "07fd598a0b8b5aa1", "eff7681b80cb2a27", "1318437161203237",
            "4619fd1de36715e9", "580d53d2760845a8", "45b6fffe5f9b9d76", "6c6b0a313c3e7880", "0a153a0bfc66d3bf", "729bd511465e7217",
            "8f2b4f9e878f5861", "0e90fd00ef983017", "5fc3a0b651cd51bd", "ccf27ceba40b42ab", "8980d8edea16ed10", "68a91fe1a12e7aaa",
            "261e4b95abb375eb", "da066431e0d378af", "1a235c7e001ae8bf", "fc8b6e6c9f980f0e", "41c6998eb0465e3a", "1099eafeaf7f2a5b",
            "1b0fd1a4bf8d36cf", "ed4a58157768721e", "9a6523e3e56bb753", "d31797dae9366ef7", "662c284d9168bc1c", "1e2725ed74d5beb3",
            "c4b6a96a6413cee2", "dd281d9499766bb4", "34382ba6cae056a9", "17447b169d4737eb", "0614fb2a026c82c8", "5780475d6fef1ee2",
            "a7042805ed785858", "da00a25428e6bb96", "016fd111ef443c23", "48b544ab4aff0b56", "b463c66f6d244757", "cb16f40af414ac93",
            "baa5c797647c1b83", "9d1941f7ca6b592e", "5fb0b2fb3c23a804", "00b3e43041386a39", "7e622add288c8ca4", "c82d31feecc6dab4",
            "984ca64d55e47e31", "1b81685cd6cf34d4", "443696241f6ca95a", "d301c4a2ed4faa2f", "be950f553d8b2f97", "aaa9bea5373bed41",
            "4cc6e30d9ff968a5", "665e3d5845221b79", "e0b135b829043ce7", "4350d116723f9ae8", "14efc0505d52705b", "ebc94da2d2788932",
            "ee101b56168a58cd", "f4265f90bf83895d", "358d1e71065f769f", "5748c24b33eb0ea7", "a67ab5298cde3025", "6f18a747bc4a11fd",
            "abc3d59ada029549", "1f8252bdd1dcb467", "34e7eb21e948bd15", "6a261b3bd37434ea", "7daa29d0cb3878f2", "c67235cb08d61a87",
            "0615da55512572e9", "84f7a702ae427519", "8dec4a1ba41ca38a", "3dbab1dfcf4671ee", "9bc1b56f96d948a2", "e0c1736085fd544d",
            "ede1a3b4f9e3f867", "a1f5e66311c0df46", "37637af17b227bdf", "2c2d67fe7b5d7062", "a3122f4bb4b161ee", "2ef987ae3e1d7fa0",
            "bfa9118fd8b9a4a1", "3267cd7d8f10d293", "436de2d6d81a73f4", "8458bb2871715c18", "c0386ca848348fb9", "b4a2ee3c8ce8a079",
            "c6248e11c4098dac", "8a56b5900355b9b6", "3a6e51da3e1657f7", "cf25c62ceb362eb4", "ed3cfe1e8f0a16d6", "b34dc20d300c83f1",
            "17a26316c5bf3c15", "eb25c57b91ed4f6a", "32b0c61cb4121835", "da28b12b122cc722", "60b35c3012fe4c6b", "3e69d6332de33407",
            "d3e88d1e7903ebe1", "ad5c6560a4b5f538", "16449d620b6caaec", "f4c40208771683df", "2a246632df967faa", "4d193c1dd252a8fe",
            "6c69def8a7f10cea", "b1cf8b20868cf43d", "00acb703f892126b", "e8be42fad6dd5e81", "3d18c3499597177c", "f8ab543997e2ac8f",
            "fe3c1e99b5ebd880", "e363bd661093abfe", "df7cb5f91eaab16c", "fb6d2982f2093996", "ae60234d02fe53a3", "1ad87bc78a57d351",
            "4b08d8f44c3d5528", "05887df945d27999", "c6e00e559bf8569f", "8baf1ef215ba65f5", "08fa3486fcd06525", "64ba9f869d378fbc",
            "91fe17812650bab2", "04874b1b26736252", "598d272c0281b89e", "5df1c31f92b8061a", "aa8d777d75100e20", "f94438909e89fe01",
            "2258ea00806fe3fe", "18b76a2c04c5a3c8", "2debd9699504f28f", "e19002269e59fdf5", "ba4e9f380f783d10", "3180f335233ec25b",
            "391cc9ecfadcc1df", "9eb50c46bbbb182c", "8bde0c3bc53568a2", "c04ee58cdea1813b", "0c712ca8706265a9", "d9ec6fa398785c9a",
            "9745bab552f2ac1e", "477902a2c560c0ef", "f684763c5640ed5e", "d23ba56ef03fd4b0", "b971b62efd303bf0", "354fe80c085d804c",
            "b3857d34311380e7", "02bc2695cb7e7070", "6f6dd2b95c332156", "091786f3af19114a", "568f67a82c608c9f", "fc004c964983caad",
            "c656af5ecb6d9b90", "b892a8e2f048e19b", "d2fcf237d7513015", "ebdbb9891120ed7c", "90a24249ec4950cf", "f406c00a1c214714",
            "3b63a86bfca12b71", "cd89581376fd3561", "3f171c7fc796e43d", "73da197558fa398f", "869a9d9ba2ed18f4", "06b11fb5d361c074",
            "177766478b738cb6", "0db93fdbceba9059", "47aa0a57d23f1285", "b1b3a7b4dc758245", "d1f308e53c8dbb7a", "a2fd340700876613",
            "c1873473d5f4b4e4", "1a2cae6777265422", "a527e766d225f0b2", "7a2c6b9508a50c18", "444e1188c96ccb33", "eebdc137b03c2777",
            "b6d6760b3510ef35", "8e9888a2a683f42a", "a3c27fb919a6ea40", "8450be9e681f007c", "9c67f962cf48605a", "76158c277097796e",
            "e7a0f4f4afa41b4c", "aed3d6f08baadaa5", "5adb8ae17be1c844", "2f1cc8eaabd14415", "34e6b90281b48ac4", "a6358cccbc1b2607",
            "07cdaaf55ecc50ec", "85fd06028718e26b", "5ca800b4262f0d7f", "7daebfc3850e0a1c", "5a73206669943810", "f48b79181f75a298",
            "70cc2230726855f9", "7614d991051fec29", "ed09b24bb4428c34", "aa20a6d31f7f1a83", "9e0d9c06d34ed5cd", "2e0a95a41b89aa6d",
            "53debce560aa4171", "c3e2f4a511482309", "06c7343e6c62720f", "49663828d2c8c665", "36455ed99dc01a1c", "5675b54a89f4ef25",
            "3241df61dd6c58ca", "e14927ab689737b6", "62eb78f012aaf377", "2271e8efb2861938", "d728ecfb8646b369", "9518315a7724e869",
            "b1cb5976f1eb903e", "b4d50b7d6fb576dc", "5215046e5b415caa", "ada4a48e8553f340", "d2240eb577613887", "d8681906d33ea787",
            "c8ed3bc7917153f5", "d7449821738afd73", "665a5708201a5930", "975d5987988dba19", "91c2dc0866f73b4c", "16978b018f1a15de",
            "94b99de2cb65c947", "b6b77df8462232c2", "62a40a5717be1ab1", "f595a24dde036489", "b6e5e7a0fda36ed6", "684bb71464329de1",
            "64c4adc7cb42007d", "aae4618da2a3b114", "02670126390eed90", "3d69cd87d170eac1", "34ee6ce3e30c5cb7", "5d7556016b9e573d",
            "29c2e53c9c866ace", "228224cff17cba37", "724b962ee319f1f0", "5d12003c066f7696", "aa6dafe81ff04bd5", "db754c7d0af7e0ad",
            "d4fee3726c50d9d1", "d39bb10494265bdd", "ec08fd7a0f1e3d93", "d913541a23ffb0d9", "861c86ded28013a7", "f66a72f594b6adc2",
            "d4aa6768750e97d6", "e1b98f64cf662d5c", "16578711c0183cf7", "4568b181bed73b93", "9fefdf70a0190c12", "ca28a1d14c72a267",
            "560c7387102d2d45", "306e15c32c7b5f62", "f6f9d305276cffaf", "8ee8078a6205d77a", "e303fb22b4417ba8", "23cb194048b96b62",
            "ef8692a612df0835", "ce953fbabce72b68", "f2d8c6c3b44e8ab4", "8792f40ebc0a54a7", "973f571d5a6348b9", "7155b9280614b748",
            "254b3be2dd9d8d93", "696c97ce64e7e297", "c5d3c69cd219b626", "569cd6b9d98acbab", "5df033cf7c450555", "889d34aa0068ee03",
            "9d8601c79c7c9a2f", "61e5d7b6b036b8a9", "6a614a0b6f51a251", "1f15e34068ad5c1a", "8393a2f94dd07ace", "e8f397d5b3135d54",
            "593d2a7e0148166a", "f8ba3ac04bfad613", "d20e845056cc5839", "40aaf5184094ccad", "b40e7a5c3487331b", "b065f72e230013ac",
            "9d13e94d3f70c0fb", "ae84012f9a2439ee", "a0c81d3d657227a7", "321da43420b6ee3d", "6a0da90fef189232", "34f4bcd14a3eebd9",
            "2699233a46419b9c", "46882baf3a774c6c", "3f1cc5096134881a", "691d841aa528fbc7", "2e99e10a3859f50c", "da832f10e2698b28",
            "4d981cabe643e456", "45b4d51cbc08d396", "c3af8064f786a3a0", "508e4921b842460b", "e0a5d57dfa1a809e", "2bccdb4c0fd1158f",
            "e36e4c8b61d86711", "cc55611f7ddfa5e8", "f31fc915fc546c09", "56b4f3753710af4d", "7a665b8ad5cec6aa", "1852cb233542fea9",
            "8b1f6b5c06cc50d6", "1b536e2a24a3b0c7", "0c1ffa994f2b8939", "fa7b09ee1c391c7a", "78b3d66dbcff2127", "c0f7d8817ed9d073",
            "ac2bcb2d0b33c249", "88fcc613364df019", "8f016c2e3d1501ea", "8131b3ffa16f60eb", "d68973373b1dec25", "36a120db902268e8",
            "e1ac9ef4a592108c", "ee24c1c133383d8d", "802fc3e5c3332676", "f5dcfe5dfca2fd59", "7f149877638a8b90", "dfaa67c1f3eefb8d",
            "72b6161122dd40d5", "7419a3666def7589", "f47f934e8518e9b7", "e814232663873294", "b8a9c9030ed79cf0", "93884db92a8da3cf",
            "6430a4619876c13d", "c2058d50f72a4f38", "761c82e8070783e4", "07cdb7aa9cf62bbf", "15b720d6a4a380bc", "785bf91ffb024c32",
            "98fc78bcadd8e870", "0fabf333024d895b", "6186ef08955ea6ac", "3dd3b0edd4289cc8", "d41de19199287d65", "9263757688cbda61",
            "cacf4079c707f4d4", "9877a263f53d497f", "7ec2e6a36330f90a", "deec20f8f8fb001e", "b022914f026948d6", "5040f20517f245ae",
            "5f61e939cf33ff68", "82ddf665ab28b103", "88561a979b8831fd", "9c887c1f821dad28", "f9252f0bcdce185b", "bf2281c2b5459f13",
            "e82edc15176a1de7", "d02b1159c88f3c50", "5685bbc172083959", "630f4959c013de36", "6ced1bed6156b8a2", "adb2c74c4cb68554",
            "df8b772fb1f1318c", "bd6c0ab400c0bdd0", "2f77e015060d4a69", "b156786b02501925", "cd9150510099da18", "de4a2e198adb1d6d",
            "321a209915f71e70", "065f0645a529f7f0", "9811da0ff7c2b659", "e99510845b086298", "a065916189215f8e", "b1341e520354c319",
            "2e2a0e7fe824e9c4", "1d50eb27cf7e123a", "a6884c23e73f6bc9", "40354889e1918803", "2966cfa52711d104", "388369500b5e4227",
            "974459d61dffe492", "3a930bf01291b0b9", "1ee667f87594009e", "48930cc02a724786", "fe3289215e8a263e", "bc0a5c201fc9f62d",
            "28632195525b412b", "6b8a47982aba0a76", "67495fd8859ca60e", "75961893ebf148f0", "b5f3ceef3998b714", "31da0e3f0789ad72",
            "ce4a6e990d33faa8", "21241689c1d1228b", "fc6913d97f421202", "c2ed23cc22466a54", "7c5ac6bc16e32d4a", "c6410b90c78b3c67",
            "55abbc8aee63453c", "446ba2176e75b47f", "38b343b627b6e0ab", "5598eb68a000cdbd", "d38ed11d4fc3d601", "e3b30c1dcd7cb6d9",
            "343020dccac407c3", "d234fb1026d21c35", "fdffd8e899cc5799", "8f25eb4b61439af6", "49650af5e5b82301", "7c6a184f23dfada7",
            "b09de4390042fbf1", "233dbb58ac305fb6", "7892b45598a05526", "aa4dd63f88ac30f5", "cce2d6e3a524e962", "aec6b2cc3f09cd31",
            "9b60259ce436e8c8", "841226849e74dfe8", "f62d424a0001f155", "b65b5144ecb8408d", "8d825b3f88f4b2a3", "b9dcde76d6ec15a4",
            "0342996b8fcf2761", "0ba08dec9ebeb3c0", "a0b60eca408b5c52", "a162f68b97910c23", "33f7c6e23fc80193", "c3c62099ba89cf9e",
            "ec173db95df36b2c", "7e895ea35ebaa3b2", "ec75d9cd381983ab", "44bdbb1c0993a411", "d1b91052ab55cd89", "033d50d81c2c4976",
            "db9ff3f560c042c0", "f3c72f1b31ba68fd", "8d43455c30252ac3", "40a77ca6d51c5249", "85d225c62f0f7fb6", "1f582500e4fb91aa",
            "52bda9a17b25ac4b", "3f1ddc67fcd8f2be", "290d7b03389e5782", "c7657f903f95e14a", "c4bd14862399e0a0", "9f08428083252daa",
            "a9d45661b5fee71f", "cbac1543a28c6684", "110059d28d2d3340", "14df835f15b03fbd", "475e39d6a6bd63c6", "de75ec695cd211e0",
            "bceec9b9b8d3101f", "11718b8955684d04", "811427c1b1854aba", "cc45b4be7609761a", "88ff569aa988719c", "edee36b095d3cdd5",
            "672d205424d4ed2d", "2a00e158fd0c87c6", "e967ae5774f1f5aa", "34679386a0f95b74", "5cd9368d903cec76", "4a4c06f26608f2ca",
            "e16c4bfe518c78e1", "577696f2ed52bbad", "f32f5843fca9ff1f", "734838d1d33b4d63", "f83a2ac1bc3dce71", "e79777613e8ed937",
            "047e9a0a13ee60c4", "91edb0908178f96c", "68bc26c4e7ea4315", "450e4bbb456b30c0", "5aa76ed213873592", "f2fc914de38b5a7b",
            "2a250835e595545e", "e8341e360568da0b", "6a97d252b787ecf2", "2cf5c03164319abb", "4de0e7d329abc96c", "9214a2145346eb18",
            "77714aecc869439f", "16aef358120eb6e2", "e6ed1ac9191d22be", "cbfa5741ea37457c", "181ee2aa03abb96a", "7793e56513fec598",
            "389c200bf5c57e64", "21e0a8a5f9760385", "312b5c5d5d39af87", "ef44c17ff19f56d9", "ffbb5253c4051867", "b783c63a0ca02031",
            "6f23d9b8861c5c86", "469b6b6f8fc7065e", "73a791b29e145646", "71a7a446ec2ad3f4", "e320adf450596727", "318731370a720025",
            "ce019e1d06c591ed", "ebb90dd280933c85", "62fab1322a9e3b9f", "4440378cad30290c", "39ccf84471bd5fd8", "8f1173d4d7b4dabf",
            "1c7e1c8a174d6fc4", "bebfd021d7e6fff5", "4369c1b47424d302", "1bfaaf824aace3fe", "65d58d1852480e28", "a9457ddd81e0042f",
            "115988b85d694e5d", "c78b90ac080a97e3", "cdc06c00ab28beae", "f2ee323d70e84633", "a9913a89e5bb51c5", "caf999a427d71bdc",
            "793788f603cbe397", "8147180f99e657ad", "5d305f04ec146d38", "d356bd304520b119", "6e3c5a1a52acb7e4", "3175f8b786f267ba",
            "c93ddeb62c2111fd", "eefc8fcb57d82464", "101e5b1477bb43bf", "e9f45d60d3286b3c", "2e1f72828010cd38", "ff806b17256f5658",
            "9a434e2c3fce4b79", "ee24fbe168c4ee68", "93c9772f3b5e282b", "b6d813cfcfc81cab", "5608dd03cf4ef008", "8b9f14fcd03e1ce7",
            "aa35bcc6e99aabde", "886cce7ec50d26ea", "fc5a7be2af1d4b1c", "503d01cffcb96d35", "204099a6a3958b8a", "d317217b43c3d1e5",
            "651e0a11f24f4240", "83492c1662239c9a", "d76b0e386f190e10", "d6c65d87a9be7da9", "74d4d4511cf44db3", "ba1421fd547649fc",
            "0a4f114c0f5fc769", "48ab2628cdd3a712", "d5f54ea69fe14e1b", "c346629bb8431657", "f633e44bf7b2a2aa", "a5e457934b2d5b76",
            "d55b4f9b54de4a7a", "b20d4db94ef8ff51", "a44cf75748ecd86d", "c7c3dd2cf46be457", "5bc40b4fd6808671", "33812e4eac283c13",
            "af6963810a0090b9", "9836024f91abbdd3", "ce731b7185a3fa0a", "6c7141de13b62d50", "80169be51a170c9a", "9e16af8530f66d1b",
            "c20db7e834c3d5c8", "5b175a0f9d86debe", "74dfd5d5abdf97fe", "ed078d3ed3104751", "6c04cab14ce98f4e", "00720b405b2ab7db",
            "0d4129c913745ec9", "cd3799b5ea8692c1", "8d66d441fe7ce9ee", "27dfc62d1f193a8b", "cb3726c054fb942d", "251bb22ccc9605f6",
            "30f0fc9b424db111", "5111240c84857155", "f2c3a642179f3f25", "d95607a8034faace", "da5701f0216ee759", "4ae9f90e8419e7c4",
            "7746b368219a787a", "3f47755c5a69dc92", "c0e2628882e3c46c", "a01af66662e52997", "aa05cf12a14cbe84", "2b5ff1bb793d316e",
            "a1c56b2c4d724961", "2934372a6a9d3e08", "c922d54e67916bea", "347a40aaf598901a", "29e24116fe9cd07c", "3c7d14fa7284f3ce",
            "d4a10d0775d28097", "9fd15cf06aef7f0c", "3e6bedde57917de3", "ae21e00104fe12f9", "93484c0593377886", "269496f30db80f39",
            "20cd92eb65ea9bba", "d6a0e345a2e09ca7", "cacc66e81669a0bf", "8acf702412e7e4a0", "0727603c34cb8367", "d54c22e3f7c31ef5",
            "88d7de6ae872e1cb", "6ab006f9c8bcc202", "04c71c54ad4fd323", "3ca1f99677e2a2be", "c3af72ee9e43d5bf", "7334fec729dae8b6",
            "e1be509676bbffe9", "821a92f5db04010b", "ac87d35abff0a028", "fec25444bbe45bb3", "2090ca43acdbc583", "b7fc13543a89add2",
            "d7f80aea5fd503a9", "ab4281ee86827693", "9ce010eea78b33cc", "25619ab1e2fb0768", "f397b9e5e7539458", "a52402ef5cab9854",
            "c10b908acca0ced8", "8913bacaaf1a26df", "2bc2629be25fdc60", "313385e38e3b3006", "90d93faa83571d82", "0d323ebaf2facf52",
            "94edf61a51c27b70", "45b2ec5cc28127e3", "9aa0b8b5f4fc0509", "2d1e9e5a701bd29b", "090793dafd862f59", "ea3f032d759e3784",
            "afe6f59d1c7829b7", "d9790fa0ce79e3f1", "a89e70309e350bd0", "97a459ba63dacc48", "4e89e89b13bf245f", "005f0e3f475ef5eb",
            "d29296c7ea9d38a6", "6a0904cdc4088e41", "8beb57aba0331501", "35f8f4f3e3886842", "4b625ddc446d7cb4", "2dc79b78d0de6321",
            "ad11abbf5107f232", "383e5cb214f863b1", "3068cad713a35255", "e848df9b94db1139", "4c374857d78511ec", "a3e4d0d40e9f74ed",
            "8ca2da688d7e1396", "819506c52758aaca", "a946acab0b9b26c3", "9ce89c0560be5e35", "0c482c41a55027ba", "3e14b051326bde82",
            "071c9868fb39ecbd", "31345050b49be1be", "b7ef50a2f714019d", "d6801f7b4827b649", "d98a87d84f9fe287", "9d10238edda2c320",
            "a717128282b4599d", "dd38110933afb54c", "c68421055b8054c9", "1f805162f7b3fe49", "e30cf244acf86898", "8adac9bbf268ba5f",
            "b3093dac58f2c689", "df32adbc3dd2dc21", "2d99538a3df0255d", "175cbde358243c04", "230a21adb68afd29", "1a991851691dec9a",
            "d2d3f35fd7193a0d", "41477bf4baaaa243", "1c6b6c3201ecefab", "dbe91213feca4345", "cb9c2861d6a93503", "80354859ccde145a",
            "681efb6c57094ab0", "297caaf8ad83b326", "4f14055b6340f661", "b6572e01c366e41e", "34a7efcc5c8694a5", "ee91f09720837220",
            "c474bb1ad5ad80a9", "2a793bc71aa98180", "c6203dae71302299", "684a0fb4e51899b0", "4abf95e6110fe0e7", "ac66f146d8b5606e",
            "b4fe4e8b3e47a1d0", "367e59f338524746", "d10f053a40ad4377", "e94c4e6c50729fec", "99d91fb1c46ab333", "875bc5d1c95dfcc4",
            "52d9fb77ddbcd6b0", "9ab87ec105b706b2", "4486a66ce30f481e", "af55519abb47d0e6", "1206414522a07276", "dbd83c789d6e5bc0",
            "0e54cacb5bda9f76", "0d9d140bf1307ad3", "b8f13458d6c8fd3c", "6066e2c8bc5c818c", "822a4bf5fd1f845c", "da2470f38e2571a1",
            "0f48f5348bd4eb6c", "bc6c2286e87852dd", "90bcd578634331c3", "c0a61b5efd697bd3", "47f87db53067cbc9", "868a93b733290d02",
            "060351548fc62095", "4c86063684b27d76", "2996a2d811660f76", "96f741e216665817", "81b20a9fce8132d8", "f48dd490ce23b51e",
            "b5f0e3e204e29ec9", "e07649f692d8ccf2", "391c976baf5a9577", "7c3198c3f2b3a755", "e1ebe9d7100af8ab", "d25784ffc5d120d5",
            "d7293df3a35993fb", "109e1ac8469be7d7", "f93b99922c1a29ca", "3e32b37872aed947", "46a7cd5c9aea6821", "9d4465c6703df96b",
            "11939e030b245e58", "7a99d1852179692b", "d7b1673e5dfc4943", "64c890a67d6da183", "afae50b72adaaea5", "423b949beb049b08",
            "6d04d8963187fe02", "48991a658d251315", "ef600aa6c853591f", "e8149a430db59aa8", "fd5130c1bddbb78f", "6c63d2dfa4f8be95",
            "e8b04dfa1ab0cd37", "050d9eb13dd9cd97", "b89b7524c8cc9dcb", "f97f5d60bcb42cc7", "871993c34ee9c797", "8b1a7fd47003cf1c",
            "71a2a66f17b3c598", "de15c0d1da6a43b1", "2ceda9177e2ac521", "c62fc2f0f1ed7474", "a37d4c0693f70d25", "a9f4f149d3e254bd",
            "119af2d0a78d9964", "50c0fe2765874eb5", "3ef7769ca4472848", "9c4e61f4d9034846", "d468ed6d0a0c3704", "63668930d70bdf86",
            "ed52763ebd978b8f", "1cbc395a2fa9e652", "c7d6dfe20c39655d", "1e5794913eca406b", "76e28b9f06c9407d", "acff8cc39e2af171",
            "b1e87b7757b7972c", "7b6348381657224a", "0198f548ecd4984e", "ef745f9fd9260f06", "c34ddb8bd5693d1a", "194615ecc91e4186",
            "8e7e50c6ce3d3e12", "24cbbcb58d0c0c39", "81461296476c9eba", "546eba2dc5654d64", "ce376a958c47bf9b", "704fb6b5b3bd3688",
            "f68f8256a65336be", "9f05fc3f982e04e3", "1746a7589a7e486a", "2fc513d598d52a98", "5f5be2e4672599f9", "113a6e8c41dd2a94",
            "825bd61d14bdb3ac", "f9243f0fc1cbb3de", "6a03afb36168c18c", "ada389edbe238ea2", "7e8c40f9e74bf4ee", "58d385abbbba865a",
            "0d08e95f4713bbb2", "1f33ad726f2ff344", "d4c4adaa1b70feb8", "6a176f7c0202411c", "d6abe4d94e82f456", "f0242e5f93b1a39b",
            "64ba89f1037153e7", "6bf79a72aaaf6548", "cabcc4c0b8791aef", "90361a7b4e1525b2", "6e80c1f808984cb6", "32d451b6e65b034c",
            "5f0d0367a04c00ca", "26bc02c29391a8b4", "8243a0df825b0965", "3efa460fbe901998", "3b237d09287f7466", "f489df0d927a9ff1",
            "d0d91de14730e8b0", "617a6e610610d8a4", "eb6c723f93efd1e1", "076dea9f9e777eaa", "c6cae8ff67d24eb0", "2edceb3021b11bc3",
            "5cc4a8e9c69cee36", "fde8024a6fb636c3", "a86261628793ed86", "b0c51978e7568eb2", "e421c0b6b7d4c1a1", "7a3bed575d9ea7ad",
            "07fc0a32df5e1a50", "32bcafa3486297c7", "747bd1b0966ae018", "1ebe401766e07a78", "a0bdd3481aac9cb2", "b07067f9bb95b135",
            "026d73f2d3498286", "1ad0b3ef1e9cdab5", "6f325a388b6f6599", "f1f4504da0bb626d", "64dfac15adb02cce", "4b4cbaecd0b073cb",
            "25dae8466c004afe", "a116799c85235670", "25159b1f88da1534", "ba8e1976c1244939", "1176009f7fa54bc2", "a511e3d0c4dcdcb3",
            "03dbebcc3d306a9b", "c1bda4af63687d5f", "149a5b8750fce080", "e27a80f9696bbe7c", "5d91cde3ef7558bb", "ec46fffb8400914b",
            "5c5ce89bf43e6d45", "225958204853fd65", "1e0f175a285bdc48", "61f166a818ba189a", "f2b41042ccb876a8", "bd63bf232e75dc5f",
            "17df50b51a4b63ce", "41a4fa9bcfe2cfcb", "19df942cb8ff38f2", "4d3fbbbe956b4e82", "9f413dff045acba6", "60b2332e9cc1c20d",
            "3359fc4ca523ac9a", "c08d852afd5affdf", "3de52bf5fe7830cd", "19eaa4b86a0972ca", "8fbd318ef135fea6", "d414ff6d3e1fe68a",
            "79cbfceccb0df9b7", "4bfd03c0b6f34876", "71d6e44c652a4b1e", "3c199bbb08a2ef5b", "08f03e02b70ae42c", "0b30dd61f7d7ba97",
            "ae58075503cb0646", "f405e1b440ade8b4", "96d1750309202dc1", "8a2799df1e41655e", "cb1da2193a7aedfb", "d4ed698bb62849b3",
            "23cfdd67cc4fcc75", "f9da16db0fd9a81c", "3d0778dd038d5a49", "40beb0e897b0b095", "c0d6214e660a2fb7", "fb3873af80faa009",
            "7002f2e345eac15c", "0f5fb3cae74680d6", "f22a628ea2f8692a", "58af65446c39eb33", "2ac5f69e71232518", "596214eaf9f9f072",
            "5c4807763efee9ea", "52fab2906553cb7e", "6daa138fed5160fb", "f8a19ee5ae02ea06", "4477d84539a28fc7", "802a91c9302fad76",
            "711278cd91fdb6f6", "b21480e6b956bfab", "2ce8b0e554dc8c77", "5917effb45fad126", "75e525efd6e21b23", "4cc9aef5de2a1f2d",
            "eee7ae8d18e94a44", "2d9afa7c7eface31", "4ff1967ad5a6c6bf", "59a1e7a6ae762198", "1adc6836c0ea2ebf", "be6c260e187db5a9",
            "60d5e638f63e32ed", "14d7e490481ecb16", "38d0c5701060bb22", "b2ea53a5aa019e66", "c12618583069714f", "7f0c38d565a45965",
            "f1d995a7219e783f", "e061273351f30ca5", "fe60b66ed8c88e41", "ec5d357d111e9495", "f6783a56a8eb732b", "19145894e30a01be",
            "bc83e05e42ede1ec", "a8048cd7c53ca84e", "e53a02a1d37442d0", "bf0a0dcdeb7de74b", "c837193b2d2930ff", "b79e18262364e1ba",
            "3a3be674d2e91b17", "8bf0908316548218", "34ca9f96bdc899c3", "38105f831817697d", "cd497253c7c2efe8", "53b37339397ba19b",
            "5410395ba3686160", "4e3df9315dfaa35b", "657b70faf89b5e5b", "00f945b778435b64", "5af3e174b0220f7a", "51323e90b2af48cb",
            "d626b6cdbb083f68", "80ad92cb22cb19a2", "e844a10bde178a92", "07aa72c80030fc0b", "372047e9a486cb30", "a4418a4b28189749",
            "11c3a73f817af943", "f36828e791448172", "08888be095689ec9", "eb9ba29a9ed38a52", "d62913084609ce73", "ac5039cc221bbdc5",
            "d37a00138a6054fd", "a7a0f554047fc5f9", "545b701fe2271b93", "220c3fac2f9afc8f", "23ebce503e2df526", "b0db8d66d7d41145",
            "f936637661da97f9", "afd50d7f8cd6df6f", "cf50eaca4e57f0ee", "16802fd0214333a4", "dec609a5081695b1", "1cca586b1e698980",
            "e74e88e99ab432e7", "b6959769b2f496e6", "bbc7463f4a2ac4a9", "f67aed360f54793f", "9f1cbfb8dbb815f7", "5aee22d9d5216460",
            "63f3c33648d75836", "2314c054e702b43d", "57b6558f0fe9b60a", "e15808e5f761a687", "66df047e578c4137", "8afd448083c85a54",
            "c7977158b08b3f5c", "d6c9f61da5c51c6c", "c8f789c276b0fc6d", "43a18e4e769b1806", "a5445925382614e5", "caaf9eb50dd5c3f0",
            "19c5ed6c8733961b", "6a703350bfb83e31", "ddf7a2554813c496", "558cac7811760e68", "d98330393746d90b", "dfa3c6571d96c475",
            "4011ca6c02db21b1", "cbd0a4ccc93b3e2f", "d1314dbc96ca3662", "413be0ec689f240a", "015a5e7ae08a9d69", "8597770cdfd796d0",
            "ad459c0cb5ecaa6a", "3524ae319d51d802", "0be25482df2dc2fa", "b04aa9c396616f5a", "74df22dfc3a16489", "f648f19e80d396f5",
            "bdbff13e952276dd", "a53ac44ffd673519", "cdee2938e4030362", "09210f6d37e842a4", "519975358cdbaf1c", "aceada65e2970655",
            "5a7c043581e11eeb", "17c784802d34d080", "71d451aa7a5b092e", "28b15d6359d6202a", "ba682fef242e8217", "88c224c377aeeda5",
            "a0cb78e0e907bb23", "eab44adbd46776cc", "745ece0904bfd8f0", "7d8d1b7b7a1de0e4", "798d077b0d044ef4", "2ce68f7adf39e80d",
            "d41262b6c7b6b520", "1028e62cadb77bc6", "db727ca3b010a5ef", "1090e36571df6cc1", "c9f0c2a762bb1eb9", "039db9e822e1d464",
            "527ff5dd65d7609a", "4a74ba1211299eaf", "8ab4f0a8ef0f426f", "7664e040417eecad", "1eefea2e6c23d849", "8c17e9497bff9954",
            "da92a1e799b98347", "02cf6810a349854b", "3f66ccb24f7eec3c", "60225bca1f7914a8", "02fdf30334e5227e", "41bace9a53e0dba9",
            "9e77e5c2ad6aa79e", "eb175be0506149ad", "13b662591ad66dc1", "8e91744ac2fa50d8", "7afb851f51ea6716", "bce23f5fb49b63ed",
            "ad021afda6ebe037", "d356cc8f8d03ef99", "3154a0d9548f0e6d", "bf449ae54afea1ee", "4b5c674dd7fc9411", "fd7e0cc3e73b1c5f",
            "dc9937f89b913db1", "ff63cd6f6e64f48b", "732be1326de822b8", "d0e44f20f8b1871a", "3e98d359c2c14690", "31273c5ca1850b38",
            "88037915676532c8", "0c2bdc6fa6ccf7ec", "448c9aaeffb09d1b", "043ae770f8075688", "75c57caafb322e49", "8551c271ae4caa3e",
            "6609551ab75cc524", "23bf1295a75ba5de", "4e1be0139fbb76bd", "3d14108eb7fc4859", "b1729ed0c5865489", "69c7d654cf2745f5",
            "3ef5cf74811bcdab", "188b8482262729aa", "af6fa6fa8c8f33dc", "825afa12ffb5b7ab", "d40200e941590108", "fcf90a5bacdffc33",
            "e37a45aaecaef63c", "ac5162476b1297a2", "3e084ef1a359eac7", "a561f86f0bc9515f", "215ef078f1ac390c", "a2b4a62821cdf083",
            "a77c67d1567d8acb", "3b516522a9e3a890", "07cbbca362c0cc33", "469092f936b8f0e7", "dee7b6cbd523b753", "af9fcae9ed0a229a",
            "b1ba02ca4296b143", "eeb62096a3931568", "07cf28fadd22c98d", "0f8ac15f6491750d", "cb498c6487e67b26", "58f2124a6ffc98fd",
            "7b6b7d8f14fb0164", "64d9218a3b35e03d", "a115ec1e11dcc7ae", "9e0b5df6f979528f", "d82f6e4f3a1dfb9a", "86ffb4b74a4cad4f",
            "08070074b3a84597", "ed2ffc9a9284d947", "17025fcf16eb2ab4", "859285495c2d6d56", "90cbd1325e8aa599", "e5b4b87c71f04e67",
            "94a1745bf4281f45", "8f904a3a9f094114", "83d1c5b99cb7199b", "34250379554cb3f4", "6901dd3b7eafa18c", "72a48d0ba2a699b2",
            "47c130ab5e2e3ec2", "f343e300f804d5de", "afe375284732cf3b", "05b2a36b520dd782", "8f1a47305b95ee4f", "9e0990cab4a060af",
            "0c8712ac5a4ad3b6", "0cfcc0a75c496869", "25cda61aaa92dfe6", "9090096a7df2da6f", "aa7ff65d480c1a7d", "40257d1897762165",
            "a5eabff2db017b10", "0528deb864e59610", "3c515179604bd08f", "0a3f8c5b955137f9", "945d18ae38682ce5", "84c11799fccbbc63",
            "86b546f812d05a9c", "47a74d5698f9c2fc", "179a091349056c75", "008b41b50c0a8059", "28923721a7c8bef4", "af902ab3719bd720",
            "260852307ecaa3b1", "9c84aa0a212f4724", "e816f3fea2979d6b", "8673bb6497944df4", "0e50b71b902bda5a", "435e0891d2271313",
            "0fd518e6e017805f", "c3b398d09ec5a11c", "aef118e343310c50", "e0f1aab458ad1acb", "c13c3da02975a8b9", "fb3b8c246be32952",
            "b516b664082cca1b", "7679f01f18a0556c", "a1b684b53ed359c4", "0cb158bd8a1224c7", "bc32924455140c96", "e1bcfc9c922920b5",
            "11e6241284e8f281", "db24f0813cc30a1f", "535c09e7ed92c0f9", "b7a9ff8b4d8682d9", "e5c7d54624a84488", "6c0b1779591e1ff4",
            "c9e95b0652387b66", "d5d44f8a36b250d8", "7294475588fca288", "c06b4a9c994caba6", "13cc93081abf767e", "15040a00902db678",
            "757c0acfb4cdcf16", "45c690c364c81a63", "6ca031511b6137a8", "62d9a240590318d1", "888ef8c5e5c17793", "55409af1f9d44c7a",
            "56f401306e42cfe5", "6d3abd3961d33b87", "c641e0336bd92dba", "7134d900939eb1f5", "91cabd61f5572ec0", "2d15663d85701967",
            "8095b9cf7eaa43c3", "e6e283683ee91264", "92890eb6c3f2da88", "a2bc1ab14437657a", "54d7cc0d867706d4", "823f54af4a978bcb",
            "13c6951352824054", "e8791e3c1590bd9c", "3d12e87485bd743b", "f028adbdf0348863", "6095b699a46e97c9", "bf4a95c909e0dd3c",
            "abca95ca2ac03f4a", "14aaecf35b68c3ff", "216ff48b1677070e", "a87870bb677fa087", "95e9ebe5ac1b7e9f", "58f4ccc6cb047261",
            "0ac035c5d5fe7043", "159b5b390c1dc1ed", "ffe818399c39b16d", "8f904e2f5bba7ebc", "66af5164d404e1e5", "01b0a9d5d77509f5",
            "e7af3ed98b45c963", "fc52adf6d722af9a", "78b5c23a18db45f1", "281778d97e99b10c", "e63d4c0079bd21c8", "e207b2beaf107ed1",
            "20cb1d273ca02885", "5ff90b3e76644c46", "63a9b4188731f2de", "006d27c5045df487", "14954575b850e680", "edf60cda5ff1cbf6",
            "55bff6fee40140c5", "85de09af9ae68263", "7c0e5a036b2c3ff6", "79c4cf70a4260c19", "72ce3765d7a70107", "c3d4190ae1d2c0c2",
            "675ba7e67c57e325", "f2f9432ce45285a4", "ef5f8006a9d22d72", "7bce8c75a23cb006", "36ec49a73c7e070f", "c395aab0b8ad4997",
            "37cf429e09537603", "e1c1033c707d7667", "8ae45aede691af8d", "9a5a4d787b615239", "076b5c1eea4791d9", "6499ede5c2f340fd",
            "61b31923f5c57b1d", "937db2f18e09a82c", "68925410df68835a", "f8006e434be508a5", "e21a3ec116dfe337", "9785a943b1e7fee2",
            "a08b0dc085452b4e", "04a8571f8a440e62", "9cfe1f592870aa74", "b7aaf71053fe8f05", "ffc2a933b73423c4", "522182d8e78b5a95",
            "afc71f80ba471e18", "6ec948d3933e3623", "56be084da6db7718", "85378dd3c2019f7b", "8a19ecda710ee4b3", "c849aeccb28e1027",
            "d0c5f28a2e8809fd", "40f3f527fd37e53e", "dbcff381286918f9", "b47eea00ed32aa5f", "85a2ccda0cc08ae2", "8dc1898e3bac18a0",
            "798e05da4b500496", "ba98a3af8037bebc", "b7e40e2d7c86f80b", "5ca9fe9bcf0e3e93", "97f2cd630815dd9c", "026cac138b165961",
            "ca680f5240c341df", "9bd5e4f125371d33", "ecd17eb50bec21cd", "91a4f34fdd132410", "600456e0c2227abb", "d83640104d877f9c",
            "4fc6acc87dcb8140", "8ab5fcd1b706708b", "123a81dab89cbc5a", "905f223cfb4f9af4", "fd6cf3f271e62bb5", "6282e19c9792d09e",
            "339179e590992a79", "5379104476001de4", "494cd1ed99a54262", "17a8fb406026ce73", "ea0e587708bf745d", "73873d2803c7b631",
            "a7e08fbf5ee45600", "8436c23795862ed9", "d78881fff872d7c9", "322af1d39fb51a40", "265a5f485ea10bea", "2ede24664efd78a2",
            "0ed8263c9b3d778b", "64f01d127f8f4328", "dddb8042190c35bd", "4261de8f96d91695", "a9a3d17040a92e58", "d8052a244c14eeeb",
            "f7b6b6ceed8e2e26", "6f6161537f861b67", "dd5dea7771c5683e", "7420220cd556bdf3", "775fd15584226a17", "02b93df548dc386b",
            "f7f17f85f7e61ff2", "5d0daa021b162ad5", "a88ae2390a571a27", "d5d4f1a4bd9a96a2", "7fe14ca240fa48f2", "fc76ff056184184b",
            "29bf6a6b7ef6bf8f", "eacb4a330d75d67f", "a49ec7a2faf9fe03", "7a3beae381e516ad", "7b7758b9fca97ce5", "5ee0b404a1f9d28a",
            "0a09e3c64e887a2d", "978f1b9a5ea8c1ee", "66f231b3c3a79c94", "3b7124e16dd96246", "37532b76d80e6b8c", "bf64e175701a6b3c",
            "25dcd1001f7eeffd", "a8603710aea91b39", "68b2f9f2bddd3ee0", "63b342ece4174bcc", "e33cdab7a74e2e76", "d0b1e7f5344fde70",
            "203952ee27c4d106", "812082b657172834", "f602ebb550e1fa30", "73917a91114577ec", "e2b681c88b42bb33", "b01d46198f2aa288",
            "8d4baab255a2691f", "d101d901134649d3", "cf588966ff6d1fa8", "1b8dca1abdc7e248", "009636bba12ccbb1", "4ec6e668009e34fd",
            "d67fc8fb6540110c", "11770168be40722a", "b8335d30984a3884", "f137af1aaf47d99a", "8effcaf70a0bcccf", "72dc5c96cc6c709d",
            "cd3dbe13d22b690a", "e33bf99a5d6a1142", "45efd2f68d02f498", "d7b3a00ab06d13b6", "a5048d1e54833cbc", "a5c214c3465b1c92",
            "cae6acbb1db0e4d2", "54220a09f9d9d515", "daa1c91b827414b1", "344ff67fceea494c", "300fb6b402e6c2f1", "c070edb4585e4b2e",
            "9b1301b963aa1b63", "602d696c16f552ab", "8c03a8de650546bd", "e89aa48f36998981", "68f208c3430fea01", "0e189b977fd0c98b",
            "c99c54b3e9428dea", "37af26633edfcbc5", "1ce4f37c7b378429", "e4295035f15958c8", "51e7ab24710acae8", "97a5b1cdea3ad73d",
            "35487794cb26864f", "b2a96f86d474b7b9", "a95d11c3e536d1e5", "b390dc3f26b86e1a", "6fee14fb75fb3e22", "7572ba08cfc7f8e7",
            "2ab7ec6c1688cbc9", "031e678ae9324bc0", "6cbf3d3bf5825818", "e3528620f8bc0fa0", "e1b9f00d85708897", "5eb14063053333ea",
            "b41706160abdc066", "511807a63e66965f", "ab3ca129f3eec184", "78a8a9562bad335f", "c3bf28e33c3f963c", "3e6fd9f03b4281c6",
            "82657cdb5887b5fb", "6ba165d408da27e7", "8dc0b0544b4b2006", "f8c47f4f24f58177", "72813fe90b601e85", "69f3cdff3f323b1d",
            "1c07d02993d2e47f", "380f2f557ac33f39", "613f78c6a3dac017", "d1a8988adcf7e61d", "8e669293dc9f2c67", "c46cbf70a6b50c04",
            "b2bd2d489c3f7d85", "013b6e92b962e024", "3da245d4ef0f1e91", "1fb83f4c0f4fdb52", "f46b6eccd8bfc75b", "cb03a71c1ced8112",
            "33dd76032ed500bf", "f7e1251232f2c2af", "d73965cf2ee56335", "9def865da9ecb069", "8162060ae95ab266", "7f1e4c469d696f7d",
            "eea1f4f4e60fe51a", "ece61e83d2acf9ef", "468f064f59cad9df", "1e9d2968cafb312e", "ebace98b6b9fa73a", "b3edb3c030f81fd1",
            "1dd547b19ec35684", "1d298781765f8f50", "2ad7b21821e15888", "bb17240002d6d0a2", "254f056416d68c31", "f2d3d3d038ef5d64",
            "34d1b60cb0cec74b", "e789d0d239f37dc1", "0cb52557aab883b4", "77fb6cffe2a62458", "72f247a06aec326c", "4e0567c4508de83c",
            "49f1bc6d9832def3", "ee1ca3e9f763e6f2", "c7e80d769cf884d8", "411a2471c10d9785", "b37034608433cb91", "faba52882f31aa10",
            "349ceece490f1a3a", "1667ca1a785cc05e", "12d3cbdd7e10313d", "3c8340ca108db702", "77fb4009dd5060f9", "d59b654bf8b30530",
            "e629dcba99b851d1", "e02a4e81115bb8b7", "8a01ed0bc45b67c8", "9b041b2fb452c111", "8d8a4d4d177c6dbb", "16625cef44745325",
            "36ae187dd1f6e65b", "77b0ba608a1b7d39", "b856e54542479924", "e67b5db9557125a3", "d7791be04fef18eb", "010d8d01496ef4ba",
            "84176aa5fa2b81ea", "699e59df23f7ebbf", "bc8b21adb2c40740", "e534a8b168a18cd0", "050532dfb36fea90", "e87862c57ae7d3b5",
            "a2f6bdd1ce39f7c0", "c006452afa4047a1", "658efa943e7b8bfb", "34662198f6e643bd", "7db699a9a96cf300", "fec4caa8b7cb5d01",
            "84b604d08648befc", "520df1a452fbc037", "6fd1e7fb07f6fdce", "dcf01003b5a6b8d3", "e7551917fd66b4e8", "05b198abacaf1c34",
            "56efc982e5f3e2e5", "65393fdc2f2d8f69", "95106217240483b1", "f0c1a1d47f92cda0", "9e381fb9243588a8", "69d5247d83610908",
            "d5fd263d88149d49", "05beaaf6daf0ddd0", "391b81a4e8045371", "8a6589bd1bfce106", "9cc0a813facdbf1c", "fd9d230c4c9fa244",
            "129d5ad7150853cd", "618bf9ee5b7c2e01", "7ce948de11c97b80", "7bc16ef48bae5c56", "698d33e3a27e6185", "7901b2b99955d2bf",
            "90257b8aa8e8a4e9", "b322635664e86588", "675406556c9e1178", "0b519fe721234880", "2c9dfcf06d1ec87f", "f48366b4f5c7fc79",
            "686e318169303abf", "f7dc85d4e46367f8", "7b7fb035fac326f3", "239d3a99ff3dad69", "440e51d26a78030f", "48ccf44be0d18fca",
            "dbb99636864c3f4a", "d7d9f32994ac9ee8", "7322d9c02b223bf7", "fbd87a8606ddfbf0", "263cf923ec1ed380", "8fc4e6f9f31d917b",
            "a9b407111a755ee8", "a80a220d0448997a", "db131bcaf9816dcf", "0de3738459d56712", "2719e748e03d5d26", "ee9b1e7e5258820e",
            "6aa5c6ad5424beb7", "818f20ff2bdab104", "fab8b5ad29e41a12", "b9a249b487e03164", "fe24ba8f90bad16d", "39d9386a059bfdb2",
            "391292aa4d4b861d", "e9314f1a2fa10f27", "200c12e37044a499", "f92e19c5411f2f68", "956766658c58fb9e", "73394d050ff39c11",
            "1f11b4c0e0f1cec7", "d504db7b9c1a35e9", "bc56f38b8023b19e", "5ed44786e00390d3", "3846527c3a079255", "f2b03e57a5d7821a",
            "e33d373395d709a5", "20dfb2a3490377aa", "836117b7a6ee0d25", "1979463a622d8a5e", "e018953d071a3280", "7163165f5b81deb7",
            "d8e272df951d9f67", "d14074202fa495df", "0559b78d9de74645", "beadede49959d283", "0185593bc29c8526", "b42ab30ed48b3551",
            "d75ed10f376ac91f", "ca6d1a506444025d", "58fa2da5f12afbe5", "6b21273bc2bda432", "ae6f570c89863e64", "d9a25f4087db8fff",
            "f2d82400640e8ce4", "5e2f290b7c939e12", "e12f61809887ee51", "8859351c315e8f57", "e17b448a9bf61783", "0169f0efc54cc45c",
            "d3e7cdcfea34fecf", "6a187ad2c4ff77ab", "dc8d9a6d02ffe6fa", "6921468e0aa04981", "55968dadddd264c7", "e4659e64675416d1",
            "1ea5003b0a0d29f0", "803db5cc68cc99e1", "51441abdb9bb3305", "fe025a2c15b7a7f7", "dc0e770db3b1adf3", "6e00d4e24a8ab9ca",
            "a6a2cc0ac5f5fe60", "05143f4492e4d4b4", "b4b23f3d6c432202", "6190dcda7e993c7c", "5c0d8776c0dd964b", "0f74a16539b61062",
            "f5f9f71b787a8f33", "41cce69e87a23bd1", "e1ba8885b9a2793b", "e0c4533ca0c498c9", "4bf7b38823e5a3f9", "bef13a59ae095bc5",
            "a31003d0f1b2faad", "00cfea16ae7fbf50", "66292779b04fdbca", "0d1a0e0e469c4b9d", "3edc2e716e1f0fcd", "05e1a48e83768d32",
            "13e84d15c1c3aeff", "f77650fac4790eab", "8095d2e1b1e40a57", "ece1887194f3856b", "1c61aae781c792d8", "ccbcc968f1235fbc",
            "9f5936177ff5f83d", "dc7c8eb1ab00800c", "e6fd0638fd6427ab", "e85215f038afdd58", "78e587db927f05af", "10c76919f6e44e15",
            "5cc699f803b433aa", "6c846cc327c902dd", "cb368e139dc08ca3", "19f99ea8fc348660", "dca3f02737d53b96", "10a09108fd7e83c0",
            "8998d7efc703dd13", "6bbc3bc9524ddfa2", "3f821ca6386230c5", "495e6517e0e3fb8e", "10199571cb27adf6", "23030a63ed578de6",
            "832ff12d45fb7a24", "101774a19a60f744", "91ad4830ad0b3c7f", "e4642ee4c55f0132", "b28c87531b5ae7e7", "c18d1d617561c680",
            "c23d21b493085c09", "9932edf661df8d4f", "d8b52f8cdbfec780", "8e45aefbdd0bb707", "bc8237c59e08ab88", "0da90f2be0abbc10",
            "5a34f9556c9c801d", "8d3b772c2baa1306", "c0a9206e53c02d4e", "89ac9951b06b74e9", "be8c869c3b7fea91", "e18ab300c5a192ed",
            "973f5f54fb2e9f94", "d49fc614e20a1171", "6f86dfb0c55960ae", "95febdf095111f1a", "201134eca4c5ddc9", "b70f231dc3c9f796",
            "6923207503cf4922", "3b697e937d8bed98", "29c1f4ff68aac07d", "50c8e797002b5028", "9d8112b8f9bce648", "1eb8b88b0b596ed7",
            "3dbc6fe758f30689", "e463e7bea14fe7aa", "62e46991d3615155", "eb8ad1e74965d1d0", "7031cbe7f7e2defe", "a6934750eb02c297",
            "6db49e71f75c184b", "0e2dc4de2bed2837", "4e1441a72ff1c7ea", "4982d12fad79b5e1", "c38e0b19fbc890eb", "d88466acf3c81cda",
            "1343581e29e30f07", "eb13cea398b5cdfe", "802046dbed7a5459", "f46e5e231cf92eb3", "e5c1b4a2cb3d4fd4", "10057817d0c528b8",
            "419c89754e5d1efd", "1aa9d2971097bf97", "a30b055979aceb09", "8743ef85c05a9d8e", "c59e09b18e266f1d", "efd1cd8e8be1609d",
            "51ab3d36a901f841", "abd0f6565ad5b12a", "aa1bea06395dddd9", "80e915ff50e4e4c4", "f8c1bb8f0b13320d", "7b5b9a150c5cc1a3",
            "0f268e5b9e7d91f5", "84eeecf440934b4a", "115ec132d66e078d", "a9a72af040c0c60f", "8e6f752aaa2d4602", "46e82744af052bf3",
            "9c06bb13511518e5", "2818bf4bfe74e50d", "3d6f4652a24b1943", "5f792ae2f199f4ed", "faed988ea81f68d0", "354cf0dd3d520044",
            "27b373149051ca61", "e0ebf87a4b72fa8a", "65560d5853257694", "86260f5695e098ee", "2c0c10d878c4c470", "cff073361783eb73",
            "d2dadca0a6952692", "44692f969a5bff99", "4a5df5edd6f49f42", "2c3b4f7c1854e4db", "b8f3ae522151ae8f", "8d2b60018c96df7c",
            "606c1d746e32ff1c", "9f1b75aabefe1f07", "0b38e84a4458d62b", "e4467131fb6f25d1", "b45b171a125357a6", "043c34bdc97b35af",
            "1651af16b5c30838", "a908df043f887698", "ff866b8e66b5d777", "1212a07586cd2964", "10cd841dab4ab71e", "f32e452b46251ca0",
            "2ad31fc6321d5015", "ab8fca559d43a981", "88f8ad42b50337f6", "9b93e5309f262408", "8998b1f27f8cbfa9", "cbd1f8f9f1418cbc",
            "31c89b3c1c84db1d", "d71a328df9786206", "7c5de436b5bb2972", "9157c49e3506379a", "3f01eef20c8de15f", "d8841cfe170af8b7",
            "c484676e66f590f4", "c5dd9fe30861a584", "e3af715f1a772f52", "edc369536ee86f5d", "365622ee44c0fca8", "b7f498b9ca6eec4e",
            "ab5eaaf18eb3dae1", "8f45007df6bee31f", "86df2a0274df000c", "a784f082a3c2d2e7", "34c24858f571af5d", "98561f18bfc395f9",
            "c1cbfea452f6775c", "8e33bf57dd696a4e", "0223b45756c863f3", "1e09467ea6e3cf7d", "afa1e7a224dcd8f9", "a0901b1b505e0f8a",
            "71f9c29ac10ebd5a", "a9a9e246a1ccdc58", "8cc7ecd8a3017247", "3f46b7867ed52340", "de3be4d668368b54", "2ccbfbb0075d8476",
            "17f4c854d9e0ff61", "533360b528ab38e9", "91bdf58d9ea35c35", "4ac6c970698be020", "931b1b4049b6f165", "dbb60fab908acc5a",
            "8f250d580049bb94", "536be1d39fe60a06", "259365b2bcab4d08", "5ecaaf509b875874", "3685a7c8d5e65344", "bdf389237cfa4383",
            "d9a7ce481611050b", "5e87308cc9463940", "c4a515bf864dde0e", "b34aaee6fe0ec626", "c61dbba228a2a16c", "d6a426e7a7d5e889",
            "5c3a24fa5871f101", "07d8ca86b381db2f", "7c2a88fc57d26a61", "94d4bf5d906b3ef8", "f3bc1f1e6da6db63", "0eada98136dfda42",
            "64c42481c69acf33", "23d48d448d87393d", "432926aee17e5b06", "033d1b0ea8aba57f", "e3b8d8e55228d7b1", "76ca511a6942ce11",
            "622cd3163b632c95", "37999ee506404085", "a428bda9caf5dfb1", "c3f32376bbaacd3e", "7c75c20390a08c4e", "b60fdb546b67f975",
            "b96b191a451c7211", "3a3e5fb4f115e0a6", "5302f27a92ee5dfa", "8cfb91cefba3122b", "0b4c17723fb1e08c", "5bd63f333427d45c",
            "92152c99fbd71531", "1dd4c07cf6ec0159", "0af17882a4a34eb4", "d346e75698c6ab9b", "5f1a284adf9940ea", "008999a242e61dc9",
            "3641248107300c02", "ada661937138cf00", "50a4522293f2ea5c", "a56576f5dc2b9e4e", "1f5f7f59e60a6a9a", "a61633076220949b",
            "5d6ed4e891c7513f", "f5b167e9aeab2c12", "9c6a5120e16fdb09", "bb3c415f953b5f7f", "3e36306e4b495c29", "8f3d80f42fe085b8",
            "9f82175c29567ae0", "25408e582baac433", "a910fb41d4f75a67", "8d4c0d5f351e327f", "cfe2c8f270fab67d", "51483f3a024d55be",
            "419886bc939b1fd3", "0342a357f2ef493b", "6800b5cae8513c7e", "b777c8152edb1aef", "4d9554482f885df4", "da79a3316b4af078",
            "21566bf778dd9586", "ef2f398e25ffa102", "5230f6b6855220db", "48550b4b5a914056", "d94461226de60844", "793b31107d608af8",
            "174c8ac03fdc9ea7", "cb3ee71985d4c9c3", "674b1673658fdfcd", "8da4c42f5c4b9c25", "d1410c3ba5eb3699", "637268b23c728e0b",
            "1df3dbf1a83d9606", "c8e4d2de72ac14ca", "79ea53199c691882", "c8c4c703095e3a18", "f968225d9ed07a82", "6f7acca9e8955950",
            "2f87c8e9a3e06a67", "b1e1b3969051545b", "5cd228f1f38365eb", "927342eef73fb285", "0deeea609032cbb7", "350f2cffd04e08ba",
            "ddfcd8768be2d5ee", "79baf8813c3cde20", "471eb3457941a565", "4e5e311317f3d9b5", "4f4f9c5d84a0d148", "36473ab3d7d1bb4b",
            "b3f93c018ff93eb5", "279ba7647592623d", "b56893bb2de80037", "29c61cc7a9744db6", "16def92d8bb82587", "622f4427d2441bce",
            "da88b8cd8c341632", "01c3fffd0d105799", "f7d827e9bea42435", "dcb579cf6144cf1a", "882774d6e62c09bf", "7c21f83da027cca0",
            "3a9b532ba6d94270", "29057c71befaf5cb", "3008b3427c62f856", "367c2e67f3961fc1", "91f9506538156ea6", "fbb20d8bef67a60a",
            "ad494fe0c2a71c3b", "696dfd041bb1076f", "ea73dae831caf679", "62f34ade1cb505dd", "51de7a5c28fee763", "51191a1ae595eba3",
            "cacba0927ec59ebe", "7eff4b889a412da0", "b82fc9abbfd6df2d", "2154ff7b713b8254", "8b440f77def1de57", "80c571ea545c4308",
            "893f3036764e2bd9", "fd606617c2f28714", "079dfeb664b7a4a3", "3a4e9e1068805860", "f1a21295554afeb1", "663b64e403c2529c",
            "e57d402d6748f230", "ada35b429c34c775", "6fb81e324f99e65f", "2a514f74a7eb6713", "96cf402b379288e5", "dd887bf2bc16c909",
            "07513010d50b7ada", "772fb396653b99ac", "72c418cae26dc0df", "7b6b50f53c193720", "94c2bd2eea2502eb", "4744078dc12201aa",
            "43333de4f18de125", "683bdd9c51d7654b", "ad80c0423430b475", "e3d32807468efc4f", "146bf8ecc174191a", "931e57ec58132e2e",
            "d0daa1bf9405afbc", "05c8dafb5b48c003", "5b955bbcfc038160", "d0dc9fc140b21062", "e6df0e12a62aba3d", "bbfe985217a5e14a",
            "c78d383e78299cd4", "f7106c52d011d14f", "1a50ee1b58660bfc", "ff640dbff54110da", "c0ffa21fe71d89af", "7803e976e7739cbb",
            "5c6e0b1cc8118ae1", "4a7086e3e449c4fc", "ebca30f9267ee5ea", "cd9ca4e14d376484", "a27c1ee34350365a", "ef3f8e8dd0688fb6",
            "bb60525e2a118ad2", "07d8b228fc72f043", "18e51eb155788efd", "d79be7bb8b1601e3", "96ba91a409d6b641", "7b0695cd2c9b8a68",
            "e50cf1be05d826c7", "23270f93b115b523", "29628e8923b26fd2", "7802826ea5bfeb80", "f44460b709bdf426", "a519de65a83a7df5",
            "def419f9c720afb1", "7860111e900f84ae", "54d1750f75cd47f0", "2ee181f35744b143", "f60b9d949d930521", "0bb1c526f368da86",
            "b39a16041841b5f2", "03434db2182eb48a", "6dd27ff0fa74aff6", "47160c97a659e640", "495072b7936712ea", "8b3c7a3269166659",
            "4347c01aa349b61a", "b11ab2bafaab0af7", "20acb0e9d44218a1", "027425e77846a21f", "bffa4974c3ee5967", "fdaab7a28dad547e",
            "ec765bb6ed2ad3b4", "af677566ffe0de31", "bedc4c57c0d703ae", "f3299aea04494c22", "afb0183afcfd79fa", "98b6ed74273a19b5",
            "e5e1e229d8e905e1", "2eea82e2d5c44b7f", "1da0360dc32943c1", "2ca9db38b9c4938d", "f6a38b364891821e", "eba3fce28d1ff399",
            "89ee1e16f71b4491", "34ab672623315c05", "76146a8036739020", "d61d01298cb49877", "a1e3d797096b919b", "eef3288aca9aed28",
            "bdb7cff253469086", "7640bd27162800e1", "34cd006ece5edcbf", "7fa2cb382a76e020", "eb71e274c79c0660", "77281a7dec9a5ea2",
            "5b273a3bc1e59da2", "e6c659c740241f33", "430d4986786ac68b", "8b70dd738eb8a476", "6fffbb687d33586e", "85ef38fefd43eeee",
            "4b4a819dbc31cc70", "0e2f3805306d8c07", "58adf22d5e68617d", "89343f05ee6561c3", "dc32dfbf1845f546", "b72a4c0916573bc3",
            "76b2678725e5f5e2", "e06f78bc4889d899", "cb40a7f03caa2d3a", "6be68c06205ff7e1", "846c80a0baea2e83", "9788513761a73dbc",
            "6983ed205cf0071b", "37413118d0001bdf", "edaf795430b88e78", "e4110d65ccdc6ad2", "4011308aac08d52b", "900873b4213c41fa",
            "be2b33c11cf0c183", "a8447d7fd40bd916", "06a2a57edd2fb9bf", "882eae435f861013", "576204403b486765", "a0bcc07ef8df8265",
            "1b80036b1aff7da5", "4a1742daac6fdd75", "f00cd58035908e7d", "bafb068c183c43e8", "9db7f4a21958c39a", "025c6dc0668b6152",
            "a5eaf003e68b3068", "0d1d8fe52fe79002", "5096ea6b73bb3e44", "dc4c415e3a9801c9", "84c7173005fcefd5", "2f7873dfafcb6786",
            "c57fabe0b69f714a", "0441e4d97a92d637", "25321f5d3faffe09", "f8fd52e81787d18c", "a2896be470eec196", "f70587969a4b3fec",
            "747b220daceb1c3c", "c1559f412daedb0d", "5a9f3c040a65af1a", "6bfa0d68f2274042", "facd2e2c3ebf862a", "13bd5902a27c6311",
            "ad1216bdc90a1607", "f08b45a9fece5dfc", "fddfcec0934a80a9", "33fb5709e977d34e", "6fb845323c258fdd", "28e71aba02cfc0d9",
            "92384664252cf64f", "81232af0253782d8", "08829f2948b16aa9", "6876ea9cd1276ec4", "f0cc655f87023bbf", "0a0690fe71e51c39",
            "6c1ee366b510e04c", "8f474c1902c26eaf", "13e035e041e9c7d0", "22eb0e48d4ab5c0e", "baedfeb9aca30998", "c37e675470f64c9d",
            "94896715181d0a14", "3351faf207c7abe7", "67c9afd1e4e80f09", "852ff6a895ce20f1", "7f6f5a062048ff58", "7e02fc7641d1b780",
            "0a296ec8a2058bfd", "3cf521221ae3b927", "81a03558fba98a58", "e82f6ed3ea025b6b", "762726aeb6400ad6", "b0f3e1d1eb3a0d9d",
            "2afd4c1bad644650", "b3b77850e6db36d6", "d8e5e456d8df0d92", "b7e7dbcbb786007c", "819ff0764983736c", "40057aff931748a0",
            "127d98714dc3423b", "3c11601ef8f49092", "2d3cb70d7e250690", "68dd1353338cbc12", "6fc4439df07b1dff", "0eddbc132e91aa4f",
            "c86d73f790abe037", "fb314aaa5a3e9975", "d6c43608227214bd", "bee43b1484584e8f", "12c269cefa7619d2", "1d9f0663996ae353",
            "a508cb16eb878a97", "2b1b3c8bf2f8ef9d", "c3c2d4aa48acba59", "f1ce8ef0425807a3", "041beac18f986256", "fca9d1ffc08e88d1",
            "7cfb96c0974a827f", "7da2c6a8c1e72eb8", "53d9f4a855986fad", "d413a50915f5db1b", "ee367f74952671ed", "c095008dd78ce3b0",
            "e100938987bda9aa", "e873b262844fdb7b", "4c94edcc28f43ed3", "957b649cad9e3585", "8732944585f51492", "469e2a6b7cd58651",
            "79267950b76a5410", "71b1b8e86049b334", "5bab07857ae62eaa", "e93076d22e183c95", "e49c750312e4a30a", "b052949706ee92d3",
            "6816a30a83b9f674", "27ef9719084b142b", "c9b148cda15b606d", "76946cc939e0cd76", "e6e57ac00bcdafb1", "b679b96b421c241d",
            "e29a4527c7966b97", "0d5602a5fbea56df", "7c59f948f88e28d1", "0e87e4dad8ade827", "be5513813ee08ea5", "7e24a67099c7b925",
            "7f2c9e16739c29b0", "21eceb2fd714bd34", "2a11fb95a116c6f8", "37f9d61bc4624933", "62401bd30c4e6402", "b87710efb74ad4c7",
            "425f9764b69dbe8d", "60b4565b306b58d7", "c4c809a832668d45", "7394498c485ca848", "b9f3c692ad85c20b", "6e826a48ba041ee1",
            "a94e94999d6a7430", "016e487d7d3a04f8", "52a18ded3cdadb1f", "3826e210bd5d585e", "51972fa858c54489", "ddffa3c088f9bfca",
            "1f376325c719294e", "75c545586df838b6", "d143a732f59980b9", "2416b7a58ccabfc1", "65191db18fad4c6f", "0d9287070c092061",
            "d93ccb34669fc30a", "743c3370b0c434f0", "8dfe54b636386f2b", "2cf8aba997f773c6", "9b58d8e6988c7e65", "49a59a4bf9d0ba2e",
            "90a41b869d611faa", "b5fdf9e086c94ccc", "551b1452b78e09a1", "b001ef63bfeae8fd", "65294a2470fca934", "dc04b1e10b904d33",
            "4caa67226f5da148", "5c5fba44b6c19b76", "33c9fe7b24762c8c", "c2ea54565ca6eb38", "1b8018b81b8d2225", "1da866849efe90be",
            "6d4d398b0512af95", "389ecb346e177b19", "cb11bf1a1f754915", "b306dbe2a5143e5a", "bc787c2034cebe4e", "6b7fec81ad5d73ba",
            "9a2c449ff01f144a", "ba249f700497d58f", "ffff6761a885705c", "08b79998d4aa4b0a", "8c7a3d7e456362d4", "2d786e0e7275529e",
            "d26a3c932919c67b", "bd90c5bd8dbc159c", "cf0060bb0af13fda", "7db19934823c59cc", "ac6ff2e47a20613d", "de8c1f2713187666",
            "c62ae4b195709200", "c4b0bf5399673278", "ac09ce18d6f9a2b3", "b04390350e6cc5ff", "6bf5a8d594c60604", "f88c99cb88356907",
            "259060c032f7493f", "f19989f429cec7a7", "54779e8f875600d6", "dfc0a14947150c57", "37a5ee4b8c38e47b", "ab87a73f5e242070",
            "ace02cc3b00bb7f9", "792e77ebf10e3bed", "ec70993130f14e44", "98f796e906eac5b6", "d9293d80ac6e2204", "5c3d106832095dbe",
            "f8e125bdb2636da6", "c64d4751ad0bb22c", "2b568f041efc21ea", "9f0a9b816fe0cdf5", "718a5a831116ade9", "06625e0f0bf16ae8",
            "e78fc74185d0f3b2", "79f44984ff1d1484", "5642e4f5bf510585", "7fd326afe15c4431", "0175a314741bd2b8", "d4459c6349aa326c",
            "62d9d30dc8e4b240", "75c5f15127a38e66", "08435a52354ffda2", "faed3d8cb00ef91b", "c3e611445ae195d2", "223fc74bab259dc9",
            "acfbea22064ef5e6", "9a5323b8638bca7d", "df5f5ff13aa99706", "9d747017fcbe6e3f", "3026c17e0b166c09", "04c41ac9fc7f0643",
            "9715572c39871255", "6dfb77b94e4a7148", "6bc6652046631c9c", "341652412f70e32e", "5f820ed5c5443b7b", "4406875d614a2b4f",
            "e85973af86c09a4a", "4c01308b478336e6", "be5eaa394977d5fc", "481d4e5b329bc0c5", "8c3da0edfa06606c", "1047c055559ce675",
            "f76dd341312fed3f", "ff763c4b5ea4fb86", "f8ef592e2e13935c", "9ef5c0dea4b91a52", "ee349d493709774a", "6be7520e4a092d42",
            "553c3b9a59064e37", "b5ea690f433af34a", "bb583d1657802762", "36d392dad7bdec03", "eaf27fb9cc506d77", "c4bf44426acb17e6",
            "c3b2ae2f7c245ce4", "2172790636fe08ff", "53d12f8e0e3e7f35", "80ca5fbff31b1dcd", "4d0e629d073164e9", "e01cd4579037fb7a",
            "ac61a69e61abc86c", "f40140b43e0a8a2a", "cb59bf6ef78c7bb2", "dd132bc25321d45f", "3f7813ed7ecbee86", "910d6354c4605618",
            "5cca6f9d776bb4b2", "06c0ef49e2c7e403", "9063db3c6a70a90f", "1878e9309aae983f", "3f83e9c8764c649f", "93386416e0d4b974",
            "d7adb2a7551ec01f", "8fcff83589817318", "9a47b11011f10bd4", "4f20e1f2719c853f", "d3e9af4c83377a0c", "4d99942a6b90caf4",
            "d3fc24b8f695a68f", "1ca4fcffe9dc5100", "f15463917b7128e1", "0779d94552d0dcf0", "cdc643084eef8a4e", "31258520ccd15a6b",
            "0198d61714d4eb2a", "c0859a4aa79adb29", "0639a24bce5d07b1", "512f07abfe712d94", "8c8013cc1ba61f3a", "40341c77e0b65041",
            "d494ac9e58a22301", "3ae6eccf5d8a5694", "5a589f5abb165579", "78d44996e1014296", "8ff214dcd68dbbaa", "bbee6140ab1bdd03",
            "36bb61b517d3d3c7", "54d66daecd12393d", "29f290677d49fcad", "f5775ef951744019", "ad6d0a4e6da9fafa", "a882dc2a2cd3e53d",
            "04479298b0474c8f", "8b9192e2b209d07b", "68a27c612669ca28", "d289179da4c56eed", "8c02c525895098a4", "931c9ed39b171ca3",
            "fd2286d48c973e44", "ea9d7b4b66e9c0f0", "3836ebfddf7de5d6", "51d2fbd5de701f86", "c5b64e589df16bd5", "e1f4ed2210763a2a",
            "18375394f0ccd744", "9cdbc1e53732cfa8", "fc07ac9149ebe80b", "3b4aefd8ecf477ca", "420bc97e7b8aaf03", "4b842799fd462e34",
            "9496e487a95781c6", "1ef5a48acfaec210", "a6e3f00153df002d", "42d2c2e3beff31e6", "51c2a05aefeef9eb", "cd664730180242e5",
            "776b2d5ebcb7c989", "92bee1aff9469f36", "5777c02cdb5020c5", "3dec76fd2e967468", "bb2dd093068af0f0", "78b5898033fca896",
            "38f42200911f18cc", "d29e59d3d717f8e6", "fd2d6ec6a2a4a512", "edbfc3cf38391e6b", "5f33df5c101946c1", "c5dd54271aa6a0d4",
            "c2b5b4d6094b358f", "2d515fba96bc5736", "6c19cb80c4e55305", "1777b8034f08ff5c", "7d5f5234485d0b63", "3397c4b9414514fe",
            "41a4691d2ea84844", "bf50a1b687dc4fb8", "da39a9ca2324eadf", "4d3b9d308e084482", "a8275d270edb9c88", "6d263b2cda7218c9",
            "78da88e67ce9095e", "0565113ad6442841", "f4f3673186d768df", "4c4d3c7c87b6c2bd", "5ef32c446ef59eb0", "adb4b1cc36945684",
            "33a701429e9a8c6f", "5e22d6c29a9ea68b", "afd697d16124e1bd", "23c5fe711d8aa9a9", "e403e515e595b1c3", "8a45e6ef0d1f371b",
            "37e2bebc476f5a76", "d1971f265bc9eede", "ef7e1a3c8c05f8f8", "86cbeca2b7e89c8c", "c437926dbb60f8f2", "bab3bb4f12e4c8f4",
            "dabb3610cebecfc8", "a856ecfcfb34d5c4", "fad38002b6756abf", "21883aa12b27ae27", "2fb825e4ca0a5bc3", "2467dc85a6ca27db",
            "5769f284670922f5", "08e6a88930482643", "5a039b4c8e3cc583", "4b552c49fa0f0150", "8e0f57bf41297561", "1510634f7cf14613",
            "e1d88c693fe86fb5", "f6e08e2359e2f7b1", "28fa0b88f6410546", "4d8c0ace624f7ea5", "ece52873dd6a0a04", "e6d205b986158052",
            "9f267e34dbf76ed6", "317f9707609ff86f", "d3db127acb932bde", "80e66fee2718be07", "6e6981983b746e91", "4a971a8d54b9a147",
            "a2a85f3e60bafd0d", "ed603c97cdf737c5", "f5a5ec849fcf44fb", "9931859d360697e5", "2046ff8b872cb053", "c6a04e66c6d70b7b",
            "ed0181dba113e5d3", "a2e585fde4f80b6e", "6833a722cc80ac23", "cd14ffcf78c25170", "7fa7f56f26edd41a", "341ad2eda1ba248c",
            "83c268dd7bdccf33", "7eb56d3a71edd425", "46e17dadb4114f0d", "cb8fd3ce095671c9", "877b35c35661bde0", "a2a13827bce06505",
            "6d1faee6cc033c98", "0ab4e814be395bc9", "4384ecb4fe5bcf13", "cd96d086b646af4c", "f01e8bd630e0fef9", "fcfed0e16a41c021",
            "c77c1fcbbc4bd7bd", "69a0cad6eeb046e7", "61739efb60a658ad", "850ace80ed02ffd6", "df9773a4c222164f", "ab3b4a9cde217e6e",
            "db5296b02f333690", "5f596d042f378753", "c11e4d5dfb37f406", "9560f3713b250117", "a0488da428cafde1", "13ce79ba76b6367b",
            "5984c1a94a54f015", "3c5da6a1121dca37", "f1f74429615dbc03", "a9292673c18393ff", "3cbf053594cf399a", "a2eca5dc2370af7a",
            "f9af09bbf4055d35", "39756f7b528e0543", "0be4313466d571e1", "c2acca3fc17d94e7", "8c624fc5836ea5d6", "0d1b911739948a46",
            "079b2dd87e774c2f", "a13fab5c71cfaf77", "301c33b654b45bef", "d736fbbe1b01ad39", "1653839777a0b533", "62f00cf1caf28cd1",
            "d278cb397ff9b81c", "ee6e458838214a2a", "42e964e476ca5a42", "e03961dfc21eaa20", "fedbd7c284d435d7", "380dd69233e5f67f",
            "caa5f27474ccbbb0", "f45c3f415d85d61e", "97906cd58b3a6056", "44ea93ff2337e818", "5ead8a702ab3d4b6", "d52fd8ba558de070",
            "f4059b082cbc605e", "d5aac8ffdb82fdd4", "c5c4cd2923a7f1f3", "bc69355763d34ee6", "438c7f1a0547999a", "e51b86fc33e1950d",
            "0271e49347b12f96", "ebcec1d38c236b98", "a022a009397c0dd8", "d78f9a14fcd159f3", "f826a081d299300c", "9bf42f18438ed30c",
            "ae0c8209958c3663", "90b8259457b49336", "57fffda309885875", "ebc3eec441debdac", "cd5244a0cd3a4a8c", "c8d39082faea693f",
            "b8bb66b5f9187e5c", "28d6533850d75dbb", "4e706dd00bc02f61", "cbb819902abebee9", "f558bbb8efa09ad0", "0b253398d365bbf3",
            "0a3eaff7c346cfed", "91b17c6d45271ecd", "219322a86d6e3f39", "f3f21cbe58b1d775", "0410917fe1cc4c11", "093a4e67fe352ce0",
            "7eeac7b2b555ecd7", "4c09d3a4ed478738", "6f34d33f308b3fbf", "bced3adb71bba313", "565c943102f0e2a6", "ceb791868496850b",
            "082843d5c117ebd3", "f8b8f1c3f1d89eac", "d72b1d2229831016", "25dfd76cef9306d4", "f47fbc4e33f9af5e", "e30ce246bcdb36a8",
            "75bb1ea432a5a2b5", "5862f33975089828", "157303948683c1d5", "a18d8fa7a85be12e", "a0976e3d9ec8a714", "e63f9e24aeab1709",
            "0279a6d500506493", "5f44b65141be3e0d", "dd3759bb6296bf62", "fd54a4c73e115018", "1ce4c7ac42f80241", "b4065f6d648758bc",
            "283724ed9451b568", "1a9f5418e7a7fd15", "9b5df6c1911dbb3e", "de69cadff7ce81db", "8dd24686c0883544", "9d259b4aa5270e0a",
            "f26133b324afeceb", "3e2d668cfaf94eeb", "bc77486296673b6e", "81534b6e02ea9b75", "b734e2791e679da6", "d2b6423f3a523c62",
            "c782a6a52b08a847", "26778cd5f3fab457", "cdacb2477d07152f", "0048771fb008a721", "ea60071b56653bf8", "63ebf27a08deb22a",
            "015313900f73b58e", "ee168b56421212e7", "890461861ada84db", "fcc97d439d020a98", "95c75aec948ad6a1", "26b1d17ea99010fb",
            "36b0d82d647c67a5", "9d2530e94386bda4", "d0f48a4a65bdfa3a", "5f4cb3a2acd2c4e1", "7e94e0e94e201926", "b4bf7efcdc91b2cc",
            "3a7bd8cde766c2b7", "c17d1cecff1fddd7", "a4d0915280c0a6fd", "114ee0f94e8aff35", "d8ba915e60873a95", "ac3d24f9cef3aef6",
            "fc10ee7e35671dbe", "1f56dfd00bdb67d7", "5b7f344318803712", "88bd12b23b2f34b9", "072ac121b31e0612", "eaaadf927d7625f0",
            "d843ff2359789039", "52bf9155c1f47705", "545fba5710434ffc", "921c6a544c31ba4e", "cf5cdee7eb0f57aa", "35c585ea1e7e6b7f",
            "491e42bb4c179985", "3e4be382ff684625", "4f710e2d4c22b7be", "5447247a3227a3e4", "d2b3ba249c1a45bb", "734e1136765125eb",
            "2c942902a51cc6f6", "7bb44beab8b4b80a", "df9ac57955d21e1f", "0eb918f20d16d7e2", "a93eacefe96e8261", "23d54af42b5d975d",
            "6e5a1cf64b73a62c", "4942a55ef3c50d10", "6f9a12e17d581ba5", "f70a9d5a9e6958ec", "3edde256a3acc0b9", "4b3c0f2644d1f215",
            "e61a4e2598e48ef2", "85d071f3774d0a25", "69e7627fab5f817e", "727d4d7c97f762fa", "4ac83a31e590a3ab", "196525add550cb57",
            "1bed24dd7b96b01b", "0dd9bad5a1b2bf67", "646aef98c392182e", "e9a90eb14ac92c01", "fe811457bff21d2e", "dedde6e06ba80f51",
            "d2f0609892c09bbe", "0bd4fd31df52dadb", "933450f576bf2071", "e5afbb1952e71fba", "92c0697560be0895", "1105df31cc74fbc2",
            "84b459f93ddbea5e", "dd81d343c3dce4af", "35a7614b88587e99", "7bae1c12c354cca6", "0fb440b74083d6c9", "981bc7a313ebf83a",
            "de0f86eaf308005f", "f8c34dad1b23b443", "cac342b8b6d1c61a", "11376b5c97762cb6", "0749c35bf2aee677", "7176e98734aeb3e9",
            "73f280b620552cb0", "caf8618fadb6ca6e", "9f32b79e2f01fb84", "7642cc84a7df40aa", "a274827109a9a54d", "4e19feb5f52eef8a",
            "ac52ce8a3144d493", "f78e9bb30a3ff84f", "6270f73002767bad", "582147c618bcfeed", "c8f44bea58c5ca66", "a68f9e50c1d616fb",
            "328d3ab6a8bbab49", "dbf10dfd307068ff", "1526c94a12d7e7a1", "fffee062bc3eac34", "b4c03be280206c1d", "c13d6f267195a24b",
            "a2060043877c2256", "0888b1fa60499b34", "f716f45a23589b97", "336bb257cc0be11f", "1f38edfeac691be6", "9ff83a43d4dd3ce2",
            "c03a53d9d6801e0a", "5a96ea8f3fb1c573", "001e129f2ef06834", "f580ed024f152de0", "17e40e1b4b9813be", "c6599e23560b5969",
            "fdbd710584c347ef", "a483c3003051ee42", "dcc7e7b7baaf7935", "b1bb643a1aecda7d", "ae1405b826119d80", "699d51e052be28e2",
            "2249070e042446ef", "6744c14e321bd474", "b8c03c6adb118dde", "a2e4130cba404cb3", "72607e251dda7175", "f36d08a9c364c73b",
            "b4ec927c3b1a1946", "039a5919a9a2d035", "890e51a962973a2d", "61835b04283aea68", "6a6645446cf19036", "bd7f736921117998",
            "2990f32ea27cf056", "b504b661ff3a9000", "f590d73f539ba4eb", "af36fccadab9688e", "5bab533a3476791b", "3396704edc69bd18",
            "39436cd565808fc2", "c8ef7ccb87012f88", "fc9546df74033508", "5898f04860cf82d2", "7dde6f1cccddee14", "6d79d2df73233cc1",
            "539aef97dfd15c64", "4d459ff405574abb", "b41d261b780e1a7f", "37bcc83ec2cc1017", "31a97b8191c0ba07", "14a255cdbafa54c0",
            "0687662eb20cbe72", "9b3b35b5096d4ed6", "d257c686bcc58108", "301835224329e30f", "ffdf26915145fc25", "756b6981f800418d",
            "b17f1768d3671b91", "8ae9c4fb00070c38", "6511c4e32bd32474", "2d9a8e54c03c4784", "e84eeb6bd850d3fd", "94f59fcf747eb1dc",
            "95e9f09cf6d0a87e", "21e252175bf1ceb6", "77543737ba2dbd79", "4c076c726fef554a", "6acb1feb2406bfc0", "fc3804505f2b8ae4",
            "f2aa470fb528b3fd", "3debffecff5aeecd", "5aa74c2fd4ee93de", "8845ff8f05cd71e6", "d2ec51596e49fe8b", "08aaec9a44617e0b",
            "2cdf9a01f97af700", "005d9adb28fb8729", "fdf96dfa5cda30c9", "900d51c3a8956031", "03f03ab8510fe892", "2908f183c019fbb9",
            "e9a92b793c0fb809", "48b6c991cbf006c7", "42eaf617ce263374", "62bdbde03707962b", "05534764c4f8a717", "1ae733159b4936e2",
            "c669ed54bb641d95", "1f56a4daa126a172", "491857acdb1b9c5d", "abc762ac470e901f", "b1b37dba673e2e03", "7c6427d046edc5d9",
            "c80f4930b395c826", "4c3b6195b3b163f4", "22eaa46af6411dc4", "ce3f9a207b20e982", "1cccc2244266312e", "2b989d86c0dc874b",
            "ee827e3f75dc5ddc", "333f55defbe0ee59", "c021d701824e8578", "d769f20466c8f92b", "f38638c3e917a198", "ed2f9ef2f7aab5c1",
            "0d3b0d02262a4e25", "b695d1714563576c", "d568988788ce75fd", "a9f6d0d0687790da", "38cb46bc497b0a09", "f43507949fb036af",
            "6154dc08aac7d379", "e52e59c115742a6f", "676156ccb8f8dd0d", "f4c4bed760d294fc", "e50600d0f332524b", "9dec6c4b24761711",
            "8a5f204d54fc1063", "89bc0605d88ce98f", "c1adaf0b62766d17", "25d319aadeb55271", "87533b6943932650", "b3c4119927420000",
            "d16b0a2cf149e9b5", "174a520a3ffd9b2f", "3d5de69b17cb35f9", "c2a4d1f26f8a629b", "e438bc8cee484a38", "a2f347fa40f321f2",
            "2b2973caf0328849", "a4be4fa61cf93491", "c0d1b29bb437a42f", "9cb49d8876887a22", "c3b4e7cb9decc337", "5d20f64c560e0a0b",
            "c4ca6f5f4db04311", "3ea48c60e4d48252", "20fbe5f8b843304f", "0df276f27d9f17c8", "e5b0eed0d57f14f2", "5260f1348ef9857c",
            "75a824eec479eddf", "6ed8fad8e24f92ba", "f9405a1afd5b4d07", "4630d0d3237bc8b6", "e618c20290962557", "de6be711bb9ceb31",
            "6cfc0ae2a86dab5d", "1e80262de336b72c", "221c2dc6fa43657a", "9e26e0c36a2e8703", "1e8cb030422a5330", "2c84f4d6e62b7de9",
            "c360e2eab67b8ed7", "f7c6d73b29ffe243", "2c493ba203b02045", "50e3d32d0e9e271e", "2408be17c35db85e", "90ed92add3397728",
            "79d9c95c3ba63b7c", "bfcacb2492eaafef", "1f8d5c3052f36fa7", "28882beb4f9c1e98", "bbcfdeec3deea182", "c8279f93a9cb56dd",
            "0b58d440a8ef12ef", "ac59208c6c49adc1", "7efe3074678315c4", "ae1b8b09ffee7390", "54809309d450f097", "bca119a307d1e330",
            "05906ade142ad999", "80b24fbf97236334", "4d1427b447ad578f", "7aff440b06e59001", "db3ba015230b4004", "18414a27bb9fb2da",
            "7d013ecd2cf109b3", "aa46737bc7527aab", "5fdfb2826a6c3991", "ad58a34f02637adf", "8e0fadc34cb82ef8", "09662e4d8ca0eeb1",
            "2cce9af2fa6ed66b", "6e1d205380a09f6f", "5e1ee7313f5f8887", "c5f75c08c262f58c", "ea2548523e90bddf", "44abe1668ce8c0ae",
            "01fabea3ea8d36c9", "405b17d3ed224540", "6d3dcf1b0a169ae7", "1d2007ede94518dd", "d7c642b6dcddf139", "03997fbdd6b629d1",
            "508393e17e2719cf", "52293146a6a5b758", "2ba16a41715f0438", "7208c6601676291c", "ce85426a75a6eaea", "745f9a56e71597fa",
            "88e4f08195ab0c5a", "7c3ee0c874528619", "1eac3d8c76766012", "4ab0bd6f0b3a7611", "f9e0be9169643e5a", "21c4830d48c6c3b1",
            "e8ba26435b944db8", "49bc63d6d8ee4b13", "fae655ebc7315d50", "dcf9f3108f1eb703", "d769a3703002d18c", "6b4a1deb9b02f93f",
            "82c4301a80a534bb", "d205c9af5eb06353", "87e8e886d5a2ba46", "9d9094e0a9329278", "322c65293d6b0b18", "a1e6ee5813e261be",
            "6cc79e38248e888b", "3e85e18cdf8ed86e", "1c3a838b242ab7ef", "948173732ee900dd", "3ac6343832d7197f", "378827246ca3a7d0",
            "dffd432f70e34d8e", "c52bafb4392d382b", "d61631b18c6c25be", "f69680a45366af8c", "b7407a638e057a29", "524f168a9663db19",
            "0d6db667d049486a", "aef7f99e67ecb5c1", "a5d02a4c73e57131", "b117f14636ba63a9", "907e785eae26d5b9", "6316646f26270feb",
            "1fe7bba53aaf0562", "d2cb65d8389c56e6", "ea3dcb7c903111f3", "cd71724b4cf9827d", "56778754868e2a3a", "c466ddaa9d136e5c",
            "5fa8ed6c7a03af1f", "4cae9942a67d0f9e", "a86aa4ec6917d134", "e3410717dda1ef24", "778f95a1b89a4014", "315061dc4de68ecd",
            "eb29e87d64cb3a18", "dba667ba1709e32e", "7ae5903216c51ded", "5b7ec1c6e3225e13", "3b899e9fe6244ec8", "9b627417fab99cb5",
            "6e7040da1529ac15", "48fe0ea8e82ebb7d", "82ed55bc6d2a0d91", "e6917c64d23dc905", "234b17d20ebd5e5e", "33701e1625f9ac03",
            "3715262e1679c8dc", "bcb12b5e231806e1", "44bd37c9c7438d47", "7470694503288704", "564a61cdac8171ec", "da5244fb10eabc0e",
            "363475b6218b7bd5", "b2ebfc13169273ad", "736fc0073596bb2e", "147cf3e4a6def756", "4cd53e3e92b1ca4f", "6622e5618d0059d0",
            "0a64dbf69757d2d0", "d7ba04a243ceae8d", "5ffebf6edfa9ae28", "842eab86b97231a7", "ed059b9b8f058b01", "c076d90995c73f52",
            "a187bd802042aabc", "1404b5225c2a0763", "6771ac1723253633", "fbc8edfaa4d74a2c", "a8a3f45cc4186394", "d4d9d1156cca0ac6",
            "f2dffea8a61611e3", "cf45a41813527a56", "33859c7cef7ba650", "88daa0ceba54daef", "1eb881bda4f31afe", "bba5bb13d8c4e4b0",
            "96dc1ec4cdc41846", "314c795f08248ecb", "8a69f9f9d875628e", "0f7f768d48cbec33", "3dd3ad986b0cfb2f", "d918fcbb86bdf189",
            "c8b11305085d70bf", "2632480866d51df0", "765bac466da5c4d4", "c8dd2ab983d43b8a", "b40880ee2f40c7a5", "1dce293214624e7f",
            "c6a4dd37261701cd", "359f4fd22b48c97f", "70c2c7b7744b18c3", "986e5ffc039166f4", "20de2c5c205d73d2", "35db44b9ee8ec53e",
            "dd43ddb89a924d14", "3b17f9b8bfcad4ff", "242aebc6f901db25", "0e69ae75e72d1a66", "d27f4b42c0be9b51", "165fb78e475d548a",
            "13ee6e0588598740", "f05765369b460fb2", "119f6c0e8db3a720", "93b51a22683b4a91", "ada048f39a90cebf", "0c2e23ded1b29894",
            "db21bc1f76ae0755", "dfd6f45d8c3c2955", "cdc1e52d69461c77", "fa60e3f64f5099f4", "572d5a00b5fbcd57", "7e9575a424d4fb60",
            "5b7c7e9beaea5d69", "3355dc4a1dc71d87", "2293a4ac4a55b57c", "5e25c70a3b27105f", "af02248c47a067b7", "6648fddbf71481d2",
            "f27549698e1d6f58", "56b5fed2edd5c714", "e4902ac31be1b384", "00173f083f24d67c", "261667b6f9dcc2a3", "e47e1414acbe9583",
            "ca139bdcae467bad", "e4c27284a8b0c565", "1290dbfdf316311f", "f710abe847c35bef", "e7bf7cd6e1508109", "0c62105febc5aa6d",
            "a7834674e59b515e", "b12ebc048c9f92d0", "da5c7a531d6f0ea5", "9630fe2ebec026ee", "05281f55ea133318", "26a8acaf3b6e3165",
            "7a500c880ab937f3", "0ca8be91e8dce380", "bc9be9156920b837", "2373e8849c4cbfed", "fce90e8106c52fb5", "94ee86b7529a86e3",
            "6838d1fef8f60965", "c4fb05f75d8fb0cd", "990e396d82abc187", "21404138e1b761eb", "1469885260905a5a", "d63085612b692a4d",
            "812405c0a09869b3", "ba5c6af21a23b08e", "6e66a2e9c8792c93", "f7c3857d0ed6ce9a", "5d20ed990fdda4ef", "dc8318d37b74747a",
            "d2f05202874cfdd1", "6c971057791a9d92", "0fae3c01b5dbb974", "76df90c30fe60769", "5531bc20c07c6691", "de43a4917825b788",
            "3afd8cc52885d429", "b907adc2ef1f0b78", "8d0f2ba04f1759d6", "36529c42bc22b60f", "5a5bdf4e5a93e94b", "024f9751ab088a88",
            "ed87e1da46d249cc", "3a6db471f47f0795", "429fbe026573c5c5", "957a9ce56333b769", "38bf80638282b492", "622230106a94b667",
            "16eb3a8cdc77a26b", "2fe972abc541e54f", "5b28b003c1eaffb0", "821f85f0826083c9", "6322dcf2f30f1c3f", "3cf0a7098245dd7d",
            "4239f9bc2532c67c", "035de970c6ddaea5", "743988d3ed680186", "8f706aa51c074b57", "d210d598be9e5e5b", "83cc4003834b46b3",
            "7808d2b31bb2050f", "e6ff9ca2b527c109", "ca4310deb8203b83", "3d89a67e008f0ba3", "d9d5cbcdf0d1a2cc", "d6788b64db6989c2",
            "7be6f2e63774c553", "5f0f7229778130df", "2ccf67d9ec2394c1", "ff5d3fe5734f080b", "fe57aa7cd6f593a2", "875746352438f50d",
            "e6df37d95ab994c4", "90e4ee91265f6914", "1fb3b5970384875d", "3a91a5587fb65686", "90d5da61cb8a29bd", "3fd22a0793fb9bed",
            "e7096a64efebbedc", "af3dd7376017c1b7", "97a2607b119e5675", "e809a61bc363bc9f", "9309cea1c6fb7313", "e30606a28cece25d",
            "aaf49ab671f4cd69", "72788856d320c5a1", "876d3c232727d683", "0eb4338955550914", "1ee04ef37694f1fd", "c1a1a387b89b6873",
            "f4ac56864708e5c5", "836cb37c111e8e12", "4ab26e531eb0b032", "c5e65df3b1d46942", "8a93b74f4b80f2ef", "0f37df10e377b583",
            "8878e9a69fc4bd20", "1c3fd952a834f79c", "7339df76749fb8c7", "b58c2d86836f49bc", "fbff10a06d928910", "3c74f2155da3ac68",
            "44a2e5f93a4e1696", "7ad864831e4fad83", "1efb5c648e2e822a", "fff438e3d21cd28c", "87375020fa498db9", "dc38f45295a55586",
            "5c0918948d28205a", "36a7e0a962d0240d", "8e3d479a16b07668", "223aba358e741cae", "fab67c3aaebe20ac", "2ca037cf55682873",
            "d49d860455069b39", "5bcbe05057655703", "98845355d253455b", "6e76d4c5b1787611", "6aa6342a04baef3f", "cf4ed34db681fb5c",
            "98f343e2c31dafe9", "4660d85fd28e8982", "b24e6800db1787de", "3c17b48b2b122936", "6b0fde05ccf8ea91", "f903ccc62c0187f2",
            "78e2c59eeea3973d", "cda7fab77775afa5", "980a6a7d58f1f8cd", "3718757de2b8dee8", "41d1f409c9fd150e", "d983f9eb8f64f784",
            "cd93c10d855d40d1", "d055d82b69b10377", "8e8e6c28483b2a90", "2798abb469e031aa", "5fbe18506226bc21", "870360c69dbfe1d9",
            "1cf85bf3846619f7", "8e9440c5226a88a5", "b3bc16d769a50964", "e5b3cc81f950b21c", "93d089a8b3c22a2f", "101ca8f37c702aaa",
            "f069add891a26551", "39d87438a420e770", "829686548e52316d", "f007935f47c9db18", "39389f12d315b0dd", "8cb5d0675615ef14",
            "a962a4ff6d5936b7", "021b49aac23bbde8", "5cfad84d98a14386", "3fb4ecc7456c7043", "00df7e400e565643", "a53e789e2c41da3b",
            "12170c930ff7fc36", "e6c5dc86994aecab", "23218bf9aa52077b", "248cbf4eede2ba7b", "7b5388ff2e8e0f2c", "9674714c64d3f26e",
            "2235b75b0e22cefa", "2b2085a10cf4a7f1", "8e25de71d31d0778", "2cb37b6862a537d2", "616aae66dfbf1cc1", "0939dceea0b9214d",
            "bf9930496990894a", "ff6b451e941f5e1b", "98086856bddbc073", "03fbfac14ee008ce", "3f279804611229c8", "1cb49dd7c934d2c9",
            "8226df76bea59a42", "2952d792b23e5030", "3e256b4f8cc18c99", "a849f141be7dee97", "77d3aa00939306e8", "0bf10d550b2864f2",
            "6563b747b2ae261b", "71f2ad31104eadec", "b5e2a233e97638c0", "2fca77b95906bf89", "62c31262a9d4742a", "59c293269a088375",
            "e9e59a1b6f4b5d0f", "f2d2bd9ecf0d8743", "65d1d1a0e094e33b", "9d496bb838938c4d", "9f717c7a95314d5d", "1cff74a677af1574",
            "86893a3df9a9c236", "2a02b0d495e64a40", "0d7420944a00c369", "0f5b408b4368db81", "e2c327f7fde86f05", "c8ce01786bce974f",
            "72d68bb7bc54d3ae", "f4c480e1e00ae7a9", "d4ebfd4fa78d2401", "1370540834280325", "bfca9d79bb7fbd5c", "a46a000d28da63bc",
            "5dafab6beb371f54", "a0102e2eec16c84f", "6bcd35b81217fe46", "2a6e9dbaf75da15a", "fa5b4f9de922fff7", "c2578cad24dfdaad",
            "182b50b07f7ba668", "4eb86a47e2e86112", "893366cefc5c31d5", "5174c3a045d0619b", "b57c488eb6e1d7a0", "b704c7e134c8b9d6",
            "8057e0c2d8210b09", "4d983b96681cf733", "9a8f222afac1833c", "401c206637b8fd5d", "a308d8a3f7561713", "9c5dfd0cdb2e517c",
            "3ff65319d2b8a818", "f0208a70ed10aa47", "85b564890aeae8f6", "0e778df0bafa5e79", "d71581b22e8e6d77", "9c3dba3ee3a2df61",
            "d4c1c8675cb5c2cf", "4076218183ac8397", "b26a12fd170eac2e", "88387ba2951cd374", "40b3b3b5aaa353e0", "ca7fda6b5a515bc3",
            "e4a56386923cc017", "b9eb21aafde4cea9", "fbad9a78f3e9ff6a", "21cdacdd6c333d95", "8553d4ec383e5a90", "0ef8efa5be4e84ce",
            "a433659c745c5a39", "96a53bc9a6a66623", "2681c9c38a920868", "8aba51eb987e8ed1", "74bd32bf9f906f8e", "98afece3993f5414",
            "1e094cc7786b1006", "11daa72bf9c90b61", "7f6e5539d0428ec8", "02b9f176580864c2", "4823bffd21f18923", "e1acb5d629a0db6d",
            "6656285752dd2ec0", "5bf94eb76cd6e735", "53dca52065cbacb9", "42e9772f4b02b12d", "cd63096f049fa4bd", "a6f488808b0f05b3",
            "d70620ad02fa56f1", "90821eeec7be5538", "085977dbef503bb3", "c79e9f8eb398c044", "4a643ac222c9eb86", "9e1748314707d19c",
            "b5281b1c1ca28bcf", "4c715b4c3fe9030a", "067ce83e4b30c293", "d0a19a4e22e48020", "139b0f66fa501bec", "8c419bc896865d49",
            "6749e0c3a0154d9f", "d97812bcac0ec349", "104e87e5dba50303", "96b13b9c32441b81", "98cb8f274045a313", "749eda5f227bf863",
            "6049726994da3649", "49d4def5c096a76f", "d7113acbc7c873b7", "57b29051eb68fb8a", "84306ad58315f7c2", "58bbb47225782af5",
            "e5ede3fab99e037e", "04a5e51052fd7844", "9ff7b2e1fbae8bce", "11080f0c3aaf551b", "0b666187f7d52991", "f83a3e96b3694d22",
            "ae1767b2f38b2126", "df89e050715d84a1", "1e27639ee5d9af62", "bcbab79ea21eb143", "ac41b27f6dcf5e87", "e1b8c5bb696f072d",
            "aecaf4124ed2f0af", "e0ca32ea2973c0a6", "d5ed8c86ec6322a5", "083d4ad5cea5cd43", "4c62ad53f6ee5e3d", "298de9c265b237ba",
            "ddca5c5ddcd51b79", "67667fcf6b57bde9", "ac6f09cf443aa6bb", "5de30822c035b96c", "9b8a5ec202c62c16", "1d970dfb2f8136ed",
            "75331aa73b8ffd8a", "ee91a1759d7cd83f", "c24c4539c3f4b29f", "db67cdcf1a404454", "e9e210780e403e80", "2a6bf14bd35864e6",
            "92faa84832a341b3", "cc935719172f19ff", "177ca04324962fc2", "aa7160c072f96253", "3261728ef5b073aa", "d844068a7de9d0cd",
            "3a7ffea102f7c2d2", "34166f4c8b7b1cf1", "81ad3ea659f3ae6f", "c1c9fb1f523c5d46", "1e78067934902f31", "b1e9fef4944e98a7",
            "3b55681d811a00b0", "fa4b91e5b8dab531", "a652c36c75714322", "0f969fa7663426c1", "4467d44e1d81172f", "e0c3a0be4e3863ea",
            "1b1084a80efaa5fb", "8af0b178406ad665", "04f29fc8a31bf89c", "930f5b74e7270b46", "4e42f347cfd07ff7", "69c871ac721d1ad2",
            "5d4e5751c3555dec", "27adcd3c4f58e031", "055839e8a10c7155", "02236af2fd7bed6c", "e484875ea2dee786", "f36c866c3128e75c",
            "e70732a6a24ea818", "a2133e90598efa24", "90f4ce9bc51e452e", "307272ad1c17aa7f", "223f978fa9de09ba", "bae830d1564034ef",
            "3ceab570c2b096ec", "c77c8e946876f539", "69cd40436290ab6c", "929258032f733187", "9f9505ed2f4f68d7", "c1858a5662242f4f",
            "8b7dbab1b92dbffc", "b99190307c54d1d2", "83370ca0c37ca014", "95319d8d871a37b6", "57608b0718c84cd2", "61731472653ce0f4",
            "b1844a6239b04599", "516ac87ec987c334", "52d5c1c57f077aa5", "7be72aeba4b8a02b", "0df1a76a75eab2b7", "656b03dea3317b83",
            "7fe1aef9b208d721", "04b06a9e9f1e1703", "39f52fc619451c37", "e0a295bfcb68dd8f", "7786aa94d0585127", "b021fbbaf62cbf80",
            "f88b1d0b6013f295", "dd367bd8b4111337", "cb5d2d6d32c96981", "44232ab7f5176b08", "6f4a6bd2b5ee5a49", "9ae9338e00a85008",
            "14ae172f9520d1ee", "eae0ff2e12ec1e31", "7cb390b2054979b7", "a03cf75ed0ec5f6e", "51e771b8a99bf61e", "c9b041e122ea87c9",
            "268e6ca3cf8ab1cc", "7f72b27c51326864", "a5ab42f5aeeba13a", "fe25850d130be106", "6ada913e62d889df", "e9e4b1289ea00aac",
            "71c36b888a4e2ca0", "df06be294dabc30d", "876ade6d13c8b383", "be91c35eb7e4c82b", "db3794183c093c9b", "e7174603119ee3c0",
            "04942f9a2a3678af", "c226991f2d16d5e5", "2ba54b19dc22c7a0", "7bbfac6e8787559f", "254f68d73e8cfcbe", "5b2e35e0d0f34a7e",
            "7e2638d41e00b1b9", "add951da420a5460", "7ac2c9cadb5685f0", "711be6f9cb72729b", "d732f4d1bc593d3d", "1608c9fad662fa6e",
            "f804f24d5c06030e", "7d4b21f5556699a0", "e697d8ca5e4870e5", "6ade30894c55da16", "465e268c66071508", "cfdb1a57918b14b2",
            "e40beb3a7aa3006c", "5377559a2a27885d", "93bb591fae0be088", "bf7ae1e4e6e9d203", "b1bd4b5b7f97f5f6", "c6e33acb33a1d648",
            "bf4a6e1230db9d22", "95eb22b49bde9a64", "67d77afb2718513d", "28d976b68e60f40d", "9d722016ac903445", "505b4a7b9e590029",
            "814e930d2317cef4", "945b4f3aceddc6ea", "de85d5904527a606", "07948aa0c2eb736a", "2e90ff300daff9b2", "9fa794b7fe958bd7",
            "6ec6a1e411b9cebd", "248e1de6166b8ece", "efe21e0f70d025ed", "f7e58f20878f435b", "6b82a504d2643190", "733882b37dbc4867",
            "58f84cd7a61ac805", "aaa06771276461f1", "5410d7a764e1c6f4", "bb10fa7e16cdce8c", "e54711d7036cae9e", "ce651252d4483c9e",
            "b9a1a7264a142633", "c498e2023da94b27", "e69be0f7b0805db4", "65f2accf07700c6b", "2a6f2e3bc65acf6d", "3381e13c22a3b60a",
            "9dffdd0b49a6969c", "a98178ac679bed11", "2bf9b1ad7fe7656b", "ea022774952fb6ca", "030812dc331d2a2d", "d6e651b0942d2160",
            "50f688da9e9b37a9", "97f38acd81551d95", "16b508785b1a5ea9", "2751508603bff1c5", "9967ae92618fe5d3", "ba2d4cc8ac4498f1",
            "bddebc9f6a254803", "6a0c5194a16907b3", "402cc19e3a24149b", "4834038ee7acf309", "c4421a538a792f5a", "9db8f6fcc9f39c15",
            "f886fe568fc32072", "ceca5a96e2978ab6", "344e120c0fd586a8", "d7c650fd74735253", "90aa9c5f49decf9f", "561c408e48d3595d",
            "ff8ae3a663894d53", "f817495f906ce58d", "234f5637ba76a227", "171fc3f7df17d0ae", "3af556e827065ebe", "91f38fd3598b937c",
            "2da7b5040e41bcf9", "a76e529c9ceb23e3", "a4d0ae83b9ca9daa", "aabd5690f4a5e195", "a1423fbfec0d4a54", "d44f5d9277f8462a",
            "efb7c852398ce520", "58cefc45ba9c6148", "c2a78c68acb16a43", "6229af7abe9e7ee7", "78e556e480194b61", "af1a5896b666efbd",
            "6a55a97dc33f7841", "ff8b4a88373714d0", "801504f68fcfacce", "5a137421291b4171", "70e16591656806bc", "e72b0acc9008d854",
            "18042b871967c8fd", "9c92923b21133fa1", "2f96fd7377f15ffe", "e7df9d0d3e9d4e25", "1cd3a6892b23c53b", "fc2ecb7414f625ae",
            "d563e01029f8fd20", "2e12428e6310ad1c", "35a2f6bd4f94c875", "1babd2547eb8bfae", "36df33ab3cdb6a15", "09e07a11b4f6a4ba",
            "ad3e4b59967503c7", "4d4337c5540b82a7", "15a39f4180b5e5e9", "573add01c46eccc8", "5afd9376bb381592", "b2e425ab0f9bb889",
            "27d3d5c0e9b7b559", "0e9e60a0e315c63d", "731cc9e15511422f", "9d40967649d5d955", "73565ed1b58a5381", "b09fc2c28c8862a6",
            "9aa40aecfc7ac761", "5d0eab726b5117a2", "1a64cedafde466ba", "e68d9fbdfb14a0ce", "f5e80d37eee181b7", "dc0207b808374857",
            "8a6efbf204f4e1b0", "5e99efd591834ebe", "5e4c94987c20d713", "c903c43a52bd91c7", "469d0e185e5f80d5", "1e5f96554152da7e",
            "7643c45fe95196d1", "73d18858454220bf", "37f6b7bd5606491f", "7f8aaab53d5297e9", "cb3c0a84e4503fec", "5326e6c79ec26f66",
            "bf21213d3d4581fb", "79380665a8c5c0f5", "32ea4c32a8512cb8", "112370e6a5045085", "ccba441084413483", "3c0fca73dba95d61",
            "42f3d1916043b2ca", "a885698b6c7240f4", "668ea3f0f7245218", "6d49b320f9565204", "86b3e88ee0ce9579", "dc914ea08cae415e",
            "d32c369a1eebc735", "a30e9b74dcfa6ebf", "59dd1bee45e9fdcb", "f8cc8fb77b3fbb49", "8c11628d99e36453", "f93643a8300d4c41",
            "970ddfef59776308", "695807d5c8a38faa", "4f48dff31d844405", "574973a641f77c89", "dc22fa74514df6fd", "e88ca97aebf323c2",
            "bca0c58b63a4b612", "5c7812ee22f28ceb", "360edae37a62e858", "edbd6c533b45fe6c", "9ee2a7de46f89dd6", "08ec7a2067012fbe",
            "641639f4f18d67bc", "0d28952d1874c093", "062ca599ad29233b", "7bb82fa1ab2b7253", "3cdd02d3bc81da92", "8ac188733b3ff429",
            "04417de3efedaf2d", "cfc04795cdc8f38b", "a522db82cb3c0b52", "2dd4d29f1123efd4", "75630b84359c1351", "c73d8d66fe8b54d1",
            "90d5dcee2bd3b67a", "f3bbfe4aac8c12c3", "fe3bcf47eba04f2c", "abf33ecd736de831", "db4325939492c225", "a2d0f95492b71be1",
            "2e970efbc1420fab", "46c5eb071cb40b6b", "0fd265c3bf2602f2", "1a4130747cf7dde1", "426b9db1de9a84c1", "2a18a395e9ad31cf",
            "f9a13b608498905e", "f5fa1a9c14bc4b3c", "62df23df8feb9352", "d5eef6fccdda3ddb", "6fde434dda6ba414", "1acdd56d81ebee14",
            "bf8db2b4ccf926bb", "fb604ff291f72f2e", "2433fb774baf089c", "85cd3c0c5a34334b", "95104b71bc2f2e38", "12163ca61b7e51a5",
            "6fd622ffb1e73342", "c03913cde3a43999", "83d965ea1411454f", "9480f1c9ac80f134", "5a6bc8482e6f922d", "cc9feb3d2e8f3bff",
            "6734649124577838", "f52fd2be5d0d2562", "3b018ce768f85f5d", "cc89668ff59f4a55", "59a5f7a837edb3d1", "d3ee8f0803e3187c",
            "c05bbe3cc8e0a0ca", "632a1f8a99ab25da", "7ab3092c83e4132d", "1ba8bf89225184c0", "f822ae914f274147", "e8f95aa4653b3183",
            "09066cbb1837dfa7", "cb5f11c4e1b79d80", "a191443bda554299", "dd6caf184b96354f", "e94693f0970cff0c", "97e059f378084e32",
            "957b99ec0e8c3cc0", "ff431bc53ac9c4d8", "30c998a90d1db1e3", "8f3af235babecf4f", "dce27d4a5fc9fd60", "4f71f741081a1a22",
            "85635c86b063d9fb", "239ee3a9303276cc", "54ab991cf9c0ec47", "5a09eb508a9dfb49", "77e51fe4c714f862", "5c314b4dad7a2010",
            "92e56ecc842e64ac", "88e0c0631e732b9c", "c0b1128c26506bfb", "a0e0db7936401ac1", "f27cf97522990b1a", "47e1fdb5828e41c1",
            "26a9335627b79d06", "641b377d53f85c4e", "64b7c5a731571a36", "e7ce077f657cc418", "767defbdeac16254", "35056803e36af4bc",
            "a71d4bca421c390c", "72e20dc93fb7aaed", "6799348b857f1803", "8da7f58f15072451", "4667fdfd3b2c84c3", "29b216117bd97e36",
            "e76d07e34dedefa2", "440c436778ebfb67", "b19e86b6a1f67a7d", "93ee6479e4373a65", "aa6f0fcd04015953", "0023e890f8f8b145",
            "3350f049b3595256", "7a4047549cba3c49", "f00cd122dfa86f83", "eed39d22a53eabd8", "72a330948cd7ecc2", "4295a926f564a78b",
            "3a1c62536948c8c5", "49036203913719ed", "99269cd78a6a0dbd", "bdaba49b330fbb3a", "a2a09e0db9736560", "afcb350659008956",
            "28d86d4261af54ce", "744b2f30e928a3c7", "39b64a914a7bfd6a", "1dddfa577211d33e", "31a3b43fe0628ced", "dc0fd12c6e944b5a",
            "7818e69a9e7d3052", "9c94c80deb0bcf06", "3a2d9c9e34832c12", "c626f3413fbb19c0", "b6d9fc4d205b3663", "ddde8bed84dd693e",
            "f987b894c4f82368", "a613610682344ac2", "cc779d72e1f92a87", "444f6f3c6e27f61e", "3844513d53b1a1b6", "ddbd004b84ff49e7",
            "cf1b912d1222b84d", "5f3db459849a6490", "647e2b5ae2929cd8", "0c8445d269d0dea4", "09958ba05e04e29a", "b7113be168952fcb",
            "92a6cbd8e624e825", "ff89a2aebf82ad4e", "64ee8d4f73add3b7", "f23184b08181e06c", "8f29c165fce0ac20", "0c00cad1fda9c7b3",
            "6f2e34d14a3b9f5a", "86d11c91b4624e62", "98c624f4e8b81a42", "43eca092b1254cfc", "cf2f3f876a6d0c52", "c59323f092846df7",
            "53ce8cd5700507ae", "13f34aee3e3dbb30", "aa25812b216f534c", "de6f6e24736d2e79", "d6beef066ab99b11", "716771432415e7d9",
            "a54e361f9f126cac", "7dfbc84a0f48a84d", "a4cc402f9d063532", "1e8cf379fad65282", "d6f848f016e996ab", "eb265c6e1f3228a7",
            "328596c3357fe3f2", "55a7bbb3ebc2d2b2", "8c00f8bdfb0aefba", "5504a66bf9236b39", "af2e088dff419ada", "9b134cb529282722",
            "d5411eae88764779", "18eb877b5ff992ad", "a1d06d728346c251", "ee2a1fb2488a858d", "4d11ab3156e32074", "76258a106a4f3ef0",
            "cb0a9a7503c30b1c", "fd4241a12c6f51e6", "8475923c1065f9eb", "12a88701079f54f0", "8e7d463e1e481fe0", "a13eaa32a78b4856",
            "c66079ade0702518", "a7d1de0e3767a592", "19a52465ea519743", "f1324372be3a7064", "286212e2ed55b23c", "afb0142450d088d0",
            "e47159f627c2c867", "d37b99c321800ad4", "4c72ffe5ed6793d9", "514c88187464f25c", "4cf43daecdeaf139", "96bbfe83af9359db",
            "b5a5cc33f3317eb7", "c8e477212c963e15", "fe419952f162b5a7", "ce6f6df1b045c92e", "5859caa1d67b6af6", "0be1861d1d15d074",
            "d6c199a423c2d93e", "5c814894e747ea15", "d67c4a925cc7f43f", "29e2f1032b0015ce", "8c27cf38bd657839", "d3f09d8a32457f69",
            "56fc59bb9451796f", "8bcb750e6ab3b372", "a3fdff8c52ba85e9", "bf5c0886f8264fe2", "71c8551f5f90a3d5", "c1111937f5835f5e",
            "f8863b0d15133cc1", "42ebc6d0c77ba99a", "f070684a9a25f753", "7d4de63a66ce0915", "8bca43c7dd87eb6a", "7172e3b80b151f91",
            "43458221fba6747e", "fe4c645f3f71f0c0", "1494170895d7c0c0", "b66cb954e5c13471", "5a81fe2aeeafcc9a", "24b6a1439b4c9f1a",
            "979ade4748f1b05f", "d1fbcf572e963dfb", "8e74aa0eb6c3d35f", "5572608f75a8a38a", "b1f21ae04c5e56b4", "6d0dafdbad4b7aa1",
            "9dfed4ea9ca5acc8", "765ef771bac44431", "df9f9a8546224dcb", "c3659f4d634c4b42", "b79bc509b9a22fb3", "2f2ee655801c722c",
            "d4a91d3facd7d433", "adb67540bf1cb5a9", "420a48166b9fd1f7", "f3fd75f4eef9f293", "eb8a2236045ad16b", "146ff46c034f8a36",
            "978ddadee568c958", "c388f8718674765b", "4f0a9b7e1920c871", "d948a012f9308567", "6d2259706e0b4166", "ac4b7ec771d33b96",
            "e7ad15214483b99b", "d95f360d79b75dd7", "0038a0f85c306c29", "1eebbd1abe08ed0c", "5cee4c24e37b6e6c", "c63d338fb3645672",
            "186196eba21ca5d9", "47fd0283a3aa1efd", "bd245c17bb6d629e", "a6ff32fd1900b7b7", "fd5391704b77c6a9", "9daf0e9e6c5d4293",
            "71cce99697e4d710", "8d7074029afcab6e", "24a1ae958ff12dc4", "be4a229d5677ae28", "c338bc4f2631fbc8", "e62066b25f5d08be",
            "100555cef2641094", "9ec0cc788990a3cd", "e8d044eaf7dae848", "2ec39e0027804314", "8e6b4f642a5c00f5", "5a49cc39b58810b6",
            "0e7a9be6a34ce9c6", "0716e7e34a4c9adc", "cef28538ef143d12", "1f9129237f08cd91", "8ac4a7e91550cf03", "18ced803eb0d0efa",
            "afd435ce55709405", "1dc2687d38291ca2", "ffc38bc725fd54ea", "01d473e0555189d8", "a621c87d03e2840a", "285c817089a42100",
            "b62a7e428945ac2e", "aaf51e0519d32d3f", "a238d19098d5645e", "eab9f2c6b84cbfbf", "5dcc961c3c2145b1", "e07b7fcfa0e0c777",
            "01d5126fb382f221", "6c3736b66589765e", "8b3de36a9e90b153", "b89286dda787f11b", "614fe157acf9b3bc", "2a8d6b7897c970a4",
            "16506ab82ada06f3", "479802c0eaaf5c02", "f2ddca996961148c", "66e3c044f864266e", "065f0ab14b1131e8", "614bfecc2394a9c3",
            "27842de7f4cf576a", "1ee098d46f3a576d", "30616cf99fcfba05", "820618bc5d6ebb54", "a61a8d15d26c0736", "0e10234be23634fb",
            "f22f2d07b2ec6146", "f7d720bd2900267b", "d63b2b463aaa9a75", "9dcc0b27f2a19bb1", "1ab087f6fd63b1c7", "ee6fb1f62f09ae63",
            "f704c2d3d550775c", "9a0e715a299e8f18", "26955fe940c4c7d6", "ca199ff81a2da78a", "b96c9a825c542fc3", "08f50495694ea472",
            "f0edcf05392ce729", "92f135fa450aaaa6", "fa3b3d6f9f79b34c", "5cbf2fff5a7df951", "0831bb8975f78897", "72052f2188ebd0b2",
            "5a6768dec4dd1a21", "c7b634de9017708e", "d4220835ffc2d17b", "805d5340c0dc8a96", "cb7014c0f3188187", "d4cefa92a8bd2ce1",
            "d81a4b340f610f24", "a1d08e593d66226b", "735802ec90c78a5f", "50c776c23619e3d0", "393d5d67ff3e54ff", "238dad1662851d43",
            "aa62a3b355db9255", "b2fce9e1cdde63dc", "66af6972b20cdb1c", "1977cd5f8ae25773", "ea3280e920b63a10", "2d304011b9e061c9",
            "b05812d096d344cb", "c5e3adff77e9e5ae", "e654ca698abab6ff", "e9775fcf33dc62a4", "bf7bfd5ab456c831", "671f73edc1b73acd",
            "13828726c99e50b8", "d382665faf7ce33f", "361d1026369e05d4", "e697bb07993fccd5", "92560717ef20fa5d", "23a8d2a1491b70e4",
            "058b296d48a0574f", "374fd5c885ad85c9", "46d6489d9b72c40d", "bb173917d4ed38ff", "79636f90921f1269", "32c937795c468925",
            "0579f5e185973a48", "912afa5d33603dc1", "24d757d70ac2dfc7", "92275488b17f95b2", "ee98407d491ce3b2", "ff595e6f8a16e2ea",
            "b4aa237e56f97cba", "d0666586c8ff19d8", "0c1ce73e0a9f0cb8", "ac1ce0ef4a18b3c2", "4a6794c62ffa04ef", "1d39d9e2398b6e53",
            "7ae250eb42818235", "34038f9cba33578d", "fed172cdd308e6e6", "31fecea8df94ca19", "4d669d1cef30823a", "df07f37b7d96d079",
            "580bb6e26d2977bd", "90d8fe14b5a5f4fb", "6e6ee3790451c31c", "be30b3a1dd6c147e", "fdfe59d92e23cb48", "97824e95e9535795",
            "7af9fbad192435f2", "afa203d98a9e6397", "d70f9fd0938f342a", "85b7b5b86daccfad", "cdb50e41f99f8cdc", "d2d79e5bd8009420",
            "d7e1621b14d49aa1", "6b4b3d2a2ad07e70", "8fb46e2e7412a71a", "edb99f64d07e826a", "374e46301cba6486", "fb28c9b62c2d27fe",
            "6386088ba4dd920e", "546b4042a71722f9", "e805b72b40afd720", "a8a667c667e686a1", "cb8e4718ead1c688", "88728e4e953744c7",
            "c5d9c0360a776d3e", "83216eb9362ce8d1", "5d9bffdb5eef7601", "3c57c72829ce44f7", "d4511b41eb5e12a8", "ebf75223fa24d55c",
            "99905e0ad4680b70", "997153351b26da8c", "6e9f335f3ee60ff3", "25e9cb385d960303", "4123cdc25b4b8733", "90c07df5cc6305dc",
            "e536153a7a51655f", "07859294dbd8b563", "eaa2d1c59a7df962", "4c225c99cd785667", "b59d9dd0d3260e4e", "47c9b1774d05f12e",
            "e77b50f34e92ac99", "78ef0c2c6a2ed531", "b720e50c1237cadd", "e480733eb24521a3", "fea3d3bb0a5cd783", "8fe28c7be47fbc34",
            "755e68a457ff004f", "d2a36a3ff7bd5599", "e1e2ffca3c8aa4b7", "633dbd57570296f6", "d417c5413f542fe6", "2498212751656176",
            "0a4e83a28ea1eb60", "3e33e3e987370317", "dfb3c3c3a3201d96", "800d0f37312b2bd9", "91ccc07bed6bb9cd", "b0a09d131a687fc2",
            "c4bc916443eced6e", "d8345684e86b31cf", "3a2aa4facf94f27c", "1c6d0b9b6d29ec22", "7e69a27b43438deb", "0aed27a37cb8be97",
            "5ce3df1433d079e2", "752e8487003b9e00", "75fe2255cd785ecd", "fe810e83fcd5bc8f", "65294ea226fcab4c", "dea4a35fa6af3fa8",
            "c310eabfc44361bd", "e60b3cbcaa43f033", "fa98d1e21efe765a", "ea272f0b499451be", "062c5f0fa5c55dcd", "58df2c7262750768",
            "92e9dbb311386cb1", "77765b50d1bb90c4", "a1241aab8cfbe3cc", "9d6542a8fa0e5b5d", "55ee6050081a845d", "81716491643a1285",
            "43ed19e8d3bf8d65", "3f122e0fe846ebf1", "6c0cd36855e22ebc", "54f75ab5d635908c", "7c17cc86c01f582e", "aac52c909a083a0a",
            "c56516135a541c42", "8fbdcf5ba034b27a", "69936fcb79249fd2", "7b53b6ce1ad8b7b2", "abd0bada4ebbfe11", "2b0683d9a1695961",
            "b65d3fbd43ff6437", "930aa1ae12e609e1", "a5a169f7dbbf1d21", "56c01b9b9a4adb99", "929f629d02dd8c6b", "630a003bacf37f54",
            "36c80b2afb78067e", "3ae81f5475f26819", "b2fd9829a97c1054", "017ef507f8f9f70f", "2906dfeff13217bc", "4ead46cba7d59e45",
            "3a882bbb2b11ae8b", "bdf46e118bd68718", "e53d422f4ec6ec71", "e30a217e49f3cc2c", "5c0406a5525f0d35", "977c898e84b103fc",
            "5999c1e820cafd67", "92fb2a05536ea651", "18b8c4e5d5922c63", "16df66a314ecc80a", "bf5dab76aa107054", "1ee5a66f081b2018",
            "90f05e38251f805b", "7a55bab7a72be8f3", "5a5c7393c670d781", "fb70ef19289f490b", "3ad1117dd1c6cf52", "fa65b8a6760fa346",
            "ea8718a7eb2de7fb", "bc30f0be5d6c6897", "2ecb5cbdd241a514", "ad6be1905d70598d", "55a3b534b9372c9c", "cc1afbc07a9eb7e0",
            "d56215bd60ce9249", "72673632daa0d336", "80b93906dc367be1", "802d689f1903e794", "18292e901aeb032c", "4d873c0b359a7a59",
            "0bb4d0ce8f5f7c9b", "5b065ec220f6c041", "9258a9790704c7d2", "dc64b87da5a38f04", "53b1908b0986ffb5", "c1a9b4f9bcff25a1",
            "e8d7f6ae35430577", "ab721f5645aab862", "89bf5525bcf28dd9", "7f71cc28ae72c954", "c1a177726facfef4", "68645bb599a11477",
            "8e2efeeb31250ed0", "3940a0ec4369ea8d", "8d14ef21a488da11", "d11d6e04bd6f522c", "a5a70e72ef5ee815", "bb1de85be8f07785",
            "28bd069a8a558d8f", "e165e3307961d3f7", "19cd710d97beb6e9", "a084e6f002233830", "442b62e7a2bf04f5", "470ad2abc7994e0a",
            "420bbd15ed072bbd", "d61c48c45839c626", "cf21c9ef2334b744", "0af306d31caa51c6", "3e06bec07f629744", "2fecfadacd72351b",
            "2a05d28f079ea3f7", "1d38c25656681363", "9621ad1e32f01a29", "1a37ae2afebfc593", "f7f05e39352ec515", "00d6fdd4f62febbf",
            "0ee8ee0a03fead79", "e517d7262e0036e3", "23906f1cd6df1b12", "651fb288d720a41f", "637fc04bf666e9f1", "4feed07edbb65cca",
            "4b3606f0d4a457ae", "4edba5c4a3e5c491", "740742194568b6b2", "4dea30b1e38deabb", "23c8b20205f6aa9d", "9c6c1b898df8c081",
            "520c320634d7287c", "6a6e3495079dae8e", "f79c87a986f2108d", "68254bb117fbc768", "fdb074bce5da14de", "f3d8d8d8aabfda08",
            "0453b8227953e963", "4fc9f9f514ae997a", "73baf029fdd66dd9", "fe9c67309194c88e", "a64120c885326d5b", "fd13742aea0939a3",
            "c2b12247bcff5b37", "34f92741865634a7", "c68b1d18ad29ffac", "762dd9e37eb9ff15", "3fad4b4715d2f063", "3d05dc0f35bb6181",
            "a5185707f209364a", "59c413f67a83ab99", "e27e3706316d8a2d", "9693b3a333664ed5", "0720ae26131d40fd", "87652a1144339281",
            "d9e6c53ab4b9368c", "1d560af37bf2479d", "3acf5c2e24651a98", "3ba4a26bb60280ac", "f94375cb6bfc4a4a", "5e953da356ed98e1",
            "598e8037540a3f02", "23ac15e8f594df59", "85de2abfe12ee578", "7f02f24246b918e6", "72195256d59e962b", "614deb0b7dd58298",
            "e0bb03596bc79151", "b343b9dac986842a", "e922b2cdf10e1ae2", "47ba9488ba1ac086", "41dee1cc1c21d3ca", "6bc255c44bde22e4",
            "edad170171971d06", "fb508cbd113dcbae", "6a6476290b76a1ea", "98489ec4efd5e8b9", "75b58afb7667e56f", "7dab5aef35600922",
            "15de45146705161f", "6cac1552bb721fa3", "d09bb24b9ece9b04", "423d1827f19fb66e", "2597aa570e02acf3", "2df35b00968713a5",
            "5edcff3c9fe254c9", "76b88de6640a74a6", "68e78da8dc36cc38", "e170e4fcfe4bc0dd", "8270014881531800", "cdb2eb2436cedc4e",
            "0f4189bac1bfde19", "650855af1b1fb5ab", "b88d98a077b45dd6", "697cd1b6a56a84a6", "74efc29aec732fd5", "8c76395b65aa5ecc",
            "3fc7fd271ca5376c", "39119c1aa03f0ddd", "9d8de248210e1a9c", "8f6b2e7bd35e1f37", "42a81660b593ac5e", "5bf1d3178f90c87b",
            "2424226f45850e3a", "3971444b0f3e7e9d", "b3413405438fa964", "bbee34f0da938c50", "9a0ad0ea07512a09", "e56eec1336be9c6a",
            "464c4d203a80dfa1", "eb76a976f56402d5", "4fa44669d42b9660", "11fdef9e2530c096", "694857e4ce926b19", "4f5ad23101c8369a",
            "5634cde3d303419d", "bf28f4e35db46119", "bf7e774f9f4682f4", "3ad76548c957e2ed", "ac3b7b73e5cbf11a", "cc70a189ce0f6cca",
            "2f1eab1f63aa0325", "bee4ffd59eaa038a", "2b91f3dd194aaf3a", "69827ce3ee3be5a2", "b820ac78e42c7a5e", "fe1feda295a48ca7",
            "d564278076f41066", "6a507464132f3a89", "9fc73daf7cb1531d", "a8db6a2467414a26", "53eddae5b55e6bac", "f1cab1a33a1f23e7",
            "b97e1449d6b75cd5", "d7d488cc3bfc1e47", "94f0bd7d4be12043", "137f6edd71631daa", "935e7a3b9829acc3", "2b9d4ee9d1388c16",
            "21cddfb96cc600d7", "abd899e93cd7b38e", "38dfba7ec632d0fa", "370ee90c0af18c91", "ccb01cb0c3481b15", "be9cec93bba3ed0b",
            "b8deeaf04d221f3c", "03fdb00d6c0da8c0", "bfe51a16352d16f5", "aaf9d8fd19a167c2", "67c2e8264f030d05", "6e95de8bf8599509",
            "16678dbb1c3bfe62", "873e86f70a06b27f", "5890e267b4bf6942", "9b3ea0ff943d0a3f", "7bea10575be9c4f3", "e5c36930e3074478",
            "a551e8195ff13dd4", "12fa58140bf619ba", "74f0f09b1b044ff0", "4f4f5e3e2a827ce6", "ebdaf851610052b9", "ee2258434ca34128",
            "1110e616ad934982", "1fb1f5f491b91946", "cb6f439ecf2f6d12", "49cbca81caa1175c", "543874924ec99d3f", "4d88d5b1b6bab763",
            "510dcf40460970ea", "9e97f5b2cfcb3e04", "13541a1fd4a9c494", "5fc6e58bc96e7cd1", "7176d7f182a7169d", "cf832b3870b13cc3",
            "eb73147df03a631f", "2adb9390767db75c", "05d51a20f853e777", "fdf878fdb266b1c1", "85b12109a9911f12", "ab31fb7b43eb218e",
            "9e4187ef79912dcc", "a741347fa18a3f3c", "0d95b030d8322e3d", "620d3ed3c0912d9a", "8df265457d254a62", "0ed260cae5ef3b6c",
            "9e512a2049e66ab2", "5d19cafb1f71b54e", "c529471982091d6a", "b655ca430a75c30c", "61ed7d7ac4700f7d", "e3c38b1a47fccaf3",
            "db6a4bb7cbfc193e", "2a62380df14d1dd9", "84b86882236ab54b", "412cb2fa70b284e0", "24ce8970d075f24f", "f32fdd259630f5da",
            "eec2f33a0c71bf68", "461470f0a7382ce1", "49cf366e46f54d1d", "241d4efa37f293f4", "d8c8678aa5ae25b6", "4bc9a84c9f8b27cc",
            "3a4dc03a196b120f", "014874b3e085ee97", "7190daeabefc8a5a", "82c74bb465e0ddde", "ed076cf148dbae13", "80134f67a297a748",
            "6a39ee22c017f688", "577b6a30e1a18d34", "d63d75c41b124c56", "b31b3026449d1cd0", "018ffd58e7c39cd6", "961234f151f3a6e5",
            "39dd74c16a8dd0e9", "d986be66a8fd0e2d", "8d563e2656352027", "b29749dbccd12d8a", "1e716793f1ee4865", "2199a682b55d20e5",
            "6e2550f409f204fa", "7d4a0a0bd61dbe5f", "cc4a63b55b201d6b", "2e5cc110fb4590ee", "f6598c05f495f8c5", "3ba96c0056e65ecd",
            "3dafcc8fee0f98fa", "0b8ac814c420487b", "ead678ceb2dc635c", "e436efe2ad12f005", "14a2ed1a21c2d27c", "542cd0803741fa49",
            "5e4e3e5337d52792", "0e78c7377af1243a", "2882a14e02410e7d", "c11d586d531ba6c7", "6f3395a825b66403", "59999f372425db5e",
            "4695124fc9e16875", "8e6f3e2743112ed3", "58dfd243fbd0508b", "0cc38e4545afacd1", "50dfc3f1dfa3a241", "dcee505b54b21f4d",
            "133ae186a527f5e6", "0309ac9a168e545e", "faec508019f3560b", "89312994bc6c363b", "2e49363cb121d58b", "9e773bb9ac9a6214",
            "fb4992c9ea915891", "336de9900ef9a79e", "457a1763ea08a419", "3b12e22afdd79e0b", "216d526b7aeea832", "2d316a8d0443be5b",
            "bd07bc7f13780cd6", "67dd450ed6b7c780", "aa323cf0427574a2", "22276219511b3c08", "126409030a2d1855", "b7b19cadbdfc3977",
            "6e5c71d0ed661b54", "0607017109731e0d", "7d11c2f003d2288e", "cd1884dcd0d2a44c", "7070d62ad0def4f1", "55f7daded1ccc6f3",
            "831743af72d7f740", "87e2fcb229b3a77c", "1f4b04484416cc33", "3310096b73deb623", "30be5858429ebe0a", "2bf8dc22f1e8cb92",
            "bbb8564b6d4329f3", "8d35f91c0e6bbc27", "0f43728adc4b427a", "e7d381ebe0df0e68", "b2db68add85107e7", "7bff79f72c7c4042",
            "9f8b1503f4466f06", "56aba6420ac08451", "d239a4813db6e232", "25913c1140295675", "9519c586920f854c", "b77522a6db4f98b7",
            "f7c1c8c16a2458ce", "64635ff4d6d921a7", "516c986c64c38ec5", "5680e04ca44a2b1e", "7bd57bc5ae48f83c", "fcae4abebbf233b2",
            "bcc0245348715f83", "1605177a67e0e56e", "5097f57d91bf0f68", "6e73553dc51f23f4", "0bd887c8f7ee11b3", "f45ec0c57ccc56d4",
            "89bcb96aa68247f3", "0319d897f4ede6fb", "54a5e476005a3d19", "90313b3ab97cb588", "8c6053eaec0ad629", "cb797d5b94880a74",
            "dbed74c57e8d6161", "54a715f9e97bca51", "93a1612285652292", "eae64c1b5162fa6b", "4a64a77ce2677400", "07e1297e97cf71c1",
            "bb91e9876270fb6c", "f4aa8139117d908b", "bb4dba7ff6ce89fb", "eafceb9e8736d79a", "d32f5ef18bad7ab6", "b15854ddf4cbfc94",
            "4449160ad6cd733f", "2caf381ade33ee39", "f510528b6e5481db", "84a3f9e62ecba64a", "72996ece3e4dfee7", "040d6a0765864308",
            "2c18ae2b93251999", "297af024ccc6b489", "482bf79d59bbd25b", "fbe3d7f1ef932d1b", "c428938231719d35", "d5d743d8fb9b0861",
            "4586f46dad73f080", "07dcb16f0ed2a4d6", "79d080bd5d4564e3", "f8a1e0528b9a50a0", "2eeb1e5fb85b2ea6", "441d71736fabdcdd",
            "b65bbd831fc475eb", "a02c1a910afee53b", "74b66601e4c6541f", "6549f81a4a95abd6", "a2beef68aa9b551c", "c12ffbd7beaadd36",
            "cb8631187bc52bdd", "d013385eda645dba", "0a3cf3191893ce56", "d387f946b84a633d", "fdc5fcae9057e990", "dcbc4efa61f09ba6",
            "257d0b2af18515c5", "1058d1afafe50561", "9a6c4c9237316444", "d1aeeacb1e303feb", "c0e5dd93549122d7", "b53a19712d253049",
            "b833603e2dd04bcb", "0cccc8ce93d2ad8e", "f366498237b1f13b", "1fe411dc56319693", "99593dd92836d3e9", "bd45120568c07788",
            "ef2d364dceffd022", "f2932beae26adbb3", "b65ca305b8c36424", "eee51a7d3f82485c", "e084d02d1fdab994", "7b994eacda07d44e",
            "22d5468c8d951063", "9e06847486ce81ff", "75befa8d77376a61", "6682b905f5881706", "c1d3c82199dce2ee", "cd8f6d5d7a886175",
            "9aa3b3f2e42fcd71", "fe562e52010ee95b", "9922d826290dbae4", "2cdb6132d7e2403e", "3262c1162d369e99", "08cc560a976c3402",
            "625cd95a0f8cbd7e", "fe7b110f7c99de9c", "5137a40a3bdace7a", "6da4f179acea94e0", "df96dcb6b560e84e", "c7e168a9121ddf2d",
            "d77fc1d5e71ce6dc", "23c2f5c0f38fd07d", "10a4279da0e767dd", "b620ef472f6e7d88", "e0bd84e039aedf53", "7bd5fa35ffc276fe",
            "04f1fafdcdf3cd75", "dc1e5472b739162f", "16076406f75d318c", "5ff5c5f5c8855e2e", "544861d654d8a3a9", "052466b128deef4d",
            "1f32390ccc2acc11", "bde004e449654419", "922a55974faf6f71", "191cbea8d0e30d9e", "c0d57b5dd3947c48", "007904fa6548c9e1",
            "a34a764a1227ca23", "1ccb20e35a4faceb", "5161e622aed1a827", "dc945387b99dd2cc", "c4ded3b9e25b5a4a", "8ab8294f70668f73",
            "9940022a0150dc89", "3bb6d92d5068fc78", "35e69a5a73cb51a8", "606c4b10a6ae6c88", "770b7b12d56dbbde", "e9d64823ee1376eb",
            "010d2a41917adce1", "ce5290b6164766c2", "03da502ccb6dfede", "2b73a904c4276e76", "bd88be2f1cc2cb49", "e060c9aeafdfd636",
            "cc8c67c6a142c3b2", "4fa64a47c80ae502", "6d372f84ff6488c4", "7d6bac214cb4945d", "6b5032ab1595ccb5", "b5656b8078b6682f",
            "492bc24c020a9ee5", "d05e88444a448c7a", "62baffbd59eb5fa0", "3eab37d20b6eed52", "a2cc5174bc3811d9", "21a9e2676016fa2a",
            "0b71c55f90dcb1fc", "0eacd20c71ade0ae", "c292f72f987e3ca7", "d3f80383f86de3e9", "02a6a95a6cdb72a2", "4c83e732267304e7",
            "3bcd5217213614e2", "04949ed414d31719", "394e4b4eedee54bc", "df8d53a4838c792b", "f2398ae5316f94b4", "856f1b080d009f5b",
            "719942519fd34e93", "ecf7893d20212358", "f940e3ab99c4e68d", "09ce32b9b267c1df", "77d38647d46d9b4c", "dd89c15418073aca",
            "64da744a48949c38", "2783b58491734513", "7cd745714f8784cb", "860e477727f99c07", "da09dc02cc9091c2", "1ab34f6611936936",
            "5d66b18aff392224", "034b2fe6fff12535", "b3e0742fa0f5fd4e", "32c3e29bdd5a109f", "f6451b022dfd177b", "befc1751daf29bed",
            "62100dc3f471ca8e", "46ebf994a659ba58", "b5efc20ddff1fc38", "da20c8fde4d3b8e0", "4d602f7bc4ccfe34", "6b6a728567e05c88",
            "6c9b1a0e9877cbde", "e3ec5b7633af012f", "6545f3f59377b050", "849fc15fd48042b8", "2a42c6733a4f16e8", "a907ca522caec02f",
            "7729e97074052c90", "4e03bdc4fe1405d2", "80eecb53ad1f064e", "81ad98fca1f69583", "eab8b5514108ae04", "2188460571d73e9d",
            "006240cb8e62e5ed", "99b46f11f3c1af33", "e187153cd5add98f", "02abc3fd5419a19d", "20490ea3d25fd1c5", "522e0dcf1b969f05",
            "adc31e64758e95de", "d92a92212924bae6", "ce929a0dc9b3ae80", "4193981407b9ca87", "48d14b003a5e9c80", "32f2692da0d5e4f0",
            "11c658be1dee07d8", "45c9bf865fa16ad9", "524ddada4c86bbb5", "a091a186075b105b", "7f51d5538e6b1e67", "f90f96993edb96f0",
            "632bef2a34f073f0", "a907c993a75e5241", "091897a2e117820b", "83f1f4038a2f1527", "7685dc8e2ab3f984", "58ec00cd524e88b8",
            "a06691623fc0dc73", "ee22eb599c28f71b", "193b2dc48cbee6c3", "517e902443d79280", "39f96099fc4262ae", "003f25706b92143f",
            "96bef222a800d855", "c8aaa9f416c7552c", "4c5dc7d3171b6769", "53b3fdec9fe39761", "a7d1e454d145f902", "32c16e1cae993309",
            "aac364856007e4cc", "e5d856bc11ecf965", "6a05fadf85036486", "19ba0635c186c636", "b53cc4ee4ab53b56", "9a57deaefd755a34",
            "a20210f38e5d6584", "62bf398ae2201dd0", "97a342da1eb0b8fa", "a135c95b75cbc41a", "c3def01e5d6337b9", "baf223f9664ec0b9",
            "fff533aae8cf6470", "149a936d237c6a38", "b96dc7e1888378d9", "4f013381ed91266d", "255709ab2a475971", "c8536dd96c05fac0",
            "510871cda0a3e985", "47af1c87e30735f4", "e6ad2299cdc81b98", "9fa45b64255abd6e", "e32d41f32727caf2", "d30d56353aaac03b",
            "0029041af0c2ade2", "d7e16ce00f4a60df", "8ea898d393c3a4f3", "cf9c52434d2a3fb6", "19381ee88ef7c544", "a1a2df6146b1520b",
            "05ba6d3616a0e26b", "c3fcb23c4c640520", "cdb908db1fc5aaaf", "0d3d63461595d85f", "b5ee6f1d5bbe9f03", "134e0ea4ca678480",
            "c0692808c7b225ab", "2bf55c31f1307155", "cb62c87aa2b437c3", "6650ffb4c551299d", "1826aabdbd9317d3", "3616eb42a97617d9",
            "931ddee5b0631e9a", "e68000d9e760ce6d", "21d7a7ea94499a0f", "98a5b8f8ab8a8871", "18cb08ddd1834d7f", "0fd1895b9adcf5f5",
            "f3753b7db3bb797a", "98f9a9600552de9f", "b35e74ada8e88bae", "4c9b7c6d5f256043", "4aef9c45f88af63d", "74583ecae5696b2f",
            "d0c66b0ea3d722c7", "a8718102838d19cf", "59cf00439d7dfc1a", "4c8b4a13a583731a", "322a7ac629b0b6b3", "b49ce5de52175e87",
            "fc924008c98530d1", "a84548d08305032d", "e709e03f7bc8f9c8", "1cc5dcbadcd59ad2", "6e1c5ae4febc1178", "401ac4b3b8801054",
            "8fa94a45abb0ed5b", "40219acccaa3576c", "f8843ff6b1e335bc", "8b6fdc7ecaebee68", "2cbf4628a97583b8", "0a04160b73cabb91",
            "d789f5d1046c3f79", "0d53c1d0676f9291", "24de8b27bb51ba01", "f41b88c740277dd9", "82299bfde1b1b847", "02853ad392f75664",
            "b9b719d48752e6ed", "4433b600818b1712", "086b662b19583919", "fa45dcc91de664ef", "673b4afac0835488", "a334eaaf842f7b5a",
            "f33f614aa9f839fc", "91be96b156393379", "2c89ec6f73c99dca", "def5fa606652ee81", "ae241432a490397b", "afa4b434067c567f",
            "56cdf462194a731e", "664e3b293e604b48", "23d30bc61cb64b16", "d8b8ed323eb918ba", "0e28eff2032bf018", "7470bf0fb1f234b6",
            "e0ff9db9c799b96d", "d85945d7002435f7", "c2fb6585af235ec2", "9f4a4a2977ff8207", "5ee3f31776772870", "2dde27c868cac774",
            "7fa47c3cc31526a4", "80ad4e29ea302f05", "8edebee6f311e67e", "a7a681da4d7569ce", "3a7b73375706b513", "ed651bba4ff1093e",
            "8908426b444ca907", "281be7728ec216b5", "8bd4a6381b44c62b", "804984d03306c052", "cceba407310ead9e", "f38a74d4c4716560",
            "4383b4d8b0b52933", "f722f9adb04dfba0", "7e896c8e822671cc", "98f9b5289f78e94b", "38e92c5c7d341044", "60b0634c6d8f9ced",
            "c53e8d753d5af70e", "36f7e21f2a1f3585", "6438e3091309449d", "d3b87e3565abd69e", "af08a6a3a593b556", "0d1a9556e695f42f",
            "7de3090cd1157e0a", "08d0ef560dc8a6e4", "49e3b94f682f2266", "b4ec48dfa41eef55", "7f051cbced68037f", "164a5b4b60244ed6",
            "79fbd90bf5251f70", "2237502e7acd3d06", "1a7398c7bf901df1", "3f5e63471ce6650e", "fd23b8be64fa253b", "95355c1959afb326",
            "b457bd5d41564989", "1712532e415fb08e", "47d4d635f6796129", "33607184fe69c75b", "9195ed3dd4183d0f", "bb8cc2d3a242e847",
            "3f5c9cd1b0fec7f7", "605ec237b0ac86f0", "f4b920bc3f6c8ccf", "ae972c55112913a5", "950d877526c41073", "33a7b875a6498acb",
            "757aee2342928923", "13210c53ec4b2292", "91dfc9079401503a", "283084a12970473f", "4d8e95f1dcca8b34", "19d6f3de308f553f",
            "bde8109a4cd8b695", "5db70732568ecd4b", "8071eae9faf87d16", "1a90dac683afcca0", "8b2462cfe3b7839c", "4bf798020dc95e58",
            "0c4a805ba903cffc", "a87a0faa2b4ccf9f", "541aebe89269bbc7", "5db0070cc421de3f", "29a6631c5a6404f4", "7c8eb60ae1576c92",
            "1d1591e6ff5b5879", "f6d0acdad67af724", "1c9488a6d4cee310", "12c9c7ee83aae39e", "edf9adda5d15c934", "7c94e1732808ffe0",
            "c997da49fd3258e8", "90057e4a017bd495", "c1b80c47f1cc7c76", "5495d51fe706b297", "c72e424b68fff7c0", "628f4aad4092b509",
            "b6f18488132f6491", "a74c2125963c4e72", "7a3b6ac9f3c0461b", "5d6809b27aefd0e5", "7cdb855edbd749fd", "3d13c8feb309410c",
            "ea8d68e2790e0e63", "c2d87a98cceacc01", "7d5074200aeea7a1", "83820ce976b43314", "c185630716818c22", "99d6672b0aebccdc",
            "3a64f431bbccafb8", "e11700749e4c0b21", "975f7266c0de8113", "7ae9577ade63c387", "c74cac6ecae9a468", "c0bc29677b3275a3",
            "94e9133e9cf86553", "1db468aae1c2b789", "6a5b0a1d62ca10f8", "c49f1ca733947d89", "7b61287c2657f9eb", "9b49de0d6d19e5c8",
            "c157247f0ac00bc5", "6e64fdf711b9ba7b", "4d6ce4482c28ff41", "5aedab580b90c898", "1c474cc6173dd6dc", "036432ad6d457068",
            "d48ba5c6e57c742f", "978e8bb6d7f9747e", "1f53b88d7340aebb", "3584dc56e599aff3", "9d085908f4426916", "39a2a94c7687abbc",
            "4f6eeb6af7c0e3a7", "bf42a3947eaacab7", "bae0c55041c7ba39", "f716c9261ec081a7", "c841e90321c81a01", "e14fccef599b51c1",
            "3fb0644a6b74a5cd", "d3f62dd986cfa7b6", "b6a2e96ee8b686cb", "3af7cc31761d20b7", "8b27e4f43ca508f6", "3d2fb93ca997b99b",
            "34c3c812d5ee5956", "57ecf3d2ebcf714b", "d84248ed8e99340a", "ece2214e0eee2aa4", "a01ae4dcbdf8fa48", "7156ee310dfcbaed",
            "0aa73f2efb63888d", "3a46ebdc248c9653", "bada995e2c0f41c7", "d33be4e8848da5ed", "4443649661a03042", "03e2ea17b307849a",
            "34dc19357ad18811", "69419e4a86732106", "c520185f5e3090a8", "fb3c0489cacf4a44", "867d3b3b20cf8312", "de4a1124456072a2",
            "347ba0e00d789a21", "2d6dfac64a49ee2c", "cda432a991f7218c", "4ab7369f9665881e", "e31f97bb6f5c150d", "e71fecbbaa6bdce4",
            "3822ef270ad92868", "c3b41931f0ec7d02", "124d290f5c4cb175", "6e849c3e71244ca6", "9e3167ee1b340394", "738e83b0d9c383bd",
            "0b6ccf465623b314", "8af13740417ac25d", "681f754a5891ecb4", "0e925d37fc3ce6e6", "cbaaf1df290b9c48", "693aafe85780a111",
            "8d09ac6d3cc1ebdd", "48c1a556536546a1", "a67c8dff0cb1f9ca", "180e603372b8cadc", "2070f000733ba8b0", "ac5c2b58bc29e8e7",
            "0927d731c9ad12d1", "9f3233d85870ace2", "9276bbd4bb68069c", "78e9465242ad6671", "0f8fa65c8f013fdf", "926889924805a6a2",
            "aa9dcb62a9971424", "1ee8544f622f9fc6", "ad01916b2ba2821d", "2cd3ce83c4ff9f2d", "fc05fd420d8f213d", "5912805c25e39c93",
            "66770ee66d40aa55", "46ba16ee3a03e3e7", "ecf2ca4cb503e69d", "f2f4a1161cfbaa3a", "47b58efc40345696", "4d7af5c6fcc2b404",
            "f3c923e540a749d5", "a07f5346dcae33a0", "aaf4dc5e98918ef7", "f5afff7b23bc16be", "ed638be42cd13523", "9c67a99668bf4723",
            "1f8367db31a62c2b", "f5a5dc514c393889", "75e1db23e4c98a36", "86e76a324ed2205a", "fb1f7d994be5b5d2", "a3cbf7171ccfd540",
            "76c1289cee295ff4", "0e00dff089fc20ae", "f35c51018c72488d", "5b47ef68c5d7f871", "bf85a937d10c3958", "f17cfba6ceb0e09c",
            "e76eabaf872e942b", "162d2e149de308a1", "64106cc44a465c95", "3c60c297cfc9b605", "d54f96799d442b86", "dfeb6ff94a255ab5",
            "a7ce71b80d74a673", "4b9a41ca5f84ee9b", "2cad3f89f73b0821", "a0f8b1faac4eba09", "c4f17998abad87e7", "1a36c7a22a9c7f28",
            "685ee39a060c1d33", "4179644fd31935d6", "59a40a02904e2de1", "e3c4efc02b2d296d", "5e498259ba4a2c3e", "b537b774d033b97d",
            "a2a9dfa59e74edce", "7e17ba2fd61b6f86", "b6f770de9bf2ccf3", "815ecf987c3b044a", "6cc0d92e8f6e824b", "06896e5fc40d44cc",
            "975c48213b363cd4", "df92e01cce9b43c8", "9d92a651179f1676", "66fccb77fb2e9141", "34982e5a94953ae4", "ccbcc84943e62529",
            "70a2573c3cc4ff24", "e8e13ff82fa7f0a2", "c70bf54539f1eb86", "bf2c316898011fd3", "c3716148598ef772", "d5b952a548a3cf4d",
            "274466990543e926", "c7ebad3038ed13df", "a2f3c8ad8c58b0b9", "5fe63fd53247d8ae", "7f4011d8e7ffd1b2", "93cf3b562235d2aa",
            "c8aa648bdc858f7f", "cdd611994e971c15", "ac91b3e603f2475e", "2d472a57b856f14c", "cf282794b27763cc", "2745fd6f516e6b7c",
            "20f2c4f993e4a6be", "f6b9f0463cdb7b4a", "e11099ad5a4726d0", "b9f3c4d8c69070b3", "2f6718832715a542", "62a6a160edef53e5",
            "b79067b925751eb9", "ae2f886c821c9dba", "6ec5d51c7d3b119d", "0e3c0fa8af74b8a2", "bd0981aaa059a2ed", "f5c450e5f681ed91",
            "a5a3312aa740178d", "3f841443b704a774", "d7c1e526407e6bc2", "b2cb736e3841e0d1", "70d6599887c63a3f", "ded494755250e2f7",
            "173059bfae123c2b", "bf71bb183681c646", "ff9868464d81d93e", "5daca8c8e71d0277", "827cf73e18d8933a", "859da947f53333d6",
            "6bd009b0f6c4a2a8", "d8d7bd29546a55e8", "64a658f8dcd1a803", "e5b66f70f184aeab", "19a727ad68754df6", "5c52ef4837316392",
            "b830016d89f78154", "669eff18270286e3", "b95d98422ad84976", "0a8746c56c069961", "6583033264ac7488", "3032a9b544ff6735",
            "b13041a8e7df5483", "bb9511956fae348a", "7cf85da0b7340e87", "b832e7f8c4336ef3", "2da7afde3d8fe804", "9c85c79776e9176b",
            "f92c0988ca72f0aa", "5c726bad4450f563", "c0097cd01c8c833a", "d2a3cbd2ad22c14f", "476154a567ff133a", "f311a8f7c587157a",
            "7b8c88f4c02c44e3", "3167e12952af5dc8", "a7342e3d43b5b5f9", "dfab6784b0695aa1", "20d5ea4e599d105c", "867b6cb9ab4498e0",
            "8e314027063265b1", "11b7355b86cb19fb", "3ac09fef7f4c0102", "9995318d89cf36d3", "ecdbf8085f86995e", "755ad5d2ad8d47af",
            "d50ebf2c2a338c52", "8961fb70a865c1ad", "f0b165b4ecf22758", "3148b8f25351c439", "0a2c51334f545824", "47ebac8de7c19c71",
            "d8ad6543929f3108", "44258fa62c0bea89", "c8e4bf2ac140840e", "e88e4aa8837ed5c1", "4051960da3f023b6", "9b6e24b8f65d9339",
            "33b6b12d0d1bcd80", "41e5652dfa583afb", "1e461d83012dd0df", "5a04a5b743731f04", "826860b6bce271eb", "611bc420d467e75e",
            "9792890e7af6fa6d", "215ff139af29ba3c", "9d2b2724eacade5d", "d8a16faddc1a962c", "691eadb5fc6fb052", "1f0c0d60a8a2d07b",
            "8fb0adf615febdd4", "fb058cafa470edc9", "81e2249deabbb591", "b8fd4b27e0d169ce", "83750f1aa6f5124c", "ce756279674e3fdc",
            "2637f663d55091d9", "cfe1a0e0447c22e0", "27fd4d72157cd13b", "4e27d5dd6358d89f", "7a6a7011abda42e6", "f607e6611abe0584",
            "afa2cdd87f92dd7f", "055fc32af59b7c0a", "b7925b6c573d4321", "06771e9fe36d89e6", "725a51819bdee24e", "f9317bd8159a0e28",
            "78769f0e8187561e", "bd624f735a738398", "0eaf368ad5ed4ccd", "9c85be0ec3396b19", "844e39b71241e4f3", "1dedbb8d042a98b3",
            "1822aff6e62b8fb3", "b83a51f2673c99ef", "b5dcd540bcb97a95", "064302f0137a85e5", "ad884bcefae713b1", "17943ebb4f11fde3",
            "5e9ce5ce4ec7ecb8", "d19b4a98f530b9af", "e0169659062a8003", "2084917b66705739", "ff25f419b2ec36e3", "d09a5c9769e0400f",
            "e1ef5e5ddeb37f7b", "03c31fecb605d392", "84afc71b0d924602", "c9b3341961679c5f", "1be401c8e463a9ef", "741a8940d9bc5950",
            "693832b963f6ab9d", "279d3fa2972ddd2b", "150cf45d3495c386", "7dfdc2870ee69d56", "b5de223dc0d9d071", "3a4a3ac5635f2e0a",
            "5ddb3801f1487fe7", "264860430b879aa9", "8f46afa3201cef6e", "ad9c4bf44f7d57a8", "a9d02cbcf3daa67c", "e6b9be6661cb7190",
            "6a49dc65cc9d0108", "297238881fad52c1", "65fbd172223203f2", "d4d808cf8f4435f9", "0177345e9d4b2192", "861c844d812584c9",
            "ab9651c9b6a0107c", "924dcde02413ae58", "0c5226f3019e987d", "8ef62ce54088adbf", "40147c3719231f39", "f7162e56390b1d66",
            "e6aa5fb44ed343ac", "1de2c0ff9c0b4747", "e1c7321dbab7b597", "88016c1f6e430d79", "b08a9f0cb9c82305", "51f7f37e353360e6",
            "28a64fe00e00084f", "e0a53294fef78d05", "627d180167da3a50", "be877b74542e168b", "fc384c228fac4c85", "89838846aeb93ee1",
            "f461d53428812e16", "a21b2b76caa51af7", "9849662575fc1ba7", "bd7986f9bf14ec90", "f727a3fa5584cd0b", "5ce033bc5c165255",
            "d74af863983a0ee8", "763e7d0080912513", "33ddce754187bf65", "cfa2f7a5dc2a796e", "8b8417a7c7d77ca4", "d0e9cd9d1692d123",
            "3fb43605ea5111df", "ad58228beb36b451", "6ae52974a3d911ff", "0ed9f178405a5aa3", "85f9f2f6133ca37c", "7ddb4230ccbe8a7f",
            "8212e49d95a64c27", "44873b35f8946df6", "3811e1a23bfab41c", "f392c7b456c2779c", "d473e6d531bbd067", "2246ec3e066ce6f2",
            "ed6680e93e3321c2", "210512b797fb1a73", "dfbdd187522a2485", "44b3a432c93b0324", "0f930aae0b443214", "e434d1c4186f517c",
            "f7f78ec0b0385d0e", "80b20c3fe34454d7", "376da3c6a2a9f43a", "b964de9d12cfcfea", "4f956f1b5938059e", "867cd6de15fa13c8",
            "7aa1d69f030bc01c", "680dd006976a8be0", "24692f48a8e3beab", "f8c0232a76f57ffa", "368275774ded9f7d", "e585705f48852c84",
            "d3d2c359c662a5c1", "959ebca1b09d4c9f", "ffc6d4daac7f6da8", "8c76971e4de8e5c0", "08e3dadb4bb71fd8", "cc3ef783f5f65fb2",
            "0fb30039c780fa5a", "1e240a2c2536e149", "38990782e50fb733", "e643235072cde752", "05cac1bffd088776", "f5fdaf2d2efc70a7",
            "a3b2b80a1b741ed4", "0467bb2094ebc838", "b02a637141bca91c", "4b3d3f702510a6ad", "6c892059db3d1374", "f7b01dfb98ca4f98",
            "3661c7761ef0e378", "9f49789cc9aa5b89", "148ad46632f8209e", "78a962af3b58f513", "190ceb548decd2eb", "73c0446b741926e1",
            "45c0cf6957cc6240", "048008648612fb83", "0e5ceffd96915668", "ecaccb56632ddc1f", "a297120b06515963", "69d21a2d743f810c",
            "d85f53e031a51c2f", "dcbe2e639dee1656", "50d72f767af46038", "78e6ddcfaa20ba81", "ab8386ea7387bbfb", "0e075807f5862bda",
            "9a01f793172b5ddd", "87eb46e5b20f9c6a", "b9fcd5cd65e18dc9", "5b6abc69e65366b6", "7f998888ef5ba95e", "36176109270dff26",
            "1ebffb8472ec3dcb", "c94f4d02ac10d792", "31ad648adc10f24c", "5282f8fcee539ab7", "89fb5776d50cb325", "0bf5735b2454713d",
            "e18bea0de8a32f6c", "c35031e44d78e598", "1077bd8adbde0a6c", "35b9275da5a83ad0", "3d50e94630772dc2", "5860ddf0f8b13866",
            "cfff2087881bfbd1", "ae0b3bb6a851ee1c", "13a4c27368b3b35e", "ba412abdc7cf6400", "997343843689aa4b", "12b1ce32c807ef3a",
            "37b59de4b0a7f087", "60d12ef12510dfec", "58ccfc8903341e3c", "db51ad1faacec582", "3c40d1407f1a0208", "4735a5877931aa81",
            "4b0322dcacddefb8", "22b36726a294233b", "a51e83e7ae27921d", "6d7358dcc4a5f788", "b0733a605f57b424", "0af9797c5aa4a5a2",
            "b5d3d8e25f219e2e", "3e172ec9be9e0f57", "b62fa7121ecbd938", "f06139e2237b2839", "05f6882a82ab73ef", "78e5833e929520a1",
            "5ad3c15d708e5827", "5f0cc329a10ea281", "68b33ce158b2d813", "bc953db24fba44e8", "26e79d730d2d41e0", "6384d78d7ad34922",
            "7dc59c5d36279bac", "3c17929648fbf114", "a0fd6fd40df846d6", "dc621daa28b1ab11", "15acd8235b073763", "801b56710533fa2f",
            "2186544e53a9068b", "936e73229d36356b", "4d8f7ef7dff3be82", "5ebd510049e91154", "eb4373f3e216cd9f", "15d917069ccbe9ba",
            "0094dee32a4d55b1", "daa681c035a22561", "1b8d6a8089b09e6d", "55514d1e95bf0fdf", "ff892ec4b265eb99", "5e9bfa28e50e4738",
            "e5e1a70d5b07df33", "4b649043484e0efc", "f11caff906b4c9b6", "9f57be25d8bed8e3", "cafa3dfbfca4d326", "8a60b9ecc95bba40",
            "462d3af6d9f3275a", "abbbad528c49b7bf", "21734ae04a4cafd0", "e2ea0d4fadba78fb", "a95e3c2e0b70933f", "fbdd9aa5a6de617f",
            "9d226644cddf3696", "1cc2447118471f81", "e911b3b7a758da9c", "46f5641b077ecac3", "d833f96056b916d3", "ddb2d817dca39aa1",
            "583e3c4afb83d3bb", "6186c67432f864a1", "67276f759e087075", "5c7ed462e826dfa0", "253b0ee3085b30a0", "c7bd1169d8b00ece",
            "15f9d10692dd4fb2", "079d7105ed38fcc3", "eec756bfbbf087ba", "57c0cafc56ce4caf", "4207ab46a39282df", "d6c0cc9f6d946538",
            "02ddd64a4e747b8c", "7b1e20370ef36995", "eeea0a3137b8a315", "abfa375ac66e0640", "c5ab4cc40de1d10d", "b8ba722648b6772b",
            "612da217091ea27f", "11e723e94af641c0", "efb8722503402f6c", "036fe9315abc0458", "9b59deabe4bcbd73", "e4f2d9d62dc7d71e",
            "b0cc5e7028d7b56a", "2a048e0950ae2ae8", "36ec60084c0ebb3f", "3b559c21667f4e7f", "98dcb673db8c8783", "fefb175732e39132",
            "a5154079fcd50662", "1f9af274b5b80661", "981dc9b9f4bd3123", "a4c4c4fff0c77578", "6085a57b644340d4", "6a574002a518cb3e",
            "a98b7523f111b5a5", "bda890951c113752", "06f1e3960a939a77", "ea5be707e23b21b3", "860b1c240dcf8945", "5286355bb7fcba02",
            "1d5f2e5dc4bf4c4c", "f6c416a2ecc10b1a", "7b9271e509d02950", "c8d4561317dcdd9f", "842c5ed719fcdc1d", "375e56cdfbbc5b97",
            "4c7fbe6049e97978", "2e111db9bea8c083", "9fbcb0b109ad87df", "f8f31ca7bf97a8a6", "356eea895670d08c", "2c3577378d5b431b",
            "ad556122eda2f676", "b292d121debfcd00", "712a5f76b3fb26ba", "f214ac80cf4d4f49", "8f298189b0d092b2", "8041b1023978fc28",
            "e23d34c1ccd7d99b", "b33f6b4728a4e352", "ab8d88b9ec176410", "fd35a9a684bbc35b", "ca69c9f115b47d71", "4b779e8726cfecc0",
            "c0c08bece6def165", "ef9eb95fd8554ef3", "7ab47e579ec1c669", "970d339f468da0fc", "70a8bb02f04ad379", "4c3e205c4e94ce88",
            "705a17fcfb17e076", "c30b44328b756d9d", "a6926768c51d35d2", "8ff145cdc95b83b9", "c2e50d8eba135971", "d345a09390695d35",
            "73af6e74568f538d", "ef7948c294114192", "e373fff12094223c", "78697de66777cb50", "2f343527450e59e0", "07bdf188546530e2",
            "6dc3e06bf7ab7f74", "5902f6283cf32907", "f4101c46217b0c9d", "1bddbbdb011bde32", "8fc9f0d16c315742", "736919a58647d6ad",
            "b01f2fa0e82385f0", "0adab080a9453e86", "103732db7572681d", "866bb56fb4bb450a", "cd752c57b2416506", "029c00255a08fa6a",
            "405b1f9d484c6a49", "f3a489679c8c6a24", "67fae7627ecd39e1", "d485c90fbf2c036b", "479f5022ae6bdd3a", "2a65a81fc6df1674",
            "fed9690e3e18590e", "02c82fba1235c580", "6930f4b72f8dc4cd", "9c4cf7308ab6885d", "f7a79d112d607882", "6ea6ce89ada6d59a",
            "5d4678ddc518c694", "70ce0db143c77610", "9d0fece7e044e295", "23c0153949765ed5", "bbaffc1c47138942", "b7982068e3a27e8f",
            "9ee763adc2a711b0", "45ed39b55cefaf21", "c664795aad804714", "fcfca921983e0107", "1c8c49441b80de53", "4e1d763b8ef9a0a3",
            "7c49b3402dba3c6c", "6859b51be550a56c", "53868851da31a6ae", "1f393c4a573f6f11", "50db6829526a0efb", "60a8e9a38cb782f2",
            "19d49e661786a954", "02fa12006ffb4ddb", "0a6277ae97d40cb7", "b084e1a9405f5fd4", "9fcf2e9f3ef132bd", "e67facbbc1fd60af",
            "8800dcec26e3d84f", "8d583ff88283e566", "475ba1027ef4a5d1", "498fa89681a9300f", "3844a0117411bf85", "da0c71adadd4d923",
            "53aeb28162eb694f", "ce79a4c3c0bc5709", "858e42063c9f0638", "42ead4b97c529755", "3fd5ac0b705f948e", "1ddd219bc28607ce",
            "5d90b415ff44bff6", "e447a3861d5a21f5", "c804de1c3de90d67", "ab3513a2e68db8c7", "af1e849e2e0c7123", "19eb811c452d1629",
            "de80fd33bf8066d7", "173a47ed2effe1ae", "9f31829d2bd15d4d", "e3d93cafa7f8efd2", "540a8ea4e6122bd4", "b3e82ec2463497b2",
            "6e853e261a066092", "d3c9fc214fe42235", "f7a9a834d9169afc", "2eac0d67bbb42f61", "2522365780671831", "744e9a8305307384",
            "b616de6890b6fe1f", "23849b3529448c48", "2aa6bf35bb76397c", "7dbaf50a34a21fd8", "d4386b341b749192", "dd1db2be3af496a8",
            "fe880ab7cc1c9f6c", "c025c7aef2d28c14", "c1986ef04e9014f1", "0969706d8f32a5fc", "3687a6364be12e4b", "e835af7638307a9b",
            "8d9aeb0d7bb46f24", "eaf9116f314f1847", "99b44bbb833206bd", "f33f570448f2e2ce", "dd0d59611ade654d", "cb560087263ddbed",
            "d0cdff86981ec27b", "7179712160a3d0a6", "f957a2776bcf4395", "26755d0908e69e93", "d4d0742662a10c5c", "7fec52c413ed6f41",
            "606a532593db2418", "ee754fcd7601aa66", "01216e6e6bb39157", "8d133a72229417df", "acfc4737e52f2c80", "f89c9ed0a348cabe",
            "eeaf654c59c3ba03", "05d1366eac971f3d", "860c0199b16c592a", "e3f7d575a83b0405", "f564616695b2c1a3", "6f28ee5cd65820d8",
            "ce61d7985183c249", "b37cededd66db3e2", "3138c413c4299126", "3bc7efd17296c989", "875d5fcf1aca3fbd", "4c2818896af56cb3",
            "741fb6310899aa2e", "ff7a0228579cfb80", "20091fbf1a2e4db8", "2fcd74a74feaf61a", "c38842ddd53236b0", "1dadd924c6007810",
            "f1dae9762422f1f3", "b8249f875e4dd19d", "bb90fb0707174626", "ebc5026e5fae6cb4", "87546edb6c8410ee", "79b165966158ecde",
            "9ff82380e6d89f9e", "76bc56d2726312bc", "88339a0f7cbc16c5", "8c47642eb73d23b1", "50159cf1863c02d8", "dbdc854c9fd2e91d",
            "8a0bb014c80eff33", "50bee79c108cb3c3", "0c65efdffea8c59d", "38a3242918b94045", "cfb4272db6b8a6ba", "367466f18e1b99f4",
            "2b4257776f00f925", "802328e513eb334a", "845a26d60712380c", "080ba23643360351", "4833e2def220d0e4", "9e793d9d51817b11",
            "60a7f1cb8ac764e4", "5899b7cb66e545df", "c95480b4634b630a", "e7db80f539489bdf", "ac2ca31df684c3f6", "30efe9fa59421372",
            "3fbba51af36badeb", "c44cffb5421f3f7d", "cd06b2b245120ce9", "bd5843e53fe29fb9", "7f50d26d57855b9d", "e4b6ba08941cfed5",
            "d118c9c3ad2a674b", "660befc8aa4fe85a", "afe5ef8d65a1a0eb", "6fdb245c69ca9838", "0c57969893e85c42", "d3500f1db8c07633",
            "0c4067d1659de94e", "df6e44784031102c", "770967f0631739ae", "8e7865ec2a603a6c", "b7b6e1cf59e98e82", "7d267e6388e0062a",
            "5127e47a73f91c47", "74f3bbecf630d699", "7b82cf0f160d77e5", "fc8644a397583143", "0eb9928a17a55511", "69775f27fd0cf86d",
            "2350ed7e6d198863", "20823308cfa0d963", "2018c0ac08d5cae4", "60954c6923dfc991", "e9a68df4b6154c73", "69296213967eb7c8",
            "ef1a12180b5942ce", "fa18c47c11069f3a", "318496dd6f364a97", "2260f52283b6307d", "ae9af989999c35ad", "9ecabd921bf2daf9",
            "f5fcb5edaa7ece1e", "0771a11f749a209e", "ed05fbdd0e264151", "6860b1ebc3c0e357", "857dbd5d38703934", "21bcf78ea6c10d75",
            "f6f83ae2daa76fc1", "f5e010a3b6cdd82d", "c9aa6f226d67e99e", "2c0a0381ff98b102", "dd0033ab383f6bb1", "81ba8a581941adfe",
            "8e5d3202c3d110ff", "872c1dbcd36a670f", "815121eeb282e354", "e1c59749c3195e1d", "c98d8b38d7362013", "714a641b8e22c65c",
            "030751fec62f8ddb", "99bbe651fe8aecd5", "c184fe080d5547b5", "ba4fe29fe7284694", "af6fff52223cac04", "623a8761d8036e95",
            "1e89fdc32f71e044", "443cf2525df1ef58", "9ee601a6d9b484de", "8de3a48a0ab2d700", "1123f9bc2c24371b", "57a5f92195343e41",
            "c8c2d1c2e7eef80f", "2733ee0493d2a23c", "06837b4388a10baf", "995c9a785265d5d4", "57bc92943768feef", "9154d8e3c6f3c91d",
            "05419b3238047d73", "022da720f5a04a35", "05d728df94ae3c42", "4422bda578fc080f", "792cacb545fd7bca", "203b3def112ca1a3",
            "9683b89e53b3d47c", "7dd88239f18dfd8e", "c02c95aab5b73804", "5f3b3a0f8d6fc09a", "cbad387081c10ee3", "601a9c80c47e976c",
            "869fe0ce411e0a4f", "ac4644fd5e009be2", "377645f7a3664256", "83001f141e8dd1bb", "9ab1c68be3b69273", "e4b9019acdd70434",
            "d46ba72d8ed95bc1", "5bb6f9ee7c17f174", "b33d9fa7a778e481", "c65c08eb44f875ee", "447023c4c8c41d74", "1093f97849e6e2b7",
            "f85048f408ff9004", "a2dc59f458060889", "15d9c674f5dc20bc", "80cf1d922988547d", "776f0e242b39d39a", "2a22c44c279aecc4",
            "a4f50c10307c0453", "e5d29d997773bdf0", "6d9680602b108861", "6181054792225985", "f2b17fe8454ef9a9", "66e7339428ef0d6a",
            "93c92b02923c1029", "c7c8d8147e2d49cd", "407464f102d352dc", "3c5ac1f1016f7d85", "13f166174fdca807", "a8549c061dbf8bc5",
            "6ae940c16092292a", "64f660f552d53333", "1bc535226ae2c8a4", "c4495ff2bb1490c5", "521cfe62bb1cc643", "0a4c0d9e0a6c275a",
            "a8fdeda7861845e3", "f823e8868282596f", "34090e933479b8ce", "678019ac199919ee", "50a9a56b3ebaf0fd", "7de867666462d8f5",
            "3a982b5b32d49d74", "35660969f9e32597", "723992dbfad5c559", "df3ab31ff2008c1e", "74e6da412a79639b", "ebfdc395110c4fc4",
            "08e0957719b35aa6", "828d32c66e1fda85", "4c50be64ec31471c", "73172a509c8f6c4f", "de90e1ffaf83ea83", "f1bbfd63ec437856",
            "367d4eb34edf7548", "7f7f11365e8d6486", "793e8f0f5b6853cf", "8618bcc6efab1331", "afced31554c1c4b4", "339f19a948049f2c",
            "40243a8ea7e1d252", "6fc2cda87795b63b", "2b183186b0db8e92", "2f51b2bca1cc8429", "8195fbc6b9df5816", "0815caee3ee1099e",
            "7d51201c09328174", "4be3f5ae0bbd9a9e", "836e8620df32171b", "0ba530706e3d229b", "41f7e4b99574a1d5", "f5b44738d6b17d59",
            "61e20c73b57aae65", "d92a17bdd49c9e9f", "a979a443709c1779", "5e398333e238a512", "3098d85c7c0a5cd5", "ae42062809ec097f",
            "891ddc9cf1c32b52", "7a58a5dd71d04fb9", "dabb5489b1b7a73c", "2464dc7f8a34fb7b", "ef5b1594e08798e3", "08f5eefe73e7ce8a",
            "003588d138d5af13", "48fd3b57725a2b88", "b0dbd8e125a5906e", "8837a7abc663f977", "7116278286795368", "6735cc4540576a85",
            "7b2d1e3a7302a2af", "246b6855002955d0", "9936d3bc159dcb3f", "58419e4609773584", "d2eb7ab351100ea4", "90fbda0fa95d83d5",
            "df2475659d0836bb", "ce5f8c1c88ff2e18", "73eabcb40085f975", "cd3cd30bdcc04591", "ae8d7180526f5591", "9f10aaa76b8b01c2",
            "f03dba2f630e0975", "d3085716f509b93e", "4f6e4e533ebb0b3e", "d657cc680c86609c", "0432b633ed369f97", "38e2c2e8a6068372",
            "647245b088995f81", "2dfcd3ed70a87cd2", "ae2168e7c54608fd", "0ca2c70407e203bd", "2d2247072f600827", "99337e9333f04fef",
            "2b52c375f06b10da", "bbcd620a6bd04246", "31e21d4f4a77f29a", "fd4873b1e4c6f1c6", "e7ace237f254252a", "836f1677b56f81a0",
            "f05710f411ef0eb6", "133ff1f6fc9b071f", "ce625d32ea732290", "77eabf07d3fa781e", "3faf8b27145aefda", "b2ce3e0c048878f6",
            "0f9ab722d847743b", "24053ed104d910f5", "f3cbc1029e037851", "85784490a26218da", "ffdc6c6f06af35fb", "84887d7102945376",
            "3f2a1cfe13cb14d9", "38a48859de86e482", "8c59fc87d648c54d", "7c1b27556a2d87c9", "838a7d821f5ebe89", "ebd08b24929d23ba",
            "f0fd75acfaf18e66", "6b7a7f6b20add606", "2dd4037b40484267", "ceab55f1b54c5401", "7f94ca010edb1fcb", "788cfb047f5fc69c",
            "94793037d67b5a33", "871b68b4141b10b3", "b5f53737575bc772", "c0313abddea3f4a0", "db105e16008f49be", "aa11059b0d7b811d",
            "7f6b0f91d688a0a8", "f33995e5fd37a290", "3718fb1c65098d02", "ed2a74b0c88af714", "d3c148f65fb6a058", "a0452cfe8572ce38",
            "1f9e5e487f9969a0", "b38e216fcfc5ef3e", "8e2d5c907e92b117", "4f894e0a59b0b158", "61acd638a9007223", "d643a50eaf53c106",
            "bbd35245da0d2861", "311147cc38556b96", "aa26eba7da46dcb9", "cfbf5a934af7f87a", "e54064a0b2b95b18", "d9a7e1c82ae95530",
            "afd239a549cae8d8", "503f2c22de9873e1", "9044deda97976cb4", "aa8d6ad629f834ed", "b24d4a00ea62937e", "2a57bcc1e598738e",
            "89cdbb1535ac2ac2", "1856bb2a532ef1c1", "7351fe03917c7248", "58016be77cc84dcd", "292e72486c6cc40e", "92983cd5effbe8cf",
            "c4be400aa227e2db", "6ff45133ccf172ca", "1eaa6a42f98007e4", "f054a188a29b90d0", "cb499883c5a972a6", "6cf00330b38eacc9",
            "61bd6714491dc7f4", "51af59470e98c626", "023f151f1074b0a5", "f77352b4e526a78c", "5e23c3f93a68c680", "4a5fc4a9f51d3ef9",
            "67e9093ceb65c8bb", "8c8462992f0494f8", "a8b0f1c23c1916d8", "983f2b8203ed4339", "7e2479a17c61b1c7", "c3ca3fd79368ff9d",
            "dd71783b1622154b", "352b9be601968e27", "84650b3687532207", "48788526e093460a", "538c93c13ea8fb4b", "b2a3a032f424c280",
            "d735197c329e93b1", "abf8a55558b188ca", "18b597da46123749", "270edeec1af12753", "8eba66817de9b718", "d83f1dcd9ac34c1c",
            "ab2f0053dceb30f1", "81d061b25a6e05e3", "50c100ad3af1c0c2", "000740357686926f",
        ],
        ["szenarien_ap2"] =
        [
            "9e34c0423e1a94f5", "6c84fc0caf69ce0a", "d6c5e174663ff985", "be7bf0f5a19199ef", "e16a0064a2dc6316", "d8ae6a65a77fc0ec",
            "287217e141580bc8", "8f34850452e13d21", "dce8f3d2fef7bdf0", "34f3282eabcc0c04", "f5155286d0184abb", "0f8f14ce0d880704",
            "065877dd1bd40d98", "a9a934bc580b3542", "45303ec33886bac0", "939dc72746783cb7", "30c58b277ed1e937", "d4ecdc159fad90e9",
            "aa3298480931db3d", "e7fdc2cb1e18404e", "d8fbcd1c7e969a6a", "0f870b1a263fa36b", "0f8cfa7b07d14b68", "3a181be57f117180",
            "84a149b0574e57c1", "440798f49fb3d48a", "6f9b4a9e10db8949", "e5b55c45acc90f23", "3732e3d9019b0fbd", "6558009ca21fe1fa",
            "614614709c90d3e4", "ab82ddf1800c848e", "e6a690564cfab955", "8a630594801d53f1", "4146702d190e528a", "3b2ef2c6faad5c30",
            "313735a862aa9c90", "14631e0b843177b8", "661155609cfa4e58", "67a025a9bdd10498", "dc5cd732db455bf9", "cc15440cb417064a",
            "fdcca9d054e9035c", "d87bf240ef10c284", "daaf0aace5e5bac9", "9c394803e48027a6", "ffeec0d78667383b", "5e40f325684b340a",
            "a111cdc10e076ca9", "55d100c04dc3bada", "05545da9f044e1f8", "093320b38698a94f", "1238384d79f1fabb", "08c405ea89d6683d",
            "548e908887066663", "72f6c2ecb4026ab9", "d6cc8632cd5d4a62", "7a46e02cdeb9b999", "b3f326be9063d9a8", "ebc037fd71da27f9",
            "3c3bd597a10d1953", "bc65953dcfc6fe8a", "83c980e88cdd26eb", "85e00482d4ca1b5f", "2c29c916703827a7", "37101cbb18b9200c",
            "92539474921169d1", "540b8414f542dbea", "8e6d7982c28d06c6", "24b86d1e31518150", "68a8eaf805824969", "443005e05fb839d6",
            "2e3737dfa2336ccb", "e9a577f9bb551554", "69e4cc6b33c6087a", "31bcb423186ffcbe", "d150d3b29ec5c294", "e7491d4d55d7035c",
            "b95496fffa8fb3a7", "141eb62327d9d4e8", "7dea8cfc45eab474", "9a5a290815754e89", "d034760de2693c71", "61cd20552b4cd5bb",
            "3151af239408ae4a", "7175e960584c8ad1", "086c7d5957b3c459", "49a20068fe0a1441", "2d9f8bc22014ae7f", "da8fc1dbf18a8a8e",
            "b2735d22b41fd8f2", "101f82ec7fec298d", "6a1c9aa91415669d", "6b15b700c178a8e7", "67abd51b56aefb4d", "0ce7283c0b359ed2",
            "d1e9101f038cd9e4", "b354a5c9307edfa3", "54919d0c3e948d5b", "e2f6b799067dff96", "d6d5ef1fef90ec3c", "2207fa435a2faa7e",
            "7ba848a3d3790d93", "66540e8f3ca11f7b", "794c501d15e0a96c", "2929cac5fa5a1403", "c370c643e651dca9", "58fdd206f870a627",
            "dec923a0650c7679", "678377b4f02056f1", "83b9a4fa46de3873", "9f809f25e0d1ce41", "c38036d87859b53c", "3d64e1cf110975a3",
            "f9bb8103af017b0c", "29ed176a8de40d25", "7a569ae959426d4c", "1dbaa7d05ee60b5c", "5c1f1fa48c582e90", "03f7317ca850f5f3",
            "22e6b7236ea867d4", "7bb74b91d0916924", "92d2054f6546a3a3", "3c7b09905f91b4d9", "ebe42f35e9586d18", "fbb6df2bcacd158f",
            "4d8862d71930a03c", "03dcff03e22e0c9d", "e70511005f8889c2", "f52c0b4bb0d7c3a6", "480f435ac3a503d1", "11f0d482fbb26059",
            "b7843173fa524074", "7bd1f624224dbfd9", "d4392be3f4cbbdc0", "ffd4dac65b30908d", "04a8956ca2932932", "e979d84d89559c91",
            "29b9842448830b9e", "50de3841034715cf", "2ebd54343addaa18", "8c5e81cb87325f58", "936053e208bf0eaf", "45213764f66f1a74",
            "a8fadc2fbbe0c8c5", "84315e6cb89fcafc", "b751b3a577169a8b", "3422a3c85bcef3f3", "c97a2fa41d70bac6", "d1bb188c7bcb51f1",
            "c6ed8e1fcbe68383", "4f26be982d4fcaba", "21de45447ccf6a78", "5ad70d835dee26b9", "95e7c1f5c06acbd0", "6461ffc2eabbe02c",
            "62d2a7e7080c5195", "9573ad08a89b8dfa", "a974a512a5ca69b4", "ee1437f907e2d358", "b8cdc97b9ffc5f1e", "62765766f74868cb",
            "44d9ffb0b5f7663d", "f93219ccc61da57c", "ceefded5e0cd1290", "d6967352972dde19", "dcd0e1a6fb395bcf", "ab8f571f4f22591c",
            "8211310d426ede37", "e24e771344fb431c", "f6a5da7a4e825a0b", "8bb162facf314cf3", "99cc5de72692eaae", "6cbbf9e508f2ef66",
            "a80191d3980eb816", "f5c211aa69df9da9", "839fc95085c7235d", "8067bde52ca6653b", "86c6ce3e3528e657", "6108fad16f6674ae",
            "d6e1ea2389e57bed", "f1ec1b5711a343e0", "9d819ba1fd5efe6b", "aef5503e8489a656", "bfd4604223ee6d58", "8553fba6bf75d246",
            "3498f8f19897bfab", "038fa97899b6956d", "bbeb8e3553049f48", "8b2cf67dd945e5b4", "295e699aabd20cee", "5f4a179b9085a341",
            "b5d46e1f0cf7893a", "cd693245f270973a", "a207c0e5041dbc21", "a77396c476f13121", "8e7f814019aca073", "ec056f0662be97b4",
            "46a4fed5d8a2a877", "b695d6747bb94672", "085cddab255923a3", "fe1511f65fa9b016", "04c820a083f53ec2", "28f9cb9359419702",
            "7fb1bf60d727150d", "a9b880a7bb626773", "147b21c644b2e208", "de486c4d955724cc", "4a70d1fdb6bad3cd", "0e4019dbe1b4f87c",
            "a736abd3ba4ead8c", "55ab8121743d97ee", "73ed732ec03b58e3", "598b12b0c01b379a", "cd5fc4821afaea3c", "34a8d3ea691663ef",
            "f4960ded54dd10ae", "e9f9cb0b1df4c73c", "51027682a161e34a", "ef03ccd8971bee6c", "88aebc2206da3671", "057bd4d5a48e7f19",
            "e4ee768405c92db7", "879d4033a96aa61f", "8c2754c76709aba5", "78dc027283b433c8", "f2a0d77547122779", "0c31f0b47cf9cca5",
            "e0f8245b392899f2", "aa40e1930db1380d", "042a7851e00da2d9", "28fde5050e8142b7", "cd121da9eada5c62", "022aa14ca2b717ef",
            "05190ca0af03371a", "d65958e136db7d00", "a07c6f1a23d5a46b", "9cde37a41d22fb03", "5b51d1bc9e9dd492", "ac261ae466d4a96b",
            "e6c7565bcce84cf1", "316c4185afb13417", "805ef48346e9f420", "2ea1f14d7f8d7f58", "be91d1ec10290ab9", "a3b5cd4cdb999fdd",
            "9996a1538d7a878f", "8c72ff3264e98709", "e75f9fe38dd53c94", "4a085c2c807e01ec", "d79b1d7da93861a0", "58798ef10e88ab7b",
            "2ab630f1f2d10c67", "71b937802c042d7a", "7eb875775a519383", "dbe63dc6f5506e81", "76172a2e90537eff", "231af3c4aa9fc299",
            "715b9e0c0e5de1f3", "fad9e30a537c6d31", "f7f58f545b2fe488", "aa072188cf59228d", "69c85c740fd4a945", "f923a1242b8a7982",
            "6da2392e229d7cde", "2513fe86c4f44ade", "9bbd7d353917e03f", "a078eec28ff67ced", "a5d77d6766f52aa5", "bb5583b1dd1b2759",
            "57b5d1a031835e81", "f59f908754b60c3a", "dc5ecf6f7cbd2017", "0200e57fc5edf680", "7acbd53f752ce11f", "daaaac4a3bdf8bb9",
            "1a1083f2b294bfcb", "b48fd835431b79fa", "9a0bb4256aa5ace4", "a4856822099b468e", "876577530bf0457f", "fa45905825923e3f",
            "c1e0f7ee4bb396fa", "54b3df9d41d04ce7", "f386e09d19b2b3b7", "83b4c18930c3a88d", "b7a71b47e87314fa", "5a998de65e05d3fa",
            "6f9f3670186c1467", "8f8cc8a445ab8b31", "910381aad3b901b4", "037eec8cedd8ec90", "92cf6f36b4c4ffc6", "8617be1db336cbf0",
            "f9d062513f76dbcc", "a7c91adfd483b1de", "f496a0b0da613f58", "7a2753e11d265176", "a23c14e4015dfaf9", "2ae819647146f266",
            "d11631230a4e8fd6", "cb9ea96a029e802e", "23fadfeada1f678d", "e17ade5b40ba4e21", "a0bcb9aef3e703d8", "ba7a916fb8bc1208",
            "b55b2d63b2a4fcbd", "dd7beb2e5dfc540f", "1581f30734abc77b", "d3eaafdce59848da", "156bbd8fcf3b2f87", "d7a60a0add639a5e",
            "3f6e22067997339c", "a4515d4e6ff7edf2", "c3007672cca9524e", "868ce5b724844fa3", "01cd8b26b2b4c014", "f082be5e1c1b022b",
            "096f5d90a09072b9", "6fb446703c71c308", "da3c38eee348acbc", "9e5e48bb263f54a8", "dfdd09c7d7c4c7ce", "593dfd7a7fc3dd64",
            "998619643f1f3490", "c16d2aaf51deabf8", "41034b01e8683c20", "bc5c1b55895b3398", "9d62b23742259e46", "a67fb157bd46fa4f",
            "9e5edc2e25c8e445", "94e9cd1df650bca4", "38f29680732108e1", "fba40ea11ac01d6c", "229be78cace8d47a", "8b4118e261ab3a96",
            "507c55c0cf002be9", "53dc305212b25872", "5e4e36b37a346c97", "ee743fd0b381f0bb", "2815ee3cc15fe001", "5ce2ca77e0d0eb52",
            "e21c08a9bb883073", "9201f7e887d2e920", "8a2b6dbdf73dd932", "f9fd9a03d098f947", "599b4f78c28702ab", "267da775c7611f4d",
            "3bee47333c466484", "8dd66025b25082aa", "0470fdcceb25eb6d", "3eb6a1f1692010a3", "1b080fb989bf2032", "286efa56f66a0f10",
            "e8307e9ce39194dc", "00d14977b38a0279", "2c0f7c2f08256e5d", "8b84b5a4a103612c", "a65691cbabf54e59", "78bdb8a0d6d25913",
            "f360f2b83a2082aa", "d2aae05f671f6f79", "9d8beb78848de9c3", "2bb0ba5f00b17738", "472df5037e663965", "60d921e9101ace66",
            "9ae4c7402d347b24", "8d9c8f6948ea9d93", "e8c0a1bd863479c1", "1fe0314ba48fc338", "4a0dcb6baa44d101", "f2c6333c3c1dba3a",
            "00bcc84eb9e471dc", "edb82624ff5bfaa3", "bb7c9cf5312301d9", "c8d27aaa1ebe5be4", "4c98abe9ed4d6521", "b0afa2eceed23c26",
            "d524d98d68dba12a", "1b16e928ba599baf", "b07aff88af477cf6", "0de043c46048e34b", "6a90bf98b426cc1a", "a564212bdcced099",
            "5625a876a97ebef9", "c085fd3fcd70a220", "5e969ed73bd0ff29", "40c86800d715391c", "cd3263e64e21632c", "885e925028a01b10",
            "e4a208af3c8064e7", "ec3dd9048d04885f", "3a590a96db8c4436", "78d2c76e9a247515", "deb2604ea9365ea6", "565bd9e1ac7585ce",
            "a2b2b92e40e45aa2", "87c3b6f48f0ba6ea", "5f475106ca981888", "335ed5fa0907a8b5", "4b8bad1e0f0c3861", "f9e662c9c7f87736",
            "52035decabcdee36", "763502addad25f3a", "a09630780ec51dfb", "e9fd4f4724da2ef6", "8a8fbaf90eb40e56", "0b307940a47c96ed",
            "8cdce2fd8663e3cb", "fa4daca4033a2c7c", "b4bd12e976deb190", "48ecd6b0e40f73ba", "281aec5468a94af2", "108e41f079e6734b",
            "e95630b147f3cd7d", "42eb515c9c8879b5", "faf0b81081380788", "f683acad962fe1bf", "6932243ba7626c6e", "d7cdebec87e7bca9",
            "d7011e686bf33357", "8a6d4b7fa933b881", "b4349281a254ebd2", "c26a37bad65a1705", "305ceb2172de7e11", "efad5bb1e6c7f536",
            "2c66fa1e07d1a70a", "e7983b804200f14f", "b4927898fb7b1764", "aca945df7b105709", "3b7c3b6a74e2eaf9", "f59d5d8e28260bc0",
            "68564380b596a1f5", "23593ce88764ba00", "cb7cbc374a615a50", "63a9e65fdab470a4", "b48987758e3a3266", "0da5ae158e07e241",
            "c045c059b94ce286", "bc4834b5455bb190", "eb051a4a2a19a7f7", "ad91aeba5f1b0e04", "d3d8be84e3ef86c2", "254ebcf50b2af135",
            "6e5cd277daf3aa72", "11d711a278f8dc83", "b45990002f0b416e", "5263f892b244732b", "7f1b7b99595b0a52", "6ee72859ae7f3f97",
            "3fc8d2d020727ad0", "3e89f58f358c049a", "c1b665f2b2325512", "6554a90026139900", "46bd43ebe3617db3", "5a7bf8f4772d24ff",
            "43193c8bd6c968b4", "4defcbe8d03722e5", "8497099587022643", "527b381ca2f88ab9", "502057735b18b099", "520c48cf949dc989",
            "92b3bbc10083e105", "f07dccc2dde8e8a0", "189f7c8aa1bd3af7", "3c9772e346df5bc9", "f2e67c22f3b70fa8", "c3fa59ac0218031e",
            "b8ecfaf16e306195", "f2806555780d5b95", "14d606aaef2a23f3", "df5c5120c3ed9f29", "6057ca3a3e4b2370", "16bf124834699aea",
            "3b79a28258cde3d5", "0521f985f2991520", "166034150733c53b", "6d5d71564a258e38", "7626dba3314b5b51", "d8b3a695b157e467",
            "674c005a9f9f29d4", "4069de48062d0fac", "774208d5635385d9", "f2141df6964431c3", "a52e5bcffc345363", "cead1acf437fa063",
            "579a6149bbf361a5", "320d900c70312be6", "9af85f3269f2a185", "2fd95315374d837b", "ea554a6db8868ae9", "b6a298a2bf0ca921",
            "a1aa69f197fcda84", "2916139dfb204502", "159c29d3630e2174", "9720294295f2dad5", "45b4c9d2e30cb9e7", "1a7be65cab95fb5d",
            "100d2590332d5651", "c50da9e1db712479", "48769424837c5aa6", "405f759bf3c2d4b0", "9e0479e6f4a8d5d3", "233541c388d5a204",
            "723599299bbbdfb5", "04448e63e29203ca", "5fdf4db145e767b6", "c8ed7e86007dcee2", "ab1aca248dafcc7f", "6e53b769e49a0e84",
            "889e9d59332c365d", "73801ff5ad807a69", "46530f12656494f6", "210883fad16a5d0f", "d3497aa635bb16aa", "440fdf35eaa9500d",
            "128f69ce178c4a52", "79a32d1936d900fe", "e5f4420b426d5c63", "cbec8bf17b03791f", "98700319be58417c", "2d465415f72fade4",
            "30a379367c2b9af3", "fd49b4437f75538c", "69a50dfc1a7d12c5", "812c577bbb388eb3", "3c622ca1171cd2e2", "a260b58e5f380a5e",
            "cb83b8d516b4dc60", "3fb462bbcb14607c", "5e4ecf96e843fabd", "2b7500494306ac6c", "8b65aa16ad1c740e", "8e499626e8284085",
            "7afb6a1a17914e87", "8c0a48e5d1caa2f5", "7b83ac4267df6577", "26e8e17e57187f36", "7416207599b059ad", "f398aa85bc4598f7",
            "7efac61cc9523bca", "91f50e3737dc1fc8", "cf03ae52f28e1f5f", "4c8fa3960d2342e9", "c8f8f7b49916ca85", "96b627ff6d937525",
            "66551586b83d275a", "241f17d72a58062e", "2c85a97af601cf09", "ce339b267b33002b", "eb96efbf797d88b7", "da1ad28aad3f1fb4",
            "a2aaca29bad41dfe", "b7257d5a0268e800", "34f2926932418b79", "2efd46af3bd9d4bd", "83a2584e68badcf5", "147e27866bf81998",
            "a5dfa8fed00075c0", "eb3f4c8749448ead", "d891bd973e623f2d", "f142d59da62d59f6", "867fe8bb9573c811", "0bc4a82a45de8dab",
            "6f34d9258763bb4c", "a2a747310e54e0d7", "273bc453d7d91c76", "438be2ef153cf60c", "3a066998d248775b", "53c6250f7102e6c3",
            "3edffc25b1d79b1b", "400a969c59db620d", "83dedae20e4ec2f5", "d0312cfcf44bee8b", "77bfcc4212031769", "5c02b084b60fd1a5",
            "df7f4a80caefc776", "11fd3547082d494f", "3bbc8ca2f6921cb6", "ef5b3b99f0e172af", "2a6f3e1b6dd36ffe", "1f614841ee7d75ad",
            "2200d8b1bfb3b00c", "c005b6c5cda349d1", "07538acbe35eb7cc", "bbc0a9fec03e47cb", "9acabb87bec5f3bd", "e6323f8a4f5e67b3",
            "f4833408009daf93", "fc6e6ea0c74102b5", "ecec101338f91e9f", "390f6831aecd163f", "35cf60319b390321", "711eda4b53877817",
            "fd0aba1661a2125f", "c26deb6588ba19bf", "3a15e3eef62312f7", "2afc1f79aab74fbf", "73b65ba475c15c97", "a6ba991c0e20daf8",
            "2cad484d42098072", "f4a70adcbd545c56", "c9bdafea66747563", "629b1b3d2bac1ca0", "6c9e4ae8e342054a", "77a1312273fb0d62",
            "82bcfeb3adca1c72", "744f1ebedec000ed", "39516267f3e9ee2f", "6b94b6bf32da13c8", "9c8128c956229068", "8ee1f71dc8d30f16",
            "bc8ab607c04dd651", "a61a8190a3cdc0c8", "f8d70448d5fbff4a", "c450a04a88e6f57c", "11577d53357176bb", "864960b79d580621",
            "d41cbd5c135b7570", "89443737081a0913", "64298c98e87a48e1", "f0280d2639ecfbfc", "8523914641951f02", "a95539a521a14dad",
            "509c3e85bcace4a2", "78810faeb0da36d5", "c8d1b1c9a0581d4b", "d7e9be5e69944a07", "44526ae1dda11559", "eed257ae17fe4806",
            "86ca49cd6c910e19", "7878059415a2b72a", "ed7e4f572fdf42af", "c9154c45848e4da5", "c7c57b8583ebadf9", "c1791769636a5aef",
            "d991aad947f08328", "8d0d186c38413349", "5b32d5093b710b40", "58fa9f6bd6330ec7", "dc7c2df019fe1f31", "e9a2a6853efcd6c9",
            "77cf18bf5c19df13", "8c4db985ad2d6e53", "d2421be9db0e3fe4", "11e45a14eb283d66", "8e77fddb4f419354", "7820d1c48e47370f",
            "62e6fabeb05fbc46", "9c884d9c5c431c17", "b56080120800fda5", "f649acefb9121900", "a5d5c06149541bf3", "91349dfeada15702",
            "6f67f1e5fed61185", "a45d0b9492825529", "616ca096e16afd6c", "042506a3fa5b0eff", "7402848d201c8c5b", "7f01da77a1c3a867",
            "407b1d8df727cd4b", "c2d32fc406e1479c", "e58af411336f4090", "ff385da7c1452806", "3517e571b560e8df", "930941419d3c64f8",
            "f649bb75b69b73cc", "0076b80a59292a4c", "7bf9859d40fe82bb", "2ea1b1653ea2959a", "9df7a8ff7a3a9eb9", "25c296fa2818329f",
            "5e3b7fc6a1e6efda", "2869fd138c651957", "c37cfc5badf65f56", "a723f0d2c390367d", "e238d0f5aef77d14", "8992b3de07d1ec2e",
            "5f8d9f50206d1509", "20e3f31c44dc6603", "7d606f5ce1544c55", "d2d6fe0173ae64be", "6861bb346ae6acea", "ba52d3e60eb38f23",
            "f38005b0d8396c02", "0a305ad63ecf5872", "0840b8301dcc5a05", "cad20087c4ec77d9", "2cc0d7a6c770efaf", "fb57187b0122cd16",
            "a6570d400474463b", "949dd8da4d99c2e5", "b7b18a4ec0f362ae", "f5f290822429a720", "697c7dbd77d6f61d", "7641859f4364a745",
            "74f032bf990da699", "a4fd8d4b2753a450", "b0a12015d01001d3", "6981a9d59e9136a6", "f84cbeea61947f19", "ead542b02add845a",
            "cafb7f8b8783cc5c", "6102fe28906e548a", "12a3cb3a494b0374", "156e066dafd98cfe", "7dd0c11ca96c50a7", "8b99949998369c59",
            "63092f5ca0d78244", "890eb4c54b57ff93", "30b458dd724d5779", "fd1269537fc57d33", "6dc109c4fba17c32", "929b3100c8456378",
            "b1804abc25fd66da", "88f14ef8a2a1b5da", "0923d8036b97d733", "f826afac87aceb88", "4f82493a692eb053", "9d435bd73b27ea54",
            "0e6509073f662562", "29c4125031d53061", "268a4f8212ae2b15", "9556fc7856a4ab95", "c77c5f99dfb1049c", "1ffe2d01f0b0f4bb",
            "54c598d5acd3d260", "1bdf60916e5396ce", "919595e9b723a1d4", "72c6f74e852c519f", "d58f27da39a5eb92", "3b0d254199f403e9",
            "1e8d00112ba7bf91", "34a7dccfbd6b0413", "cb3f72858e7ca3b1", "6b4f04ec5966a017", "c003eb2971c7aaa7", "6f9aca892381d44b",
            "f4c5a44eefe6736a", "19f5ab5708b58140", "1b183b9e2a7b5833", "4989d04f8bd12676", "f2832e13dc094efe", "45f39d4ccf4f6799",
            "9018f2b36d1d38f3", "f0aa98de15c90ddb", "5ee516430bd59dbe", "0c140c6b0e8b18c1", "6f51920c90c9e0ca", "16a30517234d54a5",
            "8ea5cf3b77284c69", "8d93d26ffafdd7f5", "d279a24da6919685", "3a3e4c2a4676a98c", "753e3878a25d6965", "b24c82afd8a35141",
            "e04d8ff330029a64", "d6c6032f6b43642e", "49f8a45b6a61a1be", "ff9d2db284beeee3", "ac81cf20e18a98b2", "538009528f448c82",
            "4f4b24303b3f26b8", "b65a497bb660254f", "7bda2d39d8c9d696", "236a8991d75fa2df", "0e8118f3e0f15fdf", "03888793ec6f5326",
            "17dc05b778318667", "129dd5212019c123", "832bcea0b389162c", "ca27d0868f50d483", "2931810f1f7d8b1f", "41db38daac672cf3",
            "6d00010d073b6c45", "31a9543f727783b5", "e4d305335852b2f7", "f3c63b5b4da63383", "1c2ddb9c44e3feb7", "b34fc780cb4fee77",
            "78598d85f8984d1f", "65a3763e37178248", "6f40d81fc7b300d1", "1f1b9ae512a9f4f3", "1f8ea8d9e515491e", "2844503dc13b9240",
            "d22faa38afd8b8a0", "ee1689cb179352f9", "f5234ae506506451", "62af5ab1e14509b2", "a093741d04eb2c36", "00664efbc0a9daf6",
            "addb0ada0224c450", "e93274777cae2a30", "21057e341b186461", "fdca1ade13b101e2", "7ec3efeacf22f043", "7ee1621f114bc662",
            "8264482b7c24faaa", "6f2c2bd6c614dbff", "7568636dba2c672a", "7fb10e6e9a422e73", "10903747bc6857ef", "9b3508dc251319be",
            "c3a5a3197b83df48", "9d1008a158b8a8c8", "59ad753f16b6683d", "6ca0d82bae1cc762", "ca65d0259ed1dbc3", "3e84828213f67503",
            "7eb47723692fe06c", "72237baa32d09f3c", "708f9d3c4ae0106d", "b5bf6b3e980a6ff0", "49dc48a6802ebddd", "5c203ab3b0a4e12f",
            "d64ca879f517e375", "e3006b972b0c01c1", "f08df9b5061a0b72", "ee50810a029cd8fd", "89a4cb5e02b925c1", "0841d1e25566916c",
            "67d3f9f1ad1ff9d8", "aae1e76720da5af4", "c210d1c88d5f943d", "7b17503561aaf451", "58832e9ac9b5318b", "b85a5710f3e236c2",
            "a12611c7c3d83e11", "006ad44f04388145", "bde0f713402db444", "41daf16e1bac5744", "ed2af389b504c59f", "082e67746c1b7f1d",
            "f3e6e8f606217bc8", "e77745294038237e", "6f7c201080f27609", "8939c7d511d8a49f", "619884e9a108bfdf", "fb0a837aed6338ed",
            "7ebec460bb7b1c1f", "2c2b8eac265fca1c", "9130af5d3ac4605b", "2550491e1ba52404", "0955682dce9b4caa", "ad4a4d7433481d49",
            "d9efec319d0d49a1", "32eb36d8ceddabfe", "eb350bb7662519f9", "b1a35c2db0bfafac", "007a45667b6da7d4", "12f2878db26772c6",
            "a81bea8a5556d431", "d5857178aeb2b570", "e0a3fde92836b65d", "5e3533e8c73473e8", "03f946f4edfba382", "90d67dab89aa32a6",
            "bb8dfd4a91c33b3b", "18543169a0c91ab6", "1db63b166c02885e", "fb855af5a3c63f9d", "30824e15896f8a18", "6d98f4d28f20b0be",
            "85d42be7e276ef88", "d8653de260612ffe", "5fa6fc5bffbd9afe", "b7c6762f5993d513", "4234002f809e62fe", "ff9669968227c2cf",
            "07b4e948d95d0a65", "0251a5899a7d3c36", "1e72045c6f44e61b", "86b6085379f75df4", "087f69622ad6379c", "a848ac32886701e5",
            "f886f5121f149cb2", "06c1f11a4ea4f066", "bd4eced27d9bddb8", "ed740d4cfea3380a", "d46ee4d8fc3d0344", "04fbf1be6295d461",
            "74acdb9861c305fd", "7ff4253848151307", "c0451c3141479549", "342a9a14168d2559", "b808e0e473260292", "17fa1a4a21c964b3",
            "c0c3aa741401383c", "ed0e17b52fbcca6d", "f90c854167af49f7", "a9c1673f554b573f", "56600e640d4303d7", "aabd8c65a2cb67dc",
            "74c5f44c960119bc", "9a6c8ce9c64422c3", "55d4bf4b3c8de339", "c9649bc32da86dcf", "af8715d6a4f2081b", "c94a471ff07f7d10",
            "2e21879fb34daa32", "4bc25b68ef56eb7a", "cf975d24cb1411f5", "6ef7c5dcfc6195cd", "e49de711fe843f41", "27a1198731e0537f",
            "0a2683fad2c208e4", "495d2093a5776369", "4a629c177ef413a7", "3b959827230a5038", "e2facd37c8f00e8e", "9437728b4b2468ea",
            "aed22778df2a761f", "d193967fef7b4915", "34c9f0835f57704e", "e2074290f9fb6d2f", "62d88e96948a863c", "6ab14593af03795a",
            "ace6d987550064ae", "f83cead6a61479a7", "58b106f732ea9431", "48632b0234b5d0c1", "b27141408852bc35", "56eb6df73f696673",
            "2c7a4644c178f38f", "45c8ef5d04c82115", "b76208ae08d15baa", "47078c102951f16d", "ffdd00b7dfc86394", "c81ff251342e93bf",
            "07a67b7047539a5a", "717bb52950c782ae", "5a21ff4a0995df63", "965cf0d446418f17", "3f089324ceab7ff8", "a782bda9acf71969",
            "e9010f606f59f90b", "c4f4c3ca3b8b7f0f", "8cfbe93cc58d390e", "015910a79b84a671", "7163c89bdd83e552", "3c21cb95c63bc374",
            "355a9d2f2bd31eb5", "30d51949332eceac", "307ee49b92094ac3", "1175ba6002d8b24c", "a4dde104fe8c349f", "7b2c4e7fba0df626",
            "3ff4d8927ecf195d", "58a59921c3a48aa4", "adc9a002cf380679", "c21ed5848f9880a8", "eb3becc9db5c7100", "3e0f8df9a1cd36ae",
            "4c35d5eb0a421b0d", "2be09acae757d13c", "07fb73b2938d0895", "4a55436e1dba3007", "c2d4d323d55c557d", "6e0c9ef9bbe958eb",
            "39dfb654235e2bc2", "962b614585c0cb4f", "f1edcb2aacd8f856", "6fa527f7d59cffcd", "55b9da50b1a8342d", "af20ec94d08887f1",
            "42e7783fbcadb757", "5e09fc2577566f58", "994ee0f12a2950e5", "30f9bc31d5907197", "f62f3cfe23d22cdb", "36627398541306e0",
            "79adafdcb5bc86eb", "4636eb35eca819eb", "ddbbfe8a1a6a10f9", "e88e554c2c4682e9", "4bd489017ded3c01", "ee9fe0568230f686",
            "bd88767b151cf9cc", "5ccf9f319d94ca2c", "3897a75864bbd37d", "49ed0951fa4345e9", "48f92e8255b3a651", "165a2407d1a60b4f",
            "e7f7e3c48fbabc01", "a64dd6eab27ba4f2", "30163df24638dcee", "9e7521fd8e32d830", "b8c56a83702caf13", "8c7565dc8f95980b",
            "b600969c2acf46ef", "893330d4a1516a03", "5ff5cea98141d170", "8f991788db4973ff", "730d72ba84957b4c", "79c37735dca5c87d",
            "a2e7f045c0717cd1", "b17731bbf162ecd9", "25d1bcd47d0dbffd", "c0c1b845acca8e20", "d2bf400a009e1265", "15a2dbba14223191",
            "6700771e63893d87", "1d40e921e030448f", "7103a0fbee104ff5", "8d1b3d9e18d77b47", "b8afa58cf919d1a8", "4181eed1997ae75f",
            "00797941a6811472", "b264f0fe0351f4d9", "5b9192d718e57a83", "8b634da9c7734037", "d9629a41d82a6cfa", "8b5494bd1ed0ac21",
            "d9e4aeeba267bf80", "37436494bd8297f2", "f656c63cacecbdfb", "e813e72e2bacf72b", "91ed5c10c67c4046", "cf02d11ae807b932",
            "0a5ebb1bfac8b9a3", "9d4f8731c83b8a9b", "78ea7f8e627982c2", "502ce27e42275e1f", "fa9e240c94117542", "8942775dd1c58687",
            "ac4ea768446c6f23", "c8e2ad8f09ee3d1f", "6f6811ccc0926828", "9d4db83838ee24d7", "f0ea55c0bea26d55", "0b9a43273d9bb151",
            "a9b9a1fd851adacb", "4a9e594a3de2b6a5", "423ddb668d73bcfe", "17f92abe8a0dbbd1", "0ae5d27600bdaf0e", "2b9265d9371e2770",
            "1d8e0eb295953100", "2f4ddd485fcd8812", "63bbd23030482c10", "c6fe65d4003cb840", "b3da8ebed10639ac", "2565077a5662a94b",
            "e9d8e3e4172149ff", "c8ff75709cbbfa8c", "f516f4c5ea3dd9a8", "cb2f920a167c0c83", "3068c7a4a0238001", "b230abb6d37322c4",
        ],
        // Weisung P10-9 (Nico 02.11.2026, einmalige Ausnahme von "nur anhaengen"): die 50 FIDP-Testprojekte (Eintraege 51 bis 100)
        // nennen jetzt 40 statt 80 Stunden Projektumfang; nur ihre Hashes wurden ersetzt, alle anderen bleiben.
        ["projektarbeiten"] =
        [
            "65ac6d42be1fa2cb", "4df4352104f071bc", "28472cf3e7ec3b28", "7363c4eb747088dd", "88a10bf9d397b6e8", "7d591dff89d84271",
            "4e6ff6929cacceb9", "8c34b6d8e5427796", "e45d4ba08a740ae9", "d19c0e9ee6e83c69", "083274212a700147", "774b3bca95057d4c",
            "86ab4e5ddfc64609", "1d6dfc3c6ef89944", "9a0bc96cf07cbd20", "4d9c6f5eafd78cbd", "5c80deafe50d43ab", "005b1fce688bf2c6",
            "eef1740d3f0ee524", "a79f727f0ebe73af", "47c2854c5d748ead", "215ee84d0ffc23f3", "43d3a7eb36f9fd1a", "3a60b034dff6983e",
            "47a51543778b54aa", "fbeb52bb2f987fe6", "2f420baf90a5cfd8", "ea6bc1623a69d0c8", "33b5d82126909135", "dbeecf3b321fa1c9",
            "db42e3fbbdd63f51", "c5ab5892e0fcd77e", "ac135f94e12d48ec", "2a66a04feef59f71", "5723332566255af5", "0aecdbd69000b26c",
            "4b978abb0047d26e", "e01caa8c44a91183", "935cc1be2f882e76", "59efa198c1ddf06e", "12683fff7e6d31d8", "9ded3351cc8bd646",
            "146f0c3134f1e6b2", "37eff202da21c9b3", "6e7c639722dddc7b", "531751ff3421419e", "e95c48c110a427cd", "daf64dd383056ec4",
            "6d4bdc39b1751d41", "7fed85ac4ee96369", "a94a4b133253d595", "bbabc7d81dd77686", "0e43ab61410f5af2", "186072aaf4e6206f",
            "3598fd3b3e2cc722", "3e81be774dd9d7f2", "3598bcca6d71f7b4", "ea2156802e238ac7", "1a8d95ae7223fce6", "eaffe43eda21eac4",
            "ac35a7f81007f2a8", "f0ddd61ce7dfaba9", "d92805ed6c84b43a", "45af34a01774e4c7", "c3c5404c15651798", "c19abc300f38623c",
            "dd2ddfb4623a7be4", "953dc146d18cf327", "77c125fbb7e3db6e", "7a1d29e35c0165d7", "43b5e3e061e4a294", "01352546e1618393",
            "4117bbc125b9120c", "892478d820b25c23", "4d8ee4e83aa4e57f", "92ae0abe9e58bcb3", "6f3fca0051f5916c", "2614726c370ef9c1",
            "8735b495f836ded6", "edb78cca4f91deba", "352619f9c5f68361", "af1d8f5cc0bdc338", "e74c2f53a109c5c2", "58da29762eb6d223",
            "766c442b14ac7668", "8481cf7f3c3b3982", "443dddb3898a7cd8", "860d4a9fcf4b2860", "9fa3363cc947f2a7", "d3f67a588d65d90f",
            "8f2d274fe377ef8d", "7f5619321ba77f64", "e2153047f3eea55d", "099ef26ce851b403", "5fabc1352485090f", "bea6afd01e24ad85",
            "0175c9d670f5ed1d", "a4732a066aa14441", "c33a0f846806184e", "8937674feb557b18", "d8494e3b9f78db47", "023b4493b6b61dde",
            "9fa5f07059e9f7e2", "fb36d0ce3de5d629", "dd0011026611e840", "cd6f5f8e24f9e3a1", "285a18e162c44cf1", "c2ab1bf91c7406fd",
            "7e3bc779d566a060", "951bd77e8e784df8", "259e59120da109b2", "b897f4fe192e90b2", "ea6c5628e9c1fd01", "504dc70de60ce762",
            "6428ce004ad1d8a2", "c439a0f19c7f819c", "e5ce17523d2d47a8", "ac3613116c3c0e40", "e4340387b0f89f1e", "ed61441a6ffb4bd7",
            "d721b92234353f60", "3c6794779fe297e0", "169fc4adcc1a5008", "27fa2af53f770b66", "b8689f88f94bfc69", "9091dab4154f6e48",
            "bb8f88c51724b13f", "3358052d1ffac54b", "2fbbcba2f836d20f", "9a78d666cb20747e", "901ecec281fbd994", "0c68944060e92d8f",
            "903097b046cb2206", "8812702b7269e6ff", "01fdc444a03ae1f8", "42c780cb4cceb75c", "d7029d0d7a2036fb", "a4ab9b4d15c9e30b",
            "0054ca957756eb28", "89e240cb63e06e3e", "6a838f1823696826", "e86fc1d142238464", "88616a542ed929d6", "35b617263d12eff2",
            "d6d5c54aa8fa277a", "b4f7cd4f35e01c99", "350e66571855bdf9", "e9704fed7871c639", "f1ab6e5192b44f7a", "f05bdfbbb81fcb92",
        ],
        ["fachgespraech"] =
        [
            "8de5a12ca436f9f9", "aa621bbb857d9b8d", "e273606640105966", "0e0035628ead5ee0", "2f73c7ab5b1ccc87", "5cbe2581cff3dc76",
            "3cadd1adad51071b", "051b58b10819f17b", "b06a624c15472f0d", "1c8d0c97983b80f8", "80bbd098dee255e9", "ee83e6d57f682cfa",
            "38485414ed5337f4", "300f476c7cebdad0", "5fa2f948c2daf305", "f8b34ca965707f66", "7c71d90e741ae929", "67ac190d2389345f",
            "c4977cdd39c48433", "f3c48698d0f4d3d7", "149eb63fe1918e58", "478655e6063e5c6a", "5c10909edbff9931", "eeb09fa22b87e214",
            "ec7be1ab079d5cca", "b0623e766142aa3e", "4594301ca7f96be0", "a8d6ef847c5db008", "089d54957f2b6270", "bb654547298bba32",
            "5350b13b416a4023", "a0105d83515d8e4f", "ccdfc7477f18ea3c", "dfd1b910a4fdfadd", "1364a0d0033c3b77", "5c753a36e93b6d91",
            "9691d3d827149811", "7e0abf3751fb3be1", "dc7c546c7673b69d", "18865dbc84554516", "6ce04d6f9e0756ea", "3594b0fbfd69c1e3",
            "23fd5adbddbff8da", "aa1503a2935a7102", "544d5d7713e5af37", "fbcb1ec505a0d3c4", "968ed4a9784e1bc6", "5547402404a53bb4",
            "1a211d854ee44b32", "ba275a48722cd1c5", "a95b95ac810a3375", "e92d1e8fc5012cf7", "474fadf1566a37c6", "d82fadc9b5a767cb",
        ],
        ["themen"] =
        [
            "sicherheit/bbf579a239078c3f", "systeme/847eac4918c65b96", "systeme/5974b7a21f25eded", "systeme/9952945dec1f519a",
            "systeme/026d1414c35b61aa", "systeme/01d98780ec310382", "systeme/dc57e6730821a891", "systeme/45dfbd37f2413b48",
            "systeme/fbda39307f0aea56", "wirtschaft/b30c1d23f01656f8", "datenbanken/efaa526411d5adf0", "sicherheit/d14e4c1756d6c7e5",
            "systeme/35008919a3e48fdc", "systeme/d98b5a81d6c0a881", "systeme/3625b34fc4104db5", "systeme/330e059ce7870b71",
            "wirtschaft/31287aff87a0b156", "wirtschaft/9f2c7dd9d43c8562", "wirtschaft/69c3bbe745446294", "datenbanken/543220eea22dfc66",
            "datenbanken/f92ae8c4ac138d82", "datenbanken/7a2179fcbde911cd", "sicherheit/cf352f93e189daac", "sicherheit/044fad1404a7eaf9",
            "systeme/05e00dec4d8ffcbf", "systeme/89b58edc44e36007", "systeme/e8017b61c3851add", "systeme/c3d09f1870040a0b",
            "systeme/f49dbf48a34f479c", "systeme/2687f04e3f61997d", "netzwerk/337ffa1ef21fc5fd", "netzwerk/eb32f15571a761f3",
            "netzwerk/1347d70e91cc0a41",
        ],
    };

    [Fact]
    public void NurAnhaengen_EintraegeGleichDerTabelle()
    {
        foreach (var (datei, soll) in Eingetragen)
        {
            var daten = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Lernen, datei + ".json")))!;
            static string Hash(JsonNode e) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(e.ToJsonString())))[..16];
            if (datei == "themen")
            {
                // je Lernbereich eine Liste: neue Themen kommen ans Ende ihres Bereichs (Tabelle "bereich/hash" je Thema)
                var bereiche = daten["themen"]!.AsObject().ToList();
                Assert.True(soll.Select(s => s.Split('/')[0]).All(b => bereiche.Any(p => p.Key == b)), "themen: Lernbereich geloescht");
                foreach (var (bereich, liste) in bereiche)
                {
                    var istB = liste!.AsArray().Select(t => Hash(t!)).ToList();
                    var sollB = soll.Where(s => s.StartsWith(bereich + "/", StringComparison.Ordinal)).Select(s => s[(bereich.Length + 1)..]).ToList();
                    Assert.True(istB.Count >= sollB.Count, "themen/" + bereich + ": Eintraege geloescht");
                    Assert.Equal(sollB, istB.Take(sollB.Count));
                    Assert.True(istB.Count == sollB.Count, "themen: neue Eintraege in die Tabelle Eingetragen anhaengen: "
                        + string.Join(", ", istB.Skip(sollB.Count).Select(h => bereich + "/" + h)));
                }
                continue;
            }
            // Phase 10 W2: fachgespraech.json ist ein Objekt mit der Liste "fragen" (wie inhalte/fachgespraech.json)
            var ist = (datei == Lerninhalte.FachgespraechDatei ? daten["fragen"]! : daten).AsArray().Select(e => Hash(e!)).ToList();
            // A 1.18.0 (L0, Weisung P12-424 Nico 1b): geloescht wird nur ueber die Loeschliste geloescht.json; die Tabelle bleibt
            // vollstaendig (nur anhaengen), die Datei ist die Tabelle ohne die eingetragenen Stellen (Hash je Stelle gleich)
            var weg = GeloeschtListe().Where(g => g.Datei == datei).ToList();
            foreach (var g in weg)
            {
                Assert.True(g.Stelle < soll.Length && soll[g.Stelle] == g.Hash16, datei + ": Loeschliste Stelle " + g.Stelle + " passt nicht zur Tabelle");
            }
            // U525 (P12-735, P12-819): eine ersetzte alte Uebungsaufgabe bleibt als Platzhalter {"fachrichtung": fr, "entfernt": true}
            // an ihrer Stelle stehen (Abweichung von der Loeschlisten-Regel); dort steht der Hash des Platzhalters statt des Eintrags
            var platzhalter = weg.Where(IstU525).ToDictionary(g => g.Stelle,
                g => Hash(new JsonObject { ["fachrichtung"] = g.Fachrichtung, ["entfernt"] = true }));
            var stellen = weg.Where(g => !IstU525(g)).Select(g => g.Stelle).ToHashSet();
            var bleibt = soll.Select((h, i) => platzhalter.TryGetValue(i, out var p) ? p : h).Where((_, i) => !stellen.Contains(i)).ToList();
            Assert.True(ist.Count >= bleibt.Count, datei + ": Eintraege geloescht, die nicht in geloescht.json stehen");
            Assert.Equal(bleibt, ist.Take(bleibt.Count));
            Assert.True(ist.Count == bleibt.Count, datei + ": neue Eintraege in die Tabelle Eingetragen anhaengen: " + string.Join(", ", ist.Skip(bleibt.Count)));
        }
        Assert.Equal(Lerninhalte.LernenListen.Select(l => l.Name).Append(Lerninhalte.ThemenDatei).Append(Lerninhalte.FachgespraechDatei).Order(StringComparer.Ordinal),
            Eingetragen.Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>Ein Eintrag der Loeschliste inhalte_csharp/lernen/geloescht.json (A 1.18.0, L0).</summary>
    internal sealed record Geloescht(string Datei, int Stelle, string? Frage, string? Kennung, long? Fassung, string Hash16, string Grund,
        string Weisung = "", string? Fachrichtung = null);

    internal static IReadOnlyList<Geloescht> GeloeschtListe()
    {
        var daten = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Lernen, Lerninhalte.GeloeschtDatei + ".json")))!;
        return [.. daten["eintraege"]!.AsArray().Select(e => new Geloescht((string)e!["datei"]!, (int)e["stelle"]!, (string?)e["q"],
            (string?)e["kennung"], (long?)e["fassung"], (string)e["hash16"]!, (string)e["grund"]!, (string)e["weisung"]!,
            (string?)e["fachrichtung"]))];
    }

    /// <summary>
    /// U525 (P12-735, P12-819, werkzeuge/u525/einmischen.py): Eintrag einer alten Uebungsaufgabe in szenarien_ap2.json, die eine
    /// Uebungsaufgabe 2026 ersetzt; sie bleibt als Platzhalter "entfernt" an ihrer Stelle (nicht aus der Datei geloescht).
    /// </summary>
    internal static bool IstU525(Geloescht g) =>
        g.Datei == "szenarien_ap2" && g.Weisung == "P12-819" && g.Grund.StartsWith("U525:", StringComparison.Ordinal);

    /// <summary>
    /// L1 (Weisung P12-424): die Loeschliste ist vollstaendig und eindeutig. Je Eintrag Datei, Stelle vor dem Loeschen, Text
    /// bzw. Kennung und Fassung, hash16 (16 Zeichen), Grund, Datum und Weisung; keine Stelle doppelt; nichts geloescht, was nicht
    /// in der Liste steht (Listen: <see cref="NurAnhaengen_EintraegeGleichDerTabelle"/>, Saetze: <c>EchtSaetzeLoeschlisteTests</c>).
    /// </summary>
    [Fact]
    public void Loeschliste_VollstaendigUndEindeutig()
    {
        var daten = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Lernen, Lerninhalte.GeloeschtDatei + ".json")))!;
        var eintraege = daten["eintraege"]!.AsArray();
        Assert.NotEmpty(eintraege);
        foreach (var e in eintraege)
        {
            var o = e!.AsObject();
            Assert.Matches("^[0-9a-f]{16}$", (string)o["hash16"]!);
            Assert.False(string.IsNullOrWhiteSpace((string?)o["grund"]));
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", (string)o["datum"]!);
            // Pruefung 2026 (A 1.54.0): Loeschungen des Lernbereichs tragen die Weisung L-nn
            Assert.Matches("^(P\\d+|L)-\\d+$", (string)o["weisung"]!);
            var datei = (string)o["datei"]!;
            // Pruefungssaetze fuer alle Fachrichtungen (AP1) tragen "alle" (Pruefung 2026: alte Fassungen alle_ap1_03/05)
            Assert.Contains((string)o["fachrichtung"]!, datei == Core.Pruefung.Echt.EchtSaetze.DateiName
                ? new[] { "si", "ae", "dpa", "dv", "alle" } : new[] { "si", "ae", "dpa", "dv" });
            // U525 (P12-819): ersetzte alte Uebungsaufgabe mit Titel und Kennung der neuen Aufgabe, Fachrichtung ae/dpa/dv
            var u525 = (string?)o["weisung"] == "P12-819" && ((string?)o["grund"] ?? "").StartsWith("U525:", StringComparison.Ordinal);
            Assert.True(u525
                ? datei == "szenarien_ap2" && o["titel"] is not null && o["kennung"] is not null && o["q"] is null
                    && (string?)o["fachrichtung"] is "ae" or "dpa" or "dv"
                : datei == Core.Pruefung.Echt.EchtSaetze.DateiName
                ? o["kennung"] is not null && o["fassung"] is not null && o["q"] is null
                : Eingetragen.ContainsKey(datei) && datei != "themen" && o["q"] is not null && o["kennung"] is null, datei);
        }
        var liste = GeloeschtListe();
        // Die Stelle gilt in der Datei VOR der jeweiligen Loeschung: je Loeschung (Weisung) eindeutig
        var weisungen = eintraege.Select(e => (string)e!["weisung"]!).ToList();
        Assert.Equal(liste.Count, liste.Select((g, i) => (g.Datei, g.Stelle, weisungen[i])).Distinct().Count());
        // Gegenprobe: um eine Stelle verschoben passt der Hash nicht mehr zur Tabelle (die Pruefung je Stelle greift)
        Assert.Contains(liste.Where(g => g.Datei != Core.Pruefung.Echt.EchtSaetze.DateiName), g => Eingetragen[g.Datei][g.Stelle + 1] != g.Hash16);
    }

    /// <summary>L4 (Weisung P12-424 Nico 2b/3a): keine umbenennungen.json mehr, keine Quelle „alte Datenbank“ bei der Uebernahme.</summary>
    [Fact]
    public void PythonWeg_KeineUmbenennungenKeineAlteDatenbank()
    {
        Assert.False(File.Exists(Path.Combine(Pfade.Inhalte, "umbenennungen.json")));
        Assert.False(File.Exists(Path.Combine(Lernen, "ausschluss.json")));
        Assert.Equal(["AbgleichDatei", "Sicherung"], Enum.GetNames<UebernahmeQuelle>().Order(StringComparer.Ordinal));
        Assert.DoesNotContain("AlteDatenbank", Enum.GetNames<UebernahmeFehler>().Concat(Enum.GetNames<UebernahmeQuelle>()));
        Assert.Null(typeof(Uebernahme).GetMethod("LeseAlteDatenbank"));
        Assert.Null(typeof(Uebernahme).Assembly.GetType("Lernplattform.Core.Daten.Umbenennungen"));
        // Eine SQLite-Datei ist keine Quelle mehr (Kopf "SQLite format 3")
        Assert.Null(UebernahmeAblauf.Erkennen([.. "SQLite format 3\0"u8, .. new byte[200]]));
    }

    [Fact]
    public void ProgrammEnthaeltDenOrdner()
    {
        var projekt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Lernplattform.App.csproj"));
        Assert.Contains(@"inhalte_csharp\lernen\*.json", projekt.Replace('/', '\\'));
        Assert.Contains("inhalte_csharp/lernen/", projekt);
        foreach (var name in Lerninhalte.LernenListen.Select(l => l.Name)
            .Concat([Lerninhalte.ThemenDatei, Lerninhalte.EinteilungDatei, Lerninhalte.ZusatzDatei]))
        {
            Assert.True(File.Exists(Path.Combine(Lernen, name + ".json")), name);
        }
    }

    // -- Wechsel ohne Verlust und Abgleich -----------------------------------------------------

    private const string Repo = "pruefer/lernstand-test";
    private const string Token = "ghp_TestSchluessel0123456789abcdefghijklmn";
    private static readonly DateTimeOffset Zeit = new(2026, 10, 29, 10, 0, 0, TimeSpan.Zero);

    private sealed class Geraet : IDisposable
    {
        private readonly TempOrdner _ordner = new();

        public Geraet(string name)
        {
            Name = name;
            Uhr = SpeichernTests.FesteUhr(() => Jetzt);
            Lernstand = new Lernstand(Path.Combine(_ordner.Pfad, Lernstand.DateiName));
            Einstellungen = new Einstellungen(_ordner.Pfad);
            Einstellungen.Setze(Abgleich.RepoSchluessel, Repo);
            Einstellungen.Setze(Abgleich.TokenSchluessel, Token);
            Schreiber = new LernstandSchreiber(Lernstand, Uhr);
        }

        public string Name { get; }

        public DateTimeOffset Jetzt { get; set; } = Zeit;

        public Uhr Uhr { get; }

        public Lernstand Lernstand { get; }

        public Einstellungen Einstellungen { get; }

        public LernstandSchreiber Schreiber { get; }

        public string Pfad => Path.Combine(_ordner.Pfad, Lernstand.DateiName);

        public void Abgleichen(GitHubAttrappe attrappe)
        {
            using var netz = new GitHubZugang(attrappe.Basis, TimeSpan.FromSeconds(10));
            Abgleich.Ausfuehren(Lernstand, Einstellungen, Name, netz, Uhr);
        }

        /// <summary>Alle Zeilen aller Tabellen ohne die Zeile der Fachrichtung (zz-einstellungen) und ohne den Zaehler sqlite_sequence.</summary>
        public List<string> Lerndaten()
        {
            using var db = VergleichsHilfe.Oeffnen(Pfad);
            var zeilen = new List<string>();
            foreach (var tabelle in VergleichsHilfe.Abfrage(db, "SELECT name FROM sqlite_master WHERE type = 'table' AND name <> 'sqlite_sequence' ORDER BY name").Select(z => (string)z[0]!))
            {
                var sql = tabelle == "abschlussprojekt"
                    ? "SELECT * FROM abschlussprojekt WHERE projekt <> 'zz-einstellungen' ORDER BY rowid"
                    : $"SELECT * FROM \"{tabelle}\" ORDER BY rowid";
                zeilen.AddRange(VergleichsHilfe.Abfrage(db, sql).Select(z => tabelle + ": " + VergleichsHilfe.Zeile(z)));
            }
            return zeilen;
        }

        public void Dispose() => _ordner.Dispose();
    }

    /// <summary>Lernt je eine FISI-Karte, eine gemeinsame Frage, ein FISI-Szenario und ein angehaengtes FIAE-Szenario.</summary>
    private static void Lernen_(Geraet g, Lerninhalte alle)
    {
        var siKarte = alle.Karteikarten.First(k => k.Zugehoerigkeit == "si");
        var gemeinsam = alle.Quizfragen.First(q => q.Zugehoerigkeit == "gemeinsam");
        var siSzenario = alle.Ap2Szenarien.First(s => s.Zugehoerigkeit == "si");
        var aeSzenario = alle.Ap2Szenarien.First(s => s.Zugehoerigkeit == "ae");
        Assert.True(g.Schreiber.KarteSpeichern(siKarte.Fachbereich!, siKarte.Frage!, "lernen", true));
        g.Jetzt = g.Jetzt.AddSeconds(1);
        Assert.True(g.Schreiber.QuizSpeichern(gemeinsam.Fachbereich!, gemeinsam.Frage!, false));
        g.Jetzt = g.Jetzt.AddSeconds(1);
        Assert.True(g.Schreiber.SzenarioSpeichern(siSzenario.Nummer - 1, siSzenario.Titel!, siSzenario.Daten["theme"]!.GetValue<string>(), true));
        g.Jetzt = g.Jetzt.AddSeconds(1);
        Assert.True(g.Schreiber.SzenarioSpeichern(aeSzenario.Nummer - 1, aeSzenario.Titel!, aeSzenario.Daten["theme"]!.GetValue<string>(), null));
        g.Jetzt = g.Jetzt.AddSeconds(1);
    }

    [Fact]
    public void WechselSiAeSi_OhneVerlust_DatenbankZeilengleich()
    {
        var alle = MitProbe();
        using var g = new Geraet("PC");
        Lernen_(g, alle);
        var vorher = g.Lerndaten();
        Assert.NotEmpty(vorher);
        foreach (var fr in new[] { "si", "ae", "si" })
        {
            Assert.True(Ausbildung.Waehlen(g.Schreiber, fr));
            g.Jetzt = g.Jetzt.AddSeconds(1);
            Assert.Equal(fr, Ausbildung.Aktuell(g.Schreiber));
            Assert.Equal(vorher, g.Lerndaten());
            // die Sicht liest nur: FISI sieht das FISI-Szenario, FIAE das angehaengte FIAE-Szenario
            var sicht = alle.Fuer(fr);
            var ablauf = new Szenarioablauf(Quellen.Ap2, sicht.Ap2Szenarien, () => new StatusBuch(Antwortbuch.Lesen(g.Lernstand)), g.Schreiber);
            Assert.Single(ablauf.Stati());
            Assert.Equal(0, ablauf.Stati().Keys.Single());
        }
        Assert.Equal(vorher, g.Lerndaten());
    }

    [Fact]
    public void ZweiGeraete_VerschiedeneWahl_AbgleichBehaeltAlleLerndaten()
    {
        var alle = MitProbe();
        using var attrappe = new GitHubAttrappe { Datum = () => Zeit };
        using var pc = new Geraet("PC");
        using var handy = new Geraet("Handy");
        Assert.True(Ausbildung.Waehlen(pc.Schreiber, "ae"));
        pc.Jetzt = pc.Jetzt.AddSeconds(1);
        Lernen_(pc, alle);
        handy.Jetzt = Zeit.AddMinutes(5);
        Assert.True(Ausbildung.Waehlen(handy.Schreiber, "si"));
        handy.Jetzt = handy.Jetzt.AddSeconds(1);
        Assert.True(handy.Schreiber.KarteSpeichern(alle.Karteikarten[0].Fachbereich!, alle.Karteikarten[0].Frage!, "lernen", false));
        var pcVorher = pc.Lerndaten();
        Assert.Equal(4, pcVorher.Count(Lernzeile));
        var handyVorher = handy.Lerndaten();
        pc.Abgleichen(attrappe);
        handy.Abgleichen(attrappe);
        pc.Abgleichen(attrappe);
        foreach (var g in new[] { pc, handy })
        {
            Assert.Equal("si", Ausbildung.Aktuell(g.Schreiber));      // juengere Wahl gewinnt (Phase 4)
            var daten = g.Lerndaten();
            Assert.All(pcVorher.Concat(handyVorher).Where(Lernzeile).Select(Ohne), z => Assert.Contains(z, daten.Select(Ohne)));
        }
        Assert.Equal(pc.Lerndaten().Where(Lernzeile).Select(Ohne).Order(StringComparer.Ordinal),
            handy.Lerndaten().Where(Lernzeile).Select(Ohne).Order(StringComparer.Ordinal));
    }

    private static bool Lernzeile(string zeile) =>
        zeile.StartsWith("card_events: ", StringComparison.Ordinal) || zeile.StartsWith("quiz_answers: ", StringComparison.Ordinal)
        || zeile.StartsWith("scenario_events: ", StringComparison.Ordinal);

    /// <summary>
    /// Lernzeile ohne die erste Spalte (id ist je Geraet verschieden) und ohne die letzte (Abstand der
    /// Uhrabweichung, beim Zusammenfuehren neu geschaetzt); Zeit, Inhalt, Ergebnis und uid bleiben.
    /// </summary>
    private static string Ohne(string zeile)
    {
        var doppelpunkt = zeile.IndexOf(": ", StringComparison.Ordinal);
        var spalten = zeile[(doppelpunkt + 2)..].Split(" | ");
        return Lernzeile(zeile) ? zeile[..(doppelpunkt + 2)] + string.Join(" | ", spalten[1..^1]) : zeile;
    }
}
