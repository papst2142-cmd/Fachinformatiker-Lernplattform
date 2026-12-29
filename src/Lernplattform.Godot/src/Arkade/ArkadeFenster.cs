using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Fenster mit Knoepfen fuer alle Arkade-Spiele (Pause, Auswahl, Ergebnis), das in wenigen Zeichenaufrufen fertig ist: Fenster, Raender, alle Knoepfe, der
/// Fokusrahmen und auf Wunsch das Dunkel dahinter sind EIN Netz, alle Schrift darauf ein zweiter Aufruf. Mit Godots <c>StyleBoxFlat</c> kostet jeder Knopf
/// zwei (Grund und Schrift im Wechsel): die Levelauswahl mit 40 Leveln brauchte 89 Aufrufe von 32 erlaubten fuer das ganze Bild.
/// Bedienung, Fokus und Anordnung bleiben ganz bei Godots <c>Button</c>; nur gemalt wird sein Grund hier.
/// </summary>
public sealed partial class ArkadeFenster : PanelContainer
{
    private const int KnopfRand = 10, KnopfEcke = 8, Ecke = 12, BalkenEcke = 4;

    /// <summary>Grund und Rand eines Knopfs je Zustand.</summary>
    private static readonly (Color Grund, Color Rand) Normal = (new("1a2846"), new("3a4d78")), Drueber = (new("24375f"), new("2fd6c8")), Gedrueckt = (new("0f6f68"), new("2fd6c8")), Grau = (new("0c1322"), new("22304f"));
    private static readonly Color Fokus = new("ffb300");

    private readonly List<(Button Knopf, bool OhneDrueber)> _knoepfe = [];
    private readonly List<VScrollBar> _balken = [];
    private readonly Dictionary<string, Color> _balkenfarben = [];
    private readonly Dictionary<VScrollBar, Rect2> _griffe = [];

    /// <summary>Balken, dessen Griff gerade gezogen wird, und der, ueber dem die Maus steht.</summary>
    private VScrollBar? _zieht, _balkenmaus;
    private readonly ArkadeFlaeche _flaeche = new();
    private readonly Color _grund, _rand;
    private Color _dahinter;

    public ArkadeFenster()
    {
    }

    /// <param name="innen">Abstand des Inhalts vom Rand.</param>
    public ArkadeFenster(Color grund, Color rand, int innen)
    {
        (_grund, _rand) = (grund, rand);
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Leer(innen));
        // ein Schriftbild fuer alle Groessen: was im Fenster aufeinander folgt, ist zusammen ein Aufruf
        Theme = ArkadeFesthalten.Halten(new Theme { DefaultFont = ArkadeFlaeche.Schrift(ThemeDB.FallbackFont) });
    }

    /// <summary>Farbe ueber dem ganzen Bild hinter dem Fenster, durchsichtig = keine.</summary>
    public Color Dahinter
    {
        get => _dahinter;
        set
        {
            if (_dahinter != value)
            {
                _dahinter = value;
                QueueRedraw();
            }
        }
    }

    private static StyleBoxEmpty Leer(int rand)
    {
        var s = ArkadeFesthalten.Halten(new StyleBoxEmpty());
        s.SetContentMarginAll(rand);
        return s;
    }

    /// <summary>Neuer Knopf in <paramref name="wohin"/> (im Fenster oder daneben), sein Grund wird mit dem Fenster gemalt.</summary>
    /// <param name="ohneDrueber">Unter der Maus sieht er aus wie sonst.</param>
    public Button Knopf(Control wohin, Action was, bool ohneDrueber = false)
    {
        var b = new Button();
        foreach (var name in new[] { "normal", "hover", "pressed", "focus", "disabled" })
        {
            b.AddThemeStyleboxOverride(name, Leer(KnopfRand));
        }
        if (!IsAncestorOf(wohin))
        {
            b.Theme = Theme;
        }
        _knoepfe.Add((b, ohneDrueber));
        b.Pressed += was;
        // malt sich der Knopf neu (Maus darueber, gedrueckt, Fokus) oder rueckt er, so muss auch sein Grund neu gemalt werden
        b.Draw += QueueRedraw;
        b.ItemRectChanged += QueueRedraw;
        b.VisibilityChanged += QueueRedraw;
        b.TreeExiting += () =>
        {
            _knoepfe.RemoveAll(e => e.Knopf == b);
            QueueRedraw();
        };
        wohin.AddChild(b);
        return b;
    }

    /// <summary>Auch der Balken eines Rollfensters wird mit dem Fenster gemalt, in Godots eigenen Farben und Massen (einzeln waeren es zwei Aufrufe).</summary>
    public ScrollContainer Rolle(Control wohin)
    {
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        wohin.AddChild(rolle);
        var balken = rolle.GetVScrollBar();
        foreach (var name in new[] { "scroll", "scroll_focus", "grabber", "grabber_highlight", "grabber_pressed" })
        {
            if (balken.GetThemeStylebox(name) is not StyleBoxFlat alt)
            {
                continue;
            }
            _balkenfarben.TryAdd(name, alt.BgColor);
            var leer = ArkadeFesthalten.Halten(new StyleBoxEmpty());
            foreach (var s in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
            {
                leer.SetContentMargin(s, alt.GetMargin(s));
            }
            balken.AddThemeStyleboxOverride(name, leer);
        }
        balken.Draw += QueueRedraw;
        balken.ItemRectChanged += QueueRedraw;
        balken.VisibilityChanged += QueueRedraw;
        balken.MouseEntered += () => _balkenmaus = balken;
        balken.MouseExited += () =>
        {
            _balkenmaus = null;
            QueueRedraw();
        };
        balken.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
            {
                _zieht = m.Pressed && _griffe.GetValueOrDefault(balken).HasPoint(m.Position) ? balken : null;
            }
            QueueRedraw();
        };
        _balken.Add(balken);
        return rolle;
    }

    /// <summary>Wie <c>ScrollBar</c> malt: der Griff ist mindestens so gross wie seine Raender, der Rest des Wegs verteilt sich auf das, was nicht zu sehen ist.</summary>
    private void Malen(VScrollBar b)
    {
        var r = Lage(b);
        _flaeche.Tafel(r, BalkenEcke, _balkenfarben.GetValueOrDefault("scroll"));
        var weite = b.MaxValue - b.MinValue;
        if (weite <= 0 || b.Page >= weite)
        {
            return;
        }
        var klein = b.GetThemeStylebox("grabber").GetMinimumSize().Y;
        var lang = Math.Max(klein, (float)(b.Page / weite * r.Size.Y));
        var weg = (float)((b.Value - b.MinValue) / (weite - b.Page)) * (r.Size.Y - lang);
        var griff = new Rect2(0, weg, r.Size.X, lang);
        _griffe[b] = griff;
        var farbe = _zieht == b ? "grabber_pressed" : _balkenmaus == b && griff.HasPoint(b.GetLocalMousePosition()) ? "grabber_highlight" : "grabber";
        _flaeche.Tafel(new(r.Position + griff.Position, griff.Size), BalkenEcke, _balkenfarben.GetValueOrDefault(farbe));
    }

    /// <summary>Lage eines Teils in den Massen des Fensters; ausserhalb ueber das Bild gerechnet.</summary>
    private Rect2 Lage(Control c)
    {
        var ort = Vector2.Zero;
        for (var p = c; p != this; p = p.GetParent() as Control)
        {
            if (p is null)
            {
                return GetGlobalTransform().AffineInverse() * c.GetGlobalRect();
            }
            ort += p.Position;
        }
        return new(ort, c.Size);
    }

    public override void _Draw()
    {
        _flaeche.Anfang();
        if (_dahinter.A > 0)
        {
            _flaeche.Rechteck(GetGlobalTransform().AffineInverse() * GetViewportRect().Grow(2), _dahinter);
        }
        _flaeche.Tafel(new(Vector2.Zero, Size), Ecke, _grund, _rand, 2);
        foreach (var (b, ohneDrueber) in _knoepfe)
        {
            if (!b.IsVisibleInTree() || b.Modulate.A <= 0)
            {
                continue;
            }
            var (grund, rand) = b.GetDrawMode() switch
            {
                BaseButton.DrawMode.Disabled => Grau,
                BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed => Gedrueckt,
                BaseButton.DrawMode.Hover when !ohneDrueber => Drueber,
                _ => Normal,
            };
            var r = Lage(b);
            _flaeche.Tafel(r, KnopfEcke, grund, rand, 2);
            if (b.HasFocus(true))
            {
                _flaeche.Rahmen(r, KnopfEcke, Fokus, 4);
            }
        }
        foreach (var b in _balken.Where(b => b.IsVisibleInTree()))
        {
            Malen(b);
        }
        _flaeche.Fertig(this);
    }
}
