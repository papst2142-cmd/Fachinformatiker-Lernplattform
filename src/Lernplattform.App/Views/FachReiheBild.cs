using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3): eine Reihe "Fortschritt je Fachbereich" als EIN gezeichnetes Element statt je
/// Fachbereich Stapel, Ring mit Text, Name und Angaben (7 Elemente je Fachbereich). Bild wie vorher (Pixelvergleich):
/// gleich breite Spalten; Ring 74 (Dicke 7, Zahl 14 fett) mittig, darunter mit Abstand 4 der Name (13 fett, mittig) und
/// mit Abstand 4 die Angaben (11 muted, mittig).
/// </summary>
public sealed class FachReiheBild : Control
{
    /// <summary>Ein Fachbereich: Anteil 0..1, Farbe, Text im Ring, Name, Angaben.</summary>
    public sealed record Feld(double Anteil, string Farbe, string Ring, string Name, string Detail);

    private const double Ring = 74;
    private const double Dicke = 7;
    private const double Schrift = 14;
    private const double Abstand = 4;

    private readonly IReadOnlyList<Feld> _felder;
    private (Rect Ring, Rect Zahl, Rect Name, Rect Detail)[] _lage = [];

    public FachReiheBild(IReadOnlyList<Feld> felder)
    {
        _felder = felder;
        ResourcesChanged += (_, _) =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        };
    }

    private double Skala => LayoutHelper.GetLayoutScale(this);

    private (Size Name, Size Detail)[] Texte(double[] breiten) =>
        [.. _felder.Select((f, i) => (
            Zeichnen.TextMessen(this, f.Name, Zeichnen.Pt(this, 13), FontWeight.Bold, new Size(breiten[i], double.PositiveInfinity), Skala,
                farbe: Zeichnen.Pinsel(this, "Pinsel.text")),
            Zeichnen.TextMessen(this, f.Detail, Zeichnen.Pt(this, 11), FontWeight.Normal, new Size(breiten[i], double.PositiveInfinity), Skala,
                farbe: Zeichnen.Pinsel(this, "Pinsel.muted"))))];

    private double[] MessBreiten(double breite)
    {
        var n = Math.Max(1, _felder.Count);
        return double.IsInfinity(breite) ? Enumerable.Repeat(double.PositiveInfinity, n).ToArray()
            : Zeichnen.SternSpalten(Enumerable.Repeat(1.0, n).ToArray(), new double[n], breite, Skala, runden: false);
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var ring = LayoutHelper.RoundLayoutValueUp(Zeichnen.MitSchrift(this, Ring), Skala);
        var texte = Texte(MessBreiten(verfuegbar.Width));
        var breite = 0.0;
        var hoehe = 0.0;
        foreach (var (name, detail) in texte)
        {
            breite += Math.Max(ring, Math.Max(name.Width, detail.Width));
            hoehe = Math.Max(hoehe, ring + Abstand + name.Height + Abstand + detail.Height);
        }
        return new Size(breite, hoehe);
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        var skala = Skala;
        var n = Math.Max(1, _felder.Count);
        var texte = Texte(MessBreiten(endgroesse.Width));
        var breiten = Zeichnen.SternSpalten(Enumerable.Repeat(1.0, n).ToArray(), new double[n], endgroesse.Width, skala);
        var groesse = Zeichnen.MitSchrift(this, Ring);
        var ringHoehe = LayoutHelper.RoundLayoutValueUp(groesse, skala);
        _lage = new (Rect, Rect, Rect, Rect)[_felder.Count];
        var x = 0.0;
        for (var i = 0; i < _felder.Count; i++)
        {
            var b = breiten[i];
            var ring = Zeichnen.Anordnen(new Rect(x, 0, Math.Max(b, ringHoehe), ringHoehe), new Size(ringHoehe, ringHoehe), HorizontalAlignment.Center,
                VerticalAlignment.Stretch, skala, groesse, groesse);
            var zahl = RingBild.ZahlRahmen(this, ring.Size, Ring, Dicke, _felder[i].Ring, Schrift);
            var (name, detail) = texte[i];
            var nameY = ringHoehe + Abstand;
            var detailY = nameY + name.Height + Abstand;
            _lage[i] = (ring, new Rect(ring.Position + zahl.Position, zahl.Size), new Rect(x, nameY, Math.Max(b, name.Width), name.Height),
                new Rect(x, detailY, Math.Max(b, detail.Width), detail.Height));
            x += b;
        }
        return endgroesse;
    }

    public override void Render(DrawingContext dc)
    {
        if (_lage.Length != _felder.Count)
        {
            return;
        }
        for (var i = 0; i < _felder.Count; i++)
        {
            var f = _felder[i];
            var (ring, zahl, name, detail) = _lage[i];
            using (dc.PushTransform(Matrix.CreateTranslation(ring.X, ring.Y)))
            {
                RingBild.Zeichne(dc, this, ring.Size, new Rect(zahl.Position - ring.Position, zahl.Size), f.Anteil, f.Farbe, f.Farbe, Dicke, f.Ring, Schrift);
            }
            Zeichnen.Text(dc, this, name, f.Name, Zeichnen.Pt(this, 13), FontWeight.Bold, Zeichnen.Pinsel(this, "Pinsel.text"), TextAlignment.Center);
            Zeichnen.Text(dc, this, detail, f.Detail, Zeichnen.Pt(this, 11), FontWeight.Normal, Zeichnen.Pinsel(this, "Pinsel.muted"), TextAlignment.Center);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ReihePeer(this);

    private sealed class ReihePeer(FachReiheBild reihe) : ControlAutomationPeer(reihe)
    {
        private List<AutomationPeer>? _felder;

        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() =>
            _felder ??= [.. reihe._felder.Select((f, i) => (AutomationPeer)new TextPeer(reihe, f.Name + " " + f.Ring + " " + f.Detail,
                () => i < reihe._lage.Length ? reihe._lage[i].Ring.Union(reihe._lage[i].Detail) : default))];

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }
}
