using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// Pruefung 2026, Format 7, neue Antwortformen und Anlagen (Teil-Thread L-A, Format-Blatt L-A-01 Abschnitt 6, Weisung L-09).
/// Abnahmesaetze: (1) SQL laeuft nur im Speicher, genau eine Anweisung, nichts Gefaehrliches, mit Zeitgrenze; das Ergebnis wird
/// gegen das Muster verglichen (Menge, 1 = 1.0), jede Gegenprobe muss sich unterscheiden; (2) der Netzplan rechnet FAZ bis FP
/// selbst und bewertet anteilig; (3) die eEPK-Regeln weisen jede Syntaxverletzung ab; (4) relationales Modell, Achsen,
/// Sequenz und Skizze werden streng gelesen; (5) jede neue Form gibt es erst ab Format 7. Jede Regel mit Gegenprobe.
/// </summary>
public class EchtFormen2026Tests
{
    private static JsonObject J(string json) => JsonNode.Parse(json)!.AsObject();

    private static string Fehler(Action a) => Assert.Throws<EchtLadefehler>(a).Message;

    // ---- SQL -------------------------------------------------------------------------------------------------------------

    private const string DbJson = """
        {"nr": "3", "art": "datenbank", "titel": "Tabellenmodell", "heute": "2026-05-12", "zeigen": "modell_und_daten",
         "tabellen": [
          {"name": "Vertreter", "spalten": [{"name": "VertreterNr", "typ": "INTEGER", "pk": true}, {"name": "Name", "typ": "TEXT"}],
           "zeilen": [[1, "Kaya"], [2, "Brandt"]]},
          {"name": "Kunde", "spalten": [{"name": "KundenNr", "typ": "INTEGER", "pk": true}, {"name": "Ort", "typ": "TEXT"},
             {"name": "Umsatz", "typ": "REAL"}, {"name": "Seit", "typ": "DATE"}, {"name": "VertreterNr", "typ": "INTEGER", "fk": "Vertreter.VertreterNr"}],
           "zeilen": [[1, "Gera", 100.0, "2024-03-01", 1], [2, "Gera", 50.5, "2025-07-15", 2], [3, "Jena", 70.0, "2025-01-20", 1], [4, "Suhl", 10.0, "2026-02-02", null]]}
         ]}
        """;

    private static EchtDatenbank Db() => EchtSql.Datenbank(J(DbJson), "Anlage 3");

    private static EchtSqlAufgabe Aufgabe(string muster, bool reihenfolge = false, string[]? pruefe = null, params string[] gegen) =>
        new("3", muster, reihenfolge, pruefe ?? [], 3, gegen.Length == 0 ? ["SELECT 1"] : gegen);

    [Fact]
    public void Sql_Datenbank_StrengeLadepruefung()
    {
        Assert.Equal(2, Db().Tabellen.Count);
        JsonObject Mit(Action<JsonObject> aendern)
        {
            var a = J(DbJson);
            aendern(a);
            return a;
        }
        Assert.Contains("Primärschlüssel doppelt", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![0]!["zeilen"]!.AsArray().Add(new JsonArray(1, "Doppelt"))), "A")), StringComparison.Ordinal);
        Assert.Contains("fehlt in Vertreter.VertreterNr", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![1]!["zeilen"]![3]![4] = 9), "A")), StringComparison.Ordinal);
        Assert.Contains("passt nicht zu Spalte Seit (DATE)", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![1]!["zeilen"]![0]![3] = "2024-02-30"), "A")), StringComparison.Ordinal);
        Assert.Contains("passt nicht zu Spalte KundenNr (INTEGER)", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![1]!["zeilen"]![0]![0] = "1"), "A")), StringComparison.Ordinal);
        Assert.Contains("zeigt nicht auf einen Primärschlüssel", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![1]!["spalten"]![4]!["fk"] = "Vertreter.Name"), "A")), StringComparison.Ordinal);
        Assert.Contains("kein Primärschlüssel", Fehler(() => EchtSql.Datenbank(Mit(a => a["tabellen"]![0]!["spalten"]![0]!["pk"] = false), "A")), StringComparison.Ordinal);
        Assert.Contains("\"heute\"", Fehler(() => EchtSql.Datenbank(Mit(a => a.Remove("heute")), "A")), StringComparison.Ordinal);
    }

    [Fact]
    public void Sql_Ausfuehren_ImSpeicher_FunktionenUndHeute()
    {
        var db = Db();
        var e = EchtSql.Ausfuehren(db, "SELECT Ort, COUNT(*) AS Anzahl FROM Kunde GROUP BY Ort HAVING COUNT(*) > 1;");
        Assert.True(e.Gelungen, e.Fehler);
        Assert.Equal(["Ort", "Anzahl"], e.Spalten);
        Assert.Equal("'Gera", EchtSql.Kanon(Assert.Single(e.Zeilen)[0]));
        var jahr = EchtSql.Ausfuehren(db, "SELECT KundenNr FROM Kunde WHERE YEAR(Seit) = 2025 AND MONTH(Seit) = 7 AND DAY(Seit) = 15");
        Assert.Equal("#2", EchtSql.Kanon(Assert.Single(jahr.Zeilen)[0]));
        // CURRENT_DATE ist der feste Tag der Anlage (nicht heute), auch in Kleinschrift; in einem Text bleibt das Wort stehen
        var tag = EchtSql.Ausfuehren(db, "SELECT current_date, 'CURRENT_DATE'");
        Assert.Equal(["'2026-05-12", "'CURRENT_DATE"], tag.Zeilen[0].Select(EchtSql.Kanon));
        // jede Ausfuehrung beginnt frisch: ein DELETE wirkt nicht auf die naechste
        Assert.Equal(4, EchtSql.Ausfuehren(db, "DELETE FROM Kunde").Geaendert);
        Assert.Equal(4, EchtSql.Ausfuehren(db, "SELECT * FROM Kunde").Zeilen.Count);
        // Syntaxfehler: klare Meldung, kein Absturz
        Assert.False(EchtSql.Ausfuehren(db, "SELEC * FROM Kunde").Gelungen);
    }

    [Theory]
    [InlineData("SELECT 1; SELECT 2")]
    [InlineData("ATTACH DATABASE '/tmp/x.db' AS x")]
    [InlineData("pragma table_info(Kunde)")]
    [InlineData("VACUUM")]
    [InlineData("SELECT 'offen")]
    [InlineData("  ;  ")]
    public void Sql_NurEineErlaubteAnweisung(string sql)
    {
        var e = EchtSql.Ausfuehren(Db(), sql);
        Assert.Equal("genau eine SQL-Anweisung eingeben (ohne ATTACH, DETACH, PRAGMA, VACUUM)", e.Fehler);
    }

    [Fact]
    public void Sql_GegenprobeErlaubt_StrichpunktInTextUndKommentar()
    {
        Assert.True(EchtSql.Ausfuehren(Db(), "SELECT 'a;b' -- Kommentar; noch einer\n;").Gelungen);
        Assert.True(EchtSql.Ausfuehren(Db(), "SELECT 'PRAGMA' AS x").Gelungen);
    }

    [Fact]
    public void Sql_Zeitgrenze_BrichtEndloseAbfrageAb()
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var e = EchtSql.Ausfuehren(Db(), "WITH RECURSIVE z(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM z) SELECT COUNT(*) FROM z");
        Assert.False(e.Gelungen);
        Assert.InRange(uhr.Elapsed.TotalSeconds, 1.5, 30);
    }

    [Fact]
    public void Sql_Vergleich_MengeZahlenReihenfolgeUndAenderung()
    {
        var db = Db();
        var a = Aufgabe("SELECT Ort, SUM(Umsatz) FROM Kunde GROUP BY Ort");
        Assert.True(EchtSql.Richtig(a, db, "select ort, sum(umsatz) as summe from kunde group by ort order by 2 desc"));
        // 1 = 1.0: ganze Zahl gegen Kommazahl gleich
        Assert.True(EchtSql.Richtig(Aufgabe("SELECT 1"), db, "SELECT 1.0"));
        // andere Zeilen oder andere Spaltenzahl: falsch
        Assert.False(EchtSql.Richtig(a, db, "SELECT Ort, SUM(Umsatz) FROM Kunde WHERE Ort <> 'Suhl' GROUP BY Ort"));
        Assert.False(EchtSql.Richtig(a, db, "SELECT Ort, SUM(Umsatz), 1 FROM Kunde GROUP BY Ort"));
        // mit Reihenfolge zaehlt sie
        var sortiert = Aufgabe("SELECT KundenNr FROM Kunde ORDER BY Umsatz DESC", reihenfolge: true);
        Assert.True(EchtSql.Richtig(sortiert, db, "SELECT KundenNr FROM Kunde ORDER BY Umsatz DESC"));
        Assert.False(EchtSql.Richtig(sortiert, db, "SELECT KundenNr FROM Kunde ORDER BY Umsatz"));
        // Aenderung: Inhalt der genannten Tabelle danach
        var upd = Aufgabe("UPDATE Kunde SET Umsatz = Umsatz * 2 WHERE Ort = 'Gera'", pruefe: ["Kunde"]);
        Assert.True(EchtSql.Richtig(upd, db, "update Kunde set Umsatz = 2 * Umsatz where KundenNr in (1, 2)"));
        Assert.False(EchtSql.Richtig(upd, db, "UPDATE Kunde SET Umsatz = Umsatz * 2"));
    }

    [Fact]
    public void Sql_Ladepruefung_MusterUndGegenproben()
    {
        var db = Db();
        EchtSql.Pruefen("T", Aufgabe("SELECT Ort FROM Kunde WHERE Umsatz > 60", gegen: "SELECT Ort FROM Kunde WHERE Umsatz > 50"), db);
        Assert.Contains("liefert dasselbe wie das Muster", Fehler(() => EchtSql.Pruefen("T",
            Aufgabe("SELECT Ort FROM Kunde WHERE Umsatz > 60", gegen: "SELECT Ort FROM Kunde WHERE Umsatz >= 70"), db)), StringComparison.Ordinal);
        Assert.Contains("liefert keine Zeile", Fehler(() => EchtSql.Pruefen("T", Aufgabe("SELECT * FROM Kunde WHERE 1 = 0"), db)), StringComparison.Ordinal);
        Assert.Contains("das Muster läuft nicht", Fehler(() => EchtSql.Pruefen("T", Aufgabe("SELECT * FROM Gibtsnicht"), db)), StringComparison.Ordinal);
        Assert.Contains("ändert keine Zeile", Fehler(() => EchtSql.Pruefen("T", Aufgabe("DELETE FROM Kunde WHERE 1 = 0", pruefe: ["Kunde"]), db)), StringComparison.Ordinal);
        Assert.Contains("\"pruefe\" muss", Fehler(() => EchtSql.Pruefen("T", Aufgabe("DELETE FROM Kunde WHERE KundenNr = 4"), db)), StringComparison.Ordinal);
        Assert.Contains("nur bei UPDATE", Fehler(() => EchtSql.Pruefen("T", Aufgabe("SELECT 1", pruefe: ["Kunde"]), db)), StringComparison.Ordinal);
        // Gegenprobe ist Pflicht
        Assert.Contains("Gegenprobe", Fehler(() => EchtSql.Aufgabe(J("""{"form": "sql", "datenbank": "3", "muster": "SELECT 1", "punkte_ergebnis": 3}"""), "T")), StringComparison.Ordinal);
    }

    // ---- Netzplan --------------------------------------------------------------------------------------------------------

    private const string NetzJson = """
        {"form": "netzplan", "einheit": "Tage", "modus": "zeichnen",
         "vorgaenge": [{"id": "A", "name": "Anforderungen", "dauer": 3, "vor": []},
                       {"id": "B", "name": "Entwurf", "dauer": 5, "vor": ["A"]},
                       {"id": "C", "name": "Beschaffung", "dauer": 2, "vor": ["A"]},
                       {"id": "D", "name": "Einrichtung", "dauer": 4, "vor": ["B", "C"]}],
         "felder": ["faz", "fez", "saz", "sez", "gp", "fp"], "vorgegeben": ["A.faz", "A.fez"],
         "punkte_pfeile": 2, "punkte_werte": 4, "punkte_pfad": 2}
        """;

    [Fact]
    public void Netzplan_RechnetSelbst_UndBewertetAnteilig()
    {
        var netz = EchtProjektnetzRechnung.Lesen(J(NetzJson), "T");
        var z = netz.Zeiten;
        Assert.Equal(new EchtZeiten(0, 3, 0, 3, 0, 0), z["A"]);
        Assert.Equal(new EchtZeiten(3, 8, 3, 8, 0, 0), z["B"]);
        Assert.Equal(new EchtZeiten(3, 5, 6, 8, 3, 3), z["C"]);
        Assert.Equal(new EchtZeiten(8, 12, 8, 12, 0, 0), z["D"]);
        Assert.Equal(8, netz.Punkte);
        Assert.Equal(22, netz.Offen.Count);
        var alle = netz.Offen.ToDictionary(f => f, f => z[f.Split('.')[0]].Wert(f.Split('.')[1]).ToString(System.Globalization.CultureInfo.InvariantCulture));
        (string, string)[] pfeile = [("A", "B"), ("A", "C"), ("B", "D"), ("C", "D")];
        Assert.Equal(8, EchtProjektnetzRechnung.Bewerten(netz, alle, pfeile, ["A", "B", "D"]));
        // Gegenproben: kritischer Pfad falsch -> 0 dafuer; ein Pfeil falsch -> (3 - 1) / 4 * 2 = 1; halbe Werte -> 2
        Assert.Equal(6, EchtProjektnetzRechnung.Bewerten(netz, alle, pfeile, ["A", "B", "C", "D"]));
        Assert.Equal(7, EchtProjektnetzRechnung.Bewerten(netz, alle, [("A", "B"), ("A", "C"), ("B", "D"), ("C", "B")], ["A", "B", "D"]));
        var halb = alle.Take(11).ToDictionary(x => x.Key, x => x.Value);
        Assert.Equal(6, EchtProjektnetzRechnung.Bewerten(netz, halb, pfeile, ["A", "B", "D"]));
    }

    [Fact]
    public void Netzplan_Ladepruefung()
    {
        JsonObject Mit(Action<JsonObject> aendern)
        {
            var a = J(NetzJson);
            aendern(a);
            return a;
        }
        Assert.Contains("Kreis", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => a["vorgaenge"]![0]!["vor"] = new JsonArray("D")), "T")), StringComparison.Ordinal);
        Assert.Contains("genau einen Anfang und ein Ende", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => a["vorgaenge"]![2]!["vor"] = new JsonArray()), "T")), StringComparison.Ordinal);
        Assert.Contains("Vorgänger X gibt es nicht", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => a["vorgaenge"]![1]!["vor"] = new JsonArray("X")), "T")), StringComparison.Ordinal);
        Assert.Contains("\"punkte_pfeile\" muss 0", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => a["modus"] = "werte"), "T")), StringComparison.Ordinal);
        Assert.Contains("vorgegebenes Feld", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => a["vorgegeben"] = new JsonArray("Z.faz")), "T")), StringComparison.Ordinal);
        Assert.Contains("3 bis 12 Vorgänge", Fehler(() => EchtProjektnetzRechnung.Lesen(Mit(a => { a["vorgaenge"]!.AsArray().RemoveAt(3); a["vorgaenge"]!.AsArray().RemoveAt(2); }), "T")), StringComparison.Ordinal);
    }

    // ---- eEPK ------------------------------------------------------------------------------------------------------------

    /// <summary>Gueltige eEPK: E1 -> F1 -> XOR -> (E2 -> F2 -> E4) | E3 -> XOR -> E5 ... vereinfacht mit Org und Info.</summary>
    private const string EpkJson = """
        {"art": "epk", "elemente": [
          {"id": "e1", "typ": "ereignis", "text": "Bestellung eingegangen", "x": 0, "y": 0},
          {"id": "f1", "typ": "funktion", "text": "Bestellung prüfen", "x": 0, "y": 1},
          {"id": "o1", "typ": "org", "text": "Vertrieb", "x": 1, "y": 1},
          {"id": "i1", "typ": "info", "text": "Bestellung", "x": 1, "y": 0},
          {"id": "x1", "typ": "xor", "x": 0, "y": 2},
          {"id": "e2", "typ": "ereignis", "text": "Ware vorrätig", "x": 0, "y": 3},
          {"id": "e3", "typ": "ereignis", "text": "Ware fehlt", "x": 1, "y": 3},
          {"id": "f2", "typ": "funktion", "text": "Ware versenden", "x": 0, "y": 4},
          {"id": "f3", "typ": "funktion", "text": "Ware nachbestellen", "x": 1, "y": 4},
          {"id": "x2", "typ": "xor", "x": 0, "y": 5},
          {"id": "e4", "typ": "ereignis", "text": "Bestellung erledigt", "x": 0, "y": 6}],
         "verbindungen": [
          {"von": "e1", "nach": "f1", "typ": "fluss"}, {"von": "o1", "nach": "f1", "typ": "zuordnung"},
          {"von": "i1", "nach": "f1", "typ": "zuordnung", "richtung": "ein"},
          {"von": "f1", "nach": "x1", "typ": "fluss"}, {"von": "x1", "nach": "e2", "typ": "fluss"}, {"von": "x1", "nach": "e3", "typ": "fluss"},
          {"von": "e2", "nach": "f2", "typ": "fluss"}, {"von": "e3", "nach": "f3", "typ": "fluss"},
          {"von": "f2", "nach": "x2", "typ": "fluss"}, {"von": "f3", "nach": "x2", "typ": "fluss"}, {"von": "x2", "nach": "e4", "typ": "fluss"}]}
        """;

    private static EchtDiagramm Epk(Action<JsonObject>? aendern = null)
    {
        var d = J(EpkJson);
        aendern?.Invoke(d);
        return EchtZeichnung.Diagramm(d, EchtZeichnung.Epk, vollstaendig: true, "Muster");
    }

    private static JsonArray V(JsonObject d) => d["verbindungen"]!.AsArray();

    [Fact]
    public void Epk_GueltigeKette_Laedt()
    {
        var d = Epk();
        Assert.Equal(11, d.Elemente.Count);
        Assert.Equal("ein", d.Verbindungen.Single(v => v.Von == "i1").Richtung);
        Assert.Equal(19, EchtZeichnung.RasterHoeheVon(EchtZeichnung.Epk) - 1);
    }

    [Fact]
    public void Epk_Regeln_JeVerstossEineMeldung()
    {
        // Ereignis auf Ereignis
        Assert.Contains("wechseln sich ab", Fehler(() => Epk(d => d["elemente"]![7]!["typ"] = "ereignis")), StringComparison.Ordinal);
        // XOR verzweigt nach einem Ereignis: e1 -> f1 -> e2 -> XOR -> (f2 | f3) -> XOR -> e4
        Assert.Contains("Ereignisse entscheiden nicht", Fehler(() => EchtZeichnung.Diagramm(J("""
            {"art": "epk", "elemente": [
              {"id": "e1", "typ": "ereignis", "text": "A", "x": 0, "y": 0}, {"id": "f1", "typ": "funktion", "text": "B", "x": 0, "y": 1},
              {"id": "e2", "typ": "ereignis", "text": "C", "x": 0, "y": 2}, {"id": "x1", "typ": "xor", "x": 0, "y": 3},
              {"id": "f2", "typ": "funktion", "text": "D", "x": 0, "y": 4}, {"id": "f3", "typ": "funktion", "text": "E", "x": 1, "y": 4},
              {"id": "x2", "typ": "xor", "x": 0, "y": 5}, {"id": "e4", "typ": "ereignis", "text": "F", "x": 0, "y": 6}],
             "verbindungen": [{"von": "e1", "nach": "f1", "typ": "fluss"}, {"von": "f1", "nach": "e2", "typ": "fluss"},
              {"von": "e2", "nach": "x1", "typ": "fluss"}, {"von": "x1", "nach": "f2", "typ": "fluss"}, {"von": "x1", "nach": "f3", "typ": "fluss"},
              {"von": "f2", "nach": "x2", "typ": "fluss"}, {"von": "f3", "nach": "x2", "typ": "fluss"}, {"von": "x2", "nach": "e4", "typ": "fluss"}]}
            """), EchtZeichnung.Epk, true, "M")), StringComparison.Ordinal);
        // Organisationseinheit an einem Ereignis
        Assert.Contains("hängen nur an Funktionen", Fehler(() => Epk(d => V(d)[1]!["nach"] = "e1")), StringComparison.Ordinal);
        // Informationsobjekt an der Organisationseinheit statt an der Funktion (Chat-Fund F-A1)
        Assert.Contains("hängen nur an Funktionen", Fehler(() => Epk(d => V(d)[2]!["nach"] = "o1")), StringComparison.Ordinal);
        // Linie durch einen anderen Baustein (F-A1): Info-Objekt rechts neben der Organisationseinheit, Linie zur Funktion laeuft durch sie
        Assert.Contains("die Linie läuft durch", Fehler(() => Epk(d => { d["elemente"]![3]!["x"] = 2; d["elemente"]![3]!["y"] = 1; })), StringComparison.Ordinal);
        // Gegenprobe: schraeg daneben (nicht auf der Strecke) ist erlaubt
        Assert.NotNull(Epk(d => { d["elemente"]![3]!["x"] = 2; d["elemente"]![3]!["y"] = 0; }));
        // Informationsobjekt ohne Richtung
        Assert.Contains("Richtung ein oder aus", Fehler(() => Epk(d => V(d)[2]!.AsObject().Remove("richtung"))), StringComparison.Ordinal);
        // beginnt mit Funktion
        Assert.Contains("muss mit einem Ereignis beginnen", Fehler(() => Epk(d => { V(d).RemoveAt(0); d["elemente"]!.AsArray().RemoveAt(0); })), StringComparison.Ordinal);
        // Zusammenfuehrung mit anderer Art
        Assert.Contains("ODER: 0 Verzweigung(en), aber 1 Zusammenführung(en)", Fehler(() => Epk(d => d["elemente"]![9]!["typ"] = "oder")), StringComparison.Ordinal);
        // Funktion mit zwei Fluessen hinaus ohne Konnektor
        Assert.Contains("mehr als einen Fluss", Fehler(() => Epk(d => V(d).Add(J("""{"von": "f1", "nach": "e3", "typ": "fluss"}""")))), StringComparison.Ordinal);
        // Art fehlt
        Assert.Contains("Art muss Kontrollfluss oder Zuordnung sein", Fehler(() => Epk(d => V(d)[0]!.AsObject().Remove("typ"))), StringComparison.Ordinal);
        // Gegenprobe: als Vorgabe (nicht vollstaendig) laedt eine halbe Kette
        var halb = J(EpkJson);
        V(halb).RemoveAt(0);
        Assert.NotNull(EchtZeichnung.Diagramm(halb, EchtZeichnung.Epk, vollstaendig: false, "Vorgabe"));
        // Richtung gibt es nur in der eEPK
        Assert.Contains("nur an Zuordnungen der eEPK", Fehler(() => EchtZeichnung.Diagramm(J("""
            {"art": "uml", "elemente": [{"id": "s", "typ": "start", "x": 0, "y": 0}, {"id": "e", "typ": "ende", "x": 0, "y": 1}],
             "verbindungen": [{"von": "s", "nach": "e", "richtung": "ein"}]}
            """), EchtZeichnung.Uml, true, "M")), StringComparison.Ordinal);
    }

    // ---- relationales Modell, Achsen, Skizze, Sequenz --------------------------------------------------------------------

    [Fact]
    public void Relational_MusterUndVorgabe()
    {
        var muster = EchtFormen2026.Tabellen(JsonNode.Parse("""
            [{"name": "Kunde", "attribute": [{"name": "KundenNr", "pk": true}, {"name": "Name"}]},
             {"name": "Bestellung", "attribute": [{"name": "BestellNr", "pk": true}, {"name": "KundenNr", "fk": "Kunde"}]}]
            """), "M", true);
        Assert.Equal("Bestellung(BestellNr [PK], KundenNr [FK Kunde])", EchtFormen2026.Darstellung(muster[1]));
        Assert.Contains("keinen Primärschlüssel", Fehler(() => EchtFormen2026.Tabellen(JsonNode.Parse("""[{"name": "A", "attribute": [{"name": "x"}]}]"""), "M", true)), StringComparison.Ordinal);
        Assert.Contains("die es nicht gibt", Fehler(() => EchtFormen2026.Tabellen(JsonNode.Parse("""[{"name": "A", "attribute": [{"name": "x", "pk": true, "fk": "B"}]}]"""), "M", true)), StringComparison.Ordinal);
        // Vorgabe darf unvollstaendig sein, muss aber im Muster stehen
        var vorgabe = EchtFormen2026.Tabellen(JsonNode.Parse("""[{"name": "Kunde", "attribute": [{"name": "KundenNr", "pk": true}]}]"""), "V", false);
        EchtFormen2026.VorgabeTeilVomMuster(vorgabe, muster, "T");
        var falsch = EchtFormen2026.Tabellen(JsonNode.Parse("""[{"name": "Kunde", "attribute": [{"name": "KundenNr"}]}]"""), "V", false);
        Assert.Contains("steht nicht gleich im Muster", Fehler(() => EchtFormen2026.VorgabeTeilVomMuster(falsch, muster, "T")), StringComparison.Ordinal);
        Assert.Equal(["Tabelle Kunde hat keinen Primärschlüssel"], EchtFormen2026.Hinweise(falsch));
    }

    [Fact]
    public void Achsen_LesenUndWerteAnteilig()
    {
        var json = J("""
            {"form": "achsen", "arten": ["saeulen", "linie"], "toleranz": 0.5, "punkte_werte": 2,
             "muster": {"art": "saeulen", "x_titel": "Monat", "y_titel": "Fehler", "einheit": "Stück",
                        "kategorien": ["Jan", "Feb", "Mär", "Apr"], "reihen": [{"name": "Linie 1", "werte": [12, 9, 15, 4]}]}}
            """);
        var a = EchtFormen2026.AchsenLesen(json, "T", 5);
        Assert.Equal(2, EchtFormen2026.AchsenWerte(a, [[12, 9.4, 15, 4]]));
        Assert.Equal(1, EchtFormen2026.AchsenWerte(a, [[12, 9, null, 3]]));
        Assert.Equal(0, EchtFormen2026.AchsenWerte(a, [[1, 9, 1, 1]]));
        json["muster"]!["art"] = "balken";
        Assert.Contains("steht nicht in \"arten\"", Fehler(() => EchtFormen2026.AchsenLesen(json, "T", 5)), StringComparison.Ordinal);
        json["muster"]!["art"] = "saeulen";
        json["muster"]!["reihen"]![0]!["werte"]!.AsArray().RemoveAt(0);
        Assert.Contains("nicht so viele Werte wie Kategorien", Fehler(() => EchtFormen2026.AchsenLesen(json, "T", 5)), StringComparison.Ordinal);
    }

    [Fact]
    public void Skizze_VorlageNurMitHintergrundAnlage()
    {
        EchtAnlage[] anlagen = [new("1", "Monitor", "text", ["x"], [], [])];
        Assert.Equal("1", EchtFormen2026.SkizzeLesen(J("""{"hintergrund": "anlage", "vorlage": "1", "muster": ["a"]}"""), "T", anlagen).Vorlage);
        Assert.Contains("gehört genau zum Hintergrund", Fehler(() => EchtFormen2026.SkizzeLesen(J("""{"hintergrund": "kaestchen", "vorlage": "1", "muster": ["a"]}"""), "T", anlagen)), StringComparison.Ordinal);
        Assert.Contains("keine Anlage", Fehler(() => EchtFormen2026.SkizzeLesen(J("""{"hintergrund": "anlage", "vorlage": "9", "muster": ["a"]}"""), "T", anlagen)), StringComparison.Ordinal);
        Assert.Contains("mindestens eine Zeile", Fehler(() => EchtFormen2026.SkizzeLesen(J("""{"hintergrund": "leer", "muster": []}"""), "T", anlagen)), StringComparison.Ordinal);
    }

    private const string SeqJson = """
        {"art": "sequenz",
         "teilnehmer": [{"id": "k", "typ": "akteur", "text": "Kunde"}, {"id": "s", "typ": "objekt", "text": ":Shop"}, {"id": "l", "typ": "objekt", "text": ":Lager"}],
         "nachrichten": [{"von": "k", "nach": "s", "text": "bestellen(artikel)", "typ": "synchron"},
                         {"von": "s", "nach": "l", "text": "pruefen(artikel)", "typ": "synchron"},
                         {"von": "l", "nach": "s", "text": "vorraetig", "typ": "antwort"},
                         {"von": "s", "nach": "k", "text": "bestaetigung", "typ": "antwort"},
                         {"von": "s", "nach": "k", "text": "absage", "typ": "antwort"}],
         "fragmente": [{"typ": "alt", "bedingung": "[vorraetig]", "von": 3, "bis": 4, "sonst_ab": 4, "sonst_bedingung": "[else]"}]}
        """;

    [Fact]
    public void Sequenz_MusterVorgabeFragmente()
    {
        var m = EchtFormen2026.SequenzLesen(J(SeqJson), "M");
        Assert.Equal(5, m.Nachrichten.Count);
        var v = J(SeqJson);
        v.Remove("fragmente");
        v["nachrichten"]!.AsArray().RemoveAt(4);
        v["nachrichten"]!.AsArray().RemoveAt(3);
        EchtFormen2026.SequenzVorgabe(EchtFormen2026.SequenzLesen(v, "V"), m, "T");
        v["nachrichten"]![0]!["text"] = "kaufen()";
        Assert.Contains("Anfang des Musters", Fehler(() => EchtFormen2026.SequenzVorgabe(EchtFormen2026.SequenzLesen(v, "V"), m, "T")), StringComparison.Ordinal);
        var ueber = J(SeqJson);
        ueber["fragmente"]!.AsArray().Add(J("""{"typ": "loop", "bedingung": "[n]", "von": 1, "bis": 3}"""));
        Assert.Contains("überlappen", Fehler(() => EchtFormen2026.SequenzLesen(ueber, "M")), StringComparison.Ordinal);
        var opt = J(SeqJson);
        opt["fragmente"]![0]!["typ"] = "opt";
        Assert.Contains("nur \"alt\" hat einen Sonst-Teil", Fehler(() => EchtFormen2026.SequenzLesen(opt, "M")), StringComparison.Ordinal);
        var fremd = J(SeqJson);
        fremd["nachrichten"]![0]!["nach"] = "x";
        Assert.Contains("gibt es nicht", Fehler(() => EchtFormen2026.SequenzLesen(fremd, "M")), StringComparison.Ordinal);
    }

    // ---- im Satz: Format 7, Punkte, Anlagen ------------------------------------------------------------------------------

    private static JsonObject Tierklinik() => JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "echt",
        "pruefungssaetze_format7.json")))!["saetze"]![0]!.DeepClone().AsObject();

    private static EchtBestand Laden(int format, JsonObject satz) => EchtSaetze.Laden(Encoding.UTF8.GetBytes(
        new JsonObject { ["format"] = format, ["saetze"] = new JsonArray(satz.DeepClone()) }.ToJsonString()));

    /// <summary>Aufgabe 1 Teil b (zeilen, Erlaeutern, 4 Punkte) wird durch eine neue Form ersetzt.</summary>
    private static JsonObject MitTeil(string operatorName, JsonObject antwort, JsonArray? hinweise, params string[] anlagenNr)
    {
        var s = Tierklinik();
        var teil = s["aufgaben"]![0]!["teile"]![1]!.AsObject();
        teil["operator"] = operatorName;
        teil["angaben"] = 1;
        teil["antwort"] = antwort;
        if (hinweise is null)
        {
            teil.Remove("hinweise");
        }
        else
        {
            teil["hinweise"] = hinweise;
        }
        teil["anlagen"] = new JsonArray([.. anlagenNr.Select(n => (JsonNode)n)]);
        return s;
    }

    [Fact]
    public void ImSatz_NeueFormenLaden_UndErstAbFormat7()
    {
        // SQL mit Datenbank-Anlage: 3 Punkte Ergebnis + 1 Hinweis = 4
        var sql = MitTeil("erstellen", J("""{"form": "sql", "datenbank": "9", "muster": "SELECT Ort FROM Kunde WHERE Umsatz > 60", "punkte_ergebnis": 3, "gegenproben": ["SELECT Ort FROM Kunde"]}"""),
            new JsonArray(J("""{"text": "Alias", "punkte": 1}""")), "9");
        var db = J(DbJson);
        db["nr"] = "9";
        sql["anlagen"]!.AsArray().Add(db);
        var b = Laden(7, sql);
        Assert.Empty(b.Fehler);
        var t = b.Saetze[0].Aufgaben[0].Teile[1];
        Assert.Equal(1, t.SelbstPunkte);
        Assert.NotNull(b.Saetze[0].Anlage("9")!.Datenbank);
        // Gegenprobe Format 6: neue Form und neue Anlage sind Fehler (aufbau 2026 faellt zuerst)
        Assert.Contains("erst ab Format 7", Assert.Single(Laden(6, sql).Fehler).Meldung, StringComparison.Ordinal);
        // die Datenbank muss eine Anlage dieses Teils sein
        var ohne = sql.DeepClone().AsObject();
        ohne["aufgaben"]![0]!["teile"]![1]!["anlagen"] = new JsonArray();
        ohne["aufgaben"]![0]!["teile"]![0]!["anlagen"] = new JsonArray("9");
        Assert.Contains("keine Datenbank-Anlage dieses Teils", Assert.Single(Laden(7, ohne).Fehler).Meldung, StringComparison.Ordinal);
        // Punkte passen nicht: SQL 3 + Hinweis 2 = 5 statt 4
        var falsch = sql.DeepClone().AsObject();
        falsch["aufgaben"]![0]!["teile"]![1]!["hinweise"]![0]!["punkte"] = 2;
        Assert.Contains("SQL: Punkte des Ergebnisses", Assert.Single(Laden(7, falsch).Fehler).Meldung, StringComparison.Ordinal);

        // Netzplan als 4-Punkte-Teil: Pfeile 1, Werte 2, Pfad 1
        var netz = J(NetzJson);
        netz["punkte_pfeile"] = 1;
        netz["punkte_werte"] = 2;
        netz["punkte_pfad"] = 1;
        var n = Laden(7, MitTeil("zeichnen", netz, null));
        Assert.Empty(n.Fehler);
        Assert.Equal(0, n.Saetze[0].Aufgaben[0].Teile[1].SelbstPunkte);

        // eEPK und Sequenz als Zeichenaufgabe mit Hinweisen (4 Punkte), Sinnbildblatt und vorgegebenes Diagramm als Anlagen
        var epk = MitTeil("skizzieren", new JsonObject { ["form"] = "zeichnen", ["diagramm"] = "epk", ["muster"] = J(EpkJson) },
            new JsonArray(J("""{"text": "Ablauf", "punkte": 4}""")), "8", "7");
        epk["anlagen"]!.AsArray().Add(J("""{"nr": "8", "art": "sinnbilder", "titel": "Sinnbilder eEPK", "notation": "epk"}"""));
        epk["anlagen"]!.AsArray().Add(new JsonObject { ["nr"] = "7", ["art"] = "diagramm", ["titel"] = "Ablauf heute", ["diagramm"] = J(SeqJson) });
        var e = Laden(7, epk);
        Assert.Empty(e.Fehler);
        Assert.Equal("epk", e.Saetze[0].Anlage("8")!.Notation);
        Assert.NotNull(e.Saetze[0].Anlage("7")!.Sequenz);
        var seq = Laden(7, MitTeil("zeichnen", new JsonObject { ["form"] = "zeichnen", ["diagramm"] = "sequenz", ["muster"] = J(SeqJson) },
            new JsonArray(J("""{"text": "Nachrichten", "punkte": 4}"""))));
        Assert.Empty(seq.Fehler);

        // Relational, Achsen, Skizze
        Assert.Empty(Laden(7, MitTeil("erstellen", J("""{"form": "relational", "muster": [{"name": "Kunde", "attribute": [{"name": "Nr", "pk": true}]}]}"""),
            new JsonArray(J("""{"text": "PK", "punkte": 4}""")))).Fehler);
        Assert.Empty(Laden(7, MitTeil("skizzieren", J("""{"form": "achsen", "arten": ["linie"], "punkte_werte": 2, "muster": {"art": "linie", "x_titel": "Tag", "y_titel": "Anzahl", "kategorien": ["Mo", "Di"], "reihen": [{"name": "R", "werte": [1, 2]}]}}"""),
            new JsonArray(J("""{"text": "Achsen", "punkte": 2}""")))).Fehler);
        Assert.Empty(Laden(7, MitTeil("skizzieren", J("""{"form": "skizze", "hintergrund": "kaestchen", "muster": ["Menü oben"]}"""),
            new JsonArray(J("""{"text": "Menü", "punkte": 4}""")))).Fehler);
    }
}
