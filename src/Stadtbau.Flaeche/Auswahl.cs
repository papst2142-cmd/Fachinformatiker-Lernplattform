using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace Stadtbau.Bausteine;

public sealed class SelectionChangedEventArgs() : RoutedEventArgs(ComboBox.SelectionChangedEvent);

/// <summary>Eintraege einer Auswahl: Elemente (<see cref="ComboBoxItem"/>) oder Texte.</summary>
public sealed class ItemCollection : ObservableCollection<object?>;

/// <summary>Auswahl aus einer Liste, die beim Antippen aufklappt.</summary>
public class ComboBox : Control
{
    public static readonly RoutedEvent<SelectionChangedEventArgs> SelectionChangedEvent = new("SelectionChanged", RoutingStrategies.Bubble);

    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderBrushProperty = new(nameof(BorderBrush), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderThicknessProperty = new(nameof(BorderThickness), new Thickness(1), Wirkung.Messen);
    public static readonly Merkmal CornerRadiusProperty = new(nameof(CornerRadius), new CornerRadius(8), Wirkung.Zeichnen);
    public static readonly Merkmal PaddingProperty = new(nameof(Padding), new Thickness(10, 5), Wirkung.Messen);

    private const double Pfeil = 22;

    private readonly TextBlock _text = new() { Innenteil = true, TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false };
    private IEnumerable? _quelle;
    private int _wahl = -1;
    private Border? _liste;

    public ComboBox()
    {
        Focusable = true;
        KindDazu(_text);
        Items.CollectionChanged += EintraegeGeaendert;
    }

    public ItemCollection Items { get; } = [];

    public IEnumerable? ItemsSource
    {
        get => _quelle;
        set
        {
            _quelle = value;
            Items.Clear();
            foreach (var x in value ?? Array.Empty<object>())
            {
                Items.Add(x);
            }
        }
    }

    public int ItemCount => Items.Count;
    public string? PlaceholderText { get; set; }
    public double MaxDropDownHeight { get; set; } = 420;

    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public IBrush? BorderBrush { get => (IBrush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public Thickness BorderThickness { get => Wert<Thickness>(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public CornerRadius CornerRadius { get => Wert<CornerRadius>(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public Thickness Padding { get => Wert<Thickness>(PaddingProperty); set => SetValue(PaddingProperty, value); }

    public event EventHandler<SelectionChangedEventArgs> SelectionChanged { add => AddHandler(SelectionChangedEvent, value); remove => RemoveHandler(SelectionChangedEvent, value); }
    public event EventHandler? DropDownOpened;
    public event EventHandler? DropDownClosed;

    public int SelectedIndex
    {
        get => _wahl;
        set
        {
            var neu = value >= 0 && value < Items.Count ? value : -1;
            if (neu == _wahl)
            {
                return;
            }
            _wahl = neu;
            TextZeigen();
            RaiseEvent(new SelectionChangedEventArgs());
        }
    }

    public object? SelectedItem
    {
        get => _wahl >= 0 && _wahl < Items.Count ? Items[_wahl] : null;
        set => SelectedIndex = value is null ? -1 : Items.IndexOf(value);
    }

    /// <summary>Text eines Eintrags (Inhalt des Elements oder die Zeichenkette selbst).</summary>
    public static string TextVon(object? eintrag) => eintrag switch
    {
        null => "",
        ContentControl { Content: Control c } => TextVon(c),
        ContentControl c => c.Content?.ToString() ?? "",
        TextBlock t => t.Text ?? "",
        Control c => string.Join(" ", c.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.IsVisible).Select(t => t.Text)),
        _ => eintrag.ToString() ?? "",
    };

    private void TextZeigen()
    {
        var gewaehlt = SelectedItem;
        _text.Text = gewaehlt is null ? PlaceholderText ?? "" : TextVon(gewaehlt);
    }

    private void EintraegeGeaendert(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Reset:
                SelectedIndex = -1;
                break;
            case NotifyCollectionChangedAction.Remove when e.OldStartingIndex == _wahl:
                _wahl = Items.Count + 1;
                SelectedIndex = -1;
                break;
            case NotifyCollectionChangedAction.Remove when e.OldStartingIndex < _wahl:
                _wahl--;
                break;
            case NotifyCollectionChangedAction.Add when e.NewStartingIndex <= _wahl:
                _wahl++;
                break;
        }
        TextZeigen();
        InvalidateMeasure();
    }

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == BackgroundProperty ? Ressourcen.Holen("Pinsel.card_alt")
            : m == BorderBrushProperty ? Ressourcen.Holen("Pinsel.border_hi")
            : m == ForegroundProperty ? Ressourcen.Holen("Pinsel.text")
            : m == HorizontalAlignmentProperty ? HorizontalAlignment.Left
            : m == MinHeightProperty ? Button.Bedienhoehe : null;
        return wert is not null;
    }

    protected internal override double Blass => IsEnabled ? 1 : 0.45;

    protected override Size MeasureOverride(Size verfuegbar)
    {
        TextZeigen();
        var rand = BorderThickness + Padding + new Thickness(0, 0, Pfeil, 0);
        _text.Measure(verfuegbar.Deflate(rand));
        return _text.DesiredSize.Inflate(rand);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        var r = new Rect(platz).Deflate(BorderThickness + Padding + new Thickness(0, 0, Pfeil, 0));
        _text.Arrange(new Rect(r.X, r.Y + ((r.Height - _text.DesiredSize.Height) / 2), r.Width, _text.DesiredSize.Height));
        return platz;
    }

    public override void Render(DrawingContext c)
    {
        var r = new Rect(Bounds.Size);
        Kasten.Zeichnen(c, r, Background, BorderBrush, BorderThickness, CornerRadius);
        if ((IsPointerOver || IsDropDownOpen) && IsEffectivelyEnabled && Ressourcen.Holen("Pinsel.text") is SolidColorBrush t)
        {
            Kasten.Zeichnen(c, r, new SolidColorBrush(t.Color, 0.07), null, default, CornerRadius);
        }
        var (x, y) = (r.Right - Padding.Right - 8, r.Center.Y);
        var h = new StreamGeometry();
        using (var g = h.Open())
        {
            g.BeginFigure(new Point(x - 5, y - 2.5), false);
            g.LineTo(new Point(x, y + 2.5));
            g.LineTo(new Point(x + 5, y - 2.5));
            g.EndFigure(false);
        }
        c.DrawGeometry(null, new Pen(Foreground, 1.8, null, PenLineCap.Round, PenLineJoin.Round), h);
    }

    public bool IsDropDownOpen
    {
        get => _liste is not null;
        set
        {
            if (value == IsDropDownOpen)
            {
                return;
            }
            if (value)
            {
                Aufklappen();
            }
            else
            {
                Zuklappen();
            }
        }
    }

    private void Aufklappen()
    {
        if (Wurzel is not { } w || !IsEffectivelyEnabled)
        {
            return;
        }
        var reihen = new StackPanel();
        for (var i = 0; i < Items.Count; i++)
        {
            // Ein Element aus der Liste zieht fuer die Dauer in die Klappliste um, ein Text bekommt eine eigene Zeile
            var zeile = Items[i] as ComboBoxItem ?? new ComboBoxItem { Innenteil = true, Content = Items[i] };
            zeile.Liste = this;
            zeile.Nummer = i;
            zeile.InvalidateVisual();
            reihen.Children.Add(zeile);
        }
        var o = ImFenster;
        var unten = w.ClientSize.Height - o.Y - Bounds.Height - 12;
        var oben = o.Y - 12;
        var nachUnten = unten >= Math.Min(MaxDropDownHeight, 220) || unten >= oben;
        var bereich = new ScrollViewer { Content = reihen, MaxHeight = Math.Max(80, Math.Min(MaxDropDownHeight, nachUnten ? unten : oben)) };
        _liste = new Border { Child = bereich, Padding = new Thickness(4), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), MinWidth = Bounds.Width, FontSize = FontSize };
        _liste.Bind(Border.BackgroundProperty, new Ressource("Pinsel.card"));
        _liste.Bind(Border.BorderBrushProperty, new Ressource("Pinsel.border_hi"));
        w.Aufklappen(_liste, this, nachUnten, () => IsDropDownOpen = false);
        DropDownOpened?.Invoke(this, EventArgs.Empty);
        w.Anordnen();
        (Items.Count > 0 ? reihen.Children[Math.Max(0, _wahl)] : null)?.BringIntoView();
        InvalidateVisual();
    }

    private void Zuklappen()
    {
        var liste = _liste!;
        _liste = null;
        ((StackPanel)((ScrollViewer)liste.Child!).Content!).Children.Clear();
        Wurzel?.Zuklappen(liste);
        InvalidateVisual();
        DropDownClosed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnDetachedFromVisualTree()
    {
        if (_liste is { } l)
        {
            _liste = null;
            ((StackPanel)((ScrollViewer)l.Child!).Content!).Children.Clear();
            (l.Wurzel)?.Zuklappen(l);
        }
    }

    internal void Gewaehlt(int nummer)
    {
        IsDropDownOpen = false;
        SelectedIndex = nummer;
        Focus();
    }

    protected internal override bool GibtZeigerAb => true;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
        {
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (ReferenceEquals(e.Pointer.Captured, this))
        {
            e.Pointer.Capture(null);
            e.Handled = true;
            if (new Rect(Bounds.Size).Contains(e.GetPosition(this)))
            {
                IsDropDownOpen = !IsDropDownOpen;
            }
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e) => InvalidateVisual();

    protected override void OnPointerExited(PointerEventArgs e) => InvalidateVisual();

    private void Weiter(int schritt)
    {
        for (var i = _wahl + schritt; i >= 0 && i < Items.Count; i += schritt)
        {
            if (Items[i] is not Control { IsEnabled: false } and not Control { IsVisible: false })
            {
                SelectedIndex = i;
                _liste?.GetLogicalDescendants().OfType<ComboBoxItem>().ElementAtOrDefault(i)?.BringIntoView();
                _liste?.AllesNeu();
                return;
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down when e.KeyModifiers == KeyModifiers.Alt: IsDropDownOpen = true; break;
            case Key.Down: Weiter(1); break;
            case Key.Up: Weiter(-1); break;
            case Key.Enter or Key.Space: IsDropDownOpen = !IsDropDownOpen; break;
            case Key.Escape when IsDropDownOpen: IsDropDownOpen = false; break;
            default: return;
        }
        e.Handled = true;
    }
}

public class ComboBoxItem : ContentControl
{
    internal ComboBox? Liste { get; set; }
    internal int Nummer { get; set; }

    public bool IsSelected => Liste?.SelectedIndex == Nummer;

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == PaddingProperty ? new Thickness(10, 6) : m == VerticalContentAlignmentProperty ? VerticalAlignment.Center
            : m == ForegroundProperty ? Ressourcen.Holen("Pinsel.text") : m == MinHeightProperty ? Button.Bedienhoehe : null;
        return wert is not null;
    }

    protected override bool Trifft(Point p) => true;

    protected internal override bool GibtZeigerAb => true;

    protected internal override double Blass => IsEnabled ? 1 : 0.45;

    public override void Render(DrawingContext c)
    {
        base.Render(c);
        if ((IsSelected || IsPointerOver) && Ressourcen.Holen("Pinsel.accent") is SolidColorBrush a)
        {
            c.FillRectangle(new SolidColorBrush(a.Color, IsSelected ? 0.22 : 0.10), new Rect(Bounds.Size), 6);
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e) => InvalidateVisual();

    protected override void OnPointerExited(PointerEventArgs e) => InvalidateVisual();

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (ReferenceEquals(e.Pointer.Captured, this) && new Rect(Bounds.Size).Contains(e.GetPosition(this)))
        {
            e.Pointer.Capture(null);
            e.Handled = true;
            Liste?.Gewaehlt(Nummer);
        }
    }
}

/// <summary>Zahl zwischen zwei Grenzen.</summary>
public abstract class RangeBase : Control
{
    public static readonly RoutedEvent<RoutedEventArgs> ValueChangedEvent = new("ValueChanged", RoutingStrategies.Bubble);

    private double _wert;
    private double _min;
    private double _max = 100;

    public double Minimum
    {
        get => _min;
        set
        {
            _min = value;
            Value = _wert;
        }
    }

    public double Maximum
    {
        get => _max;
        set
        {
            _max = value;
            Value = _wert;
        }
    }

    public double Value
    {
        get => _wert;
        set
        {
            var neu = Math.Clamp(value, _min, Math.Max(_min, _max));
            if (neu != _wert)
            {
                _wert = neu;
                InvalidateVisual();
                RaiseEvent(new RoutedEventArgs(ValueChangedEvent));
            }
        }
    }

    public double SmallChange { get; set; } = 1;
    public double LargeChange { get; set; } = 10;

    protected double Anteil => _max > _min ? (_wert - _min) / (_max - _min) : 0;

    public event EventHandler<RoutedEventArgs> ValueChanged { add => AddHandler(ValueChangedEvent, value); remove => RemoveHandler(ValueChangedEvent, value); }
}

/// <summary>Balken, der zeigt, wie viel erreicht ist.</summary>
public class ProgressBar : RangeBase
{
    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == ForegroundProperty ? Ressourcen.Holen("Pinsel.accent") : m == MinHeightProperty ? 6.0 : m == VerticalAlignmentProperty ? VerticalAlignment.Center : null;
        return wert is not null;
    }

    public override void Render(DrawingContext c)
    {
        var r = new Rect(Bounds.Size);
        c.DrawRectangle(Ressourcen.Holen("Pinsel.border") as IBrush, null, r, r.Height / 2, r.Height / 2);
        if (Anteil > 0)
        {
            c.DrawRectangle(Foreground, null, r.WithWidth(Math.Max(r.Height, r.Width * Anteil)), r.Height / 2, r.Height / 2);
        }
    }
}

/// <summary>Schieberegler.</summary>
public class Slider : RangeBase
{
    public Slider() => Focusable = true;

    public double TickFrequency { get; set; }
    public bool IsSnapToTickEnabled { get; set; }
    public Orientation Orientation { get; set; }

    private double Knopf => Math.Min(20, Math.Max(16, Bounds.Height * 0.6));

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == MinHeightProperty ? Button.Bedienhoehe : m == MinWidthProperty ? 80.0 : null;
        return wert is not null;
    }

    protected internal override double Blass => IsEnabled ? 1 : 0.45;

    public override void Render(DrawingContext c)
    {
        var (y, k) = (Bounds.Height / 2, Knopf);
        var x = (k / 2) + ((Bounds.Width - k) * Anteil);
        var akzent = Ressourcen.Holen("Pinsel.accent") as IBrush;
        c.DrawRectangle(Ressourcen.Holen("Pinsel.border_hi") as IBrush, null, new Rect(k / 2, y - 2, Math.Max(0, Bounds.Width - k), 4), 2, 2);
        c.DrawRectangle(akzent, null, new Rect(k / 2, y - 2, Math.Max(0, x - (k / 2)), 4), 2, 2);
        c.DrawEllipse(akzent, new Pen(Ressourcen.Holen("Pinsel.card") as IBrush, 2), new Point(x, y), k / 2, k / 2);
    }

    private void Setzen(Point p)
    {
        var w = Minimum + (Math.Clamp((p.X - (Knopf / 2)) / Math.Max(1, Bounds.Width - Knopf), 0, 1) * (Maximum - Minimum));
        Value = IsSnapToTickEnabled && TickFrequency > 0 ? Minimum + (Math.Round((w - Minimum) / TickFrequency) * TickFrequency) : w;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
        {
            e.Pointer.Capture(this);
            Setzen(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (ReferenceEquals(e.Pointer.Captured, this))
        {
            Setzen(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e) => e.Pointer.Capture(null);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var d = e.Key switch
        {
            Key.Left or Key.Down => -SmallChange,
            Key.Right or Key.Up => SmallChange,
            Key.PageDown => -LargeChange,
            Key.PageUp => LargeChange,
            Key.Home => Minimum - Value,
            Key.End => Maximum - Value,
            _ => double.NaN,
        };
        if (!double.IsNaN(d))
        {
            Value += d;
            e.Handled = true;
        }
    }
}

/// <summary>Klappbereich: Kopf zum Antippen, darunter der Inhalt.</summary>
public class Expander : Control
{
    private sealed class Kopf(Expander e) : Button
    {
        protected override Thickness Beiseite => new(0, 0, 20, 0);

        protected override bool Stil(Merkmal m, out object? wert)
        {
            wert = m == HorizontalAlignmentProperty ? HorizontalAlignment.Stretch : m == HorizontalContentAlignmentProperty ? HorizontalAlignment.Left
                : m == BackgroundProperty ? Ressourcen.Holen("Pinsel.card") : null;
            return wert is not null || base.Stil(m, out wert);
        }

        public override void Render(DrawingContext c)
        {
            base.Render(c);
            var (x, y, auf) = (Bounds.Width - 16, Bounds.Height / 2, e.IsExpanded ? -1 : 1);
            var h = new StreamGeometry();
            using (var g = h.Open())
            {
                g.BeginFigure(new Point(x - 5, y - (2.5 * auf)), false);
                g.LineTo(new Point(x, y + (2.5 * auf)));
                g.LineTo(new Point(x + 5, y - (2.5 * auf)));
                g.EndFigure(false);
            }
            c.DrawGeometry(null, new Pen(Foreground, 1.8, null, PenLineCap.Round, PenLineJoin.Round), h);
        }
    }

    private readonly Kopf _kopf;
    private Control? _inhalt;
    private bool _offen;

    public Expander()
    {
        _kopf = new Kopf(this) { Innenteil = true };
        _kopf.Click += (_, _) => IsExpanded = !IsExpanded;
        KindDazu(_kopf);
    }

    public event EventHandler? Expanding;
    public event EventHandler? Expanded;
    public event EventHandler? Collapsed;

    public object? Header { get => _kopf.Content; set => _kopf.Content = value; }

    public Control? Content
    {
        get => _inhalt;
        set
        {
            if (ReferenceEquals(value, _inhalt))
            {
                return;
            }
            if (_inhalt is not null)
            {
                KindWeg(_inhalt);
            }
            _inhalt = value;
            if (value is not null)
            {
                KindDazu(value);
            }
        }
    }

    public bool IsExpanded
    {
        get => _offen;
        set
        {
            if (value == _offen)
            {
                return;
            }
            if (value)
            {
                Expanding?.Invoke(this, EventArgs.Empty);
            }
            _offen = value;
            InvalidateMeasure();
            _kopf.InvalidateVisual();
            Wurzel?.SichtbarGeaendert(this);
            (value ? Expanded : Collapsed)?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        _kopf.Measure(verfuegbar);
        var g = _kopf.DesiredSize;
        if (_inhalt is { } i)
        {
            i.IsVisible = _offen;
            i.Measure(new Size(Math.Max(0, verfuegbar.Width - 16), Math.Max(0, verfuegbar.Height - g.Height - 16)));
            if (_offen)
            {
                g = new Size(Math.Max(g.Width, i.DesiredSize.Width + 16), g.Height + i.DesiredSize.Height + 16);
            }
        }
        return g;
    }

    protected override Size ArrangeOverride(Size platz)
    {
        _kopf.Arrange(new Rect(0, 0, platz.Width, _kopf.DesiredSize.Height));
        _inhalt?.Arrange(new Rect(8, _kopf.DesiredSize.Height + 8, Math.Max(0, platz.Width - 16), _inhalt.DesiredSize.Height));
        return platz;
    }

    protected override bool Trifft(Point p) => false;
}
