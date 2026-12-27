using System.Globalization;
using System.Text.Json.Nodes;
using Godot;
using Json = Lernplattform.Core.Pruefung.Json;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Z = Lernplattform.GodotLernen.Seiten.Zeichnen;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>U3 (GU 72): Bewertung, Ergebnis, Übungsaufgabe und „am Stück“ wie Views/EchtFormatTeil(.AmStueck) der App.</summary>
internal sealed partial class EchtFormatTeil
{
    // -- Bewertung --------------------------------------------------------------------------------

    private void BewertungZeigen()
    {
        _leeren();
        Aktiv = true;
        Bewertet = true;
        var satz = _a.Satz!;
        var abschliessen = Knopf(PruefungTexte.BewertungAbschliessen, true);
        abschliessen.Pressed += () => _ = AbschliessenAsync();
        _summe = Text("", AppStil.Normal, true, "text");
        var kopf = AppStil.Stapel(10);
        kopf.AddChild(Lern(EchtTexte.BewertungAnleitung, AppStil.Klein, false, "text_soft"));
        var zeile = new NebenOderUnter(160, 14);
        zeile.AddChild(_summe);
        zeile.AddChild(abschliessen);
        kopf.AddChild(zeile);
        _koerper.AddChild(Kopf(PruefungTexte.BewertungTitel, BereichName, kopf));
        if (_reiter is Ausgang or Zeit)
        {
            _reiter = "1";
        }
        _reiterPillen = new PillenReihe(_p, Reiter(satz, mitZeitfrage: false), _reiter, w =>
        {
            _reiter = w;
            BewertungMalen();
            Oben();
        });
        _koerper.AddChild(_reiterPillen);
        _inhalt = AppStil.Stapel(14);
        _koerper.AddChild(_inhalt);
        BewertungMalen();
    }

    private void BewertungMalen()
    {
        var satz = _a.Satz!;
        var zustand = _a.Zustand!;
        Leeren(_inhalt!);
        var n = int.Parse(_reiter, CultureInfo.InvariantCulture);
        var aufgabe = satz.Aufgaben[n - 1];
        var inhalt = AppStil.Stapel(4);
        foreach (var teil in aufgabe.Teile)
        {
            var wertung = EchtBewertung.Teil(zustand, n, teil);
            inhalt.AddChild(Abstand(Teilkopf(teil), 16));
            inhalt.AddChild(Abstand(LernTeile.Beschriftung(PruefungTexte.DeineAntwort, _p), 6));
            var punkteZeile = teil.Punkte - teil.SelbstPunkte > 0
                ? Text(Beschriftungen.Einsetzen(EchtTexte.ProgrammPunkte, wertung.Programm, teil.Punkte - teil.SelbstPunkte),
                    AppStil.Klein, true, wertung.Programm == teil.Punkte - teil.SelbstPunkte ? "green" : "red")
                : null;
            if (teil.Antwort.Form == EchtSaetze.FormSchreibtischtest && ZweiSpalten)
            {
                // breit: Raster links (3 Teile), Musterloesung rechts (2 Teile), 14 dazwischen wie die App
                var links = AppStil.Stapel(4);
                links.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                links.SizeFlagsStretchRatio = 3;
                links.AddChild(EigeneAntwort(n, teil, zustand, wertung));
                if (punkteZeile is not null)
                {
                    links.AddChild(punkteZeile);
                }
                var rechts = AppStil.Stapel(4);
                rechts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                rechts.SizeFlagsStretchRatio = 2;
                rechts.AddChild(LernTeile.Beschriftung(EchtTexte.Musterloesung, _p));
                foreach (var z in teil.Loesung)
                {
                    rechts.AddChild(Tab(z, AppStil.Klein, "text_soft"));
                }
                var spalten = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                spalten.AddThemeConstantOverride("separation", 14);
                spalten.AddChild(links);
                spalten.AddChild(rechts);
                inhalt.AddChild(spalten);
                continue;
            }
            inhalt.AddChild(Neu2026(teil) ? Eigene2026(n, teil, zustand) : EigeneAntwort(n, teil, zustand, wertung));
            if (punkteZeile is not null)
            {
                inhalt.AddChild(punkteZeile);
            }
            inhalt.AddChild(Abstand(LernTeile.Beschriftung(teil.Antwort.Form == EchtSaetze.FormSchreibtischtest ? EchtTexte.Musterloesung : EchtTexte.Loesung, _p), 8));
            foreach (var z in teil.Loesung)
            {
                inhalt.AddChild(Tab(z, AppStil.Klein, "text_soft"));
            }
            if (teil.Antwort.Struktogramm is { } strukturMuster)
            {
                // eigene Zeichnung und Musterbild beschriftet untereinander
                var eigen = EchtStruktogramm.Laden(EchtBewertung.Antwort(zustand, EchtBewertung.Feld(n, teil.Nr, EchtBaukasten.Feld)));
                if (eigen.Eigenes)
                {
                    inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.EigeneZeichnungTitel, _p), 8));
                    inhalt.AddChild(Z.EchtBilder.Struktogramm(_p, eigen.Bloecke, EchtTexte.EigeneZeichnung + ": " + EchtTexte.StruktogrammName, _alsText));
                    inhalt.AddChild(Abstand(Zaehlung(EchtStruktogramm.Zaehlen(eigen.Bloecke, strukturMuster)), 8));
                }
                inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.Musterbild, _p), 8));
                inhalt.AddChild(Z.EchtBilder.Struktogramm(_p, strukturMuster, EchtTexte.Musterbild + ": " + EchtTexte.StruktogrammName, _alsText));
            }
            if (teil.Antwort.Muster is { } muster)
            {
                var bau = EchtBaukasten.Laden(muster.Art, teil.Antwort.Vorgabe,
                    EchtBewertung.Antwort(zustand, EchtBewertung.Feld(n, teil.Nr, EchtBaukasten.Feld)));
                if (bau.Eigenes)
                {
                    inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.EigeneZeichnungTitel, _p), 8));
                    inhalt.AddChild(Z.EchtBilder.Diagramm(_p, bau.Diagramm, EchtTexte.EigeneZeichnung + ": " + EchtZeichnung.Name(muster.Art), _alsText));
                    inhalt.AddChild(Abstand(Zaehlung(EchtBaukasten.Zaehlen(bau.Diagramm, muster)), 8));
                }
                inhalt.AddChild(Abstand(LernTeile.Beschriftung(EchtTexte.Musterbild, _p), 8));
                inhalt.AddChild(Z.EchtBilder.Diagramm(_p, muster, EchtTexte.Musterbild + ": " + EchtZeichnung.Name(muster.Art), _alsText));
            }
            Muster2026(inhalt, teil);
            if (EchtBewertung.HakenAnzahl(teil) > 0)
            {
                var selbst = Text("", AppStil.Klein, true, "text_soft");
                void SelbstZeigen()
                {
                    var w = EchtBewertung.Teil(_a.Zustand!, n, teil);
                    selbst.Text = Beschriftungen.Einsetzen(EchtTexte.SelbstPunkte, w.Erreicht - w.Programm, teil.SelbstPunkte);
                }
                var haken = EchtBewertung.Haken(zustand, EchtBewertung.Schluessel(n, teil.Nr));
                for (var i = 0; i < EchtBewertung.HakenAnzahl(teil); i++)
                {
                    var index = i;
                    var text = teil.Antwort.Form == EchtSaetze.FormAngaben
                        ? Beschriftungen.Einsetzen(EchtTexte.AngabeRichtig, i + 1, EchtTexte.PunkteText(EchtBewertung.HakenPunkte(teil, i)))
                        : Beschriftungen.Einsetzen(EchtTexte.HinweisPunkte, teil.Hinweise[i].Text, EchtTexte.PunkteText(teil.Hinweise[i].Punkte));
                    var wahl = PruefTeile.Haken(_p, text, AppStil.Klein, "text_soft", i < haken.Count && haken[i]);
                    wahl.Toggled += an =>
                    {
                        _a.Haken(n, teil, index, an);
                        SelbstZeigen();
                        SummeZeigen();
                    };
                    inhalt.AddChild(Abstand(wahl, 2));
                }
                SelbstZeigen();
                inhalt.AddChild(selbst);
            }
        }
        _inhalt!.AddChild(Kopf(Beschriftungen.Einsetzen(EchtTexte.AufgabeTitel, n, aufgabe.Titel), EchtTexte.PunkteText(aufgabe.Punkte), inhalt));
        SummeZeigen();
    }

    private static bool Neu2026(EchtTeil teil) => teil.Antwort.Form is EchtSaetze.FormSql or EchtSaetze.FormNetzplan or EchtSaetze.FormRelational
        or EchtSaetze.FormAchsen or EchtSaetze.FormSkizze || teil.Antwort.Sequenz is not null;

    // -- Pruefung 2026 (Format 7): neue Antwortformen ---------------------------------------------------

    private const string Feld2026 = EchtBewertung.Neu;

    private static EchtDatenbank SqlDatenbank(EchtTeil teil) => teil.Antwort.SqlDatenbank!;

    /// <summary>Eingabe einer neuen Form; <paramref name="bearbeitbar"/> = im Lauf, sonst nur zum Ansehen (Bewertung).</summary>
    private Control Eingabe2026(int n, EchtTeil teil, JsonObject zustand, bool bearbeitbar)
    {
        var a = teil.Antwort;
        var schluessel = EchtBewertung.Feld(n, teil.Nr, Feld2026);
        var text = EchtBewertung.Antwort(zustand, schluessel);
        void Geaendert()
        {
            _speichern.Stop();
            _speichern.Start();
        }
        Control teilNeu = a.Form switch
        {
            EchtSaetze.FormSql => new EchtSqlTeil(_p, SqlDatenbank(teil), text, bearbeitbar, Geaendert),
            EchtSaetze.FormNetzplan => new EchtNetzplanTeil(_p, a.Projektnetz!, text, bearbeitbar, Geaendert),
            EchtSaetze.FormRelational => new EchtRelationalTeil(_p, a.RelationalVorgabe, text, bearbeitbar, Geaendert),
            EchtSaetze.FormAchsen => new EchtAchsenTeil(_p, a.Achsen!, text, bearbeitbar, Geaendert),
            EchtSaetze.FormSkizze => new EchtSkizzeTeil(_p, a.Skizze!, text, bearbeitbar, Geaendert),
            _ => new EchtSequenzTeil(_p, a.SequenzVorgabe ?? new EchtSequenz(a.Sequenz!.Teilnehmer, [], []), text, bearbeitbar, Geaendert),
        };
        if (bearbeitbar)
        {
            _neu2026[schluessel] = (IEchtEingabe2026)teilNeu;
        }
        return teilNeu;
    }

    private VBoxContainer Eingabe2026Bauen(int n, EchtTeil teil, JsonObject zustand)
    {
        var feld = AppStil.Stapel(6);
        if (teil.Antwort.Form is EchtSaetze.FormSkizze or EchtSaetze.FormZeichnen)
        {
            var papier = EchtBewertung.Feld(n, teil.Nr, Papier);
            feld.AddChild(Option(teil.Antwort.Form == EchtSaetze.FormSkizze ? "Auf Papier skizziert" : EchtTexte.Gezeichnet, null,
                EchtBewertung.Antwort(zustand, papier).Length > 0, an =>
                {
                    _a.Festhalten([(papier, an ? TrainerTexte.Ja : "")]);
                    FortschrittZeigen();
                }));
        }
        feld.AddChild(Eingabe2026(n, teil, zustand, _a.ImLauf));
        return feld;
    }

    /// <summary>Eigene Antwort einer neuen Form auf der Bewertungsseite: das, was man gebaut hat, und was das Programm zaehlt.</summary>
    private MarginContainer Eigene2026(int n, EchtTeil teil, JsonObject zustand)
    {
        var a = teil.Antwort;
        var liste = AppStil.Stapel(6);
        var text = EchtBewertung.Antwort(zustand, EchtBewertung.Feld(n, teil.Nr, Feld2026));
        if (EchtBewertung.Antwort(zustand, EchtBewertung.Feld(n, teil.Nr, Papier)).Length > 0)
        {
            liste.AddChild(Lern("Auf Papier gezeichnet.", AppStil.Normal, false, "text_soft"));
        }
        if (text.Length == 0)
        {
            liste.AddChild(Lern(PruefungTexte.KeineAntwort, AppStil.Normal, false, "text_soft"));
        }
        else if (a.Form == EchtSaetze.FormSql)
        {
            liste.AddChild(Tab(text, AppStil.Normal, "text"));
            var richtig = EchtSql.Richtig(a.Sql!, SqlDatenbank(teil), text);
            liste.AddChild(Lern(richtig ? "✓ Ergebnis gleich dem Muster" : "✗ Ergebnis anders als das Muster", AppStil.Normal, true,
                richtig ? "green" : "red"));
            var e = EchtSql.Ausfuehren(SqlDatenbank(teil), text);
            if (e.Gelungen && e.Spalten.Count > 0)
            {
                Z.EchtBild.Farbwelt = _p;
                liste.AddChild(new Z.Bildkasten(_p, Z.TabelleBild.Aus(e)));
            }
        }
        else
        {
            liste.AddChild(Eingabe2026(n, teil, zustand, false));
        }
        return Umrandet(liste);
    }

    /// <summary>Musterbild der neuen Formen (unter der Loesung).</summary>
    private void Muster2026(VBoxContainer inhalt, EchtTeil teil)
    {
        var a = teil.Antwort;
        Z.EchtBild.Farbwelt = _p;
        Control? muster = a.Form switch
        {
            EchtSaetze.FormSql when EchtSql.Ausfuehren(SqlDatenbank(teil), a.Sql!.Muster) is { Gelungen: true, Spalten.Count: > 0 } e
                => new Z.Bildkasten(_p, Z.TabelleBild.Aus(e)),
            EchtSaetze.FormNetzplan => Z.EchtBilder2026.Projektnetz(_p, a.Projektnetz!, EchtTexte.Musterbild, _alsText),
            EchtSaetze.FormAchsen => Z.EchtBilder2026.Achsen(_p, a.Achsen!.Muster, EchtTexte.Musterbild, _alsText),
            _ when a.Sequenz is { } s => Z.EchtBilder2026.Sequenz(_p, s, EchtTexte.Musterbild, _alsText),
            _ => null,
        };
        if (muster is not null)
        {
            inhalt.AddChild(Abstand(LernTeile.Beschriftung(a.Form == EchtSaetze.FormSql ? "Ergebnis des Musters" : EchtTexte.Musterbild, _p), 8));
            inhalt.AddChild(muster);
        }
    }

    /// <summary>Was das Programm an der eigenen Zeichnung gezaehlt hat (gruen/rot, mit Zeichen fuer Farbenblinde) wie die App.</summary>
    private PanelContainer Zaehlung(IReadOnlyList<EchtZaehlung> zeilen)
    {
        var liste = AppStil.Stapel(4);
        liste.AddChild(LernTeile.Beschriftung(EchtTexte.ProgrammZaehlt, _p));
        foreach (var z in zeilen)
        {
            liste.AddChild(Lern((z.Ok ? "✓ " : "✗ ") + z.Text, AppStil.Klein, true, z.Ok ? "green" : "red"));
        }
        liste.AddChild(Lern(EchtTexte.ZaehlHinweis, AppStil.Klein, false, "muted"));
        return Kasten(liste, 12, 12, 10);
    }

    /// <summary>Border der App um eine eigene Antwort: card_alt, Rand 1, Ecken 8, innen 10/8, aussen 4 oben und unten.</summary>
    private MarginContainer Umrandet(Control liste)
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_bottom", 4);
        rand.AddChild(Kasten(liste, 8, 10, 8));
        return rand;
    }

    private Control EigeneAntwort(int n, EchtTeil teil, JsonObject zustand, EchtTeilwertung wertung)
    {
        var a = teil.Antwort;
        var liste = AppStil.Stapel(4);
        void Zeigen(string wert) => liste.AddChild(Lern(wert.Length > 0 ? wert : PruefungTexte.KeineAntwort, AppStil.Normal, false, "text_soft"));
        void Bewertet(string name, string wert, bool richtig, string erwartet)
        {
            var zeile = AppStil.Stapel(2);
            zeile.AddChild(Lern(name + ": " + (wert.Length > 0 ? wert : EchtTexte.Leer) + " · " + (richtig ? EchtTexte.Richtig : EchtTexte.Falsch),
                AppStil.Normal, true, richtig ? "green" : "red"));
            if (!richtig)
            {
                zeile.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.ErwarteteWerte, erwartet), AppStil.Klein, false, "muted"));
            }
            liste.AddChild(zeile);
        }
        string Wert(string feld) => EchtBewertung.Antwort(zustand, EchtBewertung.Feld(n, teil.Nr, feld));
        if (a.Form == EchtSaetze.FormSchreibtischtest)
        {
            // das Raster selbst, jedes Kaestchen gruen oder rot, darunter die Legende (wie die App)
            var raster = AppStil.Stapel(6);
            raster.AddChild(new EchtSchreibtischTeil(_p, a, (z, s) => Wert(EchtBewertung.Zelle(z, s)), null, wertung.Felder, "card_alt"));
            var art = a.Schritte.Any(s => s.Punkte is not null)
                ? EchtTexte.SchreibtischJeSchritt
                : Beschriftungen.Einsetzen(EchtTexte.SchreibtischJeZelle,
                    EchtTexte.PunkteText(a.Schritte.SelectMany(s => s.Werte).FirstOrDefault(c => c.Offen)?.Punkte ?? 1));
            raster.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.SchreibtischLegende, art), AppStil.Klein, false, "muted"));
            return raster;
        }
        switch (a.Form)
        {
            case EchtSaetze.FormZeilen:
                Zeigen(Wert(EchtBewertung.Text));
                break;
            case EchtSaetze.FormAngaben:
                for (var i = 1; i <= teil.Angaben; i++)
                {
                    Zeigen(Beschriftungen.Einsetzen(EchtTexte.AngabeFeld, i) + ": " + Wert(EchtBewertung.Angabe(i)));
                }
                break;
            case EchtSaetze.FormRechnen:
                Zeigen(Wert(EchtBewertung.Weg));
                var erwartet = Zahl(a.Ergebnis) + (a.ErsatzErgebnis is { } ersatz ? " / " + Zahl(ersatz) : "");
                Bewertet(ErgebnisName(a), Wert(EchtBewertung.Ergebnis), wertung.Felder[0], erwartet);
                break;
            case EchtSaetze.FormTabelle:
                var k = 0;
                for (var z = 0; z < a.Tabelle.Count; z++)
                {
                    for (var s = 0; s < a.Tabelle[z].Count; s++)
                    {
                        if (a.Tabelle[z][s] is { Offen: true } zelle)
                        {
                            var name = (a.Tabelle[z][0].Fest ?? Nummer(z + 1)) + ", " + a.Spalten[s];
                            Bewertet(name, Wert(EchtBewertung.Zelle(z, s)), wertung.Felder[k++], zelle.Loesung[0]);
                        }
                    }
                }
                break;
            case EchtSaetze.FormLuecke:
                for (var f = 0; f < a.Felder.Count; f++)
                {
                    Bewertet(a.Felder[f].Name, Wert(EchtBewertung.Luecke(f)), wertung.Felder[f], a.Felder[f].Loesung[0]);
                }
                break;
            case EchtSaetze.FormZeichnen:
                Zeigen(Wert(Papier).Length > 0 ? EchtTexte.Gezeichnet : EchtTexte.NichtGezeichnet);
                if (Wert(EchtBaukasten.Feld).Length > 0)
                {
                    Zeigen(EchtTexte.ImBaukasten);
                }
                break;
            case EchtSaetze.FormAuswahl:
                var gewaehlt = EchtBewertung.Gewaehlt(zustand, n, teil.Nr);
                foreach (var i in gewaehlt.Order().Where(i => i < a.Optionen.Count))
                {
                    Zeigen("✓ " + a.Optionen[i]);
                }
                Bewertet(EchtTexte.Antwort, gewaehlt.Count.ToString(CultureInfo.InvariantCulture), wertung.Felder[0],
                    string.Join("; ", a.Richtig.Select(i => a.Optionen[i])));
                break;
        }
        return Umrandet(liste);
    }

    private static string Zahl(double wert) => wert.ToString("0.####", CultureInfo.GetCultureInfo("de-DE"));

    private void SummeZeigen()
    {
        if (_summe is not null)
        {
            _summe.Text = _a.Zwischenstand();
        }
    }

    private async Task AbschliessenAsync()
    {
        if (_a.Zustand is not { } zustand
            || await Frage(PruefungTexte.BewertungAbschliessen, PruefungTexte.AbschliessenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0)
        {
            return;
        }
        if (_a.Zustand == zustand)
        {
            await SchrittAsync(_a.Abschliessen());
        }
    }

    // -- Ergebnis ---------------------------------------------------------------------------------

    private void ErgebnisZeigen(string art, EchtErgebnis ergebnis)
    {
        _leeren();
        Aktiv = true;
        var probe = Probe2026.IstProbe(art) ? Probe2026.Angaben(ergebnis.Daten) : null;
        var uebung = Uebung2026.IstUebung(art) || probe is not null;
        var bereich = probe is { } p ? p.Bereich : uebung && Zustand.UebungBestand.Aufgabe(Json.Text(ergebnis.Daten["satz"])) is { } u
            ? UebungBereich(u.Fachrichtung, u.Bereich) : EchtArten.Bereich(art)!;
        var gesamt = ergebnis.Aufgaben.Sum(a => a.Hoechst);
        var punkte = AppStil.Text(uebung ? Beschriftungen.Einsetzen(EchtTexte.UebungErgebnis, ergebnis.Punkte, gesamt)
                : Beschriftungen.Einsetzen(PruefungTexte.PunkteMuster, Nummer(ergebnis.Punkte)), 30, true,
            uebung ? F(ergebnis.Punkte * 2 < gesamt ? "red" : "green") : LernTeile.Farbe(_p, Gesamtstand.Notenfarbe(ergebnis.Punkte)));
        punkte.AutowrapMode = TextServer.AutowrapMode.Off;
        var reihe = AppStil.Umbruch(0, 0);
        var punkteRand = new MarginContainer();
        punkteRand.AddThemeConstantOverride("margin_right", 18);
        punkteRand.AddChild(punkte);
        reihe.AddChild(punkteRand);
        Control note;
        if (uebung)
        {
            var h = new HBoxContainer();
            h.AddThemeConstantOverride("separation", 8);
            h.AddChild(AppStil.Zeile(Beschriftungen.Einsetzen(EchtTexte.ProzentWert, Uebung2026.Prozent(ergebnis.Punkte, gesamt)), AppStil.Normal, true, F("text")));
            h.AddChild(AppStil.Zeile(EchtTexte.UebungTrenner, AppStil.Normal, true, F("text")));
            h.AddChild(AppStil.Zeile(EchtTexte.UebungOhneNote, AppStil.Normal, true, F("text")));
            note = h;
        }
        else
        {
            note = AppStil.Zeile(Beschriftungen.Einsetzen(PruefungTexte.NoteDauer, Navigation.NoteKurz, ergebnis.Note, Klausur.Zeittext(ergebnis.Dauer)),
                AppStil.Normal, true, F("text"));
        }
        var noteRand = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        noteRand.AddThemeConstantOverride("margin_bottom", 6);
        noteRand.AddChild(note);
        reihe.AddChild(noteRand);
        _koerper.AddChild(Kopf(PruefungTexte.ErgebnisTitel, probe is not null ? Beschriftungen.Einsetzen(EchtTexte.ProbeKopf, bereich.Name) : bereich.Name, reihe));
        var balken = AppStil.Stapel(8);
        for (var i = 0; i < ergebnis.Aufgaben.Count; i++)
        {
            var (titel, erreicht, hoechst) = ergebnis.Aufgaben[i];
            var farbe = erreicht * 2 < hoechst ? "red" : "green";
            var stapel = AppStil.Stapel(4);
            var kopfZeile = new TitelUndWert(160);
            kopfZeile.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.AufgabeTitel, i + 1, titel), AppStil.Klein, false, "text_soft"));
            kopfZeile.AddChild(AppStil.Zeile(Beschriftungen.Einsetzen(EchtTexte.AufgabePunkte, erreicht, hoechst), AppStil.Klein, true, F(farbe)));
            stapel.AddChild(kopfZeile);
            var b = new ProgressBar { MinValue = 0, MaxValue = Math.Max(1, hoechst), Value = erreicht, ShowPercentage = false, CustomMinimumSize = new Vector2(40, 8) };
            LernTeile.Balken(b, _p, farbe);
            stapel.AddChild(b);
            balken.AddChild(stapel);
        }
        _koerper.AddChild(Kopf(EchtTexte.ErgebnisAufgaben, EchtTexte.ErgebnisAufgabenUntertitel, balken));
        var zurueck = Knopf(uebung && probe is null ? EchtTexte.UebungZurListe : PruefungTexte.ZurAuswahl, false);
        zurueck.Pressed += () =>
        {
            if (uebung && _zurListe is { } liste)
            {
                liste();
            }
            else
            {
                _zurAuswahl();
            }
        };
        _koerper.AddChild(zurueck);
    }

    // -- Übungsaufgabe im Format 2026 --------------------------------------------------------------

    /// <summary>Übungsaufgabe zeigen: ihr offener Stand geht weiter; eine andere offene wird nach Rueckfrage verworfen.</summary>
    internal async Task UebungStartenAsync(Uebungsaufgabe aufgabe, Action zurListe)
    {
        _zurListe = zurListe;
        _a = _uebung;
        if (_uebung.Laeuft)
        {
            var offen = new EchtAblage(() => Zustand.Einstellungen.Laden(), Zustand.Aendere, Uebung2026.Ablage).Laden();
            var kennung = Json.Text(offen?["satz"]);
            if (kennung == aufgabe.Kennung || Zustand.UebungBestand.Aufgabe(kennung) is not { } andere)
            {
                if (kennung == aufgabe.Kennung)
                {
                    await SchrittAsync(_uebung.Zeigen());
                    return;
                }
            }
            else if (await Frage(EchtTexte.UebungOffenTitel, Beschriftungen.Einsetzen(EchtTexte.UebungVerwerfen, andere.Aufgabe.Titel),
                         TrainerTexte.Ja, TrainerTexte.Nein) != 0)
            {
                zurListe();
                return;
            }
            _uebung.Zeigen();
            _uebung.Abbrechen();
        }
        _a = _uebung;
        await SchrittAsync(_uebung.Starten(aufgabe.Satz, Uebung2026.Art));
    }

    private void UebungZurListe()
    {
        Festhalten();
        _takt.Stop();
        _zurListe?.Invoke();
    }

    // -- K4: Ganze AP2 am Stück --------------------------------------------------------------------

    private JsonObject? _amStueckFertig;
    private DateTimeOffset _amStueckEnde;

    private void AmStueckBereichMerken(JsonObject stand, string art, EchtErgebnis ergebnis)
    {
        if (EchtArten.Bereich(art) is not { } bereich)
        {
            return;
        }
        var aufgaben = new JsonArray([.. ergebnis.Aufgaben.Select(a => (JsonNode?)new JsonArray(a.Titel, a.Erreicht, a.Hoechst))]);
        EchtAmStueck.ErgebnisMerken(stand, bereich.Rolle, ergebnis.Punkte, ergebnis.Note, ergebnis.Dauer,
            Json.Text(ergebnis.Daten["satz"]) ?? "", new JsonObject { ["art"] = art, ["aufgaben"] = aufgaben });
        _amStueck.Speichern(stand);
    }

    private void AmStueckAbschliessen(JsonObject stand)
    {
        _amStueckFertig = stand;
        _amStueckEnde = DateTimeOffset.Now;
        _amStueck.Loeschen();
    }

    /// <summary>Karte „Ganze AP2 am Stück · Ergebnis“ oder null.</summary>
    internal PanelContainer? AmStueckErgebnisKarte()
    {
        if (_amStueckFertig is not { } stand)
        {
            return null;
        }
        var fachrichtung = Fachrichtung.Nach(Json.Text(stand["fachrichtung"]) ?? Zustand.Sicht);
        var s = AppStil.Stapel(6);
        var datum = _amStueckEnde.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        s.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.AmStueckAbgeschlossen, datum, EchtAmStueck.DauerText(EchtAmStueck.ErgebnisDauer(stand))),
            AppStil.Mittel, true, "text"));
        var knoepfe = AppStil.Umbruch();
        for (var i = 0; i < EchtAmStueck.Teile.Count; i++)
        {
            var teil = EchtAmStueck.Teile[i];
            if (EchtAmStueck.ErgebnisVon(stand, teil) is not { } e)
            {
                continue;
            }
            var punkte = Json.Zahl(e["punkte"]) ?? 0;
            string name, angabe, kurz;
            if (teil == EchtAmStueck.Wiso)
            {
                name = EchtTexte.AmStueckWisoName;
                angabe = Beschriftungen.Einsetzen(EchtTexte.AmStueckRichtig, (int)(Json.Zahl(e["richtig"]) ?? 0), (int)(Json.Zahl(e["aufgaben"]) ?? 0));
                kurz = EchtTexte.AmStueckWisoKurz;
            }
            else
            {
                name = Beschriftungen.Einsetzen(EchtTexte.AmStueckBereich, i + 1, fachrichtung.Bereich(teil).Name.Replace("AP2 · ", "", StringComparison.Ordinal));
                angabe = SatzAngabe(fachrichtung, teil, Json.Text(e["satz"]));
                kurz = Beschriftungen.Einsetzen(EchtTexte.AmStueckBereichKurz, i + 1);
            }
            var z = AppStil.Stapel(1);
            z.AddChild(Lern(name, AppStil.Normal, true, "text"));
            z.AddChild(Lern(angabe, AppStil.Klein, false, "muted"));
            var r = AppStil.Stapel(1);
            var rp = AppStil.Zeile(Beschriftungen.Einsetzen(EchtTexte.AmStueckPunkte, Core.Mathe.PythonRunden.PunkteText(punkte)), AppStil.Normal, true,
                LernTeile.Farbe(_p, Gesamtstand.Notenfarbe(punkte)));
            rp.HorizontalAlignment = HorizontalAlignment.Right;
            r.AddChild(rp);
            var rn = AppStil.Zeile(Beschriftungen.Einsetzen(EchtTexte.AmStueckNote, Core.Lernen.Trainer.Note(punkte)), AppStil.Klein, false, F("text_soft"));
            rn.HorizontalAlignment = HorizontalAlignment.Right;
            r.AddChild(rn);
            var neben = new NebenOderUnter(260, 10);
            neben.AddChild(z);
            neben.AddChild(r);
            s.AddChild(Kasten(neben, 12, 14, 10, rand: false));
            var ansehen = Knopf(Beschriftungen.Einsetzen(EchtTexte.AmStueckAnsehen, kurz), knoepfe.GetChildCount() == 0);
            var teilName = teil;
            ansehen.Pressed += () => AmStueckAnsehen(teilName);
            knoepfe.AddChild(ansehen);
        }
        s.AddChild(Lern(EchtTexte.AmStueckErgebnisHinweis, AppStil.Klein, false, "text_soft"));
        s.AddChild(knoepfe);
        return Kopf(EchtTexte.AmStueckErgebnisTitel, null, s, "pink");
    }

    private string SatzAngabe(Fachrichtung fachrichtung, string rolle, string? kennung)
    {
        var saetze = (_probeBestand ?? Zustand.EchtBestand).Fuer(rolle, fachrichtung.Id);
        for (var i = 0; i < saetze.Count; i++)
        {
            if (saetze[i].Kennung == kennung)
            {
                return Pruefungsteile.SatzName(i + 1, saetze[i].Aufgaben.Select(a => a.Titel));
            }
        }
        return kennung ?? "";
    }

    private void AmStueckAnsehen(string teil)
    {
        if (_amStueckFertig is not { } stand || EchtAmStueck.ErgebnisVon(stand, teil) is not { } e)
        {
            return;
        }
        var punkte = (int)(Json.Zahl(e["punkte"]) ?? 0);
        var note = Json.Text(e["note"]) ?? Core.Lernen.Trainer.Note(punkte);
        if (teil == EchtAmStueck.Wiso)
        {
            if (Zustand.WisoSaetze.FirstOrDefault(s => s.Kennung == Json.Text(e["satz"])) is not { } satz)
            {
                return;
            }
            _leeren();
            Aktiv = true;
            var ansicht = new Wiso2026Teil(_p, _koerper, satz, WisoBogen.Aus(satz, e[Wiso2026Ablauf.BogenSchluessel] as JsonObject), Zustand.Sicht)
            {
                Bewertet = true,
            };
            ansicht.Zeigen(Wiso2026Teil.ReiterBogen, 1);
            var zurueck = Knopf(PruefungTexte.ZurAuswahl, false);
            zurueck.Pressed += () => _zurAuswahl();
            _koerper.AddChild(zurueck);
            return;
        }
        var aufgaben = (e["aufgaben"] as JsonArray ?? []).OfType<JsonArray>()
            .Select(a => (Json.Text(a[0]) ?? "", (int)(Json.Zahl(a[1]) ?? 0), (int)(Json.Zahl(a[2]) ?? 0))).ToList();
        ErgebnisZeigen(Json.Text(e["art"])!, new EchtErgebnis(punkte, note, (long)(Json.Zahl(e["dauer"]) ?? 0), aufgaben, new JsonObject()));
    }

    /// <summary>Meldungen der Ladepruefung der Saetze dieser Fachrichtung (nie still leer): je Bereich eine rote Zeile.</summary>
    internal IEnumerable<Control> FehlerKarten(Fachrichtung fachrichtung)
    {
        var bestand = _probeBestand ?? Zustand.EchtBestand;
        var inhalt = AppStil.Stapel(4);
        foreach (var rolle in new[] { EchtSaetze.Ap1, EchtSaetze.B1, EchtSaetze.B2 })
        {
            foreach (var fehler in bestand.FehlerFuer(rolle, fachrichtung.Id))
            {
                inhalt.AddChild(Lern(Beschriftungen.Einsetzen(EchtTexte.FehlerHinweis, fehler.Kennung + ": " + fehler.Meldung), AppStil.Klein, false, "red"));
            }
        }
        if (inhalt.GetChildCount() > 0)
        {
            yield return Kopf(EchtTexte.KarteTitel, EchtTexte.KarteUntertitel, inhalt);
        }
        else
        {
            inhalt.QueueFree();
        }
    }

    // -- WiSo 2026 (wie EchtFormatTeil.Wiso der App) ---------------------------------------------------------------
    // Einzeln (Zeile „Prüfung“ unter WiSo) oder als dritter Teil von „Ganze AP2 am Stück“. Ansicht Wiso2026Teil, Ablauf
    // Wiso2026Ablauf (Core): Uhr 60 min ohne Pause, jede Eingabe festgehalten, Abgabe bucht EINE Zeile unter echt_wiso, danach die
    // Auswertung (einzeln) bzw. weiter „am Stück“.

    private readonly Wiso2026Ablage _wiso = new(() => Zustand.Einstellungen.Laden(), Zustand.Aendere);
    private Godot.Timer? _wisoTakt;
    private Wiso2026Teil? _wisoTeil;
    private WisoSatz? _wisoSatz;
    private JsonObject? _wisoStand;
    private bool _wisoAbgeben;

    /// <summary>Laeuft eine WiSo-Pruefung 2026 (gespeichert)?</summary>
    private bool WisoLaeuft => _wiso.Laden() is not null;

    /// <summary>Gezeigte WiSo-Ansicht (fuer die Proben).</summary>
    internal Wiso2026Teil? WisoAnsicht => _wisoTeil;

    private Godot.Timer WisoTakt()
    {
        if (_wisoTakt is null)
        {
            _wisoTakt = new Godot.Timer { WaitTime = 1 };
            _wirt.AddChild(_wisoTakt);
            _wisoTakt.Timeout += WisoTicken;
        }
        return _wisoTakt;
    }

    /// <summary>Einzeln aus dem Pruefungsteil WiSo: naechster Satz nach Rueckfrage.</summary>
    internal async Task WisoEinzelnAsync()
    {
        if (_andereLaeuft() || _pruefung.Laeuft || _amStueck.Laden() is not null)
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AndereLaeuft, Dialoge.Ok);
            return;
        }
        if (WisoLaeuft)
        {
            WisoZeigen();
            return;
        }
        if (Wiso2026Ablauf.NaechsterSatz(Zustand.WisoSaetze, Gesamtstand.Verlauf(Zustand.Lernstand)) is not { } satz)
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.WisoOhneSatz, Dialoge.Ok);
            return;
        }
        if (await Frage(PruefungTexte.StartTitel, Beschriftungen.Einsetzen(EchtTexte.WisoFrage, satz.Firma, WisoLader.Minuten),
                TrainerTexte.Ja, TrainerTexte.Nein) != 0 || _andereLaeuft() || _pruefung.Laeuft || WisoLaeuft)
        {
            return;
        }
        _amStueckFertig = null;
        await WisoNeuAsync(satz);
    }

    /// <summary>K3: dritter Teil „am Stück“ (ohne eigene Rueckfrage, die kam beim Start von „am Stück“).</summary>
    private async Task<bool> WisoAmStueckAsync()
    {
        if (WisoLaeuft)
        {
            WisoZeigen();
            return true;
        }
        if (Wiso2026Ablauf.NaechsterSatz(Zustand.WisoSaetze, Gesamtstand.Verlauf(Zustand.Lernstand)) is not { } satz)
        {
            return false;
        }
        await WisoNeuAsync(satz, amStueck: true);
        return true;
    }

    private async Task WisoNeuAsync(WisoSatz satz, bool amStueck = false)
    {
        if (!_wiso.Speichern(Wiso2026Ablauf.Neu(satz, DateTimeOffset.Now, amStueck)))
        {
            await Frage(Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, Dialoge.Ok);
            return;
        }
        WisoZeigen();
    }

    /// <summary>Gespeicherten WiSo-Lauf zeigen (auch nach Neustart); false = keiner oder Satz fehlt (dann entfernt).</summary>
    private bool WisoZeigen()
    {
        if (_wiso.Laden() is not { } stand)
        {
            return false;
        }
        if (Zustand.WisoSaetze.FirstOrDefault(s => s.Kennung == Wiso2026Ablauf.SatzKennung(stand)) is not { } satz)
        {
            _wiso.Loeschen();
            _ = Frage(KartenTexte.HinweisTitel, EchtTexte.SatzEntfernt, Dialoge.Ok);
            return false;
        }
        _leeren();
        Aktiv = true;
        _wisoStand = stand;
        _wisoSatz = satz;
        var teil = _wisoTeil = new Wiso2026Teil(_p, _koerper, satz, Wiso2026Ablauf.Bogen(satz, stand), Zustand.Sicht)
        {
            Uhr = Wiso2026Ablauf.UhrText(Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now)),
        };
        teil.Geaendert += bogen =>
        {
            if (_wisoStand is { } s && ReferenceEquals(teil, _wisoTeil))
            {
                Wiso2026Ablauf.Festhalten(s, bogen);
                _wiso.Speichern(s);
            }
        };
        teil.Abgegeben += bogen =>
        {
            if (_wisoStand is { } s && ReferenceEquals(teil, _wisoTeil))
            {
                Wiso2026Ablauf.Festhalten(s, bogen);
            }
            _ = WisoAbgebenAsync(auto: false);
        };
        teil.Abgebrochen += () => _ = WisoAbbrechenAsync();
        teil.Zeigen(Wiso2026Teil.ReiterHinweise, 1);
        WisoTakt().Start();
        return true;
    }

    private void WisoTicken()
    {
        if (_wisoStand is not { } stand || _wisoTeil is not { } teil)
        {
            _wisoTakt?.Stop();
            return;
        }
        var rest = Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now);
        teil.UhrZeigen(Wiso2026Ablauf.UhrText(rest));
        if (rest <= 0)
        {
            _ = WisoAbgebenAsync(auto: true);
        }
    }

    private async Task WisoAbgebenAsync(bool auto)
    {
        if (_wisoAbgeben || _wisoStand is not { } stand || _wisoSatz is not { } satz || _wisoTeil is not { } teil)
        {
            return;
        }
        _wisoAbgeben = true;
        try
        {
            if (!auto && await Frage(PruefungTexte.AbgebenTitel, PruefungTexte.AbgebenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
                && Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now) > 0)
            {
                return;
            }
            if (!ReferenceEquals(stand, _wisoStand))
            {
                return;
            }
            auto = auto || Wiso2026Ablauf.Rest(stand, DateTimeOffset.Now) <= 0;
            _wisoTakt?.Stop();
            if (!Wiso2026Ablauf.Buchen(Zustand.Schreiber, satz, stand, DateTimeOffset.Now))
            {
                // nichts gebucht: der Lauf bleibt stehen, ein neuer Versuch bucht nicht doppelt (Kennung)
                await Frage(KartenTexte.HinweisTitel, TrainerTexte.NichtGespeichert, Dialoge.Ok);
                _wisoTakt?.Start();
                return;
            }
            _wiso.Loeschen();
            _wisoStand = null;
            if (auto)
            {
                await Frage(PruefungTexte.ZeitTitel, EchtTexte.WisoZeitUm, Dialoge.Ok);
            }
            if (Wiso2026Ablauf.AmStueck(stand))
            {
                _wisoTeil = null;
                AmStueckWisoMerken(satz, stand, DateTimeOffset.Now);      // K4: Ergebnis fuer die Karte
                await AmStueckTeilAbgegebenAsync(new JsonObject
                {
                    ["art"] = WisoLader.Art,
                    ["satz"] = satz.Kennung,
                    ["dauer"] = Math.Min(WisoLader.Minuten * 60L, Wiso2026Ablauf.Vergangen(stand, DateTimeOffset.Now)),
                });
                return;
            }
            // einzeln: Auswertung des Loesungsbogens (vom Programm), darunter zurueck
            teil.Bewertet = true;
            teil.Zeigen(Wiso2026Teil.ReiterBogen, 1);
            var zurueck = Knopf(EchtTexte.WisoZurueck, false);
            zurueck.Pressed += WisoBeenden;
            _koerper.AddChild(zurueck);
        }
        finally
        {
            _wisoAbgeben = false;
        }
    }

    /// <summary>K4: WiSo gebucht: Ergebnis im Stand „am Stück“ merken.</summary>
    private void AmStueckWisoMerken(WisoSatz satz, JsonObject wisoStand, DateTimeOffset jetzt)
    {
        if (_amStueck.Laden() is not { } stand)
        {
            return;
        }
        var (punkte, note, dauer, daten) = Wiso2026Ablauf.Ergebnis(satz, wisoStand, jetzt);
        var d = (JsonObject)JsonNode.Parse(daten)!;
        EchtAmStueck.ErgebnisMerken(stand, EchtAmStueck.Wiso, punkte, note, dauer, satz.Kennung,
            new JsonObject { ["art"] = WisoLader.Art, ["richtig"] = d["richtig"]?.DeepClone(), ["aufgaben"] = d["aufgaben"]?.DeepClone(),
                [Wiso2026Ablauf.BogenSchluessel] = d[Wiso2026Ablauf.BogenSchluessel]?.DeepClone() });
        _amStueck.Speichern(stand);
    }

    private async Task WisoAbbrechenAsync()
    {
        var stand = _wisoStand;
        if (stand is null || await Frage(PruefungTexte.AbbrechenTitel, PruefungTexte.AbbrechenFrage, TrainerTexte.Ja, TrainerTexte.Nein) != 0
            || !ReferenceEquals(stand, _wisoStand))
        {
            return;
        }
        _wisoTakt?.Stop();
        _wiso.Loeschen();
        if (Wiso2026Ablauf.AmStueck(stand))
        {
            _amStueck.Loeschen();       // wie Bereich 1 und 2: Abbrechen beendet „am Stück“ ganz
        }
        WisoBeenden();
    }

    private void WisoBeenden()
    {
        _wisoTakt?.Stop();
        _wisoStand = null;
        _wisoSatz = null;
        _wisoTeil = null;
        Aktiv = false;
        _zurAuswahl();
    }

    /// <summary>Vom Koerper geleert: Uhr los (der Lauf bleibt gespeichert).</summary>
    private void WisoGeleert()
    {
        _wisoTakt?.Stop();
        _wisoTeil = null;
        _wisoStand = null;
        _wisoSatz = null;
    }

    /// <summary>Verborgen: Uhr anhalten wie _wisoTakt.Stop() in Verbergen der App.</summary>
    private void WisoVerbergen() => _wisoTakt?.Stop();

    // -- Proben -------------------------------------------------------------------------------------

    internal void ProbeBestand(EchtBestand? bestand) => _probeBestand = bestand;

    /// <summary>
    /// Probe (U3, GU 73): WiSo-Ansicht des ersten Satzes mit leerem Bogen im Reiter <paramref name="reiter"/> bei Aufgabe
    /// <paramref name="aufgabe"/>, ohne Lauf und ohne Speichern (Bildpaare gegen die App).
    /// </summary>
    internal void WisoProbe(string reiter, int aufgabe, bool bewertet)
    {
        if (Zustand.WisoSaetze.FirstOrDefault() is not { } satz)
        {
            return;
        }
        _leeren();
        Aktiv = true;
        new Wiso2026Teil(_p, _koerper, satz, WisoBogen.Aus(satz, null), Zustand.Sicht) { Bewertet = bewertet }.Zeigen(reiter, aufgabe);
    }
}
