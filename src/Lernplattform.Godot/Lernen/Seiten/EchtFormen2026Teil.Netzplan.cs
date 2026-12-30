using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.GodotLernen.Seiten.Zeichnen;
using Lernplattform.Views;
using GD = Godot;

namespace Lernplattform.GodotLernen.Seiten;

// Kein "using Godot" (Point waere doppelt), Godot nur ueber GD.

/// <summary>
/// Antwortform "netzplan" (Format 7, Nico L-24 Frage 2 b) wie EchtNetzplanTeil der App: der Netzplan entsteht im Bild. Jeder Vorgang ist
/// ein Knoten (oben FAZ | Dauer | FEZ, unten SAZ | GP | FP | SEZ). Antippen waehlt einen Knoten, seine Werte stehen darunter zum
/// Eintragen; Ziehen verschiebt ihn auf dem Raster. Im Werkzeug "Pfeil ziehen" zieht man vom Vorgaenger zum Nachfolger (oder tippt
/// beide nacheinander an), im Werkzeug "Kritischer Pfad" tippt man die Knoten des kritischen Pfads an. Rueckgaengig nimmt den letzten
/// Schritt zurueck. Ohne Zeigegeraet geht alles ueber die Karte des gewaehlten Vorgangs. Gespeichert wie die App {"werte", "vor",
/// "pfad", "lage"}. Godot: Maus und Finger ueber GuiInput des Bilds (wie SkizzenFlaeche) statt der Pointer-Ereignisse der App.
/// </summary>
internal sealed partial class EchtNetzplanTeil : GD.VBoxContainer, IEchtEingabe2026
{
    private enum Werkzeug
    {
        Waehlen,
        Pfeil,
        Kritisch,
    }

    private readonly Palette _p;
    private readonly EchtProjektnetz _netz;
    private readonly bool _bearbeitbar;
    private readonly bool _zeichnen;
    private readonly Action _geaendert;
    private readonly Dictionary<string, string> _werte = new(StringComparer.Ordinal);
    private readonly List<(string Von, string Nach)> _pfeile = [];
    private readonly HashSet<string> _kritisch = new(StringComparer.Ordinal);
    private readonly Stack<string> _zurueck = new();
    private readonly ProjektnetzBild _bild;
    private readonly GD.VBoxContainer _karte = AppStil.Stapel(6);
    private readonly LernText _hinweis;
    private readonly Dictionary<Werkzeug, GD.Button> _knoepfe = [];
    private Werkzeug _werkzeug = Werkzeug.Waehlen;
    private string? _gewaehlt;
    private bool _bewegt;
    private (Point Wo, string? Id, bool Gezogen)? _druck;

    public EchtNetzplanTeil(Palette p, EchtProjektnetz netz, string json, bool bearbeitbar, Action geaendert)
    {
        (_p, _netz, _bearbeitbar, _geaendert) = (p, netz, bearbeitbar, geaendert);
        EchtBild.Farbwelt = p;
        _zeichnen = netz.Modus == "zeichnen";
        AddThemeConstantOverride("separation", 8);
        var k = Eingabe2026.Lesen(json);
        Laden(k);
        var lage = Lage(k);
        _bild = new ProjektnetzBild(netz.Vorgaenge, Wert, _pfeile, _kritisch, lage) { Freie = bearbeitbar ? 1 : 0, AccessibilityName = EchtFormen2026Texte.NetzplanName };
        _hinweis = Eingabe2026.Hinweis(p, "");
        if (bearbeitbar)
        {
            var leiste = Eingabe2026.Reihe();
            void Knopf(Werkzeug w, string text)
            {
                var b = Eingabe2026.Knopf(p, text, () => WerkzeugWaehlen(w));
                _knoepfe[w] = b;
                leiste.AddChild(Eingabe2026.Rand(b, 0, 8, 8));
            }
            Knopf(Werkzeug.Waehlen, EchtFormen2026Texte.NetzWaehlen);
            if (_zeichnen)
            {
                Knopf(Werkzeug.Pfeil, EchtFormen2026Texte.NetzPfeil);
            }
            Knopf(Werkzeug.Kritisch, EchtFormen2026Texte.NetzKritisch);
            leiste.AddChild(Eingabe2026.Rand(Eingabe2026.Knopf(p, EchtFormen2026Texte.Rueckgaengig, Rueckgaengig), 0, 8, 8));
            AddChild(leiste);
            AddChild(_hinweis);
            _bild.MouseDefaultCursorShape = GD.Control.CursorShape.PointingHand;
            _bild.MouseFilter = GD.Control.MouseFilterEnum.Stop;
            FingerWischen.Halten(_bild);   // EE-W52: Zeichenflaeche, der Finger zieht Knoten (nicht die Seite)
            _bild.GuiInput += Zeiger;
        }
        AddChild(new Bildkasten(p, _bild));
        AddChild(_karte);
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
            Eingabe2026.Markieren(_p, b, wz == w);
        }
        _hinweis.Neu(w switch
        {
            Werkzeug.Pfeil => EchtFormen2026Texte.NetzHinweisPfeil,
            Werkzeug.Kritisch => EchtFormen2026Texte.NetzHinweisKritisch,
            _ => EchtFormen2026Texte.NetzHinweisWaehlen,
        });
        _bild.QueueRedraw();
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

    // InvalidateMeasure der App: die Groesse des Bilds haengt nur an den Stellen, Verschieben misst selbst neu
    private void Neu()
    {
        _bild.QueueRedraw();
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
        _bild.QueueRedraw();
        Karte();
    }

    /// <summary>Maus und Finger im Bild (Pointer-Ereignisse der App); angenommen = AcceptEvent (Handled, kein Wischen der Seite).</summary>
    private void Zeiger(GD.InputEvent e)
    {
        var angenommen = e switch
        {
            GD.InputEventMouseButton { ButtonIndex: GD.MouseButton.Left, Pressed: true } d => Gedrueckt(new Point(d.Position.X, d.Position.Y)),
            GD.InputEventMouseMotion m => Bewegt(new Point(m.Position.X, m.Position.Y)),
            GD.InputEventMouseButton { ButtonIndex: GD.MouseButton.Left, Pressed: false } l => Losgelassen(new Point(l.Position.X, l.Position.Y)),
            _ => false,
        };
        if (angenommen)
        {
            _bild.AcceptEvent();
        }
    }

    private bool Gedrueckt(Point p)
    {
        _druck = (p, _bild.KnotenBei(p), false);
        return true;
    }

    private bool Bewegt(Point p)
    {
        if (_druck is not { Id: { } id } d)
        {
            return false;
        }
        if (!d.Gezogen && Math.Abs(p.X - d.Wo.X) + Math.Abs(p.Y - d.Wo.Y) < 8)
        {
            return false;
        }
        _druck = d with { Gezogen = true };
        if (_werkzeug == Werkzeug.Waehlen)
        {
            _bild.Ziel2 = _bild.ZelleBei(p);
        }
        else if (_werkzeug == Werkzeug.Pfeil)
        {
            _bild.Band = (_bild.Mitte(id), p);
        }
        _bild.QueueRedraw();
        return true;
    }

    private bool Losgelassen(Point p)
    {
        if (_druck is not { } d)
        {
            return false;
        }
        _druck = null;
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
        _bild.QueueRedraw();
        return true;
    }

    /// <summary>Karte des gewaehlten Vorgangs: Werte, Vorgaenger und kritischer Pfad (auch fuer Tastatur und Screenreader).</summary>
    private void Karte()
    {
        Eingabe2026.Leeren(_karte);
        var namen = _netz.Vorgaenge.Select(v => v.Id + "  " + v.Name).ToList();
        var auswahl = Eingabe2026.Auswahl(_p, namen, EchtFormen2026Texte.VorgangWaehlen, _netz.Vorgaenge.ToList().FindIndex(v => v.Id == _gewaehlt), true, () => { });
        Eingabe2026.Platzhalter(auswahl, EchtFormen2026Texte.VorgangWaehlen);
        auswahl.ItemSelected += i =>
        {
            var id = i >= 0 ? _netz.Vorgaenge[(int)i].Id : null;
            if (id != _gewaehlt)
            {
                GD.Callable.From(() => Waehlen(id)).CallDeferred();
            }
        };
        _karte.AddChild(new FeldZeile(AppStil.Text(EchtFormen2026Texte.Gewaehlt, AppStil.Normal, true, AppStil.F(_p, "text")), auswahl));
        if (_netz.Vorgaenge.FirstOrDefault(x => x.Id == _gewaehlt) is not { } v)
        {
            _karte.AddChild(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.VorgangAntippen));
            return;
        }
        var inhalt = AppStil.Stapel(6);
        inhalt.AddChild(new LernText(v.Id + "  " + v.Name + EchtFormen2026Texte.Dauer + v.Dauer.ToString(CultureInfo.InvariantCulture) + " " + _netz.Einheit + ")",
            AppStil.Normal, true, AppStil.F(_p, "accent")));
        var felder = Eingabe2026.Reihe();
        foreach (var f in new[] { "faz", "fez", "saz", "sez", "gp", "fp" })
        {
            var name = v.Id + "." + f;
            var vorgegeben = _netz.Vorgegeben.Contains(name);
            var feld = Eingabe2026.Feld(_p, Wert(name), v.Id + " " + f.ToUpperInvariant(), _bearbeitbar && !vorgegeben, () => { }, 64);
            feld.Alignment = GD.HorizontalAlignment.Center;
            feld.TextChanged += _ =>
            {
                if (!vorgegeben && _bearbeitbar)
                {
                    _werte[name] = (feld.Text ?? "").Trim();
                    Neu();
                }
            };
            var stapel = AppStil.Stapel(1);
            stapel.AddChild(Eingabe2026.Einzeilig(Eingabe2026.Hinweis(_p, f.ToUpperInvariant())));
            stapel.AddChild(feld);
            felder.AddChild(Eingabe2026.Rand(stapel, 0, 8, 6));
        }
        inhalt.AddChild(felder);
        if (_zeichnen)
        {
            var vor = Eingabe2026.Reihe();
            var titel = Eingabe2026.Einzeilig(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Vorgaenger));
            titel.VerticalAlignment = GD.VerticalAlignment.Top;
            vor.AddChild(titel);
            foreach (var x in _netz.Vorgaenge.Where(x => x.Id != v.Id))
            {
                var kasten = Kaestchen(x.Id, v.Id + EchtFormen2026Texte.KommtNach + x.Id, _pfeile.Contains((x.Id, v.Id)));
                var von = x.Id;
                kasten.Toggled += an =>
                {
                    if (_pfeile.Contains((von, v.Id)) != an)
                    {
                        GD.Callable.From(() => PfeilUmschalten(von, v.Id)).CallDeferred();
                    }
                };
                vor.AddChild(Eingabe2026.Rand(kasten, 8, 0, 0));
            }
            inhalt.AddChild(vor);
        }
        var krit = PruefTeile.Haken(_p, EchtFormen2026Texte.AufKritischemPfad, AppStil.Normal, "text", _kritisch.Contains(v.Id));
        krit.Disabled = !_bearbeitbar;
        krit.AccessibilityName = v.Id + " " + EchtFormen2026Texte.AufKritischemPfad;
        krit.Toggled += an =>
        {
            if (_kritisch.Contains(v.Id) != an)
            {
                GD.Callable.From(() => KritischUmschalten(v.Id)).CallDeferred();
            }
        };
        inhalt.AddChild(krit);
        _karte.AddChild(Eingabe2026.Karte(_p, inhalt));
    }

    private GD.CheckBox Kaestchen(string text, string name, bool an)
    {
        var k = PruefTeile.Haken(_p, text, AppStil.Normal, "text", an);
        k.AutowrapMode = GD.TextServer.AutowrapMode.Off;
        k.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        k.Disabled = !_bearbeitbar;
        k.AccessibilityName = name;
        return k;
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
        _bild.QueueRedraw();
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
