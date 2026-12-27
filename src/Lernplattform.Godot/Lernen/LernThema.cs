using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Probe EE-W1: das Aussehen der Lern-Oberflaeche als ein Godot-Theme. Farben aus der Farbwelt des Core (dieselben Hexwerte wie
/// in der App, A2), Schriften dieselben Dateien wie in der App (Roboto, Ersatz JetBrains Mono), Groessen wie die App (Normal 14).
/// </summary>
internal static class LernThema
{
    public static Font Normal { get; private set; } = null!;
    public static Font Fett { get; private set; } = null!;

    public static Color Farbe(Palette p, string name) => Color.FromHtml(p.Farben[name]);

    private static FontFile Schrift(string datei, params Font[] ersatz)
    {
        var f = GD.Load<FontFile>("res://schrift/" + datei);
        f.Antialiasing = TextServer.FontAntialiasing.Gray;
        f.Hinting = TextServer.Hinting.Light;
        f.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
        f.Fallbacks = [.. ersatz];
        return f;
    }

    public static Theme Bauen(Palette p)
    {
        var fest = Schrift("JetBrainsMono-Regular.ttf");
        Normal = Schrift("Roboto-Regular.ttf", fest);
        Fett = Schrift("Roboto-Bold.ttf", fest);
        var t = new Theme { DefaultFont = Normal, DefaultFontSize = AppStil.G(AppStil.Normal) };   // EE-W11 U1: mit der Schriftstufe
        foreach (var art in (string[])["Label", "Button", "LineEdit", "TextEdit", "RichTextLabel"])
        {
            t.SetColor(art == "RichTextLabel" ? "default_color" : "font_color", art, Farbe(p, "text"));
        }
        t.SetColor("font_hover_color", "Button", Farbe(p, "text"));
        t.SetColor("font_pressed_color", "Button", Farbe(p, "text"));
        t.SetColor("font_focus_color", "Button", Farbe(p, "text"));
        t.SetColor("selection_color", "RichTextLabel", Farbe(p, "accent") with { A = 0.35f });
        // EE-W4 F4: Markierung in Feldern wie die TextBox der App (FluentTheme ohne eigene Werte): Flaeche SystemAccentColor
        // (Vorgabe von Avalonia ohne Systemwert #0078D7; Windows nimmt die Akzentfarbe des Systems), Text darauf weiss
        // (TextOnAccentFillColorSelectedText). Vorher accent mit 35 % Deckung und Godots helle Vorgabe-Schrift: kaum lesbar.
        foreach (var feldArt in (string[])["LineEdit", "TextEdit"])
        {
            t.SetColor("selection_color", feldArt, new Color(0x0078D7FF));
            t.SetColor("font_selected_color", feldArt, Colors.White);
        }
        t.SetColor("caret_color", "TextEdit", Farbe(p, "focus"));
        t.SetColor("font_placeholder_color", "TextEdit", Farbe(p, "muted"));
        var feld = Kasten(Farbe(p, "card_alt"), Farbe(p, "field_border"), 1, 8, 8);
        var fokus = Kasten(Farbe(p, "card_alt"), Farbe(p, "focus"), 2, 8, 8);
        t.SetStylebox("normal", "TextEdit", feld);
        t.SetStylebox("focus", "TextEdit", fokus);
        t.SetStylebox("normal", "LineEdit", feld);
        t.SetStylebox("focus", "LineEdit", fokus);
        // EE-W2: Scrollleisten wie die App (App.axaml: 6 breit, runde Enden 3, Spur scrollbar, Griff accent, keine Pfeile)
        var spur = new StyleBoxFlat { BgColor = Farbe(p, "scrollbar"), ContentMarginLeft = 3, ContentMarginRight = 3 };
        spur.SetCornerRadiusAll(3);
        var griff = new StyleBoxFlat { BgColor = Farbe(p, "accent"), ContentMarginLeft = 3, ContentMarginRight = 3 };
        griff.SetCornerRadiusAll(3);
        t.SetStylebox("scroll", "VScrollBar", spur);
        t.SetStylebox("grabber", "VScrollBar", griff);
        t.SetStylebox("grabber_highlight", "VScrollBar", griff);
        t.SetStylebox("grabber_pressed", "VScrollBar", griff);
        // GU 74: waagrecht ebenso (App.axaml ^:horizontal, Hoehe 6): ohne das zeigte Godot seine graue Vorgabe-Leiste (Anlagen zum Wischen)
        var spurQuer = new StyleBoxFlat { BgColor = Farbe(p, "scrollbar"), ContentMarginTop = 3, ContentMarginBottom = 3 };
        spurQuer.SetCornerRadiusAll(3);
        var griffQuer = new StyleBoxFlat { BgColor = Farbe(p, "accent"), ContentMarginTop = 3, ContentMarginBottom = 3 };
        griffQuer.SetCornerRadiusAll(3);
        t.SetStylebox("scroll", "HScrollBar", spurQuer);
        t.SetStylebox("grabber", "HScrollBar", griffQuer);
        t.SetStylebox("grabber_highlight", "HScrollBar", griffQuer);
        t.SetStylebox("grabber_pressed", "HScrollBar", griffQuer);
        t.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());
        return t;
    }

    public static StyleBoxFlat Kasten(Color flaeche, Color rand, int randBreite, int ecken, int innen)
    {
        var s = new StyleBoxFlat { BgColor = flaeche, BorderColor = rand };
        s.SetBorderWidthAll(randBreite);
        s.SetCornerRadiusAll(ecken);
        // wie Avalonia (Padding innerhalb des Rands): Godot misst den Innenabstand ab der Aussenkante
        s.SetContentMarginAll(innen + randBreite);
        return s;
    }

    /// <summary>Knopf-Stile normal, darueber, gedrueckt, Fokus, aus.</summary>
    public static void KnopfStil(Button k, Palette p, string flaeche, int innen)
    {
        var grund = Farbe(p, flaeche);
        k.AddThemeStyleboxOverride("normal", Kasten(grund, Farbe(p, "border_hi"), 1, 10, innen));
        k.AddThemeStyleboxOverride("hover", Kasten(grund.Lightened(0.08f), Farbe(p, "border_hi"), 1, 10, innen));
        k.AddThemeStyleboxOverride("pressed", Kasten(grund.Darkened(0.08f), Farbe(p, "focus"), 2, 10, innen));
        k.AddThemeStyleboxOverride("focus", Kasten(Colors.Transparent, Farbe(p, "focus"), 2, 10, innen));
        k.AddThemeStyleboxOverride("disabled", Kasten(grund with { A = 0.5f }, Farbe(p, "border"), 1, 10, innen));
        // Schrift auf der Flaeche immer lesbar (Kontrast aus dem Core): auf hellem Akzent der dunklen Farbwelt dunkle Schrift
        var schrift = Color.FromHtml(Farbwelt.Kontrast(p.Farben["text"], p.Farben[flaeche]) >= Farbwelt.Kontrast(p.Farben["bg"], p.Farben[flaeche])
            ? p.Farben["text"] : p.Farben["bg"]);
        foreach (var n in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            k.AddThemeColorOverride(n, schrift);
        }
    }
}
