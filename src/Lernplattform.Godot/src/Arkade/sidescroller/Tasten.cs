using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Die Godot-Aktionen, die „Lichtleiter“ abfragt (Namen aus <see cref="ArkadeBelegung"/>, eingerichtet von <see cref="ArkadeEingabe"/>). Das
/// Spiel fragt nie eine Taste selbst ab, darum gilt jede eigene Belegung auch hier.
/// </summary>
public static class Tasten
{
    public const string Echolot = ArkadeBelegung.Springen, Greifarm = ArkadeBelegung.Handeln, Pause = ArkadeBelegung.Pause, Zurueck = ArkadeBelegung.Zurueck;

    public static readonly IReadOnlyList<string> Schweben =
        [ArkadeBelegung.Hoch, ArkadeBelegung.Links, ArkadeBelegung.Runter, ArkadeBelegung.Rechts, ArkadeBelegung.StickHoch];

    /// <summary>Aufgaben zu einem Namen aus <c>schilder.json</c>.</summary>
    public static IReadOnlyList<string> Aufgaben(string name) => name switch
    {
        "schweben" => [ArkadeBelegung.Hoch, ArkadeBelegung.Links, ArkadeBelegung.Runter, ArkadeBelegung.Rechts],
        "echolot" => [Echolot],
        "greifarm" => [Greifarm],
        _ => throw new ArgumentException("Schild: unbekannte Aufgabe " + name),
    };

    /// <summary>
    /// Controller: rechts zielen und links steuern lassen fuer A und X keinen Daumen frei, darum liegt das Echolot auch auf dem rechten und der Greifarm
    /// auch auf dem linken Abzug (ARK-86). Nach <see cref="ArkadeEingabe.Einrichten"/>.
    /// </summary>
    public static void Abzuege()
    {
        ArkadeEingabe.KnopfZusaetzlich(Echolot, "RT");
        ArkadeEingabe.KnopfZusaetzlich(Greifarm, "LT");
    }

    /// <param name="ziel">Punkt, auf den Maus oder Zielstick zeigen, sonst null.</param>
    public static Eingabe Lesen((float X, float Y)? ziel)
    {
        var v = ArkadeEingabe.Richtung();
        return new Eingabe(v.X, v.Y, Input.IsActionPressed(Echolot), Input.IsActionPressed(Greifarm), ziel);
    }

    /// <summary>Namen der belegten Tasten oder Controller-Knoepfe fuer die Anzeige.</summary>
    public static string Namen(IEnumerable<string> aktionen, bool controller)
    {
        var namen = new List<string>();
        foreach (var e in aktionen.SelectMany(a => InputMap.ActionGetEvents(a)))
        {
            var name = (controller, e) switch
            {
                (false, InputEventKey k) => OS.GetKeycodeString(k.PhysicalKeycode != Key.None ? DisplayServer.KeyboardGetKeycodeFromPhysical(k.PhysicalKeycode) : k.Keycode) switch
                {
                    "Space" => "Leertaste",
                    "Escape" => "Esc",
                    var n => n,
                },
                (false, InputEventMouseButton { ButtonIndex: MouseButton.Left }) => "oder linke Maustaste",
                (false, InputEventMouseButton { ButtonIndex: MouseButton.Right }) => "oder rechte Maustaste",
                (true, InputEventJoypadButton b) => b.ButtonIndex switch
                {
                    JoyButton.A => "Knopf A",
                    JoyButton.B => "Knopf B",
                    JoyButton.X => "Knopf X",
                    JoyButton.Y => "Knopf Y",
                    JoyButton.LeftShoulder => "Schulter links",
                    JoyButton.RightShoulder => "Schulter rechts",
                    _ => b.ButtonIndex.ToString(),
                },
                (true, InputEventJoypadMotion { Axis: JoyAxis.LeftX or JoyAxis.LeftY }) => "linker Stick",
                (true, InputEventJoypadMotion { Axis: JoyAxis.RightX or JoyAxis.RightY }) => "rechter Stick",
                (true, InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft }) => "Abzug links",
                (true, InputEventJoypadMotion { Axis: JoyAxis.TriggerRight }) => "Abzug rechts",
                _ => "",
            };
            if (name.Length > 0 && !namen.Contains(name))
            {
                namen.Add(name);
            }
        }
        return string.Join(" ", namen);
    }
}
