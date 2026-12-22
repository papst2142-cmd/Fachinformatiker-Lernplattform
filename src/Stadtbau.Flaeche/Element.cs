namespace Stadtbau.Bausteine;

/// <summary>
/// Grundlage jedes Bausteins: Baum, Messen und Anordnen, Ereignisse, Fokus, Treffer. Regeln wie in der bisherigen Oberflaeche
/// (Messen von innen nach aussen, Anordnen von aussen nach innen, Rand, feste und hoechste Groesse, Ausrichtung).
/// </summary>
public class Control : Objekt
{
    public static readonly Merkmal WidthProperty = new(nameof(Width), double.NaN, Wirkung.Messen);
    public static readonly Merkmal HeightProperty = new(nameof(Height), double.NaN, Wirkung.Messen);
    public static readonly Merkmal MinWidthProperty = new(nameof(MinWidth), 0.0, Wirkung.Messen);
    public static readonly Merkmal MinHeightProperty = new(nameof(MinHeight), 0.0, Wirkung.Messen);
    public static readonly Merkmal MaxWidthProperty = new(nameof(MaxWidth), double.PositiveInfinity, Wirkung.Messen);
    public static readonly Merkmal MaxHeightProperty = new(nameof(MaxHeight), double.PositiveInfinity, Wirkung.Messen);
    public static readonly Merkmal MarginProperty = new(nameof(Margin), default(Thickness), Wirkung.Messen);
    public static readonly Merkmal HorizontalAlignmentProperty = new(nameof(HorizontalAlignment), HorizontalAlignment.Stretch, Wirkung.Anordnen);
    public static readonly Merkmal VerticalAlignmentProperty = new(nameof(VerticalAlignment), VerticalAlignment.Stretch, Wirkung.Anordnen);
    public static readonly Merkmal IsVisibleProperty = new(nameof(IsVisible), true, Wirkung.Messen);
    public static readonly Merkmal IsEnabledProperty = new(nameof(IsEnabled), true, Wirkung.Zeichnen);
    public static readonly Merkmal OpacityProperty = new(nameof(Opacity), 1.0, Wirkung.Zeichnen);
    public static readonly Merkmal FontSizeProperty = new(nameof(FontSize), 14.0, Wirkung.Messen | Wirkung.Erbt);
    public static readonly Merkmal FontWeightProperty = new(nameof(FontWeight), FontWeight.Normal, Wirkung.Messen | Wirkung.Erbt);
    public static readonly Merkmal FontFamilyProperty = new(nameof(FontFamily), FontFamily.Default, Wirkung.Messen | Wirkung.Erbt);
    public static readonly Merkmal ForegroundProperty = new(nameof(Foreground), null, Wirkung.Zeichnen | Wirkung.Erbt);

    public static readonly RoutedEvent<KeyEventArgs> KeyDownEvent = new("KeyDown", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<KeyEventArgs> KeyUpEvent = new("KeyUp", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<TextInputEventArgs> TextInputEvent = new("TextInput", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<PointerPressedEventArgs> PointerPressedEvent = new("PointerPressed", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<PointerEventArgs> PointerMovedEvent = new("PointerMoved", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<PointerReleasedEventArgs> PointerReleasedEvent = new("PointerReleased", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<PointerWheelEventArgs> PointerWheelChangedEvent = new("PointerWheelChanged", RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
    public static readonly RoutedEvent<PointerCaptureLostEventArgs> PointerCaptureLostEvent = new("PointerCaptureLost", RoutingStrategies.Direct);
    public static readonly RoutedEvent<PointerEventArgs> PointerEnteredEvent = new("PointerEntered", RoutingStrategies.Direct);
    public static readonly RoutedEvent<PointerEventArgs> PointerExitedEvent = new("PointerExited", RoutingStrategies.Direct);
    public static readonly RoutedEvent<HoldingRoutedEventArgs> HoldingEvent = new("Holding", RoutingStrategies.Bubble);
    public static readonly RoutedEvent<GotFocusEventArgs> GotFocusEvent = new("GotFocus", RoutingStrategies.Bubble);
    public static readonly RoutedEvent<RoutedEventArgs> LostFocusEvent = new("LostFocus", RoutingStrategies.Bubble);

    private readonly List<Control> _kinder = [];
    private Dictionary<RoutedEvent, List<(Delegate Handler, RoutingStrategies Wege, bool AuchErledigt)>>? _handler;
    private Size _verfuegbar;
    private Rect _platz;
    private bool _gemessen;
    private bool _angeordnet;
    private Wurzel? _wurzel;

    public double Width { get => Wert<double>(WidthProperty); set => SetValue(WidthProperty, value); }
    public double Height { get => Wert<double>(HeightProperty); set => SetValue(HeightProperty, value); }
    public double MinWidth { get => Wert<double>(MinWidthProperty); set => SetValue(MinWidthProperty, value); }
    public double MinHeight { get => Wert<double>(MinHeightProperty); set => SetValue(MinHeightProperty, value); }
    public double MaxWidth { get => Wert<double>(MaxWidthProperty); set => SetValue(MaxWidthProperty, value); }
    public double MaxHeight { get => Wert<double>(MaxHeightProperty); set => SetValue(MaxHeightProperty, value); }
    public Thickness Margin { get => Wert<Thickness>(MarginProperty); set => SetValue(MarginProperty, value); }
    public HorizontalAlignment HorizontalAlignment { get => Wert<HorizontalAlignment>(HorizontalAlignmentProperty); set => SetValue(HorizontalAlignmentProperty, value); }
    public VerticalAlignment VerticalAlignment { get => Wert<VerticalAlignment>(VerticalAlignmentProperty); set => SetValue(VerticalAlignmentProperty, value); }
    public bool IsVisible { get => Wert<bool>(IsVisibleProperty); set => SetValue(IsVisibleProperty, value); }
    public bool IsEnabled { get => Wert<bool>(IsEnabledProperty); set => SetValue(IsEnabledProperty, value); }
    public double Opacity { get => Wert<double>(OpacityProperty); set => SetValue(OpacityProperty, value); }
    public double FontSize { get => Wert<double>(FontSizeProperty); set => SetValue(FontSizeProperty, value); }
    public FontWeight FontWeight { get => Wert<FontWeight>(FontWeightProperty); set => SetValue(FontWeightProperty, value); }
    public FontFamily FontFamily { get => Wert<FontFamily>(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }
    public IBrush? Foreground { get => (IBrush?)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    public bool IsHitTestVisible { get; set; } = true;
    public bool ClipToBounds { get; set; }
    public bool Focusable { get; set; }
    public bool IsTabStop { get; set; } = true;
    public object? Tag { get; set; }
    public string? Name { get; set; }
    public Cursor? Cursor { get; set; }
    public HashSet<string> Classes { get; } = new(StringComparer.Ordinal);

    /// <summary>Text eines Tipps, Name fuer den Screenreader usw.</summary>
    internal Beiwerk Beiwerk => _beiwerk ??= new Beiwerk();

    internal Beiwerk? BeiwerkOderNichts => _beiwerk;

    private Beiwerk? _beiwerk;

    // ---- Baum ---------------------------------------------------------------------------------------

    public Control? Parent { get; private set; }

    /// <summary>Alle direkten Kinder in Zeichenreihenfolge.</summary>
    public IReadOnlyList<Control> Kinder => _kinder;

    /// <summary>Vom Baustein selbst angelegt (Text eines Knopfs aus einer Zeichenkette); zaehlt nicht zum Inhalt.</summary>
    internal bool Innenteil { get; init; }

    public Wurzel? Wurzel => _wurzel;

    protected override Objekt? Erblasser => Parent;

    public event EventHandler? AttachedToVisualTree;
    public event EventHandler? DetachedFromVisualTree;

    protected internal void KindEinfuegen(int stelle, Control kind)
    {
        if (kind.Parent is not null)
        {
            throw new InvalidOperationException("Das Element hat schon ein Elternteil: " + kind);
        }
        kind.Parent = this;
        _kinder.Insert(stelle, kind);
        kind.WurzelSetzen(_wurzel);
        kind.ErbeNeu();
        InvalidateMeasure();
        _wurzel?.BaumGeaendert();
    }

    protected internal void KindDazu(Control kind) => KindEinfuegen(_kinder.Count, kind);

    protected internal void KindWeg(Control kind)
    {
        if (!_kinder.Remove(kind))
        {
            return;
        }
        kind.Parent = null;
        kind.WurzelSetzen(null);
        InvalidateMeasure();
        _wurzel?.BaumGeaendert();
    }

    private protected void AlsWurzel(Wurzel w) => _wurzel = w;

    private void WurzelSetzen(Wurzel? w)
    {
        if (ReferenceEquals(_wurzel, w))
        {
            return;
        }
        if (_wurzel is { } alt)
        {
            alt.Abgehaengt(this);
            _wurzel = null;
            OnDetachedFromVisualTree();
            DetachedFromVisualTree?.Invoke(this, EventArgs.Empty);
        }
        _wurzel = w;
        foreach (var k in _kinder.ToArray())
        {
            k.WurzelSetzen(w);
        }
        if (w is not null)
        {
            OnAttachedToVisualTree();
            AttachedToVisualTree?.Invoke(this, EventArgs.Empty);
        }
    }

    protected virtual void OnAttachedToVisualTree()
    {
    }

    protected virtual void OnDetachedFromVisualTree()
    {
    }

    /// <summary>Nach dem Umhaengen koennen geerbte Schriftwerte anders sein.</summary>
    private void ErbeNeu()
    {
        _gemessen = _angeordnet = false;
        ZeichnenNoetig = true;
        foreach (var k in _kinder)
        {
            k.ErbeNeu();
        }
    }

    public bool IsEffectivelyVisible
    {
        get
        {
            for (var c = this; c is not null; c = c.Parent)
            {
                if (!c.IsVisible)
                {
                    return false;
                }
            }
            return _wurzel is not null;
        }
    }

    public bool IsEffectivelyEnabled
    {
        get
        {
            for (var c = this; c is not null; c = c.Parent)
            {
                if (!c.IsEnabled)
                {
                    return false;
                }
            }
            return true;
        }
    }

    // ---- Messen und Anordnen ------------------------------------------------------------------------

    /// <summary>Gewuenschte Groesse samt Rand.</summary>
    public Size DesiredSize { get; private set; }

    /// <summary>Lage im Elternteil ohne Rand.</summary>
    public Rect Bounds { get; private set; }

    public bool IsMeasureValid => _gemessen;
    public bool IsArrangeValid => _angeordnet;

    public event EventHandler<SizeChangedEventArgs>? SizeChanged;

    public void InvalidateMeasure()
    {
        for (var c = this; c is not null && (c._gemessen || c._angeordnet || ReferenceEquals(c, this)); c = c.Parent)
        {
            c._gemessen = c._angeordnet = false;
        }
        _wurzel?.AnordnenNoetig();
    }

    public void InvalidateArrange()
    {
        for (var c = this; c is not null && (c._angeordnet || ReferenceEquals(c, this)); c = c.Parent)
        {
            c._angeordnet = false;
        }
        _wurzel?.AnordnenNoetig();
    }

    /// <summary>Neu messen, wenn sich Ressourcen (Schriftstufe, Farben) geaendert haben.</summary>
    internal void AllesNeu()
    {
        _gemessen = _angeordnet = false;
        ZeichnenNoetig = true;
        OnRessourcenGeaendert();
        foreach (var k in _kinder.ToArray())
        {
            k.AllesNeu();
        }
    }

    protected virtual void OnRessourcenGeaendert()
    {
    }

    public void Measure(Size verfuegbar)
    {
        if (_gemessen && _verfuegbar == verfuegbar)
        {
            return;
        }
        _verfuegbar = verfuegbar;
        _gemessen = true;
        if (!IsVisible)
        {
            DesiredSize = default;
            return;
        }
        var rand = Margin;
        var (minB, maxB) = Grenzen(Width, MinWidth, MaxWidth);
        var (minH, maxH) = Grenzen(Height, MinHeight, MaxHeight);
        var platz = new Size(Math.Clamp(verfuegbar.Width - rand.Left - rand.Right, minB, maxB), Math.Clamp(verfuegbar.Height - rand.Top - rand.Bottom, minH, maxH));
        var g = MeasureOverride(platz);
        var b = Math.Clamp(g.Width, minB, maxB);
        var h = Math.Clamp(g.Height, minH, maxH);
        DesiredSize = new Size(
            Math.Max(0, Math.Min(Auf(b) + rand.Left + rand.Right, verfuegbar.Width)),
            Math.Max(0, Math.Min(Auf(h) + rand.Top + rand.Bottom, verfuegbar.Height)));
    }

    private static (double Min, double Max) Grenzen(double fest, double min, double max)
    {
        var oben = Math.Max(min, Math.Min(max, double.IsNaN(fest) ? double.PositiveInfinity : fest));
        var unten = Math.Max(Math.Min(oben, double.IsNaN(fest) ? 0 : fest), min);
        return (unten, oben);
    }

    private double Raster => _wurzel?.RenderScaling is > 0 and var s ? s : 1;

    private double Auf(double wert) => double.IsInfinity(wert) ? wert : Math.Ceiling((wert * Raster) - 0.001) / Raster;

    private double Rund(double wert) => Math.Round(wert * Raster, MidpointRounding.AwayFromZero) / Raster;

    public void Arrange(Rect platz)
    {
        if (!_gemessen)
        {
            Measure(_verfuegbar == default ? platz.Size : _verfuegbar);
        }
        if (_angeordnet && _platz == platz)
        {
            return;
        }
        _platz = platz;
        _angeordnet = true;
        var alt = Bounds;
        if (!IsVisible)
        {
            Bounds = default;
        }
        else
        {
            var rand = Margin;
            var innen = new Size(Math.Max(0, platz.Width - rand.Left - rand.Right), Math.Max(0, platz.Height - rand.Top - rand.Bottom));
            var (minB, maxB) = Grenzen(Width, MinWidth, MaxWidth);
            var (minH, maxH) = Grenzen(Height, MinHeight, MaxHeight);
            var b = innen.Width;
            var h = innen.Height;
            if (HorizontalAlignment != HorizontalAlignment.Stretch)
            {
                b = Math.Min(b, DesiredSize.Width - rand.Left - rand.Right);
            }
            if (VerticalAlignment != VerticalAlignment.Stretch)
            {
                h = Math.Min(h, DesiredSize.Height - rand.Top - rand.Bottom);
            }
            var g = ArrangeOverride(new Size(Rund(Math.Clamp(b, minB, maxB)), Rund(Math.Clamp(h, minH, maxH))));
            var x = platz.X + rand.Left + (HorizontalAlignment switch
            {
                HorizontalAlignment.Center => (innen.Width - g.Width) / 2,
                HorizontalAlignment.Right => innen.Width - g.Width,
                HorizontalAlignment.Stretch when g.Width < innen.Width => (innen.Width - g.Width) / 2,
                _ => 0,
            });
            var y = platz.Y + rand.Top + (VerticalAlignment switch
            {
                VerticalAlignment.Center => (innen.Height - g.Height) / 2,
                VerticalAlignment.Bottom => innen.Height - g.Height,
                VerticalAlignment.Stretch when g.Height < innen.Height => (innen.Height - g.Height) / 2,
                _ => 0,
            });
            Bounds = new Rect(Rund(x), Rund(y), g.Width, g.Height);
        }
        if (alt != Bounds)
        {
            LageNeu = true;
            if (alt.Size != Bounds.Size)
            {
                ZeichnenNoetig = true;
                _wurzel?.GroesseGeaendert(this, alt.Size);
            }
            _wurzel?.BildNoetig();
        }
    }

    internal void GroesseMelden(Size alt)
    {
        var e = new SizeChangedEventArgs(alt, Bounds.Size) { Source = this };
        OnSizeChanged(e);
        SizeChanged?.Invoke(this, e);
    }

    protected virtual void OnSizeChanged(SizeChangedEventArgs e)
    {
    }

    protected virtual Size MeasureOverride(Size verfuegbar)
    {
        double b = 0, h = 0;
        foreach (var k in _kinder)
        {
            k.Measure(verfuegbar);
            b = Math.Max(b, k.DesiredSize.Width);
            h = Math.Max(h, k.DesiredSize.Height);
        }
        return new Size(b, h);
    }

    protected virtual Size ArrangeOverride(Size platz)
    {
        foreach (var k in _kinder)
        {
            k.Arrange(new Rect(platz));
        }
        return platz;
    }

    /// <summary>Offene Anordnung jetzt fertig rechnen.</summary>
    public void UpdateLayout() => _wurzel?.Anordnen();

    // ---- Zeichnen -----------------------------------------------------------------------------------

    /// <summary>Muss neu gezeichnet werden (das Programm setzt es nach dem Zeichnen zurueck).</summary>
    public bool ZeichnenNoetig { get; set; } = true;

    /// <summary>Hat sich verschoben oder die Groesse gewechselt (das Programm setzt es zurueck).</summary>
    public bool LageNeu { get; set; } = true;

    /// <summary>Vom Programm angehaengt (Zeichenflaeche in Godot).</summary>
    public object? Anhang { get; set; }

    public void InvalidateVisual()
    {
        ZeichnenNoetig = true;
        _wurzel?.BildNoetig();
    }

    /// <summary>Zeichnet das Element selbst, ohne Kinder; Ursprung links oben.</summary>
    public virtual void Render(DrawingContext c)
    {
    }

    /// <summary>Zeichnet nach den Kindern darueber (Scrollleiste, Fokusrahmen).</summary>
    public virtual void RenderOben(DrawingContext c)
    {
        if (_wurzel is { FokusSichtbar: true } w && ReferenceEquals(w.Fokus, this))
        {
            Fokusrahmen(c);
        }
    }

    /// <summary>
    /// Sichtbarer Fokusrahmen bei Bedienung mit der Tastatur: 2 Punkte in der Textfarbe, 2 Punkte ausserhalb des Elements, mit
    /// dessen Ecken (Pillen bleiben rund).
    /// </summary>
    protected virtual void Fokusrahmen(DrawingContext c)
    {
        var ecken = this switch
        {
            Border b => b.CornerRadius,
            ContentControl b => b.CornerRadius,
            ComboBox b => b.CornerRadius,
            _ => new CornerRadius(4),
        };
        static double Rund(double e) => e > 0 ? e + 3 : 0;
        var halb = Math.Min(Bounds.Width, Bounds.Height) / 2;
        c.DrawRectangle(null, new Pen(Ressourcen.Holen("Pinsel.text") as IBrush ?? Brushes.Black, 2), new Rect(Bounds.Size).Inflate(3),
            new CornerRadius(Rund(Math.Min(ecken.TopLeft, halb)), Rund(Math.Min(ecken.TopRight, halb)), Rund(Math.Min(ecken.BottomRight, halb)), Rund(Math.Min(ecken.BottomLeft, halb))));
    }

    /// <summary>Zusaetzliche Deckkraft aus dem Zustand (gesperrter Knopf).</summary>
    protected internal virtual double Blass => 1;

    /// <summary>Darf ein Bildlauf darueber einen festgehaltenen Finger uebernehmen?</summary>
    protected internal virtual bool GibtZeigerAb => false;

    /// <summary>Alles samt Kindern in einen Zeichner (Tests, Bilder); Godot zeichnet stattdessen je Element einzeln.</summary>
    public void AllesZeichnen(DrawingContext c)
    {
        if (!IsVisible)
        {
            return;
        }
        using var lage = c.PushSchub(ZumEltern(default), _umformung.Faktor);
        using var klar = Opacity * Blass < 1 ? c.PushOpacity(Opacity * Blass) : null;
        using var schnitt = ClipToBounds ? c.PushClip(new Rect(Bounds.Size)) : null;
        Render(c);
        foreach (var k in _kinder)
        {
            k.AllesZeichnen(c);
        }
        RenderOben(c);
    }

    // ---- Orte und Treffer ---------------------------------------------------------------------------

    /// <summary>Ort der linken oberen Ecke im Fenster.</summary>
    public Point ImFenster
    {
        get => ZumFenster(default);
    }

    /// <summary>Vergroesserung und Verschiebung des Elements samt Inhalt um seine linke obere Ecke (Verkettungs-Ansicht).</summary>
    public Umformung Umformung
    {
        get => _umformung;
        set
        {
            _umformung = value;
            LageNeu = true;
            _wurzel?.BildNoetig();
        }
    }

    private Umformung _umformung = Umformung.Keine;

    internal Point ZumEltern(Point p) => new(Bounds.X + _umformung.Versatz.X + (p.X * _umformung.Faktor), Bounds.Y + _umformung.Versatz.Y + (p.Y * _umformung.Faktor));

    internal Point VomEltern(Point p) => new((p.X - Bounds.X - _umformung.Versatz.X) / _umformung.Faktor, (p.Y - Bounds.Y - _umformung.Versatz.Y) / _umformung.Faktor);

    internal Point ZumFenster(Point p)
    {
        for (var c = this; c is not null; c = c.Parent)
        {
            p = c.ZumEltern(p);
        }
        return p;
    }

    internal Point VomFenster(Point p) => VomEltern(Parent is { } e ? e.VomFenster(p) : p);

    /// <summary>Die ganze Flaeche des Elements in den Punkten von <paramref name="zu"/>.</summary>
    public Rect? RechteckIn(Control zu) =>
        TranslatePoint(default, zu) is { } a && TranslatePoint(new Point(Bounds.Width, Bounds.Height), zu) is { } b
            ? new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y))
            : null;

    public Point? TranslatePoint(Point p, Control zu)
    {
        if (_wurzel is null || !ReferenceEquals(_wurzel, zu._wurzel))
        {
            return null;
        }
        return zu.VomFenster(ZumFenster(p));
    }

    /// <summary>Faengt das Element selbst einen Zeiger an diesem Punkt? Behaelter ohne Hintergrund lassen ihn durch.</summary>
    protected virtual bool Trifft(Point p) => true;

    /// <summary>Oberstes Element an diesem Punkt (in eigenen Punkten), null = daneben.</summary>
    public Control? TrefferBei(Point p, bool auchGesperrt = false)
    {
        if (!IsVisible || !IsHitTestVisible || (!IsEnabled && !auchGesperrt))
        {
            return null;
        }
        var drin = new Rect(Bounds.Size).Contains(p);
        if (!drin && ClipToBounds)
        {
            return null;
        }
        for (var i = _kinder.Count - 1; i >= 0; i--)
        {
            var k = _kinder[i];
            if (k.TrefferBei(k.VomEltern(p), auchGesperrt) is { } t)
            {
                return t;
            }
        }
        return drin && Trifft(p) ? this : null;
    }

    public void BringIntoView() => BringIntoView(new Rect(Bounds.Size));

    /// <summary>Jeder Bildlauf darueber rollt so weit, dass dieses Rechteck zu sehen ist.</summary>
    public void BringIntoView(Rect r)
    {
        for (var c = Parent; c is not null; c = c.Parent)
        {
            if (c is ScrollViewer s)
            {
                s.Zeigen(this, r);
            }
        }
    }

    // ---- Ereignisse ---------------------------------------------------------------------------------

    public void AddHandler(RoutedEvent ereignis, Delegate handler, RoutingStrategies wege = RoutingStrategies.Bubble | RoutingStrategies.Direct,
        bool handledEventsToo = false)
    {
        _handler ??= [];
        if (!_handler.TryGetValue(ereignis, out var liste))
        {
            _handler[ereignis] = liste = [];
        }
        liste.Add((handler, wege, handledEventsToo));
    }

    public void AddHandler<T>(RoutedEvent<T> ereignis, EventHandler<T> handler, RoutingStrategies wege = RoutingStrategies.Bubble | RoutingStrategies.Direct,
        bool handledEventsToo = false) where T : RoutedEventArgs => AddHandler(ereignis, (Delegate)handler, wege, handledEventsToo);

    public void RemoveHandler(RoutedEvent ereignis, Delegate handler)
    {
        if (_handler?.TryGetValue(ereignis, out var liste) == true)
        {
            var i = liste.FindIndex(x => x.Handler == handler);
            if (i >= 0)
            {
                liste.RemoveAt(i);
            }
        }
    }

    public void RaiseEvent(RoutedEventArgs e)
    {
        var ereignis = e.RoutedEvent ?? throw new ArgumentException("Ereignis ohne Art", nameof(e));
        e.Source ??= this;
        var weg = new List<Control>();
        for (var c = this; c is not null; c = c.Parent)
        {
            weg.Add(c);
        }
        if ((ereignis.Wege & RoutingStrategies.Direct) != 0)
        {
            Zustellen(this, RoutingStrategies.Direct);
        }
        if ((ereignis.Wege & RoutingStrategies.Tunnel) != 0)
        {
            for (var i = weg.Count - 1; i >= 0; i--)
            {
                Zustellen(weg[i], RoutingStrategies.Tunnel);
            }
        }
        if ((ereignis.Wege & RoutingStrategies.Bubble) != 0)
        {
            foreach (var c in weg)
            {
                Zustellen(c, RoutingStrategies.Bubble);
            }
        }

        void Zustellen(Control c, RoutingStrategies weg1)
        {
            e.Route = weg1;
            if (weg1 != RoutingStrategies.Tunnel && !e.Handled)
            {
                c.Selbst(e);
            }
            if (c._handler?.TryGetValue(ereignis, out var liste) == true)
            {
                foreach (var (handler, wege, auch) in liste.ToArray())
                {
                    if ((wege & weg1) != 0 && (auch || !e.Handled))
                    {
                        // vom allgemeinen zum genauen: ein Handler fuer alle Ereignisse passt auch auf jede genauere Art
                        switch (handler)
                        {
                            case EventHandler<RoutedEventArgs> h: h(c, e); break;
                            case EventHandler<PointerEventArgs> h: h(c, (PointerEventArgs)e); break;
                            case EventHandler<PointerPressedEventArgs> h: h(c, (PointerPressedEventArgs)e); break;
                            case EventHandler<PointerReleasedEventArgs> h: h(c, (PointerReleasedEventArgs)e); break;
                            case EventHandler<PointerWheelEventArgs> h: h(c, (PointerWheelEventArgs)e); break;
                            case EventHandler<KeyEventArgs> h: h(c, (KeyEventArgs)e); break;
                            default: handler.DynamicInvoke(c, e); break;
                        }
                    }
                }
            }
        }
    }

    /// <summary>Eigene Behandlung des Elements, vor den angemeldeten Handlern.</summary>
    private void Selbst(RoutedEventArgs e)
    {
        switch (e)
        {
            case PointerPressedEventArgs p: OnPointerPressed(p); break;
            case PointerReleasedEventArgs p: OnPointerReleased(p); break;
            case PointerWheelEventArgs p: OnPointerWheelChanged(p); break;
            case PointerEventArgs p when p.RoutedEvent == PointerMovedEvent: OnPointerMoved(p); break;
            case PointerEventArgs p when p.RoutedEvent == PointerEnteredEvent: OnPointerEntered(p); break;
            case PointerEventArgs p when p.RoutedEvent == PointerExitedEvent: OnPointerExited(p); break;
            case PointerCaptureLostEventArgs p: OnPointerCaptureLost(p); break;
            case KeyEventArgs k when k.RoutedEvent == KeyDownEvent: OnKeyDown(k); break;
            case KeyEventArgs k: OnKeyUp(k); break;
            case TextInputEventArgs t: OnTextInput(t); break;
            case GotFocusEventArgs g: OnGotFocus(g); break;
            default: if (e.RoutedEvent == LostFocusEvent) { OnLostFocus(e); }; break;
        }
    }

    protected virtual void OnPointerPressed(PointerPressedEventArgs e)
    {
    }

    protected virtual void OnPointerReleased(PointerReleasedEventArgs e)
    {
    }

    protected virtual void OnPointerMoved(PointerEventArgs e)
    {
    }

    protected virtual void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
    }

    protected virtual void OnPointerEntered(PointerEventArgs e)
    {
    }

    protected virtual void OnPointerExited(PointerEventArgs e)
    {
    }

    protected virtual void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
    }

    protected virtual void OnKeyDown(KeyEventArgs e)
    {
    }

    protected virtual void OnKeyUp(KeyEventArgs e)
    {
    }

    protected virtual void OnTextInput(TextInputEventArgs e)
    {
    }

    protected virtual void OnGotFocus(GotFocusEventArgs e)
    {
    }

    protected virtual void OnLostFocus(RoutedEventArgs e)
    {
    }

    public event EventHandler<PointerPressedEventArgs> PointerPressed { add => AddHandler(PointerPressedEvent, value); remove => RemoveHandler(PointerPressedEvent, value); }
    public event EventHandler<PointerReleasedEventArgs> PointerReleased { add => AddHandler(PointerReleasedEvent, value); remove => RemoveHandler(PointerReleasedEvent, value); }
    public event EventHandler<PointerEventArgs> PointerMoved { add => AddHandler(PointerMovedEvent, value); remove => RemoveHandler(PointerMovedEvent, value); }
    public event EventHandler<PointerEventArgs> PointerEntered { add => AddHandler(PointerEnteredEvent, value); remove => RemoveHandler(PointerEnteredEvent, value); }
    public event EventHandler<PointerEventArgs> PointerExited { add => AddHandler(PointerExitedEvent, value); remove => RemoveHandler(PointerExitedEvent, value); }
    public event EventHandler<PointerWheelEventArgs> PointerWheelChanged { add => AddHandler(PointerWheelChangedEvent, value); remove => RemoveHandler(PointerWheelChangedEvent, value); }
    public event EventHandler<KeyEventArgs> KeyDown { add => AddHandler(KeyDownEvent, value); remove => RemoveHandler(KeyDownEvent, value); }
    public event EventHandler<KeyEventArgs> KeyUp { add => AddHandler(KeyUpEvent, value); remove => RemoveHandler(KeyUpEvent, value); }
    public event EventHandler<TextInputEventArgs> TextInput { add => AddHandler(TextInputEvent, value); remove => RemoveHandler(TextInputEvent, value); }
    public event EventHandler<GotFocusEventArgs> GotFocus { add => AddHandler(GotFocusEvent, value); remove => RemoveHandler(GotFocusEvent, value); }
    public event EventHandler<RoutedEventArgs> LostFocus { add => AddHandler(LostFocusEvent, value); remove => RemoveHandler(LostFocusEvent, value); }

    // ---- Fokus --------------------------------------------------------------------------------------

    public bool IsFocused => _wurzel is { } w && ReferenceEquals(w.Fokus, this);

    public bool IsKeyboardFocusWithin
    {
        get
        {
            for (var c = _wurzel?.Fokus; c is not null; c = c.Parent)
            {
                if (ReferenceEquals(c, this))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public bool IsPointerOver { get; internal set; }

    public bool Focus(NavigationMethod art = NavigationMethod.Unspecified) => _wurzel?.FokusSetzen(this, art) == true;

    protected override void OnPropertyChanged(MerkmalGeaendert e)
    {
        var w = e.Property.Wirkung;
        if (e.Property == IsVisibleProperty)
        {
            // Kinder eines unsichtbaren Elements wurden nicht gemessen
            InvalidateMeasure();
            LageNeu = true;
            _wurzel?.SichtbarGeaendert(this);
            return;
        }
        if ((w & Wirkung.Messen) != 0)
        {
            InvalidateMeasure();
        }
        else if ((w & Wirkung.Anordnen) != 0)
        {
            InvalidateArrange();
        }
        if ((w & (Wirkung.Zeichnen | Wirkung.Messen)) != 0)
        {
            InvalidateVisual();
        }
        if ((w & Wirkung.Erbt) != 0 || e.Property == IsEnabledProperty)
        {
            foreach (var k in _kinder)
            {
                k.ErbeWirkt(w);
            }
        }
    }

    private void ErbeWirkt(Wirkung w)
    {
        ZeichnenNoetig = true;
        if ((w & Wirkung.Messen) != 0)
        {
            _gemessen = _angeordnet = false;
        }
        foreach (var k in _kinder)
        {
            k.ErbeWirkt(w);
        }
    }

    public override string ToString() => GetType().Name + (Name is null ? "" : " " + Name);
}

/// <summary>Erst vergroessern, dann verschieben.</summary>
public readonly record struct Umformung(double Faktor, Vector Versatz)
{
    public static readonly Umformung Keine = new(1, default);
}

public enum StandardCursorType
{
    Arrow,
    Hand,
    Cross,
    SizeAll,
    Ibeam,
    SizeWestEast,
    SizeNorthSouth,
    No,
}

public sealed class Cursor(StandardCursorType art)
{
    public static readonly Cursor Default = new(StandardCursorType.Arrow);

    public StandardCursorType Art { get; } = art;
}

/// <summary>Seltene Angaben zu einem Element: Tipp und Angaben fuer den Screenreader.</summary>
internal sealed class Beiwerk
{
    public object? Tipp { get; set; }
    public bool TippAuchGesperrt { get; set; }
    public bool TippOffen { get; set; }
    public string? Name { get; set; }
    public string? Hilfe { get; set; }
    public Control? Beschriftung { get; set; }
    public AutomationLiveSetting Lebend { get; set; }
    public AccessibilityView Sicht { get; set; }
    public KeyboardNavigationMode Tabben { get; set; }
}

public enum AutomationLiveSetting
{
    Off,
    Polite,
    Assertive,
}

public enum AccessibilityView
{
    Default,
    Raw,
}

public static class AutomationProperties
{
    public static void SetName(Control c, string? name)
    {
        c.Beiwerk.Name = name;
        c.Wurzel?.NamenGeaendert();
    }

    public static string? GetName(Control c) => c.BeiwerkOderNichts?.Name;

    public static void SetHelpText(Control c, string? text) => c.Beiwerk.Hilfe = text;

    public static string? GetHelpText(Control c) => c.BeiwerkOderNichts?.Hilfe;

    public static void SetLabeledBy(Control c, Control? beschriftung) => c.Beiwerk.Beschriftung = beschriftung;

    public static Control? GetLabeledBy(Control c) => c.BeiwerkOderNichts?.Beschriftung;

    public static void SetLiveSetting(Control c, AutomationLiveSetting wert) => c.Beiwerk.Lebend = wert;

    public static AutomationLiveSetting GetLiveSetting(Control c) => c.BeiwerkOderNichts?.Lebend ?? AutomationLiveSetting.Off;

    public static void SetAccessibilityView(Control c, AccessibilityView wert) => c.Beiwerk.Sicht = wert;

    public static AccessibilityView GetAccessibilityView(Control c) => c.BeiwerkOderNichts?.Sicht ?? AccessibilityView.Default;
}

public static class ToolTip
{
    public static void SetTip(Control c, object? tipp) => c.Beiwerk.Tipp = tipp;

    public static object? GetTip(Control c) => c.BeiwerkOderNichts?.Tipp;

    public static void SetShowOnDisabled(Control c, bool an) => c.Beiwerk.TippAuchGesperrt = an;

    public static bool GetIsOpen(Control c) => c.BeiwerkOderNichts?.TippOffen == true;

    public static void SetIsOpen(Control c, bool offen) => c.Wurzel?.TippZeigen(c, offen);
}

public static class KeyboardNavigation
{
    public static void SetTabNavigation(Control c, KeyboardNavigationMode art) => c.Beiwerk.Tabben = art;

    public static KeyboardNavigationMode GetTabNavigation(Control c) => c.BeiwerkOderNichts?.Tabben ?? KeyboardNavigationMode.Continue;
}

/// <summary>Suche im Baum der Bausteine (ohne die Teile, die ein Baustein selbst angelegt hat).</summary>
public static class Baum
{
    public static IEnumerable<Control> GetLogicalChildren(this Control c) => c.Kinder.Where(k => !k.Innenteil);

    public static IEnumerable<Control> GetLogicalDescendants(this Control c)
    {
        foreach (var k in c.Kinder.ToArray())
        {
            if (!k.Innenteil)
            {
                yield return k;
            }
            foreach (var n in k.GetLogicalDescendants())
            {
                yield return n;
            }
        }
    }

    public static IEnumerable<Control> GetVisualDescendants(this Control c)
    {
        foreach (var k in c.Kinder.ToArray())
        {
            yield return k;
            foreach (var n in k.GetVisualDescendants())
            {
                yield return n;
            }
        }
    }

    public static IEnumerable<Control> GetSelfAndVisualDescendants(this Control c) => c.GetVisualDescendants().Prepend(c);

    public static IEnumerable<Control> LogischeNachfahren(this Control c) => c.GetLogicalDescendants();

    public static IEnumerable<Control> GetLogicalAncestors(this Control c)
    {
        for (var p = c.Parent; p is not null; p = p.Parent)
        {
            yield return p;
        }
    }

    public static IEnumerable<Control> GetVisualAncestors(this Control c) => c.GetLogicalAncestors();

    public static T? FindLogicalAncestorOfType<T>(this Control c, bool includeSelf = false) where T : class =>
        (includeSelf ? c.GetLogicalAncestors().Prepend(c) : c.GetLogicalAncestors()).OfType<T>().FirstOrDefault();

    public static T? FindAncestorOfType<T>(this Control c, bool includeSelf = false) where T : class => c.FindLogicalAncestorOfType<T>(includeSelf);

    public static bool IsLogicalAncestorOf(this Control c, Control? kind) => kind?.GetLogicalAncestors().Contains(c) == true;

    public static bool IsVisualAncestorOf(this Control c, Control? kind) => c.IsLogicalAncestorOf(kind);

    /// <summary>Verweis auf eine Ressource (Farbe, Schriftgroesse) fuer <see cref="Objekt.Bind"/>.</summary>
    public static Ressource GetResourceObservable(this Control c, string schluessel, Func<object?, object?>? umrechnen = null) => new(schluessel, umrechnen);
}
