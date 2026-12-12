using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3, Frage 3 = a): eine Aktivitaet des Dashboards als EIN gezeichnetes Element statt
/// Kachel mit Raster, Punkt, Stapel und zwei Texten (6 Elemente je Zeile). Bild wie vorher (Pixelvergleich): Kachel card_alt,
/// Ecken 10, Innenabstand 12/8; Raster "Auto,*" mit Abstand 10, beide mittig: Punkt 9 (Ecken 4,5) in der Farbe der Art,
/// daneben Zeile 1 (13 text_dim, eine Zeile, mit "…" gekuerzt) und mit Abstand 1 Zeile 2 (11 muted, umbrechend).
/// </summary>
public sealed class AktivitaetBild : Control
{
    private const double Punkt = 9;
    private const double Spalt = 10;
    private static readonly Thickness Innen = new(12, 8);

    private readonly string _zeile1;
    private readonly string _zeile2;
    private readonly string _farbe;

    private Rect _punkt;
    private Rect _text1;
    private Rect _text2;

    public AktivitaetBild(string zeile1, string zeile2, string farbe)
    {
        _zeile1 = zeile1;
        _zeile2 = zeile2;
        _farbe = farbe;
        Avalonia.Automation.AutomationProperties.SetName(this, zeile1 + " " + zeile2);
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    private (Size Eins, Size Zwei) Texte(double breite)
    {
        var skala = Skala;
        var eins = Zeichnen.TextMessen(this, _zeile1, Zeichnen.Pt(this, 13), FontWeight.Normal, new Size(breite, double.PositiveInfinity), skala,
            TextWrapping.NoWrap, TextTrimming.CharacterEllipsis, Zeichnen.Pinsel(this, "Pinsel.text_dim"));
        var zwei = Zeichnen.TextMessen(this, _zeile2, Zeichnen.Pt(this, 11), FontWeight.Normal, new Size(breite, double.PositiveInfinity), skala,
            farbe: Zeichnen.Pinsel(this, "Pinsel.muted"));
        return (eins, zwei);
    }

    private double TextBreite(double breite)
    {
        var rand = LayoutHelper.RoundLayoutThickness(Innen, Skala);
        return Math.Max(0, breite - rand.Left - rand.Right - Punkt - Spalt);
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var rand = LayoutHelper.RoundLayoutThickness(Innen, Skala);
        var (eins, zwei) = Texte(TextBreite(verfuegbar.Width));
        var zeile = Math.Max(Punkt, eins.Height + 1 + zwei.Height);
        return new Size(rand.Left + rand.Right + Punkt + Spalt + Math.Max(eins.Width, zwei.Width), rand.Top + rand.Bottom + zeile);
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var rand = LayoutHelper.RoundLayoutThickness(Innen, skala);
        var spalte = TextBreite(endgroesse.Width);
        var (eins, zwei) = Texte(spalte);
        var texte = new Size(Math.Max(eins.Width, zwei.Width), eins.Height + 1 + zwei.Height);
        var zeile = Math.Max(Punkt, texte.Height);
        var innen = new Rect(rand.Left, rand.Top, Math.Max(0, endgroesse.Width - rand.Left - rand.Right), zeile);
        _punkt = Zeichnen.Anordnen(new Rect(innen.X, innen.Y, Punkt, zeile), new Size(Punkt, Punkt), HorizontalAlignment.Stretch,
            VerticalAlignment.Center, skala, Punkt, Punkt);
        var stapel = Zeichnen.Anordnen(new Rect(innen.X + Punkt + Spalt, innen.Y, spalte, zeile), texte, HorizontalAlignment.Stretch,
            VerticalAlignment.Center, skala);
        _text1 = new Rect(stapel.X, stapel.Y, Math.Max(stapel.Width, eins.Width), eins.Height);
        _text2 = new Rect(stapel.X, stapel.Y + eins.Height + 1, Math.Max(stapel.Width, zwei.Width), zwei.Height);
        return endgroesse;
    }

    public override void Render(DrawingContext dc)
    {
        Zeichnen.Rahmen(dc, new Rect(Bounds.Size), 0, new CornerRadius(10), Zeichnen.Pinsel(this, "Pinsel.card_alt"), null);
        Zeichnen.Rahmen(dc, _punkt, 0, new CornerRadius(4.5), Zeichnen.Pinsel(this, _farbe), null);
        Zeichnen.Text(dc, this, _text1, _zeile1, Zeichnen.Pt(this, 13), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.text_dim"), TextAlignment.Left,
            umbruch: TextWrapping.NoWrap, kuerzen: TextTrimming.CharacterEllipsis);
        Zeichnen.Text(dc, this, _text2, _zeile2, Zeichnen.Pt(this, 11), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.muted"), TextAlignment.Left);
    }
}
