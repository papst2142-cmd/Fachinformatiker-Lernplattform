using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-39: der belegte Bestwert B je Level aus <c>bestwerte.json</c> des Pakets, in Sekunden. Er ist die Zeit eines gespeicherten Laufs,
/// der ohne Treffer und Absturz alle Tablets und das Wissen holt und den Hauptschalter erreicht (Testdaten <c>&lt;level&gt;_komplett.txt</c>;
/// ein Test spielt ihn nach und vergleicht). Der ganze Durchlauf hat als B die Summe der Level vom ersten bis zum Finale, ohne die Bonuslevel.
/// </summary>
public sealed record Bestwerte(IReadOnlyDictionary<string, double> Level)
{
    public double Von(string kennung) => Level.TryGetValue(kennung, out var b) ? b : throw new KeyNotFoundException("Kein Bestwert fuer " + kennung);

    public double Durchlauf(Reihe reihe) => reihe.Alle.Sum(Von);

    /// <summary>
    /// Weisung ARK-87 (Nico 27.12.2026: „meine Werte sind eigentlich Platz 1 Werte in jeder Map“), nur fuer dieses Spiel: Platz 1 ist die Zeit aus
    /// <c>platz1.json</c>, Platz 10 das Doppelte. Dort steht die gespielte, auf ganze Sekunden abgerundet angezeigte Zeit plus 0,999, damit ein gleich
    /// guter Lauf wirklich Platz 1 erreicht.
    /// </summary>
    public static readonly (double Erster, double Letzter) Platzfaktoren = (1, 2);

    /// <summary>Gesamtliste (Nico 27.12.2026: „alle Bestzeiten zusammen gezählt“): Summe der Bestwerte aller Level mit den Bonusleveln.</summary>
    public double Gesamt(Reihe reihe) => reihe.MitBonus.Sum(Von);

    public static Bestwerte Lesen(string json) =>
        new(JsonSerializer.Deserialize<Dictionary<string, double>>(json, Json.Art) ?? throw new FormatException("bestwerte.json ist leer"));
}
