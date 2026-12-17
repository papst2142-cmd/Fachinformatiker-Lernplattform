using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// Phase 7, W2: Aussehen der Spielfigur wie <c>fisi_game.APPEARANCE</c> (Python 0.63.2, Z. 155-195):
/// je Teil die Wahl (Schluessel, Anzeigename), die erste ist die Voreinstellung.
/// </summary>
public static class Aussehen
{
    /// <summary>APPEARANCE in Pythons Reihenfolge.</summary>
    public static readonly IReadOnlyList<(string Teil, IReadOnlyList<(string Kennung, string Name)> Wahl)> Teile =
    [
        ("haut", [("hell", "Hell"), ("mittel", "Mittel"), ("oliv", "Oliv"), ("dunkel", "Dunkel")]),
        ("frisur", [("kurz", "Kurz"), ("lang", "Lang"), ("zopf", "Zopf"), ("locken", "Locken"), ("glatze", "Glatze")]),
        ("haarfarbe", [("schwarz", "Schwarz"), ("braun", "Braun"), ("blond", "Blond"), ("rot", "Rot"), ("grau", "Grau")]),
        ("oberteil", [("cyan", "Cyan"), ("pink", "Pink"), ("violett", "Violett"), ("gruen", "Grün"), ("orange", "Orange")]),
        ("extra", [("keins", "Nichts"), ("brille", "Brille"), ("headset", "Headset"), ("kappe", "Kappe")]),
        ("kreis", [("pink", "Pink"), ("cyan", "Cyan"), ("gruen", "Grün"), ("violett", "Violett"), ("orange", "Orange"), ("gelb", "Gelb")]),
    ];

    /// <summary>
    /// Phase 12 Welle 2 (Weisung P12-206, Nico 3a): Teile nur der C#-Linie, nicht in <see cref="Teile"/> (Python APPEARANCE,
    /// zufaellige Personen und Fingerabdruecke bleiben). Waehlbar nur beim Anlegen eines neuen Spielstands; im Aussehen steht ein
    /// solcher Teil nur, wenn etwas anderes als die erste Wahl gewaehlt ist (alte Spielstaende und ihre Zeilen bleiben gleich).
    /// </summary>
    public static readonly IReadOnlyList<(string Teil, IReadOnlyList<(string Kennung, string Name)> Wahl)> ZusatzTeile =
    [
        ("bart", [("keiner", "Keiner"), ("vollbart", "Vollbart"), ("schnurrbart", "Schnurrbart")]),
        // A 1.62.0 (Weisung P12-861, Kurzplan B2P-30 Abschnitt 2 und F1 = a): Koerper und Kleidung der 3D-Figur im Godot-Spiel.
        // "offen" (erste Wahl, nie im Spielstand) = noch nicht gewaehlt: alte Spielstaende werden einmal "Mann oder Frau?" gefragt.
        ("koerper", [("offen", "Noch offen"), ("mann", "Mann"), ("frau", "Frau")]),
        ("kleidung", [("alltag", "Alltag"), ("peasant", "Bauer"), ("ranger", "Waldläufer")]),
    ];

    /// <summary>A 1.64.0 (Kurzplan B2P-42): Teil mit den Farben des getragenen Outfits {gruppe: "#rrggbb"} (nur C#-Linie).</summary>
    public const string KleidungsfarbenTeil = "kleidungsfarben";

    /// <summary>
    /// A 1.65.0 (Weisung P12-958, Plan B2P-51): Teil mit gemischten Stuecken {stelle: {modell, farben}} (nur C#-Linie, siehe
    /// <see cref="Kleidungsteile"/>); steht nur, wenn ein Stueck nicht vom Oberteil-Modell in seinen Farben kommt.
    /// </summary>
    public const string KleidungsteileTeil = "kleidung_teile";

    /// <summary>A 1.64.0: alle Werte von "kleidung" (die drei der Anlage und die Outfits des Kaufhauses, beide Koerper).</summary>
    public static readonly IReadOnlyList<string> KleidungAlle = ["alltag", "peasant", "ranger", "anzug", "hemd", "jacke", "bluse_rock", "hosenanzug", "kleid"];

    /// <summary>A 1.62.0 (Weisung P12-877): Schluessel der freien Haarfarbe im Aussehen (nur C#-Linie, siehe Haarfarben).</summary>
    public const string HaartonTeil = "haarton";

    /// <summary>Ist <paramref name="wert"/> eine gueltige freie Haarfarbe (<c>#rrggbb</c>, Kleinbuchstaben)?</summary>
    public static bool HaartonGueltig(object? wert) =>
        wert is string s && s.Length == 7 && s[0] == '#' && s.Skip(1).All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>Die Wahl eines Teils aus <see cref="Teile"/> oder <see cref="ZusatzTeile"/>.</summary>
    public static IReadOnlyList<(string Kennung, string Name)> WahlFuer(string teil) =>
        Teile.Concat(ZusatzTeile).First(t => t.Teil == teil).Wahl;

    /// <summary>Wert eines Teils (auch Zusatzteil) im normalisierten Aussehen, ohne Eintrag die erste Wahl.</summary>
    public static string Wert(PyObjekt aussehen, string teil) => aussehen[teil] as string ?? WahlFuer(teil)[0].Kennung;

    /// <summary>DEFAULT_APPEARANCE</summary>
    public static PyObjekt Voreinstellung()
    {
        var d = new PyObjekt();
        foreach (var (teil, wahl) in Teile)
        {
            d.Add(teil, wahl[0].Kennung);
        }
        return d;
    }

    /// <summary>normalize_appearance: unbekannte oder fehlende Werte durch die Voreinstellung ersetzen.</summary>
    public static PyObjekt Normalisieren(object? aussehen)
    {
        var ergebnis = Voreinstellung();
        var quelle = Py.Wahr(aussehen) ? aussehen as PyObjekt ?? throw new InvalidDataException("aussehen ist kein dict") : new PyObjekt();
        foreach (var (teil, wahl) in Teile)
        {
            var wert = quelle[teil];
            if (wahl.Any(w => Py.Gleich(w.Kennung, wert)))
            {
                Py.Setzen(ergebnis, teil, wert);
            }
        }
        // Phase 12 Welle 2: Zusatzteile nur mit gueltiger Wahl ausser der ersten
        foreach (var (teil, wahl) in ZusatzTeile)
        {
            var wert = quelle[teil];
            if (wahl.Skip(1).Any(w => Py.Gleich(w.Kennung, wert)))
            {
                ergebnis.Add(teil, wert);
            }
        }
        // A 1.64.0 (Kurzplan B2P-42, P12-919): Outfits aus dem Kaufhaus (Kleidung der Kleidungswelle) als Wert von "kleidung"
        if (ergebnis["kleidung"] is null && quelle["kleidung"] is string kl && kl != "alltag" && KleidungAlle.Contains(kl))
        {
            ergebnis.Add("kleidung", kl);
        }
        // A 1.64.0: Farben des getragenen Outfits {gruppe: "#rrggbb"} nur mit lauter gueltigen Werten
        if (quelle[KleidungsfarbenTeil] is PyObjekt farben && farben.Count > 0 && farben.All(f => f.Key.Length > 0 && HaartonGueltig(f.Value)))
        {
            ergebnis.Add(KleidungsfarbenTeil, Py.Flach(farben));
        }
        // A 1.65.0 (Weisung P12-958): gemischte Stuecke nur mit gueltigen Stellen, Modellen und Farben
        if (quelle[KleidungsteileTeil] is PyObjekt teile && teile.Count > 0 && teile.All(TeilGueltig))
        {
            ergebnis.Add(KleidungsteileTeil, (PyObjekt)Py.Kopie(teile)!);
        }
        // A 1.62.0 (Weisung P12-877): freie Haarfarbe "#rrggbb" nur mit gueltigem Wert
        if (HaartonGueltig(quelle[HaartonTeil]))
        {
            ergebnis.Add(HaartonTeil, quelle[HaartonTeil]);
        }
        return ergebnis;
    }

    private static bool TeilGueltig(KeyValuePair<string, object?> t) =>
        t.Key is "unterteil" or "schuhe" && t.Value is PyObjekt w && w.Count == 2 && w["modell"] is string m && KleidungAlle.Contains(m)
        && w["farben"] is PyObjekt f && f.All(x => x.Key.Length > 0 && HaartonGueltig(x.Value));
}
