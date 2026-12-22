using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Knoepfe unten in der Ansicht: einzeln auf dem Bild, ohne Leiste dahinter (naeher, weiter, alles zeigen, Menues, „Einrasten“),
/// rechts eine kleine Anzeige („Grenzen“). Passt beides nicht nebeneinander, steht die Anzeige darueber. Ein Menue klappt nach oben
/// auf; ein zweiter Tipp auf seinen Knopf oder ein Tipp auf das Bild schliesst es.
/// </summary>
internal sealed class Fussleiste
{
    /// <summary>Abstand zum Rand des Bilds und zwischen den Knoepfen.</summary>
    public const double Rand = 12, Luft = 8;

    private readonly WrapPanel _reihe = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom };
    private readonly Border _menue = new()
    {
        Padding = new Thickness(6),
        CornerRadius = new CornerRadius(12),
        BorderThickness = new Thickness(1),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Bottom,
        IsVisible = false,
        MinWidth = 200,
    };
    private readonly Dictionary<Button, Control> _menues = [];
    private Button? _offen;
    private double _hoehe, _links, _rechtsFrei;
    private bool _weg, _seitlich;

    public Fussleiste(Control bild)
    {
        Raster.Children.Add(bild);
        _reihe.Margin = new Thickness(Rand, 0, Rand, Rand);
        Raster.Children.Add(_reihe);
        _menue.Farbe(Border.BackgroundProperty, "Pinsel.card").Farbe(Border.BorderBrushProperty, "Pinsel.border_hi");
        _menue.BoxShadow = BoxShadows.Parse("0 6 18 0 #40000000");
        Raster.Children.Add(_menue);
        bild.AddHandler(Control.PointerPressedEvent, (_, _) => MenueZu(), RoutingStrategies.Tunnel, handledEventsToo: true);
        Raster.SizeChanged += (_, _) => Legen();
        _reihe.SizeChanged += (_, _) => Legen();
    }

    /// <summary>Das Bild mit den Knoepfen darueber.</summary>
    public Grid Raster { get; } = new() { ClipToBounds = true };

    /// <summary>Die kleine Anzeige unten rechts.</summary>
    public Control? Rechts { get; private set; }

    /// <summary>So viel Platz brauchen die Knoepfe unten (das Bild haelt ihn beim Einpassen frei).</summary>
    public event Action<double>? HoeheGeaendert;

    /// <summary>Was ueber dem Bild liegt; Anzeigen des Bilds weichen dem aus.</summary>
    public Control?[] Verdeckt => [_reihe, Rechts, _menue];

    /// <summary>Start-Test: alle Knoepfe der Reihe.</summary>
    public IEnumerable<Button> Knoepfe => _reihe.Children.OfType<Button>();

    /// <summary>Breite, die Leisten ueber dem Bild links und rechts wegnehmen (schmales Fenster); die Knoepfe weichen aus.</summary>
    public void Frei(double links, double rechts)
    {
        (_links, _rechtsFrei) = (links, rechts);
        Legen();
    }

    /// <summary>Breite, die Knoepfe und Anzeige neben dem Bild brauchen (<see cref="Seitlich"/>), sonst 0 und 0.</summary>
    public event Action<double, double>? SeitenGeaendert;

    /// <summary>Handy quer (Entwurf GU-55, 3_Innenraum): die Knoepfe stehen links untereinander und die Anzeige rechts oben, das Bild
    /// bekommt die ganze Hoehe.</summary>
    public bool Seitlich
    {
        get => _seitlich;
        set
        {
            if (_seitlich == value)
            {
                return;
            }
            _seitlich = value;
            _reihe.Orientation = value ? Orientation.Vertical : Orientation.Horizontal;
            _reihe.VerticalAlignment = value ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            if (Rechts is { } r)
            {
                r.VerticalAlignment = _reihe.VerticalAlignment;
            }
            if (!value)
            {
                _seiten = default;
                SeitenGeaendert?.Invoke(0, 0);
            }
            _hoehe = double.NaN;
            Legen();
        }
    }

    private (double Links, double Rechts) _seiten;

    private void SeitlichLegen()
    {
        // der obere Abstand jedes Knopfs (Luft) zaehlt schon zum Rand
        Setzen(_reihe, new Thickness(Rand + _links, Rand - Luft, Rand + _rechtsFrei, 0));
        if (Rechts is { } r)
        {
            Setzen(r, new Thickness(0, Rand, Rand + _rechtsFrei, 0));
        }
        var seiten = (_reihe.Bounds.Width + Rand, Rechts is { } x ? x.Bounds.Width + Rand : 0);
        if (seiten != _seiten)
        {
            _seiten = seiten;
            SeitenGeaendert?.Invoke(seiten.Item1, seiten.Item2);
        }
        if (_hoehe != 0)
        {
            _hoehe = 0;
            HoeheGeaendert?.Invoke(0);
        }
    }

    /// <summary>Handy: neben einer offenen Spalte bleibt fuer die Knoepfe kein Platz (ein Buchstabe je Zeile), dann sind sie weg,
    /// bis die Spalte zu ist. Der freigehaltene Platz bleibt, das Bild springt dabei nicht.</summary>
    public void Verstecken(bool weg)
    {
        if (weg)
        {
            MenueZu();
        }
        _weg = weg;
        _reihe.IsVisible = !weg;
        if (Rechts is { } r)
        {
            r.IsVisible = !weg;
        }
        Legen();
    }

    public void RechtsSetzen(Control anzeige)
    {
        Rechts = anzeige;
        anzeige.HorizontalAlignment = HorizontalAlignment.Right;
        anzeige.VerticalAlignment = VerticalAlignment.Bottom;
        Raster.Children.Insert(Raster.Children.IndexOf(_menue), anzeige);
        anzeige.SizeChanged += (_, _) => Legen();
    }

    public Button Knopf(string text, string name, string tipp, Action aktion)
    {
        var k = Schrift.Knopf(text).Vorlese(name).Mit(tipp);
        k.Margin = new Thickness(0, Luft, Luft, 0);
        k.Click += (_, _) => aktion();
        _reihe.Children.Add(k);
        return k;
    }

    /// <summary>Ein fertiger Knopf am Ende der Reihe („Setzen beenden“).</summary>
    public void Dazu(Control k)
    {
        k.Margin = new Thickness(0, Luft, Luft, 0);
        _reihe.Children.Add(k);
    }

    /// <summary>Knopf mit Menue; ein Tipp auf einen Eintrag von <paramref name="inhalt"/> schliesst es, wenn der Eintrag keinen
    /// <see cref="Bleibt"/> traegt.</summary>
    public Button MenueKnopf(string text, string tipp, StackPanel inhalt)
    {
        Button k = null!;
        k = Knopf(text + " ▾", text, tipp, () => MenueUmschalten(k));
        _menues[k] = inhalt;
        inhalt.AddHandler(Button.ClickEvent, (_, e) =>
        {
            if (e.Source is Button { Tag: not string } and not ToggleButton)
            {
                MenueZu();
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        return k;
    }

    /// <summary>Kennzeichen (Tag) eines Eintrags, nach dem das Menue offen bleibt („Steiler“ mehrmals).</summary>
    public const string Bleibt = "bleibt";

    /// <summary>Eintrag fuer ein Menue.</summary>
    public static Button Eintrag(string text, string tipp, Action aktion)
    {
        var k = AlsEintrag(Schrift.Knopf(text).Vorlese(text).Mit(tipp));
        k.Click += (_, _) => aktion();
        return k;
    }

    /// <summary>Einen Knopf so breit wie das Menue machen, Text links.</summary>
    public static Button AlsEintrag(Button k)
    {
        k.HorizontalAlignment = HorizontalAlignment.Stretch;
        k.HorizontalContentAlignment = HorizontalAlignment.Left;
        k.Margin = new Thickness(0);
        return k;
    }

    /// <summary>Der Knopf mit dem offenen Menue.</summary>
    public Button? Offen => _menue.IsVisible ? _offen : null;

    public void MenueUmschalten(Button k)
    {
        if (Offen == k)
        {
            MenueZu();
            return;
        }
        if (!_menues.TryGetValue(k, out var inhalt))
        {
            return;
        }
        _offen = k;
        _menue.Child = new ScrollViewer { Content = inhalt };
        _menue.IsVisible = true;
        Legen();
        if (inhalt.GetSelfAndVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && b.IsEnabled) is { } erster)
        {
            erster.Focus();
        }
        Ansage.Sagen(AutomationProperties.GetName(k) ?? "");
    }

    public void MenueZu()
    {
        if (!_menue.IsVisible)
        {
            return;
        }
        _menue.IsVisible = false;
        (_menue.Child as ScrollViewer)!.Content = null;
        _menue.Child = null;
        _offen = null;
    }

    private void Legen()
    {
        if (_weg || Raster.Bounds.Width < 1)
        {
            return;
        }
        if (_seitlich)
        {
            SeitlichLegen();
            MenueLegen(new Thickness(_reihe.Bounds.Width + Rand + _links, 0, 0, Rand), Raster.Bounds.Height - (2 * Rand));
            return;
        }
        var breite = Raster.Bounds.Width - _links - _rechtsFrei;
        Setzen(_reihe, new Thickness(Rand + _links, 0, Rand + _rechtsFrei, Rand));
        var oben = _reihe.Bounds.Height;
        var hoehe = oben + (2 * Rand);
        if (Rechts is { } r)
        {
            var passt = _reihe.Bounds.Width + r.Bounds.Width + (3 * Rand) <= breite;
            Setzen(r, new Thickness(0, 0, Rand + _rechtsFrei, passt ? Rand : oben + Rand + Luft));
        }
        if (_offen is { } k)
        {
            var x = k.TranslatePoint(new Point(0, 0), Raster)?.X ?? Rand;
            MenueLegen(new Thickness(Math.Max(Rand, Math.Min(x, Raster.Bounds.Width - 260)), 0, 0, oben + Rand + 4), Raster.Bounds.Height - hoehe - Rand);
        }
        if (!(Math.Abs(hoehe - _hoehe) <= 0.5))
        {
            _hoehe = hoehe;
            HoeheGeaendert?.Invoke(hoehe);
        }
    }

    private void MenueLegen(Thickness rand, double hoehe)
    {
        if (_offen is not null)
        {
            _menue.MaxHeight = Math.Max(80, hoehe);
            Setzen(_menue, rand);
        }
    }

    private static void Setzen(Control c, Thickness rand)
    {
        if (c.Margin != rand)
        {
            c.Margin = rand;
        }
    }
}
