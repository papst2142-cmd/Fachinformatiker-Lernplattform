namespace Lernplattform.GodotEngine;

/// <summary>
/// Phase 2, Teil P2-B1: Godot-Tasten (Text von <c>OS.GetKeycodeString</c>) als Namen der Avalonia-Tasten. So gilt im Godot-Spiel
/// dieselbe Tastenbelegung aus den Optionen wie im bisherigen Spiel (<c>Tastenbelegung</c> speichert Avalonia-Namen). Unbekannte
/// Tasten ergeben null (keine Aufgabe). Ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class KameraTasten
{
    private static readonly Dictionary<string, string> Namen = new(StringComparer.Ordinal)
    {
        ["Enter"] = "Enter",
        ["Kp Enter"] = "Enter",
        ["Space"] = "Space",
        ["Escape"] = "Escape",
        ["Tab"] = "Tab",
        ["Backspace"] = "Back",
        ["Delete"] = "Delete",
        ["Insert"] = "Insert",
        ["Home"] = "Home",
        ["End"] = "End",
        ["PageUp"] = "PageUp",
        ["PageDown"] = "PageDown",
        ["Left"] = "Left",
        ["Right"] = "Right",
        ["Up"] = "Up",
        ["Down"] = "Down",
        // die Taste +/= heisst in Avalonia auf jeder Tastatur OemPlus, -/_ OemMinus (Godot nennt das Zeichen der Belegung)
        ["Equal"] = "OemPlus",
        ["Plus"] = "OemPlus",
        ["Minus"] = "OemMinus",
        ["Comma"] = "OemComma",
        ["Period"] = "OemPeriod",
        ["Kp Add"] = "Add",
        ["Kp Subtract"] = "Subtract",
        ["Kp Multiply"] = "Multiply",
        ["Kp Divide"] = "Divide",
        ["Kp Period"] = "Decimal",
    };

    /// <summary>Avalonia-Name zur Godot-Taste (<paramref name="text"/> = Text von OS.GetKeycodeString) oder null.</summary>
    public static string? Name(string text)
    {
        if (text.Length == 1 && text[0] is >= 'A' and <= 'Z')
        {
            return text;
        }
        if (text.Length == 1 && text[0] is >= '0' and <= '9')
        {
            return "D" + text;
        }
        if (text.Length == 4 && text.StartsWith("Kp ", StringComparison.Ordinal) && text[3] is >= '0' and <= '9')
        {
            return "NumPad" + text[3];
        }
        if (text.Length is 2 or 3 && text[0] == 'F' && int.TryParse(text.AsSpan(1), out var f) && f is >= 1 and <= 24)
        {
            return text;
        }
        return Namen.GetValueOrDefault(text);
    }
}
