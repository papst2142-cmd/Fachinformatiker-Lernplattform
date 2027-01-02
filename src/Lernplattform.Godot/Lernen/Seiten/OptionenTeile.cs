using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Bedienelemente der Optionen wie die Fluent-Bausteine der App, am Bild der App gemessen.
/// Godot-Bausteine: CheckBox mit ButtonGroup (Auswahl), Button mit eigenem Zeichnen (Schalter), LineEdit und Button (Zahlfeld).
/// </summary>
internal static class OptionenTeile
{
    /// <summary>
    /// RadioButton der App (Auswahl in OptionenSeite): Kreis 20 (<see cref="AppStil.Auswahlkreis"/>), 8 Abstand, Text Normal text,
    /// mindestens 32 hoch, Rand 16 rechts und 6 unten (im Umbruch nebeneinander).
    /// </summary>
    public static CheckBox Auswahl(Palette p, string text, ButtonGroup gruppe, bool gewaehlt)
    {
        var wahl = new CheckBox
        {
            Text = text, ButtonGroup = gruppe, ButtonPressed = gewaehlt, AccessibilityName = text, CustomMinimumSize = new Vector2(0, 32),
            FocusMode = Control.FocusModeEnum.All,
        };
        AppStil.Flaechen(wahl, new StyleBoxEmpty());
        AppStil.SchriftFarbe(wahl, AppStil.F(p, "text"));
        AppStil.Schrift(wahl, AppStil.Normal, false);
        wahl.AddThemeConstantOverride("h_separation", 8);
        foreach (var (n, an) in (ReadOnlySpan<(string, bool)>)[("radio_unchecked", false), ("radio_checked", true), ("radio_unchecked_disabled", false), ("radio_checked_disabled", true)])
        {
            wahl.AddThemeIconOverride(n, AppStil.Auswahlkreis(p, an));
        }
        return wahl;
    }

    /// <summary>Auswahl mit Rand 16 rechts und 6 unten (Margin der App) in einem Rahmen fuer den Umbruch.</summary>
    public static MarginContainer MitRand(Control c, int rechts = 16, int unten = 6)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_right", rechts);
        rand.AddThemeConstantOverride("margin_bottom", unten);
        rand.AddChild(c);
        return rand;
    }

    /// <summary>Beschriftung und Feld nebeneinander (Paar der App: Klein text_dim, 10 Abstand, Rand 28 rechts und 8 unten).</summary>
    public static Control Paar(Palette p, string text, Control feld)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        var beschriftung = AppStil.Zeile(text, AppStil.Klein, false, AppStil.F(p, "text_dim"));
        beschriftung.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        zeile.AddChild(beschriftung);
        feld.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        zeile.AddChild(feld);
        return MitRand(zeile, 28, 8);
    }

    /// <summary>Beschriftung (Normal text_dim, 10 Abstand) und Feld nebeneinander wie das Tagesziel der App (WrapPanel ohne Rand).</summary>
    public static Control Zeile(Palette p, string text, Control feld)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 10);
        var beschriftung = AppStil.Zeile(text, AppStil.Normal, false, AppStil.F(p, "text_dim"));
        beschriftung.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        zeile.AddChild(beschriftung);
        feld.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        zeile.AddChild(feld);
        return zeile;
    }
}

/// <summary>
/// ToggleSwitch der App (Farben aus FarbenAnwenden: an Spur violet, Knopf knob; aus Spur card_alt mit Rand 1 muted, Knopf muted):
/// Kopf oben, 8 darunter die Schalterzeile 30 hoch (am Bild der App gemessen) mit der Spur 40 x 20 (Ecken 10) in der Mitte; Knopf 10, aus 5 vom linken Rand,
/// an 5 vom rechten. Die ganze Flaeche schaltet um (Klick, Leertaste).
/// </summary>
internal sealed partial class Schalter : VBoxContainer
{
    private readonly Palette _p;
    private readonly Button _feld;
    private bool _an;

    public Schalter(Palette p, Control kopf, string name, bool an)
    {
        (_p, _an) = (p, an);
        AddThemeConstantOverride("separation", 8);
        kopf.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(kopf);
        _feld = new Button { CustomMinimumSize = new Vector2(40, 30), AccessibilityName = name, FocusMode = FocusModeEnum.All, ToggleMode = true, ButtonPressed = an };
        AppStil.Flaechen(_feld, new StyleBoxEmpty());
        _feld.Draw += Zeichnen;
        _feld.Toggled += wert =>
        {
            if (wert == _an)
            {
                return;
            }
            _an = wert;
            _feld.QueueRedraw();
            Geschaltet?.Invoke(wert);
        };
        AddChild(_feld);
        // wie die App: auch ein Klick auf den Kopf schaltet um
        GuiInput += e =>
        {
            if (e is InputEventMouseButton m && FingerWischen.Tippen(e) && m.Position.Y < _feld.Position.Y)   // EE-W52: Wischen ist kein Tippen
            {
                _feld.ButtonPressed = !_feld.ButtonPressed;
            }
        };
    }

    /// <summary>Nur nach Benutzer-Eingabe (nicht beim Setzen ueber <see cref="An"/>).</summary>
    public event Action<bool>? Geschaltet;

    /// <summary>Stand setzen, ohne <see cref="Geschaltet"/> auszuloesen.</summary>
    public bool An
    {
        get => _an;
        set
        {
            _an = value;
            _feld.SetPressedNoSignal(value);
            _feld.QueueRedraw();
        }
    }

    private void Zeichnen()
    {
        var spur = new Rect2(0, 4, 40, 20);   // am Bild der App: Spur 4 unter der Zeile, 6 Rest
        var stil = _an
            ? LernThema.Kasten(AppStil.F(_p, "violet"), AppStil.F(_p, "violet"), 0, 10, 0)
            : LernThema.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "muted"), 1, 10, 0);
        stil.AntiAliasing = true;
        _feld.DrawStyleBox(stil, spur);
        var mitte = new Vector2(_an ? 30 : 10, 14);
        _feld.DrawCircle(mitte, 5, AppStil.F(_p, _an ? "knob" : "muted"), true, -1, true);
    }
}

/// <summary>
/// NumericUpDown der App (Tagesziel): Rahmen 140 x 32 (Fluent-Flaeche, Rand 1 mit 60 % Text, Ecken 4), links das Textfeld (Text 12 vom Rand),
/// rechts zwei Knoepfe 33 breit mit Trennstrich 1 (Pfeil hoch, Pfeil runter). Schritt und Grenzen wie die App, nur ganze Zahlen.
/// </summary>
internal sealed partial class Zahlfeld : PanelContainer
{
    private readonly LineEdit _text;
    private readonly int _min, _max, _schritt;
    private int _wert;

    public Zahlfeld(Palette p, string name, int min, int max, int schritt, int wert)
    {
        (_min, _max, _schritt, _wert) = (min, max, schritt, wert);
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        CustomMinimumSize = new Vector2(140, 32);
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        AddThemeStyleboxOverride("panel", LernThema.Kasten(LernTeile.FluentFlaeche(p), rand, 1, 4, 0));
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 0);
        _text = new LineEdit { Text = wert.ToString(System.Globalization.CultureInfo.InvariantCulture), AccessibilityName = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        AppStil.Schrift(_text, AppStil.Normal, false);
        var leer = AppStil.Kasten(Colors.Transparent, Colors.Transparent, 0, 0, 11, 5);
        foreach (var n in (string[])["normal", "focus", "read_only"])
        {
            _text.AddThemeStyleboxOverride(n, leer);
        }
        _text.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        _text.AddThemeColorOverride("caret_color", AppStil.F(p, "text"));
        _text.TextSubmitted += _ => Uebernehmen();
        _text.FocusExited += Uebernehmen;
        zeile.AddChild(_text);
        foreach (var (pfad, richtung) in (ReadOnlySpan<(string, int)>)[("M0.5 6.5 L6 1 L11.5 6.5", 1), ("M0.5 1 L6 6.5 L11.5 1", -1)])
        {
            zeile.AddChild(new ColorRect { Color = rand, CustomMinimumSize = new Vector2(1, 0) });
            var t = AppStil.F(p, "text").ToHtml(false);
            var k = new Button
            {
                // A 1.69.1 (EE-W62k): mit dem Controller erreichbar (Fund Funktionsprobe Controller: die Pfeile des Tagesziels hatten
                // keinen Weg; im Textfeld davor gibt es ohne Tastatur keine Eingabe). Maus und Finger wie bisher.
                CustomMinimumSize = new Vector2(33, 0), FocusMode = FocusModeEnum.All, IconAlignment = HorizontalAlignment.Center,
                AccessibilityName = name + (richtung > 0 ? " erhöhen" : " verringern"),
                Icon = LernSymbol.AusSvg($"<svg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'><path d='{pfad}' fill='none' stroke='#{t}' stroke-width='1.2'/></svg>", "zahl" + richtung + t),
            };
            // die Knoepfe liegen wie in der App noch einmal mit der Fluent-Flaeche ueber dem Feld (dunkel: dunkler)
            AppStil.Flaechen(k, AppStil.Kasten(LernTeile.FluentFlaeche(p), Colors.Transparent, 0, 0, 0, 0));
            k.Pressed += () => Setzen(_wert + richtung * _schritt, true);
            zeile.AddChild(k);
        }
        AddChild(zeile);
    }

    /// <summary>Nur nach Benutzer-Eingabe.</summary>
    public event Action<int>? Geaendert;

    public int Wert
    {
        get => _wert;
        set => Setzen(value, false);
    }

    private void Uebernehmen()
    {
        Setzen(int.TryParse(_text.Text.Trim(), out var w) ? w : _wert, true);
    }

    private void Setzen(int wert, bool melden)
    {
        wert = Math.Clamp(wert, _min, _max);
        var neu = wert != _wert;
        _wert = wert;
        _text.Text = wert.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (neu && melden)
        {
            Geaendert?.Invoke(wert);
        }
    }
}
