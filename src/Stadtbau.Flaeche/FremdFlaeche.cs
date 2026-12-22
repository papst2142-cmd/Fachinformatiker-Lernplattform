namespace Stadtbau.Bausteine;

/// <summary>
/// Platz fuer ein Bild, das nicht aus Bausteinen besteht (die 3D-Ansicht). Zeiger und Tasten auf dem Platz gehen unveraendert an
/// <see cref="Eingabe"/>; wer das Bild liefert, holt sich das Ereignis des Systems selbst.
/// </summary>
public sealed class FremdFlaeche : Control
{
    private object? _bild;

    public FremdFlaeche()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    /// <summary>Das Bild (in Godot eine Textur); es fuellt den Platz.</summary>
    public object? Bild
    {
        get => _bild;
        set
        {
            _bild = value;
            InvalidateVisual();
        }
    }

    /// <summary>Ein Ereignis auf dem Platz; wahr = verbraucht (zaehlt nur bei Tasten, Zeiger gehoeren immer dem Bild).</summary>
    public Func<bool>? Eingabe { get; set; }

    /// <summary>Der Platz steht im Fenster (wahr) oder nicht mehr.</summary>
    public event Action<bool>? Gezeigt;

    public override void Render(DrawingContext c)
    {
        if (_bild is { } b)
        {
            c.DrawFremd(b, new Rect(Bounds.Size));
        }
    }

    protected override void OnAttachedToVisualTree()
    {
        base.OnAttachedToVisualTree();
        Gezeigt?.Invoke(true);
    }

    protected override void OnDetachedFromVisualTree()
    {
        base.OnDetachedFromVisualTree();
        Gezeigt?.Invoke(false);
    }

    private void Weiter(RoutedEventArgs e)
    {
        Eingabe?.Invoke();
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e) => Weiter(e);

    protected override void OnPointerReleased(PointerReleasedEventArgs e) => Weiter(e);

    protected override void OnPointerMoved(PointerEventArgs e) => Weiter(e);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) => Weiter(e);

    protected override void OnKeyDown(KeyEventArgs e) => e.Handled = Eingabe?.Invoke() == true;

    protected override void OnKeyUp(KeyEventArgs e) => e.Handled = Eingabe?.Invoke() == true;
}
