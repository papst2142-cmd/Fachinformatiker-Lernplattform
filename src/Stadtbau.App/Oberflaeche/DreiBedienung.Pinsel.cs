using Avalonia;
using Avalonia.Media;
using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle E4 Nachtrag (Weisung P12-249, Sammelliste 339, Nico: „auch in 3d soll der funktionieren“): der Gelaende-Pinsel wirkt
/// auch in der 3D-Ansicht. Die Auswertung (ein Zug = ein Schritt) steht seit S 0.83.0 in <see cref="DreiAblauf"/>; hier wird
/// waehrend des Zugs der Pinselkreis am Boden gezeichnet.
/// </summary>
public sealed partial class DreiBedienung
{
    private static readonly IBrush PinselKreisFarbe = new SolidColorBrush(Color.Parse("#6D4C9F"), 0.3);
    private static readonly IPen PinselKreisRand = new Pen(new SolidColorBrush(Color.Parse("#4A2F75")), 1.5);

    /// <summary>Start-Test: Bildflaeche des zuletzt gezeichneten Pinselkreises (leer = keiner).</summary>
    public Rect PinselKreisRahmen { get; private set; }

    /// <summary>Pinselkreis am Boden (Halbmesser = Pinselgroesse) an jeder Stelle des laufenden Zugs.</summary>
    private void PinselZeichnen(DrawingContext ctx, Kamera k)
    {
        PinselKreisRahmen = default;
        Rect? rahmen = null;
        foreach (var punkte in Ablauf.PinselKreise())
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(punkte[0].X, punkte[0].Y), true);
                foreach (var q in punkte.Skip(1))
                {
                    c.LineTo(new Point(q.X, q.Y));
                }
                c.EndFigure(true);
            }
            ctx.DrawGeometry(PinselKreisFarbe, PinselKreisRand, g);
            rahmen = rahmen is { } a ? a.Union(g.Bounds) : g.Bounds;
        }
        PinselKreisRahmen = rahmen ?? default;
    }
}
