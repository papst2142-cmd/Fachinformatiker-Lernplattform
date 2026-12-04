using System.Globalization;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.51.0 (Weisung P12-628, MacBook A 1.50.0: macOS-Absturzmeldung durch die Vulkan-Probe, Rueckgabe 134, und Ruckeln
/// ab 12 s im Spiel): die Regeln, wann und wo die Vulkan-Probe (Programm: <c>Lernplattform.Spiel.VulkanMessung</c>) laeuft und
/// was der Bericht dann sagt. Nur Messung, nichts davon ist zu sehen.
/// </summary>
public static class VulkanRegeln
{
    /// <summary>
    /// Welche eigenen Prozesse die Probe startet: ueberall die Probe (auch am Mac, Nico 04.12.2026 07:12 MEZ: „Der Vulkan Test soll
    /// am Mac gemacht werden“), die Fenster-Probe nur unter Windows/Linux (<paramref name="fenster"/>).
    /// </summary>
    public static IReadOnlyList<string> Plan(bool fenster) => fenster ? ["Vulkan-Probe", "Vulkan-Fenster"] : ["Vulkan-Probe"];

    /// <summary>
    /// Zweiter Versuch am Mac, wenn der erste Probe-Prozess abstuerzte (Weisung P12-632: MacBookPro13,2, Intel Iris 550, macOS 15
    /// ueber OpenCore Legacy Patcher mit aelterem Metal-Treiber): MoltenVK schaltet dann alle neueren Metal-Wege ab, die ein
    /// aelterer Treiber nicht kennen kann (Argument-Puffer, Metal-Heaps, gleichzeitiges Uebersetzen, private Metal-Schnittstellen),
    /// schickt Befehle der Reihe nach ab und schreibt Warnungen und Fehler in die Fehlerausgabe (fuer den Bericht).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Schonend = new Dictionary<string, string>
    {
        ["MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS"] = "0",
        ["MVK_CONFIG_USE_MTLHEAP"] = "0",
        ["MVK_CONFIG_SHOULD_MAXIMIZE_CONCURRENT_COMPILATION"] = "0",
        ["MVK_CONFIG_USE_METAL_PRIVATE_API"] = "0",
        ["MVK_CONFIG_SYNCHRONOUS_QUEUE_SUBMITS"] = "1",
        ["MVK_CONFIG_LOG_LEVEL"] = "2",
    };

    /// <summary>Titel des zweiten Versuchs (<see cref="Schonend"/>).</summary>
    public const string SchonendTitel = "Vulkan-Probe schonend";

    /// <summary>Braucht es den zweiten Versuch? Nur am Mac und nur, wenn der erste Prozess ohne Ergebnis endete (Absturz).</summary>
    public static bool ZweiterVersuch(bool mac, string erstes) =>
        mac && erstes.Contains("eigener Prozess ohne Ergebnis beendet", StringComparison.Ordinal);

    /// <summary>So lange nach dem Verlassen des Spiels wartet die Probe noch (Aufraeumen, Lernteil baut auf).</summary>
    public static readonly TimeSpan Ruhe = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Darf die Probe starten? Nie bei offenem Spiel (Betreten, Hochladen der Texturen, erstes Bild, Spielen) und erst
    /// <see cref="Ruhe"/> nach dem Verlassen (<paramref name="ruhigAb"/> und <paramref name="jetzt"/> in Stopwatch-Schritten).
    /// </summary>
    public static bool Darf(bool spielOffen, long ruhigAb, long jetzt) => !spielOffen && jetzt >= ruhigAb;

    /// <summary>
    /// Berichtszeile, wenn der eigene Prozess ohne Ergebnisdatei endet: ehrlich mit Rueckgabe, dem letzten erreichten Schritt der
    /// Probe (<paramref name="schritt"/>, leer = unbekannt) und der letzten Fehlerzeile des Prozesses (<paramref name="fehlertext"/>).
    /// Rueckgabe 6 = Absturz, den der Absturz-Fang ohne Systemmeldung beendet hat; 134 = Absturz ohne Fang (A 1.50.0).
    /// </summary>
    public static string OhneErgebnis(string titel, int rueckgabe, string schritt = "", string fehlertext = "")
    {
        var art = rueckgabe == 6 ? "Absturz im Treiber, ohne Systemmeldung abgefangen" : "vermutlich Absturz im Treiber";
        var sb = new System.Text.StringBuilder();
        sb.Append(titel).Append(": nein (eigener Prozess ohne Ergebnis beendet, Rueckgabe ")
            .Append(rueckgabe.ToString(CultureInfo.InvariantCulture)).Append("; ").Append(art);
        if (schritt.Length > 0)
        {
            sb.Append("; letzter Schritt: ").Append(schritt);
        }
        sb.Append(")\n");
        if (fehlertext.Length > 0)
        {
            sb.Append("  Fehlertext: ").Append(fehlertext).Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>Die letzten hoechstens 3 nicht leeren Zeilen der Fehlerausgabe, in einer Zeile, hoechstens 400 Zeichen.</summary>
    public static string Fehlertext(string? ausgabe)
    {
        if (string.IsNullOrWhiteSpace(ausgabe))
        {
            return "";
        }
        var zeilen = ausgabe.Split('\n').Select(z => z.Trim()).Where(z => z.Length > 0).TakeLast(3);
        var text = string.Join(" | ", zeilen);
        return text.Length <= 400 ? text : text[^400..];
    }

    /// <summary>Berichtszeile, wenn das Betreten des Spiels jeden Versuch abbrach (kein Ergebnis gemerkt).</summary>
    public const string Abgebrochen = "Vulkan-Probe: nein (abgebrochen, das Spiel wurde betreten)\n";
}
