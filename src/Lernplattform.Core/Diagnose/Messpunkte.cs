using System.Globalization;
using System.Text;
using Lernplattform.Core.Inhalte;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Phase 11 W3 (Weisung P11-21, Plan Phase 11 Abschnitt 3 "W3 Pruefstand"): Messpunkte, die das Programm selbst
/// aufschreibt, damit Nico sie beim Geraetetest ueber "Problem melden" mitschicken kann. Ohne Vorlage in Python.
/// Je Programmstart hoechstens einmal je Messpunkt (kalt, wie die strengen Messpunkte des Start-Tests):
/// Inhalte laden, erste Karte (Karteikarten), Fachrichtung wechseln (Nachladen bis die Sicht steht) und Spiel
/// betreten (bis zum ersten 3D-Bild). Die Datei <see cref="DateiName"/> im Datenordner haelt nur feste Namen,
/// Version, Zeitpunkt (Minuten) und Millisekunden, nie Inhalte des Lernstands (Regel A3); die Fachrichtung steht nur
/// als Kennung aus <see cref="Fachrichtungen.Werte"/>. Ueber <see cref="DateiMax"/> fallen die aeltesten Zeilen weg.
/// Schreiben darf nie scheitern und nie das Programm aufhalten.
/// </summary>
public static class Messpunkte
{
    public const string DateiName = "messpunkte.log";
    public const int DateiMax = 8 * 1024;

    /// <summary>
    /// Die Messpunkte (feste Namen; nichts anderes kommt in die Datei). Seit A 0.91.0 (Weisung P12-300, Nico 4a) dazu
    /// „Fachrichtungs-Paket einsetzen &lt;FR&gt;“ (Pruefen bis die Sicht steht, ohne Download).
    /// </summary>
    public enum Punkt
    {
        InhalteLaden,
        ErsteKarte,
        FachrichtungWechseln,
        SpielBetreten,
        FachrichtungsPaketEinsetzen,
    }

    /// <summary>Messpunkte mit Fachrichtung im Namen (je Fachrichtung einmal je Programmstart).</summary>
    public static bool MitFachrichtung(Punkt punkt) => punkt is Punkt.FachrichtungWechseln or Punkt.FachrichtungsPaketEinsetzen;

    /// <summary>Anzeigename je Messpunkt (Zeile in der Datei und im Problembericht).</summary>
    public static string Name(Punkt punkt) => punkt switch
    {
        Punkt.InhalteLaden => "Inhalte laden",
        Punkt.ErsteKarte => "Erste Karte",
        Punkt.FachrichtungWechseln => "Fachrichtung wechseln",
        Punkt.SpielBetreten => "Spiel betreten",
        Punkt.FachrichtungsPaketEinsetzen => "Fachrichtungs-Paket einsetzen",
        _ => throw new ArgumentOutOfRangeException(nameof(punkt)),
    };

    /// <summary>
    /// Sammelliste 491 (Weisungen P12-515/516, P12-548 Punkt 1): Teilzeiten des Messpunkts „Spiel betreten“ fuer den Kopf von
    /// spiel_bilder.log, je in ms ab „Seite gebaut“ (null = noch nicht geschehen). Seit A 1.41.0 endet der Messpunkt am ersten
    /// Stadt-Bild nach dem Spielstand (nicht am Himmel-Bild des Vorladens) und die Zeile nennt jeden Schritt des Blocks im
    /// Oberflaechen-Faden sowie das groesste Stueck dort.
    /// </summary>
    public sealed record BetretenZeiten
    {
        public double? AmFenster { get; init; }
        public double? GlBeginn { get; init; }
        public double? GlMs { get; init; }
        public double? Geladen { get; init; }
        public double? TafelGebaut { get; init; }
        public double? Einsetzen { get; init; }
        public double? Eingesetzt { get; init; }
        public double? Gezeigt { get; init; }
        public double? Angeordnet { get; init; }
        public double? VorladenBeginn { get; init; }
        public double? VorladenFertig { get; init; }
        public double ErstesBild { get; init; }
        public double? GroesstesStueckMs { get; init; }
        public double? GroesstesStueckAb { get; init; }

        /// <summary>
        /// Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 1/8): Abschnitt des Ablaufs, der beim groessten Stueck lief (z. B.
        /// „Ortsliste“), null = keiner markiert (Zeichnen, Anordnen oder Arbeit des Systems).
        /// </summary>
        public string? GroesstesStueckIn { get; init; }
        public string? Systemwerte { get; init; }

        /// <summary>Seite vor dem ersten Stadt-Bild verlassen (ms ab Seite gebaut): dann gilt der Wert nicht als Messpunkt.</summary>
        public double? Verlassen { get; init; }
    }

    /// <summary>
    /// Die Zeile, z. B. „Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster 12, OpenGL-Start 40 bis 261 (Shader und
    /// Grundnetze 221), Spielstand geladen 900, Tafel gebaut 930, Einsetzen 930 bis 970, Tafel gezeigt 990, erste Anordnung 1010,
    /// Vorladen 970 bis 1300, erstes Stadt-Bild 1320; groesstes Stueck im Oberflaechen-Faden 45 ms ab 950“, auf Android dahinter
    /// die Werte des Systems (ausgelassene Takte). Fehlt ein Teil, steht „?“ bzw. „nein“ statt einer erfundenen Zahl.
    /// </summary>
    public static string BetretenTeile(BetretenZeiten z)
    {
        static string W(double? ms) => ms is { } m && double.IsFinite(m) && m >= 0 ? Math.Round(m).ToString("0", CultureInfo.InvariantCulture) : "?";
        var text = new StringBuilder("Spiel betreten in Teilen (ms ab Seite gebaut): am Fenster ").Append(W(z.AmFenster))
            .Append(", OpenGL-Start ").Append(W(z.GlBeginn)).Append(" bis ").Append(z.GlBeginn is { } b && z.GlMs is { } g ? W(b + g) : "?")
            .Append(" (Shader und Grundnetze ").Append(W(z.GlMs)).Append(')')
            .Append(", Spielstand geladen ").Append(z.Geladen is null ? "noch nicht" : W(z.Geladen))
            .Append(", Tafel gebaut ").Append(z.TafelGebaut is null ? "nein" : W(z.TafelGebaut))
            .Append(", Einsetzen ").Append(W(z.Einsetzen)).Append(" bis ").Append(W(z.Eingesetzt))
            .Append(", Tafel gezeigt ").Append(z.Gezeigt is null ? "nein" : W(z.Gezeigt))
            .Append(", erste Anordnung ").Append(z.Angeordnet is null ? "nein" : W(z.Angeordnet))
            .Append(", Vorladen ").Append(W(z.VorladenBeginn)).Append(" bis ").Append(W(z.VorladenFertig))
            .Append(", erstes Stadt-Bild ").Append(W(z.ErstesBild))
            .Append("; groesstes Stueck im Oberflaechen-Faden ").Append(W(z.GroesstesStueckMs)).Append(" ms ab ").Append(W(z.GroesstesStueckAb));
        if (z.GroesstesStueckMs is > 0)
        {
            text.Append(" (").Append(z.GroesstesStueckIn is { Length: > 0 } abschnitt ? "in " + abschnitt : "ohne Abschnitt").Append(')');
        }
        if (z.Verlassen is { } verlassen)
        {
            text.Append("; Seite vor dem Stadt-Bild verlassen bei ").Append(W(verlassen)).Append(" (kein Messpunkt)");
        }
        if (z.Systemwerte is { Length: > 0 } werte)
        {
            text.Append("; ").Append(werte);
        }
        return text.ToString();
    }

    private static readonly object Sperre = new();
    private static readonly HashSet<string> Geschrieben = new(StringComparer.Ordinal);

    /// <summary>
    /// Eine Zeile, z. B. "03.11.2026 12:40 · A 0.35.0 · Fachrichtung wechseln ae: 312 ms". Eine unbekannte
    /// Fachrichtung steht als "?", ein ungueltiger Wert (negativ, NaN, unendlich) als "?" ms.
    /// </summary>
    public static string Zeile(DateTime jetzt, string version, Punkt punkt, double ms, string? fachrichtung = null)
    {
        var inv = CultureInfo.InvariantCulture;
        var name = Name(punkt);
        if (MitFachrichtung(punkt))
        {
            name += " " + (fachrichtung is not null && Fachrichtungen.Werte.Contains(fachrichtung) ? fachrichtung : "?");
        }
        var wert = double.IsFinite(ms) && ms >= 0 ? ms.ToString("F0", inv) : "?";
        return jetzt.ToString("dd.MM.yyyy HH:mm", inv) + " · " + VersionText(version) + " · " + name + ": " + wert + " ms";
    }

    // nur Zeichen einer Versionsanzeige (A 0.35.0), damit nie etwas anderes in die Datei kommt
    private static string VersionText(string version)
    {
        var text = new string(version.Where(z => char.IsAsciiLetterOrDigit(z) || z is '.' or ' ' or '-').Take(32).ToArray()).Trim();
        return text.Length > 0 ? text : "?";
    }

    /// <summary>
    /// Haengt die Zeile an <see cref="DateiName"/> im Ordner an, je Programmstart (Prozess) nur einmal je Messpunkt
    /// (bei Fachrichtung wechseln einmal je Fachrichtung). Rueckgabe true = geschrieben. Fehler werden geschluckt.
    /// </summary>
    public static bool Notieren(string ordner, DateTime jetzt, string version, Punkt punkt, double ms, string? fachrichtung = null)
    {
        var schluessel = MitFachrichtung(punkt) ? Name(punkt) + " " + fachrichtung : Name(punkt);
        lock (Sperre)
        {
            if (!Geschrieben.Add(schluessel))
            {
                return false;
            }
            try
            {
                Anhaengen(Path.Combine(ordner, DateiName), Zeile(jetzt, version, punkt, ms, fachrichtung));
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }
    }

    /// <summary>Nur Tests: vergessen, welche Messpunkte in diesem Prozess schon geschrieben sind.</summary>
    public static void VergessenFuerTests()
    {
        lock (Sperre)
        {
            Geschrieben.Clear();
        }
    }

    /// <summary>Haengt eine Zeile an; ueber <see cref="DateiMax"/> Bytes fallen die aeltesten ganzen Zeilen weg.</summary>
    public static void Anhaengen(string pfad, string zeile)
    {
        var utf8 = new UTF8Encoding(false);
        string bisher;
        try
        {
            // Windows: lesen mit FileShare.ReadWrite | Delete (die Datei kann gerade ein Problembericht lesen)
            using var lesen = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var leser = new StreamReader(lesen, utf8);
            bisher = leser.ReadToEnd();
        }
        catch (FileNotFoundException)
        {
            bisher = "";
        }
        catch (DirectoryNotFoundException)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pfad))!);
            bisher = "";
        }
        var zeilen = bisher.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(z => z.TrimEnd('\r')).ToList();
        zeilen.Add(zeile);
        while (zeilen.Count > 1 && utf8.GetByteCount(string.Join("\n", zeilen) + "\n") > DateiMax)
        {
            zeilen.RemoveAt(0);
        }
        File.WriteAllText(pfad, string.Join("\n", zeilen) + "\n", utf8);
    }
}
