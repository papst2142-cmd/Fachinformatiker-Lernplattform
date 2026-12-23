namespace Stadtbau.Bausteine;

/// <summary>Text, auf Wunsch mit Umbruch.</summary>
public class TextBlock : Control
{
    public static readonly Merkmal TextProperty = new(nameof(Text), null, Wirkung.Messen);
    public static readonly Merkmal TextWrappingProperty = new(nameof(TextWrapping), TextWrapping.NoWrap, Wirkung.Messen);
    public static readonly Merkmal TextAlignmentProperty = new(nameof(TextAlignment), TextAlignment.Left, Wirkung.Zeichnen);
    public static readonly Merkmal TextTrimmingProperty = new(nameof(TextTrimming), TextTrimming.None, Wirkung.Messen);
    public static readonly Merkmal MaxLinesProperty = new(nameof(MaxLines), 0, Wirkung.Messen);
    public static readonly Merkmal PaddingProperty = new(nameof(Padding), default(Thickness), Wirkung.Messen);
    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);

    private List<Textzeile>? _zeilen;
    private double _zeilenBreite = double.NaN;

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public TextWrapping TextWrapping { get => Wert<TextWrapping>(TextWrappingProperty); set => SetValue(TextWrappingProperty, value); }
    public TextAlignment TextAlignment { get => Wert<TextAlignment>(TextAlignmentProperty); set => SetValue(TextAlignmentProperty, value); }
    public TextTrimming TextTrimming { get => Wert<TextTrimming>(TextTrimmingProperty); set => SetValue(TextTrimmingProperty, value); }
    public int MaxLines { get => Wert<int>(MaxLinesProperty); set => SetValue(MaxLinesProperty, value); }
    public Thickness Padding { get => Wert<Thickness>(PaddingProperty); set => SetValue(PaddingProperty, value); }
    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public FontStyle FontStyle { get; set; }

    private Typeface Schriftart => new(FontFamily, FontStyle, FontWeight);

    /// <summary>Zeilen des Texts in dieser Breite.</summary>
    internal List<Textzeile> Zeilen(double breite)
    {
        if (_zeilen is null || !_zeilenBreite.Equals(breite))
        {
            _zeilen = Umbruch.Zeilen(Text ?? "", Schriftart, FontSize, breite, TextWrapping, TextTrimming, MaxLines);
            _zeilenBreite = breite;
        }
        return _zeilen;
    }

    /// <summary>Die Zeilen, wie sie im Bild stehen (Layoutpruefung).</summary>
    internal IReadOnlyList<Textzeile> ZeilenImBild => Zeilen(Math.Max(0, Bounds.Width - Padding.Left - Padding.Right));

    protected override void OnPropertyChanged(MerkmalGeaendert e)
    {
        _zeilen = null;
        base.OnPropertyChanged(e);
        if (e.Property == TextProperty && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off && Text is { Length: > 0 } t)
        {
            Wurzel?.Ansagen(t, AutomationProperties.GetLiveSetting(this) == AutomationLiveSetting.Assertive);
        }
    }

    protected override void OnRessourcenGeaendert() => _zeilen = null;

    protected override Size MeasureOverride(Size verfuegbar)
    {
        _zeilen = null;
        var z = Zeilen(Math.Max(0, verfuegbar.Width - Padding.Left - Padding.Right));
        var hoehe = Textmesser.Aktuell.Zeile(Schriftart, FontSize).Hoehe;
        return new Size(z.Max(x => x.Breite), z.Count * hoehe).Inflate(Padding);
    }

    public override void Render(DrawingContext c)
    {
        if (Background is { } b)
        {
            c.FillRectangle(b, new Rect(Bounds.Size));
        }
        if (Foreground is not { } farbe)
        {
            return;
        }
        var platz = Math.Max(0, Bounds.Width - Padding.Left - Padding.Right);
        var schrift = Schriftart;
        var (hoehe, grund) = Textmesser.Aktuell.Zeile(schrift, FontSize);
        var y = Padding.Top + grund;
        foreach (var z in Zeilen(platz))
        {
            var x = TextAlignment switch { TextAlignment.Center => (platz - z.Breite) / 2, TextAlignment.Right => platz - z.Breite, _ => 0 };
            c.Zeile(farbe, schrift, FontSize, z.Text, new Point(Padding.Left + x, y));
            y += hoehe;
        }
    }
}

/// <summary>
/// Eingabefeld. Am Geraet legt das Programm beim Fokus ein Feld von Godot genau darueber (Auswahl, Zwischenablage,
/// Bildschirmtastatur); Text und Grenzen stehen immer hier.
/// </summary>
public class TextBox : Control
{
    public static readonly Merkmal TextProperty = new(nameof(Text), "", Wirkung.Messen);
    public static readonly Merkmal PlaceholderTextProperty = new(nameof(PlaceholderText), null, Wirkung.Zeichnen);
    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderBrushProperty = new(nameof(BorderBrush), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderThicknessProperty = new(nameof(BorderThickness), new Thickness(1), Wirkung.Messen);
    public static readonly Merkmal CornerRadiusProperty = new(nameof(CornerRadius), new CornerRadius(8), Wirkung.Zeichnen);
    public static readonly Merkmal PaddingProperty = new(nameof(Padding), new Thickness(10, 6), Wirkung.Messen);

    public static readonly RoutedEvent<RoutedEventArgs> TextChangedEvent = new("TextChanged", RoutingStrategies.Bubble);

    private int _marke;
    private int _anker;

    public TextBox()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Ibeam);
    }

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set
        {
            var neu = value ?? "";
            if (MaxLength > 0 && neu.Length > MaxLength)
            {
                neu = neu[..MaxLength];
            }
            SetValue(TextProperty, neu);
        }
    }

    public string? PlaceholderText { get => (string?)GetValue(PlaceholderTextProperty); set => SetValue(PlaceholderTextProperty, value); }
    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public IBrush? BorderBrush { get => (IBrush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public Thickness BorderThickness { get => Wert<Thickness>(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public CornerRadius CornerRadius { get => Wert<CornerRadius>(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public Thickness Padding { get => Wert<Thickness>(PaddingProperty); set => SetValue(PaddingProperty, value); }
    public TextWrapping TextWrapping { get; set; }
    public TextAlignment TextAlignment { get; set; }
    public bool AcceptsReturn { get; set; }
    public bool IsReadOnly { get; set; }
    public int MaxLength { get; set; }
    public int MaxLines { get; set; }
    public int MinLines { get; set; }
    public VerticalAlignment VerticalContentAlignment { get; set; } = VerticalAlignment.Center;

    /// <summary>Ein Feld des Programms liegt darueber und zeichnet Text und Schreibmarke selbst.</summary>
    public bool Ueberdeckt { get; set; }

    public event EventHandler<RoutedEventArgs> TextChanged { add => AddHandler(TextChangedEvent, value); remove => RemoveHandler(TextChangedEvent, value); }

    public int CaretIndex
    {
        get => _marke;
        set
        {
            _marke = _anker = Math.Clamp(value, 0, (Text ?? "").Length);
            InvalidateVisual();
        }
    }

    public int SelectionStart
    {
        get => Math.Min(_anker, _marke);
        set
        {
            _anker = Math.Clamp(value, 0, (Text ?? "").Length);
            InvalidateVisual();
        }
    }

    public int SelectionEnd
    {
        get => Math.Max(_anker, _marke);
        set
        {
            _marke = Math.Clamp(value, 0, (Text ?? "").Length);
            InvalidateVisual();
        }
    }

    public string SelectedText => (Text ?? "")[SelectionStart..SelectionEnd];

    public void SelectAll()
    {
        (_anker, _marke) = (0, (Text ?? "").Length);
        AllesGewaehlt?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }

    /// <summary>Das Feld des Programms waehlt dann ebenfalls alles.</summary>
    public event EventHandler? AllesGewaehlt;

    private Typeface Schriftart => new(FontFamily, FontStyle.Normal, FontWeight);

    protected override bool Stil(Merkmal m, out object? wert)
    {
        wert = m == BackgroundProperty ? Ressourcen.Holen("Pinsel.card")
            : m == BorderBrushProperty ? Ressourcen.Holen(IsFocused ? "Pinsel.accent" : "Pinsel.border_hi")
            : m == ForegroundProperty ? Ressourcen.Holen("Pinsel.text")
            : m == MinHeightProperty ? Button.Bedienhoehe : null;
        return wert is not null;
    }

    protected override void OnPropertyChanged(MerkmalGeaendert e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == TextProperty)
        {
            var n = (Text ?? "").Length;
            (_marke, _anker) = (Math.Min(_marke, n), Math.Min(_anker, n));
            RaiseEvent(new RoutedEventArgs(TextChangedEvent));
        }
    }

    private Thickness Rand => BorderThickness + Padding;

    private bool Mehrzeilig => AcceptsReturn || TextWrapping == TextWrapping.Wrap;

    private List<Textzeile> Zeilen(double breite) => Umbruch.Zeilen(Text ?? "", Schriftart, FontSize, breite, Mehrzeilig ? TextWrapping.Wrap : TextWrapping.NoWrap);

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var platz = verfuegbar.Deflate(Rand);
        var z = Zeilen(platz.Width);
        var n = Math.Max(z.Count, MinLines);
        n = MaxLines > 0 ? Math.Min(n, MaxLines) : n;
        return new Size(Math.Min(platz.Width, z.Max(x => x.Breite) + 2), n * Textmesser.Aktuell.Zeile(Schriftart, FontSize).Hoehe).Inflate(Rand);
    }

    protected override Size ArrangeOverride(Size platz) => platz;

    public override void Render(DrawingContext c)
    {
        Kasten.Zeichnen(c, new Rect(Bounds.Size), Background, BorderBrush, BorderThickness, CornerRadius);
        if (Ueberdeckt || Foreground is not { } farbe)
        {
            return;
        }
        var innen = new Rect(Bounds.Size).Deflate(Rand);
        var (hoehe, grund) = Textmesser.Aktuell.Zeile(Schriftart, FontSize);
        if (string.IsNullOrEmpty(Text))
        {
            if (PlaceholderText is { Length: > 0 } leer && !IsFocused)
            {
                var t = Umbruch.Zeilen(leer, Schriftart, FontSize, innen.Width, TextWrapping.NoWrap, TextTrimming.CharacterEllipsis)[0].Text;
                c.Zeile(Ressourcen.Holen("Pinsel.muted") as IBrush ?? farbe, Schriftart, FontSize, t, new Point(innen.X, Oben(1) + grund));
            }
        }
        var zeilen = Zeilen(innen.Width);
        var y = Oben(zeilen.Count);
        double Bis(Textzeile z, int stelle) => Textmesser.Aktuell.Breite((Text ?? "").Substring(z.Von, Math.Clamp(stelle - z.Von, 0, z.Laenge)), Schriftart, FontSize);
        for (var i = 0; i < zeilen.Count; i++)
        {
            var z = zeilen[i];
            if (IsFocused && SelectionEnd > SelectionStart && SelectionStart < z.Von + z.Laenge + 1 && SelectionEnd > z.Von)
            {
                c.FillRectangle(Ressourcen.Holen("Pinsel.border_hi") as IBrush ?? farbe, new Rect(new Point(innen.X + Bis(z, SelectionStart), y), new Point(innen.X + Bis(z, SelectionEnd), y + hoehe)));
            }
            c.Zeile(farbe, Schriftart, FontSize, z.Text, new Point(innen.X, y + grund));
            var letzte = i == zeilen.Count - 1 || _marke < zeilen[i + 1].Von;
            if (IsFocused && _marke >= z.Von && letzte && (i == 0 || _marke >= z.Von))
            {
                var x = innen.X + Bis(z, _marke);
                c.DrawLine(new Pen(farbe, 1.5), new Point(x, y), new Point(x, y + hoehe));
            }
            y += hoehe;
        }

        double Oben(int anzahl) => Mehrzeilig || VerticalContentAlignment == VerticalAlignment.Top ? innen.Y : innen.Y + Math.Max(0, (innen.Height - (anzahl * hoehe)) / 2);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var innen = new Rect(Bounds.Size).Deflate(Rand);
        var p = e.GetPosition(this);
        var z = Zeilen(innen.Width);
        var i = Mehrzeilig ? Math.Clamp((int)((p.Y - innen.Y) / Textmesser.Aktuell.Zeile(Schriftart, FontSize).Hoehe), 0, z.Count - 1) : 0;
        var n = z[i].Laenge;
        while (n > 0 && innen.X + Textmesser.Aktuell.Breite((Text ?? "").Substring(z[i].Von, n), Schriftart, FontSize) - (FontSize / 4) > p.X)
        {
            n--;
        }
        CaretIndex = z[i].Von + n;
        e.Handled = true;
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (IsReadOnly || !IsEffectivelyEnabled || e.Text is not { Length: > 0 } t)
        {
            return;
        }
        Ersetzen(SelectionStart, SelectionEnd, t);
        e.Handled = true;
    }

    /// <summary>Text zwischen zwei Stellen ersetzen; die Schreibmarke steht danach dahinter.</summary>
    private void Ersetzen(int von, int bis, string neu)
    {
        var alt = Text ?? "";
        if (MaxLength > 0)
        {
            neu = neu[..Math.Clamp(MaxLength - (alt.Length - (bis - von)), 0, neu.Length)];
        }
        Text = alt[..von] + neu + alt[bis..];
        CaretIndex = von + neu.Length;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var t = Text ?? "";
        var gewaehlt = SelectionEnd > SelectionStart;
        var halten = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        void Gehen(int ziel)
        {
            _marke = Math.Clamp(ziel, 0, t.Length);
            _anker = halten ? _anker : _marke;
            InvalidateVisual();
        }
        switch (e.Key)
        {
            case Key.Left: Gehen(gewaehlt && !halten ? SelectionStart : _marke - 1); break;
            case Key.Right: Gehen(gewaehlt && !halten ? SelectionEnd : _marke + 1); break;
            case Key.Home: Gehen(0); break;
            case Key.End: Gehen(t.Length); break;
            case Key.A when e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta: SelectAll(); break;
            case Key.Back when !IsReadOnly && (gewaehlt || _marke > 0): Ersetzen(gewaehlt ? SelectionStart : _marke - 1, gewaehlt ? SelectionEnd : _marke, ""); break;
            case Key.Delete when !IsReadOnly && (gewaehlt || _marke < t.Length): Ersetzen(gewaehlt ? SelectionStart : _marke, gewaehlt ? SelectionEnd : _marke + 1, ""); break;
            case Key.Back or Key.Delete: break;
            case Key.Enter when AcceptsReturn && !IsReadOnly: Ersetzen(SelectionStart, SelectionEnd, "\n"); break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnGotFocus(GotFocusEventArgs e) => InvalidateVisual();

    protected override void OnLostFocus(RoutedEventArgs e) => InvalidateVisual();

    protected override void Fokusrahmen(DrawingContext c)
    {
    }
}
