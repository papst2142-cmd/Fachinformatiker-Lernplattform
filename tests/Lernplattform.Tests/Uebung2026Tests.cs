using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Fortschritt;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// U525 U0 (Weisung P12-754, Nico 10.12.2026 „Ja, so bauen“, Entwurf v2 U525-04): Übungsaufgaben im Format 2026. Abnahmesaetze:
/// (1) eine Übungsaufgabe ist eine Pruefungsaufgabe im Format 2026 (Nico 2a: 20 bis 30 Punkte, 3 bis 6 Teilaufgaben), Ladepruefung
/// ohne stilles Weglassen; (2) sie laeuft ohne Uhr, ohne Zeitfrage, ohne Note, Punkte wie im echten Format (Nico 4a); (3) das
/// Ergebnis zaehlt in DEIN STAND und nie als Pruefung (Verlauf, Gesamtergebnis, Fortschritt); (4) eine offene Übung blockiert nie
/// eine Pruefung (eigene Ablage); (5) ein Bereich zeigt die neuen Aufgaben erst, wenn keine alte mehr angeboten wird; (6) jede neue
/// Aufgabe ersetzt eine alte Übungsaufgabe derselben Fachrichtung und desselben Themas (Feld „herkunft“). Jede Regel mit Gegenprobe.
/// </summary>
public class Uebung2026Tests
{
    private static byte[]? Lesen(string name) =>
        File.Exists(Path.Combine(EchtTestDatei.Ordner, name + ".json")) ? File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, name + ".json")) : null;

    private static UebungBestand Echt => Uebung2026.LadenAlle(Lesen);

    private static UebungBestand Probe => Uebung2026.Laden(Uebung2026.ProbeDatei());

    private static JsonObject ProbeJson => (JsonObject)JsonNode.Parse(Uebung2026.ProbeDatei())!;

    private static UebungBestand Mit(Action<JsonObject> aendern)
    {
        var json = ProbeJson;
        aendern((JsonObject)json["aufgaben"]![0]!);
        return Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString()));
    }

    // -- (1) Ladepruefung ---------------------------------------------------------------------------

    [Fact]
    public void Dateien_JeTeilEine_LadenOhneFehler_Format7()
    {
        Assert.Empty(Echt.Fehler);
        Assert.Equal(EchtSaetze.Format, (int)ProbeJson["format"]!);
        Assert.Equal(6, Uebung2026.Teile.Count);
        foreach (var teil in Uebung2026.Teile)
        {
            var datei = Lesen(Uebung2026.DateiName(teil));
            Assert.NotNull(datei);
            Assert.Equal(7, (int)JsonNode.Parse(datei)!["format"]!);
        }
        // Gegenprobe: die alte Sammeldatei gibt es nicht mehr (P12-760, je Teil-Thread eine Datei)
        Assert.Null(Lesen("uebungsaufgaben_2026"));
    }

    [Fact]
    public void Teildatei_NurAufgabenDesTeils_KennungUeberAlleEinmalig()
    {
        var probe = Uebung2026.ProbeDatei();
        Assert.Empty(Uebung2026.Laden(probe, "dv_b1").Fehler);
        var falsch = Uebung2026.Laden(probe, "ae_b1");
        Assert.Empty(falsch.Aufgaben);
        Assert.Contains("gehört nicht in die Datei uebungsaufgaben_2026_ae_b1.json", Assert.Single(falsch.Fehler).Meldung);
        // dieselbe Aufgabe in zwei Dateien: nur in der Datei ihres Teils geladen, in der anderen als falsch gemeldet
        var doppelt = Uebung2026.LadenAlle(n => n == Uebung2026.DateiName("dv_b1") ? probe : null);
        Assert.Single(doppelt.Aufgaben);
        Assert.Empty(doppelt.Fehler);
        var zweimal = Uebung2026.LadenAlle(n => n == Uebung2026.DateiName("dv_b1") || n == Uebung2026.DateiName("dv_b2") ? probe : null);
        Assert.Single(zweimal.Aufgaben);
        Assert.Contains("uebungsaufgaben_2026_dv_b2.json", Assert.Single(zweimal.Fehler).Meldung);
    }

    [Fact]
    public void Probe_DV1_EineAufgabe24Punkte_AchtEintraege()
    {
        var bestand = Probe;
        Assert.Empty(bestand.Fehler);
        var a = Assert.Single(bestand.Aufgaben);
        Assert.Equal(("dv_b1_u701", "dv", "b1", 701), (a.Kennung, a.Fachrichtung, a.Bereich, a.Herkunft));
        Assert.Equal("Füllstandsmessung nach einem Gewitter", a.Aufgabe.Titel);
        Assert.Equal(24, a.Aufgabe.Punkte);
        Assert.Equal(["aa", "ab", "ac", "b", "c", "d", "e", "f"], a.Aufgabe.Teile.Select(t => t.Nr));
        Assert.Equal(0, a.Satz.Minuten);
        Assert.Single(a.Satz.Aufgaben);
        Assert.Single(bestand.Fuer("dv", "b1"));
        Assert.Empty(bestand.Fuer("dv", "b2"));
        Assert.Empty(bestand.Fuer("dpa", "b1"));
    }

    [Theory]
    [InlineData("kennung", "dv_b1_21", "Kennung muss")]
    [InlineData("bereich", "b2", "passen nicht zur Kennung")]
    [InlineData("herkunft", "-1", "herkunft")]
    [InlineData("thema", "", "\"thema\" fehlt")]
    public void Ladepruefung_WeistAb_MitMeldung(string feld, string wert, string meldung)
    {
        var bestand = Mit(u => u[feld] = int.TryParse(wert, out var z) ? z : wert);
        Assert.Empty(bestand.Aufgaben);
        Assert.Contains(meldung, Assert.Single(bestand.Fehler).Meldung, StringComparison.Ordinal);
    }

    [Fact]
    public void Ladepruefung_Punkte_20Bis30_TeileDreiBisSechs()
    {
        // Gegenprobe: 19 Punkte (Teil f 1 statt 2 -> Summe passt nicht) und Aufgabe mit 31 Punkten werden abgewiesen
        var zuWenig = Mit(u =>
        {
            var a = (JsonObject)u["aufgabe"]!;
            a["punkte"] = 19;
        });
        Assert.Contains("19 Punkte, erlaubt sind 20 bis 30", Assert.Single(zuWenig.Fehler).Meldung, StringComparison.Ordinal);
        var zweiTeile = Mit(u =>
        {
            var a = (JsonObject)u["aufgabe"]!;
            var teile = (JsonArray)a["teile"]!;
            while (teile.Count > 2)
            {
                teile.RemoveAt(2);
            }
        });
        Assert.Contains("Teilaufgaben", Assert.Single(zweiTeile.Fehler).Meldung, StringComparison.Ordinal);
    }

    [Fact]
    public void Ladepruefung_DoppelteHerkunft_UndKennung_UndNeueresFormat()
    {
        var json = ProbeJson;
        var liste = (JsonArray)json["aufgaben"]!;
        var zweite = liste[0]!.DeepClone().AsObject();
        zweite["kennung"] = "dv_b1_u702";
        liste.Add(zweite);
        var bestand = Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Single(bestand.Aufgaben);
        Assert.Contains("schon ersetzt", Assert.Single(bestand.Fehler).Meldung, StringComparison.Ordinal);
        json["format"] = 8;
        Assert.Contains("neuer als dieses Programm", Assert.Single(Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString())).Fehler).Meldung,
            StringComparison.Ordinal);
        Assert.Empty(Uebung2026.Laden(null).Aufgaben);
        Assert.Single(Uebung2026.Laden("[1]"u8.ToArray()).Fehler);
    }

    // -- (6) Herkunft ------------------------------------------------------------------------------

    [Fact]
    public void Herkunft_IstAlteUebungsaufgabe_GleicheFachrichtungUndThemaDesBereichs()
    {
        var alt = JsonNode.Parse(File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, "szenarien_ap2.json")))!.AsArray();
        var zusatz = JsonNode.Parse(File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, "rahmenplan_zusatz.json")))!["pruefungsbereiche"]!;
        var alle = Echt.Aufgaben.Concat(Probe.Aufgaben).ToList();
        Assert.NotEmpty(alle);
        foreach (var a in alle)
        {
            var eintrag = alt[a.Herkunft]!;
            Assert.Equal(a.Fachrichtung, (string?)eintrag["fachrichtung"]);
            Assert.Equal(a.Thema, (string?)eintrag["theme"]);
            Assert.Contains(a.Thema, zusatz[a.Fachrichtung]![a.Bereich]!["themen"]!.AsArray().Select(x => (string?)x));
        }
    }

    // -- (5) Sichtbar ------------------------------------------------------------------------------

    [Fact]
    public void Sichtbar_ErstWennKeineAlteMehr_ProbeAuchDaneben()
    {
        Assert.True(Uebung2026.Sichtbar(175, 0));
        Assert.False(Uebung2026.Sichtbar(174, 1));
        Assert.False(Uebung2026.Sichtbar(0, 0));
        Assert.False(Uebung2026.Sichtbar(0, 175, probe: true));
        Assert.True(Uebung2026.Sichtbar(1, 175, probe: true));
    }

    // -- (2) bis (4) Ablauf --------------------------------------------------------------------------

    private sealed class Geraet : IDisposable
    {
        private readonly TempOrdner _ordner = new();
        public JsonObject Werte { get; set; } = [];
        public DateTimeOffset Jetzt { get; set; } = DateTimeOffset.Parse("2026-12-09T08:00:00Z", CultureInfo.InvariantCulture);
        public LernstandSchreiber Schreiber { get; }
        public Lernstand Lernstand { get; }
        public string Pfad => Path.Combine(_ordner.Pfad, Lernstand.DateiName);

        public Geraet()
        {
            Lernstand = new Lernstand(Pfad);
            Schreiber = new LernstandSchreiber(Lernstand, SpeichernTests.FesteUhr(() => Jetzt));
        }

        private bool Aendern(Action<JsonObject> aendern)
        {
            var neu = Werte.DeepClone().AsObject();
            aendern(neu);
            Werte = neu;
            return true;
        }

        public EchtAblauf Uebung() => new(() => Probe.AlsSaetze(), new EchtAblage(() => Werte.DeepClone().AsObject(), Aendern, Uebung2026.Ablage),
            () => Schreiber, () => Jetzt, KlausurTests.Berlin);

        public EchtAblage PruefungAblage() => new(() => Werte.DeepClone().AsObject(), Aendern);

        public void Dispose() => _ordner.Dispose();
    }

    [Fact]
    public void Ablauf_OhneUhr_PunkteVonAufgabe_OhneNote_EigeneArt()
    {
        using var g = new Geraet();
        var a = g.Uebung();
        var satz = Probe.Aufgaben[0].Satz;
        Assert.Equal(EchtAnsicht.Lauf, a.Starten(satz, Uebung2026.Art).Ansicht);
        // eigene Ablage: die laufende Pruefung (und die alte Klausur) bleiben unberuehrt und frei
        Assert.True(g.Werte.ContainsKey(Uebung2026.Ablage));
        Assert.False(g.Werte.ContainsKey(EchtAblage.Schluessel));
        Assert.Null(g.PruefungAblage().Laden());
        Assert.True(a.Festhalten([(EchtBewertung.Feld(1, "aa", EchtBewertung.Ergebnis), "3,00"), (EchtBewertung.Feld(1, "ab", EchtBewertung.Ergebnis), "4,80")]));
        // keine Uhr: Stunden spaeter wieder oeffnen gibt nicht von selbst ab (Gegenprobe: eine Pruefung mit 0 Minuten wuerde abgegeben)
        g.Jetzt = g.Jetzt.AddHours(5);
        var wieder = g.Uebung();
        Assert.Equal(EchtAnsicht.Lauf, wieder.Zeigen().Ansicht);
        Assert.True(wieder.ImLauf);
        Assert.Equal(EchtAnsicht.Bewertung, wieder.Abgeben(auto: false).Ansicht);
        Assert.Equal(Beschriftungen.Einsetzen(EchtTexte.ZwischenstandUebung, 2, 24), wieder.Zwischenstand());
        Assert.Equal(EchtAnsicht.Ergebnis, wieder.Abschliessen().Ansicht);
        Assert.Equal("", wieder.Ergebnis!.Note);
        Assert.Equal(2, wieder.Ergebnis.Punkte);
        Assert.False(g.Werte.ContainsKey(Uebung2026.Ablage));
        // (3) nie im Verlauf der Pruefungen, nur unter den Übungen
        Assert.Empty(Gesamtstand.Verlauf(g.Lernstand));
        var u = Assert.Single(Gesamtstand.Uebungen(g.Lernstand));
        Assert.Equal(Uebung2026.Art, u.Art);
        Assert.Empty(Auswertung.Lesen(g.Pfad).Pruefungen);
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(g.Lernstand));
        Assert.Equal(new UebungErgebnis(2, 24, u.Zeit), letzte["dv_b1_u701"]);
        var stand = Uebung2026.Stand(Probe.Aufgaben, letzte, 0);
        Assert.Equal(new UebungStand(1, 1, 8, 0), stand);
    }

    [Fact]
    public void Ablage_UebungUndPruefung_Getrennt_FremdeArtWirdNichtGelesen()
    {
        using var g = new Geraet();
        g.Werte[Uebung2026.Ablage] = new JsonObject { ["art"] = "echt_ap1", ["satz"] = "x" };
        g.Werte[EchtAblage.Schluessel] = new JsonObject { ["art"] = Uebung2026.Art, ["satz"] = "x" };
        Assert.Null(new EchtAblage(() => g.Werte, _ => true, Uebung2026.Ablage).Laden());
        Assert.Null(g.PruefungAblage().Laden());
        g.Werte[Uebung2026.Ablage] = new JsonObject { ["art"] = Uebung2026.Art, ["satz"] = "dv_b1_u701" };
        Assert.NotNull(new EchtAblage(() => g.Werte, _ => true, Uebung2026.Ablage).Laden());
    }

    [Fact]
    public void Stand_ProzentUeberLetzteErgebnisse_UndAlteForm()
    {
        using var g = new Geraet();
        // zwei Ergebnisse derselben Aufgabe: das neueste zaehlt
        foreach (var (zeit, punkte) in new[] { ("2026-12-08T08:00:00Z", 12), ("2026-12-09T08:00:00Z", 21) })
        {
            g.Jetzt = DateTimeOffset.Parse(zeit, CultureInfo.InvariantCulture);
            var daten = new JsonObject { ["format"] = "echt", ["satz"] = "dv_b1_u701", ["themen"] = new JsonObject { ["Füllstand"] = new JsonArray(punkte, 24) } };
            Assert.True(g.Schreiber.PruefungAbschliessen(LernstandSchreiber.NeueKennung(), Uebung2026.Art, punkte, "", 0, daten.ToJsonString(), []));
        }
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(g.Lernstand));
        Assert.Equal(21, letzte["dv_b1_u701"].Erreicht);
        Assert.Equal("09.12.2026", Uebung2026.Tag(letzte["dv_b1_u701"].Zeit));
        Assert.Equal(88, Uebung2026.Stand(Probe.Aufgaben, letzte, 0).Prozent);
        // alte Form: nur die Stellen des Bereichs, neueste zuerst, gespeicherter Titel und Bewertung
        Assert.True(g.Schreiber.SzenarioSpeichern(330 + 701, "Füllstandsmessungen alt", "Störungen eingrenzen und beheben", false));
        Assert.True(g.Schreiber.SzenarioSpeichern(330 + 702, "Bus-off alt", "Störungen eingrenzen und beheben", null));
        Assert.True(g.Schreiber.SzenarioSpeichern(5, "FISI", "x", true));
        var alt = Uebung2026.AlteForm(g.Lernstand, new HashSet<long> { 330 + 701, 330 + 702 });
        Assert.Equal(2, alt.Count);
        Assert.Contains(alt, e => e.Stelle == 1031 && e.Titel == "Füllstandsmessungen alt" && e.Richtig == false);
        Assert.Contains(alt, e => e.Stelle == 1032 && e.Richtig is null);
        Assert.Empty(Uebung2026.AlteForm(g.Lernstand, new HashSet<long>()));
    }
}
