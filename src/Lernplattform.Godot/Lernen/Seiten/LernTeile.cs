using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): gemeinsame Bausteine der Lernseiten wie Views/Pillen.cs (LernTeile, Pillen) der App, mit Godot-Bausteinen
/// (Button, OptionButton, CheckBox in ButtonGroup, TextEdit). Masse und Farben wie die App.
/// </summary>
internal static class LernTeile
{
    /// <summary>LernTeile.Label der App: Klein (12), fett, muted.</summary>
    public static Label Beschriftung(string text, Palette p) => AppStil.Text(text, AppStil.Klein, true, AppStil.F(p, "muted"));

    /// <summary>LernTeile.Knopf der App: Schrift.Knopf, abgeschaltet mit Beschriftung muted.</summary>
    public static Button Knopf(string text, bool betont, Palette p)
    {
        var k = AppStil.Knopf(text, betont, p);
        AppStil.SchriftFarbe(k, AppStil.F(p, betont ? "on_accent" : "text"), AppStil.F(p, "muted"));
        return k;
    }

    /// <summary>
    /// Schrift.KopfKarte der App: Karte mit Kopf (Strich 4x14 in akzent, Titel 11 fett GROSS in akzent, Unter 11 muted), Abstand 12.
    /// Kopf wie Schrift.KartenKopf (<see cref="KartenKopf"/>): nebeneinander Titel 3/5, Unter 2/5 rechts; ab Faktor 1,3 oder wenn ein
    /// Wort nicht in seine Spalte passt untereinander (Unter links unter dem Titel, Strich auf Hoehe der ersten Titelzeile).
    /// </summary>
    public static PanelContainer KopfKarte(Palette p, string titel, string? unter, Control inhalt, string akzent = "accent", bool oben = false)
    {
        var strich = new ColorRect { Color = AppStil.F(p, akzent), CustomMinimumSize = new Vector2(4, 14) };
        var t = AppStil.Text(Beschriftungen.Gross(titel), 11, true, AppStil.F(p, akzent));
        Label? u = null;
        if (!string.IsNullOrEmpty(unter))
        {
            u = AppStil.Text(unter, 11, false, AppStil.F(p, "muted"));
        }
        var stapel = AppStil.Stapel(12);
        stapel.AddChild(new KartenKopf(strich, t, u, oben));
        stapel.AddChild(inhalt);
        return AppStil.Karte(stapel, p);
    }

    /// <summary>LernTeile.Pinsel der App: Farbname des Core auf die Farbwelt.</summary>
    public static Color Farbe(Palette p, string farbe) => AppStil.F(p, farbe switch
    {
        "fertig" or "green" => "green",
        "rot" or "red" => "red",
        "gelb" or "yellow" => "yellow",
        "accent" => "accent",
        _ => "muted",
    });

    /// <summary>LernTeile.Themenliste der App: Aufklappliste mindestens 260 breit, card_alt, Rand 1 (60 % text), Ecken 4.</summary>
    /// <param name="fluent">Flaeche wie die Fluent-ComboBox ohne eigene Farbe (Optionen > Rahmenplan, <see cref="FluentFlaeche"/>).</param>
    /// <param name="begrenzt">
    /// U2 (Layoutprobe schmal 384): wie die ComboBox der App so breit wie der gewaehlte Eintrag (mindestens 260) und hoechstens so breit
    /// wie der Platz; dafuer in einen <see cref="Begrenzer"/> setzen (<see cref="Begrenzt(OptionButton)"/>). Ohne: Godot-Art, so breit
    /// wie der laengste Eintrag (schiebt im schmalen Aufbau die Seite ueber den Rand).
    /// </param>
    public static OptionButton Themenliste(Palette p, string name, bool fluent = false, bool begrenzt = false)
    {
        var liste = new OptionButton { CustomMinimumSize = new Vector2(260, 32), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, AccessibilityName = name };
        if (begrenzt)
        {
            liste.FitToLongestItem = false;
            liste.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;   // Mindestbreite ohne Text, die Breite setzt der Begrenzer
        }
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        AppStil.Flaechen(liste, AppStil.Kasten(fluent ? FluentFlaeche(p) : AppStil.F(p, "card_alt"), rand, 1, 4, 11, 5));
        AppStil.SchriftFarbe(liste, AppStil.F(p, "text"));
        AppStil.Schrift(liste, AppStil.Normal, false);
        var t = AppStil.F(p, "text").ToHtml(false);
        liste.AddThemeIconOverride("arrow", LernSymbol.AusSvg(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12'><path d='M1 3.5 L6 8.5 L11 3.5' fill='none' stroke='#{t}' stroke-width='1'/></svg>",
            "pfeil" + t));
        liste.AddThemeConstantOverride("arrow_margin", 12);
        return liste;
    }

    /// <summary>
    /// Einzeiliges Feld der App (Fluent-TextBox, Notizblock-Suche): card_alt, Rand 1 (60 % text wie die Themenliste), Ecken 4, Innenabstand
    /// 10/5, Hoehe 32, Schrift Normal; links ausgerichtet, so breit wie Platzhalter oder Text (mindestens, hoechstens), im Fokus Rand 2 Akzent.
    /// </summary>
    /// <param name="fluent">Flaeche wie die Fluent-TextBox ohne eigene Farbe (Optionen, <see cref="FluentFlaeche"/>).</param>
    /// <param name="begrenzt">U2 (Layoutprobe schmal 384): Wunschbreite nur als Meta "wunsch", Mindestbreite <paramref name="mindestens"/>;
    /// in einen <see cref="Begrenzer"/> setzen (<see cref="Begrenzt(LineEdit)"/>), der hoechstens den Platz gibt wie die App.</param>
    public static LineEdit Feld(Palette p, string platzhalter, int mindestens, int hoechstens, bool fluent = false, bool begrenzt = false)
    {
        var feld = new LineEdit { PlaceholderText = platzhalter, AccessibilityName = platzhalter, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        AppStil.Schrift(feld, AppStil.Normal, false);
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        var normal = AppStil.Kasten(fluent ? FluentFlaeche(p) : AppStil.F(p, "card_alt"), rand, 1, 4, 10, 5);
        feld.AddThemeStyleboxOverride("normal", normal);
        feld.AddThemeStyleboxOverride("read_only", normal);
        feld.AddThemeStyleboxOverride("focus", AppStil.Kasten(p.Hell ? Colors.White : Colors.Black, AppStil.Akzent(), 2, 4, 9, 4));
        feld.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        feld.AddThemeColorOverride("caret_color", AppStil.F(p, "text"));
        // am Bild der App gemessen: Platzhalter 30 % Schwarz ueber card_alt (Fluent)
        feld.AddThemeColorOverride("font_placeholder_color", p.Hell ? new Color(0, 0, 0, 0.3f) : new Color(1, 1, 1, 0.3f));
        void Breite()
        {
            var schrift = AppStil.Schrift(AppStil.Normal, false);
            var text = string.IsNullOrEmpty(feld.Text) ? platzhalter : feld.Text;
            var b = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, AppStil.G(AppStil.Normal)).X + 22 + 2;
            var wunsch = Mathf.Clamp(Mathf.Ceil(b), mindestens, hoechstens);
            if (begrenzt)
            {
                feld.SetMeta("wunsch", wunsch);
                feld.CustomMinimumSize = new Vector2(mindestens, 32);
                (feld.GetParent() as Begrenzer)?.QueueSort();
                return;
            }
            feld.CustomMinimumSize = new Vector2(wunsch, 32);
        }
        feld.TextChanged += _ => Breite();
        Breite();
        return feld;
    }

    /// <summary>Feld (mit <c>begrenzt</c> gebaut) im Begrenzer: so breit wie gewuenscht, hoechstens der Platz.</summary>
    public static Begrenzer Begrenzt(LineEdit feld) => new(feld, () => (float)feld.GetMeta("wunsch", 0f));

    /// <summary>
    /// Themenliste (mit <c>begrenzt</c> gebaut) im Begrenzer: Wunschbreite wie die ComboBox der App = gewaehlter Text plus Innenabstand
    /// und Pfeil, mindestens 260.
    /// </summary>
    public static Begrenzer Begrenzt(OptionButton liste)
    {
        var b = new Begrenzer(liste, () =>
        {
            var schrift = liste.GetThemeFont("font");
            var groesse = liste.GetThemeFontSize("font_size");
            var flaeche = liste.GetThemeStylebox("normal");
            var text = schrift.GetStringSize(liste.Text, HorizontalAlignment.Left, -1, groesse).X;
            var pfeil = liste.GetThemeIcon("arrow").GetWidth() + liste.GetThemeConstant("arrow_margin");
            return Math.Max(260, Mathf.Ceil(text + flaeche.GetMinimumSize().X + pfeil));
        });
        liste.ItemSelected += _ => b.QueueSort();
        return b;
    }

    /// <summary>Flaeche einer Fluent-TextBox ohne eigene Farbe, am Bild der App gemessen: hell 70 % Weiss, dunkel 40 % Schwarz ueber dem Grund.</summary>
    public static Color FluentFlaeche(Palette p) => p.Hell ? new Color(1, 1, 1, 0.7f) : new Color(0, 0, 0, 0.4f);

    /// <summary>ProgressBar der App (Hoehe 6): Spur card_hi, Fuellung in der Farbe.</summary>
    public static void Balken(ProgressBar balken, Palette p, string farbe)
    {
        var grund = new StyleBoxFlat { BgColor = AppStil.F(p, "card_hi") };
        grund.SetCornerRadiusAll(3);
        var voll = new StyleBoxFlat { BgColor = AppStil.F(p, farbe) };
        voll.SetCornerRadiusAll(3);
        balken.AddThemeStyleboxOverride("background", grund);
        balken.AddThemeStyleboxOverride("fill", voll);
    }

    /// <summary>Mehrzeiliges Eingabefeld der App (TextBox AcceptsReturn, MinHeight 110, card_alt, text).</summary>
    public static TextEdit Eingabe(Palette p, string name, int hoehe = 110)
    {
        var e = new TextEdit { WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, hoehe), AccessibilityName = name };
        var rand = p.Hell ? new Color(0, 0, 0, 0.45f) : new Color(1, 1, 1, 0.45f);
        foreach (var n in (string[])["normal", "focus", "read_only"])
        {
            e.AddThemeStyleboxOverride(n, AppStil.Kasten(AppStil.F(p, "card_alt"), n == "focus" ? AppStil.F(p, "accent") : rand, n == "focus" ? 2 : 1, 4, 10, 6));
        }
        e.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        AppStil.Schrift(e, AppStil.Normal, false);
        return e;
    }
}

/// <summary>Pillen der App (Views/Pillen.cs): Reihe waehlbarer Pillen; gewaehlt im Verlauf primary mit on_accent, sonst card_alt/text_dim.</summary>
internal sealed partial class PillenReihe : MarginContainer
{
    private readonly Palette _p;
    private readonly List<(string Wert, Button Knopf, Verlauf Flaeche)> _pillen = [];
    private readonly Action<string> _gewaehlt;

    public PillenReihe(Palette p, IEnumerable<(string Wert, string Text)> optionen, string gewaehlt, Action<string> beiWahl)
    {
        (_p, _gewaehlt) = (p, beiWahl);
        AddThemeConstantOverride("margin_bottom", 8);   // die App-Pillen haben Rand 8 unten, auch in der letzten Zeile
        var reihe = AppStil.Umbruch();
        foreach (var (wert, text) in optionen)
        {
            var k = new Button { Text = text, AccessibilityName = text, ToggleMode = false };
            AppStil.Schrift(k, AppStil.Normal, false);
            var v = new Verlauf(p.Verlaeufe["primary"], waagerecht: false, ecke: 16) { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
            k.AddChild(v);
            v.SetAnchorsPreset(LayoutPreset.FullRect);
            k.Pressed += () =>
            {
                Waehle(wert);
                _gewaehlt(wert);
            };
            reihe.AddChild(k);
            _pillen.Add((wert, k, v));
        }
        AddChild(reihe);
        Waehle(gewaehlt);
    }

    /// <summary>Gewaehlter Wert (Pillen.Wert der App).</summary>
    public string Wert { get; private set; } = "";

    /// <summary>Pillen.Beschriften der App: Text einer Pille aendern (Umschalter "Anlagen (n)").</summary>
    public void Beschriften(string wert, string text)
    {
        foreach (var (w, k, _) in _pillen.Where(x => x.Wert == wert))
        {
            k.Text = text;
            k.AccessibilityName = text;
        }
    }

    /// <summary>Pillen.Text der App: Text einer Pille.</summary>
    public string Text(string wert) => _pillen.FirstOrDefault(x => x.Wert == wert).Knopf?.Text ?? "";

    /// <summary>A 1.69.1 (Funktionsprobe): ist <paramref name="knopf"/> die gerade gewaehlte Pille (ein Tippen darauf aendert nichts, wie die App).</summary>
    internal bool IstGewaehlt(Control knopf) => _pillen.Any(x => x.Knopf == knopf && x.Wert == Wert);

    public void Waehle(string wert)
    {
        Wert = wert;
        foreach (var (w, k, v) in _pillen)
        {
            var aktiv = w == wert;
            AppStil.Flaechen(k, AppStil.PillenKasten(AppStil.Kasten(aktiv ? Colors.Transparent : AppStil.F(_p, "card_alt"), aktiv ? Colors.Transparent : AppStil.F(_p, "border"), 1, 16, 14, 6)));
            AppStil.SchriftFarbe(k, AppStil.F(_p, aktiv ? "on_accent" : "text_dim"));
            v.Visible = aktiv;
        }
    }
}

/// <summary>Antwort-Optionen der App (LernTeile.Option): je Zeile card_alt, Rand 1 border, Ecken 12, innen 10/4, Auswahlkreis, Text text_soft.</summary>
internal sealed partial class OptionenListe : VBoxContainer
{
    private readonly Palette _p;
    private readonly List<(PanelContainer Zeile, CheckBox Wahl, string Wert)> _zeilen = [];
    private ButtonGroup _gruppe = new();

    public OptionenListe(Palette p)
    {
        _p = p;
        AddThemeConstantOverride("separation", 6);
    }

    public void Setzen(IEnumerable<string> optionen)
    {
        foreach (var (z, _, _) in _zeilen)
        {
            z.QueueFree();
        }
        _zeilen.Clear();
        _gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var text in optionen)
        {
            var zeile = new PanelContainer();
            zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "border"), 1, 12, 10, 4));
            var wahl = new CheckBox
            {
                Text = text, ButtonGroup = _gruppe, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AccessibilityName = text, CustomMinimumSize = new Vector2(0, 32),
            };
            AppStil.Flaechen(wahl, new StyleBoxEmpty());
            AppStil.SchriftFarbe(wahl, AppStil.F(_p, "text_soft"));
            AppStil.Schrift(wahl, AppStil.Normal, false);
            wahl.AddThemeConstantOverride("h_separation", 8);
            foreach (var (n, an) in (ReadOnlySpan<(string, bool)>)[("radio_unchecked", false), ("radio_checked", true), ("radio_unchecked_disabled", false), ("radio_checked_disabled", true)])
            {
                wahl.AddThemeIconOverride(n, AppStil.Auswahlkreis(_p, an));
            }
            zeile.AddChild(wahl);
            AddChild(zeile);
            _zeilen.Add((zeile, wahl, text));
        }
    }

    /// <summary>LernTeile.Gewaehlt der App: Text der gewaehlten Option oder null.</summary>
    public string? Gewaehlt => _zeilen.FirstOrDefault(z => z.Wahl.ButtonPressed).Wert;

    /// <summary>LernTeile.Aufdecken der App: richtige Zeile mit Rand green, falsch gewaehlte mit Rand red.</summary>
    public void Aufdecken(string? richtig)
    {
        foreach (var (zeile, wahl, wert) in _zeilen)
        {
            var farbe = wert == richtig ? "green" : wahl.ButtonPressed ? "red" : null;
            if (farbe is not null)
            {
                zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, farbe), 1, 12, 10, 4));
            }
        }
    }

    /// <summary>Nur Probe: die erste Option waehlen, die nicht <paramref name="richtig"/> ist.</summary>
    public void FalscheWaehlen(string? richtig)
    {
        if (_zeilen.FirstOrDefault(z => z.Wert != richtig) is { Wahl: { } w })
        {
            w.ButtonPressed = true;
        }
    }
}

/// <summary>
/// Gegenstueck zu HorizontalAlignment="Left" der App: Avalonia gibt einem Feld seine Wunschbreite, hoechstens aber den Platz. Godot kennt
/// nur eine Mindestbreite, die sich bis zum Fenster durchschiebt (Layoutprobe schmal 384: Regel 4 "ragt ueber den Rand"). Der Begrenzer
/// fuellt die Breite, setzt das Kind links mit min(Wunsch, Platz) und ist so hoch wie das Kind; versteckt sich mit dem Kind.
/// </summary>
internal sealed partial class Begrenzer : Container
{
    private readonly Control _kind;
    private readonly Func<float> _wunsch;

    public Begrenzer(Control kind, Func<float> wunsch)
    {
        _kind = kind;
        _wunsch = wunsch;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kind.SizeFlagsHorizontal = SizeFlags.Fill;   // sonst setzt FitChildInRect das Kind auf seine Mindestbreite
        MouseFilter = MouseFilterEnum.Pass;
        AddChild(kind);
        Visible = kind.Visible;
        kind.VisibilityChanged += () => Visible = kind.Visible;
    }

    public override Vector2 _GetMinimumSize() => _kind.GetCombinedMinimumSize();

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            FitChildInRect(_kind, new Rect2(0, 0, Math.Min(_wunsch(), Size.X), Size.Y));
        }
    }
}

/// <summary>
/// WrapPanel der App mit Aufklapplisten darin: Avalonia gibt jedem Kind seine Wunschbreite, hoechstens aber die Breite der Reihe (ComboBox
/// mit HorizontalAlignment="Left"). Godots HFlowContainer kennt nur Mindestbreiten; eine Liste so breit wie ihr gewaehlter Eintrag schob
/// darin bei 384 riesig die Seite ueber den Rand (Layoutprobe Regel 4). Hier legt ein Kind mit Meta "wunsch" (float) nur seine feste
/// Mindestbreite vor und bekommt min(Wunsch, Breite); sonst wie HFlowContainer (Abstand 8/8, Zeilen von links, Hoehe der Zeile = groesstes
/// Kind, senkrecht nach den SizeFlags Fill, ShrinkCenter oder ShrinkBegin).
/// </summary>
internal sealed partial class WunschUmbruch(float waagerecht = 8, float senkrecht = 8) : Container
{
    private static float Breite(Control c, float platz)
    {
        var min = c.GetCombinedMinimumSize().X;
        return c.HasMeta("wunsch") ? Mathf.Max(min, Mathf.Min((float)c.GetMeta("wunsch"), platz)) : min;
    }

    private IEnumerable<Control> Kinder => GetChildren().OfType<Control>().Where(c => c.Visible && !c.IsSetAsTopLevel());

    /// <summary>Zeilen fuer die Breite <paramref name="platz"/>: je Kind Lage x und Breite, je Zeile Hoehe.</summary>
    private List<(List<(Control Kind, float X, float B)> Teile, float Hoehe)> Zeilen(float platz)
    {
        var zeilen = new List<(List<(Control, float, float)>, float)>();
        var teile = new List<(Control, float, float)>();
        float x = 0, hoehe = 0;
        foreach (var c in Kinder)
        {
            var b = Breite(c, platz);
            if (teile.Count > 0 && x + waagerecht + b > platz)
            {
                zeilen.Add((teile, hoehe));
                (teile, x, hoehe) = ([], 0, 0);
            }
            var links = teile.Count > 0 ? x + waagerecht : 0;
            teile.Add((c, links, b));
            x = links + b;
            hoehe = Mathf.Max(hoehe, c.GetCombinedMinimumSize().Y);
        }
        if (teile.Count > 0)
        {
            zeilen.Add((teile, hoehe));
        }
        return zeilen;
    }

    public override Vector2 _GetMinimumSize()
    {
        var breite = Kinder.Select(c => c.GetCombinedMinimumSize().X).DefaultIfEmpty(0).Max();
        var zeilen = Zeilen(Mathf.Max(Size.X, breite));
        return new Vector2(breite, zeilen.Sum(z => z.Hoehe) + senkrecht * Mathf.Max(0, zeilen.Count - 1));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        float y = 0;
        foreach (var (teile, hoehe) in Zeilen(Size.X))
        {
            foreach (var (c, x, b) in teile)
            {
                var h = c.GetCombinedMinimumSize().Y;
                var flags = c.SizeFlagsVertical;
                var oben = flags.HasFlag(SizeFlags.Fill) ? y : flags.HasFlag(SizeFlags.ShrinkCenter) ? y + Mathf.Floor((hoehe - h) / 2) : y;
                // ohne FitChildInRect: das richtet waagerecht nach den SizeFlags aus (ShrinkBegin der Themenliste gaebe nur die Mindestbreite)
                c.Position = new Vector2(x, oben);
                c.Size = new Vector2(b, flags.HasFlag(SizeFlags.Fill) ? hoehe : h);
            }
            y += hoehe + senkrecht;
        }
        UpdateMinimumSize();
    }
}

/// <summary>
/// Schrift.KartenKopf der App als Godot-Behaelter: Strich (4), Titel und Unterschrift mit je 8 Abstand. Nebeneinander (Spalten 3* und 2*,
/// Unter rechtsbuendig) bis Faktor 1,3 (<c>UntereinanderAb</c>), sonst oder wenn das laengste Wort von Titel oder Unter nicht in seine
/// Spalte passt untereinander (Zeilenabstand 2, Unter linksbuendig), damit nie ein Wort mitten getrennt wird (Layoutpruefung Regel 1).
/// </summary>
internal sealed partial class KartenKopf : Container
{
    private const float Abstand = 8;
    private const double UntereinanderAb = 1.3;
    private readonly ColorRect _strich;
    private readonly Label _titel;
    private readonly Label? _unter;
    private readonly bool _oben;

    public KartenKopf(ColorRect strich, Label titel, Label? unter, bool oben)
    {
        (_strich, _titel, _unter, _oben) = (strich, titel, unter, oben);
        AddChild(strich);
        AddChild(titel);
        if (unter is not null)
        {
            AddChild(unter);
        }
    }

    private static float LaengstesWort(Label l)
    {
        var schrift = l.GetThemeFont("font");
        var groesse = l.GetThemeFontSize("font_size");
        return l.Text.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(w => schrift.GetStringSize(w, HorizontalAlignment.Left, -1, groesse).X).DefaultIfEmpty(0).Max();
    }

    private bool Untereinander(float breite)
    {
        if (_unter is null)
        {
            return false;
        }
        if (AppStil.Faktor >= UntereinanderAb)
        {
            return true;
        }
        var (bt, bu) = Spalten(breite - _strich.CustomMinimumSize.X);
        return bt > 0 && (LaengstesWort(_titel) > Mathf.Round(bt) || LaengstesWort(_unter) > Mathf.Round(bu));
    }

    /// <summary>
    /// Breiten nebeneinander: Titel hoechstens 3/5 (wie die App, Spalte 3*), aber nur so breit wie sein Text; Unter den Rest. Godot
    /// setzt Roboto auf ganze Bildpunkte und braucht fuer ein Wort bis 1 Punkt mehr als Avalonia; mit der starren 2/5-Spalte stuende
    /// "Prüfungstrainer gesamt" (Dashboard, Erfolgsquote) schon bei normaler Schrift untereinander, die App zeigt es daneben.
    /// </summary>
    private (float Titel, float Unter) Spalten(float rest)
    {
        var schrift = _titel.GetThemeFont("font");
        var text = schrift.GetStringSize(_titel.Text, HorizontalAlignment.Left, -1, _titel.GetThemeFontSize("font_size")).X;
        var bt = Math.Min(rest * 3 / 5 - Abstand, Mathf.Ceil(text));
        // A 1.68.3 (EE-W50a Fund 4a): das Unter hoechstens so breit wie die 2/5-Spalte der App (2* abzueglich Rand 8). Bis A 1.68.2 bekam
        // es den ganzen Rest neben dem Titel und brach anders um als die App ("bewertete Aufgaben, Tagesziel als | Linie" statt
        // "bewertete Aufgaben, | Tagesziel als Linie"); der Titel behaelt seine Zugabe (s. o.)
        var ganz = rest - 2 * Abstand - bt;
        return (bt, UnterAltFuerGegenprobe ? ganz : Math.Min(ganz, rest * 2 / 5 - Abstand));
    }

    /// <summary>Nur Gegenprobe (Schalter --unter-alt): das Unter bekommt wie bis A 1.68.2 den ganzen Rest neben dem Titel.</summary>
    public static bool UnterAltFuerGegenprobe { get; set; }

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 4a, Waechter): steht das Unter neben dem Titel und ist breiter als die 2/5-Spalte der App (dann bricht
    /// es anders um als alt)? Gerechnet mit der Breite der letzten Anordnung.
    /// </summary>
    public bool UnterZuBreit => _unter is { Visible: true } && !_zuletztUntereinander && Size.X > 0
        && _unter.Size.X > (Size.X - _strich.CustomMinimumSize.X) * 2 / 5 - Abstand + 0.5f;

    private bool _zuletztUntereinander;

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 4a, Waechter): Text der letzten Zeile des Unters, wenn sie nur aus einem Wort besteht und das Unter
    /// umbricht (eine "Waise" wie "Linie"); sonst null. Umbruch wie Godots Autowrap (Wort fuer Wort, solange es passt).
    /// </summary>
    public string? Waise()
    {
        if (_unter is null || !_unter.Visible || _unter.Size.X <= 0)
        {
            return null;
        }
        var schrift = _unter.GetThemeFont("font");
        var groesse = _unter.GetThemeFontSize("font_size");
        var zeilen = new List<List<string>> { new() };
        foreach (var w in _unter.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var probe = string.Join(' ', zeilen[^1].Append(w));
            if (zeilen[^1].Count > 0 && schrift.GetStringSize(probe, HorizontalAlignment.Left, -1, groesse).X > _unter.Size.X)
            {
                zeilen.Add(new());
            }
            zeilen[^1].Add(w);
        }
        return zeilen.Count > 1 && zeilen[^1].Count == 1 ? _unter.Text : null;
    }

    private static float Hoehe(Control k, float breite)
    {
        if (!Mathf.IsEqualApprox(k.Size.X, breite))
        {
            k.Size = new Vector2(breite, k.Size.Y);
        }
        return k.GetCombinedMinimumSize().Y;
    }

    /// <summary>Lage von Titel und Unter: (Titel-Rechteck, Unter-Rechteck, Gesamthoehe).</summary>
    private (Rect2 Titel, Rect2 Unter, float Hoehe, bool Untereinander) Rechnen(float breite)
    {
        var links = _strich.CustomMinimumSize.X + Abstand;
        var rest = Math.Max(0, breite - _strich.CustomMinimumSize.X);
        if (_unter is null)
        {
            var h = Math.Max(14, Hoehe(_titel, rest - Abstand));
            return (new Rect2(links, 0, rest - Abstand, h), default, h, false);
        }
        if (Untereinander(breite))
        {
            var ht = Hoehe(_titel, rest - Abstand);
            var hu = Hoehe(_unter, rest - Abstand);
            return (new Rect2(links, 0, rest - Abstand, ht), new Rect2(links, ht + 2, rest - Abstand, hu), ht + 2 + hu, true);
        }
        var (bt, bu) = Spalten(rest);
        var h1 = Hoehe(_titel, bt);
        var h2 = Hoehe(_unter, bu);
        var hoehe = Math.Max(14, Math.Max(h1, h2));
        // wie die App (Bild Dashboard "Erfolgsquote"): bricht nur das Unter um, steht der Titel auf Hoehe der ersten Zeile
        return (new Rect2(links, 0, bt, Math.Max(14, h1)), new Rect2(links + rest - Abstand - bu, 0, bu, hoehe), hoehe, false);
    }

    public override Vector2 _GetMinimumSize() => Size.X <= 0 ? new Vector2(0, 14) : new Vector2(0, Rechnen(Size.X).Hoehe);

    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }
        var (titel, unter, hoehe, untereinander) = Rechnen(Size.X);
        _zuletztUntereinander = untereinander;
        var obenBuendig = untereinander || _oben;
        _titel.VerticalAlignment = obenBuendig ? VerticalAlignment.Top : VerticalAlignment.Center;
        FitChildInRect(_titel, titel);
        if (_unter is not null)
        {
            _unter.HorizontalAlignment = untereinander ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _unter.VerticalAlignment = _oben ? VerticalAlignment.Top : VerticalAlignment.Center;
            FitChildInRect(_unter, unter);
        }
        // Strich mittig zur ersten Titelzeile (tick_top), sonst mittig zur Zeile
        var y = obenBuendig ? Math.Max(0, MathF.Round((float)((11 * AppStil.Faktor * 1.17 - 14) / 2), 1)) : (titel.Size.Y - 14) / 2;
        FitChildInRect(_strich, new Rect2(0, y, 4, 14));
    }
}
