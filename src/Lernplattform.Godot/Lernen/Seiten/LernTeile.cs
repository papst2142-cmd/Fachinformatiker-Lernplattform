using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): gemeinsame Bausteine der Lernseiten wie Views/Pillen.cs (LernTeile, Pillen) der App, mit Godot-Bausteinen
/// (Button, OptionButton, CheckBox in ButtonGroup, TextEdit). Masse und Farben wie die App.
/// </summary>
internal static class LernTeile
{
    /// <summary>LernTeile.Label der App: Klein (12), fett, muted.</summary>
    public static Label Beschriftung(string text, Palette p) => AppStil.Text(text, AppStil.Klein, true, AppStil.F(p, "muted"));

    /// <summary>LernTeile.Knopf der App: Schrift.Knopf, abgeschaltet mit Beschriftung muted.</summary>
    public static Button Knopf(string text, bool betont, Palette p)
    {
        var k = AppStil.Knopf(text, betont, p);
        AppStil.SchriftFarbe(k, AppStil.F(p, betont ? "on_accent" : "text"), AppStil.F(p, "muted"));
        return k;
    }

    /// <summary>Schrift.KopfKarte der App: Karte mit Kopf (Strich 4x14 in akzent, Titel 11 fett GROSS in akzent, Unter 11 muted), Abstand 12.</summary>
    public static PanelContainer KopfKarte(Palette p, string titel, string? unter, Control inhalt, string akzent = "accent", bool oben = false)
    {
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 8);
        var strich = new ColorRect { Color = AppStil.F(p, akzent), CustomMinimumSize = new Vector2(4, 14), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        kopf.AddChild(strich);
        var t = AppStil.Zeile(Beschriftungen.Gross(titel), 11, true, AppStil.F(p, akzent));
        kopf.AddChild(t);
        if (oben)
        {
            // App (oben: breit): Strich und Titel oben, wenn der Untertitel umbricht
            strich.SizeFlagsVertical = t.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            strich.CustomMinimumSize = new Vector2(4, 14);
            t.VerticalAlignment = VerticalAlignment.Top;
        }
        if (!string.IsNullOrEmpty(unter))
        {
            var u = AppStil.Text(unter, 11, false, AppStil.F(p, "muted"));
            u.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            u.HorizontalAlignment = HorizontalAlignment.Right;
            kopf.AddChild(u);
        }
        var stapel = AppStil.Stapel(12);
        stapel.AddChild(kopf);
        stapel.AddChild(inhalt);
        return AppStil.Karte(stapel, p);
    }

    /// <summary>LernTeile.Pinsel der App: Farbname des Core auf die Farbwelt.</summary>
    public static Color Farbe(Palette p, string farbe) => AppStil.F(p, farbe switch
    {
        "fertig" or "green" => "green",
        "rot" or "red" => "red",
        "gelb" or "yellow" => "yellow",
        "accent" => "accent",
        _ => "muted",
    });

    /// <summary>LernTeile.Themenliste der App: Aufklappliste mindestens 260 breit, card_alt, Rand 1 (60 % text), Ecken 4.</summary>
    /// <param name="fluent">Flaeche wie die Fluent-ComboBox ohne eigene Farbe (Optionen > Rahmenplan, <see cref="FluentFlaeche"/>).</param>
    public static OptionButton Themenliste(Palette p, string name, bool fluent = false)
    {
        var liste = new OptionButton { CustomMinimumSize = new Vector2(260, 32), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, AccessibilityName = name };
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        AppStil.Flaechen(liste, AppStil.Kasten(fluent ? FluentFlaeche(p) : AppStil.F(p, "card_alt"), rand, 1, 4, 11, 5));
        AppStil.SchriftFarbe(liste, AppStil.F(p, "text"));
        AppStil.Schrift(liste, AppStil.Normal, false);
        var t = AppStil.F(p, "text").ToHtml(false);
        liste.AddThemeIconOverride("arrow", LernSymbol.AusSvg(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12'><path d='M1 3.5 L6 8.5 L11 3.5' fill='none' stroke='#{t}' stroke-width='1'/></svg>",
            "pfeil" + t));
        liste.AddThemeConstantOverride("arrow_margin", 12);
        return liste;
    }

    /// <summary>
    /// Einzeiliges Feld der App (Fluent-TextBox, Notizblock-Suche): card_alt, Rand 1 (60 % text wie die Themenliste), Ecken 4, Innenabstand
    /// 10/5, Hoehe 32, Schrift Normal; links ausgerichtet, so breit wie Platzhalter oder Text (mindestens, hoechstens), im Fokus Rand 2 Akzent.
    /// </summary>
    /// <param name="fluent">Flaeche wie die Fluent-TextBox ohne eigene Farbe (Optionen, <see cref="FluentFlaeche"/>).</param>
    public static LineEdit Feld(Palette p, string platzhalter, int mindestens, int hoechstens, bool fluent = false)
    {
        var feld = new LineEdit { PlaceholderText = platzhalter, AccessibilityName = platzhalter, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        AppStil.Schrift(feld, AppStil.Normal, false);
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        var normal = AppStil.Kasten(fluent ? FluentFlaeche(p) : AppStil.F(p, "card_alt"), rand, 1, 4, 10, 5);
        feld.AddThemeStyleboxOverride("normal", normal);
        feld.AddThemeStyleboxOverride("read_only", normal);
        feld.AddThemeStyleboxOverride("focus", AppStil.Kasten(p.Hell ? Colors.White : Colors.Black, AppStil.Akzent(), 2, 4, 9, 4));
        feld.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        feld.AddThemeColorOverride("caret_color", AppStil.F(p, "text"));
        // am Bild der App gemessen: Platzhalter 30 % Schwarz ueber card_alt (Fluent)
        feld.AddThemeColorOverride("font_placeholder_color", p.Hell ? new Color(0, 0, 0, 0.3f) : new Color(1, 1, 1, 0.3f));
        void Breite()
        {
            var schrift = AppStil.Schrift(AppStil.Normal, false);
            var text = string.IsNullOrEmpty(feld.Text) ? platzhalter : feld.Text;
            var b = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, AppStil.G(AppStil.Normal)).X + 22 + 2;
            feld.CustomMinimumSize = new Vector2(Mathf.Clamp(Mathf.Ceil(b), mindestens, hoechstens), 32);
        }
        feld.TextChanged += _ => Breite();
        Breite();
        return feld;
    }

    /// <summary>Flaeche einer Fluent-TextBox ohne eigene Farbe, am Bild der App gemessen: hell 70 % Weiss, dunkel 40 % Schwarz ueber dem Grund.</summary>
    public static Color FluentFlaeche(Palette p) => p.Hell ? new Color(1, 1, 1, 0.7f) : new Color(0, 0, 0, 0.4f);

    /// <summary>ProgressBar der App (Hoehe 6): Spur card_hi, Fuellung in der Farbe.</summary>
    public static void Balken(ProgressBar balken, Palette p, string farbe)
    {
        var grund = new StyleBoxFlat { BgColor = AppStil.F(p, "card_hi") };
        grund.SetCornerRadiusAll(3);
        var voll = new StyleBoxFlat { BgColor = AppStil.F(p, farbe) };
        voll.SetCornerRadiusAll(3);
        balken.AddThemeStyleboxOverride("background", grund);
        balken.AddThemeStyleboxOverride("fill", voll);
    }

    /// <summary>Mehrzeiliges Eingabefeld der App (TextBox AcceptsReturn, MinHeight 110, card_alt, text).</summary>
    public static TextEdit Eingabe(Palette p, string name, int hoehe = 110)
    {
        var e = new TextEdit { WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, hoehe), AccessibilityName = name };
        var rand = p.Hell ? new Color(0, 0, 0, 0.45f) : new Color(1, 1, 1, 0.45f);
        foreach (var n in (string[])["normal", "focus", "read_only"])
        {
            e.AddThemeStyleboxOverride(n, AppStil.Kasten(AppStil.F(p, "card_alt"), n == "focus" ? AppStil.F(p, "accent") : rand, n == "focus" ? 2 : 1, 4, 10, 6));
        }
        e.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        AppStil.Schrift(e, AppStil.Normal, false);
        return e;
    }
}

/// <summary>Pillen der App (Views/Pillen.cs): Reihe waehlbarer Pillen; gewaehlt im Verlauf primary mit on_accent, sonst card_alt/text_dim.</summary>
internal sealed partial class PillenReihe : MarginContainer
{
    private readonly Palette _p;
    private readonly List<(string Wert, Button Knopf, Verlauf Flaeche)> _pillen = [];
    private readonly Action<string> _gewaehlt;

    public PillenReihe(Palette p, IEnumerable<(string Wert, string Text)> optionen, string gewaehlt, Action<string> beiWahl)
    {
        (_p, _gewaehlt) = (p, beiWahl);
        AddThemeConstantOverride("margin_bottom", 8);   // die App-Pillen haben Rand 8 unten, auch in der letzten Zeile
        var reihe = AppStil.Umbruch();
        foreach (var (wert, text) in optionen)
        {
            var k = new Button { Text = text, AccessibilityName = text, ToggleMode = false };
            AppStil.Schrift(k, AppStil.Normal, false);
            var v = new Verlauf(p.Verlaeufe["primary"], waagerecht: false, ecke: 16) { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
            k.AddChild(v);
            v.SetAnchorsPreset(LayoutPreset.FullRect);
            k.Pressed += () =>
            {
                Waehle(wert);
                _gewaehlt(wert);
            };
            reihe.AddChild(k);
            _pillen.Add((wert, k, v));
        }
        AddChild(reihe);
        Waehle(gewaehlt);
    }

    /// <summary>Gewaehlter Wert (Pillen.Wert der App).</summary>
    public string Wert { get; private set; } = "";

    public void Waehle(string wert)
    {
        Wert = wert;
        foreach (var (w, k, v) in _pillen)
        {
            var aktiv = w == wert;
            AppStil.Flaechen(k, AppStil.PillenKasten(AppStil.Kasten(aktiv ? Colors.Transparent : AppStil.F(_p, "card_alt"), aktiv ? Colors.Transparent : AppStil.F(_p, "border"), 1, 16, 14, 6)));
            AppStil.SchriftFarbe(k, AppStil.F(_p, aktiv ? "on_accent" : "text_dim"));
            v.Visible = aktiv;
        }
    }
}

/// <summary>Antwort-Optionen der App (LernTeile.Option): je Zeile card_alt, Rand 1 border, Ecken 12, innen 10/4, Auswahlkreis, Text text_soft.</summary>
internal sealed partial class OptionenListe : VBoxContainer
{
    private readonly Palette _p;
    private readonly List<(PanelContainer Zeile, CheckBox Wahl, string Wert)> _zeilen = [];
    private ButtonGroup _gruppe = new();

    public OptionenListe(Palette p)
    {
        _p = p;
        AddThemeConstantOverride("separation", 6);
    }

    public void Setzen(IEnumerable<string> optionen)
    {
        foreach (var (z, _, _) in _zeilen)
        {
            z.QueueFree();
        }
        _zeilen.Clear();
        _gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var text in optionen)
        {
            var zeile = new PanelContainer();
            zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "border"), 1, 12, 10, 4));
            var wahl = new CheckBox
            {
                Text = text, ButtonGroup = _gruppe, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AccessibilityName = text, CustomMinimumSize = new Vector2(0, 32),
            };
            AppStil.Flaechen(wahl, new StyleBoxEmpty());
            AppStil.SchriftFarbe(wahl, AppStil.F(_p, "text_soft"));
            AppStil.Schrift(wahl, AppStil.Normal, false);
            wahl.AddThemeConstantOverride("h_separation", 8);
            foreach (var (n, an) in (ReadOnlySpan<(string, bool)>)[("radio_unchecked", false), ("radio_checked", true), ("radio_unchecked_disabled", false), ("radio_checked_disabled", true)])
            {
                wahl.AddThemeIconOverride(n, AppStil.Auswahlkreis(_p, an));
            }
            zeile.AddChild(wahl);
            AddChild(zeile);
            _zeilen.Add((zeile, wahl, text));
        }
    }

    /// <summary>LernTeile.Gewaehlt der App: Text der gewaehlten Option oder null.</summary>
    public string? Gewaehlt => _zeilen.FirstOrDefault(z => z.Wahl.ButtonPressed).Wert;

    /// <summary>LernTeile.Aufdecken der App: richtige Zeile mit Rand green, falsch gewaehlte mit Rand red.</summary>
    public void Aufdecken(string? richtig)
    {
        foreach (var (zeile, wahl, wert) in _zeilen)
        {
            var farbe = wert == richtig ? "green" : wahl.ButtonPressed ? "red" : null;
            if (farbe is not null)
            {
                zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, farbe), 1, 12, 10, 4));
            }
        }
    }

    /// <summary>Nur Probe: die erste Option waehlen, die nicht <paramref name="richtig"/> ist.</summary>
    public void FalscheWaehlen(string? richtig)
    {
        if (_zeilen.FirstOrDefault(z => z.Wert != richtig) is { Wahl: { } w })
        {
            w.ButtonPressed = true;
        }
    }
}
