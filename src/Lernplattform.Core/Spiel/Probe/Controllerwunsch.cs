using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Patch 2a (Weisung GU-45ax): der Spieler belegt den Controller in der Tafel "Controller" des Godot-Spiels. Gespeichert wird die
/// Belegung unter <see cref="Controllerbelegung.Schluessel"/> ueber <see cref="Einstellungen.Aendern"/> (Einstellungen.cs unveraendert),
/// aber nur von der App. Grund: <see cref="Einstellungen"/> sperrt nur innerhalb eines Prozesses (<c>lock</c>) und schreibt ueber eine
/// feste Hilfsdatei <c>einstellungen.json.tmp</c>; App und Godot-Spiel sind zwei Prozesse. Schrieben beide die Datei, koennte eine
/// Aenderung der App (z. B. Abgleich, Optionen) die des Spiels ueberschreiben oder umgekehrt.
/// <para>
/// Darum schreibt das Spiel jede Aenderung sofort in eine eigene kleine Datei (der "Wunsch", ganze Belegung). Seit Weisung GU-45bf
/// (Lauf 1753, Windows) hat jeder Wunsch einen EIGENEN Namen <c>controller_wunsch_&lt;Zeit&gt;_&lt;Nr&gt;.json</c>: Hilfsdatei schreiben,
/// dann auf den neuen Namen umbenennen, nie eine vorhandene Datei ersetzen. Vorher ersetzte das Spiel immer dieselbe Datei
/// <c>controller_wunsch.json</c>, waehrend die App sie wegbenannte; unter Windows ist Ersetzen dabei nicht atomar und scheiterte
/// (<c>ZweiSchreiber_KeineVerloreneAenderung</c> Zeile 99). Mit eigenen Namen greifen Spiel und App nie dieselbe Datei an.
/// </para>
/// <para>
/// Die App uebernimmt mit <see cref="Uebernehmen"/> den neuesten Wunsch in einstellungen.json (nach jeder Runde des Spiels und beim
/// Start, falls das Spiel abstuerzte) und loescht danach diesen und alle aelteren. Ein Wunsch, der waehrend der Uebernahme dazukommt,
/// ist neuer, bleibt liegen und gilt beim naechsten Mal. So gibt es fuer einstellungen.json nur einen Schreiber, und keine Aenderung
/// geht verloren. Das Spiel liest die Belegung aus den Einstellungen und legt den neuesten noch nicht uebernommenen Wunsch darueber
/// (<see cref="Lesen"/>). Die alte Datei <c>controller_wunsch.json</c> (und <c>.uebernahme</c>) wird weiter gelesen und uebernommen,
/// gilt aber als aelter als jeder neue Wunsch.
/// </para>
/// </summary>
public static class Controllerwunsch
{
    /// <summary>Anfang jedes Wunsch-Namens.</summary>
    public const string Praefix = "controller_wunsch_";

    public const string Endung = ".json";

    /// <summary>Alter fester Name (vor GU-45bf): wird nur noch gelesen und uebernommen, nie mehr geschrieben.</summary>
    public const string AlterDateiName = "controller_wunsch.json";

    /// <summary>Alte Endung waehrend der Uebernahme (vor GU-45bf): wird nur noch gelesen und uebernommen.</summary>
    public const string AlteUebernahmeEndung = ".uebernahme";

    public static string AlterPfad(string ordner) => Path.Combine(ordner, AlterDateiName);

    private static readonly object Sperre = new();
    private static long _letzteZeit;
    private static long _nummer;

    /// <summary>
    /// Neuer eindeutiger Name: Zeit (UTC-Ticks der Geraeteuhr <see cref="Uhr.System"/>, 19 Stellen, im Prozess nie rueckwaerts) und laufende Nummer (6 Stellen). Die
    /// Reihenfolge der Namen ist die Reihenfolge der Wuensche.
    /// </summary>
    public static string NeuerName()
    {
        lock (Sperre)
        {
            _letzteZeit = Math.Max(_letzteZeit, Uhr.System.Jetzt().UtcTicks);
            _nummer = (_nummer + 1) % 1_000_000;
            return Praefix + _letzteZeit.ToString("D19", System.Globalization.CultureInfo.InvariantCulture) + "_"
                + _nummer.ToString("D6", System.Globalization.CultureInfo.InvariantCulture) + Endung;
        }
    }

    /// <summary>Spiel: ganze Belegung als neuen Wunsch schreiben. false = ging nicht.</summary>
    public static bool Schreiben(string ordner, Controllerbelegung belegung) => Schreiben(ordner, belegung, out _);

    /// <summary>
    /// Spiel: ganze Belegung als neuen Wunsch schreiben (Hilfsdatei, dann Umbenennen auf einen NEUEN Namen, nie ersetzen).
    /// false = ging nicht; <paramref name="fehler"/> ist dann die echte Ausnahme (mit <see cref="Exception.HResult"/>).
    /// </summary>
    public static bool Schreiben(string ordner, Controllerbelegung belegung, out Exception? fehler)
    {
        fehler = null;
        var ziel = Path.Combine(ordner, NeuerName());
        var temp = Path.Combine(ordner, "controller_wunsch." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            var text = new JsonObject { [Controllerbelegung.Schluessel] = belegung.AlsJson() }.ToJsonString();
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            File.Move(temp, ziel, false);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            fehler = e;
            try
            {
                File.Delete(temp);
            }
            catch (Exception f) when (f is IOException or UnauthorizedAccessException)
            {
            }
            return false;
        }
    }

    /// <summary>Alle Wuensche im Ordner, aelteste zuerst (alte feste Namen vor allen neuen).</summary>
    public static IReadOnlyList<string> Wuensche(string ordner)
    {
        var liste = new List<string>();
        foreach (var alt in new[] { AlterPfad(ordner) + AlteUebernahmeEndung, AlterPfad(ordner) })
        {
            if (File.Exists(alt))
            {
                liste.Add(alt);
            }
        }
        if (!Directory.Exists(ordner))
        {
            return liste;
        }
        try
        {
            liste.AddRange(Directory.GetFiles(ordner, Praefix + "*")
                .Where(p => Path.GetFileName(p).EndsWith(Endung, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
        return liste;
    }

    /// <summary>Spiel: Belegung aus den Einstellungen, darueber der neueste lesbare, noch nicht uebernommene Wunsch.</summary>
    public static Controllerbelegung Lesen(string ordner, JsonObject einstellungen)
    {
        var liste = Wuensche(ordner);
        for (var i = liste.Count - 1; i >= 0; i--)
        {
            if (WunschLesen(liste[i]) is { } b)
            {
                return b;
            }
        }
        return Controllerbelegung.Lesen(einstellungen);
    }

    /// <summary>Gibt es einen Wunsch, den die App noch nicht uebernommen hat?</summary>
    public static bool Offen(string ordner) => Wuensche(ordner).Count > 0;

    private static Controllerbelegung? WunschLesen(string pfad)
    {
        try
        {
            return File.Exists(pfad) && JsonNode.Parse(File.ReadAllText(pfad, new UTF8Encoding(false, true))) is JsonObject o
                ? Controllerbelegung.Lesen(o)
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>
    /// App: den neuesten Wunsch des Spiels mit <paramref name="aendern"/> (der App-Weg ueber <see cref="Einstellungen.Aendern"/>) in
    /// einstellungen.json schreiben, danach ihn und alle aelteren loeschen. Rueckgabe: null = kein Wunsch, true = uebernommen,
    /// false = Speichern ging nicht (die Wuensche bleiben liegen und gelten beim naechsten Mal).
    /// </summary>
    public static bool? Uebernehmen(string ordner, Func<Action<JsonObject>, bool> aendern)
    {
        // Stand jetzt: was danach dazukommt, ist neuer und bleibt liegen
        var liste = Wuensche(ordner);
        Controllerbelegung? belegung = null;
        for (var i = liste.Count - 1; i >= 0 && belegung is null; i--)
        {
            belegung = WunschLesen(liste[i]);
        }
        if (belegung is null)
        {
            // kein (lesbarer) Wunsch: kaputte werden entfernt, damit sie nicht bei jedem Start wieder gelesen werden
            foreach (var pfad in liste)
            {
                Loeschen(pfad);
            }
            return null;
        }
        if (!aendern(belegung.Schreiben))
        {
            return false;
        }
        // der uebernommene, alle aelteren und kaputte neuere aus demselben Stand; spaetere Wuensche stehen nicht in der Liste
        foreach (var pfad in liste)
        {
            Loeschen(pfad);
        }
        return true;
    }

    /// <summary>Uebernehmen ueber eine <see cref="Einstellungen"/> (Tests und Kern).</summary>
    public static bool? Uebernehmen(Einstellungen einstellungen) =>
        Uebernehmen(Path.GetDirectoryName(einstellungen.Pfad)!, einstellungen.Aendern);

    private static void Loeschen(string pfad)
    {
        try
        {
            File.Delete(pfad);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
