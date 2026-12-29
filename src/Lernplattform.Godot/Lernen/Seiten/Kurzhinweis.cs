using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// Eine Engine U4 (EE-W34): kurzer Hinweis unten wie <c>Kurzhinweis</c> der App (show_badge_toast): Flaeche card_hi, Rand gelb (oder die
/// Farbe), Schrift Klein fett, Innenrand 18/10, Ecken 18, unten 24 Abstand, mittig, hoechstens 560 breit, 4 000 ms. Ein neuer Hinweis
/// ersetzt den alten, ein Klick schliesst ihn; der Bildschirmleser liest ihn (AccessibilityLive). Eigene Ebene ueber allen Seiten
/// (CanvasLayer), Klicks daneben gehen durch. Genutzt fuer "Gespeichert: …", "kopiert" und Aehnliches.
/// </summary>
internal static class Kurzhinweis
{
    /// <summary>TOAST_MS.</summary>
    public const int Dauer = 4000;

    private static CanvasLayer? _ebene;
    private static PanelContainer? _offen;
    private static Godot.Timer? _uhr;

    /// <summary>Gerade gezeigter Hinweis (Proben).</summary>
    public static Control? Offen => GodotObject.IsInstanceValid(_offen) ? _offen : null;

    public static void Zeigen(Node wirt, Palette p, string text, string farbe = "yellow", int dauer = Dauer)
    {
        Schliessen();
        if (wirt.GetTree()?.Root is not { } wurzel)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_ebene))
        {
            _ebene = new CanvasLayer { Layer = 90 };
            wurzel.AddChild(_ebene);
            _uhr = new Godot.Timer { OneShot = true, ProcessMode = Node.ProcessModeEnum.Always };
            _uhr.Timeout += Schliessen;
            _ebene.AddChild(_uhr);
        }
        // ein langer Dateiname darf nach "_" umbrechen (U+200B ohne Breite)
        var l = AppStil.Text(text.Replace("_", "_\u200B", StringComparison.Ordinal), AppStil.Klein, true, AppStil.F(p, "text"));
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.HorizontalAlignment = HorizontalAlignment.Center;
        l.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var kasten = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, AccessibilityName = text };
        kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_hi"), AppStil.F(p, farbe), 1, 18, 18, 10));
        kasten.AddChild(l);
        kasten.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
            {
                kasten.AcceptEvent();
                Schliessen();
            }
        };
        // unten mittig: Anker unten, Breite nach dem Text, hoechstens 560 und 16 Rand je Seite
        var bild = wurzel.GetVisibleRect().Size;
        var hoechstens = Math.Min(bild.X - 32, AppStil.M(560));
        var schrift = l.GetThemeFont("font");
        var breite = Math.Min(hoechstens, schrift.GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X + 36 + 2);
        if (breite < hoechstens)
        {
            l.AutowrapMode = TextServer.AutowrapMode.Off;
        }
        kasten.CustomMinimumSize = new Vector2(breite, 0);
        kasten.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        kasten.GrowHorizontal = Control.GrowDirection.Both;
        kasten.GrowVertical = Control.GrowDirection.Begin;
        kasten.OffsetBottom = -24;
        kasten.OffsetTop = -24;
        kasten.OffsetLeft = -breite / 2;
        kasten.OffsetRight = breite / 2;
        _ebene!.AddChild(kasten);
        _offen = kasten;
        _uhr!.Start(dauer / 1000.0);
    }

    public static void Schliessen()
    {
        _uhr?.Stop();
        if (GodotObject.IsInstanceValid(_offen))
        {
            _offen!.QueueFree();
        }
        _offen = null;
    }
}
