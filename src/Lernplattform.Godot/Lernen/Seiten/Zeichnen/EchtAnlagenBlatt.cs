using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten.Zeichnen;

// U3 (GU 73): Blaetter der neuen Anlagen wie Views/EchtAnlagenBlatt.cs der App (A 1.20.0, Weisung P12-446), mit Godot-Bausteinen
// nachgebaut (VBox/HFlow statt StackPanel/WrapPanel, GridContainer statt Grid, ScrollContainer statt ScrollViewer, PanelContainer mit
// StyleBoxFlat statt Border). Masse, Farben und Texte wie die App. Godot gegen Eigenbau: Godot ordnet und rollt; eigener Code nur fuer
// die Markierung der Zeile und die Zeilenflaechen der CSV-Tabelle (die App legt dafuer Border ueber mehrere Spalten, das kann
// GridContainer nicht: hier gezeichnet). In diesem Ordner gewinnen die eigenen Typen (Point, Rect, Size) vor denen aus "using Godot".

/// <summary>
/// Blaetter der neuen Anlagen: ein dunkler Kasten mit Zeilennummern am Rand (<see cref="ZeilenKasten"/>) fuer die Code-Anlage eines
/// Schreibtischtests (mit gelb markierter Zeile), die Ausgabe (Eingabezeilen gruen und fett) und den Datenauszug (CSV "Wie im Beleg"
/// oder "Als Tabelle", JSON). Nie umgebrochen, seitlich wischen; "Groß öffnen" (<see cref="AnlageGross"/>) fuer Ausgabe und Datenauszug.
/// </summary>
internal static class EchtAnlagenBlatt
{
    /// <summary>Code-Anlage eines Schreibtischtests: Zeilennummern am Rand, Markierung der Zeile des gewaehlten Schritts.</summary>
    public static CodeBlatt Code(Palette p, EchtAnlage anlage) => new(p, anlage);

    /// <summary>Ausgabe-Anlage mit Hinweis und den Knoepfen "Groß öffnen" und "Als Text vorlesen".</summary>
    public static VBoxContainer Ausgabe(Palette p, EchtAnlage anlage, Action<EchtAnlage>? gross, bool vorlesenOffen = false)
    {
        var teil = AppStil.Stapel(8);
        teil.AddChild(AusgabeKasten(p, anlage));
        teil.AddChild(AppStil.Text(anlage.Eingaben.Count > 0 ? EchtTexte.AusgabeHinweis : EchtTexte.AusgabeHinweisOhne, AppStil.Klein, false,
            AppStil.F(p, "muted")));
        var vorlesen = AppStil.Stapel(2);
        vorlesen.Visible = vorlesenOffen;
        foreach (var zeile in Vorlesetext(anlage))
        {
            vorlesen.AddChild(new LernText(zeile, AppStil.Klein, false, AppStil.F(p, "text_soft")));
        }
        var knopfVorlesen = LernTeile.Knopf(vorlesenOffen ? EchtTexte.VorlesenAus : EchtTexte.Vorlesen, false, p);
        knopfVorlesen.Pressed += () =>
        {
            vorlesen.Visible = !vorlesen.Visible;
            var name = vorlesen.Visible ? EchtTexte.VorlesenAus : EchtTexte.Vorlesen;
            knopfVorlesen.Text = name;
            knopfVorlesen.AccessibilityName = name;
            // Abweichung: die App sagt die Zeilen zusaetzlich ueber Ansage.Sagen an; der Godot-Teil hat (noch) keine Ansage, der Text
            // steht sichtbar und fuer den Screenreader lesbar darunter
        };
        var knoepfe = AppStil.Umbruch();
        if (gross is not null)
        {
            knoepfe.AddChild(GrossKnopf(p, () => gross(anlage)));
        }
        knoepfe.AddChild(knopfVorlesen);
        teil.AddChild(knoepfe);
        teil.AddChild(vorlesen);
        return teil;
    }

    /// <summary>Kasten der Ausgabe (auch im grossen Blatt).</summary>
    public static ZeilenKasten AusgabeKasten(Palette p, EchtAnlage anlage) =>
        new(p, anlage.Zeilen.Select((z, i) => (Nummer(i + 1), z, anlage.Eingaben.Contains(i + 1) ? Stil.Eingabe : Stil.Normal)).ToList(),
            Beschriftungen.Einsetzen(EchtTexte.Anlage, anlage.Nr, anlage.Titel));

    /// <summary>Zeilen zum Vorlesen ("Zeile 1, Eingabe: …").</summary>
    public static IReadOnlyList<string> Vorlesetext(EchtAnlage anlage) => anlage.Zeilen
        .Select((z, i) => Beschriftungen.Einsetzen(anlage.Eingaben.Contains(i + 1) ? EchtTexte.VorlesenEingabe : EchtTexte.VorlesenZeile, i + 1,
            z.Trim().Length == 0 ? EchtTexte.VorlesenLeer : z.Trim()))
        .ToList();

    /// <summary>
    /// Datenauszug: CSV mit Umschalter "Wie im Beleg" / "Als Tabelle" (<paramref name="tabelle"/>, gemerkt ueber
    /// <paramref name="umgeschaltet"/>), JSON mit Zeilennummern; dazu "Groß öffnen".
    /// </summary>
    public static VBoxContainer Daten(Palette p, EchtAnlage anlage, bool tabelle, Action<bool> umgeschaltet, Action<EchtAnlage>? gross)
    {
        var teil = AppStil.Stapel(8);
        // ContentControl der App: ein Platz, dessen Inhalt beim Umschalten ersetzt wird
        var inhalt = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        void Setzen(bool an)
        {
            foreach (var alt in inhalt.GetChildren())
            {
                inhalt.RemoveChild(alt);
                alt.QueueFree();
            }
            inhalt.AddChild(DatenInhalt(p, anlage, an));
        }
        if (anlage.DatenFormat == EchtDaten.Csv)
        {
            teil.AddChild(Umschalter(p, tabelle, an =>
            {
                Setzen(an);
                umgeschaltet(an);
            }));
        }
        Setzen(tabelle);
        teil.AddChild(inhalt);
        teil.AddChild(AppStil.Text(DatenAngabe(anlage), AppStil.Klein, false, AppStil.F(p, "muted")));
        if (gross is not null)
        {
            teil.AddChild(GrossKnopf(p, () => gross(anlage)));
        }
        return teil;
    }

    /// <summary>Unterzeile eines Datenauszugs ("6 Zeilen · 6 Spalten · Zeile 1 = Kopf").</summary>
    public static string DatenAngabe(EchtAnlage anlage) => anlage.DatenFormat == EchtDaten.Csv
        ? Beschriftungen.Einsetzen(EchtTexte.CsvAngabe, anlage.Felder.Count, anlage.Felder[0].Count)
        : anlage.Fehlerhaft ? EchtTexte.JsonFehlerhaft : EchtTexte.JsonHinweis;

    /// <summary>Inhalt eines Datenauszugs: Rohtext mit Zeilennummern oder (CSV) die Tabelle.</summary>
    public static Control DatenInhalt(Palette p, EchtAnlage anlage, bool tabelle) => anlage.DatenFormat == EchtDaten.Csv && tabelle
        ? new CsvTabelle(p, anlage)
        : new ZeilenKasten(p, anlage.Zeilen.Select((z, i) => (Nummer(i + 1), z, Stil.Normal)).ToList(),
            Beschriftungen.Einsetzen(EchtTexte.Anlage, anlage.Nr, anlage.Titel));

    /// <summary>Zwei Knoepfe "Wie im Beleg" / "Als Tabelle" (gewaehlt mit Rand in Cyan wie im Entwurf).</summary>
    public static HFlowContainer Umschalter(Palette p, bool tabelle, Action<bool> gewechselt)
    {
        var reihe = AppStil.Umbruch();
        var beleg = Pille(p, EchtTexte.WieImBeleg);
        var tab = Pille(p, EchtTexte.AlsTabelle);
        void Zeigen(bool an)
        {
            PilleSetzen(p, beleg, !an);
            PilleSetzen(p, tab, an);
        }
        Zeigen(tabelle);
        beleg.Pressed += () =>
        {
            Zeigen(false);
            gewechselt(false);
        };
        tab.Pressed += () =>
        {
            Zeigen(true);
            gewechselt(true);
        };
        reihe.AddChild(beleg);
        reihe.AddChild(tab);
        return reihe;
    }

    /// <summary>Kleine Pille mit Rand (Umschalter und A−/A+ im grossen Blatt): card_alt, Rand 1 border_hi, Ecken 16, Innen 14/4, Normal.</summary>
    public static Button Pille(Palette p, string text, string? name = null)
    {
        // Text ohne Umbruch: ein umbrechender Knopf in einer HFlow-Zeile faellt in Godot auf Breite 0 (die Texte sind kurz)
        var knopf = new Button { Text = text, AutowrapMode = TextServer.AutowrapMode.Off, AccessibilityName = name ?? text };
        AppStil.Schrift(knopf, AppStil.Normal, false);
        AppStil.SchriftFarbe(knopf, AppStil.F(p, "text"));
        PilleSetzen(p, knopf, false, ansagen: false);
        return knopf;
    }

    private static void PilleSetzen(Palette p, Button knopf, bool gewaehlt, bool ansagen = true)
    {
        var kasten = gewaehlt
            ? AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "cyan"), 2, 16, 13, 3)
            : AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border_hi"), 1, 16, 14, 4);
        AppStil.Flaechen(knopf, AppStil.PillenKasten(kasten), null, p);
        if (ansagen)
        {
            // Screenreader: gewaehlt ansagen
            knopf.AccessibilityName = gewaehlt ? knopf.Text + ", gewählt" : knopf.Text;
        }
    }

    /// <summary>Knopf "Groß öffnen".</summary>
    public static Button GrossKnopf(Palette p, Action oeffnen)
    {
        var knopf = LernTeile.Knopf(EchtTexte.GrossOeffnen, false, p);
        knopf.AccessibilityName = EchtTexte.GrossOeffnenName;
        knopf.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        knopf.Pressed += oeffnen;
        return knopf;
    }

    internal static string Nummer(int n) => n.ToString(CultureInfo.InvariantCulture);

    /// <summary>Platz fuer die waagrechte Scrollleiste unter der letzten Zeile (Dialog.RandFuerLeiste der App).</summary>
    internal const int RandFuerLeiste = 12;

    private static FontVariation? _festFett;

    /// <summary>
    /// Festbreite fett: die App hat nur JetBrains Mono Regular und laesst Avalonia fett nachbilden; hier Godots eigenes Mittel
    /// (FontVariation.VariationEmbolden). Die Strichstaerke kann von der App leicht abweichen.
    /// </summary>
    internal static Font FestFett => _festFett ??= new FontVariation { BaseFont = RechnerTeile.Festbreite, VariationEmbolden = 0.6f };

    /// <summary>Zeile in fester Zeichenbreite, nie umgebrochen (TextBlock mit Festbreite.Schrift, Groesse Normal).</summary>
    internal static Label FestZeile(string text, Color farbe, bool fett)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.Off, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontOverride("font", fett ? FestFett : RechnerTeile.Festbreite);
        l.AddThemeFontSizeOverride("font_size", AppStil.G(AppStil.Normal));
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }

    /// <summary>Rand um ein Kind (Border.Padding der App).</summary>
    internal static MarginContainer Rand(Control kind, int links, int oben, int rechts, int unten)
    {
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        m.AddThemeConstantOverride("margin_left", links);
        m.AddThemeConstantOverride("margin_top", oben);
        m.AddThemeConstantOverride("margin_right", rechts);
        m.AddThemeConstantOverride("margin_bottom", unten);
        m.AddChild(kind);
        return m;
    }

    public enum Stil
    {
        Normal,
        Eingabe,
    }
}

/// <summary>
/// Dunkler Kasten mit Zeilennummern am Rand (grau, rechtsbuendig) und Text in fester Zeichenbreite, nie umgebrochen. Ist er zu
/// breit, laesst er sich seitlich wischen ("→ wischen" darunter, Platz fuer die Leiste unter der letzten Zeile).
/// </summary>
internal sealed partial class ZeilenKasten : VBoxContainer
{
    private readonly Palette _p;
    private readonly GridContainer _raster = new() { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly MarginContainer _innen;
    private readonly ScrollContainer _rollen;
    private readonly PanelContainer _kasten;
    private readonly Label _hinweis;
    private readonly List<(Control Zeile, Label Nummer)> _zeilen = [];
    private int _markiert = -1;

    public ZeilenKasten(Palette p, IReadOnlyList<(string Nummer, string Text, EchtAnlagenBlatt.Stil Stil)> zeilen, string name)
    {
        _p = p;
        AddThemeConstantOverride("separation", 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _raster.AddThemeConstantOverride("h_separation", 0);
        _raster.AddThemeConstantOverride("v_separation", 0);
        for (var i = 0; i < zeilen.Count; i++)
        {
            var (nr, text, stil) = zeilen[i];
            var nummer = EchtAnlagenBlatt.FestZeile(nr, AppStil.F(p, "muted"), false);
            nummer.HorizontalAlignment = HorizontalAlignment.Right;
            _raster.AddChild(EchtAnlagenBlatt.Rand(nummer, 0, 1, 14, 1));
            var eingabe = stil == EchtAnlagenBlatt.Stil.Eingabe;
            var inhalt = EchtAnlagenBlatt.FestZeile(text, AppStil.F(p, eingabe ? "green" : "text"), eingabe);
            var inhaltRand = EchtAnlagenBlatt.Rand(inhalt, 0, 1, 0, 1);
            // Spalte "*" der App: der Text nimmt den Rest der Breite
            inhaltRand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _raster.AddChild(inhaltRand);
            _zeilen.Add((inhaltRand, nummer));
        }
        _innen = EchtAnlagenBlatt.Rand(_raster, 0, 0, 0, 0);
        _innen.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rollen = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _rollen.AddChild(_innen);
        _kasten = new PanelContainer { ClipContents = true, AccessibilityName = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "bg"), AppStil.F(p, "border"), 1, 10, 14, 10));
        _kasten.AddChild(_rollen);
        // Markierung ueber der Flaeche des Kastens, unter dem Text (die App legt gelbe Border mit Rand -14 hinter die Zeile)
        _kasten.Draw += Markierung;
        _hinweis = AppStil.Text(RechnerTexte.Wischen, AppStil.Klein, false, AppStil.F(p, "muted"));
        _hinweis.HorizontalAlignment = HorizontalAlignment.Right;
        _hinweis.Visible = false;
        AddChild(_kasten);
        AddChild(_hinweis);
        _rollen.Resized += Pruefen;
        _innen.MinimumSizeChanged += Pruefen;
        _raster.Resized += _kasten.QueueRedraw;
        // vor dem ersten Anordnen markiert (neues Blatt mit gemerkter Zeile): erst nach dem Anordnen stehen die Zeilen an ihrem Platz
        _raster.SortChildren += _kasten.QueueRedraw;
        _rollen.Resized += _kasten.QueueRedraw;
    }

    /// <summary>Der seitlich verschiebbare Bereich.</summary>
    public ScrollContainer Rollen => _rollen;

    /// <summary>Steht "→ wischen" darunter?</summary>
    public bool WischHinweis => _hinweis.Visible;

    /// <summary>Markierte Zeile (Index ab 0, -1 = keine).</summary>
    public int Markiert => _markiert;

    /// <summary>Zeile (Index ab 0) gelb markieren, -1 = keine.</summary>
    public void Markieren(int index)
    {
        if (_markiert >= 0)
        {
            var n = _zeilen[_markiert].Nummer;
            n.AddThemeColorOverride("font_color", AppStil.F(_p, "muted"));
            n.AddThemeFontOverride("font", RechnerTeile.Festbreite);
        }
        _markiert = index >= 0 && index < _zeilen.Count ? index : -1;
        if (_markiert >= 0)
        {
            var n = _zeilen[_markiert].Nummer;
            n.AddThemeColorOverride("font_color", AppStil.F(_p, "yellow"));
            n.AddThemeFontOverride("font", EchtAnlagenBlatt.FestFett);
        }
        _kasten.QueueRedraw();
    }

    /// <summary>Flaeche (gelb, Deckkraft 0,18) ueber die ganze Breite des Kastens und Strich 4 breit am linken Innenrand (Rand -14).</summary>
    private void Markierung()
    {
        if (_markiert < 0)
        {
            return;
        }
        var zeile = _zeilen[_markiert].Zeile;
        var oben = zeile.GlobalPosition.Y - _kasten.GlobalPosition.Y;
        var gelb = AppStil.F(_p, "yellow");
        var innenLinks = _rollen.GlobalPosition.X - _kasten.GlobalPosition.X;
        _kasten.DrawRect(new Rect2(innenLinks - 14, oben, _rollen.Size.X + 28, zeile.Size.Y), new Color(gelb, gelb.A * 0.18f));
        _kasten.DrawRect(new Rect2(innenLinks - 14, oben, 4, zeile.Size.Y), gelb);
    }

    private void Pruefen()
    {
        var wischen = _innen.GetCombinedMinimumSize().X > _rollen.Size.X + 0.5f;
        if (_hinweis.Visible != wischen)
        {
            _hinweis.Visible = wischen;
            _innen.AddThemeConstantOverride("margin_bottom", wischen ? EchtAnlagenBlatt.RandFuerLeiste : 0);
        }
    }
}

/// <summary>Code-Anlage eines Schreibtischtests: Kasten mit Zeilennummern und darunter "Markiert: Zeile 4 (gehört zu deinem Schritt 9)".</summary>
internal sealed partial class CodeBlatt : VBoxContainer
{
    private readonly ZeilenKasten _kasten;
    private readonly Label _markiert;
    private readonly IReadOnlyDictionary<int, int> _nummern;

    public CodeBlatt(Palette p, EchtAnlage anlage)
    {
        AddThemeConstantOverride("separation", 8);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _nummern = EchtSchreibtisch.Zeilennummern(anlage);
        var zeilen = anlage.Zeilen.Select((z, i) =>
        {
            var nr = _nummern.FirstOrDefault(p => p.Value == i);
            if (_nummern.Values.Contains(i))
            {
                // Nummer aus dem Text an den Rand (der Text der Zeile bleibt sonst genau gleich)
                var rest = z.TrimStart();
                rest = rest[EchtAnlagenBlatt.Nummer(nr.Key).Length..];
                rest = rest.StartsWith("  ", StringComparison.Ordinal) ? rest[2..] : rest.TrimStart(' ');
                return (EchtAnlagenBlatt.Nummer(nr.Key), rest, EchtAnlagenBlatt.Stil.Normal);
            }
            return ("", z, EchtAnlagenBlatt.Stil.Normal);
        }).ToList();
        _kasten = new ZeilenKasten(p, zeilen, Beschriftungen.Einsetzen(EchtTexte.Anlage, anlage.Nr, anlage.Titel));
        _markiert = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "muted"));
        _markiert.Visible = false;
        AddChild(_kasten);
        AddChild(_markiert);
    }

    public ZeilenKasten Kasten => _kasten;

    public string MarkiertText => _markiert.Visible ? _markiert.Text : "";

    /// <summary>Zeile <paramref name="zeile"/> des Codes markieren (Schritt ab 0); unbekannte Zeile = keine Markierung.</summary>
    public void Markieren(int zeile, int schritt)
    {
        if (!_nummern.TryGetValue(zeile, out var index))
        {
            _kasten.Markieren(-1);
            _markiert.Visible = false;
            return;
        }
        _kasten.Markieren(index);
        _markiert.Text = Beschriftungen.Einsetzen(EchtTexte.CodeMarkiert, zeile, schritt + 1);
        _markiert.Visible = true;
    }
}

/// <summary>CSV als Tabelle: Spalte "Zeile" (Nummer im Beleg), Kopf fett, leere Felder als "(leer)"; zu breit = wischen mit Zahl der verdeckten Spalten.</summary>
internal sealed partial class CsvTabelle : VBoxContainer
{
    private readonly Palette _p;
    private readonly GridContainer _raster = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly MarginContainer _innen;
    private readonly ScrollContainer _rollen;
    private readonly Label _hinweis;
    private readonly int _spalten;

    public CsvTabelle(Palette p, EchtAnlage anlage)
    {
        _p = p;
        AddThemeConstantOverride("separation", 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _spalten = anlage.Felder[0].Count;
        // Spalten "Zeile" und je Feld eine (Auto); die Spalte "*" der App ist hier der Rest der Breite rechts (Raster fuellt die Breite)
        _raster.Columns = _spalten + 1;
        _raster.AddThemeConstantOverride("h_separation", 0);
        _raster.AddThemeConstantOverride("v_separation", 0);
        for (var z = 0; z < anlage.Felder.Count; z++)
        {
            var nummer = AppStil.Zeile(z == 0 ? EchtTexte.SchreibtischZeile : EchtAnlagenBlatt.Nummer(z + 1), AppStil.Normal, z == 0,
                AppStil.F(p, z == 0 ? "text" : "muted"));
            nummer.HorizontalAlignment = HorizontalAlignment.Right;
            Setzen(nummer);
            for (var s = 0; s < _spalten; s++)
            {
                var wert = anlage.Felder[z][s];
                var leer = wert.Trim().Length == 0;
                Setzen(AppStil.Zeile(leer ? EchtTexte.DatenLeer : wert, AppStil.Normal, z == 0,
                    AppStil.F(p, z == 0 ? "text" : leer ? "muted" : "text")));
            }
        }
        // Zeilenflaechen der App (Border ueber alle Spalten): Kopf card_hi, unter jeder Zeile ein Strich 1 in border
        _raster.Draw += Zeilen;
        _innen = EchtAnlagenBlatt.Rand(_raster, 0, 0, 0, 0);
        _innen.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rollen = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AccessibilityName = Beschriftungen.Einsetzen(EchtTexte.Anlage, anlage.Nr, anlage.Titel),
        };
        _rollen.AddChild(_innen);
        _hinweis = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "muted"));
        _hinweis.HorizontalAlignment = HorizontalAlignment.Right;
        _hinweis.Visible = false;
        AddChild(_rollen);
        AddChild(_hinweis);
        _rollen.GetHScrollBar().ValueChanged += _ => Pruefen();
        _rollen.Resized += Pruefen;
        _innen.MinimumSizeChanged += Pruefen;
        _raster.Resized += _raster.QueueRedraw;
    }

    public ScrollContainer Rollen => _rollen;

    public string Hinweis => _hinweis.Visible ? _hinweis.Text : "";

    /// <summary>Rand ueber einen Rahmen (Padding 12/6 wie die App).</summary>
    private void Setzen(Control inhalt) => _raster.AddChild(EchtAnlagenBlatt.Rand(inhalt, 12, 6, 12, 6));

    private List<Control> Zellen => _raster.GetChildren().OfType<Control>().ToList();

    private void Zeilen()
    {
        var zellen = Zellen;
        var rand = AppStil.F(_p, "border");
        for (var i = 0; i < zellen.Count; i += _spalten + 1)
        {
            var zelle = zellen[i];
            var r = new Rect2(0, zelle.Position.Y, _raster.Size.X, zelle.Size.Y);
            if (i == 0)
            {
                _raster.DrawRect(r, AppStil.F(_p, "card_hi"));
            }
            _raster.DrawRect(new Rect2(0, r.End.Y - 1, r.Size.X, 1), rand);
        }
    }

    private void Pruefen()
    {
        var rechts = _rollen.ScrollHorizontal + _rollen.Size.X;
        var x = 0.0;
        var verdeckt = 0;
        var zellen = Zellen;
        for (var c = 0; c <= _spalten && c < zellen.Count; c++)
        {
            var breite = zellen[c].Size.X;
            if (c > 0 && x + breite > rechts + 0.5)
            {
                verdeckt++;
            }
            x += breite;
        }
        var wischen = _innen.GetCombinedMinimumSize().X > _rollen.Size.X + 0.5f;
        var text = !wischen ? "" : verdeckt == 1 ? EchtTexte.WischenEine : verdeckt > 1
            ? Beschriftungen.Einsetzen(EchtTexte.WischenWeitere, verdeckt) : RechnerTexte.Wischen;
        if (_hinweis.Text != text)
        {
            _hinweis.Text = text;
        }
        if (_hinweis.Visible != wischen)
        {
            _hinweis.Visible = wischen;
            _innen.AddThemeConstantOverride("margin_bottom", wischen ? EchtAnlagenBlatt.RandFuerLeiste : 0);
        }
    }
}

/// <summary>
/// "Groß öffnen" (Kurzplan P12-267 D, Nico 3a): am PC ein eigenes Fenster ueber der Seite, das sich am Kopf verschieben und an der
/// Ecke groesser ziehen laesst; die Aufgabe daneben bleibt bedienbar. Am Handy (schmal) der ganze Bildschirm mit "Schließen". Die Uhr
/// laeuft weiter. A−/A+ aendern die Groesse des Inhalts. Die Ebene setzt die Seite (<see cref="Ebene"/>), wie MainView in der App.
/// </summary>
internal static partial class AnlageGross
{
    private static Control? _ebene;
    private static PanelContainer? _offen;

    /// <summary>Ebene ueber den Seiten, unter den Rueckfragen (ganze Flaeche, laesst Klicks durch).</summary>
    internal static void Ebene(Control ebene)
    {
        _ebene = ebene;
        ebene.MouseFilter = Control.MouseFilterEnum.Ignore;
        ebene.Visible = false;
    }

    /// <summary>Ist ein grosses Blatt offen? (Start-Test)</summary>
    public static PanelContainer? Offen => _offen;

    /// <summary>Am Handy (schmal) ganzer Bildschirm?</summary>
    public static bool GanzerBildschirm { get; private set; }

    public static void Schliessen()
    {
        if (_ebene is { } ebene && _offen is not null)
        {
            foreach (var kind in ebene.GetChildren())
            {
                ebene.RemoveChild(kind);
                kind.QueueFree();
            }
            ebene.Visible = false;
            _offen = null;
        }
    }

    /// <summary>
    /// Grosses Blatt oeffnen: <paramref name="inhalt"/> ist der Inhalt (bei A−/A+ skaliert), <paramref name="werkzeuge"/> steht vor
    /// A−/A+ (z. B. der CSV-Umschalter), <paramref name="aufgabe"/> = Nummer der Aufgabe.
    /// </summary>
    public static void Oeffnen(Palette p, string titel, Control inhalt, Control? werkzeuge, int aufgabe)
    {
        if (_ebene is not { } ebene)
        {
            return;
        }
        Schliessen();
        Color F(string n) => AppStil.F(p, n);
        // Groesse vom sichtbaren Elternteil: die eigene Ebene war unsichtbar und behaelt alte Masse (z. B. nach Drehen)
        var flaecheGesamt = ebene.GetParentControl()?.Size ?? ebene.Size;
        var breite = flaecheGesamt.X;
        GanzerBildschirm = breite < 720 * AppStil.Faktor;
        // LayoutTransformControl der App: Godot skaliert ueber Control.Scale, der Platz waechst mit (Skaliert)
        var skaliert = new Skaliert(inhalt);
        var kleiner = EchtAnlagenBlatt.Pille(p, EchtTexte.Kleiner, EchtTexte.KleinerName);
        kleiner.Pressed += () => skaliert.Zoom = Math.Clamp(skaliert.Zoom - 0.15, 0.7, 2.0);
        var groesser = EchtAnlagenBlatt.Pille(p, EchtTexte.Groesser, EchtTexte.GroesserName);
        groesser.Pressed += () => skaliert.Zoom = Math.Clamp(skaliert.Zoom + 0.15, 0.7, 2.0);
        var leiste = AppStil.Umbruch();
        if (werkzeuge is HFlowContainer reihe)
        {
            foreach (var k in reihe.GetChildren().ToList())
            {
                reihe.RemoveChild(k);
                leiste.AddChild(k);
            }
        }
        else if (werkzeuge is not null)
        {
            leiste.AddChild(werkzeuge);
        }
        leiste.AddChild(kleiner);
        leiste.AddChild(groesser);
        var titelText = AppStil.Text(GanzerBildschirm ? titel : titel + " " + EchtTexte.GrossFenster, AppStil.Mittel, true, F("text"));
        titelText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var kreuz = new Button
        {
            Text = GanzerBildschirm ? "× " + EchtTexte.GrossSchliessen : "×",
            AccessibilityName = EchtTexte.GrossSchliessen,
            TooltipText = EchtTexte.GrossSchliessen,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        AppStil.Schrift(kreuz, AppStil.Mittel, true);
        AppStil.SchriftFarbe(kreuz, F("text_dim"));
        var ohneFlaeche = new StyleBoxEmpty { ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 4 };
        AppStil.Flaechen(kreuz, ohneFlaeche, null, p);
        kreuz.Pressed += Schliessen;
        // ab 160 % untereinander: der Knopf oben rechts, der Titel darunter mit der ganzen Breite (sonst trennt er Woerter)
        Container kopf;
        if (AppStil.Faktor >= 1.3)
        {
            kopf = new VBoxContainer();
            kreuz.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            kopf.AddChild(kreuz);
            kopf.AddChild(titelText);
        }
        else
        {
            kopf = new HBoxContainer();
            kopf.AddChild(titelText);
            kopf.AddChild(kreuz);
        }
        kopf.AddThemeConstantOverride("separation", 0);
        var kopfRahmen = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        var kopfKasten = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = F("border"), BorderWidthBottom = 1,
            ContentMarginLeft = 16, ContentMarginTop = 8, ContentMarginRight = 8, ContentMarginBottom = 9 };
        kopfRahmen.AddThemeStyleboxOverride("panel", kopfKasten);
        kopfRahmen.AddChild(kopf);
        var hinweis = AppStil.Text(GanzerBildschirm ? Beschriftungen.Einsetzen(EchtTexte.GrossHinweisGanz, aufgabe) : EchtTexte.GrossHinweisFenster,
            AppStil.Normal, false, F("muted"));
        var stapel = AppStil.Stapel(12);
        stapel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        stapel.AddChild(leiste);
        stapel.AddChild(skaliert);
        stapel.AddChild(hinweis);
        var rand = EchtAnlagenBlatt.Rand(stapel, 16, 12, 16 + EchtAnlagenBlatt.RandFuerLeiste, 16);
        rand.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var rollen = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        rollen.AddChild(rand);
        var innen = AppStil.Stapel(0);
        innen.AddChild(kopfRahmen);
        innen.AddChild(rollen);
        // Flaeche des Fensters: innen fuellt sie, die Ecke zum Ziehen liegt unten rechts darueber
        var platz = new Control { MouseFilter = Control.MouseFilterEnum.Pass };
        platz.AddChild(innen);
        innen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var fensterKasten = new StyleBoxFlat { BgColor = F("bg"), BorderColor = F("border_hi"), AntiAliasing = true };
        fensterKasten.SetBorderWidthAll(GanzerBildschirm ? 0 : 1);
        fensterKasten.SetCornerRadiusAll(GanzerBildschirm ? 0 : 14);
        fensterKasten.SetContentMarginAll(GanzerBildschirm ? 0 : 1);
        var fenster = new PanelContainer { ClipContents = true, AccessibilityName = titel, MouseFilter = Control.MouseFilterEnum.Stop };
        fenster.AddThemeStyleboxOverride("panel", fensterKasten);
        fenster.AddChild(platz);
        foreach (var kind in ebene.GetChildren())
        {
            ebene.RemoveChild(kind);
            kind.QueueFree();
        }
        if (GanzerBildschirm)
        {
            ebene.AddChild(fenster);
            fenster.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        else
        {
            // Seite leicht abgedunkelt wie im Entwurf, bleibt aber bedienbar (kein Klickfang)
            var dunkel = new ColorRect { Color = new Color(0, 0, 0, 0x66 / 255f), MouseFilter = Control.MouseFilterEnum.Ignore };
            ebene.AddChild(dunkel);
            dunkel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var w = Math.Min(Math.Max(breite * 0.55f, 420), breite - 32);
            var h = Math.Min(Math.Max(flaecheGesamt.Y * 0.55f, 320), flaecheGesamt.Y - 32);
            ebene.AddChild(fenster);
            fenster.Position = new Vector2(Math.Max(16, breite - w - 64), Math.Min(110, Math.Max(16, flaecheGesamt.Y - h - 16)));
            fenster.Size = new Vector2(w, h);
            Ziehen(kopfRahmen, (dx, dy) => fenster.Position = new Vector2(
                Math.Clamp(fenster.Position.X + dx, 0, Math.Max(0, ebene.Size.X - 80)),
                Math.Clamp(fenster.Position.Y + dy, 0, Math.Max(0, ebene.Size.Y - 60))));
            var ecke = new Label { Text = "◢", MouseFilter = Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = Control.CursorShape.Fdiagsize,
                AccessibilityName = EchtTexte.GrossZiehen, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            ecke.AddThemeFontSizeOverride("font_size", 12);
            ecke.AddThemeColorOverride("font_color", F("muted"));
            platz.AddChild(ecke);
            ecke.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
            ecke.OffsetLeft = -22;
            ecke.OffsetTop = -22;
            ecke.OffsetRight = 0;
            ecke.OffsetBottom = 0;
            Ziehen(ecke, (dx, dy) => fenster.Size = new Vector2(
                Math.Clamp(fenster.Size.X + dx, 300, Math.Max(300, ebene.Size.X - fenster.Position.X)),
                Math.Clamp(fenster.Size.Y + dy, 220, Math.Max(220, ebene.Size.Y - fenster.Position.Y))));
        }
        fenster.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                fenster.AcceptEvent();
                Schliessen();
            }
        };
        ebene.Visible = true;
        _offen = fenster;
        // Abweichung: die App sagt den Titel ueber Ansage.Sagen an; der Godot-Teil hat (noch) keine Ansage (Fenster traegt den Namen)
        // Focus() der App: Fokus ohne Ring (der Ring kommt erst mit der Tastatur), wie die Dialoge
        Callable.From(() => kreuz.GrabFocus(true)).CallDeferred();
    }

    private static void Ziehen(Control griff, Action<float, float> bewegt)
    {
        FingerWischen.Halten(griff);   // EE-W52: Griff zum Verschieben und Groesse aendern (nicht die Seite)
        Vector2? start = null;
        griff.GuiInput += e =>
        {
            switch (e)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } druck:
                    start = druck.GlobalPosition;
                    griff.AcceptEvent();
                    break;
                case InputEventMouseMotion zug when start is { } s:
                    bewegt(zug.GlobalPosition.X - s.X, zug.GlobalPosition.Y - s.Y);
                    start = zug.GlobalPosition;
                    griff.AcceptEvent();
                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                    start = null;
                    break;
            }
        };
    }

    /// <summary>
    /// LayoutTransformControl mit ScaleTransform der App: Kind um <see cref="Zoom"/> vergroessert, die Mindestgroesse waechst mit
    /// (Godots Control.Scale aendert die Anordnung nicht, darum rechnet dieser Container den Platz selbst).
    /// </summary>
    private sealed partial class Skaliert : Container
    {
        private readonly Control _kind;
        private double _zoom = 1;

        public Skaliert(Control kind)
        {
            _kind = kind;
            SizeFlagsHorizontal = SizeFlags.ExpandFill;
            AddChild(kind);
        }

        public double Zoom
        {
            get => _zoom;
            set
            {
                _zoom = value;
                UpdateMinimumSize();
                QueueSort();
            }
        }

        public override Vector2 _GetMinimumSize() => _kind.GetCombinedMinimumSize() * (float)_zoom;

        public override void _Notification(int what)
        {
            if (what == NotificationSortChildren)
            {
                _kind.Scale = new Vector2((float)_zoom, (float)_zoom);
                _kind.Position = Vector2.Zero;
                _kind.Size = Size / (float)_zoom;
            }
        }
    }
}
