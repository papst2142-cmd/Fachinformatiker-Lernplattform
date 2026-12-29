using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Lernplattform.Views;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>Wohin die Knoepfe der Pruefungsteile fuehren (Seitenwahl), wie PruefungsteilWege der App.</summary>
internal sealed record PruefungsteilWege(
    Action<string, IReadOnlyList<string>> FragenUeben,
    Action<string, string, IReadOnlyList<Lerninhalt>> SzenarienUeben,
    Action<string, EchtSatz?> EchtStarten,
    Action<string, string?> Oeffnen,
    Action AmStueckStarten,
    Action<string, Uebungsaufgabe> UebungStarten,
    Action<string, IReadOnlyList<Uebungsaufgabe>> ProbeStarten);

/// <summary>
/// U3 (GU 72): Seiten AP1 und AP2 wie Views/PruefungsteilSeite der App: oben die Segment-Leiste AP1 | AP2, darunter die Pillen
/// Üben | Prüfen; AP1 mit Üben (Prüfungsfragen, Szenarien, einzelne Aufgabe, Dein Stand) und Prüfen (Prüfung im echten Format,
/// Probeklausur), AP2 je Bereich eine Karte (Üben- bzw. Prüfen-Zeilen), oben im Prüfen-Reiter „Ganze AP2 am Stück“ und unten der
/// Hinweis Projekt. Unteransichten (Satz wählen, Aufgabe wählen, einzelne Aufgabe, Übungsaufgaben) mit der Zeile „← Zurück · …“.
/// Daten wie die App aus <see cref="PruefungsteilDaten"/>. Breit (ab <see cref="BreitAb"/>) wie das PC-Bild, schmal wie das Handy-Bild.
/// </summary>
internal sealed partial class PruefungsteilSeite : ScrollContainer, ISeiteGeladen
{
    public const float BreitAb = 600;

    public static readonly IReadOnlyList<string> Bereiche = [Pruefungsteile.B1, Pruefungsteile.B2, Pruefungsteile.Wiso];

    private readonly Palette _p;
    private readonly string _seite;
    private readonly PruefungsteilWege _wege;
    private readonly VBoxContainer _inhalt = AppStil.Stapel(12);
    private readonly Dictionary<string, Control> _bereichKarten = new(StringComparer.Ordinal);
    private PruefungsteilDaten.Daten? _daten;
    private bool? _breit;
    private string _reiter = Pruefungsteile.Ueben;
    private Func<IEnumerable<Control>>? _unter;
    private string _teil;
    private string? _sprung;

    public PruefungsteilSeite(Palette p, string seite, PruefungsteilWege wege)
    {
        _p = p;
        _seite = seite;
        _teil = seite == Pruefungsteile.Teil1 ? seite : Pruefungsteile.B1;
        _wege = wege;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_left", 16);
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_right", 16);
        rand.AddThemeConstantOverride("margin_bottom", 24);
        var leiste = GetVScrollBar();
        void RandRechts() => rand.AddThemeConstantOverride("margin_right", leiste.Visible ? 10 : 16);
        leiste.VisibilityChanged += RandRechts;
        RandRechts();
        _inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_inhalt);
        AddChild(rand);
        _inhalt.AddChild(AppStil.Text(FarbenTexte.Laden, AppStil.Normal, false, F("text_dim")));
        Resized += () =>
        {
            var breit = Size.X >= BreitAb;
            if (breit != _breit)
            {
                _breit = breit;
                Callable.From(Malen).CallDeferred();
            }
        };
        Geladen = LadenAsync();
    }

    /// <summary>Daten der Sicht stehen, Seite ist gemalt.</summary>
    public Task Geladen { get; }

    public string Kennung => _seite;

    public string Reiter => _reiter;

    private Color F(string n) => AppStil.F(_p, n);

    private async Task LadenAsync()
    {
        var daten = await PruefungsteilDaten.Fuer(Zustand.Sicht, Zustand.Inhalte);
        var fertig = new TaskCompletionSource();
        Callable.From(() =>
        {
            _daten = daten;
            Malen();
            fertig.TrySetResult();
        }).CallDeferred();
        await fertig.Task;
    }

    /// <summary>Beim erneuten Zeigen: Stand neu lesen, zurueck zu den Karten; <paramref name="bereich"/>: zu dieser Bereich-Karte rollen.</summary>
    public void Gezeigt(string? reiter = null, string? bereich = null)
    {
        if (reiter is not null)
        {
            _reiter = reiter;
        }
        _unter = null;
        _sprung = bereich;
        Malen();
    }

    private bool Breit => _breit ?? true;

    /// <summary>Zeile „← Zurück · …“ der offenen Unteransicht (null = Karten).</summary>
    public Control? Zurueck { get; private set; }

    private void Malen()
    {
        if (_daten is not { } d)
        {
            return;
        }
        foreach (var c in _inhalt.GetChildren())
        {
            _inhalt.RemoveChild(c);
            c.QueueFree();
        }
        _bereichKarten.Clear();
        Zurueck = null;
        _inhalt.AddChild(new SegmentLeiste(_p, _seite, Gewichte(d.Fachrichtung), Breit, ziel => _wege.Oeffnen(ziel, null)));
        _inhalt.AddChild(ReiterLeiste(_p, _reiter, w =>
        {
            _reiter = w;
            _unter = null;
            Callable.From(Malen).CallDeferred();
        }));
        if (_unter is { } unter)
        {
            foreach (var teil in unter())
            {
                _inhalt.AddChild(teil);
            }
        }
        else if (_seite == Pruefungsteile.Teil1)
        {
            if (_reiter == Pruefungsteile.Ueben)
            {
                UebenKarten(d);
            }
            else
            {
                PruefenKarten(d);
            }
        }
        else
        {
            Ap2Karten(d);
        }
        ScrollVertical = 0;
        if (_sprung is { } sprung && _bereichKarten.TryGetValue(sprung, out var karte))
        {
            _sprung = null;
            _ = ZurKarteAsync(karte);
        }
    }

    /// <summary>
    /// A 1.68.2 (Bild alt|neu, Seite "wiso" am Handy stand oben statt bei der WiSo-Karte): ein einzelnes CallDeferred kam vor dem
    /// Anordnen der verschachtelten Container (jede Ebene ordnet ihre Kinder erst in einem eigenen, spaeter eingereihten Aufruf), die
    /// Karte hatte noch Lage 0 und EnsureControlVisible rollte nicht. Darum erst nach dem naechsten Bild (alle Container angeordnet).
    /// </summary>
    private async Task ZurKarteAsync(Control karte)
    {
        if (!IsInsideTree())
        {
            await ToSignal(this, Node.SignalName.TreeEntered);   // Gezeigt kann vor dem Einhaengen kommen (Probe, Seitenwechsel)
        }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(this) && IsInstanceValid(karte) && karte.IsInsideTree())
        {
            EnsureControlVisible(karte);
        }
    }

    internal static (int Ap1, int Ap2) Gewichte(Fachrichtung fr) => (fr.Bereich("ap1").Gewicht, Fachrichtung.Teil2.Sum(r => fr.Bereich(r).Gewicht));

    internal static PillenReihe ReiterLeiste(Palette p, string reiter, Action<string> waehlen) =>
        new(p, [(Pruefungsteile.Ueben, Pruefungsteile.Ueben), (Pruefungsteile.Pruefen, Pruefungsteile.Pruefen)], reiter, waehlen);

    // -- AP2 ------------------------------------------------------------------------------------------------

    private void Ap2Karten(PruefungsteilDaten.Daten d)
    {
        var fr = d.Fachrichtung;
        if (_reiter == Pruefungsteile.Pruefen && d.Saetze[Pruefungsteile.B1].Count > 0)
        {
            AmStueckKarte(fr);
        }
        foreach (var b in Bereiche)
        {
            var titel = Beschriftungen.Einsetzen(Pruefungsteile.KarteBereich, Pruefungsteile.BereichKurz(b), fr.Bereich(b).Gewicht);
            var panel = AppStil.Stapel(8);
            panel.AddChild(Lern(Pruefungsteile.Deckblattname(fr, b), AppStil.Mittel, true, "text"));
            foreach (var zeile in _reiter == Pruefungsteile.Ueben ? UebenZeilen(d, b, mitStand: true) : PruefenZeilen(d, b))
            {
                panel.AddChild(zeile);
            }
            var karte = LernTeile.KopfKarte(_p, titel, null, panel, "pink");
            _bereichKarten[b] = karte;
            _inhalt.AddChild(karte);
        }
        var projekt = fr.Bereich("projekt");
        _inhalt.AddChild(LernTeile.KopfKarte(_p, Beschriftungen.Einsetzen(Pruefungsteile.KarteBereich, Pruefungsteile.Projekt, projekt.Gewicht), null,
            Lern(Pruefungsteile.ProjektName, AppStil.Mittel, true, "text"), "green"));
    }

    private void AmStueckKarte(Fachrichtung fr)
    {
        var teile = EchtAmStueck.Teile.Select(t => fr.Bereich(t)).ToList();
        var minuten = teile.Sum(b => b.Minuten);
        var am = AppStil.Stapel(8);
        am.AddChild(Lern(EchtTexte.AmStueckText, AppStil.Mittel, true, "text"));
        for (var i = 0; i < teile.Count; i++)
        {
            var name = EchtAmStueck.Teile[i] == EchtAmStueck.Wiso ? EchtTexte.AmStueckWisoName : Pruefungsteile.Deckblattname(fr, EchtAmStueck.Teile[i]);
            am.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.AmStueckTeil, i + 1, name, teile[i].Minuten), AppStil.Klein, false, "text_soft"));
        }
        var stunden = (minuten / 60.0).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        am.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.AmStueckHinweis, stunden), AppStil.Klein, false, "muted"));
        var los = Knopf(Pruefungsteile.Starten, true, () => _wege.AmStueckStarten(), EchtTexte.AmStueckKnopf);
        los.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        am.AddChild(los);
        var karte = LernTeile.KopfKarte(_p, Beschriftungen.Einsetzen(EchtTexte.AmStueckTitel, teile.Sum(b => b.Gewicht)), null, am, "pink");
        _bereichKarten[EchtAmStueck.Schluessel] = karte;
        _inhalt.AddChild(karte);
    }

    private List<Control> UebenZeilen(PruefungsteilDaten.Daten d, string t, bool mitStand)
    {
        var teil = d.Teile[t];
        var name = Pruefungsteile.BereichKurz(t);
        var zeilen = new List<Control>();
        var fragen = Knopf(Pruefungsteile.Ueben, true, () => _wege.FragenUeben(t, teil.Fragen), Pruefungsteile.Pruefungsfragen + " " + name);
        fragen.Disabled = teil.Fragen.Count == 0;
        zeilen.Add(UebenZeile(Pruefungsteile.Pruefungsfragen,
            teil.Fragen.Count > 0 ? Beschriftungen.Einsetzen(Pruefungsteile.FragenAngabe, teil.Fragen.Count) : Pruefungsteile.KeineFragen, fragen));
        var uebungen = d.Uebungen.GetValueOrDefault(t) ?? [];
        if (UebungNeu(d, t))
        {
            var neu = Knopf(Pruefungsteile.Ueben, true, () => Unter(t, () => UebungListe(d, t)), Pruefungsteile.Szenarien + " " + name);
            zeilen.Add(UebenZeile(Pruefungsteile.Szenarien, Beschriftungen.Einsetzen(EchtTexte.UebungAngabe, uebungen.Count, name), neu));
        }
        else if (teil.Szenarien.Count > 0)
        {
            var szenarien = Knopf(Pruefungsteile.Ueben, true, () => _wege.SzenarienUeben(t, teil.SzenarienQuelle, teil.Szenarien), Pruefungsteile.Szenarien + " " + name);
            zeilen.Add(UebenZeile(Pruefungsteile.Szenarien, Beschriftungen.Einsetzen(Pruefungsteile.SzenarienAngabe, teil.Szenarien.Count), szenarien));
        }
        if (d.Saetze[t].Count > 0)
        {
            var waehlen = Knopf(Pruefungsteile.AufgabeWaehlen, false, () => Unter(t, () => SatzListe(d, einzeln: true)), name);
            zeilen.Add(UebenZeile(Pruefungsteile.Einzelaufgabe, Pruefungsteile.EinzelaufgabeAngabe, waehlen));
        }
        if (mitStand)
        {
            zeilen.Add(Lern(UebungNeu(d, t) ? StandZeileNeu(d, t) : StandZeile(d.Teile[t]), AppStil.Klein, false, "muted"));
        }
        return zeilen;
    }

    internal static bool UebungNeu(PruefungsteilDaten.Daten d, string t) =>
        Uebung2026.Sichtbar((d.Uebungen.GetValueOrDefault(t) ?? []).Count, d.Teile[t].Szenarien.Count, Zustand.UebungProbe is not null);

    private static HashSet<long> AlteStellen(PruefungsteilDaten.Daten d, string t) =>
        [.. d.Teile[t].Szenarien.Select(e => (long)(e.Nummer - 1)), .. (d.Uebungen.GetValueOrDefault(t) ?? []).Select(u => Uebung2026.Stelle(u, d.Ap2Bisher)).OfType<long>()];

    private static bool AlteAp1(string t) => t is Pruefungsteile.Teil1 or Pruefungsteile.Wiso;

    private static string StandZeileNeu(PruefungsteilDaten.Daten d, string t)
    {
        var teil = d.Teile[t];
        var fragen = TeilUeben.Stand(teil, Zustand.BuchLesen());
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(Zustand.Lernstand));
        var alt = Uebung2026.AlteForm(Zustand.Lernstand, AlteStellen(d, t), AlteAp1(t)).Count;
        var stand = Uebung2026.Stand(d.Uebungen[t], letzte, alt);
        return Beschriftungen.Einsetzen(EchtTexte.StandFragenNeu, fragen.Fragen, fragen.Bearbeitet, Beschriftungen.Einsetzen(EchtTexte.ProzentWert, fragen.Richtig))
            + Beschriftungen.Einsetzen(EchtTexte.StandUebung, stand.Bearbeitet, stand.Alle)
            + (stand.Bearbeitet > 0 ? Beschriftungen.Einsetzen(EchtTexte.StandUebungProzent, Beschriftungen.Einsetzen(EchtTexte.ProzentWert, stand.Prozent)) : "")
            + (stand.AlteForm > 0 ? Beschriftungen.Einsetzen(EchtTexte.StandAlteForm, stand.AlteForm) : "");
    }

    private IEnumerable<Control> UebungListe(PruefungsteilDaten.Daten d, string t)
    {
        yield return ZurueckZu(Pruefungsteile.Szenarien, ZuDenKarten);
        var aufgaben = d.Uebungen.GetValueOrDefault(t) ?? [];
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(Zustand.Lernstand));
        var alt = Uebung2026.AlteForm(Zustand.Lernstand, AlteStellen(d, t), AlteAp1(t));
        var liste = AppStil.Stapel(8);
        var n = 0;
        foreach (var gruppe in aufgaben.GroupBy(a => a.Thema, StringComparer.Ordinal))
        {
            liste.AddChild(Lern(gruppe.Key, AppStil.Klein, true, "accent"));
            foreach (var aufgabe in gruppe)
            {
                n++;
                var stand = letzte.TryGetValue(aufgabe.Kennung, out var e)
                    ? Beschriftungen.Einsetzen(EchtTexte.UebungZuletzt, e.Erreicht, e.Hoechst, Beschriftungen.Einsetzen(EchtTexte.ProzentWert, Uebung2026.Prozent(e.Erreicht, e.Hoechst)), Uebung2026.Tag(e.Zeit))
                    : EchtTexte.UebungOffen;
                if (Uebung2026.Stelle(aufgabe, d.Ap2Bisher) is { } stelle && alt.FirstOrDefault(a => a.Stelle == stelle) is { } frueher)
                {
                    stand += Beschriftungen.Einsetzen(EchtTexte.UebungAlteFormAm, Uebung2026.Tag(frueher.Zeit));
                }
                var kopf = Beschriftungen.Einsetzen(Pruefungsteile.AufgabeZeile, n, aufgabe.Aufgabe.Punkte);
                var gewaehlt = aufgabe;
                liste.AddChild(UebenZeile(kopf, aufgabe.Aufgabe.Titel + "\n" + stand, Knopf(Pruefungsteile.Ueben, true, () => _wege.UebungStarten(t, gewaehlt), kopf)));
            }
        }
        yield return LernTeile.KopfKarte(_p, EchtTexte.UebungWaehlen, Beschriftungen.Einsetzen(EchtTexte.UebungWaehlenUnter, aufgaben.Count), liste, "pink");
        if (alt.Count > 0)
        {
            var verlauf = AppStil.Stapel(4);
            foreach (var eintrag in alt.Take(3))
            {
                var wie = eintrag.Richtig switch
                {
                    true => EchtTexte.AlteFormRichtig,
                    false => EchtTexte.AlteFormFalsch,
                    null => EchtTexte.AlteFormAngesehen,
                };
                var z = AppStil.Stapel(1);
                z.AddChild(Lern(Uebung2026.Tag(eintrag.Zeit) + "  ·  " + wie, AppStil.Klein, false, "muted"));
                z.AddChild(Lern(eintrag.Titel, AppStil.Klein, true, "text_dim"));
                var m = new MarginContainer();
                m.AddThemeConstantOverride("margin_bottom", 6);
                m.AddChild(z);
                verlauf.AddChild(m);
            }
            verlauf.AddChild(Lern(EchtTexte.UebungAlteFormHinweis, AppStil.Klein, false, "muted"));
            var unter = alt.Count == 1 ? EchtTexte.AlteFormUnterEins : Beschriftungen.Einsetzen(EchtTexte.AlteFormUnter, alt.Count, Math.Min(3, alt.Count));
            yield return LernTeile.KopfKarte(_p, EchtTexte.AlteFormTitel, unter, verlauf, "yellow");
        }
    }

    /// <summary>„Zurück zur Liste“ einer Übungsaufgabe: Reiter Üben, Liste der Übungsaufgaben des Teils.</summary>
    internal void UebungListeZeigen(string teil)
    {
        if (_daten is { } d)
        {
            _reiter = Pruefungsteile.Ueben;
            Unter(teil, () => UebungListe(d, teil));
        }
    }

    private static string StandZeile(TeilInhalte teil)
    {
        var stand = TeilUeben.Stand(teil, Zustand.BuchLesen());
        return Beschriftungen.Einsetzen(Pruefungsteile.Stand, stand.Fragen, stand.Bearbeitet, stand.Richtig)
            + (stand.Szenarien > 0 ? Beschriftungen.Einsetzen(Pruefungsteile.StandSzenarien, stand.SzenarienBearbeitet, stand.Szenarien) : "");
    }

    private List<Control> PruefenZeilen(PruefungsteilDaten.Daten d, string t)
    {
        var zeilen = new List<Control>();
        var bereich = d.Fachrichtung.Bereich(t);
        var name = Pruefungsteile.BereichKurz(t);
        if (t == Pruefungsteile.Wiso)
        {
            var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.EchtStarten(t, null), Pruefungsteile.WisoZeile + " " + name);
            starten.Disabled = Zustand.WisoSaetze.Count == 0;
            zeilen.Add(UebenZeile(Pruefungsteile.WisoZeile,
                Beschriftungen.Einsetzen(Pruefungsteile.WisoAngabe, Core.Pruefung.Wiso2026.WisoLader.Minuten, Core.Pruefung.Wiso2026.WisoLader.Aufgaben), starten));
        }
        var saetze = d.Saetze[t];
        if (saetze.Count > 0)
        {
            var bearbeitet = PruefungsteilDaten.Bearbeitet(d.Fachrichtung, t, Gesamtstand.Verlauf(Zustand.Lernstand));
            var naechster = Knopf(Pruefungsteile.NaechsterSatz, true, () => _wege.EchtStarten(t, null), name);
            var waehlen = Knopf(Pruefungsteile.SatzWaehlen, false, () => Unter(t, () => SatzListe(d, einzeln: false)), name);
            var text = ZeilenText(Pruefungsteile.PruefungZeile, Beschriftungen.Einsetzen(Pruefungsteile.PruefungAngabe, bereich.Minuten,
                saetze.Count, saetze.Count(s => bearbeitet.Contains(s.Kennung))));
            zeilen.Add(Breit ? Zeile(text, [naechster, waehlen]) : Untereinander(text, [naechster, waehlen]));
        }
        if (t != Pruefungsteile.Wiso)
        {
            var pool = ProbePool(d, t);
            var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.ProbeStarten(t, pool), Pruefungsteile.ProbeklausurZeile + " " + name);
            starten.Disabled = !Probe2026.Startbar(pool);
            zeilen.Add(UebenZeile(Pruefungsteile.ProbeklausurZeile, ProbeAngabe(pool, bereich.Minuten), starten));
        }
        return zeilen;
    }

    internal static IReadOnlyList<Uebungsaufgabe> ProbePool(PruefungsteilDaten.Daten d, string t) =>
        Probe2026.Pool(d.Uebungen.GetValueOrDefault(t) ?? [], d.Teile[t].Szenarien.Count, Zustand.UebungProbe is not null);

    // -- Bausteine ----------------------------------------------------------------------------------------

    private LernText Lern(string text, int groesse, bool fett, string farbe) => new(text, groesse, fett, F(farbe));

    private static VBoxContainer Untereinander(Control text, Button[] knoepfe)
    {
        var panel = AppStil.Stapel(10);
        panel.AddChild(text);
        if (knoepfe.Length > 0)
        {
            panel.AddChild(Knopfreihe(knoepfe, 0, 8));   // Knopf der App hat Rand 0,0,8,8 (nur in der Zeile ersetzt durch 8,0,0,0)
        }
        return panel;
    }

    private static HFlowContainer Knopfreihe(Button[] knoepfe, int links, int rechtsUnten = 0)
    {
        var reihe = AppStil.Umbruch(0, 0);
        foreach (var k in knoepfe)
        {
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_left", links);
            m.AddThemeConstantOverride("margin_right", rechtsUnten);
            m.AddThemeConstantOverride("margin_bottom", rechtsUnten);
            m.AddChild(k);
            reihe.AddChild(m);
        }
        return reihe;
    }

    /// <summary>Zeile wie im PC-Bild: Flaeche card_alt mit Rand (Ecken 12, innen 14/10), links Text, rechts die Knoepfe (sonst darunter).</summary>
    private PanelContainer Zeile(Control text, Button[] knoepfe)
    {
        Control inhalt = text;
        if (knoepfe.Length > 0)
        {
            var neben = new NebenOderUnter(220, 14);
            neben.AddChild(text);
            neben.AddChild(Knopfreihe(knoepfe, 8));
            inhalt = neben;
        }
        var k = new PanelContainer();
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 14, 10));
        k.AddChild(inhalt);
        return k;
    }

    private Button Knopf(string text, bool betont, Action klick, string? zusatz = null)
    {
        var knopf = LernTeile.Knopf(text, betont, _p);
        knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        knopf.AccessibilityName = zusatz is null ? text : text + " " + zusatz;
        knopf.Pressed += klick;
        return knopf;
    }

    private VBoxContainer ZeilenText(string name, string angabe)
    {
        var s = AppStil.Stapel(2);
        s.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        s.AddChild(Lern(name, AppStil.Mittel, true, "text"));
        s.AddChild(Lern(angabe, AppStil.Klein, false, "muted"));
        return s;
    }

    private Control UebenZeile(string name, string angabe, Button knopf) =>
        Breit ? Zeile(ZeilenText(name, angabe), [knopf]) : Untereinander(ZeilenText(name, angabe), [knopf]);

    // -- AP1 ------------------------------------------------------------------------------------------------

    private void UebenKarten(PruefungsteilDaten.Daten d)
    {
        var zeilen = AppStil.Stapel(8);
        foreach (var zeile in UebenZeilen(d, _seite, mitStand: false))
        {
            zeilen.AddChild(zeile);
        }
        _inhalt.AddChild(LernTeile.KopfKarte(_p, Pruefungsteile.UebenTitel, null, zeilen, "green"));
        _inhalt.AddChild(LernTeile.KopfKarte(_p, Pruefungsteile.StandTitel, null,
            Lern(UebungNeu(d, _seite) ? StandZeileNeu(d, _seite) : StandZeile(d.Teile[_seite]), AppStil.Klein, false, "text_soft"), "yellow"));
    }

    private void PruefenKarten(PruefungsteilDaten.Daten d)
    {
        var rolle = Pruefungsteile.Rolle(_seite);
        var bereich = d.Fachrichtung.Bereich(rolle);
        var saetze = d.Saetze[_seite];
        if (saetze.Count > 0)
        {
            var bearbeitet = PruefungsteilDaten.Bearbeitet(d.Fachrichtung, _seite, Gesamtstand.Verlauf(Zustand.Lernstand));
            var naechster = Knopf(Pruefungsteile.NaechsterSatz, true, () => _wege.EchtStarten(_seite, null));
            var waehlen = Knopf(Pruefungsteile.SatzWaehlen, false, () => Unter(_seite, () => SatzListe(d, einzeln: false)));
            _inhalt.AddChild(PruefKarte(Pruefungsteile.PruefungKarte, "pink", Beschriftungen.Einsetzen(Pruefungsteile.PruefungAngabeAp1,
                bereich.Minuten, saetze.Count, saetze.Count(s => bearbeitet.Contains(s.Kennung))), naechster, waehlen));
        }
        var pool = ProbePool(d, _seite);
        var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.ProbeStarten(_seite, pool), Pruefungsteile.ProbeklausurZeile);
        starten.Disabled = !Probe2026.Startbar(pool);
        _inhalt.AddChild(PruefKarte(Pruefungsteile.Probeklausur, "green", ProbeAngabe(pool, bereich.Minuten), starten));
    }

    internal static string ProbeAngabe(IReadOnlyList<Uebungsaufgabe> pool, int minuten) =>
        pool.Count > 0 && !Probe2026.Startbar(pool)
            ? Beschriftungen.Einsetzen(Pruefungsteile.ProbeOhne100, minuten, Probe2026.AufgabenJeLauf, Probe2026.Summe)
            : Beschriftungen.Einsetzen(Pruefungsteile.ProbeAngabe2026, minuten, Probe2026.AufgabenJeLauf, Probe2026.Summe);

    private PanelContainer PruefKarte(string titel, string akzent, string angabe, params Button[] knoepfe)
    {
        var text = AppStil.Stapel(2);
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        text.AddChild(Lern(angabe, AppStil.Klein, false, "muted"));
        Control inhalt;
        if (Breit)
        {
            var neben = new NebenOderUnter(220, 14);
            neben.AddChild(text);
            neben.AddChild(Knopfreihe(knoepfe, 0));
            inhalt = neben;
        }
        else
        {
            inhalt = Untereinander(text, knoepfe);
        }
        return LernTeile.KopfKarte(_p, titel, null, inhalt, akzent);
    }

    // -- Zurück-Zeile und Rahmen fuer eingebettete Seiten ---------------------------------------------------

    /// <summary>Kopf ueber jeder geoeffneten Ansicht: Knopf „← Zurück“ (Rand rechts 12), daneben fett, wohin man gerade schaut.</summary>
    public static Control ZurueckZeile(Palette p, string titel, Action zurueck)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 12);
        var knopf = LernTeile.Knopf("← " + Pruefungsteile.Zurueck, false, p);
        knopf.AccessibilityName = Pruefungsteile.Zurueck;
        knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        knopf.Pressed += zurueck;
        zeile.AddChild(knopf);
        var text = new LernText(titel, AppStil.Normal, true, AppStil.F(p, "text_soft"))
        {
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        zeile.AddChild(text);
        return zeile;
    }

    /// <summary>
    /// Rahmen oben ueber einer eingebetteten Seite (Pruefungstrainer, Szenarien): Segment-Leiste AP1 | AP2, Pillen Üben | Prüfen und
    /// die Zurück-Zeile (Stapel 12, Rand 16/4/16/4); breit wie die Seite selbst (ab <see cref="BreitAb"/>), bei Wechsel neu gebaut.
    /// </summary>
    public static Control RahmenKopf(Palette p, string haelfte, string reiter, string titel, Action<string, string?> zeigen, Action zurueck)
    {
        var huelle = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        huelle.AddThemeConstantOverride("margin_left", 16);
        huelle.AddThemeConstantOverride("margin_top", 4);
        huelle.AddThemeConstantOverride("margin_right", 16);
        huelle.AddThemeConstantOverride("margin_bottom", 4);
        bool? jetzt = null;
        void Bauen()
        {
            var b = huelle.Size.X <= 0 || huelle.Size.X >= BreitAb;
            if (b == jetzt)
            {
                return;
            }
            jetzt = b;
            foreach (var c in huelle.GetChildren())
            {
                huelle.RemoveChild(c);
                c.QueueFree();
            }
            var kopf = AppStil.Stapel(12);
            kopf.AddChild(new SegmentLeiste(p, haelfte, Gewichte(Fachrichtung.Nach(Zustand.Sicht)), b, ziel => zeigen(ziel, null)));
            kopf.AddChild(ReiterLeiste(p, reiter, w => zeigen(haelfte, w)));
            kopf.AddChild(ZurueckZeile(p, titel, zurueck));
            huelle.AddChild(kopf);
        }
        Bauen();
        huelle.Resized += () => Callable.From(Bauen).CallDeferred();
        return huelle;
    }

    // -- Satz wählen, Aufgabe wählen, einzelne Aufgabe ---------------------------------------------------------

    private void ZuDenKarten()
    {
        _unter = null;
        Callable.From(Malen).CallDeferred();
    }

    private void Unter(string teil, Func<IEnumerable<Control>> unter)
    {
        _teil = teil;
        _unter = unter;
        Callable.From(Malen).CallDeferred();
    }

    private Control ZurueckZu(string ziel, Action zurueck)
    {
        var zeile = ZurueckZeile(_p, Beschriftungen.Einsetzen(Pruefungsteile.ZurueckTitel, Pruefungsteile.BereichKurz(_teil), ziel), zurueck);
        Zurueck = zeile;
        return zeile;
    }

    private IEnumerable<Control> SatzListe(PruefungsteilDaten.Daten d, bool einzeln)
    {
        yield return ZurueckZu(einzeln ? Pruefungsteile.EinzelaufgabeKurz : Pruefungsteile.SatzWaehlen, ZuDenKarten);
        var bearbeitet = PruefungsteilDaten.Bearbeitet(d.Fachrichtung, _teil, Gesamtstand.Verlauf(Zustand.Lernstand));
        var liste = AppStil.Stapel(8);
        var saetze = d.Saetze[_teil];
        var teil = _teil;
        for (var i = 0; i < saetze.Count; i++)
        {
            var satz = saetze[i];
            var text = Pruefungsteile.SatzName(i + 1, satz.Aufgaben.Select(a => a.Titel)) + (bearbeitet.Contains(satz.Kennung) ? Pruefungsteile.SatzBearbeitet : "");
            var knopf = Knopf(einzeln ? Pruefungsteile.AufgabeWaehlen : Pruefungsteile.Starten, !einzeln, () =>
            {
                if (einzeln)
                {
                    Unter(teil, () => AufgabenListe(d, satz));
                }
                else
                {
                    _wege.EchtStarten(teil, satz);
                }
            }, text);
            liste.AddChild(UebenZeile(text, Beschriftungen.Einsetzen(Pruefungsteile.SatzAngabe, satz.Minuten, satz.Aufgaben.Count), knopf));
        }
        yield return LernTeile.KopfKarte(_p, einzeln ? Pruefungsteile.AufgabeWaehlenTitel : Pruefungsteile.SatzWaehlenTitel, null, liste, "pink");
    }

    private IEnumerable<Control> AufgabenListe(PruefungsteilDaten.Daten d, EchtSatz satz)
    {
        var teil = _teil;
        yield return ZurueckZu(satz.Firma, () => Unter(teil, () => SatzListe(d, einzeln: true)));
        var liste = AppStil.Stapel(8);
        for (var i = 0; i < satz.Aufgaben.Count; i++)
        {
            var n = i + 1;
            var aufgabe = satz.Aufgaben[i];
            var kopf = Beschriftungen.Einsetzen(Pruefungsteile.AufgabeZeile, n, aufgabe.Punkte);
            liste.AddChild(UebenZeile(kopf, aufgabe.Titel, Knopf(Pruefungsteile.Ueben, true, () => Unter(teil, () => Einzelaufgabe(d, satz, n, false)), kopf)));
        }
        yield return LernTeile.KopfKarte(_p, Pruefungsteile.AufgabeWaehlenTitel, satz.Firma, liste, "pink");
    }

    /// <summary>Lesend (ohne Uhr, ohne Note) gebaute Teile des echten Formats (Einzelaufgabe); gesetzt von der Seitenwahl.</summary>
    internal Func<EchtSatz, int, bool, IEnumerable<Control>>? EinzelaufgabeBauen { get; set; }

    private IEnumerable<Control> Einzelaufgabe(PruefungsteilDaten.Daten d, EchtSatz satz, int n, bool loesung)
    {
        var teil = _teil;
        yield return ZurueckZu(Beschriftungen.Einsetzen(Pruefungsteile.AufgabeKurz, n), () => Unter(teil, () => AufgabenListe(d, satz)));
        foreach (var stueck in EinzelaufgabeBauen?.Invoke(satz, n, loesung) ?? [])
        {
            yield return stueck;
        }
        if (!loesung)
        {
            var zeigen = Knopf(Pruefungsteile.Musterloesung, true, () => Unter(teil, () => Einzelaufgabe(d, satz, n, true)));
            zeigen.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            yield return zeigen;
        }
    }

    // -- Proben ----------------------------------------------------------------------------------------------

    /// <summary>Probe: Unteransicht „Satz wählen“ (einzeln = false) bzw. „Aufgabe wählen“ zeigen.</summary>
    internal void ListeFuerProbe(bool einzeln)
    {
        if (_daten is { } d)
        {
            _reiter = einzeln ? Pruefungsteile.Ueben : Pruefungsteile.Pruefen;
            Unter(_seite == Pruefungsteile.Teil1 ? _seite : Pruefungsteile.B1, () => SatzListe(d, einzeln));
        }
    }

    /// <summary>Probe: Aufgabe n des ersten Satzes zeigen (mit oder ohne Musterloesung).</summary>
    internal void AufgabeFuerProbe(int n, bool loesung)
    {
        var teil = _seite == Pruefungsteile.Teil1 ? _seite : Pruefungsteile.B1;
        if (_daten is { } d && d.Saetze[teil].Count > 0)
        {
            _reiter = Pruefungsteile.Ueben;
            _teil = teil;
            Unter(teil, () => Einzelaufgabe(d, d.Saetze[teil][0], n, loesung));
        }
    }

    /// <summary>Probe: Reiter wechseln wie mit der Maus.</summary>
    internal void ReiterFuerProbe(string reiter)
    {
        _reiter = reiter;
        _unter = null;
        Malen();
    }
}

/// <summary>
/// SegmentLeiste der App: Flaeche card_alt, Rand 1 border, Ecken 14, Innenabstand 3; zwei gleich breite Haelften (innen 4/6, Ecken 11),
/// oben der Titel 13 fett, darunter das Gewicht (11); die gezeigte Haelfte im Verlauf primary mit on_accent, die andere text_dim und
/// antippbar. Breit hoechstens 420 links, schmal ueber die ganze Breite.
/// </summary>
internal sealed partial class SegmentLeiste : PanelContainer
{
    public const int BreiteHoechstens = 420;

    public SegmentLeiste(Palette p, string haelfte, (int Ap1, int Ap2) gewichte, bool breit, Action<string> zeigen)
    {
        CustomMinimumSize = new Vector2(breit ? BreiteHoechstens : 0, 0);
        SizeFlagsHorizontal = breit ? SizeFlags.ShrinkBegin : SizeFlags.Fill;
        AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border"), 1, 14, 3, 3));
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 0);
        AddChild(reihe);
        foreach (var (id, titel, gewicht) in new[] { (Pruefungsteile.Teil1, Pruefungsteile.Teil1Titel, gewichte.Ap1), (Pruefungsteile.Teil2, Pruefungsteile.Teil2Titel, gewichte.Ap2) })
        {
            var aktiv = id == haelfte;
            var farbe = AppStil.F(p, aktiv ? "on_accent" : "text_dim");
            var gewichtText = Beschriftungen.Einsetzen(Pruefungsteile.SegmentGewicht, gewicht);
            var knopf = new Button { SizeFlagsHorizontal = SizeFlags.ExpandFill, AccessibilityName = titel + " " + gewichtText, Flat = true, FocusMode = FocusModeEnum.All };
            AppStil.Flaechen(knopf, new StyleBoxEmpty());
            if (aktiv)
            {
                var v = new Verlauf(p.Verlaeufe["primary"], waagerecht: true, ecke: 11) { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
                knopf.AddChild(v);
                v.SetAnchorsPreset(LayoutPreset.FullRect);
            }
            var stapel = AppStil.Stapel(0);
            stapel.MouseFilter = MouseFilterEnum.Ignore;
            var oben = AppStil.Zeile(titel, 13, true, farbe);
            var unten = AppStil.Zeile(gewichtText, AppStil.Winzig, false, farbe);
            oben.HorizontalAlignment = unten.HorizontalAlignment = HorizontalAlignment.Center;
            stapel.AddChild(oben);
            stapel.AddChild(unten);
            var innen = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            innen.AddThemeConstantOverride("margin_left", 4);
            innen.AddThemeConstantOverride("margin_right", 4);
            innen.AddThemeConstantOverride("margin_top", 6);
            innen.AddThemeConstantOverride("margin_bottom", 6);
            innen.AddChild(stapel);
            innen.SetAnchorsPreset(LayoutPreset.FullRect);
            knopf.AddChild(innen);
            knopf.CustomMinimumSize = new Vector2(0, 0);
            innen.Resized += () => knopf.CustomMinimumSize = new Vector2(0, innen.GetCombinedMinimumSize().Y);
            knopf.Ready += () => knopf.CustomMinimumSize = new Vector2(0, innen.GetCombinedMinimumSize().Y);
            if (!aktiv)
            {
                knopf.Pressed += () => zeigen(id);
            }
            reihe.AddChild(knopf);
        }
    }
}
