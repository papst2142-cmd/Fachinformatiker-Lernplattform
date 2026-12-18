using Godot;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Weisung P12-1009 F4: Leisten, Knoepfe und Auswahlfelder duerfen nicht vom Szenenlicht abhaengen. Godots Standard-Thema
/// zeichnet sie halb durchsichtig (Alpha 0,6); bei Nacht verschwanden sie im dunklen Bild. Hier bekommen alle Flaechen der
/// Bedienung dieselben Formen wie im Standard-Thema (Raender, Ecken, Abstaende unveraendert), aber eine deckende Farbe:
/// die Standardfarbe einmal fest ueber einen festen Grund gemischt. Damit sind die Leisten bei Tag und Nacht bildpunktgleich
/// (Beleg: Entwurfprobe "LEISTEN Tag=Nacht 0 Bildpunkte").
/// </summary>
public partial class Ansicht
{
    /// <summary>Fester Grund, ueber den die halb durchsichtigen Standardfarben gemischt werden: die Wiese bei Tag (gemessen
    /// aus der Kopfleiste im Tag-Bild: Leiste 62/67/37 = Standardfarbe ueber 117/129/54). So sehen die Leisten aus wie bisher
    /// bei Tag ueber der Wiese, Knoepfe heben sich ab, und bei Nacht bleibt alles gleich.</summary>
    private static readonly Color LeistenGrund = new(117 / 255f, 129 / 255f, 54 / 255f);

    private static readonly (string Typ, string[] Namen)[] DeckendeFlaechen =
    [
        ("PanelContainer", ["panel"]),
        ("Button", ["normal", "hover", "pressed", "hover_pressed", "disabled"]),
        ("OptionButton", ["normal", "hover", "pressed", "hover_pressed", "disabled"]),
        ("MenuButton", ["normal", "hover", "pressed", "disabled"]),
        ("LineEdit", ["normal", "read_only"]),
        ("PopupMenu", ["panel"]),
    ];

    /// <summary>Alle Flaechen der Bedienung im Thema deckend machen (Form wie Standard, Farbe fest gemischt).</summary>
    internal static void LeistenDeckend(Theme thema)
    {
        // Gegenprobe der Entwurfprobe: Standard-Thema (halb durchsichtig), dann ist "LEISTEN Tag=Nacht" rot
        if (AlleArgs().Contains("--leisten-durchsichtig"))
        {
            return;
        }
        var standard = ThemeDB.GetDefaultTheme();
        foreach (var (typ, namen) in DeckendeFlaechen)
        {
            foreach (var name in namen)
            {
                if (!standard.HasStylebox(name, typ) || standard.GetStylebox(name, typ) is not StyleBoxFlat flach)
                {
                    continue;
                }
                // Leisten deckend ueber den festen Grund; alles, was in einer Leiste liegt (Knoepfe, Felder, Karten), ueber die
                // Leistenfarbe gemischt, wie es bei Tag ueber der halb durchsichtigen Leiste aussah (sonst verschwinden die Knoepfe)
                var grund = typ == "PanelContainer" && name == "panel" ? LeistenGrund : LeistenFarbe(standard);
                var neu = (StyleBoxFlat)flach.Duplicate();
                neu.BgColor = Deckend(flach.BgColor, grund);
                if (neu.BorderColor.A < 1f)
                {
                    neu.BorderColor = Deckend(neu.BorderColor, grund);
                }
                if (typ == "PanelContainer")
                {
                    // eckig: an runden Ecken schien die Szene durch (Tag und Nacht verschieden)
                    neu.SetCornerRadiusAll(0);
                    neu.AntiAliasing = false;
                }
                thema.SetStylebox(name, typ, neu);
            }
        }
    }

    /// <summary>Deckende Farbe einer Leiste (Standardfarbe von PanelContainer ueber dem festen Grund).</summary>
    private static Color LeistenFarbe(Theme standard) =>
        standard.GetStylebox("panel", "PanelContainer") is StyleBoxFlat p ? Deckend(p.BgColor, LeistenGrund) : LeistenGrund;

    /// <summary>Halb durchsichtige Farbe einmal ueber einen Grund mischen (Ergebnis deckend).</summary>
    internal static Color Deckend(Color c, Color grund) => new(
        (c.R * c.A) + (grund.R * (1 - c.A)),
        (c.G * c.A) + (grund.G * (1 - c.A)),
        (c.B * c.A) + (grund.B * (1 - c.A)),
        1f);
}
