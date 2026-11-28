using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Rendering.Composition;

namespace Lernplattform.Spiel;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 2): unsichtbare Marke (1 Bildpunkt, zeichnet nichts) hinter der 3D-Flaeche. Der Faden des
/// Bildschirms ruft sie in jedem Bild auf, in dem die Flaeche sie meldet, sobald er die Oberflaeche zu zeichnen beginnt; ihr
/// Zeitstempel teilt die Strecke „bis Abgabe“ im Bericht in „Kopie und Vorbereitung“ (Avalonia kopiert vorher das ganze 3D-Bild
/// in eine neue Textur) und „Oberflaeche zeichnen und Pufferwechsel“. Nur Messung, sie aendert kein Bild und keine Eingabe.
/// </summary>
public sealed class BildschirmMarke : Control
{
    private static readonly object Bote = new();
    private CompositionCustomVisual? _visual;
    private long _gezeichnet;

    public BildschirmMarke()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Width = 1;
        Height = 1;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
    }

    /// <summary>Zeitstempel (Stopwatch) des letzten Aufrufs durch den Faden des Bildschirms, 0 = noch keiner.</summary>
    public long Gezeichnet => Volatile.Read(ref _gezeichnet);

    /// <summary>Im naechsten Bild des Bildschirms aufgerufen werden (Oberflaechen-Faden, mit dem Stapel dieses Bilds).</summary>
    public void Melden() => _visual?.SendHandlerMessage(Bote);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (ElementComposition.GetElementVisual(this)?.Compositor is not { } compositor)
        {
            return;
        }
        _visual = compositor.CreateCustomVisual(new Handler(this));
        _visual.Size = new Vector(1, 1);
        ElementComposition.SetElementChildVisual(this, _visual);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ElementComposition.SetElementChildVisual(this, null);
        _visual = null;
        base.OnDetachedFromVisualTree(e);
    }

    private sealed class Handler(BildschirmMarke marke) : CompositionCustomVisualHandler
    {
        public override void OnMessage(object message) => Invalidate();

        public override void OnRender(ImmediateDrawingContext drawingContext) =>
            Volatile.Write(ref marke._gezeichnet, Stopwatch.GetTimestamp());
    }
}
