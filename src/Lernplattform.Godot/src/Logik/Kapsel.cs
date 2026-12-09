using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung GP-37 (Nico 08.12.2026 18:02 MEZ, F4 = a): Phase 1 zeigt statt der Spielfigur eine Kapsel (die Figur wird mit den
/// neuen Charakter-Modellen der Beta neu gemacht). Die Kapsel hat Groesse und Augenhoehe der Spielfigur, damit die neue Figur
/// spaeter nur eingesetzt wird: alle Masse kommen aus der Engine (Figur, Laufraster-Radius, Auge der Ich-Sicht), nie eigene Zahlen.
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class Kapsel
{
    /// <summary>Hoehe der Kapsel = Groesse der Spielfigur in der Stadt (1,8 m).</summary>
    public static float Hoehe => Figur.StadtHoehe;

    /// <summary>Radius = Radius der Figur im Laufraster der Stadt (Zusammenstoesse).</summary>
    public static float Radius => (float)StadtSzene.FigurRadius;

    /// <summary>Augenhoehe ueber dem Boden, stehend (wie die Ich-Sicht der Engine).</summary>
    public static float AugeY => IchSicht.AugeAnteil * Figur.StadtHoehe;

    /// <summary>Mitte der Kapsel ueber dem Boden (Godot legt die Kapsel um ihre Mitte).</summary>
    public static float MitteY => Hoehe / 2f;
}
