using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Notizblock wie Views/NotizblockSeite der App: Karte "Lernstand je Bereich", Filter (Suche 180 ms nach dem letzten
/// Tastendruck, Fachbereich, Bereich, Thema, Status, Musterantworten), Uebungsknoepfe, Liste mit Seiten, Musterantwort zum
/// Aufklappen und "Jetzt üben". Eintraege, Uebersicht und Suche rechnet Core.Lernen.Notizblock (dieselbe Rechnung), nur lesend.
/// </summary>
internal sealed partial class NotizblockSeite : ScrollContainer, ISeiteGeladen
{
    private readonly Palette _p;
    private readonly Action<string, List<object>, object?> _ueben;
    private readonly VBoxContainer _seite;
    private readonly HashSet<(string, object)> _offen = [];
    private Lerninhalte? _inhalte;
    private Notizblock _notiz = null!;
    private StatusBuch? _buch;
    private (List<NotizEintrag> Start, Dictionary<string, Dictionary<string, int>> Uebersicht)? _vorab;
    private List<NotizEintrag> _alle = [];
    private List<NotizEintrag> _eintraege = [];
    private string _anfrage = "";
    private int _seitenNr;
    private (LernstandStempel, DateOnly)? _stand;
    private readonly Godot.Timer _sucheSpaeter = new() { WaitTime = 0.18, OneShot = true };

    private SpaltenRaster _kacheln = null!;
    private LineEdit _suche = null!;
    private PillenReihe _fachbereich = null!, _bereich = null!, _status = null!, _antworten = null!;
    private OptionButton _thema = null!;
    private readonly List<string?> _themenIds = [];
    private bool _themenSetzen;
    private MarginContainer _uebenLeiste = null!;
    private Label _listeTitel = null!, _listeUnter = null!, _seiteText = null!;
    private VBoxContainer _zeilen = null!;
    private Button _zurueck = null!, _weiter = null!;

    public NotizblockSeite(Palette p, Action<string, List<object>, object?> ueben)
    {
        (_p, _ueben) = (p, ueben);
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var s in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + s, 16);
        }
        _seite = AppStil.Stapel(14);
        _seite.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_seite);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App
        _seite.AddChild(AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, F("text_dim")));
        _sucheSpaeter.Timeout += SucheAnwenden;
        AddChild(_sucheSpaeter);
        Geladen = LadenAsync();
    }

    /// <summary>Fertig aufgebaut (Lernstand gelesen, Liste gezeigt).</summary>
    public Task Geladen { get; }

    /// <summary>Eintraege nach Filtern und Suche (fuer Proben).</summary>
    internal IReadOnlyList<NotizEintrag> Eintraege => _eintraege;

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
            var notiz = new Notizblock(inhalte);
            // wie die App (Weisung L-55): alles Rechnen ueber den Lernstand im Hintergrund, im Hauptfaden nur der Aufbau
            var (buch, vorab) = await Task.Run(() =>
            {
                _stand = Stand();
                var b = Zustand.BuchLesen();
                return (b, (notiz.Eintraege(b), notiz.Uebersicht(b)));
            });
            var fertig = new TaskCompletionSource();
            Callable.From(() =>
            {
                try
                {
                    (_inhalte, _notiz, _buch, _vorab) = (inhalte, notiz, buch, vorab);
                    Aufbauen();
                    Neu();
                    _vorab = null;
                }
                catch (Exception fehler)
                {
                    Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                }
                fertig.SetResult();
            }).CallDeferred();
            await fertig.Task;
            // Suchtext je Frage im Hintergrund vorbereiten (die erste Suche baut sonst alle Musterantworten)
            await Task.Run(() =>
            {
                foreach (var eintrag in notiz.Eintraege(buch, FragenStatus.Alle))
                {
                    lock (_notiz)
                    {
                        _ = _notiz.Suchtext(eintrag);
                    }
                }
            });
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    /// <summary>on_show: Lernstand neu lesen, nur wenn er sich geaendert hat oder ein neuer Tag ist.</summary>
    public void Gezeigt()
    {
        if (_inhalte is null)
        {
            return;
        }
        var stand = Stand();
        if (stand == _stand)
        {
            return;
        }
        _stand = stand;
        _buch = null;
        Neu(seiteBehalten: true);
    }

    private static (LernstandStempel, DateOnly) Stand() => (LernstandStempel.Lesen(Zustand.Lernstand.Pfad), DateOnly.FromDateTime(DateTime.Now));

    /// <summary>LernTeile.Label der App mit Rand 6 oben und 2 unten.</summary>
    private Control Ueberschrift(string text)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", 6);
        rand.AddThemeConstantOverride("margin_bottom", 2);
        rand.AddChild(LernTeile.Beschriftung(text, _p));
        return rand;
    }

    private void Aufbauen()
    {
        foreach (var k in _seite.GetChildren())
        {
            k.QueueFree();
        }
        _kacheln = new SpaltenRaster(150, 6);
        _seite.AddChild(AppStil.Karte(FortschrittSeite.Stapel(8, AppStil.Text(NotizblockTexte.UebersichtTitel, AppStil.Mittel, true, F("text")),
            AppStil.Text(NotizblockTexte.UebersichtUnter, AppStil.Klein, false, F("muted")), _kacheln), _p));

        _suche = LernTeile.Feld(_p, NotizblockTexte.SucheHinweis, 260, 520, begrenzt: true);
        _suche.TextChanged += _ => _sucheSpaeter.Start();
        _fachbereich = new PillenReihe(_p, Fachbereiche.Alle.Select(f => (f, Fachbereiche.Kurzname[f])).Prepend((FragenStatus.Alle, NotizblockTexte.Alle)),
            FragenStatus.Alle, _ =>
            {
                ThemenZeigen();
                Neu();
            });
        _bereich = new PillenReihe(_p, Quellen.Alle.Select(q => (q, NotizblockTexte.QuelleMehrzahl[q])).Prepend((FragenStatus.Alle, NotizblockTexte.Alle)),
            FragenStatus.Alle, _ => Neu());
        _thema = LernTeile.Themenliste(_p, NotizblockTexte.Thema, begrenzt: true);
        _thema.ItemSelected += i =>
        {
            if (!_themenSetzen && i >= 0)
            {
                Neu();
            }
        };
        _status = new PillenReihe(_p, NotizblockTexte.StatusPillen, FragenStatus.Ueben, _ => Neu());
        _antworten = new PillenReihe(_p, [(NotizblockTexte.Aus, NotizblockTexte.AusText), (NotizblockTexte.An, NotizblockTexte.AnText)], NotizblockTexte.Aus,
            AlleUmschalten);
        _seite.AddChild(AppStil.Karte(FortschrittSeite.Stapel(6, Ueberschrift(NotizblockTexte.Suche), LernTeile.Begrenzt(_suche), Ueberschrift(NotizblockTexte.Fachbereich), _fachbereich,
            Ueberschrift(NotizblockTexte.Bereich), _bereich, Ueberschrift(NotizblockTexte.Thema), LernTeile.Begrenzt(_thema), Ueberschrift(NotizblockTexte.Status), _status,
            Ueberschrift(NotizblockTexte.Musterantworten), _antworten), _p));
        ThemenZeigen();

        _uebenLeiste = new MarginContainer { Visible = false };
        _seite.AddChild(_uebenLeiste);

        _listeTitel = AppStil.Text("", AppStil.Mittel, true, F("red"));
        _listeUnter = AppStil.Text("", AppStil.Klein, false, F("muted"));
        _zeilen = AppStil.Stapel(8);
        _seiteText = AppStil.Text("", AppStil.Normal, true, F("text_dim"));
        _seiteText.HorizontalAlignment = HorizontalAlignment.Center;
        _seiteText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _zurueck = Pfeil("←", SzenarienTexte.SeiteZurueck, -1);
        _weiter = Pfeil("→", SzenarienTexte.SeiteWeiter, 1);
        var blaettern = new HBoxContainer();
        blaettern.AddThemeConstantOverride("separation", 0);
        blaettern.AddChild(_zurueck);
        blaettern.AddChild(_seiteText);
        blaettern.AddChild(_weiter);
        _seite.AddChild(AppStil.Karte(FortschrittSeite.Stapel(8, _listeTitel, _listeUnter, _zeilen, FortschrittSeite.Abstand(blaettern, 10)), _p));
    }

    private Button Pfeil(string zeichen, string name, int schritt)
    {
        var knopf = LernTeile.Knopf(zeichen, false, _p);
        knopf.TooltipText = name;
        knopf.AccessibilityName = name;
        knopf.Pressed += () =>
        {
            _seitenNr += schritt;
            Zeichnen();
        };
        return knopf;
    }

    /// <summary>TopicMenu.set_category: Themen des Fachbereichs (die Auswahl geht auf "Alle").</summary>
    private void ThemenZeigen()
    {
        _themenSetzen = true;
        var themen = Lernregeln.ThemenFuer(_inhalte!, _fachbereich.Wert);
        _themenIds.Clear();
        _themenIds.Add(null);
        _themenIds.AddRange(themen.Select(t => (string?)t.Id));
        _thema.Clear();
        _thema.AddItem(NotizblockTexte.Alle);
        foreach (var t in themen)
        {
            _thema.AddItem(t.Name);
        }
        _thema.Selected = 0;
        _themenSetzen = false;
    }

    private string Thema => _thema.Selected > 0 ? _themenIds[_thema.Selected] ?? FragenStatus.Alle : FragenStatus.Alle;

    /// <summary>_apply_search: nur die Stichwortsuche neu (Eintraege nach den Filtern liegen schon vor).</summary>
    internal void SucheAnwenden()
    {
        var anfrage = _suche.Text ?? "";
        if (Notizblock.GleicheAnfrage(anfrage, _anfrage))
        {
            _anfrage = anfrage;
            return;
        }
        _anfrage = anfrage;
        lock (_notiz)
        {
            _eintraege = _notiz.Suchen(_alle, anfrage);
        }
        if (_antworten.Wert == NotizblockTexte.An)
        {
            AlleOeffnen();
        }
        _seitenNr = 0;
        UebenZeigen();
        Zeichnen();
    }

    /// <summary>refresh: Lernstand (falls neu), Filter, Suche, Uebersicht, Uebungsknoepfe, Liste.</summary>
    private void Neu(bool seiteBehalten = false)
    {
        if (_inhalte is null)
        {
            return;
        }
        _buch ??= Zustand.BuchLesen();
        var fach = _fachbereich.Wert;
        var thema = Thema;
        var quelle = _bereich.Wert;
        var vorab = _vorab is { } v && _status.Wert == FragenStatus.Ueben && fach == FragenStatus.Alle && thema == FragenStatus.Alle
            && quelle == FragenStatus.Alle ? v : ((List<NotizEintrag>, Dictionary<string, Dictionary<string, int>>)?)null;
        _alle = vorab?.Item1 ?? _notiz.Eintraege(_buch, _status.Wert, fach, thema, quelle == FragenStatus.Alle ? null : [quelle]);
        lock (_notiz)
        {
            _eintraege = _notiz.Suchen(_alle, _anfrage);
        }
        if (_antworten.Wert == NotizblockTexte.An)
        {
            AlleOeffnen();
        }
        if (!seiteBehalten)
        {
            _seitenNr = 0;
        }
        UebersichtZeigen(vorab?.Item2 ?? _notiz.Uebersicht(_buch, fach, thema));
        UebenZeigen();
        Zeichnen();
    }

    private void AlleOeffnen()
    {
        _offen.Clear();
        foreach (var e in _eintraege)
        {
            _offen.Add((e.Quelle, e.Schluessel));
        }
    }

    /// <summary>_toggle_all: Musterantworten aller Eintraege ein- oder ausblenden.</summary>
    private void AlleUmschalten(string wert)
    {
        if (wert == NotizblockTexte.An)
        {
            AlleOeffnen();
        }
        else
        {
            _offen.Clear();
        }
        Zeichnen();
    }

    private void UebersichtZeigen(Dictionary<string, Dictionary<string, int>> uebersicht)
    {
        foreach (var k in _kacheln.GetChildren())
        {
            k.QueueFree();
        }
        foreach (var quelle in Quellen.Alle)
        {
            var werte = uebersicht[quelle];
            var gesamt = werte.Values.Sum();
            var teiler = gesamt == 0 ? 1 : gesamt;
            var balken = new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0, Value = werte[FragenStatus.Fertig] / (double)teiler, ShowPercentage = false, CustomMinimumSize = new Vector2(40, 6) };
            LernTeile.Balken(balken, _p, "green");
            var inhalt = FortschrittSeite.Stapel(4,
                AppStil.Text(NotizblockTexte.QuelleMehrzahl[quelle], AppStil.Klein, true, F(NotizblockTexte.QuelleFarbe[quelle])),
                AppStil.Text(NotizblockTexte.ZuUeben(werte[FragenStatus.Ueben]), AppStil.Gross, true, F(werte[FragenStatus.Ueben] > 0 ? "red" : "text_dim")),
                AppStil.Text(NotizblockTexte.Abgeschlossen(werte[FragenStatus.Fertig], teiler), AppStil.Klein, false, F("text_dim")),
                balken,
                AppStil.Text(NotizblockTexte.OffenText(werte[FragenStatus.Offen]), AppStil.Klein, false, F("muted")));
            var kachel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            kachel.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 12, 10));
            kachel.AddChild(inhalt);
            _kacheln.AddChild(kachel);
        }
    }

    private List<object> Schluessel(string quelle) => [.. _eintraege.Where(e => e.Quelle == quelle).Select(e => e.Schluessel)];

    /// <summary>_paint_practice: Knoepfe nur mit Fragen, ohne beide keine Leiste; Hinweis daneben (Rand 6 links, 8 unten).</summary>
    private void UebenZeigen()
    {
        foreach (var k in _uebenLeiste.GetChildren())
        {
            k.QueueFree();
        }
        var karten = Schluessel(Quellen.Karte);
        var fragen = Schluessel(Quellen.Quiz);
        _uebenLeiste.Visible = karten.Count > 0 || fragen.Count > 0;
        var leiste = AppStil.Umbruch();
        if (karten.Count > 0)
        {
            var knopf = LernTeile.Knopf(NotizblockTexte.KartenKnopf(karten.Count, _status.Wert), true, _p);
            knopf.Pressed += () => Ueben(Quellen.Karte, karten, null);
            leiste.AddChild(knopf);
        }
        if (fragen.Count > 0)
        {
            var knopf = LernTeile.Knopf(NotizblockTexte.FragenKnopf(fragen.Count, _status.Wert), true, _p);
            knopf.Pressed += () => Ueben(Quellen.Quiz, fragen, null);
            leiste.AddChild(knopf);
        }
        var hinweis = AppStil.Zeile(NotizblockTexte.UebenHinweis, AppStil.Normal, false, F("muted"));
        var hinweisRand = new MarginContainer();
        hinweisRand.AddThemeConstantOverride("margin_left", 6);
        hinweisRand.AddChild(hinweis);
        leiste.AddChild(hinweisRand);
        _uebenLeiste.AddThemeConstantOverride("margin_bottom", 8);
        _uebenLeiste.AddChild(leiste);
    }

    /// <summary>practice: ohne Fragen Hinweis; "Jetzt üben" stellt die Frage nach vorn.</summary>
    private void Ueben(string quelle, List<object> schluessel, object? erste)
    {
        if (schluessel.Count == 0)
        {
            _ = Dialoge.Zeigen(this, _p, NotizblockTexte.HinweisTitel, NotizblockTexte.KeineFragenDazu, [Dialoge.Ok]);
            return;
        }
        if (erste is not null)
        {
            schluessel = [erste, .. schluessel.Where(k => !Equals(k, erste))];
        }
        _ueben(quelle, schluessel, erste);
    }

    private void Zeichnen()
    {
        var status = _status.Wert;
        _listeTitel.Text = NotizblockTexte.ListeTitel(status);
        _listeTitel.AddThemeColorOverride("font_color", LernTeile.Farbe(_p, status == FragenStatus.Ueben ? FragenStatus.Rot : status));
        var (sichtbar, seite, seiten) = Listen.Seite(_eintraege, _seitenNr, NotizblockTexte.Seitengroesse);
        _seitenNr = seite;
        _listeUnter.Text = NotizblockTexte.ListeUnter(_eintraege.Count);
        foreach (var k in _zeilen.GetChildren())
        {
            k.QueueFree();
        }
        if (sichtbar.Count == 0)
        {
            _zeilen.AddChild(AppStil.Text(NotizblockTexte.Leer(status, _anfrage, _alle.Count > 0), AppStil.Normal, false, F("text_soft")));
        }
        foreach (var eintrag in sichtbar)
        {
            _zeilen.AddChild(Zeile(eintrag));
        }
        _seiteText.Text = SzenarienTexte.SeiteText(seite, seiten);
        _zurueck.Disabled = seite <= 0;
        _weiter.Disabled = seite >= seiten - 1;
    }

    private PanelContainer Zeile(NotizEintrag eintrag)
    {
        var farbe = LernTeile.Farbe(_p, eintrag.Stufe.Length > 0 ? eintrag.Stufe : eintrag.Status);
        var (statusText, _) = KartenTexte.StatusZeile(_buch!, eintrag.Quelle, eintrag.Schluessel);
        var thema = eintrag.Eintrag.Thema is { } t && _inhalte!.ThemaNach.TryGetValue(t, out var bekannt) ? bekannt.Kurz ?? "" : "";
        var kopf = AppStil.Umbruch(12, 0);
        kopf.AddChild(new LernText(NotizblockTexte.Kopf(eintrag.Quelle, eintrag.Eintrag, thema), AppStil.Klein, false, F("muted")));
        kopf.AddChild(AppStil.Text(statusText, AppStil.Klein, false, farbe));
        var inhalt = FortschrittSeite.Stapel(4, kopf, new LernText(NotizblockTexte.EintragTitel(eintrag, _notiz), AppStil.Normal, true, F("text")));
        var kennung = (eintrag.Quelle, eintrag.Schluessel);
        var offen = _offen.Contains(kennung);
        if (offen)
        {
            var antwort = new LernText(NotizblockTexte.Gekuerzt(Notizblock.Musterantwort(eintrag.Quelle, eintrag.Eintrag)), AppStil.Normal, false, F("text_dim"));
            inhalt.AddChild(FortschrittSeite.Abstand(antwort, 4));
        }
        var umschalten = LernTeile.Knopf(offen ? NotizblockTexte.AntwortAusblenden : NotizblockTexte.AntwortZeigen, false, _p);
        umschalten.Pressed += () =>
        {
            if (!_offen.Remove(kennung))
            {
                _offen.Add(kennung);
            }
            Zeichnen();
        };
        var jetzt = LernTeile.Knopf(NotizblockTexte.JetztUeben, true, _p);
        jetzt.Pressed += () => Ueben(eintrag.Quelle, Schluessel(eintrag.Quelle), eintrag.Schluessel);
        var knoepfe = AppStil.Umbruch();
        knoepfe.AddChild(umschalten);
        knoepfe.AddChild(jetzt);
        var knopfRand = new MarginContainer();
        knopfRand.AddThemeConstantOverride("margin_top", 8);
        knopfRand.AddThemeConstantOverride("margin_bottom", 8);
        knopfRand.AddChild(knoepfe);
        inhalt.AddChild(knopfRand);
        var kasten = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 10, 10));
        kasten.AddChild(FortschrittSeite.MitMarke(inhalt, farbe, 10));
        return kasten;
    }
}
