using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Dashboard;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3, Frage 3 = a): die Tage des Kalenders "Lerntage" als EIN gezeichnetes Element statt
/// eines Rasters mit Rahmen, Kreis und Zahl je Tag (rund 110 Elemente). Bild wie vorher (Pixelvergleich): Wochentage
/// (11, Sa/So accent2, sonst muted) in sieben gleichen Spalten, je Woche eine Zeile der Hoehe 32, je Tag ein Kreis 28
/// mittig (Lerntag purple gefuellt mit sidebar-farbener fetter Zahl, heute Ring 2 accent, Wochenende accent2, sonst
/// text_dim, Zahl 12). Rechnung wie Grid/Border/TextBlock ueber <see cref="Zeichnen"/>. Vorlesen: je Tag ein eigener
/// Eintrag "12. Dezember 2026" (Frage 2 = a), ohne Layout.
/// </summary>
public sealed class LerntageRaster : Control
{
    private const string Namen = "MDMDFSS";

    private DashboardKalender? _monat;

    /// <summary>Spaltenbreiten und Zeilenhoehen der letzten Anordnung (fuer Zeichnen und Vorlesen).</summary>
    private double[] _spalten = [];
    private double _kopfHoehe;
    private double _zeile;

    public void Setzen(DashboardKalender monat)
    {
        _monat = monat;
        InvalidateMeasure();
        InvalidateVisual();
        _peer?.Neu();
    }

    /// <summary>Tage mit Lage (Spalte, Woche ab 1) des gezeigten Monats.</summary>
    public IEnumerable<(int Tag, int Spalte, int Woche)> Tage()
    {
        if (_monat is null)
        {
            yield break;
        }
        var woche = 0;
        foreach (var w in _monat.Wochen)
        {
            woche++;
            for (var i = 0; i < w.Count; i++)
            {
                if (w[i] != 0)
                {
                    yield return (w[i], i, woche);
                }
            }
        }
    }

    public DashboardKalender? Monat => _monat;

    public LerntageRaster()
    {
        // Farbwelt oder Schriftstufe gewechselt: neu messen und zeichnen (wie die Bindungen der Elemente vorher)
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    private Size NameGroesse(int i, double breite) =>
        Zeichnen.TextMessen(this, Namen[i].ToString(), Zeichnen.Pt(this, 11), FontWeight.Normal, new Size(breite, double.PositiveInfinity), Skala,
            farbe: Zeichnen.Pinsel(this, i > 4 ? "Pinsel.accent2" : "Pinsel.muted"));

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var skala = Skala;
        var spalte = double.IsInfinity(verfuegbar.Width) ? double.PositiveInfinity : verfuegbar.Width / 7;
        var kreis = LayoutHelper.RoundLayoutSizeUp(new Size(Zeichnen.MitSchrift(this, 28), Zeichnen.MitSchrift(this, 28)), skala);
        var zelle = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, 32), skala);
        var breite = 0.0;
        var kopf = 0.0;
        for (var i = 0; i < 7; i++)
        {
            var n = NameGroesse(i, spalte);
            breite += Math.Max(n.Width, kreis.Width);
            kopf = Math.Max(kopf, n.Height);
        }
        var wochen = _monat?.Wochen.Count ?? 0;
        return new Size(breite, kopf + (wochen * zelle));
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var kreisBreite = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, 28), skala);
        var mindest = new double[7];
        _kopfHoehe = 0;
        for (var i = 0; i < 7; i++)
        {
            var n = NameGroesse(i, endgroesse.Width / 7);
            mindest[i] = Math.Max(n.Width, kreisBreite);
            _kopfHoehe = Math.Max(_kopfHoehe, n.Height);
        }
        _spalten = Zeichnen.SternSpalten([1, 1, 1, 1, 1, 1, 1], mindest, endgroesse.Width, skala);
        _zeile = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, 32), skala);
        return endgroesse;
    }

    private double SpalteX(int i)
    {
        var x = 0.0;
        for (var k = 0; k < i; k++)
        {
            x += _spalten[k];
        }
        return x;
    }

    /// <summary>Lage des Kreises eines Tages (wie Rahmen "zelle" mit Kreis "kreis" mittig im Raster).</summary>
    private Rect KreisRahmen(int spalte, int woche)
    {
        var skala = Skala;
        var y = _kopfHoehe + ((woche - 1) * _zeile);
        var zelle = Zeichnen.Anordnen(new Rect(SpalteX(spalte), y, _spalten[spalte], _zeile), default, HorizontalAlignment.Stretch,
            VerticalAlignment.Stretch, skala, festeHoehe: Zeichnen.MitSchrift(this, 32));
        var k = Zeichnen.MitSchrift(this, 28);
        return Zeichnen.Anordnen(zelle, new Size(k, k), HorizontalAlignment.Center, VerticalAlignment.Center, skala, k, k);
    }

    public override void Render(DrawingContext dc)
    {
        if (_monat is not { } monat || _spalten.Length != 7)
        {
            return;
        }
        var skala = Skala;
        var namen = Zeichnen.Pt(this, 11);
        for (var i = 0; i < 7; i++)
        {
            Zeichnen.Text(dc, this, new Rect(SpalteX(i), 0, _spalten[i], _kopfHoehe), Namen[i].ToString(), namen, FontWeight.Normal,
                Zeichnen.Pinsel(this, i > 4 ? "Pinsel.accent2" : "Pinsel.muted"), TextAlignment.Center);
        }
        var heute = DateTime.Today;
        var zahlGroesse = Zeichnen.Pt(this, 12);
        foreach (var (tag, i, woche) in Tage())
        {
            var gelernt = monat.Lerntage.Contains(tag);
            var istHeute = monat.Jahr == heute.Year && monat.Monat == heute.Month && tag == heute.Day;
            var kreis = KreisRahmen(i, woche);
            var dicke = LayoutHelper.RoundLayoutValue(istHeute ? 2 : 0, skala);
            Zeichnen.Rahmen(dc, kreis, dicke, new CornerRadius(999), gelernt ? Zeichnen.Pinsel(this, "Pinsel.purple") : null,
                istHeute ? Zeichnen.Pinsel(this, "Pinsel.accent") : null);
            var innen = kreis.Deflate(dicke);
            var text = tag.ToString(CultureInfo.InvariantCulture);
            var gewicht = gelernt ? FontWeight.Bold : FontWeight.Normal;
            // Zahl wie TextBlock mittig im Kreis: gemessen mit dem Platz im Kreis vor dem Runden (Border misst mit der festen Groesse)
            var k = Zeichnen.MitSchrift(this, 28);
            var pinsel = Zeichnen.Pinsel(this, gelernt ? "Pinsel.sidebar" : i > 4 ? "Pinsel.accent2" : "Pinsel.text_dim");
            var gewuenscht = Zeichnen.TextMessen(this, text, zahlGroesse, gewicht, new Size(k - (2 * dicke), k - (2 * dicke)), skala, farbe: pinsel);
            var zahl = Zeichnen.Anordnen(innen, gewuenscht, HorizontalAlignment.Center, VerticalAlignment.Center, skala);
            Zeichnen.Text(dc, this, zahl, text, zahlGroesse, gewicht, pinsel, TextAlignment.Center,
                VerticalAlignment.Center);
        }
    }

    // Vorlesen (Frage 2 = a): je Tag ein eigener Eintrag mit dem Namen wie vorher am Kreis ("12. Dezember 2026")
    private RasterPeer? _peer;

    protected override AutomationPeer OnCreateAutomationPeer() => _peer = new RasterPeer(this);

    /// <summary>Lage eines Tages im Raster (fuer Vorlesen und Tests).</summary>
    public Rect TagRahmen(int spalte, int woche) => _spalten.Length == 7 ? KreisRahmen(spalte, woche) : default;

    private sealed class RasterPeer(LerntageRaster raster) : ControlAutomationPeer(raster)
    {
        private List<AutomationPeer>? _tage;

        public void Neu()
        {
            _tage = null;
            InvalidateChildren();
        }

        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore()
        {
            if (_tage is null && raster.Monat is { } monat)
            {
                _tage = [.. raster.Tage().Select(t => (AutomationPeer)new TextPeer(raster, t.Tag + ". " + monat.Titel, () => raster.TagRahmen(t.Spalte, t.Woche)))];
            }
            return _tage;
        }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }
}
