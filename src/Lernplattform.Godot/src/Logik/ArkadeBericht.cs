using System.Globalization;
using System.Text;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.GodotTeil;

/// <summary>Ein Spiel der Arkade-Liste, wie es im Arkade-Bericht steht.</summary>
/// <param name="Paket">Befund der Paket-Pruefung in Klartext (Status, Stand, Pruefsumme kurz, Grund).</param>
public sealed record ArkadeBerichtSpiel(string Kennung, string Titel, string Paket);

/// <summary>
/// A 1.68.4 (Weisung EE-W56e, Nico 30.12.2026 21:45/21:48/21:49): eigener Fehlerbericht NUR fuer die Arkade-Spiele, getrennt vom Bericht
/// der Lern-App und des Spiels. Inhalt: Zeit, App-Version, Geraet und Grafik, je Spiel Paket-Befund, Starts, erkannte Abstuerze, letzter
/// Startfehler und die letzten Zeilen des Spielprotokolls, dazu die Arkade-Zeilen aus Godots Protokoll (dieser und der letzte Lauf).
/// KEINE Lerndaten; Benutzerpfade werden wie im heutigen Bericht ersetzt (<see cref="Datenschutz.PfadeAnonymisieren"/>).
/// Versand ueber dieselbe befristete Strecke (<c>BerichtVersand.Ablegen</c>) mit eigenem Dateinamen <see cref="DateiName"/>.
/// </summary>
public static class ArkadeBericht
{
    // Nutzertexte (Stoppgrenze "neue Nutzertexte mit Verhaltenszusage": in Meldung EE-37a woertlich, Chat liest vor dem Merge)
    public const string KnopfApp = "Bericht senden (Lern-App und Spiel)";
    public const string Knopf = "Bericht senden (Arkade-Spiele)";
    public const string Hinweis = "„Bericht senden (Arkade-Spiele)“ schickt nur Angaben zu den Arkade-Spielen (Starts, Abstürze, "
        + "Protokoll der Spiele, Gerät) an den Herausgeber, ohne deinen Lernstand. Es wird nur gesendet, wenn du den Knopf drückst.";
    public const string RueckfrageTitel = "Bericht senden (Arkade-Spiele)";
    public const string Rueckfrage = "Ein Bericht über die Arkade-Spiele wird an den Herausgeber der Lernplattform gesendet und dort in "
        + "einem nicht öffentlichen Speicher abgelegt. Er enthält je Spiel die Zahl der Starts und Abstürze, die letzten Zeilen des "
        + "Spielprotokolls und Angaben zum Gerät, aber keine Passwörter, nicht deinen Benutzernamen in Pfaden und nicht deinen Lernstand. "
        + "Jetzt senden?";
    public const string AbsturzTitel = "Arkade";
    /// <summary>{0} = Titel des Spiels.</summary>
    public const string AbsturzFrage = "Letztes Mal ist {0} abgestürzt. Arkade-Bericht senden?";
    public const string Spaeter = "Später";

    /// <summary>Hoechstens so viele Zeilen je Spielprotokoll und je Godot-Protokoll im Bericht.</summary>
    public const int Zeilen = 40;

    /// <summary>berichte/&lt;JJJJ-MM-TT&gt;_&lt;HHMMSS&gt;_Arkade_&lt;PC|Tablet|Handy&gt;_&lt;Version&gt;.md, ab nummer 2 mit "_nummer".</summary>
    public static string DateiName(DateTime zeit, string geraet, string version, int nummer = 1) =>
        "berichte/" + zeit.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + "_Arkade_" + Sicher(geraet) + "_" + Sicher(version)
        + (nummer > 1 ? "_" + nummer.ToString(CultureInfo.InvariantCulture) : "") + ".md";

    /// <summary>Godot-Protokollzeilen, die zur Arkade gehoeren (Spielzeilen, Lader, Startfehler, Fehler waehrend eines Spiels).</summary>
    public static bool ArkadeZeile(string zeile) =>
        zeile.Contains("arkade", StringComparison.OrdinalIgnoreCase) || zeile.StartsWith("ERROR", StringComparison.Ordinal)
        || zeile.Contains("SCRIPT ERROR", StringComparison.Ordinal) || zeile.Contains("Exception", StringComparison.Ordinal);

    /// <summary>Den Bericht bauen (Markdown, Pfade anonymisiert).</summary>
    public static string Bauen(DateTime zeit, string version, string geraet, IEnumerable<string> geraetZeilen, IReadOnlyList<ArkadeBerichtSpiel> spiele,
        ArkadeLaufbuch laufbuch, string? letzterStartfehler, IReadOnlyList<(string Name, IReadOnlyList<string> Zeilen)> godotProtokolle,
        IReadOnlyDictionary<string, string>? umgebung = null, string? heim = null)
    {
        var t = new StringBuilder();
        t.Append("# Arkade-Bericht\n\n");
        t.Append("Zeit: ").Append(zeit.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        t.Append("App-Version: ").Append(version).Append('\n');
        t.Append("Gerät: ").Append(geraet).Append('\n');
        foreach (var z in geraetZeilen)
        {
            t.Append(z).Append('\n');
        }
        t.Append("\n## Letzter erkannter Absturz\n\n").Append(laufbuch.LetzterAbsturz() ?? "keiner\n");
        t.Append("\n## Letzter Startfehler\n\n").Append(letzterStartfehler ?? "keiner").Append('\n');
        var buch = laufbuch.Lesen();
        t.Append("\n## Spiele\n");
        foreach (var s in spiele)
        {
            var e = buch.GetValueOrDefault(s.Kennung);
            t.Append("\n### ").Append(s.Titel).Append(" (").Append(s.Kennung).Append(")\n\n");
            t.Append("- Paket: ").Append(s.Paket).Append('\n');
            t.Append("- Starts: ").Append(e?.Starts ?? 0).Append(", erkannte Abstürze: ").Append(e?.Abstuerze ?? 0).Append('\n');
            t.Append("- Letzter Start: ").Append(e?.LetzterStart ?? "nie").Append(", letzter Absturz: ").Append(e?.LetzterAbsturz ?? "nie").Append('\n');
            var protokoll = laufbuch.ProtokollLesen(s.Kennung, Zeilen);
            t.Append("\nProtokoll des Spiels (letzte ").Append(protokoll.Count).Append(" Zeilen):\n\n```\n");
            foreach (var z in protokoll)
            {
                t.Append(z).Append('\n');
            }
            t.Append("```\n");
        }
        foreach (var (name, zeilen) in godotProtokolle)
        {
            var arkade = zeilen.Where(ArkadeZeile).ToList();
            arkade = arkade[Math.Max(0, arkade.Count - Zeilen)..];
            t.Append("\n## Godot-Protokoll ").Append(name).Append(" (Arkade-Zeilen, letzte ").Append(arkade.Count).Append(")\n\n```\n");
            foreach (var z in arkade)
            {
                t.Append(z).Append('\n');
            }
            t.Append("```\n");
        }
        return Datenschutz.PfadeAnonymisieren(t.ToString(), umgebung, heim);
    }

    private static string Sicher(string text) =>
        new([.. text.Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')]);
}
