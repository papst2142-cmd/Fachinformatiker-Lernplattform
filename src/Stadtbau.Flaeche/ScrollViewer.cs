namespace Stadtbau.Bausteine;

public enum ScrollBarVisibility
{
    Disabled,
    Auto,
    Hidden,
    Visible,
}

/// <summary>Bereich mit Bildlauf: Mausrad, Finger, Ziehen an der Leiste und Tasten.</summary>
public class ScrollViewer : ContentControl
{
    /// <summary>Breite der Scrollleiste.</summary>
    public const double Leiste = 6;

    /// <summary>So weit rollt ein Schritt des Mausrads.</summary>
    public const double RadSchritt = 50;

    public static readonly Merkmal BringIntoViewOnFocusChangeProperty = new(nameof(BringIntoViewOnFocusChange), true);

    private Vector _versatz;
    private (IPointer Zeiger, double Anfang, double Ab)? _zug;

    public ScrollViewer() => ClipToBounds = true;

    public ScrollBarVisibility HorizontalScrollBarVisibility { get; set; } = ScrollBarVisibility.Disabled;
    public ScrollBarVisibility VerticalScrollBarVisibility { get; set; } = ScrollBarVisibility.Auto;
    public bool AllowAutoHide { get; set; } = true;
    public bool BringIntoViewOnFocusChange { get => Wert<bool>(BringIntoViewOnFocusChangeProperty); set => SetValue(BringIntoViewOnFocusChangeProperty, value); }

    /// <summary>Groesse des Inhalts.</summary>
    public Size Extent { get; private set; }

    /// <summary>Sichtbarer Bereich.</summary>
    public Size Viewport { get; private set; }

    public event EventHandler? ScrollChanged;

    public Vector Offset
    {
        get => _versatz;
        set
        {
            var neu = Begrenzt(value);
            if (neu == _versatz)
            {
                return;
            }
            _versatz = neu;
            InvalidateArrange();
            InvalidateVisual();
            ScrollChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private Vector Begrenzt(Vector v) => new(
        Math.Clamp(v.X, 0, Math.Max(0, Extent.Width - Viewport.Width)),
        Math.Clamp(v.Y, 0, Math.Max(0, Extent.Height - Viewport.Height)));

    /// <summary>Laesst sich in dieser Richtung ueberhaupt rollen?</summary>
    internal bool Rollbar(bool quer) => quer
        ? HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled && Extent.Width > Viewport.Width + 0.5
        : VerticalScrollBarVisibility != ScrollBarVisibility.Disabled && Extent.Height > Viewport.Height + 0.5;

    public void ScrollToHome() => Offset = default;

    public void ScrollToEnd() => Offset = new Vector(_versatz.X, double.MaxValue);

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var platz = verfuegbar.Deflate(Padding);
        Gezeigt?.Measure(new Size(
            HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? platz.Width : double.PositiveInfinity,
            VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? platz.Height : double.PositiveInfinity));
        return (Gezeigt?.DesiredSize ?? default).Inflate(Padding).Constrain(verfuegbar);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        var g = (Gezeigt?.DesiredSize ?? default).Inflate(Padding);
        var (altE, altV, altO) = (Extent, Viewport, _versatz);
        Viewport = platz;
        Extent = new Size(
            HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? platz.Width : Math.Max(platz.Width, g.Width),
            VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? platz.Height : Math.Max(platz.Height, g.Height));
        _versatz = Begrenzt(_versatz);
        Gezeigt?.Arrange(new Rect(-_versatz.X, -_versatz.Y, Extent.Width, Extent.Height).Deflate(Padding));
        if (altE != Extent || altV != Viewport || altO != _versatz)
        {
            InvalidateVisual();
            if (Wurzel is { } w)
            {
                w.NachAnordnen(() => ScrollChanged?.Invoke(this, EventArgs.Empty));
            }
        }
        return platz;
    }

    internal void Zeigen(Control ziel, Rect r)
    {
        if (Gezeigt is not { } inhalt || !ReferenceEquals(inhalt, ziel) && !inhalt.IsLogicalAncestorOf(ziel))
        {
            return;
        }
        UpdateLayout();
        if (ziel.TranslatePoint(r.TopLeft, this) is not { } p)
        {
            return;
        }
        var (x, y) = (_versatz.X, _versatz.Y);
        if (p.X < 0 || r.Width > Viewport.Width)
        {
            x += p.X;
        }
        else if (p.X + r.Width > Viewport.Width)
        {
            x += p.X + r.Width - Viewport.Width;
        }
        if (p.Y < 0 || r.Height > Viewport.Height)
        {
            y += p.Y;
        }
        else if (p.Y + r.Height > Viewport.Height)
        {
            y += p.Y + r.Height - Viewport.Height;
        }
        Offset = new Vector(x, y);
    }

    protected override bool Trifft(Point p) => Background is not null || Rollbar(false) || Rollbar(true);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        var d = e.Delta;
        if (e.KeyModifiers == KeyModifiers.Shift && d.X == 0)
        {
            d = new Vector(d.Y, 0);
        }
        var vorher = _versatz;
        Offset = _versatz - (d * RadSchritt);
        e.Handled = vorher != _versatz;
    }

    /// <summary>Lage des Griffs der senkrechten Leiste.</summary>
    internal Rect Griff
    {
        get
        {
            if (!Rollbar(false))
            {
                return default;
            }
            var laenge = Math.Max(24, Viewport.Height * Viewport.Height / Extent.Height);
            var weg = (Viewport.Height - laenge) * (_versatz.Y / Math.Max(1, Extent.Height - Viewport.Height));
            return new Rect(Viewport.Width - Leiste, weg, Leiste, laenge);
        }
    }

    /// <summary>Lage des Griffs der waagerechten Leiste.</summary>
    internal Rect GriffQuer
    {
        get
        {
            if (!Rollbar(true))
            {
                return default;
            }
            var laenge = Math.Max(24, Viewport.Width * Viewport.Width / Extent.Width);
            var weg = (Viewport.Width - laenge) * (_versatz.X / Math.Max(1, Extent.Width - Viewport.Width));
            return new Rect(weg, Viewport.Height - Leiste, laenge, Leiste);
        }
    }

    public override void RenderOben(DrawingContext c)
    {
        var farbe = Ressourcen.Holen("Pinsel.muted") as IBrush ?? Brushes.Black;
        foreach (var g in (ReadOnlySpan<Rect>)[Griff, GriffQuer])
        {
            if (g != default)
            {
                c.DrawRectangle(farbe, null, g.Deflate(1), 2);
            }
        }
        base.RenderOben(c);
    }

    /// <summary>Drueckt der Zeiger auf die Leiste? Dann zieht er den Griff (die Wurzel fragt vor allem anderen).</summary>
    internal bool LeisteFassen(PointerPressedEventArgs e)
    {
        var p = e.GetPosition(this);
        var g = Griff;
        if (g == default || e.Pointer.Type != PointerType.Mouse || !e.Properties.IsLeftButtonPressed || p.X < Viewport.Width - Leiste - 4 || p.X > Viewport.Width
            || p.Y < 0 || p.Y > Viewport.Height)
        {
            return false;
        }
        if (p.Y < g.Top || p.Y > g.Bottom)
        {
            // neben den Griff: eine Seite weiter
            Offset = _versatz.WithY(_versatz.Y + (p.Y < g.Top ? -Viewport.Height : Viewport.Height));
        }
        _zug = (e.Pointer, _versatz.Y, p.Y);
        e.Pointer.Capture(this);
        return true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (_zug is { } z && ReferenceEquals(z.Zeiger, e.Pointer))
        {
            var frei = Viewport.Height - Griff.Height;
            if (frei > 0)
            {
                Offset = _versatz.WithY(z.Anfang + ((e.GetPosition(this).Y - z.Ab) / frei * (Extent.Height - Viewport.Height)));
            }
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e) => _zug = null;

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => _zug = null;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var vorher = _versatz;
        var y = e.Key switch
        {
            Key.PageDown => _versatz.Y + (Viewport.Height * 0.9),
            Key.PageUp => _versatz.Y - (Viewport.Height * 0.9),
            Key.Home when e.KeyModifiers == KeyModifiers.Control => 0,
            Key.End when e.KeyModifiers == KeyModifiers.Control => double.MaxValue,
            _ => double.NaN,
        };
        if (!double.IsNaN(y))
        {
            Offset = _versatz.WithY(y);
            e.Handled = vorher != _versatz;
        }
    }
}
