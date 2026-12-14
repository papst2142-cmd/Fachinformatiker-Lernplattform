using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>Platzwahl und Spielfigur wie GameScreen._slot_picker und _profile_editor (mobile/src/spiel.py).</summary>
public sealed partial class Tafel
{
    // -- Spielstand-Plaetze --------------------------------------------------

    /// <summary>
    /// Welle A 1.31.0 (Entwurf 485 Bild 1 neu, Bild-OK Nico P12-495): die drei Plaetze der gewaehlten Fachrichtung, darueber
    /// Fachrichtung mit Kuerzel und der Hilfe-Satz, darunter die Karte „Andere Fachrichtungen“.
    /// </summary>
    private IEnumerable<Control?> Platzwahl()
    {
        var fr = _s.Verwaltung.Fachrichtung;
        yield return T(Spielstaende.Titel, 24, "text", true);
        yield return Zeile(T(Spielstaende.FachrichtungZeile(fr), 14, "accent", true), FrMarke(fr), 8);
        yield return T(Spielstaende.HilfeJeFachrichtung, 13, "text_dim");
        foreach (var platz in _s.Verwaltung.Plaetze())
        {
            yield return PlatzKarte(platz);
        }
        var zeilen = new List<Control?>();
        foreach (var (andere, tage) in _s.Verwaltung.Andere())
        {
            zeilen.Add(Zeile(T(Spielstaende.AndereZeile(Core.Pruefung.Fachrichtung.Nach(andere).Name, tage), 13, "text_soft"), FrMarke(andere), 8));
        }
        zeilen.Add(T(Spielstaende.AndereHinweis, 12, "muted"));
        yield return Karte(Spielstaende.AndereTitel, zeilen, "accent2");
    }

    /// <summary>Kuerzel der Fachrichtung als kleine Marke (Entwurf 485): FISI cyan, FIAE accent, FIDP purple, FIDV green.</summary>
    private static string FrFarbe(string fr) => fr switch { "ae" => "accent", "dpa" => "purple", "dv" => "green", _ => "cyan" };

    private static Control FrMarke(string fr)
    {
        var farbe = FrFarbe(fr);
        return Flaeche(T(Core.Texte.FachrichtungTexte.KuerzelFuer(fr), 12, farbe, true), Mix("card", farbe, 0.14), Mix(farbe, "card", 0.4),
            ecken: 8, innen: new Thickness(8, 3));
    }

    private Control PlatzKarte(PyObjekt item)
    {
        var aktiv = Py.Wahr(item["aktiv"]);
        var extra = Py.Wahr(item["extra"]);
        var leer = Py.Wahr(Get(item, "leer"));
        var lauf = item["lauf"] as string;
        var inhalt = new List<Control?>();
        if (extra)
        {
            inhalt.Add(T(Spielstaende.ExtraHilfe, 12, "text_dim"));
        }
        if (leer)
        {
            inhalt.Add(Stapel(4, [T(Spielstaende.Leer, 18, "text_dim", true),
                T("Spielfigur und Schwierigkeitsgrad wählst du beim Start.", 12, "muted")]));
        }
        else
        {
            inhalt.Add(Zeile(Stapel(2, [
                T(Py.Str(item["spieler"]), 18, "text", true),
                T(PyFormat.Prozent("%s · Tag %d", item["schwierigkeit"], item["tag"]), 13, "accent", true),
                T(Py.Wahr(item["firma"]) ? "Firma: " + Py.Str(item["firma"]) : "noch angestellt", 12, "text_dim"),
            ]), null, 12, new Avatar(Get(item, "aussehen") as PyObjekt, 64)));
        }
        var knoepfe = new List<Control?>();
        if (leer && lauf is null)
        {
            var platz = Py.Int(item["platz"]);
            knoepfe.Add(Knopf("Starten", () => NeuerPlatz(platz), hoehe: 38));
        }
        else
        {
            knoepfe.Add(Knopf(leer ? "Starten" : "Spielen", () => PlatzSpielen(lauf!), hoehe: 38));
            if (!leer || extra || lauf != Spielstaende.AlterLauf)
            {
                knoepfe.Add(Knopf("Löschen", () => _ = PlatzLoeschenAsync(item), "ghost", 38));
            }
        }
        if (!extra)
        {
            knoepfe.Add(Knopf("Umbenennen", () => _ = PlatzUmbenennenAsync(item), "ghost", 38));
        }
        inhalt.Add(Reihe(knoepfe));
        var karte = Karte(Py.Str(item["name"]), inhalt, aktiv ? "accent" : "accent2", aktiv ? "zuletzt gespielt" : null);
        if (aktiv)
        {
            karte.BorderThickness = new Thickness(2);
            karte.Farbe(Border.BorderBrushProperty, "Pinsel.accent");
        }
        return karte;
    }

    private void PlatzSpielen(string lauf)
    {
        if (Verwalten(() => _s.Verwaltung.LaufWaehlen(lauf)))
        {
            PlatzBetreten();
        }
        else
        {
            Zeichnen();
        }
    }

    private void NeuerPlatz(long platz)
    {
        if (Verwalten(() => _s.Verwaltung.NeuerLauf(platz)))
        {
            PlatzBetreten();
        }
        else
        {
            Zeichnen();
        }
    }

    /// <summary>_enter_slot</summary>
    private void PlatzBetreten()
    {
        _s.PlatzGewaehlt = true;
        _waehlen = false;
        _stapel.Clear();
        _entwurf.Clear();
        Raum = null;
        Verwalten(() => _s.Verwaltung.Ablauf?.WissenPruefen());
        _s.Abgleichen();
        Geaendert?.Invoke();
        Zeichnen();
        Freischaltungen();
        UpdateHinweis();
    }

    // -- Phase 12 Welle 1 (Nico 5a): einmal je Spielstand mit Figur das Fenster „Neu: Kleiderschrank“ --------

    private bool _updateHinweisOffen;

    /// <summary>
    /// Zeigt das Fenster „Neu: Kleiderschrank“ einmal je Spielstand, der schon eine Figur hat. Gemerkt wird der Spielstand
    /// (lauf) in einstellungen.json (<see cref="Charakter.UpdateMerker"/>, nur ueber Einstellungen.Aendern); laesst sich
    /// der Merker nicht schreiben (Lesefehler), kommt kein Fenster, damit es nicht bei jedem Start wiederkommt.
    /// </summary>
    private void UpdateHinweis()
    {
        if (OhneFenster || _updateHinweisOffen || !_s.PlatzGewaehlt || Stand.Profil is null || _s.Verwaltung.Lauf is not { } lauf
            || Charakter.UpdateGezeigt(_s.Werte, lauf))
        {
            return;
        }
        if (!_s.Aendere(w => Charakter.UpdateMerken(w, lauf)))
        {
            return;
        }
        _ = UpdateHinweisAsync();
    }

    // -- Welle A 1.31.0 (Antwort 1a, Entwurf 485 Bild 7a, Bild-OK Nico P12-496): einmal das Fenster „Neu: Spielstand je Fachrichtung“

    private bool _frHinweisOffen;

    /// <summary>
    /// Einmal beim ersten Oeffnen des Spiels fuer alle, die FIAE, FIDP oder FIDV gewaehlt haben und schon einen FISI-Spielstand mit
    /// Spielfigur haben. Gemerkt in einstellungen.json (<see cref="Spielstaende.FrHinweisMerker"/>, nur ueber Einstellungen.Aendern);
    /// laesst sich der Merker nicht schreiben, kommt kein Fenster (sonst kaeme es bei jedem Oeffnen wieder).
    /// </summary>
    private void FrHinweis()
    {
        if (OhneFenster || _frHinweisOffen || _updateHinweisOffen || Spielstaende.FrHinweisGezeigt(_s.Werte))
        {
            return;
        }
        var fr = _s.Verwaltung.Fachrichtung;
        if (!_s.Verwaltung.FrHinweisNoetig(_s.Werte) || !_s.Aendere(Spielstaende.FrHinweisMerken))
        {
            return;
        }
        _ = FrHinweisAsync(fr);
    }

    private async Task FrHinweisAsync(string fr)
    {
        _frHinweisOffen = true;
        try
        {
            await Dialog.Zeigen(Spielstaende.FrHinweisTitel, Spielstaende.FrHinweisText(fr), Spielstaende.FrHinweisKnopf);
        }
        finally
        {
            _frHinweisOffen = false;
        }
    }

    private async Task UpdateHinweisAsync()
    {
        _updateHinweisOffen = true;
        try
        {
            await Dialog.Zeigen(Charakter.UpdateTitel, Charakter.UpdateText, Charakter.UpdateKnopf);
        }
        finally
        {
            _updateHinweisOffen = false;
        }
    }

    /// <summary>Neuer Spielstand: gleich merken, dass er das Fenster nicht braucht.</summary>
    private void UpdateHinweisGezeigt()
    {
        if (_s.Verwaltung.Lauf is { } lauf && !Charakter.UpdateGezeigt(_s.Werte, lauf))
        {
            _s.Aendere(w => Charakter.UpdateMerken(w, lauf));
        }
    }

    private async Task PlatzLoeschenAsync(PyObjekt item)
    {
        if (await Dialog.Zeigen("Spielstand löschen", SpielAnsicht.LoeschFrage(item), "Abbrechen", "Ja") != 1)
        {
            return;
        }
        Verwalten(() => _s.Verwaltung.LaufLoeschen(Py.Str(item["lauf"])));
        _s.Verwaltung.Ablauf?.Freigeschaltet.Clear();
        Fortschritt();
    }

    private async Task PlatzUmbenennenAsync(PyObjekt item)
    {
        var platz = Py.Int(item["platz"]);
        var standard = Spielstaende.Standardname(platz);
        var name = Py.Str(item["name"]);
        var feld = Eingabe(name != standard ? name : "", standard, laenge: Spielstaende.NameMax);
        var inhalt = Stapel(10, [T(PyFormat.Prozent("Neuer Name für Platz %d (leer lassen = „%s“):", platz, standard), 14, "text_dim").Fuer(feld), feld]);
        if (await Dialog.Zeigen("Platz umbenennen", inhalt, "Abbrechen", "Speichern") == 1)
        {
            Verwalten(() => _s.Verwaltung.PlatzUmbenennen(platz, feld.Text));
            Zeichnen();
        }
    }

    // -- Spielfigur ----------------------------------------------------------

    /// <summary>
    /// Neue Figur anlegen (alles waehlbar, darueber Nicos Hinweistext) oder, seit Phase 12 Welle 1 (Nico 3b), der
    /// Kleiderschrank: Name, Plaetze, Hautton/Frisur/Haarfarbe gesperrt als Text (3a), der Rest waehlbar, darunter die
    /// gekaufte Kleidung. „Figur bearbeiten“ gibt es nach dem Anlegen nicht mehr.
    /// </summary>
    private IEnumerable<Control?> FigurBearbeiten(Spielstand stand)
    {
        var schrank = stand.Profil is not null;
        var profil = stand.Profil ?? new PyObjekt { { "name", "" }, { "aussehen", Aussehen.Voreinstellung() } };
        var aussehen = Aussehen.Normalisieren(Get(_entwurf, "aussehen") ?? profil["aussehen"]);
        Py.Setzen(_entwurf, "aussehen", aussehen);
        // A 1.62.0 (P12-861 E2): neue Figur bekommt Koerper Mann vorgewaehlt (waehlbar Mann/Frau); Vorschau als drehendes 3D-Modell
        if (!schrank && Aussehen.Wert(aussehen, "koerper") == "offen")
        {
            Py.Setzen(aussehen, "koerper", "mann");
        }
        var vorschau = new ContentControl { Content = new FigurDreh(aussehen), HorizontalAlignment = HorizontalAlignment.Center };
        var name = Eingabe(Get(_entwurf, "name") as string ?? Py.Str(profil["name"]), "Wie heißt deine Figur?",
            text => Py.Setzen(_entwurf, "name", text));
        var teile = new List<Control?> { vorschau, Label("Name"), name };
        if (schrank)
        {
            teile.Add(T(Charakter.Belegt(Charakter.Plaetze(stand)), 13, "accent", true));
        }
        // Phase 12 Welle 2 (Weisung P12-206): der Bart (nur C#) nach der Haarfarbe, wie die Haare nur beim Anlegen waehlbar
        var namen = SpielBilder.AussehenNamen.ToList();
        namen.Insert(namen.FindIndex(n => n.Teil == "haarfarbe") + 1, ("bart", Charakter.BartName));
        // A 1.62.0 (P12-861 E2): Koerper (nur beim Anlegen) und Kleidung des 3D-Modells (auch im Kleiderschrank)
        namen.Insert(0, ("koerper", Charakter.KoerperName));
        namen.Add(("kleidung", Charakter.KleidungName));
        foreach (var (teil, beschriftung) in namen)
        {
            var wahl = Aussehen.WahlFuer(teil);
            // A 1.64.0 (P12-879): am Schrank keine Farb- und Kleidungswahl; Kleidung aus dem Besitz in „Deine Kleidung“
            if (schrank && Charakter.SchrankFest.Contains(teil))
            {
                continue;
            }
            if (schrank && Charakter.GesperrteTeile.Contains(teil))
            {
                // gesperrt: nur der heutige Wert als Text (nicht bedienbar), unter der Haarfarbe der Satz zum Friseur
                teile.Add(Label(beschriftung + Charakter.GesperrtZusatz));
                teile.Add(T(teil == "haarfarbe" ? HaarName(aussehen)
                    : wahl.FirstOrDefault(w => w.Kennung == Aussehen.Wert(aussehen, teil)).Name ?? Aussehen.Wert(aussehen, teil), 14, "text", true));
                if (teil == Charakter.GesperrteTeile[^1])
                {
                    teile.Add(T(Charakter.Gesperrt, 12, "muted"));
                }
                continue;
            }
            teile.Add(Label(beschriftung));
            if (teil == "haarfarbe")
            {
                // A 1.62.0 (Weisungen P12-877/880): Haarfarbe frei (nur beim Anlegen), natuerliche Vorwahl und drei Farbspuren
                teile.AddRange(HaarWahl(aussehen));
                continue;
            }
            teile.Add(Pillen(wahl.Where(w => teil != "koerper" || w.Kennung != "offen").Select(w => (w.Kennung, w.Name)), Aussehen.Wert(aussehen, teil), wert =>
            {
                Py.Setzen(aussehen, teil, wert);
                vorschau.Content = new FigurDreh(aussehen);
            }));
        }
        var knoepfe = new List<Control?>
        {
            Knopf(stand.Profil is null ? "Los geht's" : "Speichern", () => FigurSpeichern(name.Text ?? "", aussehen)),
        };
        if (stand.Profil is not null)
        {
            knoepfe.Add(Knopf("Abbrechen", FigurAbbrechen, "ghost"));
        }
        else if (_s.Verwaltung.AktivAnzeige().Length > 0)
        {
            // Neuer Durchgang: zurueck zur Auswahl, ohne eine Figur anzulegen
            knoepfe.Add(Knopf("Platz wechseln", PlatzWechseln, "ghost"));
        }
        if (stand.Profil is null)
        {
            var gebaeude = Objekt(I["gebaeude"]);
            yield return Karte("Willkommen im Spiel", [
                T(Py.Str(Objekt(I["story"])["intro"]), 14, "text_soft"),
                T(PyFormat.Prozent("%s · Kunde: %s", gebaeude["firma"], gebaeude["kunde"]), 11, "muted"),
            ], "accent2");
            yield return Karte(Charakter.HinweisTitel, [T(Charakter.HinweisAnlegen, 14, "text")], "orange");
        }
        yield return Karte(schrank ? Charakter.Ueberschrift : "Deine Spielfigur", teile, "accent");
        if (schrank)
        {
            yield return OutfitSchrankKarte(stand);
        }
        if (schrank && stand.Kleider.Count > 0 && _s.Geschaefte is { } g)
        {
            yield return KleidungTragenKarte(stand, g);
        }
        if (stand.Profil is null && stand.Schwierigkeitsgrad is null)
        {
            yield return SchwierigkeitKarte();
        }
        yield return Reihe(knoepfe);
    }

    /// <summary>
    /// Phase 8 W5 (Weisung P8-8c, Nico 3a): gekaufte Kleidung je Slot anziehen oder ablegen ("nichts"), gilt sofort
    /// (eigener Schritt kleidung_getragen, unabhaengig von "Speichern").
    /// </summary>
    private Control KleidungTragenKarte(Spielstand stand, Geschaefte g)
    {
        const string ohne = "-";
        var angezogen = Kleidung.Angezogen(stand, g.Daten);
        var zeilen = new List<Control?>();
        foreach (var stelle in Kleidung.Stellen(g.Daten))
        {
            var eigene = Kleidung.Alle(g.Daten).Where(k => k.Slot == stelle.Id && stand.Kleider.ContainsKey(k.Id)).ToList();
            if (eigene.Count == 0)
            {
                continue;
            }
            zeilen.Add(Label(stelle.Name));
            var wahl = new List<(string, string)> { (ohne, Kleidung.Nichts) };
            wahl.AddRange(eigene.Select(k => (k.Id, k.Name)));
            zeilen.Add(Pillen(wahl, angezogen.TryGetValue(stelle.Id, out var traegt) ? traegt.Id : ohne,
                wert => KleidungAnziehen(stelle.Id, wert == ohne ? null : wert)));
        }
        return Karte(Kleidung.Ueberschrift, zeilen, "pink");
    }

    /// <summary>_difficulty_card: Schwierigkeitsgrad beim Spielstart (fest fuer den Durchgang).</summary>
    private Control SchwierigkeitKarte()
    {
        var stufen = Spielstaende.SchwierigkeitStufen(I);
        var texte = stufen.ToDictionary(s => Py.Str(s.Id), s => Py.Str(s.Text));
        if (!Py.Hat(_entwurf, "schwierigkeit"))
        {
            Py.Setzen(_entwurf, "schwierigkeit", Spielstaende.SchwierigkeitVoreinstellung(I));
        }
        var gewaehlt = Py.Str(_entwurf["schwierigkeit"]);
        var hinweis = T(texte.GetValueOrDefault(gewaehlt, ""), 13, "text_soft");
        var erste = texte.ContainsKey(gewaehlt) ? gewaehlt : Py.Str(stufen[0].Id);
        return Karte("Schwierigkeitsgrad", [
            Pillen(stufen.Select(s => (Py.Str(s.Id), Py.Str(s.Name))), erste, wert =>
            {
                Py.Setzen(_entwurf, "schwierigkeit", wert);
                hinweis.Text = texte.GetValueOrDefault(wert, "");
            }),
            hinweis,
            T("Gilt für den ganzen Spielstand. Ändern geht nur mit „Spielstand zurücksetzen“. Die Lernplattform ist davon nicht betroffen.", 12, "muted"),
        ], "accent2");
    }

    private void FigurSpeichern(string name, PyObjekt aussehen)
    {
        var neu = Stand.Profil is null;
        if (Tun(a => neu ? a.Profil(name, aussehen, Get(_entwurf, "schwierigkeit")) : a.AmSchrank(name, aussehen)) is null)
        {
            return;
        }
        if (neu)
        {
            // Phase 12 Welle 1 (Nico 5a): ein neuer Spielstand kennt die Regel schon, kein Fenster „Neu: Kleiderschrank“
            UpdateHinweisGezeigt();
        }
        _entwurf.Clear();
        Fortschritt();
    }

    private bool _koerperGefragt;

    /// <summary>
    /// A 1.62.0 (Weisung P12-861, B2P-30 F1 = a): alter Spielstand ohne Koerper der 3D-Figur: einmal je Sitzung fragen "Mann oder
    /// Frau?" (beide Figuren drehend zur Ansicht), die Wahl gilt dann fest (<see cref="Charakter.KoerperWaehlen"/>).
    /// </summary>
    public async Task KoerperFragen()
    {
        if (_koerperGefragt || Stand.Profil is not { } profil || !FigurWahl.KoerperOffen(profil["aussehen"] as PyObjekt))
        {
            return;
        }
        _koerperGefragt = true;
        PyObjekt Mit(string koerper)
        {
            var a = Aussehen.Normalisieren(profil["aussehen"]);
            Py.Setzen(a, "koerper", koerper);
            return a;
        }
        Control Wahl(string koerper, string name)
        {
            var schrift = T(name, 14, "text", true);
            schrift.TextAlignment = TextAlignment.Center;
            return Stapel(new FigurDreh(Mit(koerper), 200), schrift);
        }
        var beide = Reihe(Wahl("mann", Charakter.KoerperMann), Wahl("frau", Charakter.KoerperFrau));
        beide.HorizontalAlignment = HorizontalAlignment.Center;
        var inhalt = Stapel(10, [T(Charakter.KoerperFrage, 14, "text_soft"), beide]);
        var wahl = await Dialog.Zeigen(Charakter.KoerperFrageTitel, inhalt, Charakter.KoerperMann, Charakter.KoerperFrau);
        if (Tun(a => a.KoerperWaehlen(wahl == 1 ? "frau" : "mann")) is not null)
        {
            Fortschritt();
        }
    }

    /// <summary>Phase 12 Welle 1 (Nico 3b): Kleiderschrank oeffnen (Name, Aussehen ohne gesperrte Teile, Kleidung).</summary>
    private void KleiderschrankOeffnen()
    {
        if (Stand.Profil is null)
        {
            return;
        }
        _entwurf.Clear();
        Py.Setzen(_entwurf, "edit", true);
        _stapel.Clear();
        Zeichnen();
    }

    private void FigurAbbrechen()
    {
        _entwurf.Clear();
        Zeichnen();
    }

    /// <summary>Name der Haarfarbe: die natuerliche Vorwahl mit diesem Wert, sonst "Eigene Farbe".</summary>
    private static string HaarName(PyObjekt aussehen)
    {
        var hex = Haarfarben.Von(aussehen);
        return Haarfarben.Natuerlich.FirstOrDefault(n => string.Equals(n.Hex, hex, StringComparison.OrdinalIgnoreCase)).Name ?? HaarEigene;
    }

    /// <summary>Beschriftung einer freien Haarfarbe.</summary>
    public const string HaarEigene = "Eigene Farbe";

    /// <summary>
    /// A 1.62.0 (Weisung P12-877 Punkt 1): Haarfarbe frei waehlen, in der Bauart der Farbwahl der App: oben die natuerlichen Farben
    /// als Pillen (schnelle Vorwahl), darunter je Regler (Farbton 0..359, Saettigung und Helligkeit 0..100) ein Schieber in Stufen zu 1
    /// mit der Farbspur (P12-881 Fund 4: das ganze Spektrum); Loslassen setzt die Farbe (PC = Handy, Maus und Finger gleich), die Figur dreht sich mit der neuen Farbe.
    /// </summary>
    private IEnumerable<Control?> HaarWahl(PyObjekt aussehen)
    {
        var hex = Haarfarben.Von(aussehen);
        var gewaehlt = HaarName(aussehen);
        yield return Pillen(Haarfarben.Natuerlich.Select(n => (n.Name, n.Name)), gewaehlt, name =>
        {
            var n = Haarfarben.Natuerlich.First(x => x.Name == name);
            Haarfarben.Setzen(aussehen, n.Hex, n.Wahl);
            Neu();
        });
        var (h, sa, l) = Haarfarben.Hsl(hex);
        foreach (var (id, name, min, max) in Haarfarben.Kanaele)
        {
            var wert = id switch { "h" => h, "s" => sa, _ => l };
            yield return T(name + ": " + wert.ToString(System.Globalization.CultureInfo.InvariantCulture), 12, "muted");
            var kanal = id;
            yield return new Schieber
            {
                Min = min,
                Max = max,
                Wert = wert,
                Spur = [.. Haarfarben.Spur(kanal, hex).Select(s => s.Hex)],
                Name = name,
                Height = 34,
                Margin = new Thickness(0, 0, 0, 8),
                Geaendert = w =>
                {
                    var farbe = Haarfarben.Mit(kanal, hex, w);
                    Haarfarben.Setzen(aussehen, farbe, Haarfarben.NaechsteWahl(farbe));
                    Neu();
                },
            };
        }
    }
}
