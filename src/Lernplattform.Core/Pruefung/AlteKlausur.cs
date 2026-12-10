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
        // U525 (Weisung UP-18 Frage 3 = a): eine inzwischen entfernte Aufgabe zaehlt mit 0 Punkten (heute: Bewertung wirft, der Lauf
        // bliebe fuer immer stehen); ohne entfernte Aufgabe genau wie bisher
        var ergebnis = Entfernte(inhalte, zustand) is { Count: > 0 } entfernt ? OhneEntfernte(inhalte, zustand, entfernt) : null;
        return Abschluss.Abschliessen(inhalte, schreiber, ablage, zustand, neueKennung, abgebrochen: true, ergebnis);
    }

    /// <summary>Datenfeld einer entfernten Aufgabe im Eintrag ("aufgaben"[n]["entfernt"] = true).</summary>
    public const string EntferntFeld = "entfernt";

    /// <summary>
    /// U525: Nummern der Aufgaben eines Laufs, die es in den heutigen Inhalten nicht mehr gibt (Stelle fehlt oder Eintrag ohne
    /// Aufgabenteile, z. B. Platzhalter "entfernt"); WiSo-Laeufe haben keine solchen Aufgaben.
    /// </summary>
    public static List<int> Entfernte(KlausurInhalte inhalte, JsonObject zustand)
    {
        var entfernt = new List<int>();
        if (Json.Text(zustand["art"]) == Klausur.Wiso || zustand["aufgaben"] is not JsonArray liste)
        {
            return entfernt;
        }
        for (var nummer = 0; nummer < liste.Count; nummer++)
        {
            try
            {
                if (Klausur.Details(inhalte, zustand, nummer) is null)
                {
                    entfernt.Add(nummer);
                }
            }
            catch (IndexOutOfRangeException)
            {
                entfernt.Add(nummer);
            }
        }
        return entfernt;
    }

    /// <summary>
    /// Ergebnis eines Laufs mit entfernten Aufgaben: die uebrigen Aufgaben wie bisher (<see cref="Bewertung.Auswerten"/> auf einer
    /// Kopie ohne die entfernten, Punkte-Schluessel neu nummeriert), jede entfernte Aufgabe steht an ihrer Stelle mit 0 von 0 Punkten
    /// und "entfernt": true. Der gespeicherte Lauf bleibt unveraendert.
    /// </summary>
    private static KlausurErgebnis OhneEntfernte(KlausurInhalte inhalte, JsonObject zustand, List<int> entfernt)
    {
        var kopie = zustand.DeepClone().AsObject();
        var liste = (JsonArray)zustand["aufgaben"]!;
        var aufgaben = new JsonArray();
        var punkte = new JsonObject();
        var alt = zustand["punkte"] as JsonObject;
        var neueNummer = 0;
        for (var nummer = 0; nummer < liste.Count; nummer++)
        {
            if (entfernt.Contains(nummer))
            {
                continue;
            }
            aufgaben.Add(liste[nummer]!.DeepClone());
            foreach (var (schluessel, wert) in alt ?? [])
            {
                var teil = schluessel.Split('-');
                if (teil.Length != 2 || !int.TryParse(teil[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _)
                    || !int.TryParse(teil[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
                {
                    // P12-799 A3: nie still verlieren; der Lauf bleibt dann stehen (Beenden scheitert, naechster Start versucht es wieder)
                    throw new InvalidDataException("Punkte-Schluessel " + schluessel + " hat nicht die Form <Aufgabe>-<Teil>");
                }
                if (teil[0] == nummer.ToString(System.Globalization.CultureInfo.InvariantCulture))
                {
                    punkte[neueNummer.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + teil[1]] = wert?.DeepClone();
                }
            }
            neueNummer++;
        }
        kopie["aufgaben"] = aufgaben;
        if (alt is not null)
        {
            kopie["punkte"] = punkte;
        }
        var ergebnis = Bewertung.Auswerten(inhalte, kopie);
        var zeilen = (List<object?>)ergebnis.Daten["aufgaben"]!;
        foreach (var nummer in entfernt)
        {
            var aufgabe = (JsonObject)liste[nummer]!;
            zeilen.Insert(nummer, new PyObjekt
            {
                { "quelle", Json.Wert(aufgabe["quelle"]) }, { "index", Json.Wert(aufgabe["index"]) },
                { "titel", "" }, { "thema", "" }, { "punkte", 0L }, { "max", 0L }, { EntferntFeld, true },
            });
        }
        return ergebnis;
    }
}
