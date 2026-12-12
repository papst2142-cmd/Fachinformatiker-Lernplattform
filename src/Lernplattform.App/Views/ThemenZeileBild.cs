using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888/889, Teil B3): ein Pruefungsthema des schmalen Dashboards als EIN gezeichnetes Element statt
/// Raster "Auto,*" mit Ring und Text (3 Elemente je Thema; der Start-Test fand schmal 165 Elemente bei Grenze 160).
/// Bild wie vorher (Pixelvergleich): Ring 46 (Dicke 5, Zahl 11 fett) links mittig, mit Abstand 14 rechts der Name
/// (13 text_dim, umbrechend) mittig; Spalte rechts wie ein Stern-Spalte im Grid (Rest nach Ring und Abstand).
/// </summary>
public sealed class ThemenZeileBild : Control
{
    private const double Ring = 46;
    private const double Dicke = 5;
    private const double Schrift = 11;
    private const double Spalt = 14;

    private readonly double _anteil;
    private readonly string _a;
    private readonly string _b;
    private readonly string _ringText;
    private readonly string _name;

    private Rect _ring;
    private Rect _zahl;
    private Rect _text;

    public ThemenZeileBild(double anteil, string farbeA, string farbeB, string ringText, string name)
    {
        _anteil = Math.Max(0, Math.Min(1, anteil));
        _a = farbeA;
        _b = farbeB;
        _ringText = ringText;
        _name = name;
        Avalonia.Automation.AutomationProperties.SetName(this, name + " " + ringText);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    /// <summary>Breite der Ring-Spalte: gewuenschte Groesse des Rings (feste Breite, aufgerundet) wie die Auto-Spalte.</summary>
    private double RingSpalte => LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, Ring), Skala);

    private Size Text(double breite) =>
        Zeichnen.TextMessen(this, _name, Zeichnen.Pt(this, 13), FontWeight.Normal, new Size(breite, double.PositiveInfinity), Skala,
            farbe: Zeichnen.Pinsel(this, "Pinsel.text_dim"));

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var ring = RingSpalte;
        var rest = double.IsInfinity(verfuegbar.Width) ? double.PositiveInfinity : Math.Max(0, verfuegbar.Width - Spalt - ring);
        var text = Text(rest);
        return new Size(ring + Spalt + text.Width, Math.Max(ring, text.Height));
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var ring = RingSpalte;
        var groesse = Zeichnen.MitSchrift(this, Ring);
        var rest = Zeichnen.SternSpalten([1.0], [0.0], Math.Max(0, endgroesse.Width - Spalt - ring), skala)[0];
        var hoehe = LayoutHelper.RoundLayoutValue(endgroesse.Height, skala);
        _ring = Zeichnen.Anordnen(new Rect(0, 0, ring, hoehe), new Size(ring, ring), HorizontalAlignment.Stretch, VerticalAlignment.Center, skala,
            groesse, groesse);
        _zahl = RingBild.ZahlRahmen(this, _ring.Size, Ring, Dicke, _ringText, Schrift);
        var mass = Text(Zeichnen.SternSpalten([1.0], [0.0], Math.Max(0, endgroesse.Width - Spalt - ring), skala, runden: false)[0]);
        var platz = Zeichnen.Anordnen(new Rect(ring + Spalt, 0, rest, hoehe), mass, HorizontalAlignment.Stretch, VerticalAlignment.Center, skala);
        _text = new Rect(platz.X, platz.Y, Math.Max(platz.Width, mass.Width), mass.Height);
        return endgroesse;
    }

    public override void Render(DrawingContext dc)
    {
        using (dc.PushTransform(Matrix.CreateTranslation(_ring.X, _ring.Y)))
        {
            RingBild.Zeichne(dc, this, _ring.Size, _zahl, _anteil, _a, _b, Dicke, _ringText, Schrift);
        }
        Zeichnen.Text(dc, this, _text, _name, Zeichnen.Pt(this, 13), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.text_dim"), TextAlignment.Left);
    }
}
