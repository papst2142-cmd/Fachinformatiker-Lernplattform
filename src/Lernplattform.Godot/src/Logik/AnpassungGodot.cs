using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5): die Option „Grafik an Waerme und Last anpassen“ (<see cref="Lastanpassung"/>,
/// Schluessel <c>grafik_anpassen</c>) gilt jetzt auch im Godot-Spiel. Die Rechnung ist dieselbe Engine-Klasse wie in der App; hier
/// steht nur, womit das Godot-Spiel sie fuettert (ohne Godot, testbar). Anwenden macht <c>Haupt.Anpassung.cs</c>.
/// </summary>
public static class AnpassungGodot
{
    /// <summary>
    /// Nur im echten Spiel aus der App (mit Uebergabe), nie in Messlauf, Bilderprobe oder Grafikweg-Messung (feste Bilder und Zahlen,
    /// wie <c>StadtFlaeche.AnpassungGesperrt</c> der App), und nur wenn die Option an ist (Vorgabe an).
    /// </summary>
    public static bool Erlaubt(bool ausDerApp, bool messung, bool optionAn) => ausDerApp && !messung && optionAn;

    /// <summary>
    /// Grundwerte fuer <see cref="Lastanpassung.Anwenden"/>: die Werte der Stufe mit der Aufloesung, die das Godot-Spiel heute zeichnet
    /// (Tor 1: 100 %), und ohne Bildbremse (Godot bremst heute nicht). Die Anpassung kann also nur senken: 75 % bei Last oder Waerme,
    /// halber Takt bei Dauerlast, hoechstens 30 Bilder bei grosser Waerme. Ohne Last bleibt alles wie bisher.
    /// </summary>
    public static Grafikwerte Grund(Grafikwerte stufe, int aufloesung) => stufe with { Aufloesung = aufloesung, BilderHoechstens = 0 };

    /// <summary>Soll-Abstand zweier Bilder in ms: Takt des Bildschirms (ohne Angabe 60 Hz), mit Bremse hoechstens so viele Bilder.</summary>
    public static double SollMs(int bilderHoechstens, double hz)
    {
        var takt = hz > 0 ? hz : 60;
        return 1000.0 / (bilderHoechstens > 0 ? Math.Min(bilderHoechstens, takt) : takt);
    }
}
