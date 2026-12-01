using Lernplattform.Core.Daten;
using Microsoft.Data.Sqlite;
using static Lernplattform.Core.Spiel.PyFormat;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel;

/// <summary>Eine Zeile der Tabelle spiel_plaetze (db.slot_rows()).</summary>
public sealed record PlatzZeile(string Zeit, string? Uid, long Platz, string Lauf, string Aktion, PyObjekt Daten);

/// <summary>slot_layout: {"plaetze": {platz: lauf}, "namen": {platz: name}, "extra": [lauf], "geloescht": {lauf}}.</summary>
public sealed record PlatzBelegung(List<(long Platz, string Lauf)> Plaetze, List<(long Platz, string Name)> Namen, List<string> Extra, HashSet<string> Geloescht)
{
    public string? LaufAuf(long platz) => Plaetze.Where(p => p.Platz == platz).Select(p => p.Lauf).FirstOrDefault();

    /// <summary>_known_runs: alle Durchgaenge auf Plaetzen und als Extra.</summary>
    public HashSet<string> Bekannt => [.. Plaetze.Select(p => p.Lauf), .. Extra];
}

/// <summary>
/// Phase 7, W2: Spielstand-Plaetze und Durchgaenge wie <c>fisi_game.py</c>/<c>fisi_core.py</c> (Python 0.63.2:
/// slot_layout, slot_summary, slot_line, Game.slots, _resolve_run; DBManager.game_events, slot_rows,
/// has_legacy_events, event_counts). Hier wird nur gelesen; Schreiben (Platz anlegen, umbenennen,
/// loeschen, Ereignisse) kommt mit W3 nach der Lesung durch Chat.
/// </summary>
public static class Spielstaende
{
    public const int Anzahl = 3;                     // SLOT_COUNT
    public const string Angelegt = "angelegt";       // SLOT_CREATED
    public const string Geloescht = "geloescht";     // SLOT_DELETED
    public const string Umbenannt = "umbenannt";     // SLOT_RENAMED
    public const int NameMax = 24;                   // SLOT_NAME_MAX
    public const string AlterLauf = "alt";           // LEGACY_RUN
    public const string AktiverLaufSchluessel = "spiel_aktiver_lauf";   // ACTIVE_RUN_KEY (sync_meta)
    public const string Titel = "Spielstände";       // SLOTS_TITLE
    public const string Leer = "Neuer Durchgang";    // SLOT_EMPTY
    public const string ExtraName = "Zusätzlicher Durchgang";

    public const string Hilfe = "Drei Plätze für getrennte Durchgänge. Der Lernfortschritt und die "
        + "Bestenliste gelten für alle Plätze gemeinsam. Abzeichen verdienst du "
        + "in jedem Durchgang neu, erreichte Stufen bleiben in der Bestenliste.";

    // -- Welle A 1.31.0 (Sammelliste 485, Weisung P12-495, Nico 2b): Spielstand je Fachrichtung -------------------------

    /// <summary>
    /// Ein Platz einer anderen Fachrichtung als FISI (FIAE, FIDP, FIDV) wird mit dieser Aktion angelegt; <c>daten</c> traegt
    /// <c>{"fachrichtung": "ae"}</c>. Aeltere Versionen und die Python-Linie kennen nur angelegt/umbenannt/geloescht und
    /// ueberspringen sie: dort bleiben nur die FISI-Plaetze sichtbar, genau wie vorher.
    /// </summary>
    public const string AngelegtFr = "angelegt_fr";

    /// <summary>Umbenennen eines Platzes einer anderen Fachrichtung (daten: name und fachrichtung).</summary>
    public const string UmbenanntFr = "umbenannt_fr";

    /// <summary>Feld in daten (Platz-Zeilen und Bestenliste) fuer die Fachrichtung.</summary>
    public const string FrFeld = "fachrichtung";

    /// <summary>FISI: die heutigen Zeilen ohne Fachrichtung (bleiben byte-gleich).</summary>
    public const string Fisi = "si";

    /// <summary>Gibt es zu dieser Kennung eigene Spielstaende (si, ae, dpa, dv)?</summary>
    public static bool IstFachrichtung(string? fr) => fr is "si" or "ae" or "dpa" or "dv";

    /// <summary>sync_meta-Schluessel des aktiven Spielstands: FISI wie bisher, sonst mit Anhang (spiel_aktiver_lauf_ae).</summary>
    public static string AktiverLaufSchluesselFuer(string fachrichtung) =>
        fachrichtung == Fisi ? AktiverLaufSchluessel : AktiverLaufSchluessel + "_" + fachrichtung;

    /// <summary>Die Fachrichtung in daten einer Zeile (null = keine, also FISI).</summary>
    public static string? FrVon(PyObjekt daten) => Get(daten, FrFeld) is string fr && fr.Length > 0 ? fr : null;

    /// <summary>
    /// Nico 2b: die Bestenliste je Fachrichtung. FISI sind alle Zeilen ohne Feld fachrichtung (alle heutigen Zeilen), sonst
    /// nur die Zeilen mit genau dieser Fachrichtung. Nichts wird umgeschrieben.
    /// </summary>
    public static List<BestenZeile> BestenFuer(IEnumerable<BestenZeile> zeilen, string fachrichtung) =>
        [.. zeilen.Where(z => (FrVon(z.Daten) ?? Fisi) == fachrichtung)];

    /// <summary>
    /// Der Spielinhalt eines Spielstands dieser Fachrichtung. FISI: genau der Inhalt (dasselbe Objekt, Fingerabdruecke bleiben).
    /// FIAE, FIDP, FIDV (W1, bis eigene Aufgaben kommen): Auftraege, Vorlagen und Zwischenfaelle nur aus den gemeinsamen
    /// Wirtschafts-Aufgaben (cat „wirtschaft“), alles andere wie FISI.
    /// </summary>
    public static PyObjekt InhaltFuer(PyObjekt inhalt, string fachrichtung)
    {
        if (fachrichtung == Fisi)
        {
            return inhalt;
        }
        var neu = Py.Flach(inhalt);
        foreach (var liste in new[] { "aufgaben", "zwischenfaelle" })
        {
            if (Py.Hat(inhalt, liste))
            {
                Py.Setzen(neu, liste, Liste(inhalt[liste]).Where(a => Py.Gleich(Get(Objekt(a), "cat"), Gemeinsam)).ToList());
            }
        }
        return neu;
    }

    /// <summary>Die Kategorie der gemeinsamen Aufgaben aller Fachrichtungen.</summary>
    public const string Gemeinsam = "wirtschaft";

    /// <summary>
    /// Die Zeilen einer Fachrichtung so, wie die Belegung sie rechnet: FISI unveraendert; sonst nur angelegt_fr/umbenannt_fr dieser
    /// Fachrichtung (als angelegt/umbenannt) und alle Zeilen geloescht.
    /// </summary>
    public static List<PlatzZeile> ZeilenFuer(IReadOnlyList<PlatzZeile> zeilen, string fachrichtung)
    {
        if (fachrichtung == Fisi)
        {
            return [.. zeilen];
        }
        var ergebnis = new List<PlatzZeile>();
        foreach (var z in zeilen)
        {
            if (z.Aktion == Geloescht)
            {
                ergebnis.Add(z);
            }
            else if ((z.Aktion == AngelegtFr || z.Aktion == UmbenanntFr) && FrVon(z.Daten) == fachrichtung)
            {
                ergebnis.Add(z with { Aktion = z.Aktion == AngelegtFr ? Angelegt : Umbenannt });
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// slot_layout je Fachrichtung: FISI wie <see cref="Belegung(IReadOnlyList{PlatzZeile}, bool)"/> (mit dem alten Durchgang),
    /// sonst dieselbe Regel nur ueber die Zeilen dieser Fachrichtung (ohne alten Durchgang).
    /// </summary>
    public static PlatzBelegung Belegung(IReadOnlyList<PlatzZeile> zeilen, bool alte, string fachrichtung) =>
        fachrichtung == Fisi ? Belegung(zeilen, alte) : Belegung(ZeilenFuer(zeilen, fachrichtung), false);

    /// <summary>Der zuletzt auf diesem Geraet gewaehlte Durchgang einer Fachrichtung ("" = keiner).</summary>
    public static string? GespeicherterLauf(SqliteConnection verbindung, string fachrichtung)
    {
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT value FROM sync_meta WHERE key = $k";
        befehl.Parameters.AddWithValue("$k", AktiverLaufSchluesselFuer(fachrichtung));
        return befehl.ExecuteScalar() as string;
    }

    /// <summary>Hilfe-Satz der Platzwahl (Entwurf 485 Bild 1 neu, Nico 2b).</summary>
    public const string HilfeJeFachrichtung = "Drei Plätze je Fachrichtung. Du spielst die Spielstände deiner gewählten Fachrichtung. "
        + "Die Spielstände der anderen Fachrichtungen bleiben gespeichert. Lernfortschritt gilt für alle gemeinsam, die Bestenliste "
        + "führt jede Fachrichtung für sich.";

    public const string AndereTitel = "Andere Fachrichtungen";

    public const string AndereHinweis = "Diese Spielstände bleiben erhalten. Du spielst sie, wenn du unter Optionen › Ausbildung "
        + "die Fachrichtung wechselst.";

    /// <summary>Eine Zeile der Karte „Andere Fachrichtungen“ (Entwurf Bild 1): Name · Anzahl (Tage).</summary>
    public static string AndereZeile(string name, IReadOnlyList<long> tage) => tage.Count switch
    {
        0 => name + " · noch kein Spielstand",
        1 => Prozent("%s · 1 Spielstand (Tag %d)", name, tage[0]),
        _ => Prozent("%s · %d Spielstände (%s)", name, (long)tage.Count, string.Join(", ", tage.Select(t => Prozent("Tag %d", t)))),
    };

    public const string ExtraHilfe = "Zusätzlicher Durchgang: PC und Handy haben gleichzeitig einen neuen "
        + "Durchgang angelegt. Er rückt auf den nächsten frei werdenden Platz.";

    /// <summary>slot_default_name</summary>
    public static string Standardname(long platz) => Prozent("Platz %d", platz);

    // -- Lesen aus der Datenbank -------------------------------------------

    private static (string Wo, string? Lauf) Bedingung(string? lauf) =>
        string.IsNullOrEmpty(lauf) || lauf == AlterLauf ? ("lauf IS NULL OR lauf = ''", null) : ("lauf = $lauf", lauf);

    private static PyObjekt? AlsDict(string? daten)
    {
        if (string.IsNullOrEmpty(daten))
        {
            return [];
        }
        try
        {
            return Py.Lesen(daten) as PyObjekt;
        }
        catch (Exception fehler) when (fehler is FormatException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>game_events(run): die Ereignisse eines Durchgangs chronologisch (alter Durchgang: lauf leer).</summary>
    public static List<SpielEreignis> LaufEreignisse(SqliteConnection verbindung, string? lauf)
    {
        var (wo, wert) = Bedingung(lauf);
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT timestamp, typ, daten FROM spiel_ereignisse WHERE " + wo + " ORDER BY timestamp, id";
        if (wert is not null)
        {
            befehl.Parameters.AddWithValue("$lauf", wert);
        }
        var ergebnis = new List<SpielEreignis>();
        using var leser = befehl.ExecuteReader();
        while (leser.Read())
        {
            if (AlsDict(leser.IsDBNull(2) ? null : leser.GetString(2)) is { } daten)
            {
                ergebnis.Add(new SpielEreignis(leser.GetString(0), leser.GetString(1), daten));
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// Weisung P8-5 (L3): Zeitstempel, Art, Daten und Geraet der Stadt-Zeilen eines Durchgangs (nur C#-Ereignisse,
    /// Python liest sie nicht), in derselben Reihenfolge und mit demselben Filter wie <see cref="LaufEreignisse"/>
    /// (FW8, Sammelliste 118). Siehe <see cref="SpielGeraete"/>.
    /// </summary>
    public static List<(string Zeit, string Art, PyObjekt Daten, string Geraet)> StadtGeraete(SqliteConnection verbindung, string? lauf)
    {
        var (wo, wert) = Bedingung(lauf);
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT timestamp, typ, daten, geraet FROM spiel_ereignisse WHERE (" + wo
            + ") AND typ IN ($a, $b, $c, $d) ORDER BY timestamp, id";
        if (wert is not null)
        {
            befehl.Parameters.AddWithValue("$lauf", wert);
        }
        befehl.Parameters.AddWithValue("$a", Stadt.Gegangen);
        befehl.Parameters.AddWithValue("$b", Stadt.Gewartet);
        befehl.Parameters.AddWithValue("$c", Stadt.Gelaufen);
        // Welle A 0.88.0: die Zugfahrt ist eine Stadt-Zeile (Ort und Uhr), FW8 ordnet sie wie die anderen einem Geraet zu
        befehl.Parameters.AddWithValue("$d", Ereignisse.ZugGefahren);
        var ergebnis = new List<(string, string, PyObjekt, string)>();
        using var leser = befehl.ExecuteReader();
        while (leser.Read())
        {
            // wie LaufEreignisse: kaputte Daten sind kein Ereignis
            if (AlsDict(leser.IsDBNull(2) ? null : leser.GetString(2)) is not { } daten)
            {
                continue;
            }
            ergebnis.Add((leser.GetString(0), leser.GetString(1), daten, leser.IsDBNull(3) ? "" : leser.GetValue(3).ToString() ?? ""));
        }
        return ergebnis;
    }

    /// <summary>slot_rows: alle Zeilen der Platz-Tabelle chronologisch (kaputte Daten = leeres dict).</summary>
    public static List<PlatzZeile> Zeilen(SqliteConnection verbindung)
    {
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT timestamp, uid, platz, lauf, aktion, daten FROM spiel_plaetze ORDER BY timestamp, uid";
        var ergebnis = new List<PlatzZeile>();
        using var leser = befehl.ExecuteReader();
        while (leser.Read())
        {
            ergebnis.Add(new PlatzZeile(leser.GetString(0), leser.IsDBNull(1) ? null : leser.GetString(1), leser.GetInt64(2),
                leser.GetString(3), leser.GetString(4), AlsDict(leser.IsDBNull(5) ? null : leser.GetString(5)) ?? []));
        }
        return ergebnis;
    }

    /// <summary>has_legacy_events: gibt es Spielereignisse von vor 0.48 (ohne Durchgang)?</summary>
    public static bool HatAlteEreignisse(SqliteConnection verbindung)
    {
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT 1 FROM spiel_ereignisse WHERE lauf IS NULL OR lauf = '' LIMIT 1";
        return befehl.ExecuteScalar() is not null;
    }

    /// <summary>event_counts: Anzahl Ereignisse je Durchgang (alter Durchgang = "alt").</summary>
    public static Dictionary<string, long> AnzahlJeLauf(SqliteConnection verbindung)
    {
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT COALESCE(NULLIF(lauf, ''), $alt), COUNT(*) FROM spiel_ereignisse GROUP BY 1";
        befehl.Parameters.AddWithValue("$alt", AlterLauf);
        var ergebnis = new Dictionary<string, long>();
        using var leser = befehl.ExecuteReader();
        while (leser.Read())
        {
            ergebnis[leser.GetString(0)] = leser.GetInt64(1);
        }
        return ergebnis;
    }

    /// <summary>get_meta(ACTIVE_RUN_KEY): der zuletzt auf diesem Geraet gewaehlte Durchgang ("" = keiner).</summary>
    public static string? GespeicherterLauf(SqliteConnection verbindung)
    {
        using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT value FROM sync_meta WHERE key = $k";
        befehl.Parameters.AddWithValue("$k", AktiverLaufSchluessel);
        return befehl.ExecuteScalar() as string;
    }

    // -- Belegung und Kurzinfo ---------------------------------------------

    /// <summary>
    /// slot_layout: Legen zwei Geraete offline denselben Platz an, bekommt ihn der zuerst angelegte
    /// Durchgang, der andere rueckt auf einen freien Platz (oder wartet als "extra").
    /// </summary>
    public static PlatzBelegung Belegung(IReadOnlyList<PlatzZeile> zeilen, bool alte)
    {
        var geloescht = zeilen.Where(z => z.Aktion == Geloescht).Select(z => z.Lauf).ToHashSet(StringComparer.Ordinal);
        var angelegt = new List<(string Zeit, string Uid, long Platz, string Lauf)>();
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        if (alte)
        {
            angelegt.Add(("", "", 1, AlterLauf));
            gesehen.Add(AlterLauf);
        }
        var namen = new List<(long Platz, string Name)>();
        foreach (var z in zeilen)
        {
            if (z.Aktion == Angelegt && z.Lauf.Length > 0 && gesehen.Add(z.Lauf))
            {
                angelegt.Add((z.Zeit, z.Uid ?? "", z.Platz, z.Lauf));
            }
            else if (z.Aktion == Umbenannt && 1 <= z.Platz && z.Platz <= Anzahl)
            {
                var roh = Get(z.Daten, "name");
                var name = Kurz(Rechner.PythonZeichen.Strip(Py.Wahr(roh) ? Py.Str(roh) : ""), NameMax);
                var stelle = namen.FindIndex(n => n.Platz == z.Platz);
                if (stelle >= 0)
                {
                    namen[stelle] = (z.Platz, name);
                }
                else
                {
                    namen.Add((z.Platz, name));
                }
            }
        }
        // sort ist stabil wie in Python
        angelegt = [.. angelegt.OrderBy(a => a.Zeit, StringComparer.Ordinal).ThenBy(a => a.Uid, StringComparer.Ordinal)];
        var plaetze = new List<(long, string)>();
        var extra = new List<string>();
        foreach (var (_, _, platz, lauf) in angelegt)
        {
            if (geloescht.Contains(lauf))
            {
                continue;
            }
            if (1 <= platz && platz <= Anzahl && plaetze.All(p => p.Item1 != platz))
            {
                plaetze.Add((platz, lauf));
                continue;
            }
            var frei = Enumerable.Range(1, Anzahl).Select(n => (long)n).Where(n => plaetze.All(p => p.Item1 != n)).ToList();
            if (frei.Count > 0)
            {
                plaetze.Add((frei[0], lauf));
            }
            else
            {
                extra.Add(lauf);
            }
        }
        return new PlatzBelegung(plaetze, [.. namen.Where(n => n.Name.Length > 0)], extra, geloescht);
    }

    private static string Kurz(string text, int max) => string.Concat(text.EnumerateRunes().Take(max).Select(r => r.ToString()));

    /// <summary>slot_name</summary>
    public static string PlatzName(long platz, PlatzBelegung belegung) =>
        belegung.Namen.Where(n => n.Platz == platz).Select(n => n.Name).FirstOrDefault() is { Length: > 0 } name ? name : Standardname(platz);

    /// <summary>difficulty_name</summary>
    public static string SchwierigkeitName(object? stufe, PyObjekt inhalt)
    {
        var regeln = Objekt(inhalt["balancing"])["schwierigkeit"] is PyObjekt r && Py.Wahr(r) ? r : [];
        var stufen = Py.Wahr(Get(regeln, "stufen")) ? Liste(regeln["stufen"]).Select(Objekt).ToList()
            : [new PyObjekt { { "id", Ereignisse.Einfach }, { "name", "Einfach" } }, new PyObjekt { { "id", Ereignisse.Normal }, { "name", "Normal" } }];
        var kennung = Py.Wahr(stufe) ? Py.Str(stufe) : Ereignisse.Normal;
        // dict: der letzte Eintrag mit derselben Kennung gilt
        var treffer = stufen.LastOrDefault(s => Py.Gleich(s["id"], kennung));
        if (treffer is not null)
        {
            return Py.Str(treffer["name"]);
        }
        // (level or DIFF_NORMAL).capitalize(): "ß" am Anfang wird "Ss" wie in Python (Sammelliste 80)
        return PyTitel.Capitalize(kennung);
    }

    private static PyObjekt SchwierigkeitRegeln(PyObjekt inhalt) =>
        Objekt(inhalt["balancing"])["schwierigkeit"] is PyObjekt r && Py.Wahr(r) ? r : [];

    /// <summary>difficulty_levels: [(id, Name, Erklaerung)] in der Reihenfolge der Auswahl.</summary>
    public static List<(object? Id, object? Name, object? Text)> SchwierigkeitStufen(PyObjekt inhalt)
    {
        var regeln = SchwierigkeitRegeln(inhalt);
        var stufen = Py.Wahr(Get(regeln, "stufen")) ? Liste(regeln["stufen"]).Select(Objekt).ToList()
            : [new PyObjekt { { "id", Ereignisse.Einfach }, { "name", "Einfach" }, { "text", "" } },
                new PyObjekt { { "id", Ereignisse.Normal }, { "name", "Normal" }, { "text", "" } }];
        return [.. stufen.Select(s => (s["id"], s["name"], Get(s, "text", "")))];
    }

    /// <summary>difficulty_default</summary>
    public static object? SchwierigkeitVoreinstellung(PyObjekt inhalt) => Get(SchwierigkeitRegeln(inhalt), "voreinstellung", Ereignisse.Normal);

    /// <summary>difficulty_badge_text: "Schwierigkeitsgrad: Einfach" (Anzeige im Spiel).</summary>
    public static string SchwierigkeitAnzeige(Spielstand stand) => "Schwierigkeitsgrad: " + SchwierigkeitName(stand.Stufe, stand.Inhalt);

    /// <summary>difficulty_options_text: Zeile in den Optionen (PC und Handy gleich).</summary>
    public static string SchwierigkeitOptionen(Spielstand stand) =>
        stand.Profil is null && stand.Schwierigkeitsgrad is null ? "Schwierigkeitsgrad: wird beim Spielstart gewählt"
            : SchwierigkeitAnzeige(stand) + " · ändern nur durch „Spielstand zurücksetzen“";

    /// <summary>slot_summary: Kurzinfo eines Durchgangs fuer den Auswahlbildschirm.</summary>
    public static PyObjekt Kurzinfo(Spielstand? stand)
    {
        if (stand?.Profil is null)
        {
            return new PyObjekt { { "leer", true } };
        }
        var aussehen = Get(stand.Profil, "aussehen");
        return new PyObjekt
        {
            { "leer", false }, { "spieler", Get(stand.Profil, "name", "") },
            { "aussehen", Py.Wahr(aussehen) ? aussehen : Aussehen.Voreinstellung() },
            { "schwierigkeit", SchwierigkeitName(stand.Stufe, stand.Inhalt) }, { "tag", stand.Tag },
            { "firma", stand.Firma is PyObjekt f && Py.Wahr(Get(f, "name")) ? f["name"] : "" },
        };
    }

    /// <summary>slot_line: eine Zeile Text zu einem Platz (z.B. fuer die Loeschabfrage).</summary>
    public static string Zeile(PyObjekt platz)
    {
        if (Py.Wahr(Get(platz, "leer", true)))
        {
            return Prozent("%s (%s)", platz["name"], Leer);
        }
        var teile = new List<string> { Py.Str(platz["spieler"]), Py.Str(platz["schwierigkeit"]), Prozent("Tag %d", platz["tag"]) };
        teile.Add(Py.Wahr(platz["firma"]) ? "Firma " + Py.Str(platz["firma"]) : "noch angestellt");
        return Prozent("%s (%s)", platz["name"], string.Join(", ", teile));
    }

    /// <summary>_resolve_run ohne Schreiben: der gespeicherte Durchgang, wenn es ihn noch gibt, sonst der auf dem kleinsten Platz.</summary>
    public static string? AktiverLauf(string? gespeichert, PlatzBelegung belegung)
    {
        if (!string.IsNullOrEmpty(gespeichert) && belegung.Bekannt.Contains(gespeichert))
        {
            return gespeichert;
        }
        return belegung.Plaetze.Count > 0 ? belegung.Plaetze.MinBy(p => p.Platz).Lauf : null;
    }

    /// <summary>Game.slots: die drei Plaetze fuer den Auswahlbildschirm, dazu seltene Extras.</summary>
    public static List<PyObjekt> Uebersicht(SqliteConnection verbindung, string? aktiv, PyObjekt inhalt, string fachrichtung = Fisi)
    {
        var belegung = Belegung(Zeilen(verbindung), fachrichtung == Fisi && HatAlteEreignisse(verbindung), fachrichtung);
        var anzahl = AnzahlJeLauf(verbindung);
        PyObjekt Info(string lauf) => anzahl.GetValueOrDefault(lauf) > 0
            ? Kurzinfo(new Spielstand(LaufEreignisse(verbindung, lauf), inhalt))
            : Kurzinfo(null);
        var ergebnis = new List<PyObjekt>();
        for (var platz = 1L; platz <= Anzahl; platz = checked(platz + 1))
        {
            var lauf = belegung.LaufAuf(platz);
            var eintrag = new PyObjekt
            {
                { "platz", platz }, { "name", PlatzName(platz, belegung) }, { "lauf", lauf },
                { "aktiv", lauf is not null && lauf == aktiv }, { "extra", false },
            };
            foreach (var (k, v) in lauf is not null ? Info(lauf) : new PyObjekt { { "leer", true } })
            {
                Py.Setzen(eintrag, k, v);
            }
            ergebnis.Add(eintrag);
        }
        foreach (var lauf in belegung.Extra)
        {
            var eintrag = new PyObjekt { { "platz", 0L }, { "name", ExtraName }, { "lauf", lauf }, { "aktiv", lauf == aktiv }, { "extra", true } };
            foreach (var (k, v) in Info(lauf))
            {
                Py.Setzen(eintrag, k, v);
            }
            ergebnis.Add(eintrag);
        }
        return ergebnis;
    }

    /// <summary>
    /// Welle A 1.31.0 (Entwurf 485 Bild 1): je andere Fachrichtung (Reihenfolge si, ae, dpa, dv ohne die gewaehlte) die Arbeitstage
    /// ihrer Spielstaende mit Spielfigur auf einem Platz (fuer die Karte „Andere Fachrichtungen“).
    /// </summary>
    public static List<(string Fachrichtung, List<long> Tage)> Andere(SqliteConnection verbindung, PyObjekt inhalt, string fachrichtung)
    {
        var ergebnis = new List<(string, List<long>)>();
        foreach (var fr in new[] { "si", "ae", "dpa", "dv" }.Where(f => f != fachrichtung))
        {
            var tage = Uebersicht(verbindung, null, InhaltFuer(inhalt, fr), fr)
                .Where(p => !Py.Wahr(Get(p, "leer", true)) && !Py.Wahr(p["extra"]))
                .Select(p => Py.Int(p["tag"])).ToList();
            ergebnis.Add((fr, tage));
        }
        return ergebnis;
    }

    // -- Texte der Ansichten (Entwurf 485, Bild-OK Nico P12-495) --------------------------------------------------------

    /// <summary>Name mit Kuerzel, z. B. „Anwendungsentwicklung (FIAE)“.</summary>
    public static string NameMitKuerzel(string fachrichtung) =>
        Pruefung.Fachrichtung.Nach(fachrichtung).Name + " (" + Texte.FachrichtungTexte.KuerzelFuer(fachrichtung) + ")";

    /// <summary>Zeile ueber den Plaetzen (Bild 1).</summary>
    public static string FachrichtungZeile(string fachrichtung) => "Fachrichtung: " + Pruefung.Fachrichtung.Nach(fachrichtung).Name;

    public const string WechselTitel = "Dein Spiel nach dem Wechsel";

    /// <summary>Fenster nach dem Wechsel der Fachrichtung in den Optionen (Bild 5).</summary>
    public static string WechselText(string neu, string alt)
    {
        var kurz = Texte.FachrichtungTexte.KuerzelFuer(neu);
        return Prozent("Du hast zu %s gewechselt. Im Spiel spielst du ab jetzt deine %s-Spielstände mit %s-Aufgaben. "
            + "Dein Spielstand für %s bleibt vollständig gespeichert: Wechselst du zurück, spielst du dort weiter.",
            NameMitKuerzel(neu), kurz, kurz, NameMitKuerzel(alt));
    }

    public const string PaketFehltTitel = "Lade das Paket für deine Aufgaben";

    /// <summary>Hinweis ueber der Uebersicht, wenn das Paket der Fachrichtung fehlt (Bild 4).</summary>
    public static string PaketFehltText(string fachrichtung) => Prozent("Für %s fehlt das Fachrichtungs-Paket. Bis dahin bekommst du "
        + "nur die gemeinsamen Wirtschafts-Aufgaben. Dein Spielstand bleibt, wie er ist.", NameMitKuerzel(fachrichtung));

    public const string PaketFehltKnopf = "Paket laden";

    public const string PaketFehltTickets = "Bis das Paket da ist: nur gemeinsame Wirtschafts-Aufgaben.";

    /// <summary>
    /// Hat diese Fachrichtung einen Spielstand mit Spielschritten auf einem ihrer Plaetze (fuer das Fenster nach dem Wechsel)?
    /// </summary>
    public static bool HatSpielstand(SqliteConnection verbindung, string fachrichtung)
    {
        var belegung = Belegung(Zeilen(verbindung), fachrichtung == Fisi && HatAlteEreignisse(verbindung), fachrichtung);
        var anzahl = AnzahlJeLauf(verbindung);
        return belegung.Plaetze.Any(p => anzahl.GetValueOrDefault(p.Lauf) > 0);
    }

    // -- Fenster beim ersten Oeffnen (Antwort 1a, Entwurf 485 Bild 7a, Bild-OK Nico P12-496) ----------------------------

    /// <summary>Merker in einstellungen.json (nur ueber Einstellungen.Aendern): true = Fenster „Neu: Spielstand je Fachrichtung“ gezeigt.</summary>
    public const string FrHinweisMerker = "spiel_fr_hinweis";

    public const string FrHinweisTitel = "Neu: Spielstand je Fachrichtung";

    public const string FrHinweisKnopf = "Verstanden";

    /// <summary>Text des Fensters fuer die gewaehlte Fachrichtung (FIAE, FIDP oder FIDV), wortgleich zu Bild 7a.</summary>
    public static string FrHinweisText(string fachrichtung)
    {
        var kurz = Texte.FachrichtungTexte.KuerzelFuer(fachrichtung);
        return Prozent("Jede Fachrichtung hat jetzt ihre eigenen Spielstände. Dein bisheriger Spielstand liegt jetzt unter FISI und bleibt "
            + "vollständig erhalten. Für %s startest du einen neuen Spielstand mit %s-Aufgaben. Zu deinem FISI-Spielstand kommst du, "
            + "wenn du unter Optionen › Ausbildung zu FISI wechselst.", NameMitKuerzel(fachrichtung), kurz);
    }

    /// <summary>Wurde das Fenster schon gezeigt (oder ist es nach einem Wechsel in den Optionen nicht mehr noetig)?</summary>
    public static bool FrHinweisGezeigt(System.Text.Json.Nodes.JsonObject werte) =>
        werte[FrHinweisMerker] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<bool>(out var b) && b;

    public static void FrHinweisMerken(System.Text.Json.Nodes.JsonObject werte) => werte[FrHinweisMerker] = true;

    /// <summary>
    /// Braucht es das Fenster? Nur bei gewaehlter Fachrichtung FIAE, FIDP oder FIDV, noch nicht gezeigt und mit einem
    /// FISI-Spielstand mit Spielfigur auf einem Platz (wer erst jetzt anfaengt, braucht es nicht).
    /// </summary>
    public static bool FrHinweisNoetig(System.Text.Json.Nodes.JsonObject werte, string fachrichtung, SqliteConnection verbindung, PyObjekt inhalt) =>
        IstFachrichtung(fachrichtung) && fachrichtung != Fisi && !FrHinweisGezeigt(werte)
        && Uebersicht(verbindung, null, InhaltFuer(inhalt, Fisi), Fisi).Any(p => !Py.Wahr(Get(p, "leer", true)) && !Py.Wahr(p["extra"]));

    // -- Bestenliste je Fachrichtung (Antwort 2b/2a, Entwurf 485 Bilder 6 und 8, Bild-OK Nico P12-496) -------------------

    /// <summary>Zeile ueber den Bestwerten (Bild 6).</summary>
    public static string BestenZeile(string fachrichtung) =>
        "Bestenliste für " + Pruefung.Fachrichtung.Nach(fachrichtung).Name + ". Jede Fachrichtung führt ihre eigene.";

    /// <summary>
    /// Untertitel der Bestwerte (Bild 6, Satz nach Weisung P12-496): wie <see cref="Betrieb.BestenUntertitel"/> (Python, bleibt
    /// Sollwert), nur „über alle Spielstände dieser Fachrichtung“.
    /// </summary>
    public static string BestenUntertitel(PyObjekt tafel) =>
        Betrieb.BestenUntertitel(tafel).Replace("über alle Spielstände", "über alle Spielstände dieser Fachrichtung");

    /// <summary>Rueckfrage „Bestenliste löschen“ (Antwort 2a: loescht alle Fachrichtungen, Bild 8).</summary>
    public const string BestenFrageAlle = "Wirklich die Bestenliste löschen? Bestwerte und Abzeichen früherer Spielstände sind danach in "
        + "allen Fachrichtungen weg. Die laufenden Spielstände tragen sich gleich wieder ein.";
}
