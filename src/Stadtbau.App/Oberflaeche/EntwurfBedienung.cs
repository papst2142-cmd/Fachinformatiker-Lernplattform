using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

using Point = Avalonia.Point;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.9.0 (Weisung P12-48, Frage 5 = a): Bedienung der 3D-Vorschau im Editor „Gebäude entwerfen“. Eine durchsichtige
/// Ebene ueber der Spiel-Flaeche (wie <see cref="DreiBedienung"/> beim Bauen in 3D).
/// S 0.83.0 Schritt 2 (P12-999/1007): die ganze Auswertung von Maus und Finger, der Schatten und was gezeichnet wird, steht in
/// <see cref="EntwurfDreiAblauf"/> (Stadtbau.Core, dieselbe Auswertung wie im Godot-Werkzeug); diese Ebene reicht nur weiter und zeichnet.
/// </summary>
public sealed class EntwurfBedienung : Control, IEntwurfBild
{
    private readonly EntwurfAnsicht _ansicht;

    internal EntwurfBedienung(EntwurfAnsicht ansicht)
    {
        _ansicht = ansicht;
        Ablauf = new EntwurfDreiAblauf(ansicht.Ablauf, this);
        Focusable = true;
        ClipToBounds = true;
        // die Kamera bewegt sich: Raster, Auswahl und Schatten mitzeichnen (das Ereignis kommt aus dem Zeichnen)
        _ansicht.Drei.BildGezeichnet += () => Dispatcher.UIThread.Post(InvalidateVisual);
    }

    /// <summary>Die Auswertung (Stadtbau.Core), die diese Ebene weiterreicht.</summary>
    public EntwurfDreiAblauf Ablauf { get; }

    /// <summary>Gegenprobe im Start-Test: Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => Ablauf.GesteAltFuerTests = value; }

    /// <summary>Gruen (true), rot (false); null ohne Schatten.</summary>
    public bool? Passt => Ablauf.Passt;

    /// <summary>Gibt es gerade einen Schatten?</summary>
    public bool SchattenDa => Ablauf.SchattenDa;

    /// <summary>Feld des Schattens im Bauraster.</summary>
    public (int X, int Y)? SchattenFeld => Ablauf.SchattenFeld;

    public string? SchattenText => Ablauf.SchattenText;

    /// <summary>Zeit fuer den letzten Schatten (Pruefung mit dem neuen Teil) in ms.</summary>
    public double SchattenMs => Ablauf.SchattenMs;

    Kamera? IEntwurfBild.Kamera => _ansicht.Drei.AktuelleKamera;

    float IEntwurfBild.Breite => (float)Bounds.Width;

    float IEntwurfBild.Hoehe => (float)Bounds.Height;

    IReadOnlyList<StadtbauFund> IEntwurfBild.Funde => _ansicht.Funde;

    void IEntwurfBild.AnfordernBild() => _ansicht.Drei.AnfordernBild();

    void IEntwurfBild.NeuZeichnen() => InvalidateVisual();

    void IEntwurfBild.Melden(string text) => _ansicht.Melden(text);

    /// <summary>Der Entwurf, die Ebene oder das Teil zum Setzen hat sich geaendert: Schatten neu.</summary>
    public void StandGeaendert() => Ablauf.StandGeaendert();

    // ---- Kamera -----------------------------------------------------------------------------------

    public void Kippen(float grad) => Ablauf.Kippen(grad);

    public void Drehen(float grad) => Ablauf.Drehen(grad);

    public void Zoomen(float faktor) => Ablauf.Zoomen(faktor);

    private static Punkt P(Point p) => new(p.X, p.Y);

    /// <summary>Feld der gewaehlten Ebene unter dem Bildpunkt (oder null).</summary>
    public (int X, int Y)? FeldAn(Point p) => Ablauf.FeldAn(P(p));

    /// <summary>S 0.31.0: Raster einer Halle (siehe <see cref="EntwurfDreiAblauf.RasterHalle"/>).</summary>
    public bool RasterHalle => Ablauf.RasterHalle;

    /// <summary>Teil unter dem Bildpunkt (Ebenen bis zur gewaehlten) oder -1.</summary>
    public int TeilAn(Point p) => Ablauf.TeilAn(P(p));

    // ---- Eingabe ----------------------------------------------------------------------------------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Handled = true;
        var p = e.GetPosition(this);
        e.Pointer.Capture(this);
        var k = e.GetCurrentPoint(this).Properties;
        var maus = e.Pointer.Type == PointerType.Mouse;
        Ablauf.Druecken(new DreiAblauf.Druck(e.Pointer.Id, p.X, p.Y, maus, k.IsLeftButtonPressed, k.IsRightButtonPressed, k.IsMiddleButtonPressed,
            Leertaste: KartenFlaeche.LeertasteGehalten));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        Ablauf.Bewegen(e.Pointer.Id, p.X, p.Y, e.Pointer.Type == PointerType.Mouse);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        // zuerst auswerten, dann freigeben (Lehre S 0.5.1)
        Ablauf.Loslassen(e.Pointer.Id);
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Ablauf.Verloren(e.Pointer.Id);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        Ablauf.Rad(e.Delta.Y);
        e.Handled = true;
    }

    /// <summary>Tippen (Finger oder linke Maustaste ohne Ziehen): setzen oder waehlen.</summary>
    public void Tippen(Point p) => Ablauf.Tippen(P(p));

    /// <summary>Setzen an einem Bildpunkt (Tippen oder Start-Test): ein Schritt im Verlauf des Entwurfs.</summary>
    public int SetzenAn(Point p) => Ablauf.SetzenAn(P(p));

    // ---- Schatten ---------------------------------------------------------------------------------

    /// <summary>Schatten fuer das naechste gesetzte Teil unter dem Bildpunkt (Schweben, Finger beim Setzen).</summary>
    public void SchattenAn(Point p) => Ablauf.SchattenAn(P(p));

    /// <summary>Schatten weg (gesetzt, abgebrochen, anderes Teil).</summary>
    public void SchattenWeg() => Ablauf.SchattenWeg();

    // ---- Zeichnen ---------------------------------------------------------------------------------

    private static readonly IBrush Gruen = new SolidColorBrush(Color.Parse("#34D399"), 0.5);
    private static readonly IBrush Rot = new SolidColorBrush(Color.Parse("#F87171"), 0.55);
    private static readonly IPen RasterStift = new Pen(new SolidColorBrush(Color.Parse("#FFFFFF"), 0.35), 1);
    private static readonly IPen RasterRand = new Pen(new SolidColorBrush(Color.Parse("#111827"), 0.6), 1.5);
    private static readonly IPen RandHell = new Pen(Brushes.White, 3);
    private static readonly IPen RandDunkel = new Pen(new SolidColorBrush(Color.Parse("#111827")), 1.5);

    /// <summary>Umriss des Schattens beim letzten Zeichnen in Bildpunkten (Start-Test).</summary>
    public Rect SchattenRahmen { get; private set; }

    /// <summary>Weisung P12-137: Rahmen der Elemente ueber der Flaeche (Kamera-Karte), bezogen auf die uebergebene Flaeche.</summary>
    public Func<Visual, IReadOnlyList<Rect>>? Verdecker { get; set; }

    /// <summary>Weisung P12-137: wohin die Ebene ihre Anzeigen zuletzt gezeichnet hat (Text, Rahmen).</summary>
    public IReadOnlyList<(string Text, Rect Rahmen)> AnzeigenGezeichnet => _anzeigen;

    private readonly List<(string Text, Rect Rahmen)> _anzeigen = [];

    private static Point Q(Punkt p) => new(p.X, p.Y);

    public override void Render(DrawingContext ctx)
    {
        // durchsichtig, aber trifft (sonst gehen Maus und Finger an die Spiel-Flaeche)
        ctx.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        _anzeigen.Clear();
        if (_ansicht.Drei.AktuelleKamera is null)
        {
            return;
        }
        if (_ansicht.RasterZeigen)
        {
            foreach (var (a, b, rand) in Ablauf.RasterLinien())
            {
                ctx.DrawLine(rand ? RasterRand : RasterStift, Q(a), Q(b));
            }
        }
        var kanten = Ablauf.AuswahlKanten();
        if (kanten.Count > 0)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                foreach (var (a, b) in kanten)
                {
                    c.BeginFigure(Q(a), false);
                    c.LineTo(Q(b));
                    c.EndFigure(false);
                }
            }
            ctx.DrawGeometry(null, RandHell, g);
            ctx.DrawGeometry(null, RandDunkel, g);
        }
        SchattenRahmen = default;
        if (Ablauf.SchattenVieleck() is { } ecken)
        {
            var schatten = new StreamGeometry();
            using (var c = schatten.Open())
            {
                c.BeginFigure(Q(ecken[0]), true);
                foreach (var q in ecken.Skip(1))
                {
                    c.LineTo(Q(q));
                }
                c.EndFigure(true);
            }
            ctx.DrawGeometry(Passt == false ? Rot : Gruen, RandDunkel, schatten);
            SchattenRahmen = schatten.Bounds;
            if (SchattenText is { } text)
            {
                var ft = new FormattedText(text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 15, Brushes.White)
                {
                    MaxTextWidth = Math.Max(40, Bounds.Width - 40),
                };
                Anzeigen.Zeichnen(ctx, ft, text, new Point(8, Bounds.Height - ft.Height - 27), new Size(8, 5),
                    Passt == false ? new SolidColorBrush(Color.Parse("#7F1D1D"), 0.9) : new SolidColorBrush(Color.Parse("#111827"), 0.8), null, 6, Verdecker?.Invoke(this) ?? [], Bounds.Size, _anzeigen);
            }
        }
    }
}
