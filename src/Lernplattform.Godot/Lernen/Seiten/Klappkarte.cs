using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Klappkarte und Gruppe der Optionen wie Views/Klappkarte der App (eigenes Aussehen, kein Fluent-Expander).
/// <para><b>Karte</b> (<c>Klappkarte.Bauen</c>): ganze Karte (card, Rand border, Ecken 16, Innenabstand 16); Kopf als Knopf ohne Flaeche
/// (10 oben und unten, Ecken 8) mit Pfeil 28 in der Akzentfarbe (arrow_right zu, arrow_drop_down offen), Strich 4 x 14, Titel in
/// Grossbuchstaben (Winzig fett, Akzent) mit Kurzzeile darunter (Winzig muted) und rechts "aufklappen"/"zuklappen" (Klein fett
/// text_dim, Rand 8 links; ab 160 % unter Titel und Kurzzeile); Inhalt 12 unter dem Kopf.</para>
/// <para><b>Gruppe</b> (<c>Klappkarte.Gruppe</c>): Kopf als Knopf mit Flaeche card_hi, Rand 1 border, Ecken 12, Innenabstand 4/10;
/// Pfeil 28 und Titel (Klein fett) in der Farbe der Gruppe, darunter die Namen der Karten (Winzig muted, umbrechend), rechts
/// "aufklappen"/"zuklappen" (Rand 8 links, 4 rechts); Inhalt mit Rand 10 oben und 4 unten. Spalten je 6 auseinander.</para>
/// Godot-Bausteine: Button (ganze Kopfflaeche anklickbar, Fokus, Name fuer Bildschirmleser), Container, TextureRect.
/// </summary>
internal sealed partial class Klappkarte : VBoxContainer
{
    /// <summary>Material-Zeichen arrow_right / arrow_drop_down (fisi_symbole.otf der App, Material Icons Apache-2.0), Raster 24.</summary>
    private const string PfeilRechts = "M10 17l5-5-5-5v10z";
    private const string PfeilUnten = "M7 10l5 5 5-5z";

    private readonly Palette _p;
    private readonly bool _gruppe;
    private readonly string _titel;
    private readonly Color _akzent;
    private readonly Button _kopf;
    private readonly TextureRect _pfeil;
    private readonly Label _zustand;
    private readonly MarginContainer _koerper;
    private Func<Control>? _bauen;

    private Klappkarte(Palette p, bool gruppe, string titel, Control texte, Control? inhalt, string akzent)
    {
        (_p, _gruppe, _titel) = (p, gruppe, titel);
        _akzent = AppStil.F(p, akzent);
        AddThemeConstantOverride("separation", 0);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _pfeil = new TextureRect
        {
            CustomMinimumSize = new Vector2(28, 28), StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
        };
        _zustand = AppStil.Zeile("", AppStil.Klein, true, AppStil.F(p, "text_dim"));
        _zustand.MouseFilter = MouseFilterEnum.Ignore;
        var zustandRand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        texte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        texte.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        texte.MouseFilter = MouseFilterEnum.Ignore;
        zustandRand.AddChild(_zustand);
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddThemeConstantOverride("separation", 6);
        zeile.AddChild(_pfeil);
        if (!gruppe)
        {
            // Strich 4 x 14, Ecken 2, mittig
            var strich = new Panel { CustomMinimumSize = new Vector2(4, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            var s = new StyleBoxFlat { BgColor = _akzent };
            s.SetCornerRadiusAll(2);
            strich.AddThemeStyleboxOverride("panel", s);
            zeile.AddChild(strich);
        }
        zeile.AddChild(texte);
        // Ab 160 % steht "aufklappen"/"zuklappen" unter Titel und Kurzzeile (Schrift.Gross der App)
        var unten = AppStil.Faktor >= 1.6;
        zustandRand.AddThemeConstantOverride("margin_left", unten ? 0 : 8);
        zustandRand.AddThemeConstantOverride("margin_right", gruppe ? 4 : 0);
        if (unten && texte is Container stapel)
        {
            zustandRand.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            stapel.AddChild(zustandRand);
        }
        else
        {
            zeile.AddChild(zustandRand);
        }
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        var (links, oben) = gruppe ? (5, 11) : (1, 11);   // Rand 1 (Fluent-Button, bei der Karte durchsichtig) plus Innenabstand 4/10 bzw. 0/10
        rand.AddThemeConstantOverride("margin_left", links);
        rand.AddThemeConstantOverride("margin_right", links);
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddThemeConstantOverride("margin_bottom", oben);
        rand.AddChild(zeile);
        _kopf = new Button { FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _kopf.AddChild(rand);
        rand.SetAnchorsPreset(LayoutPreset.FullRect);
        // Kopf so hoch wie sein Inhalt (Titel und Kurzzeile koennen umbrechen)
        rand.MinimumSizeChanged += () => _kopf.CustomMinimumSize = new Vector2(0, rand.GetCombinedMinimumSize().Y);
        _kopf.Pressed += () => Offen = !Offen;
        var kopfStil = gruppe
            ? LernThema.Kasten(AppStil.F(p, "card_hi"), AppStil.F(p, "border"), 1, 12, 0)
            : LernThema.Kasten(Colors.Transparent, Colors.Transparent, 0, 8, 0);
        AppStil.Flaechen(_kopf, kopfStil);
        _koerper = new MarginContainer { Visible = false };
        _koerper.AddThemeConstantOverride("margin_top", gruppe ? 10 : 12);
        _koerper.AddThemeConstantOverride("margin_bottom", gruppe ? 4 : 0);
        if (inhalt is not null)
        {
            inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _koerper.AddChild(inhalt);
        }
        if (gruppe)
        {
            AddChild(_kopf);
            AddChild(_koerper);
        }
        else
        {
            var spalte = new VBoxContainer();
            spalte.AddThemeConstantOverride("separation", 0);
            spalte.AddChild(_kopf);
            spalte.AddChild(_koerper);
            var karte = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            karte.AddThemeStyleboxOverride("panel", LernThema.Kasten(AppStil.F(p, "card"), AppStil.F(p, "border"), 1, 16, 16));
            karte.AddChild(spalte);
            AddChild(karte);
        }
        Zeigen();
    }

    /// <summary>Klappkarte eines Bereichs (Titel in Grossbuchstaben, Kurzzeile darunter).</summary>
    public static Klappkarte Bauen(Palette p, string titel, Label? unter, Control? inhalt, string akzent)
    {
        var texte = new VBoxContainer();
        texte.AddThemeConstantOverride("separation", 2);
        texte.AddChild(AppStil.Text(Beschriftungen.Gross(titel), AppStil.Winzig, true, AppStil.F(p, akzent)));
        if (unter is not null)
        {
            texte.AddChild(unter);
        }
        return new Klappkarte(p, false, titel, texte, inhalt, akzent);
    }

    /// <summary>
    /// Wie oben, der Inhalt wird aber erst beim ersten Aufklappen gebaut (U4, EE-W34: die Optionen-Seite baute alle Karten sofort und
    /// haengte alle Knoten in den Baum, Messpunkt seite_settings rot). Zugeklappt kostet die Karte nur ihren Kopf.
    /// </summary>
    public static Klappkarte Bauen(Palette p, string titel, Label? unter, Func<Control> inhaltBauen, string akzent)
    {
        var karte = Bauen(p, titel, unter, (Control?)null, akzent);
        karte._bauen = inhaltBauen;
        return karte;
    }

    /// <summary>true, sobald der Inhalt gebaut ist (Proben).</summary>
    public bool Gebaut => _bauen is null;

    /// <summary>Gruppe der Optionen (Titel wie gegeben, darunter die Namen der Karten).</summary>
    public static Klappkarte Gruppe(Palette p, string titel, string unter, Control inhalt, string akzent)
    {
        var texte = new VBoxContainer();
        texte.AddThemeConstantOverride("separation", 2);
        texte.AddChild(AppStil.Text(titel, AppStil.Klein, true, AppStil.F(p, akzent)));
        texte.AddChild(AppStil.Text(unter, AppStil.Winzig, false, AppStil.F(p, "muted")));
        return new Klappkarte(p, true, titel, texte, inhalt, akzent);
    }

    /// <summary>Wird nach dem Auf- oder Zuklappen gemeldet (true = offen).</summary>
    public event Action<bool>? Geklappt;

    /// <summary>Kopf (Proben: Name fuer Bildschirmleser).</summary>
    public Button Kopf => _kopf;

    public bool Offen
    {
        get => _koerper.Visible;
        set
        {
            if (_koerper.Visible == value)
            {
                return;
            }
            if (value && _bauen is { } bauen)
            {
                _bauen = null;
                var inhalt = bauen();
                inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                _koerper.AddChild(inhalt);
            }
            _koerper.Visible = value;
            Zeigen();
            Geklappt?.Invoke(value);
        }
    }

    private void Zeigen()
    {
        var offen = _koerper.Visible;
        _pfeil.Texture = LernSymbol.Pfad(offen ? PfeilUnten : PfeilRechts, _akzent, 28);
        _zustand.Text = offen ? KlappTexte.Zuklappen : KlappTexte.Aufklappen;
        _kopf.AccessibilityName = KlappTexte.Name(_titel, offen);
    }
}
