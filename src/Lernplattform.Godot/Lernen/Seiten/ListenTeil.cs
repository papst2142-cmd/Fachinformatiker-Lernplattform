using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn): Liste der AP1-/AP2-Szenarien und Testprojekte wie Views/ListenTeil der App: Suche (Titel oder Nummer), Filter
/// FACHBEREICH (nur Testprojekt), THEMA bzw. SCHWIERIGKEIT und STATUS, Zaehler, 15 Eintraege je Seite mit Farbstreifen und Haken,
/// Blaettern. Filtern und Blaettern rechnet <see cref="Listen"/> (Core); die Liste zeigt nur an. Godot-Bausteine: LineEdit,
/// OptionButton, PanelContainer als Klickflaeche (Fokus, Eingabe/Leertaste, Zeiger).
/// </summary>
internal sealed partial class ListenTeil : VBoxContainer
{
    /// <summary>CATEGORY_COLOR (Farbe des Streifens je Fachbereich, wie die Suche).</summary>
    public static readonly IReadOnlyDictionary<string, string> Farben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Fachbereiche.Netzwerk] = "cyan",
        [Fachbereiche.Sicherheit] = "pink",
        [Fachbereiche.Systeme] = "purple",
        [Fachbereiche.Wirtschaft] = "green",
        [Fachbereiche.Datenbanken] = "orange",
    };

    private readonly Palette _p;
    private readonly IReadOnlyList<Lerninhalt> _eintraege;
    private readonly Func<Lerninhalt, string> _unterzeile;
    private readonly Func<Dictionary<int, (string Status, string Stufe)>> _statiQuelle;
    private readonly Action<int> _gewaehlt;
    private readonly string _gruppenFeld;
    private readonly string _nomen;
    private readonly LineEdit _suche;
    private readonly OptionButton? _fachbereich;
    private readonly OptionButton _gruppe;
    private readonly OptionButton _status;
    private readonly Label _zaehler;
    private readonly VBoxContainer _zeilen = AppStil.Stapel(8);
    private readonly Label _leer;
    private readonly Label _seiteText;
    private readonly Button _zurueck;
    private readonly Button _weiter;
    private readonly LernText _nurText;
    private readonly Control _nurZeile;
    private HashSet<int>? _nur;
    private bool _setzen;

    public ListenTeil(Palette p, IReadOnlyList<Lerninhalt> eintraege, string gruppenFeld, string gruppenName, bool mitFachbereich, string nomen,
        Func<Lerninhalt, string> unterzeile, Func<Dictionary<int, (string Status, string Stufe)>> statiQuelle, Action<int> gewaehlt)
    {
        _p = p;
        _eintraege = eintraege;
        _gruppenFeld = gruppenFeld;
        _nomen = nomen;
        _unterzeile = unterzeile;
        _statiQuelle = statiQuelle;
        _gewaehlt = gewaehlt;
        AddThemeConstantOverride("separation", 6);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Gefiltert = [.. Enumerable.Range(0, eintraege.Count)];
        // TextBox der App: ueber die ganze Breite, card_alt
        _suche = LernTeile.Feld(p, SzenarienTexte.SucheHinweis, 0, 0);
        _suche.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _suche.TextChanged += _ => Neu();
        AddChild(_suche);
        if (mitFachbereich)
        {
            _fachbereich = Auswahl(SzenarienTexte.Fachbereich, Fachbereiche.Alle.Select(f => Fachbereiche.Kurzname[f]).Prepend(FragenStatus.Alle));
            AddChild(Ueberschrift(SzenarienTexte.Fachbereich));
            AddChild(_fachbereich);
        }
        _gruppe = Auswahl(gruppenName, Listen.Gruppenwerte(eintraege, gruppenFeld).Prepend(FragenStatus.Alle));
        AddChild(Ueberschrift(Beschriftungen.Gross(gruppenName)));
        AddChild(_gruppe);
        _status = Auswahl(SzenarienTexte.Status, Listen.StatusFilter);
        AddChild(Ueberschrift(SzenarienTexte.Status));
        AddChild(_status);
        // Welle A 1.15.0: Einschraenkung auf einen Pruefungsteil
        _nurText = new LernText("", AppStil.Klein, true, AppStil.F(p, "accent")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _nurZeile = FortschrittSeite.Abstand(_nurText, 12);
        _nurZeile.Visible = false;
        AddChild(_nurZeile);
        _zaehler = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "muted"));
        AddChild(Rand(_zaehler, 12, 2));
        AddChild(_zeilen);
        _leer = AppStil.Text(SzenarienTexte.KeineTreffer, AppStil.Normal, false, AppStil.F(p, "text_dim"));
        _leer.Visible = false;
        AddChild(_leer);
        _zurueck = Pfeil("←", SzenarienTexte.SeiteZurueck, -1);
        _weiter = Pfeil("→", SzenarienTexte.SeiteWeiter, 1);
        _seiteText = AppStil.Text("", AppStil.Normal, true, AppStil.F(p, "text_dim"));
        _seiteText.HorizontalAlignment = HorizontalAlignment.Center;
        _seiteText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var blaettern = new HBoxContainer();
        blaettern.AddThemeConstantOverride("separation", 0);
        blaettern.AddChild(_zurueck);
        blaettern.AddChild(_seiteText);
        blaettern.AddChild(_weiter);
        AddChild(Rand(blaettern, 10, 0));
    }

    /// <summary>Welle A 1.15.0: nur diese Positionen zeigen (null = alle); <paramref name="name"/> steht ueber der Liste.</summary>
    public void Nur(IEnumerable<int>? positionen, string? name)
    {
        _nur = positionen is null ? null : [.. positionen];
        _nurText.Neu(name is null ? "" : Beschriftungen.Einsetzen(Pruefungsteile.NurTeil, name));
        _nurZeile.Visible = _nur is not null;
        Neu();
    }

    /// <summary>Positionen nach Suche und Filtern (self.filtered).</summary>
    public List<int> Gefiltert { get; private set; }

    public Dictionary<int, (string Status, string Stufe)> Stati { get; private set; } = [];

    /// <summary>Seite ab 0.</summary>
    public int Seite { get; private set; }

    /// <summary>Markierte Position (self.active).</summary>
    public int? Aktiv { get; private set; }

    /// <summary>Wert der Status-Auswahl (fuer next_after).</summary>
    public string Status => Wert(_status);

    private static string Wert(OptionButton liste) => liste.Selected >= 0 ? liste.GetItemText(liste.Selected) : FragenStatus.Alle;

    private static MarginContainer Rand(Control c, int oben, int unten)
    {
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_top", oben);
        m.AddThemeConstantOverride("margin_bottom", unten);
        m.AddChild(c);
        return m;
    }

    private Control Ueberschrift(string text) => Rand(LernTeile.Beschriftung(text, _p), 10, 4);

    private OptionButton Auswahl(string name, IEnumerable<string> werte)
    {
        var liste = LernTeile.Themenliste(_p, name);
        liste.FitToLongestItem = false;
        liste.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        liste.CustomMinimumSize = new Vector2(0, 32);
        liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (var w in werte)
        {
            liste.AddItem(w);
        }
        liste.Selected = 0;
        liste.ItemSelected += _ =>
        {
            if (!_setzen)
            {
                Neu();
            }
        };
        return liste;
    }

    private Button Pfeil(string zeichen, string name, int schritt)
    {
        var knopf = LernTeile.Knopf(zeichen, false, _p);
        knopf.TooltipText = name;
        knopf.AccessibilityName = name;
        knopf.Pressed += () => Blaettern(schritt);
        return knopf;
    }

    private string Fachbereich()
    {
        if (_fachbereich is not null && Wert(_fachbereich) is var kurz && kurz != FragenStatus.Alle)
        {
            return Fachbereiche.Alle.FirstOrDefault(f => Fachbereiche.Kurzname[f] == kurz) ?? FragenStatus.Alle;
        }
        return FragenStatus.Alle;
    }

    /// <summary>refresh: Lernstand und Filter neu anwenden; ohne seiteBehalten zurueck auf Seite 1.</summary>
    public void Neu(bool seiteBehalten = false)
    {
        Stati = _statiQuelle();
        Gefiltert = Listen.Positionen(_eintraege, _suche.Text, Fachbereich(), _gruppenFeld, Wert(_gruppe), Status, Stati);
        if (_nur is { } nur)
        {
            Gefiltert = [.. Gefiltert.Where(nur.Contains)];
        }
        if (!seiteBehalten)
        {
            Seite = 0;
        }
        Zeichnen();
    }

    /// <summary>turn: eine Seite vor oder zurueck.</summary>
    public void Blaettern(int schritt)
    {
        Seite += schritt;
        Zeichnen();
    }

    /// <summary>show: Position markieren und zu ihrer Seite blaettern; passt sie nicht zu den Filtern, werden diese zurueckgesetzt.</summary>
    public void Zeigen(int position)
    {
        Aktiv = position;
        Stati = _statiQuelle();
        if (!Gefiltert.Contains(position))
        {
            if (_nur is not null && !_nur.Contains(position))
            {
                _nur = null;
                _nurZeile.Visible = false;
            }
            _setzen = true;
            _suche.Text = "";
            if (_fachbereich is not null)
            {
                _fachbereich.Selected = 0;
            }
            _gruppe.Selected = 0;
            _status.Selected = 0;
            _setzen = false;
            Gefiltert = Listen.Positionen(_eintraege, "", FragenStatus.Alle, _gruppenFeld, FragenStatus.Alle, FragenStatus.Alle, Stati);
            if (_nur is { } nur)
            {
                Gefiltert = [.. Gefiltert.Where(nur.Contains)];
            }
        }
        Seite = Gefiltert.IndexOf(position) / Listen.Seitengroesse;
        Zeichnen();
    }

    /// <summary>next_after der aktuellen Auswahl.</summary>
    public int NaechsteNach(int position) => Listen.NaechsteNach(position, Gefiltert, _eintraege.Count, Status, Stati);

    private void Zeichnen()
    {
        var (sichtbar, seite, seiten) = Listen.Seite(Gefiltert, Seite);
        Seite = seite;
        foreach (var kind in _zeilen.GetChildren())
        {
            _zeilen.RemoveChild(kind);
            kind.QueueFree();
        }
        _leer.Visible = sichtbar.Count == 0;
        foreach (var position in sichtbar)
        {
            _zeilen.AddChild(Zeile(position));
        }
        _zaehler.Text = SzenarienTexte.ZaehlerText(Gefiltert.Count, _eintraege.Count, _nomen);
        _seiteText.Text = SzenarienTexte.SeiteText(seite, seiten);
        _zurueck.Disabled = seite <= 0;
        _weiter.Disabled = seite >= seiten - 1;
    }

    private PanelContainer Zeile(int position)
    {
        var eintrag = _eintraege[position];
        var (status, stufe) = Stati.TryGetValue(position, out var s) ? s : (FragenStatus.Offen, "");
        var aktiv = position == Aktiv;
        // halbfett der App steht in Godot fett (nur normal und fett vorhanden, Abweichungsliste)
        var titelText = SzenarienTexte.Eintrag(position, eintrag.Titel ?? "", status == FragenStatus.Fertig);
        var titel = new LernText(titelText, AppStil.Normal, true, AppStil.F(_p, aktiv ? "text" : "text_dim")) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var unterText = SzenarienTexte.Unterzeile(_unterzeile(eintrag), status);
        var unter = new LernText(unterText, AppStil.Klein, false, LernTeile.Farbe(_p, stufe.Length > 0 ? stufe : status)) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var spalte = FortschrittSeite.Stapel(2, titel, unter);
        spalte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var streifen = new Streifen(AppStil.F(_p, Farben.GetValueOrDefault(eintrag.Fachbereich ?? "", "muted")));
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        inhalt.AddThemeConstantOverride("separation", 0);
        inhalt.AddChild(streifen);
        inhalt.AddChild(spalte);
        var zeile = new PanelContainer
        {
            FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            AccessibilityName = titelText + ", " + unterText,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        zeile.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, aktiv ? "card_hi" : "card_alt"), AppStil.F(_p, aktiv ? "purple" : "border"), 1, 12, 10, 8));
        zeile.AddChild(inhalt);
        foreach (var t in (Control[])[titel, unter, spalte])
        {
            t.MouseFilter = MouseFilterEnum.Ignore;
        }
        zeile.GuiInput += e =>
        {
            if (FingerWischen.Tippen(e))   // EE-W52: Wischen ist kein Tippen
            {
                zeile.AcceptEvent();
                _gewaehlt(position);
            }
        };
        // A 1.69.1 (EE-W62k): Controller und Tastatur wie ein Knopf (Fokusring, ui_accept; vorher nur Enter/Leertaste)
        Klickflaeche.Bedienbar(zeile, _p, 12, () => _gewaehlt(position));
        return zeile;
    }

    /// <summary>Farbstreifen 4 breit, Ecken 2, Rand oben/unten 2 und rechts 10 (Border der App).</summary>
    private sealed partial class Streifen(Color farbe) : Control
    {
        public override Vector2 _GetMinimumSize() => new(4 + 10, 0);

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            var kasten = new StyleBoxFlat { BgColor = farbe, AntiAliasing = true };
            kasten.SetCornerRadiusAll(2);
            DrawStyleBox(kasten, new Rect2(0, 2, 4, Size.Y - 4));
        }
    }
}
