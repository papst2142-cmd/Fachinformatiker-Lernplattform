using System.Globalization;

namespace Stadtbau.Bausteine;

/// <summary>Punkt in Punkten der Oberflaeche (x nach rechts, y nach unten).</summary>
public readonly record struct Point(double X, double Y)
{
    public static Point operator +(Point a, Vector b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator -(Point a, Vector b) => new(a.X - b.X, a.Y - b.Y);
    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);
    public static Point operator *(Point a, double f) => new(a.X * f, a.Y * f);
    public static Point operator /(Point a, double f) => new(a.X / f, a.Y / f);
    public static implicit operator Vector(Point p) => new(p.X, p.Y);

    public Point WithX(double x) => new(x, Y);
    public Point WithY(double y) => new(X, y);
}

public readonly record struct Vector(double X, double Y)
{
    public double Length => Math.Sqrt((X * X) + (Y * Y));
    public static Vector operator +(Vector a, Vector b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector operator -(Vector a, Vector b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector operator *(Vector a, double f) => new(a.X * f, a.Y * f);
    public static Vector operator /(Vector a, double f) => new(a.X / f, a.Y / f);
    public static explicit operator Point(Vector v) => new(v.X, v.Y);

    public Vector WithX(double x) => new(x, Y);
    public Vector WithY(double y) => new(X, y);
}

public readonly record struct Size(double Width, double Height)
{
    public static readonly Size Infinity = new(double.PositiveInfinity, double.PositiveInfinity);

    public Size Deflate(Thickness t) => new(Math.Max(0, Width - t.Left - t.Right), Math.Max(0, Height - t.Top - t.Bottom));
    public Size Inflate(Thickness t) => new(Width + t.Left + t.Right, Height + t.Top + t.Bottom);
    public Size Constrain(Size s) => new(Math.Min(Width, s.Width), Math.Min(Height, s.Height));
    public Size WithWidth(double b) => new(b, Height);
    public Size WithHeight(double h) => new(Width, h);
}

public readonly record struct Rect(double X, double Y, double Width, double Height)
{
    public Rect(Size s) : this(0, 0, s.Width, s.Height)
    {
    }

    public Rect(Point p, Size s) : this(p.X, p.Y, s.Width, s.Height)
    {
    }

    public Rect(Point a, Point b) : this(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y))
    {
    }

    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public Size Size => new(Width, Height);
    public Point Position => new(X, Y);
    public Point TopLeft => new(X, Y);
    public Point TopRight => new(Right, Y);
    public Point BottomLeft => new(X, Bottom);
    public Point BottomRight => new(Right, Bottom);
    public Point Center => new(X + (Width / 2), Y + (Height / 2));

    public bool Contains(Point p) => p.X >= X && p.X <= Right && p.Y >= Y && p.Y <= Bottom;
    public bool Contains(Rect r) => Contains(r.TopLeft) && Contains(r.BottomRight);
    public bool Intersects(Rect r) => r.X < Right && X < r.Right && r.Y < Bottom && Y < r.Bottom;

    public Rect Intersect(Rect r)
    {
        var (x, y) = (Math.Max(X, r.X), Math.Max(Y, r.Y));
        var (b, h) = (Math.Min(Right, r.Right) - x, Math.Min(Bottom, r.Bottom) - y);
        return b > 0 && h > 0 ? new Rect(x, y, b, h) : default;
    }

    public Rect Union(Rect r)
    {
        if (this == default)
        {
            return r;
        }
        return r == default ? this : new Rect(new Point(Math.Min(X, r.X), Math.Min(Y, r.Y)), new Point(Math.Max(Right, r.Right), Math.Max(Bottom, r.Bottom)));
    }

    public Rect Inflate(double t) => new(X - t, Y - t, Width + (2 * t), Height + (2 * t));
    public Rect Inflate(Thickness t) => new(X - t.Left, Y - t.Top, Width + t.Left + t.Right, Height + t.Top + t.Bottom);
    public Rect Deflate(double t) => Deflate(new Thickness(t));
    public Rect Deflate(Thickness t) => new(X + t.Left, Y + t.Top, Math.Max(0, Width - t.Left - t.Right), Math.Max(0, Height - t.Top - t.Bottom));
    /// <summary>Breite und Hoehe nie negativ.</summary>
    public Rect Normalize() => new(new Point(X, Y), new Point(X + Width, Y + Height));

    public Rect Translate(Vector v) => new(X + v.X, Y + v.Y, Width, Height);
    public Rect WithX(double x) => new(x, Y, Width, Height);
    public Rect WithY(double y) => new(X, y, Width, Height);
    public Rect WithWidth(double b) => new(X, Y, b, Height);
    public Rect WithHeight(double h) => new(X, Y, Width, h);
    public Rect CenterRect(Rect r) => new(X + ((Width - r.Width) / 2), Y + ((Height - r.Height) / 2), r.Width, r.Height);
}

public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
{
    public Thickness(double alle) : this(alle, alle, alle, alle)
    {
    }

    public Thickness(double waagerecht, double senkrecht) : this(waagerecht, senkrecht, waagerecht, senkrecht)
    {
    }

    public static Thickness operator +(Thickness a, Thickness b) => new(a.Left + b.Left, a.Top + b.Top, a.Right + b.Right, a.Bottom + b.Bottom);
}

public readonly record struct CornerRadius(double TopLeft, double TopRight, double BottomRight, double BottomLeft)
{
    public CornerRadius(double alle) : this(alle, alle, alle, alle)
    {
    }

    public CornerRadius(double oben, double unten) : this(oben, oben, unten, unten)
    {
    }
}

/// <summary>Farbe mit Deckkraft, 0 bis 255 je Kanal.</summary>
public readonly record struct Color(byte A, byte R, byte G, byte B)
{
    public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);
    public static Color FromRgb(byte r, byte g, byte b) => new(255, r, g, b);

    /// <summary>„#RGB“, „#RRGGBB“ oder „#AARRGGBB“.</summary>
    public static Color Parse(string s) => TryParse(s, out var f) ? f : throw new FormatException("Keine Farbe: " + s);

    public static bool TryParse(string? s, out Color farbe)
    {
        farbe = default;
        if (s is null || s.Length < 4 || s[0] != '#')
        {
            return false;
        }
        var h = s[1..];
        if (h.Length == 3)
        {
            h = string.Concat(h.Select(c => new string(c, 2)));
        }
        if (h.Length is not (6 or 8) || !uint.TryParse(h, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var w))
        {
            return false;
        }
        farbe = new Color(h.Length == 8 ? (byte)(w >> 24) : (byte)255, (byte)(w >> 16), (byte)(w >> 8), (byte)w);
        return true;
    }

    public override string ToString() => A == 255 ? $"#ff{R:x2}{G:x2}{B:x2}" : $"#{A:x2}{R:x2}{G:x2}{B:x2}";
}

public static class Colors
{
    public static readonly Color White = new(255, 255, 255, 255);
    public static readonly Color Black = new(255, 0, 0, 0);
    public static readonly Color Transparent = new(0, 255, 255, 255);
}

/// <summary>Fuellung einer Flaeche.</summary>
public interface IBrush
{
    double Opacity { get; }
}

public sealed class SolidColorBrush(Color farbe, double deckkraft = 1) : IBrush
{
    public SolidColorBrush() : this(Colors.Black)
    {
    }

    public Color Color { get; set; } = farbe;
    public double Opacity { get; set; } = deckkraft;
}

public readonly record struct GradientStop(Color Color, double Offset);

/// <summary>Verlauf zwischen zwei Farben, von (0..1) bis (0..1) der Flaeche.</summary>
public sealed class LinearGradientBrush(Color von, Color bis, bool schraeg = false) : IBrush
{
    public Color Von { get; } = von;
    public Color Bis { get; } = bis;
    public bool Schraeg { get; } = schraeg;
    public double Opacity { get; set; } = 1;
    public IReadOnlyList<GradientStop> GradientStops => [new(Von, 0), new(Bis, 1)];
}

public static class Brushes
{
    public static readonly IBrush White = new SolidColorBrush(Colors.White);
    public static readonly IBrush Black = new SolidColorBrush(Colors.Black);
    public static readonly IBrush Transparent = new SolidColorBrush(Colors.Transparent);
}

public enum PenLineCap
{
    Flat,
    Round,
    Square,
}

public enum PenLineJoin
{
    Miter,
    Round,
    Bevel,
}

/// <summary>Strichmuster in Strichbreiten (Strich, Luecke, ...).</summary>
public sealed class DashStyle(IEnumerable<double> dashes, double offset = 0)
{
    public IReadOnlyList<double> Dashes { get; } = [.. dashes];
    public double Offset { get; } = offset;
}

public interface IPen
{
    IBrush? Brush { get; }
    double Thickness { get; }
    DashStyle? DashStyle { get; }
    PenLineCap LineCap { get; }
    PenLineJoin LineJoin { get; }
}

public sealed class Pen(IBrush? brush = null, double thickness = 1, DashStyle? dashStyle = null, PenLineCap lineCap = PenLineCap.Flat,
    PenLineJoin lineJoin = PenLineJoin.Miter) : IPen
{
    public IBrush? Brush { get; init; } = brush;
    public double Thickness { get; init; } = thickness;
    public DashStyle? DashStyle { get; init; } = dashStyle;
    public PenLineCap LineCap { get; init; } = lineCap;
    public PenLineJoin LineJoin { get; init; } = lineJoin;
}

public enum FontWeight
{
    Normal = 400,
    Medium = 500,
    SemiBold = 600,
    Bold = 700,
}

public enum FontStyle
{
    Normal,
    Italic,
}

/// <summary>Schriftart: die Oberflaeche kennt genau eine (Roboto) und die Symbolschrift.</summary>
public sealed record FontFamily(string Name)
{
    public static readonly FontFamily Default = new("Roboto");
    public static readonly FontFamily Symbole = new("Symbole");
    public static readonly FontFamily Fest = new("Fest");
}

public readonly record struct Typeface(FontFamily FontFamily, FontStyle Style = FontStyle.Normal, FontWeight Weight = FontWeight.Normal)
{
    public bool Fett => (int)Weight >= 600;
}

public enum TextAlignment
{
    Left,
    Center,
    Right,
}

public enum TextWrapping
{
    NoWrap,
    Wrap,
}

public enum TextTrimming
{
    None,
    CharacterEllipsis,
}

public enum FlowDirection
{
    LeftToRight,
}

public enum HorizontalAlignment
{
    Stretch,
    Left,
    Center,
    Right,
}

public enum VerticalAlignment
{
    Stretch,
    Top,
    Center,
    Bottom,
}

public enum Orientation
{
    Horizontal,
    Vertical,
}

public enum Dock
{
    Left,
    Bottom,
    Right,
    Top,
}

/// <summary>Weicher Schatten unter einem Kasten („x y Weichheit Rand Farbe“).</summary>
public sealed record BoxShadows(double X, double Y, double Weich, double Rand, Color Farbe)
{
    public static BoxShadows Parse(string s)
    {
        var t = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double Z(int i) => double.Parse(t[i], CultureInfo.InvariantCulture);
        return new BoxShadows(Z(0), Z(1), Z(2), Z(3), Color.Parse(t[4]));
    }
}
