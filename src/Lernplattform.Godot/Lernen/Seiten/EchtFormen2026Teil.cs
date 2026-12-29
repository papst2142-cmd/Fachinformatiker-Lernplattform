using System.Globalization;
using System.Text.Json.Nodes;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Views;
using Z = Lernplattform.GodotLernen.Seiten.Zeichnen;

namespace Lernplattform.GodotLernen.Seiten;

// U3: Antwortformen der Pruefung 2026 (Format 7) wie Views/EchtFormen2026Teil.cs der App: SQL, Netzplan, Tabellen-Formular
// (relational), Achsen, Sequenz und Skizze, je eine Godot-Klasse mit dem Namen der App. Gleiche Bedienung, Rechnung und Texte
// (EchtFormen2026Texte und EchtRelationalSchreibweise aus der App verlinkt), Bewertung und Formen im Core. Die Bilder kommen aus
// Zeichnen/ (EchtBilder2026). Statt der Farbwelt der App-Ressourcen bekommt jede Form die Farbwelt (Palette) als ersten Wert.
// Dateien: hier Bausteine, SQL, Achsen, Skizze; .Netzplan.cs, .Relational.cs, .Sequenz.cs.

/// <summary>Eingabe einer neuen Antwortform (Format 7): Inhalt als Text (JSON oder SQL), wie jedes Feld gespeichert.</summary>
internal interface IEchtEingabe2026
{
    string Json { get; }
}

/// <summary>Kleine Bausteine der Eingaben 2026 (Felder, Knoepfe, Auswahl) im Stil der Pruefungsseite (Eingabe2026 der App).</summary>
internal static class Eingabe2026
{
    /// <summary>
    /// Einzeilige TextBox der App (card_alt, text, Schrift Normal); <paramref name="breite"/> &gt; 0 = feste Breite bei Stufe Normal, die
    /// mit der Schrift waechst (Breite der App), sonst so breit wie der Platz.
    /// </summary>
    public static LineEdit Feld(Palette p, string text, string name, bool bearbeitbar, Action geaendert, double breite = 0)
    {
        var feld = new LineEdit
        {
            Text = text, Editable = bearbeitbar, AccessibilityName = name,
            SizeFlagsHorizontal = breite > 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(breite > 0 ? RechnerTeile.Breite((int)breite) : 0, 32),
        };
        AppStil.Schrift(feld, AppStil.Normal, false);
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        var normal = AppStil.Kasten(AppStil.F(p, "card_alt"), rand, 1, 4, 10, 5);
        feld.AddThemeStyleboxOverride("normal", normal);
        feld.AddThemeStyleboxOverride("read_only", normal);
        feld.AddThemeStyleboxOverride("focus", AppStil.Kasten(p.Hell ? Colors.White : Colors.Black, AppStil.Akzent(), 2, 4, 9, 4));
        feld.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
        feld.AddThemeColorOverride("font_uneditable_color", AppStil.F(p, "text"));
        feld.AddThemeColorOverride("caret_color", AppStil.F(p, "text"));
        feld.AddThemeColorOverride("font_placeholder_color", p.Hell ? new Color(0, 0, 0, 0.3f) : new Color(1, 1, 1, 0.3f));
        feld.AddThemeConstantOverride("minimum_character_width", 0);
        feld.TextChanged += _ => geaendert();
        return feld;
    }

    /// <summary>Mehrzeilige TextBox der App (AcceptsReturn, Umbruch, MinHeight 28 + 24 je Zeile, waechst mit), wahlweise Festbreite.</summary>
    public static TextEdit Mehrzeilig(Palette p, string text, string name, bool bearbeitbar, Action geaendert, int zeilen, bool fest)
    {
        var feld = PruefTeile.Mitwachsend(p, name, text, 28 + 24 * zeilen, 100000);
        feld.Editable = bearbeitbar;
        if (fest)
        {
            feld.AddThemeFontOverride("font", RechnerTeile.Festbreite);   // Sammelliste 521: mitgelieferte Schrift
            feld.AddThemeFontSizeOverride("font_size", AppStil.G(AppStil.Normal));
        }
        feld.AddThemeColorOverride("font_readonly_color", AppStil.F(p, "text"));
        feld.TextChanged += geaendert;
        return feld;
    }

    /// <summary>ComboBox der App (card, text, mindestens 110 breit, so breit wie der gewaehlte Eintrag); -1 = nichts gewaehlt.</summary>
    public static OptionButton Auswahl(Palette p, IReadOnlyList<string> eintraege, string name, int gewaehlt, bool bearbeitbar, Action geaendert)
    {
        var liste = new OptionButton
        {
            CustomMinimumSize = new Vector2(110, 32), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, AccessibilityName = name,
            Disabled = !bearbeitbar, FitToLongestItem = false,
        };
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        AppStil.Flaechen(liste, AppStil.Kasten(AppStil.F(p, "card"), rand, 1, 4, 11, 5));
        AppStil.SchriftFarbe(liste, AppStil.F(p, "text"), AppStil.F(p, "muted"));
        AppStil.Schrift(liste, AppStil.Normal, false);
        var t = AppStil.F(p, "text").ToHtml(false);
        liste.AddThemeIconOverride("arrow", LernSymbol.AusSvg(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12'><path d='M1 3.5 L6 8.5 L11 3.5' fill='none' stroke='#{t}' stroke-width='1'/></svg>",
            "pfeil" + t));
        liste.AddThemeConstantOverride("arrow_margin", 12);
        Eintraege(liste, eintraege, gewaehlt);
        liste.ItemSelected += _ => geaendert();
        return liste;
    }

    /// <summary>Eintraege neu setzen (ItemsSource der App) und einen waehlen (-1 = keiner).</summary>
    public static void Eintraege(OptionButton liste, IReadOnlyList<string> eintraege, int gewaehlt)
    {
        liste.Clear();
        foreach (var e in eintraege)
        {
            liste.AddItem(e);
        }
        liste.Select(gewaehlt >= 0 && gewaehlt < eintraege.Count ? gewaehlt : -1);
        if (liste.HasMeta("platzhalter") && liste.Selected < 0)
        {
            liste.Text = (string)liste.GetMeta("platzhalter");
        }
    }

    /// <summary>PlaceholderText der ComboBox: steht da, solange nichts gewaehlt ist.</summary>
    public static void Platzhalter(OptionButton liste, string text)
    {
        liste.SetMeta("platzhalter", text);
        if (liste.Selected < 0)
        {
            liste.Text = text;
        }
    }

    /// <summary>Eintrag der Auswahl als Text (SelectedItem der App), leer = nichts gewaehlt.</summary>
    public static string Gewaehlt(OptionButton liste) => liste.Selected >= 0 ? liste.GetItemText(liste.Selected) : "";

    /// <summary>
    /// LernTeile.Knopf der App (nicht betont). Der Klick laeuft nach dem Ereignis (Godot: ein Knopf, der sich beim Klick selbst
    /// abbaut, soll sein Ereignis noch zu Ende bringen).
    /// </summary>
    public static Button Knopf(Palette p, string text, Action klick)
    {
        var k = LernTeile.Knopf(text, false, p);
        k.AccessibilityName = text;
        k.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        k.Pressed += () => Callable.From(klick).CallDeferred();
        return k;
    }

    /// <summary>Rahmen des Werkzeug-Knopfs: gewaehlt 3 breit in accent, sonst 1 breit in border (BorderThickness/BorderBrush der App).</summary>
    public static void Markieren(Palette p, Button k, bool an)
    {
        var aus = AppStil.Kasten(p.Hell ? new Color(0.8f, 0.8f, 0.8f) : new Color(1, 1, 1, 0.2f), Colors.Transparent, 0, 999, 20, 6);
        AppStil.Flaechen(k, AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, an ? "accent" : "border"), an ? 3 : 1, 999, 20, 6), aus, p);
    }

    /// <summary>Margin der App um ein Kind (links, rechts, unten); im WrapPanel senkrecht mittig, wenn <paramref name="mittig"/>.</summary>
    public static MarginContainer Rand(Control kind, int links, int rechts, int unten, bool mittig = false)
    {
        var r = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        if (mittig)
        {
            r.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        }
        r.AddThemeConstantOverride("margin_left", links);
        r.AddThemeConstantOverride("margin_right", rechts);
        r.AddThemeConstantOverride("margin_bottom", unten);
        r.AddChild(kind);
        return r;
    }

    /// <summary>Knopf mit dem Rand der App (Schrift.Knopf: 8 rechts, 8 unten).</summary>
    public static MarginContainer KnopfRand(Button k) => Rand(k, 0, 8, 8);

    /// <summary>WrapPanel der App: Kinder nebeneinander, umbrechend; Abstaende kommen wie in der App von den Raendern der Kinder.</summary>
    public static HFlowContainer Reihe() => AppStil.Umbruch(0, 0);

    public static LernText Hinweis(Palette p, string text) => new(text, AppStil.Klein, false, AppStil.F(p, "muted"));

    /// <summary>Text ohne Umbruch (im WrapPanel der App misst ein TextBlock unendlich breit; Godot: Label mit Umbruch faellt auf 0).</summary>
    public static T Einzeilig<T>(T l) where T : Label
    {
        l.AutowrapMode = TextServer.AutowrapMode.Off;
        return l;
    }

    /// <summary>Karte (Border der App): card_alt, Rand 1 border, Ecken 8, innen 10/8.</summary>
    public static PanelContainer Karte(Palette p, Control inhalt)
    {
        var k = new PanelContainer();
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border"), 1, 8, 10, 8));
        k.AddChild(inhalt);
        return k;
    }

    /// <summary>Children.Clear der App.</summary>
    public static void Leeren(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            n.RemoveChild(c);
            c.QueueFree();
        }
    }

    /// <summary>Erstes Kind dieser Art in der Tiefe (Nachfahren der App).</summary>
    public static T? Erstes<T>(Node n) where T : Node
    {
        foreach (var c in n.GetChildren())
        {
            if (c is T t)
            {
                return t;
            }
            if (Erstes<T>(c) is { } tiefer)
            {
                return tiefer;
            }
        }
        return null;
    }

    public static JsonObject Lesen(string json)
    {
        try
        {
            return json.Length > 0 && JsonNode.Parse(json) is JsonObject o ? o : [];
        }
        catch (System.Text.Json.JsonException)
        {
            return [];
        }
    }

    public static string Text(JsonNode? k) => k is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
}

/// <summary>
/// Antwortform "sql" (Format 7, Weisung L-09 Antwort 3a): Anweisung schreiben und auf Knopfdruck in einer Datenbank im Speicher
/// ausfuehren (aus der Anlage, jedes Mal frisch). Das Ergebnis erscheint als Tabelle darunter, ein Fehler als klarer Satz.
/// </summary>
internal sealed partial class EchtSqlTeil : VBoxContainer, IEchtEingabe2026
{
    private readonly Palette _p;
    private readonly TextEdit _sql;
    private readonly VBoxContainer _ergebnis = AppStil.Stapel(6);
    private readonly EchtDatenbank _db;
    private readonly Action _geaendert;

    public EchtSqlTeil(Palette p, EchtDatenbank db, string text, bool bearbeitbar, Action geaendert)
    {
        (_p, _db, _geaendert) = (p, db, geaendert);
        Z.EchtBild.Farbwelt = p;
        AddThemeConstantOverride("separation", 8);
        _sql = Eingabe2026.Mehrzeilig(p, text, EchtFormen2026Texte.SqlAnweisung, bearbeitbar, geaendert, 5, fest: true);
        _sql.PlaceholderText = EchtFormen2026Texte.SqlPlatzhalter;
        AddChild(LernTeile.Beschriftung(EchtFormen2026Texte.SqlAnweisung, p));
        AddChild(_sql);
        AddChild(Eingabe2026.Hinweis(p, EchtFormen2026Texte.SqlHinweis));
        AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(p, EchtFormen2026Texte.SqlAusfuehren, Ausfuehren)));
        AddChild(_ergebnis);
    }

    public string Json => _sql.Text ?? "";

    /// <summary>Start-Test: eine sichere Abfrage auf die erste Tabelle der Anlage eintragen und ausfuehren (Ergebnis als Tabelle).</summary>
    internal void ProbeAusfuehren()
    {
        _sql.Text = "SELECT * FROM " + _db.Tabellen[0].Name;
        _geaendert();   // TextChanged der App kommt auch beim Setzen aus dem Programm
        Ausfuehren();
    }

    public void Ausfuehren()
    {
        Eingabe2026.Leeren(_ergebnis);
        var text = (_sql.Text ?? "").Trim();
        if (text.Length == 0)
        {
            _ergebnis.AddChild(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.SqlLeer));
            return;
        }
        var e = EchtSql.Ausfuehren(_db, text);
        if (!e.Gelungen)
        {
            _ergebnis.AddChild(new LernText(EchtFormen2026Texte.SqlFehler + e.Fehler, AppStil.Normal, true, AppStil.F(_p, "red")));
            return;
        }
        if (e.Spalten.Count == 0)
        {
            _ergebnis.AddChild(new LernText(e.Geaendert.ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.SqlGeaendert, AppStil.Normal, true,
                AppStil.F(_p, "text")));
            return;
        }
        _ergebnis.AddChild(LernTeile.Beschriftung(EchtFormen2026Texte.SqlErgebnis + e.Zeilen.Count.ToString(CultureInfo.InvariantCulture)
            + EchtFormen2026Texte.SqlErgebnisZeilen, _p));
        Z.EchtBild.Farbwelt = _p;
        _ergebnis.AddChild(new Z.Bildkasten(_p, Z.TabelleBild.Aus(e)));
    }
}

/// <summary>
/// Antwortform "achsen" (Format 7): Art des Diagramms waehlen, Achsen beschriften, je Kategorie den Wert eintragen; das Programm
/// zeichnet das Diagramm sofort mit.
/// </summary>
internal sealed partial class EchtAchsenTeil : VBoxContainer, IEchtEingabe2026
{
    private static readonly IReadOnlyDictionary<string, string> ArtName = EchtFormen2026Texte.ArtName;
    private readonly EchtAchsen _a;
    private readonly OptionButton _art;
    private readonly LineEdit _x;
    private readonly LineEdit _y;
    private readonly List<List<LineEdit>> _werte = [];
    private readonly Z.AchsenBild _bild;

    public EchtAchsenTeil(Palette p, EchtAchsen a, string json, bool bearbeitbar, Action geaendert)
    {
        _a = a;
        Z.EchtBild.Farbwelt = p;
        AddThemeConstantOverride("separation", 8);
        var k = Eingabe2026.Lesen(json);
        void Neu()
        {
            Zeichnen();
            geaendert();
        }
        Label Fett(string t) => AppStil.Text(t, AppStil.Normal, true, AppStil.F(p, "text"));
        var art = Math.Max(0, a.Arten.ToList().IndexOf(Eingabe2026.Text(k["art"])));
        _art = Eingabe2026.Auswahl(p, a.Arten.Select(x => ArtName[x]).ToList(), EchtFormen2026Texte.ArtDesDiagramms, art, bearbeitbar, Neu);
        AddChild(new FeldZeile(Fett(EchtFormen2026Texte.Art), _art));
        // die Bilder brauchen Neu() erst, wenn _bild steht (TextChanged kommt nur aus der Bedienung)
        _x = Eingabe2026.Feld(p, Eingabe2026.Text(k["x"]), EchtFormen2026Texte.BeschriftungX, bearbeitbar, Neu, 220);
        _y = Eingabe2026.Feld(p, Eingabe2026.Text(k["y"]), EchtFormen2026Texte.BeschriftungY, bearbeitbar, Neu, 220);
        AddChild(new FeldZeile(Fett(EchtFormen2026Texte.XAchse), _x));
        AddChild(new FeldZeile(Fett(EchtFormen2026Texte.YAchse), _y));
        for (var r = 0; r < a.Muster.Reihen.Count; r++)
        {
            var reihe = new List<LineEdit>();
            var zeile = Eingabe2026.Reihe();
            if (a.Muster.Reihen.Count > 1)
            {
                var name = Eingabe2026.Einzeilig(Fett(a.Muster.Reihen[r].Name + ":"));
                name.VerticalAlignment = VerticalAlignment.Top;
                zeile.AddChild(name);
            }
            for (var i = 0; i < a.Muster.Kategorien.Count; i++)
            {
                var feld = Eingabe2026.Feld(p, Eingabe2026.Text(k["werte"]?[r]?[i]), a.Muster.Kategorien[i] + EchtFormen2026Texte.Wert, bearbeitbar, Neu, 70);
                feld.Alignment = HorizontalAlignment.Center;
                reihe.Add(feld);
                var stapel = AppStil.Stapel(1);
                stapel.AddChild(Eingabe2026.Einzeilig(Eingabe2026.Hinweis(p, a.Muster.Kategorien[i])));
                stapel.AddChild(feld);
                zeile.AddChild(Eingabe2026.Rand(stapel, 0, 8, 6));
            }
            _werte.Add(reihe);
            AddChild(zeile);
        }
        _bild = new Z.AchsenBild("saeulen", "", "", a.Muster.Kategorien, []) { AccessibilityName = EchtFormen2026Texte.DiagrammName };
        AddChild(LernTeile.Beschriftung(EchtFormen2026Texte.SoSiehtAus, p));
        AddChild(new Z.Bildkasten(p, _bild));
        Zeichnen();
    }

    public string Art => _a.Arten[Math.Max(0, _art.Selected)];

    public IReadOnlyList<IReadOnlyList<double?>> Werte => _werte.Select(r => (IReadOnlyList<double?>)r.Select(f =>
        double.TryParse((f.Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) ? w : (double?)null).ToList()).ToList();

    private void Zeichnen() => _bild.Setzen(Art, _x.Text ?? "", _y.Text ?? "",
        Werte.Select((w, i) => (_a.Muster.Reihen[i].Name, w)).ToList());

    public string Json
    {
        get
        {
            var leer = (_x.Text ?? "").Length == 0 && (_y.Text ?? "").Length == 0 && _werte.All(r => r.All(f => (f.Text ?? "").Length == 0));
            return leer ? "" : new JsonObject
            {
                ["art"] = Art,
                ["x"] = _x.Text ?? "",
                ["y"] = _y.Text ?? "",
                ["werte"] = new JsonArray([.. _werte.Select(r => (JsonNode)new JsonArray([.. r.Select(f => (JsonNode)(f.Text ?? ""))]))]),
            }.ToJsonString();
        }
    }
}

/// <summary>Antwortform "skizze" (Format 7): freie Skizze mit Maus, Stift oder Finger, Knoepfe Rueckgaengig und Alles loeschen.</summary>
internal sealed partial class EchtSkizzeTeil : VBoxContainer, IEchtEingabe2026
{
    private readonly Z.SkizzenFlaeche _flaeche;

    public EchtSkizzeTeil(Palette p, EchtSkizze s, string json, bool bearbeitbar, Action geaendert)
    {
        Z.EchtBild.Farbwelt = p;
        AddThemeConstantOverride("separation", 8);
        _flaeche = new Z.SkizzenFlaeche(s.Hintergrund == "kaestchen", Z.SkizzenFlaeche.Lesen(json), bearbeitbar)
        {
            AccessibilityName = EchtFormen2026Texte.SkizzeName,
        };
        _flaeche.Geaendert += geaendert;
        AddChild(Eingabe2026.Hinweis(p, EchtFormen2026Texte.SkizzeHinweis));
        AddChild(new Z.Bildkasten(p, _flaeche));
        if (bearbeitbar)
        {
            // nebeneinander, bei grosser Schrift am Handy untereinander (Layoutpruefung: "Alles löschen" ragte ueber den Rand)
            var leiste = Eingabe2026.Reihe();
            foreach (var k in new[] { Eingabe2026.Knopf(p, EchtFormen2026Texte.Rueckgaengig, _flaeche.Rueckgaengig), Eingabe2026.Knopf(p, EchtFormen2026Texte.AllesLoeschen, _flaeche.Leeren) })
            {
                leiste.AddChild(Eingabe2026.KnopfRand(k));
            }
            AddChild(leiste);
        }
    }

    public string Json => _flaeche.Json;
}

/// <summary>Feld mit MaxWidth und HorizontalAlignment Stretch der App: fuellt bis zur Hoechstbreite, darueber mittig im Platz.</summary>
internal sealed partial class MittigBegrenzt : Container
{
    private readonly Control _kind;
    private readonly float _hoechst;

    public MittigBegrenzt(Control kind, float hoechst)
    {
        (_kind, _hoechst) = (kind, hoechst);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        kind.SizeFlagsHorizontal = SizeFlags.Fill;
        AddChild(kind);
    }

    public override Vector2 _GetMinimumSize() => _kind.GetCombinedMinimumSize();

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            var breite = Math.Max(_kind.GetCombinedMinimumSize().X, Math.Min(_hoechst, Size.X));
            FitChildInRect(_kind, new Rect2((Size.X - breite) / 2, 0, breite, Size.Y));
        }
    }
}

/// <summary>TextBlock mit TextDecorations.Underline der App: Label, unter dem Text eine Linie in der Schriftfarbe.</summary>
internal sealed partial class UnterstrichenText : Label
{
    public override void _Draw()
    {
        var schrift = GetThemeFont("font");
        var groesse = GetThemeFontSize("font_size");
        var breite = schrift.GetStringSize(Text, HorizontalAlignment.Left, -1, groesse).X;
        var y = (Size.Y - schrift.GetHeight(groesse)) / 2 + schrift.GetAscent(groesse) + schrift.GetUnderlinePosition(groesse);
        DrawLine(new Vector2(0, y), new Vector2(breite, y), GetThemeColor("font_color"), Math.Max(1, schrift.GetUnderlineThickness(groesse)));
    }
}
