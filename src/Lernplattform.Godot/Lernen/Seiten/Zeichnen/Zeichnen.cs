using System.Globalization;
using Godot;

namespace Lernplattform.GodotLernen.Seiten.Zeichnen;

// U3 (GU 73): kleine Zeichen-Grundlage mit den Namen der Avalonia-Zeichenbefehle, damit die gezeichneten Bilder des echten Formats
// (EchtBilder, EchtBilder2026, StruktogrammBild der App) mit derselben Rechnung im Godot-Teil stehen. Godot gegen Eigenbau: Godot zeichnet
// (DrawPolyline, DrawColoredPolygon, TextParagraph); hier steht nur die Uebersetzung (Striche mittig auf dem Rand wie Avalonia, Striche
// mit Luecken, Bogen nach SVG-Regel, Text mit Hoechstbreite). Keine eigene Rasterung.

/// <summary>Punkt wie Avalonia.Point.</summary>
internal readonly record struct Point(double X, double Y)
{
    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);

    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);

    public static Point operator *(Point a, double k) => new(a.X * k, a.Y * k);

    public static Point operator /(Point a, double k) => new(a.X / k, a.Y / k);

    internal Vector2 V => new((float)X, (float)Y);
}

/// <summary>Groesse wie Avalonia.Size.</summary>
internal readonly record struct Size(double Width, double Height)
{
    public static readonly Size Infinity = new(double.PositiveInfinity, double.PositiveInfinity);
}

/// <summary>Rechteck wie Avalonia.Rect.</summary>
internal readonly record struct Rect(double X, double Y, double Width, double Height)
{
    public Rect(Point a, Point b) : this(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y))
    {
    }

    public Rect(Point p, Size s) : this(p.X, p.Y, s.Width, s.Height)
    {
    }

    public Rect(Size s) : this(0, 0, s.Width, s.Height)
    {
    }

    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public Point TopLeft => new(X, Y);
    public Point TopRight => new(Right, Y);
    public Point BottomLeft => new(X, Bottom);
    public Point BottomRight => new(Right, Bottom);
    public Point Center => new(X + Width / 2, Y + Height / 2);
    public Point Position => TopLeft;
    public Size Size => new(Width, Height);

    public bool Contains(Point p) => p.X >= X && p.X <= Right && p.Y >= Y && p.Y <= Bottom;

    public Rect Inflate(double d) => new(X - d, Y - d, Width + 2 * d, Height + 2 * d);

    public Rect Deflate(double d) => Inflate(-d);

    public Rect Union(Rect r) => new(new Point(Math.Min(X, r.X), Math.Min(Y, r.Y)), new Point(Math.Max(Right, r.Right), Math.Max(Bottom, r.Bottom)));

    public bool Intersects(Rect r) => r.X < Right && X < r.Right && r.Y < Bottom && Y < r.Bottom;
}

/// <summary>Pinsel wie Avalonia.Media.IBrush (hier nur einfarbig).</summary>
internal interface IBrush
{
    Color Farbe { get; }
}

internal interface ISolidColorBrush : IBrush
{
    Color Color { get; }
}

internal sealed class SolidColorBrush(Color farbe, double deckkraft = 1) : ISolidColorBrush
{
    public Color Color { get; } = farbe;

    public Color Farbe => new(Color.R, Color.G, Color.B, Color.A * (float)deckkraft);
}

/// <summary>Feste Pinsel wie Avalonia.Media.Brushes (nur die, die die Bilder brauchen).</summary>
internal static class Brushes
{
    public static readonly IBrush White = new SolidColorBrush(Colors.White);
    public static readonly IBrush Transparent = new SolidColorBrush(Colors.Transparent);
}

internal enum PenLineCap
{
    Flat,
    Round,
    Square,
}

internal enum PenLineJoin
{
    Miter,
    Bevel,
    Round,
}

internal enum SweepDirection
{
    CounterClockwise,
    Clockwise,
}

internal enum TextAlignment
{
    Left,
    Center,
    Right,
}

internal enum TextTrimming
{
    None,
}

/// <summary>Strichmuster wie Avalonia.Media.DashStyle (Laengen in Strichdicken).</summary>
internal sealed class DashStyle(IReadOnlyList<double> dashes, double offset)
{
    public static readonly DashStyle Dash = new([2, 2], 1);

    public IReadOnlyList<double> Dashes { get; } = dashes;

    public double Offset { get; } = offset;
}

/// <summary>Stift wie Avalonia.Media.Pen.</summary>
internal sealed class Pen(IBrush? brush, double thickness = 1, DashStyle? dashStyle = null, PenLineCap lineCap = PenLineCap.Flat,
    PenLineJoin lineJoin = PenLineJoin.Miter)
{
    public IBrush? Brush { get; } = brush;
    public double Thickness { get; } = thickness;
    public DashStyle? DashStyle { get; set; } = dashStyle;
    public PenLineCap LineCap { get; } = lineCap;
    public PenLineJoin LineJoin { get; } = lineJoin;
}

/// <summary>Pfad wie Avalonia.Media.StreamGeometry (Figuren aus Strecken und Kreisboegen).</summary>
internal sealed class StreamGeometry
{
    internal readonly List<(List<Vector2> Punkte, bool Zu)> Figuren = [];

    public StreamGeometryContext Open() => new(this);
}

internal sealed class StreamGeometryContext(StreamGeometry g) : IDisposable
{
    private List<Vector2>? _jetzt;

    public void BeginFigure(Point start, bool isFilled)
    {
        _jetzt = [start.V];
        g.Figuren.Add((_jetzt, false));
    }

    public void LineTo(Point p) => _jetzt!.Add(p.V);

    /// <summary>Kreisbogen nach der SVG-Regel (Endpunkt, Radius, grosser Bogen, Drehsinn); Ellipsen ohne Drehung.</summary>
    public void ArcTo(Point ende, Size radius, double drehung, bool grosserBogen, SweepDirection richtung)
    {
        var a = _jetzt![^1];
        var b = ende.V;
        var rx = (float)radius.Width;
        var ry = (float)radius.Height;
        if (rx <= 0 || ry <= 0 || a.IsEqualApprox(b))
        {
            _jetzt.Add(b);
            return;
        }
        // in den Einheitskreis, Mittelpunkt nach SVG 1.1 Anhang F.6.5
        var p1 = new Vector2((a.X - b.X) / 2 / rx, (a.Y - b.Y) / 2 / ry);
        var l = p1.LengthSquared();
        if (l > 1)
        {
            var s = Mathf.Sqrt(l);
            rx *= s;
            ry *= s;
            p1 /= s;
            l = 1;
        }
        var faktor = Mathf.Sqrt(Math.Max(0, (1 - l) / l)) * (grosserBogen == (richtung == SweepDirection.Clockwise) ? -1 : 1);
        var c1 = new Vector2(-p1.Y, p1.X) * faktor;
        var mitte = new Vector2(c1.X * rx + (a.X + b.X) / 2, c1.Y * ry + (a.Y + b.Y) / 2);
        var w1 = Mathf.Atan2((p1.Y - c1.Y), (p1.X - c1.X));
        var w2 = Mathf.Atan2((-p1.Y - c1.Y), (-p1.X - c1.X));
        var dw = w2 - w1;
        if (richtung == SweepDirection.Clockwise && dw < 0)
        {
            dw += Mathf.Tau;
        }
        else if (richtung == SweepDirection.CounterClockwise && dw > 0)
        {
            dw -= Mathf.Tau;
        }
        var schritte = Math.Max(4, (int)(Math.Abs(dw) / Mathf.Tau * 64));
        for (var i = 1; i <= schritte; i++)
        {
            var w = w1 + dw * i / schritte;
            _jetzt.Add(mitte + new Vector2(Mathf.Cos(w) * rx, Mathf.Sin(w) * ry));
        }
    }

    public void EndFigure(bool isClosed) => g.Figuren[^1] = (g.Figuren[^1].Punkte, isClosed);

    public void Dispose()
    {
    }
}

/// <summary>
/// Text wie Avalonia.Media.FormattedText: Schrift der Lernseiten (AppStil.Schrift; Godot setzt die Glyphen in ganzen Groessen), mit
/// Hoechstbreite umbrochen und ausgerichtet; Breite und Hoehe wie dort (Breite der breitesten Zeile, Hoehe aller Zeilen). GU 74: Zeilen
/// wie Avalonia nach den hhea-Werten von Roboto (Zeile 1,1719 x Groesse, Grundlinie 0,9277 x Groesse unter dem Zeilenanfang) mit der
/// ungerundeten Groesse; vorher zaehlte Godots TextParagraph (bei 10,8 = 11 Punkten nur 11 statt 12,66 hoch): Netzplan-Knoten, Tabellen
/// und Beschriftungen der Bilder standen niedriger als in der App.
/// </summary>
internal sealed class FormattedText
{
    /// <summary>Zeilenhoehe je Schriftgroesse (Roboto hhea: (1900 + 500) / 2048), wie Avalonia und AppStil.Schrift.</summary>
    private const double ZeileJeGroesse = 2400.0 / 2048;

    /// <summary>Abstand der Grundlinie vom Zeilenanfang je Schriftgroesse (Roboto hhea: 1900 / 2048).</summary>
    private const double ObenJeGroesse = 1900.0 / 2048;

    private readonly TextParagraph _absatz = new();
    private readonly string _text;
    private readonly Font _schrift;
    private readonly int _groesse;
    private readonly double _genau;
    private double _hoechstbreite = double.PositiveInfinity;
    private TextAlignment _ausrichtung = TextAlignment.Left;

    public FormattedText(string text, double groesse, bool fett, IBrush? farbe)
    {
        _text = text;
        _genau = Math.Max(1, groesse);
        _groesse = Math.Max(1, (int)Math.Round(groesse));
        _schrift = AppStil.Schrift(_groesse, fett);
        Farbe = farbe?.Farbe ?? Colors.Black;
        Bauen();
    }

    public Color Farbe { get; }

    public double MaxTextWidth
    {
        get => _hoechstbreite;
        set
        {
            _hoechstbreite = value;
            Bauen();
        }
    }

    public TextAlignment TextAlignment
    {
        get => _ausrichtung;
        set
        {
            _ausrichtung = value;
            Bauen();
        }
    }

    public TextTrimming Trimming { get; set; }

    public double Width { get; private set; }

    public double Height { get; private set; }

    private void Bauen()
    {
        _absatz.Clear();
        _absatz.AddString(_text, _schrift, _groesse);
        _absatz.BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound;
        _absatz.Width = double.IsInfinity(_hoechstbreite) || _hoechstbreite <= 0 ? -1 : (float)_hoechstbreite;
        _absatz.Alignment = _ausrichtung switch
        {
            TextAlignment.Center => HorizontalAlignment.Center,
            TextAlignment.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left,
        };
        var breite = 0f;
        for (var i = 0; i < _absatz.GetLineCount(); i++)
        {
            breite = Math.Max(breite, _absatz.GetLineWidth(i));
        }
        Width = breite;
        Height = _absatz.GetLineCount() * ZeileJeGroesse * _genau;
    }

    /// <summary>
    /// Je Zeile gezeichnet (Grundlinie wie Avalonia bei Zeile x 1,1719 + 0,9277 Groessen), ausgerichtet wie TextParagraph.Draw
    /// (mittig abgerundet auf ganze Punkte in der Hoechstbreite).
    /// </summary>
    internal void Zeichnen(Rid flaeche, Point oben)
    {
        var breite = _absatz.Width;
        for (var i = 0; i < _absatz.GetLineCount(); i++)
        {
            var x = oben.X;
            if (breite > 0)
            {
                x += _ausrichtung switch
                {
                    TextAlignment.Center => Math.Floor((breite - _absatz.GetLineWidth(i)) / 2),
                    TextAlignment.Right => breite - _absatz.GetLineWidth(i),
                    _ => 0,
                };
            }
            var grundlinie = oben.Y + i * ZeileJeGroesse * _genau + ObenJeGroesse * _genau;
            _absatz.DrawLine(flaeche, new Vector2((float)x, (float)(grundlinie - _absatz.GetLineAscent(i))), i, Farbe);
        }
    }

    public override string ToString() => _text;
}

/// <summary>Zeichenflaeche wie Avalonia.Media.DrawingContext ueber einem Godot-Control (Striche mittig auf dem Rand).</summary>
internal sealed class DrawingContext(CanvasItem flaeche)
{
    public void DrawLine(Pen pen, Point a, Point b) => Strich(pen, [a.V, b.V], false);

    public void DrawRectangle(IBrush? brush, Pen? pen, Rect r, double rx = 0, double ry = 0)
    {
        var punkte = rx <= 0 && ry <= 0
            ? new List<Vector2> { new((float)r.X, (float)r.Y), new((float)r.Right, (float)r.Y), new((float)r.Right, (float)r.Bottom), new((float)r.X, (float)r.Bottom) }
            : RundesRechteck(r, Math.Min(rx, r.Width / 2), Math.Min(ry, r.Height / 2));
        Form(brush, pen, punkte);
    }

    public void FillRectangle(IBrush brush, Rect r) => DrawRectangle(brush, null, r);

    public void DrawEllipse(IBrush? brush, Pen? pen, Point mitte, double rx, double ry)
    {
        var punkte = new List<Vector2>(72);
        for (var i = 0; i < 72; i++)
        {
            var w = Mathf.Tau * i / 72;
            punkte.Add(new Vector2((float)(mitte.X + Math.Cos(w) * rx), (float)(mitte.Y + Math.Sin(w) * ry)));
        }
        Form(brush, pen, punkte);
    }

    public void DrawGeometry(IBrush? brush, Pen? pen, StreamGeometry g)
    {
        foreach (var (punkte, zu) in g.Figuren)
        {
            if (brush is not null && punkte.Count >= 3)
            {
                Fuellen(brush, punkte);
            }
            if (pen is not null && punkte.Count >= 2)
            {
                Strich(pen, zu ? [.. punkte, punkte[0]] : punkte, zu);
            }
        }
    }

    public void DrawText(FormattedText text, Point oben) => text.Zeichnen(flaeche.GetCanvasItem(), oben);

    private void Form(IBrush? brush, Pen? pen, List<Vector2> punkte)
    {
        if (brush is not null)
        {
            Fuellen(brush, punkte);
        }
        if (pen is not null)
        {
            Strich(pen, [.. punkte, punkte[0]], true);
        }
    }

    private void Fuellen(IBrush brush, List<Vector2> punkte)
    {
        if (brush.Farbe.A <= 0)
        {
            return;
        }
        var dreiecke = Geometry2D.TriangulatePolygon([.. punkte]);
        if (dreiecke.Length == 0)
        {
            flaeche.DrawColoredPolygon([.. punkte], brush.Farbe);
            return;
        }
        // eine Farbe fuer alle Ecken (Godot verlangt genau eine Farbe oder eine je Punkt)
        RenderingServer.CanvasItemAddTriangleArray(flaeche.GetCanvasItem(), dreiecke, [.. punkte], [brush.Farbe]);
    }

    private void Strich(Pen pen, List<Vector2> punkte, bool zu)
    {
        if (pen.Brush is null || pen.Thickness <= 0 || pen.Brush.Farbe.A <= 0)
        {
            return;
        }
        var farbe = pen.Brush.Farbe;
        var dicke = (float)pen.Thickness;
        if (pen.DashStyle is { } muster && muster.Dashes.Count > 0)
        {
            foreach (var stueck in Stuecke(punkte, muster, dicke))
            {
                flaeche.DrawPolyline([.. stueck], farbe, dicke, true);
            }
            return;
        }
        flaeche.DrawPolyline([.. punkte], farbe, dicke, true);
        if (pen.LineCap == PenLineCap.Round || pen.LineJoin == PenLineJoin.Round || zu)
        {
            // runde Enden und Ecken; geschlossene Figuren ohne Kerbe an den Ecken
            foreach (var p in punkte)
            {
                flaeche.DrawCircle(p, dicke / 2, farbe, true, -1, true);
            }
        }
    }

    /// <summary>Linienzug in Striche nach dem Muster (Laengen mal Dicke) zerlegen.</summary>
    private static IEnumerable<List<Vector2>> Stuecke(List<Vector2> punkte, DashStyle muster, float dicke)
    {
        var laengen = muster.Dashes.Select(d => (float)Math.Max(0.01, d * dicke)).ToArray();
        var stelle = 0;
        var rest = laengen[0];
        var an = true;
        // Versatz des Musters (Offset in Strichdicken wie Avalonia): so weit im Muster vorgehen, bevor gezeichnet wird
        var versatz = (float)(muster.Offset * dicke) % laengen.Sum();
        while (versatz > 0)
        {
            if (versatz < rest)
            {
                rest -= versatz;
                break;
            }
            versatz -= rest;
            an = !an;
            stelle = (stelle + 1) % laengen.Length;
            rest = laengen[stelle];
        }
        List<Vector2>? jetzt = an ? [punkte[0]] : null;
        for (var i = 1; i < punkte.Count; i++)
        {
            var a = punkte[i - 1];
            var b = punkte[i];
            var strecke = a.DistanceTo(b);
            var weg = 0f;
            while (strecke - weg > rest)
            {
                weg += rest;
                var p = a.Lerp(b, weg / strecke);
                if (an)
                {
                    jetzt!.Add(p);
                    yield return jetzt;
                    jetzt = null;
                }
                else
                {
                    jetzt = [p];
                }
                an = !an;
                stelle = (stelle + 1) % laengen.Length;
                rest = laengen[stelle];
            }
            rest -= strecke - weg;
            if (an)
            {
                jetzt!.Add(b);
            }
        }
        if (an && jetzt is { Count: >= 2 })
        {
            yield return jetzt;
        }
    }

    private static List<Vector2> RundesRechteck(Rect r, double rx, double ry)
    {
        var punkte = new List<Vector2>(40);
        void Ecke(double mx, double my, double von)
        {
            for (var i = 0; i <= 8; i++)
            {
                var w = von + Math.PI / 2 * i / 8;
                punkte.Add(new Vector2((float)(mx + Math.Cos(w) * rx), (float)(my + Math.Sin(w) * ry)));
            }
        }
        Ecke(r.Right - rx, r.Y + ry, -Math.PI / 2);
        Ecke(r.Right - rx, r.Bottom - ry, 0);
        Ecke(r.X + rx, r.Bottom - ry, Math.PI / 2);
        Ecke(r.X + rx, r.Y + ry, Math.PI);
        return punkte;
    }
}

internal static class ZeichnenText
{
    public static string Zahl(double z) => z.ToString(CultureInfo.InvariantCulture);
}
