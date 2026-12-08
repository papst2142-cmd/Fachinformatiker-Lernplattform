using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Pruefung;

/// <summary>
/// Pruefung 2026 (Weisung L-08 Punkt 5 a, Nico): die alte Probeklausur ist entfernt. Ein offener Lauf der alten Form (Schluessel
/// <see cref="LaufendePruefung.Schluessel"/> in einstellungen.json, auch in Phase "bewertung") wird beim ersten Start einmal beendet:
/// er kommt mit dem bisherigen Stand als „alte Form – abgebrochen“ in den Verlauf (Feld "abgebrochen" in den Daten, Anzeige ueber
/// <see cref="Echt.EchtArten.Abgebrochen"/>) und der Schluessel wird entfernt. Punkte wie bisher beim Abschluss aus den Antworten und
/// Haken bis jetzt (<see cref="Bewertung.Auswerten"/>), Dauer = vergangene Zeit, hoechstens die Pruefungszeit. Anders als ein normaler
/// Abschluss bucht der Abbruch keine Antworten in die Statistik der Fragen und Aufgaben (unbeantwortete Fragen zaehlten sonst als
/// falsch); die Antworten bleiben im Eintrag. Eine Buchung, gleiche Kennung: ein zweiter Versuch bucht nichts doppelt. Misslingt
/// etwas, bleibt der Lauf unveraendert stehen und der naechste Start versucht es wieder. Ein Lauf fremder Art bleibt unberuehrt.
/// </summary>
public static class AlteKlausur
{
    /// <summary>Datenfeld des Abbruchs (gelesen von <see cref="Echt.EchtArten.Abgebrochen"/> und der Auswertung).</summary>
    public const string AbgebrochenFeld = "abgebrochen";

    /// <summary>Steht ein offener Lauf der alten Form in den Einstellungen?</summary>
    public static bool Offen(JsonObject werte) =>
        werte[LaufendePruefung.Schluessel] is JsonObject z && Klausur.Art(Json.Text(z["art"])) is not null;

    /// <summary>
    /// Offenen Lauf der alten Form beenden und als abgebrochen buchen. Rueckgabe: das gebuchte Ergebnis; null, wenn keiner offen war
    /// oder nichts gespeichert wurde (dann bleibt der Lauf stehen).
    /// </summary>
    public static KlausurErgebnis? Beenden(KlausurInhalte inhalte, LernstandSchreiber schreiber, Func<JsonObject> laden,
        Func<Action<JsonObject>, bool> aendern, DateTimeOffset jetzt, TimeZoneInfo zone, Func<string>? neueKennung = null)
    {
        var ablage = new LaufendePruefung(laden, aendern);
        if (ablage.Laden(inhalte) is not { } zustand)
        {
            return null;
        }
        if (Json.Text(zustand["phase"]) != Klausur.Bewertung)
        {
            Klausur.Abgeben(zustand, Klausur.Sekunden(jetzt), zone);       // Dauer festhalten wie bei der Abgabe
        }
        return Abschluss.Abschliessen(inhalte, schreiber, ablage, zustand, neueKennung, abgebrochen: true);
    }
}
