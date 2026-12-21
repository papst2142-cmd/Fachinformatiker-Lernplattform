using Avalonia.Media;
using Stadtbau.Core;
using Point = Avalonia.Point;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle S 0.28.0 (Weisung P12-121, Nico 2a): Tuer setzen in der 3D-Ansicht. Auswertung (Tipp setzt, ein Finger zieht an der Wand
/// entlang) seit S 0.83.0 in <see cref="DreiAblauf"/>; hier wird die Tuer als Strich am Fuss der Wand mit Pfeil hinaus gezeichnet.
/// </summary>
public sealed partial class DreiBedienung
{
    private static readonly IPen TuerStift = new Pen(new SolidColorBrush(Color.Parse("#E08A00")), 5, lineCap: PenLineCap.Round);
    private static readonly IPen TuerRand = new Pen(Brushes.White, 8, lineCap: PenLineCap.Round);

    /// <summary>Tuer des Hauses beim Tuer-Setzen (Vorschau oder gesetzte Tuer) als Strich am Fuss der Wand mit Pfeil hinaus.</summary>
    private void TuerZeichnen(DrawingContext ctx, Lernplattform.Core.Spiel.Probe.Kamera k)
    {
        if (Ablauf.TuerStrich() is { } t)
        {
            var (a, b, m, vor) = (new Point(t.A.X, t.A.Y), new Point(t.B.X, t.B.Y), new Point(t.Mitte.X, t.Mitte.Y), new Point(t.Vor.X, t.Vor.Y));
            ctx.DrawLine(TuerRand, a, b);
            ctx.DrawLine(TuerStift, a, b);
            ctx.DrawLine(TuerStift, m, vor);
        }
    }
}
