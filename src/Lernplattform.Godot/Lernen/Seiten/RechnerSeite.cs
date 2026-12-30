using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Rechner;
using Lernplattform.Core.Texte;
using static Lernplattform.Core.Texte.RechnerTexte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (GU 69, Weisung GU-45cm): Rechner-Seite wie Views/RechnerSeite der App: Umschalter "Rechner / Trainer", Auswahl-Pillen ueber
/// den Karten (immer genau eine sichtbar): Subnetting, Datenmengen, Uebertragung, Bild und Video, RAID, USV, WiSo; je Karte Felder,
/// "Berechnen", roter Hinweis, Ergebniskasten und aufklappbarer Rechenweg. Gerechnet wird im Core (Vergleichswerte G24-G30), hier
/// wird nur angezeigt. Unter <see cref="LernRahmen.BreitGrenze"/> gilt die schmale Fassung (Handy-Rechenwege, fit_lines einheitlich).
/// Die Rechner speichern nichts; der Reiter "Trainer" (<see cref="RechenTrainerTeil"/>) speichert je Pruefen.
/// </summary>
internal sealed partial class RechnerSeite : ScrollContainer
{
    private readonly Palette _p;
    private readonly PillenReihe _tabs;
    private readonly PillenReihe _auswahl;
    private readonly Dictionary<string, Control> _karten = new(StringComparer.Ordinal);
    private readonly VBoxContainer _rechner = AppStil.Stapel(16);
    private readonly RechenTrainerTeil _trainer;
    private readonly SubnetKarte _subnet;
    private readonly DatenKarten _daten;
    private readonly VideoKarte _video;
    private readonly WisoKarte _wiso;
    private readonly List<Rechenweg> _rechenwege = [];
    private bool _schmal;

    // RAID
    private readonly PillenReihe _raidLevel;
    private readonly LineEdit _platten;
    private readonly LineEdit _groesse;
    private readonly Ergebniskasten _raidKasten;
    private readonly Fehlerhinweis _raidFehler;

    // USV
    private readonly Dictionary<string, LineEdit> _usvFelder = new(StringComparer.Ordinal);
    private readonly PillenReihe _usvEinheit;
    private readonly UsvBildAnzeige _usvBild;
    private readonly Ergebniskasten _usvKasten;
    private readonly Label _usvHinweis;
    private readonly Fehlerhinweis _usvFehler;
    private readonly Ergebniskasten _aufgabeKasten;
    private readonly Button _loesungKnopf;
    private int _aufgabe;
    private bool _loesung;

    public RechnerSeite(Palette p)
    {
        _p = p;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        _schmal = Schmal();
        _subnet = new SubnetKarte(p, () => _schmal);
        _tabs = new PillenReihe(p, CALC_TABS, "rechner", TabWechseln);
        _trainer = new RechenTrainerTeil(p, () => _schmal) { Visible = false };

        // --- RAID ---
        _raidKasten = new Ergebniskasten(p, NochKeineBerechnung);
        _raidFehler = new Fehlerhinweis(p);
        _raidLevel = new PillenReihe(p, RAID_LEVELS.Select(l => (l, l)), RAID_LEVELS[2], _ => { });
        _platten = RechnerTeile.Feld(p, "4", RAID_FIELD_DISKS, zahl: true, breite: 110);
        _groesse = RechnerTeile.Feld(p, "1000", RAID_FIELD_SIZE, zahl: true, breite: 110);
        var raid = AppStil.Stapel(10);
        raid.AddChild(RechnerTeile.Beschriftung(RAID_FIELD_LEVEL, p));
        raid.AddChild(_raidLevel);
        raid.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, RAID_FIELD_DISKS, _platten), RechnerTeile.Zeile(p, RAID_FIELD_SIZE, _groesse)));
        raid.AddChild(RechnerTeile.Knopf(p, Berechnen, RaidRechnen));
        raid.AddChild(_raidFehler);
        raid.AddChild(_raidKasten);
        Weg(raid, CALC_EXPLAIN_RAID, CALC_EXPLAIN_RAID_HANDY);
        RechnerTeile.EnterRechnet(RaidRechnen, _platten, _groesse);

        // --- USV ---
        _usvBild = new UsvBildAnzeige(p);
        _usvKasten = new Ergebniskasten(p);
        _usvFehler = new Fehlerhinweis(p);
        _aufgabeKasten = new Ergebniskasten(p);
        _usvHinweis = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "text_dim"));
        _usvEinheit = new PillenReihe(p, UPS_UNITS, UPS_UNITS[0].Item1, _ => { });
        var gruppen = new SpaltenRaster(300, 24);
        foreach (var (titel, schluessel) in new[]
        {
            (UPS_GROUP_LOAD, new[] { "last", "pf", "eta", "nenn_va", "nenn_w" }),
            (UPS_GROUP_BATTERY, new[] { "block_v", "block_ah", "reihe", "parallel", "minuten", "alterung" }),
        })
        {
            var spalte = AppStil.Stapel(8);
            spalte.AddChild(LernTeile.Beschriftung(titel, p));
            foreach (var s in schluessel)
            {
                var feld = RechnerTeile.Feld(p, UPS_FIELD_DEFAULTS[s], UPS_FIELD_CAPTIONS[s], zahl: true, breite: 110);
                _usvFelder[s] = feld;
                var zeile = RechnerTeile.Zeile(p, UPS_FIELD_CAPTIONS[s], feld);
                zeile.Hoechst = 420;
                spalte.AddChild(zeile);
                if (s == "last")
                {
                    spalte.AddChild(_usvEinheit);
                }
            }
            gruppen.AddChild(spalte);
        }
        RechnerTeile.EnterRechnet(() => UsvRechnen("empfehlung"), [.. _usvFelder.Values]);
        var modi = AppStil.Umbruch(8, 0);
        foreach (var (modus, text) in UPS_MODES)
        {
            modi.AddChild(RechnerTeile.Knopf(p, text, () => UsvRechnen(modus)));
        }
        var naechste = RechnerTeile.KnopfNackt(p, UPS_TASK_NEXT, NaechsteAufgabe, betont: false);
        _loesungKnopf = RechnerTeile.KnopfNackt(p, UPS_SOLUTION_SHOW, LoesungUmschalten, betont: false);
        var usv = AppStil.Stapel(10);
        usv.AddChild(gruppen);
        usv.AddChild(modi);
        usv.AddChild(_usvFehler);
        usv.AddChild(RechnerTeile.Beschriftung(UPS_RULE_TEXT, p));
        usv.AddChild(_usvBild);
        usv.AddChild(_usvKasten);
        usv.AddChild(_usvHinweis);
        Weg(usv, CALC_EXPLAIN_UPS, CALC_EXPLAIN_UPS_HANDY);
        usv.AddChild(RechnerTeile.Oben(LernTeile.Beschriftung(Beschriftungen.Gross(UPS_TASKS_TITLE), p), 8));
        var aufgabeKnoepfe = AppStil.Umbruch(8, 0);
        aufgabeKnoepfe.AddChild(RechnerTeile.Rand(naechste));
        aufgabeKnoepfe.AddChild(RechnerTeile.Rand(_loesungKnopf));
        usv.AddChild(aufgabeKnoepfe);
        usv.AddChild(_aufgabeKasten);

        // --- Datenmengen, Uebertragung, Bild und Video, WiSo ---
        _daten = new DatenKarten(p, () => _schmal);
        _rechenwege.Add(_daten.DatenWeg);
        _rechenwege.Add(_daten.DauerWeg);
        _video = new VideoKarte(p, () => _schmal, (text, einheit, hinweis) =>
        {
            Waehle("uebertragung");
            _daten.Uebernehmen(text, einheit, hinweis);
        });
        _rechenwege.Add(_video.Weg);
        _wiso = new WisoKarte(p, () => _schmal);
        _rechenwege.AddRange(_wiso.Rechenwege);

        _karten["subnetting"] = _subnet.Karte;
        _karten["datenmengen"] = _daten.DatenKarte;
        _karten["uebertragung"] = _daten.DauerKarte;
        _karten["bild"] = _video.Karte;
        _karten["raid"] = RechnerTeile.Karte(p, RAID_TITLE, "purple", RechnerTeile.Unterschrift(RAID_SUBTITLE, p), raid);
        _karten["usv"] = RechnerTeile.Karte(p, UPS_TITLE, "orange", RechnerTeile.Unterschrift(UPS_SUBTITLE, p), usv);
        _karten["wiso"] = _wiso.Karte;
        _auswahl = new PillenReihe(p, RechnerAuswahl, RechnerAuswahl[0].Wert, AuswahlWechseln);
        _rechner.AddChild(_auswahl);
        foreach (var (wert, _) in RechnerAuswahl)
        {
            _karten[wert].Visible = wert == RechnerAuswahl[0].Wert;
            _rechner.AddChild(_karten[wert]);
        }

        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        var aussen = AppStil.Stapel(14);
        aussen.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        aussen.AddChild(_tabs);
        aussen.AddChild(_rechner);
        aussen.AddChild(_trainer);
        rand.AddChild(aussen);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App
        AufbauSetzen();
        AufgabeZeigen();
        UsvRechnen("empfehlung", leise: true);
        Resized += AufbauPruefen;
    }

    /// <summary>Gewaehlte Karte der Auswahl-Pillen (fuer Proben).</summary>
    internal string Gewaehlt => _auswahl.Wert;

    /// <summary>Alle Kennungen der Auswahl (fuer die Layoutprobe: jede Karte einmal zeigen).</summary>
    internal static IEnumerable<string> Auswahl => RechnerAuswahl.Select(a => a.Wert);

    /// <summary>Schmaler Aufbau wie MainView.BreitGrenze der App (Breite des Fensters).</summary>
    private bool Schmal() => IsInsideTree() ? GetViewport().GetVisibleRect().Size.X < LernRahmen.BreitGrenze : false;

    private void AufbauPruefen()
    {
        var schmal = Schmal();
        if (schmal == _schmal)
        {
            return;
        }
        _schmal = schmal;
        AufbauSetzen();
    }

    private void AufbauSetzen()
    {
        foreach (var kasten in Alle<Ergebniskasten>(this))
        {
            kasten.Einheitlich = _schmal;
        }
        foreach (var weg in _rechenwege)
        {
            weg.Kasten.Einheitlich = _schmal;
            weg.Fassung();
        }
        _subnet.AufbauGeaendert();
        _daten.AufbauGeaendert();
        _wiso.AufbauGeaendert();
    }

    private static IEnumerable<T> Alle<T>(Node n)
    {
        foreach (var k in n.GetChildren())
        {
            if (k is T t)
            {
                yield return t;
            }
            foreach (var e in Alle<T>(k))
            {
                yield return e;
            }
        }
    }

    /// <summary>Auswahl-Pille: genau eine Karte sichtbar, oben anfangen.</summary>
    private void AuswahlWechseln(string wert)
    {
        foreach (var (schluessel, karte) in _karten)
        {
            karte.Visible = schluessel == wert;
        }
        ScrollVertical = 0;
    }

    /// <summary>Karte waehlen wie mit der Pille.</summary>
    internal void Waehle(string wert)
    {
        _auswahl.Waehle(wert);
        AuswahlWechseln(wert);
    }

    private void TabWechseln(string wert)
    {
        _trainer.Visible = wert == "trainer";
        _rechner.Visible = !_trainer.Visible;
        if (_trainer.Visible)
        {
            _trainer.Gezeigt();
        }
        ScrollVertical = 0;     // to_top wie Python
    }

    /// <summary>Umschalter "Rechner / Trainer".</summary>
    internal void Tab(string wert)
    {
        _tabs.Waehle(wert);
        TabWechseln(wert);
    }

    /// <summary>Alle Rechenwege aufklappen (Layoutpruefung wie IAufklappbar der App).</summary>
    internal void AllesAufklappen()
    {
        foreach (var weg in _rechenwege)
        {
            weg.Zeigen(true);
        }
        _subnet.RechenwegZeigen(true);
    }

    // -- RAID -----------------------------------------------------------------------------------

    private void RaidRechnen() => Ausfuehren(_raidKasten, _raidFehler, () => Raid.Bericht(_raidLevel.Wert, _platten.Text, _groesse.Text));

    internal static void Ausfuehren(Ergebniskasten kasten, Fehlerhinweis fehler, Func<string> rechnung)
    {
        try
        {
            kasten.Setzen(rechnung());
            fehler.Zeigen(null);
        }
        catch (RechnerFehler f)
        {
            // B-D-04 (D-4): Kasten leer, dann die Meldung (roter Hinweis, Weisung P3-4)
            kasten.Setzen("");
            fehler.Zeigen(f.Message);
        }
    }

    // -- USV -----------------------------------------------------------------------------------

    private void UsvRechnen(string modus, bool leise = false)
    {
        var felder = _usvFelder.ToDictionary(e => e.Key, e => (string?)e.Value.Text, StringComparer.Ordinal);
        UsvErgebnis ergebnis;
        try
        {
            ergebnis = Usv.Berechnen(modus, felder, _usvEinheit.Wert);
        }
        catch (RechnerFehler f)
        {
            _usvKasten.Setzen("");
            _usvHinweis.Text = "";
            _usvHinweis.Visible = false;
            _usvBild.Setzen(null);
            _usvFehler.Zeigen(leise ? null : f.Message);
            return;
        }
        _usvFehler.Zeigen(null);
        // Der Hinweis "Vereinfacht: ..." steht unter der Tabelle als Text, der umbrechen darf (main.py calc_ups)
        var trenner = "\n\n" + UPS_SIMPLE_TEXT;
        var stelle = ergebnis.Text.IndexOf(trenner, StringComparison.Ordinal);
        var nurHinweis = stelle >= 0 && stelle + trenner.Length == ergebnis.Text.Length;
        _usvKasten.Setzen(nurHinweis ? ergebnis.Text[..stelle] : ergebnis.Text);
        _usvHinweis.Text = nurHinweis ? UPS_SIMPLE_TEXT : "";
        _usvHinweis.Visible = nurHinweis;
        _usvBild.Setzen(ergebnis.Bild);
    }

    private void AufgabeZeigen()
    {
        _aufgabeKasten.Setzen(Usv.AufgabeText(_aufgabe, _loesung));
        _loesungKnopf.Text = _loesung ? UPS_SOLUTION_HIDE : UPS_SOLUTION_SHOW;
        _loesungKnopf.AccessibilityName = _loesungKnopf.Text;
    }

    private void NaechsteAufgabe()
    {
        _aufgabe = (_aufgabe + 1) % UPS_TASK_TEXTS.Count;
        _loesung = false;
        AufgabeZeigen();
    }

    private void LoesungUmschalten()
    {
        _loesung = !_loesung;
        AufgabeZeigen();
    }

    private void Weg(VBoxContainer karte, string pc, string handy)
    {
        var weg = new Rechenweg(_p, () => _schmal ? handy : pc);
        weg.Anhaengen(karte);
        _rechenwege.Add(weg);
    }
}
