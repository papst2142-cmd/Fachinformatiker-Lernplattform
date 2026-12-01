using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Spiel.Tafel;

namespace Lernplattform.Messung;

/// <summary>
/// A 1.34.0 (Weisung P12-504, Entwurf E498): die vier neuen Aufgabenformen als Ticket-Seiten im Start-Test (Layoutpruefung
/// je Ansicht, PC und Handy). Je Form zwei Zustaende: frisch und bedient (Luecken gewaehlt, ein Schritt verschoben, zwei Zeilen
/// markiert, alle Felder ausgefuellt). Die Probeaufgaben sind fest (lange Codezeile mit Umbruch dabei) und bestehen die Pruefung
/// des Aufbaus (sonst Fund).
/// </summary>
public static partial class AutoMessung
{
    internal static readonly IReadOnlyList<string> FormenProben =
    [
        """{"id": "ae:probe_luecke", "typ": "luecke", "code": ["decimal Brutto(decimal netto, decimal satz)", "{", "    if (netto [[1]] 0)", "        throw new ArgumentException();", "    return netto * (1 + satz [[2]] 100);", "}"], "luecken": [{"optionen": ["<", ">", "=="], "antwort": "<"}, {"optionen": ["*", "/", "-"], "antwort": "/"}]}""",
        """{"id": "dpa:probe_reihe", "typ": "reihenfolge", "schritte": ["Rohdaten aus dem Stationssystem abholen", "Fehlende und doppelte Datensätze bereinigen", "Felder auf das Zielschema abbilden", "In die Auswertungs-Datenbank laden", "Bericht für die Pflegeleitung erzeugen"], "start": [0, 2, 1, 4, 3]}""",
        """{"id": "ae:probe_mark", "typ": "markieren", "zeilen": ["decimal Endpreis(decimal preis, bool treu)", "{", "    decimal rabatt = treu ? 0.05m : 0m;", "    preis = preis - preis * rabatt;", "    preis = preis * (1 - rabatt);", "    if (preis < 0) preis = 0;", "    return Math.Round(preis, 3);", "}"], "falsch": [5, 7]}""",
        """{"id": "dv:probe_tab", "typ": "tabelle", "spalten": ["Tor offen", "Scharf", "Glasbruch", "Alarm"], "optionen": ["0", "1"], "zeilen": [["0", "0", "0", {"soll": "0"}], ["0", "0", "1", {"soll": "1"}], ["0", "1", "0", {"soll": "0"}], ["0", "1", "1", {"soll": "1"}], ["1", "0", "0", {"soll": "0"}], ["1", "0", "1", {"soll": "1"}], ["1", "1", "0", {"soll": "1"}], ["1", "1", "1", {"soll": "1"}]]}""",
    ];

    /// <summary>Die Ansichten der neuen Formen (Namen <c>spiel/ticket-&lt;typ&gt;</c> und <c>…-bedient</c>).</summary>
    private static IEnumerable<string> FormenAnsichten(SpielTafel tafel)
    {
        foreach (var json in FormenProben)
        {
            var form = (PyObjekt)Py.Lesen(System.Text.Encoding.UTF8.GetBytes(json))!;
            var typ = Py.Str(form["typ"]);
            foreach (var p in Aufgabenformen.Probleme(form))
            {
                P7W1AnsichtFehler.Add("spiel/ticket-" + typ + ": Probeaufgabe " + p);
            }
            if (!tafel.ProbeForm(form))
            {
                P7W1AnsichtFehler.Add("spiel/ticket-" + typ + ": Ticket nicht geoeffnet");
                continue;
            }
            yield return "spiel/ticket-" + typ;
            switch (tafel.ProbeBrett)
            {
                case LueckeBrett l:
                    l.Waehlen(0, "<");
                    l.Waehlen(1, "*");
                    break;
                case ReihenfolgeBrett r:
                    r.Verschieben(2, true);
                    break;
                case MarkierenBrett m:
                    m.Umschalten(5);
                    m.Umschalten(7);
                    break;
                case TabelleBrett t:
                    for (var f = 0; f < 8; f++)
                    {
                        t.Tippen(f);
                    }
                    break;
                default:
                    P7W1AnsichtFehler.Add("spiel/ticket-" + typ + ": falsches Brett " + tafel.ProbeBrett?.GetType().Name);
                    continue;
            }
            if (tafel.ProbeBrett is { Fertig: false } && typ != Aufgabenformen.Reihenfolge)
            {
                P7W1AnsichtFehler.Add("spiel/ticket-" + typ + ": nach dem Bedienen nicht fertig");
            }
            yield return "spiel/ticket-" + typ + "-bedient";
        }
    }
}
