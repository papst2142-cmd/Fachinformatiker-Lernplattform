using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>Wohin die Knoepfe der Pruefungsteile fuehren (MainView). Der erste Wert ist immer der Teil (teil1, b1, b2, wiso).</summary>
public sealed record PruefungsteilWege(
    Action<string, IReadOnlyList<string>> FragenUeben,
    Action<string, string, IReadOnlyList<Lerninhalt>> SzenarienUeben,
    Action<string, EchtSatz?> EchtStarten,
    Action<string, string?> Oeffnen,
    Action AmStueckStarten,
    Action<string, Uebungsaufgabe> UebungStarten,
    Action<string, IReadOnlyList<Uebungsaufgabe>> ProbeStarten);

/// <summary>
/// Seiten AP1 und AP2 der Pruefung.
/// <para>A 1.19.0 (Weisung P12-440, Nico 1a–5a, „genau wie der Entwurf“ aus Meldung P12-278): AP1 und AP2 gleich aufgebaut.
/// Oben immer die Segment-Leiste AP1 | AP2, darunter immer die Pillen Üben | Prüfen; alles, was ein Knopf oeffnet, erscheint in
/// dieser Seite unter beiden Leisten mit der Zeile „← Zurück · &lt;Teil&gt; · &lt;Ziel&gt;“ (<see cref="ZurueckZeile"/>):</para>
/// <list type="bullet">
/// <item>AP1: Üben mit Prüfungsfragen, Szenarien, einzelner Aufgabe im echten Format und DEIN STAND; Prüfen mit PROBEKLAUSUR und
/// ECHTES FORMAT (wie seit A 1.15.0).</item>
/// <item>AP2: je Bereich (Bereich 1, Bereich 2, WiSo) eine Karte „BEREICH n · Gewicht“ mit dem Namen; unter Üben die Zeilen
/// Prüfungsfragen, Szenarien, Einzelne Aufgabe und klein der Stand, unter Prüfen Probeklausur und Echtes Format; darunter die Karte
/// „PROJEKT · 50 %“ als Hinweis ohne Knoepfe (Nico 2a; Testprojekte und Mein Projekt nur unter „Mehr“, Nico 3).</item>
/// </list>
/// Prüfungsfragen, Szenarien und Probeklausur laufen in der alten Seite (Pruefungstrainer bzw. Szenarien), die MainView unter
/// <see cref="RahmenKopf"/> einbettet. Breit (ab <see cref="BreitAb"/>) wie das PC-Bild, schmal wie das Handy-Bild.
/// </summary>
public sealed class PruefungsteilSeite : UserControl
{
    /// <summary>Ab dieser Breite der Seite stehen Text und Knoepfe nebeneinander (PC-Bild), darunter wie am Handy.</summary>
    public const double BreitAb = 600;

    /// <summary>Bereiche von AP2 in der Reihenfolge der Karten.</summary>
    public static readonly IReadOnlyList<string> Bereiche = [Pruefungsteile.B1, Pruefungsteile.B2, Pruefungsteile.Wiso];

    private readonly string _seite;
    private readonly PruefungsteilWege _wege;
    private readonly StackPanel _inhalt = new() { Spacing = 12, Margin = new Thickness(16, 4, 16, 24) };
    private readonly ScrollViewer _rollen;
    private readonly Dictionary<string, Control> _bereichKarten = new(StringComparer.Ordinal);
    private PruefungsteilDaten.Daten? _daten;
    private bool? _breit;
    private string _reiter = Pruefungsteile.Ueben;
    // Unteransicht im Reiter: null = Karten, sonst Satz- bzw. Aufgabenliste oder eine Aufgabe
    private Func<IEnumerable<Control>>? _unter;
    // Teil (teil1, b1, b2, wiso), zu dem die Unteransicht gehoert
    private string _teil;
    // Bereich, zu dem nach dem Malen gerollt wird (Unterpunkt der PC-Seitenleiste, Nico 4a)
    private string? _sprung;

    /// <param name="seite"><see cref="Pruefungsteile.Teil1"/> oder <see cref="Pruefungsteile.Teil2"/></param>
    public PruefungsteilSeite(string seite, PruefungsteilWege wege)
    {
        _seite = seite;
        _teil = seite == Pruefungsteile.Teil1 ? seite : Pruefungsteile.B1;
        _wege = wege;
        _rollen = new ScrollViewer { Content = _inhalt, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Content = _rollen;
        _inhalt.Children.Add(Schrift.Text(FarbenTexte.Laden, "Normal", FontWeight.Normal, "Pinsel.text_dim"));
        SizeChanged += (_, e) =>
        {
            var breit = e.NewSize.Width >= BreitAb;
            if (breit != _breit)
            {
                _breit = breit;
                Malen();
            }
        };
        Geladen = LadenAsync();
    }

    /// <summary>Daten der Sicht stehen, Seite ist gemalt.</summary>
    public Task Geladen { get; }

    /// <summary>Kennung der Seite (teil1 oder teil2).</summary>
    public string Kennung => _seite;

    /// <summary>Gewaehlter Reiter (Üben oder Prüfen).</summary>
    public string Reiter => _reiter;

    private async Task LadenAsync()
    {
        var daten = await PruefungsteilDaten.Fuer(Zustand.Sicht, Zustand.Inhalte);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            _daten = daten;
            Malen();
        });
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

    /// <summary>A 1.17.0: Segment-Leiste AP1 | AP2.</summary>
    public SegmentLeiste? Segment { get; private set; }

    /// <summary>A 1.19.0: Pillen Üben | Prüfen (immer unter der Segment-Leiste).</summary>
    public Pillen? ReiterPillen { get; private set; }

    /// <summary>A 1.19.0: Zeile „← Zurück · …“ der offenen Unteransicht (null = Karten).</summary>
    public Control? Zurueck { get; private set; }

    private void Malen()
    {
        if (_daten is not { } d)
        {
            return;
        }
        _inhalt.Children.Clear();
        _bereichKarten.Clear();
        Zurueck = null;
        // A 1.17.0 (Weisung P12-430 B1, Reiter B): oben die Segment-Leiste AP1 | AP2
        Segment = new SegmentLeiste(_seite, Gewichte(d.Fachrichtung), Breit, ziel => _wege.Oeffnen(ziel, null));
        _inhalt.Children.Add(Segment);
        // A 1.19.0 (Nico 1): darunter immer Üben | Prüfen, auch auf AP2
        ReiterPillen = ReiterLeiste(_reiter, w =>
        {
            _reiter = w;
            _unter = null;
            Malen();
        });
        _inhalt.Children.Add(ReiterPillen);
        if (_unter is { } unter)
        {
            foreach (var teil in unter())
            {
                _inhalt.Children.Add(teil);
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
        _rollen.Offset = default;
        if (_sprung is { } sprung && _bereichKarten.TryGetValue(sprung, out var karte))
        {
            _sprung = null;
            Dispatcher.UIThread.Post(() => karte.BringIntoView(), DispatcherPriority.Loaded);
        }
    }

    private static (int Ap1, int Ap2) Gewichte(Fachrichtung fr) => (fr.Bereich("ap1").Gewicht, Fachrichtung.Teil2.Sum(r => fr.Bereich(r).Gewicht));

    private static Pillen ReiterLeiste(string reiter, Action<string> waehlen) =>
        new([(Pruefungsteile.Ueben, Pruefungsteile.Ueben), (Pruefungsteile.Pruefen, Pruefungsteile.Pruefen)], reiter, waehlen);

    // -- AP2: je Bereich eine Karte, dazu der Hinweis Projekt --------------------------------------------------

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
            var panel = new StackPanel { Spacing = 8 };
            panel.Children.Add(new LernText(Pruefungsteile.Deckblattname(fr, b), "Mittel", FontWeight.Bold, "Pinsel.text"));
            foreach (var zeile in _reiter == Pruefungsteile.Ueben ? UebenZeilen(d, b, mitStand: true) : PruefenZeilen(d, b))
            {
                panel.Children.Add(zeile);
            }
            var karte = Schrift.KopfKarte(titel, null, panel, "Pinsel.pink");
            _bereichKarten[b] = karte;
            _inhalt.Children.Add(karte);
        }
        // Nico 2a: Karte bleibt als Hinweis ohne Knoepfe
        var projekt = fr.Bereich("projekt");
        _inhalt.Children.Add(Schrift.KopfKarte(Beschriftungen.Einsetzen(Pruefungsteile.KarteBereich, Pruefungsteile.Projekt, projekt.Gewicht), null,
            new LernText(Pruefungsteile.ProjektName, "Mittel", FontWeight.Bold, "Pinsel.text"), "Pinsel.green"));
    }

    /// <summary>
    /// K3 (Weisung L-01/L-03, Entwurf L-02 Bild-OK): Karte „Ganze AP2 am Stück“ oben im Reiter „Prüfen“: Bereich 1, Bereich 2 und
    /// WiSo nacheinander, jede Uhr fuer sich, weiter von selbst.
    /// </summary>
    private void AmStueckKarte(Fachrichtung fr)
    {
        var teile = EchtAmStueck.Teile.Select(t => fr.Bereich(t)).ToList();
        var minuten = teile.Sum(b => b.Minuten);
        var am = new StackPanel { Spacing = 8 };
        am.Children.Add(new LernText(EchtTexte.AmStueckText, "Mittel", FontWeight.Bold, "Pinsel.text"));
        for (var i = 0; i < teile.Count; i++)
        {
            var name = EchtAmStueck.Teile[i] == EchtAmStueck.Wiso ? EchtTexte.AmStueckWisoName : Pruefungsteile.Deckblattname(fr, EchtAmStueck.Teile[i]);
            am.Children.Add(new LernText(Beschriftungen.Einsetzen(EchtTexte.AmStueckTeil, i + 1, name, teile[i].Minuten), "Klein", FontWeight.Normal,
                "Pinsel.text_soft"));
        }
        var stunden = (minuten / 60.0).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        am.Children.Add(new LernText(Beschriftungen.Einsetzen(EchtTexte.AmStueckHinweis, stunden), "Klein", FontWeight.Normal, "Pinsel.muted"));
        var los = Knopf(Pruefungsteile.Starten, true, () => _wege.AmStueckStarten(), EchtTexte.AmStueckKnopf);
        los.HorizontalAlignment = HorizontalAlignment.Left;
        am.Children.Add(los);
        var karte = Schrift.KopfKarte(Beschriftungen.Einsetzen(EchtTexte.AmStueckTitel, teile.Sum(b => b.Gewicht)), null, am, "Pinsel.pink");
        _bereichKarten[EchtAmStueck.Schluessel] = karte;
        _inhalt.Children.Add(karte);
    }

    /// <summary>Zeilen „Üben“ eines Teils: Prüfungsfragen, Szenarien (falls es welche gibt), einzelne Aufgabe (falls es Saetze gibt).</summary>
    private List<Control> UebenZeilen(PruefungsteilDaten.Daten d, string t, bool mitStand)
    {
        var teil = d.Teile[t];
        var name = Pruefungsteile.BereichKurz(t);
        var zeilen = new List<Control>();
        var fragen = Knopf(Pruefungsteile.Ueben, true, () => _wege.FragenUeben(t, teil.Fragen), Pruefungsteile.Pruefungsfragen + " " + name);
        fragen.IsEnabled = teil.Fragen.Count > 0;
        zeilen.Add(UebenZeile(Pruefungsteile.Pruefungsfragen,
            teil.Fragen.Count > 0 ? Beschriftungen.Einsetzen(Pruefungsteile.FragenAngabe, teil.Fragen.Count) : Pruefungsteile.KeineFragen, fragen));
        var uebungen = d.Uebungen.GetValueOrDefault(t) ?? [];
        if (UebungNeu(d, t))
        {
            // U525 U0 (Entwurf v2 Bild 1, Fund U5): Übungsaufgaben im Format 2026, Zahl aus dem Bestand des Bereichs
            var neu = Knopf(Pruefungsteile.Ueben, true, () => Unter(t, () => UebungListe(d, t)), Pruefungsteile.Szenarien + " " + name);
            zeilen.Add(UebenZeile(Pruefungsteile.Szenarien, Beschriftungen.Einsetzen(EchtTexte.UebungAngabe, uebungen.Count, name), neu));
        }
        else if (teil.Szenarien.Count > 0)
        {
            var szenarien = Knopf(Pruefungsteile.Ueben, true, () => _wege.SzenarienUeben(t, teil.SzenarienQuelle, teil.Szenarien),
                Pruefungsteile.Szenarien + " " + name);
            zeilen.Add(UebenZeile(Pruefungsteile.Szenarien, Beschriftungen.Einsetzen(Pruefungsteile.SzenarienAngabe, teil.Szenarien.Count), szenarien));
        }
        if (d.Saetze[t].Count > 0)
        {
            var waehlen = Knopf(Pruefungsteile.AufgabeWaehlen, false, () => Unter(t, () => SatzListe(d, einzeln: true)), name);
            zeilen.Add(UebenZeile(Pruefungsteile.Einzelaufgabe, Pruefungsteile.EinzelaufgabeAngabe, waehlen));
        }
        if (mitStand)
        {
            zeilen.Add(new LernText(UebungNeu(d, t) ? StandZeileNeu(d, t) : StandZeile(teil), "Klein", FontWeight.Normal, "Pinsel.muted"));
        }
        return zeilen;
    }

    // -- U525 U0: Übungsaufgaben im Format 2026 (Entwurf v2 U525-04 woertlich) -------------------------------------

    /// <summary>Zeigt der Teil die neuen Übungsaufgaben (keine alte mehr angeboten, oder die Probe des Start-Tests)?</summary>
    internal static bool UebungNeu(PruefungsteilDaten.Daten d, string t) =>
        Uebung2026.Sichtbar((d.Uebungen.GetValueOrDefault(t) ?? []).Count, d.Teile[t].Szenarien.Count, Zustand.UebungProbe is not null);

    /// <summary>Lernstand-Stellen der alten Übungsaufgaben dieses Teils (noch angebotene und schon ersetzte).</summary>
    private static HashSet<long> AlteStellen(PruefungsteilDaten.Daten d, string t) =>
        [.. d.Teile[t].Szenarien.Select(e => (long)(e.Nummer - 1)), .. (d.Uebungen.GetValueOrDefault(t) ?? []).Select(u => Uebung2026.Stelle(u, d.Ap2Bisher)).OfType<long>()];

    /// <summary>P12-764: alte Ergebnisse der Seite AP1 und der AP1-Aufgaben im Teil WiSo stehen in ap1_events.</summary>
    private static bool AlteAp1(string t) => t is Pruefungsteile.Teil1 or Pruefungsteile.Wiso;

    /// <summary>Stand-Zeile mit den neuen Übungsaufgaben (Nico 4a: zaehlt in DEIN STAND) und der Zahl der Eintraege alter Form.</summary>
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

    /// <summary>Entwurf v2 Bild 2 und 3: Übungsaufgabe wählen (nach Themen, Punkte, letzter Stand) und die Karte „alte Form“.</summary>
    private IEnumerable<Control> UebungListe(PruefungsteilDaten.Daten d, string t)
    {
        yield return ZurueckZu(Pruefungsteile.Szenarien, () =>
        {
            _unter = null;
            Malen();
        });
        var aufgaben = d.Uebungen.GetValueOrDefault(t) ?? [];
        var letzte = Uebung2026.Letzte(Gesamtstand.Uebungen(Zustand.Lernstand));
        var alt = Uebung2026.AlteForm(Zustand.Lernstand, AlteStellen(d, t), AlteAp1(t));
        var liste = new StackPanel { Spacing = 8 };
        var n = 0;
        foreach (var gruppe in aufgaben.GroupBy(a => a.Thema, StringComparer.Ordinal))
        {
            liste.Children.Add(new LernText(gruppe.Key, "Klein", FontWeight.Bold, "Pinsel.accent"));
            foreach (var aufgabe in gruppe)
            {
                n++;
                var stand = letzte.TryGetValue(aufgabe.Kennung, out var e)
                    ? Beschriftungen.Einsetzen(EchtTexte.UebungZuletzt, e.Erreicht, e.Hoechst, Beschriftungen.Einsetzen(EchtTexte.ProzentWert, Uebung2026.Prozent(e.Erreicht, e.Hoechst)), Uebung2026.Tag(e.Zeit))
                    : EchtTexte.UebungOffen;
                // U525-20: dieselbe Stelle wie AlteStellen (FISI und AP1 ohne Ap2Bisher); eine neue Aufgabe (P12-819) hat keine alte Form
                if (Uebung2026.Stelle(aufgabe, d.Ap2Bisher) is { } stelle && alt.FirstOrDefault(a => a.Stelle == stelle) is { } frueher)
                {
                    stand += Beschriftungen.Einsetzen(EchtTexte.UebungAlteFormAm, Uebung2026.Tag(frueher.Zeit));
                }
                var kopf = Beschriftungen.Einsetzen(Pruefungsteile.AufgabeZeile, n, aufgabe.Aufgabe.Punkte);
                var gewaehlt = aufgabe;
                liste.Children.Add(UebenZeile(kopf, aufgabe.Aufgabe.Titel + "\n" + stand,
                    Knopf(Pruefungsteile.Ueben, true, () => _wege.UebungStarten(t, gewaehlt), kopf)));
            }
        }
        yield return Schrift.KopfKarte(EchtTexte.UebungWaehlen, Beschriftungen.Einsetzen(EchtTexte.UebungWaehlenUnter, aufgaben.Count), liste, "Pinsel.pink");
        if (alt.Count > 0)
        {
            var verlauf = new StackPanel { Spacing = 4 };
            foreach (var eintrag in alt.Take(3))
            {
                var wie = eintrag.Richtig switch
                {
                    true => EchtTexte.AlteFormRichtig,
                    false => EchtTexte.AlteFormFalsch,
                    null => EchtTexte.AlteFormAngesehen,
                };
                verlauf.Children.Add(new StackPanel
                {
                    Spacing = 1,
                    Margin = new Thickness(0, 0, 0, 6),
                    Children =
                    {
                        new LernText(Uebung2026.Tag(eintrag.Zeit) + "  ·  " + wie, "Klein", FontWeight.Normal, "Pinsel.muted"),
                        new LernText(eintrag.Titel, "Klein", FontWeight.Bold, "Pinsel.text_dim"),
                    },
                });
            }
            verlauf.Children.Add(new LernText(EchtTexte.UebungAlteFormHinweis, "Klein", FontWeight.Normal, "Pinsel.muted"));
            var unter = alt.Count == 1 ? EchtTexte.AlteFormUnterEins : Beschriftungen.Einsetzen(EchtTexte.AlteFormUnter, alt.Count, Math.Min(3, alt.Count));
            yield return Schrift.KopfKarte(EchtTexte.AlteFormTitel, unter, verlauf, "Pinsel.yellow");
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

    /// <summary>
    /// Zeilen „Prüfen“ eines Bereichs von AP2: nur die Prüfung im echten Format (Weisung L-06, Entwurf L-02); WiSo bis WiSo 2026
    /// die Zeile „Prüfung“ (30 Aufgaben).
    /// </summary>
    private List<Control> PruefenZeilen(PruefungsteilDaten.Daten d, string t)
    {
        var zeilen = new List<Control>();
        var bereich = d.Fachrichtung.Bereich(t);
        var name = Pruefungsteile.BereichKurz(t);
        if (t == Pruefungsteile.Wiso)
        {
            // Pruefung 2026: WiSo im Format 2026 (Loesungsbogen, ein Bestand fuer alle Fachrichtungen) statt der alten Probeklausur
            var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.EchtStarten(t, null), Pruefungsteile.WisoZeile + " " + name);
            starten.IsEnabled = Zustand.WisoSaetze.Count > 0;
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
            // U525 (P12-802, Entwurf U525-15 Bild 1): Zeile „Probeklausur“ je Bereich, WiSo ohne
            var pool = ProbePool(d, t);
            var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.ProbeStarten(t, pool), Pruefungsteile.ProbeklausurZeile + " " + name);
            starten.IsEnabled = Probe2026.Startbar(pool);
            zeilen.Add(UebenZeile(Pruefungsteile.ProbeklausurZeile, ProbeAngabe(pool, bereich.Minuten), starten));
        }
        return zeilen;
    }

    /// <summary>
    /// P12-802 (Abnahmesatz 1 und 4): die Übungsaufgaben, aus denen die Probeklausur eines Teils zieht: die neuen Übungsaufgaben der
    /// Sicht, sobald der Teil sie zeigt (sonst keine, dann ist „Starten“ ausgegraut); AP1 ohne WiSo.
    /// </summary>
    internal static IReadOnlyList<Uebungsaufgabe> ProbePool(PruefungsteilDaten.Daten d, string t) =>
        Probe2026.Pool(d.Uebungen.GetValueOrDefault(t) ?? [], d.Teile[t].Szenarien.Count, Zustand.UebungProbe is not null);

    // -- Bausteine ----------------------------------------------------------------------------------------

    private static Control Untereinander(Control text, Button[] knoepfe)
    {
        var panel = new StackPanel { Spacing = 10, Children = { text } };
        if (knoepfe.Length > 0)
        {
            panel.Children.Add(Knopfreihe(knoepfe));
        }
        return panel;
    }

    private static WrapPanel Knopfreihe(Button[] knoepfe)
    {
        var reihe = new WrapPanel();
        foreach (var k in knoepfe)
        {
            reihe.Children.Add(k);
        }
        return reihe;
    }

    /// <summary>Zeile wie im PC-Bild: Flaeche card_alt mit Rand, links Text, rechts die Knoepfe (zu wenig Platz: darunter).</summary>
    private static Border Zeile(Control text, Button[] knoepfe)
    {
        Control inhalt = knoepfe.Length == 0 ? text : new NebenOderUnter(220, 14) { Children = { text, Knopfreihe(knoepfe) } };
        foreach (var k in knoepfe)
        {
            k.Margin = new Thickness(8, 0, 0, 0);
        }
        return new Border
        {
            Padding = new Thickness(14, 10),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Child = inhalt,
        }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt").Farbe(Border.BorderBrushProperty, "Pinsel.border");
    }

    private static Button Knopf(string text, bool betont, Action klick, string? zusatz = null)
    {
        var knopf = LernTeile.Knopf(text, betont);
        knopf.VerticalAlignment = VerticalAlignment.Center;
        // Bildschirmleser: gleiche Knoepfe je Karte mit dem Namen der Karte unterscheiden
        Avalonia.Automation.AutomationProperties.SetName(knopf, zusatz is null ? text : text + " " + zusatz);
        knopf.Click += (_, _) => klick();
        return knopf;
    }

    private static StackPanel ZeilenText(string name, string angabe) => new()
    {
        Spacing = 2,
        VerticalAlignment = VerticalAlignment.Center,
        Children =
        {
            new LernText(name, "Mittel", FontWeight.Bold, "Pinsel.text"),
            new LernText(angabe, "Klein", FontWeight.Normal, "Pinsel.muted"),
        },
    };

    private Control UebenZeile(string name, string angabe, Button knopf) =>
        Breit ? Zeile(ZeilenText(name, angabe), [knopf]) : Untereinander(ZeilenText(name, angabe), [knopf]);

    // -- AP1 ------------------------------------------------------------------------------------------------

    private void UebenKarten(PruefungsteilDaten.Daten d)
    {
        var zeilen = new StackPanel { Spacing = 8 };
        foreach (var zeile in UebenZeilen(d, _seite, mitStand: false))
        {
            zeilen.Children.Add(zeile);
        }
        _inhalt.Children.Add(Schrift.KopfKarte(Pruefungsteile.UebenTitel, null, zeilen, "Pinsel.green"));
        _inhalt.Children.Add(Schrift.KopfKarte(Pruefungsteile.StandTitel, null,
            new LernText(UebungNeu(d, _seite) ? StandZeileNeu(d, _seite) : StandZeile(d.Teile[_seite]), "Klein", FontWeight.Normal, "Pinsel.text_soft"), "Pinsel.yellow"));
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
            _inhalt.Children.Add(PruefKarte(Pruefungsteile.PruefungKarte, "Pinsel.pink", Beschriftungen.Einsetzen(Pruefungsteile.PruefungAngabeAp1,
                bereich.Minuten, saetze.Count, saetze.Count(s => bearbeitet.Contains(s.Kennung))), naechster, waehlen));
        }
        // U525 (P12-802, Entwurf U525-15 Bild 2): Karte PROBEKLAUSUR mit gruenem Akzent, AP1-Themen ohne WiSo
        var pool = ProbePool(d, _seite);
        var starten = Knopf(Pruefungsteile.Starten, true, () => _wege.ProbeStarten(_seite, pool), Pruefungsteile.ProbeklausurZeile);
        starten.IsEnabled = Probe2026.Startbar(pool);
        _inhalt.Children.Add(PruefKarte(Pruefungsteile.Probeklausur, "Pinsel.green", ProbeAngabe(pool, bereich.Minuten), starten));
    }

    /// <summary>
    /// P12-812/813: Angabe der Probeklausur (immer 4 Aufgaben); gibt es Übungen, aber keine 4 mit zusammen genau 100 Punkten, sagt die
    /// Zeile den Grund fuer das Ausgrauen (nie still weniger oder mehr Aufgaben).
    /// </summary>
    internal static string ProbeAngabe(IReadOnlyList<Uebungsaufgabe> pool, int minuten) =>
        pool.Count > 0 && !Probe2026.Startbar(pool)
            ? Beschriftungen.Einsetzen(Pruefungsteile.ProbeOhne100, minuten, Probe2026.AufgabenJeLauf, Probe2026.Summe)
            : Beschriftungen.Einsetzen(Pruefungsteile.ProbeAngabe2026, minuten, Probe2026.AufgabenJeLauf, Probe2026.Summe);

    /// <summary>Karte ohne Namen (Prüfen-Reiter AP1): Kopf, Angabe, Knoepfe; breit in einer Zeile, schmal untereinander.</summary>
    private Border PruefKarte(string titel, string akzent, string angabe, params Button[] knoepfe)
    {
        var text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new LernText(angabe, "Klein", FontWeight.Normal, "Pinsel.muted"));
        Control inhalt = Breit ? new NebenOderUnter(220, 14) { Children = { text, Knopfreihe(knoepfe) } } : Untereinander(text, knoepfe);
        return Schrift.KopfKarte(titel, null, inhalt, akzent);
    }

    // -- Zurück-Zeile und Rahmen fuer eingebettete Seiten ---------------------------------------------------

    /// <summary>
    /// A 1.19.0 (Nico 1a, „Neu gestaltet“ in P12-278): Kopf ueber jeder geoeffneten Ansicht: Knopf „← Zurück“, daneben fett, wohin
    /// man gerade schaut (<see cref="Pruefungsteile.ZurueckTitel"/>).
    /// </summary>
    public static Control ZurueckZeile(string titel, Action zurueck)
    {
        var knopf = LernTeile.Knopf("← " + Pruefungsteile.Zurueck, false);
        Avalonia.Automation.AutomationProperties.SetName(knopf, Pruefungsteile.Zurueck);
        knopf.VerticalAlignment = VerticalAlignment.Center;
        knopf.Margin = new Thickness(0, 0, 12, 0);
        knopf.Click += (_, _) => zurueck();
        DockPanel.SetDock(knopf, Dock.Left);
        var text = new LernText(titel, "Normal", FontWeight.Bold, "Pinsel.text_soft") { VerticalAlignment = VerticalAlignment.Center };
        return new DockPanel { LastChildFill = true, Children = { knopf, text } };
    }

    /// <summary>
    /// A 1.19.0 (Nico 1): Rahmen oben ueber einer eingebetteten alten Seite (Pruefungstrainer, Szenarien): Segment-Leiste AP1 | AP2,
    /// Pillen Üben | Prüfen und die Zurück-Zeile. <paramref name="zeigen"/> oeffnet eine Haelfte mit Reiter (null = Üben). Breit
    /// wie die Seite selbst (ab <see cref="BreitAb"/>), bei einer Aenderung der Breite neu gebaut.
    /// </summary>
    public static Control RahmenKopf(string haelfte, string reiter, string titel, bool breit, Action<string, string?> zeigen, Action zurueck)
    {
        var huelle = new ContentControl();
        void Bauen(bool b)
        {
            var kopf = new StackPanel { Spacing = 12, Margin = new Thickness(16, 4, 16, 4) };
            kopf.Children.Add(new SegmentLeiste(haelfte, Gewichte(Fachrichtung.Nach(Zustand.Sicht)), b, ziel => zeigen(ziel, null)));
            kopf.Children.Add(ReiterLeiste(reiter, w => zeigen(haelfte, w)));
            kopf.Children.Add(ZurueckZeile(titel, zurueck));
            huelle.Content = kopf;
        }
        var jetzt = breit;
        Bauen(jetzt);
        huelle.SizeChanged += (_, e) =>
        {
            var b = e.NewSize.Width >= BreitAb;
            if (b != jetzt)
            {
                jetzt = b;
                Bauen(b);
            }
        };
        return huelle;
    }

    // -- Satz wählen, Aufgabe wählen, einzelne Aufgabe ---------------------------------------------------------

    private void Unter(string teil, Func<IEnumerable<Control>> unter)
    {
        _teil = teil;
        _unter = unter;
        Malen();
    }

    private Control ZurueckZu(string ziel, Action zurueck)
    {
        var zeile = ZurueckZeile(Beschriftungen.Einsetzen(Pruefungsteile.ZurueckTitel, Pruefungsteile.BereichKurz(_teil), ziel), zurueck);
        Zurueck = zeile;
        return zeile;
    }

    /// <summary>Liste der Saetze: im Prüfen-Reiter startet ein Klick den Satz, beim Üben folgt die Liste seiner Aufgaben.</summary>
    private IEnumerable<Control> SatzListe(PruefungsteilDaten.Daten d, bool einzeln)
    {
        yield return ZurueckZu(einzeln ? Pruefungsteile.EinzelaufgabeKurz : Pruefungsteile.SatzWaehlen, () =>
        {
            _unter = null;
            Malen();
        });
        var bearbeitet = PruefungsteilDaten.Bearbeitet(d.Fachrichtung, _teil, Gesamtstand.Verlauf(Zustand.Lernstand));
        var liste = new StackPanel { Spacing = 8 };
        var saetze = d.Saetze[_teil];
        var teil = _teil;
        for (var i = 0; i < saetze.Count; i++)
        {
            var satz = saetze[i];
            var text = Pruefungsteile.SatzName(i + 1, satz.Aufgaben.Select(a => a.Titel)) + (bearbeitet.Contains(satz.Kennung) ? Pruefungsteile.SatzBearbeitet : "");
            var knopf = Knopf(einzeln ? Pruefungsteile.AufgabeWaehlen : Pruefungsteile.Starten, !einzeln,
                () =>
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
            liste.Children.Add(UebenZeile(text, Beschriftungen.Einsetzen(Pruefungsteile.SatzAngabe, satz.Minuten, satz.Aufgaben.Count), knopf));
        }
        yield return Schrift.KopfKarte(einzeln ? Pruefungsteile.AufgabeWaehlenTitel : Pruefungsteile.SatzWaehlenTitel, null, liste, "Pinsel.pink");
    }

    private IEnumerable<Control> AufgabenListe(PruefungsteilDaten.Daten d, EchtSatz satz)
    {
        var teil = _teil;
        yield return ZurueckZu(satz.Firma, () => Unter(teil, () => SatzListe(d, einzeln: true)));
        var liste = new StackPanel { Spacing = 8 };
        for (var i = 0; i < satz.Aufgaben.Count; i++)
        {
            var n = i + 1;
            var aufgabe = satz.Aufgaben[i];
            var kopf = Beschriftungen.Einsetzen(Pruefungsteile.AufgabeZeile, n, aufgabe.Punkte);
            var knopf = Knopf(Pruefungsteile.Ueben, true, () => Unter(teil, () => Einzelaufgabe(d, satz, n, false)), kopf);
            liste.Children.Add(UebenZeile(kopf, aufgabe.Titel, knopf));
        }
        yield return Schrift.KopfKarte(Pruefungsteile.AufgabeWaehlenTitel, satz.Firma, liste, "Pinsel.pink");
    }

    /// <summary>Eine Aufgabe im echten Format zum Lesen (ohne Uhr, ohne Note), mit Anlagen; die Musterloesung auf Knopfdruck.</summary>
    private IEnumerable<Control> Einzelaufgabe(PruefungsteilDaten.Daten d, EchtSatz satz, int n, bool loesung)
    {
        var teil = _teil;
        yield return ZurueckZu(Beschriftungen.Einsetzen(Pruefungsteile.AufgabeKurz, n), () => Unter(teil, () => AufgabenListe(d, satz)));
        foreach (var stueck in EchtFormatTeil.Einzelaufgabe(satz, n, loesung))
        {
            yield return stueck;
        }
        if (!loesung)
        {
            var zeigen = Knopf(Pruefungsteile.Musterloesung, true, () => Unter(teil, () => Einzelaufgabe(d, satz, n, true)));
            zeigen.HorizontalAlignment = HorizontalAlignment.Left;
            yield return zeigen;
        }
    }

    // -- Start-Test ------------------------------------------------------------------------------------------

    /// <summary>Start-Test: hat dieser Teil (AP1 bzw. Bereich 1 von AP2) Saetze im echten Format?</summary>
    internal bool HatSaetze => _daten is { } d && d.Saetze[TeilFuerTests].Count > 0;

    private string TeilFuerTests => _seite == Pruefungsteile.Teil1 ? _seite : Pruefungsteile.B1;

    /// <summary>Start-Test: Unteransicht „Satz wählen“ (einzeln = false) bzw. „Aufgabe wählen“ zeigen (AP2: Bereich 1 oder <paramref name="teil"/>).</summary>
    internal void ListeFuerTests(bool einzeln, string? teil = null)
    {
        if (_daten is { } d)
        {
            _reiter = einzeln ? Pruefungsteile.Ueben : Pruefungsteile.Pruefen;
            Unter(teil ?? TeilFuerTests, () => SatzListe(d, einzeln));
        }
    }

    /// <summary>Start-Test: Aufgabe n des ersten Satzes zeigen (mit oder ohne Musterloesung).</summary>
    internal void AufgabeFuerTests(int n, bool loesung)
    {
        var teil = TeilFuerTests;
        if (_daten is { } d && d.Saetze[teil].Count > 0)
        {
            _reiter = Pruefungsteile.Ueben;
            Unter(teil, () => Einzelaufgabe(d, d.Saetze[teil][0], n, loesung));
        }
    }

    /// <summary>Start-Test (U525 U0): Daten der Sicht neu lesen (nach dem Setzen oder Entfernen der Probe der Übungsaufgaben).</summary>
    internal async Task NeuLadenAsync()
    {
        _daten = await PruefungsteilDaten.Fuer(Zustand.Sicht, Zustand.Inhalte);
        Malen();
    }

    /// <summary>Start-Test: Reiter wechseln wie mit der Maus.</summary>
    internal void ReiterFuerTests(string reiter)
    {
        _reiter = reiter;
        _unter = null;
        Malen();
    }

    /// <summary>Start-Test und Fotos: ganz nach unten rollen (AP2: Karte Projekt).</summary>
    internal void NachUnten() => _rollen.ScrollToEnd();

    /// <summary>Start-Test: Karte eines Bereichs von AP2 (null = nicht gemalt).</summary>
    internal Control? BereichKarte(string bereich) => _bereichKarten.GetValueOrDefault(bereich);
}
