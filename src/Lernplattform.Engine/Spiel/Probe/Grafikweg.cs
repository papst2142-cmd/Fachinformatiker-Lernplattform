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
public sealed record GrafikwegWahl(GrafikwegArt Weg, string Grund)
{
    /// <summary>Name des Wegs fuer den Bericht.</summary>
    public string Name => Weg == GrafikwegArt.Vulkan ? "Vulkan" : "OpenGL";

    /// <summary>Zeile im Bericht (spiel_bilder.log, „Bericht senden“), auf allen Geraeten: „Grafikweg: OpenGL (Grund: …)“.</summary>
    public string Zeile => "Grafikweg: " + Name + " (Grund: " + Grund + ")";
}

/// <summary>
/// Weisung P12-679 (Nico 05.12.2026 22:45 MEZ, Teil des Vulkan-Patches G4b): automatische Wahl Vulkan/OpenGL auf allen Systemen,
/// auch am Mac. Die Vulkan-Probe entscheidet, Rueckfall ist immer OpenGL (nie Absturz, das Spiel startet immer). Nur am Mac
/// (kein echtes Apple-Silicon-Testgeraet) gilt zusaetzlich: Vulkan nur, wenn Vulkan gemessen nicht langsamer ist als OpenGL
/// (gleiche Szene). Der Notschalter <see cref="MacNotschalter"/> erzwingt am Mac OpenGL. Die Probe abzuschalten ist keine
/// Loesung (Lehre P12-628): die Wahl liest nur ihr Ergebnis.
/// </summary>
public static class Grafikweg
{
    /// <summary>Notschalter am Mac: „1“ = immer OpenGL.</summary>
    public const string MacNotschalter = "LERNPLATTFORM_MAC_OPENGL";

    /// <summary>
    /// Ist das Zeichnen der Stadt ueber Vulkan eingebaut? Seit G4b (A 1.52.0) ja: die Automatik waehlt Vulkan, wenn die Probe es
    /// erlaubt (am Mac zusaetzlich der Vergleich). Der Zeichenweg (<see cref="Zeichenweg"/>) prueft danach Optionen, Notschalter,
    /// Fehler und Absturz-Merker.
    /// </summary>
    public static bool ZeichnenEingebaut => true;

    /// <summary>Anfang der Ergebniszeile der Vulkan-Probe (<c>VulkanMessung.Text</c>).</summary>
    private const string ProbeKopf = "Vulkan-Probe: ";

    /// <summary>
    /// Die Wahl. <paramref name="probe"/> = Zeilen der Vulkan-Probe (leer = noch kein Ergebnis); es zaehlt nur die erste Zeile
    /// „Vulkan-Probe: ja|nein (…)“ (am Mac zaehlt ein „ja“ erst des schonenden zweiten Versuchs nicht: der braucht andere
    /// Treiber-Einstellungen als das Spiel). <paramref name="vergleich"/> = gemessene Zeit je Bild in ms (Vulkan, OpenGL) in
    /// derselben Szene; null = noch nicht gemessen. Nur am Mac noetig.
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
        if (!mac)
        {
            return new(GrafikwegArt.Vulkan, "Vulkan-Probe ja");
        }
        if (vergleich is not { } v || !double.IsFinite(v.VulkanMs) || !double.IsFinite(v.OpenGlMs) || v.VulkanMs <= 0 || v.OpenGlMs <= 0)
        {
            return new(GrafikwegArt.OpenGl, "Mac: Vulkan-Probe ja, Vergleich mit OpenGL noch nicht gemessen");
        }
        var zahlen = Ms(v.VulkanMs) + " gegen OpenGL " + Ms(v.OpenGlMs);
        return v.VulkanMs > v.OpenGlMs
            ? new(GrafikwegArt.OpenGl, "Mac: Vulkan-Probe ja, aber Vulkan langsamer (Vulkan " + zahlen + ")")
            : new(GrafikwegArt.Vulkan, "Mac: Vulkan-Probe ja und nicht langsamer (Vulkan " + zahlen + ")");
    }

    private static string Ms(double ms) => ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
}
