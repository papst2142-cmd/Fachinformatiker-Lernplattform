namespace Stadtbau.Bausteine;

/// <summary>Form aus Linien, Boegen sind schon in Punkte aufgeloest.</summary>
public abstract class Geometry
{
    public abstract IReadOnlyList<(IReadOnlyList<Point> Punkte, bool Gefuellt, bool Geschlossen)> Zuege { get; }

    public static Geometry Parse(string s) => Pfadtext.Lesen(s);

    public Rect Bounds
    {
        get
        {
            var alle = Zuege.SelectMany(z => z.Punkte).ToList();
            return alle.Count == 0 ? default : new Rect(new Point(alle.Min(p => p.X), alle.Min(p => p.Y)), new Point(alle.Max(p => p.X), alle.Max(p => p.Y)));
        }
    }
}

public sealed class StreamGeometry : Geometry
{
    private readonly List<(IReadOnlyList<Point>, bool, bool)> _zuege = [];

    public override IReadOnlyList<(IReadOnlyList<Point> Punkte, bool Gefuellt, bool Geschlossen)> Zuege => _zuege;

    public StreamGeometryContext Open() => new(_zuege);
}

public enum SweepDirection
{
    CounterClockwise,
    Clockwise,
}

public sealed class StreamGeometryContext(List<(IReadOnlyList<Point>, bool, bool)> ziel) : IDisposable
{
    private List<Point> _punkte = [];
    private bool _gefuellt;

    public void BeginFigure(Point start, bool isFilled = true)
    {
        _punkte = [start];
        _gefuellt = isFilled;
    }

    public void LineTo(Point p) => _punkte.Add(p);

    public void QuadraticBezierTo(Point c, Point p)
    {
        var a = _punkte[^1];
        for (var i = 1; i <= 12; i++)
        {
            var t = i / 12.0;
            _punkte.Add((a * ((1 - t) * (1 - t))) + (c * (2 * t * (1 - t))) + (p * (t * t)));
        }
    }

    public void CubicBezierTo(Point c1, Point c2, Point p)
    {
        var a = _punkte[^1];
        for (var i = 1; i <= 16; i++)
        {
            var t = i / 16.0;
            var u = 1 - t;
            _punkte.Add((a * (u * u * u)) + (c1 * (3 * t * u * u)) + (c2 * (3 * t * t * u)) + (p * (t * t * t)));
        }
    }

    public void ArcTo(Point p, Size radius, double winkel, bool grosserBogen, SweepDirection richtung) =>
        _punkte.AddRange(Pfadtext.Bogen(_punkte[^1], p, radius.Width, radius.Height, grosserBogen, richtung == SweepDirection.Clockwise));

    public void EndFigure(bool isClosed)
    {
        ziel.Add((_punkte, _gefuellt, isClosed));
        _punkte = [];
    }

    public void Dispose()
    {
    }
}

/// <summary>
/// Zeichenbefehle einer Flaeche. Godot setzt sie um; <see cref="Mitschrift"/> schreibt sie fuer Tests mit. Der Ursprung ist die linke
/// obere Ecke des Elements.
/// </summary>
public abstract class DrawingContext
{
    /// <summary>Rechteck mit runden Ecken; <paramref name="ecken"/> links oben, rechts oben, rechts unten, links unten.</summary>
    protected abstract void Kasten(IBrush? fuellung, IPen? rand, Rect r, CornerRadius ecken);

    protected abstract void Oval(IBrush? fuellung, IPen? rand, Point mitte, double rx, double ry);

    protected abstract void Zug(IBrush? fuellung, IPen? rand, IReadOnlyList<Point> punkte, bool geschlossen);

    protected abstract void Schrift(IBrush farbe, Typeface schrift, double groesse, string text, Point grundlinie);

    protected abstract void Bild(Bitmap bild, Rect von, Rect nach);

    /// <summary>Bild, das nur die Zeichenschicht kennt (<see cref="FremdFlaeche"/>); ohne sie bleibt der Platz leer.</summary>
    public virtual void DrawFremd(object bild, Rect nach)
    {
    }

    /// <summary>Neuer Zustand: Verschiebung, Deckkraft, Beschnitt.</summary>
    protected abstract void Hinein(Vector schub, double massstab, double deckkraft, Rect? beschnitt);

    protected abstract void Heraus();

    public void FillRectangle(IBrush fuellung, Rect r, float ecke = 0) => Kasten(fuellung, null, r, new CornerRadius(ecke));

    public void DrawRectangle(IBrush? fuellung, IPen? rand, Rect r, double rx = 0, double ry = 0) => Kasten(fuellung, rand, r, new CornerRadius(rx));

    public void DrawRectangle(IPen rand, Rect r, float ecke = 0) => Kasten(null, rand, r, new CornerRadius(ecke));

    public void DrawRectangle(IBrush? fuellung, IPen? rand, Rect r, CornerRadius ecken) => Kasten(fuellung, rand, r, ecken);

    public void DrawEllipse(IBrush? fuellung, IPen? rand, Point mitte, double rx, double ry) => Oval(fuellung, rand, mitte, rx, ry);

    public void DrawLine(IPen stift, Point a, Point b) => Zug(null, stift, [a, b], false);

    public void DrawGeometry(IBrush? fuellung, IPen? rand, Geometry form)
    {
        foreach (var (punkte, gefuellt, zu) in form.Zuege)
        {
            Zug(gefuellt ? fuellung : null, rand, punkte, zu);
        }
    }

    public void DrawText(FormattedText t, Point ort)
    {
        if (t.Farbe is null)
        {
            return;
        }
        var (hoehe, grund) = Textmesser.Aktuell.Zeile(t.Schrift, t.Groesse);
        var breite = double.IsInfinity(t.MaxTextWidth) ? t.Width : t.MaxTextWidth;
        for (var i = 0; i < t.Zeilen.Count; i++)
        {
            var z = t.Zeilen[i];
            var x = t.TextAlignment switch { TextAlignment.Center => (breite - z.Breite) / 2, TextAlignment.Right => breite - z.Breite, _ => 0 };
            Zeile(t.Farbe, t.Schrift, t.Groesse, z.Text, new Point(ort.X + x, ort.Y + (i * hoehe) + grund));
        }
    }

    /// <summary>Eine Zeile Text auf ihrer Grundlinie.</summary>
    public void Zeile(IBrush farbe, Typeface schrift, double groesse, string text, Point grundlinie)
    {
        if (text.Length > 0)
        {
            Schrift(farbe, schrift, groesse, text, grundlinie);
        }
    }

    public void DrawImage(IImage bild, Rect nach) => DrawImage(bild, new Rect(bild.Size), nach);

    public void DrawImage(IImage bild, Rect von, Rect nach)
    {
        if (bild is Ausschnitt a)
        {
            Bild(a.Ganz, von.Translate(a.Feld.Position), nach);
        }
        else
        {
            Bild((Bitmap)bild, von, nach);
        }
    }

    public IDisposable PushOpacity(double deckkraft) => Zustand(default, 1, deckkraft, null);

    public IDisposable PushClip(Rect r) => Zustand(default, 1, 1, r);

    public IDisposable PushSchub(Vector v, double massstab = 1) => Zustand(v, massstab, 1, null);

    private Ende Zustand(Vector schub, double massstab, double deckkraft, Rect? beschnitt)
    {
        Hinein(schub, massstab, deckkraft, beschnitt);
        return new Ende(this);
    }

    private sealed class Ende(DrawingContext c) : IDisposable
    {
        public void Dispose() => c.Heraus();
    }
}

/// <summary>Bild (PNG) zum Zeichnen; das Programm haengt daran, was es zum Zeichnen braucht.</summary>
public interface IImage
{
    Size Size { get; }
}

/// <summary>Teil eines Bildes (ein Feld des Katalogs).</summary>
public sealed class Ausschnitt(Bitmap ganz, Rect feld) : IImage
{
    public Bitmap Ganz { get; } = ganz;
    public Rect Feld { get; } = feld;
    public Size Size => Feld.Size;
}

/// <summary>Bild aus Bilddaten (PNG).</summary>
public sealed class Bitmap : IImage, IDisposable
{
    public Bitmap(Stream daten)
    {
        using var m = new MemoryStream();
        daten.CopyTo(m);
        Daten = m.ToArray();
        // Breite und Hoehe stehen im Kopf jeder PNG-Datei (Byte 16 bis 23)
        static int Zahl(byte[] d, int ab) => (d[ab] << 24) | (d[ab + 1] << 16) | (d[ab + 2] << 8) | d[ab + 3];
        if (Daten.Length < 24 || Daten[0] != 0x89 || Daten[1] != 0x50)
        {
            throw new InvalidDataException("Kein PNG-Bild");
        }
        Size = new Size(Zahl(Daten, 16), Zahl(Daten, 20));
    }

    public byte[] Daten { get; }
    public Size Size { get; }

    /// <summary>Vom Programm angehaengte Textur (Godot), freigegeben mit dem Bild.</summary>
    public IDisposable? Anhang { get; set; }

    public void Dispose()
    {
        Anhang?.Dispose();
        Anhang = null;
    }
}

/// <summary>Schreibt alle Zeichenbefehle als Textzeilen mit (Tests: gleiches Bild = gleiche Zeilen).</summary>
public sealed class Mitschrift : DrawingContext
{
    public List<string> Zeilen { get; } = [];

    private static string F(IBrush? b) => b switch
    {
        SolidColorBrush s => FormattableString.Invariant($"{s.Color}*{s.Opacity:0.###}"),
        LinearGradientBrush v => $"{v.Von}>{v.Bis}",
        _ => "-",
    };

    private static string S(IPen? p) => p is null ? "-"
        : FormattableString.Invariant($"{F(p.Brush)}/{p.Thickness:0.###}/{p.LineCap}/{p.LineJoin}/{(p.DashStyle is { } d ? string.Join('_', d.Dashes.Select(x => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))) : "")}");

    private static string P(Point p) => FormattableString.Invariant($"{p.X:0.###},{p.Y:0.###}");

    protected override void Kasten(IBrush? fuellung, IPen? rand, Rect r, CornerRadius ecken) =>
        Zeilen.Add($"Kasten {F(fuellung)} {S(rand)} {P(r.TopLeft)} {P(r.BottomRight)} {FormattableString.Invariant($"{ecken.TopLeft:0.###}")}");

    protected override void Oval(IBrush? fuellung, IPen? rand, Point mitte, double rx, double ry) =>
        Zeilen.Add($"Oval {F(fuellung)} {S(rand)} {P(mitte)} {P(new Point(rx, ry))}");

    protected override void Zug(IBrush? fuellung, IPen? rand, IReadOnlyList<Point> punkte, bool geschlossen) =>
        Zeilen.Add($"Zug {F(fuellung)} {S(rand)} {(geschlossen ? "zu" : "offen")} {string.Join(' ', punkte.Select(P))}");

    protected override void Schrift(IBrush farbe, Typeface schrift, double groesse, string text, Point grundlinie) =>
        Zeilen.Add($"Text {F(farbe)} {(schrift.Fett ? "fett" : "normal")} {FormattableString.Invariant($"{groesse:0.###}")} {P(grundlinie)} {text}");

    protected override void Bild(Bitmap bild, Rect von, Rect nach) => Zeilen.Add($"Bild {P(nach.TopLeft)} {P(nach.BottomRight)}");

    protected override void Hinein(Vector schub, double massstab, double deckkraft, Rect? beschnitt) =>
        Zeilen.Add(FormattableString.Invariant($"Hinein {schub.X:0.###},{schub.Y:0.###} {massstab:0.###} {deckkraft:0.###} {(beschnitt is { } b ? P(b.TopLeft) + " " + P(b.BottomRight) : "")}"));

    protected override void Heraus() => Zeilen.Add("Heraus");
}
