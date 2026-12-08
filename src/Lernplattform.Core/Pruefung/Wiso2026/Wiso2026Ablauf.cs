using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Pruefung.Wiso2026;

/// <summary>
/// Pruefung 2026 (Thread L, Zusammenbau mit L-D): Ablauf einer WiSo-Pruefung im Format 2026. Der Lauf liegt in den
/// Einstellungen unter <see cref="Schluessel"/> (Satz, Start in UTC, Bogen, Kennung gegen Doppelbuchung); die Uhr laeuft
/// 60 Minuten ab dem Start und laesst sich nicht anhalten. Abgabe bucht das Ergebnis in EINER Zeile unter
/// <see cref="WisoLader.Art"/>; die Note kommt aus <see cref="Lernen.Trainer.Note"/> (Weisung L-13, eine Stelle).
/// </summary>
public static class Wiso2026Ablauf
{
    public const string Schluessel = "laufende_pruefung_wiso2026";
    public const string SatzSchluessel = "satz";
    public const string BogenSchluessel = "bogen";
    public const string StartSchluessel = "start_utc";
    /// <summary>Gehoert der Lauf zu „Ganze AP2 am Stück“ (dann geht es nach der Abgabe dort weiter)?</summary>
    public const string AmStueckSchluessel = "am_stueck";

    private static readonly JsonSerializerOptions Ausgabe = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Naechster Satz: zuerst einer, der noch nie lief, sonst der, der am laengsten her ist (wie im echten Format).</summary>
    public static WisoSatz? NaechsterSatz(IReadOnlyList<WisoSatz> saetze, IEnumerable<KlausurEintrag> verlauf)
    {
        if (saetze.Count == 0)
        {
            return null;
        }
        var zuletzt = new Dictionary<string, int>(StringComparer.Ordinal);
        var stelle = 0;
        foreach (var eintrag in verlauf)
        {
            if (eintrag.Art == WisoLader.Art && eintrag.Daten is JsonObject daten && Json.Text(daten[SatzSchluessel]) is { } kennung)
            {
                zuletzt.TryAdd(kennung, stelle);
            }
            stelle++;
        }
        return saetze.FirstOrDefault(s => !zuletzt.ContainsKey(s.Kennung)) ?? saetze.MaxBy(s => zuletzt[s.Kennung]);
    }

    /// <summary>Neuer Lauf (Start in ganzen Sekunden UTC, Kennung fuer die eine Buchung).</summary>
    public static JsonObject Neu(WisoSatz satz, DateTimeOffset jetzt, bool amStueck) => new()
    {
        [SatzSchluessel] = satz.Kennung,
        [StartSchluessel] = jetzt.ToUnixTimeSeconds(),
        [BogenSchluessel] = new JsonObject(),
        ["kennung"] = LernstandSchreiber.NeueKennung(),
        [AmStueckSchluessel] = amStueck,
    };

    public static bool AmStueck(JsonObject stand) => stand[AmStueckSchluessel] is JsonValue w && w.TryGetValue<bool>(out var b) && b;

    /// <summary>Vergangene Sekunden seit dem Start (nie negativ, auch wenn die Uhr des Geraets zurueckgestellt wurde).</summary>
    public static long Vergangen(JsonObject stand, DateTimeOffset jetzt) =>
        Math.Max(0, jetzt.ToUnixTimeSeconds() - (long)(Json.Zahl(stand[StartSchluessel]) ?? jetzt.ToUnixTimeSeconds()));

    /// <summary>Restzeit in Sekunden (0 = Zeit um).</summary>
    public static long Rest(JsonObject stand, DateTimeOffset jetzt) => Math.Max(0, WisoLader.Minuten * 60L - Vergangen(stand, jetzt));

    /// <summary>Uhr „mm:ss“.</summary>
    public static string UhrText(long rest) =>
        string.Create(CultureInfo.InvariantCulture, $"{rest / 60:00}:{rest % 60:00}");

    public static string? SatzKennung(JsonObject stand) => Json.Text(stand[SatzSchluessel]);

    public static WisoBogen Bogen(WisoSatz satz, JsonObject stand) => WisoBogen.Aus(satz, stand[BogenSchluessel] as JsonObject);

    /// <summary>Bogen im Lauf festhalten.</summary>
    public static void Festhalten(JsonObject stand, WisoBogen bogen) => stand[BogenSchluessel] = bogen.AlsJson();

    /// <summary>
    /// Ergebnis fuer die Zeile in „pruefungen“: Punkte = erreichte Punkte (von 100), Note aus dem einen Notenschluessel,
    /// Dauer hoechstens 60 Minuten, Daten = Satz, Bogen, richtige Aufgaben.
    /// </summary>
    public static (double Punkte, string Note, int Dauer, string Daten) Ergebnis(WisoSatz satz, JsonObject stand, DateTimeOffset jetzt)
    {
        var bogen = Bogen(satz, stand);
        var punkte = bogen.Erreicht;
        var daten = new JsonObject
        {
            [SatzSchluessel] = satz.Kennung,
            [BogenSchluessel] = bogen.AlsJson(),
            ["richtig"] = satz.Aufgaben.Count(a => bogen.Richtig(a.Nummer)),
            ["aufgaben"] = satz.Aufgaben.Count,
        };
        var dauer = (int)Math.Min(WisoLader.Minuten * 60L, Vergangen(stand, jetzt));
        return (punkte, Lernen.Trainer.Note(punkte), dauer, daten.ToJsonString(Ausgabe));
    }

    /// <summary>Abgabe: in EINER Buchung (uid = Kennung des Laufs, nie doppelt); false = nichts gespeichert.</summary>
    public static bool Buchen(LernstandSchreiber schreiber, WisoSatz satz, JsonObject stand, DateTimeOffset jetzt)
    {
        if (Json.Text(stand["kennung"]) is not { Length: > 0 } kennung)
        {
            return false;
        }
        var (punkte, note, dauer, daten) = Ergebnis(satz, stand, jetzt);
        return schreiber.PruefungAbschliessen(kennung, WisoLader.Art, punkte, note, dauer, daten, []);
    }
}

/// <summary>Ablage des WiSo-Laufs in den Einstellungen (wie <see cref="Echt.EchtAblage"/>).</summary>
public sealed class Wiso2026Ablage(Func<JsonObject> laden, Func<Action<JsonObject>, bool> aendern)
{
    public JsonObject? Laden() => laden()[Wiso2026Ablauf.Schluessel] is JsonObject gespeichert ? gespeichert.DeepClone().AsObject() : null;

    public bool Speichern(JsonObject stand)
    {
        var kopie = stand.DeepClone();
        return aendern(werte => werte[Wiso2026Ablauf.Schluessel] = kopie);
    }

    public bool Loeschen() => aendern(werte => werte.Remove(Wiso2026Ablauf.Schluessel));
}
