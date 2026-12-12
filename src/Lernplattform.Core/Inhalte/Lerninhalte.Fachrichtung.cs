using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Inhalte;

/// <summary>
/// Phase 9 W2 (Plan Phase 9 Abschnitte 4, 5 und 12): Lerninhalte je Fachrichtung. Zu den Dateien
/// aus "inhalte" (Python v0.63.2, unveraendert) kommen die Inhalte der C#-Linie aus
/// inhalte_csharp/lernen, nur angehaengt: neue Eintraege stehen hinter den bisherigen, ihre
/// <see cref="Lerninhalt.Nummer"/> zaehlt weiter (der Lernstand der Szenarien und Testprojekte
/// speichert Nummer - 1). Die bisherigen Inhalte teilt einteilung_bisher.json in "si" und
/// "gemeinsam" ein (ohne Eintrag si). <see cref="Fuer"/> liefert die Sicht einer Fachrichtung:
/// gemeinsame Inhalte plus die eigenen, in der Reihenfolge der Gesamtliste. FISI sieht damit genau
/// die bisherigen Inhalte (alle G-Werte bleiben). Das Spiel liest nur <see cref="Bisher"/>.
/// </summary>
public sealed partial class Lerninhalte
{
    /// <summary>Listen in inhalte_csharp/lernen (Name ohne ".json"), jede darf fehlen.</summary>
    public static readonly IReadOnlyList<(InhaltArt Art, string Name)> LernenListen =
    [
        (InhaltArt.Karteikarte, "karteikarten"),
        (InhaltArt.Quizfrage, "quizfragen"),
        (InhaltArt.Ap2Szenario, "szenarien_ap2"),
        (InhaltArt.Testprojekt, "projektarbeiten"),
    ];

    /// <summary>Phase 10 W2: neue Fragen fuers Fachgespraech (Objekt mit Liste "fragen" wie inhalte/fachgespraech.json, dazu "fachrichtung").</summary>
    public const string FachgespraechDatei = "fachgespraech";

    public const string EinteilungDatei = "einteilung_bisher";
    public const string ThemenDatei = "themen";
    public const string ZusatzDatei = "rahmenplan_zusatz";

    private Lerninhalte? _alle;
    private Lerninhalte? _bisher;

    /// <summary>Welle A 1.30.0: die bisherigen Inhalte der App mit Platzhaltern, aus denen diese mit lernen_si gefuellt wurden.</summary>
    private Lerninhalte? _roh;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Lerninhalte,
        System.Runtime.CompilerServices.ConditionalWeakTable<Core.Pakete.FachrichtungsInhalt, Lerninhalte>> Gefuellt = new();

    /// <summary>
    /// Welle A 1.30.0 (Sammelliste 484, Weisung P12-487): die bisherigen Inhalte der App (FISI-Eintraege als Platzhalter) mit den
    /// Eintraegen des Pakets lernen_si an genau diesen Stellen (gleiche Nummern); ohne dieses Paket die Inhalte der App selbst.
    /// Je Paket wird nur einmal gefuellt. Ein Platzhalter ohne Eintrag im Paket bleibt (die Pruefung „nur angehaengt“ laesst
    /// ein solches Paket nicht zu).
    /// </summary>
    public static Lerninhalte BisherMitPaket(Lerninhalte bisher, LernenOrdner ordner)
    {
        var roh = bisher._roh ?? bisher;
        if (!ordner.Pakete.TryGetValue(Core.Pakete.FachrichtungsPaket.BisherFachrichtung, out var paket) || paket.Bisher.Count == 0)
        {
            return roh;
        }
        return Gefuellt.GetValue(roh, _ => new()).GetValue(paket, p => Fuellen(roh, p));
    }

    private static Lerninhalte Fuellen(Lerninhalte roh, Core.Pakete.FachrichtungsInhalt paket)
    {
        List<Lerninhalt> Liste(IReadOnlyList<Lerninhalt> liste, string name, InhaltArt art, int bis)
        {
            var ergebnis = liste.ToList();
            if (!paket.Bisher.TryGetValue(name, out var eintraege))
            {
                return ergebnis;
            }
            foreach (var (stelle, eintrag) in eintraege)
            {
                if (stelle < bis && stelle < ergebnis.Count && ergebnis[stelle].ImPaket)
                {
                    ergebnis[stelle] = new Lerninhalt(art, stelle + 1, Umwandeln(JsonObject.Create(eintrag.Clone())!, name));
                }
            }
            return ergebnis;
        }
        // Quizfragen: Datei mit den Eintraegen des Pakets, dann der Katalog wie beim Laden (erzeugte Fragen und Dubletten wie heute)
        List<Lerninhalt> Quiz()
        {
            if (!paket.Bisher.TryGetValue("quizfragen", out var eintraege))
            {
                return [.. roh.Quizfragen];
            }
            if (roh.QuizDatei.Count != roh.AnzahlQuizfragenDatei)
            {
                throw new InvalidOperationException("Quizfragen der Datei fehlen (" + roh.QuizDatei.Count + " von " + roh.AnzahlQuizfragenDatei + ")");
            }
            var datei = roh.QuizDatei.ToList();
            foreach (var (stelle, eintrag) in eintraege)
            {
                if (stelle < datei.Count && IstPlatzhalter(datei[stelle]))
                {
                    datei[stelle] = Umwandeln(JsonObject.Create(eintrag.Clone())!, "quizfragen");
                }
            }
            return Fragenkatalog.Aufbauen(datei).Select((daten, i) => new Lerninhalt(InhaltArt.Quizfrage, i + 1, daten)).ToList();
        }
        return new Lerninhalte
        {
            Ordner = roh.Ordner,
            Karteikarten = Liste(roh.Karteikarten, "karteikarten", InhaltArt.Karteikarte, int.MaxValue),
            Quizfragen = Quiz(),
            AnzahlQuizfragenDatei = roh.AnzahlQuizfragenDatei,
            QuizDatei = roh.QuizDatei,
            Ap2Szenarien = Liste(roh.Ap2Szenarien, "szenarien_ap2", InhaltArt.Ap2Szenario, int.MaxValue),
            Ap1Szenarien = roh.Ap1Szenarien,
            Testprojekte = Liste(roh.Testprojekte, "projektarbeiten", InhaltArt.Testprojekt, int.MaxValue),
            Themen = roh.Themen,
            ThemenReihenfolge = roh.ThemenReihenfolge,
            ThemaNach = roh.ThemaNach,
            Rahmenplan = roh.Rahmenplan,
            RahmenplanZuordnung = roh.RahmenplanZuordnung,
            _roh = roh,
        };
    }
    private readonly ConcurrentDictionary<string, IReadOnlyList<Lerninhalt>> _ap2Je = new(StringComparer.Ordinal);

    /// <summary>Fachrichtung dieser Sicht (si, ae, dpa, dv); null = alle Inhalte ohne Auswahl.</summary>
    public string? Sicht { get; private init; }

    /// <summary>Alle Inhalte aller Fachrichtungen (bisherige plus neue), Grundlage jeder Sicht.</summary>
    public Lerninhalte Alle => _alle ?? this;

    /// <summary>Nur die Dateien aus "inhalte" wie Python v0.63.2 (das Spiel liest nur diese, Nico 5c).</summary>
    public Lerninhalte Bisher => _bisher ?? this;

    /// <summary>Einteilung der bisherigen Inhalte (leer, wenn ohne inhalte_csharp/lernen geladen).</summary>
    public Einteilung Einteilung { get; private init; } = Einteilung.Leer;

    /// <summary>inhalte_csharp/lernen/rahmenplan_zusatz.json (leer, wenn ohne geladen).</summary>
    public JsonObject RahmenplanZusatz { get; private init; } = [];

    /// <summary>Fachrichtung der Themen aus inhalte_csharp/lernen/themen.json (Themen-Kennung -> Wert des Feldes).</summary>
    public IReadOnlyDictionary<string, string?> NeueThemen { get; private init; } = new Dictionary<string, string?>();

    /// <summary>Neue Eintraege je Art in Dateireihenfolge (fuer Pruefung und nur-anhaengen-Test).</summary>
    public IReadOnlyDictionary<InhaltArt, IReadOnlyList<Lerninhalt>> Neue { get; private init; } =
        new Dictionary<InhaltArt, IReadOnlyList<Lerninhalt>>();

    /// <summary>
    /// Bisherige Inhalte plus inhalte_csharp/lernen. <paramref name="lernen"/> liefert eine Datei
    /// (Name ohne ".json") oder null, wenn es sie nicht gibt. Die Zugehoerigkeit der bisherigen
    /// Eintraege wird nach der Einteilung gesetzt (die 54 erzeugten Subnetz-Aufgaben unter quizfragen_erzeugt).
    /// </summary>
    public static Lerninhalte MitLernen(Lerninhalte bisher, Func<string, byte[]?> lernen) => MitLernen(bisher, lernen, null);

    /// <summary>
    /// Phase 10 W1 (Weisung P9-13, Nico 5): wie <see cref="MitLernen(Lerninhalte, Func{string, byte[]?})"/>, von den
    /// neuen Eintraegen aber nur die der <paramref name="fachrichtungen"/> (null = alle). Die bisherigen Inhalte sind
    /// immer ganz da. Jeder Eintrag behaelt die Nummer, die er beim Laden aller Fachrichtungen haette, und jede Sicht
    /// einer geladenen Fachrichtung ist gleich der Sicht beim Laden aller. Eine weitere Fachrichtung kommt mit
    /// <see cref="MitFachrichtung"/> dazu.
    /// </summary>
    public static Lerninhalte MitLernen(Lerninhalte bisher, Func<string, byte[]?> lernen, IReadOnlyCollection<string>? fachrichtungen) =>
        MitLernen(bisher, new LernenOrdner(lernen), fachrichtungen, null);

    /// <summary>Wie oben mit einem <see cref="LernenOrdner"/>, dessen Listen schon im Hintergrund gelesen werden.</summary>
    public static Lerninhalte MitLernen(Lerninhalte bisher, LernenOrdner ordner, IReadOnlyCollection<string>? fachrichtungen) =>
        MitLernen(bisher, ordner, fachrichtungen, null);

    private static Lerninhalte MitLernen(Lerninhalte bisher, LernenOrdner ordner, IReadOnlyCollection<string>? fachrichtungen,
        Lerninhalte? vorher)
    {
        var lernen = ordner.Lesen;
        // Welle A 1.30.0 (Sammelliste 484): die FISI-Eintraege der bisherigen Inhalte kommen aus dem Paket lernen_si
        bisher = BisherMitPaket(bisher, ordner);
        var geladen = fachrichtungen?.ToHashSet(StringComparer.Ordinal);
        var einteilung = vorher?.Einteilung ?? (lernen(EinteilungDatei) is { } e ? Einteilung.Laden(e) : Einteilung.Leer);
        if (vorher is null)
        {
            Einteilen(bisher, einteilung);
        }
        // U525 (P12-819 Punkt 3, Plan U525-11 Schritt 4): ersetzte FISI-/AP1-Stellen der bisherigen Inhalte als "entfernt" (nach der
        // Einteilung, die Platzhalter uebernehmen die Zugehoerigkeit); Bisher selbst (Spiel) bleibt ohne Marken
        var entferntBisher = vorher?.EntferntBisher ?? EntferntBisherLaden(lernen(EntferntBisherDatei));

        var ausschluss = vorher?.Ausschluss ?? NurListen([.. lernen(AusschlussDatei) is { } aus ? AusschlussLaden(aus) : [], .. ordner.PaketAusschluss]);
        // Welle A 0.91.0: mit Fachrichtungs-Paketen oder Platzhaltern laufen alle Listen ueber die gemischten Eintraege
        var gemischt = ordner.Gemischt;
        // Sammelliste 309 (Weisung P12-204, Nico a): beim Nachladen nur die neuen Fachrichtungen umwandeln, die schon
        // umgewandelten Eintraege von vorher wiederverwenden (gleiche Nummern, Reihenfolge nach Nummer = Dateireihenfolge).
        var wiederverwenden = vorher?.Geladen is { } vorherGeladen && geladen is not null && !NachladenAltFuerTests
            && geladen.IsSupersetOf(vorherGeladen) ? vorherGeladen : null;
        var umwandeln = wiederverwenden is null ? geladen : geladen!.Where(f => !wiederverwenden.Contains(f)).ToHashSet(StringComparer.Ordinal);
        var neue = new Dictionary<InhaltArt, IReadOnlyList<Lerninhalt>>();
        // Welle A 0.97.0 (Weisung P12-312 Punkt 2, W1): Ausschluss ueber eine Nachschlagetabelle statt den Vergleich jedes
        // Eintrags mit der ganzen Liste; gleiches Ergebnis (Gegenprobe gegen Ausgeschlossen in den Tests)
        var tabelle = AusschlussTabelle.Aus(ausschluss);
        if (umwandeln is not null && ordner.MitTeilen)
        {
            ordner.TeileVorab(umwandeln);
        }
        // Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 422 Gruppe 1): die Listen sind unabhaengig voneinander und
        // werden nebeneinander umgewandelt (Hintergrund-Threads beginnen, der Aufrufer holt in der bisherigen Reihenfolge ab und
        // rechnet eine noch nicht begonnene Liste selbst); gleiche Eintraege, gleiche Nummern, erster Fehler wie bisher
        var listen = LernenListen.Select(l => (l.Art, Liste: Vorab(() => ListeUmwandeln(l.Art, l.Name)))).ToList();
        foreach (var (art, liste) in listen)
        {
            neue[art] = liste.Value;
        }

        List<Lerninhalt> ListeUmwandeln(InhaltArt art, string name)
        {
            var vorherAnzahl = art switch
            {
                InhaltArt.Karteikarte => bisher.Karteikarten.Count,
                InhaltArt.Quizfrage => bisher.Quizfragen.Count,
                InhaltArt.Ap2Szenario => bisher.Ap2Szenarien.Count,
                _ => bisher.Testprojekte.Count,
            };
            // Welle A 1.5.0 (Weisung P12-358): gemischt mit Teilen nur die Teile der geladenen Fachrichtungen und die Pakete
            // (gleiche Eintraege, gleiche Stellen wie die ganze Datei, siehe LernenOrdner.GemischtTeile), ohne Teile wie bisher
            List<(int Index, JsonObject Daten)> daten = gemischt
                ? umwandeln is not null && ordner.TeileKennen(name) ? LadeListeFuer(ordner.GemischtTeile(name, umwandeln), name, umwandeln)
                : LadeListeFuer(ordner.Eintraege(name), name, umwandeln ?? AlleWerte)
                : umwandeln is null
                ? lernen(name) is { } dateiInhalt ? LadeListe(_ => dateiInhalt, name).Select((d, i) => (i, d)).ToList() : []
                // Welle A 0.97.0 (Weisung P12-312 Punkt 3, W2): nur die beim Bauen aufgeteilten Eintraege der geladenen
                // Fachrichtungen zerlegen (gleiche Eintraege, gleiche Stellen; ohne Teile wie bisher die ganze Datei)
                : ordner.MitTeilen ? LadeListeFuer(ordner.TeilEintraege(name, umwandeln), name, umwandeln)
                : ordner.Dokument(name) is { } dokument ? LadeListeFuer(dokument, name, umwandeln) : [];
            var umgewandelt = daten.Where(d => !tabelle.Enthaelt(name, d.Index, d.Daten)).Select(d => new Lerninhalt(art, vorherAnzahl + d.Index + 1, d.Daten)
            {
                Zugehoerigkeit = d.Daten[Fachrichtungen.Feld] is JsonValue v && v.GetValueKind() == JsonValueKind.String
                    && Fachrichtungen.Werte.Contains(v.GetValue<string>()) ? v.GetValue<string>() : Ungueltig,
            });
            return wiederverwenden is null ? umgewandelt.ToList()
                : vorher!.Neue[art].Concat(umgewandelt).OrderBy(e => e.Nummer).ToList();
        }

        var (themen, neueThemen) = vorher is not null ? (vorher.Themen.ToDictionary(p => p.Key, p => p.Value), vorher.NeueThemen.ToDictionary(p => p.Key, p => p.Value))
            : ThemenMitLernen(bisher, lernen(ThemenDatei));
        return new Lerninhalte
        {
            Ordner = bisher.Ordner,
            Karteikarten = [.. bisher.Karteikarten, .. neue[InhaltArt.Karteikarte]],
            Quizfragen = [.. bisher.Quizfragen, .. neue[InhaltArt.Quizfrage]],
            AnzahlQuizfragenDatei = bisher.AnzahlQuizfragenDatei,
            QuizDatei = bisher.QuizDatei,
            Ap2Szenarien = [.. EntferntMarkieren(bisher.Ap2Szenarien, "szenarien_ap2", entferntBisher), .. neue[InhaltArt.Ap2Szenario]],
            Ap1Szenarien = EntferntMarkieren(bisher.Ap1Szenarien, "szenarien_ap1", entferntBisher),
            Testprojekte = [.. bisher.Testprojekte, .. neue[InhaltArt.Testprojekt]],
            Themen = themen,
            ThemenReihenfolge = Reihenfolge(themen),
            ThemaNach = ThemenNachId(themen),
            Rahmenplan = bisher.Rahmenplan,
            RahmenplanZuordnung = bisher.RahmenplanZuordnung,
            _bisher = bisher,
            Einteilung = einteilung,
            EntferntBisher = entferntBisher,
            RahmenplanZusatz = vorher?.RahmenplanZusatz ?? (lernen(ZusatzDatei) is { } z ? LadeObjekt(_ => z, ZusatzDatei) : []),
            NeueThemen = neueThemen,
            Neue = neue,
            Ausschluss = ausschluss,
            NeueFachfragen = wiederverwenden is null ? NeueFachfragenLaden(ordner, geladen)
                : vorher!.NeueFachfragen.Concat(NeueFachfragenLaden(ordner, umwandeln)).OrderBy(f => f.Nummer).ToList(),
            Geladen = geladen,
            _lernen = ordner,
        };
    }

    /// <summary>
    /// Phase 10 W2 (Weisung P10-1): neue Fragen fuers Fachgespraech aus inhalte_csharp/lernen/fachgespraech.json in
    /// Dateireihenfolge, nur die der geladenen Fachrichtungen (wie die Listen). Die bisherigen Fragen aus
    /// inhalte/fachgespraech.json liest das Programm weiter selbst (<see cref="FachgespraechFuer"/>).
    /// </summary>
    public IReadOnlyList<NeueFachfrage> NeueFachfragen { get; private init; } = [];

    /// <summary>
    /// Fragen fuers Fachgespraech der Sicht <paramref name="fachrichtung"/> (unbekannt = si): die bisherigen mit
    /// Einteilung gemeinsam oder dieser Fachrichtung (FISI damit alle wie Python), dahinter die eigenen neuen.
    /// </summary>
    public IReadOnlyList<Projekt.ProjektFrage> FachgespraechFuer(IReadOnlyList<Projekt.ProjektFrage> bisherige, string? fachrichtung)
    {
        var alle = Alle;
        var fr = fachrichtung is not null && Fachrichtungen.Werte.Contains(fachrichtung) ? fachrichtung : Fachrichtungen.Vorgabe;
        return bisherige.Where(f => alle.Einteilung.Wert(Einteilung.Fachgespraech, f.Id) is var w && (w == Fachrichtungen.Gemeinsam || w == fr))
            .Concat(alle.NeueFachfragen.Where(f => f.Zugehoerigkeit == fr).Select(f => f.Frage)).ToList();
    }

    /// <summary>
    /// Phase 11 FW5b (Sammelliste 181, Nico 02.11.2026 Antwort a): inhalte_csharp/lernen/ausschluss.json nennt Eintraege,
    /// die nicht mehr gezogen werden; die Dateien bleiben nur angehaengt, die richtige Fassung steht am Ende der Datei.
    /// Je Eintrag Datei (ohne ".json"), Stelle in der Datei (ab 0) und genau der Text des Feldes "q". Steht an der
    /// Stelle ein anderer Text, wirkt der Ausschluss nicht (das Pruefskript pruefe_lerninhalte.py liest dieselbe Datei).
    /// Die Nummern der anderen Eintraege bleiben, wie sie sind.
    /// A 0.94.0 (Weisung P12-304): auch Pruefungssaetze ("datei": "pruefungssaetze", "stelle" in der Liste "saetze", statt
    /// "q" genau die "kennung" des Satzes); siehe <see cref="LernenOrdner.AusgeschlosseneSaetze"/>.
    /// </summary>
    public const string AusschlussDatei = "ausschluss";

    /// <summary>
    /// A 1.18.0 (L0, Weisung P12-424 Nico 1b): Loeschliste inhalte_csharp/lernen/geloescht.json. Eine neue Fassung ersetzt die
    /// alte sofort: die alte wird geloescht und hier eingetragen (Datei, Stelle vor dem Loeschen, Text bzw. Kennung und Fassung,
    /// hash16, Grund, Datum, Weisung). ausschluss.json der App entfaellt; gelesen wird sie nur noch, weil schon geladene
    /// aeltere Fachrichtungs-Pakete eine eigene Ausschluss-Liste tragen (Weisung P12-437 Antwort 3a).
    /// </summary>
    public const string GeloeschtDatei = "geloescht";

    /// <summary>Phase 11 FW5b: die Eintraege aus <see cref="AusschlussDatei"/> (leer ohne Datei).</summary>
    public IReadOnlyList<(string Datei, int Stelle, string Frage)> Ausschluss { get; private init; } = [];

    /// <summary>
    /// Eintraege der Ausschluss-Datei: (datei, stelle, q); bei Pruefungssaetzen steht an Stelle des Textes q die Kennung
    /// des Satzes (Feld "kennung").
    /// </summary>
    internal static List<(string Datei, int Stelle, string Frage)> AusschlussLaden(byte[] inhalt) =>
        LadeObjekt(_ => inhalt, AusschlussDatei)["eintraege"]?.AsArray()
            .Select(e => (e!["datei"]!.GetValue<string>(), e["stelle"]!.GetValue<int>(),
                (e["datei"]!.GetValue<string>() == Pruefung.Echt.EchtSaetze.DateiName ? e["kennung"] : e["q"])!.GetValue<string>())).ToList() ?? [];

    /// <summary>
    /// A 0.94.0: nur die Ausschluesse der Listen (Karten, Fragen ...); Eintraege der Pruefungssaetze wirken ueber
    /// <see cref="LernenOrdner.AusgeschlosseneSaetze"/> und bleiben aus <see cref="Ausschluss"/> heraus (Zaehlungen wie bisher).
    /// </summary>
    private static List<(string Datei, int Stelle, string Frage)> NurListen(List<(string Datei, int Stelle, string Frage)> alle) =>
        [.. alle.Where(a => a.Datei != Pruefung.Echt.EchtSaetze.DateiName)];

    /// <summary>Gilt fuer diesen Eintrag ein Ausschluss?</summary>
    public static bool Ausgeschlossen(IReadOnlyList<(string Datei, int Stelle, string Frage)> ausschluss, string datei, int stelle, JsonObject daten) =>
        ausschluss.Any(a => a.Datei == datei && a.Stelle == stelle
            && daten["q"] is JsonValue v && v.GetValueKind() == JsonValueKind.String && v.GetValue<string>() == a.Frage);

    /// <summary>
    /// Welle A 0.97.0 (Weisung P12-312 Punkt 2, W1): Ausschluesse als Menge (Datei, Stelle, Text); <see cref="Enthaelt"/> gibt
    /// genau dasselbe wie <see cref="Ausgeschlossen"/> (gleiche Datei, gleiche Stelle und Feld "q" genau dieser Text).
    /// </summary>
    internal sealed class AusschlussTabelle
    {
        private readonly HashSet<(string Datei, int Stelle, string Frage)> _menge;

        private AusschlussTabelle(HashSet<(string, int, string)> menge) => _menge = menge;

        public static AusschlussTabelle Aus(IEnumerable<(string Datei, int Stelle, string Frage)> ausschluss) => new([.. ausschluss]);

        public bool Enthaelt(string datei, int stelle, JsonObject daten) =>
            _menge.Count > 0 && daten["q"] is JsonValue v && v.GetValueKind() == JsonValueKind.String
            && _menge.Contains((datei, stelle, v.GetValue<string>()));
    }

    private static List<NeueFachfrage> NeueFachfragenLaden(LernenOrdner ordner, HashSet<string>? geladen)
    {
        if (ordner.Dokument(FachgespraechDatei) is not { } dokument)
        {
            if (!ordner.Gemischt)
            {
                return [];
            }
        }
        else if (dokument.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("lernen/fachgespraech.json enthaelt kein Objekt");
        }
        else if (!dokument.RootElement.TryGetProperty("fragen", out var liste) || liste.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("lernen/fachgespraech.json: Feld 'fragen' fehlt");
        }
        // Welle A 0.91.0: Eintraege mit Stelle (Pakete eingemischt, Platzhalter ohne Frage); Nummer = Stelle + 1 wie bisher
        static string Text(JsonNode? wert) => wert is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : "";
        var erg = new List<NeueFachfrage>();
        foreach (var (index, element) in ordner.Eintraege(FachgespraechDatei))
        {
            var eintrag = element.ValueKind == JsonValueKind.Object ? (JsonObject)JsonNode.Parse(element.GetRawText())!
                : throw new InvalidDataException("lernen/fachgespraech.json: Eintrag ist kein Objekt");
            var fr = Text(eintrag[Fachrichtungen.Feld]);
            var zugehoerigkeit = Fachrichtungen.Werte.Contains(fr) ? fr : Ungueltig;
            if (geladen is not null && !geladen.Contains(zugehoerigkeit))
            {
                continue;
            }
            var kurz = Text(eintrag["cat"]);
            var frage = new Projekt.ProjektFrage(Text(eintrag["id"]), kurz.Length == 0 ? null : Fachbereiche.Schluessel.GetValueOrDefault(kurz),
                Text(eintrag["q"]), Text(eintrag["hinweis"]));
            erg.Add(new NeueFachfrage(frage, zugehoerigkeit, index + 1, eintrag));
        }
        return erg;
    }

    /// <summary>
    /// Sammelliste 309: nur fuer die Gegenprobe; an = Nachladen wandelt wie vor A 0.67.1 alle geladenen Fachrichtungen
    /// neu um. Gilt nur im eigenen Ablauf (AsyncLocal).
    /// </summary>
    internal static bool NachladenAltFuerTests
    {
        get => NachladenAlt.Value;
        set => NachladenAlt.Value = value;
    }

    private static readonly AsyncLocal<bool> NachladenAlt = new();

    /// <summary>Phase 10 W1: die geladenen Fachrichtungen der neuen Inhalte (null = alle).</summary>
    public IReadOnlySet<string>? Geladen { get; private init; }

    private LernenOrdner? _lernen;
    private readonly ConcurrentDictionary<string, Lazy<Lerninhalte>> _mit = new(StringComparer.Ordinal);

    /// <summary>Ist <paramref name="fachrichtung"/> in diesen Inhalten (alle Fachrichtungen geladen oder diese)?</summary>
    public bool HatFachrichtung(string fachrichtung) => Alle.Geladen is not { } g || g.Contains(fachrichtung);

    /// <summary>
    /// Phase 10 W1 (Weisung P9-13, Nico 5): alle Inhalte plus die neuen Eintraege von <paramref name="fachrichtung"/>
    /// (nachladen beim Wechsel). Schon geladen: dieselben Inhalte. Je Fachrichtung wird nur einmal nachgeladen,
    /// auch wenn mehrere gleichzeitig fragen; die bisherigen Inhalte werden nicht neu gelesen.
    /// </summary>
    public Lerninhalte MitFachrichtung(string fachrichtung)
    {
        var alle = Alle;
        if (alle.HatFachrichtung(fachrichtung) || alle._lernen is not { } lernen)
        {
            return alle;
        }
        return alle._mit.GetOrAdd(fachrichtung, fr => new Lazy<Lerninhalte>(
            () => MitLernen(alle.Bisher, lernen, [.. alle.Geladen!, fr], alle))).Value;
    }

    /// <summary>
    /// Welle A 0.91.0 (Weisung P12-300): dieselben Inhalte wie <c>MitLernen(Bisher, ordner, Geladen)</c> nach Laden oder
    /// Entfernen des Fachrichtungs-Pakets von <paramref name="fachrichtung"/>; neu umgewandelt werden nur die Eintraege dieser
    /// Fachrichtung, die der anderen geladenen Fachrichtungen werden wiederverwendet (wie beim Nachladen, Sammelliste 309).
    /// Der Ausschluss wird neu gebildet (das Paket bringt seinen eigenen mit). Gleichheit mit dem ganzen Neubau pruefen
    /// <c>FachrichtungsPaketTests</c> (Gegenprobe <see cref="PaketNeuGanzFuerTests"/>).
    /// </summary>
    public Lerninhalte MitPaketNeu(LernenOrdner ordner, string fachrichtung)
    {
        var alle = Alle;
        if (alle.Geladen is not { } geladen || PaketNeuGanzFuerTests)
        {
            return MitLernen(alle.Bisher, ordner, alle.Geladen, null);
        }
        var ohne = new Lerninhalte
        {
            Ordner = alle.Ordner,
            Einteilung = alle.Einteilung,
            Ausschluss = NurListen([.. ordner.Lesen(AusschlussDatei) is { } aus ? AusschlussLaden(aus) : [], .. ordner.PaketAusschluss]),
            Geladen = geladen.Where(f => f != fachrichtung).ToHashSet(StringComparer.Ordinal),
            Neue = alle.Neue.ToDictionary(p => p.Key, p => (IReadOnlyList<Lerninhalt>)[.. p.Value.Where(e => e.Zugehoerigkeit != fachrichtung)]),
            Themen = alle.Themen,
            NeueThemen = alle.NeueThemen,
            RahmenplanZusatz = alle.RahmenplanZusatz,
            NeueFachfragen = [.. alle.NeueFachfragen.Where(f => f.Zugehoerigkeit != fachrichtung)],
            // U525: entfernt_bisher.json gehoert zur App (nicht zum Paket) und bleibt
            EntferntBisher = alle.EntferntBisher,
        };
        return MitLernen(alle.Bisher, ordner, [.. geladen, fachrichtung], ohne);
    }

    /// <summary>Gegenprobe: <see cref="MitPaketNeu"/> baut alles neu (nur Tests).</summary>
    internal static bool PaketNeuGanzFuerTests { get => PaketNeuGanz.Value; set => PaketNeuGanz.Value = value; }

    private static readonly AsyncLocal<bool> PaketNeuGanz = new();

    /// <summary>Zugehoerigkeit der bisherigen Eintraege nach der Einteilung (einmal je Laden der bisherigen Inhalte).</summary>
    private static void Einteilen(Lerninhalte bisher, Einteilung einteilung)
    {
        foreach (var karte in bisher.Karteikarten)
        {
            karte.Zugehoerigkeit = einteilung.Wert(Einteilung.Karteikarten, karte.Frage);
        }
        for (var i = 0; i < bisher.Quizfragen.Count; i++)
        {
            bisher.Quizfragen[i].Zugehoerigkeit = einteilung.Wert(i < bisher.AnzahlQuizfragenDatei
                ? Einteilung.Quizfragen : Einteilung.QuizErzeugt, bisher.Quizfragen[i].Frage);
        }
        foreach (var (liste, art) in new[] { (bisher.Ap1Szenarien, Einteilung.Ap1), (bisher.Ap2Szenarien, Einteilung.Ap2),
            (bisher.Testprojekte, Einteilung.Projekte) })
        {
            foreach (var eintrag in liste)
            {
                eintrag.Zugehoerigkeit = einteilung.Wert(art, eintrag.Titel);
            }
        }
    }

    /// <summary>
    /// Wie <see cref="MitLernen"/>, aber eine nicht lesbare Datei in inhalte_csharp/lernen nimmt nie die bisherigen
    /// Inhalte mit: dann gelten nur die bisherigen (alles si, FIAE/FIDP/FIDV sehen nichts), der Fehler geht an
    /// <paramref name="fehler"/>. Ein Fehler in inhalte/ selbst wirft wie bisher.
    /// </summary>
    public static Lerninhalte MitLernenSicher(Func<Lerninhalte> bisher, Func<string, byte[]?> lernen, Action<Exception> fehler,
        IReadOnlyCollection<string>? fachrichtungen = null) => MitLernenSicher(bisher, new LernenOrdner(lernen), fehler, fachrichtungen);

    /// <summary>Wie oben mit einem <see cref="LernenOrdner"/> (Phase 10 W1: Listen schon im Hintergrund gelesen).</summary>
    public static Lerninhalte MitLernenSicher(Func<Lerninhalte> bisher, LernenOrdner lernen, Action<Exception> fehler,
        IReadOnlyCollection<string>? fachrichtungen)
    {
        try
        {
            return MitLernen(bisher(), lernen, fachrichtungen);
        }
        catch (Exception ausnahme) when (ausnahme is not OutOfMemoryException)
        {
            fehler(ausnahme);
            return MitLernen(bisher(), _ => null);
        }
    }

    private static readonly IReadOnlySet<string> AlleWerte = Fachrichtungen.Werte.ToHashSet(StringComparer.Ordinal);

    /// <summary>Zugehoerigkeit eines neuen Eintrags ohne gueltiges Feld "fachrichtung": niemand sieht ihn, die Pruefung meldet ihn.</summary>
    public const string Ungueltig = "";

    /// <summary>
    /// Sicht einer Fachrichtung (unbekannt = si): gemeinsame und eigene Inhalte in der Reihenfolge der
    /// Gesamtliste, Themen mit sichtbaren Inhalten (FISI: alle bisherigen) plus die eigenen neuen Themen,
    /// Rahmenplan bei FIAE, FIDP und FIDV mit dem Zusatz der Fachrichtung.
    /// </summary>
    public Lerninhalte Fuer(string? fachrichtung)
    {
        var alle = Alle;
        var fr = fachrichtung is not null && Fachrichtungen.Werte.Contains(fachrichtung) ? fachrichtung : Fachrichtungen.Vorgabe;
        bool Sichtbar(Lerninhalt e) => e.SichtbarFuer(fr);
        var karten = alle.Karteikarten.Where(Sichtbar).ToList();
        var quiz = alle.Quizfragen.Where(Sichtbar).ToList();
        var ap2 = alle.Ap2Szenarien.Where(Sichtbar).ToList();
        var ap1 = alle.Ap1Szenarien.Where(Sichtbar).ToList();
        var projekte = alle.Testprojekte.Where(Sichtbar).ToList();
        var benutzt = karten.Concat(quiz).Concat(ap2).Concat(ap1).Concat(projekte)
            .Select(e => e.Thema).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var themen = new Dictionary<string, IReadOnlyList<Thema>>();
        foreach (var (fachbereich, liste) in alle.Themen)
        {
            themen[fachbereich] = liste.Where(t => alle.NeueThemen.TryGetValue(t.Id, out var eigene)
                ? eigene == fr
                : fr == Fachrichtungen.Systemintegration || benutzt.Contains(t.Id)).ToList();
        }
        return new Lerninhalte
        {
            Ordner = alle.Ordner,
            Karteikarten = karten,
            Quizfragen = quiz,
            AnzahlQuizfragenDatei = alle.Quizfragen.Take(alle.AnzahlQuizfragenDatei).Count(Sichtbar),
            Ap2Szenarien = ap2,
            Ap1Szenarien = ap1,
            Testprojekte = projekte,
            Themen = themen,
            ThemenReihenfolge = Reihenfolge(themen),
            ThemaNach = alle.ThemaNach,
            Rahmenplan = fr == Fachrichtungen.Systemintegration ? alle.Rahmenplan : RahmenplanFuer(alle.Rahmenplan, alle.RahmenplanZusatz, fr),
            RahmenplanZuordnung = alle.RahmenplanZuordnung,
            _alle = alle,
            _bisher = alle.Bisher,
            Sicht = fr,
            Einteilung = alle.Einteilung,
            RahmenplanZusatz = alle.RahmenplanZusatz,
            NeueThemen = alle.NeueThemen,
            Neue = alle.Neue,
            Ausschluss = alle.Ausschluss,
            NeueFachfragen = alle.NeueFachfragen,
            EntferntBisher = alle.EntferntBisher,
        };
    }

    /// <summary>
    /// AP2-Szenarien genau einer Fachrichtung (Quelle der Klausur: "ap2" = si, "ap2_&lt;fr&gt;"), nur angehaengt.
    /// Phase 10 W1: ist die Fachrichtung noch nicht geladen (Pruefung von vor einem Wechsel), wird sie hier nachgeladen.
    /// </summary>
    public IReadOnlyList<Lerninhalt> Ap2SzenarienFuer(string fachrichtung) =>
        Alle._ap2Je.GetOrAdd(fachrichtung, fr => MitFachrichtung(fr).Ap2Szenarien.Where(e => e.Zugehoerigkeit == fr && !e.ImPaket).ToList());

    /// <summary>
    /// Rahmenplan der Sicht FIAE, FIDP oder FIDV: Kopie des bisherigen Plans, dazu die Lernfelder der
    /// Fachrichtung aus dem Zusatz (Feld "fachrichtung") und die AP2-Zuordnung ihrer Punkte.
    /// </summary>
    public static JsonObject RahmenplanFuer(JsonObject rahmenplan, JsonObject zusatz, string fachrichtung)
    {
        var plan = (JsonObject)rahmenplan.DeepClone();
        if (zusatz["lernfelder"] is JsonArray felder && plan["lernfelder"] is JsonArray ziel)
        {
            foreach (var feld in felder.OfType<JsonObject>().Where(f => (string?)f[Fachrichtungen.Feld] == fachrichtung))
            {
                var kopie = (JsonObject)feld.DeepClone();
                kopie.Remove(Fachrichtungen.Feld);
                kopie.Remove("beleg");
                ziel.Add(kopie);
            }
        }
        if (zusatz["ap2"] is JsonObject zuordnung && zuordnung[fachrichtung] is JsonObject punkte && plan["punkte"] is JsonArray alle)
        {
            foreach (var punkt in alle.OfType<JsonObject>())
            {
                if ((string?)punkt["id"] is { } id && punkte[id] is JsonObject eintrag && eintrag["bereiche"] is JsonArray bereiche)
                {
                    punkt["ap2"] = bereiche.DeepClone();
                }
            }
        }
        return plan;
    }

    private static (Dictionary<string, IReadOnlyList<Thema>>, Dictionary<string, string?>) ThemenMitLernen(Lerninhalte bisher, byte[]? datei)
    {
        var themen = bisher.Themen.ToDictionary(p => p.Key, p => p.Value);
        var neue = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (datei is null || LadeObjekt(_ => datei, ThemenDatei)["themen"] is not JsonObject daten)
        {
            return (themen, neue);
        }
        foreach (var (kurz, eintraege) in daten)
        {
            if (!Fachbereiche.Schluessel.TryGetValue(kurz, out var voll))
            {
                throw new InvalidDataException("lernen/themen.json: unbekannter Fachbereich " + kurz);
            }
            var liste = themen.TryGetValue(voll, out var alt) ? alt.ToList() : [];
            foreach (var e in eintraege!.AsArray().OfType<JsonObject>())
            {
                var thema = new Thema((string)e["id"]!, (string)e["name"]!, (string)e["kurz"]!, voll);
                liste.Add(thema);
                neue[thema.Id] = e[Fachrichtungen.Feld] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;
            }
            themen[voll] = liste;
        }
        return (themen, neue);
    }

    private static List<string> Reihenfolge(Dictionary<string, IReadOnlyList<Thema>> themen) =>
        Fachbereiche.Alle.SelectMany(f => themen.TryGetValue(f, out var liste) ? liste : []).Select(t => t.Id).ToList();
}

/// <summary>
/// Phase 9 W2 (Plan 12.1): inhalte_csharp/lernen/einteilung_bisher.json, erzeugt von
/// werkzeuge/inhalte/einteilen.py. Je Inhaltsart Schluessel (Fragetext, Titel oder Kennung) -> "si"
/// oder "gemeinsam"; ohne Eintrag gilt si.
/// </summary>
public sealed class Einteilung
{
    public const string Karteikarten = "karteikarten";
    public const string Quizfragen = "quizfragen";
    public const string Ap1 = "szenarien_ap1";
    public const string Ap2 = "szenarien_ap2";
    public const string Projekte = "projektarbeiten";
    public const string Fachgespraech = "fachgespraech";

    /// <summary>Die im Programm erzeugten Subnetz-Aufgaben (hinter quizfragen.json), Weisung P9-6: gemeinsam.</summary>
    public const string QuizErzeugt = "quizfragen_erzeugt";

    public static readonly IReadOnlyList<string> Arten = [Karteikarten, Quizfragen, QuizErzeugt, Ap1, Ap2, Projekte, Fachgespraech];

    public static readonly Einteilung Leer = new([]);

    private readonly Dictionary<string, Dictionary<string, string>> _werte;

    private Einteilung(Dictionary<string, Dictionary<string, string>> werte) => _werte = werte;

    /// <summary>Datei lesen; nur "si" und "gemeinsam" sind gueltige Werte (sonst Abbruch).</summary>
    public static Einteilung Laden(byte[] datei)
    {
        var wurzel = JsonNode.Parse(datei) as JsonObject
            ?? throw new InvalidDataException(EinteilungName + " enthaelt kein Objekt");
        var werte = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var art in Arten)
        {
            var teil = new Dictionary<string, string>(StringComparer.Ordinal);
            if (wurzel[art] is JsonObject eintraege)
            {
                foreach (var (schluessel, wert) in eintraege)
                {
                    var text = wert is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;
                    if (text is not (Fachrichtungen.Systemintegration or Fachrichtungen.Gemeinsam))
                    {
                        throw new InvalidDataException(EinteilungName + ": unbekannter Wert bei " + art + " '" + schluessel + "'");
                    }
                    teil[schluessel] = text;
                }
            }
            werte[art] = teil;
        }
        return new Einteilung(werte);
    }

    private const string EinteilungName = "lernen/einteilung_bisher.json";

    /// <summary>Wert eines Schluessels; ohne Eintrag si.</summary>
    public string Wert(string art, string? schluessel) =>
        schluessel is not null && _werte.TryGetValue(art, out var teil) && teil.TryGetValue(schluessel, out var wert)
            ? wert : Fachrichtungen.Vorgabe;

    /// <summary>Alle Schluessel einer Art in Dateireihenfolge.</summary>
    public IReadOnlyCollection<string> Schluessel(string art) => _werte.TryGetValue(art, out var teil) ? teil.Keys : [];

    /// <summary>Anzahl der Eintraege mit einem Wert je Art.</summary>
    public int Anzahl(string art, string wert) => _werte.TryGetValue(art, out var teil) ? teil.Values.Count(w => w == wert) : 0;
}

/// <summary>
/// Phase 10 W1 (Weisung P9-13): Dateien aus inhalte_csharp/lernen (Name ohne ".json" -> Inhalt, null = fehlt). Die
/// Listen werden je Datei einmal gelesen und als JSON-Dokument gemerkt, damit das Nachladen einer Fachrichtung sie nicht
/// neu zerlegt; <see cref="Vorab"/> beginnt damit im Hintergrund, waehrend die bisherigen Inhalte laden.
/// </summary>
public sealed class LernenOrdner
{
    private readonly ConcurrentDictionary<string, Lazy<JsonDocument?>> _dokumente;

    public LernenOrdner(Func<string, byte[]?> lesen) : this(lesen, null)
    {
    }

    /// <summary>
    /// Welle A 0.97.0 (Weisung P12-312 Punkt 3, W2): mit den beim Bauen aufgeteilten Lern-Dateien (<paramref name="teile"/>
    /// liefert eine Datei aus inhalte_csharp/lernen_teile, z. B. "teile.json" oder "quizfragen.si.json"; null = gibt es nicht).
    /// </summary>
    public LernenOrdner(Func<string, byte[]?> lesen, Func<string, byte[]?>? teile)
        : this(lesen, new(StringComparer.Ordinal), teile, new Lazy<TeileIndex?>(() => TeileIndex.Laden(teile)))
    {
    }

    private LernenOrdner(Func<string, byte[]?> lesen, ConcurrentDictionary<string, Lazy<JsonDocument?>> dokumente,
        Func<string, byte[]?>? teile, Lazy<TeileIndex?> index)
    {
        Lesen = lesen;
        _dokumente = dokumente;
        _teileLesen = teile;
        _index = index;
    }

    private readonly Func<string, byte[]?>? _teileLesen;
    private readonly Lazy<TeileIndex?> _index;

    /// <summary>Welle A 0.97.0: gibt es die aufgeteilten Lern-Dateien (Index teile.json)?</summary>
    public bool MitTeilen => _index.Value is not null;

    /// <summary>
    /// Welle A 0.97.0: Eintraege der Liste <paramref name="name"/> der <paramref name="fachrichtungen"/> mit ihrer Stelle in der
    /// ganzen Datei, nach Stelle sortiert (gleich den Eintraegen dieser Fachrichtungen in <see cref="Dokument"/>).
    /// </summary>
    public IReadOnlyList<(int Index, JsonElement Eintrag)> TeilEintraege(string name, IEnumerable<string> fachrichtungen)
    {
        var liste = new List<(int Index, JsonElement Eintrag)>();
        foreach (var fr in fachrichtungen)
        {
            if (Teil(name, fr) is not { } dokument)
            {
                continue;
            }
            if (dokument.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("lernen_teile/" + name + "." + fr + ".json enthaelt keine Liste");
            }
            foreach (var paar in dokument.RootElement.EnumerateArray())
            {
                liste.Add((paar[0].GetInt32(), paar[1]));
            }
        }
        liste.Sort((a, b) => a.Index.CompareTo(b.Index));
        return liste;
    }

    /// <summary>Welle A 1.5.0: steht die Liste <paramref name="name"/> im Index der Teile?</summary>
    public bool TeileKennen(string name) => _index.Value?.Kennt(name) == true;

    /// <summary>
    /// Welle A 1.5.0 (Weisung P12-358): wie <see cref="Eintraege"/>, aber die Eintraege der App nur aus den Teilen der
    /// <paramref name="fachrichtungen"/> (statt die ganze Datei zu zerlegen); die Pakete wie dort. Fuer jede dieser
    /// Fachrichtungen stehen hier genau die Eintraege von <see cref="Eintraege"/> mit diesem Wert im Feld "fachrichtung", an
    /// denselben Stellen (Test GemischtTeile_GleichEintraege); Eintraege anderer Fachrichtungen koennen fehlen.
    /// </summary>
    public IReadOnlyList<(int Index, JsonElement Eintrag)> GemischtTeile(string name, IEnumerable<string> fachrichtungen)
    {
        var ergebnis = new List<(int Index, JsonElement Eintrag)>();
        foreach (var (i, e) in TeilEintraege(name, fachrichtungen))
        {
            if (Core.Pakete.FachrichtungsPaket.IstPlatzhalter(e)
                || (Pakete.Count > 0 && Core.Pakete.FachrichtungsPaket.FachrichtungVon(e) is { } fr && Pakete.ContainsKey(fr)))
            {
                continue;
            }
            ergebnis.Add((i, e));
        }
        foreach (var paket in Pakete.Values)
        {
            if (name == Pruefung.Echt.EchtSaetze.DateiName)
            {
                ergebnis.AddRange(paket.Saetze);
            }
            else if (paket.Listen.TryGetValue(name, out var eintraege))
            {
                ergebnis.AddRange(eintraege);
            }
        }
        return ergebnis.OrderBy(e => e.Index).ToList();
    }

    /// <summary>Welle A 0.97.0: die Teile der <paramref name="fachrichtungen"/> schon nebeneinander zerlegen (je Datei eine Aufgabe).</summary>
    public void TeileVorab(IEnumerable<string> fachrichtungen)
    {
        foreach (var fr in fachrichtungen)
        {
            foreach (var name in Lerninhalte.LernenListen.Select(l => l.Name))
            {
                if (_index.Value?.Hat(name, fr) == true)
                {
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            Teil(name, fr);
                        }
                        catch (Exception)
                        {
                            // Lazy merkt sich den Fehler, TeilEintraege meldet ihn
                        }
                    });
                }
            }
        }
    }

    private JsonDocument? Teil(string name, string fr) =>
        _index.Value?.Hat(name, fr) != true || _teileLesen is null ? null
        : _dokumente.GetOrAdd("teil:" + name + "." + fr, _ => new Lazy<JsonDocument?>(() => _teileLesen(name + "." + fr + ".json") is { } datei
            ? Diagnose.LadeTeile.Json(() => JsonDocument.Parse(datei))
            : throw new InvalidDataException("lernen_teile/" + name + "." + fr + ".json fehlt"))).Value;

    /// <summary>Welle A 0.97.0: Index der aufgeteilten Lern-Dateien (teile.json aus werkzeuge/bau/LernenTeile.cs).</summary>
    public sealed class TeileIndex
    {
        private readonly Dictionary<string, (int Laenge, HashSet<string> Teile, HashSet<string> Platzhalter)> _listen;

        private TeileIndex(Dictionary<string, (int, HashSet<string>, HashSet<string>)> listen) => _listen = listen;

        public static TeileIndex? Laden(Func<string, byte[]?>? teile)
        {
            if (teile?.Invoke("teile.json") is not { } datei)
            {
                return null;
            }
            using var dokument = JsonDocument.Parse(datei);
            if (dokument.RootElement.GetProperty("format").GetInt32() != 1)
            {
                throw new InvalidDataException("lernen_teile/teile.json: unbekanntes Format");
            }
            var listen = new Dictionary<string, (int, HashSet<string>, HashSet<string>)>(StringComparer.Ordinal);
            foreach (var liste in dokument.RootElement.GetProperty("listen").EnumerateObject())
            {
                var teileJe = liste.Value.TryGetProperty("teile", out var t) ? t.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal) : [];
                var platzhalter = liste.Value.GetProperty("platzhalter").EnumerateArray().Select(p => p.GetString()!).ToHashSet(StringComparer.Ordinal);
                listen[liste.Name] = (liste.Value.GetProperty("laenge").GetInt32(), teileJe, platzhalter);
            }
            return new TeileIndex(listen);
        }

        /// <summary>Steht die Datei im Index?</summary>
        public bool Kennt(string name) => _listen.ContainsKey(name);

        /// <summary>Gibt es einen Teil dieser Fachrichtung?</summary>
        public bool Hat(string name, string fr) => _listen.TryGetValue(name, out var l) && l.Teile.Contains(fr);

        /// <summary>Hat die Datei Platzhalter dieser Fachrichtung?</summary>
        public bool Platzhalter(string name, string fr) => _listen.TryGetValue(name, out var l) && l.Platzhalter.Contains(fr);
    }

    /// <summary>Ein Ordner ohne Dateien (Pruefung eines Fachrichtungs-Pakets ohne Inhalte der App).</summary>
    public static readonly LernenOrdner Leer = new(_ => null);

    public Func<string, byte[]?> Lesen { get; }

    /// <summary>Liste <paramref name="name"/> als Dokument (null = Datei fehlt); ein Lesefehler kommt hier an.</summary>
    public JsonDocument? Dokument(string name) =>
        _dokumente.GetOrAdd(name, n => new Lazy<JsonDocument?>(() => Lesen(n) is { } datei ? Diagnose.LadeTeile.Json(() => JsonDocument.Parse(datei)) : null)).Value;

    private int _ganzVorab;

    /// <summary>
    /// Welle A 1.5.0: die ganzen Listen der App (mit Platzhaltern), die „nur angehaengt“ eines Fachrichtungs-Pakets braucht, je
    /// Datei nebeneinander schon lesen (einmal je Ordner); Fehler zeigen sich erst bei <see cref="Dokument"/>.
    /// </summary>
    public void GanzVorab()
    {
        if (Interlocked.Exchange(ref _ganzVorab, 1) == 1)
        {
            return;
        }
        foreach (var name in Core.Pakete.FachrichtungsPaket.Listen.Append(Pruefung.Echt.EchtSaetze.DateiName))
        {
            _ = Task.Run(() =>
            {
                try
                {
                    Dokument(name);
                }
                catch (Exception)
                {
                    // nur vorab; derselbe Fehler kommt bei der Pruefung wieder und wird dort behandelt
                }
            });
        }
    }

    /// <summary>Alle Listen schon im Hintergrund lesen (je Datei eine Aufgabe); Fehler zeigen sich erst bei <see cref="Dokument"/>.</summary>
    public void Vorab()
    {
        if (MitTeilen)
        {
            // Welle A 0.97.0 (W2): nur die Teile von FISI (immer geladen) und die kleine Datei des Fachgespraechs; die Teile der
            // gewaehlten Fachrichtung zerlegt MitLernen nebeneinander (TeileVorab)
            TeileVorab([Fachrichtungen.Systemintegration]);
            _ = Task.Run(() =>
            {
                try
                {
                    Dokument(Lerninhalte.FachgespraechDatei);
                }
                catch (Exception)
                {
                    // Lazy merkt sich den Fehler, MitLernen meldet ihn
                }
            });
            return;
        }
        foreach (var name in Lerninhalte.LernenListen.Select(l => l.Name).Append(Lerninhalte.FachgespraechDatei))
        {
            _ = Task.Run(() =>
            {
                try
                {
                    Dokument(name);
                }
                catch (Exception)
                {
                    // Lazy merkt sich den Fehler, MitLernen meldet ihn
                }
            });
        }
    }

    /// <summary>
    /// Welle A 0.91.0 (Weisung P12-300): gueltige Fachrichtungs-Pakete je Fachrichtung (leer = nur die Inhalte der App). Ein
    /// Paket ersetzt die Eintraege der App fuer seine Fachrichtung an denselben Stellen (geprueft „nur angehaengt“) und bringt
    /// neue dahinter mit.
    /// </summary>
    public IReadOnlyDictionary<string, Core.Pakete.FachrichtungsInhalt> Pakete { get; private init; } =
        new Dictionary<string, Core.Pakete.FachrichtungsInhalt>(StringComparer.Ordinal);

    /// <summary>Derselbe Ordner (dieselben schon gelesenen Dateien der App) mit diesen Paketen.</summary>
    public LernenOrdner MitPaketen(IEnumerable<Core.Pakete.FachrichtungsInhalt> pakete) => new(Lesen, _dokumente, _teileLesen, _index)
    {
        Pakete = pakete.ToDictionary(p => p.Fachrichtung, StringComparer.Ordinal),
        BisherLesen = BisherLesen,
    };

    /// <summary>
    /// Welle A 1.30.0 (Sammelliste 484): die bisherigen Lern-Dateien der App (inhalte/, Name ohne ".json"; null = gibt es nicht)
    /// mit den Platzhaltern der FISI-Eintraege; gebraucht fuer „nur angehaengt“ des Pakets lernen_si. null = ohne bisherige Dateien.
    /// </summary>
    public Func<string, byte[]?>? BisherLesen { get; init; }

    /// <summary>
    /// Welle A 1.30.0: Eintraege einer bisherigen Datei der App (bei fachgespraech die Liste "fragen"); leer ohne Datei. Ein
    /// falscher Aufbau wirft wie beim Laden.
    /// </summary>
    public IReadOnlyList<JsonElement> EingebautBisher(string name)
    {
        var dokument = _dokumente.GetOrAdd("inhalte/" + name, _ => new Lazy<JsonDocument?>(() => BisherLesen?.Invoke(name) is { } datei
            ? Diagnose.LadeTeile.Json(() => JsonDocument.Parse(datei)) : null)).Value;
        if (dokument is null)
        {
            return [];
        }
        var wurzel = dokument.RootElement;
        var liste = name == Lerninhalte.FachgespraechDatei
            ? wurzel.ValueKind == JsonValueKind.Object && wurzel.TryGetProperty("fragen", out var f) ? f : default
            : wurzel;
        if (liste.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("inhalte/" + name + ".json: keine Liste");
        }
        return liste.EnumerateArray().ToList();
    }

    private readonly ConcurrentDictionary<string, bool> _platzhalter = new(StringComparer.Ordinal);

    /// <summary>Traegt die App fuer <paramref name="fachrichtung"/> Platzhalter (Inhalte nur im Paket, Vorbereitung 386)?</summary>
    public bool HatPlatzhalter(string fachrichtung) => _platzhalter.GetOrAdd(fachrichtung, fr =>
        Core.Pakete.FachrichtungsPaket.Listen.Any(name => Platzhalter(name, fr))
        // Welle A 1.30.0: FISI auch an den Platzhaltern der bisherigen Dateien (inhalte/)
        || (fr == Core.Pakete.FachrichtungsPaket.BisherFachrichtung && Core.Pakete.FachrichtungsPaket.BisherListen.Any(name =>
            EingebautBisher(name).Any(e => Core.Pakete.FachrichtungsPaket.IstPlatzhalter(e) && Core.Pakete.FachrichtungsPaket.FachrichtungVon(e) == fr))));

    private bool Platzhalter(string name, string fr) => _index.Value is { } index && index.Kennt(name)
        ? index.Platzhalter(name, fr)
        : Eingebaut(name).Any(e => Core.Pakete.FachrichtungsPaket.IstPlatzhalter(e) && Core.Pakete.FachrichtungsPaket.FachrichtungVon(e) == fr);

    /// <summary>Gibt es Pakete oder Platzhalter? Dann laufen alle Listen ueber <see cref="Eintraege"/>.</summary>
    public bool Gemischt => Pakete.Count > 0 || Core.Pakete.FachrichtungsPaket.Fachrichtungen.Any(HatPlatzhalter);

    /// <summary>
    /// Fehlen der Fachrichtung alle eigenen Inhalte (die App traegt nur Platzhalter und kein Paket ist geladen)?
    /// </summary>
    public bool Fehlt(string fachrichtung) => !Pakete.ContainsKey(fachrichtung) && HatPlatzhalter(fachrichtung);

    /// <summary>
    /// Eintraege der App in einer Datei: Liste (karteikarten …), bei fachgespraech die Liste "fragen", bei pruefungssaetze die
    /// Liste "saetze"; leer, wenn es die Datei nicht gibt. Ein falscher Aufbau wirft wie beim Laden.
    /// </summary>
    public IReadOnlyList<JsonElement> Eingebaut(string name)
    {
        if (Dokument(name) is not { } dokument)
        {
            return [];
        }
        var wurzel = dokument.RootElement;
        var liste = name switch
        {
            Lerninhalte.FachgespraechDatei => wurzel.ValueKind == JsonValueKind.Object && wurzel.TryGetProperty("fragen", out var f) ? f : default,
            Pruefung.Echt.EchtSaetze.DateiName => wurzel.ValueKind == JsonValueKind.Object && wurzel.TryGetProperty("saetze", out var s) ? s : default,
            _ => wurzel,
        };
        if (liste.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("lernen/" + name + ".json: keine Liste");
        }
        return liste.EnumerateArray().ToList();
    }

    /// <summary>
    /// Alle Eintraege einer Datei mit ihrer Stelle, Pakete eingemischt: Eintraege der App ohne Platzhalter, fuer eine
    /// Fachrichtung mit Paket stattdessen die des Pakets (an denselben Stellen, dazu neue dahinter); nach Stelle sortiert.
    /// </summary>
    public IReadOnlyList<(int Index, JsonElement Eintrag)> Eintraege(string name)
    {
        var app = Eingebaut(name);
        var ergebnis = new List<(int, JsonElement)>(app.Count);
        for (var i = 0; i < app.Count; i++)
        {
            if (Core.Pakete.FachrichtungsPaket.IstPlatzhalter(app[i])
                || (Pakete.Count > 0 && Core.Pakete.FachrichtungsPaket.FachrichtungVon(app[i]) is { } fr && Pakete.ContainsKey(fr)))
            {
                continue;
            }
            ergebnis.Add((i, app[i]));
        }
        foreach (var paket in Pakete.Values)
        {
            if (name == Pruefung.Echt.EchtSaetze.DateiName)
            {
                ergebnis.AddRange(paket.Saetze);
            }
            else if (paket.Listen.TryGetValue(name, out var eintraege))
            {
                ergebnis.AddRange(eintraege);
            }
        }
        return ergebnis.OrderBy(e => e.Item1).ToList();
    }

    /// <summary>Datei pruefungssaetze.json mit eingemischten Paketen (ohne Platzhalter); null, wenn es keine gibt.</summary>
    public byte[]? Saetze()
    {
        if (Pakete.Count == 0 && !Core.Pakete.FachrichtungsPaket.Fachrichtungen.Any(fr => Platzhalter(Pruefung.Echt.EchtSaetze.DateiName, fr)))
        {
            return Lesen(Pruefung.Echt.EchtSaetze.DateiName);
        }
        var format = Dokument(Pruefung.Echt.EchtSaetze.DateiName) is { } d && d.RootElement.ValueKind == JsonValueKind.Object
            && d.RootElement.TryGetProperty("format", out var f) && f.TryGetInt32(out var n) ? n : Pruefung.Echt.EchtSaetze.Format;
        return Core.Pakete.FachrichtungsPaket.SaetzeBytes(format, Eintraege(Pruefung.Echt.EchtSaetze.DateiName).Select(e => e.Eintrag));
    }

    /// <summary>
    /// A 0.94.0 (Weisung P12-304): Kennungen der Pruefungssaetze, die laut ausschluss.json der App oder eines Pakets nicht
    /// mehr angeboten werden (Datei "pruefungssaetze", Stelle in der ganzen Liste, genau diese Kennung; steht an der Stelle
    /// ein anderer Satz, wirkt der Ausschluss nicht).
    /// </summary>
    public IReadOnlyList<string> AusgeschlosseneSaetze()
    {
        IEnumerable<(string Datei, int Stelle, string Frage)> alle = Lesen(Lerninhalte.AusschlussDatei) is { } aus
            ? Lerninhalte.AusschlussLaden(aus) : [];
        var saetze = alle.Concat(PaketAusschluss).Where(a => a.Datei == Pruefung.Echt.EchtSaetze.DateiName).ToList();
        if (saetze.Count == 0)
        {
            return [];
        }
        var eintraege = Eintraege(Pruefung.Echt.EchtSaetze.DateiName);
        return eintraege.Where(e => e.Eintrag.ValueKind == JsonValueKind.Object && e.Eintrag.TryGetProperty("kennung", out var k)
                && k.ValueKind == JsonValueKind.String && saetze.Any(a => a.Stelle == e.Index && a.Frage == k.GetString()))
            .Select(e => e.Eintrag.GetProperty("kennung").GetString()!).ToList();
    }

    /// <summary>
    /// A 1.18.0 (L0, Weisung P12-424 Nico 1b und 5a): geloeschte Pruefungssaetze (Kennung, Fassung) laut
    /// <see cref="Lerninhalte.GeloeschtDatei"/> der App; leer ohne Datei oder bei einem Lesefehler (dann bleibt ein offener Lauf).
    /// </summary>
    public IReadOnlyList<(string Kennung, int Fassung)> GeloeschteSaetze()
    {
        if (Lesen(Lerninhalte.GeloeschtDatei) is not { } roh)
        {
            return [];
        }
        try
        {
            using var dokument = JsonDocument.Parse(roh);
            return [.. dokument.RootElement.GetProperty("eintraege").EnumerateArray()
                .Where(e => e.GetProperty("datei").GetString() == Pruefung.Echt.EchtSaetze.DateiName)
                .Select(e => (e.GetProperty("kennung").GetString()!, e.TryGetProperty("fassung", out var f) ? f.GetInt32() : 1))];
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return [];
        }
    }

    /// <summary>Ausschluesse aus den Paketen (zu denen aus ausschluss.json der App).</summary>
    public IEnumerable<(string Datei, int Stelle, string Frage)> PaketAusschluss => Pakete.Values.SelectMany(p => p.Ausschluss);

    /// <summary>
    /// Bekannte Laenge einer Liste (App oder Paket, die hoechste Stelle plus 1): Stellen des Lernstands dahinter gehoeren zu
    /// Inhalten, die auf diesem Geraet fehlen (Hinweis nach einem Abgleich).
    /// </summary>
    public int Laenge(string name) => Math.Max(Eingebaut(name).Count, Pakete.Values.Select(p => p.Ende(name)).DefaultIfEmpty(0).Max());
}

/// <summary>
/// Phase 10 W2: eine neue Frage fuers Fachgespraech; <paramref name="Nummer"/> = Stelle in lernen/fachgespraech.json
/// (ab 1), <paramref name="Daten"/> der Eintrag fuer die Ladepruefung.
/// </summary>
public sealed record NeueFachfrage(Projekt.ProjektFrage Frage, string Zugehoerigkeit, int Nummer, JsonObject Daten);
