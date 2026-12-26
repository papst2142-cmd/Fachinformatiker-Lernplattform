using System.Numerics;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Fortschritt;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Texte;
using Lernplattform.Core.Zufall;
using Lernplattform.Programm;
using Vector2 = Godot.Vector2;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Fortschritt wie Views/FortschrittSeite der App, nur lesend. Werte aus Core.Fortschritt (dieselbe Rechnung): Kacheln,
/// "Aufgaben pro Tag" und "Richtig und falsch pro Tag" fuer 7 oder 30 Tage, Rahmenplan-Abdeckung zum Aufklappen, Ergebnisse,
/// Historie der Sessions, Pruefungen mit schwachen Themen und "Jetzt üben". Gerechnet wird im Hintergrund; beim erneuten Zeigen nur,
/// wenn sich Lernstand, Einstellungen oder der Tag geaendert haben (wie die App, Weisung L-46 3a).
/// </summary>
internal sealed partial class FortschrittSeite : ScrollContainer, ISeiteGeladen
{
    private readonly Palette _p;
    private readonly Func<List<(string Quelle, List<string> Schluessel)>, Task> _ueben;
    private readonly VBoxContainer _liste;
    private readonly SpaltenRaster _kacheln = new(200);
    private readonly PillenReihe _tagePillen;
    private string _tageWert;
    private readonly LinienFeld _tage;
    private readonly Label _tageText, _anteileText, _ergebnisLeer;
    private readonly AnteilFeld _anteile;
    private readonly VBoxContainer _abdeckungPlatz = new();
    private readonly LinienFeld _ergebnisse;
    private readonly Tabelle _sitzungen, _pruefungen;
    private readonly VBoxContainer _schwach = new();
    private readonly AbdeckungKarte _abdeckung;
    private Auswertung? _auswertung;
    private bool _nochmal;
    private (LernstandStempel, object, DateOnly)? _stand;

    public FortschrittSeite(Palette p, Func<List<(string Quelle, List<string> Schluessel)>, Task> ueben)
    {
        (_p, _ueben) = (p, ueben);
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        _liste = AppStil.Stapel(14);
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_liste);
        AddChild(rand);

        _abdeckung = new AbdeckungKarte(p, id => _ = PunktUebenAsync(id), name => _ = ThemaUebenAsync(name));
        _tageWert = Zahl(FortschrittTexte.Zeitraeume[0].Tage);
        _tagePillen = new PillenReihe(p, FortschrittTexte.Zeitraeume.Select(z => (Zahl(z.Tage), z.Text)), _tageWert, w =>
        {
            _tageWert = w;
            TageZeichnen();
        });
        foreach (var titel in (string[])[FortschrittTexte.Sessions, FortschrittTexte.Durchschnitt, FortschrittTexte.Bestes])
        {
            _kacheln.AddChild(Kachel(titel, FortschrittTexte.OhneWert, ""));
        }
        _liste.AddChild(_kacheln);
        _tage = new LinienFeld(p, 200, "accent", [], "", []);
        _tageText = AppStil.Text("", AppStil.Klein, false, F("text_dim"));
        _anteile = new AnteilFeld(p, 190);
        _anteileText = AppStil.Text("", AppStil.Klein, false, F("text_dim"));
        var anteilTitel = AppStil.Text(FortschrittTexte.AnteilTitel.ToUpperInvariant(), AppStil.Klein, true, F("muted"));
        _liste.AddChild(LernTeile.KopfKarte(p, FortschrittTexte.TageTitel, FortschrittTexte.TageUnter,
            Stapel(6, _tagePillen, _tage, _tageText, Abstand(anteilTitel, 12), _anteile, _anteileText)));
        _liste.AddChild(_abdeckungPlatz);
        _ergebnisse = new LinienFeld(p, 220, "accent2", [], "", []) { Visible = false };
        _ergebnisLeer = AppStil.Text(FortschrittTexte.ErgebnisLeer, AppStil.Klein, false, F("text_dim"));
        _ergebnisLeer.Visible = false;
        _liste.AddChild(LernTeile.KopfKarte(p, FortschrittTexte.ErgebnisTitel, FortschrittTexte.ErgebnisUnter, Stapel(0, _ergebnisse, _ergebnisLeer)));
        _sitzungen = new Tabelle(p, [FortschrittTexte.SpalteDatum, FortschrittTexte.SpalteErgebnis, FortschrittTexte.SpalteQuote, FortschrittTexte.SpalteNote,
            FortschrittTexte.SpalteDauer], 9);
        _liste.AddChild(LernTeile.KopfKarte(p, FortschrittTexte.SessionsTitel, null, _sitzungen));
        _pruefungen = new Tabelle(p, [FortschrittTexte.SpalteDatum, FortschrittTexte.SpaltePruefung, FortschrittTexte.SpaltePunkte, FortschrittTexte.SpalteNote,
            FortschrittTexte.SpalteDauer], 6);
        _liste.AddChild(LernTeile.KopfKarte(p, FortschrittTexte.PruefungenTitel, FortschrittTexte.PruefungenUnter, Stapel(0, _pruefungen, _schwach)));
        var aktualisieren = AppStil.Knopf(FortschrittTexte.Aktualisieren, false, p);
        aktualisieren.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        aktualisieren.Pressed += Neu;
        var knopfRand = new MarginContainer();
        knopfRand.AddThemeConstantOverride("margin_bottom", 8);
        knopfRand.AddChild(aktualisieren);
        _liste.AddChild(knopfRand);
        Geladen = LadenAsync();
    }

    /// <summary>Die zuletzt gestartete Rechnung (Auswertung und Abdeckung).</summary>
    public Task Geladen { get; private set; }

    private Color F(string n) => AppStil.F(_p, n);

    private static string Zahl(int wert) => wert.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Pfad => System.IO.Path.Combine(Ablage.Datenordner(), Lernstand.DateiName);

    private static (LernstandStempel, object, DateOnly) Stand() => (LernstandStempel.Lesen(Pfad), Zustand.Werte, DateOnly.FromDateTime(DateTime.Now));

    /// <summary>Bei jedem erneuten Zeigen neu rechnen (on_show/refresh); die alten Werte bleiben stehen, bis die neuen fertig sind.</summary>
    public void Neu()
    {
        if (Geladen.IsCompleted)
        {
            Geladen = LadenAsync();
        }
        else
        {
            _nochmal = true;
        }
    }

    /// <summary>Beim erneuten Zeigen nur neu rechnen, wenn sich Lernstand, Einstellungen oder der Tag geaendert haben.</summary>
    public void Gezeigt()
    {
        if (Geladen.IsCompleted && !_nochmal && _stand is { } alt && Stand() == alt)
        {
            return;
        }
        Neu();
    }

    /// <summary>Fuer die Layoutpruefung: je Ebene die erste Zeile der Abdeckung aufklappen.</summary>
    public void AllesAufklappen() => _abdeckung.ErsteAufklappen();

    private static Task ImBaum(Action tun)
    {
        var fertig = new TaskCompletionSource();
        Callable.From(() =>
        {
            try
            {
                tun();
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            }
            fertig.SetResult();
        }).CallDeferred();
        return fertig.Task;
    }

    private async Task LadenAsync()
    {
        _stand = Stand();
        Auswertung? auswertung = null;
        try
        {
            auswertung = await Task.Run(() => Auswertung.Lesen(Pfad));
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
        await ImBaum(() =>
        {
            if (auswertung is not null)
            {
                _auswertung = auswertung;
                Zeigen(auswertung);
            }
        });
        Abdeckung? abdeckung = null;
        try
        {
            var parameter = await Zustand.DashboardInhalte;
            var gewicht = await Zustand.Gewicht;
            if (parameter is not null && gewicht is not null)
            {
                var werte = Zustand.Werte;
                abdeckung = await Task.Run(() => new Abdeckung(parameter, gewicht, Auswertung.BuchLesen(Pfad), RahmenplanWerte.Aus(werte, gewicht)));
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
        await ImBaum(() =>
        {
            if (abdeckung is not null)
            {
                if (_abdeckungPlatz.GetChildCount() == 0)
                {
                    _abdeckungPlatz.AddChild(_abdeckung.Karte);
                }
                _abdeckung.Setzen(abdeckung);
            }
            if (_nochmal)
            {
                _nochmal = false;
                Callable.From(() => Geladen = LadenAsync()).CallDeferred();
            }
        });
    }

    private void Zeigen(Auswertung a)
    {
        foreach (var k in _kacheln.GetChildren())
        {
            k.QueueFree();
        }
        foreach (var k in a.Kacheln)
        {
            _kacheln.AddChild(Kachel(k.Titel, k.Wert, k.Unter));
        }
        TageZeichnen();
        var mitWerten = a.ErgebnisBeschriftungen.Count > 0;
        _ergebnisse.Visible = mitWerten;
        _ergebnisLeer.Visible = !mitWerten;
        if (mitWerten)
        {
            _ergebnisse.Daten(a.ErgebnisBeschriftungen, FortschrittTexte.ErgebnisReihe, a.ErgebnisWerte, fest: 100);
        }
        _sitzungen.Daten([.. a.Sitzungen.Select(s => (IReadOnlyList<string>)[s.Datum, s.Ergebnis, s.Quote, s.Note, s.Dauer])]);
        _pruefungen.Daten([.. a.Pruefungen.Select(p => (IReadOnlyList<string>)[p.Datum, p.Name, p.Punkte, p.Note, p.Dauer])]);
        foreach (var k in _schwach.GetChildren())
        {
            k.QueueFree();
        }
        if (a.Schwaeche is { Themen.Count: > 0 } schwach)
        {
            _schwach.AddChild(Abstand(AppStil.Text(schwach.Titel, AppStil.Klein, true, F("red")), 12));
            foreach (var name in schwach.Themen)
            {
                _schwach.AddChild(UebenZeile(_p, name, null, "red", "card_alt", () => _ = ThemaUebenAsync(name)));
            }
        }
    }

    private void TageZeichnen()
    {
        if (_auswertung is null)
        {
            return;
        }
        var ziel = Einstellungen.Ziel(Zustand.Werte);
        var tage = int.Parse(_tageWert, System.Globalization.CultureInfo.InvariantCulture);
        var reihe = _auswertung.Reihe(tage, DateOnly.FromDateTime(DateTime.Now), ziel.ZielAn ? ziel.ZielAnzahl : null);
        _tage.Daten(reihe.Beschriftungen, FortschrittTexte.TageReihe, [.. reihe.Werte.Select(w => (double)w)],
            ziel: reihe.Ziel is { } z ? (z, reihe.ZielText!) : null);
        _tageText.Text = reihe.Zusammenfassung;
        _anteile.Daten(reihe.Anteile);
        _anteileText.Text = reihe.AnteileText;
    }

    // -- "Jetzt üben" (practice_topic, practice_point) --

    private static PythonZufall NeuerZufall() => new(new BigInteger(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32), isUnsigned: true));

    private async Task ThemaUebenAsync(string name)
    {
        if (await ThemaTeileAsync(name) is { } teile)
        {
            await _ueben(teile);
        }
    }

    /// <summary>practice_topic: Teile fuer "Jetzt üben" zu einem Thema.</summary>
    internal static async Task<List<(string Quelle, List<string> Schluessel)>?> ThemaTeileAsync(string name)
    {
        if (await Zustand.Inhalte is not { } inhalte)
        {
            return null;
        }
        return JetztUeben.ThemenTeile(inhalte, Auswertung.BuchLesen(Pfad), JetztUeben.Themen(inhalte, name), NeuerZufall());
    }

    private async Task PunktUebenAsync(string id)
    {
        if (_abdeckung.Aktuell is not { } abdeckung)
        {
            return;
        }
        var (quiz, karte) = abdeckung.PunktInhalte(id);
        await _ueben(JetztUeben.Teile(Auswertung.BuchLesen(Pfad), quiz, karte, NeuerZufall()));
    }

    // -- Bausteine --

    internal static Control Abstand(Control element, int oben)
    {
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddChild(element);
        return rand;
    }

    internal static VBoxContainer Stapel(int abstand, params Control[] teile)
    {
        var s = AppStil.Stapel(abstand);
        s.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (var t in teile)
        {
            s.AddChild(t);
        }
        return s;
    }

    private PanelContainer Kachel(string titel, string wert, string unter) =>
        AppStil.Karte(Stapel(4, AppStil.Text(titel, AppStil.Normal, true, F("text_dim")), AppStil.Text(wert, AppStil.Titel, true, F("text")),
            AppStil.Text(unter, AppStil.Klein, false, F("muted"))), _p);

    /// <summary>Zeile mit farbiger Markierung links und "Jetzt üben" (weak_topic_rows, CoverageCard._leaf): Ecken 10, innen 10/8, Rand 6 oben.</summary>
    internal static Control UebenZeile(Palette p, string titel, Control? unten, string markierung, string flaeche, Action? ueben, string? wert = null)
    {
        var kopf = new TitelUndWert(220);
        kopf.AddChild(new LernText(titel, AppStil.Klein, ueben is not null && unten is null, AppStil.F(p, unten is null ? "text" : "text_soft")));
        if (wert is not null)
        {
            kopf.AddChild(AppStil.Zeile(wert, AppStil.Klein, true, AppStil.F(p, markierung)));
        }
        var inhalt = Stapel(4, kopf);
        if (unten is not null)
        {
            inhalt.AddChild(unten);
        }
        if (ueben is not null)
        {
            var knopf = AppStil.Knopf(FortschrittTexte.Ueben, false, p);
            knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            knopf.Pressed += ueben;
            var knopfRand = new MarginContainer();
            knopfRand.AddThemeConstantOverride("margin_top", 2);
            knopfRand.AddThemeConstantOverride("margin_bottom", 8);
            knopfRand.AddChild(knopf);
            inhalt.AddChild(knopfRand);
        }
        var zeile = MitMarke(inhalt, AppStil.F(p, markierung), 10);
        var kasten = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, flaeche), AppStil.F(p, "border"), 1, 10, 10, 8));
        kasten.AddChild(zeile);
        return Abstand(kasten, 6);
    }

    /// <summary>Marke links (Breite 4, Ecken 2, Rand 0/2/abstand/2) wie die DockPanel-Marken der App.</summary>
    internal static HBoxContainer MitMarke(Control inhalt, Color farbe, int abstand)
    {
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        zeile.AddThemeConstantOverride("separation", abstand);
        var marke = new Panel { CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore };
        var stil = new StyleBoxFlat { BgColor = farbe };
        stil.SetCornerRadiusAll(2);
        marke.AddThemeStyleboxOverride("panel", stil);
        var markenRand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        markenRand.AddThemeConstantOverride("margin_top", 2);
        markenRand.AddThemeConstantOverride("margin_bottom", 2);
        markenRand.AddChild(marke);
        inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zeile.AddChild(markenRand);
        zeile.AddChild(inhalt);
        return zeile;
    }
}

/// <summary>
/// CoverageCard der App: "Rahmenplan-Abdeckung" mit Ansicht (Rahmenplan, Lernfeld), Filter (nur Ansicht Rahmenplan) und Zeilen zum
/// Aufklappen (<see cref="Klappe"/> in card_alt); Unterzeilen erst beim Aufklappen gebaut, offene Zeilen bleiben beim Neurechnen offen.
/// </summary>
internal sealed class AbdeckungKarte
{
    private readonly Palette _p;
    private readonly Action<string> _punktUeben, _themaUeben;
    private readonly PillenReihe _ansicht, _filter;
    private string _ansichtWert = FortschrittTexte.AnsichtPlan, _filterWert = FortschrittTexte.FilterAlle;
    private readonly Label _hinweis;
    private readonly VBoxContainer _zeilen = new();
    private readonly HashSet<string> _offen = new(StringComparer.Ordinal);
    private readonly List<Klappe> _klappen = [];

    public AbdeckungKarte(Palette p, Action<string> punktUeben, Action<string> themaUeben)
    {
        (_p, _punktUeben, _themaUeben) = (p, punktUeben, themaUeben);
        _zeilen.AddThemeConstantOverride("separation", 0);
        _ansicht = new PillenReihe(p, FortschrittTexte.Ansichten, _ansichtWert, w =>
        {
            _ansichtWert = w;
            Zeichnen();
        });
        _filter = new PillenReihe(p, FortschrittTexte.FilterFuer(Zustand.Sicht), _filterWert, w =>
        {
            _filterWert = w;
            Zeichnen();
        });
        _hinweis = AppStil.Text(FortschrittTexte.KeineAntworten, AppStil.Klein, false, AppStil.F(p, "text_dim"));
        _hinweis.Visible = false;
        Karte = LernTeile.KopfKarte(p, FortschrittTexte.AbdeckungTitel, FortschrittTexte.AbdeckungUnter,
            FortschrittSeite.Stapel(6, _ansicht, _filter, _hinweis, _zeilen));
    }

    public PanelContainer Karte { get; }

    public Abdeckung? Aktuell { get; private set; }

    public void Setzen(Abdeckung abdeckung)
    {
        Aktuell = abdeckung;
        Zeichnen();
    }

    /// <summary>Fuer die Layoutpruefung: je Ebene die erste Zeile aufklappen.</summary>
    public void ErsteAufklappen()
    {
        for (var i = 0; i < 4; i++)
        {
            if (_klappen.FirstOrDefault(k => !k.Offen && k.IsVisibleInTree()) is not { } zu)
            {
                break;
            }
            zu.Offen = true;
        }
    }

    private void Zeichnen()
    {
        foreach (var k in _zeilen.GetChildren())
        {
            k.QueueFree();
        }
        _klappen.Clear();
        if (Aktuell is not { } a)
        {
            return;
        }
        var plan = _ansichtWert == FortschrittTexte.AnsichtPlan;
        _filter.Visible = plan;
        _hinweis.Visible = !a.IrgendeineAntwort;
        if (plan)
        {
            var baum = a.Abschnitte(_filterWert);
            if (baum.Count == 0)
            {
                _zeilen.AddChild(AppStil.Text(FortschrittTexte.FilterLeer, AppStil.Klein, false, AppStil.F(_p, "muted")));
            }
            foreach (var abschnitt in baum)
            {
                _zeilen.AddChild(Ast("s:" + abschnitt.Id, abschnitt, 0, kasten =>
                {
                    foreach (var position in abschnitt.Aeste)
                    {
                        kasten.AddChild(Ast("p:" + position.Id, position, 1, innen =>
                        {
                            foreach (var punkt in position.Blaetter)
                            {
                                innen.AddChild(Blatt(punkt, () => _punktUeben(punkt.Id)));
                            }
                        }));
                    }
                }));
            }
        }
        else
        {
            foreach (var jahr in a.Lernfelder())
            {
                _zeilen.AddChild(Ast("j:" + jahr.Id, jahr, 0, kasten =>
                {
                    foreach (var feld in jahr.Aeste)
                    {
                        kasten.AddChild(Ast("f:" + feld.Id, feld, 1, innen =>
                        {
                            if (feld.Blaetter.Count == 0)
                            {
                                var leer = AppStil.Text(FortschrittTexte.KeinInhalt, AppStil.Klein, false, AppStil.F(_p, "muted"));
                                innen.AddChild(Einrueckung(leer, 2, 4));
                            }
                            foreach (var thema in feld.Blaetter)
                            {
                                innen.AddChild(Blatt(thema, () => _themaUeben(thema.Id)));
                            }
                        }));
                    }
                }));
            }
        }
    }

    private static string Farbe(AbdeckungWert wert) => wert.Stufe switch
    {
        "rot" => "red",
        "orange" => "orange",
        "gruen" => "green",
        _ => "muted",
    };

    private static string WertText(AbdeckungWert wert) => wert.Wert is null ? FortschrittTexte.KeinInhalt : wert.Text;

    /// <summary>Einzug je Ebene wie Python (depth * 22), am Handy (Karte schmaler als 480) 8.</summary>
    private int Einzug(int ebene) => ebene * (Karte.Size.X is > 0 and < 480 ? 8 : 22);

    private Control Einrueckung(Control inhalt, int ebene, int oben)
    {
        var rand = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_left", Einzug(ebene));
        rand.AddThemeConstantOverride("margin_top", oben);
        rand.AddChild(inhalt);
        return rand;
    }

    /// <summary>ProgressBar der App: Hoehe 6, card_hi mit Fuellung in der Farbe der Stufe (Fluent: Ecken 3).</summary>
    private Control Balken(AbdeckungWert wert, string farbe)
    {
        var balken = new ProgressBar { MinValue = 0, MaxValue = 100, Value = wert.Wert ?? 0, ShowPercentage = false, CustomMinimumSize = new Vector2(40, 6), Visible = wert.Wert is not null };
        var grund = new StyleBoxFlat { BgColor = AppStil.F(_p, "card_hi") };
        grund.SetCornerRadiusAll(3);
        var voll = new StyleBoxFlat { BgColor = AppStil.F(_p, farbe) };
        voll.SetCornerRadiusAll(3);
        balken.AddThemeStyleboxOverride("background", grund);
        balken.AddThemeStyleboxOverride("fill", voll);
        return balken;
    }

    private Control Ast(string schluessel, AbdeckungAst ast, int ebene, Action<VBoxContainer> fuellen)
    {
        var farbe = Farbe(ast.Wert);
        var kopf = new TitelUndWert(220);
        kopf.AddChild(new LernText(ast.Titel, AppStil.Klein, true, AppStil.F(_p, "text")));
        kopf.AddChild(AppStil.Zeile(WertText(ast.Wert), AppStil.Klein, true, AppStil.F(_p, farbe)));
        var oben = FortschrittSeite.Stapel(4, kopf);
        if (ast.Hinweis is { } hinweis)
        {
            oben.AddChild(AppStil.Text(hinweis, AppStil.Klein, false, AppStil.F(_p, "accent")));
        }
        oben.AddChild(Balken(ast.Wert, farbe));
        var titel = FortschrittSeite.MitMarke(oben, AppStil.F(_p, farbe), 10);
        var kinder = new VBoxContainer();
        kinder.AddThemeConstantOverride("separation", 0);
        var klappe = new Klappe(_p, titel, kinder, ast.Titel, "card_alt", 0, karte: false);
        klappe.Geklappt += offen =>
        {
            if (offen)
            {
                _offen.Add(schluessel);
                if (kinder.GetChildCount() == 0)
                {
                    fuellen(kinder);
                }
            }
            else
            {
                _offen.Remove(schluessel);
                foreach (var k in kinder.GetChildren())
                {
                    k.QueueFree();
                }
            }
        };
        _klappen.Add(klappe);
        if (_offen.Contains(schluessel))
        {
            klappe.Offen = true;
        }
        return Einrueckung(klappe, ebene, 6);
    }

    private Control Blatt(AbdeckungBlatt blatt, Action ueben)
    {
        var farbe = Farbe(blatt.Wert);
        Control? unten = null;
        if (blatt.Wert.Wert is not null)
        {
            unten = FortschrittSeite.Stapel(4, Balken(blatt.Wert, farbe), AppStil.Text(blatt.AnzahlText, AppStil.Klein, false, AppStil.F(_p, "muted")));
        }
        var zeile = FortschrittSeite.UebenZeile(_p, blatt.Titel, unten ?? new Control(), farbe, "card", blatt.Wert.Wert is not null ? ueben : null, WertText(blatt.Wert));
        return Einrueckung(zeile, 2, 0);
    }
}
