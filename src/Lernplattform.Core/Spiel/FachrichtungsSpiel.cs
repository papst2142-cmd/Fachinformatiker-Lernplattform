using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// Weisung P12-498 Punkt 2 und P12-497 (Nico 30.11.2026: Werkzeug und Spiel immer gleich), Plan P12-318: der Abschnitt
/// <c>spiel</c> eines Fachrichtungs-Pakets (Datei <see cref="Datei"/>) mit den Spielaufgaben von FIAE, FIDP und FIDV. Dieser
/// Leser ist die EINE Stelle, die Spiel und Stadtbau-Werkzeug nutzen: das Spiel bildet daraus den Spielinhalt eines Spielstands
/// der Fachrichtung (<see cref="InhaltFuer"/>, ueber <see cref="Spielverwaltung"/>), das Werkzeug zeigt dieselben Quests.
/// Unterbau, noch unsichtbar: kein Paket traegt heute die Datei, die App reicht noch keinen Abschnitt durch.
/// <para>Aufbau (Format 1): <c>{"format": 1, "fachrichtung": "ae", "aufgaben": [...], "aufgaben_vorlagen": {"vorlagen": [...]},
/// "zwischenfaelle": [...]}</c>. Jeder Eintrag hat dieselbe Form wie in <c>inhalte/spiel/</c> und wird genauso aufbereitet
/// (<see cref="SpielInhalt.Auftraege"/>). Jede Kennung beginnt mit <c>&lt;fachrichtung&gt;:</c>; <c>cat</c> ist wie im
/// Spiel ein Fachbereich (die Ladepruefung kennt heute die fuenf der App; eigene Fachbereiche der Fachrichtungen kommen mit den
/// Formen, Plan P12-318 Abschnitt 3). Pruefung in zwei Stufen: <see cref="Lesen"/> (Aufbau, nie Absturz, jeder Fehler ein Grund) und
/// <see cref="Pruefen"/> (dieselben Regeln wie die Ladepruefung des Spiels, <see cref="SpielPruefung.Pruefen"/>, auf dem
/// ganzen Inhalt mit den angehaengten Aufgaben).</para>
/// </summary>
public static class FachrichtungsSpiel
{
    /// <summary>Name der Datei im Fachrichtungs-Paket.</summary>
    public const string Datei = "spiel.json";

    public const long Format = 1;

    /// <summary>Die Fachrichtungen mit eigenem Abschnitt (FISI spielt den Inhalt der App).</summary>
    public static readonly IReadOnlyList<string> Fachrichtungen = ["ae", "dpa", "dv"];

    /// <summary>Der gelesene Abschnitt: aufbereitete Auftraege (mit Vorlagen) und Zwischenfaelle.</summary>
    public sealed record Abschnitt(string Fachrichtung, IReadOnlyList<PyObjekt> Aufgaben, IReadOnlyList<PyObjekt> Zwischenfaelle);

    /// <summary>Beginnt die Kennung mit dem Vorsatz einer Fachrichtung (<c>ae:</c>, <c>dpa:</c>, <c>dv:</c>)?</summary>
    public static bool IstFachrichtungsKennung(object? id) =>
        id is string s && s.IndexOf(':', StringComparison.Ordinal) is var i and > 0 && Fachrichtungen.Contains(s[..i]);

    /// <summary>
    /// Den Abschnitt lesen und den Aufbau pruefen. Ergebnis: der Abschnitt oder null mit den Gruenden (nie eine Ausnahme).
    /// </summary>
    public static (Abschnitt? Wert, List<string> Gruende) Lesen(byte[] utf8, string fachrichtung)
    {
        var gruende = new List<string>();
        if (!Fachrichtungen.Contains(fachrichtung))
        {
            return (null, [$"spiel.json: Fachrichtung „{fachrichtung}“ hat keinen eigenen Abschnitt"]);
        }
        object? roh;
        try
        {
            roh = Py.Lesen(utf8);
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidDataException or DecoderFallbackException or ArgumentException)
        {
            return (null, ["spiel.json: kein gültiges JSON"]);
        }
        if (roh is not PyObjekt kopf)
        {
            return (null, ["spiel.json: kein Objekt"]);
        }
        if (!Py.Hat(kopf, "format") || kopf["format"] is not long format || format != Format)
        {
            return (null, [kopf["format"] is long neu && neu > Format
                ? $"spiel.json: Format {neu} ist neuer als diese App (kann {Format})" : "spiel.json: Feld „format“ fehlt oder ist falsch"]);
        }
        if (!Py.Hat(kopf, "fachrichtung") || kopf["fachrichtung"] is not string fr || fr != fachrichtung)
        {
            return (null, [$"spiel.json: Feld „fachrichtung“ ist nicht „{fachrichtung}“"]);
        }
        var erlaubt = new HashSet<string>(StringComparer.Ordinal) { "format", "fachrichtung", "aufgaben", "aufgaben_vorlagen", "zwischenfaelle" };
        foreach (var k in kopf.Select(p => p.Key).Where(k => !erlaubt.Contains(k)))
        {
            gruende.Add($"spiel.json: unbekanntes Feld „{k}“");
        }
        foreach (var liste in new[] { "aufgaben", "zwischenfaelle" })
        {
            if (Py.Hat(kopf, liste) && kopf[liste] is not List<object?>)
            {
                gruende.Add($"spiel.json: „{liste}“ ist keine Liste");
            }
        }
        if (Py.Hat(kopf, "aufgaben_vorlagen") && (kopf["aufgaben_vorlagen"] is not PyObjekt v || !Py.Hat(v, "vorlagen") || v["vorlagen"] is not List<object?>))
        {
            gruende.Add("spiel.json: „aufgaben_vorlagen“ ist kein Objekt mit der Liste „vorlagen“");
        }
        if (gruende.Count > 0)
        {
            return (null, gruende);
        }
        List<PyObjekt> aufgaben, faelle;
        try
        {
            (aufgaben, faelle) = SpielInhalt.Auftraege(Py.Hat(kopf, "aufgaben") ? kopf["aufgaben"] : new List<object?>(),
                Py.Hat(kopf, "aufgaben_vorlagen") ? kopf["aufgaben_vorlagen"] : null,
                Py.Hat(kopf, "zwischenfaelle") ? kopf["zwischenfaelle"] : new List<object?>());
        }
        catch (Exception e) when (e is InvalidDataException or InvalidCastException or KeyNotFoundException)
        {
            return (null, ["spiel.json: Eintrag nicht lesbar (" + e.Message + ")"]);
        }
        var nummer = 0;
        foreach (var a in aufgaben.Concat(faelle))
        {
            nummer++;
            var id = Py.Hat(a, "id") ? a["id"] : null;
            var wo = $"spiel.json: Eintrag Nr. {nummer} ({(id is string t ? t : "ohne Kennung")})";
            if (id is not string s || !s.StartsWith(fachrichtung + ":", StringComparison.Ordinal) || s.Length == fachrichtung.Length + 1)
            {
                gruende.Add($"{wo}: Kennung beginnt nicht mit „{fachrichtung}:“");
            }
            // Weisung P12-498 Punkt 3: Aufbau der neuen Aufgabenformen (Luecke, Reihenfolge, Markieren, Tabelle)
            gruende.AddRange(Aufgabenformen.Probleme(a).Select(t => wo + ": " + t));
        }
        return gruende.Count > 0 ? (null, gruende) : (new Abschnitt(fachrichtung, aufgaben, faelle), gruende);
    }

    /// <summary>
    /// Der ganze Spielinhalt mit den angehaengten Auftraegen und Zwischenfaellen des Abschnitts (fuer die Ladepruefung:
    /// Doppelungen und Verweise gegen den ganzen Bestand).
    /// </summary>
    public static PyObjekt Angehaengt(PyObjekt inhalt, Abschnitt abschnitt)
    {
        var neu = Py.Flach(inhalt);
        Py.Setzen(neu, "aufgaben", SpielDaten.Liste(inhalt["aufgaben"]).Concat(abschnitt.Aufgaben).ToList());
        Py.Setzen(neu, "zwischenfaelle", (Py.Hat(inhalt, "zwischenfaelle") ? SpielDaten.Liste(inhalt["zwischenfaelle"]) : [])
            .Concat(abschnitt.Zwischenfaelle).ToList());
        return neu;
    }

    /// <summary>Dieselben Regeln wie die Ladepruefung des Spiels, nur die Funde, die der Abschnitt dazubringt.</summary>
    public static List<string> Pruefen(PyObjekt inhalt, Abschnitt abschnitt, Lerninhalte lernen)
    {
        // Die Aufgaben einer Fachrichtung duerfen die neuen Aufgabenformen nutzen (der Inhalt der App nicht)
        var vorher = SpielPruefung.Pruefen(inhalt, lernen, mitFormen: true).ToHashSet(StringComparer.Ordinal);
        return [.. SpielPruefung.Pruefen(Angehaengt(inhalt, abschnitt), lernen, mitFormen: true).Where(f => !vorher.Contains(f))];
    }

    /// <summary>
    /// Der Spielinhalt eines Spielstands dieser Fachrichtung: die gemeinsamen Aufgaben (<see cref="Spielstaende.InhaltFuer"/>)
    /// und, falls da, die Aufgaben des Abschnitts. FISI und ein Abschnitt einer anderen Fachrichtung: wie ohne Abschnitt.
    /// </summary>
    public static PyObjekt InhaltFuer(PyObjekt inhalt, string fachrichtung, Abschnitt? abschnitt)
    {
        var basis = Spielstaende.InhaltFuer(inhalt, fachrichtung);
        if (abschnitt is null || fachrichtung == Spielstaende.Fisi || abschnitt.Fachrichtung != fachrichtung)
        {
            return basis;
        }
        return Angehaengt(basis, abschnitt);
    }
}
