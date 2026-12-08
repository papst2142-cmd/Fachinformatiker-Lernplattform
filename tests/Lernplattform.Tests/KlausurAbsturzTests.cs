using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pruefung;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 4, W2 (Weisung P4-6, Testpflichten): Absturzproben der Pruefungsbuchung und der Fachrichtung.
/// Das Kind (AbsturzProbe) schreibt, der Test beendet es hart und prueft die Datei: ein Abschluss
/// ist eine Buchung (Pruefung und alle Antworten oder nichts); haelt das Programm nach der Buchung,
/// aber vor dem Entfernen des offenen alten Laufs (clear_running, seit Pruefung 2026 nur noch beim
/// Abbruch beim Start), bucht ein zweiter Start nichts doppelt; das Waehlen der Fachrichtung laesst
/// genau eine ganze Zeile zurueck.
/// </summary>
public class KlausurAbsturzTests
{
    /// <summary>Einstellungen in einer Datei wie einstellungen.json; vorher sieht jede Aenderung.</summary>
    internal static JsonObject DateiLaden(string datei) => File.Exists(datei) ? JsonNode.Parse(File.ReadAllText(datei))!.AsObject() : [];

    internal static Func<Action<JsonObject>, bool> DateiAendern(string datei, Action<JsonObject>? vorher = null) => aendern =>
    {
        var neu = DateiLaden(datei);
        aendern(neu);
        vorher?.Invoke(neu);
        File.WriteAllText(datei, neu.ToJsonString());
        return true;
    };

    /// <summary>Pruefung 2026: offenen alten Lauf beim Start beenden (<see cref="AlteKlausur.Beenden"/>) mit dieser Datei.</summary>
    internal static KlausurErgebnis? Beenden(string db, string datei, Action<JsonObject>? vorher = null) => AlteKlausur.Beenden(
        KlausurTests.Klausurinhalte, new LernstandSchreiber(new Lernstand(db)), () => DateiLaden(datei), DateiAendern(datei, vorher),
        DateTimeOffset.Now, KlausurTests.Berlin);

    /// <summary>Mitten im Abschluss hart beendet: je Pruefung genau 30 ganze Antworten, nie ein Teil.</summary>
    [Fact]
    public void AbsturzMittenImAbschluss()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        _ = new Lernstand(pfad);
        for (var runde = 0; runde < 3; runde++)
        {
            var gemeldet = AbsturzProbe.Starten(AbsturzProbe.ArtAbschluss, [pfad], 10 + runde * 7);
            using var db = VergleichsHilfe.Oeffnen(pfad);
            Assert.Equal("ok", (string)VergleichsHilfe.Abfrage(db, "PRAGMA quick_check")[0][0]!);
            var pruefungen = VergleichsHilfe.Abfrage(db, "SELECT uid FROM pruefungen").Select(z => (string)z[0]!).ToList();
            var antworten = VergleichsHilfe.Abfrage(db, "SELECT question FROM quiz_answers").Select(z => (string)z[0]!).ToList();
            Assert.Equal(pruefungen.Count, pruefungen.Distinct().Count());
            Assert.Equal(30 * pruefungen.Count, antworten.Count);
            foreach (var kennung in pruefungen)
            {
                var eigene = antworten.Where(a => a.StartsWith("Frage " + kennung + " ", StringComparison.Ordinal)).ToList();
                Assert.Equal(30, eigene.Count);
                Assert.All(eigene, a => Assert.EndsWith(new string('.', 3000), a, StringComparison.Ordinal));
            }
            Assert.All(gemeldet, k => Assert.Contains(k, pruefungen));
            Assert.True(gemeldet.Count >= 10 + runde * 7);
        }
    }

    /// <summary>
    /// Pruefung 2026 (L-08 5 a): der Abbruch eines offenen alten Laufs beim Start wird nach der Buchung, vor dem Entfernen
    /// (clear_running) hart beendet. Der Lauf bleibt stehen; der zweite Start ergibt genau eine Zeile (abgebrochen, ohne
    /// Antwortzeilen) und entfernt ihn dann.
    /// </summary>
    [Theory]
    [InlineData(Klausur.Konzeption)]
    [InlineData(Klausur.Ap1)]
    [InlineData(Klausur.Wiso)]
    public void AbsturzVorDemEntfernen_ZweiterStartBuchtEinmal(string art)
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        var datei = Path.Combine(ordner.Pfad, "einstellungen.json");
        var lernstand = new Lernstand(pfad);
        var lauf = art == Klausur.Wiso
            ? KlausurTests.LaufendeNachStart(KlausurTests.G32["abschluss"]!["aufrufe"]![0]!["zustand"]!)
            : KlausurTests.AlterLauf(KlausurTests.Klausurinhalte, art);
        Assert.Equal(art, Json.Text(lauf["art"]));
        File.WriteAllText(datei, new JsonObject { [LaufendePruefung.Schluessel] = lauf }.ToJsonString());
        AbsturzProbe.Starten(AbsturzProbe.ArtVorLoeschen, [pfad, datei]);
        long Zeilen(string t) => (long)lernstand.Abfragen($"SELECT COUNT(*) FROM {t}")[0][0]!;
        Assert.Equal(1, Zeilen("pruefungen"));
        Assert.True(AlteKlausur.Offen(DateiLaden(datei)));            // clear_running kam nicht mehr

        Assert.NotNull(Beenden(pfad, datei));
        Assert.Equal(1, Zeilen("pruefungen"));
        Assert.Equal(0, Zeilen("quiz_answers") + Zeilen("ap1_events") + Zeilen("scenario_events"));
        Assert.False(AlteKlausur.Offen(DateiLaden(datei)));
        Assert.Contains("\"abgebrochen\": true", (string)lernstand.Abfragen("SELECT daten FROM pruefungen")[0][0]!, StringComparison.Ordinal);
    }

    /// <summary>Mitten im Waehlen der Fachrichtung hart beendet: genau eine ganze Zeile, ein gueltiger Wert.</summary>
    [Fact]
    public void AbsturzMittenImWaehlen()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        _ = new Lernstand(pfad);
        for (var runde = 0; runde < 3; runde++)
        {
            var gemeldet = AbsturzProbe.Starten(AbsturzProbe.ArtAusbildung, [pfad], 40 + runde * 37);
            using var db = VergleichsHilfe.Oeffnen(pfad);
            Assert.Equal("ok", (string)VergleichsHilfe.Abfrage(db, "PRAGMA quick_check")[0][0]!);
            var zeilen = VergleichsHilfe.Abfrage(db, "SELECT feld, wert, timestamp FROM abschlussprojekt WHERE projekt = 'zz-einstellungen'");
            Assert.Single(zeilen);
            Assert.Equal(Ausbildung.Feld, zeilen[0][0]);
            Assert.Equal(26, ((string)zeilen[0][2]!).Length);
            // ein gueltiger Wert (das Kind kann weitere Wahlen gebucht haben, deren Meldung der Test nicht mehr las)
            Assert.Contains((string)zeilen[0][1]!, Ausbildung.Werte);
            Assert.True(gemeldet.Count >= 40 + runde * 37);
            Assert.Equal(0L, (long)VergleichsHilfe.Abfrage(db, "SELECT COUNT(*) FROM abschlussprojekt WHERE projekt != 'zz-einstellungen'")[0][0]!);
        }
    }
}
