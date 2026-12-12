using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Pruefung;

/// <summary>
/// Phase 4, W2 (E6, Weisung P4-6): finish in EINER Buchung. Wie Python werden das Ergebnis
/// (pruefungen), die WiSo-Fragen (quiz_answers, nur bekannte) bzw. die Aufgaben ("Gewusst" ab
/// 50 % der Punkte, ap1_events oder scenario_events) gespeichert und danach die laufende Pruefung
/// entfernt. Anders als Python steht alles in einer Transaktion mit der Kennung aus der laufenden
/// Pruefung: ein zweiter Abschluss (Absturz vor clear_running, erneuter Versuch) bucht nichts mehr.
/// Bei false (nicht gespeichert) bleibt die Pruefung in Phase "bewertung" erhalten (Frage 4 a).
/// </summary>
public static class Abschluss
{
    /// <summary>Zeilen fuer die Antworttabellen (wie die log_*-Aufrufe in finish).</summary>
    public static List<Abschlusszeile> Antworten(KlausurInhalte inhalte, JsonObject zustand, KlausurErgebnis ergebnis)
    {
        var zeilen = new List<Abschlusszeile>();
        if (Json.Text(zustand["art"]) == Klausur.Wiso)
        {
            foreach (var zeile in Bewertung.Wiso(inhalte, zustand))
            {
                if (inhalte.Quizfrage(zeile.Frage) is { } frage)
                {
                    zeilen.Add(new QuizAntwort(frage.Fachbereich ?? "", zeile.Frage, zeile.Ok));
                }
            }
            return zeilen;
        }
        foreach (var aufgabe in ((List<object?>)ergebnis.Daten["aufgaben"]!).Cast<PyObjekt>())
        {
            var punkte = KlausurErgebnis.Zahl(aufgabe["punkte"]);
            var maximum = KlausurErgebnis.Zahl(aufgabe["max"]);
            var quelle = aufgabe["quelle"] as string;
            var index = (int)KlausurErgebnis.Zahl(aufgabe["index"]);
            var szenario = inhalte.Quelle(quelle)[index];
            // Phase 11 W1 (Sammelliste 172): Aufgaben von FIAE, FIDP und FIDV zaehlen in der Klausur ab 0 in der
            // Liste ihrer Fachrichtung; der Lernstand der Szenarien speichert aber die Stelle in der ganzen
            // Liste (Nummer - 1, wie Szenarioablauf). Sonst traefe die Zeile ein FISI-Szenario. FISI bleibt gleich.
            var stelle = Klausur.QuelleFachrichtung(quelle) is null ? index : szenario.Nummer - 1;
            zeilen.Add(new AufgabeAntwort(quelle == "ap1", stelle, szenario.Titel ?? "", szenario.SzenarioThema ?? "",
                punkte * 2 >= maximum));
        }
        return zeilen;
    }

    /// <summary>
    /// Bewertete Pruefung speichern und die laufende entfernen. Ohne Kennung (Pruefung aus einer
    /// aelteren Fassung) wird sie zuerst erzeugt und in der laufenden Pruefung gespeichert.
    /// Rueckgabe: das Ergebnis, wenn es jetzt in pruefungen steht; sonst null. Seit Pruefung 2026 nur noch fuer den Abbruch eines
    /// offenen Laufs der alten Form (<see cref="AlteKlausur.Beenden"/>, <paramref name="abgebrochen"/>: Feld "abgebrochen", keine
    /// Antwortzeilen).
    /// </summary>
    public static KlausurErgebnis? Abschliessen(KlausurInhalte inhalte, LernstandSchreiber schreiber, LaufendePruefung ablage,
        JsonObject zustand, Func<string>? neueKennung = null, bool abgebrochen = false, KlausurErgebnis? vorgegeben = null)
    {
        var ergebnis = vorgegeben ?? Bewertung.Auswerten(inhalte, zustand);     // vorgegeben: AlteKlausur mit entfernten Aufgaben
        if (abgebrochen)
        {
            ergebnis.Daten.Add(AlteKlausur.AbgebrochenFeld, true);     // Pruefung 2026 (L-08 5 a): alte Form beim Update beendet
        }
        if (Json.Text(zustand[LaufendePruefung.KennungSchluessel]) is not { Length: > 0 } kennung)
        {
            if (!ablage.Starten(zustand, neueKennung))
            {
                return null;
            }
            kennung = Json.Text(zustand[LaufendePruefung.KennungSchluessel])!;
        }
        var gespeichert = schreiber.PruefungAbschliessen(kennung, Json.Text(zustand["art"]) ?? "", ergebnis.Punkte, ergebnis.Note,
            (int)ergebnis.Dauer, PythonDump.Text(ergebnis.Daten), abgebrochen ? [] : Antworten(inhalte, zustand, ergebnis));
        if (!gespeichert)
        {
            return null;
        }
        ablage.Loeschen();      // misslingt es, bleibt die Pruefung stehen; ein neuer Abschluss bucht nichts doppelt
        return ergebnis;
    }
}
