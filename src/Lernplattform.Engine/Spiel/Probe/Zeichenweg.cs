using System.Globalization;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Wahl in den Optionen „Zeichenweg“ (Weisung P12-636 2a, Texte P12-637).</summary>
public enum ZeichenwegOption
{
    /// <summary>Automatisch (empfohlen): Vulkan, wenn das Geraet es sicher beherrscht, sonst OpenGL.</summary>
    Automatisch,

    /// <summary>Immer OpenGL (von Nutzer gewaehlt).</summary>
    OpenGl,
}

/// <summary>Ergebnis der Wahl fuer das naechste Betreten des Spiels.</summary>
/// <param name="Vulkan">Mit Vulkan zeichnen?</param>
/// <param name="Grund">Grund fuer OpenGL (bei Vulkan: Grund der Automatik).</param>
/// <param name="Zurzeit">Zeile „Zurzeit: …“ in den Optionen.</param>
/// <param name="Prozessor">Vulkan auch auf einem Prozessor-Geraet (lavapipe) erlauben (nur Test-Schalter).</param>
public sealed record ZeichenwegWahl(bool Vulkan, string Grund, string Zurzeit, bool Prozessor = false);

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, P12-636 2a, P12-679): wie das Spiel die 3D-Stadt zeichnet. Die Reihenfolge ist fest:
/// Notschalter <see cref="Notschalter"/>=aus, Wahl „OpenGL“ in den Optionen, ein Vulkan-Fehler in dieser Sitzung, ein Absturz beim
/// letzten Vulkan-Start (Merker), dann die Automatik (<see cref="Grafikweg.Waehlen"/>: Vulkan-Probe, am Mac der Vergleich). Jede
/// Wahl von OpenGL nennt ihren Grund (Bericht-Zeile <see cref="Zeile"/>). Vulkan wird nie abgeschaltet, um ein Rot zu umgehen
/// (Weisung P12-636): ohne Grafikchip (CI) waehlt die Automatik OpenGL nur, weil die Probe dort „nein“ sagt oder das Geraet ein
/// Prozessor ist; der Test-Schalter <see cref="Notschalter"/>=an zeichnet auch dort mit Vulkan (Pixelvergleich, Gegenproben).
/// </summary>
public static class Zeichenweg
{
    /// <summary>Notschalter: „aus“ = immer OpenGL; „an“ = Vulkan ohne Probe, auch auf dem Prozessor (nur fuer Tests und Start-Test).</summary>
    public const string Notschalter = "LERNPLATTFORM_VULKAN";

    /// <summary>Merker im Datenordner: steht vor dem ersten Vulkan-Bild und bleibt bis zum <see cref="BilderBisSicher"/>. Bild.</summary>
    public const string MerkerDatei = "vulkan_start.txt";

    /// <summary>So viele Bilder muessen gelingen, bis der Merker wieder weg ist.</summary>
    public const int BilderBisSicher = 120;

    /// <summary>Merker in den Einstellungen: „automatisch“ (Vorgabe, fehlt) oder „opengl“.</summary>
    public const string Schluessel = "zeichenweg";

    /// <summary>Wahl in den Optionen lesen (fehlt oder unbekannt = Automatisch).</summary>
    public static ZeichenwegOption OptionLesen(JsonObject werte) =>
        werte[Schluessel] is JsonValue v && v.TryGetValue<string>(out var s) && s == "opengl" ? ZeichenwegOption.OpenGl : ZeichenwegOption.Automatisch;

    /// <summary>Wahl schreiben (nur ueber <c>Einstellungen.Aendern</c>); Automatisch entfernt den Merker (Vorgabe).</summary>
    public static void OptionWert(JsonObject werte, ZeichenwegOption option)
    {
        if (option == ZeichenwegOption.OpenGl)
        {
            werte[Schluessel] = "opengl";
        }
        else
        {
            werte.Remove(Schluessel);
        }
    }

    /// <summary>Wahl fuer das naechste Betreten des Spiels.</summary>
    /// <param name="option">Wahl in den Optionen.</param>
    /// <param name="schalter">Wert von <see cref="Notschalter"/> (null = nicht gesetzt).</param>
    /// <param name="sitzungsFehler">Vulkan-Fehler in dieser Sitzung (null = keiner).</param>
    /// <param name="merker">Inhalt des Absturz-Merkers (null = keiner).</param>
    /// <param name="automatik">Wahl der Automatik (Probe, Mac-Vergleich).</param>
    public static ZeichenwegWahl Waehlen(ZeichenwegOption option, string? schalter, string? sitzungsFehler, string? merker, GrafikwegWahl automatik)
    {
        if (string.Equals(schalter, "aus", StringComparison.OrdinalIgnoreCase))
        {
            return new(false, "Notschalter " + Notschalter + "=aus", ZurzeitOpenGlFehler);
        }
        if (option == ZeichenwegOption.OpenGl)
        {
            return new(false, "in den Optionen gewaehlt", ZurzeitOpenGlGewaehlt);
        }
        if (sitzungsFehler is not null)
        {
            return new(false, "Vulkan-Fehler: " + sitzungsFehler, ZurzeitOpenGlFehler);
        }
        if (merker is not null)
        {
            return new(false, "Absturz beim letzten Start mit Vulkan (" + merker.Trim() + ")", ZurzeitOpenGlFehler);
        }
        if (string.Equals(schalter, "an", StringComparison.OrdinalIgnoreCase))
        {
            return new(true, "Test-Schalter " + Notschalter + "=an", ZurzeitVulkan, Prozessor: true);
        }
        return automatik.Weg == GrafikwegArt.Vulkan
            ? new(true, automatik.Grund, ZurzeitVulkan)
            : new(false, automatik.Grund, automatik.VulkanLangsamer ? ZurzeitOpenGlLangsamer : ZurzeitOpenGlAutomatik);
    }

    /// <summary>Zeile im Bericht: „Zeichenweg: Vulkan (Geraet)“ oder „Zeichenweg: OpenGL (Grund)“.</summary>
    public static string Zeile(bool vulkan, string text) => "Zeichenweg: " + (vulkan ? "Vulkan" : "OpenGL") + " (" + text + ")";

    /// <summary>Texte der Optionen (Weisung P12-636 Bild-Entwurf, P12-637 woertlich).</summary>
    public const string Titel = "Zeichenweg";

    public const string NameAutomatisch = "Automatisch (empfohlen)";

    public const string NameOpenGl = "OpenGL";

    public const string Einleitung =
        "So zeichnet das Spiel die 3D-Stadt. Die Stadt sieht bei beiden Wegen gleich aus. Eine Änderung gilt ab dem nächsten Betreten des Spiels.";

    public const string TextAutomatisch =
        "Nutzt Vulkan, wenn dein Gerät es sicher beherrscht. Vulkan ist neuer und schont Akku und Wärme, das Bild bleibt gleich. Sonst wird OpenGL genutzt.";

    public const string TextOpenGl =
        "Läuft auf fast allen Geräten, auch auf älteren und schwächeren. Wähle es, wenn mit „Automatisch“ Fehler im Bild auftreten.";

    public const string ZurzeitVulkan = "Zurzeit: Vulkan";

    public const string ZurzeitOpenGlGewaehlt = "Zurzeit: OpenGL (von dir gewählt)";

    public const string ZurzeitOpenGlFehler = "Zurzeit: OpenGL, weil Vulkan auf diesem Gerät einen Fehler hatte. Der Problembericht nennt den Grund.";

    /// <summary>Automatik waehlt OpenGL (Probe nein, falsch oder noch ohne Ergebnis, Vergleich noch nicht gemessen): kein Fehler, Grund im Bericht.</summary>
    public const string ZurzeitOpenGlAutomatik = "Zurzeit: OpenGL, weil Vulkan auf diesem Gerät nicht sicher ist. Der Problembericht nennt den Grund.";

    /// <summary>
    /// A 1.53.2 (Weisung P12-704 Punkt 2, Nico 07.12.2026 10:40 MEZ): Automatik waehlt OpenGL, weil Vulkan gemessen langsamer ist
    /// (Vergleich Vulkan/OpenGL). Kein Fehler; „nicht sicher“ bleibt fuer Probe nein, falsch oder noch ohne Ergebnis.
    /// </summary>
    public const string ZurzeitOpenGlLangsamer = "Zurzeit: OpenGL, weil Vulkan auf diesem Gerät langsamer ist.";

    // ---- Vergleich Vulkan/OpenGL (Weisung P12-679 am Mac, seit A 1.53.1 Weisung P12-702 auf allen Geraeten) ------------------

    /// <summary>Datei im Datenordner mit den gemessenen Zeiten je Bild (je Version).</summary>
    public const string VergleichDatei = "zeichenweg_vergleich.txt";

    /// <summary>So viele gezeichnete Bilder im Spiel ergeben einen Messwert (Mittel der mittleren Haelfte).</summary>
    public const int VergleichBilder = 600;

    /// <summary>Gelesene Zeiten (Vulkan, OpenGL) einer Version; fehlende sind null.</summary>
    public static (double? VulkanMs, double? OpenGlMs) VergleichLesen(IReadOnlyList<string> zeilen, string version)
    {
        if (zeilen.Count == 0 || zeilen[0] != "Version " + version)
        {
            return (null, null);
        }
        double? v = null, o = null;
        foreach (var z in zeilen.Skip(1))
        {
            var teile = z.Split(' ');
            if (teile.Length == 2 && double.TryParse(teile[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) && double.IsFinite(ms) && ms > 0)
            {
                if (teile[0] == "vulkan")
                {
                    v = ms;
                }
                else if (teile[0] == "opengl")
                {
                    o = ms;
                }
            }
        }
        return (v, o);
    }

    /// <summary>Zeilen der Datei nach einer neuen Messung.</summary>
    public static string[] VergleichSchreiben(string version, double? vulkanMs, double? openGlMs)
    {
        var liste = new List<string> { "Version " + version };
        if (vulkanMs is { } v)
        {
            liste.Add("vulkan " + v.ToString("0.000", CultureInfo.InvariantCulture));
        }
        if (openGlMs is { } o)
        {
            liste.Add("opengl " + o.ToString("0.000", CultureInfo.InvariantCulture));
        }
        return [.. liste];
    }

    /// <summary>
    /// Messwert aus den Zeiten je Bild: Mittel ueber ALLE Bilder ohne das langsamste Hundertstel (einzelne Ausreisser wie Nachladen);
    /// das ist die ganze Bildzeit, die man sieht (1000 / Messwert = Bilder je Sekunde). null bei zu wenig Bildern.
    /// A 1.53.2 (Weisung P12-710, Nicos S24 mit A 1.53.1): bis A 1.53.1 das Mittel der mittleren Haelfte. Das liess das langsamste
    /// Viertel weg und damit genau die langen Bilder des Vulkan-Zeichenwegs (gemessen 9,8 ms, gesehen 57-70 Bilder/s).
    /// </summary>
    public static double? Messwert(IReadOnlyList<double> ms)
    {
        if (ms.Count < VergleichBilder)
        {
            return null;
        }
        var s = ms.Where(double.IsFinite).Order().ToArray();
        if (s.Length < VergleichBilder)
        {
            return null;
        }
        return s[..(s.Length - s.Length / AusreisserTeil)].Average();
    }

    /// <summary>Das langsamste 1/AusreisserTeil der Bilder zaehlt nicht (Nachladen, Speicherbereinigung).</summary>
    public const int AusreisserTeil = 100;

    /// <summary>
    /// A 1.53.2 (Weisung P12-710): ist Vulkan gerade fertig gemessen und langsamer als OpenGL, wechselt die Flaeche sofort auf
    /// OpenGL (nicht erst beim naechsten Betreten; Nicos S24 blieb in A 1.53.1 die ganze Sitzung auf dem langsamen Vulkan-Weg).
    /// </summary>
    public static bool SofortAufOpenGl(bool vulkanGemessen, double? vulkanMs, double? openGlMs) =>
        vulkanGemessen && vulkanMs is { } v && openGlMs is { } o && v > o;

    /// <summary>Bilder je Sekunde zu einer Bildzeit (fuer Bericht und Zeile, gerundet).</summary>
    public static string BilderJeSekunde(double ms) =>
        (ms > 0 ? Math.Round(1000 / ms) : 0).ToString("0", CultureInfo.InvariantCulture) + " Bilder/s";

    /// <summary>
    /// Weisung P12-679 (Mac), seit A 1.53.1 (Weisung P12-702) auf allen Geraeten: solange ein Messwert fehlt, misst das Spiel ihn
    /// (erst OpenGL, dann einmal Vulkan); danach entscheidet der Vergleich. Rueckgabe: Wert fuer <see cref="Grafikweg.Waehlen"/> und
    /// ob dieses Betreten zum Messen mit Vulkan zeichnet.
    /// </summary>
    public static ((double VulkanMs, double OpenGlMs)? Vergleich, bool VulkanMessen) Vergleich((double? VulkanMs, double? OpenGlMs) gelesen) =>
        gelesen switch
        {
            ({ } v, { } o) => ((v, o), false),
            (null, { }) => (null, true),
            _ => (null, false),
        };

    /// <summary>Zusatz fuer den Bericht, solange der Vergleich unvollstaendig ist (beide Zeiten, soweit gemessen).</summary>
    public static string VergleichStand((double? VulkanMs, double? OpenGlMs) gelesen) =>
        "gemessen: Vulkan " + (gelesen.VulkanMs is { } v ? v.ToString("0.0", CultureInfo.InvariantCulture) + " ms" : "noch nicht")
        + ", OpenGL " + (gelesen.OpenGlMs is { } o ? o.ToString("0.0", CultureInfo.InvariantCulture) + " ms" : "noch nicht");
}
