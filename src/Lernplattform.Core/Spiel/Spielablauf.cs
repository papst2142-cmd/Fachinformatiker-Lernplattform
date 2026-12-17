using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// Phase 7, W8: wo ein Durchgang seine Ereignisse und die Bestenliste ablegt (Python: die Datenbank
/// hinter <c>Game.db</c>). Geschrieben wird nur innerhalb einer <see cref="Sitzung"/>.
/// </summary>
public interface ISpielSpeicher
{
    /// <summary>Schreibrecht fuer eine Aktion; null: gerade laeuft ein anderer Vorgang (nichts schreiben).</summary>
    IDisposable? Sitzung();

    /// <summary>log_game_event: Rueckgabe der Zeitstempel der Zeile, null = nicht gespeichert.</summary>
    string? Schreiben(string art, string daten);

    /// <summary>game_events: chronologisch (Zeitstempel, dann Nummer), Daten wie json.loads.</summary>
    List<SpielEreignis> Ereignisse();

    /// <summary>
    /// Weisung P8-5 (L3): wer die Stadt-Zeilen geschrieben hat, Stand des letzten <see cref="Ereignisse"/>
    /// (null: ein Speicher ohne Geraete, alles zaehlt als ein Geraet).
    /// </summary>
    SpielGeraete? Geraete => null;

    /// <summary>
    /// Sammelliste 266: wie oft ein Schreiber im Hintergrund schon an einer Zeile gescheitert ist (zaehlt nur hoch; ohne
    /// Hintergrund-Schreiber immer 0).
    /// </summary>
    int Stoerungen => 0;

    /// <summary>log_record: eine Zeile der Bestenliste (daten ist JSON-Text).</summary>
    bool BestenSchreiben(string lauf, string art, string schluessel, object? wert, string daten);

    /// <summary>records: alle Zeilen der Bestenliste chronologisch.</summary>
    List<BestenZeile> Bestenliste();

    /// <summary>reset_records</summary>
    bool BestenlisteLoeschen();

    /// <summary>
    /// game_event_stamp: (Anzahl, hoechste Nummer, juengster Zeitstempel) der Zeilen des Durchgangs;
    /// null = kein Stempel (dann wird nach jedem Schreiben voll neu gerechnet).
    /// </summary>
    SpielStempel? Stempel();

    /// <summary>Die Zeilen des Durchgangs mit einer Nummer ueber <paramref name="nummer"/>, nach Nummer.</summary>
    List<SpielZeile> ZeilenNach(long nummer);
}

/// <summary>Stempel des Ereignisprotokolls eines Durchgangs (Python: Tupel aus COUNT, MAX(id), MAX(timestamp)).</summary>
public readonly record struct SpielStempel(long Anzahl, long? Nummer, object? Zeit);

/// <summary>Eine Zeile aus spiel_ereignisse (Nummer, Zeitstempel, Art, Daten als JSON-Text).</summary>
public sealed record SpielZeile(long Nummer, object? Zeit, string Art, string? Daten);

/// <summary>Das Spiel darf gerade nicht schreiben (Abgleich, Uebernahme, Update oder Sicherung einspielen laeuft).</summary>
public sealed class SpielBelegtAusnahme() : Exception("Spiel: ein anderer Vorgang laeuft, nichts geschrieben");

/// <summary>
/// Phase 7, W3: Speicher eines Durchgangs im Arbeitsspeicher (wie die Tabellen spiel_ereignisse und
/// spiel_bestenliste) fuer Tests und Vergleichswerte. Die Daten stehen als JSON-Text darin wie in
/// Python; die Fassung in der Datenbank ist <see cref="SpielDatenbank"/> (W8).
/// </summary>
public sealed class SpielSpeicher(Func<string>? uhr = null) : ISpielSpeicher
{
    private readonly Func<string> uhr = uhr ?? (() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
    private readonly List<(long Nr, string Zeit, string Art, string Daten)> ereignisse = [];
    private readonly List<(long Nr, BestenZeile Zeile)> bestenliste = [];
    private long nummer;

    public IDisposable? Sitzung() => new Leer();

    public string? Schreiben(string art, string daten)
    {
        var zeit = uhr();
        ereignisse.Add((checked(++nummer), zeit, art, daten));
        return zeit;
    }

    public List<SpielEreignis> Ereignisse() =>
        [.. ereignisse.OrderBy(e => e.Zeit, StringComparer.Ordinal).ThenBy(e => e.Nr)
            .Select(e => new SpielEreignis(e.Zeit, e.Art, Py.Lesen(e.Daten) as PyObjekt ?? []))];

    /// <summary>Die geschriebenen Ereignisse in der Reihenfolge des Schreibens (Art, JSON-Text).</summary>
    public IReadOnlyList<(string Art, string Daten)> Geschrieben => [.. ereignisse.Select(e => (e.Art, e.Daten))];

    public bool BestenSchreiben(string lauf, string art, string schluessel, object? wert, string daten)
    {
        bestenliste.Add((checked(++nummer), new BestenZeile(uhr(), lauf, art, schluessel, wert is null ? null : Py.F(wert),
            Py.Lesen(daten) as PyObjekt ?? [])));
        return true;
    }

    public List<BestenZeile> Bestenliste() => [.. bestenliste.OrderBy(z => z.Zeile.Zeit, StringComparer.Ordinal).ThenBy(z => z.Nr).Select(z => z.Zeile)];

    public bool BestenlisteLoeschen()
    {
        bestenliste.Clear();
        return true;
    }

    public SpielStempel? Stempel() => ereignisse.Count == 0
        ? new SpielStempel(0, null, null)
        : new SpielStempel(ereignisse.Count, ereignisse.Max(e => e.Nr), ereignisse.Select(e => e.Zeit).Max(StringComparer.Ordinal));

    public List<SpielZeile> ZeilenNach(long nummer) =>
        [.. ereignisse.Where(e => e.Nr > nummer).OrderBy(e => e.Nr).Select(e => new SpielZeile(e.Nr, e.Zeit, e.Art, e.Daten))];

    private sealed class Leer : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

/// <summary>
/// Phase 7, W3: die Klasse <c>Game</c> aus <c>fisi_game.py</c> (Python 0.63.2, Z. 5042-6006) fuer
/// einen Durchgang: Ereignisse schreiben (_log, mit JSON wie Python), den Spielstand fortschreiben,
/// Erfolge pruefen und die Bestenliste fuehren. Die Aktionen selbst stehen in <see cref="SpielAktionen"/>.
/// Nicht threadsicher: ein Spielablauf wird nur von einem Thread benutzt (wie Game in Python).
/// </summary>
public sealed class Spielablauf
{
    private bool pruefe;
    private PySet einmal = [];
    private SpielStempel? stempel;   // _stamp: Stempel, zu dem der Spielstand genau passt (null: neu rechnen)
    private int schritte;   // _incremental
    private IDisposable? sitzung;
    private int tiefe;

    /// <param name="uhr">Nur fuer den Speicher im Arbeitsspeicher (ohne <paramref name="speicher"/>).</param>
    public Spielablauf(PyObjekt inhalt, ISpielSpeicher? speicher = null, Func<string>? uhr = null)
    {
        Inhalt = inhalt;
        Speicher = speicher ?? new SpielSpeicher(uhr);
        Stand = Neuaufbau();
    }

    public PyObjekt Inhalt { get; }

    /// <summary>
    /// Welle A 1.31.0 (Sammelliste 485, Nico 2b): die Fachrichtung dieses Spielstands. Die Bestenliste zaehlt nur Zeilen derselben
    /// Fachrichtung (<see cref="Spielstaende.BestenFuer"/>); neue Zeilen eines FIAE-, FIDP- oder FIDV-Spielstands tragen das Feld
    /// fachrichtung in daten, FISI-Zeilen bleiben ohne (byte-gleich wie vorher).
    /// </summary>
    public string Fachrichtung { get; init; } = Spielstaende.Fisi;

    /// <summary>
    /// Welle A 0.88.0: Grund, warum gerade kein Spielschritt geht (null = es geht). Die Sitzung setzt ihn, solange die Figur in
    /// einer Paket-Stadt ist, deren Paket auf diesem Geraet fehlt; ohne (Tests, Werkzeug, Fingerabdruecke) wie bisher.
    /// </summary>
    public Func<string?>? Sperre { get; set; }

    public ISpielSpeicher Speicher { get; }

    /// <summary>Wie oft ein Ereignis nicht gespeichert wurde (Python: log_game_event gab False).</summary>
    public int NichtGespeichert { get; private set; }

    /// <summary>state (mit der Zuordnung der Stadt-Schritte zu den Geraeten, Weisung P8-5 L3)</summary>
    public Spielstand Stand
    {
        get => stand;
        private set
        {
            stand = value;
            SpielGeraete.Setzen(value, geraete);
        }
    }

    private Spielstand stand = null!;
    private SpielGeraete? geraete;

    /// <summary>unlocked: neu erreichte Abzeichen-Stufen fuer die Anzeige.</summary>
    public List<PyObjekt> Freigeschaltet { get; } = [];

    /// <summary>knowledge(): Wissensstand je Fachbereich aus dem Lernstand.</summary>
    public Func<PyObjekt> Wissen { get; set; } = () => [];

    /// <summary>topic_knowledge(): Wissensstand je Thema aus dem Lernstand.</summary>
    public Func<PyObjekt> ThemenWissen { get; set; } = () => [];

    /// <summary>rent_mode(): Schalter "Miete" der Optionen dieses Geraets (Phase 9 W4; die Oberflaeche liest einstellungen.json).</summary>
    public Func<bool> MieteSchalter { get; set; } = () => false;

    /// <summary>learned_projects(): im Lernbereich bearbeitete Testprojekte.</summary>
    public Func<PySet> LernProjekte { get; set; } = () => [];

    /// <summary>personal_events (Tests und das Szenario des Fingerabdrucks schalten es ab).</summary>
    public Func<Spielstand, long, PyObjekt, List<object?>> PersonalEreignisse { get; set; } = (stand, tag, inhalt) => Betrieb.PersonalEreignisse(stand, tag, inhalt);

    /// <summary>Wie oft der schrittweise Spielstand am Feierabend vom Neuaufbau abwich (Python: Zeile in fehler.log).</summary>
    public int Abweichungen { get; private set; }

    /// <summary>_incremental: schrittweise angewendete Ereignisse seit dem letzten Neuaufbau.</summary>
    public int Schritte => schritte;

    /// <summary>Die Felder der letzten Pruefung am Feierabend, die abwichen (leer: gleich).</summary>
    public List<string> LetzteUnterschiede { get; private set; } = [];

    /// <summary>firm_levels: Wissensstand je Fachbereich und je Thema zusammen.</summary>
    public PyObjekt FirmenStufen()
    {
        var stufen = new PyObjekt();
        foreach (var (k, v) in Wissen())
        {
            Py.Setzen(stufen, k, v);
        }
        foreach (var (k, v) in ThemenWissen())
        {
            Py.Setzen(stufen, k, v);
        }
        return stufen;
    }

    /// <summary>Alles, was der Feierabend der Firma und die Firmen-Aktionen vom Lernstand brauchen.</summary>
    public FirmenWissen FirmenWissen() => new(FirmenStufen(), ThemenWissen(), LernProjekte()) { Personal = PersonalEreignisse };

    /// <summary>reload: Spielstand aus allen Ereignissen neu berechnen.</summary>
    public Spielstand Neuaufbau()
    {
        // Wirft der Neuaufbau (kaputtes Ereignis im Protokoll), bleibt der Stempel leer: jede weitere
        // Aktion rechnet wieder voll neu und wirft wie Python, statt still auf dem alten Stand weiterzurechnen
        stempel = null;
        var vorher = Speicher.Stempel();
        var ereignisse = Speicher.Ereignisse();
        geraete = Speicher.Geraete;
        Stand = new Spielstand(ereignisse, Inhalt);
        einmal = Stand.EinmalGezaehlt();
        stempel = vorher;
        schritte = 0;
        return Stand;
    }

    /// <summary>_current_stamp: der Stempel des Protokolls, wenn der Spielstand genau dazu passt (sonst null).</summary>
    private SpielStempel? AktuellerStempel() =>
        stempel is { } gemerkt && Speicher.Stempel() is { } jetzt && jetzt == gemerkt ? jetzt : null;

    /// <summary>
    /// _log: ein Ereignis als JSON schreiben, es (wie json.loads) auf den Spielstand anwenden und danach
    /// die Erfolge pruefen. Am Feierabend gilt wie in Python der vollstaendige Neuaufbau, wenn der
    /// schrittweise Stand abweicht (_verify_state).
    /// </summary>
    public void Log(string art, PyObjekt daten)
    {
        Betreten();
        try
        {
            Schreiben(art, daten);
        }
        finally
        {
            Verlassen();
        }
    }

    /// <summary>
    /// Eine Aktion beginnt (geschachtelt: nur die aeusserste zaehlt). Das Schreibrecht holt erst
    /// <see cref="Sichern"/> vor dem ersten Schreiben (Weisung P8-5, L4, Sammelliste 92): eine Aktion,
    /// die nur liest (Erfolge pruefen ohne neue Abzeichen), laeuft auch waehrend eines Abgleichs, wie in Python.
    /// </summary>
    private void Betreten() => tiefe += 1;

    /// <summary>
    /// Schreibrecht fuer die laufende Aktion vor ihrem ersten Schreiben holen; danach gilt es bis zum Ende der
    /// aeussersten Aktion. Laeuft gerade Abgleich, Uebernahme, Update oder Sicherung einspielen, schreibt die
    /// Aktion gar nichts (das erste Schreiben kommt vor jeder Aenderung am Spielstand).
    /// </summary>
    private void Sichern()
    {
        if (tiefe == 0)
        {
            throw new InvalidOperationException("Das Spiel schreibt nur innerhalb einer Aktion");
        }
        sitzung ??= Speicher.Sitzung() ?? throw new SpielBelegtAusnahme();
    }

    private void Verlassen()
    {
        tiefe -= 1;
        if (tiefe == 0)
        {
            sitzung?.Dispose();
            sitzung = null;
        }
    }

    private void Schreiben(string art, PyObjekt daten)
    {
        var text = PythonJson.Standard(daten);
        Sichern();
        var vorher = AktuellerStempel();
        var stoerungen = Speicher.Stoerungen;
        if (Speicher.Schreiben(art, text) is null)
        {
            // Nicht gespeichert (Python: log_game_event gibt False, danach voll neu gerechnet)
            NichtGespeichert += 1;
            Neuaufbau();
            if (art != Ereignisse.Erfolg)
            {
                ErfolgePruefen(feierabend: art == Ereignisse.Feierabend);
            }
            return;
        }
        NachAnhaengenFuerTests?.Invoke(art);
        if (!Nachtragen(vorher, art, text))
        {
            // Protokoll sonst geaendert (Abgleich, Uebernahme, Uhr zurueck) oder nicht (ganz) angewendet:
            // neu rechnen (wirft wie Python, falls das Ereignis selbst den Fehler ausloest)
            Neuaufbau();
            if (Speicher.Stoerungen != stoerungen && !StoerungAlt.Value)
            {
                // Sammelliste 266: der Schreiber ist inzwischen an einer Zeile gescheitert und hat die angenommene Zeile
                // dieses Schritts mit verworfen; der Stand kommt neu aus der Datenbank. Der Schritt ist nicht gespeichert
                // (vorher galt er als gespeichert und das Bett verschob die Tickets ein zweites Mal, Lauf 741)
                NichtGespeichert += 1;
                if (art != Ereignisse.Erfolg)
                {
                    ErfolgePruefen(feierabend: art == Ereignisse.Feierabend);
                }
                return;
            }
        }
        else if (art == Ereignisse.Feierabend)
        {
            Pruefen();
        }
        // Phase 8 W8: nur Darstellung (Toene), nach dem Anwenden; Erfolge danach melden sich selbst.
        // Weisung P8-19: eine Ausnahme der Darstellung beruehrt nie die Spiel-Logik (fehler.log, weiter)
        try
        {
            NachEreignis?.Invoke(art, daten);
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben("Spiel: Darstellung nach Ereignis " + art + " fehlgeschlagen: " + fehler.GetType().Name + ": " + fehler.Message, NachEreignisFehlerPfad);
        }
        if (art != Ereignisse.Erfolg)
        {
            ErfolgePruefen(feierabend: art == Ereignisse.Feierabend);
        }
    }

    /// <summary>Gegenprobe Sammelliste 266: Verhalten bis A 0.54.0 (Schritt gilt trotz Stoerung als gespeichert), nur Tests, je Ablauf.</summary>
    internal static readonly AsyncLocal<bool> StoerungAlt = new();

    /// <summary>Nur Tests (Sammelliste 266): nach dem Anhaengen einer Zeile, vor dem Weiterrechnen (Art der Zeile).</summary>
    internal Action<string>? NachAnhaengenFuerTests { get; set; }

    /// <summary>Phase 8 W8: nach jedem gespeicherten Ereignis (Art, Daten), nur fuer die Darstellung (Toene).</summary>
    public Action<string, PyObjekt>? NachEreignis { get; set; }

    /// <summary>fehler.log fuer eine Ausnahme in <see cref="NachEreignis"/>; null = Datenordner (nur Tests setzen ihn).</summary>
    public string? NachEreignisFehlerPfad { get; set; }

    /// <summary>
    /// _apply_written: nur schrittweise weiterrechnen, wenn seit dem Stempel <paramref name="vorher"/>
    /// genau diese eine Zeile dazukam und sie in der Sortierung des Neuaufbaus (Zeitstempel, dann
    /// Nummer) zuletzt steht; false: voll neu rechnen.
    /// </summary>
    private bool Nachtragen(SpielStempel? vorher, string art, string text)
    {
        if (vorher is not { } alt || Speicher.Stempel() is not { } nach || nach.Anzahl != checked(alt.Anzahl + 1))
        {
            return false;
        }
        if (Speicher.ZeilenNach(alt.Nummer ?? 0) is not [var zeile]
            || zeile.Nummer != nach.Nummer || zeile.Art != art || zeile.Daten != text
            || zeile.Zeit is not string zeit || !Equals(zeit, nach.Zeit)
            || (alt.Zeit is not null && !(alt.Zeit is string altZeit && string.CompareOrdinal(zeit, altZeit) >= 0)))
        {
            return false;
        }
        PyObjekt nutz;
        try
        {
            if (Py.Lesen(text) is not PyObjekt gelesen)
            {
                return false;
            }
            nutz = gelesen;
        }
        catch (Exception fehler) when (fehler is FormatException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return false;
        }
        if (!Anwenden(zeit, art, nutz))
        {
            return false;
        }
        stempel = nach;
        return true;
    }

    /// <summary>
    /// STATE_COPY = True: das Ereignis auf einer Kopie des Spielstands anwenden. Wer den alten Stand
    /// haelt, sieht ihn unveraendert; schlaegt das Anwenden fehl, bleibt er der geltende Stand
    /// (false: voll neu rechnen).
    /// </summary>
    private bool Anwenden(string zeit, string art, PyObjekt nutz)
    {
        var stand = Stand.Kopie();
        var marken = new PySet(einmal);
        try
        {
            var tagVorher = stand.Tag;
            // Ein uebersprungenes Doppel (E-5, false) kommt nicht in history und zaehlt nicht fuer die Tagestickets
            if (stand.Anwenden(new SpielEreignis(zeit, art, nutz), marken))
            {
                stand.BearbeitetNotieren(art, nutz, tagVorher);
            }
        }
        catch (Exception)
        {
            stempel = null;
            return false;
        }
        Stand = stand;
        einmal = marken;
        schritte += 1;
        return true;
    }

    /// <summary>
    /// _verify_state: nach schrittweisen Ereignissen am Feierabend mit dem vollstaendigen Neuaufbau
    /// vergleichen (GameState.differences); weicht er ab, gilt der Neuaufbau.
    /// </summary>
    private void Pruefen()
    {
        if (schritte == 0)
        {
            return;
        }
        if (Speicher.Stempel() is not { } jetzt || stempel != jetzt)
        {
            // Protokoll hat sich sonst geaendert: still neu rechnen (keine Abweichung, wie Python)
            Neuaufbau();
            return;
        }
        var stand = Stand;
        var marken = einmal;
        var neu = Neuaufbau();
        LetzteUnterschiede = stand.Unterschiede(neu);
        if (LetzteUnterschiede.Count > 0)
        {
            Abweichungen += 1;
            return;
        }
        Stand = stand;
        einmal = marken;
    }

    /// <summary>Die Ereignisse einer Aktion nacheinander schreiben; Rueckgabe: die Daten des letzten (wie Python).</summary>
    public PyObjekt Ausfuehren(List<(string Art, PyObjekt Daten)> ereignisse)
    {
        // Welle A 0.88.0 (Plan P12-175 Abschnitt 5): ist die Figur in einer Stadt, deren Paket hier fehlt, geht kein Spielschritt
        if (Sperre?.Invoke() is { } grund)
        {
            throw new SpielFehler(grund);
        }
        Betreten();
        try
        {
            PyObjekt letzte = [];
            foreach (var (art, daten) in ereignisse)
            {
                Schreiben(art, daten);
                letzte = daten;
            }
            return letzte;
        }
        finally
        {
            Verlassen();
        }
    }

    /// <summary>
    /// check_achievements: neu erreichte Abzeichen-Stufen festhalten und die Bestenliste fortschreiben.
    /// Ein aelterer Spielstand ohne Abzeichen bekommt sie still nachgetragen.
    /// </summary>
    public List<PyObjekt> ErfolgePruefen(PyObjekt? wissen = null, bool feierabend = false, bool erzwingen = false)
    {
        Betreten();
        try
        {
            return Erfolge(wissen, feierabend, erzwingen);
        }
        finally
        {
            Verlassen();
        }
    }

    private List<PyObjekt> Erfolge(PyObjekt? wissen, bool feierabend, bool erzwingen)
    {
        var stand = Stand;
        if (pruefe || stand.Profil is null || string.IsNullOrEmpty(stand.ErstesEreignis))
        {
            return [];
        }
        pruefe = true;
        try
        {
            var zeilen = Spielstaende.BestenFuer(Speicher.Bestenliste(), Fachrichtung);
            var gefunden = Betrieb.NeueErfolge(stand, wissen, Inhalt);
            var still = stand.Erfolge.Count == 0 && stand.TageFertig > 0;
            // Ab 0.47: Eine Story, die schon vor dem Update fertig war, wird still als "Normal" nachgetragen
            var alteStory = stand.Schwierigkeitsgrad is null && Betrieb.StoryFertigTag(stand) < stand.Tag;
            var infos = new List<PyObjekt>();
            if (gefunden.Count > 0)
            {
                var tag = Math.Max(1, feierabend ? stand.TageFertig : stand.Tag);
                foreach (var (regel, stufe) in gefunden)
                {
                    var leise = still || (alteStory && Betrieb.StoryAbzeichen.Contains(Py.Str(regel["id"])));
                    var info = Betrieb.FreischaltInfo(stand, regel, stufe, zeilen, Inhalt);
                    Sichern();
                    Speicher.Schreiben(Ereignisse.Erfolg, PythonJson.Standard(new PyObjekt
                    {
                        { "erfolg", regel["id"] }, { "stufe", stufe }, { "tag", tag }, { "nachgetragen", leise },
                    }));
                    if (!leise)
                    {
                        infos.Add(info);
                    }
                }
                Neuaufbau();
            }
            foreach (var (art, schluessel, wert, daten) in Betrieb.BestenNeu(Stand, zeilen, Inhalt, erzwingen))
            {
                Sichern();
                if (Fachrichtung != Spielstaende.Fisi)
                {
                    Py.Setzen(daten, Spielstaende.FrFeld, Fachrichtung);
                }
                Speicher.BestenSchreiben(Stand.ErstesEreignis!, art, schluessel, wert, PythonJson.Standard(daten));
            }
            Freigeschaltet.AddRange(infos);
            return infos;
        }
        finally
        {
            pruefe = false;
        }
    }

    /// <summary>check_knowledge: wie <see cref="ErfolgePruefen"/>, dazu die Wissen-Abzeichen.</summary>
    public List<PyObjekt> WissenPruefen() => ErfolgePruefen(ThemenWissen());

    /// <summary>take_unlocks: je Abzeichen nur die hoechste neue Stufe, Meilenstein-Momente zuerst.</summary>
    public List<PyObjekt> FreischaltungenAbholen()
    {
        var beste = new List<PyObjekt>();
        foreach (var info in Freigeschaltet)
        {
            var stelle = beste.FindIndex(b => Py.Gleich(b["erfolg"], info["erfolg"]));
            if (stelle < 0)
            {
                beste.Add(info);
            }
            else if (Py.Kleiner(beste[stelle]["stufe"], info["stufe"]))
            {
                beste[stelle] = info;
            }
        }
        Freigeschaltet.Clear();
        return [.. beste.OrderBy(i => Py.Wahr(i["moment"]) ? 0 : 1)];
    }

    /// <summary>reset_records: Bestenliste loeschen; der laufende Spielstand traegt sich gleich neu ein.</summary>
    public bool BestenlisteLoeschen()
    {
        Betreten();
        try
        {
            Sichern();
            var ok = Speicher.BestenlisteLoeschen();
            ErfolgePruefen();
            return ok;
        }
        finally
        {
            Verlassen();
        }
    }

    // -- Aktionen (die Pruefung steht in SpielAktionen) --------------------------------

    public PyObjekt Profil(string? name, object? aussehen, object? schwierigkeit = null) =>
        Ausfuehren(SpielAktionen.Profil(Stand, name, aussehen, schwierigkeit));

    public PyObjekt Loesen(object? aufgabe, object? antwort, bool hilfe) =>
        Ausfuehren(SpielAktionen.Loesen(Stand, aufgabe, antwort, hilfe, ThemenWissen()));

    /// <summary>Welle A 0.89.0 (Weisung P12-297 B): eine Quest der Paket-Stadt <paramref name="stadt"/> loesen (Ereignis erledigt).</summary>
    public PyObjekt PaketLoesen(Stadt stadt, object? aufgabe, object? antwort, bool hilfe) =>
        Ausfuehren(PaketQuests.Loesen(stadt, Stand, aufgabe, antwort, hilfe, ThemenWissen()));

    public PyObjekt Ersatzteil(object? aufgabe, object? teil) => Ausfuehren(SpielAktionen.Ersatzteil(Stand, aufgabe, teil));

    public PyObjekt Verschieben(object? aufgabe) => Ausfuehren(SpielAktionen.Verschieben(Stand, aufgabe));

    /// <summary>W7: Moebelstueck im Geschaeft kaufen (wie buy_furniture); Rueckgabe: das neue Stueck (im Karton).</summary>
    public string MoebelKaufen(Geschaefte geschaefte, Stadt stadt, string laden, string moebel, string? stueck = null)
    {
        stueck ??= "m" + Guid.NewGuid().ToString("N")[..10];
        Ausfuehren(geschaefte.MoebelKaufen(stadt, Stand, laden, moebel, stueck));
        return stueck;
    }

    /// <summary>W7: Teil fuer die Firma im Elektromarkt kaufen (liegt sofort im Lager).</summary>
    public PyObjekt TeilKaufen(Geschaefte geschaefte, Stadt stadt, string laden, string teil) =>
        Ausfuehren(geschaefte.TeilKaufen(stadt, Stand, laden, teil));

    /// <summary>Phase 8 W5: Kleidung im Kaufhaus kaufen und gleich anziehen (zwei Zeilen in einem Schritt).</summary>
    public PyObjekt KleidungKaufen(Geschaefte geschaefte, Stadt stadt, string laden, string stueck) =>
        Ausfuehren(Kleidung.Kaufen(stadt, Stand, geschaefte.Daten, laden, stueck, geschaefte.Festzeit));

    /// <summary>
    /// Phase 12 Welle 1 (Nico 2a): Kleidung kaufen wie <see cref="KleidungKaufen"/>, aber nur mit Kleiderschrank und freiem
    /// Platz (<see cref="Charakter.KaufGrund"/>); sonst <see cref="SpielFehler"/> mit dem Hinweis, nichts geschrieben. Diesen
    /// Weg nutzt die Oberflaeche; der alte Weg ohne Platzpruefung bleibt fuer den Kaufhaus-Fingerabdruck.
    /// </summary>
    public PyObjekt KleidungKaufenMitPlatz(Geschaefte geschaefte, Stadt stadt, string laden, string stueck)
    {
        if (Stand.Kleider.ContainsKey(stueck))
        {
            throw new SpielFehler(Charakter.SchonGekauft);
        }
        if (Charakter.KaufGrund(Stand) is { Length: > 0 } grund)
        {
            throw new SpielFehler(grund);
        }
        return KleidungKaufen(geschaefte, stadt, laden, stueck);
    }

    /// <summary>A 1.64.0 (Kurzplan B2P-42, P12-919): ein Outfit mit Farben im Kaufhaus kaufen (kommt in den Schrank).</summary>
    public PyObjekt OutfitKaufen(Stadt stadt, string laden, string modell, PyObjekt farben) =>
        Ausfuehren(Outfits.Kaufen(stadt, Stand, laden, modell, farben));

    /// <summary>A 1.64.0: ein Outfit aus dem Besitz am Kleiderschrank anziehen (profil_gesetzt).</summary>
    public PyObjekt OutfitAnziehen(string modell, PyObjekt farben) => Ausfuehren(Outfits.Anziehen(Stand, modell, farben));

    /// <summary>A 1.65.0 (Weisung P12-958): ein einzelnes Stueck mit Farben im Kaufhaus kaufen (kommt in den Schrank).</summary>
    public PyObjekt TeilKaufenKleidung(Stadt stadt, string laden, string modell, string stelle, PyObjekt farben) =>
        Ausfuehren(Kleidungsteile.Kaufen(stadt, Stand, laden, modell, stelle, farben));

    /// <summary>A 1.65.0 (Weisung P12-958): am Kleiderschrank je Stelle ein Stueck aus dem Besitz anziehen (profil_gesetzt).</summary>
    public PyObjekt KleidungMischen(IReadOnlyDictionary<string, Kleidungsteile.Teil> wahl) => Ausfuehren(Kleidungsteile.Anziehen(Stand, wahl));

    /// <summary>Phase 12 Welle 1 (Nico 3b): Name und Aussehen am Kleiderschrank (gesperrte Teile bleiben, profil_gesetzt).</summary>
    public PyObjekt AmSchrank(string? name, object? aussehen) => Ausfuehren(Charakter.AmSchrank(Stand, name, aussehen));

    /// <summary>A 1.62.0 (Weisung P12-861, B2P-30 F1 = a): Koerper der 3D-Figur einmal waehlen (alte Spielstaende).</summary>
    public PyObjekt KoerperWaehlen(string koerper) => Ausfuehren(Charakter.KoerperWaehlen(Stand, koerper));

    /// <summary>
    /// Phase 12 Welle 1 (Nico 3b): ein Moebel zum Rueckkaufpreis zurueckverkaufen (sell_furniture wie Python: halber Preis,
    /// abgerundet; steht es, wird es vorher aus der Einrichtung genommen). Ereignisart moebel_verkauft, keine neue.
    /// </summary>
    public PyObjekt MoebelVerkaufen(string stueck) => Ausfuehren(SpielAktionen.MoebelVerkaufen(Stand, stueck));

    /// <summary>
    /// Phase 12 Welle 2 (Nico 5b, 1a): im Online-Shop am PC zu Hause bestellen (moebel_gekauft mit „weg“ und „liefertag“,
    /// Geld sofort weg, das Stueck kommt als Paket vor die Haustuer). Rueckgabe: das neue Stueck.
    /// </summary>
    public string Bestellen(Geschaefte geschaefte, string laden, string moebel, string? stueck = null)
    {
        stueck ??= "m" + Guid.NewGuid().ToString("N")[..10];
        Ausfuehren(Spielwelt.Bestellen(Stand, geschaefte, laden, moebel, stueck));
        return stueck;
    }

    /// <summary>Phase 12 Welle 2 (Nico 4a): alle angekommenen Pakete mitnehmen (paket_abgeholt), danach im Karton.</summary>
    public PyObjekt PaketAbholen() => Ausfuehren(Spielwelt.Abholen(Stand));

    /// <summary>Phase 8 W5: gekaufte Kleidung anziehen oder einen Slot ablegen (stueck null), ueberall (Tafel "Figur").</summary>
    public PyObjekt KleidungAnziehen(Geschaefte geschaefte, string slot, string? stueck) =>
        Ausfuehren(Kleidung.Anziehen(Stand, geschaefte.Daten, slot, stueck));

    /// <summary>W7b: Kredit in der Bank aufnehmen (nur in der geoeffneten Bank, sonst wie KreditAufnehmen).</summary>
    public PyObjekt BankKreditAufnehmen(Stadt stadt, object? summe, object? laufzeit, object? paket = null) =>
        Ausfuehren(Schalter.KreditAufnehmen(stadt, Stand, summe, laufzeit, paket));

    /// <summary>W7b: Kredit in der Bank abloesen (nur in der geoeffneten Bank, sonst wie KreditAbloesen).</summary>
    public PyObjekt BankKreditAbloesen(Stadt stadt, object? kredit) => Ausfuehren(Schalter.KreditAbloesen(stadt, Stand, kredit));

    /// <summary>W7b: Firma auf dem Amt gruenden (nur auf dem geoeffneten Amt, sonst wie Gruenden).</summary>
    public PyObjekt AmtGruenden(Stadt stadt, string? name) => Ausfuehren(Schalter.Gruenden(stadt, Stand, name));

    /// <summary>
    /// move_home: Umzug in eine groessere Wohnung, alle Moebel kommen in Kartons. miete true mietet, false kauft;
    /// null nimmt den Schalter aus den Optionen (<see cref="MieteSchalter"/>), wie Python move_home(rent=None).
    /// </summary>
    public PyObjekt Umziehen(object? wohnung, bool? miete = null) =>
        Ausfuehren(SpielAktionen.Umziehen(Stand, wohnung, miete ?? MieteSchalter()));

    public PyObjekt Feierabend() =>
        Ausfuehren(SpielAktionen.Feierabend(Stand, Py.Wahr(Stand.Firma) ? FirmenWissen() : null));

    /// <summary>
    /// Phase 8 W5 (Weisung P8-8b, Nico Option b): am Bett schlafen gehen. Ohne Firma werden alle offenen
    /// Tickets nacheinander verschoben, genau wie mit dem Knopf "Verschieben" (dieselbe Aktion, Reihenfolge
    /// wie <see cref="Spielstand.OffeneTickets"/>), danach derselbe Feierabend. Bricht ein Schritt ab
    /// (Sperre belegt, Fehler), wirft er wie jede Aktion und es gibt keinen Feierabend. Nach einem
    /// Schreibfehler verwirft die Spielschlange die uebrigen Zeilen (auch den Feierabend); war ein Schritt
    /// nicht gespeichert (Stand neu aus der Datenbank), hoert das Bett auf, statt die Tickets erneut zu
    /// verschieben (Test SpielBettTests).
    /// </summary>
    public PyObjekt SchlafenGehen()
    {
        if (!Py.Wahr(Stand.Firma))
        {
            var nicht = NichtGespeichert;
            // Schutz gegen eine Schleife: jedes verschobene Ticket ist heute nicht mehr offen
            for (var schritt = 0; Stand.OffeneTickets() is { Count: > 0 } offen; schritt++)
            {
                if (schritt >= SchlafenHoechstens)
                {
                    throw new SpielFehler("Die offenen Tickets lassen sich nicht verschieben.");
                }
                Verschieben(offen[0]["id"]);
                if (NichtGespeichert != nicht)
                {
                    throw new SpielFehler(Texte.SpielProbeTexte.SchrittNichtGespeichert);
                }
            }
        }
        return Feierabend();
    }

    private const int SchlafenHoechstens = 100;

    public PyObjekt Gruenden(string? name) => Ausfuehren(SpielAktionen.Gruenden(Stand, name));

    public PyObjekt Einstellen(object? bewerbung) => Ausfuehren(SpielAktionen.Einstellen(Stand, bewerbung));

    public PyObjekt Entlassen(object? person) => Ausfuehren(SpielAktionen.Entlassen(Stand, person));

    public PyObjekt Weiterbilden(object? person, string ziel) => Ausfuehren(SpielAktionen.Weiterbilden(Stand, person, ziel));

    public PyObjekt Coachen(object? person) => Ausfuehren(SpielAktionen.Coachen(Stand, person));

    public PyObjekt Entscheiden(object? entscheidung, object? wahl) => Ausfuehren(SpielAktionen.Entscheiden(Stand, entscheidung, wahl));

    public PyObjekt Ausbauen() => Ausfuehren(SpielAktionen.Ausbauen(Stand));

    public PyObjekt RaumBauen(object? raum) => Ausfuehren(SpielAktionen.RaumBauen(Stand, raum));

    public PyObjekt FilialeEroeffnen(string? name) => Ausfuehren(SpielAktionen.FilialeEroeffnen(Stand, name));

    public PyObjekt FilialeAusbauen() => Ausfuehren(SpielAktionen.FilialeAusbauen(Stand));

    public PyObjekt Versetzen(object? person, object? ort) => Ausfuehren(SpielAktionen.Versetzen(Stand, person, ort));

    public PyObjekt Anbieten(object? anfrage, object? zuschlag, PyObjekt? antwort) => Ausfuehren(SpielAktionen.Anbieten(Stand, anfrage, zuschlag, antwort));

    public PyObjekt Delegieren(object? ticket, object? person) => Ausfuehren(SpielAktionen.Delegieren(Stand, ticket, person, FirmenStufen()));

    public PyObjekt KreditAufnehmen(object? summe, object? laufzeit, object? paket = null) =>
        Ausfuehren(SpielAktionen.KreditAufnehmen(Stand, summe, laufzeit, paket));

    public PyObjekt KreditAbloesen(object? kredit) => Ausfuehren(SpielAktionen.KreditAbloesen(Stand, kredit));

    public PyObjekt WerbungBuchen(object? werbung, object? art) => Ausfuehren(SpielAktionen.WerbungBuchen(Stand, werbung, art));

    public PyObjekt WerbungBeenden(object? werbung) => Ausfuehren(SpielAktionen.WerbungBeenden(Stand, werbung));

    public PyObjekt ZertifizierungStarten(object? zert) => Ausfuehren(SpielAktionen.ZertifizierungStarten(Stand, zert));

    public PyObjekt FarmStarten() => Ausfuehren(SpielAktionen.FarmStarten(Stand));

    public PyObjekt FarmLoesen(object? aufgabe, object? antwort, bool hilfe, object? zuschlag = null) =>
        Ausfuehren(SpielAktionen.FarmLoesen(Stand, aufgabe, antwort, hilfe, ThemenWissen(), zuschlag));

    public PyObjekt FarmTeamSetzen(IEnumerable<object?>? team) => Ausfuehren(SpielAktionen.FarmTeamSetzen(Stand, team, ThemenWissen()));

    public PyObjekt FarmMitglied(object? person) => Ausfuehren(SpielAktionen.FarmMitglied(Stand, person, ThemenWissen()));

    public PyObjekt ProjektAnbieten(object? projekt, object? zuschlag, PyObjekt? antwort) =>
        Ausfuehren(SpielAktionen.ProjektAnbieten(Stand, projekt, zuschlag, antwort));

    public PyObjekt ProjektTeamSetzen(object? projekt, IEnumerable<object?>? team) =>
        Ausfuehren(SpielAktionen.ProjektTeamSetzen(Stand, projekt, team, FirmenStufen()));

    public PyObjekt ProjektMitglied(object? projekt, object? person) =>
        Ausfuehren(SpielAktionen.ProjektMitglied(Stand, projekt, person, FirmenStufen()));
}
