using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Karteikarten wie Views/KarteikartenSeite der App. Ablauf und Texte aus <see cref="Karteikarten"/> (Core, schreibt ueber
/// Zustand.Schreiber); drei Karten (Filter, Frage, Antwort) und die Knopfreihe Zurueck | Pruefen | Naechste wie die App.
/// </summary>
internal sealed partial class KarteikartenSeite : ScrollContainer, ISeiteGeladen
{
    private readonly Palette _p;
    private readonly VBoxContainer _liste;
    private readonly List<Action<Karteikarten>> _wartend = [];
    private Karteikarten? _k;
    private PillenReihe _bereich = null!, _status = null!, _modus = null!;
    private OptionButton _themen = null!;
    private readonly List<string?> _themenIds = [];
    private bool _themenSetzen;
    private Label _zaehltext = null!, _untertitel = null!, _statuszeile = null!, _frage = null!, _aufdecken = null!, _rueckmeldung = null!, _loesung = null!, _zaehler = null!;
    private VBoxContainer _freitext = null!;
    private TextEdit _eingabe = null!;
    private OptionenListe _optionen = null!;
    private HFlowContainer _bewerten = null!;
    private Button _pruefen = null!;
    private readonly Action _beimBeenden;

    public KarteikartenSeite(Palette p)
    {
        _p = p;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        _liste = AppStil.Stapel(14);
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App
        _liste.AddChild(AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, F("text_dim")));
        Geladen = LadenAsync();
        _beimBeenden = () => _k?.Beenden();
        Zustand.BeimBeenden += _beimBeenden;
        TreeExiting += () =>
        {
            _k?.Beenden();
            Zustand.BeimBeenden -= _beimBeenden;
        };
    }

    public Task Geladen { get; }

    private Color F(string n) => AppStil.F(_p, n);

    private async Task LadenAsync()
    {
        try
        {
            var inhalte = await Zustand.Inhalte;
            if (inhalte is null)
            {
                return;
            }
            var gewicht = await Zustand.Gewicht;
            var karten = await Task.Run(() => new Karteikarten(inhalte, Zustand.BuchLesen, Zustand.Schreiber, () => Zustand.NeuReihenfolge(gewicht, Quellen.Karte)));
            Callable.From(() =>
            {
                _k = karten;
                Aufbauen();
                karten.NachSpeichern += () => Callable.From(Nachher).CallDeferred();
                foreach (var schritt in _wartend)
                {
                    schritt(karten);
                }
                _wartend.Clear();
                Anzeigen();
            }).CallDeferred();
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private void Mit(Action<Karteikarten> schritt)
    {
        if (_k is { } k)
        {
            schritt(k);
            Anzeigen();
        }
        else
        {
            _wartend.Add(schritt);
        }
    }

    public void SetzeFachbereich(string fachbereich, string? thema = null) => Mit(k => k.SetzeFachbereich(fachbereich, thema));

    public void Ueben(IEnumerable<string> fragen)
    {
        var liste = fragen.ToList();
        Mit(k => k.Ueben(liste));
    }

    public void Springen(string frage) => Mit(k => k.Springen(frage));

    /// <summary>Wie Gezeigt der App: beim erneuten Zeigen den Lernstand neu lesen.</summary>
    public void Gezeigt()
    {
        if (_k is { } k)
        {
            k.NeuLesen();
            if (k.Karte is not null)
            {
                StatusZeigen(k);
            }
        }
    }

    private static PanelContainer KarteMit(Palette p, int abstand, params Control[] teile)
    {
        var s = AppStil.Stapel(abstand);
        foreach (var t in teile)
        {
            s.AddChild(t);
        }
        return AppStil.Karte(s, p);
    }

    private void Aufbauen()
    {
        foreach (var c in _liste.GetChildren())
        {
            c.QueueFree();
        }
        _bereich = new PillenReihe(_p, Fachbereiche.Alle.Select(f => (f, Fachbereiche.Kurzname[f])).Prepend((KartenTexte.Alle, KartenTexte.Alle)),
            KartenTexte.Alle, f => Mit(k => k.SetzeFachbereich(f)));
        _status = new PillenReihe(_p, KartenTexte.StatusReiter, FragenStatus.Alle, s => Mit(k => k.SetzeStatus(s)));
        _modus = new PillenReihe(_p, KartenTexte.Modi, KartenTexte.Freitext, m => Mit(k => k.SetzeModus(m)));
        _themen = LernTeile.Themenliste(_p, KartenTexte.Thema, begrenzt: true);
        _themen.ItemSelected += i =>
        {
            if (!_themenSetzen && i >= 0)
            {
                var thema = _themenIds[(int)i] ?? KartenTexte.Alle;
                Mit(k => k.SetzeThema(thema));
            }
        };
        _zaehltext = AppStil.Text("", AppStil.Klein, false, F("muted"));
        _liste.AddChild(KarteMit(_p, 6, LernTeile.Beschriftung(KartenTexte.Fachbereich, _p), _bereich, LernTeile.Beschriftung(KartenTexte.Status, _p), _status,
            LernTeile.Beschriftung(KartenTexte.Thema, _p), LernTeile.Begrenzt(_themen), _zaehltext, LernTeile.Beschriftung(KartenTexte.Lernmodus, _p), _modus));

        _untertitel = AppStil.Text("", AppStil.Klein, false, F("accent"));
        _statuszeile = AppStil.Text("", AppStil.Klein, true, F("muted"));
        _frage = AppStil.Text("", 18, true, F("text_soft"));
        _liste.AddChild(KarteMit(_p, 6, AppStil.Text(KartenTexte.FrageTitel, 16, true, F("text")), _untertitel, _statuszeile, _frage));

        _eingabe = LernTeile.Eingabe(_p, KartenTexte.AntwortTitel);
        _eingabe.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Enter, CtrlPressed: true })
            {
                _eingabe.AcceptEvent();
                Pruefen();
            }
        };
        _freitext = AppStil.Stapel(8);
        _freitext.AddChild(AppStil.Text(KartenTexte.FreitextHinweis, AppStil.Normal, false, F("text_dim")));
        _freitext.AddChild(_eingabe);
        _optionen = new OptionenListe(_p);
        _aufdecken = AppStil.Text(KartenTexte.AufdeckenHinweis, AppStil.Normal, false, F("text_dim"));
        _rueckmeldung = AppStil.Text("", AppStil.Normal, true, F("text"));
        _rueckmeldung.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        _loesung = AppStil.Text("", AppStil.Normal, false, F("text_dim"));
        var gewusst = LernTeile.Knopf(KartenTexte.Gewusst, true, _p);
        gewusst.Pressed += () => Bewerten(true);
        var nichtGewusst = LernTeile.Knopf(KartenTexte.NichtGewusst, false, _p);
        nichtGewusst.Pressed += () => Bewerten(false);
        var wusstest = AppStil.Zeile(KartenTexte.Wusstest, AppStil.Normal, false, F("text_dim"));
        _bewerten = AppStil.Umbruch();
        _bewerten.Visible = false;
        _bewerten.AddChild(Rand(wusstest, 0, 0, 4, 8));
        _bewerten.AddChild(gewusst);
        _bewerten.AddChild(nichtGewusst);
        _liste.AddChild(KarteMit(_p, 8, AppStil.Text(KartenTexte.AntwortTitel, 16, true, F("text")), _freitext, _optionen, _aufdecken, _rueckmeldung, _loesung, _bewerten));

        var zurueck = LernTeile.Knopf(KartenTexte.Zurueck, false, _p);
        zurueck.Pressed += () => Mit(k => k.Zurueck());
        _pruefen = LernTeile.Knopf(KartenTexte.Pruefen, true, _p);
        _pruefen.Pressed += Pruefen;
        var weiter = LernTeile.Knopf(KartenTexte.Naechste, false, _p);
        weiter.Pressed += () => Mit(k => k.Weiter());
        _zaehler = AppStil.Zeile("", AppStil.Normal, true, F("text_dim"));
        var reihe = AppStil.Umbruch();
        reihe.AddChild(zurueck);
        reihe.AddChild(_pruefen);
        reihe.AddChild(weiter);
        reihe.AddChild(Rand(_zaehler, 4, 0, 0, 8));
        _liste.AddChild(reihe);
    }

    private static MarginContainer Rand(Control c, int l, int o, int r, int u)
    {
        var m = new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        m.AddThemeConstantOverride("margin_left", l);
        m.AddThemeConstantOverride("margin_top", o);
        m.AddThemeConstantOverride("margin_right", r);
        m.AddThemeConstantOverride("margin_bottom", u);
        m.AddChild(c);
        return m;
    }

    private void Anzeigen()
    {
        if (_k is not { } k)
        {
            return;
        }
        _bereich.Waehle(k.Fachbereich);
        _status.Waehle(k.Status);
        _modus.Waehle(k.Modus);
        ThemenZeigen(k);
        _zaehltext.Text = k.ZaehlText;
        _rueckmeldung.Text = "";
        _loesung.Text = "";
        _bewerten.Visible = false;
        _optionen.Setzen([]);
        _freitext.Visible = _optionen.Visible = _aufdecken.Visible = false;
        _zaehler.Text = k.Zaehler;
        if (k.Karte is not { } karte)
        {
            _frage.Text = KartenTexte.Leer;
            _untertitel.Text = "";
            _statuszeile.Text = "";
            _pruefen.Disabled = true;
            return;
        }
        _pruefen.Disabled = false;
        _frage.Text = karte.Frage;
        _untertitel.Text = k.Untertitel;
        StatusZeigen(k);
        _pruefen.Text = k.PruefKnopf;
        if (k.Modus == KartenTexte.Freitext)
        {
            _freitext.Visible = true;
            _eingabe.Text = "";
        }
        else if (k.Modus == KartenTexte.Mehrfachwahl)
        {
            _optionen.Visible = true;
            _optionen.Setzen(k.Optionen);
        }
        else
        {
            _aufdecken.Visible = true;
        }
    }

    private void ThemenZeigen(Karteikarten k)
    {
        _themenSetzen = true;
        var themen = k.Themen;
        if (_themenIds.Count != themen.Count + 1 || !_themenIds.Skip(1).SequenceEqual(themen.Select(t => (string?)t.Id)))
        {
            _themenIds.Clear();
            _themenIds.Add(null);
            _themenIds.AddRange(themen.Select(t => (string?)t.Id));
            _themen.Clear();
            _themen.AddItem(KartenTexte.Alle);
            foreach (var t in themen)
            {
                _themen.AddItem(t.Name);
            }
        }
        _themen.Selected = Math.Max(0, _themenIds.IndexOf(k.Thema == KartenTexte.Alle ? null : k.Thema));
        _themenSetzen = false;
    }

    private void StatusZeigen(Karteikarten k)
    {
        var (text, farbe) = k.StatusZeile;
        _statuszeile.Text = text;
        _statuszeile.AddThemeColorOverride("font_color", LernTeile.Farbe(_p, farbe));
    }

    private void Pruefen()
    {
        if (_k is not { } k || k.Pruefen(_eingabe.Text, _optionen.Gewaehlt) is not { } antwort)
        {
            return;
        }
        if (antwort.Warnung is { } warnung)
        {
            _ = Dialoge.Zeigen(this, _p, KartenTexte.HinweisTitel, warnung, [Dialoge.Ok]);
            return;
        }
        _rueckmeldung.Text = antwort.Text;
        _rueckmeldung.AddThemeColorOverride("font_color", LernTeile.Farbe(_p, antwort.Farbe));
        _loesung.Text = antwort.Loesung;
        if (k.Modus == KartenTexte.Mehrfachwahl)
        {
            _optionen.Aufdecken(k.Karte?.Antwort);
        }
        _bewerten.Visible = antwort.Bewerten;
    }

    private void Bewerten(bool richtig)
    {
        _bewerten.Visible = false;
        _k?.Bewerten(richtig);
    }

    private void Nachher()
    {
        if (_k is { } k)
        {
            _zaehltext.Text = k.ZaehlText;
            if (k.Karte is not null)
            {
                StatusZeigen(k);
            }
        }
    }
}
