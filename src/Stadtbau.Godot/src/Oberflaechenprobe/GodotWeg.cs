using Godot;
using Lernplattform.Core.Design;
using Stadtbau.GodotWerkzeug.Flaeche;
using E = Stadtbau.GodotWerkzeug.Oberflaechenprobe.Echt;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Weg "godot": dieselben Karten mit denselben Namen wie im eigenen Baukasten (<see cref="E.StackPanel"/>, <see cref="E.Button"/>,
/// <see cref="E.TextBlock"/>, <see cref="E.Border"/>, <see cref="E.Grid"/>, <see cref="E.ScrollViewer"/>, <see cref="E.TextBox"/>),
/// darunter echte Godot-Controls. Kein eigenes Anordnen, kein eigenes Zeichnen, kein eigenes Textfeld: Godot ordnet (Container),
/// zeichnet (Theme, StyleBox, Schrift) und nimmt Eingaben (LineEdit, Bildschirmtastatur). Skalierung ueber Godots
/// <c>content_scale_factor</c>, Farben aus derselben Farbwelt des Core, Schriften dieselben Dateien wie im Werkzeug.
/// </summary>
internal sealed class GodotWeg : IWeg
{
    private E.ScrollViewer _rollen = null!;
    private Node _wirt = null!;
    private ConfirmationDialog? _dialog;
    private ColorRect? _dunkel;
    private Theme _thema = null!;

    public void Bauen(Node wirt, IReadOnlyList<QuestKarten.Karte> karten, double skala, bool dunkel)
    {
        _wirt = wirt;
        var palette = Farbwelt.Berechne(dunkel ? Farbwelt.Dunkel : Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        E.Farben.Palette = palette;
        wirt.GetWindow().ContentScaleFactor = (float)skala;
        var schriften = new Schriften();
        _thema = E.Thema.Bauen(schriften, palette, (float)skala);
        var wurzel = new PanelContainer { Theme = _thema };
        wurzel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        wurzel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = E.Farben.Von("bg") });
        var liste = new E.StackPanel { Spacing = 4 };
        foreach (var k in karten)
        {
            liste.Children.Add(Zeile(k));
        }
        _rollen = new E.ScrollViewer { Content = new E.Border { Padding = 12, Child = liste } };
        wurzel.AddChild(_rollen);
        wirt.AddChild(wurzel);
    }

    private static Control Zeile(QuestKarten.Karte q)
    {
        var t = new E.TextBlock(q.Titel, "Klein", fett: true);
        var u = new E.TextBlock(q.Unter, "Klein", farbe: "muted");
        var k = new E.Button { Content = new E.StackPanel { Spacing = 2, Children = { t, u } }, Padding = (8, 6), Flaeche = "card" };
        k.Vorlese(q.Titel + ". " + q.Unter);
        var farbe = q.Marke switch { "ae" => "accent", "dpa" => "purple", "dv" => "green", _ => "cyan" };
        var marke = new E.Border
        {
            Child = new E.TextBlock(q.Marke.ToUpperInvariant(), "Klein", fett: true, farbe: farbe, umbruch: false),
            Ecken = 8,
            Padding = 0,
            Rand = farbe,
            Flaeche = "card_alt",
        };
        marke.InnenAbstand(8, 2);
        marke.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return new E.Grid { ColumnSpacing = 6, Children = { k, marke } };
    }

    public double SichtHoehe => _rollen.Size.Y * _rollen.GetWindow().ContentScaleFactor;

    public double GesamtHoehe => _rollen.GetVScrollBar().MaxValue * _rollen.GetWindow().ContentScaleFactor;

    public void Rollen(double y) => _rollen.ScrollVertical = (int)Math.Round(y / _rollen.GetWindow().ContentScaleFactor);

    /// <summary>
    /// Fenster wie <c>Dialog.Zeigen</c> des Werkzeugs, gebaut aus Godots <c>ConfirmationDialog</c> (Enter, Escape, Fokus fertig):
    /// ohne Godot-Titelleiste (Titel 18 fett links im Inhalt wie das Werkzeug), Karte card mit Rand border, Ecken 12, Innenabstand 12,
    /// hoechstens 560 breit mit 16 Rand; Abstand 10; Knoepfe rechts, der erste ("Übernehmen") betont mit Verlauf primary, je
    /// 8 Abstand rechts und unten, Hoehe 36, Ecken 10, Innenabstand 12/4, Text 14 halbfett; dahinter die Seite 60 % abgedunkelt.
    /// Godot ordnet die Knoepfe sonst mittig und je System (Linux: Abbrechen zuerst): hier mit Godots Knoten-Mitteln wie im Werkzeug.
    /// </summary>
    public void DialogOeffnen()
    {
        var p = E.Farben.Palette;
        _dunkel = new ColorRect { Color = new Color(0, 0, 0, 0x99 / 255f), MouseFilter = Control.MouseFilterEnum.Stop };
        _dunkel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ((Control)_rollen.GetParent()).AddChild(_dunkel);
        var feld = new E.TextBox { Text = "Neue Quest", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 32) };
        var titel = new E.TextBlock("Quest umbenennen", "Gross", fett: true, umbruch: false);
        // Abstand Feld -> Knoepfe im Werkzeug 18 (10 Abstand + 8 Rand der Knopfreihe); Godot setzt selbst 9 vor die Knopfreihe
        var feldRand = new MarginContainer();
        feldRand.AddThemeConstantOverride("margin_bottom", 18 - 9 + 1);   // EE-W3: gemessen (Knopfreihe sonst hoeher als im Werkzeug)
        feldRand.AddChild(feld);
        var inhalt = new E.StackPanel { Spacing = 10, Children = { titel, feldRand } };
        _dialog = new ConfirmationDialog
        {
            Title = "Quest umbenennen",
            Borderless = true,
            OkButtonText = "Übernehmen",
            CancelButtonText = "Abbrechen",
            Theme = _thema,
            TransparentBg = true,
        };
        var karte = new StyleBoxFlat { BgColor = E.Farben.Von("card"), BorderColor = E.Farben.Von("border") };
        karte.SetBorderWidthAll(1);
        karte.SetCornerRadiusAll(12);
        karte.SetContentMarginAll(12 + 1);
        // EE-W3 F3: rechts wie Dialog.Zeigen zusaetzlich RandFuerLeiste (12) fuer die Scrollleiste (Feld und Knoepfe enden dort)
        karte.ContentMarginRight = 12 + 1 + 12;
        karte.ContentMarginBottom = 12 + 1 + 8;   // Knopfreihe des Werkzeugs: 8 Abstand unter den Knoepfen
        _dialog.AddThemeStyleboxOverride("panel", karte);
        _dialog.AddThemeConstantOverride("buttons_separation", 8);
        _dialog.AddThemeConstantOverride("buttons_min_height", 36);   // Godot setzt die Knopfhoehe ueber diese Konstante
        _dialog.AddChild(inhalt);
        _dialog.RegisterTextEnter(feld);
        var ok = _dialog.GetOkButton();
        var abbrechen = _dialog.GetCancelButton();
        Knopf(ok, betont: true, p);
        Knopf(abbrechen, betont: false, p);
        // Reihe wie das Werkzeug: rechtsbuendig, erster Knopf betont vorn, 8 Abstand rechts vom letzten Knopf
        var reihe = ok.GetParent();
        reihe.MoveChild(ok, reihe.GetChildCount() - 1);
        reihe.MoveChild(abbrechen, reihe.GetChildCount() - 1);
        foreach (var kind in reihe.GetChildren())
        {
            if (kind is Control c and not Button)
            {
                c.SizeFlagsHorizontal = c.GetIndex() == 0 ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill;
                c.CustomMinimumSize = Vector2.Zero;
            }
        }
        var rand = new Control { CustomMinimumSize = new Vector2(4, 0) };   // EE-W3: mit Abstand 8 endet der letzte Knopf 12 vor dem Rand wie im Werkzeug
        reihe.AddChild(rand);
        _wirt.AddChild(_dialog);
        var fenster = _rollen.GetWindow();
        var breite = (int)Math.Min(560, fenster.GetVisibleRect().Size.X - 32);
        _dialog.PopupCentered(new Vector2I(breite, 0));
        // Am Tablet (Finger) setzt das Werkzeug den Cursor nicht ins Feld (sonst verdeckt die Bildschirmtastatur die Frage)
        if (!Stadtbau.Bausteine.Schrift.Finger)
        {
            feld.GrabFocus();
            feld.SelectAll();
            // EE-W3 F3: Schreibmarke wie die TextBox des Werkzeugs nach SelectAll am Ende (Godot laesst sie sonst vorn)
            feld.CaretColumn = feld.Text.Length;
        }
    }

    private static void Knopf(Button k, bool betont, Palette p)
    {
        k.CustomMinimumSize = new Vector2(0, 36);
        k.AddThemeFontOverride("font", E.Thema.Schrift(E.Thema.Halbfett, E.Thema.Groessen["Normal"]));
        k.AddThemeFontSizeOverride("font_size", E.Thema.Groessen["Normal"]);
        var s = new StyleBoxFlat { BgColor = betont ? Colors.Transparent : E.Farben.Von("card_alt"), BorderColor = E.Farben.Von("border_hi") };
        s.SetBorderWidthAll(betont ? 0 : 1);
        s.SetCornerRadiusAll(10);
        s.ContentMarginLeft = s.ContentMarginRight = 12 + (betont ? 0 : 1);
        s.ContentMarginTop = s.ContentMarginBottom = 4 + (betont ? 0 : 1);
        var fokus = (StyleBoxFlat)s.Duplicate();
        fokus.BorderColor = E.Farben.Von("focus");
        fokus.SetBorderWidthAll(2);
        fokus.DrawCenter = false;
        foreach (var n in (string[])["normal", "hover", "pressed", "hover_pressed"])
        {
            k.AddThemeStyleboxOverride(n, s);
        }
        k.AddThemeStyleboxOverride("focus", fokus);
        var schrift = E.Farben.Von(betont ? "on_accent" : "text");
        foreach (var n in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            k.AddThemeColorOverride(n, schrift);
        }
        if (betont)
        {
            var verlauf = new E.Verlauf(p.Verlaeufe["primary"], 10);
            k.AddChild(verlauf);
            verlauf.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            verlauf.ShowBehindParent = true;
        }
    }

    /// <summary>
    /// EE-W5 Punkt 2: Godots Fenster ruecken nicht von selbst vor die Bildschirmtastatur (Godot zeichnet auf Android ueber den
    /// ganzen Bildschirm, die Tastatur liegt darueber): verdeckt sie den Dialog, steht er mittig im freien Teil darueber.
    /// </summary>
    public void Tastatur(int hoehe)
    {
        if (_dialog is null || hoehe <= 0)
        {
            return;
        }
        var frei = _rollen.GetWindow().GetVisibleRect().Size.Y - hoehe / _rollen.GetViewport().GetFinalTransform().Scale.Y;
        if (_dialog.Position.Y + _dialog.Size.Y > frei)
        {
            _dialog.Position = new Vector2I(_dialog.Position.X, (int)Math.Max(0, (frei - _dialog.Size.Y) / 2));
        }
    }

    public void DialogSchliessen()
    {
        _dialog?.Hide();
        _dialog?.QueueFree();
        _dialog = null;
        _dunkel?.QueueFree();
        _dunkel = null;
    }
}
