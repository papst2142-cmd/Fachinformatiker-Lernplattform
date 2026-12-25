using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lernplattform.GodotTeil;

/// <summary>Ein fertiges Arkade-Spiel im Bereich "Arkade" des Startbildschirms.</summary>
/// <param name="Kennung">Kennung wie im Paket (<c>arkade/&lt;kennung&gt;/arkade.json</c>), immer <c>arkade_name</c>.</param>
/// <param name="Titel">Name auf der Karte (gleich dem Titel in <c>arkade.json</c> des Spiels).</param>
/// <param name="Art">Spielart in einem Wort fuer die Kopfzeile der Karte.</param>
/// <param name="Zeile">Ein Satz, worum es geht.</param>
public sealed record ArkadeEintrag(string Kennung, string Titel, string Art, string Zeile);

/// <summary>
/// Weisung EE-W11 (Nico 25.12.2026 14:55, Abnahmesaetze 3 und 4): die Liste der FERTIGEN Arkade-Spiele, die der Startbildschirm unter
/// "Arkade" zeigt. Ein neues Spiel braucht nur einen Eintrag in <see cref="Spiele"/> (Freigabe durch Chat, Test
/// <c>ArkadeListeTests.Liste_NurFreigegebeneSpiele</c>). Laternenwacht und Aeterna fehlen bewusst, bis Chat sie freigibt.
/// Spaeter startet der Automat in der Arkadehalle (Stadt 3) dieselben Spiele aus derselben Liste. Reines C#, damit die Tests es pruefen.
/// </summary>
public static partial class ArkadeListe
{
    /// <summary>Freigegebene Spiele in der Reihenfolge der Liste.</summary>
    public static readonly IReadOnlyList<ArkadeEintrag> Spiele =
    [
        new("arkade_neustart", "Neustart", "Jump and Run", "Die Raumstation über der Stadt ist dunkel: bring das Licht zurück."),
        new("arkade_lichtleiter", "Lichtleiter", "Side-Scroller", "Unter Wasser das Kabel flicken, bevor das Signal kommt."),
    ];

    /// <summary>Ordner der Arkade-Pakete neben dem Programm (je Spiel <c>&lt;kennung&gt;/arkade.json</c> und <c>spiel.pck</c>).</summary>
    public const string Ordner = "arkade";

    [GeneratedRegex("^arkade_[a-z0-9_]+$")]
    private static partial Regex KennungMuster();

    /// <summary>Stimmt die Kennung mit der Regel der Arkade-Pakete (<c>arkade_name</c>)?</summary>
    public static bool KennungGueltig(string kennung) => KennungMuster().IsMatch(kennung);

    /// <summary>
    /// Ist das Paket des Spiels unter <paramref name="wurzel"/> (<c>&lt;wurzel&gt;/&lt;kennung&gt;/arkade.json</c>) vorhanden und nennt es
    /// dieselbe Kennung und denselben Titel? Fehlt es, zeigt die Karte "nicht installiert" statt "Spielen" (nie ein toter Knopf).
    /// Die volle Pruefung (Pruefsumme, eigene Dateien, App-Version) macht beim Start die Paket-Pruefung der Arkade-Grundlage.
    /// </summary>
    public static bool PaketDa(string wurzel, ArkadeEintrag spiel)
    {
        var kopf = Path.Combine(wurzel, spiel.Kennung, "arkade.json");
        if (!File.Exists(kopf))
        {
            return false;
        }
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(kopf));
            var r = json.RootElement;
            return r.TryGetProperty("kennung", out var k) && k.GetString() == spiel.Kennung
                && r.TryGetProperty("titel", out var t) && t.GetString() == spiel.Titel;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
