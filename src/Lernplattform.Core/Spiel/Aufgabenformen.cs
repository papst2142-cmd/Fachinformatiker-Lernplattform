using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.PyFormat;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// Die vier neuen Aufgabenformen der Fachrichtungen (Weisung P12-498 Punkt 3, Plan P12-318 Abschnitt 2):
/// Luecke fuellen, Reihenfolge, Zeile markieren, Tabelle ausfuellen. Nur der Kern: Aufbau pruefen
/// (<see cref="Probleme"/>, nie eine Ausnahme, auch bei kaputten Paketdaten), Antwort bewerten
/// (<see cref="Pruefen"/>, <see cref="AntwortProbleme"/>) und die Loesung (<see cref="Loesung"/>).
/// <para>Die Formen gibt es nur in den Aufgaben einer Fachrichtung (Abschnitt <c>spiel.json</c> des Pakets).
/// Der Inhalt der App (FISI) kennt sie nicht: <see cref="SpielPruefung.Aufgabentypen"/> bleibt wie Python.
/// Bewertet wird wie beim Formular: richtig nur, wenn alles stimmt; die Zahl der Fehler und die
/// Saetze dazu stehen im Ergebnis (Teilpunkte gibt es nicht, keine neue Bewertungsart).</para>
/// </summary>
public static partial class Aufgabenformen
{
    public const string Luecke = "luecke";
    public const string Reihenfolge = "reihenfolge";
    public const string Markieren = "markieren";
    public const string Tabelle = "tabelle";

    /// <summary>Die vier Formen.</summary>
    public static readonly IReadOnlyList<string> Typen = [Luecke, Reihenfolge, Markieren, Tabelle];

    /// <summary>Hoechstens so viele Zeichen je Codezeile, Schritt oder Zelle (Handy, wie MAX_OPTION_CHARS).</summary>
    public const int MaxZeile = SpielPruefung.MaxOption;

    public const int MaxLuecken = 6;
    public const int MaxCodezeilen = 30;
    public const int MinSchritte = 3;
    public const int MaxSchritte = 8;
    public const int MaxSpalten = 5;
    public const int MaxTabellenzeilen = 12;
    public const int MinOptionen = 2;
    public const int MaxOptionen = 6;

    /// <summary>Laengstes Stueck einer Codezeile ohne Umbruchstelle (Zeichen, Marken als [n]); laengere Stuecke lehnt die Pruefung ab.</summary>
    public const int MaxTeilstueck = 24;

    /// <summary>Zeichen, nach denen eine Codezeile umbrechen darf (Nico P12-504: nur nach ( , . und Leerzeichen, nie im Wort).</summary>
    public const string Umbruchstellen = "(,. ";

    /// <summary>Codezeile zum Zeigen: Marken <c>[[n]]</c> als <c>[n]</c>.</summary>
    public static string Anzeige(string zeile) => LueckeMarke().Replace(zeile, "[$1]");

    /// <summary>Codezeile fuer den Screenreader: ohne Einzug, Marken als „Lücke n“.</summary>
    public static string Vorlesen(string zeile) => LueckeMarke().Replace(zeile.Trim(), "Lücke $1");

    /// <summary>
    /// Die Stuecke einer Zeile (ohne Einzug), zwischen denen umgebrochen werden darf: jedes endet nach ( , . oder einem
    /// Leerzeichen (Leerzeichen bleiben am Ende ihres Stuecks). Zusammen ergeben sie genau den Text.
    /// </summary>
    public static List<string> Teilstuecke(string text)
    {
        var stuecke = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var naechstes = i + 1 < text.Length ? text[i + 1] : '\0';
            // Leerzeichen-Folgen bleiben zusammen; nach ( , . nur, wenn nicht noch ein Leerzeichen folgt
            if (Umbruchstellen.Contains(text[i]) && naechstes != ' ')
            {
                stuecke.Add(text[start..(i + 1)]);
                start = i + 1;
            }
        }
        if (start < text.Length)
        {
            stuecke.Add(text[start..]);
        }
        return stuecke;
    }

    /// <summary>Einzug einer Zeile (fuehrende Leerzeichen).</summary>
    public static int Einzug(string zeile) => zeile.Length - zeile.TrimStart(' ').Length;

    /// <summary>Laengstes Teilstueck einer Zeile in Zeichen (ohne Leerzeichen am Ende).</summary>
    public static int LaengstesStueck(string zeile) =>
        Teilstuecke(Anzeige(zeile).TrimStart(' ')).Select(t => Laenge(t.TrimEnd(' '))).DefaultIfEmpty(0).Max();

    /// <summary>Ist der Typ eine der vier Formen?</summary>
    public static bool IstForm(object? typ) => typ is string s && Typen.Contains(s);

    /// <summary>Kennzeichen einer Luecke im Code: <c>[[1]]</c>, <c>[[2]]</c> ...</summary>
    [GeneratedRegex(@"\[\[(\d+)\]\]")]
    private static partial Regex LueckeMarke();

    /// <summary>Die Nummern der Lueckenmarken einer Codezeile, in Lesereihenfolge.</summary>
    public static IEnumerable<int> Marken(string zeile) =>
        LueckeMarke().Matches(zeile).Select(m => int.TryParse(m.Groups[1].Value, out var n) ? n : -1);

    // -- Aufbau pruefen -------------------------------------------------------

    /// <summary>Aufbau einer Aufgabe dieser Formen; leer = in Ordnung. Fremde Typen: leer.</summary>
    public static List<string> Probleme(PyObjekt auftrag)
    {
        var p = new List<string>();
        switch (SpielDaten.Get(auftrag, "typ"))
        {
            case Luecke:
                LueckeAufbau(auftrag, p);
                break;
            case Reihenfolge:
                ReihenfolgeAufbau(auftrag, p);
                break;
            case Markieren:
                MarkierenAufbau(auftrag, p);
                break;
            case Tabelle:
                TabelleAufbau(auftrag, p);
                break;
        }
        return p;
    }

    private static int Laenge(string s) => s.EnumerateRunes().Count();

    private static List<string>? Texte(object? wert) =>
        wert is List<object?> liste && liste.All(t => t is string) ? [.. liste.Cast<string>()] : null;

    private static void TexteOk(List<string> texte, string was, List<string> p, bool leerErlaubt = false, bool code = false)
    {
        foreach (var t in texte)
        {
            if (code && LaengstesStueck(t) > MaxTeilstueck)
            {
                p.Add(Prozent("%s: Stueck ohne Umbruchstelle laenger als %d Zeichen (Handy): %s", was, (long)MaxTeilstueck, t));
            }
            if (!leerErlaubt && t.Trim().Length == 0)
            {
                p.Add(Prozent("%s: leerer Eintrag", was));
            }
            if (Laenge(t) > MaxZeile)
            {
                p.Add(Prozent("%s: laenger als %d Zeichen (Handy): %s", was, (long)MaxZeile, t));
            }
        }
    }

    private static bool Doppelt(IReadOnlyCollection<string> werte) => werte.Distinct(StringComparer.Ordinal).Count() != werte.Count;

    /// <summary>Optionen einer Luecke oder Zelle: 2 bis 6 verschiedene Texte, die Loesung steht darin.</summary>
    private static void OptionenOk(object? optionen, object? soll, string was, List<string> p)
    {
        var liste = Texte(optionen);
        if (liste is null || liste.Count < MinOptionen || liste.Count > MaxOptionen || Doppelt(liste))
        {
            p.Add(Prozent("%s: braucht %d bis %d verschiedene Antworten (Text)", was, (long)MinOptionen, (long)MaxOptionen));
            return;
        }
        TexteOk(liste, was, p);
        if (soll is not string s || !liste.Contains(s))
        {
            p.Add(Prozent("%s: richtige Antwort steht nicht in den Optionen", was));
        }
    }

    private static void LueckeAufbau(PyObjekt a, List<string> p)
    {
        var code = Texte(SpielDaten.Get(a, "code"));
        if (code is null || code.Count == 0 || code.Count > MaxCodezeilen)
        {
            p.Add(Prozent("Luecke: 'code' braucht 1 bis %d Zeilen (Text)", (long)MaxCodezeilen));
            code = [];
        }
        TexteOk(code, "Luecke: Codezeile", p, leerErlaubt: true, code: true);
        var luecken = SpielDaten.Get(a, "luecken") as List<object?>;
        if (luecken is null || luecken.Count == 0 || luecken.Count > MaxLuecken)
        {
            p.Add(Prozent("Luecke: 'luecken' braucht 1 bis %d Eintraege", (long)MaxLuecken));
            luecken = [];
        }
        for (var i = 0; i < luecken.Count; i++)
        {
            var was = Prozent("Luecke %d", (long)(i + 1));
            if (luecken[i] is not PyObjekt l)
            {
                p.Add(was + ": Eintrag ist kein Objekt");
                continue;
            }
            foreach (var feld in l.Select(e => e.Key).Where(k => k is not ("optionen" or "antwort")))
            {
                p.Add(Prozent("%s: unbekanntes Feld '%s'", was, feld));
            }
            OptionenOk(SpielDaten.Get(l, "optionen"), SpielDaten.Get(l, "antwort"), was, p);
        }
        var marken = code.SelectMany(Marken).ToList();
        var erwartet = Enumerable.Range(1, luecken.Count).ToList();
        if (!marken.SequenceEqual(erwartet))
        {
            p.Add(Prozent("Luecke: im Code muessen die Marken [[1]] bis [[%d]] je einmal und der Reihe nach stehen", (long)luecken.Count));
        }
    }

    private static void ReihenfolgeAufbau(PyObjekt a, List<string> p)
    {
        var schritte = Texte(SpielDaten.Get(a, "schritte"));
        if (schritte is null || schritte.Count < MinSchritte || schritte.Count > MaxSchritte || Doppelt(schritte))
        {
            p.Add(Prozent("Reihenfolge: 'schritte' braucht %d bis %d verschiedene Schritte (Text)", (long)MinSchritte, (long)MaxSchritte));
            return;
        }
        TexteOk(schritte, "Reihenfolge: Schritt", p);
        if (Py.Hat(a, "start"))
        {
            var start = SpielDaten.Get(a, "start") as List<object?>;
            var zahlen = start?.Select(z => z is long n ? n : -1L).ToList();
            if (zahlen is null || !zahlen.Order().SequenceEqual(Enumerable.Range(0, schritte.Count).Select(n => (long)n)))
            {
                p.Add("Reihenfolge: 'start' muss jede Stelle 0 bis n-1 genau einmal nennen");
            }
            else if (zahlen.Select((z, i) => z == i).All(x => x))
            {
                p.Add("Reihenfolge: 'start' ist schon die Loesung");
            }
        }
    }

    private static void MarkierenAufbau(PyObjekt a, List<string> p)
    {
        var zeilen = Texte(SpielDaten.Get(a, "zeilen"));
        if (zeilen is null || zeilen.Count < 2 || zeilen.Count > MaxCodezeilen)
        {
            p.Add(Prozent("Markieren: 'zeilen' braucht 2 bis %d Zeilen (Text)", (long)MaxCodezeilen));
            return;
        }
        TexteOk(zeilen, "Markieren: Zeile", p, leerErlaubt: true, code: true);
        var falsch = SpielDaten.Get(a, "falsch") as List<object?>;
        var nummern = falsch?.Select(z => z is long n ? n : 0L).ToList();
        if (nummern is null || nummern.Count == 0 || nummern.Count >= zeilen.Count
            || nummern.Any(n => n < 1 || n > zeilen.Count) || nummern.Distinct().Count() != nummern.Count)
        {
            p.Add("Markieren: 'falsch' braucht 1 bis n-1 verschiedene Zeilennummern (ab 1)");
            return;
        }
        if (nummern.Any(n => zeilen[(int)n - 1].Trim().Length == 0))
        {
            p.Add("Markieren: eine fehlerhafte Zeile ist leer");
        }
    }

    private static void TabelleAufbau(PyObjekt a, List<string> p)
    {
        var spalten = Texte(SpielDaten.Get(a, "spalten"));
        if (spalten is null || spalten.Count < 2 || spalten.Count > MaxSpalten || Doppelt(spalten))
        {
            p.Add(Prozent("Tabelle: 'spalten' braucht 2 bis %d verschiedene Ueberschriften (Text)", (long)MaxSpalten));
            return;
        }
        TexteOk(spalten, "Tabelle: Ueberschrift", p);
        var optionen = SpielDaten.Get(a, "optionen");
        var zeilen = SpielDaten.Get(a, "zeilen") as List<object?>;
        if (zeilen is null || zeilen.Count < 2 || zeilen.Count > MaxTabellenzeilen)
        {
            p.Add(Prozent("Tabelle: 'zeilen' braucht 2 bis %d Zeilen", (long)MaxTabellenzeilen));
            return;
        }
        var felder = 0;
        for (var z = 0; z < zeilen.Count; z++)
        {
            if (zeilen[z] is not List<object?> zellen || zellen.Count != spalten.Count)
            {
                p.Add(Prozent("Tabelle Zeile %d: braucht genau %d Zellen", (long)(z + 1), (long)spalten.Count));
                continue;
            }
            for (var s = 0; s < zellen.Count; s++)
            {
                var was = Prozent("Tabelle Zeile %d, Spalte %d", (long)(z + 1), (long)(s + 1));
                switch (zellen[s])
                {
                    case string text:
                        TexteOk([text], was, p, leerErlaubt: true);
                        break;
                    case PyObjekt feld:
                        felder++;
                        foreach (var k in feld.Select(e => e.Key).Where(k => k is not ("soll" or "optionen")))
                        {
                            p.Add(Prozent("%s: unbekanntes Feld '%s'", was, k));
                        }
                        OptionenOk(SpielDaten.Get(feld, "optionen", optionen), SpielDaten.Get(feld, "soll"), was, p);
                        break;
                    default:
                        p.Add(was + ": Zelle ist weder Text noch Feld");
                        break;
                }
            }
        }
        if (felder == 0)
        {
            p.Add("Tabelle: keine Zelle zum Ausfuellen");
        }
    }

    // -- Antwort ---------------------------------------------------------------

    private static List<object?> AlsListe(object? antwort) => antwort as List<object?> ?? [];

    /// <summary>Die Felder einer Tabelle in Lesereihenfolge: (Zeile, Spalte, Soll, Optionen).</summary>
    public static List<(int Zeile, int Spalte, string Soll, List<string> Optionen)> Felder(PyObjekt auftrag)
    {
        var ergebnis = new List<(int, int, string, List<string>)>();
        var optionen = SpielDaten.Get(auftrag, "optionen");
        var zeilen = SpielDaten.Liste(auftrag["zeilen"]);
        for (var z = 0; z < zeilen.Count; z++)
        {
            var zellen = SpielDaten.Liste(zeilen[z]);
            for (var s = 0; s < zellen.Count; s++)
            {
                if (zellen[s] is PyObjekt feld)
                {
                    ergebnis.Add((z, s, Py.Str(feld["soll"]), Texte(SpielDaten.Get(feld, "optionen", optionen))!));
                }
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// Die Reihenfolge, in der die Schritte zu Beginn stehen (Stellen der Loesung): <c>start</c> oder eine feste
    /// Mischung aus der Kennung (gleich auf jedem Geraet, nie schon die Loesung).
    /// </summary>
    public static List<int> Startfolge(PyObjekt auftrag)
    {
        var n = SpielDaten.Liste(auftrag["schritte"]).Count;
        if (SpielDaten.Get(auftrag, "start") is List<object?> start)
        {
            return [.. start.Select(z => (int)(long)z!)];
        }
        var id = Py.Str(SpielDaten.Get(auftrag, "id", ""));
        var folge = Enumerable.Range(0, n).OrderBy(i => Streuwert(id + "#" + i)).ThenBy(i => i).ToList();
        if (folge.Select((z, i) => z == i).All(x => x))
        {
            folge.Add(folge[0]);
            folge.RemoveAt(0);
        }
        return folge;
    }

    /// <summary>FNV-1a (32 Bit) ueber UTF-8: fest auf jedem Geraet (string.GetHashCode wechselt je Start).</summary>
    private static uint Streuwert(string text)
    {
        var h = 2166136261u;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(text))
        {
            h = unchecked((h ^ b) * 16777619u);
        }
        return h;
    }

    /// <summary>Die richtige Antwort (Form wie die Antwort der Oberflaeche).</summary>
    public static List<object?> Loesung(PyObjekt auftrag) => Py.Str(auftrag["typ"]) switch
    {
        Luecke => [.. SpielDaten.Liste(auftrag["luecken"]).Select(l => SpielDaten.Objekt(l)["antwort"])],
        Reihenfolge => [.. SpielDaten.Liste(auftrag["schritte"])],
        Markieren => [.. SpielDaten.Liste(auftrag["falsch"]).Order(Comparer<object?>.Create((x, y) => ((long)x!).CompareTo((long)y!)))],
        Tabelle => [.. Felder(auftrag).Select(f => (object?)f.Soll)],
        _ => throw new InvalidDataException("keine neue Form: " + Py.Str(auftrag["typ"])),
    };

    /// <summary>
    /// Saetze zu den Fehlern einer Antwort (leer = richtig). Antworten: Luecke = gewaehlte Texte je Luecke,
    /// Reihenfolge = Schritte in der gelegten Folge, Markieren = markierte Zeilennummern (ab 1),
    /// Tabelle = gewaehlte Texte je Feld in Lesereihenfolge (null = leer).
    /// </summary>
    public static List<string> AntwortProbleme(PyObjekt auftrag, object? antwort)
    {
        var liste = AlsListe(antwort);
        var p = new List<string>();
        switch (Py.Str(auftrag["typ"]))
        {
            case Luecke:
                var luecken = SpielDaten.Liste(auftrag["luecken"]);
                for (var i = 0; i < luecken.Count; i++)
                {
                    var wahl = i < liste.Count ? liste[i] : null;
                    if (wahl is null)
                    {
                        p.Add(Prozent("Lücke %d ist noch leer.", (long)(i + 1)));
                    }
                    else if (!Py.Gleich(wahl, SpielDaten.Objekt(luecken[i])["antwort"]))
                    {
                        p.Add(Prozent("Lücke %d ist falsch gefüllt.", (long)(i + 1)));
                    }
                }
                break;
            case Reihenfolge:
                var schritte = SpielDaten.Liste(auftrag["schritte"]);
                var gueltig = liste.Count == schritte.Count && liste.All(s => s is string)
                    && liste.Cast<string>().Order(StringComparer.Ordinal).SequenceEqual(schritte.Cast<string>().Order(StringComparer.Ordinal));
                if (!gueltig)
                {
                    p.Add("Die Schritte sind unvollständig.");
                    break;
                }
                for (var i = 0; i < schritte.Count; i++)
                {
                    if (!Py.Gleich(liste[i], schritte[i]))
                    {
                        p.Add(Prozent("Schritt %d steht an der falschen Stelle.", (long)(i + 1)));
                    }
                }
                break;
            case Markieren:
                var falsch = SpielDaten.Liste(auftrag["falsch"]).Select(z => (long)z!).ToHashSet();
                var markiert = liste.OfType<long>().ToHashSet();
                var anzahl = SpielDaten.Liste(auftrag["zeilen"]).Count;
                for (var z = 1L; z <= anzahl; z++)
                {
                    if (falsch.Contains(z) && !markiert.Contains(z))
                    {
                        p.Add(Prozent("Zeile %d enthält einen Fehler und ist nicht markiert.", z));
                    }
                    else if (!falsch.Contains(z) && markiert.Contains(z))
                    {
                        p.Add(Prozent("Zeile %d ist richtig, aber markiert.", z));
                    }
                }
                break;
            case Tabelle:
                var felder = Felder(auftrag);
                var spalten = SpielDaten.Liste(auftrag["spalten"]);
                for (var i = 0; i < felder.Count; i++)
                {
                    var wahl = i < liste.Count ? liste[i] : null;
                    var (zeile, spalte, soll, _) = felder[i];
                    if (wahl is null)
                    {
                        p.Add(Prozent("Zeile %d, Spalte „%s“ ist noch leer.", (long)(zeile + 1), spalten[spalte]));
                    }
                    else if (!Py.Gleich(wahl, soll))
                    {
                        p.Add(Prozent("Zeile %d, Spalte „%s“ ist falsch.", (long)(zeile + 1), spalten[spalte]));
                    }
                }
                break;
            default:
                throw new InvalidDataException("keine neue Form: " + Py.Str(auftrag["typ"]));
        }
        return p;
    }

    /// <summary>Wie check_answer: (richtig, Anzahl Fehler). Richtig nur, wenn alles stimmt.</summary>
    public static (bool Richtig, long Fehler) Pruefen(PyObjekt auftrag, object? antwort)
    {
        var p = AntwortProbleme(auftrag, antwort);
        return (p.Count == 0, p.Count);
    }

    /// <summary>
    /// Erste Zeile des Ergebnisses einer falschen Antwort (Nicos Frage 4 in P12-324, Empfehlung a: richtig nur, wenn alles
    /// stimmt, der Satz sagt, wie viele Teile richtig waren). <paramref name="fehler"/> = Feld <c>fehler</c> des Ereignisses.
    /// </summary>
    public static string ErgebnisZeile(PyObjekt auftrag, long fehler)
    {
        var (einzahl, mehrzahl, alle) = Py.Str(auftrag["typ"]) switch
        {
            Luecke => ("Lücke", "Lücken", SpielDaten.Liste(auftrag["luecken"]).Count),
            Reihenfolge => ("Schritt", "Schritten", SpielDaten.Liste(auftrag["schritte"]).Count),
            Markieren => ("fehlerhafte Zeile", "fehlerhaften Zeilen", SpielDaten.Liste(auftrag["falsch"]).Count),
            Tabelle => ("Feld", "Feldern", Felder(auftrag).Count),
            _ => throw new InvalidDataException("keine neue Form: " + Py.Str(auftrag["typ"])),
        };
        if (Py.Str(auftrag["typ"]) == Markieren)
        {
            return Prozent("Leider nicht ganz: %d %s.", fehler, fehler == 1 ? "Zeile ist falsch markiert" : "Zeilen sind falsch markiert");
        }
        var richtig = Math.Max(0, alle - fehler);
        return Prozent("Leider nicht ganz: %d von %d %s %s richtig.", richtig, (long)alle, alle == 1 ? einzahl : mehrzahl, richtig == 1 ? "ist" : "sind");
    }

    /// <summary>
    /// Wie viele Teile richtig sind (fuer den Hinweis nach dem Einreichen): (richtig, alle). Teile sind die Luecken, die
    /// Stellen der Schritte, die fehlerhaften Zeilen (falsche Marken ziehen ab, nie unter 0) und die Felder der Tabelle.
    /// </summary>
    public static (int Richtig, int Alle) Teile(PyObjekt auftrag, object? antwort)
    {
        var alle = Py.Str(auftrag["typ"]) switch
        {
            Luecke => SpielDaten.Liste(auftrag["luecken"]).Count,
            Reihenfolge => SpielDaten.Liste(auftrag["schritte"]).Count,
            // Markieren: Teile sind die fehlerhaften Zeilen; jede falsche Marke kostet einen gefundenen Fehler
            Markieren => SpielDaten.Liste(auftrag["falsch"]).Count,
            Tabelle => Felder(auftrag).Count,
            _ => throw new InvalidDataException("keine neue Form: " + Py.Str(auftrag["typ"])),
        };
        var fehler = AntwortProbleme(auftrag, antwort);
        // "unvollstaendig" bei der Reihenfolge zaehlt alle Schritte als falsch
        var falsch = fehler.Count == 1 && fehler[0] == "Die Schritte sind unvollständig." ? alle : fehler.Count;
        return (Math.Max(0, alle - falsch), alle);
    }
}
