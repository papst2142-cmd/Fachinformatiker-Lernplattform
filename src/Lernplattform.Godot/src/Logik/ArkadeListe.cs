using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lernplattform.GodotTeil;

/// <summary>Ein fertiges Arkade-Spiel im Bereich "Arkade" des Startbildschirms.</summary>
/// <param name="Kennung">Kennung wie im Paket (<c>arkade/&lt;kennung&gt;/arkade.json</c>), immer <c>arkade_name</c>.</param>
/// <param name="Titel">Name auf der Karte (gleich dem Titel in <c>arkade.json</c> des Spiels).</param>
/// <param name="Abgenommen">A 1.69.0 (Weisung EE-W60 F2 a, Nico 31.12.2026 22:39): true nur fuer ein Spiel, das Chat ohne bekannten
/// Mangel abgenommen hat; dann traegt seine Karte kein Schild "Testfassung" (<see cref="Schild"/>). Die EINE Stelle je Spiel.</param>
/// <param name="Zeile">Ein Satz, worum es geht.</param>
/// <param name="Symbol">Eigenes Symbol des Spiels (EE-W12 Fund 3), solange sein Paket kein Kartenbild <see cref="ArkadeListe.KartenBildDatei"/> mitbringt.</param>
/// EE-W16: hiess bis zum Einmischen der Grundlage 8416195 <c>ArkadeEintrag</c>; den Namen traegt dort der Eintrag der Bestenliste.
public sealed record ArkadeSpielEintrag(string Kennung, string Titel, bool Abgenommen, string Zeile, string Symbol)
{
    /// <summary>Text im Kopf der Karte: "Testfassung", solange das Spiel nicht abgenommen ist; sonst null (der Kopf zeigt dann den
    /// Titel wie die Karten der Startuebersicht).</summary>
    public string? Schild => Abgenommen ? null : ArkadeListe.Testfassung;
}

/// <summary>
/// Weisung EE-W11 (Nico 25.12.2026 14:55, Abnahmesaetze 3 und 4): die Liste der FERTIGEN Arkade-Spiele, die der Startbildschirm unter
/// "Arkade" zeigt. Ein neues Spiel braucht nur einen Eintrag in <see cref="Spiele"/> (Freigabe durch Chat, Test
/// <c>ArkadeListeTests.Liste_NurFreigegebeneSpiele</c>). Seit A 1.68.4 (EE-W54a) stehen alle sechs Spiele als Testfassung darin.
/// Spaeter startet der Automat in der Arkadehalle (Stadt 3) dieselben Spiele aus derselben Liste. Reines C#, damit die Tests es pruefen.
/// </summary>
public static partial class ArkadeListe
{
    /// <summary>Schild auf jeder Karte eines nicht abgenommenen Spiels (A 1.68.4, Weisung EE-W54a, Nico 30.12. 17:08: alle Spiele zum
    /// Testen, auch unfertig; A 1.69.0, EE-W60 F2 a: es faellt nur bei einem abgenommenen Spiel weg, siehe
    /// <see cref="ArkadeSpielEintrag.Abgenommen"/>).</summary>
    public const string Testfassung = "Testfassung";

    /// <summary>
    /// Spiele in der Reihenfolge der Liste. A 1.68.4 (EE-W54a): die NEUESTE Fassung ALLER Arkade-Spiele als Testfassung, die Karte zeigt
    /// nur Name und "Testfassung" (keine Bedienungstafeln, keine Beschreibung). A 1.69.0 (EE-W60 F2 a): die dritte Angabe
    /// (<see cref="ArkadeSpielEintrag.Abgenommen"/>) steuert das Schild; heute hat Chat keins ohne bekannten Mangel abgenommen.
    /// </summary>
    public static readonly IReadOnlyList<ArkadeSpielEintrag> Spiele =
    [
        new("arkade_neustart", "Neustart", Abgenommen: false, "", "NEUSTART"),
        new("arkade_lichtleiter", "Lichtleiter", Abgenommen: false, "", "LICHTLEITER"),
        new("arkade_laternenwacht", "Laternenwacht", Abgenommen: false, "", "LATERNENWACHT"),
        new("arkade_mechs", "Schweiß, Stahl und Mechs", Abgenommen: false, "", "MECHS"),
        new("arkade_aeterna_a", "Pfade von Aeterna", Abgenommen: false, "", "AETERNA_A"),
        new("arkade_aeterna_b", "Die Drachen", Abgenommen: false, "", "AETERNA_B"),
    ];

    /// <summary>
    /// Weisung EE-W12 (Nico 25.12.2026 15:57): der Eintrag "Arkade" im Startbildschirm gilt, bis Stadt 3 mit der Arkadehalle im Spiel
    /// ist; dann faellt er weg und die Spiele sind nur noch am Automaten der Arkadehalle erreichbar. Diese eine Stelle auf false setzen
    /// (Test <c>ArkadeListeTests.Startbildschirm_BisStadt3</c> mitziehen), sonst aendert sich nichts.
    /// </summary>
    public const bool ImStartbildschirm = true;

    /// <summary>
    /// Weisung EE-W22 Antwort 3 (Nico 25.12.2026 23:57 "Ich moechte das nicht in den Optionen suchen"): die Mess-Probe der App
    /// (Optionen &gt; "Probe: Lernen in Godot (Messung)", Uebergabe <c>lern_probe</c>) zeigt keine Arkade-Karte; die Arkade kommt erst
    /// mit der fertigen App (Umbau U1-U6). Nur die Proben der CI schalten sie dort mit <see cref="ProbeSchalter"/> wieder ein (Beleg
    /// "Lernstand bleibt unberuehrt" und Gegenprobe); die App gibt dem Godot-Teil nie Schalter mit.
    /// </summary>
    /// <param name="ausMessProbe">Der Godot-Teil laeuft als Mess-Probe aus der App.</param>
    /// <param name="probeSchalter">Die Befehlszeile traegt <see cref="ProbeSchalter"/>.</param>
    public static bool KarteZeigen(bool ausMessProbe, bool probeSchalter) => ImStartbildschirm && (!ausMessProbe || probeSchalter);

    /// <summary>Schalter nur fuer CI-Proben: Arkade-Karte auch in der Mess-Probe (siehe <see cref="KarteZeigen"/>).</summary>
    public const string ProbeSchalter = "--arkade-in-mess-probe";

    /// <summary>Kartenbild aus dem Spiel im Paket (<c>&lt;kennung&gt;/karte.png</c>, Spielbild quer); fehlt es, zeigt die Karte <see cref="ArkadeSpielEintrag.Symbol"/>.</summary>
    public const string KartenBildDatei = "karte.png";

    /// <summary>Pfad des Kartenbilds, wenn das Paket eins mitbringt, sonst null.</summary>
    public static string? KartenBild(string wurzel, ArkadeSpielEintrag spiel)
    {
        var pfad = Path.Combine(wurzel, spiel.Kennung, KartenBildDatei);
        return File.Exists(pfad) ? pfad : null;
    }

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
    public static bool PaketDa(string wurzel, ArkadeSpielEintrag spiel)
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
