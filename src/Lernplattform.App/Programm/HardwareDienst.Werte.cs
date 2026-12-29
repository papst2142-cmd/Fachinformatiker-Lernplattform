using System.Globalization;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.GodotTeil;

namespace Lernplattform.Programm;

/// <summary>
/// Eine Engine U4 (EE-W34): der Teil von <c>HardwareDienst</c> ohne Oberflaeche (Grafik des Spiels, Leistung, Bildzeiten, Zeilen des
/// Blocks „Gerät und Hardware“); App und Godot-Teil bauen ihn beide mit, nur das Merken des Bildschirms hat jede Oberflaeche selbst.
/// </summary>
public static partial class HardwareDienst
{
    /// <summary>
    /// Grafik-Zeile des Spiels: Weg (OpenGL oder Vulkan) und Grafikchip samt Treiber, wie das Spiel (Godot) sie zuletzt in seinen
    /// Austausch-Ordner geschrieben hat; null = das Spiel lief auf diesem Geraet noch nie.
    /// </summary>
    public static string? Grafik(string datenordner)
    {
        var stand = GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(datenordner), Austausch.GrafikwegDatei)));
        if (stand is null || stand.Weg.Length == 0)
        {
            return null;
        }
        var treiber = (stand.Weg == GrafikwegStand.Vulkan ? stand.WertVulkan : stand.WertOpenGl)?.Treiber;
        return GrafikwegStand.Name(stand.Weg) + (string.IsNullOrWhiteSpace(treiber) ? "" : " · " + treiber);
    }

    private static string? _bildschirm;

    /// <summary>Zuletzt gemerkter Bildschirm (Teil des Schluessels, ob der Bericht neu gebaut wird); null = noch keiner.</summary>
    public static string? Bildschirm => _bildschirm;

    /// <summary>Leistungs-Einstellungen: Grafikstufe, Bilder je Sekunde hoechstens, Vollbild.</summary>
    public static string Leistung(System.Text.Json.Nodes.JsonObject werte)
    {
        var stufe = Grafikstufen.Lesen(werte);
        var bilder = Grafikstufen.Aktuell(werte).BilderHoechstens;
        return "Grafikstufe " + (stufe is { } st ? Grafikstufen.Name(st) : "noch nicht gewählt") + Herkunft(werte)
            + " · Bilder je Sekunde " + (bilder > 0 ? "höchstens " + bilder.ToString(CultureInfo.InvariantCulture) : "so oft wie der Bildschirm")
            + " · Vollbild " + (VollbildWahl.Lesen(werte) ? "an" : "aus")
            // Welle G1 A 1.43.0: Anpassung an Waerme und Last (das Spiel selbst laeuft in Godot)
            + " · " + (Lastanpassung.Lesen(werte) ? "Anpassung an Wärme und Last: an" : "Anpassung an Wärme und Last: aus");
    }

    /// <summary>
    /// Welle G1 A 1.43.0 (Weisung P12-561, Nico 2b): woher die Stufe kommt (automatisch, ggf. aus der festen Geraeteliste) oder
    /// leer bei eigener Wahl; so zeigt der Bericht, ob die Geraeteliste wirkt.
    /// </summary>
    public static string Herkunft(System.Text.Json.Nodes.JsonObject werte)
    {
        if (!Grafikstufen.Automatisch(werte))
        {
            return "";
        }
        // nur Android setzt Hardware.Plattform; am PC ist das Modell null und die Liste greift nie
        var modell = Hardware.Plattform?.Invoke().Modell;
        return Grafikstufen.AusListe(new Grafikstufen.Geraet(false, null, 0, null, modell)) is { } e
            ? " (automatisch, Geräteliste " + e.Name + ")"
            : " (automatisch)";
    }

    /// <summary>Bilder je Sekunde und Bildzeiten der letzten Runde im Spiel (Rueckgabe des Godot-Teils).</summary>
    public static string SpielText(Rueckgabe? runde) => runde is null || runde.BilderJeS <= 0
        ? "noch nicht gespielt (Bildzeiten früherer Fassungen stehen in spiel_bilder.log)"
        : string.Create(CultureInfo.InvariantCulture,
            $"letzte Runde im Mittel {runde.BilderJeS:0} Bilder je Sekunde, Bild im Mittel {runde.Mitte:0.0} ms, 95 % unter {runde.P95:0.0} ms").Replace('.', ',');

    /// <summary>Zeilen des Blocks (im Hintergrund).</summary>
    public static IEnumerable<string> Zeilen()
    {
        var ordner = Core.Daten.Ablage.Datenordner();
        // Weisung P12-506 Punkt 5: ohne Spiel in dieser Sitzung die letzte Grafik aus spiel_bilder.log („aus früherer Sitzung“)
        return Hardware.Zeilen(Hardware.Sammeln(ordner, Hardware.GrafikOderFrueher(Grafik(ordner), ordner, "Spiel auf diesem Gerät noch nicht geöffnet"),
            _bildschirm, Leistung(Zustand.Werte), SpielText(Rueckgabe.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(ordner), Austausch.RueckgabeDatei))))));
    }
}
