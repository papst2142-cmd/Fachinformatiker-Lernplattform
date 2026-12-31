using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Alle Rahmen der Oberflaeche aus EINEM Bild (grafik/oberflaeche.png, gemalt mit werkzeuge/arkade/aeterna/bilder/oberflaeche.py; Weisung
/// ARK-104/107). Vorher malte Godot jeden Rahmen als eigenes Vieleck, jeder kostete einen Aufruf, und zwischen Rahmen und Schrift wechselte
/// das Bild staendig: 68 Aufrufe allein fuer die Oberflaeche. Jetzt gilt: Rahmen auf Ebene 0, Schrift auf Ebene 1, je eine Reihe.
/// </summary>
public sealed class AeRahmen
{
    public enum Feld { Tafel, Gross, Meldung, Wesen, Knopf, Zeigt, Gedrueckt, Gesperrt, Aktiv, Balken, Fuellung, Zeiger }

    /// <summary>Feldgroesse im Bild, wie im Malskript.</summary>
    private const int F = 64, Spalten = 8;

    /// <summary>Die Schrift liegt eine Ebene ueber den Rahmen: so stehen alle Rahmen und danach alle Schriften zusammen.</summary>
    public const int EbeneSchrift = 1;

    /// <summary>Tafel am Wesen: ganz unter allen festen Tafeln (Rahmen und Schrift).</summary>
    public const int EbeneWesen = -2;

    public Texture2D Bild { get; }
    private readonly Dictionary<Feld, StyleBoxTexture> _knopf = [];

    public AeRahmen(Texture2D bild)
    {
        Bild = bild;
        foreach (var f in new[] { Feld.Knopf, Feld.Zeigt, Feld.Gedrueckt, Feld.Gesperrt, Feld.Aktiv })
        {
            _knopf[f] = Rahmen(f, 0, 0);
        }
    }

    public static Rect2 Ausschnitt(Feld f) => new((int)f % Spalten * F, (int)f / Spalten * F, F, F);

    /// <summary>Neu fuer jede Tafel, die ihren Rahmen aendert (Deckung); sonst teilen sich Tafeln ruhig einen.</summary>
    public StyleBoxTexture Rahmen(Feld f, float innenX = 12, float innenY = 8)
    {
        var ecke = f is Feld.Balken or Feld.Fuellung ? 6 : 12;
        return new StyleBoxTexture
        {
            Texture = Bild,
            RegionRect = Ausschnitt(f),
            TextureMarginLeft = ecke, TextureMarginRight = ecke, TextureMarginTop = ecke, TextureMarginBottom = ecke,
            ContentMarginLeft = innenX, ContentMarginRight = innenX, ContentMarginTop = innenY, ContentMarginBottom = innenY,
        };
    }

    /// <summary>
    /// Grundstellung aller Schriften: eine Schrift ohne Zwischenstellungen der Buchstaben (sonst legt Godot jeden Buchstaben bis zu viermal
    /// ab und braucht mehrere Bilder je Groesse), Knoepfe ohne eigenen Rahmen (den malt <see cref="AePlatte"/> dahinter).
    /// </summary>
    public Theme Grund(int groesse)
    {
        var schrift = ThemeDB.FallbackFont;
        if (schrift is FontFile datei)
        {
            var eigene = (FontFile)datei.Duplicate();
            // die Kopie bringt fertige Buchstabenbilder der Groesse 16 mit, abgelegt fuer die alte Einstellung: ohne Leeren zeigt Godot falsche Buchstaben
            eigene.ClearCache();
            eigene.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
            schrift = eigene;
        }
        var t = new Theme { DefaultFont = schrift, DefaultFontSize = groesse };
        GC.KeepAlive(schrift);
        foreach (var zustand in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
        {
            t.Rahmen(zustand, "Button", new StyleBoxEmpty { ContentMarginLeft = 11, ContentMarginRight = 11, ContentMarginTop = 4, ContentMarginBottom = 4 });
        }
        var hell = new Color(0.95f, 0.92f, 0.84f);
        foreach (var (name, farbe) in new[] { ("font_color", hell), ("font_hover_color", Colors.White), ("font_pressed_color", Colors.White), ("font_hover_pressed_color", Colors.White), ("font_focus_color", hell), ("font_disabled_color", new Color(0.62f, 0.6f, 0.54f)) })
        {
            t.SetColor(name, "Button", farbe);
        }
        t.Rahmen("panel", "TooltipPanel", Rahmen(Feld.Gross, 10, 6));
        t.SetFontSize("font_size", "TooltipLabel", groesse);
        t.SetColor("font_color", "TooltipLabel", hell);
        t.SetColor("font_shadow_color", "TooltipLabel", Colors.Transparent);
        return t;
    }

    public StyleBoxTexture FuerKnopf(Button b) => _knopf[b.Disabled ? Feld.Gesperrt : b.GetDrawMode() switch
    {
        BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed => b.ToggleMode ? Feld.Aktiv : Feld.Gedrueckt,
        BaseButton.DrawMode.Hover => Feld.Zeigt,
        BaseButton.DrawMode.Disabled => Feld.Gesperrt,
        _ => Feld.Knopf,
    }];
}

/// <summary>Rahmen hinter einem Knopf. Eigenes Kind auf Ebene 0, damit zwischen den Rahmen keine Schrift gemalt wird.</summary>
public sealed partial class AePlatte : Control
{
    private readonly AeRahmen? _rahmen;
    private readonly Button? _knopf;

    public AePlatte(AeRahmen rahmen, Button knopf)
    {
        (_rahmen, _knopf) = (rahmen, knopf);
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = -AeRahmen.EbeneSchrift;
        SetAnchorsPreset(LayoutPreset.FullRect);
        // jede Aenderung am Knopf (Maus darueber, gedrueckt, gesperrt) malt ihn neu, dann auch seinen Rahmen
        knopf.Draw += QueueRedraw;
        knopf.AddChild(this);
    }

    public AePlatte() { }

    public override void _Draw()
    {
        if (_rahmen is not null && _knopf is not null)
        {
            DrawStyleBox(_rahmen.FuerKnopf(_knopf), new Rect2(Vector2.Zero, Size));
        }
    }
}
