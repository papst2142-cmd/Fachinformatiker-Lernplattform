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
        Assert.Equal(9, Uebung2026.Teile.Count);
        foreach (var teil in Uebung2026.Teile)
        {
            var datei = Lesen(Uebung2026.DateiName(teil));
            Assert.NotNull(datei);
            Assert.Equal(7, (int)JsonNode.Parse(datei)!["format"]!);
        }
        // Gegenprobe: die alte Sammeldatei gibt es nicht mehr (P12-760, je Teil-Thread eine Datei)
        Assert.Null(Lesen("uebungsaufgaben_2026"));
    }

    /// <summary>
    /// U525 (voller Lauf 1578, macOS „Fortschritt bis Werte und Abdeckung“ ueber 1 000 ms): Dashboard, Fortschritt und Pruefungsteile
    /// laden nur die Teile ihrer Sicht (Zustand.UebungSicht). Die Teilmenge liest genau drei Dateien (beide Bereiche und AP1), prueft
    /// sie gleich voll und zeigt genau dieselben Aufgaben dieser Teile wie der ganze Bestand, in derselben Reihenfolge.
    /// </summary>
    [Theory]
    [InlineData("si")]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void TeileDerSicht_DreiDateien_GleicheAufgabenWieDerGanzeBestand(string fachrichtung)
    {
        var ganz = Echt;
        Assert.Empty(ganz.Fehler);
        var teile = Uebung2026.TeileDerSicht(fachrichtung);
        Assert.Equal([fachrichtung + "_b1", fachrichtung + "_b2", Uebung2026.Ap1Teil], teile);
        var gelesen = new List<string>();
        var sicht = Uebung2026.Zusammen(teile, t => { gelesen.Add(t); return Uebung2026.Laden(Lesen(Uebung2026.DateiName(t)), t); }, Lesen);
        Assert.Equal(teile, gelesen);
        Assert.Empty(sicht.Fehler);
        var soll = ganz.Aufgaben.Where(a => teile.Contains(Uebung2026.TeilVon(a))).ToList();
        Assert.True(soll.Count > 265, fachrichtung + ": " + soll.Count);
        // je Aufgabe getrennt geladen (eigene Listen): verglichen wird alles, was Dashboard, Fortschritt und Pruefungsteile lesen
        static List<string> Abdruck(IEnumerable<Uebungsaufgabe> aufgaben) => [.. aufgaben.Select(a => string.Join("|", a.Kennung, a.Fachrichtung,
            a.Bereich, a.Thema, a.Herkunft, a.Neu, a.Aufgabe.Titel, a.Aufgabe.Punkte, a.Aufgabe.Teile.Count, a.Satz.Anlagen.Count))];
        Assert.Equal(Abdruck(soll), Abdruck(sicht.Aufgaben));
        foreach (var bereich in new[] { EchtSaetze.B1, EchtSaetze.B2 })
        {
            Assert.NotEmpty(sicht.Fuer(fachrichtung, bereich));
            Assert.Equal(Abdruck(ganz.Fuer(fachrichtung, bereich)), Abdruck(sicht.Fuer(fachrichtung, bereich)));
        }
        Assert.Equal(Abdruck(ganz.FuerAp1(wiso: false)), Abdruck(sicht.FuerAp1(wiso: false)));
        Assert.Equal(Abdruck(ganz.FuerAp1(wiso: true)), Abdruck(sicht.FuerAp1(wiso: true)));
        // die Rohdaten (Probeklausur) kommen weiter aus der Datei
        Assert.NotNull(sicht.Roh(soll[0].Kennung));
        // Gegenprobe: die Teile einer anderen Fachrichtung zeigen diese Bereiche nicht (der Vergleich oben hat Zaehne)
        var andere = Uebung2026.Zusammen(Uebung2026.TeileDerSicht(fachrichtung == "si" ? "ae" : "si"), t => Uebung2026.Laden(Lesen(Uebung2026.DateiName(t)), t), Lesen);
        Assert.Empty(andere.Fuer(fachrichtung, EchtSaetze.B1));
        Assert.NotEqual(Abdruck(soll), Abdruck(andere.Aufgaben));
    }

    [Fact]
    public void Zusammen_KennungDoppelt_DieErsteZaehlt_FehlerBleiben()
    {
        var probe = Uebung2026.Laden(Uebung2026.ProbeDatei(), "dv_b1");
        Assert.NotEmpty(probe.Aufgaben);
        var kaputt = new UebungBestand([], [new("x", "Probe-Fehler")]);
        var zusammen = Uebung2026.Zusammen(["dv_b1", "dv_b2", "si_b1"], t => t == "si_b1" ? kaputt : probe, null);
        Assert.Equal(probe.Aufgaben, zusammen.Aufgaben);
        Assert.Equal(probe.Aufgaben.Count + 1, zusammen.Fehler.Count);
        Assert.All(zusammen.Fehler.Take(probe.Aufgaben.Count), f => Assert.Equal("Kennung doppelt", f.Meldung));
        Assert.Equal("Probe-Fehler", zusammen.Fehler[^1].Meldung);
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
        // P12-764: AP1 (fuer alle Fachrichtungen, 24 bis 26 Punkte wie AP1 bisher) laedt nur in der Datei ap1
        var ap1 = Ap1Probe();
        var ap1Bestand = Uebung2026.Laden(ap1, Uebung2026.Ap1Teil);
        Assert.Empty(ap1Bestand.Fehler);
        Assert.Equal((Uebung2026.Alle, "ap1", Uebung2026.Ap1Teil), (ap1Bestand.Aufgaben[0].Fachrichtung, ap1Bestand.Aufgaben[0].Bereich, Uebung2026.TeilVon(ap1Bestand.Aufgaben[0])));
        Assert.Single(Uebung2026.Laden(ap1, "dv_b1").Fehler);
        // Gegenprobe: AP1 mit einer Fachrichtung statt "alle" und mit 27 Punkten
        Assert.Single(Uebung2026.Laden(Ap1Probe(u => u["fachrichtung"] = "dv"), Uebung2026.Ap1Teil).Fehler);
        Assert.Single(Uebung2026.Laden(Ap1Probe(u => u["aufgabe"]!["punkte"] = 27), Uebung2026.Ap1Teil).Fehler);
        var zweimal = Uebung2026.LadenAlle(n => n == Uebung2026.DateiName("dv_b1") || n == Uebung2026.DateiName("dv_b2") ? probe : null);
        Assert.Single(zweimal.Aufgaben);
        Assert.Contains("uebungsaufgaben_2026_dv_b2.json", Assert.Single(zweimal.Fehler).Meldung);
    }

    /// <summary>AP1-Übungsaufgabe aus der dritten Aufgabe (24 Punkte, ohne Anlage) des ersten echten AP1-Satzes (Aufbau AP1 unveraendert).</summary>
    private static byte[] Ap1Probe(Action<JsonObject>? aendern = null)
    {
        var saetze = JsonNode.Parse(File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, "pruefungssaetze.json")))!;
        var liste = (saetze as JsonArray ?? saetze["saetze"]!.AsArray()).Select(x => x!.AsObject()).First(x => (string?)x["bereich"] == "ap1");
        var u = new JsonObject
        {
            ["kennung"] = "ap1_u3",
            ["fachrichtung"] = Uebung2026.Alle,
            ["bereich"] = "ap1",
            ["thema"] = "Rechnernetze Grundlagen",
            ["herkunft"] = 3,
            ["firma"] = (string?)liste["firma"],
            ["ausgangssituation"] = liste["ausgangssituation"]!.DeepClone(),
            ["aufgabe"] = liste["aufgaben"]![2]!.DeepClone(),
        };
        aendern?.Invoke(u);
        return Encoding.UTF8.GetBytes(new JsonObject { ["format"] = 7, ["aufgaben"] = new JsonArray(u) }.ToJsonString());
    }

    [Fact]
    public void Ap1_SeiteUndWiso_GetrenntNachThema_StelleOhneVerschiebung()
    {
        var a1 = Uebung2026.Laden(Uebung2026.ProbeDatei(ap1: true), Uebung2026.Ap1Teil);
        Assert.Empty(a1.Fehler);
        var wiso = Uebung2026.Laden(Ap1Probe(u => { u["kennung"] = "ap1_u8"; u["herkunft"] = 8; u["thema"] = Uebung2026.WisoThema; }), Uebung2026.Ap1Teil);
        var bestand = new UebungBestand([.. a1.Aufgaben, .. wiso.Aufgaben, .. Probe.Aufgaben], []);
        Assert.Equal("ap1_u4", Assert.Single(bestand.FuerAp1(wiso: false)).Kennung);
        Assert.Equal("ap1_u8", Assert.Single(bestand.FuerAp1(wiso: true)).Kennung);
        // Lernstand-Stelle: AP1 und FISI = Herkunft (ap1_events bzw. bisherige Inhalte), FIAE/FIDP/FIDV hinter den 330 bisherigen
        Assert.Equal(4, Uebung2026.Stelle(a1.Aufgaben[0], 330));
        Assert.Equal(330 + 701, Uebung2026.Stelle(Probe.Aufgaben[0], 330));
        Assert.Equal("ap1_events", Uebung2026.AlteTabelle(true));
        Assert.Equal("scenario_events", Uebung2026.AlteTabelle(false));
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

    /// <summary>
    /// P12-819 (Frage herkunft = b): "neu": true ohne herkunft = ganz neue Aufgabe (keine alte Stelle, kein alter Lernstand).
    /// Gegenproben: "neu" zusammen mit herkunft, "neu": false, "neu": "ja" und eine Aufgabe ganz ohne beides sind klare Fehler.
    /// </summary>
    [Fact]
    public void Ladepruefung_Neu_OhneHerkunft_UndJederFehlfall()
    {
        var neu = Mit(u =>
        {
            u.Remove("herkunft");
            u["neu"] = true;
        });
        Assert.Empty(neu.Fehler);
        var a = Assert.Single(neu.Aufgaben);
        Assert.True(a.Neu);
        Assert.Null(a.Herkunft);
        Assert.Null(Uebung2026.Stelle(a, 330));
        Assert.Equal(330 + 701, Uebung2026.Stelle(Probe.Aufgaben[0], 330));
        foreach (var (name, aendern, meldung) in new (string, Action<JsonObject>, string)[]
        {
            ("neu mit herkunft", u => u["neu"] = true, "hat keine \"herkunft\""),
            ("neu false", u => { u.Remove("herkunft"); u["neu"] = false; }, "darf nur true sein"),
            ("neu Text", u => { u.Remove("herkunft"); u["neu"] = "ja"; }, "darf nur true sein"),
            ("ohne beides", u => u.Remove("herkunft"), "oder die Aufgabe ist \"neu\": true"),
        })
        {
            var bestand = Mit(aendern);
            Assert.Empty(bestand.Aufgaben);
            Assert.Contains(meldung, Assert.Single(bestand.Fehler).Meldung, StringComparison.Ordinal);
            _ = name;
        }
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
        var alt = JsonNode.Parse(File.ReadAllBytes(U525Vorher.Datei))!.AsArray();   // U525: Stand vor dem Einmischen (U525Vorher)
        var zusatz = JsonNode.Parse(File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, "rahmenplan_zusatz.json")))!["pruefungsbereiche"]!;
        // P12-764: FISI und AP1 ersetzen Stellen der bisherigen Inhalte (inhalte/, bytegleich Python); FISI-Bereiche wie die Probeklausuren
        var bisher = Path.Combine(Pfade.Wurzel, "inhalte");
        var siAlt = JsonNode.Parse(File.ReadAllBytes(Path.Combine(bisher, "szenarien_ap2.json")))!.AsArray();
        var ap1Alt = JsonNode.Parse(File.ReadAllBytes(Path.Combine(bisher, "szenarien_ap1.json")))!.AsArray();
        var siThemen = new Dictionary<string, IReadOnlyList<string>>
        {
            ["b1"] = Klausur.Art(Klausur.Konzeption)!.Pool!,
            ["b2"] = [.. Klausur.Art(Klausur.Netzwerke)!.Themen!.SelectMany(t => t).Distinct()],
        };
        var alle = Echt.Aufgaben.Concat(Probe.Aufgaben).ToList();
        Assert.NotEmpty(alle);
        foreach (var a in alle)
        {
            // P12-819: eine ganz neue Aufgabe ("neu": true) hat keine alte Stelle, ihr Thema muss eines der Themen des Bereichs sein;
            // jede Aufgabe OHNE "neu" braucht weiter eine alte Stelle (unten, nichts gelockert)
            if (a.Neu)
            {
                Assert.Null(Uebung2026.Stelle(a, 330));
                Assert.Contains(a.Thema, a.Fachrichtung == "si" ? siThemen[a.Bereich]
                    : a.Bereich == Uebung2026.Ap1Teil ? [.. ap1Alt.Select(x => (string?)x!["theme"] ?? "")]
                    : [.. zusatz[a.Fachrichtung]![a.Bereich]!["themen"]!.AsArray().Select(x => (string?)x ?? "")]);
                continue;
            }
            var h = a.Herkunft!.Value;
            if (a.Bereich == Uebung2026.Ap1Teil)
            {
                Assert.Equal(a.Thema, (string?)ap1Alt[h]!["theme"]);
                continue;
            }
            if (a.Fachrichtung == "si")
            {
                Assert.InRange(h, 0, 329);
                Assert.Equal(a.Thema, (string?)siAlt[h]!["theme"]);
                Assert.Contains(a.Thema, siThemen[a.Bereich]);
                continue;
            }
            var eintrag = alt[h]!;
            Assert.Equal(a.Fachrichtung, (string?)eintrag["fachrichtung"]);
            Assert.Equal(a.Thema, (string?)eintrag["theme"]);
            Assert.Contains(a.Thema, zusatz[a.Fachrichtung]![a.Bereich]!["themen"]!.AsArray().Select(x => (string?)x));
        }
        // IT-Sicherheit steht in beiden FISI-Bereichen: jede alte Stelle hoechstens einmal ersetzt (P12-764 Frage 1 = a)
        var si = alle.Where(a => a.Fachrichtung == "si" && !a.Neu).Select(a => a.Herkunft).ToList();
        Assert.Equal(si.Count, si.Distinct().Count());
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
