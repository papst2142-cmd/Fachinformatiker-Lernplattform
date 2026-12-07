using System.Globalization;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>
/// Pruefung 2026, K3 (Weisungen L-03, L-06; Entwurf Meldung L-02, Nico Bild-OK 18:08 MEZ): „Ganze AP2 am Stück“. Die drei
/// schriftlichen Teile der AP2 laufen nacheinander, jeder mit seiner eigenen Uhr (Bereich 1 90 min, Bereich 2 90 min, WiSo 60 min);
/// nach der Abgabe oder wenn die Zeit um ist, geht es von selbst mit dem naechsten Teil weiter. Diese Klasse ist nur die Logik
/// (Satzwahl mit Firma-Regel und Ablaufstand), gespeichert wird der Stand als JSON unter <see cref="Schluessel"/>.
/// <para>Firma-Regel (Strukturblatt 2026 Abschnitt 6, Chat-Fund L-03 Punkt 1, Weisung L-09 Punkt 6): FIAE und FIDP tragen eine
/// Firma fuer beide Bereiche, „am Stück“ waehlt dort zu Bereich 1 einen Satz von Bereich 2 derselben Firma (zuerst der Partner
/// mit gleicher Nummer); FISI und FIDV duerfen zwei Firmen haben.</para>
/// </summary>
public static class EchtAmStueck
{
    public const string Schluessel = "pruefung_am_stueck";
    public const string Wiso = "wiso";

    /// <summary>Reihenfolge der Teile.</summary>
    public static readonly IReadOnlyList<string> Teile = [EchtSaetze.B1, EchtSaetze.B2, Wiso];

    /// <summary>Fachrichtungen mit einer Firma fuer Bereich 1 und 2.</summary>
    public static bool GleicheFirma(string fachrichtung) => fachrichtung is "ae" or "dpa";

    /// <summary>
    /// Saetze fuer Bereich 1 und 2: Bereich 1 wie „Nächster Satz“; Bereich 2 bei FIAE/FIDP nur mit derselben Firma (Partner
    /// zuerst, sonst der naechste dieser Firma), sonst wie „Nächster Satz“. Ohne passenden Satz null.
    /// </summary>
    public static (EchtSatz B1, EchtSatz B2)? Saetze(Fachrichtung fachrichtung, EchtBestand bestand, IReadOnlyList<KlausurEintrag> verlauf)
    {
        var b1Liste = bestand.Fuer(EchtSaetze.B1, fachrichtung.Id);
        var b2Liste = bestand.Fuer(EchtSaetze.B2, fachrichtung.Id);
        var artB2 = EchtArten.Art(fachrichtung, EchtSaetze.B2);
        if (!GleicheFirma(fachrichtung.Id))
        {
            var b1 = EchtAblauf.NaechsterSatz(b1Liste, EchtArten.Art(fachrichtung, EchtSaetze.B1), verlauf);
            var b2 = EchtAblauf.NaechsterSatz(b2Liste, artB2, verlauf);
            return b1 is null || b2 is null ? null : (b1, b2);
        }
        // nur Saetze von Bereich 1, zu denen es in Bereich 2 einen Satz derselben Firma gibt
        var moeglich = b1Liste.Where(s => b2Liste.Any(p => p.Firma == s.Firma)).ToList();
        var erster = EchtAblauf.NaechsterSatz(moeglich, EchtArten.Art(fachrichtung, EchtSaetze.B1), verlauf);
        if (erster is null)
        {
            return null;
        }
        var gleich = b2Liste.Where(p => p.Firma == erster.Firma).ToList();
        var partner = gleich.FirstOrDefault(p => p.Kennung == EchtSaetze.Partner(erster.Kennung));
        return (erster, partner ?? EchtAblauf.NaechsterSatz(gleich, artB2, verlauf)!);
    }

    /// <summary>Neuer Stand: Fachrichtung, Saetze, Teil 0 (Bereich 1), Startzeit, noch nichts abgegeben.</summary>
    public static JsonObject Neu(Fachrichtung fachrichtung, EchtSatz b1, EchtSatz b2, DateTimeOffset jetzt) => new()
    {
        ["fachrichtung"] = fachrichtung.Id,
        ["b1"] = b1.Kennung,
        ["b2"] = b2.Kennung,
        ["teil"] = 0,
        ["start_utc"] = jetzt.ToUnixTimeSeconds(),
        ["abgegeben"] = new JsonArray(),
    };

    /// <summary>Aktueller Teil (0 Bereich 1, 1 Bereich 2, 2 WiSo, 3 = alle drei abgegeben).</summary>
    public static int Teil(JsonObject stand) => (int)(Json.Zahl(stand["teil"]) ?? 0);

    /// <summary>Rolle des aktuellen Teils, null wenn alle drei abgegeben sind.</summary>
    public static string? Rolle(JsonObject stand) => Teil(stand) is var t && t < Teile.Count ? Teile[t] : null;

    /// <summary>Kennung des Satzes fuer einen Bereich (b1, b2).</summary>
    public static string? SatzKennung(JsonObject stand, string rolle) => Json.Text(stand[rolle]);

    /// <summary>
    /// Teil abgegeben (von Hand oder weil die Zeit um ist): den Zustand des Teils (Phase „bewertung“, Antworten, Dauer) anhaengen
    /// und zum naechsten Teil. Ein Teil zaehlt nur einmal (gleicher Teil zweimal = keine Aenderung).
    /// </summary>
    public static bool Weiter(JsonObject stand, JsonObject abgegeben)
    {
        var teil = Teil(stand);
        var liste = (JsonArray)stand["abgegeben"]!;
        if (teil >= Teile.Count || liste.Count != teil)
        {
            return false;
        }
        liste.Add(abgegeben.DeepClone());
        stand["teil"] = teil + 1;
        return true;
    }

    /// <summary>Gesamtdauer in Sekunden: Summe der Dauer der abgegebenen Teile (Feld „dauer“, sonst 0).</summary>
    public static long Dauer(JsonObject stand) => ((JsonArray)stand["abgegeben"]!).OfType<JsonObject>()
        .Sum(z => (long)(Json.Zahl(z["dauer"]) ?? 0));

    /// <summary>K4: Ergebnisse der Teile im Stand (Feld „ergebnisse“ je Teil).</summary>
    public const string ErgebnisseSchluessel = "ergebnisse";

    /// <summary>
    /// K4 (Weisung L-18): Ergebnis eines Teils merken (Bereich nach der Bewertung, WiSo nach der Abgabe): Punkte, Note, Dauer, Satz und
    /// die Einzelheiten fuer „ansehen“ (Bereich: Aufgaben als [Titel, erreicht, hoechst]; WiSo: richtige Aufgaben und Bogen).
    /// </summary>
    public static void ErgebnisMerken(JsonObject stand, string teil, double punkte, string note, long dauer, string satz, JsonObject details)
    {
        if (stand[ErgebnisseSchluessel] is not JsonObject alle)
        {
            alle = new JsonObject();
            stand[ErgebnisseSchluessel] = alle;
        }
        var e = (JsonObject)details.DeepClone();
        e["punkte"] = punkte;
        e["note"] = note;
        e["dauer"] = dauer;
        e["satz"] = satz;
        alle[teil] = e;
    }

    public static JsonObject? ErgebnisVon(JsonObject stand, string teil) => stand[ErgebnisseSchluessel] is JsonObject alle ? alle[teil] as JsonObject : null;

    /// <summary>Gesamtdauer der Teile mit Ergebnis (Feld „dauer“ je Ergebnis).</summary>
    public static long ErgebnisDauer(JsonObject stand) => Teile.Select(t => ErgebnisVon(stand, t)).OfType<JsonObject>()
        .Sum(e => (long)(Json.Zahl(e["dauer"]) ?? 0));

    /// <summary>„3:41 Std.“ aus Sekunden (Minuten abgerundet).</summary>
    public static string DauerText(long sekunden) => string.Create(CultureInfo.InvariantCulture, $"{sekunden / 3600}:{sekunden % 3600 / 60:00} Std.");

    /// <summary>
    /// Nach einem Absturz zwischen „Teil gespeichert“ und „Lauf geloescht“: der gespeicherte Lauf ist schon als abgegebener Teil
    /// im Stand (gleiche Kennung) und wird nicht noch einmal gezeigt.
    /// </summary>
    public static bool SchonAbgegeben(JsonObject stand, JsonObject zustand) =>
        Json.Text(zustand[EchtAblage.KennungSchluessel]) is { Length: > 0 } kennung
        && ((JsonArray)stand["abgegeben"]!).OfType<JsonObject>().Any(z => Json.Text(z[EchtAblage.KennungSchluessel]) == kennung)
        && Json.Text(zustand["phase"]) != Klausur.Laeuft
        && !Bewertung(stand).Contains(kennung);

    /// <summary>Kennungen der Teile, deren Bewertung schon begonnen hat (Bereich 1 und 2 werden nach WiSo bewertet).</summary>
    public static List<string> Bewertung(JsonObject stand) => stand["bewertung"] is JsonArray a ? [.. a.Select(Json.Text).OfType<string>()] : [];

    /// <summary>
    /// Naechster abgegebene Bereich (1, dann 2; WiSo wertet das Programm selbst), dessen Bewertung noch nicht begonnen hat; vermerkt ihn.
    /// Null, wenn alle bewertet sind.
    /// </summary>
    public static JsonObject? NaechsteBewertung(JsonObject stand)
    {
        var schon = Bewertung(stand);
        var naechster = ((JsonArray)stand["abgegeben"]!).OfType<JsonObject>()
            .FirstOrDefault(z => EchtArten.Bereich(Json.Text(z["art"])) is not null && Json.Text(z[EchtAblage.KennungSchluessel]) is { } k && !schon.Contains(k));
        if (naechster is null)
        {
            return null;
        }
        schon.Add(Json.Text(naechster[EchtAblage.KennungSchluessel])!);
        stand["bewertung"] = new JsonArray([.. schon.Select(s => (JsonNode)JsonValue.Create(s)!)]);
        return naechster.DeepClone().AsObject();
    }
}

/// <summary>Ablage des Stands „am Stück“ in den Einstellungen (wie <see cref="EchtAblage"/>).</summary>
public sealed class EchtAmStueckAblage(Func<JsonObject> laden, Func<Action<JsonObject>, bool> aendern)
{
    public JsonObject? Laden() => laden()[EchtAmStueck.Schluessel] is JsonObject gespeichert ? gespeichert.DeepClone().AsObject() : null;

    public bool Speichern(JsonObject stand)
    {
        var kopie = stand.DeepClone();
        return aendern(werte => werte[EchtAmStueck.Schluessel] = kopie);
    }

    public bool Loeschen() => aendern(werte => werte.Remove(EchtAmStueck.Schluessel));
}
