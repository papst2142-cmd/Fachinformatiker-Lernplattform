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
/// Darum schreibt das Spiel jede Aenderung sofort und atomar in eine eigene kleine Datei <see cref="DateiName"/> (der "Wunsch", ganze
/// Belegung). Die App uebernimmt ihn mit <see cref="Uebernehmen"/> in einstellungen.json: nach jeder Runde des Spiels und beim Start
/// (falls das Spiel abstuerzte oder das System es beendete). So gibt es fuer einstellungen.json nur einen Schreiber, und keine
/// Aenderung geht verloren: der Wunsch wird vor der Uebernahme atomar umbenannt; schreibt das Spiel waehrenddessen neu, bleibt der
/// neue Wunsch liegen und gilt beim naechsten Mal. Das Spiel liest die Belegung aus den Einstellungen und legt einen noch nicht
/// uebernommenen Wunsch darueber (<see cref="Lesen"/>).
/// </para>
/// </summary>
public static class Controllerwunsch
{
    public const string DateiName = "controller_wunsch.json";

    /// <summary>Endung des Wunschs waehrend der Uebernahme durch die App (bleibt liegen, wenn das Speichern scheitert).</summary>
    public const string UebernahmeEndung = ".uebernahme";

    public static string Pfad(string ordner) => Path.Combine(ordner, DateiName);

    /// <summary>Spiel: ganze Belegung als Wunsch schreiben (atomar; eigene Hilfsdatei je Schreiben). false = ging nicht.</summary>
    public static bool Schreiben(string ordner, Controllerbelegung belegung)
    {
        var ziel = Pfad(ordner);
        var temp = ziel + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var text = new JsonObject { [Controllerbelegung.Schluessel] = belegung.AlsJson() }.ToJsonString();
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            File.Move(temp, ziel, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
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

    /// <summary>
    /// Spiel: Belegung aus den Einstellungen, darueber ein noch nicht uebernommener Wunsch (der neueste: erst <see cref="DateiName"/>,
    /// sonst der gerade in Uebernahme liegende).
    /// </summary>
    public static Controllerbelegung Lesen(string ordner, JsonObject einstellungen) =>
        WunschLesen(Pfad(ordner)) ?? WunschLesen(Pfad(ordner) + UebernahmeEndung) ?? Controllerbelegung.Lesen(einstellungen);

    /// <summary>Gibt es einen Wunsch, den die App noch nicht uebernommen hat?</summary>
    public static bool Offen(string ordner) => File.Exists(Pfad(ordner)) || File.Exists(Pfad(ordner) + UebernahmeEndung);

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
    /// App: einen Wunsch des Spiels mit <paramref name="aendern"/> (der App-Weg ueber <see cref="Einstellungen.Aendern"/>) in
    /// einstellungen.json schreiben. Rueckgabe: null = kein Wunsch, true = uebernommen, false = Speichern ging nicht (der Wunsch bleibt
    /// liegen und gilt beim naechsten Mal).
    /// </summary>
    public static bool? Uebernehmen(string ordner, Func<Action<JsonObject>, bool> aendern)
    {
        var wunsch = Pfad(ordner);
        var uebernahme = wunsch + UebernahmeEndung;
        try
        {
            if (File.Exists(wunsch))
            {
                // atomar beiseite: ein neuer Wunsch des Spiels waehrend der Uebernahme ist eine neue Datei und bleibt liegen
                File.Move(wunsch, uebernahme, true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        if (WunschLesen(uebernahme) is not { } belegung)
        {
            // kein (lesbarer) Wunsch: ein kaputter wird entfernt, damit er nicht bei jedem Start wieder gelesen wird
            Loeschen(uebernahme);
            return null;
        }
        if (!aendern(belegung.Schreiben))
        {
            return false;
        }
        Loeschen(uebernahme);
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
