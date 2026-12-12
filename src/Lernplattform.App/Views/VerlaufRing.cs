using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 0.12.2: Fortschrittsring wie ui.Ring am Handy: grauer Kreis (ring_bg), darauf ein Bogen ab
/// 12 Uhr im Uhrzeigersinn mit runden Enden und Farbverlauf von Farbe A nach Farbe B. Bei 0 ist
/// der Bogen unsichtbar. Farben sind Namen der Farbwelt (z. B. "accent", "purple"); ein
/// Farbwechsel zeichnet neu.
/// </summary>
public sealed class VerlaufRing : Control
{
    private readonly double _dicke;
    private readonly string _a;
    private readonly string _b;
    private double _anteil;

    public VerlaufRing(double anteil, string farbeA, string? farbeB = null, double dicke = 11)
    {
        _anteil = Math.Max(0, Math.Min(1, anteil));
        _a = farbeA;
        _b = farbeB ?? farbeA;
        _dicke = dicke;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        ResourcesChanged += (_, _) => InvalidateVisual();
    }

    public double Anteil
    {
        get => _anteil;
        set
        {
            _anteil = Math.Max(0, Math.Min(1, value));
            InvalidateVisual();
        }
    }

    private static Color Farbe(string name) => Color.Parse(FarbenAnwenden.Hex(name));

    public override void Render(DrawingContext dc) => Zeichne(dc, Bounds.Size, _anteil, _a, _b, _dicke);

    /// <summary>
    /// Zeichnet den Ring in ein Feld der Groesse <paramref name="feld"/> (Ursprung 0,0). A 1.60.0 (B3): auch fuer
    /// gezeichnete Teile ohne eigenes Ring-Element (Themenreihe), gleiche Rechnung.
    /// </summary>
    public static void Zeichne(DrawingContext dc, Size feld, double anteil, string a, string b, double dicke)
    {
        var groesse = Math.Min(feld.Width, feld.Height);
        if (groesse <= dicke)
        {
            return;
        }
        var mitte = new Point(feld.Width / 2, feld.Height / 2);
        var radius = (groesse - dicke) / 2;
        dc.DrawEllipse(null, new Pen(new SolidColorBrush(Farbe("ring_bg")), dicke), mitte, radius, radius);
        if (anteil <= 0)
        {
            return;
        }
        var winkel = Math.Max(0.02, anteil) * 360;
        var pinsel = new ConicGradientBrush
        {
            // Sammelliste 113 (Weisung P8-3b): Mitte fest in der Ringmitte. Relativ (0,5/0,5) bezog sie sich
            // auf die Umrandung des gezeichneten Bogens; bei einem Teilbogen lag sie dann neben der Ringmitte,
            // und statt des Verlaufs entstanden eine Farbe und ein Dreieck in der anderen.
            Center = new RelativePoint(mitte, RelativeUnit.Absolute),
            Angle = 0,   // 0 = 12 Uhr, im Uhrzeigersinn (wie rotation=-pi/2 in ui.Ring)
            GradientStops = Stopps(anteil, Farbe(a), Farbe(b), dicke / 2 / (2 * Math.PI * radius)),
        };
        var stift = new Pen(pinsel, dicke, lineCap: PenLineCap.Round);
        if (winkel >= 359.9)
        {
            dc.DrawEllipse(null, stift, mitte, radius, radius);
            return;
        }
        var start = Punkt(mitte, radius, 0);
        var ende = Punkt(mitte, radius, winkel);
        var bogen = new StreamGeometry();
        using (var ctx = bogen.Open())
        {
            ctx.BeginFigure(start, false);
            ctx.ArcTo(ende, new Size(radius, radius), 0, winkel > 180, SweepDirection.Clockwise);
            ctx.EndFigure(false);
        }
        dc.DrawGeometry(null, stift, bogen);
    }

    /// <summary>
    /// Verlauf wie ui.Ring (colors [a, b, b], stops [0, max(0,01, anteil), 1]; voll: [a, b, a]). Weisung
    /// P8-3b: hinter dem Bogen bleibt b noch fuer die Laenge der runden Kappe am Ende (<paramref name="kappe"/>
    /// = Anteil des Kreises), dann geht der Verlauf auf der freien Strecke zu a zurueck, so dass auch die
    /// Kappe am Anfang (sie ragt vor 12 Uhr) a zeigt; im Bogen und an den Kappen gibt es keinen Sprung.
    /// </summary>
    internal static GradientStops Stopps(double anteil, Color a, Color b, double kappe)
    {
        var ende = Math.Max(0.01, anteil);
        if (anteil >= 0.999)
        {
            return [new GradientStop(a, 0), new GradientStop(b, ende), new GradientStop(a, 1)];
        }
        var rand = Math.Min(kappe, (1 - ende) / 2);
        return [new GradientStop(a, 0), new GradientStop(b, ende), new GradientStop(b, ende + rand),
            new GradientStop(a, 1 - rand), new GradientStop(a, 1)];
    }

    /// <summary>Punkt auf dem Kreis; 0 Grad = 12 Uhr, im Uhrzeigersinn.</summary>
    private static Point Punkt(Point mitte, double radius, double grad)
    {
        var rad = (grad - 90) * Math.PI / 180;
        return new Point(mitte.X + radius * Math.Cos(rad), mitte.Y + radius * Math.Sin(rad));
    }

    /// <summary>
    /// Ring mit grosser Zahl und (optional) kleiner Unterzeile in der Mitte; die Groesse waechst mit
    /// der Schrift (grow). Gross: Stufe der Zahl (Python big_size), klein: Stufe der Unterzeile.
    /// </summary>
    public static Grid MitText(double anteil, string farbeA, string? farbeB, string gross, string? klein, double groesse,
        double dicke, string grossStufe = "Titel", string kleinStufe = "Winzig")
    {
        var ring = new VerlaufRing(anteil, farbeA, farbeB, dicke);
        var texte = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(dicke + 1) };
        var zahl = Schrift.Text(gross, grossStufe, FontWeight.Bold);
        zahl.TextAlignment = TextAlignment.Center;
        zahl.HorizontalAlignment = HorizontalAlignment.Center;
        texte.Children.Add(zahl);
        if (!string.IsNullOrEmpty(klein))
        {
            var unter = Schrift.Text(klein, kleinStufe, FontWeight.Normal, "Pinsel.text_dim");
            unter.TextAlignment = TextAlignment.Center;
            unter.HorizontalAlignment = HorizontalAlignment.Center;
            texte.Children.Add(unter);
        }
        var feld = new Grid { Children = { ring, texte } };
        feld.Bind(WidthProperty, feld.GetResourceObservable("Schrift.Normal", v => v is double d ? groesse * d / Schrift.Grundgroessen["Normal"] : groesse));
        feld.Bind(HeightProperty, feld.GetResourceObservable("Schrift.Normal", v => v is double d ? groesse * d / Schrift.Grundgroessen["Normal"] : groesse));
        Avalonia.Automation.AutomationProperties.SetName(feld, string.Join(" ", new[] { gross, klein }.Where(t => !string.IsNullOrEmpty(t))));
        return feld;
    }
}
