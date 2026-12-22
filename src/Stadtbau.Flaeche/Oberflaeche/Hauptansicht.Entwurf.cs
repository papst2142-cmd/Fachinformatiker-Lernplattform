using Stadtbau.Core;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// „Gebäude entwerfen“ (S 0.9.0): seit S 0.84.0 oeffnet der Knopf den Editor im 3D-Fenster (Godot, <see cref="GodotAnsicht.ZielEntwurf"/>,
/// auch ohne offenes Projekt). Gespeicherte Gebaeude stehen danach links bei den Blueprints.
/// </summary>
public sealed partial class Hauptansicht
{
    /// <summary>Ist der Knopf der Kopfleiste frei (Start-Test)?</summary>
    public bool KopfKnopfFrei(string name) => _kopf[name].IsEnabled;

    /// <summary>Eigene Gebaeude (Blueprints im Format 2) zum Weiterbauen.</summary>
    public List<Blueprint> EigeneBlueprints() => EntwurfAblauf.EigeneBlueprints(_ordner);
}
