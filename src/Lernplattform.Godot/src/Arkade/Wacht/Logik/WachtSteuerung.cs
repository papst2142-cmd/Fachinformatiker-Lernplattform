using System.Text.Json;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Die EINE Liste der Steuerung (Weisung ARK-26 Punkt 3): Starttafel, Pause und die Zeichen unter der Leiste entstehen alle daraus, so kann keine
/// Tafel eine Taste vergessen (Ursache des Funds AR-9: die Starttafel hatte eine eigene, kuerzere Liste ohne Q). Jede Aufgabe ist umbelegbar;
/// <see cref="WachtBelegung"/> merkt sich die Wahl des Spielers.
/// </summary>
public static class WachtSteuerung
{
    /// <summary>Maustasten heissen so in der Belegung; alles andere sind Godots Tastennamen (<c>OS.GetKeycodeString</c>).</summary>
    public const string MausLinks = "Maus links", MausRechts = "Maus rechts", MausMitte = "Maus Mitte";

    /// <summary>Die Pausetaste bleibt fest und ist fuer nichts anderes zu vergeben: so kommt man aus jeder Belegung wieder heraus.</summary>
    public const string Fest = "Escape";

    /// <summary>
    /// Eine Zeile: Text (Schluessel in <c>wacht_texte.json</c>), Aufgabe (Name in <c>ArkadeBelegung</c>), Feld der Leiste (Zeichen in
    /// <c>wacht_zeichen.json</c>, leer = keins), Vorgabe der Tastatur und Maus. Den Controller-Knopf liest die Tafel aus Godots echter Belegung.
    /// <c>Gehen</c>: eine der vier Gehrichtungen, die Tafeln fassen sie in einer Zeile zusammen.
    /// </summary>
    public sealed record Eintrag(string Text, string Aufgabe, string Feld, string Vorgabe, bool Gehen = false);

    public static readonly IReadOnlyList<Eintrag> Liste =
    [
        new("links", "arkade_schiessen", "schwert", MausLinks),
        new("seelenhieb", "arkade_kraft1", "wirbel", MausRechts),
        new("eisenhaut", "arkade_kraft2", "eisen", "Q"),
        // Nico 25.12. 14:08: E liegt neben W und ist besser zu tippen als F
        new("laterne", "arkade_laterne", "laterne", "E"),
        new("ausweichen", "arkade_ausweichen", "", "Space"),
        new("stehen", "arkade_stehen", "", "Shift"),
        new("karte", "arkade_karte", "", "Tab"),
        new("tasche_taste", "arkade_ausruestung", "", "I"),
        new("taste_pause", "arkade_pause", "", Fest),
        new("hoch", "geh_vor", "", "W", true),
        new("links_gehen", "geh_links", "", "A", true),
        new("runter", "geh_zurueck", "", "S", true),
        new("rechts_gehen", "geh_rechts", "", "D", true),
    ];

    /// <summary>Die vier Felder der Leiste von links nach rechts.</summary>
    /// <summary>Darf der Spieler diese Aufgabe umbelegen?</summary>
    public static bool Umbelegbar(Eintrag e) => e.Vorgabe != Fest;

    public static IReadOnlyList<Eintrag> Leiste => [.. Liste.Where(e => e.Feld.Length > 0)];

    /// <summary>
    /// Controller-Knoepfe, die die Laternenwacht neu vergibt (sonst gilt der Knopf aus <see cref="ArkadeBelegung.Aufgaben"/>). Weisung ARK-37 Nr. 3:
    /// die Tasche muss auch mit dem Controller ohne Umweg aufgehen; ab Werk hatte sie keinen Knopf. Y ist im Spiel frei und ist in der Tasche schon
    /// die zweite Handlung (zu Asche), B schliesst sie wie jede Tafel.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Knoepfe = new Dictionary<string, string> { [ArkadeBelegung.Ausruestung] = "Y" };

    /// <summary>Der Controller-Knopf einer Aufgabe der Liste ("" = keiner).</summary>
    public static string Knopf(string aufgabe) =>
        Knoepfe.TryGetValue(aufgabe, out var k) ? k : ArkadeBelegung.Aufgaben.FirstOrDefault(a => a.Id == aufgabe).Knopf ?? "";

    /// <summary>
    /// Aufgaben ohne eigenen Controller-Knopf, mit Grund: die vier Gehrichtungen geht der linke Stick, und stehen bleibt der Held mit dem Controller
    /// von selbst, wenn der linke Stick ruht (Stehen ist nur fuer die Maus noetig, die sonst beim Zuschlagen hingeht).
    /// </summary>
    public static bool OhneKnopf(Eintrag e) => e.Gehen || e.Aufgabe == ArkadeBelegung.Stehen;

    public static Eintrag Zu(string aufgabe) => Liste.FirstOrDefault(e => e.Aufgabe == aufgabe) ?? throw new ArgumentException("keine Aufgabe der Laternenwacht: " + aufgabe);
}

/// <summary>Welche Taste der Spieler jeder Aufgabe gegeben hat; gespeichert im Ordner des Spiels (<c>tasten.json</c>).</summary>
public sealed class WachtBelegung
{
    private readonly Dictionary<string, string> _womit = [];

    public WachtBelegung()
    {
        foreach (var e in WachtSteuerung.Liste) { _womit[e.Aufgabe] = e.Vorgabe; }
    }

    public string Womit(string aufgabe) => _womit[aufgabe];

    /// <summary>
    /// Gibt <paramref name="aufgabe"/> die Taste <paramref name="womit"/>. Hatte eine andere Aufgabe sie schon, tauschen beide: nie loest eine Taste
    /// zwei Dinge aus und nie bleibt eine Aufgabe ohne Taste. Die feste Pausetaste bleibt, wo sie ist (false).
    /// </summary>
    public bool Belegen(string aufgabe, string womit)
    {
        WachtSteuerung.Zu(aufgabe);
        if (womit.Length == 0 || womit == WachtSteuerung.Fest || _womit[aufgabe] == WachtSteuerung.Fest) { return false; }
        var alt = _womit[aufgabe];
        if (_womit.FirstOrDefault(p => p.Value == womit && p.Key != aufgabe).Key is { } andere) { _womit[andere] = alt; }
        _womit[aufgabe] = womit;
        return true;
    }

    public void Zuruecksetzen()
    {
        foreach (var e in WachtSteuerung.Liste) { _womit[e.Aufgabe] = e.Vorgabe; }
    }

    public string Schreiben() => JsonSerializer.Serialize(_womit);

    /// <summary>Gespeicherte Wahl lesen; Unbekanntes oder Doppeltes (alte oder kaputte Datei) faellt auf die Vorgabe zurueck, nie auf „keine Taste“.</summary>
    public static WachtBelegung Lesen(string? json)
    {
        var b = new WachtBelegung();
        if (string.IsNullOrWhiteSpace(json)) { return b; }
        Dictionary<string, string>? da;
        try { da = JsonSerializer.Deserialize<Dictionary<string, string>>(json); }
        catch (JsonException) { return b; }
        foreach (var e in WachtSteuerung.Liste)
        {
            if (da?.TryGetValue(e.Aufgabe, out var w) == true && w is { Length: > 0 }) { b.Belegen(e.Aufgabe, w); }
        }
        return b;
    }
}
