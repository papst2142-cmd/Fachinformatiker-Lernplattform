namespace Stadtbau.Bausteine;

/// <summary>Knopf: Klick per Maus, Finger, Eingabe- oder Leertaste.</summary>
public class Button : ContentControl
{
    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent = new("Click", RoutingStrategies.Bubble);

    /// <summary>Kleinste Hoehe aller Bedienelemente: am PC 32, bei Fingerbedienung 44 (setzt das Programm).</summary>
    public static double Bedienhoehe { get; set; } = 32;

    private bool _gedrueckt;

    public Button() => Focusable = true;

    public event EventHandler<RoutedEventArgs> Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }

    public bool IsPressed
    {
        get => _gedrueckt;
        private set
        {
            if (_gedrueckt != value)
            {
                _gedrueckt = value;
                InvalidateVisual();
            }
        }
    }

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == BackgroundProperty ? Ressourcen.Holen("Pinsel.card_alt")
            : m == BorderBrushProperty ? Ressourcen.Holen("Pinsel.border_hi")
            : m == BorderThicknessProperty ? new Thickness(1)
            : m == CornerRadiusProperty ? new CornerRadius(8)
            : m == PaddingProperty ? new Thickness(10, 5)
            : m == ForegroundProperty ? Ressourcen.Holen("Pinsel.text")
            : m == HorizontalContentAlignmentProperty ? HorizontalAlignment.Center
            : m == VerticalContentAlignmentProperty ? VerticalAlignment.Center
            : m == HorizontalAlignmentProperty ? HorizontalAlignment.Left
            : m == VerticalAlignmentProperty ? VerticalAlignment.Center
            : m == MinHeightProperty ? Bedienhoehe : null;
        return wert is not null;
    }

    protected override bool Trifft(Point p) => true;

    /// <summary>Gesperrte Knoepfe sind blass.</summary>
    protected internal override double Blass => IsEnabled || GesperrtWieFreiFuerTests ? 1 : GesperrtBlass;

    /// <summary>Deckkraft gesperrter Knoepfe und Schalter (Schrift und Flaeche zusammen).</summary>
    public const double GesperrtBlass = 0.25;

    /// <summary>Gegenprobe des Start-Tests: gesperrte Knoepfe sehen aus wie freie.</summary>
    internal static bool GesperrtWieFreiFuerTests { get; set; }

    public override void Render(DrawingContext c)
    {
        base.Render(c);
        Ueberzug(c, new Rect(Bounds.Size), CornerRadius);
    }

    /// <summary>Zeigen und Druecken: ein Hauch der Schriftfarbe darueber.</summary>
    protected void Ueberzug(DrawingContext c, Rect r, CornerRadius ecken)
    {
        if ((IsPointerOver || _gedrueckt) && IsEffectivelyEnabled && Ressourcen.Holen("Pinsel.text") is SolidColorBrush t)
        {
            Kasten.Zeichnen(c, r, new SolidColorBrush(t.Color, _gedrueckt ? 0.16 : 0.07), null, default, ecken);
        }
    }

    protected virtual void OnClick() => RaiseEvent(new RoutedEventArgs(ClickEvent));

    /// <summary>Klick ohne Zeiger (Screenreader, Tests).</summary>
    public void Ausloesen()
    {
        if (IsEffectivelyEnabled)
        {
            OnClick();
        }
    }

    /// <summary>Beim Ziehen mit dem Finger darf ein Bildlauf darueber den Zeiger uebernehmen.</summary>
    protected internal override bool GibtZeigerAb => true;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
        {
            IsPressed = true;
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (ReferenceEquals(e.Pointer.Captured, this))
        {
            IsPressed = new Rect(Bounds.Size).Contains(e.GetPosition(this));
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (!_gedrueckt || e.InitialPressMouseButton != MouseButton.Left)
        {
            return;
        }
        IsPressed = false;
        e.Pointer.Capture(null);
        e.Handled = true;
        if (new Rect(Bounds.Size).Contains(e.GetPosition(this)))
        {
            OnClick();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => IsPressed = false;

    protected override void OnPointerEntered(PointerEventArgs e) => InvalidateVisual();

    protected override void OnPointerExited(PointerEventArgs e) => InvalidateVisual();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = true;
            OnClick();
        }
        else if (e.Key == Key.Space && e.KeyModifiers == KeyModifiers.None)
        {
            IsPressed = true;
            e.Handled = true;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Space && _gedrueckt)
        {
            IsPressed = false;
            e.Handled = true;
            OnClick();
        }
    }

    protected override void OnLostFocus(RoutedEventArgs e) => IsPressed = false;
}

/// <summary>Knopf mit Zustand an oder aus.</summary>
public class ToggleButton : Button
{
    public static readonly Merkmal IsCheckedProperty = new(nameof(IsChecked), false, Wirkung.Zeichnen);
    public static readonly RoutedEvent<RoutedEventArgs> IsCheckedChangedEvent = new("IsCheckedChanged", RoutingStrategies.Bubble);

    public bool? IsChecked { get => (bool?)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }

    public event EventHandler<RoutedEventArgs> IsCheckedChanged { add => AddHandler(IsCheckedChangedEvent, value); remove => RemoveHandler(IsCheckedChangedEvent, value); }

    protected override bool Stil(Merkmal m, out object? wert)
    {
        if ((m == BackgroundProperty || m == ForegroundProperty) && IsChecked == true)
        {
            wert = Ressourcen.Holen(m == BackgroundProperty ? "VerlaufW.primary" : "Pinsel.on_accent");
            return wert is not null;
        }
        return base.Stil(m, out wert);
    }

    protected virtual void Umschalten() => IsChecked = IsChecked != true;

    protected override void OnClick()
    {
        Umschalten();
        base.OnClick();
    }

    protected override void OnPropertyChanged(MerkmalGeaendert e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsCheckedProperty)
        {
            RaiseEvent(new RoutedEventArgs(IsCheckedChangedEvent));
        }
    }
}

/// <summary>Gemeinsames von Haken, Punkt und Schalter: ein Zeichen links neben dem Inhalt, kein Knopfkasten.</summary>
public abstract class Ankreuzer : ToggleButton
{
    protected virtual double Zeichenbreite => Zeichen;

    protected double Zeichen => Math.Round(FontSize * 1.3);

    protected override Thickness Beiseite => new(Zeichenbreite + 8, 0, 0, 0);

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == BackgroundProperty ? null
            : m == BorderThicknessProperty ? default(Thickness)
            : m == PaddingProperty ? new Thickness(0, 3)
            : m == HorizontalContentAlignmentProperty ? HorizontalAlignment.Left
            : m == ForegroundProperty ? Ressourcen.Holen("Pinsel.text") : this;
        return !ReferenceEquals(wert, this) || base.Stil(m, out wert);
    }

    protected static IBrush? P(string name) => Ressourcen.Holen("Pinsel." + name) as IBrush;

    protected Rect Feld => new(Padding.Left, Math.Round((Bounds.Height - Zeichen) / 2), Zeichenbreite, Zeichen);

    protected abstract void ZeichenMalen(DrawingContext c, Rect r);

    public override void Render(DrawingContext c)
    {
        if (Background is { } b)
        {
            c.FillRectangle(b, new Rect(Bounds.Size), 8);
        }
        ZeichenMalen(c, Feld);
    }
}

public class CheckBox : Ankreuzer
{
    protected override void ZeichenMalen(DrawingContext c, Rect r)
    {
        var an = IsChecked == true;
        c.DrawRectangle(an ? P("accent") : P("card"), new Pen(P(an ? "accent" : "muted"), 1.5), r.Deflate(1), 4, 4);
        if (an)
        {
            var h = new StreamGeometry();
            using (var g = h.Open())
            {
                g.BeginFigure(new Point(r.X + (r.Width * 0.27), r.Y + (r.Height * 0.52)), false);
                g.LineTo(new Point(r.X + (r.Width * 0.43), r.Y + (r.Height * 0.68)));
                g.LineTo(new Point(r.X + (r.Width * 0.74), r.Y + (r.Height * 0.34)));
                g.EndFigure(false);
            }
            c.DrawGeometry(null, new Pen(P("on_accent") ?? Brushes.White, 2, null, PenLineCap.Round, PenLineJoin.Round), h);
        }
        Ueberzug(c, r, new CornerRadius(4));
    }
}

public class RadioButton : Ankreuzer
{
    public string? GroupName { get; set; }

    protected override void Umschalten() => IsChecked = true;

    protected override void OnPropertyChanged(MerkmalGeaendert e)
    {
        if (e.Property == IsCheckedProperty && IsChecked == true)
        {
            AndereAus();
        }
        base.OnPropertyChanged(e);
    }

    protected override void OnAttachedToVisualTree()
    {
        if (IsChecked == true)
        {
            AndereAus();
        }
    }

    /// <summary>Mit Gruppennamen im ganzen Fenster, ohne unter den Geschwistern nur eins an.</summary>
    private void AndereAus()
    {
        var oben = (Control?)Wurzel ?? this.GetLogicalAncestors().LastOrDefault();
        var alle = GroupName is null ? Parent?.Kinder.OfType<RadioButton>() : oben?.GetVisualDescendants().OfType<RadioButton>();
        foreach (var r in (alle ?? []).Where(r => !ReferenceEquals(r, this) && r.GroupName == GroupName && r.IsChecked == true).ToList())
        {
            r.IsChecked = false;
        }
    }

    protected override void ZeichenMalen(DrawingContext c, Rect r)
    {
        var an = IsChecked == true;
        var halb = (r.Height / 2) - 1;
        c.DrawEllipse(P("card"), new Pen(P(an ? "accent" : "muted"), an ? 2 : 1.5), r.Center, halb, halb);
        if (an)
        {
            c.DrawEllipse(P("accent"), null, r.Center, halb * 0.5, halb * 0.5);
        }
        Ueberzug(c, r, new CornerRadius(r.Height / 2));
    }
}

/// <summary>Schiebeschalter an oder aus.</summary>
public class ToggleSwitch : Ankreuzer
{
    public object? OnContent { get; set; }
    public object? OffContent { get; set; }

    protected override double Zeichenbreite => Zeichen * 1.9;

    protected override void ZeichenMalen(DrawingContext c, Rect r)
    {
        var an = IsChecked == true;
        c.DrawRectangle(P(an ? "violet" : "card_alt"), new Pen(P(an ? "violet" : "muted"), 1.5), r.Deflate(1), r.Height / 2, r.Height / 2);
        var halb = (r.Height / 2) - 4;
        c.DrawEllipse(P(an ? "knob" : "muted"), null, new Point(an ? r.Right - (r.Height / 2) : r.X + (r.Height / 2), r.Center.Y), halb, halb);
        Ueberzug(c, r, new CornerRadius(r.Height / 2));
    }
}
