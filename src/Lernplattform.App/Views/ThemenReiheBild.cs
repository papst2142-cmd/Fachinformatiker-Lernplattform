using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Dashboard;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3, Frage 3 = a): AP1/AP2-Themenreihe (ThemeTimeline wie Python am PC) als EIN
/// gezeichnetes Element statt je Thema Spalte, Ring mit Text, Achse aus zwei Linien, Punkt und Name (rund 10 Elemente
/// je Thema). Bild wie vorher (Pixelvergleich): je Thema eine gleich breite Spalte; Ring 64 (Dicke 6, Prozent 11 fett
/// in der Mitte), darunter (Abstand 8) Achse Hoehe 14 mit Linie 2 (border_hi) links bis zur Mitte (ausser beim ersten)
/// und rechts ab der Mitte (ausser beim letzten) und Punkt 12 (gefuellt ab 1 %, sonst 10 ring_bg, Rand 2 card), darunter
/// (Abstand 8) der Name 11 text_dim mittig, Rand 4 links und rechts, passt das laengste Wort nicht, nur dieser Name
/// kleiner (<see cref="Themenname.Groesse"/>). Rechnung wie Grid/StackPanel/TextBlock/Ellipse ueber <see cref="Zeichnen"/>.
/// </summary>
public sealed class ThemenReiheBild : Control
{
    private const double Ring = 64;
    private const double Dicke = 6;
    private const double Abstand = 8;
    private const double AchseHoehe = 14;

    private readonly IReadOnlyList<DashboardThema> _themen;
    private readonly string[] _farben;

    /// <summary>Lage je Thema aus der letzten Anordnung.</summary>
    private Spalte[] _spalten = [];

    private readonly record struct Spalte(double X, double Breite, Rect Ring, Rect Zahl, Rect Name, double NameGroesse, double AchseY);

    public ThemenReiheBild(IReadOnlyList<DashboardThema> themen, string[] farben)
    {
        _themen = themen;
        _farben = farben;
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    private string Farbe(int i) => _farben[i % _farben.Length];

    /// <summary>Breite des laengsten Wortes wie <c>ThemenNameText.Breite</c>.</summary>
    private double Wort(string wort, double groesse) =>
        new FormattedText(wort, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(GetValue(TextElement.FontFamilyProperty), GetValue(TextElement.FontStyleProperty), FontWeight.Normal), groesse, null)
            .WidthIncludingTrailingWhitespace;

    /// <summary>Schriftgroesse des Namens wie <c>ThemenNameText.MeasureOverride</c> (Breite der Spalte ohne Rand).</summary>
    private double NameGroesse(string text, double breite)
    {
        var soll = Zeichnen.Pt(this, 11);
        if (!double.IsInfinity(breite) && breite > 0 && text.Length > 0)
        {
            var laengstes = text.Split(' ', ' ').Max(w => Wort(w, soll));
            return Themenname.Groesse(soll, laengstes, breite);
        }
        return soll;
    }

    /// <summary>Messen wie das Grid beim Messen: Spaltenbreite aufgeloest, aber ungerundet.</summary>
    private (double Hoehe, double[] MessBreiten, Size[] Namen, double[] NamenGroessen) Messen(double breite)
    {
        var skala = Skala;
        var n = Math.Max(1, _themen.Count);
        var gewichte = Enumerable.Repeat(1.0, n).ToArray();
        var null0 = new double[n];
        var mess = double.IsInfinity(breite) ? Enumerable.Repeat(double.PositiveInfinity, n).ToArray()
            : Zeichnen.SternSpalten(gewichte, null0, breite, skala, runden: false);
        var ring = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, Ring), skala);
        var namen = new Size[_themen.Count];
        var groessen = new double[_themen.Count];
        var hoehe = 0.0;
        for (var i = 0; i < _themen.Count; i++)
        {
            var frei = Math.Max(0, mess[i] - 8);
            groessen[i] = NameGroesse(_themen[i].Name, frei);
            namen[i] = Zeichnen.TextMessen(this, _themen[i].Name, groessen[i], FontWeight.Normal, new Size(frei, double.PositiveInfinity), skala,
                farbe: Zeichnen.Pinsel(this, "Pinsel.text_dim"));
            hoehe = Math.Max(hoehe, ring + Abstand + AchseHoehe + Abstand + namen[i].Height);
        }
        return (hoehe, mess, namen, groessen);
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var (hoehe, _, namen, _) = Messen(verfuegbar.Width);
        var ring = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, Ring), Skala);
        var breite = 0.0;
        foreach (var name in namen)
        {
            breite += Math.Max(ring, name.Width + 8);
        }
        return new Size(breite, hoehe);
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var n = Math.Max(1, _themen.Count);
        var (_, _, namen, groessen) = Messen(endgroesse.Width);
        var breiten = Zeichnen.SternSpalten(Enumerable.Repeat(1.0, n).ToArray(), new double[n], endgroesse.Width, skala);
        var ringGroesse = Zeichnen.MitSchrift(this, Ring);
        var ringHoehe = LayoutHelper.RoundLayoutValueUp(ringGroesse, skala);
        var zahlGroesse = Zeichnen.Pt(this, 11);
        _spalten = new Spalte[_themen.Count];
        var x = 0.0;
        for (var i = 0; i < _themen.Count; i++)
        {
            var b = breiten[i];
            // Ring (Grid fester Groesse mittig in der Spalte)
            var ring = Zeichnen.Anordnen(new Rect(x, 0, Math.Max(b, ringHoehe), ringHoehe), new Size(ringHoehe, ringHoehe), HorizontalAlignment.Center,
                VerticalAlignment.Stretch, skala, ringGroesse, ringGroesse);
            // Zahl: StackPanel mittig mit Rand Dicke+1 im Ring, darin der Text mittig
            var rand = Dicke + 1;
            var innen = new Size(ringGroesse - (2 * rand), double.PositiveInfinity);   // StackPanel misst nach unten ohne Grenze
            var zahlMass = Zeichnen.TextMessen(this, _themen[i].RingText, zahlGroesse, FontWeight.Bold, innen, skala, farbe: Zeichnen.Pinsel(this, "Pinsel.text"));
            var stapel = Zeichnen.MitRand(new Rect(ring.Size), zahlMass, new Thickness(rand), HorizontalAlignment.Center, VerticalAlignment.Center, skala);
            var zahl = new Rect(ring.Position + stapel.Position, stapel.Size);
            var achseY = ringHoehe + Abstand;
            var nameY = achseY + AchseHoehe + Abstand;
            var name = Zeichnen.MitRand(new Rect(x, nameY, Math.Max(b, namen[i].Width + 8), namen[i].Height), namen[i], new Thickness(4, 0),
                HorizontalAlignment.Center, VerticalAlignment.Stretch, skala);
            _spalten[i] = new Spalte(x, b, ring, zahl, name, groessen[i], achseY);
            x += b;
        }
        return endgroesse;
    }

    public override void Render(DrawingContext dc)
    {
        if (_spalten.Length != _themen.Count)
        {
            return;
        }
        var skala = Skala;
        var zahlGroesse = Zeichnen.Pt(this, 11);
        var linie = Zeichnen.Pinsel(this, "Pinsel.border_hi");
        for (var i = 0; i < _themen.Count; i++)
        {
            var t = _themen[i];
            var s = _spalten[i];
            var farbe = Farbe(i);
            using (dc.PushTransform(Matrix.CreateTranslation(s.Ring.X, s.Ring.Y)))
            {
                VerlaufRing.Zeichne(dc, s.Ring.Size, t.Prozent / 100.0, farbe, FarbenAnwenden.MischName(farbe, "text", 0.25), Dicke);
            }
            Zeichnen.Text(dc, this, s.Zahl, t.RingText, zahlGroesse, FontWeight.Bold, Zeichnen.Pinsel(this, "Pinsel.text"), TextAlignment.Center);
            // Achse: Grid "*,*" Hoehe 14, Linien Hoehe 2 mittig, Punkt ueber beide Spalten mittig
            var achse = new Rect(s.X, s.AchseY, s.Breite, AchseHoehe);
            var halb = Zeichnen.SternSpalten([1.0, 1.0], [0.0, 0.0], s.Breite, skala);
            if (i > 0)
            {
                var l = Zeichnen.Anordnen(new Rect(achse.X, achse.Y, halb[0], AchseHoehe), new Size(0, 2), HorizontalAlignment.Stretch,
                    VerticalAlignment.Center, skala, festeHoehe: 2);
                Zeichnen.Rahmen(dc, l, 0, default, linie, null);
            }
            if (i < _themen.Count - 1)
            {
                var r = Zeichnen.Anordnen(new Rect(achse.X + halb[0], achse.Y, halb[1], AchseHoehe), new Size(0, 2), HorizontalAlignment.Stretch,
                    VerticalAlignment.Center, skala, festeHoehe: 2);
                Zeichnen.Rahmen(dc, r, 0, default, linie, null);
            }
            var p = t.Prozent > 0 ? 12 : 10;
            var punkt = Zeichnen.Anordnen(achse, new Size(p, p), HorizontalAlignment.Center, VerticalAlignment.Center, skala, p, p);
            Zeichnen.Ellipse(dc, punkt, 2, Zeichnen.Pinsel(this, t.Prozent > 0 ? "Pinsel." + farbe : "Pinsel.ring_bg"), Zeichnen.Pinsel(this, "Pinsel.card"));
            Zeichnen.Text(dc, this, s.Name, t.Name, s.NameGroesse, FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.text_dim"), TextAlignment.Center);
        }
    }

    // Vorlesen: je Thema ein Eintrag "Name Prozent" (vorher Ring "0 %" und Name als eigene Texte)
    protected override AutomationPeer OnCreateAutomationPeer() => new ReihePeer(this);

    private Rect Lage(int i) => i < _spalten.Length ? new Rect(_spalten[i].X, 0, _spalten[i].Breite, Bounds.Height) : default;

    private sealed class ReihePeer(ThemenReiheBild reihe) : ControlAutomationPeer(reihe)
    {
        private List<AutomationPeer>? _themen;

        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() =>
            _themen ??= [.. reihe._themen.Select((t, i) => (AutomationPeer)new TextPeer(reihe, t.Name + " " + t.RingText, () => reihe.Lage(i)))];

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }
}
