using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>Eine Spalte einer Datenbank-Anlage (Format 7): Name, Typ (INTEGER, TEXT, REAL, DATE), Primaerschluessel, Fremdschluessel "Tabelle.Spalte".</summary>
public sealed record EchtDbSpalte(string Name, string Typ, bool Pk, string Fk)
{
    /// <summary>
    /// U525 (Weisung P12-783 Frage 1 = a): Geldspalte, Merkmal "geld": true in der Anlage (nur INTEGER oder REAL). Ihre Werte
    /// zeigt <see cref="EchtSql.Anzeige"/> immer mit zwei Nachkommastellen ("3,80"); ohne Merkmal bleibt "0.##".
    /// </summary>
    public bool Geld { get; init; }
}

/// <summary>Eine Tabelle einer Datenbank-Anlage; Werte je Zeile: long, double, string oder null.</summary>
public sealed record EchtDbTabelle(string Name, IReadOnlyList<EchtDbSpalte> Spalten, IReadOnlyList<IReadOnlyList<object?>> Zeilen);

/// <summary>
/// Datenbank einer Anlage (Art "datenbank", Format 7, Format-Blatt L-A-01 Abschnitt 6.5): Tabellenmodell mit Daten, fester Tag
/// fuer CURRENT_DATE und was gezeigt wird ("modell" oder "modell_und_daten").
/// </summary>
public sealed record EchtDatenbank(string Heute, string Zeigen, IReadOnlyList<EchtDbTabelle> Tabellen);

/// <summary>SQL-Teilaufgabe: Datenbank-Anlage, Musterloesung, Reihenfolge zaehlt, zu vergleichende Tabellen (DML), Punkte, Gegenproben.</summary>
public sealed record EchtSqlAufgabe(string Datenbank, string Muster, bool Reihenfolge, IReadOnlyList<string> Pruefe, int PunkteErgebnis,
    IReadOnlyList<string> Gegenproben);

/// <summary>
/// Ergebnis einer Ausfuehrung: Spalten und Zeilen (bei SELECT), geaenderte Zeilen, Inhalt der Tabellen danach (Name -&gt; Zeilen),
/// Fehlertext (null = gelungen).
/// </summary>
public sealed record EchtSqlErgebnis(IReadOnlyList<string> Spalten, IReadOnlyList<IReadOnlyList<object?>> Zeilen, int Geaendert,
    IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<object?>>> Tabellen, string? Fehler)
{
    public bool Gelungen => Fehler is null;
}

/// <summary>
/// Format 7 (Pruefung 2026, Weisung L-09 Antwort 3a): SQL schreiben und ausfuehren. Jede Ausfuehrung baut eine neue Datenbank im
/// Speicher aus der Anlage (nie der Lernstand, keine Datei), laesst genau eine Anweisung zu (kein ATTACH, DETACH, PRAGMA, VACUUM),
/// bricht nach <see cref="Zeitgrenze"/> ab und liefert hoechstens <see cref="ZeilenMax"/> Zeilen. Dialekt: SQLite plus YEAR(),
/// MONTH(), DAY(); CURRENT_DATE ist der feste Tag der Anlage.
/// </summary>
public static class EchtSql
{
    public const string Art = "datenbank";
    public static readonly IReadOnlyList<string> Typen = ["INTEGER", "TEXT", "REAL", "DATE"];

    /// <summary>
    /// Wert einer Datenbank-Tabelle wie in der Pruefung (einzige Stelle fuer die Anzeige): NULL, ganze Zahl, Kommazahl
    /// "0.##" mit Komma; in einer Geldspalte (<see cref="EchtDbSpalte.Geld"/>, U525 P12-783 Frage 1 = a) jede Zahl mit
    /// genau zwei Nachkommastellen und ab 1.000 mit Tausenderpunkt ("3,80", "12,00", "1.250,50", "-1.050,00"; Nico 10.12.2026
    /// 16:37 MEZ, Weisung UP-17). Mehr als zwei Nachkommastellen in einer Geldspalte sind ein Ladefehler (UP-13 Auflage 2),
    /// darum rundet diese Anzeige nie still.
    /// </summary>
    public static string Anzeige(object? wert, bool geld = false) => wert switch
    {
        null => "NULL",
        double d => d.ToString(geld ? GeldFormat : "0.##", CultureInfo.GetCultureInfo("de-DE")),
        long l when geld => ((double)l).ToString(GeldFormat, CultureInfo.GetCultureInfo("de-DE")),
        long l => l.ToString(CultureInfo.InvariantCulture),
        _ => Convert.ToString(wert, CultureInfo.InvariantCulture) ?? "",
    };
    private const string GeldFormat = "#,##0.00";
    public static readonly IReadOnlyList<string> Zeigen = ["modell", "modell_und_daten"];
    public const int TabellenMax = 8;
    public const int SpaltenMax = 12;
    public const int DatenZeilenMax = 40;
    public const int ZeilenMax = 1000;
    public static readonly TimeSpan Zeitgrenze = TimeSpan.FromSeconds(2);

    private static readonly Regex NameMuster = new("^[A-Za-zÄÖÜäöüß_][A-Za-z0-9ÄÖÜäöüß_]{0,29}$", RegexOptions.CultureInvariant);
    private static readonly Regex DatumMuster = new("^[0-9]{4}-[0-9]{2}-[0-9]{2}$", RegexOptions.CultureInvariant);
    private static readonly string[] Verboten = ["ATTACH", "DETACH", "PRAGMA", "VACUUM"];

    /// <summary>Datenbank-Anlage lesen und pruefen (Typen, Primaerschluessel eindeutig, jeder Fremdschluesselwert vorhanden, Grenzen).</summary>
    public static EchtDatenbank Datenbank(JsonObject a, string wo)
    {
        var heute = Text(a["heute"]) ?? throw new EchtLadefehler(wo + ": \"heute\" fehlt (fester Tag für CURRENT_DATE)");
        if (!Datum(heute))
        {
            throw new EchtLadefehler(wo + ": \"heute\" muss ein Datum JJJJ-MM-TT sein");
        }
        var zeigen = Text(a["zeigen"]) ?? "modell";
        if (!Zeigen.Contains(zeigen))
        {
            throw new EchtLadefehler(wo + ": \"zeigen\" ist \"modell\" oder \"modell_und_daten\"");
        }
        if (a["tabellen"] is not JsonArray liste || liste.Count == 0 || liste.Count > TabellenMax || liste.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: \"tabellen\" braucht 1 bis {TabellenMax} Tabellen"));
        }
        var tabellen = new List<EchtDbTabelle>();
        foreach (var t in liste.Cast<JsonObject>())
        {
            var name = Name(t["name"], wo + " Tabelle");
            var tw = wo + " Tabelle " + name;
            if (t["spalten"] is not JsonArray sl || sl.Count == 0 || sl.Count > SpaltenMax || sl.Any(x => x is not JsonObject))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{tw}: 1 bis {SpaltenMax} Spalten"));
            }
            var spalten = sl.Cast<JsonObject>().Select(s =>
            {
                var sn = Name(s["name"], tw + " Spalte");
                var typ = Text(s["typ"]) ?? "";
                if (!Typen.Contains(typ))
                {
                    throw new EchtLadefehler(tw + ": Spalte " + sn + ": Typ muss INTEGER, TEXT, REAL oder DATE sein");
                }
                var geld = s["geld"] switch
                {
                    null => false,
                    JsonValue g when g.TryGetValue<bool>(out var ja) => ja,
                    _ => throw new EchtLadefehler(tw + ": Spalte " + sn + ": \"geld\" muss true oder false sein"),
                };
                if (geld && typ is not ("INTEGER" or "REAL"))
                {
                    throw new EchtLadefehler(tw + ": Spalte " + sn + ": \"geld\" nur bei INTEGER oder REAL");
                }
                return new EchtDbSpalte(sn, typ, s["pk"] is JsonValue p && p.TryGetValue<bool>(out var pk) && pk, Text(s["fk"]) ?? "") { Geld = geld };
            }).ToList();
            Eindeutig(spalten.Select(s => s.Name), tw, "Spalte");
            if (!spalten.Any(s => s.Pk))
            {
                throw new EchtLadefehler(tw + ": kein Primärschlüssel");
            }
            if (t["zeilen"] is not JsonArray zl || zl.Count > DatenZeilenMax)
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{tw}: \"zeilen\" fehlt oder hat mehr als {DatenZeilenMax} Zeilen"));
            }
            var zeilen = new List<IReadOnlyList<object?>>();
            foreach (var z in zl)
            {
                if (z is not JsonArray werte || werte.Count != spalten.Count)
                {
                    throw new EchtLadefehler(tw + ": jede Zeile braucht so viele Werte wie Spalten");
                }
                var zeile = werte.Select((w, i) => Wert(w, spalten[i], tw)).ToList();
                for (var i = 0; i < spalten.Count; i++)
                {
                    // UP-13 Auflage 2: Geld nie still runden; mehr als zwei Nachkommastellen = Ladefehler
                    if (spalten[i].Geld && zeile[i] is double betrag && (decimal)betrag != Math.Round((decimal)betrag, 2))
                    {
                        throw new EchtLadefehler(tw + ": Spalte " + spalten[i].Name + ": Geldbetrag "
                            + betrag.ToString("R", CultureInfo.InvariantCulture) + " hat mehr als zwei Nachkommastellen");
                    }
                }
                zeilen.Add(zeile);
            }
            var schluessel = new HashSet<string>(StringComparer.Ordinal);
            var pks = spalten.Select((s, i) => (s, i)).Where(x => x.s.Pk).Select(x => x.i).ToList();
            foreach (var z in zeilen)
            {
                if (pks.Any(i => z[i] is null))
                {
                    throw new EchtLadefehler(tw + ": Primärschlüssel ohne Wert");
                }
                if (!schluessel.Add(string.Join("\u001f", pks.Select(i => Kanon(z[i])))))
                {
                    throw new EchtLadefehler(tw + ": Primärschlüssel doppelt (" + string.Join(", ", pks.Select(i => Kanon(z[i]))) + ")");
                }
            }
            tabellen.Add(new EchtDbTabelle(name, spalten, zeilen));
        }
        Eindeutig(tabellen.Select(t => t.Name), wo, "Tabelle");
        foreach (var t in tabellen)
        {
            for (var i = 0; i < t.Spalten.Count; i++)
            {
                var s = t.Spalten[i];
                if (s.Fk.Length == 0)
                {
                    continue;
                }
                var teile = s.Fk.Split('.');
                var ziel = teile.Length == 2 ? tabellen.FirstOrDefault(x => x.Name == teile[0]) : null;
                var zi = ziel?.Spalten.Select((x, n) => (x, n)).FirstOrDefault(x => x.x.Name == teile[1]) is { x: not null } treffer ? treffer.n : -1;
                if (ziel is null || zi < 0 || !ziel.Spalten[zi].Pk)
                {
                    throw new EchtLadefehler(wo + " Tabelle " + t.Name + ": Fremdschlüssel " + s.Name + " zeigt nicht auf einen Primärschlüssel (\"" + s.Fk + "\")");
                }
                var vorhanden = ziel.Zeilen.Select(z => Kanon(z[zi])).ToHashSet(StringComparer.Ordinal);
                if (t.Zeilen.FirstOrDefault(z => z[i] is not null && !vorhanden.Contains(Kanon(z[i]))) is { } ohne)
                {
                    throw new EchtLadefehler(wo + " Tabelle " + t.Name + ": Wert " + Kanon(ohne[i]) + " in " + s.Name + " fehlt in " + s.Fk);
                }
            }
        }
        return new EchtDatenbank(heute, zeigen, tabellen);
    }

    /// <summary>Antwortform "sql" lesen (ohne Pruefung gegen die Datenbank, die macht <see cref="Pruefen"/>).</summary>
    public static EchtSqlAufgabe Aufgabe(JsonObject a, string wo)
    {
        var db = Text(a["datenbank"]) ?? throw new EchtLadefehler(wo + ": \"datenbank\" fehlt (Nummer der Datenbank-Anlage)");
        var muster = Text(a["muster"]) is { Length: > 0 } m ? m : throw new EchtLadefehler(wo + ": \"muster\" fehlt");
        var pruefe = a["pruefe"] is null ? [] : Texte(a["pruefe"], wo + " pruefe");
        var gegen = a["gegenproben"] is null ? [] : Texte(a["gegenproben"], wo + " gegenproben");
        if (gegen.Count == 0)
        {
            throw new EchtLadefehler(wo + ": mindestens eine Gegenprobe (typischer Fehler) ist Pflicht");
        }
        var punkte = a["punkte_ergebnis"] is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<int>(out var p) ? p
            : throw new EchtLadefehler(wo + ": \"punkte_ergebnis\" fehlt");
        return new EchtSqlAufgabe(db, muster, a["reihenfolge"] is JsonValue r && r.TryGetValue<bool>(out var ja) && ja, pruefe, punkte, gegen);
    }

    /// <summary>
    /// Ladepruefung einer SQL-Teilaufgabe gegen ihre Datenbank: Muster laeuft fehlerfrei und liefert mindestens eine Zeile (SELECT)
    /// bzw. aendert mindestens eine (sonst) mit den Tabellen in "pruefe"; jede Gegenprobe laeuft und liefert ein anderes Ergebnis.
    /// </summary>
    public static void Pruefen(string wo, EchtSqlAufgabe a, EchtDatenbank db)
    {
        var abfrage = IstAbfrage(a.Muster);
        if (abfrage && a.Pruefe.Count > 0)
        {
            throw new EchtLadefehler(wo + ": \"pruefe\" gibt es nur bei UPDATE, DELETE oder INSERT");
        }
        if (!abfrage && (a.Pruefe.Count == 0 || a.Pruefe.Any(n => db.Tabellen.All(t => t.Name != n))))
        {
            throw new EchtLadefehler(wo + ": \"pruefe\" muss die geänderten Tabellen der Datenbank nennen");
        }
        if (a.Reihenfolge && !abfrage)
        {
            throw new EchtLadefehler(wo + ": \"reihenfolge\" gibt es nur bei Abfragen");
        }
        var muster = Ausfuehren(db, a.Muster);
        if (muster.Fehler is { } f)
        {
            throw new EchtLadefehler(wo + ": das Muster läuft nicht: " + f);
        }
        if (abfrage ? muster.Zeilen.Count == 0 : muster.Geaendert == 0)
        {
            throw new EchtLadefehler(wo + (abfrage ? ": das Muster liefert keine Zeile" : ": das Muster ändert keine Zeile"));
        }
        foreach (var g in a.Gegenproben)
        {
            var e = Ausfuehren(db, g);
            if (e.Fehler is { } gf)
            {
                throw new EchtLadefehler(wo + ": die Gegenprobe „" + g + "“ läuft nicht: " + gf);
            }
            if (Gleich(a, muster, e))
            {
                throw new EchtLadefehler(wo + ": die Gegenprobe „" + g + "“ liefert dasselbe wie das Muster; die Testdaten unterscheiden sie nicht");
            }
        }
    }

    /// <summary>Bewertung: die Eingabe bekommt die Ergebnispunkte, wenn ihr Ergebnis gleich dem des Musters ist.</summary>
    public static bool Richtig(EchtSqlAufgabe a, EchtDatenbank db, string eingabe)
    {
        var e = Ausfuehren(db, eingabe);
        return e.Gelungen && Gleich(a, Ausfuehren(db, a.Muster), e);
    }

    /// <summary>
    /// Zwei Ergebnisse gleich? Abfrage: gleiche Spaltenzahl und gleiche Zeilen (als Menge mit Vielfachheit, mit "reihenfolge" in
    /// Reihenfolge), Spaltennamen egal, 1 = 1.0. Aenderung: Inhalt der Tabellen in "pruefe" gleich (als Menge).
    /// </summary>
    public static bool Gleich(EchtSqlAufgabe a, EchtSqlErgebnis muster, EchtSqlErgebnis ist)
    {
        if (!ist.Gelungen || !muster.Gelungen)
        {
            return false;
        }
        if (a.Pruefe.Count > 0)
        {
            return a.Pruefe.All(n => muster.Tabellen.TryGetValue(n, out var m) && ist.Tabellen.TryGetValue(n, out var i)
                && Zeilen(m, false).SequenceEqual(Zeilen(i, false), StringComparer.Ordinal));
        }
        return muster.Spalten.Count == ist.Spalten.Count
            && Zeilen(muster.Zeilen, a.Reihenfolge).SequenceEqual(Zeilen(ist.Zeilen, a.Reihenfolge), StringComparer.Ordinal);
    }

    /// <summary>Ist die Anweisung eine Abfrage (SELECT oder WITH)?</summary>
    public static bool IstAbfrage(string sql)
    {
        var t = OhneKommentare(sql).TrimStart();
        return t.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) || t.StartsWith("WITH", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Eine Anweisung in einer neuen Datenbank im Speicher ausfuehren (nie ein Absturz: jeder Fehler steht in <see cref="EchtSqlErgebnis.Fehler"/>).</summary>
    public static EchtSqlErgebnis Ausfuehren(EchtDatenbank db, string sql)
    {
        var leer = new Dictionary<string, IReadOnlyList<IReadOnlyList<object?>>>(StringComparer.Ordinal);
        if (Vorbereiten(sql, db.Heute) is not { } anweisung)
        {
            return new([], [], 0, leer, "genau eine SQL-Anweisung eingeben (ohne ATTACH, DETACH, PRAGMA, VACUUM)");
        }
        try
        {
            using var verbindung = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = ":memory:",
                Mode = SqliteOpenMode.Memory,
                Pooling = false,
            }.ToString());
            verbindung.Open();
            Funktionen(verbindung);
            Anlegen(verbindung, db);
            using var befehl = verbindung.CreateCommand();
            befehl.CommandText = anweisung;
            var spalten = new List<string>();
            var zeilen = new List<IReadOnlyList<object?>>();
            var geaendert = 0;
            using (var uhr = new Timer(_ => SQLitePCL.raw.sqlite3_interrupt(verbindung.Handle), null, Zeitgrenze, Timeout.InfiniteTimeSpan))
            {
                using var leser = befehl.ExecuteReader();
                for (var i = 0; i < leser.FieldCount; i++)
                {
                    spalten.Add(leser.GetName(i));
                }
                while (leser.Read())
                {
                    if (zeilen.Count >= ZeilenMax)
                    {
                        return new([], [], 0, leer, string.Create(CultureInfo.InvariantCulture, $"mehr als {ZeilenMax} Zeilen"));
                    }
                    var z = new object?[leser.FieldCount];
                    for (var i = 0; i < z.Length; i++)
                    {
                        z[i] = leser.IsDBNull(i) ? null : leser.GetValue(i);
                    }
                    zeilen.Add(z);
                }
                geaendert = leser.RecordsAffected < 0 ? 0 : leser.RecordsAffected;
            }
            var tabellen = new Dictionary<string, IReadOnlyList<IReadOnlyList<object?>>>(StringComparer.Ordinal);
            foreach (var t in db.Tabellen)
            {
                using var lesen = verbindung.CreateCommand();
                lesen.CommandText = "SELECT * FROM \"" + t.Name + "\"";
                using var l = lesen.ExecuteReader();
                var inhalt = new List<IReadOnlyList<object?>>();
                while (l.Read())
                {
                    var z = new object?[l.FieldCount];
                    for (var i = 0; i < z.Length; i++)
                    {
                        z[i] = l.IsDBNull(i) ? null : l.GetValue(i);
                    }
                    inhalt.Add(z);
                }
                tabellen[t.Name] = inhalt;
            }
            return new(spalten, zeilen, geaendert, tabellen, null);
        }
        catch (SqliteException f)
        {
            return new([], [], 0, leer, f.SqliteErrorCode == 9 ? "abgebrochen: länger als 2 Sekunden" : f.Message);
        }
        catch (Exception f) when (f is InvalidOperationException or FormatException or OverflowException or ArgumentException)
        {
            return new([], [], 0, leer, f.Message);
        }
    }

    /// <summary>
    /// Anweisung vorbereiten: Kommentare weg, ein Strichpunkt am Ende erlaubt, sonst keiner ausserhalb von Texten; kein
    /// verbotenes Schluesselwort; CURRENT_DATE wird zum festen Tag. null = nicht erlaubt.
    /// </summary>
    internal static string? Vorbereiten(string sql, string heute)
    {
        var t = OhneKommentare(sql).Trim();
        if (t.EndsWith(';'))
        {
            t = t[..^1].TrimEnd();
        }
        if (t.Length == 0)
        {
            return null;
        }
        var aussen = new StringBuilder();
        var ergebnis = new StringBuilder();
        char? in_ = null;
        foreach (var c in t)
        {
            if (in_ is { } q)
            {
                if (c == q)
                {
                    in_ = null;
                }
                aussen.Append(' ');
            }
            else if (c is '\'' or '"' or '`' or '[')
            {
                in_ = c == '[' ? ']' : c;
                aussen.Append(' ');
            }
            else if (c == ';')
            {
                return null;
            }
            else
            {
                aussen.Append(c);
            }
        }
        if (in_ is not null)
        {
            return null;
        }
        var woerter = Regex.Split(aussen.ToString().ToUpperInvariant(), "[^A-Z_]+");
        if (woerter.Any(w => Verboten.Contains(w)))
        {
            return null;
        }
        // CURRENT_DATE (nur ausserhalb von Texten) wird zum festen Tag
        var a = aussen.ToString();
        var stelle = 0;
        foreach (Match m in Regex.Matches(a, @"\bCURRENT_DATE\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            ergebnis.Append(t, stelle, m.Index - stelle).Append('\'').Append(heute).Append('\'');
            stelle = m.Index + m.Length;
        }
        ergebnis.Append(t, stelle, t.Length - stelle);
        return ergebnis.ToString();
    }

    private static string OhneKommentare(string sql) =>
        Regex.Replace(Regex.Replace(sql, @"/\*.*?\*/", " ", RegexOptions.Singleline), "--[^\n]*", " ");

    private static void Funktionen(SqliteConnection v)
    {
        static long? Teil(string? d, int von, int laenge) => d is { Length: >= 10 } && Datum(d[..10])
            ? long.Parse(d.AsSpan(von, laenge), CultureInfo.InvariantCulture) : null;
        v.CreateFunction("YEAR", (string? d) => Teil(d, 0, 4), isDeterministic: true);
        v.CreateFunction("MONTH", (string? d) => Teil(d, 5, 2), isDeterministic: true);
        v.CreateFunction("DAY", (string? d) => Teil(d, 8, 2), isDeterministic: true);
    }

    private static void Anlegen(SqliteConnection v, EchtDatenbank db)
    {
        using var tx = v.BeginTransaction();
        foreach (var t in db.Tabellen)
        {
            using var c = v.CreateCommand();
            var pk = t.Spalten.Where(s => s.Pk).Select(s => "\"" + s.Name + "\"");
            c.CommandText = "CREATE TABLE \"" + t.Name + "\" (" + string.Join(", ", t.Spalten.Select(s => "\"" + s.Name + "\" "
                + (s.Typ == "DATE" ? "TEXT" : s.Typ))) + ", PRIMARY KEY (" + string.Join(", ", pk) + "))";
            c.ExecuteNonQuery();
            foreach (var z in t.Zeilen)
            {
                using var e = v.CreateCommand();
                e.CommandText = "INSERT INTO \"" + t.Name + "\" VALUES (" + string.Join(", ", z.Select((_, i) => "$p" + i.ToString(CultureInfo.InvariantCulture))) + ")";
                for (var i = 0; i < z.Count; i++)
                {
                    e.Parameters.AddWithValue("$p" + i.ToString(CultureInfo.InvariantCulture), z[i] ?? DBNull.Value);
                }
                e.ExecuteNonQuery();
            }
        }
        tx.Commit();
    }

    /// <summary>Zeilen als vergleichbare Texte (ohne Reihenfolge sortiert).</summary>
    private static List<string> Zeilen(IReadOnlyList<IReadOnlyList<object?>> zeilen, bool reihenfolge)
    {
        var liste = zeilen.Select(z => string.Join("\u001f", z.Select(Kanon))).ToList();
        if (!reihenfolge)
        {
            liste.Sort(StringComparer.Ordinal);
        }
        return liste;
    }

    /// <summary>Wert als Text zum Vergleichen: Zahlen gleich ob ganz oder mit Komma (1 = 1.0), Text mit Kennzeichen, null = NULL.</summary>
    public static string Kanon(object? w) => w switch
    {
        null => "NULL",
        long l => "#" + l.ToString(CultureInfo.InvariantCulture),
        int i => "#" + i.ToString(CultureInfo.InvariantCulture),
        double d when Math.Abs(d - Math.Round(d)) < 1e-9 && Math.Abs(d) < 1e15 => "#" + ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture),
        double d => "#" + Math.Round(d, 6).ToString("R", CultureInfo.InvariantCulture),
        string s => "'" + s,
        byte[] b => "x" + Convert.ToHexString(b),
        _ => "?" + Convert.ToString(w, CultureInfo.InvariantCulture),
    };

    private static object? Wert(JsonNode? w, EchtDbSpalte s, string wo)
    {
        if (w is null)
        {
            return null;
        }
        if (w is JsonValue v)
        {
            switch (s.Typ)
            {
                // Zahl ueber ihren JSON-Text lesen: gleich, ob der Knoten gelesen oder im Programm gebaut wurde
                case "INTEGER" when v.GetValueKind() == JsonValueKind.Number
                    && long.TryParse(v.ToJsonString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var l):
                    return l;
                case "REAL" when v.GetValueKind() == JsonValueKind.Number
                    && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d):
                    return d;
                case "TEXT" when v.TryGetValue<string>(out var t):
                    return t;
                case "DATE" when v.TryGetValue<string>(out var t) && Datum(t):
                    return t;
            }
        }
        throw new EchtLadefehler(wo + ": Wert " + w.ToJsonString() + " passt nicht zu Spalte " + s.Name + " (" + s.Typ + ")");
    }

    private static bool Datum(string t) => DatumMuster.IsMatch(t)
        && DateOnly.TryParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static string Name(JsonNode? n, string wo) => Text(n) is { } s && NameMuster.IsMatch(s) ? s
        : throw new EchtLadefehler(wo + ": Name fehlt oder ist kein gültiger Bezeichner (Buchstaben, Ziffern, _; bis 30 Zeichen)");

    private static void Eindeutig(IEnumerable<string> namen, string wo, string was)
    {
        var gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (namen.FirstOrDefault(n => !gesehen.Add(n)) is { } doppelt)
        {
            throw new EchtLadefehler(wo + ": " + was + " " + doppelt + " doppelt");
        }
    }

    private static string? Text(JsonNode? k) => k is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static List<string> Texte(JsonNode? k, string wo) => k is JsonArray l
        ? l.Select(x => Text(x) is { Length: > 0 } s ? s : throw new EchtLadefehler("\"" + wo + "\" enthält etwas anderes als Text")).ToList()
        : throw new EchtLadefehler("\"" + wo + "\" ist keine Liste von Texten");
}
