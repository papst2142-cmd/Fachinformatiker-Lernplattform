using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// Eine Zeile der Steuerung, gebaut aus <c>WachtSteuerung.Liste</c>: womit (Maus-Zeichen oder Tastenname), Zeichen der Leiste (leer = keins), was
    /// sie tut, Controller-Knopf (leer = keiner). <c>Aufgabe</c> nur fuer das Umbelegen.
    /// </summary>
    public readonly record struct Zeile(string Tut, Womit Taste, string Feld = "", string Knopf = "", string Aufgabe = "");

    /// <summary>Womit eine Aufgabe ausgeloest wird, wie es zu sehen ist: Maus links/rechts als Zeichnung, sonst der Tastenname.</summary>
    public readonly record struct Womit(string Maus, string Text);

    private Action<string>? _wartet;

    /// <summary>Womit gerade gespielt wird: danach richten sich Spalten, Zeichen und die Knoepfe fuer den Finger.</summary>
    public Func<bool> Finger { get; init; } = () => false;

    public Func<bool> Controller { get; init; } = () => false;

    public void Beginnen(WachtZeichen zeichen, WachtSchrift schrift)
    {
        (_zeichen, _schrift, _flaeche) = (zeichen, schrift, new WachtFlaeche(zeichen));
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
    }

    public void Mass(float f)
    {
        _f = f;
        if (Visible) { _neu?.Invoke(); }
    }

    /// <summary>Nur fuer die Gegenprobe der Knopfprobe: Tafeln und Tasche wie bis Meldung AR-23.</summary>
    public static bool WieMeldung23 { get; set; }

    private bool _veraltet;

    /// <summary>
    /// Der Spieler nimmt ein anderes Geraet: die offene Tafel zeigt dessen Zeichen und Knoepfe (der Finger braucht seine Handlungen in der Tasche).
    /// Neu gebaut wird erst, wenn nichts mehr gedrueckt ist, sonst verschwaende der Knopf unter dem Finger, bevor er loslaesst.
    /// </summary>
    public void GeraetGewechselt() => _veraltet = !WieMeldung23;

    public override void _Process(double delta)
    {
        if (!_veraltet || _wartet is not null || Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsActionPressed("ui_accept")) { return; }
        _veraltet = false;
        if (!Visible || _neu is null) { return; }
        // die Auswahl bleibt, wo sie war
        List<Button> Alle() => [.. FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.FocusMode == FocusModeEnum.All)];
        var (nr, text) = GetViewport().GuiGetFocusOwner() is Button war ? (Alle().IndexOf(war), war.Text) : (-1, "");
        _neu();
        if (nr >= 0 && Alle() is var neu && (nr < neu.Count && neu[nr].Text == text ? neu[nr] : neu.Find(b => b.Text == text)) is { } k) { k.GrabFocus(); }
    }

    public void Schliessen()
    {
        Leeren();
        (Visible, Erster, _neu, _wartet) = (false, null, null, null);
    }

    private void Leeren()
    {
        foreach (var k in GetChildren()) { RemoveChild(k); k.QueueFree(); }
        Erster = null;
        _kaesten.Clear();
        _gehoert.Clear();
        QueueRedraw();
    }

    private int G(float x) => (int)MathF.Round(x * _f);

    private StyleBoxEmpty Kasten(Color farbe, Color rand, float dick, float innenX, float innenY, float rund = 0)
    {
        var rand0 = dick <= 0 ? 0 : Math.Max(1, G(dick));
        return Kasten(new WachtKasten(farbe, rand, rand0, rand0, G(rund), 0), innenX, innenY);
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
    private PanelContainer? _aussen;

    /// <summary>Flaeche der offenen Tafel im Fenster (fuer die Textprobe: sie muss ganz ins Bild passen), null = keine offen.</summary>
    public Rect2? Flaeche => Visible && _aussen is { } a && a.IsInsideTree() ? a.GetGlobalRect() : null;

    private VBoxContainer Rahmen(float rund)
    {
        Leeren();
        Visible = true;
        var schleier = Farbflaeche(new Color(0.015f, 0.02f, 0.03f, 0.55f));
        schleier.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(schleier);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var aussen = new PanelContainer();
        _aussen = aussen;
        aussen.AddThemeStyleboxOverride("panel", Kasten(new Color("0b0f15"), new Color("4a3a22"), 2, 8, 8, rund > 0 ? rund + 8 : 0));
        mitte.AddChild(aussen);
        var innen = new PanelContainer();
        innen.AddThemeStyleboxOverride("panel", Kasten(new Color("121922"), Messing, 2, 56, 40, rund));
        aussen.AddChild(innen);
        var v = Abstand(new VBoxContainer(), "separation", G(18));
        innen.AddChild(v);
        return v;
    }

    private Panel Strich()
    {
        var p = Farbflaeche(new Color("4a3a22"));
        p.CustomMinimumSize = new Vector2(Math.Max(1, G(2)), 0);
        return p;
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
        k.MouseEntered += () => { if (!k.Disabled && k.FocusMode == FocusModeEnum.All) { k.GrabFocus(); } };
        k.Pressed += tun;
        Erster ??= k;
        return k;
    }

    /// <summary>Tastenkappe oder Maus-Zeichen, wie auf der Tafel „Bevor du gehst“ und unter der Leiste.</summary>
    private Control Zeichen(Womit w, float groesse)
    {
        if (w.Maus.Length > 0)
        {
            var h = Abstand(new HBoxContainer(), "separation", G(4));
            h.AddChild(new TextureRect { Texture = _zeichen.Bild(w.Maus, _f * 0.8f), StretchMode = TextureRect.StretchModeEnum.KeepCentered });
            var t = Text(w.Text, _schrift.Text, groesse - 8, Matt);
            t.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            h.AddChild(t);
            return h;
        }
        return Kappe(w.Text, groesse);
    }

    private Label Kappe(string text, float groesse, bool controller = false)
    {
        var taste = Text(text, _schrift.Fett, groesse - 4, controller ? Knochen : new Color("1c1712"));
        var s = Kasten(new WachtKasten(controller ? new Color("232a33") : new Color("f3ead8"), controller ? new Color("4a5562") : new Color("a9977a"), controller ? Math.Max(1, G(1)) : 0, Math.Max(1, G(controller ? 1 : 3)), G(6), G(6)), 10, 2);
        taste.AddThemeStyleboxOverride("normal", s);
        (taste.SizeFlagsVertical, taste.SizeFlagsHorizontal) = (SizeFlags.ShrinkCenter, SizeFlags.ShrinkBegin);
        return taste;
    }

    /// <summary>Spalten Taste | Leiste | was sie tut | Controller (Skizze 02, von Nico angenommen); mit <paramref name="waehlen"/> ist jede Zeile ein Knopf.</summary>
    private GridContainer Steuerung(IEnumerable<Zeile> zeilen, float groesse, bool controller, Action<Zeile>? waehlen = null, string ueber = "")
    {
        var g = Abstand(Abstand(new GridContainer { Columns = controller ? 4 : 3, SizeFlagsHorizontal = SizeFlags.ShrinkCenter }, "h_separation", G(24)), "v_separation", G(8));
        foreach (var kopf in (string[])[.. _kopf.Take(controller ? 4 : 3)])
        {
            g.AddChild(Text(kopf == _kopf[0] && Finger() ? _t("kopf_finger") : kopf, _schrift.Text, groesse - 9, new Color("9a8f7c")));
        }
        foreach (var z in zeilen)
        {
            var warten = z.Aufgabe.Length > 0 && z.Aufgabe == ueber;
            // eigene Zeile, damit die Tastenkappe nur so breit ist wie ihr Name
            var links = new HBoxContainer { CustomMinimumSize = new Vector2(G(130), G(groesse * 1.45f)) };
            links.AddChild(warten ? Text(_t("taste_druecken"), _schrift.Fett, groesse - 4, Gold) : Zeichen(z.Taste, groesse));
            g.AddChild(links);
            var feld = new Control { CustomMinimumSize = new Vector2(G(40), 0) };
            if (z.Feld.Length > 0) { feld = new TextureRect { Texture = _zeichen.Bild(z.Feld, _f * 0.5f), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(G(40), 0) }; }
            g.AddChild(feld);
            if (waehlen is null) { g.AddChild(Text(z.Tut, _schrift.Text, groesse, Knochen)); }
            else
            {
                var k = Knopf(z.Tut, () => waehlen(z), false);
                k.AddThemeFontOverride("font", _schrift.Text);
                k.AddThemeFontSizeOverride("font_size", G(groesse));
                g.AddChild(k);
            }
            if (controller)
            {
                var rechts = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
                if (z.Knopf.Length > 0) { rechts.AddChild(Kappe(z.Knopf, groesse, true)); }
                g.AddChild(rechts);
            }
        }
        return g;
    }

    private Func<string, string> _t = s => s;
    private string[] _kopf = [];

    /// <summary>Texte des Pakets fuer Spaltenkoepfe und Hinweise.</summary>
    public void Texte(Func<string, string> t)
    {
        _t = t;
        _kopf = [t("kopf_taste"), t("kopf_leiste"), t("kopf_tut"), t("kopf_controller")];
    }

    private Label Fuss(string text, float groesse)
    {
        var l = Text(text, _schrift.Text, groesse, Matt);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        return l;
    }

    private void Titel(VBoxContainer v, string titel)
    {
        var t = Text(titel, _schrift.Titel, 48, Knochen);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        v.AddChild(t);
    }

    public void Start(string titel, Func<IReadOnlyList<Zeile>> zeilen, Func<string> fuss, string los, Action tun, (string Text, Action Tun)? raus = null)
    {
        _neu = () =>
        {
            var v = Rahmen(110);
            Titel(v, titel);
            v.AddChild(Steuerung(zeilen(), 27, true));
            v.AddChild(Fuss(fuss(), 19));
            var k = Knopf(los, tun, true);
            k.CustomMinimumSize = new Vector2(G(260), 0);
            v.AddChild(Reihe(k, raus));
            k.GrabFocus();
        };
        _neu();
    }

    public void Pause(string titel, string steuerung, Func<IReadOnlyList<Zeile>> zeilen, Func<string> fuss, Func<(string Text, Action Tun)[]> knoepfe)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var h = Abstand(new HBoxContainer(), "separation", G(48));
            v.AddChild(h);
            var links = Abstand(new VBoxContainer(), "separation", G(16));
            foreach (var (text, tun) in knoepfe()) { links.AddChild(Knopf(text, tun, false)); }
            h.AddChild(links);
            h.AddChild(Strich());
            var rechts = Abstand(new VBoxContainer(), "separation", G(12));
            rechts.AddChild(Text(steuerung, _schrift.Titel, 32, Knochen));
            var g = Steuerung(zeilen(), 23, true);
            g.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            rechts.AddChild(g);
            var f = Fuss(fuss(), 17);
            f.HorizontalAlignment = HorizontalAlignment.Left;
            rechts.AddChild(f);
            h.AddChild(rechts);
            Erster?.GrabFocus();
        };
        _neu();
    }

    /// <summary>
    /// Tasten umbelegen: eine Zeile waehlen, dann die neue Taste oder Maustaste druecken. <paramref name="belegen"/> bekommt Aufgabe und Taste
    /// (Godots Name oder „Maus links/rechts/Mitte“) und baut die Tafel neu, damit sie gleich die neue Belegung zeigt.
    /// </summary>
    public void Belegen(string titel, Func<IReadOnlyList<Zeile>> zeilen, string fuss, Action<string, string> belegen, (string Text, Action Tun) vorgabe, (string Text, Action Tun) zurueck)
    {
        var ueber = "";
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            v.AddChild(Steuerung(zeilen(), 24, false, z =>
            {
                ueber = z.Aufgabe;
                _wartet = womit => { ueber = ""; _wartet = null; belegen(z.Aufgabe, womit); };
                _neu?.Invoke();
            }, ueber));
            v.AddChild(Fuss(fuss, 18));
            var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(48));
            h.AddChild(Knopf(zurueck.Text, () => { _wartet = null; zurueck.Tun(); }, true));
            h.AddChild(Knopf(vorgabe.Text, () => { _wartet = null; ueber = ""; vorgabe.Tun(); }, false));
            v.AddChild(h);
            if (ueber.Length == 0) { Erster?.GrabFocus(); }
        };
        _neu();
    }

    /// <summary>Waehrend auf eine neue Taste gewartet wird, nimmt die Tafel den naechsten Druck selbst (Escape und jeder Knopf des Controllers brechen ab).</summary>
    public override void _Input(InputEvent e)
    {
        if (_wartet is null || !e.IsPressed() || e.IsEcho() || e is InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }) { return; }
        string? womit = e switch
        {
            InputEventKey k when (k.Keycode != Key.None ? k.Keycode : k.PhysicalKeycode) is var c && c != Key.Escape => OS.GetKeycodeString(c),
            InputEventKey => "",
            // der Controller hat hier keine Taste zu vergeben: ohne Abbrechen haenge er in der Zeile fest
            InputEventJoypadButton when !WieMeldung23 => "",
            InputEventMouseButton { ButtonIndex: MouseButton.Left } => "Maus links",
            InputEventMouseButton { ButtonIndex: MouseButton.Right } => "Maus rechts",
            InputEventMouseButton { ButtonIndex: MouseButton.Middle } => "Maus Mitte",
            _ => null,
        };
        if (womit is null) { return; }
        GetViewport().SetInputAsHandled();
        var tun = _wartet;
        _wartet = null;
        tun(womit);
    }

    /// <summary>Wer traegt die Laterne? Zwei Bilder der Figuren (Skizze 01_b), Pfeiltasten, Maus oder Controller waehlen, dann Weiter.</summary>
    public void Figurwahl(string titel, string fuss, (string Name, Texture2D Bild)[] wahl, int vorher, string weiter, Action<int> tun, (string Text, Action Tun)? raus = null)
    {
        var gewaehlt = vorher;
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(64));
            v.AddChild(h);
            for (var i = 0; i < wahl.Length; i++)
            {
                var nr = i;
                var k = new Button { ToggleMode = true, ButtonPressed = i == gewaehlt, MouseDefaultCursorShape = CursorShape.Arrow, CustomMinimumSize = new Vector2(G(340), G(470)) };
                foreach (var (zustand, rand) in new[] { ("normal", "4a3a22"), ("hover", "8a6630"), ("pressed", "f0b04c"), ("focus", "f5c268"), ("hover_pressed", "f0b04c") })
                {
                    k.AddThemeStyleboxOverride(zustand, Kasten(new Color("0e141c"), new Color(rand), zustand is "pressed" or "hover_pressed" ? 4 : 2, 8, 8));
                }
                var innen = Abstand(new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }, "separation", G(4));
                // innerhalb des Rahmens, sonst deckt das Bild dessen obere Kante zu
                innen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, G(4));
                innen.AddChild(new TextureRect { Texture = wahl[i].Bild, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
                var name = Text(wahl[i].Name, _schrift.Titel, 36, i == gewaehlt ? Gold : Knochen);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                innen.AddChild(name);
                k.AddChild(innen);
                k.MouseEntered += () => k.GrabFocus();
                k.Pressed += () => { gewaehlt = nr; _neu?.Invoke(); };
                h.AddChild(k);
                if (i == gewaehlt) { Callable.From(() => { if (IsInstanceValid(k) && k.IsInsideTree() && GetViewport().GuiGetFocusOwner() is null) { k.GrabFocus(); } }).CallDeferred(); }
            }
            var w = Knopf(weiter, () => tun(gewaehlt), true);
            w.CustomMinimumSize = new Vector2(G(260), 0);
            var reihe = Reihe(w, raus);
            v.AddChild(reihe);
            // Godot sucht den Nachbarn nach Abstand und spraenge vom Mann nach rechts auf Weiter: die Reihe steht fest
            var figuren = h.GetChildren().OfType<Button>().ToArray();
            for (var i = 0; i < figuren.Length; i++)
            {
                figuren[i].FocusNeighborLeft = figuren[i].GetPathTo(figuren[Math.Max(0, i - 1)]);
                figuren[i].FocusNeighborRight = figuren[i].GetPathTo(figuren[Math.Min(figuren.Length - 1, i + 1)]);
                figuren[i].FocusNeighborBottom = figuren[i].GetPathTo(w);
            }
            foreach (var unten in reihe.GetChildren().OfType<Button>()) { unten.FocusNeighborTop = unten.GetPathTo(figuren[gewaehlt]); }
            v.AddChild(Fuss(fuss, 18));
        };
        _neu();
    }

    /// <summary>
    /// Der Hauptknopf einer Tafel vor dem Spiel (Weiter, Los) mittig, rechts daneben der Ausgang aus dem Spiel (Weisung ARK-154: vor dem ersten Lauf
    /// gibt es noch keine Pause, darum braucht jede Tafel davor ihren eigenen Weg zurueck zur Arkade-Liste). Ohne <paramref name="raus"/> wie bisher.
    /// </summary>
    private HBoxContainer Reihe(Button haupt, (string Text, Action Tun)? raus)
    {
        var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(32));
        h.AddChild(haupt);
        if (raus is { } r)
        {
            var k = Knopf(r.Text, r.Tun, false);
            k.CustomMinimumSize = new Vector2(G(260), 0);
            h.AddChild(k);
        }
        return h;
    }

    /// <summary>Kleine Tafel mit untereinander stehenden Knoepfen (Weiterspielen, Dungeon waehlen, Neu beginnen).</summary>
    public void Liste(string titel, string text, params (string Text, Action Tun)[] knoepfe)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var t = Text(text, _schrift.Text, 28, Gold);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            v.AddChild(t);
            for (var i = 0; i < knoepfe.Length; i++)
            {
                var k = Knopf(knoepfe[i].Text, knoepfe[i].Tun, i == 0);
                (k.Alignment, k.CustomMinimumSize) = (HorizontalAlignment.Center, new Vector2(G(460), 0));
                v.AddChild(k);
            }
            Erster?.GrabFocus();
        };
        _neu();
    }

    /// <summary>Die dreissig Dungeons in drei Reihen; noch nicht erreichte sind dunkel und lassen sich nicht waehlen.</summary>
    public void Dungeonwahl(string titel, string text, IReadOnlyList<(string Abschnitt, IReadOnlyList<string> Schluessel)> dungeons, Func<string, bool> erreicht, Action<string> waehlen, string zurueck, Action tun)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var t = Text(text, _schrift.Text, 24, Matt);
            (t.HorizontalAlignment, t.AutowrapMode, t.CustomMinimumSize) = (HorizontalAlignment.Center, TextServer.AutowrapMode.WordSmart, new Vector2(G(820), 0));
            v.AddChild(t);
            foreach (var (abschnitt, schluessel) in dungeons)
            {
                v.AddChild(Text(abschnitt, _schrift.Titel, 28, schluessel.Any(erreicht) ? Knochen : Matt));
                var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(12));
                for (var i = 0; i < schluessel.Count; i++)
                {
                    var wahl = schluessel[i];
                    var da = erreicht(wahl);
                    var k = Knopf((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), () => waehlen(wahl), false);
                    (k.Alignment, k.CustomMinimumSize, k.Disabled) = (HorizontalAlignment.Center, new Vector2(G(72), G(60)), !da);
                    k.AddThemeColorOverride("font_disabled_color", new Color(Matt, 0.35f));
                    k.AddThemeStyleboxOverride("disabled", Kasten(new Color(0, 0, 0, 0), Messing, 0, 0, 6));
                    if (da) { k.AddThemeStyleboxOverride("focus", Kasten(new Color(0, 0, 0, 0), Gold, 2, 0, 6)); }
                    else { k.FocusMode = FocusModeEnum.None; if (Erster == k) { Erster = null; } }
                    h.AddChild(k);
                }
                v.AddChild(h);
            }
            var z = Knopf(zurueck, tun, true);
            z.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            v.AddChild(z);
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
