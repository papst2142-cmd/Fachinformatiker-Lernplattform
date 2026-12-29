using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisung GU-45aw Antwort 3 = b, Nico 24.12.2026): der Controller ist gleich frei umbelegbar wie die
/// Tastatur (<see cref="Tastenbelegung"/>). Ab Werk die uebliche Belegung aus Meldung GU-81: linker Stick gehen, rechter Stick
/// Kamera, A handeln, B zurueck, X springen, Y Hinweis, Schultern drehen, Start Auftraege; "Zuruecksetzen" fuehrt dorthin. Auch die
/// Sticks sind tauschbar (welcher Stick geht, welcher schaut). Knoepfe heissen nach ihrer Lage wie bei Godot (Xbox-Namen: unten A,
/// rechts B, links X, oben Y), damit der Kern ohne Godot auskommt. Gespeichert werden nur die Abweichungen vom Standard unter
/// <see cref="Schluessel"/> ueber <see cref="Einstellungen.Aendern"/> (Einstellungen.cs unveraendert). Unbekannte oder doppelte
/// Eintraege gelten beim Lesen als Standard dieser Aufgabe.
/// </summary>
public sealed class Controllerbelegung
{
    public const string Schluessel = "controller";

    /// <summary>Unterschluessel fuer den Stick, der geht (der andere schaut).</summary>
    public const string StickSchluessel = "stick_gehen";

    /// <summary>Unterschluessel fuer die Knoepfe (Aufgabe -> Knopf).</summary>
    public const string KnoepfeSchluessel = "knoepfe";

    public const string StickLinks = "links";
    public const string StickRechts = "rechts";

    /// <summary>
    /// Zurueck (Tafel oder Auswahl schliessen, wie Esc an der Tastatur). Nur am Controller eine eigene Aufgabe: an der Tastatur ist Esc
    /// fest (<see cref="Tastenbelegung.Abbrechen"/>).
    /// </summary>
    public const string Zurueck = "zurueck";

    /// <summary>Ohne Knopf (eigene Wahl "keiner", z. B. nach Tausch).</summary>
    public const string OhneKnopf = "";

    /// <summary>Die Knoepfe eines ueblichen Controllers (Godot <c>JoyButton</c>, Namen nach der Lage, Xbox-Beschriftung).</summary>
    public static readonly IReadOnlyList<(string Id, string Text)> Knoepfe =
    [
        ("A", "A (unten)"),
        ("B", "B (rechts)"),
        ("X", "X (links)"),
        ("Y", "Y (oben)"),
        ("LB", "Schulter links"),
        ("RB", "Schulter rechts"),
        ("LT", "Abzug links"),
        ("RT", "Abzug rechts"),
        ("Back", "Zurück/Ansicht"),
        ("Start", "Start/Menü"),
        ("LS", "linker Stick gedrückt"),
        ("RS", "rechter Stick gedrückt"),
        ("Hoch", "Steuerkreuz hoch"),
        ("Runter", "Steuerkreuz runter"),
        ("Links", "Steuerkreuz links"),
        ("Rechts", "Steuerkreuz rechts"),
    ];

    /// <summary>
    /// Aufgaben, die ein Knopf haben kann: alle Aufgaben der Tastatur ausser den Gehtasten (gehen macht der Stick), dazu
    /// <see cref="Zurueck"/>. Standard nach GU-81 und GU-45az; die uebrigen haben ab Werk keinen Knopf und sind frei belegbar.
    /// </summary>
    public static readonly IReadOnlyList<(string Id, string Text, string Standard)> Aufgaben =
        [
            .. Tastenbelegung.Aufgaben.Where(a => !Tastenbelegung.Gehen.Contains(a.Id)).Select(a => (a.Id, a.Text, StandardFuer(a.Id))),
            (Zurueck, "Zurück", "B"),
        ];

    private static string StandardFuer(string aufgabe) => aufgabe switch
    {
        Tastenbelegung.Handeln => "A",
        Tastenbelegung.Springen => "X",
        Tastenbelegung.Hinweis => "Y",
        Tastenbelegung.DrehLinks => "LB",
        Tastenbelegung.DrehRechts => "RB",
        Tastenbelegung.Auftraege => "Start",
        // GU-45az Punkt 4: freie Knoepfe ab Werk vorbelegt (Abzuege zoomen, Stick druecken = ducken bzw. Ich-Sicht)
        Tastenbelegung.Naeher => "LT",
        Tastenbelegung.Weiter => "RT",
        Tastenbelegung.Ducken => "LS",
        Tastenbelegung.IchSicht => "RS",
        _ => OhneKnopf,
    };

    /// <summary>Die Belegung, nach der das Spiel gerade geht (setzt, wer liest oder aendert).</summary>
    public static Controllerbelegung Aktuell { get; set; } = new();

    private readonly Dictionary<string, string> _eigen = new(StringComparer.Ordinal);

    /// <summary>Welcher Stick geht (der andere bewegt die Kamera). Standard links.</summary>
    public string StickGehen { get; private set; } = StickLinks;

    /// <summary>Der Stick, der die Kamera bewegt.</summary>
    public string StickKamera => StickGehen == StickLinks ? StickRechts : StickLinks;

    /// <summary>Nur die Abweichungen vom Standard (Aufgabe -> Knopf).</summary>
    public IReadOnlyDictionary<string, string> Eigen => _eigen;

    public bool IstStandard => _eigen.Count == 0 && StickGehen == StickLinks;

    /// <summary>Knopf einer Aufgabe ("" = keiner).</summary>
    public string Knopf(string aufgabe) =>
        _eigen.TryGetValue(aufgabe, out var knopf) ? knopf : Aufgaben.First(a => a.Id == aufgabe).Standard;

    /// <summary>Aufgabe zum Knopf oder null.</summary>
    public string? AufgabeFuer(string knopf) =>
        knopf.Length == 0 ? null : Aufgaben.Select(a => a.Id).FirstOrDefault(id => Knopf(id) == knopf);

    public static string Text(string aufgabe) => Aufgaben.First(a => a.Id == aufgabe).Text;

    /// <summary>Anzeige eines Knopfs ("keiner" fuer ohne).</summary>
    public static string Anzeige(string knopf) =>
        knopf.Length == 0 ? "keiner" : Knoepfe.FirstOrDefault(k => k.Id == knopf).Text ?? knopf;

    public static bool IstKnopf(string knopf) => Knoepfe.Any(k => k.Id == knopf);

    /// <summary>Knopf fuer eine Aufgabe setzen; doppelt belegt: nichts geaendert, <paramref name="andere"/> nennt die Aufgabe.</summary>
    public Tastenbelegung.Ergebnis Setzen(string aufgabe, string knopf, out string? andere)
    {
        andere = null;
        if (knopf.Length > 0 && !IstKnopf(knopf))
        {
            return Tastenbelegung.Ergebnis.Gesperrt;
        }
        var belegt = AufgabeFuer(knopf);
        if (belegt is not null && belegt != aufgabe)
        {
            andere = belegt;
            return Tastenbelegung.Ergebnis.Doppelt;
        }
        if (Aufgaben.First(a => a.Id == aufgabe).Standard == knopf)
        {
            _eigen.Remove(aufgabe);
        }
        else
        {
            _eigen[aufgabe] = knopf;
        }
        return Tastenbelegung.Ergebnis.Ok;
    }

    /// <summary>Welcher Stick geht (<see cref="StickLinks"/> oder <see cref="StickRechts"/>).</summary>
    public void SticksSetzen(string stickGehen)
    {
        if (stickGehen is not (StickLinks or StickRechts))
        {
            throw new ArgumentOutOfRangeException(nameof(stickGehen), stickGehen, null);
        }
        StickGehen = stickGehen;
    }

    /// <summary>Meldung bei Doppelbelegung (wie bei der Tastatur).</summary>
    public static string DoppeltText(string knopf, string andere) =>
        $"„{Anzeige(knopf)}“ ist schon für „{Text(andere)}“ belegt. Bitte einen anderen Knopf wählen.";

    public Controllerbelegung Kopie()
    {
        var kopie = new Controllerbelegung { StickGehen = StickGehen };
        foreach (var (aufgabe, knopf) in _eigen)
        {
            kopie._eigen[aufgabe] = knopf;
        }
        return kopie;
    }

    /// <summary>Belegung aus einstellungen.json (fehlt oder kaputt = Standard).</summary>
    public static Controllerbelegung Lesen(JsonObject werte)
    {
        var belegung = new Controllerbelegung();
        if (werte[Schluessel] is not JsonObject eigen)
        {
            return belegung;
        }
        if (eigen[StickSchluessel] is JsonValue s && s.TryGetValue<string>(out var stick) && stick is StickLinks or StickRechts)
        {
            belegung.StickGehen = stick;
        }
        if (eigen[KnoepfeSchluessel] is not JsonObject knoepfe)
        {
            return belegung;
        }
        // zuerst alle "keiner" (geben Knoepfe frei), dann die Knoepfe; doppelte gelten nicht (Standard dieser Aufgabe)
        var paare = knoepfe.Where(p => Aufgaben.Any(a => a.Id == p.Key) && p.Value is JsonValue v && v.TryGetValue<string>(out _))
            .Select(p => (Aufgabe: p.Key, Knopf: p.Value!.GetValue<string>())).ToList();
        foreach (var (aufgabe, _) in paare.Where(p => p.Knopf.Length == 0))
        {
            belegung.Setzen(aufgabe, OhneKnopf, out _);
        }
        foreach (var (aufgabe, knopf) in paare.Where(p => p.Knopf.Length > 0))
        {
            if (belegung.Setzen(aufgabe, knopf, out var andere) == Tastenbelegung.Ergebnis.Doppelt && andere is not null
                && !belegung._eigen.ContainsKey(andere))
            {
                // der Knopf war nur Standard einer anderen Aufgabe: die eigene Wahl gewinnt, die andere hat dann keinen Knopf
                belegung._eigen[andere] = OhneKnopf;
                belegung.Setzen(aufgabe, knopf, out _);
            }
        }
        return belegung;
    }

    public JsonObject AlsJson()
    {
        var json = new JsonObject();
        if (StickGehen != StickLinks)
        {
            json[StickSchluessel] = StickGehen;
        }
        if (_eigen.Count > 0)
        {
            var knoepfe = new JsonObject();
            foreach (var (aufgabe, knopf) in _eigen.OrderBy(p => Aufgaben.ToList().FindIndex(a => a.Id == p.Key)))
            {
                knoepfe[aufgabe] = knopf;
            }
            json[KnoepfeSchluessel] = knoepfe;
        }
        return json;
    }

    /// <summary>
    /// Patch 2a (Weisung GU-45ax): die Belegung als Text fuer die Karte „Steuerung“ der App (eine Zeile je Aufgabe mit Knopf, dazu die
    /// Sticks), dieselben Namen wie die Tafel „Controller“ im Spiel.
    /// </summary>
    public IEnumerable<string> Zeilen()
    {
        yield return StickGehen == StickLinks ? "Gehen: linker Stick · Kamera: rechter Stick" : "Gehen: rechter Stick · Kamera: linker Stick";
        foreach (var (id, text, _) in Aufgaben)
        {
            if (Knopf(id) is { Length: > 0 } knopf)
            {
                yield return $"{text}: {Anzeige(knopf)}";
            }
        }
    }

    /// <summary>Speichern (Standard = Schluessel entfernen).</summary>
    public bool Speichern(Einstellungen einstellungen) => einstellungen.Aendern(Schreiben);

    /// <summary>In einer Aenderung (Einstellungen.Aendern) setzen.</summary>
    public void Schreiben(JsonObject werte)
    {
        if (IstStandard)
        {
            werte.Remove(Schluessel);
        }
        else
        {
            werte[Schluessel] = AlsJson();
        }
    }
}
