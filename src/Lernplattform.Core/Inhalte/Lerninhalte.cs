using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Inhalte;

/// <summary>Art eines Lerninhalts (Python: KARTEIKARTEN, QUIZ_QUESTIONS, SZENARIEN, AP1_SZENARIEN, PROJEKTARBEITEN).</summary>
public enum InhaltArt
{
    Karteikarte,
    Quizfrage,
    Ap2Szenario,
    Ap1Szenario,
    Testprojekt,
}

/// <summary>Ein Thema eines Fachbereichs (inhalte/themen.json).</summary>
public sealed record Thema(string Id, string Name, string Kurz, string Fachbereich);

/// <summary>
/// Ein Lerninhalt nach dem Laden wie in Python (load_content): Fachbereich als
/// voller Name, Zeilenlisten der Textfelder zu einem Text verbunden. Alle Felder
/// der JSON-Datei bleiben in <see cref="Daten"/> erhalten (auch spaeter
/// hinzugekommene), die haeufigen Felder gibt es als Eigenschaften.
/// </summary>
public sealed class Lerninhalt
{
    internal Lerninhalt(InhaltArt art, int nummer, JsonObject daten)
    {
        Art = art;
        Nummer = nummer;
        Daten = daten;
    }

    public InhaltArt Art { get; }

    /// <summary>Position in der Gesamtliste ab 1 (wie "Nr." in den Pruefmeldungen; der Lernstand speichert Index = Nummer - 1).</summary>
    public int Nummer { get; }

    /// <summary>Alle Felder des Eintrags nach dem Umwandeln.</summary>
    public JsonObject Daten { get; }

    public string? Fachbereich => Text("cat");

    public string? Thema => Text("thema");

    /// <summary>Fragetext (Karteikarte, Quizfrage).</summary>
    public string? Frage => Text("q");

    /// <summary>Titel (Szenario, Testprojekt).</summary>
    public string? Titel => Text("title");

    /// <summary>Richtige Antwort (Karteikarte, Quizfrage).</summary>
    public string? Antwort => Text("a");

    /// <summary>Szenario-Thema (Feld "theme").</summary>
    public string? SzenarioThema => Text("theme");

    public IReadOnlyList<string> Optionen => Liste("options");

    /// <summary>Fachrichtung; ohne Feld "fachrichtung" gilt Systemintegration.</summary>
    public string Fachrichtung => Text(Fachrichtungen.Feld) ?? Fachrichtungen.Vorgabe;

    /// <summary>
    /// Phase 9 W2: wer den Inhalt sieht, "gemeinsam" (alle Fachrichtungen) oder eine Fachrichtung
    /// (si, ae, dpa, dv). Bisherige Inhalte nach einteilung_bisher.json (ohne Eintrag si), neue
    /// Inhalte aus inhalte_csharp/lernen nach ihrem Feld "fachrichtung".
    /// </summary>
    public string Zugehoerigkeit { get; internal set; } = Fachrichtungen.Vorgabe;

    /// <summary>
    /// Welle A 1.30.0 (Sammelliste 484): Platzhalter <c>{"fachrichtung": "si", "im_paket": true}</c> einer bisherigen Liste. Er
    /// haelt die Stelle (die Nummer aller anderen bleibt), wird nie gezeigt und kommt mit dem Paket lernen_si.
    /// </summary>
    public bool ImPaket => Daten["im_paket"] is JsonValue v && v.GetValueKind() == JsonValueKind.True;

    /// <summary>
    /// U525 (Plan U525-11 Schritt 5): Platzhalter <c>{"fachrichtung": "ae", "entfernt": true}</c> einer alten Aufgabe, die durch
    /// eine Uebungsaufgabe 2026 ersetzt wurde. Er haelt die Stelle (Lernstand-Nummern bleiben), wird nie gezeigt, nie angeboten und
    /// zaehlt nirgends; die Gesamtlisten (<c>Ap2SzenarienFuer</c>, <c>Ap1Szenarien</c>) behalten ihn, nur die Sicht laesst ihn weg.
    /// </summary>
    public bool Entfernt => Lerninhalte.IstEntfernt(Daten);

    /// <summary>Sieht die Fachrichtung <paramref name="fachrichtung"/> diesen Inhalt? (ein Platzhalter nie, ein entfernter nie)</summary>
    public bool SichtbarFuer(string fachrichtung) =>
        (Zugehoerigkeit == Fachrichtungen.Gemeinsam || Zugehoerigkeit == fachrichtung) && !ImPaket && !Entfernt;

    /// <summary>Textwert eines Feldes oder null, wenn es fehlt oder kein Text ist.</summary>
    public string? Text(string feld) =>
        Daten[feld] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

    /// <summary>Texte einer Liste (fehlendes Feld = leere Liste).</summary>
    public IReadOnlyList<string> Liste(string feld) =>
        Daten[feld] is JsonArray a
            ? a.Select(x => x is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : x?.ToJsonString() ?? "")
                .ToList()
            : [];
}

/// <summary>
/// Datenmodell der Lerninhalte (Phase 1, K1): laedt die JSON-Dateien aus
/// "inhalte" genau wie die Python-Linie (fisi_core.load_content,
/// build_quiz_database, _load_topics, fisi_rahmenplan._load). Die Dateien
/// werden nur gelesen, nie veraendert.
/// </summary>
public sealed partial class Lerninhalte
{
    /// <summary>Felder, die in den JSON-Dateien auch als Liste von Zeilen stehen duerfen (TEXT_FIELDS).</summary>
    public static readonly IReadOnlyList<string> TextFelder = ["text", "solution", "ausgangssituation", "auftrag", "a_full", "exp"];

    private Lerninhalte()
    {
    }

    public string Ordner { get; private init; } = "";

    public IReadOnlyList<Lerninhalt> Karteikarten { get; private init; } = [];

    /// <summary>Feste Quizfragen plus erzeugte Aufgaben (build_quiz_database).</summary>
    public IReadOnlyList<Lerninhalt> Quizfragen { get; private init; } = [];

    /// <summary>Anzahl der festen Quizfragen aus quizfragen.json (dahinter folgen die erzeugten).</summary>
    public int AnzahlQuizfragenDatei { get; private init; }

    public IReadOnlyList<Lerninhalt> Ap2Szenarien { get; private init; } = [];

    public IReadOnlyList<Lerninhalt> Ap1Szenarien { get; private init; } = [];

    public IReadOnlyList<Lerninhalt> Testprojekte { get; private init; } = [];

    /// <summary>Fachbereich (voller Name) -> Themen in fester Reihenfolge (TOPICS).</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<Thema>> Themen { get; private init; } =
        new Dictionary<string, IReadOnlyList<Thema>>();

    /// <summary>Alle Themen-Kennungen in Fachbereich-Reihenfolge (TOPIC_ORDER).</summary>
    public IReadOnlyList<string> ThemenReihenfolge { get; private init; } = [];

    /// <summary>Themen-Kennung -> Thema (TOPIC_NAME, TOPIC_SHORT, TOPIC_CAT).</summary>
    public IReadOnlyDictionary<string, Thema> ThemaNach { get; private init; } = new Dictionary<string, Thema>();

    /// <summary>inhalte/rahmenplan.json (Ausbildungsrahmenplan, ab Python 0.55).</summary>
    public JsonObject Rahmenplan { get; private init; } = [];

    /// <summary>inhalte/rahmenplan_zuordnung.json.</summary>
    public JsonObject RahmenplanZuordnung { get; private init; } = [];

    /// <summary>Alle Inhalte laden. Ein unbekannter Fachbereich-Kurzname bricht ab (wie Python).</summary>
    public static Lerninhalte Laden(string ordner) =>
        Laden(name => File.ReadAllBytes(Path.Combine(ordner, name + ".json")), ordner);

    /// <summary>
    /// Wie <see cref="Laden(string)"/>, die Dateien liefert aber <paramref name="lesen"/>
    /// (Name ohne ".json" -> Inhalt). So kann die App die Inhalte aus dem Programm selbst
    /// lesen (PC und Handy gleich), ohne einen Ordner auf dem Geraet.
    /// </summary>
    public static Lerninhalte Laden(Func<string, byte[]> lesen, string ordner = "")
    {
        // Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 422 Gruppe 1): die Dateien sind unabhaengig voneinander;
        // jede Datei ist ein Lazy, den ein Hintergrund-Thread schon beginnt. Der Aufrufer holt die Werte danach in der
        // bisherigen Reihenfolge ab und rechnet eine noch nicht begonnene Datei selbst (nie langsamer als nacheinander,
        // auch wenn kein Thread frei ist). Ergebnis und erster Fehler (in der Reihenfolge der Dateien) bleiben gleich.
        var quizLaden = Vorab(() => { var liste = LadeListe(lesen, "quizfragen"); return (Anzahl: liste.Count, Fragen: Verpacke(InhaltArt.Quizfrage, Fragenkatalog.Aufbauen(liste)), Datei: liste); });
        var themenLaden = Vorab(() => LadeThemen(lesen));
        var kartenLaden = Vorab(() => Verpacke(InhaltArt.Karteikarte, LadeListe(lesen, "karteikarten")));
        var ap2Laden = Vorab(() => Verpacke(InhaltArt.Ap2Szenario, LadeListe(lesen, "szenarien_ap2")));
        var ap1Laden = Vorab(() => Verpacke(InhaltArt.Ap1Szenario, LadeListe(lesen, "szenarien_ap1")));
        var projekteLaden = Vorab(() => Verpacke(InhaltArt.Testprojekt, LadeListe(lesen, "projektarbeiten")));
        var rahmenLaden = Vorab(() => LadeObjekt(lesen, "rahmenplan"));
        var zuordnungLaden = Vorab(() => LadeObjekt(lesen, "rahmenplan_zuordnung"));
        var quiz = quizLaden.Value;
        var themen = themenLaden.Value;
        return new Lerninhalte
        {
            Ordner = ordner,
            Karteikarten = kartenLaden.Value,
            Quizfragen = quiz.Fragen,
            AnzahlQuizfragenDatei = quiz.Anzahl,
            QuizDatei = quiz.Datei,
            Ap2Szenarien = ap2Laden.Value,
            Ap1Szenarien = ap1Laden.Value,
            Testprojekte = projekteLaden.Value,
            Themen = themen,
            ThemenReihenfolge = Fachbereiche.Alle
                .SelectMany(f => themen.TryGetValue(f, out var liste) ? liste : [])
                .Select(t => t.Id)
                .ToList(),
            ThemaNach = ThemenNachId(themen),
            Rahmenplan = rahmenLaden.Value,
            RahmenplanZuordnung = zuordnungLaden.Value,
        };
    }

    /// <summary>Schalter fuer Tests (AsyncLocal, Sammelliste 307): ohne Hintergrund-Threads laden (alter Weg, nacheinander).</summary>
    internal static readonly AsyncLocal<bool> NacheinanderFuerTests = new();

    /// <summary>Zaehlt fuer Tests (AsyncLocal, nur der eigene Ablauf), wie viele Teile einem Hintergrund-Thread uebergeben wurden.</summary>
    internal static readonly AsyncLocal<System.Runtime.CompilerServices.StrongBox<int>?> HintergrundFuerTests = new();

    /// <summary>
    /// Ein Teil des Ladens als Lazy, den ein Hintergrund-Thread schon beginnt. Ein Fehler bleibt im Lazy und kommt beim
    /// Abholen (nie im Hintergrund verschluckt, nie doppelt gerechnet).
    /// </summary>
    private static Lazy<T> Vorab<T>(Func<T> rechnen)
    {
        var lazy = new Lazy<T>(rechnen, LazyThreadSafetyMode.ExecutionAndPublication);
        if (!NacheinanderFuerTests.Value)
        {
            var zaehler = HintergrundFuerTests.Value;
            _ = Task.Run(() =>
            {
                if (zaehler is not null)
                {
                    Interlocked.Increment(ref zaehler.Value);
                }
                if (lazy.IsValueCreated)
                {
                    return;
                }
                try
                {
                    _ = lazy.Value;
                }
                catch (Exception)
                {
                    // der Lazy merkt sich den Fehler, das Abholen meldet ihn
                }
            });
        }
        return lazy;
    }

    /// <summary>inhalte/&lt;name&gt;.json laden und umwandeln wie load_content.</summary>
    public static List<JsonObject> LadeListe(string ordner, string name) =>
        LadeListe(n => File.ReadAllBytes(Path.Combine(ordner, n + ".json")), name);

    /// <summary>Welle A 1.30.0: eine Liste aus <paramref name="datei"/> laden und umwandeln wie load_content (z. B. die Spielvorlagen).</summary>
    public static List<JsonObject> LadeListe(byte[] datei, string name) => LadeListe(_ => datei, name);

    private static List<JsonObject> LadeListe(Func<string, byte[]> lesen, string name)
    {
        var roh = lesen(name);
        var liste = Diagnose.LadeTeile.Json(() => JsonNode.Parse(roh)) as JsonArray
            ?? throw new InvalidDataException(name + ".json enthaelt keine Liste");
        var ergebnis = new List<JsonObject>(liste.Count);
        foreach (var knoten in liste.ToList())
        {
            liste.Remove(knoten);
            var eintrag = knoten as JsonObject ?? throw new InvalidDataException(name + ".json: Eintrag ist kein Objekt");
            // Welle A 1.30.0 (Sammelliste 484): ein Platzhalter des Pakets lernen_si bleibt, wie er ist (haelt nur die Stelle)
            // U525: ein entfernter Eintrag (Platzhalter "entfernt") ebenso
            ergebnis.Add(IstPlatzhalter(eintrag) || IstEntfernt(eintrag) ? eintrag : Umwandeln(eintrag, name));
        }
        return ergebnis;
    }

    /// <summary>Welle A 1.30.0: Platzhalter einer Stelle, deren Eintrag nur im Paket steht (<c>"im_paket": true</c>)?</summary>
    public static bool IstPlatzhalter(JsonObject eintrag) => eintrag["im_paket"] is JsonValue v && v.GetValueKind() == JsonValueKind.True;

    /// <summary>U525: Platzhalter einer entfernten alten Aufgabe (<c>"entfernt": true</c>)?</summary>
    public static bool IstEntfernt(JsonObject eintrag) => eintrag["entfernt"] is JsonValue v && v.GetValueKind() == JsonValueKind.True;

    /// <summary>U525: wie oben fuer ein gelesenes Element.</summary>
    public static bool IstEntfernt(JsonElement eintrag) => eintrag.ValueKind == JsonValueKind.Object
        && eintrag.TryGetProperty("entfernt", out var e) && e.ValueKind == JsonValueKind.True;

    /// <summary>Ein Eintrag wie load_content: Fachbereich-Kurzname -> Name, Zeilenlisten -> Text.</summary>
    private static JsonObject Umwandeln(JsonObject eintrag, string name)
    {
        var kurz = eintrag["cat"] is JsonValue c && c.GetValueKind() == JsonValueKind.String ? c.GetValue<string>() : null;
        if (kurz is null || !Fachbereiche.Schluessel.TryGetValue(kurz, out var voll))
        {
            throw new InvalidDataException(name + ".json: unbekannter Fachbereich " + (kurz ?? eintrag["cat"]?.ToJsonString() ?? "None"));
        }
        eintrag["cat"] = voll;
        foreach (var feld in TextFelder)
        {
            if (eintrag[feld] is JsonArray zeilen)
            {
                eintrag[feld] = string.Join("\n", zeilen.Select(z => z!.GetValue<string>()));
            }
        }
        return eintrag;
    }

    /// <summary>
    /// Phase 10 W1 (Weisung P9-13, Nico 5): nur die Eintraege einer Liste aus inhalte_csharp/lernen, deren Feld
    /// "fachrichtung" in <paramref name="fachrichtungen"/> steht, mit ihrer Position in der ganzen Datei. Die
    /// uebrigen werden nur gelesen, nicht umgewandelt (das spart beim Start die Zeit der anderen Fachrichtungen).
    /// Ein Eintrag ohne gueltiges Feld wird uebersprungen (er waere fuer niemanden sichtbar, die Pruefung meldet ihn).
    /// </summary>
    /// <summary>Welle A 0.91.0: wie unten, aus Eintraegen mit ihrer Stelle (Pakete eingemischt, <see cref="LernenOrdner.Eintraege"/>).</summary>
    private static List<(int Index, JsonObject Daten)> LadeListeFuer(IReadOnlyList<(int Index, JsonElement Eintrag)> eintraege, string name,
        IReadOnlySet<string> fachrichtungen)
    {
        var ergebnis = new List<(int, JsonObject)>();
        foreach (var (index, element) in eintraege)
        {
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(Fachrichtungen.Feld, out var wert)
                && wert.ValueKind == JsonValueKind.String && wert.GetString() is { } fr && fachrichtungen.Contains(fr))
            {
                ergebnis.Add((index, IstEntfernt(element) ? JsonObject.Create(element)! : Umwandeln(JsonObject.Create(element)!, name)));
            }
        }
        return ergebnis;
    }

    private static List<(int Index, JsonObject Daten)> LadeListeFuer(JsonDocument dokument, string name, IReadOnlySet<string> fachrichtungen)
    {
        if (dokument.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException(name + ".json enthaelt keine Liste");
        }
        var ergebnis = new List<(int, JsonObject)>();
        var index = 0;
        foreach (var element in dokument.RootElement.EnumerateArray())
        {
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(Fachrichtungen.Feld, out var wert)
                && wert.ValueKind == JsonValueKind.String && wert.GetString() is { } fr && fachrichtungen.Contains(fr))
            {
                ergebnis.Add((index, IstEntfernt(element) ? JsonObject.Create(element)! : Umwandeln(JsonObject.Create(element)!, name)));
            }
            index++;
        }
        return ergebnis;
    }

    private static JsonObject LadeObjekt(Func<string, byte[]> lesen, string name)
    {
        var roh = lesen(name);
        return Diagnose.LadeTeile.Json(() => JsonNode.Parse(roh)) as JsonObject
            ?? throw new InvalidDataException(name + ".json enthaelt kein Objekt");
    }

    /// <summary>
    /// Welle A 1.30.0: die Quizfragen der Datei vor dem Katalog (erzeugte Fragen, Dubletten); damit baut <see cref="BisherMitPaket"/>
    /// den Katalog mit den FISI-Eintraegen des Pakets genau wie aus der ganzen Datei.
    /// </summary>
    internal IReadOnlyList<JsonObject> QuizDatei { get; private init; } = [];

    private static List<Lerninhalt> Verpacke(InhaltArt art, List<JsonObject> liste) =>
        liste.Select((daten, i) => new Lerninhalt(art, i + 1, daten)).ToList();

    private static Dictionary<string, IReadOnlyList<Thema>> LadeThemen(Func<string, byte[]> lesen)
    {
        var daten = LadeObjekt(lesen, "themen")["themen"] as JsonObject
            ?? throw new InvalidDataException("themen.json: Feld 'themen' fehlt");
        var ergebnis = new Dictionary<string, IReadOnlyList<Thema>>();
        foreach (var (kurz, eintraege) in daten)
        {
            if (!Fachbereiche.Schluessel.TryGetValue(kurz, out var voll))
            {
                throw new InvalidDataException("themen.json: unbekannter Fachbereich " + kurz);
            }
            ergebnis[voll] = eintraege!.AsArray()
                .Select(e => new Thema((string)e!["id"]!, (string)e["name"]!, (string)e["kurz"]!, voll))
                .ToList();
        }
        return ergebnis;
    }

    private static Dictionary<string, Thema> ThemenNachId(Dictionary<string, IReadOnlyList<Thema>> themen)
    {
        var ergebnis = new Dictionary<string, Thema>();
        foreach (var thema in themen.Values.SelectMany(t => t))
        {
            ergebnis[thema.Id] = thema;
        }
        return ergebnis;
    }

    // -- Kennzahlen (fisi_core content_totals, topic_totals, theme_totals, ap1_theme_totals)

    /// <summary>Anzahl Karten + Quizfragen je Fachbereich (content_totals).</summary>
    public OrderedDictionary<string, int> InhalteJeFachbereich()
    {
        var summen = new OrderedDictionary<string, int>();
        foreach (var fachbereich in Fachbereiche.Alle)
        {
            summen[fachbereich] = 0;
        }
        foreach (var eintrag in Karteikarten.Concat(Quizfragen))
        {
            var fachbereich = eintrag.Fachbereich!;
            summen[fachbereich] = summen.GetValueOrDefault(fachbereich) + 1;
        }
        return summen;
    }

    /// <summary>Anzahl Karten + Quizfragen je Thema (topic_totals).</summary>
    public OrderedDictionary<string, int> InhalteJeThema()
    {
        var summen = new OrderedDictionary<string, int>();
        foreach (var thema in ThemenReihenfolge)
        {
            summen[thema] = 0;
        }
        foreach (var eintrag in Karteikarten.Concat(Quizfragen))
        {
            if (eintrag.Thema is { } thema && summen.ContainsKey(thema))
            {
                summen[thema]++;
            }
        }
        return summen;
    }

    /// <summary>Anzahl AP2-Szenarien je Themenblock (theme_totals).</summary>
    public OrderedDictionary<string, int> Ap2SzenarienJeBlock() => JeBlock(Ap2Szenarien);

    /// <summary>Anzahl AP1-Szenarien je Themenblock (ap1_theme_totals).</summary>
    public OrderedDictionary<string, int> Ap1SzenarienJeBlock() => JeBlock(Ap1Szenarien);

    private static OrderedDictionary<string, int> JeBlock(IReadOnlyList<Lerninhalt> szenarien)
    {
        var summen = new OrderedDictionary<string, int>();
        foreach (var szenario in szenarien)
        {
            var block = Fachbereiche.Block(szenario.SzenarioThema
                ?? throw new InvalidDataException("Szenario Nr. " + szenario.Nummer + " ohne Thema"))!;
            summen[block] = summen.GetValueOrDefault(block) + 1;
        }
        return summen;
    }
}
