using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn, GU 72): Pruefungstrainer wie Views/TrainerSeite der App. Art "Übung" mit <see cref="Uebung"/> (Core, schreibt
/// ueber Zustand.Schreiber); Art "Prüfung" ist <see cref="KlausurTeil"/> (Uebersicht und Pruefung im echten Format); eine laufende
/// Pruefung geht beim Zeigen vor. Unter dem Ergebnis steht der Hinweis "Übungsprüfung, keine offizielle IHK-Prüfung." Bausteine wie
/// die Probe <see cref="FragenLernen"/> und die Karteikarten (Pillen, Anzahlfeld, Rundknoepfe, Optionen).
/// </summary>
internal sealed partial class TrainerSeite : ScrollContainer, ISeiteGeladen
{
    private readonly Palette _p;
    private readonly VBoxContainer _liste;
    private readonly List<Action<Uebung>> _wartend = [];
    private readonly Godot.Timer _takt = new() { WaitTime = 1, OneShot = false };
    private readonly Func<string, Task> _themaUeben;
    private readonly Action _beimBeenden;
    private Uebung? _u;
    private Func<Task>? _nachher;
    private Lerninhalte? _inhalte;
    private KlausurTeil? _klausur;
    private bool _verworfen;

    private PillenReihe _art = null!, _bereich = null!, _status = null!;
    private VBoxContainer _uebungTeil = null!;
    private Control _sessionKarte = null!, _pruefungTeil = null!;
    private OptionButton _themen = null!;
    private readonly List<string?> _themenIds = [];
    private bool _themenSetzen;
    private Label _anzahl = null!, _pool = null!, _fortschritt = null!, _punkte = null!, _uhr = null!, _hinweisKurz = null!;
    private LernText _frage = null!, _erklaerung = null!;
    private OptionenListe _optionen = null!;
    private Button _starten = null!, _einreichen = null!, _abbrechen = null!;

    private readonly System.Diagnostics.Stopwatch _messuhr = System.Diagnostics.Stopwatch.StartNew();

    /// <param name="themaUeben">practice_topic ("Jetzt üben" unter "Nach Themen" der Pruefung).</param>
    public TrainerSeite(Palette p, Func<string, Task>? themaUeben = null)
    {
        _p = p;
        _themaUeben = themaUeben ?? (_ => Task.CompletedTask);
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        // wie FragenLernen (EE-W6 F6): die App legt die Leiste ueber den Inhalt, Godot daneben; rechts 10 nur bei sichtbarer Leiste
        var leiste = GetVScrollBar();
        void RandRechts() => rand.AddThemeConstantOverride("margin_right", leiste.Visible ? 10 : 16);
        leiste.VisibilityChanged += RandRechts;
        RandRechts();
        _liste = AppStil.Stapel(14);
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_liste);
        AddChild(rand);
        _liste.AddChild(AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, F("text_dim")));
        AddChild(_takt);
        _takt.Timeout += UhrZeigen;
        Geladen = LadenAsync();
        _beimBeenden = () => _klausur?.Verbergen();
        TreeExiting += () => _takt.Stop();
    }

    public Task Geladen { get; }

    /// <summary>Zeit vom Bauen der Seite bis die Vorbereitung steht (Messwert).</summary>
    public double? InhaltMs { get; private set; }

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>Phase 9 W2 der App: vor dem Verwerfen der Seite die Pruefung festhalten und abmelden; eine laufende Uebung endet.</summary>
    public void Abmelden()
    {
        _verworfen = true;
        _nachher = null;
        _takt.Stop();
        if (_u is { Laeuft: true } u)
        {
            u.Abbrechen();
        }
        _klausur?.Abmelden();
    }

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
            var uebung = await Task.Run(() => new Uebung(inhalte, Zustand.BuchLesen, Zustand.Schreiber, () => Zustand.NeuReihenfolge(gewicht, Quellen.Quiz)));
            var fertig = new TaskCompletionSource();
            Callable.From(() =>
            {
                try
                {
                    _u = uebung;
                    uebung.NachSpeichern += AbgleichDienst.NachDemLernen;     // L10: bald abgleichen (schedule)
                    Aufbauen(inhalte);
                    foreach (var schritt in _wartend)
                    {
                        schritt(uebung);
                    }
                    _wartend.Clear();
                    Vorbereitung();
                    if (_klausur is { Laeuft: true } && _art.Wert != TrainerTexte.Pruefung)
                    {
                        _art.Waehle(TrainerTexte.Pruefung);     // on_show: eine laufende Pruefung geht vor
                        ArtZeigen(TrainerTexte.Pruefung);
                    }
                    InhaltMs = _messuhr.Elapsed.TotalMilliseconds;
                }
                finally
                {
                    fertig.TrySetResult();
                }
            }).CallDeferred();
            await fertig.Task;
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private void Mit(Action<Uebung> schritt)
    {
        if (_u is { } u)
        {
            schritt(u);
        }
        else
        {
            _wartend.Add(schritt);
        }
    }

    /// <summary>on_show: laufende Pruefung geht vor; sonst ohne laufende Session den Pool neu rechnen.</summary>
    public void Gezeigt()
    {
        if (_klausur is not { } klausur)
        {
            return;
        }
        if (_art.Wert != TrainerTexte.Pruefung && klausur.Laeuft)
        {
            _art.Waehle(TrainerTexte.Pruefung);
            ArtZeigen(TrainerTexte.Pruefung);
            return;
        }
        if (_art.Wert == TrainerTexte.Pruefung)
        {
            klausur.Zeigen();
        }
        else if (_u is { Laeuft: false } u)
        {
            u.PoolNeu();
            Vorbereitung();
        }
    }

    /// <summary>practice: gezielte Runde (Jetzt wiederholen), Art "Übung".</summary>
    public void Ueben(IEnumerable<string> fragen, bool reihenfolgeBehalten = false, Func<Task>? nachher = null)
    {
        var liste = fragen.ToList();
        Mit(u =>
        {
            _nachher = null;
            var pruefung = _art.Wert != TrainerTexte.Uebung;
            if (pruefung && _klausur!.Laeuft)
            {
                _ = Dialoge.Zeigen(this, _p, PruefungTexte.LaeuftTitel, PruefungTexte.LaeuftText, [Dialoge.Ok]);
                return;
            }
            if (pruefung)
            {
                _art.Waehle(TrainerTexte.Uebung);
                ArtZeigen(TrainerTexte.Uebung);
            }
            if (u.Laeuft)
            {
                _takt.Stop();
                u.Abbrechen();
            }
            u.Ueben(liste, reihenfolgeBehalten);
            if (u.Laeuft)
            {
                _nachher = nachher;
                Begonnen();
            }
        });
    }

    /// <summary>Reiter „Prüfen“ der Pruefungsteile: Art „Prüfung“ zeigen und dort starten; laeuft danach nichts, zurueck zum Teil.</summary>
    internal void Pruefen(Func<KlausurTeil, Task> starten, Action? ohneStart = null) => Mit(u =>
    {
        if (_art.Wert != TrainerTexte.Pruefung)
        {
            _art.Waehle(TrainerTexte.Pruefung);
            ArtZeigen(TrainerTexte.Pruefung);
        }
        _klausur!.ZurPruefen = ohneStart;
        _ = StartenAsync();

        async Task StartenAsync()
        {
            await starten(_klausur!);
            if (ohneStart is not null && !_klausur!.Laeuft)
            {
                ohneStart();
            }
        }
    });

    /// <summary>Eingebettet in AP1/AP2 ohne die Pillen „Übung | Prüfung“ und ohne den Kasten „Test-Session“.</summary>
    internal void Eingebettet(bool ja) => Mit(_ =>
    {
        _art.Visible = !ja;
        _sessionKarte.Visible = !ja;
    });

    /// <summary>Laeuft gerade eine Runde (fuer "Jetzt üben": nur dann gibt es einen zweiten Teil)?</summary>
    public bool Laeuft => _u?.Laeuft ?? false;

    /// <summary>jump_to_question (Suche): Art "Übung", laufende Runde beenden, die Frage mit aufgedeckter Antwort und Erklaerung zeigen.</summary>
    public void Springen(string frage) => Mit(u =>
    {
        if (_art.Wert != TrainerTexte.Uebung && !_klausur!.Laeuft)
        {
            _art.Waehle(TrainerTexte.Uebung);
            ArtZeigen(TrainerTexte.Uebung);
        }
        var eintrag = _inhalte?.Quizfragen.FirstOrDefault(q => q.Frage == frage);
        if (eintrag is null)
        {
            return;
        }
        _nachher = null;
        _takt.Stop();
        u.Abbrechen();
        Zurueckgesetzt();
        _frage.Neu(eintrag.Frage ?? "");
        _optionen.Setzen(eintrag.Optionen);
        _optionen.Aufdecken(eintrag.Antwort);
        ErklaerungSetzen(eintrag.Text("exp") ?? "", "text_dim");
        _einreichen.Disabled = true;
    });

    private static PanelContainer KarteMit(Palette p, int abstand, params Control[] teile)
    {
        var s = AppStil.Stapel(abstand);
        foreach (var t in teile)
        {
            s.AddChild(t);
        }
        return AppStil.Karte(s, p);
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

    private void Aufbauen(Lerninhalte inhalte)
    {
        _inhalte = inhalte;
        foreach (var c in _liste.GetChildren())
        {
            c.QueueFree();
        }
        _art = new PillenReihe(_p, TrainerTexte.Arten, TrainerTexte.Uebung, ArtZeigen);
        _liste.AddChild(_art);

        _bereich = new PillenReihe(_p, Fachbereiche.Alle.Select(f => (f, Fachbereiche.Kurzname[f])).Prepend((KartenTexte.Alle, KartenTexte.Alle)),
            KartenTexte.Alle, f => Mit(u => { u.SetzeFachbereich(f); Vorbereitung(); }));
        _status = new PillenReihe(_p, KartenTexte.StatusReiter, FragenStatus.Alle, s => Mit(u => { u.SetzeStatus(s); Vorbereitung(); }));
        _themen = LernTeile.Themenliste(_p, KartenTexte.Thema, begrenzt: true);
        _themen.ItemSelected += i =>
        {
            if (!_themenSetzen && i >= 0)
            {
                var thema = _themenIds[(int)i] ?? KartenTexte.Alle;
                Mit(u => { u.SetzeThema(thema); Vorbereitung(); });
            }
        };
        var anzahlZeile = AppStil.Umbruch(0, 0);
        anzahlZeile.AddChild(Rand(AppStil.Zeile(TrainerTexte.Fragenanzahl, AppStil.Normal, false, F("text_dim")), 0, 0, 10, 8));
        anzahlZeile.AddChild(Rand(Stufenknopf("-", TrainerTexte.Weniger, -1), 0, 0, 0, 8));
        _anzahl = AppStil.Zeile("", AppStil.Normal, true, F("text"));
        _anzahl.HorizontalAlignment = HorizontalAlignment.Center;
        var anzahlFeld = new PanelContainer { CustomMinimumSize = new Vector2(58, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        anzahlFeld.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), Colors.Transparent, 0, 10, 8, 6));
        anzahlFeld.AddChild(_anzahl);
        anzahlZeile.AddChild(Rand(anzahlFeld, 6, 0, 6, 8));
        anzahlZeile.AddChild(Rand(Stufenknopf("+", TrainerTexte.Mehr, 1), 0, 0, 0, 8));
        _starten = AppStil.Knopf(TrainerTexte.Starten, true, _p);
        _starten.Pressed += Starten;
        anzahlZeile.AddChild(Rand(_starten, 8, 0, 8, 8));
        _pool = AppStil.Text("", AppStil.Normal, false, F("muted"));
        _sessionKarte = KarteMit(_p, 6,
            AppStil.Text(TrainerTexte.SessionTitel, AppStil.Mittel, true, F("text")),
            AppStil.Text(TrainerTexte.Katalog(inhalte.Quizfragen.Count), AppStil.Klein, false, F("muted")),
            LernTeile.Beschriftung(KartenTexte.Fachbereich, _p), _bereich,
            LernTeile.Beschriftung(KartenTexte.Status, _p), _status,
            LernTeile.Beschriftung(KartenTexte.Thema, _p), LernTeile.Begrenzt(_themen),
            Rand(anzahlZeile, 0, 8, 0, 0), _pool);
        _uebungTeil = AppStil.Stapel(14);
        _uebungTeil.AddChild(_sessionKarte);

        var kopf = new HBoxContainer();
        _fortschritt = AppStil.Text(TrainerTexte.FortschrittLeer, AppStil.Normal, true, F("text_dim"));
        _fortschritt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _punkte = AppStil.Zeile("", AppStil.Klein, false, F("muted"));
        _uhr = AppStil.Zeile(TrainerTexte.UhrLeer, AppStil.Normal, true, F("accent"));
        kopf.AddChild(_fortschritt);
        kopf.AddChild(_punkte);
        kopf.AddChild(new Control { CustomMinimumSize = new Vector2(16 - 4, 0) });
        kopf.AddChild(_uhr);
        _uebungTeil.AddChild(AppStil.Karte(kopf, _p));

        // Fix A 0.14.2 der App: LernText wie bei den Karteikarten, sehr lange Woerter bleiben ganz
        _frage = new LernText(TrainerTexte.StartHinweis, AppStil.Gross, true, F("text_soft"));
        _optionen = new OptionenListe(_p);
        // Phase 11 W2 der App: die Erklaerung nach dem Einreichen liest der Screenreader vor
        _erklaerung = new LernText("", AppStil.Normal, false, F("text_dim"))
        {
            AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite,
        };
        _hinweisKurz = AppStil.Text(TrainerTexte.HinweisKurz, AppStil.Klein, false, F("muted"));
        _hinweisKurz.Visible = false;
        _uebungTeil.AddChild(KarteMit(_p, 10, AppStil.Text(TrainerTexte.AufgabeTitel, AppStil.Mittel, true, F("text")), _frage, _hinweisKurz, _optionen, _erklaerung));

        _einreichen = AppStil.Knopf(TrainerTexte.Einreichen, true, _p);
        _einreichen.Disabled = true;
        _einreichen.Pressed += Einreichen;
        _abbrechen = AppStil.Knopf(TrainerTexte.Abbrechen, false, _p);
        _abbrechen.Disabled = true;
        _abbrechen.Pressed += () => _ = AbbrechenAsync();
        var knoepfe = AppStil.Umbruch();
        knoepfe.AddChild(_einreichen);
        knoepfe.AddChild(_abbrechen);
        _uebungTeil.AddChild(Rand(knoepfe, 0, 0, 0, 8));
        _liste.AddChild(_uebungTeil);

        if (_verworfen)
        {
            return;
        }
        _klausur = new KlausurTeil(_p, this);
        Zustand.BeimBeenden += _beimBeenden;
        TreeExiting += () => Zustand.BeimBeenden -= _beimBeenden;
        _pruefungTeil = _klausur.Teil;
        _pruefungTeil.Visible = false;
        _liste.AddChild(_pruefungTeil);
    }

    private Button Stufenknopf(string zeichen, string name, int schritte)
    {
        var knopf = AppStil.Rundknopf(zeichen, name, _p);
        knopf.TooltipText = name;
        knopf.Pressed += () => Mit(u =>
        {
            u.AnzahlAendern(schritte);
            _anzahl.Text = u.Anzahl.ToString(System.Globalization.CultureInfo.InvariantCulture);
        });
        return knopf;
    }

    /// <summary>_on_mode: zur Pruefung laufende Uebung beenden (ohne Ergebnis), zurueck Pruefung verbergen.</summary>
    private void ArtZeigen(string art)
    {
        if (art == TrainerTexte.Pruefung)
        {
            if (_u is { Laeuft: true } u)
            {
                _nachher = null;
                _takt.Stop();
                u.Abbrechen();
                Zurueckgesetzt();
            }
            _uebungTeil.Visible = false;
            _pruefungTeil.Visible = true;
            _klausur!.Zeigen();
        }
        else
        {
            _klausur!.Verbergen();
            _pruefungTeil.Visible = false;
            _uebungTeil.Visible = true;
        }
        ScrollVertical = 0;      // to_top
    }

    /// <summary>Nur fuer Proben und Tests.</summary>
    internal KlausurTeil? Klausur => _klausur;

    /// <summary>Nur fuer Proben: Umschalter "Übung"/"Prüfung" wie ein Klick.</summary>
    internal void ArtWaehlen(string art) => Mit(_ =>
    {
        if (_art.Wert != art)
        {
            _art.Waehle(art);
            ArtZeigen(art);
        }
    });

    /// <summary>Filter, Pool und Fragenanzahl zeigen (_update_pool).</summary>
    private void Vorbereitung()
    {
        if (_u is not { } u)
        {
            return;
        }
        _bereich.Waehle(u.Fachbereich);
        _status.Waehle(u.Status);
        _themenSetzen = true;
        var themen = u.Themen;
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
        _themen.Selected = Math.Max(0, _themenIds.IndexOf(u.Thema == KartenTexte.Alle ? null : u.Thema));
        _themenSetzen = false;
        _anzahl.Text = u.Anzahl.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _pool.Text = u.PoolText;
    }

    private void Starten()
    {
        _nachher = null;
        if (_u is not { } u)
        {
            return;
        }
        if (u.Starten() is { } hinweis)
        {
            _ = Dialoge.Zeigen(this, _p, KartenTexte.HinweisTitel, hinweis, [Dialoge.Ok]);
            return;
        }
        Begonnen();
    }

    private void Begonnen()
    {
        _starten.Disabled = true;
        _abbrechen.Disabled = false;
        _hinweisKurz.Visible = false;
        _takt.Start();
        UhrZeigen();
        FrageZeigen();
    }

    private void UhrZeigen()
    {
        if (_u is { } u)
        {
            _uhr.Text = u.Uhr;
        }
    }

    private void ErklaerungSetzen(string text, string farbe)
    {
        _erklaerung.Neu(text);
        _erklaerung.AddThemeColorOverride("font_color", F(farbe));
    }

    private void FrageZeigen()
    {
        if (_u is not { Frage: not null } u)
        {
            return;
        }
        _frage.Neu(u.FrageText);
        ErklaerungSetzen("", "text_dim");
        _optionen.Setzen(u.Optionen);
        _fortschritt.Text = u.Fortschritt;
        _punkte.Text = u.RichtigText;
        _einreichen.Text = TrainerTexte.Einreichen;
        _einreichen.Disabled = false;
    }

    private void Einreichen()
    {
        if (_u is not { Laeuft: true } u)
        {
            return;
        }
        if (u.Beantwortet)
        {
            if (u.Weiter() is { } ergebnis)
            {
                Beendet(ergebnis);
            }
            else
            {
                FrageZeigen();
            }
            return;
        }
        var richtigeAntwort = u.Frage?.Antwort;
        if (u.Einreichen(_optionen.Gewaehlt) is not { } antwort)
        {
            return;
        }
        if (antwort.Warnung is { } warnung)
        {
            _ = Dialoge.Zeigen(this, _p, KartenTexte.HinweisTitel, warnung, [Dialoge.Ok]);
            return;
        }
        _optionen.Aufdecken(richtigeAntwort);
        ErklaerungSetzen(antwort.Erklaerung, antwort.Richtig ? "green" : "text_dim");
        _punkte.Text = u.RichtigText;
        _einreichen.Text = antwort.Knopf;
    }

    private void Beendet(UebungErgebnis ergebnis)
    {
        _takt.Stop();
        _optionen.Setzen([]);
        ErklaerungSetzen("", "text_dim");
        Zurueckgesetzt();
        _frage.Neu(ergebnis.Text);
        _hinweisKurz.Visible = true;
        if (_nachher is { } nachher)
        {
            _nachher = null;
            GetTree().CreateTimer(0.3).Timeout += () => _ = nachher();
        }
    }

    private async Task AbbrechenAsync()
    {
        if (_u is not { Laeuft: true } u)
        {
            return;
        }
        if (await Dialoge.Zeigen(this, _p, TrainerTexte.Abbrechen, TrainerTexte.AbbrechenFrage, [TrainerTexte.Ja, TrainerTexte.Nein]) != 0 || !u.Laeuft)
        {
            return;
        }
        _nachher = null;
        _takt.Stop();
        u.Abbrechen();
        Zurueckgesetzt();
        _frage.Neu(TrainerTexte.Abgebrochen);
        _optionen.Setzen([]);
        ErklaerungSetzen("", "text_dim");
    }

    /// <summary>
    /// Nur fuer Proben (wie Probe der App): 0 = Frage mit Antworten und Erklaerung (laengste Frage des Katalogs), 1 = Ergebnis mit
    /// Hinweis, -1 = zurueck. Speichert nichts.
    /// </summary>
    internal void Probe(int art) => Mit(u =>
    {
        if (u.Laeuft || _inhalte is not { } inhalte)
        {
            return;
        }
        _optionen.Setzen([]);
        ErklaerungSetzen("", "text_dim");
        _hinweisKurz.Visible = false;
        if (art < 0)
        {
            _frage.Neu(TrainerTexte.StartHinweis);
            _punkte.Text = "";
            _fortschritt.Text = TrainerTexte.FortschrittLeer;
            return;
        }
        if (art == 0)
        {
            var frage = inhalte.Quizfragen.MaxBy(q => (q.Frage ?? "").Length + q.Optionen.Sum(o => o.Length))!;
            _frage.Neu(Beschriftungen.Einsetzen(TrainerTexte.FrageNummer, 50, frage.Frage!));
            _optionen.Setzen(frage.Optionen);
            _optionen.Aufdecken(frage.Antwort);
            ErklaerungSetzen(Beschriftungen.Einsetzen(TrainerTexte.ErklaerungFalsch, frage.Antwort!) + frage.Text("exp"), "text_dim");
            _fortschritt.Text = Beschriftungen.Einsetzen(TrainerTexte.Fortschritt, 50, 50);
            _punkte.Text = Beschriftungen.Einsetzen(TrainerTexte.Richtig, 49);
            return;
        }
        var prozent = Trainer.Prozent(49, 50);
        _frage.Neu(new UebungErgebnis(49, 50, prozent, Trainer.Note(prozent), 3599, false).Text);
        _hinweisKurz.Visible = true;
    });

    // _reset_controls
    private void Zurueckgesetzt()
    {
        _starten.Disabled = false;
        _abbrechen.Disabled = true;
        _einreichen.Disabled = true;
        _einreichen.Text = TrainerTexte.Einreichen;
        _fortschritt.Text = TrainerTexte.FortschrittLeer;
        _uhr.Text = TrainerTexte.UhrLeer;
        Vorbereitung();
    }
}
