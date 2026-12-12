using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3, Frage 3 = a): Abdeckungs-Balken des Dashboards als EIN gezeichnetes Element statt
/// Stapel aus Kopfzeile (Raster mit Name und Wert) und Spur (Raster mit zwei Rahmen), 7 Elemente je Balken. Bild wie
/// vorher (Pixelvergleich): Kopf "*,Auto" mit Abstand 8 (Name 13 text_dim, Wert 12 muted), darunter (Abstand 6) Spur
/// Hoehe 8, Ecken 4, hinten ring_bg, vorn der Verlauf a/b ueber den Anteil (Spalten anteil* und (1000 - anteil)*).
/// </summary>
public sealed class BalkenBild : Control
{
    private const double Spalt = 8;
    private const double Abstand = 6;
    private const double Spur = 8;

    private readonly string _name;
    private readonly string _wert;
    private readonly int _anteil;
    private readonly string _paar;

    private Rect _nameRahmen;
    private Rect _wertRahmen;
    private Rect _spur;
    private double _vorn;

    public BalkenBild(string name, string wert, int anteil, string paar)
    {
        _name = name;
        _wert = wert;
        _anteil = anteil;
        _paar = paar;
        Avalonia.Automation.AutomationProperties.SetName(this, name + " " + wert);
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    private (Size Name, Size Wert) Kopf(double breite)
    {
        var skala = Skala;
        var wert = Zeichnen.TextMessen(this, _wert, Zeichnen.Pt(this, 12), FontWeight.Normal, new Size(double.PositiveInfinity, double.PositiveInfinity), skala,
            farbe: Zeichnen.Pinsel(this, "Pinsel.muted"));
        var frei = double.IsInfinity(breite) ? double.PositiveInfinity : Math.Max(0, breite - Spalt - wert.Width);
        var name = Zeichnen.TextMessen(this, _name, Zeichnen.Pt(this, 13), FontWeight.Normal, new Size(frei, double.PositiveInfinity), skala,
            farbe: Zeichnen.Pinsel(this, "Pinsel.text_dim"));
        return (name, wert);
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var (name, wert) = Kopf(verfuegbar.Width);
        return new Size(name.Width + Spalt + wert.Width, Math.Max(name.Height, wert.Height) + Abstand + Spur);
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var (name, wert) = Kopf(endgroesse.Width);
        var zeile = Math.Max(name.Height, wert.Height);
        var links = Math.Max(0, endgroesse.Width - Spalt - wert.Width);
        _nameRahmen = new Rect(0, 0, links, zeile);
        _wertRahmen = new Rect(links + Spalt, 0, wert.Width, zeile);
        _spur = Zeichnen.Anordnen(new Rect(0, zeile + Abstand, endgroesse.Width, Spur), default, HorizontalAlignment.Stretch,
            VerticalAlignment.Stretch, skala, festeHoehe: Spur);
        _vorn = Zeichnen.SternSpalten([_anteil, 1000 - _anteil], [0.0, 0.0], _spur.Width, skala)[0];
        return endgroesse;
    }

    public override void Render(DrawingContext dc)
    {
        Zeichnen.Text(dc, this, _nameRahmen, _name, Zeichnen.Pt(this, 13), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.text_dim"), TextAlignment.Left);
        Zeichnen.Text(dc, this, _wertRahmen, _wert, Zeichnen.Pt(this, 12), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.muted"), TextAlignment.Left);
        Zeichnen.Rahmen(dc, _spur, 0, new CornerRadius(4), Zeichnen.Pinsel(this, "Pinsel.ring_bg"), null);
        if (_anteil > 0)
        {
            Zeichnen.Rahmen(dc, new Rect(_spur.X, _spur.Y, _vorn, _spur.Height), 0, new CornerRadius(4), Zeichnen.Pinsel(this, _paar), null);
        }
    }
}
