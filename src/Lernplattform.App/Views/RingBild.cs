using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3): Fortschrittsring mit fetter Zahl in der Mitte als EIN Element (vorher
/// <see cref="VerlaufRing.MitText"/>: Raster, Ring, Stapel und Text). Bild wie vorher (Pixelvergleich): Feld der Groesse
/// <c>groesse</c> (waechst mit der Schrift), Ring wie <see cref="VerlaufRing"/>, Zahl (Schrift <c>schrift</c>, fett, text)
/// mittig mit Rand Dicke+1.
/// </summary>
public sealed class RingBild : Control
{
    private readonly double _anteil;
    private readonly string _a;
    private readonly string _b;
    private readonly string _text;
    private readonly double _groesse;
    private readonly double _dicke;
    private readonly double _schrift;
    private Rect _zahl;

    public RingBild(double anteil, string farbeA, string? farbeB, string text, double groesse, double dicke, double schrift)
    {
        _anteil = Math.Max(0, Math.Min(1, anteil));
        _a = farbeA;
        _b = farbeB ?? farbeA;
        _text = text;
        _groesse = groesse;
        _dicke = dicke;
        _schrift = schrift;
        this.Breite(groesse).HoeheMitSchrift(groesse);
        Avalonia.Automation.AutomationProperties.SetName(this, text);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    protected override Size MeasureOverride(Size verfuegbar) => default;

    protected override Size ArrangeOverride(Size endgroesse)
    {
        _zahl = ZahlRahmen(this, endgroesse, _groesse, _dicke, _text, _schrift);
        return endgroesse;
    }

    public override void Render(DrawingContext dc) => Zeichne(dc, this, Bounds.Size, _zahl, _anteil, _a, _b, _dicke, _text, _schrift);

    /// <summary>Lage der Zahl im Ringfeld (Stapel mit Rand Dicke+1 mittig, gemessen mit der ungerundeten Feldbreite).</summary>
    internal static Rect ZahlRahmen(Control wirt, Size feld, double groesse, double dicke, string text, double schrift)
    {
        var skala = LayoutHelper.GetLayoutScale(wirt);
        var rand = dicke + 1;
        var breite = Zeichnen.MitSchrift(wirt, groesse) - (2 * LayoutHelper.RoundLayoutValue(rand, skala));
        var mass = Zeichnen.TextMessen(wirt, text, Zeichnen.Pt(wirt, schrift), FontWeight.Bold, new Size(Math.Max(0, breite), double.PositiveInfinity), skala,
            farbe: Zeichnen.Pinsel(wirt, "Pinsel.text"));
        return Zeichnen.MitRand(new Rect(feld), mass, new Thickness(rand), HorizontalAlignment.Center, VerticalAlignment.Center, skala);
    }

    internal static void Zeichne(DrawingContext dc, Control wirt, Size feld, Rect zahl, double anteil, string a, string b, double dicke, string text,
        double schrift)
    {
        VerlaufRing.Zeichne(dc, feld, anteil, a, b, dicke);
        Zeichnen.Text(dc, wirt, zahl, text, Zeichnen.Pt(wirt, schrift), FontWeight.Bold, Zeichnen.Pinsel(wirt, "Pinsel.text"), TextAlignment.Center);
    }
}
