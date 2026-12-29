using Lernplattform.Core.Design;

namespace Lernplattform.Design;

/// <summary>
/// U1 Schritt 3 (EE-W31): Gegenstueck der App-Klasse <c>FarbenAnwenden</c> fuer den Godot-Teil. <c>Zustand.DesignAnwenden</c>
/// (aus der App mitgebaut) legt hier die Farbwelt ab; die Godot-Oberflaeche (<c>AppStil</c>) liest sie und baut ihr Theme
/// daraus. Kein Avalonia, nur Weitergabe.
/// </summary>
public static class FarbenAnwenden
{
    public static Palette? Aktuell { get; private set; }

    public static event Action<Palette>? Geaendert;

    public static void Anwenden(Palette palette)
    {
        Aktuell = palette;
        Geaendert?.Invoke(palette);
    }
}

/// <summary>Gegenstueck der App-Klasse <c>Schrift</c>: Schriftfaktor der gewaehlten Stufe (1,0 bis 2,0).</summary>
public static class Schrift
{
    public static double Faktor { get; private set; } = 1.0;

    public static event Action<double>? Geaendert;

    public static void Anwenden(double faktor)
    {
        Faktor = faktor;
        Geaendert?.Invoke(faktor);
    }
}
