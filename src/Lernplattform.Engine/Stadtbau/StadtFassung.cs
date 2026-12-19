using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Core.Stadtbau;

/// <summary>
/// Phase 13 Welle 1 (Weisung P12-16, Plan <c>Fi-Austausch/anlagen/P12-15_Plan_Phase13.md</c> Abschnitte 5 und 6): eine
/// Fassung einer Stadt als Datei <c>.fistadt</c> (JSON, UTF-8). Dasselbe Format schreibt spaeter das Stadtbau-Werkzeug
/// (Nico 1a: gemeinsamer Teil von Spiel und Werkzeug); das Spiel zeichnet die Stadt aus der Fassung, die
/// <see cref="AktiveFassung"/> nennt.
/// Inhalt: <c>karte</c> (Aufbau wie <c>inhalte/spiel/orte.json</c>: Welt, Orte, Gebaeudemodelle), <c>stadtdaten</c> (wie
/// <c>inhalte_csharp/spiel/stadt.json</c>: Raster, Uhr, Zugaenge, neue Orte, Darstellung), <c>innenraeume</c> (wie
/// <c>inhalte_csharp/spiel/innenraeume.json</c>), <c>laternen</c> (je Laterne Wunschplatz x, z und doppelt, vorher fest im
/// Programm als <c>Nachtlicht.Skizze</c>), <c>beete</c> (fest gesetzte Beete, vorher <c>Nachtlicht.Beete</c>). Die Regeln
/// (Kleingruen streuen, Verkehr, Fest-Deko, Bahnuebergang, Laternen nach <c>Nachtlicht.Regeln</c> an den Strassenrand)
/// bleiben im Programm und gelten fuer jede Fassung.
/// Geprueft wird jede Fassung mit <see cref="StadtbauPruefung"/>; Fassung 0 (die Stadt bis A 0.41.1) ist ein geschuetzter
/// Sollwert (<c>tests/Vergleich/SOLLWERTE.sha256</c>, Sollwert-Aenderung Nr. 13).
/// </summary>
public sealed class StadtFassung
{
    /// <summary>Wert des Felds "format".</summary>
    public const string Format = "fistadt";

    /// <summary>
    /// Hoechste Formatnummer, die dieses Programm liest (eine neuere Datei wird abgelehnt, nie umgeschrieben). 2 seit Welle E4
    /// (A 0.75.0 / S 0.53.0, Weisung P12-247): nur eine Datei mit Arbeitsort einer Quest bekommt 2 (<see cref="FormatFuer"/>),
    /// jede andere bleibt bitgleich bei 1, damit ein aelteres Programm sie weiter liest. 3 seit Welle Nachladen (A 0.82.0 /
    /// S 0.54.0, Weisung P12-280): nur eine Karte groesser als 64 oder mit Stadtteil-Namen (<see cref="Stadtteile"/>). 4 seit
    /// Inhaltspakete W3 (A 0.89.0 / S 0.57.0, Weisung P12-297): nur eine Paket-Stadt (Abschnitt <see cref="StadtPaket.Abschnitt"/>).
    /// 5 seit Welle A 1.10.0 / S 0.64.0 (Weisungen P12-380 bis P12-382): nur eine Stadt mit geaenderten Raeumen des Spiels
    /// (Abschnitt <see cref="SpielRaumErsatz.Abschnitt"/>); jede andere Datei bleibt bitgleich. 6 seit Welle G5a (A 1.50.0 /
    /// S 0.77.0, Weisungen P12-576 c und P12-594): nur eine Stadt mit Texturwahl aus dem Werkzeug (<c>stadtdaten.texturen</c>
    /// oder ein Raum mit <c>bodentextur</c>, <see cref="Texturen.HatWahl"/>). 7 seit Welle G5c (A 1.51.0 / S 0.78.0, Weisung P12-619
    /// Punkt 3): nur eine Stadt mit einer Senke im Gelaende (gemalte Hoehe unter 0, <see cref="Gelaende.HatSenke"/>). 8 seit Welle
    /// A 1.58.0 / S 0.81.0 (Weisungen P12-747 und P12-753): nur eine Stadt, deren Uhr einen Nenner hat (<c>stadtdaten.uhr</c> mit
    /// <see cref="Spiel.Probe.Gehuhr.NennerSchluessel"/>, z. B. 13 Minuten je 105 Schritte); ein aelteres Programm wuerde den Nenner
    /// still uebergehen und 13 Minuten je Schritt rechnen, darum lehnt es die Datei klar ab. 9 seit S 0.83.0 (Weisung P12-1037): nur
    /// eine Stadt mit einer Tuer-Farbe, die es vorher nicht gab (Blau, Grau oder eigene Farbe, <see cref="Spiel.Probe.Gebaeudefarben.HatNeueTuer"/>);
    /// ein aelteres Programm wuerde sie still braun zeichnen.
    /// </summary>
    public const long FormatVersion = 9;

    /// <summary>
    /// Formatnummer, die eine Datei bekommt: 9 mit neuer Tuer-Farbe, sonst 8 mit Nenner der Uhr, sonst 7 mit einer Senke, sonst 6 mit Texturwahl oder gebackenem Licht (Abschnitt "licht", G5b), sonst 5 mit geaenderten Raeumen des Spiels, sonst 4 bei einer Paket-Stadt, sonst 3 bei einer Karte groesser als 64 oder mit
    /// Stadtteil-Namen, sonst 2 mit Arbeitsort, sonst 1 (bitgleich wie vorher).
    /// </summary>
    public static long FormatFuer(PyObjekt? stadtdaten, PyObjekt? karte, object? innenraeume = null, bool licht = false) =>
        Spiel.Probe.Gebaeudefarben.HatNeueTuer(stadtdaten) ? 9 : Spiel.Probe.Gehuhr.HatNenner(stadtdaten) ? 8 : Gelaende.HatSenke(stadtdaten) ? 7 : licht || Texturen.HatWahl(stadtdaten, innenraeume) ? 6 : SpielRaumErsatz.Hat(stadtdaten) ? 5 : StadtPaket.Hat(stadtdaten) ? 4 :
        Stadtteile.GrosseKarte(karte) || Stadtteile.HatNamen(stadtdaten) ? 3 : Questebene.HatArbeitsort(stadtdaten) ? 2 : 1;

    /// <summary>Dateiendung der Fassungen und Exporte.</summary>
    public const string Endung = ".fistadt";

    /// <summary>Die Felder der Datei in ihrer festen Reihenfolge (jedes andere Feld ist ein Fehler).</summary>
    public static readonly string[] Felder =
        ["format", "formatversion", "stadt", "werkzeug", "erstellt", "nachricht", "karte", "stadtdaten", "innenraeume", "laternen", "beete", "pruefsumme"];

    /// <summary>Welle G5b (Weisung P12-597, Nico 1a): Felder, die fehlen duerfen (gebackenes Licht, nur ab Format 6, vor der Pruefsumme).</summary>
    public static readonly string[] FelderWahl = ["licht"];

    /// <summary>Felder des Abschnitts "stadt".</summary>
    public static readonly string[] StadtFelder = ["id", "fassung", "basis"];

    public required string StadtId { get; init; }

    /// <summary>Nummer der Fassung (0 = die Stadt bis A 0.41.1).</summary>
    public required long Nummer { get; init; }

    /// <summary>Fassung, auf der diese aufbaut (null bei Fassung 0 und bei einer leeren Stadt).</summary>
    public long? Basis { get; init; }

    public required string Werkzeug { get; init; }

    /// <summary>Zeitpunkt als Text (ISO 8601 mit Zeitzone, z. B. "2026-11-05T22:30:00+01:00").</summary>
    public required string Erstellt { get; init; }

    public string Nachricht { get; init; } = "";

    public required PyObjekt Karte { get; init; }

    public required PyObjekt Stadtdaten { get; init; }

    public required PyObjekt Innenraeume { get; init; }

    public required IReadOnlyList<(float X, float Z, bool Doppelt)> Laternen { get; init; }

    public required IReadOnlyList<Vector2> Beete { get; init; }

    /// <summary>Welle G5b: gebackenes Licht der Stadt (beim Export im Werkzeug gerechnet); null = ohne Licht.</summary>
    public Lichtkarte? Licht { get; init; }

    /// <summary>Dieselbe Fassung mit <paramref name="licht"/> (Export: das Werkzeug rechnet das Licht zuletzt).</summary>
    public StadtFassung MitLicht(Lichtkarte? licht) => new()
    {
        StadtId = StadtId,
        Nummer = Nummer,
        Basis = Basis,
        Werkzeug = Werkzeug,
        Erstellt = Erstellt,
        Nachricht = Nachricht,
        Karte = Karte,
        Stadtdaten = Stadtdaten,
        Innenraeume = Innenraeume,
        Laternen = Laternen,
        Beete = Beete,
        Licht = licht,
    };

    /// <summary>Dateiname einer Fassung im Ordner <c>inhalte_csharp/spiel/stadtbau/</c>.</summary>
    public static string Dateiname(string stadtId, long nummer) =>
        string.Create(CultureInfo.InvariantCulture, $"{stadtId}_fassung{nummer}{Endung}");

    /// <summary>
    /// Die Spielinhalte mit der Karte dieser Fassung statt <c>orte.json</c> (eine Kopie; alle anderen Abschnitte bleiben
    /// dieselben Objekte).
    /// </summary>
    public PyObjekt MitKarte(PyObjekt inhalt)
    {
        var neu = new PyObjekt();
        foreach (var (k, v) in inhalt)
        {
            neu.Add(k, k == "orte" ? Karte : v);
        }
        return neu;
    }

    /// <summary>Die Fassung als Objekt ohne Pruefsumme (Reihenfolge der Felder fest).</summary>
    private PyObjekt OhnePruefsumme()
    {
        var o = new PyObjekt
        {
        { "format", Format },
        { "formatversion", FormatFuer(Stadtdaten, Karte, Innenraeume, Licht is not null) },
        { "stadt", new PyObjekt { { "id", StadtId }, { "fassung", Nummer }, { "basis", Basis } } },
        { "werkzeug", Werkzeug },
        { "erstellt", Erstellt },
        { "nachricht", Nachricht },
        { "karte", Karte },
        { "stadtdaten", Stadtdaten },
        { "innenraeume", Innenraeume },
        { "laternen", Laternen.Select(l => (object?)new List<object?> { Zahl(l.X), Zahl(l.Z), l.Doppelt }).ToList() },
        { "beete", Beete.Select(b => (object?)new List<object?> { Zahl(b.X), Zahl(b.Y) }).ToList() },
        };
        if (Licht is not null)
        {
            o.Add("licht", Licht.AlsDaten());
        }
        return o;
    }

    /// <summary>float als kuerzeste Dezimalzahl (0.65f wird 0.65, nicht 0.6499999761581421), ganze Werte als x.0 wie Python.</summary>
    private static double Zahl(float f) => double.Parse(f.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

    /// <summary>
    /// Pruefsumme "sha256:&lt;hex&gt;" ueber den Inhalt ohne das Feld "pruefsumme" (json.dumps kompakt mit sortierten
    /// Schluesseln, UTF-8).
    /// </summary>
    public static string Pruefsumme(PyObjekt ohnePruefsumme) =>
        "sha256:" + Convert.ToHexStringLower(SHA256.HashData(PythonJson.Utf8(PythonJson.Text(ohnePruefsumme, sortiert: true))));

    /// <summary>
    /// Die Datei: je Feld eine Zeile (lesbar, und eine Aenderung zeigt im Vergleich das betroffene Feld), Werte wie Pythons
    /// json.dumps mit Standard-Trennzeichen, am Ende ein Zeilenumbruch.
    /// </summary>
    public byte[] Schreiben()
    {
        var objekt = OhnePruefsumme();
        objekt.Add("pruefsumme", Pruefsumme(objekt));
        var text = new StringBuilder("{\n");
        for (var i = 0; i < objekt.Count; i++)
        {
            text.Append(' ').Append(PythonJson.Standard(objekt[i].Key)).Append(": ").Append(PythonJson.Standard(objekt[i].Value));
            text.Append(i + 1 < objekt.Count ? ",\n" : "\n");
        }
        text.Append("}\n");
        return PythonJson.Utf8(text.ToString());
    }

    /// <summary>
    /// Welle G5b (Weisung P12-597, Nico 1a): neue Fassung <paramref name="nummer"/> aus der Datei <paramref name="alt"/> mit
    /// gebackenem Licht. Alle Bytes der alten Datei bleiben, nur der Kopf ("formatversion" 6, "fassung") und die Pruefsumme
    /// sind neu, und die Zeile "licht" steht vor der Pruefsumme (wie <see cref="Schreiben"/> sie schreibt).
    /// </summary>
    public static byte[] MitLichtDatei(byte[] alt, long nummer, Lichtkarte licht)
    {
        var text = Encoding.UTF8.GetString(alt);
        var gelesen = Lesen(alt);
        string Ersetzen(string t, string von, string nach)
        {
            var i = t.IndexOf(von, StringComparison.Ordinal);
            return i < 0 || t.IndexOf(von, i + 1, StringComparison.Ordinal) >= 0 ? throw new StadtbauFehler(["Kopf nicht eindeutig: " + von]) : t[..i] + nach + t[(i + von.Length)..];
        }
        var formatAlt = FormatFuer(gelesen.Stadtdaten, gelesen.Karte, gelesen.Innenraeume);
        text = Ersetzen(text, "\n \"formatversion\": " + formatAlt.ToString(CultureInfo.InvariantCulture) + ",\n", "\n \"formatversion\": 6,\n");
        text = Ersetzen(text, "\"fassung\": " + gelesen.Nummer.ToString(CultureInfo.InvariantCulture) + ",", "\"fassung\": " + nummer.ToString(CultureInfo.InvariantCulture) + ",");
        var stelle = text.LastIndexOf("\n \"pruefsumme\": ", StringComparison.Ordinal);
        text = text[..(stelle + 1)] + " \"licht\": " + PythonJson.Standard(licht.AlsDaten()) + ",\n" + text[(stelle + 1)..];
        var roh = (PyObjekt)Py.Lesen(Encoding.UTF8.GetBytes(text))!;
        var ohne = new PyObjekt();
        foreach (var (k, v) in roh)
        {
            if (k != "pruefsumme")
            {
                ohne.Add(k, v);
            }
        }
        text = Ersetzen(text, (string)roh["pruefsumme"]!, Pruefsumme(ohne));
        return Encoding.UTF8.GetBytes(text);
    }

    /// <summary>Liest eine Datei; jeder Fund der Formatpruefung ist ein Fehler (<see cref="StadtbauFehler"/> mit allen Funden).</summary>
    public static StadtFassung Lesen(ReadOnlySpan<byte> datei)
    {
        object? roh;
        try
        {
            roh = Py.Lesen(datei);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new StadtbauFehler(["Die Datei ist kein gültiges JSON."]);
        }
        var funde = StadtbauPruefung.Format(roh);
        if (funde.Count > 0)
        {
            throw new StadtbauFehler(funde);
        }
        var d = (PyObjekt)roh!;
        var stadt = (PyObjekt)d["stadt"]!;
        return new StadtFassung
        {
            StadtId = (string)stadt["id"]!,
            Nummer = Py.Int(stadt["fassung"]),
            Basis = stadt["basis"] is null ? null : Py.Int(stadt["basis"]),
            Werkzeug = (string)d["werkzeug"]!,
            Erstellt = (string)d["erstellt"]!,
            Nachricht = (string)d["nachricht"]!,
            Karte = (PyObjekt)d["karte"]!,
            Stadtdaten = (PyObjekt)d["stadtdaten"]!,
            Innenraeume = (PyObjekt)d["innenraeume"]!,
            Laternen = [.. ((List<object?>)d["laternen"]!).Select(l => (List<object?>)l!).Select(l => ((float)Py.F(l[0]), (float)Py.F(l[1]), (bool)l[2]!))],
            Beete = [.. ((List<object?>)d["beete"]!).Select(b => (List<object?>)b!).Select(b => new Vector2((float)Py.F(b[0]), (float)Py.F(b[1])))],
            Licht = d.Any(p => p.Key == "licht") ? Lichtkarte.Lesen(d["licht"]).Karte : null,
        };
    }
}

/// <summary>Eine Fassung ist nicht lesbar oder verletzt eine Regel; <see cref="Funde"/> nennt jeden Grund in einfachen Worten.</summary>
public sealed class StadtbauFehler(IReadOnlyList<string> funde) : IOException("Stadt-Fassung ungültig: " + string.Join(" | ", funde))
{
    public IReadOnlyList<string> Funde { get; } = funde;
}
