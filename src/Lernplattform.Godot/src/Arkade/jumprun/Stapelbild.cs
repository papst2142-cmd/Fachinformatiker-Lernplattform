using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Ein Stapel gleicher Dinge, den das Spiel in jedem Bild neu fuellt. Ist er leer, wird er unsichtbar: Godot rechnet auch einen Stapel ohne
/// sichtbares Stueck als Zeichenaufruf (gemessen in 3-7: vier von 25), und ohne feste Ausdehnung faellt er nie von selbst weg (ARK-110).
/// </summary>
internal sealed partial class Stapelbild : MultiMeshInstance3D
{
    // laeuft nach dem Spiel, das den Stapel fuellt: Godot ruft erst den aeusseren Knoten, dann die inneren
    public override void _Process(double delta) => Visible = Multimesh.VisibleInstanceCount != 0;
}
