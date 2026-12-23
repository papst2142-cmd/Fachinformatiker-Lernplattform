using System.Collections;
using Godot;
using Lernplattform.Core.Design;
using Stadtbau.GodotWerkzeug.Flaeche;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe.Echt;

// Gleiche Namen wie im eigenen Baukasten (Stadtbau.Bausteine), darunter echte Godot-Controls. Nur was die Probe braucht;
// jede Klasse ist ein Godot-Control selbst (keine Huelle daneben), Godot ordnet und zeichnet.

/// <summary>Kinder eines Godot-Controls mit Sammel-Schreibweise <c>Children = { a, b }</c> wie im eigenen Baukasten.</summary>
internal sealed class Kinder(Node besitzer, Action<Node>? dazu = null) : IEnumerable<Node>
{
    public void Add(Node kind)
    {
        besitzer.AddChild(kind);
        dazu?.Invoke(kind);
    }

    public int Count => besitzer.GetChildCount();

    public IEnumerator<Node> GetEnumerator() => besitzer.GetChildren().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Farben der Farbwelt aus dem Core (dieselben Hexwerte wie ueberall, A2).</summary>
internal static class Farben
{
    public static Palette Palette { get; set; } = Farbwelt.Berechne(Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);

    public static Color Von(string name) => Color.FromHtml(Palette.Farben[name]);
}

/// <summary>Ein Godot-Theme fuer die ganze Flaeche: Schriften (dieselben Dateien wie im Werkzeug), Groessen, Farben.</summary>
internal static class Thema
{
    /// <summary>Groessen wie <c>Schrift.Grundgroessen</c> des eigenen Baukastens (Punkte bei Stufe Normal).</summary>
    public static readonly IReadOnlyDictionary<string, int> Groessen = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["Winzig"] = 11, ["Klein"] = 12, ["Normal"] = 14, ["Mittel"] = 16, ["Gross"] = 18, ["Titel"] = 22,
    };

    public static Font Fett { get; private set; } = null!;

    public static Font Normal { get; private set; } = null!;

    public static Font Halbfett { get; private set; } = null!;

    private static float _skala = 1;
    private static readonly Dictionary<(ulong, int), FontVariation> Varianten = [];

    /// <summary>
    /// Schrift in der Zeilenhoehe des eigenen Baukastens (wie Avalonia nach hhea: Zeile = 1,1719 x Groesse); Godot misst Roboto
    /// nach OS/2 hoeher (14 Punkte = 20 statt 16,4), jede Zeile der Liste war dadurch hoeher. Ausgleich mit Godots FontVariation
    /// (Abstand oben/unten), auf Geraete-Bildpunkte aufgerundet wie der eigene Baukasten (<c>Element.Auf</c>).
    /// </summary>
    public static Font Schrift(Font basis, int groesse)
    {
        var schluessel = (basis.GetInstanceId(), groesse);
        if (!Varianten.TryGetValue(schluessel, out var v))
        {
            v = new FontVariation { BaseFont = basis };
            var oben = (int)Math.Round(0.9277 * groesse - basis.GetAscent(groesse));
            // der eigene Baukasten rundet jede Textgroesse auf das Geraeteraster AUF (Element.Auf): 12 Punkte = 14,06 -> 15
            var hoehe = (int)Math.Round(Math.Ceiling((1.171875 * groesse * _skala) - 0.001) / _skala);
            v.SetSpacing(TextServer.SpacingType.Top, oben);
            v.SetSpacing(TextServer.SpacingType.Bottom, hoehe - (int)(basis.GetAscent(groesse) + basis.GetDescent(groesse)) - oben);
            Varianten[schluessel] = v;
        }
        return v;
    }

    public static Theme Bauen(Schriften schriften, Palette palette, float skala = 1)
    {
        _skala = skala;
        Varianten.Clear();
        Fett = schriften.Datei(new Stadtbau.Bausteine.Typeface(Stadtbau.Bausteine.FontFamily.Default, Weight: Stadtbau.Bausteine.FontWeight.Bold));
        Halbfett = schriften.Datei(new Stadtbau.Bausteine.Typeface(Stadtbau.Bausteine.FontFamily.Default, Weight: Stadtbau.Bausteine.FontWeight.SemiBold));
        Normal = schriften.Datei(new Stadtbau.Bausteine.Typeface(Stadtbau.Bausteine.FontFamily.Default));
        var t = new Theme
        {
            DefaultFont = Schrift(Normal, Groessen["Normal"]),
            DefaultFontSize = Groessen["Normal"],
        };
        t.SetColor("font_color", "Label", Farben.Von("text"));
        t.SetColor("font_color", "LineEdit", Farben.Von("text"));
        // EE-W3 F3: Textfeld 1:1 wie TextBox des Werkzeugs (Stadtbau.Flaeche/Texte.cs): Flaeche card, Rand 1 border_hi, mit Fokus
        // Rand 1 accent, Ecken 8, Innenabstand 10/6 (plus Rand), Markierung border_hi, Schreibmarke in Textfarbe
        t.SetColor("caret_color", "LineEdit", Farben.Von("text"));
        t.SetColor("selection_color", "LineEdit", Farben.Von("border_hi"));
        // EE-W4 F4: markierter Text in Textfarbe wie die TextBox (Texte.cs zeichnet die Zeile ueber der Markierung mit derselben
        // Farbe); Godots Vorgabe ist hell und auf border_hi kaum lesbar
        t.SetColor("font_selected_color", "LineEdit", Farben.Von("text"));
        t.SetConstant("caret_width", "LineEdit", 2);
        var feld = new StyleBoxFlat { BgColor = Farben.Von("card"), BorderColor = Farben.Von("border_hi") };
        feld.SetBorderWidthAll(1);
        feld.SetCornerRadiusAll(8);
        feld.ContentMarginLeft = feld.ContentMarginRight = 10 + 1;
        feld.ContentMarginTop = feld.ContentMarginBottom = 6 + 1;
        t.SetStylebox("normal", "LineEdit", feld);
        // Godot zeichnet "focus" UEBER "normal": nur der Rand in accent
        var fokus = (StyleBoxFlat)feld.Duplicate();
        fokus.BorderColor = Farben.Von("accent");
        fokus.DrawCenter = false;
        t.SetStylebox("focus", "LineEdit", fokus);
        var fenster = new StyleBoxFlat { BgColor = Farben.Von("card"), BorderColor = Farben.Von("border_hi") };
        fenster.SetBorderWidthAll(1);
        fenster.SetCornerRadiusAll(12);
        fenster.SetContentMarginAll(12);
        t.SetColor("title_color", "Window", Farben.Von("text"));
        t.SetFont("title_font", "Window", Fett);
        // Godot zeichnet die Titelzeile eingebetteter Fenster AUSSERHALB des Inhalts: Rahmen muss oben um die Titelhoehe hinausreichen
        var rahmen = (StyleBoxFlat)fenster.Duplicate();
        rahmen.SetContentMarginAll(0);
        rahmen.ExpandMarginLeft = rahmen.ExpandMarginRight = rahmen.ExpandMarginBottom = 8;
        rahmen.ExpandMarginTop = 44;
        t.SetConstant("title_height", "Window", 40);
        t.SetStylebox("embedded_border", "Window", rahmen);
        t.SetStylebox("embedded_unfocused_border", "Window", rahmen);
        t.SetStylebox("panel", "AcceptDialog", new StyleBoxEmpty());
        var knopf = new StyleBoxFlat { BgColor = Farben.Von("card_alt"), BorderColor = Farben.Von("border_hi") };
        knopf.SetBorderWidthAll(1);
        knopf.SetCornerRadiusAll(8);
        knopf.ContentMarginLeft = knopf.ContentMarginRight = 14;
        knopf.ContentMarginTop = knopf.ContentMarginBottom = 6;
        var knopfHi = (StyleBoxFlat)knopf.Duplicate();
        knopfHi.BgColor = Farben.Von("card_hi");
        var knopfFokus = (StyleBoxFlat)knopfHi.Duplicate();
        knopfFokus.BorderColor = Farben.Von("focus");
        knopfFokus.SetBorderWidthAll(2);
        t.SetStylebox("normal", "Button", knopf);
        t.SetStylebox("hover", "Button", knopfHi);
        t.SetStylebox("pressed", "Button", knopfHi);
        t.SetStylebox("focus", "Button", knopfFokus);
        foreach (var n in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color"])
        {
            t.SetColor(n, "Button", Farben.Von("text"));
        }
        return t;
    }
}

internal partial class StackPanel : VBoxContainer
{
    public StackPanel() => Children = new Kinder(this);

    public int Spacing { set => AddThemeConstantOverride("separation", value); }

    public Kinder Children { get; }
}

/// <summary>Zwei Spalten "*,Auto" wie die Zeilen der Quest-Liste: das erste Kind fuellt die Breite.</summary>
internal partial class Grid : HBoxContainer
{
    public Grid() => Children = new Kinder(this, kind =>
    {
        if (kind is Control c && GetChildCount() == 1)
        {
            c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
    });

    public int ColumnSpacing { set => AddThemeConstantOverride("separation", value); }

    public Kinder Children { get; }
}

internal partial class TextBlock : Label
{
    public TextBlock(string text, string groesse = "Normal", bool fett = false, string farbe = "text", bool umbruch = true)
    {
        Text = text;
        AutowrapMode = umbruch ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        AddThemeFontSizeOverride("font_size", Thema.Groessen[groesse]);
        AddThemeFontOverride("font", Thema.Schrift(fett ? Thema.Fett : Thema.Normal, Thema.Groessen[groesse]));
        AddThemeConstantOverride("line_spacing", 0);
        AddThemeColorOverride("font_color", Farben.Von(farbe));
        MouseFilter = MouseFilterEnum.Ignore;
    }
}

/// <summary>Kasten mit Flaeche, Rand und runden Ecken (Godot <c>PanelContainer</c> mit <c>StyleBoxFlat</c>).</summary>
internal partial class Border : PanelContainer
{
    private readonly StyleBoxFlat _stil = new();

    public Border()
    {
        _stil.BgColor = Colors.Transparent;
        AddThemeStyleboxOverride("panel", _stil);
    }

    public Control Child { set => AddChild(value); }

    public int Padding { set => _stil.SetContentMarginAll(value); }

    public void InnenAbstand(int waagerecht, int senkrecht)
    {
        _stil.ContentMarginLeft = _stil.ContentMarginRight = waagerecht + _stil.BorderWidthTop;
        _stil.ContentMarginTop = _stil.ContentMarginBottom = senkrecht + _stil.BorderWidthTop;
    }

    public int Ecken { set => _stil.SetCornerRadiusAll(value); }

    public string Flaeche { set => _stil.BgColor = Farben.Von(value); }

    public string Rand
    {
        set
        {
            _stil.BorderColor = Farben.Von(value);
            _stil.SetBorderWidthAll(1);
        }
    }
}

/// <summary>
/// Knopf mit beliebigem Inhalt (Titel und Unterzeile). Godots <c>Button</c> zeigt nur Text und Symbol und richtet seine Groesse nicht
/// nach Kindern; ein Knopf mit mehrzeiligem Inhalt ist darum in Godot ein <c>PanelContainer</c> mit Fokus, Zeiger-Stil und
/// Klick (so machen es Godot-Projekte ueblich). Das ist der einzige eigene Teil dieses Wegs.
/// </summary>
internal partial class Button : PanelContainer
{
    private readonly StyleBoxFlat _normal = new(), _drueber = new(), _fokus = new();
    private string _flaeche = "card";

    public Button()
    {
        FocusMode = FocusModeEnum.All;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var s in (StyleBoxFlat[])[_normal, _drueber, _fokus])
        {
            s.SetCornerRadiusAll(8);
        }
        _normal.SetBorderWidthAll(1);
        _drueber.SetBorderWidthAll(1);
        _fokus.SetBorderWidthAll(2);
        Stil(_normal);
        MouseEntered += () => Stil(_drueber);
        MouseExited += () => Stil(HasFocus() ? _fokus : _normal);
        FocusEntered += () => Stil(_fokus);
        FocusExited += () => Stil(_normal);
        GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } or InputEventScreenTouch { Pressed: false }
                || (e.IsActionPressed("ui_accept") && HasFocus()))
            {
                Click?.Invoke();
                AcceptEvent();
            }
        };
    }

    public event Action? Click;

    public Control Content { set => AddChild(value); }

    public (int Waagerecht, int Senkrecht) Padding
    {
        set
        {
            foreach (var s in (StyleBoxFlat[])[_normal, _drueber, _fokus])
            {
                // Godot misst den Innenabstand ab der Aussenkante, der Baukasten innerhalb des Rands (1): Rand mitzaehlen
                s.ContentMarginLeft = s.ContentMarginRight = value.Waagerecht + 1;
                s.ContentMarginTop = s.ContentMarginBottom = value.Senkrecht + 1;
            }
        }
    }

    public string Flaeche
    {
        set
        {
            _flaeche = value;
            _normal.BgColor = Farben.Von(_flaeche);
            _drueber.BgColor = _fokus.BgColor = Farben.Von("card_hi");
            _normal.BorderColor = _drueber.BorderColor = Farben.Von("border_hi");
            _fokus.BorderColor = Farben.Von("focus");
        }
    }

    /// <summary>Name fuer den Bildschirmleser (Godot AccessKit seit 4.5).</summary>
    public void Vorlese(string name) => AccessibilityName = name;

    private void Stil(StyleBoxFlat s) => AddThemeStyleboxOverride("panel", s);
}

internal partial class ScrollViewer : ScrollContainer
{
    public ScrollViewer()
    {
        HorizontalScrollMode = ScrollMode.Disabled;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
    }

    public Control Content
    {
        set
        {
            value.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            AddChild(value);
        }
    }
}

/// <summary>Textfeld: Godots <c>LineEdit</c> (Markieren, Kopieren, Rechtsklick-Menue, Bildschirmtastatur fertig).</summary>
internal partial class TextBox : LineEdit
{
    public TextBox()
    {
        VirtualKeyboardEnabled = true;
        CustomMinimumSize = new Vector2(360, 0);
    }
}

/// <summary>
/// Waagerechter Farbverlauf mit runden Ecken (der betonte Knopf des Werkzeugs: <c>VerlaufW.primary</c>). Godots StyleBoxFlat kennt
/// keinen Verlauf; ein kleiner Shader zeichnet ihn (wie <c>Verlauf</c> der Lernprobe), hinter dem Knopftext (ShowBehindParent).
/// </summary>
internal sealed partial class Verlauf : Control
{
    private static Shader? _shader;
    private readonly ShaderMaterial _material;

    public Verlauf((string Von, string Bis) farben, float ecke)
    {
        _shader ??= new Shader
        {
            Code = """
                shader_type canvas_item;
                uniform vec4 von : source_color;
                uniform vec4 bis : source_color;
                uniform vec2 groesse;
                uniform float ecke;
                void fragment() {
                    vec2 p = UV * groesse;
                    vec2 h = groesse * 0.5;
                    float r = min(ecke, min(h.x, h.y));
                    vec2 q = abs(p - h) - (h - vec2(r));
                    float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
                    COLOR = vec4(mix(von, bis, UV.x).rgb, clamp(0.5 - d, 0.0, 1.0));
                }
                """,
        };
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("von", Color.FromHtml(farben.Von));
        _material.SetShaderParameter("bis", Color.FromHtml(farben.Bis));
        _material.SetShaderParameter("ecke", ecke);
        Material = _material;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        _material.SetShaderParameter("groesse", Size);
        DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            QueueRedraw();
        }
    }
}
