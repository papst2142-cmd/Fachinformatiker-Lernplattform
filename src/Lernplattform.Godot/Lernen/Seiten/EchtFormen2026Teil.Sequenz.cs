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
/// Antwortform Sequenzdiagramm (Zeichnen, Diagramm "sequenz", Format 7, Nico L-24 Frage 1 b) wie EchtSequenzTeil der App: das Diagramm
/// entsteht im Bild. Werkzeug "Nachricht ziehen": von der Lebenslinie des Absenders zur Lebenslinie des Empfaengers ziehen (oder beide
/// nacheinander antippen), die Art steht in der Auswahl daneben. Werkzeug "Fragment": ueber die Nachrichten ziehen, die es umfasst.
/// "Lebenslinie anfuegen" setzt einen neuen Teilnehmer rechts an. Antippen waehlt eine Nachricht oder Lebenslinie; ihre Angaben stehen
/// darunter (Text, Art, Reihenfolge, Loeschen). Die Vorgabe steht fest im Bild. Rueckgaengig nimmt den letzten Schritt zurueck.
/// Gespeichert wie die App {"nachrichten", "fragment", "teilnehmer"}. Godot: Maus und Finger ueber GuiInput des Bilds.
/// </summary>
internal sealed partial class EchtSequenzTeil : GD.VBoxContainer, IEchtEingabe2026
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
    private readonly Palette _p;
    private readonly EchtSequenz _vorgabe;
    private readonly bool _bearbeitbar;
    private readonly Action _geaendert;
    private readonly List<EchtTeilnehmer> _neue = [];
    private readonly List<EchtNachricht> _eigene = [];
    private (string Typ, string Bedingung, int Von, int Bis, int? SonstAb, string Sonst)? _fragment;
    private readonly Stack<string> _zurueck = new();
    private readonly SequenzBild _bild;
    private readonly GD.VBoxContainer _karte = AppStil.Stapel(6);
    private readonly LernText _hinweis;
    private readonly Dictionary<Werkzeug, GD.Button> _knoepfe = [];
    private readonly GD.OptionButton? _art;
    private Werkzeug _werkzeug = Werkzeug.Waehlen;
    private int? _gewaehlt;
    private string? _gewaehltTeilnehmer;
    private bool _fragmentGewaehlt;
    private string? _anfang;
    private (Point Wo, string Linie, bool Gezogen)? _druck;

    public EchtSequenzTeil(Palette p, EchtSequenz vorgabe, string json, bool bearbeitbar, Action geaendert)
    {
        (_p, _vorgabe, _bearbeitbar, _geaendert) = (p, vorgabe, bearbeitbar, geaendert);
        EchtBild.Farbwelt = p;
        AddThemeConstantOverride("separation", 8);
        Laden(Eingabe2026.Lesen(json));
        _bild = new SequenzBild(Ganz) { Frei = bearbeitbar, AccessibilityName = EchtFormen2026Texte.SequenzName };
        _hinweis = Eingabe2026.Hinweis(p, "");
        AddChild(Eingabe2026.Hinweis(p, EchtFormen2026Texte.SequenzVorgabe + vorgabe.Nachrichten.Count.ToString(CultureInfo.InvariantCulture)
            + EchtFormen2026Texte.SequenzVorgabeRest));
        if (bearbeitbar)
        {
            var leiste = Eingabe2026.Reihe();
            void Knopf(Werkzeug w, string text)
            {
                var b = Eingabe2026.Knopf(p, text, () => WerkzeugWaehlen(w));
                _knoepfe[w] = b;
                leiste.AddChild(Eingabe2026.Rand(b, 0, 8, 8));
            }
            Knopf(Werkzeug.Waehlen, EchtFormen2026Texte.SeqWaehlen);
            Knopf(Werkzeug.Nachricht, EchtFormen2026Texte.SeqNachricht);
            _art = Eingabe2026.Auswahl(p, ArtNamen, EchtFormen2026Texte.ArtNeueNachricht, 0, true, () => { });
            leiste.AddChild(Eingabe2026.Rand(_art, 0, 8, 8, mittig: true));
            Knopf(Werkzeug.Fragment, EchtFormen2026Texte.SeqFragment);
            foreach (var (text, klick) in new (string, Action)[] { (EchtFormen2026Texte.LebenslinieAnfuegen, LebenslinieAnfuegen), (EchtFormen2026Texte.Rueckgaengig, Rueckgaengig) })
            {
                leiste.AddChild(Eingabe2026.Rand(Eingabe2026.Knopf(p, text, klick), 0, 8, 8));
            }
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
            Eingabe2026.Markieren(_p, b, wz == w);
        }
        _hinweis.Neu(w switch
        {
            Werkzeug.Nachricht => EchtFormen2026Texte.SeqHinweisNachricht,
            Werkzeug.Fragment => EchtFormen2026Texte.SeqHinweisFragment,
            _ => EchtFormen2026Texte.SeqHinweisWaehlen,
        });
        _bild.QueueRedraw();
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
        _eigene.Add(new EchtNachricht(von, nach, "", Arten[Math.Max(0, _art?.Selected ?? 0)]));
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (Gesamt - 1, null, false);
        Neu();
        GD.Callable.From(() => Eingabe2026.Erstes<GD.LineEdit>(_karte)?.GrabFocus()).CallDeferred();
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
        _druck = (p, _bild.TeilnehmerBei(p.X), false);
        return true;
    }

    private bool Bewegt(Point p)
    {
        if (_druck is not { } d)
        {
            return false;
        }
        if (!d.Gezogen && Math.Abs(p.X - d.Wo.X) + Math.Abs(p.Y - d.Wo.Y) < 8)
        {
            return false;
        }
        _druck = d with { Gezogen = true };
        if (_werkzeug == Werkzeug.Nachricht)
        {
            _bild.Band = (new Point(_bild.LinieX(d.Linie), d.Wo.Y), p);
        }
        else if (_werkzeug == Werkzeug.Fragment)
        {
            _bild.FragmentBand = (Math.Min(d.Wo.Y, p.Y), Math.Max(d.Wo.Y, p.Y));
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
        _bild.Band = null;
        _bild.FragmentBand = null;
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
        _bild.QueueRedraw();
        return true;
    }

    private GD.Label Fett(string text) => AppStil.Text(text, AppStil.Normal, true, AppStil.F(_p, "text"));

    /// <summary>Karte des Gewaehlten (Nachricht, Lebenslinie oder Fragment), dazu die Auswahl fuer Tastatur und Screenreader.</summary>
    private void Karte()
    {
        Eingabe2026.Leeren(_karte);
        var eintraege = new List<(string Name, Action Waehlen)>();
        var g = Ganz;
        for (var i = 0; i < g.Nachrichten.Count; i++)
        {
            var nr = i;
            eintraege.Add((EchtFormen2026Texte.Nachricht + (i + 1).ToString(CultureInfo.InvariantCulture) + ": " + g.Nachrichten[i].Text,
                () => (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (nr, null, false)));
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
        var auswahl = Eingabe2026.Auswahl(_p, eintraege.Select(x => x.Name).ToList(), EchtFormen2026Texte.Gewaehlt, jetzt, true, () => { });
        Eingabe2026.Platzhalter(auswahl, EchtFormen2026Texte.NichtsGewaehlt);
        auswahl.ItemSelected += i =>
        {
            if (i >= 0 && i != jetzt)
            {
                eintraege[(int)i].Waehlen();
                GD.Callable.From(() => Neu(karte: true)).CallDeferred();
            }
        };
        _karte.AddChild(new FeldZeile(Fett(EchtFormen2026Texte.Gewaehlt), auswahl));
        var inhalt = AppStil.Stapel(6);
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
                _karte.AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(_p, EchtFormen2026Texte.NachrichtAnfuegen,
                    () => NachrichtAnfuegen(Teilnehmer[0].Id, Teilnehmer[Math.Min(1, Teilnehmer.Count - 1)].Id))));
            }
            return;
        }
        _karte.AddChild(Eingabe2026.Karte(_p, inhalt));
    }

    private void NachrichtKarte(GD.VBoxContainer inhalt, int m)
    {
        var g = Ganz;
        var n = g.Nachrichten[m];
        var eigen = m >= _vorgabe.Nachrichten.Count && _bearbeitbar;
        var k = m - _vorgabe.Nachrichten.Count;
        string Name(string id) => Teilnehmer.FirstOrDefault(t => t.Id == id)?.Text ?? id;
        var nr = (m + 1).ToString(CultureInfo.InvariantCulture);
        inhalt.AddChild(new LernText(EchtFormen2026Texte.Nachricht + nr + ": " + Name(n.Von) + " → " + Name(n.Nach)
            + (eigen ? "" : EchtFormen2026Texte.Vorgegeben), AppStil.Normal, true, AppStil.F(_p, "accent")));
        if (!eigen)
        {
            return;
        }
        var text = Eingabe2026.Feld(_p, n.Text, EchtFormen2026Texte.Nachricht + nr + EchtFormen2026Texte.NachrichtTextName, true, () => { }, 220);
        text.PlaceholderText = EchtFormen2026Texte.NachrichtTextPlatzhalter;
        text.TextChanged += neu =>
        {
            _eigene[k] = _eigene[k] with { Text = neu ?? "" };
            Neu(karte: false);
        };
        var art = Eingabe2026.Auswahl(_p, ArtNamen, EchtFormen2026Texte.Nachricht + nr + EchtFormen2026Texte.NachrichtArtName, Arten.ToList().IndexOf(n.Typ), true, () => { });
        art.ItemSelected += i =>
        {
            if (i >= 0 && Arten[(int)i] != _eigene[k].Typ)
            {
                Merken();
                _eigene[k] = _eigene[k] with { Typ = Arten[(int)i] };
                Neu(karte: false);
            }
        };
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Text), text));
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Art), art));
        var knoepfe = Eingabe2026.Reihe();
        void Knopf(string t, bool an, Action tun)
        {
            var b = Eingabe2026.Knopf(_p, t, () =>
            {
                Merken();
                tun();
                Neu();
            });
            b.Disabled = !an;
            knoepfe.AddChild(Eingabe2026.Rand(b, 0, 8, 6));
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
        inhalt.AddChild(knoepfe);
    }

    private void TeilnehmerKarte(GD.VBoxContainer inhalt, string id)
    {
        var t = Teilnehmer.First(x => x.Id == id);
        var neu = _neue.FindIndex(x => x.Id == id);
        inhalt.AddChild(new LernText(EchtFormen2026Texte.Lebenslinie + t.Text + (neu < 0 ? EchtFormen2026Texte.Vorgegeben : ""), AppStil.Normal, true, AppStil.F(_p, "accent")));
        if (neu < 0 || !_bearbeitbar)
        {
            return;
        }
        var name = Eingabe2026.Feld(_p, t.Text, EchtFormen2026Texte.LebenslinieName, true, () => { }, 200);
        name.PlaceholderText = EchtFormen2026Texte.LebenslinieTypPlatzhalter;
        name.TextChanged += text =>
        {
            _neue[neu] = _neue[neu] with { Text = text ?? "" };
            Neu(karte: false);
        };
        var typ = Eingabe2026.Auswahl(_p, EchtFormen2026Texte.LebenslinieArten, EchtFormen2026Texte.LebenslinieArt, t.Typ == "akteur" ? 1 : 0, true, () => { });
        typ.ItemSelected += i =>
        {
            if ((i == 1 ? "akteur" : "objekt") == _neue[neu].Typ)
            {
                return;   // Godot meldet auch die Wahl des schon gewaehlten Eintrags, SelectionChanged der App nicht
            }
            Merken();
            _neue[neu] = _neue[neu] with { Typ = i == 1 ? "akteur" : "objekt" };
            Neu(karte: false);
        };
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Name), name));
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Art), typ));
        inhalt.AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(_p, EchtFormen2026Texte.LebenslinieLoeschen, () =>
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
        })));
    }

    private void FragmentKarte(GD.VBoxContainer inhalt)
    {
        var f = _fragment!.Value;
        inhalt.AddChild(new LernText(EchtFormen2026Texte.FragmentUeber + f.Von.ToString(CultureInfo.InvariantCulture) + EchtFormen2026Texte.Bis
            + f.Bis.ToString(CultureInfo.InvariantCulture), AppStil.Normal, true, AppStil.F(_p, "accent")));
        if (!_bearbeitbar)
        {
            return;
        }
        var typ = Eingabe2026.Auswahl(_p, FragmentNamen, EchtFormen2026Texte.FragmentArt, Fragmente.ToList().IndexOf(f.Typ), true, () => { });
        var bed = Eingabe2026.Feld(_p, f.Bedingung, EchtFormen2026Texte.FragmentBedingung, true, () => { }, 180);
        bed.PlaceholderText = EchtFormen2026Texte.BedingungPlatzhalter;
        var sonstListe = new List<string> { EchtFormen2026Texte.OhneSonst };
        sonstListe.AddRange(Enumerable.Range(f.Von + 1, Math.Max(0, f.Bis - f.Von)).Select(i => EchtFormen2026Texte.AbNachricht + i.ToString(CultureInfo.InvariantCulture)));
        var ab = Eingabe2026.Auswahl(_p, sonstListe, EchtFormen2026Texte.SonstTeilAb, f.SonstAb is { } s ? s - f.Von : 0, f.Typ == "alt", () => { });
        var sonst = Eingabe2026.Feld(_p, f.Sonst, EchtFormen2026Texte.SonstBedingung, true, () => { }, 120);
        sonst.PlaceholderText = EchtFormen2026Texte.SonstPlatzhalter;
        void Lesen()
        {
            var t = Fragmente[Math.Max(0, typ.Selected)];
            _fragment = (t, bed.Text ?? "", f.Von, f.Bis, t == "alt" && ab.Selected > 0 ? f.Von + ab.Selected : null, sonst.Text ?? "");
            ab.Disabled = t != "alt";
            Neu(karte: false);
        }
        typ.ItemSelected += _ => Lesen();
        bed.TextChanged += _ => Lesen();
        ab.ItemSelected += _ => Lesen();
        sonst.TextChanged += _ => Lesen();
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Art), typ));
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.Bedingung), bed));
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.SonstTeil), ab));
        inhalt.AddChild(new FeldZeile(Eingabe2026.Hinweis(_p, EchtFormen2026Texte.SonstBedingung), sonst));
        inhalt.AddChild(Eingabe2026.KnopfRand(Eingabe2026.Knopf(_p, EchtFormen2026Texte.FragmentLoeschen, () =>
        {
            Merken();
            _fragment = null;
            _fragmentGewaehlt = false;
            Neu();
        })));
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
        _bild.QueueRedraw();
    }

    public void FotoWaehlen(int nachricht)
    {
        (_gewaehlt, _gewaehltTeilnehmer, _fragmentGewaehlt) = (nachricht, null, false);
        Neu();
    }

    public SequenzBild Bild => _bild;
}
