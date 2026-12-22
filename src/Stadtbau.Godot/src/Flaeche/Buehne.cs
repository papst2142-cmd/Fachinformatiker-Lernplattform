using System.Diagnostics;
using Godot;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// Zeigt eine <see cref="B.Wurzel"/> in Godot und reicht Maus, Finger und Tasten hinein. Je Element gibt es eine Zeichenflaeche;
/// neu gezeichnet wird nur, was sich gemeldet hat, verschoben wird ohne neues Zeichnen.
/// </summary>
internal sealed partial class Buehne : Control
{
    private const int Maus = 1000;

    private readonly Schriften _schriften = new();
    private readonly Zeichner _zeichner;
    private readonly Textfeld _textfeld;
    private bool _imTextfeld;
    private static readonly bool Bildschirmtastatur = DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard);
    private int _tastatur;
    private double _skala = 1;
    private int _stand = -1, _lauf;
    private Stueck? _oben;

    public Buehne()
    {
        B.Textmesser.Aktuell = _schriften;
        _zeichner = new Zeichner(_schriften);
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Wurzel = new B.Wurzel();
        _textfeld = new Textfeld(Wurzel, _schriften);
        AddChild(_textfeld);
    }

    public B.Wurzel Wurzel { get; }

    /// <summary>Bildpunkte je Punkt.</summary>
    public double Skala
    {
        get => _skala;
        set
        {
            _skala = value;
            GroesseUebernehmen();
        }
    }

    /// <summary>Zeichenbefehle seit dem Start und Dauer des letzten Abgleichs (Messung).</summary>
    public (int Gezeichnet, double Ms) Letzter { get; private set; }

    public override void _Ready()
    {
        Resized += GroesseUebernehmen;
        GroesseUebernehmen();
    }

    public override void _ExitTree()
    {
        _oben?.Frei();
        _oben = null;
        Wurzel.Schliessen();
        _schriften.Leeren();
    }

    private void GroesseUebernehmen()
    {
        _schriften.Massstab = _skala;
        // die Bildschirmtastatur verkleinert die Flaeche, dann bleibt das Feld sichtbar
        Wurzel.GroesseSetzen(new B.Size(Size.X / _skala, Math.Max(0, Size.Y - _tastatur) / _skala), _skala);
    }

    private static double Jetzt => Time.GetTicksUsec() / 1000.0;

    /// <summary>
    /// Ein Fehler in der Oberflaeche beendet nur diesen einen Schritt und steht in fehler.log (wie im bisherigen Fenster);
    /// ohne das landete er nur im Protokoll von Godot, und ein Knopf tat ohne jeden Hinweis nichts.
    /// </summary>
    private static void Gesichert(Action schritt)
    {
        try
        {
            schritt();
        }
        catch (Exception e)
        {
            FehlerMelden(e);
        }
    }

    internal static void FehlerMelden(Exception e)
    {
        GD.PushError(e.ToString());
        StadtbauApp.Ordner.FehlerEinmal("Oberflaeche", e);
    }

    /// <summary>Fehler aus Aufgaben, auf die niemand wartet (async void), gehen denselben Weg.</summary>
    internal sealed class FehlerKontext(SynchronizationContext innen) : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) => innen.Post(s => Gesichert(() => d(s)), state);

        public override void Send(SendOrPostCallback d, object? state) => innen.Send(d, state);

        public override SynchronizationContext CreateCopy() => this;
    }

    public override void _Process(double delta) => Gesichert(Schritt);

    private void Schritt()
    {
        var tastatur = Bildschirmtastatur ? DisplayServer.VirtualKeyboardGetHeight() : 0;
        if (tastatur != _tastatur)
        {
            _tastatur = tastatur;
            GroesseUebernehmen();
            Wurzel.Anordnen();
            _textfeld.Feld?.BringIntoView();
        }
        Wurzel.Takt(TimeSpan.FromMilliseconds(Jetzt));
        _textfeld.Abgleichen();
        if (_stand != Wurzel.Bildstand)
        {
            _stand = Wurzel.Bildstand;
            Abgleichen();
        }
        MauszeigerSetzen();
    }

    // ---- Zeichnen -----------------------------------------------------------------------------------

    private int _gezeichnet;

    private void Abgleichen()
    {
        var uhr = Stopwatch.GetTimestamp();
        _lauf++;
        _gezeichnet = 0;
        _oben = Zeigen(Wurzel, GetCanvasItem(), -1, _skala);
        Letzter = (_gezeichnet, Stopwatch.GetElapsedTime(uhr).TotalMilliseconds);
    }

    private Stueck Zeigen(B.Control e, Rid eltern, int stelle, double skala)
    {
        if (e.Anhang is not Stueck s)
        {
            e.Anhang = s = new Stueck { Element = e };
            (e.ZeichnenNoetig, e.LageNeu) = (true, true);
        }
        s.Lauf = _lauf;
        if (s.Eltern != eltern)
        {
            RenderingServer.CanvasItemSetParent(s.Flaeche, eltern);
            s.Eltern = eltern;
        }
        if (s.Stelle != stelle)
        {
            RenderingServer.CanvasItemSetDrawIndex(s.Flaeche, stelle);
            s.Stelle = stelle;
        }
        if (s.Sichtbar != e.IsVisible)
        {
            RenderingServer.CanvasItemSetVisible(s.Flaeche, e.IsVisible);
            s.Sichtbar = e.IsVisible;
        }
        if (!e.IsVisible)
        {
            return s;
        }
        var u = e.Umformung;
        var eigene = skala * u.Faktor;
        var schneiden = false;
        if (e.LageNeu || s.Skala != eigene)
        {
            RenderingServer.CanvasItemSetTransform(s.Flaeche, new Transform2D(0, new Vector2(
                Mathf.Round((float)((e.Bounds.X + u.Versatz.X) * skala)), Mathf.Round((float)((e.Bounds.Y + u.Versatz.Y) * skala)))));
            e.LageNeu = false;
            schneiden = true;
        }
        var klar = (float)(e.Opacity * e.Blass);
        if (s.Klar != klar)
        {
            RenderingServer.CanvasItemSetModulate(s.Flaeche, new Color(1, 1, 1, klar));
            s.Klar = klar;
        }
        if (e.ZeichnenNoetig || s.Skala != eigene)
        {
            e.ZeichnenNoetig = false;
            _zeichner.Beginnen(s, eigene);
            e.Render(_zeichner);
            _zeichner.Oben();
            e.RenderOben(_zeichner);
            _zeichner.Fertig();
            _gezeichnet++;
            schneiden = true;
        }
        if (schneiden)
        {
            // nach dem Zeichnen: das Leeren der Zeichenflaeche nimmt ihr auch den Ausschnitt
            RenderingServer.CanvasItemSetClip(s.Flaeche, e.ClipToBounds);
            RenderingServer.CanvasItemSetCustomRect(s.Flaeche, e.ClipToBounds, new Rect2(0, 0, (float)(e.Bounds.Width * eigene), (float)(e.Bounds.Height * eigene)));
        }
        s.Skala = eigene;
        var kinder = e.Kinder;
        var gleich = kinder.Count == s.Kinder.Count;
        for (var i = 0; i < kinder.Count; i++)
        {
            var k = Zeigen(kinder[i], s.Flaeche, i, eigene);
            gleich = gleich && ReferenceEquals(s.Kinder[i], k);
        }
        if (!gleich)
        {
            foreach (var alt in s.Kinder)
            {
                if (alt.Lauf != _lauf && alt.Eltern == s.Flaeche && alt.Element is not null)
                {
                    alt.Frei();
                }
            }
            s.Kinder = [.. kinder.Select(k => (Stueck)k.Anhang!)];
        }
        return s;
    }

    // ---- Eingaben -----------------------------------------------------------------------------------

    private B.StandardCursorType _zeiger = B.StandardCursorType.Arrow;

    private void MauszeigerSetzen()
    {
        if (_zeiger == Wurzel.Mauszeiger)
        {
            return;
        }
        _zeiger = Wurzel.Mauszeiger;
        DisplayServer.CursorSetShape(_zeiger switch
        {
            B.StandardCursorType.Hand => DisplayServer.CursorShape.PointingHand,
            B.StandardCursorType.Cross => DisplayServer.CursorShape.Cross,
            B.StandardCursorType.SizeAll => DisplayServer.CursorShape.Move,
            B.StandardCursorType.Ibeam => DisplayServer.CursorShape.Ibeam,
            B.StandardCursorType.SizeWestEast => DisplayServer.CursorShape.Hsize,
            B.StandardCursorType.SizeNorthSouth => DisplayServer.CursorShape.Vsize,
            B.StandardCursorType.No => DisplayServer.CursorShape.Forbidden,
            _ => DisplayServer.CursorShape.Arrow,
        });
    }

    private B.Point Ort(Vector2 p) => new(p.X / _skala, p.Y / _skala);

    private static B.KeyModifiers Umschalt(InputEventWithModifiers e) =>
        (e.CtrlPressed ? B.KeyModifiers.Control : 0) | (e.ShiftPressed ? B.KeyModifiers.Shift : 0) | (e.AltPressed ? B.KeyModifiers.Alt : 0) | (e.MetaPressed ? B.KeyModifiers.Meta : 0);

    private static B.MouseButton Taste(MouseButton b) => b switch
    {
        MouseButton.Left => B.MouseButton.Left,
        MouseButton.Right => B.MouseButton.Right,
        MouseButton.Middle => B.MouseButton.Middle,
        _ => B.MouseButton.None,
    };

    /// <summary>Das Ereignis von Godot, das gerade verteilt wird (fuer <see cref="B.FremdFlaeche"/>).</summary>
    public InputEvent? Ereignis { get; private set; }

    /// <summary>Bekommt die aus Fingern nachgemachten Mausereignisse, solange der Finger auf dem fremden Bild liegt.</summary>
    public Func<InputEventMouse, bool>? Nachgemacht { get; set; }

    public override void _Input(InputEvent e)
    {
        if (!IsVisibleInTree())
        {
            return;
        }
        Ereignis = e;
        try
        {
            Gesichert(() => Verteilen(e));
        }
        finally
        {
            Ereignis = null;
        }
    }

    private void Verteilen(InputEvent e)
    {
        switch (e)
        {
            // aus Fingern nachgemachte Mausereignisse: der Finger kommt selbst
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation } m:
                if (Nachgemacht?.Invoke(m) != true && !_imTextfeld)
                {
                    GetViewport().SetInputAsHandled();
                }
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight } m:
                if (m.Pressed)
                {
                    var f = m.Factor > 0 ? m.Factor : 1;
                    var weg = m.ButtonIndex switch
                    {
                        MouseButton.WheelUp => new B.Vector(0, f),
                        MouseButton.WheelDown => new B.Vector(0, -f),
                        MouseButton.WheelLeft => new B.Vector(f, 0),
                        _ => new B.Vector(-f, 0),
                    };
                    Wurzel.Rad(Ort(m.Position), weg, Umschalt(m), Jetzt);
                }
                break;
            case InputEventMouseButton m when Taste(m.ButtonIndex) is not B.MouseButton.None and var taste:
                if (m.Pressed)
                {
                    Wurzel.ZeigerAb(Maus, B.PointerType.Mouse, Ort(m.Position), taste, Umschalt(m), Jetzt);
                }
                else
                {
                    Wurzel.ZeigerAuf(Maus, B.PointerType.Mouse, Ort(m.Position), taste, Umschalt(m), Jetzt);
                }
                break;
            case InputEventMouseMotion m:
                Wurzel.ZeigerBewegt(Maus, B.PointerType.Mouse, Ort(m.Position), Umschalt(m), Jetzt);
                break;
            case InputEventScreenTouch { Canceled: true } t:
                Wurzel.ZeigerAbbruch(t.Index);
                break;
            case InputEventScreenTouch { Pressed: true } t:
                Wurzel.ZeigerAb(t.Index, B.PointerType.Touch, Ort(t.Position), B.MouseButton.Left, 0, Jetzt);
                break;
            case InputEventScreenTouch t:
                Wurzel.ZeigerAuf(t.Index, B.PointerType.Touch, Ort(t.Position), B.MouseButton.Left, 0, Jetzt);
                break;
            case InputEventScreenDrag t:
                Wurzel.ZeigerBewegt(t.Index, B.PointerType.Touch, Ort(t.Position), 0, Jetzt);
                break;
            case InputEventKey k:
                if (!Tippen(k))
                {
                    return;
                }
                break;
            default:
                return;
        }
        if (!FuerTextfeld(e))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Maus und Finger auf dem Feld, in dem geschrieben wird, bekommt zusaetzlich das Godot-Feld (bis zum Loslassen).</summary>
    private bool FuerTextfeld(InputEvent e)
    {
        var (ort, druck) = e switch
        {
            InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } m => (m.Position, (bool?)m.Pressed),
            InputEventScreenTouch t => (t.Position, t.Pressed),
            InputEventMouseMotion m => (m.Position, null),
            InputEventScreenDrag t => (t.Position, null),
            _ => (default, null),
        };
        if (e is InputEventKey or InputEventMouseButton { ButtonIndex: > MouseButton.Middle })
        {
            return false;
        }
        if (druck == true)
        {
            _textfeld.Abgleichen();
            return _imTextfeld = _textfeld.Trifft(ort);
        }
        var ja = _imTextfeld || (druck is null && _textfeld.Trifft(ort));
        _imTextfeld &= druck is null;
        return ja;
    }

    private bool Tippen(InputEventKey k)
    {
        if (_textfeld.Schreibt(k))
        {
            return false;
        }
        var (taste, umschalt) = (Tasten.Aus(k.Keycode), Umschalt(k));
        if (!k.Pressed)
        {
            return taste != B.Key.None && Wurzel.TasteAuf(taste, umschalt);
        }
        if (taste != B.Key.None && Wurzel.TasteAb(taste, umschalt))
        {
            return true;
        }
        // AltGr kommt unter Windows als Strg und Alt zusammen und schreibt Zeichen wie @
        return k.Unicode >= 32 && k.Unicode != 127 && k.CtrlPressed == k.AltPressed && !k.MetaPressed && Wurzel.Schreiben(char.ConvertFromUtf32((int)k.Unicode));
    }

    public override void _Notification(int was)
    {
        if (was == NotificationWMMouseExit)
        {
            Wurzel?.MausWeg(Jetzt);
        }
    }
}

/// <summary>Tasten von Godot in die der Bausteine.</summary>
internal static class Tasten
{
    public static B.Key Aus(Key k) => k switch
    {
        >= Key.A and <= Key.Z => B.Key.A + (int)(k - Key.A),
        >= Key.Key0 and <= Key.Key9 => B.Key.D0 + (int)(k - Key.Key0),
        >= Key.F1 and <= Key.F12 => B.Key.F1 + (int)(k - Key.F1),
        Key.Backspace => B.Key.Back,
        Key.Tab or Key.Backtab => B.Key.Tab,
        Key.Enter or Key.KpEnter => B.Key.Enter,
        Key.Escape => B.Key.Escape,
        Key.Space => B.Key.Space,
        Key.Pageup => B.Key.PageUp,
        Key.Pagedown => B.Key.PageDown,
        Key.End => B.Key.End,
        Key.Home => B.Key.Home,
        Key.Left => B.Key.Left,
        Key.Up => B.Key.Up,
        Key.Right => B.Key.Right,
        Key.Down => B.Key.Down,
        Key.Insert => B.Key.Insert,
        Key.Delete => B.Key.Delete,
        Key.KpAdd => B.Key.Add,
        Key.KpSubtract => B.Key.Subtract,
        Key.Plus or Key.Equal => B.Key.OemPlus,
        Key.Minus => B.Key.OemMinus,
        Key.Comma => B.Key.OemComma,
        Key.Period => B.Key.OemPeriod,
        Key.Shift => B.Key.LeftShift,
        Key.Ctrl => B.Key.LeftCtrl,
        Key.Alt => B.Key.LeftAlt,
        Key.Menu => B.Key.Apps,
        _ => B.Key.None,
    };
}
