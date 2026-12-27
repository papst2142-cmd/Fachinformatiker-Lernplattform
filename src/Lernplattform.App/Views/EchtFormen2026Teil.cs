using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>Eingabe einer neuen Antwortform (Format 7): Inhalt als Text (JSON oder SQL), wie jedes Feld gespeichert.</summary>
public interface IEchtEingabe2026
{
    string Json { get; }
}

/// <summary>Kleine Bausteine der Eingaben 2026 (Felder, Knoepfe, Auswahl) im Stil der Pruefungsseite.</summary>
internal static class Eingabe2026
{
    public static TextBox Feld(string text, string name, bool bearbeitbar, Action geaendert, double breite = 0, int zeilen = 1, bool fest = false)
    {
        var feld = new TextBox
        {
            Text = text,
            AcceptsReturn = zeilen > 1,
            NewLine = "\n",
            TextWrapping = zeilen > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap,
            MinHeight = zeilen > 1 ? 28 + 24 * zeilen : 0,
            IsReadOnly = !bearbeitbar,
        }.Farbe(TextBox.ForegroundProperty, "Pinsel.text").Farbe(TextBox.BackgroundProperty, "Pinsel.card_alt").Groesse();
        if (fest)
        {
            feld.FontFamily = Festbreite.Schrift;   // Sammelliste 521: mitgelieferte Schrift, kein Systemname
        }
        if (breite > 0)
        {
            feld.Breite(breite);
        }
        Avalonia.Automation.AutomationProperties.SetName(feld, name);
        feld.TextChanged += (_, _) => geaendert();
        return feld;
    }

    public static ComboBox Auswahl(IReadOnlyList<string> eintraege, string name, int gewaehlt, bool bearbeitbar, Action geaendert)
    {
        var liste = new ComboBox
        {
            ItemsSource = eintraege,
            SelectedIndex = gewaehlt,
            IsEnabled = bearbeitbar,
            MinWidth = 110,
            ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text }.Groesse()),
        }.Farbe(ComboBox.BackgroundProperty, "Pinsel.card").Farbe(ComboBox.ForegroundProperty, "Pinsel.text");
        Avalonia.Automation.AutomationProperties.SetName(liste, name);
        liste.SelectionChanged += (_, _) => geaendert();
        return liste;
    }

    public static Button Knopf(string text, Action klick)
    {
        var k = LernTeile.Knopf(text);
        Avalonia.Automation.AutomationProperties.SetName(k, text);
        k.HorizontalAlignment = HorizontalAlignment.Left;
        k.Click += (_, _) => klick();
        return k;
    }

    public static LernText Hinweis(string text) => new(text, "Klein", FontWeight.Normal, "Pinsel.muted");

    public static Border Karte(Control inhalt) => new Border
    {
        Child = inhalt,
        CornerRadius = new CornerRadius(8),
        BorderThickness = new Thickness(1),
        Padding = new Thickness(10, 8),
    }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt").Farbe(Border.BorderBrushProperty, "Pinsel.border");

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
public sealed class EchtSqlTeil : StackPanel, IEchtEingabe2026
{
    private readonly TextBox _sql;
    private readonly StackPanel _ergebnis = new() { Spacing = 6 };
    private readonly EchtDatenbank _db;

    public EchtSqlTeil(EchtDatenbank db, string text, bool bearbeitbar, Action geaendert)
    {
        _db = db;
        Spacing = 8;
        _sql = Eingabe2026.Feld(text, EchtFormen2026Texte.SqlAnweisung, bearbeitbar, geaendert, zeilen: 5, fest: true);
        _sql.PlaceholderText = EchtFormen2026Texte.SqlPlatzhalter;
        Children.Add(LernTeile.Label(EchtFormen2026Texte.SqlAnweisung));
        Children.Add(_sql);
        Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.SqlHinweis));
        Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.SqlAusfuehren, Ausfuehren));
        Children.Add(_ergebnis);
    }

    public string Json => _sql.Text ?? "";

    /// <summary>Start-Test: eine sichere Abfrage auf die erste Tabelle der Anlage eintragen und ausfuehren (Ergebnis als Tabelle).</summary>
    internal void ProbeAusfuehren()
    {
        _sql.Text = "SELECT * FROM " + _db.Tabellen[0].Name;
        Ausfuehren();
    }

    public void Ausfuehren()
    {
        _ergebnis.Children.Clear();
        var text = (_sql.Text ?? "").Trim();
        if (text.Length == 0)
        {
            _ergebnis.Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.SqlLeer));
            return;
        }
        var e = EchtSql.Ausfuehren(_db, text);
        if (!e.Gelungen)
        {
            _ergebnis.Children.Add(new LernText(EchtFormen2026Texte.SqlFehler + e.Fehler, "Normal", FontWeight.Bold, "Pinsel.red"));
            return;
        }
        if (e.Spalten.Count == 0)
        {
            _ergebnis.Children.Add(new LernText(e.Geaendert.ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.SqlGeaendert, "Normal", FontWeight.Bold, "Pinsel.text"));
            return;
        }
        _ergebnis.Children.Add(LernTeile.Label(EchtFormen2026Texte.SqlErgebnis + e.Zeilen.Count.ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.SqlErgebnisZeilen));
        _ergebnis.Children.Add(new Bildkasten(TabelleBild.Aus(e)));
    }
}

/// <summary>
/// Antwortform "netzplan" (Format 7, Nico L-24 Frage 2 b): der Netzplan entsteht im Bild. Jeder Vorgang ist ein Knoten
/// (oben FAZ | Dauer | FEZ, unten SAZ | GP | FP | SEZ). Antippen waehlt einen Knoten, seine Werte stehen darunter zum Eintragen;
/// Ziehen verschiebt ihn auf dem Raster. Im Werkzeug EchtFormen2026Texte.NetzPfeil zieht man vom Vorgaenger zum Nachfolger (oder tippt beide
/// nacheinander an), im Werkzeug EchtFormen2026Texte.NetzKritisch tippt man die Knoten des kritischen Pfads an. Rueckgaengig nimmt den letzten
/// Schritt zurueck. Ohne Zeigegeraet geht alles ueber die Karte des gewaehlten Vorgangs (Auswahl, Kaestchen Vorgaenger und
/// kritischer Pfad). Gespeichert wie bisher {"werte", "vor", "pfad"}, dazu die Stellen {"lage"}; die Bewertung bleibt gleich.
/// </summary>
public sealed class EchtNetzplanTeil : StackPanel, IEchtEingabe2026
{
    private enum Werkzeug
    {
        Waehlen,
        Pfeil,
        Kritisch,
    }

    private readonly EchtProjektnetz _netz;
    private readonly bool _bearbeitbar;
    private readonly bool _zeichnen;
    private readonly Action _geaendert;
    private readonly Dictionary<string, string> _werte = new(StringComparer.Ordinal);
    private readonly List<(string Von, string Nach)> _pfeile = [];
    private readonly HashSet<string> _kritisch = new(StringComparer.Ordinal);
    private readonly Stack<string> _zurueck = new();
    private readonly ProjektnetzBild _bild;
    private readonly StackPanel _karte = new() { Spacing = 6 };
    private readonly LernText _hinweis;
    private readonly Dictionary<Werkzeug, Button> _knoepfe = [];
    private Werkzeug _werkzeug = Werkzeug.Waehlen;
    private string? _gewaehlt;
    private bool _bewegt;
    private (Point Wo, string? Id, bool Gezogen)? _druck;

    public EchtNetzplanTeil(EchtProjektnetz netz, string json, bool bearbeitbar, Action geaendert)
    {
        (_netz, _bearbeitbar, _geaendert) = (netz, bearbeitbar, geaendert);
        _zeichnen = netz.Modus == "zeichnen";
        Spacing = 8;
        var k = Eingabe2026.Lesen(json);
        Laden(k);
        var lage = Lage(k);
        _bild = new ProjektnetzBild(netz.Vorgaenge, Wert, _pfeile, _kritisch, lage) { Freie = bearbeitbar ? 1 : 0 };
        Avalonia.Automation.AutomationProperties.SetName(_bild, EchtFormen2026Texte.NetzplanName);
        _hinweis = Eingabe2026.Hinweis("");
        if (bearbeitbar)
        {
            var leiste = new WrapPanel { Orientation = Orientation.Horizontal };
            void Knopf(Werkzeug w, string text)
            {
                var b = Eingabe2026.Knopf(text, () => WerkzeugWaehlen(w));
                b.Margin = new Thickness(0, 0, 8, 8);
                _knoepfe[w] = b;
                leiste.Children.Add(b);
            }
            Knopf(Werkzeug.Waehlen, EchtFormen2026Texte.NetzWaehlen);
            if (_zeichnen)
            {
                Knopf(Werkzeug.Pfeil, EchtFormen2026Texte.NetzPfeil);
            }
            Knopf(Werkzeug.Kritisch, EchtFormen2026Texte.NetzKritisch);
            var zurueck = Eingabe2026.Knopf(EchtFormen2026Texte.Rueckgaengig, Rueckgaengig);
            zurueck.Margin = new Thickness(0, 0, 8, 8);
            leiste.Children.Add(zurueck);
            Children.Add(leiste);
            Children.Add(_hinweis);
            _bild.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
            _bild.PointerPressed += Gedrueckt;
            _bild.PointerMoved += Bewegt;
            _bild.PointerReleased += Losgelassen;
        }
        Children.Add(new Bildkasten(_bild));
        Children.Add(_karte);
        WerkzeugWaehlen(Werkzeug.Waehlen);
    }

    private string Wert(string feld)
    {
        if (_netz.Vorgegeben.Contains(feld))
        {
            var t = feld.Split('.');
            return _netz.Zeiten[t[0]].Wert(t[1]).ToString(CultureInfo.InvariantCulture);
        }
        return _werte.GetValueOrDefault(feld, "");
    }

    private void Laden(JsonObject k)
    {
        _werte.Clear();
        _pfeile.Clear();
        _kritisch.Clear();
        foreach (var (f, w) in k["werte"] as JsonObject ?? [])
        {
            _werte[f] = Eingabe2026.Text(w);
        }
        if (_zeichnen)
        {
            foreach (var (nach, vor) in k["vor"] as JsonObject ?? [])
            {
                _pfeile.AddRange(EchtBewertung.Kennungen(Eingabe2026.Text(vor)).Select(v => (v, nach)));
            }
        }
        else
        {
            _pfeile.AddRange(_netz.Vorgaenge.SelectMany(v => v.Vor.Select(x => (x, v.Id))));
        }
        _kritisch.UnionWith(EchtBewertung.Kennungen(Eingabe2026.Text(k["pfad"])));
    }

    /// <summary>Gespeicherte Stellen; ohne sie im Modus "zeichnen" zwei Spalten (passt auch aufs Handy), sonst nach Vorgaengern.</summary>
    private Dictionary<string, (int, int)>? Lage(JsonObject k)
    {
        var lage = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        foreach (var (id, ort) in k["lage"] as JsonObject ?? [])
        {
            if (ort is JsonArray { Count: 2 } a && a[0] is JsonValue x && x.TryGetValue<int>(out var s) && a[1] is JsonValue y && y.TryGetValue<int>(out var z)
                && s >= 0 && z >= 0)
            {
                lage[id] = (s, z);
            }
        }
        if (_netz.Vorgaenge.All(v => lage.ContainsKey(v.Id)))
        {
            _bewegt = true;
            return lage;
        }
        return _zeichnen ? _netz.Vorgaenge.Select((v, i) => (v.Id, i)).ToDictionary(x => x.Id, x => (x.i % 2, x.i / 2), StringComparer.Ordinal) : null;
    }

    private void WerkzeugWaehlen(Werkzeug w)
    {
        _werkzeug = w;
        _bild.PfeilAnfang = null;
        foreach (var (wz, b) in _knoepfe)
        {
            b.BorderThickness = new Thickness(wz == w ? 3 : 1);
            b.Farbe(Button.BorderBrushProperty, wz == w ? "Pinsel.accent" : "Pinsel.border");
        }
        _hinweis.Text = w switch
        {
            Werkzeug.Pfeil => EchtFormen2026Texte.NetzHinweisPfeil,
            Werkzeug.Kritisch => EchtFormen2026Texte.NetzHinweisKritisch,
            _ => EchtFormen2026Texte.NetzHinweisWaehlen,
        };
        _bild.InvalidateVisual();
    }

    private void Merken() => _zurueck.Push(JsonMitLage());

    private void Rueckgaengig()
    {
        if (_zurueck.Count == 0)
        {
            return;
        }
        var k = Eingabe2026.Lesen(_zurueck.Pop());
        Laden(k);
        foreach (var (id, ort) in Lage(k) ?? [])
        {
            _bild.Verschieben(id, ort);
        }
        Karte();
        Neu();
    }

    private void Neu()
    {
        _bild.InvalidateMeasure();
        _bild.InvalidateVisual();
        _geaendert();
    }

    private void PfeilUmschalten(string von, string nach)
    {
        Merken();
        if (!_pfeile.Remove((von, nach)))
        {
            _pfeile.Add((von, nach));
        }
        Karte();
        Neu();
    }

    private void KritischUmschalten(string id)
    {
        Merken();
        if (!_kritisch.Remove(id))
        {
            _kritisch.Add(id);
        }
        Karte();
        Neu();
    }

    private void Waehlen(string? id)
    {
        _gewaehlt = id;
        _bild.Gewaehlt = id;
        _bild.InvalidateVisual();
        Karte();
    }

    private void Gedrueckt(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        var p = e.GetPosition(_bild);
        _druck = (p, _bild.KnotenBei(p), false);
        e.Pointer.Capture(_bild);
        e.PreventGestureRecognition();   // Finger: Ziehen im Bild statt Wischen der Seite
        e.Handled = true;
    }

    private void Bewegt(object? sender, Avalonia.Input.PointerEventArgs e)
    {
        if (_druck is not { Id: { } id } d)
        {
            return;
        }
        var p = e.GetPosition(_bild);
        if (!d.Gezogen && Math.Abs(p.X - d.Wo.X) + Math.Abs(p.Y - d.Wo.Y) < 8)
        {
            return;
        }
        _druck = d with { Gezogen = true };
        e.PreventGestureRecognition();
        if (_werkzeug == Werkzeug.Waehlen)
        {
            _bild.Ziel2 = _bild.ZelleBei(p);
        }
        else if (_werkzeug == Werkzeug.Pfeil)
        {
            _bild.Band = (_bild.Mitte(id), p);
        }
        _bild.InvalidateVisual();
        e.Handled = true;
    }

    private void Losgelassen(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
    {
        if (_druck is not { } d)
        {
            return;
        }
        _druck = null;
        e.Pointer.Capture(null);
        var p = e.GetPosition(_bild);
        var ziel = _bild.KnotenBei(p);
        _bild.Band = null;
        _bild.Ziel2 = null;
        if (d.Gezogen && d.Id is { } id)
        {
            if (_werkzeug == Werkzeug.Waehlen)
            {
                var zelle = _bild.ZelleBei(p);
                if (!_bild.Orte.Any(o => o.Key != id && o.Value == zelle))
                {
                    Merken();
                    _bild.Verschieben(id, zelle);
                    _bewegt = true;
                    Waehlen(id);
                    Neu();
                }
            }
            else if (_werkzeug == Werkzeug.Pfeil && ziel is { } nach && nach != id)
            {
                PfeilUmschalten(id, nach);
            }
        }
        else if (_werkzeug == Werkzeug.Pfeil)
        {
            if (ziel is { } nach && _bild.PfeilAnfang is { } von && von != nach)
            {
                _bild.PfeilAnfang = null;
                PfeilUmschalten(von, nach);
            }
            else
            {
                _bild.PfeilAnfang = ziel == _bild.PfeilAnfang ? null : ziel;
            }
        }
        else if (_werkzeug == Werkzeug.Kritisch && ziel is { } k)
        {
            KritischUmschalten(k);
        }
        else
        {
            Waehlen(ziel);
        }
        _bild.InvalidateVisual();
        e.Handled = true;
    }

    /// <summary>Karte des gewaehlten Vorgangs: Werte, Vorgaenger und kritischer Pfad (auch fuer Tastatur und Screenreader).</summary>
    private void Karte()
    {
        _karte.Children.Clear();
        var namen = _netz.Vorgaenge.Select(v => v.Id + "  " + v.Name).ToList();
        var auswahl = Eingabe2026.Auswahl(namen, EchtFormen2026Texte.VorgangWaehlen, _netz.Vorgaenge.ToList().FindIndex(v => v.Id == _gewaehlt), true, () => { });
        auswahl.PlaceholderText = EchtFormen2026Texte.VorgangWaehlen;
        auswahl.SelectionChanged += (_, _) =>
        {
            var id = auswahl.SelectedIndex >= 0 ? _netz.Vorgaenge[auswahl.SelectedIndex].Id : null;
            if (id != _gewaehlt)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => Waehlen(id));
            }
        };
        _karte.Children.Add(new FeldZeile(Schrift.Text(EchtFormen2026Texte.Gewaehlt, "Normal", FontWeight.Bold, "Pinsel.text"), auswahl));
        if (_netz.Vorgaenge.FirstOrDefault(x => x.Id == _gewaehlt) is not { } v)
        {
            _karte.Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.VorgangAntippen));
            return;
        }
        var inhalt = new StackPanel { Spacing = 6 };
        inhalt.Children.Add(new LernText(v.Id + "  " + v.Name + EchtFormen2026Texte.Dauer + v.Dauer.ToString(CultureInfo.InvariantCulture) + " " + _netz.Einheit + ")",
            "Normal", FontWeight.Bold, "Pinsel.accent"));
        var felder = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var f in new[] { "faz", "fez", "saz", "sez", "gp", "fp" })
        {
            var name = v.Id + "." + f;
            var vorgegeben = _netz.Vorgegeben.Contains(name);
            var feld = Eingabe2026.Feld(Wert(name), v.Id + " " + f.ToUpperInvariant(), _bearbeitbar && !vorgegeben, () => { }, 64);
            feld.HorizontalContentAlignment = HorizontalAlignment.Center;
            feld.TextChanged += (_, _) =>
            {
                if (!vorgegeben && _bearbeitbar)
                {
                    _werte[name] = (feld.Text ?? "").Trim();
                    Neu();
                }
            };
            felder.Children.Add(new StackPanel { Spacing = 1, Margin = new Thickness(0, 0, 8, 6), Children = { Eingabe2026.Hinweis(f.ToUpperInvariant()), feld } });
        }
        inhalt.Children.Add(felder);
        if (_zeichnen)
        {
            var vor = new WrapPanel { Orientation = Orientation.Horizontal };
            vor.Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.Vorgaenger));
            foreach (var x in _netz.Vorgaenge.Where(x => x.Id != v.Id))
            {
                var kasten = new CheckBox { IsChecked = _pfeile.Contains((x.Id, v.Id)), IsEnabled = _bearbeitbar, Margin = new Thickness(8, 0, 0, 0),
                    Content = Schrift.Text(x.Id, "Normal", FontWeight.Normal, "Pinsel.text") };
                Avalonia.Automation.AutomationProperties.SetName(kasten, v.Id + EchtFormen2026Texte.KommtNach + x.Id);
                var von = x.Id;
                kasten.IsCheckedChanged += (_, _) =>
                {
                    if (_pfeile.Contains((von, v.Id)) != (kasten.IsChecked == true))
                    {
                        Avalonia.Threading.Dispatcher.UIThread.Post(() => PfeilUmschalten(von, v.Id));
                    }
                };
                vor.Children.Add(kasten);
            }
            inhalt.Children.Add(vor);
        }
        var krit = new CheckBox { IsChecked = _kritisch.Contains(v.Id), IsEnabled = _bearbeitbar,
            Content = Schrift.Text(EchtFormen2026Texte.AufKritischemPfad, "Normal", FontWeight.Normal, "Pinsel.text") };
        Avalonia.Automation.AutomationProperties.SetName(krit, v.Id + " " + EchtFormen2026Texte.AufKritischemPfad);
        krit.IsCheckedChanged += (_, _) =>
        {
            if (_kritisch.Contains(v.Id) != (krit.IsChecked == true))
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => KritischUmschalten(v.Id));
            }
        };
        inhalt.Children.Add(krit);
        _karte.Children.Add(Eingabe2026.Karte(inhalt));
    }

    public IReadOnlyCollection<(string Von, string Nach)> Pfeile => _pfeile;

    public IReadOnlyDictionary<string, string> Werte => _netz.Vorgaenge.SelectMany(v => EchtProjektnetzRechnung.AlleFelder.Select(f => v.Id + "." + f))
        .ToDictionary(f => f, Wert, StringComparer.Ordinal);

    public IReadOnlyCollection<string> Kritisch => _kritisch;

    /// <summary>Stand aus gespeichertem JSON setzen (Tests, Fotos), wie beim Oeffnen.</summary>
    public void Setzen(string json)
    {
        var k = Eingabe2026.Lesen(json);
        Laden(k);
        foreach (var (id, ort) in Lage(k) ?? [])
        {
            _bild.Verschieben(id, ort);
        }
        Karte();
        Neu();
    }

    /// <summary>Werkzeug fuer die Fotos und Tests: Vorgang waehlen wie per Antippen.</summary>
    public void VorgangWaehlen(string? id) => Waehlen(id);

    /// <summary>Fuer die Fotos: Gummiband eines Pfeils, der gerade gezogen wird.</summary>
    public void PfeilZiehenZeigen(string von, Point bis)
    {
        WerkzeugWaehlen(Werkzeug.Pfeil);
        _bild.Band = (_bild.Mitte(von), bis);
        _bild.InvalidateVisual();
    }

    public ProjektnetzBild Bild => _bild;

    private string JsonMitLage()
    {
        var werte = new JsonObject();
        foreach (var (f, t) in _werte.Where(w => !_netz.Vorgegeben.Contains(w.Key) && w.Value.Trim().Length > 0))
        {
            werte[f] = t.Trim();
        }
        var vor = new JsonObject();
        if (_zeichnen)
        {
            foreach (var g in _pfeile.GroupBy(p => p.Nach).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                vor[g.Key] = string.Join(", ", g.Select(p => p.Von).Order(StringComparer.Ordinal));
            }
        }
        var lage = new JsonObject();
        foreach (var v in _netz.Vorgaenge)
        {
            var (s, z) = _bild.Orte[v.Id];
            lage[v.Id] = new JsonArray(s, z);
        }
        return new JsonObject
        {
            ["werte"] = werte,
            ["vor"] = vor,
            ["pfad"] = string.Join(", ", _netz.Vorgaenge.Where(v => _kritisch.Contains(v.Id)).Select(v => v.Id)),
            ["lage"] = lage,
        }.ToJsonString();
    }

    public string Json => _werte.Values.All(w => w.Trim().Length == 0) && (!_zeichnen || _pfeile.Count == 0) && _kritisch.Count == 0 && !_bewegt
        ? "" : JsonMitLage();
}

/// <summary>
/// Antwortform "relational" (Format 7, Nico L-24 Frage 3 b): Formular je Tabelle, ein Feld je Attribut mit Kaestchen PK und FK,
/// bei FK die Zieltabelle waehlen. Gespeichert wird weiter die Schreibweise der Pruefung, je Zeile eine Tabelle
/// <c>Tier(TierNr [PK], Name, HalterNr [FK Tierhalter])</c>; die Vorgabe steht schon da. Darunter zeigt das Programm, wie es das
/// Modell versteht, und Hinweise (ohne Punkte), z. B. eine Tabelle ohne Primaerschluessel.
/// </summary>
public sealed partial class EchtRelationalTeil : StackPanel, IEchtEingabe2026
{
    private sealed record AttributFelder(TextBox Name, CheckBox Pk, CheckBox Fk, ComboBox Ziel);

    private sealed record TabellenFelder(TextBox Name, List<AttributFelder> Attribute);

    /// <summary>Stand des Formulars beim Umbau (FK-Kaestchen und Zieltabelle getrennt, damit nichts verloren geht).</summary>
    private sealed record AttributStand(string Name, bool Pk, bool Fk, string Ziel);

    private sealed record TabellenStand(string Name, IReadOnlyList<AttributStand> Attribute);

    private readonly bool _bearbeitbar;
    private readonly Action _geaendert;
    private readonly StackPanel _karten = new() { Spacing = 8 };
    private readonly StackPanel _vorschau = new() { Spacing = 4 };
    private readonly List<TabellenFelder> _tabellen = [];
    private bool _baut;

    public EchtRelationalTeil(IReadOnlyList<EchtRelTabelle> vorgabe, string text, bool bearbeitbar, Action geaendert)
    {
        (_bearbeitbar, _geaendert) = (bearbeitbar, geaendert);
        Spacing = 8;
        var fehler = new List<string>();
        var anfang = (text.Trim().Length > 0 ? Lesen(text, fehler) : vorgabe)
            .Select(t => new TabellenStand(t.Name, t.Attribute.Select(a => new AttributStand(a.Name, a.Pk, a.Fk.Length > 0, a.Fk)).ToList())).ToList();
        Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.RelHinweis));
        Children.Add(_karten);
        if (bearbeitbar)
        {
            Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.TabelleAnfuegen, () => Umbauen(t => t.Add(new TabellenStand("", [new AttributStand("", false, false, "")])))));
        }
        Children.Add(LernTeile.Label(EchtFormen2026Texte.SoVersteht));
        Children.Add(_vorschau);
        Aufbauen(anfang);
    }

    /// <summary>Das Modell aus den Feldern (leere Attribute fallen weg).</summary>
    public IReadOnlyList<EchtRelTabelle> Tabellen => _tabellen.Select(t => new EchtRelTabelle((t.Name.Text ?? "").Trim(), t.Attribute
        .Where(a => (a.Name.Text ?? "").Trim().Length > 0)
        .Select(a => new EchtRelAttribut((a.Name.Text ?? "").Trim(), a.Pk.IsChecked == true, a.Fk.IsChecked == true ? Ziel(a.Ziel) : "")).ToList()))
        .Where(t => t.Name.Length > 0 || t.Attribute.Count > 0).ToList();

    private static string Ziel(ComboBox c) => c.SelectedItem as string ?? "";

    /// <summary>Stand aus der Schreibweise der Pruefung setzen (Tests, Fotos), wie beim Oeffnen.</summary>
    public void Setzen(string text)
    {
        Aufbauen(Lesen(text, []).Select(t => new TabellenStand(t.Name, t.Attribute.Select(a => new AttributStand(a.Name, a.Pk, a.Fk.Length > 0, a.Fk)).ToList())).ToList());
        _geaendert();
    }

    public string Json => string.Join("\n", Tabellen.Select(EchtFormen2026.Darstellung));

    private void Umbauen(Action<List<TabellenStand>> aenderung)
    {
        var jetzt = _tabellen.Select(t => new TabellenStand(t.Name.Text ?? "", t.Attribute.Select(a => new AttributStand(a.Name.Text ?? "",
            a.Pk.IsChecked == true, a.Fk.IsChecked == true, Ziel(a.Ziel))).ToList())).ToList();
        aenderung(jetzt);
        Aufbauen(jetzt);
        _geaendert();
    }

    private void Aufbauen(IReadOnlyList<TabellenStand> tabellen)
    {
        _baut = true;
        _karten.Children.Clear();
        _tabellen.Clear();
        var namen = tabellen.Select(t => t.Name.Trim()).Where(n => n.Length > 0).ToList();
        for (var ti = 0; ti < tabellen.Count; ti++)
        {
            var t = tabellen[ti];
            var nr = ti;
            // Breite nach Platz (hoechstens 320): bei grosser Schrift am Handy ragte ein festes, mitwachsendes Feld aus der Karte
            var name = Eingabe2026.Feld(t.Name, EchtFormen2026Texte.Tabelle + " " + (ti + 1).ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.TabelleName, _bearbeitbar, Neu);
            name.MaxWidth = 320;
            name.HorizontalAlignment = HorizontalAlignment.Stretch;
            name.PlaceholderText = EchtFormen2026Texte.Tabellenname;
            name.LostFocus += (_, _) => Zielnamen();
            name.VerticalAlignment = VerticalAlignment.Center;
            var felder = new TabellenFelder(name, []);
            _tabellen.Add(felder);
            var inhalt = new StackPanel { Spacing = 6 };
            var kopf = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            kopf.Children.Add(new LernText(EchtFormen2026Texte.Tabelle, "Normal", FontWeight.Bold, "Pinsel.accent") { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            Grid.SetColumn(name, 1);
            kopf.Children.Add(name);
            inhalt.Children.Add(kopf);
            for (var ai = 0; ai < t.Attribute.Count; ai++)
            {
                var a = t.Attribute[ai];
                var anr = ai;
                // Name fuer Screenreader und Start-Test: Tabellenname, bei neuer Tabelle ohne Namen "Tabelle <Nr>"
                var wo = (t.Name.Trim().Length > 0 ? t.Name.Trim() : EchtFormen2026Texte.Tabelle + " " + (ti + 1).ToString(CultureInfo.InvariantCulture))
                    + EchtFormen2026Texte.AttributNr + (ai + 1).ToString(CultureInfo.InvariantCulture);
                var feld = Eingabe2026.Feld(a.Name, wo, _bearbeitbar, Neu, 130);
                feld.PlaceholderText = EchtFormen2026Texte.Attribut;
                var pk = Kaestchen(EchtFormen2026Texte.Pk, wo + EchtFormen2026Texte.Primaerschluessel, a.Pk);
                var fk = Kaestchen(EchtFormen2026Texte.Fk, wo + EchtFormen2026Texte.Fremdschluessel, a.Fk);
                var auswahl = Eingabe2026.Auswahl(namen, wo + EchtFormen2026Texte.ZeigtAuf, namen.IndexOf(a.Ziel), _bearbeitbar, Neu);
                auswahl.PlaceholderText = EchtFormen2026Texte.TabelleWaehlen;
                auswahl.IsVisible = a.Fk;
                fk.IsCheckedChanged += (_, _) =>
                {
                    auswahl.IsVisible = fk.IsChecked == true;
                    Neu();
                };
                felder.Attribute.Add(new AttributFelder(feld, pk, fk, auswahl));
                var zeile = new WrapPanel { Orientation = Orientation.Horizontal };
                foreach (var c in new Control[] { feld, pk, fk })
                {
                    c.Margin = new Thickness(0, 0, 10, 4);
                    c.VerticalAlignment = VerticalAlignment.Center;
                    zeile.Children.Add(c);
                }
                if (_bearbeitbar)
                {
                    var weg = Eingabe2026.Knopf(EchtFormen2026Texte.Weg, () => Umbauen(l => l[nr] = l[nr] with { Attribute = l[nr].Attribute.Where((_, k) => k != anr).ToList() }));
                    Avalonia.Automation.AutomationProperties.SetName(weg, wo + EchtFormen2026Texte.Loeschen);
                    weg.Margin = new Thickness(0, 0, 10, 4);
                    zeile.Children.Add(weg);
                }
                auswahl.Margin = new Thickness(0, 0, 10, 4);
                zeile.Children.Add(auswahl);
                inhalt.Children.Add(zeile);
            }
            if (_bearbeitbar)
            {
                var unten = new WrapPanel { Orientation = Orientation.Horizontal };
                var neu = Eingabe2026.Knopf(EchtFormen2026Texte.AttributAnfuegen, () => Umbauen(l => l[nr] = l[nr] with
                {
                    Attribute = [.. l[nr].Attribute, new AttributStand("", false, false, "")],
                }));
                neu.Margin = new Thickness(0, 0, 8, 4);
                unten.Children.Add(neu);
                unten.Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.TabelleLoeschen, () => Umbauen(l => l.RemoveAt(nr))));
                inhalt.Children.Add(unten);
            }
            _karten.Children.Add(Eingabe2026.Karte(inhalt));
        }
        _baut = false;
        Vorschau();
    }

    private CheckBox Kaestchen(string text, string name, bool an)
    {
        var k = new CheckBox { IsChecked = an, IsEnabled = _bearbeitbar, MinHeight = 40, Content = Schrift.Text(text, "Normal", FontWeight.Normal, "Pinsel.text") };
        Avalonia.Automation.AutomationProperties.SetName(k, name);
        k.IsCheckedChanged += (_, _) => Neu();
        return k;
    }

    /// <summary>Nach dem Umbenennen einer Tabelle: Auswahl der Zieltabellen neu fuellen (gewaehlter Name bleibt, wenn es ihn noch gibt).</summary>
    private void Zielnamen()
    {
        var namen = _tabellen.Select(t => (t.Name.Text ?? "").Trim()).Where(n => n.Length > 0).ToList();
        _baut = true;
        foreach (var a in _tabellen.SelectMany(t => t.Attribute))
        {
            var war = Ziel(a.Ziel);
            if (!a.Ziel.Items.Cast<string>().SequenceEqual(namen))
            {
                a.Ziel.ItemsSource = namen;
                a.Ziel.SelectedIndex = namen.IndexOf(war);
            }
        }
        _baut = false;
    }

    private void Neu()
    {
        if (_baut)
        {
            return;
        }
        Vorschau();
        _geaendert();
    }

    /// <summary>Zeilen lesen; nicht lesbare Zeilen kommen in <paramref name="fehler"/> (Rechnung in <see cref="EchtRelationalSchreibweise"/>).</summary>
    public static IReadOnlyList<EchtRelTabelle> Lesen(string text, List<string> fehler) => EchtRelationalSchreibweise.Lesen(text, fehler);

    private void Vorschau()
    {
        _vorschau.Children.Clear();
        var fehler = new List<string>();
        var tabellen = Tabellen;
        foreach (var t in tabellen)
        {
            var zeile = new WrapPanel();
            zeile.Children.Add(Schrift.Text(t.Name + " ( ", "Normal", FontWeight.Bold, "Pinsel.text"));
            for (var i = 0; i < t.Attribute.Count; i++)
            {
                var a = t.Attribute[i];
                // nur der Name ist unterstrichen, nicht das Komma danach
                var name = new TextBlock { Text = (a.Fk.Length > 0 ? "↑" : "") + a.Name, TextDecorations = a.Pk ? TextDecorations.Underline : null }
                    .Groesse().Farbe(TextBlock.ForegroundProperty, a.Fk.Length > 0 ? "Pinsel.accent" : "Pinsel.text");
                zeile.Children.Add(name);
                if (i < t.Attribute.Count - 1)
                {
                    zeile.Children.Add(new TextBlock { Text = ", " }.Groesse().Farbe(TextBlock.ForegroundProperty, "Pinsel.text"));
                }
            }
            zeile.Children.Add(Schrift.Text(" )", "Normal", FontWeight.Bold, "Pinsel.text"));
            _vorschau.Children.Add(zeile);
        }
        foreach (var h in fehler.Concat(EchtFormen2026.Hinweise(tabellen)))
        {
            _vorschau.Children.Add(new LernText(EchtFormen2026Texte.RelHinweisVorsatz + h, "Klein", FontWeight.Normal, "Pinsel.yellow"));
        }
        _vorschau.Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.RelLegende));
    }
}

/// <summary>
/// Antwortform "achsen" (Format 7): Art des Diagramms waehlen, Achsen beschriften, je Kategorie den Wert eintragen; das Programm
/// zeichnet das Diagramm sofort mit.
/// </summary>
public sealed class EchtAchsenTeil : StackPanel, IEchtEingabe2026
{
    private static readonly IReadOnlyDictionary<string, string> ArtName = EchtFormen2026Texte.ArtName;
    private readonly EchtAchsen _a;
    private readonly ComboBox _art;
    private readonly TextBox _x;
    private readonly TextBox _y;
    private readonly List<List<TextBox>> _werte = [];
    private readonly AchsenBild _bild;

    public EchtAchsenTeil(EchtAchsen a, string json, bool bearbeitbar, Action geaendert)
    {
        _a = a;
        Spacing = 8;
        var k = Eingabe2026.Lesen(json);
        void Neu()
        {
            Zeichnen();
            geaendert();
        }
        var art = Math.Max(0, a.Arten.ToList().IndexOf(Eingabe2026.Text(k["art"])));
        _art = Eingabe2026.Auswahl(a.Arten.Select(x => ArtName[x]).ToList(), EchtFormen2026Texte.ArtDesDiagramms, art, bearbeitbar, Neu);
        Children.Add(new FeldZeile(Schrift.Text(EchtFormen2026Texte.Art, "Normal", FontWeight.Bold, "Pinsel.text"), _art));
        _x = Eingabe2026.Feld(Eingabe2026.Text(k["x"]), EchtFormen2026Texte.BeschriftungX, bearbeitbar, Neu, 220);
        _y = Eingabe2026.Feld(Eingabe2026.Text(k["y"]), EchtFormen2026Texte.BeschriftungY, bearbeitbar, Neu, 220);
        Children.Add(new FeldZeile(Schrift.Text(EchtFormen2026Texte.XAchse, "Normal", FontWeight.Bold, "Pinsel.text"), _x));
        Children.Add(new FeldZeile(Schrift.Text(EchtFormen2026Texte.YAchse, "Normal", FontWeight.Bold, "Pinsel.text"), _y));
        for (var r = 0; r < a.Muster.Reihen.Count; r++)
        {
            var reihe = new List<TextBox>();
            var zeile = new WrapPanel();
            if (a.Muster.Reihen.Count > 1)
            {
                zeile.Children.Add(Schrift.Text(a.Muster.Reihen[r].Name + ":", "Normal", FontWeight.Bold, "Pinsel.text"));
            }
            for (var i = 0; i < a.Muster.Kategorien.Count; i++)
            {
                var feld = Eingabe2026.Feld(Eingabe2026.Text(k["werte"]?[r]?[i]), a.Muster.Kategorien[i] + EchtFormen2026Texte.Wert, bearbeitbar, Neu, 70);
                feld.HorizontalContentAlignment = HorizontalAlignment.Center;
                reihe.Add(feld);
                zeile.Children.Add(new StackPanel { Spacing = 1, Margin = new Thickness(0, 0, 8, 6), Children = { Eingabe2026.Hinweis(a.Muster.Kategorien[i]), feld } });
            }
            _werte.Add(reihe);
            Children.Add(zeile);
        }
        _bild = new AchsenBild("saeulen", "", "", a.Muster.Kategorien, []);
        Avalonia.Automation.AutomationProperties.SetName(_bild, EchtFormen2026Texte.DiagrammName);
        Children.Add(LernTeile.Label(EchtFormen2026Texte.SoSiehtAus));
        Children.Add(new Bildkasten(_bild));
        Zeichnen();
    }

    public string Art => _a.Arten[Math.Max(0, _art.SelectedIndex)];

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

/// <summary>
/// Antwortform Sequenzdiagramm (Zeichnen, Diagramm "sequenz", Format 7, Nico L-24 Frage 1 b): das Diagramm entsteht im Bild wie
/// im eEPK-Baukasten. Werkzeug EchtFormen2026Texte.SeqNachricht: von der Lebenslinie des Absenders zur Lebenslinie des Empfaengers ziehen (oder
/// beide nacheinander antippen), die Art steht in der Auswahl daneben. Werkzeug "Fragment": ueber die Nachrichten ziehen, die es
/// umfasst. "Lebenslinie anfuegen" setzt einen neuen Teilnehmer rechts an. Antippen waehlt eine Nachricht oder Lebenslinie; ihre
/// Angaben stehen darunter (Text, Art, Reihenfolge, Loeschen). Die Vorgabe steht fest im Bild. Rueckgaengig nimmt den letzten
/// Schritt zurueck. Gespeichert wie bisher {"nachrichten", "fragment"}, dazu neue Teilnehmer {"teilnehmer"}.
/// </summary>
public sealed class EchtSequenzTeil : StackPanel, IEchtEingabe2026
{
    private enum Werkzeug
    {
        Waehlen,
        Nachricht,
        Fragment,
    }

    private static readonly IReadOnlyList<string> Arten = ["synchron", "asynchron", "antwort", "erzeugen"];
    private static readonly IReadOnlyList<string> ArtNamen = EchtFormen2026Texte.ArtNamen;
    private static readonly IReadOnlyList<string> Fragmente = ["alt", "opt", "loop"];
    private static readonly IReadOnlyList<string> FragmentNamen = EchtFormen2026Texte.FragmentNamen;
    private readonly EchtSequenz _vorgabe;
    private readonly bool _bearbeitbar;
    private readonly Action _geaendert;
    private readonly List<EchtTeilnehmer> _neue = [];
    private readonly List<EchtNachricht> _eigene = [];
    private (string Typ, string Bedingung, int Von, int Bis, int? SonstAb, string Sonst)? _fragment;
    private readonly Stack<string> _zurueck = new();
    private readonly SequenzBild _bild;
    private readonly StackPanel _karte = new() { Spacing = 6 };
    private readonly LernText _hinweis;
    private readonly Dictionary<Werkzeug, Button> _knoepfe = [];
    private readonly ComboBox? _art;
    private Werkzeug _werkzeug = Werkzeug.Waehlen;
    private int? _gewaehlt;
    private string? _gewaehltTeilnehmer;
    private bool _fragmentGewaehlt;
    private string? _anfang;
    private (Point Wo, string Linie, bool Gezogen)? _druck;

    public EchtSequenzTeil(EchtSequenz vorgabe, string json, bool bearbeitbar, Action geaendert)
    {
        (_vorgabe, _bearbeitbar, _geaendert) = (vorgabe, bearbeitbar, geaendert);
        Spacing = 8;
        Laden(Eingabe2026.Lesen(json));
        _bild = new SequenzBild(Ganz) { Frei = bearbeitbar };
        Avalonia.Automation.AutomationProperties.SetName(_bild, EchtFormen2026Texte.SequenzName);
        _hinweis = Eingabe2026.Hinweis("");
        Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.SequenzVorgabe + vorgabe.Nachrichten.Count.ToString(CultureInfo.InvariantCulture)
            + EchtFormen2026Texte.SequenzVorgabeRest));
        if (bearbeitbar)
        {
            var leiste = new WrapPanel { Orientation = Orientation.Horizontal };
            void Knopf(Werkzeug w, string text)
            {
                var b = Eingabe2026.Knopf(text, () => WerkzeugWaehlen(w));
                b.Margin = new Thickness(0, 0, 8, 8);
                _knoepfe[w] = b;
                leiste.Children.Add(b);
            }
            Knopf(Werkzeug.Waehlen, EchtFormen2026Texte.SeqWaehlen);
            Knopf(Werkzeug.Nachricht, EchtFormen2026Texte.SeqNachricht);
            _art = Eingabe2026.Auswahl(ArtNamen, EchtFormen2026Texte.ArtNeueNachricht, 0, true, () => { });
            _art.Margin = new Thickness(0, 0, 8, 8);
            _art.VerticalAlignment = VerticalAlignment.Center;
            leiste.Children.Add(_art);
            Knopf(Werkzeug.Fragment, EchtFormen2026Texte.SeqFragment);
            foreach (var (text, klick) in new (string, Action)[] { (EchtFormen2026Texte.LebenslinieAnfuegen, LebenslinieAnfuegen), (EchtFormen2026Texte.Rueckgaengig, Rueckgaengig) })
            {
                var b = Eingabe2026.Knopf(text, klick);
                b.Margin = new Thickness(0, 0, 8, 8);
                leiste.Children.Add(b);
            }
            Children.Add(leiste);
            Children.Add(_hinweis);
            _bild.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
            _bild.PointerPressed += Gedrueckt;
            _bild.PointerMoved += Bewegt;
            _bild.PointerReleased += Losgelassen;
        }
        Children.Add(new Bildkasten(_bild));
        Children.Add(_karte);
        WerkzeugWaehlen(Werkzeug.Waehlen);
    }

    private void Laden(JsonObject k)
    {
        _neue.Clear();
        _eigene.Clear();
        _fragment = null;
        foreach (var t in (k["teilnehmer"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var id = Eingabe2026.Text(t["id"]);
            if (id.Length > 0 && _vorgabe.Teilnehmer.All(x => x.Id != id) && _neue.All(x => x.Id != id))
            {
                _neue.Add(new EchtTeilnehmer(id, Eingabe2026.Text(t["typ"]) == "akteur" ? "akteur" : "objekt", Eingabe2026.Text(t["text"])));
            }
        }
        var ids = Teilnehmer.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var n in (k["nachrichten"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var typ = Eingabe2026.Text(n["typ"]);
            var von = Eingabe2026.Text(n["von"]);
            var nach = Eingabe2026.Text(n["nach"]);
            _eigene.Add(new EchtNachricht(ids.Contains(von) ? von : Teilnehmer[0].Id, ids.Contains(nach) ? nach : Teilnehmer[0].Id, Eingabe2026.Text(n["text"]),
                Arten.Contains(typ) ? typ : "synchron"));
        }
        if (k["fragment"] is JsonObject f && Fragmente.Contains(Eingabe2026.Text(f["typ"])))
        {
            static int? Zahl(string t) => int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : null;
            if (Zahl(Eingabe2026.Text(f["von"])) is { } von && Zahl(Eingabe2026.Text(f["bis"])) is { } bis)
            {
                _fragment = (Eingabe2026.Text(f["typ"]), Eingabe2026.Text(f["bedingung"]), von, bis, Zahl(Eingabe2026.Text(f["sonst_ab"])),
                    Eingabe2026.Text(f["sonst_bedingung"]));
            }
        }
    }

    private IReadOnlyList<EchtTeilnehmer> Teilnehmer => [.. _vorgabe.Teilnehmer, .. _neue];

    private int Gesamt => _vorgabe.Nachrichten.Count + _eigene.Count;

    /// <summary>Vorgabe plus eigene Teilnehmer, Nachrichten und Fragment (Nummern ab 1 wie im Bild).</summary>
    public EchtSequenz Ganz
    {
        get
        {
            var nachrichten = _vorgabe.Nachrichten.Concat(_eigene).ToList();
            var fragmente = new List<EchtFragment>(_vorgabe.Fragmente);
            if (_fragment is { } f && f.Von >= 1 && f.Bis >= f.Von && f.Bis <= nachrichten.Count)
            {
                var ab = f.SonstAb is { } s && s > f.Von && s <= f.Bis && f.Typ == "alt" ? s - 1 : (int?)null;
                fragmente.Add(new EchtFragment(f.Typ, f.Bedingung, f.Von - 1, f.Bis - 1, ab, ab is null ? "" : f.Sonst));
            }
            return new EchtSequenz(Teilnehmer, nachrichten, fragmente);
        }
    }

    private void WerkzeugWaehlen(Werkzeug w)
    {
        _werkzeug = w;
        _anfang = null;
        _bild.MarkiertTeilnehmer = _gewaehltTeilnehmer;
        foreach (var (wz, b) in _knoepfe)
        {
            b.BorderThickness = new Thickness(wz == w ? 3 : 1);
            b.Farbe(Button.BorderBrushProperty, wz == w ? "Pinsel.accent" : "Pinsel.border");
        }
        _hinweis.Text = w switch
        {
            Werkzeug.Nachricht => EchtFormen2026Texte.SeqHinweisNachricht,
            Werkzeug.Fragment => EchtFormen2026Texte.SeqHinweisFragment,
            _ => EchtFormen2026Texte.SeqHinweisWaehlen,
        };
        _bild.InvalidateVisual();
    }

    private string Speicher() => new JsonObject
    {
        ["teilnehmer"] = new JsonArray([.. _neue.Select(t => (JsonNode)new JsonObject { ["id"] = t.Id, ["typ"] = t.Typ, ["text"] = t.Text })]),
        ["nachrichten"] = new JsonArray([.. _eigene.Select(n => (JsonNode)new JsonObject { ["von"] = n.Von, ["nach"] = n.Nach, ["typ"] = n.Typ, ["text"] = n.Text })]),
        ["fragment"] = _fragment is { } f ? new JsonObject
        {
            ["typ"] = f.Typ, ["bedingung"] = f.Bedingung, ["von"] = f.Von.ToString(CultureInfo.InvariantCulture), ["bis"] = f.Bis.ToString(CultureInfo.InvariantCulture),
            ["sonst_ab"] = f.SonstAb?.ToString(CultureInfo.InvariantCulture) ?? "", ["sonst_bedingung"] = f.Sonst,
        } : new JsonObject { ["typ"] = "" },
    }.ToJsonString();

    public string Json => _eigene.Count == 0 && _fragment is null && _neue.Count == 0 ? "" : Speicher();

    private void Merken() => _zurueck.Push(Speicher());

    private void Rueckgaengig()
    {
        if (_zurueck.Count == 0)
        {
            return;
        }
        Laden(Eingabe2026.Lesen(_zurueck.Pop()));
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, null, false);
        Neu();
    }

    private void Neu(bool karte = true)
    {
        _bild.Daten = Ganz;
        _bild.Markiert = _gewaehlt;
        _bild.MarkiertTeilnehmer = _gewaehltTeilnehmer;
        if (karte)
        {
            Karte();
        }
        _geaendert();
    }

    private void NachrichtAnfuegen(string von, string nach)
    {
        Merken();
        _eigene.Add(new EchtNachricht(von, nach, "", Arten[Math.Max(0, _art?.SelectedIndex ?? 0)]));
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (Gesamt - 1, null, false);
        Neu();
        Avalonia.Threading.Dispatcher.UIThread.Post(() => _karte.Nachfahren().OfType<TextBox>().FirstOrDefault()?.Focus());
    }

    private void LebenslinieAnfuegen()
    {
        Merken();
        var nr = 1;
        while (Teilnehmer.Any(t => t.Id == "t" + nr.ToString(CultureInfo.InvariantCulture)))
        {
            nr++;
        }
        var id = "t" + nr.ToString(CultureInfo.InvariantCulture);
        _neue.Add(new EchtTeilnehmer(id, "objekt", EchtFormen2026Texte.NeueLebenslinie));
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, id, false);
        Neu();
    }

    private void Gedrueckt(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        var p = e.GetPosition(_bild);
        _druck = (p, _bild.TeilnehmerBei(p.X), false);
        e.Pointer.Capture(_bild);
        e.PreventGestureRecognition();   // Finger: Ziehen im Bild statt Wischen der Seite
        e.Handled = true;
    }

    private void Bewegt(object? sender, Avalonia.Input.PointerEventArgs e)
    {
        if (_druck is not { } d)
        {
            return;
        }
        var p = e.GetPosition(_bild);
        if (!d.Gezogen && Math.Abs(p.X - d.Wo.X) + Math.Abs(p.Y - d.Wo.Y) < 8)
        {
            return;
        }
        _druck = d with { Gezogen = true };
        e.PreventGestureRecognition();
        if (_werkzeug == Werkzeug.Nachricht)
        {
            _bild.Band = (new Point(_bild.LinieX(d.Linie), d.Wo.Y), p);
        }
        else if (_werkzeug == Werkzeug.Fragment)
        {
            _bild.FragmentBand = (Math.Min(d.Wo.Y, p.Y), Math.Max(d.Wo.Y, p.Y));
        }
        _bild.InvalidateVisual();
        e.Handled = true;
    }

    private void Losgelassen(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
    {
        if (_druck is not { } d)
        {
            return;
        }
        _druck = null;
        e.Pointer.Capture(null);
        _bild.Band = null;
        _bild.FragmentBand = null;
        var p = e.GetPosition(_bild);
        var linie = _bild.TeilnehmerBei(p.X);
        switch (_werkzeug)
        {
            case Werkzeug.Nachricht when d.Gezogen && linie != d.Linie:
                NachrichtAnfuegen(d.Linie, linie);
                break;
            case Werkzeug.Nachricht when !d.Gezogen:
                if (_anfang is { } von)
                {
                    _anfang = null;
                    _bild.MarkiertTeilnehmer = null;
                    NachrichtAnfuegen(von, linie);
                }
                else
                {
                    _anfang = linie;
                    _bild.MarkiertTeilnehmer = linie;
                }
                break;
            case Werkzeug.Fragment when d.Gezogen:
                var a = _bild.NaechsteNachricht(Math.Min(d.Wo.Y, p.Y));
                var b = _bild.NaechsteNachricht(Math.Max(d.Wo.Y, p.Y));
                if (a >= 0)
                {
                    Merken();
                    _fragment = (_fragment?.Typ ?? "alt", _fragment?.Bedingung ?? "", a + 1, b + 1, null, _fragment?.Sonst ?? "");
                    (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, null, true);
                    Neu();
                }
                break;
            case Werkzeug.Waehlen when !d.Gezogen:
                if (p.Y < _bild.KopfHoehe)
                {
                    (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, linie, false);
                }
                else
                {
                    (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (_bild.NachrichtBei(p.Y), null, false);
                }
                _bild.Markiert = _gewaehlt;
                _bild.MarkiertTeilnehmer = _gewaehltTeilnehmer;
                Karte();
                break;
        }
        _bild.InvalidateVisual();
        e.Handled = true;
    }

    /// <summary>Karte des Gewaehlten (Nachricht, Lebenslinie oder Fragment), dazu die Auswahl fuer Tastatur und Screenreader.</summary>
    private void Karte()
    {
        _karte.Children.Clear();
        var eintraege = new List<(string Name, Action Waehlen)>();
        var g = Ganz;
        for (var i = 0; i < g.Nachrichten.Count; i++)
        {
            var nr = i;
            eintraege.Add((EchtFormen2026Texte.Nachricht + (i + 1).ToString(CultureInfo.InvariantCulture) + ": " + g.Nachrichten[i].Text, () => (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (nr, null, false)));
        }
        foreach (var t in Teilnehmer)
        {
            eintraege.Add((EchtFormen2026Texte.Lebenslinie + t.Text, () => (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, t.Id, false)));
        }
        if (_fragment is not null)
        {
            eintraege.Add((EchtFormen2026Texte.Fragment, () => (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, null, true)));
        }
        var jetzt = _gewaehlt is { } gw ? gw : _gewaehltTeilnehmer is { } gt ? g.Nachrichten.Count + Teilnehmer.ToList().FindIndex(t => t.Id == gt)
            : _fragmentGewaehlt ? eintraege.Count - 1 : -1;
        var auswahl = Eingabe2026.Auswahl(eintraege.Select(x => x.Name).ToList(), EchtFormen2026Texte.Gewaehlt, jetzt, true, () => { });
        auswahl.PlaceholderText = EchtFormen2026Texte.NichtsGewaehlt;
        auswahl.SelectionChanged += (_, _) =>
        {
            if (auswahl.SelectedIndex >= 0 && auswahl.SelectedIndex != jetzt)
            {
                eintraege[auswahl.SelectedIndex].Waehlen();
                Avalonia.Threading.Dispatcher.UIThread.Post(() => Neu(karte: true));
            }
        };
        _karte.Children.Add(new FeldZeile(Schrift.Text(EchtFormen2026Texte.Gewaehlt, "Normal", FontWeight.Bold, "Pinsel.text"), auswahl));
        var inhalt = new StackPanel { Spacing = 6 };
        if (_gewaehlt is { } m && m < g.Nachrichten.Count)
        {
            NachrichtKarte(inhalt, m);
        }
        else if (_gewaehltTeilnehmer is { } id)
        {
            TeilnehmerKarte(inhalt, id);
        }
        else if (_fragmentGewaehlt && _fragment is not null)
        {
            FragmentKarte(inhalt);
        }
        else
        {
            if (_bearbeitbar)
            {
                _karte.Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.NachrichtAnfuegen, () => NachrichtAnfuegen(Teilnehmer[0].Id, Teilnehmer[Math.Min(1, Teilnehmer.Count - 1)].Id)));
            }
            return;
        }
        _karte.Children.Add(Eingabe2026.Karte(inhalt));
    }

    private void NachrichtKarte(StackPanel inhalt, int m)
    {
        var g = Ganz;
        var n = g.Nachrichten[m];
        var eigen = m >= _vorgabe.Nachrichten.Count && _bearbeitbar;
        var k = m - _vorgabe.Nachrichten.Count;
        string Name(string id) => Teilnehmer.FirstOrDefault(t => t.Id == id)?.Text ?? id;
        inhalt.Children.Add(new LernText(EchtFormen2026Texte.Nachricht + (m + 1).ToString(CultureInfo.InvariantCulture) + ": " + Name(n.Von) + " → " + Name(n.Nach)
            + (eigen ? "" : EchtFormen2026Texte.Vorgegeben), "Normal", FontWeight.Bold, "Pinsel.accent"));
        if (!eigen)
        {
            return;
        }
        var text = Eingabe2026.Feld(n.Text, EchtFormen2026Texte.Nachricht + (m + 1).ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.NachrichtTextName, true, () => { }, 220);
        text.PlaceholderText = EchtFormen2026Texte.NachrichtTextPlatzhalter;
        text.TextChanged += (_, _) =>
        {
            _eigene[k] = _eigene[k] with { Text = text.Text ?? "" };
            Neu(karte: false);
        };
        var art = Eingabe2026.Auswahl(ArtNamen, EchtFormen2026Texte.Nachricht + (m + 1).ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.NachrichtArtName, Arten.ToList().IndexOf(n.Typ), true, () => { });
        art.SelectionChanged += (_, _) =>
        {
            if (art.SelectedIndex >= 0 && Arten[art.SelectedIndex] != _eigene[k].Typ)
            {
                Merken();
                _eigene[k] = _eigene[k] with { Typ = Arten[art.SelectedIndex] };
                Neu(karte: false);
            }
        };
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Text), text));
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Art), art));
        var knoepfe = new WrapPanel { Orientation = Orientation.Horizontal };
        void Knopf(string t, bool an, Action tun)
        {
            var b = Eingabe2026.Knopf(t, () =>
            {
                Merken();
                tun();
                Neu();
            });
            b.IsEnabled = an;
            b.Margin = new Thickness(0, 0, 8, 6);
            knoepfe.Children.Add(b);
        }
        Knopf(EchtFormen2026Texte.NachOben, k > 0, () =>
        {
            (_eigene[k - 1], _eigene[k]) = (_eigene[k], _eigene[k - 1]);
            _gewaehlt = m - 1;
        });
        Knopf(EchtFormen2026Texte.NachUnten, k < _eigene.Count - 1, () =>
        {
            (_eigene[k + 1], _eigene[k]) = (_eigene[k], _eigene[k + 1]);
            _gewaehlt = m + 1;
        });
        Knopf(EchtFormen2026Texte.RichtungTauschen, true, () => _eigene[k] = _eigene[k] with { Von = _eigene[k].Nach, Nach = _eigene[k].Von });
        Knopf(EchtFormen2026Texte.Loeschen2, true, () =>
        {
            _eigene.RemoveAt(k);
            _gewaehlt = null;
            if (_fragment is { } f && f.Bis > Gesamt)
            {
                _fragment = null;
            }
        });
        inhalt.Children.Add(knoepfe);
    }

    private void TeilnehmerKarte(StackPanel inhalt, string id)
    {
        var t = Teilnehmer.First(x => x.Id == id);
        var neu = _neue.FindIndex(x => x.Id == id);
        inhalt.Children.Add(new LernText(EchtFormen2026Texte.Lebenslinie + t.Text + (neu < 0 ? EchtFormen2026Texte.Vorgegeben : ""), "Normal", FontWeight.Bold, "Pinsel.accent"));
        if (neu < 0 || !_bearbeitbar)
        {
            return;
        }
        var name = Eingabe2026.Feld(t.Text, EchtFormen2026Texte.LebenslinieName, true, () => { }, 200);
        name.PlaceholderText = EchtFormen2026Texte.LebenslinieTypPlatzhalter;
        name.TextChanged += (_, _) =>
        {
            _neue[neu] = _neue[neu] with { Text = name.Text ?? "" };
            Neu(karte: false);
        };
        var typ = Eingabe2026.Auswahl(EchtFormen2026Texte.LebenslinieArten, EchtFormen2026Texte.LebenslinieArt, t.Typ == "akteur" ? 1 : 0, true, () => { });
        typ.SelectionChanged += (_, _) =>
        {
            Merken();
            _neue[neu] = _neue[neu] with { Typ = typ.SelectedIndex == 1 ? "akteur" : "objekt" };
            Neu(karte: false);
        };
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Name), name));
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Art), typ));
        inhalt.Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.LebenslinieLoeschen, () =>
        {
            Merken();
            _neue.RemoveAt(neu);
            _eigene.RemoveAll(n => n.Von == id || n.Nach == id);
            _gewaehltTeilnehmer = null;
            if (_fragment is { } f && f.Bis > Gesamt)
            {
                _fragment = null;
            }
            Neu();
        }));
    }

    private void FragmentKarte(StackPanel inhalt)
    {
        var f = _fragment!.Value;
        inhalt.Children.Add(new LernText(EchtFormen2026Texte.FragmentUeber + f.Von.ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.Bis + f.Bis.ToString(CultureInfo.InvariantCulture),
            "Normal", FontWeight.Bold, "Pinsel.accent"));
        if (!_bearbeitbar)
        {
            return;
        }
        var typ = Eingabe2026.Auswahl(FragmentNamen, EchtFormen2026Texte.FragmentArt, Fragmente.ToList().IndexOf(f.Typ), true, () => { });
        var bed = Eingabe2026.Feld(f.Bedingung, EchtFormen2026Texte.FragmentBedingung, true, () => { }, 180);
        bed.PlaceholderText = EchtFormen2026Texte.BedingungPlatzhalter;
        var sonstListe = new List<string> { EchtFormen2026Texte.OhneSonst };
        sonstListe.AddRange(Enumerable.Range(f.Von + 1, Math.Max(0, f.Bis - f.Von)).Select(i => EchtFormen2026Texte.AbNachricht + i.ToString(CultureInfo.InvariantCulture)));
        var ab = Eingabe2026.Auswahl(sonstListe, EchtFormen2026Texte.SonstTeilAb, f.SonstAb is { } s ? s - f.Von : 0, f.Typ == "alt", () => { });
        var sonst = Eingabe2026.Feld(f.Sonst, EchtFormen2026Texte.SonstBedingung, true, () => { }, 120);
        sonst.PlaceholderText = EchtFormen2026Texte.SonstPlatzhalter;
        void Lesen()
        {
            var t = Fragmente[Math.Max(0, typ.SelectedIndex)];
            _fragment = (t, bed.Text ?? "", f.Von, f.Bis, t == "alt" && ab.SelectedIndex > 0 ? f.Von + ab.SelectedIndex : null, sonst.Text ?? "");
            ab.IsEnabled = t == "alt";
            Neu(karte: false);
        }
        typ.SelectionChanged += (_, _) => Lesen();
        bed.TextChanged += (_, _) => Lesen();
        ab.SelectionChanged += (_, _) => Lesen();
        sonst.TextChanged += (_, _) => Lesen();
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Art), typ));
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.Bedingung), bed));
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.SonstTeil), ab));
        inhalt.Children.Add(new FeldZeile(Eingabe2026.Hinweis(EchtFormen2026Texte.SonstBedingung), sonst));
        inhalt.Children.Add(Eingabe2026.Knopf(EchtFormen2026Texte.FragmentLoeschen, () =>
        {
            Merken();
            _fragment = null;
            _fragmentGewaehlt = false;
            Neu();
        }));
    }

    /// <summary>Stand aus gespeichertem JSON setzen (Tests, Fotos), wie beim Oeffnen.</summary>
    public void Setzen(string json)
    {
        Laden(Eingabe2026.Lesen(json));
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (null, null, false);
        Neu();
    }

    /// <summary>Fuer Fotos und Tests: Werkzeug und Zustand wie nach Bedienung zeigen.</summary>
    public void FotoZiehen(int vonSpalte, Point bis)
    {
        WerkzeugWaehlen(Werkzeug.Nachricht);
        var t = Teilnehmer[Math.Clamp(vonSpalte, 0, Teilnehmer.Count - 1)];
        _bild.Band = (new Point(_bild.LinieX(t.Id), _bild.NeueY), bis);
        _bild.InvalidateVisual();
    }

    public void FotoWaehlen(int nachricht)
    {
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (nachricht, null, false);
        Neu();
    }

    public SequenzBild Bild => _bild;
}

/// <summary>Antwortform "skizze" (Format 7): freie Skizze mit Maus, Stift oder Finger, Knoepfe Rueckgaengig und Alles loeschen.</summary>
public sealed class EchtSkizzeTeil : StackPanel, IEchtEingabe2026
{
    private readonly SkizzenFlaeche _flaeche;

    public EchtSkizzeTeil(EchtSkizze s, string json, bool bearbeitbar, Action geaendert)
    {
        Spacing = 8;
        _flaeche = new SkizzenFlaeche(s.Hintergrund == "kaestchen", SkizzenFlaeche.Lesen(json), bearbeitbar);
        Avalonia.Automation.AutomationProperties.SetName(_flaeche, EchtFormen2026Texte.SkizzeName);
        _flaeche.Geaendert += geaendert;
        Children.Add(Eingabe2026.Hinweis(EchtFormen2026Texte.SkizzeHinweis));
        Children.Add(new Bildkasten(_flaeche));
        if (bearbeitbar)
        {
            // nebeneinander, bei grosser Schrift am Handy untereinander (Layoutpruefung: EchtFormen2026Texte.AllesLoeschen ragte ueber den Rand)
            var leiste = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var k in new[] { Eingabe2026.Knopf(EchtFormen2026Texte.Rueckgaengig, _flaeche.Rueckgaengig), Eingabe2026.Knopf(EchtFormen2026Texte.AllesLoeschen, _flaeche.Leeren) })
            {
                k.Margin = new Thickness(0, 0, 8, 8);
                leiste.Children.Add(k);
            }
            Children.Add(leiste);
        }
    }

    public string Json => _flaeche.Json;
}
