using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Spiel;
using Stadtbau.Core;

using Point = Avalonia.Point;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.50.0 (Weisung P12-234 mit P12-231 Antwort 1b): Bauen im Innenraum in 3D. Eine durchsichtige Ebene ueber der 3D-Flaeche
/// des Innenraums nimmt Maus und Finger an (die Spiel-Flaeche bleibt unveraendert). Alle Schritte laufen ueber den Grundriss
/// (dieselbe Auswahl, dieselbe Karte rechts, derselbe Verlauf, dasselbe Raster).
/// S 0.83.0 Schritt 3 (P12-999/1007): die ganze Auswertung von Maus und Finger, der Schatten mit seiner Pruefung und was gezeichnet
/// wird, steht in <see cref="InnenDreiAblauf"/> (Stadtbau.Core, dieselbe Auswertung wie im Godot-Werkzeug); diese Ebene reicht nur
/// weiter und zeichnet.
/// </summary>
public sealed class InnenDreiBedienung : Control, IInnenBild
{
    private readonly StadtFlaeche _drei;
    private readonly Func<Innenraum?> _innen;
    private readonly Func<IReadOnlyList<Rect>> _verdeckt;

    public InnenDreiBedienung(StadtFlaeche drei, GrundrissFlaeche grund, Func<Innenraum?> innen, Func<IReadOnlyList<Rect>> verdeckt)
    {
        _drei = drei;
        _innen = innen;
        _verdeckt = verdeckt;
        Ablauf = new InnenDreiAblauf(grund.Ablauf, this) { Zurueck = a => Dispatcher.UIThread.Post(a) };
        Focusable = true;
        ClipToBounds = true;
        // die Kamera bewegt sich: Auswahl und Schatten mitzeichnen (das Ereignis kommt aus dem Zeichnen)
        _drei.BildGezeichnet += () => Dispatcher.UIThread.Post(InvalidateVisual);
    }

    /// <summary>Die Auswertung (Stadtbau.Core), die diese Ebene weiterreicht.</summary>
    public InnenDreiAblauf Ablauf { get; }

    /// <summary>Nur Start-Test (Gegenprobe): Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => Ablauf.GesteAltFuerTests = value; }

    /// <summary>Schalter „Figur laufen lassen“: Tippen laesst die Figur laufen, gebaut wird nichts.</summary>
    public bool FigurLaufen { get => Ablauf.FigurLaufen; set => Ablauf.FigurLaufen = value; }

    /// <summary>Gruen (true), rot (false) oder noch in Pruefung (null); null auch ohne Schatten.</summary>
    public bool? Passt => Ablauf.Passt;

    /// <summary>Gibt es gerade einen Schatten am Boden?</summary>
    public bool SchattenDa => Ablauf.SchattenDa;

    /// <summary>Text unter dem Schatten (null = kein Schatten).</summary>
    public string? SchattenText => Ablauf.SchattenText;

    /// <summary>Zeit vom letzten Schatten-Wunsch bis zum fertigen Umriss in ms (Start-Test).</summary>
    public double SchattenMs => Ablauf.SchattenMs;

    /// <summary>Letzter Abbruch der Schatten-Pruefung (Start-Test meldet ihn).</summary>
    public string? Abbruch => Ablauf.Abbruch;

    /// <summary>Pruefung des Schattens ist fertig (Start-Test).</summary>
    public event Action? SchattenGeprueft
    {
        add => Ablauf.SchattenGeprueft += value;
        remove => Ablauf.SchattenGeprueft -= value;
    }

    Kamera? IInnenBild.Kamera => _drei.AktuelleKamera;

    float IInnenBild.Breite => (float)Bounds.Width;

    float IInnenBild.Hoehe => (float)Bounds.Height;

    Innenraum? IInnenBild.Innen => _innen();

    void IInnenBild.AnfordernBild() => _drei.AnfordernBild();

    void IInnenBild.NeuZeichnen() => InvalidateVisual();

    void IInnenBild.FigurTippen(double x, double y) => _drei.Tippen(new Point(x, y));

    /// <summary>Der Grundriss hat sich geaendert (Hauptansicht): Funde von vorher neu, Schatten weg.</summary>
    public void StandGeaendert() => Ablauf.StandGeaendert();

    private static Punkt P(Point p) => new(p.X, p.Y);

    private static Point Q(Punkt p) => new(p.X, p.Y);

    /// <summary>Moebel unter dem Bildpunkt (vorderster Kasten, sonst Boden wie der Grundriss) oder null.</summary>
    public Stelle? TrefferAn(Point p) => Ablauf.TrefferAn(P(p));

    /// <summary>Bildpunkt einer Stelle am Boden des Innenraums (Start-Test, Fotos).</summary>
    public Point? BildpunktAm(double x, double z, float hoehe = 0) => Ablauf.BildpunktAm(x, z, hoehe) is { } b ? Q(b) : null;

    // ---- Eingabe ------------------------------------------------------------------------------------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Handled = true;
        var p = e.GetPosition(this);
        e.Pointer.Capture(this);
        var k = e.GetCurrentPoint(this).Properties;
        Ablauf.Druecken(new DreiAblauf.Druck(e.Pointer.Id, p.X, p.Y, e.Pointer.Type == PointerType.Mouse, k.IsLeftButtonPressed, k.IsRightButtonPressed,
            k.IsMiddleButtonPressed, Leertaste: KartenFlaeche.LeertasteGehalten));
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
        // zuerst auswerten, dann freigeben (wie Grundriss und Draufsicht, Lehre S 0.5.1)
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

    /// <summary>Das gewaehlte Stueck dort setzen, wo der Bildpunkt den Boden trifft (derselbe Schritt wie im Grundriss).</summary>
    public Stelle? SetzenAn(Point p) => Ablauf.SetzenAn(P(p));

    /// <summary>Das gewaehlte Moebel um den Weg am Boden zwischen zwei Bildpunkten verschieben (Start-Test, gleich dem Ziehen).</summary>
    public Stelle? ZiehenVon(Point von, Point bis) => Ablauf.ZiehenVon(P(von), P(bis));

    /// <summary>Schatten fuer das naechste gesetzte Stueck unter dem Bildpunkt (Schweben, Finger beim Setzen).</summary>
    public void SchattenAn(Point p) => Ablauf.SchattenAn(P(p));

    /// <summary>Schatten weg (gesetzt, abgebrochen, abgewaehlt).</summary>
    public void SchattenWeg() => Ablauf.SchattenWeg();

    // ---- Zeichnen -----------------------------------------------------------------------------------

    private static readonly IBrush Gruen = new SolidColorBrush(Color.Parse("#34D399"), 0.5);
    private static readonly IBrush Rot = new SolidColorBrush(Color.Parse("#F87171"), 0.55);
    private static readonly IBrush Grau = new SolidColorBrush(Color.Parse("#9CA3AF"), 0.45);
    private static readonly IPen RandHell = new Pen(Brushes.White, 3);
    private static readonly IPen RandDunkel = new Pen(new SolidColorBrush(Color.Parse("#111827")), 1.5);

    /// <summary>Umriss des Schattens beim letzten Zeichnen in Bildpunkten (Start-Test: der Schatten liegt unter dem Zeiger).</summary>
    public Rect SchattenRahmen { get; private set; }

    /// <summary>Rahmen der Auswahl beim letzten Zeichnen in Bildpunkten (Start-Test, leer = keine Auswahl sichtbar).</summary>
    public Rect AuswahlRahmen { get; private set; }

    /// <summary>Weisung P12-137: wohin die Ebene ihre Anzeigen zuletzt gezeichnet hat (Text, Rahmen).</summary>
    public IReadOnlyList<(string Text, Rect Rahmen)> AnzeigenGezeichnet => _anzeigen;

    private readonly List<(string Text, Rect Rahmen)> _anzeigen = [];

    public override void Render(DrawingContext ctx)
    {
        // durchsichtig, aber trifft (sonst gehen Maus und Finger an die Spiel-Flaeche)
        ctx.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        _anzeigen.Clear();
        AuswahlRahmen = default;
        SchattenRahmen = default;
        if (_drei.AktuelleKamera is null || Ablauf.Grund.GebaeudeJetzt is null)
        {
            return;
        }
        // Auswahl: Kasten des Moebels unten und oben, damit man es auch hinter anderen erkennt
        Rect? rahmen = null;
        foreach (var vieleck in Ablauf.AuswahlVielecke())
        {
            var geo = Geometrie(vieleck);
            ctx.DrawGeometry(null, RandHell, geo);
            ctx.DrawGeometry(null, RandDunkel, geo);
            rahmen = rahmen is { } r ? r.Union(geo.Bounds) : geo.Bounds;
        }
        AuswahlRahmen = rahmen ?? default;
        if (Ablauf.VorschauDa)
        {
            var pinsel = Passt switch { true => Gruen, false => Rot, null => Grau };
            if (Ablauf.SchattenVieleck() is { } umriss)
            {
                var geo = Geometrie(umriss);
                ctx.DrawGeometry(pinsel, RandDunkel, geo);
                SchattenRahmen = geo.Bounds;
            }
            if (SchattenText is { } text)
            {
                var ft = new FormattedText(text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 15, Brushes.White)
                {
                    MaxTextWidth = Math.Max(40, Bounds.Width - 40),
                };
                Anzeigen.Zeichnen(ctx, ft, text, new Point(8, Bounds.Height - ft.Height - 27), new Size(8, 5),
                    Passt == false ? new SolidColorBrush(Color.Parse("#7F1D1D"), 0.9) : new SolidColorBrush(Color.Parse("#111827"), 0.8), null, 6, _verdeckt(), Bounds.Size, _anzeigen);
            }
        }
    }

    private static StreamGeometry Geometrie(Punkt[] punkte)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(Q(punkte[0]), true);
            foreach (var q in punkte.Skip(1))
            {
                c.LineTo(Q(q));
            }
            c.EndFigure(true);
        }
        return g;
    }
}
