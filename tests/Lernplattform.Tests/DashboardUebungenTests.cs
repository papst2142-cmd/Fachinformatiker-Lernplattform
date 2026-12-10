using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung.Echt;
using Microsoft.Data.Sqlite;

namespace Lernplattform.Tests;

/// <summary>
/// U525 (Weisung UP-18 Frage 2 = a, P12-791 Punkt 2; Stoppgrenze DashboardWerte.cs): Die Karten AP1/AP2 und ihre Themenbloecke
/// zaehlen die Uebungsaufgaben 2026. Abnahmesaetze: (1) ohne Uebungen der Sicht bleibt das ganze Dashboard gleich wie bisher
/// (Sollwert dashboard.json unberuehrt); (2) mit Uebungen ist "gesamt" die Zahl der Uebungen der Sicht (AP2 = b1 + b2 der
/// Fachrichtung, AP1 = alle AP1-Uebungen mit WiSo) und "bearbeitet" die Zahl der Uebungen mit Ergebnis, gelesen wie "DEIN STAND"
/// unter Pruefen (<see cref="Uebung2026.Letzte"/>: mehrfach bearbeitet zaehlt einmal, Eintrag ohne Punkte zaehlt nicht);
/// (3) je Themenblock Anteil bearbeiteter Uebungen; (4) Uebungen einer anderen Fachrichtung und Ergebnisse unbekannter Kennungen
/// zaehlen nicht; (5) alle uebrigen Werte (Karteikarten, Quiz, Banner, Verlauf, Aktivitaeten) bleiben gleich.
/// Gegenprobe: mit der alten DashboardWerte.cs (Uebungen nicht beachtet) sind (2) bis (4) rot (in der Meldung belegt).
/// </summary>
public class DashboardUebungenTests
{
    private static readonly DateOnly Heute = new(2026, 10, 20);

    private static Uebungsaufgabe U(string kennung, string fr, string bereich, string thema) => new(kennung, fr, bereich, thema, 1, null!);

    private static readonly UebungBestand Bestand = new(
    [
        U("si1", "si", "b1", "Storage & RAID"),
        U("si2", "si", "b1", "Storage & RAID"),
        U("si3", "si", "b1", "Virtualisierung"),
        U("si4", "si", "b2", "Subnetting & Routing"),
        U("ae1", "ae", "b1", "Qualitätskontrolle"),
        U("ap1a", "ap1", "ap1", "Projektplanung"),
        U("ap1b", "ap1", "ap1", "Wirtschafts- und Sozialkunde"),
    ], []);

    private static string Daten(string kennung, string thema, int erreicht, int hoechst) =>
        new JsonObject { ["satz"] = kennung, ["themen"] = new JsonObject { [thema] = new JsonArray(erreicht, hoechst) } }.ToJsonString();

    private static string Db(TempOrdner ordner)
    {
        var pfad = Path.Combine(ordner.Pfad, "voll.db");
        File.Copy(Pfade.Vergleich("testdaten.db"), pfad);
        using var v = new SqliteConnection("Data Source=" + pfad + ";Pooling=False");
        v.Open();
        void Zeile(string zeit, string art, string daten)
        {
            using var b = v.CreateCommand();
            b.CommandText = "INSERT INTO pruefungen (timestamp, art, punkte, note, dauer, daten) VALUES ($z, $a, 0, '', 0, $d)";
            b.Parameters.AddWithValue("$z", zeit);
            b.Parameters.AddWithValue("$a", art);
            b.Parameters.AddWithValue("$d", daten);
            b.ExecuteNonQuery();
        }
        Zeile("2026-10-18T10:00:00", Uebung2026.Art, Daten("si1", "Storage & RAID", 10, 20));
        Zeile("2026-10-19T10:00:00", Uebung2026.Art, Daten("si1", "Storage & RAID", 18, 20));   // zweimal = einmal
        Zeile("2026-10-19T11:00:00", Uebung2026.Art, Daten("si4", "Subnetting & Routing", 0, 25));
        Zeile("2026-10-19T12:00:00", Uebung2026.Art, Daten("si3", "Virtualisierung", 0, 0));       // ohne Punkte: zaehlt nicht
        Zeile("2026-10-19T13:00:00", Uebung2026.Art, Daten("ae1", "Qualitätskontrolle", 5, 10));  // andere Fachrichtung
        Zeile("2026-10-19T14:00:00", Uebung2026.Art, Daten("weg", "Storage & RAID", 5, 10));       // unbekannte Kennung
        Zeile("2026-10-19T15:00:00", Uebung2026.Art, Daten("ap1b", "Wirtschafts- und Sozialkunde", 3, 10));
        Zeile("2026-10-19T16:00:00", "ap2_echt", Daten("si2", "Storage & RAID", 3, 10));            // keine Uebung
        Zeile("2026-10-19T17:00:00", Uebung2026.Art, "kaputt{");                                    // nicht lesbar
        return pfad;
    }

    private static DashboardWerte Lies(string pfad, Lerninhalte inhalte, UebungBestand? bestand) =>
        DashboardWerte.Lesen(pfad, Heute, new DashboardInhalte(inhalte, File.ReadAllBytes(Path.Combine(inhalte.Ordner, "spiel", "balancing.json")), bestand),
            Einstellungen.Ziel(new JsonObject()), null, Path.Combine(Path.GetDirectoryName(pfad)!, "fehler.log"));

    [Fact]
    public void OhneUebungen_DashboardGleichWieBisher()
    {
        using var ordner = new TempOrdner();
        var pfad = Db(ordner);
        var inhalte = Lerninhalte.Laden(Pfade.Inhalte);
        var bisher = JsonSerializer.Serialize(DashboardWerte.Lesen(pfad, Heute, new DashboardInhalte(inhalte), Einstellungen.Ziel(new JsonObject()),
            null, Path.Combine(ordner.Pfad, "fehler.log")));
        Assert.Equal(bisher, JsonSerializer.Serialize(Lies(pfad, inhalte, null)));
        Assert.Equal(bisher, JsonSerializer.Serialize(Lies(pfad, inhalte, UebungBestand.Leer)));
        // nur Uebungen einer anderen Fachrichtung (ae) fuer die AP2 der FISI-Sicht: AP2 bleibt bei den alten Szenarien
        var nurAe = new UebungBestand([U("ae1", "ae", "b1", "Qualitätskontrolle")], []);
        Assert.Equal(bisher, JsonSerializer.Serialize(Lies(pfad, inhalte, nurAe)));
    }

    [Fact]
    public void MitUebungen_KartenZaehlenUebungenDerSicht()
    {
        using var ordner = new TempOrdner();
        var pfad = Db(ordner);
        var inhalte = Lerninhalte.Laden(Pfade.Inhalte);
        var w = Lies(pfad, inhalte, Bestand);
        var ap1 = w.Kennzahlen[2];
        var ap2 = w.Kennzahlen[3];
        Assert.Equal((1L, 2), (ap1.Wert, ap1.Gesamt));         // ap1b bearbeitet, ap1a nicht
        Assert.Equal((2L, 4), (ap2.Wert, ap2.Gesamt));         // si1 und si4; si3 ohne Punkte, si2 nur echtes Format
        Assert.Equal("von 4 bearbeitet", ap2.Unter);
        Assert.Equal("2 / 4", ap2.BalkenText);

        double P(IReadOnlyList<DashboardThema> themen, string name) => themen.Single(t => t.Name == name).Prozent;
        // Storage & RAID: si1, si2 und si3 (Virtualisierung zaehlt zum Block Storage & RAID), bearbeitet si1
        Assert.Equal(100.0 / 3, P(w.Ap2Themen, "Storage & RAID"), 9);
        Assert.Equal(100.0, P(w.Ap2Themen, "Subnetting & Routing"));
        Assert.Equal(0.0, P(w.Ap2Themen, "IT-Sicherheit"));
        Assert.Equal(100.0, P(w.Ap1Themen, "Wirtschafts- und Sozialkunde"));
        Assert.Equal(0.0, P(w.Ap1Themen, "Projektplanung"));
    }

    [Fact]
    public void MitUebungen_UebrigeWerteGleich()
    {
        using var ordner = new TempOrdner();
        var pfad = Db(ordner);
        var inhalte = Lerninhalte.Laden(Pfade.Inhalte);
        var ohne = Lies(pfad, inhalte, null);
        var mit = Lies(pfad, inhalte, Bestand);
        Assert.Equal(JsonSerializer.Serialize(ohne.Kennzahlen.Take(2)), JsonSerializer.Serialize(mit.Kennzahlen.Take(2)));
        Assert.Equal(JsonSerializer.Serialize(ohne with { Kennzahlen = [], Ap1Themen = [], Ap2Themen = [] }),
            JsonSerializer.Serialize(mit with { Kennzahlen = [], Ap1Themen = [], Ap2Themen = [] }));
        // Gegenprobe: die beiden Karten unterscheiden sich wirklich
        Assert.NotEqual(JsonSerializer.Serialize(ohne.Kennzahlen[3]), JsonSerializer.Serialize(mit.Kennzahlen[3]));
    }

    /// <summary>
    /// P12-799 A2: jeder Themenblock der echten Uebungsdateien (alle neun) kommt in den AP1- bzw. AP2-Themen der Sicht vor, fuer jede
    /// Fachrichtung; Gegenprobe: eine Uebung mit einem Thema ausserhalb der Liste wird gefunden.
    /// </summary>
    [Fact]
    public void A2_JederUebungsblockHatSeineKarte_Gegenprobe_FremdesThema()
    {
        var lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
        var alle = Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte), LerninhalteTests.Ordner(lernen));
        var bestand = Uebung2026.LadenAlle(LerninhalteTests.Ordner(lernen));
        Assert.Empty(bestand.Fehler);
        var balancing = File.ReadAllBytes(Path.Combine(Pfade.Inhalte, "spiel", "balancing.json"));
        foreach (var fr in new[] { "si", "ae", "dpa", "dv" })
        {
            Assert.Empty(new DashboardInhalte(alle.Fuer(fr), balancing, bestand).UebungBloeckeOhneKarte());
        }
        var fremd = new UebungBestand([U("ae9", "ae", "b1", "Gibt es nicht"), U("ap9", "ap1", "ap1", "Auch nicht")], []);
        Assert.Equal(["Auch nicht", "Gibt es nicht"],
            new DashboardInhalte(alle.Fuer("ae"), balancing, fremd).UebungBloeckeOhneKarte().Order(StringComparer.Ordinal));
    }

    /// <summary>P12-799 A1: eine Uebung ohne Thema ist ein klarer Fehler, nie ein null-Schluessel oder still uebersprungen.</summary>
    [Fact]
    public void A1_UebungOhneThema_KlarerFehler()
    {
        var balancing = File.ReadAllBytes(Path.Combine(Pfade.Inhalte, "spiel", "balancing.json"));
        var kaputt = new UebungBestand([U("si9", "si", "b1", null!)], []);
        var f = Assert.Throws<InvalidDataException>(() => new DashboardInhalte(Lerninhalte.Laden(Pfade.Inhalte), balancing, kaputt));
        Assert.Contains("si9", f.Message, StringComparison.Ordinal);
        // jedes Thema hat einen Block (ohne Zuordnung das Thema selbst)
        Assert.Equal("Storage & RAID", Fachbereiche.Block("Virtualisierung"));
        Assert.Equal("Gibt es nicht", Fachbereiche.Block("Gibt es nicht"));
    }
}
