using Lernplattform.Design;
using Lernplattform.GodotTeil;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// Weisung GP-44 Frage 1 = b (Nico: Ring "so wie wir ihn ja schon jetzt gerade in der App haben"): die Uebergabe an den
/// Godot-Teil bekommt die Farben des Fortschrittsrings der App (VerlaufRing: accent nach accent2 auf ring_bg) aus der
/// aktuellen Farbwelt.
/// </summary>
public static class GodotFarben
{
    public static Uebergabe MitRingFarben(this Uebergabe u) => u with
    {
        RingA = Uebergabe.Farbe(FarbenAnwenden.Hex("accent")),
        RingB = Uebergabe.Farbe(FarbenAnwenden.Hex("accent2")),
        RingGrund = Uebergabe.Farbe(FarbenAnwenden.Hex("ring_bg")),
    };
}
