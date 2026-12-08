using System.Globalization;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Der Weg, auf dem das Spiel die Stadt zeichnet.</summary>
public enum GrafikwegArt
{
    /// <summary>OpenGL (heute ueberall; Rueckfall, wenn Vulkan nicht sicher ist).</summary>
    OpenGl,

    /// <summary>Vulkan (nur, wenn die Probe es erlaubt und das Zeichnen ueber Vulkan eingebaut ist).</summary>
    Vulkan,
}

/// <summary>Gewaehlter Grafikweg und der Grund dafuer (steht im Bericht).</summary>
public sealed record GrafikwegWahl(GrafikwegArt Weg, string Grund, bool VulkanLangsamer = false)
{
    /// <summary>Name des Wegs fuer den Bericht.</summary>
    public string Name => Weg == GrafikwegArt.Vulkan ? "Vulkan" : "OpenGL";

    /// <summary>Zeile im Bericht (spiel_bilder.log, „Bericht senden“), auf allen Geraeten: „Grafikweg: OpenGL (Grund: …)“.</summary>
    public string Zeile => "Grafikweg: " + Name + " (Grund: " + Grund + ")";
}

/// <summary>
/// Weisung P12-679 (Nico 05.12.2026 22:45 MEZ, Teil des Vulkan-Patches G4b): automatische Wahl Vulkan/OpenGL auf allen Systemen.
/// Die Vulkan-Probe entscheidet, Rueckfall ist immer OpenGL (nie Absturz, das Spiel startet immer). Seit A 1.53.1 (Weisung P12-702/703,
/// Nicos S24 Ultra: mit Vulkan 57-66 statt 107-120 Bilder/s) gilt auf ALLEN Geraeten, was vorher nur am Mac galt: Vulkan nur, wenn
/// Vulkan gemessen nicht langsamer ist als OpenGL (Zeit je Bild, je Version gemerkt), sonst OpenGL. Der Notschalter
/// <see cref="MacNotschalter"/> erzwingt am Mac OpenGL. Die Probe abzuschalten ist keine Loesung (Lehre P12-628): die Wahl liest
/// nur ihr Ergebnis.
/// </summary>
public static class Grafikweg
{
    /// <summary>Notschalter am Mac: „1“ = immer OpenGL.</summary>
    public const string MacNotschalter = "LERNPLATTFORM_MAC_OPENGL";

    /// <summary>
    /// Weisung B-08 Punkt 3 (Lenovo-Bericht A 1.53.1, 07.12.2026): ist in den Optionen OpenGL gewaehlt, misst das Spiel Vulkan nie;
    /// die Zeile „Grafikweg“ sagte trotzdem „Vulkan wird jetzt gemessen“. Seitdem steht der Grund dabei.
    /// </summary>
    public const string RuhtWeilOpenGl = "Automatik ruht: in den Optionen ist OpenGL gewählt, darum wird Vulkan nicht gemessen";

    /// <summary>Wahl der Automatik fuer den Bericht; mit <paramref name="openGlGewaehlt"/> kommt <see cref="RuhtWeilOpenGl"/> an den Grund.</summary>
    public static GrafikwegWahl MitOption(GrafikwegWahl automatik, bool openGlGewaehlt) =>
        openGlGewaehlt ? automatik with { Grund = automatik.Grund + "; " + RuhtWeilOpenGl } : automatik;

    /// <summary>
    /// Ist das Zeichnen der Stadt ueber Vulkan eingebaut? Seit G4b (A 1.52.0) ja: die Automatik waehlt Vulkan, wenn die Probe es
    /// erlaubt und der Vergleich mit OpenGL nicht langsamer ist (A 1.53.1). Der Zeichenweg (<see cref="Zeichenweg"/>) prueft danach Optionen, Notschalter,
    /// Fehler und Absturz-Merker.
    /// </summary>
    public static bool ZeichnenEingebaut => true;

    /// <summary>Anfang der Ergebniszeile der Vulkan-Probe (<c>VulkanMessung.Text</c>).</summary>
    private const string ProbeKopf = "Vulkan-Probe: ";

    /// <summary>
    /// Die Wahl. <paramref name="probe"/> = Zeilen der Vulkan-Probe (leer = noch kein Ergebnis); es zaehlt nur die erste Zeile
    /// „Vulkan-Probe: ja|nein (…)“ (am Mac zaehlt ein „ja“ erst des schonenden zweiten Versuchs nicht: der braucht andere
    /// Treiber-Einstellungen als das Spiel). <paramref name="vergleich"/> = gemessene Zeit je Bild in ms (Vulkan, OpenGL) in
    /// derselben Version; null = noch nicht gemessen (seit A 1.53.1 auf allen Geraeten noetig).
    /// </summary>
    public static GrafikwegWahl Waehlen(
        bool mac, bool notschalter, bool zeichnenEingebaut, IReadOnlyList<string> probe, (double VulkanMs, double OpenGlMs)? vergleich)
    {
        if (mac && notschalter)
        {
            return new(GrafikwegArt.OpenGl, "Notschalter " + MacNotschalter + "=1");
        }
        var zeile = probe.FirstOrDefault(z => z.StartsWith(ProbeKopf, StringComparison.Ordinal));
        if (zeile is null)
        {
            return new(GrafikwegArt.OpenGl, "Vulkan-Probe noch ohne Ergebnis");
        }
        if (!zeile.StartsWith(ProbeKopf + "ja", StringComparison.Ordinal))
        {
            return new(GrafikwegArt.OpenGl, zeile);
        }
        if (!zeichnenEingebaut)
        {
            return new(GrafikwegArt.OpenGl, "Vulkan-Probe ja, Zeichnen ueber Vulkan ist noch nicht eingebaut");
        }
        // A 1.53.1 (Weisung P12-702 Punkt 2): auf allen Geraeten erst der Vergleich (vorher nur am Mac)
        if (vergleich is not { } v || !double.IsFinite(v.VulkanMs) || !double.IsFinite(v.OpenGlMs) || v.VulkanMs <= 0 || v.OpenGlMs <= 0)
        {
            return new(GrafikwegArt.OpenGl, "Vulkan-Probe ja, Vergleich mit OpenGL noch nicht gemessen");
        }
        var zahlen = Ms(v.VulkanMs) + " gegen OpenGL " + Ms(v.OpenGlMs);
        return v.VulkanMs > v.OpenGlMs
            ? new(GrafikwegArt.OpenGl, "Vulkan-Probe ja, aber Vulkan langsamer (Vulkan " + zahlen + ")", VulkanLangsamer: true)
            : new(GrafikwegArt.Vulkan, "Vulkan-Probe ja und nicht langsamer (Vulkan " + zahlen + ")");
    }

    // A 1.53.2 (Weisung P12-710 Punkt 5): zu jeder Bildzeit die Bilder je Sekunde, damit der Bericht den Erfolg direkt zeigt
    private static string Ms(double ms) => ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms = " + Zeichenweg.BilderJeSekunde(ms);
}
