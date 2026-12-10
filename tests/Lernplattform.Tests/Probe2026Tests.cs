using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Fortschritt;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Microsoft.Data.Sqlite;

namespace Lernplattform.Tests;

/// <summary>
/// U525 (Weisung P12-802, Nico 10.12.2026 19:05 MEZ „Ja, so bauen“, Entwurf U525-15): Probeklausur aus den Übungsaufgaben 2026.
/// Abnahmesaetze (Meldung U525-15), je mit Gegenprobe:
/// (1) je Thema eine Übungsaufgabe per Zufall, die der letzten Probeklausur desselben Bereichs gemieden, solange das Thema andere hat;
/// (2) Ablauf, Uhr, Anlagen, Abgabe und Selbstbewertung wie im echten Format (ein zusammengesetzter Satz im Ablauf der Pruefung);
/// (3) eigene Art probe_2026 ohne Note, nicht im Gesamtergebnis, jede Aufgabe zaehlt als bearbeitete Übung (DEIN STAND, Dashboard);
/// (4) ohne Übungen (oder solange der Teil noch alte zeigt) ausgegraut; (5) Minuten des Bereichs, Aufgaben = Themen mit Übungen.
/// </summary>
public class Probe2026Tests
{
    private const string Fr = "dv";

    /// <summary>Sechs Übungsaufgaben DV Bereich 1 aus der Probe DV-1: Themen A (701, 702), B (703, zwei Anlagen), C (704, Ersatzwert), D (705, 706).</summary>
    private static byte[] Datei()
    {
        var json = (JsonObject)JsonNode.Parse(Uebung2026.ProbeDatei())!;
        var vorlage = (JsonObject)json["aufgaben"]![0]!;
        var liste = new JsonArray();
        foreach (var (n, thema) in new[] { (701, "A"), (702, "A"), (703, "B"), (704, "C"), (705, "D"), (706, "D") })
        {
            var u = vorlage.DeepClone().AsObject();
            u["kennung"] = "dv_b1_u" + n.ToString(CultureInfo.InvariantCulture);
            u["herkunft"] = n;
            u["thema"] = "Thema " + thema;
            u["firma"] = "Firma " + n.ToString(CultureInfo.InvariantCulture);
            if (n == 703)
            {
                var zweite = u["anlagen"]![0]!.DeepClone().AsObject();
                zweite["nr"] = "2";
                zweite["titel"] = "Zweite Messreihe";
                ((JsonArray)u["anlagen"]!).Add(zweite);
                var b = (JsonObject)u["aufgabe"]!["teile"]![3]!;
                b["anlagen"] = new JsonArray("2");
                b["text"] = new JsonArray("Bewerten Sie die Werte von LT102 und LT103 (Anlage 2). Ergänzen Sie die Tabelle; vergleichen Sie Anlagen 1 und 2.");
            }
            if (n == 704)
            {
                var c = (JsonObject)u["aufgabe"]!["teile"]![4]!;
                c["ersatzwert"] = new JsonObject { ["bezug"] = "1aa", ["text"] = "Falls Sie keinen Füllstand berechnet haben, rechnen Sie mit 3,00 m." };
                c["antwort"]!["ersatz_ergebnis"] = 2.0;
            }
            liste.Add(u);
        }
        json["aufgaben"] = liste;
        return Encoding.UTF8.GetBytes(json.ToJsonString());
    }

    private static readonly UebungBestand Bestand = Uebung2026.Laden(Datei());

    private static readonly EchtZeitfrage Zeitfrage = new("Wie sind Sie mit der Zeit ausgekommen?", ["gut", "knapp"]);

    private static Uebungsaufgabe A(int n) => Bestand.Aufgabe("dv_b1_u" + n.ToString(CultureInfo.InvariantCulture))!;

    private static string Kennung(params int[] n) => Probe2026.Kennung(Fr, EchtSaetze.B1, n.Select(A));

    [Fact]
    public void Testdaten_LadenOhneFehler()
    {
        Assert.Empty(Bestand.Fehler);
        Assert.Equal(6, Bestand.Aufgaben.Count);
        // Gegenprobe Ersatzwert: Bezug auf einen spaeteren Teil wird abgewiesen (die Testdaten pruefen also wirklich)
        var json = (JsonObject)JsonNode.Parse(Datei())!;
        json["aufgaben"]![3]!["aufgabe"]!["teile"]![4]!["ersatzwert"]!["bezug"] = "1d";
        Assert.Single(Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString())).Fehler);
    }

    // -- (1) Ziehen -----------------------------------------------------------------------------------

    [Fact]
    public void A1_Ziehen_JeThemaEine_PerZufall_OhneDirekteWiederholung()
    {
        var pool = Bestand.Fuer(Fr, EchtSaetze.B1);
        var leer = new HashSet<string>(StringComparer.Ordinal);
        var gezogen = Probe2026.Ziehen(pool, leer, new Random(1));
        Assert.Equal(["Thema A", "Thema B", "Thema C", "Thema D"], gezogen.Select(a => a.Thema));
        // Zufall: ueber viele Zuege kommt jede Aufgabe von A und D vor
        var alle = Enumerable.Range(0, 60).SelectMany(s => Probe2026.Ziehen(pool, leer, new Random(s))).Select(a => a.Kennung).ToHashSet();
        Assert.Equal(6, alle.Count);
        // ohne direkte Wiederholung: 701 und 705 der letzten Probeklausur kommen nie, solange A und D andere haben; B und C haben nur eine
        var zuletzt = new HashSet<string>(["dv_b1_u701", "dv_b1_u703", "dv_b1_u704", "dv_b1_u705"], StringComparer.Ordinal);
        foreach (var s in Enumerable.Range(0, 60))
        {
            Assert.Equal(["dv_b1_u702", "dv_b1_u703", "dv_b1_u704", "dv_b1_u706"], Probe2026.Ziehen(pool, zuletzt, new Random(s)).Select(a => a.Kennung));
        }
        // Gegenprobe: ohne Meiden kommen 701 und 705 vor
        Assert.Contains("dv_b1_u701", alle);
        Assert.Contains("dv_b1_u705", alle);
    }

    private static KlausurEintrag Eintrag(string art, string fr, string rolle, params string[] kennungen) => new("2026-12-10 10:00:00", art, 50, "",
        new JsonObject { [Probe2026.Schluessel] = new JsonObject { ["fachrichtung"] = fr, ["rolle"] = rolle, ["hoechst"] = 100,
            ["aufgaben"] = new JsonArray([.. kennungen.Select(k => (JsonNode)new JsonObject { ["kennung"] = k, ["erreicht"] = 10, ["hoechst"] = 25 })]) } }, null);

    [Fact]
    public void A1_Zuletzt_NeuesteProbeklausurDesselbenBereichs()
    {
        // Verlauf neueste zuerst: b2, dann b1 (702, 706), dann aelter b1 (701); dazu eine Pruefung im echten Format mit gleichen Daten
        var verlauf = new List<KlausurEintrag>
        {
            Eintrag("echt_konzeption", Fr, EchtSaetze.B1, "dv_b1_u705"),
            Eintrag(Probe2026.Art, Fr, EchtSaetze.B2, "dv_b2_u1"),
            Eintrag(Probe2026.Art, Fr, EchtSaetze.B1, "dv_b1_u702", "dv_b1_u706"),
            Eintrag(Probe2026.Art, Fr, EchtSaetze.B1, "dv_b1_u701"),
            Eintrag(Probe2026.Art, "si", EchtSaetze.Ap1, "ap1_u3"),
        };
        Assert.Equal(["dv_b1_u702", "dv_b1_u706"], Probe2026.Zuletzt(verlauf, Fr, EchtSaetze.B1).Order());
        Assert.Equal(["dv_b2_u1"], Probe2026.Zuletzt(verlauf, Fr, EchtSaetze.B2));
        // Gegenproben: andere Fachrichtung hat keine; AP1 gilt fuer alle Fachrichtungen
        Assert.Empty(Probe2026.Zuletzt(verlauf, "ae", EchtSaetze.B1));
        Assert.Equal(["ap1_u3"], Probe2026.Zuletzt(verlauf, Fr, EchtSaetze.Ap1));
    }

    // -- (2) Satz -------------------------------------------------------------------------------------

    [Fact]
    public void A2_Bauen_EinSatz_AnlagenFortlaufend_VerweiseMit_ErsatzbezugJeAufgabe()
    {
        var satz = Probe2026.Bauen(Kennung(701, 703, 704, 705), Bestand, Zeitfrage)!;
        Assert.NotNull(satz);
        Assert.Equal(4, satz.Aufgaben.Count);
        Assert.Equal(["1", "2", "3", "4", "5"], satz.Anlagen.Select(a => a.Nr));
        Assert.Equal("Zweite Messreihe", satz.Anlage("3")!.Titel);
        // Aufgabe 2 (703): Anlagen 1 und 2 heissen jetzt 2 und 3, in den Verweisen und im Text
        var a2 = satz.Aufgaben[1];
        Assert.Equal(["3"], a2.Teile.Single(t => t.Nr == "b").Anlagen);
        Assert.Equal(["2"], a2.Teile.Single(t => t.Nr == "aa").Anlagen);
        Assert.Contains("(Anlage 3)", a2.Teile.Single(t => t.Nr == "b").Text[0], StringComparison.Ordinal);
        Assert.Contains("Anlagen 2 und 3", a2.Teile.Single(t => t.Nr == "b").Text[0], StringComparison.Ordinal);
        Assert.Contains("(Anlage 2)", a2.Einleitung[0], StringComparison.Ordinal);
        // Aufgabe 1 bleibt, Aufgabe 3 und 4 zeigen auf ihre eigene Anlage
        Assert.Equal(["1"], satz.Aufgaben[0].Teile[0].Anlagen);
        Assert.Equal(["4"], satz.Aufgaben[2].Teile[0].Anlagen);
        Assert.Equal(["5"], satz.Aufgaben[3].Teile[0].Anlagen);
        // Ersatzwert von 704 (Aufgabe 3) bezieht sich auf 3aa, nicht auf 1aa
        Assert.Equal("3aa", satz.Aufgaben[2].Teile.Single(t => t.Nr == "c").ErsatzBezug);
        // Minuten des Bereichs, Zeitfrage, Firmen und Ausgangssituation je Aufgabe
        Assert.Equal(Fachrichtung.Nach(Fr).Bereich(EchtSaetze.B1).Minuten, satz.Minuten);
        Assert.Equal(90, satz.Minuten);
        Assert.Same(Zeitfrage, satz.Zeitfrage);
        Assert.Equal("Aufgabe 1 · Firma 701", satz.Ausgangssituation[0]);
        Assert.Contains("Aufgabe 4 · Firma 705", satz.Ausgangssituation);
        Assert.Equal(["Thema A", "Thema B", "Thema C", "Thema D"], satz.Themen);
        Assert.Equal(satz.Aufgaben.Sum(a => a.Punkte), satz.Aufgaben.Select((_, i) => A(new[] { 701, 703, 704, 705 }[i]).Aufgabe.Punkte).Sum());
        // Gegenprobe: die Übungsaufgabe selbst bleibt unveraendert (eigene Nummern, Bezug 1aa)
        Assert.Equal(["1", "2"], A(703).Satz.Anlagen.Select(a => a.Nr));
        Assert.Equal("1aa", A(704).Aufgabe.Teile.Single(t => t.Nr == "c").ErsatzBezug);
        Assert.Contains("(Anlage 2)", A(703).Aufgabe.Teile.Single(t => t.Nr == "b").Text[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Anlage 1 zeigt", "Anlage 4 zeigt")]
    [InlineData("Zeile 3 der Anlage 2", "Zeile 3 der Anlage 5")]
    [InlineData("Anlagen 1 und 2", "Anlagen 4 und 5")]
    [InlineData("Anlage 1, 2 Zeilen", "Anlage 4, 2 Zeilen")]     // nur die Nummer der Anlage, nie andere Zahlen
    [InlineData("in der Anlage ist 1 Wert", "in der Anlage ist 1 Wert")]
    [InlineData("Anlage 7", "Anlage 7")]                          // unbekannte Nummer bleibt
    public void A2_TextVerweise(string vorher, string nachher) =>
        Assert.Equal(nachher, Probe2026.Ersetzen(vorher, new Dictionary<string, string> { ["1"] = "4", ["2"] = "5" }));

    [Fact]
    public void A2_Bauen_FehlendeAufgabe_UngueltigeKennung_Null()
    {
        Assert.NotNull(Probe2026.Bauen(Kennung(701), Bestand, Zeitfrage));
        Assert.Null(Probe2026.Bauen(Kennung(701) + "+dv_b1_u999", Bestand, Zeitfrage));
        Assert.Null(Probe2026.Bauen("probe_2026:dv:b3:dv_b1_u701", Bestand, Zeitfrage));
        Assert.Null(Probe2026.Bauen("probe_2026:dv:b1:dv_b1_u701+dv_b1_u701", Bestand, Zeitfrage));
        Assert.Null(Probe2026.Bauen("dv_b1_u701", Bestand, Zeitfrage));
        // ohne Quelle (Rohdaten) kein Satz, nie ein halber
        Assert.Null(Probe2026.Bauen(Kennung(701), Bestand with { Quelle = null }, Zeitfrage));
        var lauf = Probe2026.Lesen(Kennung(701, 702))!;
        Assert.Equal((Fr, EchtSaetze.B1), (lauf.Fachrichtung, lauf.Rolle));
        Assert.Equal(["dv_b1_u701", "dv_b1_u702"], lauf.Kennungen);
    }

    private sealed class Geraet : IDisposable
    {
        private readonly TempOrdner _ordner = new();

        public JsonObject Werte { get; private set; } = [];

        public DateTimeOffset Jetzt { get; set; } = DateTimeOffset.Parse("2026-12-10T10:00:00Z", CultureInfo.InvariantCulture);

        public Lernstand Lernstand { get; }

        public LernstandSchreiber Schreiber { get; }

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

        public EchtAblauf Pruefung(EchtSatz satz) => new(() => new EchtBestand([satz], []), new EchtAblage(() => Werte.DeepClone().AsObject(), Aendern),
            () => Schreiber, () => Jetzt, KlausurTests.Berlin);

        public EchtAblage UebungAblage() => new(() => Werte.DeepClone().AsObject(), Aendern, Uebung2026.Ablage);

        public void Dispose() => _ordner.Dispose();
    }

    [Fact]
    public void A2_A3_Ablauf_WiePruefung_UhrGibtAb_OhneNote_JedeAufgabeZaehltAlsUebung()
    {
        using var g = new Geraet();
        var satz = Probe2026.Bauen(Kennung(701, 703, 704, 705), Bestand, Zeitfrage)!;
        var a = g.Pruefung(satz);
        Assert.Equal(EchtAnsicht.Lauf, a.Starten(satz, Probe2026.Art).Ansicht);
        // Ablage der Pruefung (wie das echte Format), nicht die der Übung
        Assert.True(g.Werte.ContainsKey(EchtAblage.Schluessel));
        Assert.Null(g.UebungAblage().Laden());
        Assert.True(a.Festhalten([(EchtBewertung.Feld(1, "aa", EchtBewertung.Ergebnis), "3,00"), (EchtBewertung.Feld(2, "ab", EchtBewertung.Ergebnis), "4,80")]));
        // Uhr: nach 89 Minuten laeuft sie noch, nach 91 Minuten ist von selbst abgegeben (Gegenprobe zur Übung ohne Uhr)
        g.Jetzt = g.Jetzt.AddMinutes(89);
        Assert.Equal(EchtAnsicht.Lauf, g.Pruefung(satz).Zeigen().Ansicht);
        g.Jetzt = g.Jetzt.AddMinutes(2);
        var b = g.Pruefung(satz);
        var schritt = b.Zeigen();
        Assert.Equal(EchtAnsicht.Bewertung, schritt.Ansicht);
        Assert.Equal(PruefungTexte.ZeitOffen, schritt.Hinweis);
        var hoechst = satz.Aufgaben.Sum(x => x.Punkte);
        Assert.Equal(Beschriftungen.Einsetzen(EchtTexte.ZwischenstandUebung, 2, hoechst), b.Zwischenstand());
        Assert.Equal(EchtAnsicht.Ergebnis, b.Abschliessen().Ansicht);
        Assert.Equal("", b.Ergebnis!.Note);
        Assert.Equal(2, b.Ergebnis.Punkte);       // je richtiges Ergebnis 1 Punkt (aa in Aufgabe 1, ab in Aufgabe 2)
        Assert.False(g.Werte.ContainsKey(EchtAblage.Schluessel));
        // (3) im Verlauf als eigene Art, nie im Gesamtergebnis, keine alte Form
        var eintrag = Assert.Single(Gesamtstand.Verlauf(g.Lernstand));
        Assert.Equal(Probe2026.Art, eintrag.Art);
        Assert.Equal("", eintrag.Note);
        Assert.Empty(EchtArten.Gesamt([eintrag]));
        Assert.False(EchtArten.AlteForm(eintrag));
        Assert.True(EchtArten.AlteForm(eintrag with { Art = "konzeption" }));      // Gegenprobe: alte Form bleibt alte Form
        Assert.Equal((Fachrichtung.Nach(Fr).Bereich(EchtSaetze.B1).Name, hoechst), (Probe2026.Angaben(eintrag.Daten)!.Value.Bereich.Name, Probe2026.Angaben(eintrag.Daten)!.Value.Hoechst));
        var kachel = Gesamtstand.Kachel(Fachrichtung.Nach(Fr), EchtArten.Gesamt(Gesamtstand.Verlauf(g.Lernstand)), null);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(Gesamtstand.Kachel(Fachrichtung.Nach(Fr), [], null)), System.Text.Json.JsonSerializer.Serialize(kachel));
        var zeile = Assert.Single(Auswertung.Lesen(g.Pfad).Pruefungen);
        Assert.Equal((Pruefungsteile.ProbeklausurZeile, ""), (zeile.Name, zeile.Note));
        // jede Aufgabe zaehlt als bearbeitete Übung (DEIN STAND) mit ihren Punkten
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(g.Lernstand));
        Assert.Equal(["dv_b1_u701", "dv_b1_u703", "dv_b1_u704", "dv_b1_u705"], letzte.Keys.Order());
        Assert.Equal(new UebungErgebnis(1, A(701).Aufgabe.Punkte, eintrag.Zeit), letzte["dv_b1_u701"]);
        Assert.Equal(new UebungErgebnis(1, A(703).Aufgabe.Punkte, eintrag.Zeit), letzte["dv_b1_u703"]);
        Assert.Equal(4, Uebung2026.Stand(Bestand.Fuer(Fr, EchtSaetze.B1), letzte, 0).Bearbeitet);
    }

    [Fact]
    public void A3_Letzte_NurProbeklausur_GegenprobeFremdeArt_NeuesteZaehlt()
    {
        var probe = Eintrag(Probe2026.Art, Fr, EchtSaetze.B1, "dv_b1_u701");
        Assert.Equal(new UebungErgebnis(10, 25, probe.Zeit), Uebung2026.Letzte([probe])["dv_b1_u701"]);
        Assert.Empty(Uebung2026.Letzte([probe with { Art = "echt_konzeption" }]));
        // eine neuere Übung derselben Aufgabe zaehlt vor der aelteren Probeklausur
        var uebung = new KlausurEintrag("2026-12-11 10:00:00", Uebung2026.Art, 20, "", new JsonObject
        {
            ["satz"] = "dv_b1_u701", ["themen"] = new JsonObject { ["x"] = new JsonArray(20, 24) },
        }, null);
        Assert.Equal(20, Uebung2026.Letzte([uebung, probe])["dv_b1_u701"].Erreicht);
        Assert.Equal(10, Uebung2026.Letzte([probe, uebung])["dv_b1_u701"].Erreicht);
    }

    private static Uebungsaufgabe U(string kennung, string fr, string bereich, string thema) => new(kennung, fr, bereich, thema, 1, null!);

    [Fact]
    public void A3_Dashboard_AufgabenDerProbeklausurZaehlen_GegenprobeAndereArt()
    {
        var bestand = new UebungBestand([U("ap1a", Uebung2026.Alle, Uebung2026.Ap1Teil, "Projektplanung"),
            U("ap1b", Uebung2026.Alle, Uebung2026.Ap1Teil, "Wirtschafts- und Sozialkunde")], []);
        (long, int) Ap1(string art)
        {
            using var ordner = new TempOrdner();
            var pfad = Path.Combine(ordner.Pfad, "voll.db");
            File.Copy(Pfade.Vergleich("testdaten.db"), pfad);
            using (var v = new SqliteConnection("Data Source=" + pfad + ";Pooling=False"))
            {
                v.Open();
                using var b = v.CreateCommand();
                b.CommandText = "INSERT INTO pruefungen (timestamp, art, punkte, note, dauer, daten) VALUES ('2026-10-19T10:00:00', $a, 9, '', 0, $d)";
                b.Parameters.AddWithValue("$a", art);
                b.Parameters.AddWithValue("$d", Eintrag(art, "si", EchtSaetze.Ap1, "ap1a").Daten!.ToJsonString());
                b.ExecuteNonQuery();
            }
            var inhalte = Lerninhalte.Laden(Pfade.Inhalte);
            var w = DashboardWerte.Lesen(pfad, new DateOnly(2026, 10, 20), new DashboardInhalte(inhalte,
                File.ReadAllBytes(Path.Combine(inhalte.Ordner, "spiel", "balancing.json")), bestand), Einstellungen.Ziel(new JsonObject()), null,
                Path.Combine(ordner.Pfad, "fehler.log"));
            return (w.Kennzahlen[2].Wert, w.Kennzahlen[2].Gesamt);
        }
        Assert.Equal((1L, 2), Ap1(Probe2026.Art));
        Assert.Equal((0L, 2), Ap1("echt_ap1"));
    }

    // -- (4) und (5) ------------------------------------------------------------------------------------

    [Fact]
    public void A4_A5_Pool_ErstWennTeilDieNeuenZeigt_AufgabenGleichThemen()
    {
        var uebungen = Bestand.Fuer(Fr, EchtSaetze.B1);
        Assert.Equal(6, Probe2026.Pool(uebungen, 0).Count);
        Assert.Equal(4, Probe2026.Themen(Probe2026.Pool(uebungen, 0)).Count);
        Assert.True(Probe2026.Startbar(Probe2026.Pool(uebungen, 0)));
        // Gegenproben: der Teil zeigt noch alte Übungsaufgaben, oder es gibt keine -> ausgegraut, 0 Aufgaben
        Assert.Empty(Probe2026.Pool(uebungen, 175));
        Assert.False(Probe2026.Startbar(Probe2026.Pool(uebungen, 175)));
        Assert.False(Probe2026.Startbar(Probe2026.Pool([], 0)));
        Assert.Empty(Probe2026.Themen([]));
        // Start-Test-Probe zeigt sie auch neben den alten (wie die Übungsaufgaben selbst)
        Assert.Equal(6, Probe2026.Pool(uebungen, 175, probe: true).Count);
    }

    private static byte[]? LernenLesen(string name) =>
        File.Exists(Path.Combine(EchtTestDatei.Ordner, name + ".json")) ? File.ReadAllBytes(Path.Combine(EchtTestDatei.Ordner, name + ".json")) : null;

    private static readonly Regex Verweis = new(@"\bAnlagen?\s+([0-9]+)(?:\s+(?:und|bis|oder|sowie)\s+([0-9]+))*", RegexOptions.CultureInvariant);

    /// <summary>
    /// Echte Dateien (alle neun Teile): jede Übungsaufgabe laesst sich als zweite Aufgabe einer Probeklausur zusammensetzen; jeder Verweis
    /// auf eine Anlage (Teilaufgabe, Text, Loesung, Hinweise) zeigt danach nur auf Anlagen derselben Aufgabe (Gegenprobe: ohne
    /// Umschreiben zeigte „Anlage 1“ der zweiten Aufgabe auf die Anlage der ersten). Zahl der Aufgaben je Bereich
    /// je Bereich (FIAE b1/b2 je 4, FISI b1 7 - U525-15 nannte 5 nach den alten Szenarien, U-SI1 hat zwei Themen mehr -, b2 3, AP1 4),
    /// sobald der Teil Übungsaufgaben hat.
    /// </summary>
    [Fact]
    public void EchteDateien_JedeAufgabeZusammensetzbar_VerweiseInDerEigenenAufgabe_ZahlDerThemen()
    {
        var echt = Uebung2026.LadenAlle(LernenLesen);
        Assert.Empty(echt.Fehler);
        foreach (var teil in Uebung2026.Teile)
        {
            var aufgaben = echt.Aufgaben.Where(a => Uebung2026.TeilVon(a) == teil).ToList();
            if (aufgaben.Count == 0)
            {
                continue;       // Teil noch ohne Übungsaufgaben (Teil-Thread noch nicht eingemischt)
            }
            var erste = aufgaben.FirstOrDefault(a => a.Satz.Anlagen.Count > 0) ?? aufgaben[0];
            foreach (var u in aufgaben.Where(a => a != erste))
            {
                var rolle = u.Bereich == Uebung2026.Ap1Teil ? EchtSaetze.Ap1 : u.Bereich;
                var satz = Probe2026.Bauen(Probe2026.Kennung(u.Fachrichtung == Uebung2026.Alle ? "si" : u.Fachrichtung, rolle, [erste, u]), echt, Zeitfrage);
                Assert.True(satz is not null, u.Kennung);
                var eigene = satz!.Anlagen.Skip(erste.Satz.Anlagen.Count).Select(a => a.Nr).ToHashSet();
                Assert.Equal(u.Satz.Anlagen.Count, eigene.Count);
                var a2 = satz.Aufgaben[1];
                var alt = u.Satz.Anlagen.Select(a => a.Nr).ToHashSet();
                var texte = a2.Einleitung.Concat(a2.Teile.SelectMany(t => t.Text.Concat(t.Loesung).Concat(t.Hinweise.Select(h => h.Text))
                    .Concat(t.ErsatzText is { } e ? [e] : [])));
                foreach (var t in a2.Teile)
                {
                    Assert.True(t.Anlagen.All(eigene.Contains), u.Kennung + " " + t.Nr);
                    Assert.True(t.ErsatzBezug is null || t.ErsatzBezug.StartsWith('2'), u.Kennung + " " + t.Nr);
                }
                foreach (var text in texte)
                {
                    foreach (Match m in Verweis.Matches(text))
                    {
                        // jede Nummer einer Anlage dieser Aufgabe ist umgeschrieben; andere Zahlen (z. B. „Anlage 6“ = Windenergieanlage 6
                        // in dv_b1_u706, „Anlagen 6 Stunden“ in dpa_b2_u597) bleiben, wie sie sind
                        Assert.True(m.Groups.Values.Skip(1).SelectMany(g => g.Captures).All(c => eigene.Contains(c.Value) || !alt.Contains(c.Value)),
                            u.Kennung + ": " + m.Value);
                    }
                }
            }
        }
        foreach (var (fr, rolle, themen) in new[] { ("ae", "b1", 4), ("ae", "b2", 4), ("si", "b1", 7), ("si", "b2", 3) })
        {
            if (echt.Fuer(fr, rolle) is { Count: > 0 } pool)
            {
                Assert.Equal(themen, Probe2026.Themen(pool).Count);
            }
        }
        if (echt.FuerAp1(wiso: false) is { Count: > 0 } ap1)
        {
            Assert.Equal(4, Probe2026.Themen(ap1).Count);
        }
    }
}
