using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>Uebersicht und Knoepfe der Orte wie GameScreen._overview, _ticket_card und run_action.</summary>
public sealed partial class Tafel
{
    /// <summary>PRIORITY_COLOR</summary>
    private static readonly IReadOnlyDictionary<string, string> PrioritaetFarbe = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["niedrig"] = "muted", ["normal"] = "cyan", ["hoch"] = "yellow", ["kritisch"] = "red",
    };

    /// <summary>STATUS_TEXT</summary>
    private static readonly IReadOnlyDictionary<string, (string Text, string Farbe)> StatusText = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        [Ereignisse.Offen] = ("offen", "cyan"), [Ereignisse.Richtig] = ("erledigt", "green"),
        [Ereignisse.Falsch] = ("mit Fehlern", "red"), [Ereignisse.StatusVerschoben] = ("verschoben", "yellow"),
        [Ereignisse.Wartet] = ("wartet auf Teil", "purple"),
    };

    /// <summary>AXIS_GRADIENT</summary>
    private static (string, string) AchsenVerlauf(string achse) => achse switch
    {
        "fachkompetenz" => ("cyan", "#6366F1"),
        "zuverlaessigkeit" => Farben.Verlaeufe["success"],
        "kundenzufriedenheit" => ("#F59E0B", "pink"),
        _ => ("#DB2777", "purple"),
    };

    /// <summary>cat_color(key): Farbe eines Fachbereichs (Kurzname).</summary>
    private static string FachFarbe(object? kurz) =>
        SpielThemen.Jetzt.Name.TryGetValue(Py.Str(kurz), out var name) && FachbereichFarben.TryGetValue(name, out var farbe) ? farbe : "Pinsel.accent";

    /// <summary>CATEGORY_SHORT[CAT_NAME[key]]</summary>
    private static string FachKurz(object? kurz) =>
        SpielThemen.Jetzt.Name.TryGetValue(Py.Str(kurz), out var name) ? SpielThemen.Jetzt.FachKurzname.GetValueOrDefault(name, name) : Py.Str(kurz);

    /// <summary>self.room: gewaehlter Raum im Buero (null = alle Tickets).</summary>
    private object? Raum { get; set; }

    /// <summary>Uebersicht oeffnen (in 3D eine eigene Seite: Figur, Tickets, Reputation, Wissen).</summary>
    public void UebersichtOeffnen()
    {
        if (Stand.Profil is null)
        {
            Zeichnen();
            return;
        }
        _stapel.Clear();
        Oeffnen(Krumen("PRAXIS", "SPIEL"), () => Uebersicht(Stand));
    }

    /// <summary>
    /// Welle A 0.81.0 (Sammelliste 350, Weisung P12-274, Nico „Der Menüpunkt Übersicht soll auch ins Handy“): dieselbe Uebersicht
    /// (gleiche Teile, gleiche Werte) fuer den Reiter „Übersicht“ im Spiel-Handy. <paramref name="neu"/> baut den Reiter neu (nach
    /// einer Entscheidung, „Alle Tickets zeigen“); <paramref name="danach"/> schliesst das Handy und fuehrt dann einen Schritt der
    /// Tafel aus (Ticket oeffnen, Platz wechseln), damit nie Handy und Tafel uebereinander liegen. Ohne Figur leer.
    /// </summary>
    public IReadOnlyList<Control> UebersichtAlsReiter(Action neu, Action<Action> danach) =>
        Stand.Profil is null ? [] : [.. Uebersicht(Stand, new ReiterWege(neu, danach)).OfType<Control>()];

    /// <summary>Hat der Spielstand eine Figur (sonst gibt es keine Uebersicht)?</summary>
    public bool HatFigur => _s.PlatzGewaehlt && Stand.Profil is not null;

    /// <summary>Wege aus der Uebersicht im Spiel-Handy (null = Seite der Tafel wie bisher).</summary>
    private sealed record ReiterWege(Action Neu, Action<Action> Danach);

    private IEnumerable<Control?> Uebersicht(Spielstand stand, ReiterWege? handy = null)
    {
        if (stand.Profil is null)
        {
            yield break;
        }
        var stufen = _s.Fachwissen();
        var ziel = Objekt(Objekt(I["balancing"])["gruendung"]);
        var firma = stand.Firma as PyObjekt;
        // Welle A 0.81.0 (Sammelliste 350): im Handy bei grosser Schrift Name und Wert untereinander (weniger Platz als die Tafel)
        var schmal = handy is not null && Schrift.Gross;
        var gruendung = Balken("Weg zum eigenen Unternehmen", "green", "accent", stand.GruendungsFortschritt() * 100,
            "Ziel " + Euro(ziel["startkapital"]), schmal);
        gruendung.IsVisible = firma is null || !Py.Wahr(firma);
        var mitFirma = Py.Wahr(stand.Firma);
        var stelle = mitFirma ? PyFormat.Prozent("Geschäftsführung · %s", firma!["name"])
            : PyFormat.Prozent("%s · %s", stand.Rang, Objekt(I["gebaeude"])["firma"]);
        var hinweis = mitFirma ? "" : SpielTexte.RangHinweis(stand);
        var geld = mitFirma ? "Kontostand: " + Euro(stand.Geld)
            : PyFormat.Prozent("Kontostand: %s · Gehalt: %s/Tag", Euro(stand.Geld), Euro(stand.Gehalt));
        // Phase 12 Welle 1 (Nico 3b): „Figur bearbeiten“ entfaellt, Name und Aussehen nur am Kleiderschrank.
        // Phase 12 Welle 2 (P12-3, Nico 5a): „Firma gründen“, „Firma öffnen“ und „Meine Reise“ entfallen hier (Amt, Buero-PC,
        // Buecherregal); unter dem Namen steht, wo es die Sachen jetzt gibt. Der Fortschrittsbalken bleibt.
        var zeilen = Stapel(3, [
            T(Py.Str(stand.Profil["name"]), 22, "text", true),
            T(Charakter.HinweisUebersicht, 12, "muted"),
            T(Spielwelt.HinweisUebersicht, 12, "muted"),
            T(stelle, 14, "accent", true),
            hinweis.Length > 0 ? T(hinweis, 12, "muted") : null,
            T(geld, 12, "text_dim"),
            mitFirma ? T(Betrieb.FirmenZeile(stand), 12, "text_dim") : null,
            stand.Miete != 0 ? T(PyFormat.Prozent("Miete: %s/Tag", Euro(stand.Miete)), 12, "text_dim") : null,
        ]);
        var figur = new Avatar(stand.Profil["aussehen"] as PyObjekt, 84);
        Control kopf = Schrift.Gross ? Stapel(8, [figur, zeilen]) : Zeile(zeilen, null, 14, figur);
        if (_s.PaketHinweis)
        {
            yield return PaketFehltHinweis(handy);
        }
        yield return PlatzLeiste(handy is null ? null : () => handy.Danach(PlatzWechseln), schmal);
        yield return Karte("Spielfigur", [kopf, gruendung], "accent2", PyFormat.Prozent("Arbeitstag %d", stand.Tag));
        yield return TicketKarte(stand, handy);

        var balken = new List<Control?>();
        foreach (var (achse, name) in Betrieb.AchsenName)
        {
            var (a, b) = AchsenVerlauf(achse);
            var wert = stand.Reputation[achse];
            balken.Add(Balken(name, a, b, Py.F(wert), PyFormat.Prozent("%d / 100", wert), schmal));
        }
        yield return Karte("Reputation", balken, "purple",
            PyFormat.Prozent("Ansehen %d %%", Core.Mathe.PythonRunden.Runde(stand.MittlereReputation)));

        var wissen = new List<Control?>();
        foreach (var kurz in SpielThemen.Jetzt.Fachbereiche)
        {
            var farbe = FachFarbe(kurz);
            var wert = Get(stufen, kurz, 0L);
            wissen.Add(Balken(FachKurz(kurz), farbe, Hell(farbe, 0.35), Py.F(wert), PyFormat.Prozent("%d %%", wert), schmal));
        }
        wissen.Add(T("Aus deinem Lernfortschritt: Wer lernt, schafft schwierigere Tickets.", 11, "muted"));
        yield return Karte("Wissensstand", wissen, "green");
        // Patch 2a (Weisung GU-45ax): Controller belegen ueber die Spiel-Tafel (im Spiel-Handy schliesst sich erst das Handy)
        yield return Karte("Steuerung", [
            T("Knöpfe und Sticks eines Controllers frei belegen.", 12, "muted"),
            Reihe(Knopf("Controller belegen", handy is null ? ControllerOeffnen : () => handy.Danach(ControllerOeffnen), "ghost", 38)),
        ], "accent2");
    }

    /// <summary>
    /// Welle A 1.31.0 (Entwurf 485 Bild 4, Nico 3a): fehlt das Paket der gewaehlten Fachrichtung, oben der Hinweis mit „Paket laden“.
    /// Laden nur auf Knopfdruck (wie die Karte auf der Startseite); danach baut sich die Ansicht neu.
    /// </summary>
    private Control PaketFehltHinweis(ReiterWege? handy)
    {
        var fr = _s.Verwaltung.Fachrichtung;
        var text = Spielstaende.PaketFehltText(fr);
        Button? laden = null;
        laden = Knopf(Spielstaende.PaketFehltKnopf, () => _ = PaketLadenAsync(fr, laden!, handy), hoehe: 38);
        laden.Name = Spielstaende.PaketFehltKnopf + ": " + text;
        return Flaeche(Stapel(8, [
            T(Spielstaende.PaketFehltTitel, 15, "yellow", true),
            T(text, 13, "text_soft"),
            Reihe(laden),
        ]), Mix("card", "yellow", 0.12), Mix("yellow", "card", 0.35), ecken: 14, innen: new Thickness(14));
    }

    private async Task PaketLadenAsync(string fr, Button laden, ReiterWege? handy)
    {
        laden.IsEnabled = false;
        var grund = await (_s.PaketLaden?.Invoke(fr) ?? Task.FromResult<string?>(null));
        laden.IsEnabled = true;
        if (grund is not null && grund != Core.Texte.PaketTexte.Abgebrochen)
        {
            await Dialog.Zeigen(Core.Texte.PaketTexte.Format(Core.Texte.PaketTexte.FrName, Core.Texte.PaketTexte.Fr(fr)), grund, Dialog.Ok);
        }
        (handy?.Neu ?? Neu)();
    }

    /// <summary>_ticket_card</summary>
    private Control TicketKarte(Spielstand stand, ReiterWege? handy = null)
    {
        List<(PyObjekt Auftrag, string Status)> tickets;
        var teile = new List<Control?>();
        string titel, akzent, unter;
        var mitFirma = Py.Wahr(stand.Firma);
        if (Raum is not null && SpielAnsicht.Raum(Raum, I) is { } raum)
        {
            tickets = SpielAnsicht.TicketsImRaum(stand, Raum);
            teile.Add(T(Py.Str(raum["text"]), 13, "text_dim"));
            var leute = SpielOrte.Personen(OrtBuero, stand);
            if (leute.Any(p => Py.Wahr(Get(p, "lagerist")) && Py.Gleich(p["raum"], raum["id"])))
            {
                teile.Add(Lagerhaus(stand));
            }
            foreach (var person in leute.Where(p => Py.Gleich(p["raum"], raum["id"])))
            {
                teile.Add(Stapel(2, [T(PyFormat.Prozent("%s · %s", person["name"], person["rolle"]), 14, "text", true),
                    T(Py.Str(person["macke"]), 12, "muted")]));
            }
            teile.Add(Reihe(Knopf("Alle Tickets zeigen", () => { Raum = null; (handy?.Neu ?? Neu)(); }, "ghost", 38)));
            (titel, akzent, unter) = (Py.Str(raum["name"]), FachFarbe(raum["cat"]), "Tickets hier");
        }
        else
        {
            tickets = stand.TicketsDesTages();
            if (Betrieb.MorgenText(stand.Tag, I, stand) is string szene && szene.Length > 0)
            {
                teile.Add(Hinweis([Label("Heute", "purple"), T(szene, 13, "text_soft")]));
            }
            if (mitFirma)
            {
                foreach (var entscheidung in stand.OffeneEntscheidungen())
                {
                    teile.Add(EntscheidungKasten(entscheidung, handy is null ? EntscheidenHier : (e, w) => { EntscheidenHier(e, w); handy.Neu(); }));
                }
            }
            // Welle A 1.31.0 (Entwurf 485 Bild 4): ohne Paket der Fachrichtung nur die gemeinsamen Wirtschafts-Aufgaben
            if (!mitFirma && _s.PaketHinweis)
            {
                teile.Add(T(Spielstaende.PaketFehltTickets, 13, "text_soft"));
            }
            (titel, akzent) = ("Tickets heute", "accent2");
            unter = mitFirma && tickets.Count == 0 ? "" : PyFormat.Prozent("%d von %d bearbeitet", stand.Bearbeitet.Count, tickets.Count);
        }

        if (tickets.Count == 0)
        {
            var wartend = stand.WartenAufLieferung().Count;
            var text = Raum is not null ? "In diesem Raum ist heute nichts zu tun."
                : mitFirma ? (Betrieb.AuftraegeZeile(stand) is { Length: > 0 } z ? z : Betrieb.FirmaRuhigText)
                : stand.AllesErledigt() ? Py.Str(Objekt(I["story"])["alle_erledigt"])
                : wartend > 0 ? PyFormat.Prozent("Heute stehen keine Tickets an. %s auf eine Lieferung.",
                    wartend == 1 ? "1 Auftrag wartet" : PyFormat.Prozent("%d Aufträge warten", wartend))
                : "Heute stehen keine Tickets an.";
            teile.Add(T(text, 14, "text_soft"));
            // Phase 12 Welle 2 (P12-3): Auftraege und Projekte oeffnet man am Schreibtisch im Buero, gegruendet wird auf dem Amt
            if (Raum is null && mitFirma && Betrieb.ProjekteZeile(stand) is { Length: > 0 } projekte)
            {
                teile.Add(T(projekte, 14, "text_soft"));
            }
            if (Raum is null && mitFirma && (stand.FirmaOffen() != 0 || Betrieb.ProjekteZeile(stand).Length > 0))
            {
                teile.Add(T(Spielwelt.FirmaWo, 12, "muted"));
            }
            if (Raum is null && stand.GruendungBereit())
            {
                teile.Add(T(Betrieb.GruendungLockText, 14, "green", true));
                teile.Add(T(Spielwelt.GruendenWo, 12, "muted"));
            }
        }
        foreach (var (auftrag, status) in tickets)
        {
            teile.Add(TicketZeile(auftrag, status, handy));
        }
        if (Raum is null)
        {
            // Phase 12 Welle 2 (P12-3, Nico 4): Feierabend an der Eingangstuer im Buero oder zu Hause im Bett
            teile.Add(T(Spielwelt.FeierabendWo, 12, "muted"));
        }
        return Karte(titel, teile, akzent, unter);
    }

    /// <summary>_warehouse: was unterwegs ist, was da ist und was ausgeliefert wurde.</summary>
    private Control Lagerhaus(Spielstand stand)
    {
        var lager = stand.Lagerhaus();
        string TeilName(object? t) => Py.Str(Teil(t, I)?["name"]);
        var abschnitte = new List<(string, List<string>)>
        {
            ("Unterwegs", [.. Liste(lager["unterwegs"]).Select(Objekt).Select(e => PyFormat.Prozent("%d × %s · %s · kommt an Arbeitstag %d",
                e["menge"], TeilName(e["teil"]), SpielAnsicht.Haendler(e["haendler"], I)?["name"], e["ankunft"]))]),
            ("Auf Lager", [.. Liste(lager["bestand"]).Select(b => (List<object?>)b!).Select(b => PyFormat.Prozent("%d × %s", b[1], TeilName(b[0])))]),
            ("Ausgeliefert", [.. Liste(lager["ausgeliefert"]).Select(Objekt).Select(e => PyFormat.Prozent("%d × %s an %s",
                e["menge"], TeilName(e["teil"]), Person(e["empfaenger"], I)?["name"]))]),
        };
        var zeilen = new List<Control?>();
        foreach (var (titel, liste) in abschnitte)
        {
            if (liste.Count > 0)
            {
                zeilen.Add(Label(titel));
                zeilen.AddRange(liste.Select(z => (Control?)T(z, 13, "text_soft")));
            }
        }
        if (zeilen.Count == 0)
        {
            zeilen.Add(T("Das Lager ist leer. Bestellte Ware taucht hier auf, sobald sie unterwegs ist.", 13, "muted"));
        }
        return Flaeche(Stapel(4, zeilen), innen: new Thickness(14, 10));
    }

    /// <summary>_ticket_row</summary>
    private Control TicketZeile(PyObjekt auftrag, string status, ReiterWege? handy = null)
    {
        var person = Person(auftrag["auftraggeber"], I);
        var (text, farbe) = StatusText[status];
        var wo = Py.Str(SpielAnsicht.Raum(auftrag["raum"], I)?["name"]);
        var ort = AuftragOrt(auftrag, I);
        if (Core.Stadtbau.Questebene.Wo(ort) is { } questWo)
        {
            // Welle Q2: Quest bei einem Questgeber im Geschaeft, am Schalter oder draussen
            wo = questWo;
        }
        else if (Py.Str(ort) != OrtBuero)
        {
            wo = "beim Kunden · " + wo;
        }
        var zeilen = new List<Control?>
        {
            Py.Wahr(Get(auftrag, "zwischenfall")) ? Label("Zwischenfall", "red") : null,
            T(Py.Str(auftrag["titel"]), 14, "text", true),
            T(PyFormat.Prozent("%s · %s", person?["name"], wo), 12, "muted"),
        };
        var id = Py.Str(auftrag["id"]);
        return Flaeche(Zeile(Stapel(2, zeilen), T(text, 12, farbe, true), 12,
                Strich(PrioritaetFarbe.GetValueOrDefault(Py.Str(auftrag["prioritaet"]), "cyan"))),
            klick: status == Ereignisse.Offen ? (handy is null ? () => TicketOeffnen(id) : () => handy.Danach(() => TicketOeffnen(id))) : null, innen: new Thickness(12, 10));
    }

    /// <summary>decision_box: Entscheidung zum Personal, je Moeglichkeit ein Knopf mit der Folge darunter.</summary>
    private static Control EntscheidungKasten(PyObjekt entscheidung, Action<object?, object?> waehlen)
    {
        var teile = new List<Control?>
        {
            Label("Entscheidung", "pink"),
            T(Py.Str(entscheidung["titel"]), 15, "text", true),
            T(Py.Str(entscheidung["text"]), 13, "text_soft"),
        };
        foreach (var option in Liste(entscheidung["optionen"]).Select(Objekt))
        {
            var problem = Py.Wahr(option["problem"]);
            var knopf = Knopf(Py.Str(option["label"]), () => waehlen(entscheidung["id"], option["id"]), "ghost", 38, !problem);
            knopf.HorizontalAlignment = HorizontalAlignment.Stretch;
            teile.Add(Stapel(4, [knopf, T(Py.Str(problem ? option["problem"] : option["folge"]), 11, problem ? "yellow" : "text_dim")]));
        }
        return Flaeche(Stapel(6, teile), Mix("card", "pink", 0.08), Mix("pink", "card", 0.45), innen: new Thickness(12));
    }

    /// <summary>_decide_here</summary>
    private void EntscheidenHier(object? entscheidung, object? wahl)
    {
        if (Tun(a => a.Entscheiden(entscheidung, wahl)) is not null)
        {
            Fortschritt();
        }
    }

    // -- Knoepfe der Orte (run_action) --------------------------------------

    /// <summary>run_action: Knoepfe unter den Orten (Auftrag, Personal, Feierabend, Lernen, Schlafen).</summary>
    public void AktionAusfuehren(string aktion)
    {
        // Welle A 0.88.0 (Zug, Paket laden am Bahnhof): im Godot-Teil folgen Paket-Staedte und Zug mit Teil P2-A
        if (aktion.StartsWith(Core.Stadtbau.Etagen.AktionFahrstuhl, StringComparison.Ordinal) || aktion.StartsWith(Core.Stadtbau.Etagen.AktionEtage, StringComparison.Ordinal))
        {
            // Phase 13 Welle 5: Treppe (ohne 3D unter der Ortsliste) und Fahrstuhl mit der Liste der Etagen
            _ = EtageAsync(aktion);
            return;
        }
        if (SpielweltAktion(aktion))
        {
            // Phase 12 Welle 2: PC zu Hause, Meine Reise am Regal, Firma am Schreibtisch im Buero, Paket mitnehmen
            return;
        }
        if (IstSchalterAktion(aktion))
        {
            // W7b: Schalter in Bank und Amt
            SchalterOeffnen();
            return;
        }
        if (IstLadenAktion(aktion))
        {
            // W7: Sortiment und Kaufen im Moebelhaus und Elektromarkt
            LadenAktion(aktion);
            return;
        }
        if (aktion.StartsWith("auftrag:", StringComparison.Ordinal))
        {
            TicketOeffnen(aktion["auftrag:".Length..], vonOrt: true);
        }
        else if (aktion == SpielOrte.AktionPersonal)
        {
            FirmaOeffnen("mitarbeiter");
        }
        else if (aktion == "feierabend")
        {
            FeierabendMachen();
        }
        else if (aktion == "lernen")
        {
            _wege?.Karten(null, null);
        }
        else if (aktion == "schlafen")
        {
            _ = SchlafenAsync();
        }
        else if (aktion == Charakter.Aktion)
        {
            // Phase 12 Welle 1: am Kleiderschrank Name und Aussehen aendern
            KleiderschrankOeffnen();
        }
    }

    /// <summary>
    /// Phase 8 W5 (Plan Phase 8 Abschnitt 11, Weisung P8-8b): am Bett schlafen gehen = Feierabend machen, vorher
    /// eine Rueckfrage. Ohne Firma und mit offenen Tickets verschiebt "Schlafen gehen" zuerst alle offenen Tickets
    /// wie der Knopf "Verschieben" (<see cref="Spielablauf.SchlafenGehen"/>); mit Firma und offenen Entscheidungen
    /// nur ein Hinweis.
    /// </summary>
    private async Task SchlafenAsync()
    {
        var (art, text) = Wohnung.SchlafFrage(Stand);
        if (art == Wohnung.Schlafart.Hinweis)
        {
            await Dialog.Zeigen(Wohnung.SchlafenTitel, text, Dialog.Ok);
            return;
        }
        if (await Dialog.Zeigen(Wohnung.SchlafenTitel, text, Wohnung.SchlafenNein, Wohnung.SchlafenJa) != 1)
        {
            return;
        }
        if (art == Wohnung.Schlafart.Fertig)
        {
            FeierabendMachen();
        }
        else if (!FeierabendMachen(a => a.SchlafenGehen()))
        {
            Fortschritt();   // abgebrochen: schon verschobene Tickets bleiben verschoben, kein Feierabend
        }
    }

    /// <summary>end_day ueber den Knopf "Feierabend machen" oder das Bett: Notiz, neuer Tag zu Hause.</summary>
    private bool FeierabendMachen(Func<Spielablauf, PyObjekt>? aktion = null)
    {
        if (Tun(aktion ?? (a => a.Feierabend())) is not { } daten)
        {
            return false;
        }
        Raum = null;
        _stapel.Clear();
        var tag = Py.Int(daten["tag"]);
        _s.Abgleichen();
        _s.Spiel.NotizSetzen(PyFormat.Prozent("Feierabend nach Arbeitstag %d", tag),
            PyFormat.Prozent("%s %s", Betrieb.FeierabendSzene(tag, I, Py.Wahr(Get(daten, "firma"))), Wohnung.FeierabendGeldText(daten, I)));
        _s.Spiel.Neubeginn();
        Fortschritt();
        return true;
    }

    /// <summary>
    /// Phase 13 Welle 5 (Plan P12-23b Abschnitt 5): Fahrstuhl = kleines Fenster mit der Liste der Etagen (Knopf je Ziel,
    /// zuletzt „Abbrechen“); Treppe wechselt sofort.
    /// </summary>
    private async Task EtageAsync(string aktion)
    {
        var spiel = _s.Spiel;
        if (!aktion.StartsWith(Core.Stadtbau.Etagen.AktionFahrstuhl, StringComparison.Ordinal))
        {
            spiel.EtagenAktion(aktion);
            return;
        }
        var id = aktion[Core.Stadtbau.Etagen.AktionFahrstuhl.Length..];
        var ziele = spiel.FahrstuhlZiele(id);
        if (ziele.Count == 0)
        {
            return;
        }
        var wahl = await Dialog.Zeigen(Core.Stadtbau.Etagen.FahrstuhlTitel, Core.Stadtbau.Etagen.FahrstuhlFrage,
            [.. ziele.Select(z => z.Name), Core.Stadtbau.Etagen.Abbrechen]);
        if (wahl >= 0 && wahl < ziele.Count)
        {
            spiel.EtageWechseln(id, ziele[wahl].Etage);
        }
    }
}
