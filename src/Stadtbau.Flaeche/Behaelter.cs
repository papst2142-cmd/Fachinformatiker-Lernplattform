using System.Collections;
using System.Globalization;

namespace Stadtbau.Bausteine;

/// <summary>Kinderliste eines Behaelters; jede Aenderung haengt das Element in den Baum ein oder aus.</summary>
public sealed class Controls(Control besitzer) : IList<Control>, IReadOnlyList<Control>
{
    private readonly List<Control> _liste = [];

    public Control this[int i]
    {
        get => _liste[i];
        set
        {
            RemoveAt(i);
            Insert(i, value);
        }
    }

    public int Count => _liste.Count;
    public bool IsReadOnly => false;

    public void Add(Control c) => Insert(_liste.Count, c);

    public void AddRange(IEnumerable<Control> alle)
    {
        foreach (var c in alle.ToList())
        {
            Add(c);
        }
    }

    public void InsertRange(int stelle, IEnumerable<Control> alle)
    {
        foreach (var c in alle.ToList())
        {
            Insert(stelle++, c);
        }
    }

    public void Insert(int stelle, Control c)
    {
        besitzer.KindEinfuegen(stelle, c);
        _liste.Insert(stelle, c);
    }

    public bool Remove(Control c)
    {
        var i = _liste.IndexOf(c);
        if (i < 0)
        {
            return false;
        }
        RemoveAt(i);
        return true;
    }

    public void RemoveAt(int i)
    {
        var c = _liste[i];
        _liste.RemoveAt(i);
        besitzer.KindWeg(c);
    }

    public void Clear()
    {
        while (_liste.Count > 0)
        {
            RemoveAt(_liste.Count - 1);
        }
    }

    public bool Contains(Control c) => _liste.Contains(c);
    public int IndexOf(Control c) => _liste.IndexOf(c);
    public void CopyTo(Control[] ziel, int ab) => _liste.CopyTo(ziel, ab);
    public IEnumerator<Control> GetEnumerator() => _liste.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _liste.GetEnumerator();
}

/// <summary>Behaelter: alle Kinder uebereinander, auf Wunsch mit Hintergrund.</summary>
public class Panel : Control
{
    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);

    public Panel() => Children = new Controls(this);

    public Controls Children { get; }
    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    public override void Render(DrawingContext c)
    {
        if (Background is { } b)
        {
            c.FillRectangle(b, new Rect(Bounds.Size));
        }
    }

    protected override bool Trifft(Point p) => Background is not null;
}

public class StackPanel : Panel
{
    public static readonly Merkmal SpacingProperty = new(nameof(Spacing), 0.0, Wirkung.Messen);
    public static readonly Merkmal OrientationProperty = new(nameof(Orientation), Orientation.Vertical, Wirkung.Messen);

    public double Spacing { get => Wert<double>(SpacingProperty); set => SetValue(SpacingProperty, value); }
    public Orientation Orientation { get => Wert<Orientation>(OrientationProperty); set => SetValue(OrientationProperty, value); }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var quer = Orientation == Orientation.Horizontal;
        double lang = 0, breit = 0;
        var n = 0;
        var frei = quer ? verfuegbar.WithWidth(double.PositiveInfinity) : verfuegbar.WithHeight(double.PositiveInfinity);
        foreach (var k in Children)
        {
            k.Measure(frei);
            if (!k.IsVisible)
            {
                continue;
            }
            lang += (quer ? k.DesiredSize.Width : k.DesiredSize.Height) + (n++ > 0 ? Spacing : 0);
            breit = Math.Max(breit, quer ? k.DesiredSize.Height : k.DesiredSize.Width);
        }
        return quer ? new Size(lang, breit) : new Size(breit, lang);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        var quer = Orientation == Orientation.Horizontal;
        double ort = 0;
        foreach (var k in Children)
        {
            if (!k.IsVisible)
            {
                k.Arrange(default);
                continue;
            }
            var g = k.DesiredSize;
            k.Arrange(quer ? new Rect(ort, 0, g.Width, Math.Max(platz.Height, g.Height)) : new Rect(0, ort, Math.Max(platz.Width, g.Width), g.Height));
            ort += (quer ? g.Width : g.Height) + Spacing;
        }
        return platz;
    }
}

/// <summary>Kinder nebeneinander, in die naechste Zeile, sobald eins nicht mehr passt.</summary>
public class WrapPanel : Panel
{
    public static readonly Merkmal OrientationProperty = new(nameof(Orientation), Orientation.Horizontal, Wirkung.Messen);
    public static readonly Merkmal ItemSpacingProperty = new(nameof(ItemSpacing), 0.0, Wirkung.Messen);
    public static readonly Merkmal LineSpacingProperty = new(nameof(LineSpacing), 0.0, Wirkung.Messen);

    public Orientation Orientation { get => Wert<Orientation>(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public double ItemSpacing { get => Wert<double>(ItemSpacingProperty); set => SetValue(ItemSpacingProperty, value); }
    public double LineSpacing { get => Wert<double>(LineSpacingProperty); set => SetValue(LineSpacingProperty, value); }

    private List<(List<Control> Teile, double Lang, double Breit)> Zeilen(double platz)
    {
        var quer = Orientation == Orientation.Horizontal;
        var aus = new List<(List<Control>, double, double)>();
        List<Control> zeile = [];
        double lang = 0, breit = 0;
        foreach (var k in Children.Where(k => k.IsVisible))
        {
            var (l, b) = quer ? (k.DesiredSize.Width, k.DesiredSize.Height) : (k.DesiredSize.Height, k.DesiredSize.Width);
            var dazu = zeile.Count > 0 ? ItemSpacing : 0;
            if (zeile.Count > 0 && lang + dazu + l > platz + 0.01)
            {
                aus.Add((zeile, lang, breit));
                (zeile, lang, breit, dazu) = ([], 0, 0, 0);
            }
            zeile.Add(k);
            lang += dazu + l;
            breit = Math.Max(breit, b);
        }
        if (zeile.Count > 0)
        {
            aus.Add((zeile, lang, breit));
        }
        return aus;
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        foreach (var k in Children)
        {
            k.Measure(verfuegbar);
        }
        var quer = Orientation == Orientation.Horizontal;
        var z = Zeilen(quer ? verfuegbar.Width : verfuegbar.Height);
        var lang = z.Count == 0 ? 0 : z.Max(x => x.Lang);
        var breit = z.Sum(x => x.Breit) + (Math.Max(0, z.Count - 1) * LineSpacing);
        return quer ? new Size(lang, breit) : new Size(breit, lang);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        var quer = Orientation == Orientation.Horizontal;
        double ab = 0;
        foreach (var (teile, _, breit) in Zeilen(quer ? platz.Width : platz.Height))
        {
            double ort = 0;
            foreach (var k in teile)
            {
                var l = quer ? k.DesiredSize.Width : k.DesiredSize.Height;
                k.Arrange(quer ? new Rect(ort, ab, l, breit) : new Rect(ab, ort, breit, l));
                ort += l + ItemSpacing;
            }
            ab += breit + LineSpacing;
        }
        return platz;
    }
}

/// <summary>Kinder an den Raendern, das letzte fuellt den Rest.</summary>
public class DockPanel : Panel
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Seiten = new();

    public bool LastChildFill { get; set; } = true;

    public static void SetDock(Control c, Dock seite)
    {
        Seiten.AddOrUpdate(c, seite);
        c.Parent?.InvalidateMeasure();
    }

    public static Dock GetDock(Control c) => Seiten.TryGetValue(c, out var s) ? (Dock)s : Dock.Left;

    protected override Size MeasureOverride(Size verfuegbar)
    {
        double b = 0, h = 0, maxB = 0, maxH = 0;
        foreach (var k in Children)
        {
            k.Measure(new Size(Math.Max(0, verfuegbar.Width - b), Math.Max(0, verfuegbar.Height - h)));
            var g = k.DesiredSize;
            if (GetDock(k) is Dock.Left or Dock.Right)
            {
                maxH = Math.Max(maxH, h + g.Height);
                b += g.Width;
            }
            else
            {
                maxB = Math.Max(maxB, b + g.Width);
                h += g.Height;
            }
        }
        return new Size(Math.Max(maxB, b), Math.Max(maxH, h));
    }

    protected override Size ArrangeOverride(Size platz)
    {
        double l = 0, o = 0, r = 0, u = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            var k = Children[i];
            var g = k.DesiredSize;
            var rest = new Rect(l, o, Math.Max(0, platz.Width - l - r), Math.Max(0, platz.Height - o - u));
            if (LastChildFill && i == Children.Count - 1)
            {
                k.Arrange(rest);
                break;
            }
            switch (GetDock(k))
            {
                case Dock.Left:
                    k.Arrange(rest.WithWidth(Math.Min(g.Width, rest.Width)));
                    l += g.Width;
                    break;
                case Dock.Right:
                    k.Arrange(new Rect(Math.Max(l, platz.Width - r - g.Width), o, Math.Min(g.Width, rest.Width), rest.Height));
                    r += g.Width;
                    break;
                case Dock.Top:
                    k.Arrange(rest.WithHeight(Math.Min(g.Height, rest.Height)));
                    o += g.Height;
                    break;
                default:
                    k.Arrange(new Rect(l, Math.Max(o, platz.Height - u - g.Height), rest.Width, Math.Min(g.Height, rest.Height)));
                    u += g.Height;
                    break;
            }
        }
        return platz;
    }
}

/// <summary>Freie Lage je Kind (links, oben).</summary>
public class Canvas : Panel
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Orte = new();

    private static Point Ort(Control c) => Orte.TryGetValue(c, out var p) ? (Point)p : default;

    public static void SetLeft(Control c, double x) => Setzen(c, Ort(c).WithX(x));

    public static void SetTop(Control c, double y) => Setzen(c, Ort(c).WithY(y));

    public static double GetLeft(Control c) => Ort(c).X;

    public static double GetTop(Control c) => Ort(c).Y;

    private static void Setzen(Control c, Point p)
    {
        Orte.AddOrUpdate(c, p);
        c.Parent?.InvalidateArrange();
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        foreach (var k in Children)
        {
            k.Measure(Size.Infinity);
        }
        return default;
    }

    protected override Size ArrangeOverride(Size platz)
    {
        foreach (var k in Children)
        {
            k.Arrange(new Rect(Ort(k), k.DesiredSize));
        }
        return platz;
    }
}

public enum GridUnitType
{
    Auto,
    Pixel,
    Star,
}

public readonly record struct GridLength(double Value, GridUnitType GridUnitType = GridUnitType.Pixel)
{
    public static readonly GridLength Auto = new(0, GridUnitType.Auto);
    public static readonly GridLength Star = new(1, GridUnitType.Star);

    public bool IsAuto => GridUnitType == GridUnitType.Auto;
    public bool IsStar => GridUnitType == GridUnitType.Star;

    public static GridLength Parse(string s)
    {
        s = s.Trim();
        if (s == "Auto")
        {
            return Auto;
        }
        return s.EndsWith('*') ? new(s.Length == 1 ? 1 : double.Parse(s[..^1], CultureInfo.InvariantCulture), GridUnitType.Star)
            : new(double.Parse(s, CultureInfo.InvariantCulture));
    }
}

/// <summary>Zeile oder Spalte eines Rasters.</summary>
public abstract class Bahn
{
    private GridLength _laenge = GridLength.Star;

    internal Grid? Raster { get; set; }

    protected GridLength Laenge
    {
        get => _laenge;
        set
        {
            _laenge = value;
            Raster?.InvalidateMeasure();
        }
    }

    internal GridLength Mass => _laenge;
    internal double Mindest { get; set; }
    internal double Hoechst { get; set; } = double.PositiveInfinity;

    /// <summary>Ergebnis der letzten Rechnung.</summary>
    internal double Ist { get; set; }
}

public sealed class ColumnDefinition : Bahn
{
    public ColumnDefinition()
    {
    }

    public ColumnDefinition(GridLength breite) => Laenge = breite;

    public ColumnDefinition(double wert, GridUnitType art) => Laenge = new(wert, art);

    public GridLength Width { get => Laenge; set => Laenge = value; }
    public double MinWidth { get => Mindest; set => Mindest = value; }
    public double MaxWidth { get => Hoechst; set => Hoechst = value; }
    public double ActualWidth => Ist;
}

public sealed class RowDefinition : Bahn
{
    public RowDefinition()
    {
    }

    public RowDefinition(GridLength hoehe) => Laenge = hoehe;

    public RowDefinition(double wert, GridUnitType art) => Laenge = new(wert, art);

    public GridLength Height { get => Laenge; set => Laenge = value; }
    public double MinHeight { get => Mindest; set => Mindest = value; }
    public double MaxHeight { get => Hoechst; set => Hoechst = value; }
    public double ActualHeight => Ist;
}

public class Bahnen<T> : IReadOnlyList<T>, IEnumerable where T : Bahn
{
    private readonly List<T> _liste = [];
    private Grid? _raster;

    internal Grid? Raster
    {
        set
        {
            _raster = value;
            _liste.ForEach(b => b.Raster = value);
        }
    }

    public T this[int i] => _liste[i];
    public int Count => _liste.Count;

    public void Add(T b)
    {
        b.Raster = _raster;
        _liste.Add(b);
        _raster?.InvalidateMeasure();
    }

    public void Clear()
    {
        _liste.Clear();
        _raster?.InvalidateMeasure();
    }

    public void RemoveAt(int i)
    {
        _liste.RemoveAt(i);
        _raster?.InvalidateMeasure();
    }

    public IEnumerator<T> GetEnumerator() => _liste.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _liste.GetEnumerator();
}

public sealed class ColumnDefinitions : Bahnen<ColumnDefinition>
{
    public ColumnDefinitions()
    {
    }

    public ColumnDefinitions(string s)
    {
        foreach (var t in s.Split(','))
        {
            Add(new ColumnDefinition(GridLength.Parse(t)));
        }
    }
}

public sealed class RowDefinitions : Bahnen<RowDefinition>
{
    public RowDefinitions()
    {
    }

    public RowDefinitions(string s)
    {
        foreach (var t in s.Split(','))
        {
            Add(new RowDefinition(GridLength.Parse(t)));
        }
    }
}

/// <summary>Raster aus festen, passenden (Auto) und anteiligen (*) Zeilen und Spalten.</summary>
public class Grid : Panel
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, int[]> Zellen = new();

    private ColumnDefinitions _spalten = [];
    private RowDefinitions _zeilen = [];
    private double _spaltenAbstand;
    private double _zeilenAbstand;

    public ColumnDefinitions ColumnDefinitions
    {
        get
        {
            _spalten.Raster = this;
            return _spalten;
        }
        set
        {
            _spalten = value;
            value.Raster = this;
            InvalidateMeasure();
        }
    }

    public RowDefinitions RowDefinitions
    {
        get
        {
            _zeilen.Raster = this;
            return _zeilen;
        }
        set
        {
            _zeilen = value;
            value.Raster = this;
            InvalidateMeasure();
        }
    }

    public double ColumnSpacing
    {
        get => _spaltenAbstand;
        set
        {
            _spaltenAbstand = value;
            InvalidateMeasure();
        }
    }

    public double RowSpacing
    {
        get => _zeilenAbstand;
        set
        {
            _zeilenAbstand = value;
            InvalidateMeasure();
        }
    }

    // Zeile, Spalte, Zeilen, Spalten
    private static int[] Zelle(Control c) => Zellen.TryGetValue(c, out var z) ? z : [0, 0, 1, 1];

    private static void Setzen(Control c, int was, int wert)
    {
        var z = Zellen.GetValue(c, _ => [0, 0, 1, 1]);
        if (z[was] != wert)
        {
            z[was] = wert;
            c.Parent?.InvalidateMeasure();
        }
    }

    public static void SetRow(Control c, int zeile) => Setzen(c, 0, zeile);

    public static void SetColumn(Control c, int spalte) => Setzen(c, 1, spalte);

    public static void SetRowSpan(Control c, int zeilen) => Setzen(c, 2, zeilen);

    public static void SetColumnSpan(Control c, int spalten) => Setzen(c, 3, spalten);

    public static int GetRow(Control c) => Zelle(c)[0];

    public static int GetColumn(Control c) => Zelle(c)[1];

    public static int GetRowSpan(Control c) => Zelle(c)[2];

    public static int GetColumnSpan(Control c) => Zelle(c)[3];

    private readonly Bahn[] _eineSpalte = [new ColumnDefinition()];
    private readonly Bahn[] _eineZeile = [new RowDefinition()];

    private IReadOnlyList<Bahn> Spalten => _spalten.Count > 0 ? _spalten : _eineSpalte;
    private IReadOnlyList<Bahn> Zeilen => _zeilen.Count > 0 ? _zeilen : _eineZeile;

    private static (int Ab, int Zahl) Spanne(int ab, int zahl, int alle)
    {
        ab = Math.Clamp(ab, 0, alle - 1);
        return (ab, Math.Clamp(zahl, 1, alle - ab));
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var (sp, ze) = (Spalten, Zeilen);
        // 1. Spalten: feste und passende aus den Kindern, dann anteilige aus dem Rest
        Groessen(sp, verfuegbar.Width, _spaltenAbstand, 1, 3, k =>
        {
            k.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return k.DesiredSize.Width;
        });
        // 2. Zeilen: jedes Kind in seiner endgueltigen Breite
        Groessen(ze, verfuegbar.Height, _zeilenAbstand, 0, 2, k =>
        {
            k.Measure(new Size(Platz(k, sp, 1, 3, _spaltenAbstand), double.PositiveInfinity));
            return k.DesiredSize.Height;
        });
        foreach (var k in Children)
        {
            k.Measure(new Size(Platz(k, sp, 1, 3, _spaltenAbstand), Platz(k, ze, 0, 2, _zeilenAbstand)));
        }
        return new Size(Bedarf(sp, _spaltenAbstand, 1, 3, k => k.DesiredSize.Width, verfuegbar.Width), Bedarf(ze, _zeilenAbstand, 0, 2, k => k.DesiredSize.Height, verfuegbar.Height));
    }

    private static double Platz(Control k, IReadOnlyList<Bahn> bahnen, int ab, int zahl, double abstand)
    {
        var z = Zelle(k);
        var (a, n) = Spanne(z[ab], z[zahl], bahnen.Count);
        var s = (n - 1) * abstand;
        for (var i = a; i < a + n; i++)
        {
            s += bahnen[i].Ist;
        }
        return s;
    }

    private void Groessen(IReadOnlyList<Bahn> bahnen, double platz, double abstand, int ab, int zahl, Func<Control, double> wunsch)
    {
        var endlos = double.IsInfinity(platz);
        foreach (var b in bahnen)
        {
            b.Ist = b.Mass.GridUnitType == GridUnitType.Pixel ? Math.Clamp(b.Mass.Value, b.Mindest, Math.Max(b.Mindest, b.Hoechst)) : b.Mindest;
        }
        // passende Bahnen (ohne Ende auch anteilige) nach dem breitesten Kind
        foreach (var einzeln in (ReadOnlySpan<bool>)[true, false])
        {
            foreach (var k in Children)
            {
                if (!k.IsVisible)
                {
                    continue;
                }
                var z = Zelle(k);
                var (a, n) = Spanne(z[ab], z[zahl], bahnen.Count);
                if ((n == 1) != einzeln)
                {
                    continue;
                }
                var dehnbar = Enumerable.Range(a, n).Where(i => bahnen[i].Mass.IsAuto || (endlos && bahnen[i].Mass.IsStar)).ToList();
                if (dehnbar.Count == 0 || (n > 1 && !endlos && Enumerable.Range(a, n).Any(i => bahnen[i].Mass.IsStar)))
                {
                    continue;
                }
                var fehlt = wunsch(k) - Platz(k, bahnen, ab, zahl, abstand);
                if (fehlt > 0)
                {
                    foreach (var i in dehnbar)
                    {
                        bahnen[i].Ist = Math.Min(Math.Max(bahnen[i].Mindest, bahnen[i].Hoechst), bahnen[i].Ist + (fehlt / dehnbar.Count));
                    }
                }
            }
        }
        if (!endlos)
        {
            Anteilig(bahnen, platz, abstand);
        }
    }

    /// <summary>Rest auf die *-Bahnen verteilen, Mindest- und Hoechstmass zuerst.</summary>
    private static void Anteilig(IReadOnlyList<Bahn> bahnen, double platz, double abstand)
    {
        var offen = bahnen.Where(b => b.Mass.IsStar).ToList();
        var rest = Math.Max(0, platz - ((bahnen.Count - 1) * abstand) - bahnen.Where(b => !b.Mass.IsStar).Sum(b => b.Ist));
        while (offen.Count > 0)
        {
            var summe = offen.Sum(b => b.Mass.Value);
            var je = summe > 0 ? rest / summe : 0;
            var fest = offen.FirstOrDefault(b => b.Mass.Value * je < b.Mindest) ?? offen.FirstOrDefault(b => b.Mass.Value * je > b.Hoechst);
            if (fest is null)
            {
                offen.ForEach(b => b.Ist = b.Mass.Value * je);
                break;
            }
            fest.Ist = fest.Mass.Value * je < fest.Mindest ? fest.Mindest : fest.Hoechst;
            rest = Math.Max(0, rest - fest.Ist);
            offen.Remove(fest);
        }
    }

    /// <summary>Gewuenschte Groesse: anteilige Bahnen zaehlen nur mit dem, was ihre Kinder brauchen.</summary>
    private double Bedarf(IReadOnlyList<Bahn> bahnen, double abstand, int ab, int zahl, Func<Control, double> wunsch, double platz)
    {
        var brauch = bahnen.Select(b => b.Mass.IsStar && !double.IsInfinity(platz) ? b.Mindest : b.Ist).ToArray();
        foreach (var k in Children.Where(k => k.IsVisible))
        {
            var z = Zelle(k);
            var (a, n) = Spanne(z[ab], z[zahl], bahnen.Count);
            var sterne = Enumerable.Range(a, n).Where(i => bahnen[i].Mass.IsStar).ToList();
            var fehlt = wunsch(k) - brauch.Skip(a).Take(n).Sum() - ((n - 1) * abstand);
            if (sterne.Count > 0 && fehlt > 0)
            {
                sterne.ForEach(i => brauch[i] += fehlt / sterne.Count);
            }
        }
        return brauch.Sum() + ((bahnen.Count - 1) * abstand);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        var (sp, ze) = (Spalten, Zeilen);
        Anteilig(sp, platz.Width, _spaltenAbstand);
        Anteilig(ze, platz.Height, _zeilenAbstand);
        foreach (var k in Children)
        {
            var z = Zelle(k);
            var (s, _) = Spanne(z[1], z[3], sp.Count);
            var (r, _) = Spanne(z[0], z[2], ze.Count);
            k.Arrange(new Rect(sp.Take(s).Sum(b => b.Ist) + (s * _spaltenAbstand), ze.Take(r).Sum(b => b.Ist) + (r * _zeilenAbstand),
                Platz(k, sp, 1, 3, _spaltenAbstand), Platz(k, ze, 0, 2, _zeilenAbstand)));
        }
        return platz;
    }
}

/// <summary>Rahmen mit Hintergrund, Rand, runden Ecken und einem Kind.</summary>
public class Border : Control
{
    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderBrushProperty = new(nameof(BorderBrush), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderThicknessProperty = new(nameof(BorderThickness), default(Thickness), Wirkung.Messen);
    public static readonly Merkmal CornerRadiusProperty = new(nameof(CornerRadius), default(CornerRadius), Wirkung.Zeichnen);
    public static readonly Merkmal PaddingProperty = new(nameof(Padding), default(Thickness), Wirkung.Messen);

    private Control? _kind;

    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public IBrush? BorderBrush { get => (IBrush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public Thickness BorderThickness { get => Wert<Thickness>(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public CornerRadius CornerRadius { get => Wert<CornerRadius>(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public Thickness Padding { get => Wert<Thickness>(PaddingProperty); set => SetValue(PaddingProperty, value); }

    public Control? Child
    {
        get => _kind;
        set
        {
            if (ReferenceEquals(_kind, value))
            {
                return;
            }
            if (_kind is not null)
            {
                KindWeg(_kind);
            }
            _kind = value;
            if (value is not null)
            {
                KindDazu(value);
            }
        }
    }

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var rand = BorderThickness + Padding;
        _kind?.Measure(verfuegbar.Deflate(rand));
        return (_kind?.DesiredSize ?? default).Inflate(rand);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        _kind?.Arrange(new Rect(platz).Deflate(BorderThickness + Padding));
        return platz;
    }

    /// <summary>Schatten hinter dem Rahmen (Menues ueber der Karte).</summary>
    public BoxShadows? BoxShadow { get; set; }

    public override void Render(DrawingContext c)
    {
        var r = new Rect(Bounds.Size);
        if (BoxShadow is { } s)
        {
            // Stufen von aussen nach innen, zusammen so dunkel wie ein weichgezeichneter Kasten
            const int Stufen = 9;
            for (var i = 0; i < Stufen; i++)
            {
                var weit = s.Rand + (s.Weich * (0.5 - ((i + 0.5) / Stufen)));
                var q = r.Translate(new Vector(s.X, s.Y)).Inflate(weit);
                c.FillRectangle(new SolidColorBrush(s.Farbe, 1.0 / Stufen), q, (float)Math.Max(0, CornerRadius.TopLeft + weit));
            }
        }
        Kasten.Zeichnen(c, r, Background, BorderBrush, BorderThickness, CornerRadius);
    }

    protected override bool Trifft(Point p) => Background is not null;
}

/// <summary>Kasten mit Rand nach innen, wie ihn Rahmen und Knoepfe zeichnen.</summary>
internal static class Kasten
{
    public static void Zeichnen(DrawingContext c, Rect r, IBrush? grund, IBrush? rand, Thickness dicke, CornerRadius ecken)
    {
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }
        var hoechst = Math.Min(r.Width, r.Height) / 2;
        ecken = new CornerRadius(Math.Min(ecken.TopLeft, hoechst), Math.Min(ecken.TopRight, hoechst), Math.Min(ecken.BottomRight, hoechst), Math.Min(ecken.BottomLeft, hoechst));
        if (rand is null || dicke == default)
        {
            if (grund is not null)
            {
                c.DrawRectangle(grund, null, r, ecken);
            }
            return;
        }
        if (dicke.Left == dicke.Top && dicke.Left == dicke.Right && dicke.Left == dicke.Bottom)
        {
            var d = dicke.Left;
            CornerRadius Innen(CornerRadius e) => new(Math.Max(0, e.TopLeft - (d / 2)), Math.Max(0, e.TopRight - (d / 2)), Math.Max(0, e.BottomRight - (d / 2)), Math.Max(0, e.BottomLeft - (d / 2)));
            c.DrawRectangle(grund, new Pen(rand, d), r.Deflate(d / 2), Innen(ecken));
            return;
        }
        if (grund is not null)
        {
            c.DrawRectangle(grund, null, r, ecken);
        }
        if (dicke.Left > 0)
        {
            c.FillRectangle(rand, new Rect(r.X, r.Y, dicke.Left, r.Height));
        }
        if (dicke.Right > 0)
        {
            c.FillRectangle(rand, new Rect(r.Right - dicke.Right, r.Y, dicke.Right, r.Height));
        }
        if (dicke.Top > 0)
        {
            c.FillRectangle(rand, new Rect(r.X, r.Y, r.Width, dicke.Top));
        }
        if (dicke.Bottom > 0)
        {
            c.FillRectangle(rand, new Rect(r.X, r.Bottom - dicke.Bottom, r.Width, dicke.Bottom));
        }
    }
}

/// <summary>Zeigt einen Inhalt: ein Element oder einen Text.</summary>
public class ContentControl : Control
{
    public static readonly Merkmal BackgroundProperty = new(nameof(Background), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderBrushProperty = new(nameof(BorderBrush), null, Wirkung.Zeichnen);
    public static readonly Merkmal BorderThicknessProperty = new(nameof(BorderThickness), default(Thickness), Wirkung.Messen);
    public static readonly Merkmal CornerRadiusProperty = new(nameof(CornerRadius), default(CornerRadius), Wirkung.Zeichnen);
    public static readonly Merkmal PaddingProperty = new(nameof(Padding), default(Thickness), Wirkung.Messen);
    public static readonly Merkmal HorizontalContentAlignmentProperty = new(nameof(HorizontalContentAlignment), HorizontalAlignment.Stretch, Wirkung.Anordnen);
    public static readonly Merkmal VerticalContentAlignmentProperty = new(nameof(VerticalContentAlignment), VerticalAlignment.Stretch, Wirkung.Anordnen);

    private object? _inhalt;

    public IBrush? Background { get => (IBrush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public IBrush? BorderBrush { get => (IBrush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public Thickness BorderThickness { get => Wert<Thickness>(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public CornerRadius CornerRadius { get => Wert<CornerRadius>(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public Thickness Padding { get => Wert<Thickness>(PaddingProperty); set => SetValue(PaddingProperty, value); }
    public HorizontalAlignment HorizontalContentAlignment { get => Wert<HorizontalAlignment>(HorizontalContentAlignmentProperty); set => SetValue(HorizontalContentAlignmentProperty, value); }
    public VerticalAlignment VerticalContentAlignment { get => Wert<VerticalAlignment>(VerticalContentAlignmentProperty); set => SetValue(VerticalContentAlignmentProperty, value); }

    /// <summary>Das gezeigte Element (der Inhalt selbst oder sein Text).</summary>
    protected Control? Gezeigt { get; private set; }

    public object? Content
    {
        get => _inhalt;
        set
        {
            if (Equals(_inhalt, value))
            {
                return;
            }
            if (Gezeigt is { } alt)
            {
                KindWeg(alt);
                Gezeigt = null;
            }
            _inhalt = value;
            Gezeigt = value switch
            {
                null => null,
                Control c => c,
                _ => new TextBlock { Innenteil = true, Text = value.ToString() ?? "", TextWrapping = TextWrapping.Wrap },
            };
            if (Gezeigt is { } neu)
            {
                KindDazu(neu);
            }
            OnInhaltGeaendert();
        }
    }

    protected virtual void OnInhaltGeaendert()
    {
    }

    /// <summary>Platz neben dem Inhalt (Kaestchen, Pfeil).</summary>
    protected virtual Thickness Beiseite => default;

    protected override Size MeasureOverride(Size verfuegbar)
    {
        var rand = BorderThickness + Padding + Beiseite;
        Gezeigt?.Measure(verfuegbar.Deflate(rand));
        return (Gezeigt?.DesiredSize ?? default).Inflate(rand);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        if (Gezeigt is { } k)
        {
            var r = new Rect(platz).Deflate(BorderThickness + Padding + Beiseite);
            var g = k.DesiredSize;
            var b = HorizontalContentAlignment == HorizontalAlignment.Stretch ? r.Width : Math.Min(r.Width, g.Width);
            var h = VerticalContentAlignment == VerticalAlignment.Stretch ? r.Height : Math.Min(r.Height, g.Height);
            var x = HorizontalContentAlignment switch { HorizontalAlignment.Center => (r.Width - b) / 2, HorizontalAlignment.Right => r.Width - b, _ => 0 };
            var y = VerticalContentAlignment switch { VerticalAlignment.Center => (r.Height - h) / 2, VerticalAlignment.Bottom => r.Height - h, _ => 0 };
            k.Arrange(new Rect(r.X + x, r.Y + y, b, h));
        }
        return platz;
    }

    public override void Render(DrawingContext c) => Kasten.Zeichnen(c, new Rect(Bounds.Size), Background, BorderBrush, BorderThickness, CornerRadius);

    protected override bool Trifft(Point p) => Background is not null;
}

public class UserControl : ContentControl;
