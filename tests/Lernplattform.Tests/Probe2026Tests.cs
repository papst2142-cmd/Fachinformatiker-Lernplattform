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
/// (1) genau 4 Übungsaufgaben mit zusammen genau 100 Punkten per Zufall (Strukturblatt 2026, P12-812/813), die der letzten
/// Probeklausur desselben Bereichs nachrangig;
/// (2) Ablauf, Uhr, Anlagen, Abgabe und Selbstbewertung wie im echten Format (ein zusammengesetzter Satz im Ablauf der Pruefung);
/// (3) eigene Art probe_2026 ohne Note, nicht im Gesamtergebnis, jede Aufgabe zaehlt als bearbeitete Übung (DEIN STAND, Dashboard);
/// (4) ohne Übungen (oder solange der Teil noch alte zeigt) oder ohne 100er-Kombination ausgegraut; (5) Minuten des Bereichs.
/// </summary>
public class Probe2026Tests
{
    private const string Fr = "dv";

    /// <summary>
    /// Sechs Übungsaufgaben DV Bereich 1 aus der Probe DV-1: Themen A (701 24 P., 702 26 P.), B (703 25 P., zwei Anlagen), C (704 25 P.,
    /// Ersatzwert), D (705 26 P., 706 24 P.).
    /// </summary>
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
            // P12-812: Punkte 24/26 (A), 25 (B), 25 (C), 26/24 (D) -> genau zwei 100er-Kombinationen 701+703+704+705, 702+703+704+706
            var teile = (JsonArray)u["aufgabe"]!["teile"]!;
            if (n is 702 or 705 or 703 or 704)
            {
                var angaben = n is 702 or 705 ? 4 : 3;                    // f (Nennen, 1 Punkt je Angabe): 4 oder 3 statt 2 Angaben
                teile[7]!["angaben"] = angaben;
                teile[7]!["punkte"] = angaben;
                u["aufgabe"]!["punkte"] = 22 + angaben;
            }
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
    public void A1_Ziehen_VierAufgaben_Genau100_PerZufall_OhneDirekteWiederholung()
    {
        var pool = Bestand.Fuer(Fr, EchtSaetze.B1);
        var leer = new HashSet<string>(StringComparer.Ordinal);
        Assert.Equal(2, Probe2026.Kombinationen(pool));
        var gezogen = Probe2026.Ziehen(pool, leer, new Random(1));
        Assert.Equal(["Thema A", "Thema B", "Thema C", "Thema D"], gezogen.Select(a => a.Thema));
        Assert.Equal(100, gezogen.Sum(a => a.Aufgabe.Punkte));
        // Zufall: beide 100er-Kombinationen kommen vor, nie eine andere (701+706 waeren 98, 702+705 waeren 102)
        var zuege = Enumerable.Range(0, 200).Select(s => string.Join("+", Probe2026.Ziehen(pool, leer, new Random(s)).Select(a => a.Herkunft))).ToHashSet();
        Assert.Equal(["701+703+704+705", "702+703+704+706"], zuege.Order());
        // ohne direkte Wiederholung: nach 701/705 kommt immer die andere Kombination
        var zuletzt = new HashSet<string>(["dv_b1_u701", "dv_b1_u703", "dv_b1_u704", "dv_b1_u705"], StringComparer.Ordinal);
        foreach (var s in Enumerable.Range(0, 60))
        {
            Assert.Equal(["dv_b1_u702", "dv_b1_u703", "dv_b1_u704", "dv_b1_u706"], Probe2026.Ziehen(pool, zuletzt, new Random(s)).Select(a => a.Kennung));
        }
        // Gegenprobe: ohne 100er-Kombination (nur die 24er) zieht nichts und ist ausgegraut, nie still weniger oder mehr
        var ohne = pool.Where(a => a.Aufgabe.Punkte != 26).ToList();
        Assert.Equal(0, Probe2026.Kombinationen(ohne));
        Assert.Empty(Probe2026.Ziehen(ohne, leer, new Random(1)));
        Assert.False(Probe2026.Startbar(ohne));
    }

    /// <summary>
    /// P12-812 Abnahmesatz 1: mit 7 Themen 4 verschiedene, die zuletzt gezogenen nachrangig (ueber zwei Laeufe kommt jedes dran); mit 3
    /// Themen ein Thema zweimal, nie dieselbe Aufgabe zweimal. Synthetische Pools (nur Thema und Punkte zaehlen).
    /// </summary>
    [Fact]
    public void A1_Themenwahl_SiebenUndDreiThemen()
    {
        var vorlage = A(701);
        Uebungsaufgabe U(string thema, int nr, int punkte)
        {
            var aufgabe = vorlage.Aufgabe with { Punkte = punkte };
            return vorlage with { Kennung = $"t{thema}{nr}", Thema = thema, Satz = vorlage.Satz with { Aufgaben = [aufgabe] } };
        }
        var sieben = (from th in "ABCDEFG" from nr in Enumerable.Range(0, 4) select U(th.ToString(), nr, 25)).ToList();
        Assert.Equal(35 * 256, Probe2026.Kombinationen(sieben));       // 35 Themenwahlen, je 4^4 Kombinationen
        var leer = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in Enumerable.Range(0, 200))
        {
            var z = Probe2026.Ziehen(sieben, leer, new Random(s));
            Assert.Equal(4, z.Select(a => a.Thema).Distinct().Count());
            Assert.Equal(100, z.Sum(a => a.Aufgabe.Punkte));
            // naechster Lauf: von den 3 anderen Themen fehlt keines
            var danach = Probe2026.Ziehen(sieben, z.Select(a => a.Kennung).ToHashSet(StringComparer.Ordinal), new Random(s + 1000));
            Assert.Equal(7, z.Concat(danach).Select(a => a.Thema).Distinct().Count());
        }
        var drei = (from th in "ABC" from nr in Enumerable.Range(0, 3) select U(th.ToString(), nr, 25)).ToList();
        // je Doppel-Thema 3 Paare * 3 * 3 = 27, drei Doppel-Themen
        Assert.Equal(81, Probe2026.Kombinationen(drei));
        foreach (var s in Enumerable.Range(0, 200))
        {
            var z = Probe2026.Ziehen(drei, leer, new Random(s));
            Assert.Equal(4, z.Count);
            Assert.Equal(4, z.Select(a => a.Kennung).Distinct().Count());
            Assert.Equal(3, z.Select(a => a.Thema).Distinct().Count());
        }
        // Gegenprobe: Thema A nur mit einer Aufgabe -> A kann nicht doppelt, B oder C schon
        var einA = drei.Where(a => a.Thema != "A" || a.Kennung == "tA0").ToList();
        Assert.Equal(2 * 3 * 3, Probe2026.Kombinationen(einA));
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

        public JsonObject Werte { get; set; } = [];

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

    /// <summary>
    /// Nutzertext <see cref="EchtTexte.ProbeEntfernt"/> (P12-811 Punkt 3): fehlt eine Übungsaufgabe der offenen Probeklausur (der Satz
    /// laesst sich nicht mehr bauen und gilt als geloescht), endet sie mit diesem Hinweis, wird nicht gewertet (keine Buchung), fertige
    /// bleiben im Verlauf. Gegenprobe: ein geloeschter Satz im echten Format nennt den alten Hinweis.
    /// </summary>
    [Fact]
    public void A3_ProbeEntfernt_OffeneEndet_NichtGewertet_FertigeBleiben()
    {
        using var g = new Geraet();
        var satz = Probe2026.Bauen(Kennung(701, 703, 704, 705), Bestand, Zeitfrage)!;
        // eine fertige Probeklausur im Verlauf
        var fertig = g.Pruefung(satz);
        fertig.Starten(satz, Probe2026.Art);
        fertig.Abgeben(false);
        fertig.Abschliessen();
        Assert.Single(Gesamtstand.Verlauf(g.Lernstand));
        // eine zweite offen, dann fehlt eine ihrer Aufgaben (Bauen gibt null -> Bestand meldet den Satz als geloescht)
        g.Pruefung(satz).Starten(satz, Probe2026.Art);
        var json = (JsonObject)JsonNode.Parse(Datei())!;
        ((JsonArray)json["aufgaben"]!).RemoveAt(4);                         // dv_b1_u705 gibt es nicht mehr
        var ohne705 = Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Null(Probe2026.Bauen(satz.Kennung, ohne705, Zeitfrage));
        EchtAblauf Ohne(string art) => new(() => new EchtBestand([], []) { Geloescht = new HashSet<(string, int)> { (satz.Kennung, 1) } },
            new EchtAblage(() => g.Werte.DeepClone().AsObject(), aendern => { var neu = g.Werte.DeepClone().AsObject(); aendern(neu); g.Werte = neu; return true; }), () => g.Schreiber, () => g.Jetzt, KlausurTests.Berlin);
        var schritt = Ohne(Probe2026.Art).Zeigen();
        Assert.Equal((EchtAnsicht.Auswahl, EchtTexte.ProbeEntfernt), (schritt.Ansicht, schritt.Hinweis));
        Assert.False(g.Werte.ContainsKey(EchtAblage.Schluessel));          // offene beendet
        Assert.Single(Gesamtstand.Verlauf(g.Lernstand));                   // nicht gewertet, die fertige bleibt
        // Gegenprobe: derselbe Weg im echten Format nennt den Hinweis fuer Saetze
        var echt = g.Pruefung(satz);
        echt.Starten(satz, "echt_konzeption");
        Assert.Equal(EchtTexte.SatzEntfernt, Ohne("echt_konzeption").Zeigen().Hinweis);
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
    /// je Bereich (FIAE b1/b2 je 4, FISI b1 7 - U525-15 nannte 5 nach den alten Szenarien, U-SI1 hat zwei Themen mehr -, b2 3, AP1 5
    /// ohne WiSo - seit dem Einmischen P12-846 mit allen 265 AP1-Aufgaben: Stellen 250-264 bringen ihr Thema „Arbeitsplatz einrichten:
    /// Bedarf, Beschaffung, Übergabe“ mit, vorher 4 bei 160 Aufgaben -), sobald der Teil Übungsaufgaben hat.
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
            Assert.Equal(5, Probe2026.Themen(ap1).Count);
        }
    }

    /// <summary>
    /// P12-812 Abnahmesatz 3 (Strukturblatt 2026: 4 Aufgaben, genau 100 Punkte): echte Dateien, alle Bereiche. Gibt es 100er-Kombinationen,
    /// haben 1 000 Laeufe (fester Samen, mit „zuletzt“ des Laufs davor) je 4 Aufgaben, 100 Punkte, keine Aufgabe doppelt und nie die
    /// direkt davor gezogene Kombination; gibt es keine, zieht der Bereich nichts und ist ausgegraut (Gegenprobe: nie still weniger
    /// oder mehr). Die Zahl je Bereich steht in der Meldung (Ausgabe „PROBE100“).
    /// </summary>
    [Fact]
    public void EchteDateien_JederBereich_VierAufgaben_Genau100Punkte()
    {
        var echt = Uebung2026.LadenAlle(LernenLesen);
        var bereiche = new List<(string Name, IReadOnlyList<Uebungsaufgabe> Pool)> { ("ap1", echt.FuerAp1(wiso: false)) };
        foreach (var fr in new[] { "ae", "dpa", "dv", "si" })
        {
            bereiche.Add((fr + "_b1", echt.Fuer(fr, EchtSaetze.B1)));
            bereiche.Add((fr + "_b2", echt.Fuer(fr, EchtSaetze.B2)));
        }
        foreach (var (name, pool) in bereiche.Where(b => b.Pool.Count > 0))
        {
            var kombinationen = Probe2026.Kombinationen(pool);
            Console.WriteLine($"PROBE100 {name}: {pool.Count} Aufgaben, {Probe2026.Themen(pool).Count} Themen, {kombinationen} Kombinationen");
            var zufall = new Random(812);
            var zuletzt = new HashSet<string>(StringComparer.Ordinal);
            if (kombinationen == 0)
            {
                Assert.False(Probe2026.Startbar(pool), name);
                Assert.Empty(Probe2026.Ziehen(pool, zuletzt, zufall));
                continue;
            }
            Assert.True(Probe2026.Startbar(pool), name);
            for (var i = 0; i < 1000; i++)
            {
                var z = Probe2026.Ziehen(pool, zuletzt, zufall);
                Assert.Equal(Probe2026.AufgabenJeLauf, z.Count);
                Assert.Equal(Probe2026.Summe, z.Sum(a => a.Aufgabe.Punkte));
                Assert.Equal(4, z.Select(a => a.Kennung).Distinct().Count());
                Assert.Equal(Math.Min(4, Probe2026.Themen(pool).Count), z.Select(a => a.Thema).Distinct().Count());
                var neu = z.Select(a => a.Kennung).ToHashSet(StringComparer.Ordinal);
                Assert.False(neu.SetEquals(zuletzt), name + " Lauf " + i);
                zuletzt = neu;
            }
        }
    }

    /// <summary>
    /// P12-823 Punkt 1 (Nico 11.12.2026 05:36 MEZ, U525-18 Frage 1 = b): Zeile der Probeklausur in JEDEM Bereich (ap1, b1, b2 aller
    /// Fachrichtungen) wortgleich „90 min · 4 Aufgaben · 100 Punkte · Bewertung wie in der Prüfung, ohne Note“, Rueckfrage nennt
    /// „4 Aufgaben · 100 Punkte“; kein Text der Probeklausur nennt mehr „je Thema eine“. Gegenprobe: die ausgegraute Zeile bleibt.
    /// </summary>
    [Fact]
    public void P12_823_Zeile_Und_Rueckfrage_4Aufgaben_100Punkte_InAllenBereichen()
    {
        const string Soll = "90 min · 4 Aufgaben · 100 Punkte · Bewertung wie in der Prüfung, ohne Note";
        var zahl = 0;
        foreach (var fr in Fachrichtung.Alle)
        {
            foreach (var b in fr.Bereiche.Where(b => b.Rolle is "ap1" or "b1" or "b2"))
            {
                Assert.Equal(Soll, Beschriftungen.Einsetzen(Pruefungsteile.ProbeAngabe2026, b.Minuten, Probe2026.AufgabenJeLauf, Probe2026.Summe));
                var frage = Beschriftungen.Einsetzen(EchtTexte.ProbeStartFrage, b.Name, Probe2026.AufgabenJeLauf, Probe2026.Summe, b.Minuten);
                Assert.Contains("\n\n4 Aufgaben · 100 Punkte. Bewertung wie in der Prüfung, ohne Note.\n\n", frage);
                Assert.Contains("Die Zeit (90 Minuten) läuft sofort", frage);
                zahl++;
            }
        }
        Assert.Equal(12, zahl);
        foreach (var text in new[] { Pruefungsteile.ProbeAngabe2026, Pruefungsteile.ProbeOhne100, EchtTexte.ProbeStartFrage, EchtTexte.ProbeKopf })
        {
            Assert.DoesNotContain("je Thema eine", text);
        }
        // Gegenprobe: ausgegraute Zeile unveraendert, der alte Text faellt durch
        Assert.Equal("90 min · noch nicht startbar: es gibt noch keine 4 Übungsaufgaben mit zusammen genau 100 Punkten",
            Beschriftungen.Einsetzen(Pruefungsteile.ProbeOhne100, 90, Probe2026.AufgabenJeLauf, Probe2026.Summe));
        Assert.NotEqual(Soll, Beschriftungen.Einsetzen("%d min · %d Aufgaben (je Thema eine Übungsaufgabe) · Bewertung wie in der Prüfung, ohne Note",
            90, Probe2026.AufgabenJeLauf));
    }

    /// <summary>
    /// P12-846 Punkt 3, P12-849 Punkt 1 (Endbeleg): echte Dateien, 3 000 Probeklausuren je Bereich hintereinander (fester Samen,
    /// „zuletzt“ des Laufs davor): in JEDEM der neun Bereiche (ap1, ae/dpa/dv/si je b1 und b2; alle startbar) steckt keine Aufgabe in
    /// einem Drittel oder mehr der Probeklausuren. Die Ausgabe „PROBEHAEUFIG“ nennt je Bereich die haeufigste Aufgabe und ihren Anteil
    /// (Zahlen fuer die Meldung; Kontrolle mit 30 000 Laeufen und zwei Samen in der Meldung). Gegenprobe je Bereich: ein Pool aus einer
    /// gezogenen Probeklausur und einer Aufgabe mehr ist startbar, zieht aber eine Aufgabe in einem Drittel oder mehr.
    /// </summary>
    [Fact]
    public void EchteDateien_AlleBereiche_HaeufigsteAufgabe_UnterEinemDrittel()
    {
        const int Laeufe = 3000;
        static (string Kennung, double Anteil) Haeufigste(IReadOnlyList<Uebungsaufgabe> pool, int seed)
        {
            var zufall = new Random(seed);
            var zuletzt = new HashSet<string>(StringComparer.Ordinal);
            var zahl = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < Laeufe; i++)
            {
                var z = Probe2026.Ziehen(pool, zuletzt, zufall);
                foreach (var a in z)
                {
                    zahl[a.Kennung] = zahl.GetValueOrDefault(a.Kennung) + 1;
                }
                zuletzt = z.Select(a => a.Kennung).ToHashSet(StringComparer.Ordinal);
            }
            var max = zahl.MaxBy(kv => kv.Value);
            return (max.Key, (double)max.Value / Laeufe);
        }
        var echt = Uebung2026.LadenAlle(LernenLesen);
        var bereiche = new List<(string Name, IReadOnlyList<Uebungsaufgabe> Pool)> { ("ap1", echt.FuerAp1(wiso: false)) };
        foreach (var fr in new[] { "ae", "dpa", "dv", "si" })
        {
            bereiche.Add((fr + "_b1", echt.Fuer(fr, EchtSaetze.B1)));
            bereiche.Add((fr + "_b2", echt.Fuer(fr, EchtSaetze.B2)));
        }
        Assert.Equal(9, bereiche.Count(b => Probe2026.Startbar(b.Pool)));
        var funde = new List<string>();
        foreach (var (name, pool) in bereiche)
        {
            var (kennung, anteil) = Haeufigste(pool, 846);
            Console.WriteLine($"PROBEHAEUFIG {name}: {kennung} in {anteil.ToString("P1", CultureInfo.InvariantCulture)} der Probeklausuren");
            if (anteil >= 1.0 / 3)
            {
                funde.Add($"{name}: {kennung} {anteil}");
            }
            // Gegenprobe: eine gezogene Probeklausur und eine Aufgabe mehr
            var z0 = Probe2026.Ziehen(pool, new HashSet<string>(StringComparer.Ordinal), new Random(1));
            var klein = z0.Append(pool.First(a => z0.All(x => x.Kennung != a.Kennung))).ToList();
            Assert.True(Probe2026.Startbar(klein), name);
            Assert.True(Haeufigste(klein, 846).Anteil >= 1.0 / 3, name);
        }
        Assert.True(funde.Count == 0, string.Join("; ", funde));
    }
}
