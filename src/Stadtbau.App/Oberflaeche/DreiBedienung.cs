using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;
using Stadtbau.Core;

using Point = Avalonia.Point;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.7.0 (Weisung P12-45, Plan P12-26b Abschnitt 9): Bauen in der 3D-Ansicht. Eine durchsichtige Ebene ueber der
/// Spiel-Flaeche nimmt Maus und Finger an, die Spiel-Flaeche selbst bleibt unveraendert (das Spiel bedient sie wie
/// bisher). Seit S 0.83.0 (Weisung P12-999, Schritt 1) steht die ganze Auswertung von Maus und Finger in
/// <see cref="DreiAblauf"/> (Stadtbau.Core, dieselbe wie im Godot-Werkzeug); diese Ebene reicht die Zeiger nur weiter und
/// zeichnet Schatten, Rahmen, Griff, Pinselkreis, Tuer und Massband.
/// Maus: links auf ein Stueck waehlt und zieht es, links auf freier Flaeche schiebt die Ansicht, Doppelklick auf ein Haus
/// oeffnet den Innenraum, rechts ziehen dreht (links/rechts) und kippt (hoch/runter), mittlere Taste oder Leertaste
/// schiebt, Mausrad zoomt. Finger: ein Finger wie die linke Maustaste, zwei Finger zoomen (auseinander), kippen
/// (gemeinsam hoch/runter) und drehen (Drehung der Finger). Mit „Figur laufen lassen“ laeuft die Figur dorthin.
/// </summary>
public sealed partial class DreiBedienung : Control, IDreiBild
{
    private readonly StadtFlaeche _drei;
    private readonly KartenFlaeche _karte;

    /// <summary>Die Auswertung (dieselbe wie im Godot-Werkzeug).</summary>
    public DreiAblauf Ablauf { get; }

    /// <summary>Gegenprobe im Start-Test: Fingerauswertung wie vor S 0.5.1 (jeder Druck beginnt neu).</summary>
    public bool GesteAltFuerTests { set => Ablauf.GesteAltFuerTests = value; }

    public DreiBedienung(StadtFlaeche drei, KartenFlaeche karte)
    {
        _drei = drei;
        _karte = karte;
        Focusable = true;
        ClipToBounds = true;
        Ablauf = new DreiAblauf(karte.Ablauf, this);
        // die Kamera bewegt sich: Auswahl und Schatten mitzeichnen (das Ereignis kommt aus dem Zeichnen)
        _drei.BildGezeichnet += () => Dispatcher.UIThread.Post(InvalidateVisual);
    }

    // ---- IDreiBild ----------------------------------------------------------------------------------

    Kamera? IDreiBild.Kamera => Kamera;

    float IDreiBild.Breite => (float)Bounds.Width;

    float IDreiBild.Hoehe => (float)Bounds.Height;

    IReadOnlyList<(Vector3 Min, Vector3 Max)>? IDreiBild.Haeuser => _drei.Spiel?.Szene.Haeuser.Select(h => (h.Min, h.Max)).ToList();

    StadtSzene? IDreiBild.Szene => _drei.Spiel?.Szene;

    void IDreiBild.AnfordernBild() => _drei.AnfordernBild();

    void IDreiBild.NeuZeichnen() => InvalidateVisual();

    void IDreiBild.FigurTippen(double x, double y) => _drei.Tippen(new Point(x, y));

    // ---- weitergereicht -----------------------------------------------------------------------------

    /// <summary>Schalter „Figur laufen lassen“: Tippen laesst die Figur laufen, gebaut wird nichts.</summary>
    public bool FigurLaufen { get => Ablauf.FigurLaufen; set => Ablauf.FigurLaufen = value; }

    public double SchattenMs => Ablauf.SchattenMs;

    public bool? Passt => Ablauf.Passt;

    public bool SchattenDa => Ablauf.SchattenDa;

    public string? SchattenText => Ablauf.SchattenText;

    public string? Abbruch => Ablauf.Abbruch;

    public event Action? SchattenGeprueft { add => Ablauf.SchattenGeprueft += value; remove => Ablauf.SchattenGeprueft -= value; }

    private Projekt? Projekt => _karte.Projekt;

    private Kamera? Kamera => _drei.AktuelleKamera;

    private static Point? Pkt(Punkt? p) => p is { } q ? new Point(q.X, q.Y) : null;

    private static Punkt Pk(Point p) => new(p.X, p.Y);

    public void StandGeaendert() => Ablauf.StandGeaendert();

    public void Kippen(float grad) => Ablauf.Kippen(grad);

    public void GanzeStadt() => Ablauf.GanzeStadt();

    public void Hinfahren(double x, double y) => Ablauf.Hinfahren(x, y);

    public void Zoomen(float faktor) => Ablauf.Zoomen(faktor);

    public AussenStelle? TrefferAn(Point p) => Ablauf.TrefferAn(Pk(p));

    public void MassbandTippen(Point p) => Ablauf.MassbandTippen(Pk(p));

    internal void ZiehenTippenFuerTests(Point p) => Ablauf.ZiehenTippenFuerTests(Pk(p));

    public AussenStelle? SetzenAn(Point p) => Ablauf.SetzenAn(Pk(p));

    public void SchattenAn(Point p) => Ablauf.SchattenAn(Pk(p));

    public void SchattenWeg() => Ablauf.SchattenWeg();

    public Point? GriffMitte => Pkt(Ablauf.GriffMitte);

    public Point? Griff3D => Pkt(Ablauf.Griff3D);

    internal void GriffZiehenFuerTests(double x, double y) => Ablauf.GriffZiehenFuerTests(x, y);

    internal void ReiheTippen(Vector2 b) => Ablauf.ReiheTippen(b);

    internal void ReiheTippenFuerTests(Point p) => Ablauf.ReiheTippenFuerTests(Pk(p));

    internal void ReiheSchwebenFuerTests(Point p) => Ablauf.ReiheSchwebenFuerTests(Pk(p));

    public IReadOnlyList<Vector2> PinselZugPunkte => Ablauf.PinselZugPunkte;

    internal Vector2? GelaendeAn(Point p) => Ablauf.GelaendeAn(Pk(p));

    public Vector2? TuerPunktAn(Point p) => Ablauf.TuerPunktAn(Pk(p));

    internal void TuerTippenFuerTests(Point p) => Ablauf.TuerTippenFuerTests(Pk(p));

    // ---- Eingabe ----------------------------------------------------------------------------------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Handled = true;
        var p = e.GetPosition(this);
        e.Pointer.Capture(this);
        var k = e.GetCurrentPoint(this).Properties;
        Ablauf.Druecken(new DreiAblauf.Druck(e.Pointer.Id, p.X, p.Y, e.Pointer.Type == PointerType.Mouse, k.IsLeftButtonPressed, k.IsRightButtonPressed,
            k.IsMiddleButtonPressed, e.KeyModifiers.HasFlag(KeyModifiers.Shift), KartenFlaeche.LeertasteGehalten, e.ClickCount));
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
        var p = e.GetPosition(this);
        Ablauf.Loslassen(e.Pointer.Id, p.X, p.Y);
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

    /// <summary>Bildlage der Laengen-Beschriftung in 3D beim letzten Zeichnen (Start-Test).</summary>
    public Rect MassbandSchild { get; private set; }

    private void MassbandZeichnen(DrawingContext ctx, Kamera k)
    {
        MassbandSchild = default;
        var m = _karte.Massband;
        if (!_karte.MassbandAn || m.Anfang is not { } a
            || k.Bildpunkt(new Vector3(a.X, Bauen3D.SchattenHoehe, a.Y), (float)Bounds.Width, (float)Bounds.Height) is not { } pa)
        {
            return;
        }
        Point? ende = (m.Ende ?? m.Schwebe) is { } e && k.Bildpunkt(new Vector3(e.X, Bauen3D.SchattenHoehe, e.Y), (float)Bounds.Width, (float)Bounds.Height) is { } pe
            ? new Point(pe.X, pe.Y) : null;
        MassbandSchild = KartenFlaeche.MassbandLinie(ctx, new Point(pa.X, pa.Y), ende, m.Laenge, Bounds, Verdeckt, _anzeigen);
    }

    // ---- Drehgriff (Welle E) -----------------------------------------------------------------------

    private void GriffZeichnen(DrawingContext ctx)
    {
        if (GriffMitte is not { } m)
        {
            return;
        }
        var (gx, gy) = Drehgriff.Lage(m.X, m.Y);
        var akzent = new SolidColorBrush(Color.Parse(Lernplattform.Design.FarbenAnwenden.Aktuell.Farben["accent"]));
        var stift = new Pen(akzent, 2);
        ctx.DrawLine(new Pen(akzent, 1.5, new DashStyle([3, 2], 0)), m, new Point(gx, gy));
        ctx.DrawEllipse(Brushes.White, stift, new Point(gx, gy), Drehgriff.Halbmesser, Drehgriff.Halbmesser);
        if (Ablauf.DrehGrad is { } grad)
        {
            var w = (-90 + grad) * Math.PI / 180;
            ctx.DrawLine(new Pen(akzent, 3), m, new Point(m.X + (Drehgriff.Abstand * Math.Cos(w)), m.Y + (Drehgriff.Abstand * Math.Sin(w))));
            var gt = (grad > 0 ? "+" : "") + grad.ToString(CultureInfo.InvariantCulture) + "°";
            var ft = new FormattedText(gt, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 13, Brushes.White);
            Anzeigen.Zeichnen(ctx, ft, gt, new Point(gx + 14, gy - 10), new Size(4, 2), new SolidColorBrush(Color.Parse("#111827"), 0.8), null, 4, Verdeckt, Bounds.Size, _anzeigen);
        }
    }

    // ---- Zeichnen ---------------------------------------------------------------------------------

    private static readonly IBrush Gruen = new SolidColorBrush(Color.Parse("#34D399"), 0.5);
    private static readonly IBrush Rot = new SolidColorBrush(Color.Parse("#F87171"), 0.55);
    private static readonly IBrush Grau = new SolidColorBrush(Color.Parse("#9CA3AF"), 0.45);
    private static readonly IPen RandHell = new Pen(Brushes.White, 3);
    private static readonly IPen RandDunkel = new Pen(new SolidColorBrush(Color.Parse("#111827")), 1.5);

    /// <summary>Umriss beim letzten Zeichnen in Bildpunkten (Start-Test: der Schatten liegt unter dem Zeiger).</summary>
    public Rect SchattenRahmen { get; private set; }

    /// <summary>Weisung P12-137: wohin die Ebene ihre Anzeigen zuletzt gezeichnet hat (Text, Rahmen).</summary>
    public IReadOnlyList<(string Text, Rect Rahmen)> AnzeigenGezeichnet => _anzeigen;

    private readonly List<(string Text, Rect Rahmen)> _anzeigen = [];

    private IReadOnlyList<Rect> Verdeckt => _karte.VerdecktFuer(this);

    public override void Render(DrawingContext ctx)
    {
        // durchsichtig, aber trifft (sonst gehen Maus und Finger an die Spiel-Flaeche)
        ctx.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        _anzeigen.Clear();
        if (Kamera is not { } k || Projekt is not { } proj)
        {
            return;
        }
        MehrZeichnen(ctx, k, proj.AussenStand);
        ReiheZeichnen(ctx, k);
        if (_karte.Auswahl is { } s && !Ablauf.ZiehtStueck)
        {
            foreach (var vieleck in Bauen3D.Umriss(proj.AussenStand, s))
            {
                if (Geometrie(k, vieleck) is { } g)
                {
                    ctx.DrawGeometry(null, RandHell, g);
                    ctx.DrawGeometry(null, RandDunkel, g);
                }
            }
        }
        SchattenRahmen = default;
        if (Ablauf.SchattenDa || Ablauf.SchattenText is not null)
        {
            var pinsel = Ablauf.Passt switch { true => Gruen, false => Rot, null => Grau };
            var rahmen = default(Rect?);
            foreach (var vieleck in Ablauf.SchattenUmriss)
            {
                if (Geometrie(k, vieleck) is { } g)
                {
                    ctx.DrawGeometry(pinsel, RandDunkel, g);
                    rahmen = rahmen is { } r ? r.Union(g.Bounds) : g.Bounds;
                }
            }
            SchattenRahmen = rahmen ?? default;
            if (SchattenText is { } text)
            {
                var ft = new FormattedText(text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 15, Brushes.White)
                {
                    MaxTextWidth = Math.Max(40, Bounds.Width - 40),
                };
                Anzeigen.Zeichnen(ctx, ft, text, new Point(8, Bounds.Height - ft.Height - 27), new Size(8, 5),
                    Ablauf.Passt == false ? new SolidColorBrush(Color.Parse("#7F1D1D"), 0.9) : new SolidColorBrush(Color.Parse("#111827"), 0.8), null, 6, Verdeckt, Bounds.Size, _anzeigen);
            }
        }
        if (_karte.ZiehAnfang is { } za
            && k.Bildpunkt(new Vector3((float)za.X, Bauen3D.SchattenHoehe, (float)za.Y), (float)Bounds.Width, (float)Bounds.Height) is { } zb)
        {
            // Welle Z: der Anfang als Punkt am Boden
            ctx.DrawEllipse(Brushes.White, RandDunkel, new Point(zb.X, zb.Y), 7, 7);
        }
        MassbandZeichnen(ctx, k);
        PinselZeichnen(ctx, k);
        TuerZeichnen(ctx, k);
        GriffZeichnen(ctx);
    }

    private StreamGeometry? Geometrie(Kamera k, Vector2[] vieleck)
    {
        var punkte = new List<Point>(vieleck.Length);
        foreach (var e in vieleck)
        {
            if (k.Bildpunkt(new Vector3(e.X, Bauen3D.SchattenHoehe, e.Y), (float)Bounds.Width, (float)Bounds.Height) is not { } b)
            {
                return null;
            }
            punkte.Add(new Point(b.X, b.Y));
        }
        if (punkte.Count < 3)
        {
            return null;
        }
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(punkte[0], true);
            foreach (var q in punkte.Skip(1))
            {
                c.LineTo(q);
            }
            c.EndFigure(true);
        }
        return g;
    }
}
