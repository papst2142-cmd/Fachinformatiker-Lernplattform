using System;
using System.Collections.Generic;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Tafeln der Laternenwacht aus Godots Bedienelementen: die eine am Start, die Pause mit der Steuerung und das Ende einer Runde (Skizze 09).</summary>
public sealed partial class WachtTafel : Control
{
    private static readonly Color Knochen = new("ece0c8"), Matt = new("cfc4ae"), Gold = new("f0b04c"), Messing = new("8a6630"), Tinte = new("1c1208");

    private WachtZeichen _zeichen = null!;
    private WachtSchrift _schrift = null!;
    private Action? _neu;
    private float _f = 1;

    /// <summary>Knopf, der zuerst gewaehlt ist.</summary>
    public Button? Erster { get; private set; }

    /// <summary>Eine Zeile der Steuerung: Bild oder Tasten oder Worte, dann was sie tut.</summary>
    public readonly record struct Zeile(string Tut, string Bild = "", string Wort = "", params string[] Tasten);

    public void Beginnen(WachtZeichen zeichen, WachtSchrift schrift)
    {
        (_zeichen, _schrift) = (zeichen, schrift);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
    }

    public void Mass(float f)
    {
        _f = f;
        if (Visible) { _neu?.Invoke(); }
    }

    public void Schliessen()
    {
        Leeren();
        (Visible, Erster, _neu) = (false, null, null);
    }

    private void Leeren()
    {
        foreach (var k in GetChildren()) { RemoveChild(k); k.QueueFree(); }
        Erster = null;
    }

    private int G(float x) => (int)MathF.Round(x * _f);

    private StyleBoxFlat Kasten(Color farbe, Color rand, float dick, float innenX, float innenY, float rund = 0)
    {
        var s = new StyleBoxFlat { BgColor = farbe, BorderColor = rand, ContentMarginLeft = G(innenX), ContentMarginRight = G(innenX), ContentMarginTop = G(innenY), ContentMarginBottom = G(innenY), AntiAliasing = rund > 0 };
        s.SetBorderWidthAll(dick <= 0 ? 0 : Math.Max(1, G(dick)));
        (s.CornerRadiusTopLeft, s.CornerRadiusTopRight) = (G(rund), G(rund));
        return s;
    }

    private Label Text(string text, Font schrift, float groesse, Color farbe)
    {
        var l = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontOverride("font", schrift);
        l.AddThemeFontSizeOverride("font_size", Math.Max(9, G(groesse)));
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }

    private static T Abstand<T>(T k, string name, int wert) where T : Control { k.AddThemeConstantOverride(name, wert); return k; }

    /// <summary>Dunkler Grund ueber dem Spiel und darauf der Kasten mit doppeltem Rand.</summary>
    private VBoxContainer Rahmen(float rund)
    {
        Leeren();
        Visible = true;
        var schleier = new ColorRect { Color = new Color(0.015f, 0.02f, 0.03f, 0.55f), MouseFilter = MouseFilterEnum.Ignore };
        schleier.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(schleier);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var aussen = new PanelContainer();
        aussen.AddThemeStyleboxOverride("panel", Kasten(new Color("0b0f15"), new Color("4a3a22"), 2, 8, 8, rund > 0 ? rund + 8 : 0));
        mitte.AddChild(aussen);
        var innen = new PanelContainer();
        innen.AddThemeStyleboxOverride("panel", Kasten(new Color("121922"), Messing, 2, 56, 40, rund));
        aussen.AddChild(innen);
        var v = Abstand(new VBoxContainer(), "separation", G(18));
        innen.AddChild(v);
        return v;
    }

    private Button Knopf(string text, Action tun, bool gold)
    {
        var k = new Button { Text = text, Alignment = gold ? HorizontalAlignment.Center : HorizontalAlignment.Left, MouseDefaultCursorShape = CursorShape.Arrow };
        k.AddThemeFontOverride("font", _schrift.Titel);
        k.AddThemeFontSizeOverride("font_size", G(gold ? 36 : 38));
        var leer = Kasten(new Color(0, 0, 0, 0), Messing, 0, 0, 6);
        foreach (var (zustand, farbe) in new[] { ("normal", "dc9f3c"), ("hover", "f5c268"), ("pressed", "c98a2c"), ("focus", "f5c268") })
        {
            var focus = zustand == "focus";
            k.AddThemeStyleboxOverride(zustand, !gold ? leer : focus ? Kasten(new Color(0, 0, 0, 0), Knochen, 3, 60, 12) : Kasten(new Color(farbe), Messing, 0, 60, 12));
        }
        foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) { k.AddThemeColorOverride(n, gold ? Tinte : n == "font_color" ? Matt : Gold); }
        // die Maus waehlt mit aus, sonst leuchten zwei Eintraege zugleich
        k.MouseEntered += () => k.GrabFocus();
        k.Pressed += tun;
        Erster ??= k;
        return k;
    }

    private GridContainer Steuerung(IEnumerable<Zeile> zeilen, float groesse, bool mittig)
    {
        var g = Abstand(Abstand(new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ShrinkCenter }, "h_separation", G(28)), "v_separation", G(12));
        foreach (var z in zeilen)
        {
            var links = Abstand(new HBoxContainer { Alignment = mittig ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin }, "separation", G(6));
            if (z.Bild.Length > 0) { links.AddChild(new TextureRect { Texture = _zeichen.Bild(z.Bild, _f * 0.9f), StretchMode = TextureRect.StretchModeEnum.KeepCentered }); }
            if (z.Wort.Length > 0) { links.AddChild(Text(z.Wort, _schrift.Text, groesse, Knochen)); }
            foreach (var t in z.Tasten)
            {
                var taste = Text(t, _schrift.Fett, groesse - 2, new Color("1c1712"));
                var s = Kasten(new Color("f3ead8"), new Color("a9977a"), 0, 12, 3);
                s.SetCornerRadiusAll(G(6));
                s.BorderWidthBottom = Math.Max(1, G(3));
                taste.AddThemeStyleboxOverride("normal", s);
                taste.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                links.AddChild(taste);
            }
            g.AddChild(links);
            g.AddChild(Text(z.Tut, _schrift.Text, groesse, Knochen));
        }
        return g;
    }

    private void Titel(VBoxContainer v, string titel)
    {
        var t = Text(titel, _schrift.Titel, 48, Knochen);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        v.AddChild(t);
    }

    public void Start(string titel, IReadOnlyList<Zeile> zeilen, string los, Action tun)
    {
        _neu = () =>
        {
            var v = Rahmen(110);
            Titel(v, titel);
            v.AddChild(Steuerung(zeilen, 27, true));
            v.AddChild(new Control { CustomMinimumSize = new Vector2(0, G(4)) });
            var k = Knopf(los, tun, true);
            k.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            k.CustomMinimumSize = new Vector2(G(260), 0);
            v.AddChild(k);
            k.GrabFocus();
        };
        _neu();
    }

    public void Pause(string titel, string steuerung, IReadOnlyList<Zeile> zeilen, params (string Text, Action Tun)[] knoepfe)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var h = Abstand(new HBoxContainer(), "separation", G(48));
            v.AddChild(h);
            var links = Abstand(new VBoxContainer(), "separation", G(16));
            foreach (var (text, tun) in knoepfe) { links.AddChild(Knopf(text, tun, false)); }
            h.AddChild(links);
            h.AddChild(new ColorRect { Color = new Color("4a3a22"), CustomMinimumSize = new Vector2(Math.Max(1, G(2)), 0) });
            var rechts = Abstand(new VBoxContainer(), "separation", G(16));
            rechts.AddChild(Text(steuerung, _schrift.Titel, 32, Knochen));
            var g = Steuerung(zeilen, 25, false);
            g.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            rechts.AddChild(g);
            h.AddChild(rechts);
            Erster?.GrabFocus();
        };
        _neu();
    }

    public void Ende(string titel, string text, params (string Text, Action Tun)[] knoepfe)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var t = Text(text, _schrift.Text, 30, Matt);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            v.AddChild(t);
            v.AddChild(new Control { CustomMinimumSize = new Vector2(0, G(6)) });
            var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(48));
            for (var i = 0; i < knoepfe.Length; i++) { h.AddChild(Knopf(knoepfe[i].Text, knoepfe[i].Tun, i == 0)); }
            v.AddChild(h);
            Erster?.GrabFocus();
        };
        _neu();
    }
}
