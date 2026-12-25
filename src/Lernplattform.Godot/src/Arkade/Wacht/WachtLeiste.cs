using System;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Die Leiste unten (Lampe, Lebensbalken, Felder) als eigene Zeichenebene der <see cref="WachtAnzeige"/>: so kann sie ganz durchsichtig werden, wenn eine
/// Warnung eines Bosses darunter liegt (Weisung ARK-46 Fund 4), ohne dass Ortstafel und Lebensbalken des Bosses oben mit verblassen.
/// </summary>
public sealed partial class WachtLeiste : Control
{
    public Action<CanvasItem>? Zeichnen { get; set; }

    public override void _Draw() => Zeichnen?.Invoke(this);
}
