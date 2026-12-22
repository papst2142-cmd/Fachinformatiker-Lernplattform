namespace Stadtbau.Oberflaeche;

/// <summary>
/// Rahmen um Karte, Grundriss oder 3D mit runden Ecken: ein Ausschnitt ist immer eckig, darum liegen ueber dem Bild vier Zwickel in
/// der Farbe des Fensters (<see cref="Border.Background"/>) und die Linie des Rahmens.
/// </summary>
internal sealed class Bildrahmen : Border
{
    public override void RenderOben(DrawingContext c)
    {
        base.RenderOben(c);
        var (b, h, r) = (Bounds.Width, Bounds.Height, CornerRadius.TopLeft);
        if (b < 2 * r || h < 2 * r)
        {
            return;
        }
        Zwickel(new Point(0, 0), 1, 1);
        Zwickel(new Point(b, 0), -1, 1);
        Zwickel(new Point(b, h), -1, -1);
        Zwickel(new Point(0, h), 1, -1);
        c.DrawRectangle(null, new Pen(BorderBrush, 1), new Rect(0.5, 0.5, b - 1, h - 1), r - 0.5, r - 0.5);

        void Zwickel(Point ecke, int x, int y)
        {
            var form = new StreamGeometry();
            using (var g = form.Open())
            {
                g.BeginFigure(ecke);
                g.LineTo(new Point(ecke.X + (x * r), ecke.Y));
                for (var i = 1; i < 8; i++)
                {
                    var w = Math.PI / 2 * i / 8;
                    g.LineTo(new Point(ecke.X + (x * r * (1 - Math.Sin(w))), ecke.Y + (y * r * (1 - Math.Cos(w)))));
                }
                g.LineTo(new Point(ecke.X, ecke.Y + (y * r)));
                g.EndFigure(true);
            }
            c.DrawGeometry(Background, null, form);
        }
    }
}
