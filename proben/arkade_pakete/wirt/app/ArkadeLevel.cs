// Weg (c): der Spiel-Code liegt in der App; das Paket bringt nur Daten (Level, Grafik, Ton) und eine Szene, die dieses Skript nutzt.
using Godot;
using System.Text.Json;

public partial class ArkadeLevel : Node2D
{
    [Export] public Texture2D? Grafik { get; set; }
    [Export] public AudioStream? Ton { get; set; }
    [Export] public string LevelDatei { get; set; } = "";

    public string Spielen(int schritte)
    {
        using var d = JsonDocument.Parse(FileAccess.GetFileAsString(LevelDatei));
        var w = d.RootElement;
        double g = w.GetProperty("schwerkraft").GetDouble(), sprung = w.GetProperty("sprung").GetDouble();
        double y = 0, v = 0; int landungen = 0;
        for (int i = 0; i < schritte; i++)
        {
            v -= g / 60.0; y += v / 60.0;
            if (y <= 0) { y = 0; v = sprung; landungen++; }
        }
        return $"C# der App: Level '{w.GetProperty("name").GetString()}', {landungen} Landungen, Grafik {Grafik?.GetWidth()}x{Grafik?.GetHeight()}, Ton {Ton?.GetLength():0.00} s";
    }
}
