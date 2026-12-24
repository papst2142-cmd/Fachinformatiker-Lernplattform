using System;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Tafel ueber dem Spiel (Beginn, Pause, Ende): Titel, Text und Knoepfe, bedienbar mit Finger, Maus, Tastatur und Controller.</summary>
public sealed partial class RpgTafel : Control
{
    private readonly Font _normal, _fett;

    public RpgTafel(Font normal, Font fett)
    {
        (_normal, _fett) = (normal, fett);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
    }

    public void Zeigen(string titel, string text, string klein, params (string Text, Action Tun)[] knoepfe)
    {
        Leeren();
        var s = GetViewportRect().Size.Y / 720f;
        var dunkel = new ColorRect { Color = new Color(0.02f, 0.015f, 0.04f, 0.66f), MouseFilter = MouseFilterEnum.Ignore };
        dunkel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dunkel);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var rahmen = new PanelContainer();
        var kasten = Flaeche(new Color(0.10f, 0.08f, 0.14f, 0.94f), new Color(0.62f, 0.50f, 0.30f), 14, s);
        kasten.SetContentMarginAll(30 * s);
        rahmen.AddThemeStyleboxOverride("panel", kasten);
        mitte.AddChild(rahmen);
        var spalte = new VBoxContainer { CustomMinimumSize = new Vector2(740 * s, 0) };
        spalte.AddThemeConstantOverride("separation", (int)(14 * s));
        rahmen.AddChild(spalte);
        spalte.AddChild(Zeile(titel, _fett, 40, new Color(0.96f, 0.78f, 0.42f), s));
        if (text.Length > 0) { spalte.AddChild(Zeile(text, _normal, 20, new Color(1f, 0.95f, 0.85f), s)); }
        if (klein.Length > 0) { spalte.AddChild(Zeile(klein, _normal, 17, new Color(0.72f, 0.78f, 0.88f), s)); }
        spalte.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6 * s) });
        Button? erster = null;
        foreach (var (t, tun) in knoepfe)
        {
            var k = new Button { Text = t, CustomMinimumSize = new Vector2(0, 52 * s) };
            k.AddThemeFontOverride("font", _normal);
            k.AddThemeFontSizeOverride("font_size", (int)(20 * s));
            foreach (var f in new[] { "font_color", "font_focus_color", "font_hover_color", "font_pressed_color" }) { k.AddThemeColorOverride(f, new Color(1f, 0.96f, 0.88f)); }
            k.AddThemeStyleboxOverride("normal", Flaeche(new Color(0.20f, 0.16f, 0.26f), new Color(0.42f, 0.35f, 0.30f), 10, s));
            k.AddThemeStyleboxOverride("hover", Flaeche(new Color(0.28f, 0.22f, 0.34f), new Color(0.80f, 0.66f, 0.40f), 10, s));
            k.AddThemeStyleboxOverride("pressed", Flaeche(new Color(0.36f, 0.27f, 0.24f), new Color(0.96f, 0.78f, 0.42f), 10, s));
            k.AddThemeStyleboxOverride("focus", Flaeche(new Color(0, 0, 0, 0), new Color(0.96f, 0.78f, 0.42f), 10, s, 3));
            // erst nach dem laufenden Ereignis, die Tafel raeumt sich dabei selbst ab
            k.Pressed += () => Callable.From(tun).CallDeferred();
            spalte.AddChild(k);
            erster ??= k;
        }
        Visible = true;
        erster?.GrabFocus();
    }

    /// <summary>Godots „ui_accept“ kennt keinen Controller-Knopf: A (Aufgabe „Handeln“) drueckt den gewaehlten Knopf.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (Visible && !e.IsEcho() && e.IsActionPressed(ArkadeBelegung.Handeln) && GetViewport().GuiGetFocusOwner() is Button b && IsAncestorOf(b))
        {
            b.EmitSignal(BaseButton.SignalName.Pressed);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Mitte des ersten Knopfs (fuer die Eingabeprobe).</summary>
    public Vector2? ErsterKnopf => GetViewport().GuiGetFocusOwner() is Button b && IsAncestorOf(b) ? b.GetGlobalRect().GetCenter() : null;

    public void Schliessen()
    {
        Visible = false;
        Leeren();
    }

    private void Leeren()
    {
        foreach (var k in GetChildren()) { RemoveChild(k); k.QueueFree(); }
    }

    private static Label Zeile(string text, Font schrift, int groesse, Color farbe, float s)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontOverride("font", schrift);
        l.AddThemeFontSizeOverride("font_size", (int)(groesse * s));
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }

    private static StyleBoxFlat Flaeche(Color f, Color rand, int rund, float s, int dick = 2)
    {
        var b = new StyleBoxFlat { BgColor = f, BorderColor = rand };
        b.SetCornerRadiusAll((int)(rund * s));
        b.SetBorderWidthAll(Math.Max(1, (int)(dick * s)));
        return b;
    }
}
