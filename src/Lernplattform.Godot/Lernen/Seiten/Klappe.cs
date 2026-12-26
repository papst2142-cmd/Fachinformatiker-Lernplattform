using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Klappkarte wie der Fluent-<c>Expander</c> der App (Hilfe, Optionen) in einer <c>Schrift.Karte</c> ohne Innenabstand.
/// Gemessen am Bild der App: Kopf mindestens 48 hoch, Rand 1, Ecken 4, links 16 Innenabstand,
/// rechts der Pfeil in einem Feld 32 mit Rand 20 links und 8 rechts; Inhalt mit Rand 1 border ohne obere Kante, Innenabstand 16.
/// Godot-Bausteine: Button (Kopf, ganze Flaeche anklickbar), Container, TextureRect. Godots FoldableContainer passt nicht: sein Titel
/// bricht nicht um (am Handy waeren lange Titel breiter als die Karte) und der Pfeil steht links.
/// </summary>
internal sealed partial class Klappe : PanelContainer
{
    private readonly Palette _p;
    private readonly Button _kopf;
    private readonly PanelContainer _inhalt;
    private readonly TextureRect _pfeil;
    private readonly string _flaeche;

    /// <param name="flaeche">Background des Expanders (Farbname).</param>
    /// <param name="innen">Innenabstand des Inhalts (Fluent 16; Abdeckung Padding 0).</param>
    /// <param name="karte">in einer Schrift.Karte (Hilfe) oder frei (Abdeckung).</param>
    public Klappe(Palette p, Control kopf, Control inhalt, string name, string flaeche = "card", int innen = 16, bool karte = true)
    {
        (_p, _flaeche) = (p, flaeche);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", karte ? LernThema.Kasten(AppStil.F(p, "card"), AppStil.F(p, "border"), 1, 16, 0) : new StyleBoxEmpty());
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", 0);
        _kopf = new Button { CustomMinimumSize = new Vector2(0, 48), AccessibilityName = name, FocusMode = FocusModeEnum.All };
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddThemeConstantOverride("separation", 0);
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var (seite, wert) in (ReadOnlySpan<(string, int)>)[("left", 17), ("right", 1), ("top", 1), ("bottom", 1)])
        {
            rand.AddThemeConstantOverride("margin_" + seite, wert);
        }
        kopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        kopf.MouseFilter = MouseFilterEnum.Ignore;
        zeile.AddChild(kopf);
        _pfeil = new TextureRect { CustomMinimumSize = new Vector2(32, 32), StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore };
        var pfeilRand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pfeilRand.AddThemeConstantOverride("margin_left", 20);
        pfeilRand.AddThemeConstantOverride("margin_right", 8);
        pfeilRand.AddChild(_pfeil);
        zeile.AddChild(pfeilRand);
        rand.AddChild(zeile);
        _kopf.AddChild(rand);
        rand.SetAnchorsPreset(LayoutPreset.FullRect);
        // Kopf so hoch wie sein Inhalt (Titel kann umbrechen), mindestens 48
        rand.MinimumSizeChanged += () => _kopf.CustomMinimumSize = new Vector2(0, Math.Max(48, rand.GetCombinedMinimumSize().Y));
        _kopf.Pressed += () => Offen = !Offen;
        stapel.AddChild(_kopf);
        _inhalt = new PanelContainer { Visible = false };
        var innenRand = new MarginContainer();
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            innenRand.AddThemeConstantOverride("margin_" + seite, innen);
        }
        inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        innenRand.AddChild(inhalt);
        _inhalt.AddChild(innenRand);
        stapel.AddChild(_inhalt);
        AddChild(stapel);
        Stil();
    }

    /// <summary>Wird nach dem Auf- oder Zuklappen gemeldet (true = offen).</summary>
    public event Action<bool>? Geklappt;

    public bool Offen
    {
        get => _inhalt.Visible;
        set
        {
            if (_inhalt.Visible == value)
            {
                return;
            }
            _inhalt.Visible = value;
            Stil();
            Geklappt?.Invoke(value);
        }
    }

    private void Stil()
    {
        var offen = _inhalt.Visible;
        // am Bild der App gemessen: Kopf hell 70 % Weiss ueber card (Rand #CCCCCC), dunkel 80 % Schwarz ueber card (Rand #403B4A)
        // Der Kopf der Fluent-Expander ist halb durchsichtig ueber dem, was darunter liegt (der Karte), nicht ueber der eigenen
        // Flaeche: Vorlagen (Flaeche card_alt) hat in der App einen weissen Kopf (Bild app_settings_auf_optik)
        var karte = AppStil.F(_p, "card");
        var kopfFlaeche = _p.Hell ? karte.Lerp(Colors.White, 0.7f) : karte.Lerp(Colors.Black, 0.8f);
        var kopfRand = _p.Hell ? new Color(0xCCCCCCFF) : new Color(0x403B4AFF);
        var kopf = LernThema.Kasten(kopfFlaeche, kopfRand, 1, 4, 0);
        if (offen)
        {
            kopf.CornerRadiusBottomLeft = kopf.CornerRadiusBottomRight = 0;
        }
        AppStil.Flaechen(_kopf, kopf);
        var inhalt = LernThema.Kasten(AppStil.F(_p, _flaeche), AppStil.F(_p, "border"), 1, 4, 0);
        inhalt.BorderWidthTop = 0;
        inhalt.ContentMarginTop = 0;
        inhalt.CornerRadiusTopLeft = inhalt.CornerRadiusTopRight = 0;
        _inhalt.AddThemeStyleboxOverride("panel", inhalt);
        var t = AppStil.F(_p, "text").ToHtml(false);
        var pfad = offen ? "M1 7.5 L7 1.5 L13 7.5" : "M1 1.5 L7 7.5 L13 1.5";
        _pfeil.Texture = LernSymbol.AusSvg(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='14' height='9' viewBox='0 0 14 9'><path d='{pfad}' fill='none' stroke='#{t}' stroke-width='1'/></svg>",
            "klappe" + offen + t);
    }
}
