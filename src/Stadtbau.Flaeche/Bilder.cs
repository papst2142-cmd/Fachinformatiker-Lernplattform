using System.Globalization;

namespace Stadtbau.Bausteine;

public enum Stretch
{
    None,
    Fill,
    Uniform,
    UniformToFill,
}

/// <summary>Bild in seinem Seitenverhaeltnis.</summary>
public class Image : Control
{
    public static readonly Merkmal SourceProperty = new(nameof(Source), null, Wirkung.Messen);

    public IImage? Source { get => (IImage?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public Stretch Stretch { get; set; } = Stretch.Uniform;

    protected override Size MeasureOverride(Size verfuegbar) => Source is { } b ? Passend(b.Size, verfuegbar) : default;

    private static Size Passend(Size b, Size platz)
    {
        var f = Math.Min(platz.Width / b.Width, platz.Height / b.Height);
        return double.IsInfinity(f) ? b : new Size(b.Width * f, b.Height * f);
    }

    public override void Render(DrawingContext c)
    {
        if (Source is { } b)
        {
            var r = new Rect(Bounds.Size);
            c.DrawImage(b, r.CenterRect(new Rect(Passend(b.Size, Bounds.Size))));
        }
    }
}

/// <summary>Form als Element; <see cref="Stretch.Uniform"/> passt sie in die Groesse ein.</summary>
public class Path : Control
{
    public static readonly Merkmal StrokeProperty = new(nameof(Stroke), null, Wirkung.Zeichnen);
    public static readonly Merkmal FillProperty = new(nameof(Fill), null, Wirkung.Zeichnen);
    public static readonly Merkmal DataProperty = new(nameof(Data), null, Wirkung.Messen);

    public IBrush? Stroke { get => (IBrush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public IBrush? Fill { get => (IBrush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Geometry? Data { get => (Geometry?)GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public double StrokeThickness { get; set; } = 1;
    public PenLineCap StrokeLineCap { get; set; }
    public PenLineJoin StrokeJoin { get; set; }
    public Stretch Stretch { get; set; }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var b = Data?.Bounds ?? default;
        return Stretch == Stretch.None ? new Size(b.Right + (StrokeThickness / 2), b.Bottom + (StrokeThickness / 2)) : new Size(b.Width + StrokeThickness, b.Height + StrokeThickness);
    }

    public override void Render(DrawingContext c)
    {
        if (Data is not { } d)
        {
            return;
        }
        var stift = Stroke is null ? null : new Pen(Stroke, StrokeThickness, null, StrokeLineCap, StrokeJoin);
        if (Stretch == Stretch.None)
        {
            c.DrawGeometry(Fill, stift, d);
            return;
        }
        var b = d.Bounds;
        var platz = new Rect(Bounds.Size).Deflate(StrokeThickness / 2);
        var fx = b.Width > 0 ? platz.Width / b.Width : double.PositiveInfinity;
        var fy = b.Height > 0 ? platz.Height / b.Height : double.PositiveInfinity;
        var f = Math.Min(fx, fy);
        f = double.IsInfinity(f) ? 1 : f;
        var (x, y) = (platz.Center.X - (b.Center.X * f), platz.Center.Y - (b.Center.Y * f));
        c.DrawGeometry(Fill, stift, Umgerechnet(d, p => new Point((p.X * f) + x, (p.Y * f) + y)));
    }

    private static StreamGeometry Umgerechnet(Geometry d, Func<Point, Point> r)
    {
        var aus = new StreamGeometry();
        using var g = aus.Open();
        foreach (var (punkte, gefuellt, zu) in d.Zuege)
        {
            g.BeginFigure(r(punkte[0]), gefuellt);
            foreach (var p in punkte.Skip(1))
            {
                g.LineTo(r(p));
            }
            g.EndFigure(zu);
        }
        return aus;
    }
}

/// <summary>Form aus einer Beschreibung („M 0 0 L 10 10 Z“): M L H V C Q A Z, gross und klein.</summary>
internal static class Pfadtext
{
    public static StreamGeometry Lesen(string s)
    {
        var aus = new StreamGeometry();
        using var g = aus.Open();
        var i = 0;
        var (jetzt, anfang) = (default(Point), default(Point));
        var offen = false;
        var befehl = 'M';
        void Leer()
        {
            while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ','))
            {
                i++;
            }
        }
        double Zahl()
        {
            Leer();
            var ab = i;
            if (i < s.Length && s[i] is '-' or '+')
            {
                i++;
            }
            var punkt = false;
            while (i < s.Length && (char.IsAsciiDigit(s[i]) || (s[i] == '.' && !punkt)))
            {
                punkt |= s[i] == '.';
                i++;
            }
            return double.Parse(s.AsSpan(ab, i - ab), CultureInfo.InvariantCulture);
        }
        while (true)
        {
            Leer();
            if (i >= s.Length)
            {
                break;
            }
            if (char.IsLetter(s[i]))
            {
                befehl = s[i++];
                if (befehl is 'Z' or 'z')
                {
                    g.EndFigure(true);
                    offen = false;
                    jetzt = anfang;
                    continue;
                }
            }
            var klein = char.IsLower(befehl);
            Point P() => klein ? new Point(jetzt.X + Zahl(), jetzt.Y + Zahl()) : new Point(Zahl(), Zahl());
            switch (char.ToUpperInvariant(befehl))
            {
                case 'M':
                    if (offen)
                    {
                        g.EndFigure(false);
                    }
                    jetzt = anfang = P();
                    g.BeginFigure(jetzt);
                    offen = true;
                    befehl = klein ? 'l' : 'L';
                    break;
                case 'L':
                    g.LineTo(jetzt = P());
                    break;
                case 'H':
                    g.LineTo(jetzt = jetzt.WithX(klein ? jetzt.X + Zahl() : Zahl()));
                    break;
                case 'V':
                    g.LineTo(jetzt = jetzt.WithY(klein ? jetzt.Y + Zahl() : Zahl()));
                    break;
                case 'C':
                    var (c1, c2, c3) = (P(), P(), P());
                    g.CubicBezierTo(c1, c2, c3);
                    jetzt = c3;
                    break;
                case 'Q':
                    var (q1, q2) = (P(), P());
                    g.QuadraticBezierTo(q1, q2);
                    jetzt = q2;
                    break;
                case 'A':
                    var (rx, ry, _, gross, herum) = (Zahl(), Zahl(), Zahl(), Zahl() != 0, Zahl() != 0);
                    var ziel = P();
                    foreach (var p in Bogen(jetzt, ziel, rx, ry, gross, herum))
                    {
                        g.LineTo(p);
                    }
                    jetzt = ziel;
                    break;
                default:
                    throw new FormatException("Unbekannter Befehl in einer Form: " + befehl);
            }
        }
        if (offen)
        {
            g.EndFigure(false);
        }
        return aus;
    }

    /// <summary>Ellipsenbogen ohne Drehung als Punkte (Umrechnung auf den Mittelpunkt wie in der SVG-Beschreibung).</summary>
    public static IEnumerable<Point> Bogen(Point a, Point b, double rx, double ry, bool gross, bool herum)
    {
        if (rx <= 0 || ry <= 0 || a == b)
        {
            return [b];
        }
        var (dx, dy) = ((a.X - b.X) / 2, (a.Y - b.Y) / 2);
        var l = ((dx * dx) / (rx * rx)) + ((dy * dy) / (ry * ry));
        if (l > 1)
        {
            (rx, ry) = (rx * Math.Sqrt(l), ry * Math.Sqrt(l));
        }
        var n = (rx * rx * dy * dy) + (ry * ry * dx * dx);
        var w = Math.Sqrt(Math.Max(0, ((rx * rx * ry * ry) - n) / n)) * (gross == herum ? -1 : 1);
        var (cx, cy) = (w * rx * dy / ry, -w * ry * dx / rx);
        var m = new Point(cx + ((a.X + b.X) / 2), cy + ((a.Y + b.Y) / 2));
        var von = Math.Atan2((dy - cy) / ry, (dx - cx) / rx);
        var bis = Math.Atan2((-dy - cy) / ry, (-dx - cx) / rx);
        var d = bis - von;
        d = herum && d < 0 ? d + (2 * Math.PI) : !herum && d > 0 ? d - (2 * Math.PI) : d;
        var schritte = Math.Max(4, (int)Math.Ceiling(Math.Abs(d) / (Math.PI / 24)));
        return Enumerable.Range(1, schritte).Select(i => i == schritte ? b
            : new Point(m.X + (rx * Math.Cos(von + (d * i / schritte))), m.Y + (ry * Math.Sin(von + (d * i / schritte)))));
    }
}
