// Weg (a) als Szene: ein Skript, das die App NICHT kennt (eigene Assembly des Pakets).
using Godot;
public partial class NeuesSpiel : Node2D
{
    public string Spielen(int schritte) => "C# aus dem Paket laeuft: " + schritte;
}
