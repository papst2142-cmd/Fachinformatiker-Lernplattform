namespace Stadtbau.Bausteine;

public static class TopLevel
{
    /// <summary>Das Fenster, in dem das Element haengt.</summary>
    public static Wurzel? GetTopLevel(Control? c) => c?.Wurzel;
}

/// <summary>
/// Oberstes Element eines Fensters: rechnet die Anordnung, verteilt Zeiger, Tasten und Fokus, zeigt Klapplisten und Tipps. Das
/// Programm (Godot) ruft <see cref="Takt"/> je Bild, reicht Eingaben herein und zeichnet, wenn sich <see cref="Bildstand"/> aendert.
/// </summary>
public sealed class Wurzel : Control
{
    /// <summary>So weit darf ein Finger wandern, bis aus Tippen Rollen wird.</summary>
    private const double Rollschwelle = 10;

    private const double HaltenNach = 500;
    private const double TippNach = 400;

    private readonly Panel _inhalt = new();
    private readonly Canvas _ebene = new();
    private readonly List<(Control Liste, Control Anker, bool Unten, Action Schliessen)> _listen = [];
    private readonly List<(Control Element, Size Alt)> _groessen = [];
    private readonly List<Action> _danach = [];
    private readonly Dictionary<int, Zeiger> _zeiger = [];
    private List<Action<TimeSpan>> _bilder = [];
    private bool _anordnen = true;
    private bool _imLauf;
    private List<Control> _unterMaus = [];
    private Point _mausOrt;
    private Control? _tippFuer;
    private Border? _tipp;
    private IDisposable? _tippUhr;

    public Wurzel()
    {
        AlsWurzel(this);
        KindDazu(_inhalt);
        KindDazu(_ebene);
        FocusManager = new FocusManager(this);
        Ressourcen.Geaendert += RessourcenNeu;
    }

    /// <summary>Beim Schliessen: keine Meldungen mehr.</summary>
    public void Schliessen() => Ressourcen.Geaendert -= RessourcenNeu;

    private void RessourcenNeu()
    {
        AllesNeu();
        AnordnenNoetig();
        BildNoetig();
    }

    /// <summary>Der gezeigte Inhalt.</summary>
    public Control? Inhalt
    {
        get => _inhalt.Children.FirstOrDefault();
        set
        {
            _inhalt.Children.Clear();
            if (value is not null)
            {
                _inhalt.Children.Add(value);
            }
        }
    }

    /// <summary>Groesse in Punkten.</summary>
    public Size ClientSize { get; private set; }

    /// <summary>Bildpunkte je Punkt.</summary>
    public double RenderScaling { get; private set; } = 1;

    public FocusManager FocusManager { get; }

    /// <summary>Zaehlt jede sichtbare Aenderung; gleich geblieben = nichts zu zeichnen.</summary>
    public int Bildstand { get; private set; }

    /// <summary>Zaehlt jede Aenderung des Baums oder der Namen (Screenreader).</summary>
    public int Baumstand { get; private set; }

    /// <summary>Meldung fuer den Screenreader (Text, sofort).</summary>
    public event Action<string, bool>? Ansage;

    internal void Ansagen(string text, bool sofort) => Ansage?.Invoke(text, sofort);

    public void GroesseSetzen(Size groesse, double massstab)
    {
        if (groesse == ClientSize && massstab == RenderScaling)
        {
            return;
        }
        ClientSize = groesse;
        if (massstab != RenderScaling)
        {
            RenderScaling = massstab;
            AllesNeu();
        }
        ListenSchliessen();
        AnordnenNoetig();
        BildNoetig();
    }

    // ---- Takt und Anordnung -------------------------------------------------------------------------

    internal void BildNoetig() => Bildstand++;

    internal void BaumGeaendert()
    {
        Baumstand++;
        Bildstand++;
    }

    internal void NamenGeaendert() => Baumstand++;

    internal void SichtbarGeaendert(Control c)
    {
        BaumGeaendert();
        if (Fokus is { } f && !f.IsEffectivelyVisible)
        {
            FokusSetzen(null, NavigationMethod.Unspecified);
        }
        if (_tippFuer is { IsEffectivelyVisible: false })
        {
            TippWeg();
        }
    }

    internal void AnordnenNoetig() => _anordnen = true;

    internal void GroesseGeaendert(Control c, Size alt) => _groessen.Add((c, alt));

    internal void NachAnordnen(Action a) => _danach.Add(a);

    /// <summary>Einmal beim naechsten Bild.</summary>
    public void RequestAnimationFrame(Action<TimeSpan> was) => _bilder.Add(was);

    /// <summary>Ein Bild: Auftraege, Uhren, Bildauftraege, Anordnung.</summary>
    public void Takt(TimeSpan zeit)
    {
        Dispatcher.UIThread.Abarbeiten();
        if (_bilder.Count > 0)
        {
            var jetzt = _bilder;
            _bilder = [];
            jetzt.ForEach(b => b(zeit));
        }
        Schwung();
        Anordnen();
    }

    /// <summary>Anordnung fertig rechnen; Meldungen ueber neue Groessen koennen sie noch einmal aendern.</summary>
    public void Anordnen()
    {
        if (_imLauf)
        {
            return;
        }
        _imLauf = true;
        try
        {
            for (var i = 0; i < 12 && _anordnen; i++)
            {
                _anordnen = false;
                Measure(ClientSize);
                Arrange(new Rect(ClientSize));
                ListenLegen();
                var neu = _groessen.ToArray();
                _groessen.Clear();
                foreach (var (c, alt) in neu)
                {
                    if (c.Wurzel is not null && c.Bounds.Size != alt)
                    {
                        c.GroesseMelden(alt);
                    }
                }
                var danach = _danach.ToArray();
                _danach.Clear();
                Array.ForEach(danach, a => a());
            }
        }
        finally
        {
            _imLauf = false;
        }
    }

    internal void Abgehaengt(Control c)
    {
        if (ReferenceEquals(Fokus, c))
        {
            Fokus = null;
            FokusSichtbar = false;
        }
        foreach (var z in _zeiger.Values)
        {
            z.Vergessen(c);
        }
        _unterMaus.Remove(c);
        c.IsPointerOver = false;
        if (ReferenceEquals(_tippFuer, c))
        {
            TippWeg();
        }
    }

    // ---- Klapplisten und Tipps ----------------------------------------------------------------------

    internal void Aufklappen(Control liste, Control anker, bool unten, Action schliessen)
    {
        _listen.Add((liste, anker, unten, schliessen));
        _ebene.Children.Add(liste);
    }

    internal void Zuklappen(Control liste)
    {
        _listen.RemoveAll(l => ReferenceEquals(l.Liste, liste));
        _ebene.Children.Remove(liste);
    }

    /// <summary>Offene Klapplisten (Tests, Pruefung der Anordnung).</summary>
    public IEnumerable<Control> OffeneListen => _listen.Select(l => l.Liste);

    private void ListenSchliessen() => _listen.ToList().ForEach(l => l.Schliessen());

    private void ListenLegen()
    {
        foreach (var (liste, anker, unten, _) in _listen)
        {
            var o = anker.ImFenster;
            var g = liste.DesiredSize;
            var x = Math.Clamp(o.X, 0, Math.Max(0, ClientSize.Width - g.Width));
            var y = unten ? o.Y + anker.Bounds.Height + 2 : o.Y - g.Height - 2;
            if (Canvas.GetLeft(liste) != x || Canvas.GetTop(liste) != y)
            {
                Canvas.SetLeft(liste, x);
                Canvas.SetTop(liste, y);
            }
        }
        if (_tipp is { } t && _tippFuer is { } f)
        {
            var o = f.ImFenster;
            var g = t.DesiredSize;
            var y = o.Y + f.Bounds.Height + 6;
            y = y + g.Height > ClientSize.Height ? Math.Max(0, o.Y - g.Height - 6) : y;
            var x = Math.Clamp(o.X, 4, Math.Max(4, ClientSize.Width - g.Width - 4));
            if (Canvas.GetLeft(t) != x || Canvas.GetTop(t) != y)
            {
                Canvas.SetLeft(t, x);
                Canvas.SetTop(t, y);
            }
        }
    }

    internal void TippZeigen(Control c, bool offen)
    {
        if (!offen)
        {
            if (ReferenceEquals(_tippFuer, c))
            {
                TippWeg();
            }
            return;
        }
        if (ToolTip.GetTip(c) is not { } tipp || !c.IsEffectivelyVisible)
        {
            return;
        }
        TippWeg();
        var inhalt = tipp as Control ?? new TextBlock { Innenteil = true, Text = tipp.ToString(), TextWrapping = TextWrapping.Wrap, MaxWidth = 340 };
        _tipp = new Border { Child = inhalt, Padding = new Thickness(10, 7), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), IsHitTestVisible = false };
        _tipp.Bind(Border.BackgroundProperty, new Ressource("Pinsel.card"));
        _tipp.Bind(Border.BorderBrushProperty, new Ressource("Pinsel.border_hi"));
        _tipp.Bind(ForegroundProperty, new Ressource("Pinsel.text"));
        _tipp.Bind(FontSizeProperty, new Ressource("Schrift.Klein"));
        _tippFuer = c;
        c.Beiwerk.TippOffen = true;
        _ebene.Children.Add(_tipp);
    }

    private void TippWeg()
    {
        _tippUhr?.Dispose();
        _tippUhr = null;
        if (_tippFuer is { } f)
        {
            f.Beiwerk.TippOffen = false;
        }
        _tippFuer = null;
        if (_tipp is { } t)
        {
            _tipp = null;
            t.Child = null;
            _ebene.Children.Remove(t);
        }
    }

    /// <summary>Maus steht ueber etwas anderem: Tipp nach kurzer Zeit.</summary>
    private void TippSuchen(Point ort)
    {
        var c = TrefferBei(ort, true);
        while (c is not null && (ToolTip.GetTip(c) is null || (!c.IsEffectivelyEnabled && !c.Beiwerk.TippAuchGesperrt)))
        {
            c = c.Parent;
        }
        if (ReferenceEquals(c, _tippZiel))
        {
            return;
        }
        _tippZiel = c;
        TippWeg();
        if (c is not null)
        {
            _tippUhr = DispatcherTimer.RunOnce(() => TippZeigen(c, true), TimeSpan.FromMilliseconds(TippNach));
        }
    }

    private Control? _tippZiel;

    // ---- Zeiger -------------------------------------------------------------------------------------

    private sealed class Zeiger(Wurzel w, int id, PointerType art) : IPointer
    {
        public int Id => id;
        public PointerType Type => art;
        public bool IsPrimary => id == 0 || art == PointerType.Mouse;
        public Control? Captured { get; private set; }

        /// <summary>Vom Druecken selbst festgehalten, nicht vom Element verlangt.</summary>
        public bool VonSelbst { get; private set; }

        public Point Anfang { get; set; }
        public Point Zuletzt { get; set; }
        public MouseButton Taste { get; set; }
        public PointerPointProperties Tasten { get; set; }
        public ScrollViewer? Rollt { get; set; }
        public Vector Tempo { get; set; }
        public double Zeit { get; set; }
        public IDisposable? Halten { get; set; }
        public Control? Gehalten { get; set; }

        public void Capture(Control? ziel) => Fassen(ziel, false);

        public void Fassen(Control? ziel, bool vonSelbst)
        {
            VonSelbst = vonSelbst;
            if (ReferenceEquals(ziel, Captured))
            {
                return;
            }
            var alt = Captured;
            Captured = ziel;
            alt?.RaiseEvent(new PointerCaptureLostEventArgs(this) { Source = alt });
            _ = w;
        }

        public void Vergessen(Control c)
        {
            if (ReferenceEquals(Captured, c))
            {
                Captured = null;
            }
            if (ReferenceEquals(Gehalten, c))
            {
                Gehalten = null;
            }
            if (ReferenceEquals(Rollt, c))
            {
                Rollt = null;
            }
        }
    }

    private Zeiger Zeigen(int id, PointerType art)
    {
        if (!_zeiger.TryGetValue(id, out var z))
        {
            _zeiger[id] = z = new Zeiger(this, id, art);
        }
        return z;
    }

    private int _klicks;
    private double _klickZeit = double.NegativeInfinity;
    private Point _klickOrt;
    private readonly List<(ScrollViewer Bereich, Vector Tempo, double Zeit)> _schwung = [];

    /// <summary>Druecken; <paramref name="id"/> 0 = Maus, sonst Finger.</summary>
    public void ZeigerAb(int id, PointerType art, Point ort, MouseButton taste, KeyModifiers umschalt, double ms)
    {
        var z = Zeigen(id, art);
        (z.Anfang, z.Zuletzt, z.Taste, z.Rollt, z.Tempo, z.Zeit, z.Gehalten) = (ort, ort, taste, null, default, ms, null);
        z.Tasten = new PointerPointProperties(z.Tasten.IsLeftButtonPressed || taste == MouseButton.Left, z.Tasten.IsRightButtonPressed || taste == MouseButton.Right, z.Tasten.IsMiddleButtonPressed || taste == MouseButton.Middle);
        _schwung.Clear();
        TippWeg();
        var nah = art == PointerType.Mouse ? 4 : 24;
        _klicks = ms - _klickZeit <= 500 && ((Vector)(ort - _klickOrt)).Length <= nah ? _klicks + 1 : 1;
        (_klickZeit, _klickOrt) = (ms, ort);
        if (art == PointerType.Mouse)
        {
            Ueber(ort, umschalt, ms);
        }
        var ziel = z.Captured ?? TrefferBei(ort);
        // ein Druck neben eine Klappliste schliesst sie und zaehlt sonst nicht
        if (_listen.Count > 0 && (ziel is null || !_listen.Any(l => ReferenceEquals(l.Liste, ziel) || l.Liste.IsLogicalAncestorOf(ziel))))
        {
            ListenSchliessen();
            return;
        }
        if (ziel is null)
        {
            FokusSetzen(null, NavigationMethod.Pointer);
            return;
        }
        var e = new PointerPressedEventArgs(z, ort, z.Tasten, umschalt, _klicks, (ulong)ms) { Source = ziel };
        for (var c = ziel; c is not null; c = c.Parent)
        {
            if (c is ScrollViewer s && s.LeisteFassen(e))
            {
                return;
            }
        }
        if (z.Captured is null)
        {
            z.Fassen(ziel, true);
        }
        var fokus = ziel;
        while (fokus is not null && !(fokus.Focusable && fokus.IsEffectivelyEnabled))
        {
            fokus = fokus.Parent;
        }
        FokusSetzen(fokus, NavigationMethod.Pointer);
        ziel.RaiseEvent(e);
        if (art == PointerType.Touch)
        {
            z.Gehalten = ziel;
            z.Halten = DispatcherTimer.RunOnce(() =>
            {
                if (z.Gehalten is { } g && z.Rollt is null)
                {
                    g.RaiseEvent(new HoldingRoutedEventArgs(HoldingState.Started, g.VomFenster(ort)));
                    z.Halten = null;
                }
            }, TimeSpan.FromMilliseconds(HaltenNach));
        }
    }

    public void ZeigerBewegt(int id, PointerType art, Point ort, KeyModifiers umschalt, double ms)
    {
        var z = Zeigen(id, art);
        Vector weg = ort - z.Zuletzt;
        z.Zuletzt = ort;
        if (art == PointerType.Mouse)
        {
            _mausOrt = ort;
            Ueber(ort, umschalt, ms);
            if (z.Tasten == default)
            {
                TippSuchen(ort);
            }
        }
        if (art == PointerType.Touch && z.Tasten.IsLeftButtonPressed)
        {
            Vector ab = ort - z.Anfang;
            if (ab.Length > Rollschwelle)
            {
                z.Halten?.Dispose();
                z.Halten = null;
                if (z.Rollt is null && (z.Captured is null || z.VonSelbst || z.Captured.GibtZeigerAb))
                {
                    RollenAnfangen(z, ab);
                }
            }
            if (z.Rollt is { } s)
            {
                var dt = Math.Max(1, ms - z.Zeit);
                var neu = weg / dt;
                z.Tempo = (z.Tempo * 0.6) + (neu * 0.4);
                z.Zeit = ms;
                s.Offset -= weg;
                return;
            }
        }
        z.Zeit = ms;
        var ziel = z.Captured ?? TrefferBei(ort);
        ziel?.RaiseEvent(new PointerEventArgs(PointerMovedEvent, z, ort, z.Tasten, umschalt, (ulong)ms) { Source = ziel });
    }

    /// <summary>Der innerste Bereich, der in die Zugrichtung rollen kann, uebernimmt den Finger.</summary>
    private void RollenAnfangen(Zeiger z, Vector ab)
    {
        var quer = Math.Abs(ab.X) > Math.Abs(ab.Y);
        for (var c = z.Captured ?? TrefferBei(z.Anfang); c is not null; c = c.Parent)
        {
            if (c is ScrollViewer s && s.Rollbar(quer))
            {
                z.Rollt = s;
                z.Gehalten = null;
                z.Fassen(null, false);
                return;
            }
        }
    }

    public void ZeigerAuf(int id, PointerType art, Point ort, MouseButton taste, KeyModifiers umschalt, double ms)
    {
        var z = Zeigen(id, art);
        z.Halten?.Dispose();
        z.Halten = null;
        z.Tasten = new PointerPointProperties(z.Tasten.IsLeftButtonPressed && taste != MouseButton.Left, z.Tasten.IsRightButtonPressed && taste != MouseButton.Right, z.Tasten.IsMiddleButtonPressed && taste != MouseButton.Middle);
        if (z.Rollt is { } s)
        {
            if (z.Tempo.Length > 0.15 && ms - z.Zeit < 60)
            {
                _schwung.Add((s, z.Tempo, ms));
            }
            z.Rollt = null;
        }
        else if ((z.Captured ?? TrefferBei(ort)) is { } ziel)
        {
            ziel.RaiseEvent(new PointerReleasedEventArgs(z, ort, z.Tasten, umschalt, taste, (ulong)ms) { Source = ziel });
        }
        if (z.Tasten == default)
        {
            // Loslassen beendet das Festhalten ohne Meldung „verloren“ an den, der das Loslassen schon bekommen hat
            if (z.Captured is { } c)
            {
                z.Vergessen(c);
            }
            z.Gehalten = null;
        }
        if (art != PointerType.Mouse)
        {
            _zeiger.Remove(id);
        }
        else
        {
            Ueber(ort, umschalt, ms);
        }
    }

    /// <summary>Der Finger ist weg, ohne loszulassen (System nimmt ihn weg).</summary>
    public void ZeigerAbbruch(int id)
    {
        if (_zeiger.Remove(id, out var z))
        {
            z.Halten?.Dispose();
            z.Fassen(null, false);
        }
    }

    public void Rad(Point ort, Vector delta, KeyModifiers umschalt, double ms)
    {
        TippWeg();
        var ziel = TrefferBei(ort);
        ziel?.RaiseEvent(new PointerWheelEventArgs(Zeigen(0, PointerType.Mouse), ort, delta, umschalt, (ulong)ms) { Source = ziel });
    }

    /// <summary>Die Maus hat das Fenster verlassen.</summary>
    public void MausWeg(double ms)
    {
        Ueber(new Point(-1, -1), KeyModifiers.None, ms);
        TippWeg();
        _tippZiel = null;
    }

    private void Ueber(Point ort, KeyModifiers umschalt, double ms)
    {
        var z = Zeigen(0, PointerType.Mouse);
        var neu = new List<Control>();
        for (var c = z.Captured is { } g && !z.VonSelbst ? (g.TrefferBei(g.VomFenster(ort)) is null ? null : g) : TrefferBei(ort); c is not null; c = c.Parent)
        {
            neu.Add(c);
        }
        var alt = _unterMaus;
        _unterMaus = neu;
        foreach (var c in alt.Except(neu).ToList())
        {
            c.IsPointerOver = false;
            c.RaiseEvent(new PointerEventArgs(PointerExitedEvent, z, ort, z.Tasten, umschalt, (ulong)ms) { Source = c });
        }
        foreach (var c in neu.Except(alt).Reverse().ToList())
        {
            c.IsPointerOver = true;
            c.RaiseEvent(new PointerEventArgs(PointerEnteredEvent, z, ort, z.Tasten, umschalt, (ulong)ms) { Source = c });
        }
    }

    /// <summary>Mauszeiger, den das Element unter der Maus wuenscht.</summary>
    public StandardCursorType Mauszeiger => _unterMaus.Select(c => c.Cursor).FirstOrDefault(c => c is not null)?.Art ?? StandardCursorType.Arrow;

    private void Schwung()
    {
        if (_schwung.Count == 0)
        {
            return;
        }
        var jetzt = Dispatcher.UIThread.Uhr();
        for (var i = _schwung.Count - 1; i >= 0; i--)
        {
            var (s, tempo, zeit) = _schwung[i];
            var dt = Math.Clamp(jetzt - zeit, 0, 50);
            var vorher = s.Offset;
            s.Offset = vorher - (tempo * dt);
            var neu = tempo * Math.Exp(-dt / 325);
            if (neu.Length < 0.02 || (dt > 0 && s.Offset == vorher))
            {
                _schwung.RemoveAt(i);
            }
            else
            {
                _schwung[i] = (s, neu, jetzt);
            }
        }
    }

    // ---- Tasten und Fokus ---------------------------------------------------------------------------

    public Control? Fokus { get; private set; }

    /// <summary>Rahmen zeigen: nur, wenn der Fokus per Taste kam.</summary>
    public bool FokusSichtbar { get; private set; }

    internal bool FokusSetzen(Control? c, NavigationMethod art)
    {
        if (c is not null && !(c.Focusable && c.IsEffectivelyEnabled && c.IsEffectivelyVisible))
        {
            return false;
        }
        var sichtbar = art is NavigationMethod.Tab or NavigationMethod.Directional;
        if (ReferenceEquals(c, Fokus))
        {
            if (sichtbar != FokusSichtbar)
            {
                FokusSichtbar = sichtbar;
                c?.InvalidateVisual();
            }
            return true;
        }
        var alt = Fokus;
        Fokus = c;
        FokusSichtbar = sichtbar;
        if (alt is not null)
        {
            alt.InvalidateVisual();
            alt.RaiseEvent(new RoutedEventArgs(LostFocusEvent) { Source = alt });
        }
        if (c is not null && ReferenceEquals(Fokus, c))
        {
            c.InvalidateVisual();
            c.RaiseEvent(new GotFocusEventArgs(art) { Source = c });
            if (art != NavigationMethod.Pointer && c.FindLogicalAncestorOfType<ScrollViewer>() is not { BringIntoViewOnFocusChange: false })
            {
                c.BringIntoView();
            }
        }
        BaumGeaendert();
        return true;
    }

    /// <summary>Wer Tasten bekommt: das Element mit dem Fokus, sonst der oberste abgeschlossene Bereich (offener Dialog), sonst alles.</summary>
    private Control Empfaenger() => Fokus ?? Abgeschlossen() ?? Inhalt ?? this;

    private Control? Abgeschlossen() =>
        this.GetVisualDescendants().LastOrDefault(c => KeyboardNavigation.GetTabNavigation(c) == KeyboardNavigationMode.Cycle && c.IsEffectivelyVisible);

    /// <summary>Taste gedrueckt; true = verbraucht.</summary>
    public bool TasteAb(Key taste, KeyModifiers umschalt)
    {
        TippWeg();
        if (_listen.Count > 0 && _listen[^1].Anker is { } anker)
        {
            var an = new KeyEventArgs(KeyDownEvent) { Key = taste, KeyModifiers = umschalt };
            anker.RaiseEvent(an);
            if (an.Handled)
            {
                return true;
            }
        }
        var e = new KeyEventArgs(KeyDownEvent) { Key = taste, KeyModifiers = umschalt };
        Empfaenger().RaiseEvent(e);
        if (!e.Handled && taste == Key.Tab && (umschalt & ~KeyModifiers.Shift) == 0)
        {
            Weiter(umschalt == KeyModifiers.Shift);
            return true;
        }
        return e.Handled;
    }

    public bool TasteAuf(Key taste, KeyModifiers umschalt)
    {
        var e = new KeyEventArgs(KeyUpEvent) { Key = taste, KeyModifiers = umschalt };
        Empfaenger().RaiseEvent(e);
        return e.Handled;
    }

    public bool Schreiben(string text)
    {
        var e = new TextInputEventArgs(TextInputEvent) { Text = text };
        Empfaenger().RaiseEvent(e);
        return e.Handled;
    }

    /// <summary>Tabulator: naechstes Element; in einem Bereich mit <see cref="KeyboardNavigationMode.Cycle"/> bleibt er darin.</summary>
    private void Weiter(bool zurueck)
    {
        var bereich = Fokus is null ? Abgeschlossen() ?? this : this;
        for (var c = Fokus; c is not null; c = c.Parent)
        {
            if (KeyboardNavigation.GetTabNavigation(c) == KeyboardNavigationMode.Cycle)
            {
                bereich = c;
                break;
            }
        }
        var alle = bereich.GetVisualDescendants().Where(c => c is { Focusable: true, IsTabStop: true } && c.IsEffectivelyVisible && c.IsEffectivelyEnabled).ToList();
        if (alle.Count == 0)
        {
            return;
        }
        var i = Fokus is null ? -1 : alle.IndexOf(Fokus);
        i = i < 0 ? (zurueck ? alle.Count - 1 : 0) : (i + (zurueck ? alle.Count - 1 : 1)) % alle.Count;
        alle[i].Focus(NavigationMethod.Tab);
    }
}

public sealed class FocusManager(Wurzel w)
{
    public Control? GetFocusedElement() => w.Fokus;

    public void ClearFocus() => w.FokusSetzen(null, NavigationMethod.Unspecified);
}
