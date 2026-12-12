using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// U525 (Weisung P12-783 Frage 1 = a): Geldwerte in Datenbank-Anlagen. Abnahmesaetze: (1) eine Spalte mit dem Merkmal
/// "geld": true zeigt jeden Wert mit genau zwei Nachkommastellen ("3,80", "12,00"); (2) eine Spalte ohne Merkmal bleibt bei
/// "0.##" ("3,8", "12"); (3) das Merkmal wird nie geraten (Name oder Typ allein machen keine Geldspalte); (4) "geld" nur bei
/// INTEGER oder REAL und nur true/false, sonst klarer Ladefehler; (5) die Anzeige steht an einer Stelle (<see cref="EchtSql.Anzeige"/>),
/// die Werte in der Datenbank bleiben unveraendert (keine Umstellung auf Cent). UP-17 (Nico 10.12.2026 16:37 MEZ): (6) Geld ab
/// 1.000 mit Tausenderpunkt ("1.250,50", "-1.050,00"); (7) ein Geldbetrag mit mehr als zwei Nachkommastellen ist ein Ladefehler,
/// nie still gerundet (UP-13 Auflage 2); (8) ein Rechenfeld in Euro nimmt den Betrag mit und ohne Tausenderpunkt an, "1.250"
/// bleibt nach der bestehenden Regel (Sammelliste 346: ab 1000 Tausenderpunkt) 1250 und ist damit bei 1.250,50 falsch.
/// </summary>
public class GeldspaltenTests
{
    private const string DbJson = """
        {"nr": "2", "art": "datenbank", "titel": "Tabellenmodell", "heute": "2026-05-12", "zeigen": "modell_und_daten",
         "tabellen": [
          {"name": "Artikel", "spalten": [{"name": "ArtikelNr", "typ": "INTEGER", "pk": true}, {"name": "Preis", "typ": "REAL", "geld": true},
             {"name": "Gebuehr", "typ": "INTEGER", "geld": true}, {"name": "Gewicht", "typ": "REAL"}, {"name": "Betrag", "typ": "REAL", "geld": false}],
           "zeilen": [[1, 3.8, 12, 3.8, 3.8], [2, 1250.5, 0, 12.0, 12.0], [3, null, -5, 0.125, 0.125], [4, -1050, 12000, 1250.5, 1250.5]]}
         ]}
        """;

    private static EchtDatenbank Db(Action<JsonObject>? aendern = null)
    {
        var a = JsonNode.Parse(DbJson)!.AsObject();
        aendern?.Invoke(a);
        return EchtSql.Datenbank(a, "Anlage 2");
    }

    private static List<List<string>> Anzeige(EchtDbTabelle t) =>
        t.Zeilen.Select(z => z.Select((w, i) => EchtSql.Anzeige(w, t.Spalten[i].Geld)).ToList()).ToList();

    [Fact]
    public void Geldspalte_ZweiStellen_OhneMerkmal_Bleibt0Raute()
    {
        var t = Db().Tabellen[0];
        Assert.Equal([false, true, true, false, false], t.Spalten.Select(s => s.Geld));
        Assert.Equal(
            [
                ["1", "3,80", "12,00", "3,8", "3,8"],
                ["2", "1.250,50", "0,00", "12", "12"],
                ["3", "NULL", "-5,00", "0,13", "0,13"],
                ["4", "-1.050,00", "12.000,00", "1250,5", "1250,5"],
            ], Anzeige(t));
        // (5) Werte bleiben, wie sie in der Anlage stehen (keine Cent-Umstellung)
        Assert.Equal(3.8, t.Zeilen[0][1]);
        Assert.Equal(12L, t.Zeilen[0][2]);
    }

    [Fact]
    public void Gegenprobe_NameOderTypAllein_KeineGeldspalte()
    {
        // "Betrag" (REAL, Merkmal false) und "Gewicht" (REAL ohne Merkmal) bleiben "0.##"; die Standardanzeige kennt kein Geld
        Assert.Equal("3,8", EchtSql.Anzeige(3.8));
        Assert.Equal("12", EchtSql.Anzeige(12L));
        Assert.Equal("NULL", EchtSql.Anzeige(null));
        Assert.Equal("Gera", EchtSql.Anzeige("Gera", geld: true));
    }

    [Fact]
    public void Ladepruefung_GeldNurZahlspalte_UndNurWahrheitswert()
    {
        Assert.Contains("\"geld\" nur bei INTEGER oder REAL", Assert.Throws<EchtLadefehler>(() => Db(a =>
        {
            var s = a["tabellen"]![0]!["spalten"]!.AsArray();
            s.Add(new JsonObject { ["name"] = "Ort", ["typ"] = "TEXT", ["geld"] = true });
            foreach (var z in a["tabellen"]![0]!["zeilen"]!.AsArray())
            {
                z!.AsArray().Add("Gera");
            }
        })).Message, StringComparison.Ordinal);
        Assert.Contains("\"geld\" muss true oder false sein", Assert.Throws<EchtLadefehler>(() =>
            Db(a => a["tabellen"]![0]!["spalten"]![1]!["geld"] = "ja")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ladepruefung_GeldMitMehrAlsZweiStellen_Ladefehler_Gegenprobe_OhneMerkmal()
    {
        // (7) 0,125 in der Geldspalte "Preis": klarer Ladefehler statt still "0,13"
        var fehler = Assert.Throws<EchtLadefehler>(() => Db(a => a["tabellen"]![0]!["zeilen"]![0]![1] = 0.125)).Message;
        Assert.Contains("Spalte Preis: Geldbetrag 0.125 hat mehr als zwei Nachkommastellen", fehler, StringComparison.Ordinal);
        // zwei Stellen und ganze Zahlen bleiben gueltig, auch Betraege, die binaer nicht genau sind
        Db(a => a["tabellen"]![0]!["zeilen"]![0]![1] = 0.1 + 0.2 - 0.3 + 19.99);
        // Gegenprobe: dieselbe Zahl ohne Merkmal ("Gewicht", "Betrag" false) ladet und zeigt "0,13" wie bisher
        Assert.Equal("0,13", EchtSql.Anzeige(Db().Tabellen[0].Zeilen[2][3]));
    }

    [Theory]
    [InlineData("1250,50", true)]
    [InlineData("1.250,50", true)]
    [InlineData("1250.50", true)]
    [InlineData("1250,5", true)]
    [InlineData("1.250", false)]     // bestehende Regel: ab 1000 ist "1.250" = 1250 (Tausenderpunkt), nie still 1,25 oder 1250,50
    [InlineData("1 250,50", true)]
    [InlineData("1250,51", false)]
    public void Eingabe_GeldMitUndOhneTausenderpunkt(string eingabe, bool richtig)
    {
        var antwort = new EchtAntwort("rechnen") { Einheit = "€", Ergebnis = 1250.5, Toleranz = 0.005, PunkteErgebnis = 2 };
        Assert.Equal(richtig, EchtBewertung.ErgebnisRichtig(antwort, eingabe));
        Assert.Equal(1250d, EchtBewertung.Tausenderpunkt("1.250", 1250.5));
    }
}
