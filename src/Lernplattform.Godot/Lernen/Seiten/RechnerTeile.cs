using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Rechner;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (GU 69, Weisung GU-45cm): Bausteine der Rechner-Seite wie Views/RechnerTeile.cs und RechnerSeite.cs der App, mit Godot-Bausteinen
/// (LineEdit, RichTextLabel mit Auswahl, ScrollContainer, Container). Gerechnet wird im Core; hier wird nur angezeigt.
/// </summary>
internal static class RechnerTeile
{
    /// <summary>Festbreitenschrift der Ergebniskaesten (JetBrains Mono 2.304, dieselbe Datei wie die App, Assets/Fonts).</summary>
    public static Font Festbreite => _fest ??= LadenFest();

    private static Font? _fest;

    private static Font LadenFest()
    {
        var f = GD.Load<FontFile>("res://schrift/JetBrainsMono-Regular.ttf");
        f.Antialiasing = TextServer.FontAntialiasing.Gray;
        f.Hinting = TextServer.Hinting.Light;
        return f;
    }

    /// <summary>Breite eines Zeichens ("0", wie box_chars in Python) bei dieser Groesse.</summary>
    public static float Zeichenbreite(int groesse) => Festbreite.GetStringSize("0000000000", HorizontalAlignment.Left, -1, groesse).X / 10f;

    /// <summary>Feste Breite bei Stufe Normal, waechst mit der Schrift (Schrift.Breite der App: basis x Normal / 14).</summary>
    public static int Breite(int basis) => (int)Math.Round(basis * AppStil.G(AppStil.Normal) / (double)AppStil.Normal);

    /// <summary>
    /// Eingabefeld der Rechner (RechnerTeile.Feld der App): Fluent-TextBox wie <see cref="LernTeile.Feld"/> (card_alt, Rand 1, Ecken 4,
    /// Hoehe 32, Normal), Text vorbelegt; mit <paramref name="breite"/> fest breit (waechst mit der Schrift), sonst ganze Breite.
    /// Zahlenfelder am Handy mit Zifferntastatur (VirtualKeyboardType).
    /// </summary>
    public static LineEdit Feld(Palette p, string wert, string name, bool zahl = false, int breite = 0)
    {
        var feld = LernTeile.Feld(p, "", 0, int.MaxValue);
        feld.Text = wert;
        feld.AccessibilityName = name;
        feld.PlaceholderText = "";
        if (zahl)
        {
            feld.VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.NumberDecimal;
        }
        void Fest()
        {
            feld.CustomMinimumSize = new Vector2(breite > 0 ? Breite(breite) : 0, 32);
        }
        feld.TextChanged += _ => Fest();
        Fest();
        feld.SizeFlagsHorizontal = breite > 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill;
        return feld;
    }

    /// <summary>Kleine Beschriftung ueber oder neben einem Feld (Klein, text_dim).</summary>
    public static Label Beschriftung(string text, Palette p) => AppStil.Text(text, AppStil.Klein, false, AppStil.F(p, "text_dim"));

    /// <summary>Unterschrift einer Karte (Winzig, muted), spaeter aenderbar (set_subtitle).</summary>
    public static Label Unterschrift(string text, Palette p) => AppStil.Text(text, AppStil.Winzig, false, AppStil.F(p, "muted"));

    /// <summary>
    /// Karte mit Kopf wie RechnerTeile.Karte der App (Schrift.KartenKopf: Strich 4x14 in der Farbe, TITEL Winzig fett in der Farbe,
    /// Unterschrift daneben rechts; ab Schriftfaktor 1,3 untereinander), Abstand 12 zum Inhalt.
    /// </summary>
    public static PanelContainer Karte(Palette p, string titel, string farbe, Label unter, Control inhalt)
    {
        var kopf = new HFlowContainer();
        kopf.AddThemeConstantOverride("h_separation", 8);
        kopf.AddThemeConstantOverride("v_separation", 2);
        var strich = new Panel { CustomMinimumSize = new Vector2(4, 14), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var s = new StyleBoxFlat { BgColor = AppStil.F(p, farbe) };
        s.SetCornerRadiusAll(2);
        strich.AddThemeStyleboxOverride("panel", s);
        var titelText = AppStil.Zeile(Beschriftungen.Gross(titel), AppStil.Winzig, true, AppStil.F(p, farbe));
        var links = new HBoxContainer();
        links.AddThemeConstantOverride("separation", 8);
        links.AddChild(strich);
        links.AddChild(titelText);
        kopf.AddChild(links);
        unter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        unter.HorizontalAlignment = AppStil.Faktor >= 1.3 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        kopf.AddChild(unter);
        var stapel = AppStil.Stapel(12);
        stapel.AddChild(kopf);
        stapel.AddChild(inhalt);
        return AppStil.Karte(stapel, p);
    }

    /// <summary>Knopf der Rechner (RechnerSeite.Knopf der App): betont, links, Rand 8 rechts und unten wie Schrift.Knopf.</summary>
    public static Control Knopf(Palette p, string text, Action klick, bool betont = true) => Rand(KnopfNackt(p, text, klick, betont));

    /// <summary>Knopf ohne Rand (fuer Zeilen, die selbst Abstand halten).</summary>
    public static Button KnopfNackt(Palette p, string text, Action klick, bool betont = true)
    {
        var k = LernTeile.Knopf(text, betont, p);
        k.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        k.Pressed += klick;
        return k;
    }

    /// <summary>Rand 8 unten (Schrift.Knopf der App), links ausgerichtet.</summary>
    public static MarginContainer Rand(Control kind)
    {
        var r = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        r.AddThemeConstantOverride("margin_bottom", 8);
        r.AddChild(kind);
        return r;
    }

    /// <summary>Feldzeilen untereinander (RechnerSeite.Felder: Abstand 8, je Zeile hoechstens 420 breit).</summary>
    public static VBoxContainer Felder(params FeldZeile[] zeilen)
    {
        var s = AppStil.Stapel(8);
        foreach (var z in zeilen)
        {
            z.Hoechst = 420;
            s.AddChild(z);
        }
        return s;
    }

    /// <summary>Feld mit Beschriftung daneben (oder darueber, wenn es nicht passt).</summary>
    public static FeldZeile Zeile(Palette p, string beschriftung, Control feld) => new(Beschriftung(beschriftung, p), feld);

    /// <summary>Eingabetaste rechnet (RechnerSeite.EnterRechnet der App).</summary>
    public static void EnterRechnet(Action rechnen, params LineEdit[] felder)
    {
        foreach (var feld in felder)
        {
            feld.TextSubmitted += _ => rechnen();
        }
    }

    /// <summary>Abstand oben (Margin der App).</summary>
    public static MarginContainer Oben(Control kind, int oben)
    {
        var r = new MarginContainer();
        r.AddThemeConstantOverride("margin_top", oben);
        r.AddChild(kind);
        return r;
    }
}

/// <summary>
/// Beschriftung und Feld in einer Zeile (FeldZeile der App), solange beides nebeneinander passt (Abstand 12), sonst die Beschriftung
/// ueber dem Feld (Abstand 6). Das Feld steht nebeneinander rechts; es wird nie breiter als die Zeile (FW9).
/// <see cref="Hoechst"/>: Hoechstbreite bei Stufe Normal (waechst mit der Schrift, HoechstBreite der App), links buendig.
/// </summary>
internal sealed partial class FeldZeile : Container
{
    private const float Abstand = 12;
    private const float Untereinander = 6;

    public FeldZeile(Label beschriftung, Control feld)
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        beschriftung.AutowrapMode = TextServer.AutowrapMode.Off;
        AddChild(beschriftung);
        AddChild(feld);
    }

    /// <summary>Hoechstbreite bei Stufe Normal (0 = keine).</summary>
    public int Hoechst { get; set; }

    private Label Beschriftung => (Label)GetChild(0);

    private Control Feld => (Control)GetChild(1);

    private float Breite => Hoechst > 0 ? Mathf.Min(Size.X, RechnerTeile.Breite(Hoechst)) : Size.X;

    // Breite der Beschriftung ohne Umbruch (Measure mit unendlicher Breite in der App): untereinander bricht sie um, ihre Mindestbreite
    // waere dann 0 und die naechste Rechnung saehe faelschlich Platz fuer nebeneinander (Hin und Her)
    private bool Nebeneinander(float breite) =>
        Natuerlich(Beschriftung) + Abstand + FeldGroesse(breite).X <= breite;

    private static float Natuerlich(Label l) => l.AutowrapMode == TextServer.AutowrapMode.Off ? l.GetCombinedMinimumSize().X
        : Mathf.Ceil(l.GetThemeFont("font").GetMultilineStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X) + 1;

    /// <summary>
    /// Wunschgroesse des Felds bei <paramref name="breite"/> wie Measure der App: ein umbrechender Text (Label mit Autowrap, z. B. ein fester
    /// Wert einer Tabellenzeile) ist so breit wie sein Text, hoechstens <paramref name="breite"/>, und so hoch wie umbrochen; Godots
    /// Mindestbreite eines solchen Labels waere 0 (der Text stuende sonst Zeichen fuer Zeichen untereinander).
    /// </summary>
    private Vector2 FeldGroesse(float breite)
    {
        if (Feld is not Label { AutowrapMode: not TextServer.AutowrapMode.Off } l)
        {
            return Feld.GetCombinedMinimumSize();
        }
        var schrift = l.GetThemeFont("font");
        var groesse = l.GetThemeFontSize("font_size");
        var natuerlich = Natuerlich(l);
        var b = Mathf.Min(natuerlich, Mathf.Max(1, breite));
        var hoehe = schrift.GetMultilineStringSize(l.Text, HorizontalAlignment.Left, b, groesse, -1,
            TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Mandatory).Y;
        return new Vector2(b, hoehe);
    }

    public override Vector2 _GetMinimumSize()
    {
        var feld = FeldGroesse(Breite);
        var titel = Beschriftung.GetCombinedMinimumSize();
        if (Size.X <= 0 || Nebeneinander(Breite))
        {
            return new Vector2(0, Mathf.Max(titel.Y, feld.Y));
        }
        // untereinander bricht die Beschriftung um (Hoehe bei dieser Breite)
        return new Vector2(0, HoeheUmbrochen(Breite) + Untereinander + feld.Y);
    }

    private float HoeheUmbrochen(float breite)
    {
        var b = Beschriftung;
        var schrift = b.GetThemeFont("font");
        var groesse = b.GetThemeFontSize("font_size");
        return schrift.GetMultilineStringSize(b.Text, HorizontalAlignment.Left, Mathf.Max(1, breite), groesse,
            -1, TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Mandatory).Y;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
            return;
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var breite = Breite;
        var feld = FeldGroesse(breite);
        var feldBreite = Feld.SizeFlagsHorizontal.HasFlag(SizeFlags.Expand) ? breite : Mathf.Min(feld.X, breite);
        if (Nebeneinander(breite))
        {
            Beschriftung.AutowrapMode = TextServer.AutowrapMode.Off;
            var hoehe = Mathf.Max(Beschriftung.GetCombinedMinimumSize().Y, feld.Y);
            var titelHoehe = Beschriftung.GetCombinedMinimumSize().Y;
            if (Feld.SizeFlagsHorizontal.HasFlag(SizeFlags.Expand))
            {
                feldBreite = breite - Beschriftung.GetCombinedMinimumSize().X - Abstand;
            }
            FitChildInRect(Beschriftung, new Rect2(0, (hoehe - titelHoehe) / 2, breite - Abstand - feldBreite, titelHoehe));
            FitChildInRect(Feld, new Rect2(breite - feldBreite, (hoehe - feld.Y) / 2, feldBreite, feld.Y));
        }
        else
        {
            Beschriftung.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var titel = HoeheUmbrochen(breite);
            FitChildInRect(Beschriftung, new Rect2(0, 0, breite, titel));
            FitChildInRect(Feld, new Rect2(0, titel + Untereinander, feldBreite, feld.Y));
        }
        UpdateMinimumSize();
    }
}

/// <summary>Roter Hinweis mit dem Meldungstext einer Fehleingabe (Fehlerhinweis der App, Weisung P3-4 Frage 2); leer = unsichtbar.</summary>
internal sealed partial class Fehlerhinweis : Label
{
    public Fehlerhinweis(Palette p)
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Visible = false;
        AppStil.Schrift(this, AppStil.Normal, true);
        AddThemeColorOverride("font_color", AppStil.F(p, "red"));
        AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
    }

    public void Zeigen(string? meldung)
    {
        Text = meldung ?? "";
        Visible = !string.IsNullOrEmpty(meldung);
    }
}

/// <summary>
/// Ergebniskasten wie die App (PC SubnetCalc.put, Handy FitBox): merkt sich den Rohtext und zeigt fit_lines(Rohtext, Zeichen)
/// (Core <see cref="Zeilen.KastenAnzeige"/>). Die Zeichen je Zeile folgen aus der Breite des Kastens und der Zeichenbreite der
/// Festbreitenschrift. Tabellen, die nicht umbrechen duerfen, lassen sich seitlich schieben; ist eine Zeile laenger als der Kasten,
/// steht darunter "→ wischen" (<see cref="Wischhinweis.Noetig"/>). Text markierbar (RichTextLabel mit Auswahl, wie SelectableTextBlock).
/// </summary>
internal sealed partial class Ergebniskasten : VBoxContainer
{
    private readonly RichTextLabel _text;
    private readonly ScrollContainer _rollen;
    private readonly Label _hinweis;
    private int? _zeichen;
    private bool _einheitlich;

    public Ergebniskasten(Palette p, string text = "")
    {
        AddThemeConstantOverride("separation", 4);
        Roh = text;
        var groesse = AppStil.G(AppStil.Klein);
        _text = new RichTextLabel
        {
            BbcodeEnabled = false, FitContent = true, AutowrapMode = TextServer.AutowrapMode.Off, SelectionEnabled = true,
            ScrollActive = false, Text = text, ContextMenuEnabled = true,
        };
        _text.AddThemeFontOverride("normal_font", RechnerTeile.Festbreite);
        _text.AddThemeFontSizeOverride("normal_font_size", groesse);
        _text.AddThemeColorOverride("default_color", AppStil.F(p, "text_dim"));
        // Leerer Kasten bleibt eine Zeile hoch (wie der leere TextBlock der App).
        _text.CustomMinimumSize = new Vector2(0, Mathf.Ceil(RechnerTeile.Festbreite.GetHeight(groesse)));
        _rollen = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, HorizontalScrollMode = ScrollContainer.ScrollMode.Auto };
        _rollen.AddChild(_text);
        var rahmen = new PanelContainer();
        rahmen.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border"), 1, 12, 12, 10));
        rahmen.AddChild(_rollen);
        _hinweis = new Label { Text = RechnerTexte.Wischen, HorizontalAlignment = HorizontalAlignment.Right, Visible = false };
        _hinweis.AddThemeFontOverride("font", RechnerTeile.Festbreite);
        _hinweis.AddThemeFontSizeOverride("font_size", groesse);
        _hinweis.AddThemeColorOverride("font_color", AppStil.F(p, "muted"));
        AddChild(rahmen);
        AddChild(_hinweis);
        _rollen.Resized += Einpassen;
    }

    /// <summary>Rohtext (vor dem Umbruch).</summary>
    public string Roh { get; private set; }

    /// <summary>Angezeigter Text (nach dem Umbruch).</summary>
    public string Angezeigt => _text.Text;

    /// <summary>Steht "→ wischen" unter dem Kasten?</summary>
    public bool WischHinweis => _hinweis.Visible;

    public void Setzen(string text)
    {
        if (text.Length > 0 && text != Roh)
        {
            _text.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;   // Phase 11 W2: neues Ergebnis wird vorgelesen
        }
        _text.FocusMode = text.Length > 0 ? FocusModeEnum.All : FocusModeEnum.None;
        Roh = text;
        _zeichen = null;
        Einpassen();
    }

    /// <summary>Schmaler Aufbau: fit_lines(einheitlich=True) wie die FitBox am Handy.</summary>
    public bool Einheitlich
    {
        get => _einheitlich;
        set
        {
            if (_einheitlich != value)
            {
                _einheitlich = value;
                _zeichen = null;
                Einpassen();
            }
        }
    }

    private void Einpassen()
    {
        var breite = _rollen.Size.X;
        if (breite <= 1)
        {
            _text.Text = Roh;
            _hinweis.Visible = false;
            return;
        }
        var zeichen = Math.Max(1, (int)Math.Floor((breite + 0.01) / RechnerTeile.Zeichenbreite(AppStil.G(AppStil.Klein))));
        if (zeichen == _zeichen)
        {
            return;
        }
        _zeichen = zeichen;
        _text.Text = Zeilen.KastenAnzeige(Roh, zeichen, _einheitlich);
        _hinweis.Visible = Wischhinweis.Noetig(_text.Text, zeichen);
    }
}

/// <summary>"Rechenweg anzeigen" mit Kasten (zu Beginn zu); der Text kommt beim Aufklappen (Rechenwegteil der App).</summary>
internal sealed class Rechenweg
{
    private readonly Func<string> _text;

    public Rechenweg(Palette p, Func<string> text)
    {
        _text = text;
        Knopf = RechnerTeile.KnopfNackt(p, RechnerTexte.RechenwegAnzeigen, () => Zeigen(!Offen), betont: false);
        KnopfRand = RechnerTeile.Rand(Knopf);
        Kasten = new Ergebniskasten(p) { Visible = false };
    }

    public Button Knopf { get; }

    /// <summary>Knopf mit Rand (zum Einhaengen).</summary>
    public Control KnopfRand { get; }

    public Ergebniskasten Kasten { get; }

    public bool Offen { get; private set; }

    public void Zeigen(bool offen)
    {
        Offen = offen;
        if (offen)
        {
            Kasten.Setzen(_text());
        }
        Kasten.Visible = offen;
        Knopf.Text = offen ? RechnerTexte.RechenwegAusblenden : RechnerTexte.RechenwegAnzeigen;
        Knopf.AccessibilityName = Knopf.Text;
    }

    /// <summary>Aufbau gewechselt: offenen Rechenweg in der passenden Fassung zeigen.</summary>
    public void Fassung()
    {
        if (Offen)
        {
            Kasten.Setzen(_text());
        }
    }

    /// <summary>Knopf und Kasten an einen Stapel haengen.</summary>
    public void Anhaengen(Container stapel)
    {
        stapel.AddChild(KnopfRand);
        stapel.AddChild(Kasten);
    }
}
