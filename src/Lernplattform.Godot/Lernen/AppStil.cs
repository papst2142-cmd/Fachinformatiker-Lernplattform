using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W2 (Massstab 1:1 wie die heutige App): die Bausteine der App-Oberflaeche in Godot nachgebaut, mit denselben Massen
/// und Farben wie in der App (Quellen je Baustein im Kommentar: Design/Schrift.cs, Views/Pillen.cs, Views/LernTeile, Views/VerlaufRing.cs,
/// Views/SatzSymbol.cs). Godot ordnet (Container), zeichnet (StyleBoxFlat, Shader fuer Verlaeufe, SVG fuer Symbole) und nimmt
/// Text; nichts davon ordnet selbst.
/// </summary>
internal static class AppStil
{
    /// <summary>Schriftstufen der App bei Stufe Normal (Design/Schrift.cs Grundgroessen).</summary>
    public const int Winzig = 11, Klein = 12, Normal = 14, Mittel = 16, Gross = 18, Titel = 22, Banner = 26;

    /// <summary>Hoehe eines Knopfs bei Stufe Normal (Schrift.KnopfHoehe, GradientButton height=46).</summary>
    public const int KnopfHoeheNormal = 46;

    /// <summary>
    /// EE-W11 U1: Faktor der Schriftstufe aus den Einstellungen (LernEinstellungen.Schriftwahl, wie Zustand.SchriftFaktor der App),
    /// einmal beim Start gesetzt, bevor etwas gebaut wird. Alle Groessen der Bausteine hier sind Grundgroessen bei Stufe Normal;
    /// <see cref="G"/> rechnet sie wie Schrift.Anwenden der App um.
    /// </summary>
    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 4b/6): die App legt die Scrollleiste einer Seite (6 breit) UEBER den rechten Rand, Godot stellt sie
    /// daneben. Solange Godot die Leiste zeigt, rechts 6 weniger Rand: gleiche Kartenbreite wie die App (bis A 1.68.2 nur Trainer,
    /// Szenarien, Abschlussprojekt, Pruefungsteile und Fragen; auf den uebrigen Seiten waren die Karten 6 schmaler, am Tablet passten
    /// die drei Kacheln des Fortschritts darum nicht mehr in eine Reihe). Gegenprobe: <see cref="LeisteAltFuerGegenprobe"/>.
    /// </summary>
    public static void RandNebenLeiste(ScrollContainer seite, MarginContainer rand, int rechts = 16)
    {
        var leiste = seite.GetVScrollBar();
        void Setzen() => rand.AddThemeConstantOverride("margin_right", leiste.Visible && !LeisteAltFuerGegenprobe ? rechts - 6 : rechts);
        leiste.VisibilityChanged += Setzen;
        Setzen();
    }

    /// <summary>Nur Gegenprobe (Schalter --leiste-alt): rechter Rand fest wie bis A 1.68.2.</summary>
    public static bool LeisteAltFuerGegenprobe { get; set; }

    public static double Faktor { get; set; } = 1.0;

    /// <summary>Schriftgroesse der Grundgroesse <paramref name="basis"/> bei der gewaehlten Stufe (Ueberschriften mit Obergrenze wie die App).</summary>
    public static int G(int basis) => GodotTeil.LernEinstellungen.Groesse(basis, Faktor);

    /// <summary>Mass, das in der App mit der Schrift mitwaechst (Knopfhoehe, Symbole der Leiste).</summary>
    public static int M(int basis) => GodotTeil.LernEinstellungen.Mitwachsen(basis, Faktor);

    /// <summary>Hoehe eines Knopfs bei der gewaehlten Stufe (App: KnopfHoehe x Schrift.Normal / 14).</summary>
    public static int KnopfHoehe => M(KnopfHoeheNormal);

    /// <summary>EE-W14 Gegenprobe (Schalter <c>--kopf-alt</c>, nur Proben): Logo-Zeile und Kopfleiste wachsen nicht mit dem Knopf
    /// "Zurueck zur App" mit (Stand vor dem Fund); belegt, dass <see cref="GodotTeil.KopfRand"/> den Fund findet.</summary>
    public static bool KopfAltFuerGegenprobe { get; set; }

    public static Color F(Palette p, string name) => LernThema.Farbe(p, name);

    /// <summary>TextBlock der App (Schrift.Text): umbrechend, Groesse, fett oder normal, Farbe aus der Farbwelt.</summary>
    public static Label Text(string text, int groesse, bool fett, Color farbe)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Center };
        Schrift(l, groesse, fett);
        l.AddThemeConstantOverride("line_spacing", MehrzeilenAusgleich(G(groesse)));
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }

    /// <summary>
    /// EE-W5 Punkt 4: die App rundet bei umbrochenem Text erst die Summe der Zeilen auf (13: 2 x 15,23 = 30,47 -> 31), Godot setzt
    /// jede Zeile ganz (2 x 16 = 32): ohne Ausgleich je weitere Zeile fast 1 Bildpunkt zu hoch (Leiste: Unterpunkte mit zwei Zeilen).
    /// Abstand zwischen den Zeilen = Rest der aufgerundeten Zeile, auf ganze logische Punkte gerundet (13 und 14: -1).
    /// </summary>
    public static int MehrzeilenAusgleich(int groesse)
    {
        var genau = 1.1719 * groesse * LernSymbol.Skala;
        return (int)Math.Round((genau - Math.Ceiling(genau)) / LernSymbol.Skala, MidpointRounding.AwayFromZero);
    }

    private static readonly Dictionary<(ulong, int), FontVariation> Varianten = [];

    /// <summary>
    /// Schrift in der Zeilenhoehe der App: Avalonia misst Roboto nach den hhea-Werten (oben 0,928, unten 0,244 der Groesse),
    /// Zeile 1,1719 x Groesse, und rundet die Hoehe jedes TextBlock AUF ganze Geraete-Bildpunkte (Layout-Rundung nach oben;
    /// gemessen in der App, EE-W5 Punkt 4: 12 -> 15, 14 -> 17, 16 -> 19, 18 -> 22). Vorher rundete die Probe zur naechsten
    /// ganzen Zahl (14 -> 16): je Text 1 Bildpunkt zu niedrig, unten im Lernen bis 7 Bildpunkte.
    /// Godot nach den groesseren OS/2-Werten (oben 1,048, unten 0,271, aufgerundet; gemessen: 14 Punkte = 20 statt 16,4 hoch).
    /// Ausgleich mit Godots eigenem Mittel FontVariation (Abstand oben und unten), je Groesse einmal.
    /// <paramref name="groesse"/> ist die wirkliche Groesse (bei anderer Schriftstufe schon mit <see cref="G"/> umgerechnet).
    /// </summary>
    public static Font Schrift(int groesse, bool fett)
    {
        var basis = fett ? LernThema.Fett : LernThema.Normal;
        var schluessel = (basis.GetInstanceId(), groesse);
        if (!Varianten.TryGetValue(schluessel, out var v))
        {
            v = new FontVariation { BaseFont = basis };
            // Zeile = 1,1719 x Groesse, auf ganze Geraete-Bildpunkte aufgerundet wie die App
            var oben = (int)Math.Round(0.9277 * groesse - basis.GetAscent(groesse));
            // Bei Skala != 1 rundet die App die Zeile auf Geraete-Bildpunkte auf (150 %: 14 pt = 24,6 -> 25); Godot kann nur ganze
            // logische Punkte (16 = 24 Bildpunkte, je Zeile 1 zu wenig). Darum der naechste ganze logische Wert zur App-Hoehe.
            var hoehe = (int)Math.Round(Math.Ceiling(1.1719 * groesse * LernSymbol.Skala) / LernSymbol.Skala);
            v.SetSpacing(TextServer.SpacingType.Top, oben);
            v.SetSpacing(TextServer.SpacingType.Bottom, hoehe - (int)(basis.GetAscent(groesse) + basis.GetDescent(groesse)) - oben);
            Varianten[schluessel] = v;
        }
        return v;
    }

    private static readonly Dictionary<(ulong, int), (FontVariation, int)> VariantenRichText = [];

    /// <summary>
    /// Schrift fuer ein RichTextLabel in der Zeilenhoehe der App: das RichTextLabel rechnet die Abstaende oben und unten einer
    /// FontVariation doppelt (gemessen EE-W5, 18 fett: <see cref="Schrift(int, bool)"/> 22 hoch, Zeile im RichTextLabel 19 = Grundschrift
    /// 25 minus zweimal 3, Schrift 2 Bildpunkte zu hoch). Darum hier die halben Abstaende; was beim Halbieren uebrig bleibt, kommt als
    /// Zeilenabstand dazu (Godot setzt ihn auch nach der letzten Zeile: eine Zeile genau wie die App; mehrere Zeilen je ganze Zeile,
    /// die App rundet erst die Summe auf, darum je weitere Zeile hoechstens 1 Bildpunkt mehr).
    /// </summary>
    public static (Font Schrift, int Zeilenabstand) SchriftRichText(int grundgroesse, bool fett) => SchriftRichTextGroesse(G(grundgroesse), fett);

    /// <summary>Wie <see cref="SchriftRichText"/>, aber mit der wirklichen Groesse (LernText-Regel: verkleinerte Frage).</summary>
    public static (Font Schrift, int Zeilenabstand) SchriftRichTextGroesse(int groesse, bool fett)
    {
        var basis = fett ? LernThema.Fett : LernThema.Normal;
        var schluessel = (basis.GetInstanceId(), groesse);
        if (!VariantenRichText.TryGetValue(schluessel, out var w))
        {
            var einfach = (FontVariation)Schrift(groesse, fett);
            var oben = einfach.GetSpacing(TextServer.SpacingType.Top);
            var hoehe = (int)einfach.GetHeight(groesse);
            var grund = (int)(basis.GetAscent(groesse) + basis.GetDescent(groesse));
            var v = new FontVariation { BaseFont = basis };
            var halbOben = (int)Math.Floor(oben / 2.0);
            var halbUnten = (int)Math.Floor((hoehe - grund - 2 * halbOben) / 2.0);
            v.SetSpacing(TextServer.SpacingType.Top, halbOben);
            v.SetSpacing(TextServer.SpacingType.Bottom, halbUnten);
            w = (v, hoehe - grund - 2 * halbOben - 2 * halbUnten);
            VariantenRichText[schluessel] = w;
        }
        return w;
    }

    /// <summary>Schrift und Groesse an einem Control setzen (Label, Button, OptionButton); <paramref name="grundgroesse"/> bei Stufe Normal.</summary>
    public static void Schrift(Control c, int grundgroesse, bool fett)
    {
        var groesse = G(grundgroesse);
        c.AddThemeFontOverride("font", Schrift(groesse, fett));
        c.AddThemeFontSizeOverride("font_size", groesse);
        c.AddThemeConstantOverride("line_spacing", 0);
    }

    /// <summary>Einzeiliger Text ohne Umbruch (Beschriftungen in Zeilen, Brotkrumen).</summary>
    public static Label Zeile(string text, int groesse, bool fett, Color farbe)
    {
        var l = Text(text, groesse, fett, farbe);
        l.AutowrapMode = TextServer.AutowrapMode.Off;
        return l;
    }

    /// <summary>Karte der App (Schrift.Karte): Flaeche card, Rand 1 border, Ecken 16, Innenabstand 16.</summary>
    public static PanelContainer Karte(Control inhalt, Palette p, string flaeche = "card")
    {
        var k = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        k.AddThemeStyleboxOverride("panel", LernThema.Kasten(F(p, flaeche), F(p, "border"), 1, 16, 16));
        k.AddChild(inhalt);
        return k;
    }

    /// <summary>Senkrechter Stapel mit Abstand (StackPanel Spacing).</summary>
    public static VBoxContainer Stapel(int abstand)
    {
        var s = new VBoxContainer();
        s.AddThemeConstantOverride("separation", abstand);
        return s;
    }

    /// <summary>Zeile, die bei wenig Platz umbricht (WrapPanel; Abstaende wie die Rander 8 rechts und 8 unten der App-Knoepfe).</summary>
    public static HFlowContainer Umbruch(int waagerecht = 8, int senkrecht = 8)
    {
        var u = new HFlowContainer();
        u.AddThemeConstantOverride("h_separation", waagerecht);
        u.AddThemeConstantOverride("v_separation", senkrecht);
        return u;
    }

    /// <summary>Kasten mit getrennten Innenabstaenden waagerecht und senkrecht.</summary>
    public static StyleBoxFlat Kasten(Color flaeche, Color rand, int randBreite, int ecken, int innenX, int innenY)
    {
        var s = LernThema.Kasten(flaeche, rand, randBreite, ecken, innenX);
        s.ContentMarginTop = innenY + randBreite;
        s.ContentMarginBottom = innenY + randBreite;
        return s;
    }

    /// <summary>
    /// Pille der Auswahl (Views/Pillen der App): Godot zeichnet den Rand runder Kasten mit einem Glaettungssaum von 1, der den 1 breiten
    /// Rand an den Rundungen dunkler macht als die App (Abweichungsliste GU 69 "Pillenrand rosiger"; gemessen an der linken Rundung von
    /// "Netzwerk": Godot 213,194,236 gegen App 220,209,239). Mit Saum 0,5 ist die Rundung gleich der App (220,209,239).
    /// </summary>
    public static StyleBoxFlat PillenKasten(StyleBoxFlat kasten)
    {
        kasten.AntiAliasingSize = 0.5f;
        return kasten;
    }

    /// <summary>
    /// Alle Zustaende eines Knopfs auf dieselbe Flaeche (die App zeigt beim Darueberfahren nur den Zeiger). Mit Farbwelt zeichnet der
    /// Tastatur-Fokus den Ring der App (Fluent-FocusVisual: 2 breit, 3 ausserhalb, schwarz bzw. weiss, Rundung der Flaeche), wie im
    /// Rundgang (U4, EE-W33: Entscheidung zum GU-Hinweis "Pillen ohne Fokusring").
    /// </summary>
    public static void Flaechen(Button k, StyleBox normal, StyleBox? aus = null, Palette? p = null)
    {
        foreach (var n in (string[])["normal", "hover", "pressed", "hover_pressed", "focus"])
        {
            k.AddThemeStyleboxOverride(n, n == "focus" ? (p is null ? new StyleBoxEmpty() : FokusRing(p, normal)) : normal);
        }
        k.AddThemeStyleboxOverride("disabled", aus ?? normal);
    }

    /// <summary>Fokusring wie Fluent (FocusVisualPrimary 2, Rand 3 ausserhalb), Rundung der Flaeche.</summary>
    public static StyleBoxFlat FokusRing(Palette p, StyleBox flaeche)
    {
        var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = p.Hell ? Colors.Black : Colors.White, AntiAliasing = true };
        ring.SetBorderWidthAll(2);
        ring.SetCornerRadiusAll(flaeche is StyleBoxFlat f ? f.CornerRadiusTopLeft : 999);
        ring.SetExpandMarginAll(3);
        return ring;
    }

    public static void SchriftFarbe(Button k, Color farbe, Color? aus = null)
    {
        foreach (var n in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            k.AddThemeColorOverride(n, farbe);
        }
        k.AddThemeColorOverride("font_disabled_color", aus ?? farbe);
    }

    /// <summary>
    /// Knopf der Lernseiten (Schrift.Knopf, LernTeile.Knopf): Pille Hoehe 46, Innenabstand 20/6, Text 14 fett; betont mit dem
    /// Verlauf primary von links nach rechts und on_accent, sonst card_alt mit Rand border_hi und text. Gesperrt wie Fluent:
    /// Flaeche #CCCCCC (hell) bzw. 20 % Weiss (dunkel), Schrift muted.
    /// </summary>
    public static Button Knopf(string text, bool betont, Palette p)
    {
        var k = new Button { Text = text, CustomMinimumSize = new Vector2(0, KnopfHoehe), AccessibilityName = text };
        Schrift(k, Normal, true);
        var aus = Kasten(p.Hell ? new Color(0.8f, 0.8f, 0.8f) : new Color(1, 1, 1, 0.2f), Colors.Transparent, 0, 999, 20, 6);
        if (betont)
        {
            var flaeche = Kasten(Colors.Transparent, Colors.Transparent, 0, 999, 20, 6);
            Flaechen(k, flaeche, aus, p);
            var verlauf = new Verlauf(p.Verlaeufe["primary"], waagerecht: true) { ZeigenWenn = () => !k.Disabled };
            k.AddChild(verlauf);
            verlauf.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            verlauf.ShowBehindParent = true;
            SchriftFarbe(k, F(p, "on_accent"), F(p, "muted"));
        }
        else
        {
            Flaechen(k, Kasten(F(p, "card_alt"), F(p, "border_hi"), 1, 999, 20, 6), aus, p);
            SchriftFarbe(k, F(p, "text"), F(p, "muted"));
        }
        return k;
    }

    /// <summary>Breite einer Pille fuer kurze Zeichen ("-", "+"): die App misst Innenabstand 20 + Zeichen, mindestens so hoch wie breit.</summary>
    public static Button Rundknopf(string zeichen, string name, Palette p)
    {
        var k = Knopf(zeichen, false, p);
        k.AccessibilityName = name;
        k.TooltipText = name;
        k.CustomMinimumSize = new Vector2(KnopfHoehe, KnopfHoehe);
        return k;
    }

    /// <summary>Beschriftung ueber einer Auswahl (LernTeile.Label: Klein, fett, muted).</summary>
    public static Label Beschriftung(string text, Palette p) => Text(text, Klein, true, F(p, "muted"));

    /// <summary>
    /// A 1.67.4 (Weisung EE-W7 Frage 1 = a, Massstab 1:1): Akzentfarbe des Systems wie die App (Avalonia nimmt sie vom System,
    /// z. B. Androids Systemfarbe); Godot liefert sie ueber <see cref="DisplayServer.GetAccentColor"/>. Kennt das System keine
    /// (Farbe ganz durchsichtig), gilt die Vorgabe von Avalonia/Windows #0078D7.
    /// </summary>
    public static Color Akzent()
    {
        var c = DisplayServer.GetAccentColor();
        return c.A > 0 ? new Color(c.R, c.G, c.B) : new Color(0x0078D7FF);
    }

    /// <summary>Kreissymbol eines Auswahlknopfs wie Fluent (RadioButton 20): aus Rand, an Flaeche Akzent mit weissem Punkt.</summary>
    public static Texture2D Auswahlkreis(Palette p, bool an)
    {
        var rand = p.Hell ? "#000000" : "#FFFFFF";
        var akzent = "#" + Akzent().ToHtml(false);
        var svg = an
            ? "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' viewBox='0 0 20 20'><circle cx='10' cy='10' r='10' fill='" + akzent + "'/><circle cx='10' cy='10' r='4' fill='#FFFFFF'/></svg>"
            : "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' viewBox='0 0 20 20'><circle cx='10' cy='10' r='9.5' fill='none' stroke='" + rand + "' stroke-opacity='0.55' stroke-width='1'/></svg>";
        return LernSymbol.AusSvg(svg, "kreis" + an + p.Hell + akzent);
    }
}

/// <summary>
/// Flaeche mit Farbverlauf und runden Ecken (die App: LinearGradientBrush auf Border mit CornerRadius). Godot kennt keinen
/// Verlauf in StyleBoxFlat; ein kleiner Shader zeichnet ihn (Ecken ueber den Abstand zum Rechteck), waagerecht (VerlaufW.*) oder
/// schraeg von links oben nach rechts unten (Verlauf.*).
/// </summary>
internal sealed partial class Verlauf : Control
{
    private static Shader? _shader;
    private const string Code = """
        shader_type canvas_item;
        uniform vec4 von : source_color;
        uniform vec4 bis : source_color;
        uniform vec2 groesse;
        uniform float ecke;
        uniform bool waagerecht;
        void fragment() {
            vec2 p = UV * groesse;
            float t = waagerecht ? UV.x : clamp(dot(UV, vec2(0.5, 0.5)), 0.0, 1.0);
            vec2 h = groesse * 0.5;
            float r = min(ecke, min(h.x, h.y));
            vec2 q = abs(p - h) - (h - vec2(r));
            float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            float a = clamp(0.5 - d, 0.0, 1.0);
            COLOR = vec4(mix(von, bis, t).rgb, a);
        }
        """;

    private readonly ShaderMaterial _material;

    public Func<bool>? ZeigenWenn { get; set; }

    public Verlauf((string Von, string Bis) farben, bool waagerecht, float ecke = 999)
    {
        _shader ??= new Shader { Code = Code };
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("von", Color.FromHtml(farben.Von));
        _material.SetShaderParameter("bis", Color.FromHtml(farben.Bis));
        _material.SetShaderParameter("ecke", ecke);
        _material.SetShaderParameter("waagerecht", waagerecht);
        Material = _material;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        var sichtbar = ZeigenWenn?.Invoke() ?? true;
        if (sichtbar != Visible)
        {
            Visible = sichtbar;
        }
    }

    public override void _Draw()
    {
        _material.SetShaderParameter("groesse", Size);
        DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            QueueRedraw();
        }
    }
}

/// <summary>Logo-Ring der App (VerlaufRing voll, Dicke 5, Verlauf accent -> accent2 ab 12 Uhr im Uhrzeigersinn, Punkt 12 in accent2).</summary>
internal sealed partial class LogoRing : Control
{
    private readonly Color _a, _b;
    private readonly float _dicke, _punkt;

    /// <summary>Seitenleiste: Dicke 5, Punkt 12; schmaler Aufbau wie die App (MainView.Logo): Ring 30, Dicke 4, Punkt 10.</summary>
    public LogoRing(Palette p, float groesse, float dicke = 5, float punkt = 12)
    {
        _dicke = dicke;
        _punkt = punkt;
        _a = AppStil.F(p, "accent");
        _b = AppStil.F(p, "accent2");
        // der Grundring (ring_bg) lag ganz unter dem vollen Verlauf und war nie zu sehen (A 1.67.6: nicht mehr gezeichnet)
        CustomMinimumSize = new Vector2(groesse, groesse);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>
    /// A 1.67.6 (Weisung EE-W8 A5, Scrollen hakelt am Lenovo): der Ring ist EIN Dreiecksnetz mit Farben je Ecke (ein Zeichenaufruf).
    /// Vorher zeichnete er 96 einzelne geglaettete Boegen plus Grundring: gemessen 293 von 416 Zeichenaufrufen je Bild der Lernseite
    /// (LernStart --aufrufe-zerlegen), bei jedem Bild des Bildlaufs neu. Gleiches Aussehen: Verlauf accent -> accent2 ab 12 Uhr im
    /// Uhrzeigersinn, Dicke 5, Kanten geglaettet wie Godot (je Kante ein Saum von 1 Bildpunkt, aussen durchsichtig).
    /// </summary>
    public override void _Draw()
    {
        var g = Mathf.Min(Size.X, Size.Y);
        var dicke = _dicke;
        var mitte = Size / 2;
        var r = (g - dicke) / 2;
        if (AltFuerGegenprobe)
        {
            AltZeichnen(mitte, r, dicke);
        }
        else
        {
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), RingDreiecke, RingPunkte(mitte, r, dicke / 2), RingFarben(_a, _b));
        }
        DrawCircle(mitte, _punkt / 2, _b, true, -1, true);
    }

    /// <summary>Nur Gegenprobe der Bildlauf-Messung (LernStart <c>--logo-alt</c>): der Ring wie bis A 1.67.4 aus 96 Boegen.</summary>
    public static bool AltFuerGegenprobe { get; set; }

    private void AltZeichnen(Vector2 mitte, float r, float dicke)
    {
        for (var i = 0; i < Teile; i++)
        {
            var t0 = (float)i / Teile;
            var t1 = (float)(i + 1) / Teile;
            DrawArc(mitte, r, -Mathf.Pi / 2 + t0 * Mathf.Tau, -Mathf.Pi / 2 + t1 * Mathf.Tau + 0.01f, 3, _a.Lerp(_b, (t0 + t1) / 2), dicke, true);
        }
    }

    /// <summary>Teile des Rings (wie vorher 96 Boegen).</summary>
    private const int Teile = 96;

    /// <summary>Saum der Glaettung in Bildpunkten (Godot: FEATHER_SIZE 1).</summary>
    private const float Saum = 1;

    /// <summary>Je Teilstrich 4 Punkte von innen nach aussen: Saum innen, Band innen, Band aussen, Saum aussen.</summary>
    internal static Vector2[] RingPunkte(Vector2 mitte, float r, float halb)
    {
        var p = new Vector2[(Teile + 1) * 4];
        ReadOnlySpan<float> radien = [r - halb - Saum, r - halb, r + halb, r + halb + Saum];
        for (var i = 0; i <= Teile; i++)
        {
            // 0 = 12 Uhr, im Uhrzeigersinn (Godot: Winkel ab 3 Uhr, im Uhrzeigersinn bei y nach unten)
            var w = -Mathf.Pi / 2 + (float)i / Teile * Mathf.Tau;
            var d = new Vector2(Mathf.Cos(w), Mathf.Sin(w));
            for (var k = 0; k < 4; k++)
            {
                p[i * 4 + k] = mitte + d * radien[k];
            }
        }
        return p;
    }

    /// <summary>Farbe je Punkt: Verlauf von <paramref name="a"/> (12 Uhr) bis <paramref name="b"/> (wieder 12 Uhr), Saum durchsichtig.</summary>
    internal static Color[] RingFarben(Color a, Color b)
    {
        var f = new Color[(Teile + 1) * 4];
        for (var i = 0; i <= Teile; i++)
        {
            var c = a.Lerp(b, (float)i / Teile);
            f[i * 4] = c with { A = 0 };
            f[i * 4 + 1] = c;
            f[i * 4 + 2] = c;
            f[i * 4 + 3] = c with { A = 0 };
        }
        return f;
    }

    /// <summary>Je Teil drei Vierecke (Saum innen, Band, Saum aussen) zu je zwei Dreiecken.</summary>
    private static readonly int[] RingDreiecke = Dreiecke();

    private static int[] Dreiecke()
    {
        var d = new List<int>(Teile * 18);
        for (var i = 0; i < Teile; i++)
        {
            for (var k = 0; k < 3; k++)
            {
                int a = i * 4 + k, b = a + 1, c = a + 4, e = a + 5;
                d.AddRange([a, b, c, b, e, c]);
            }
        }
        return [.. d];
    }
}
