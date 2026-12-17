using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 9 W2 (Weisung P9-5 Punkt 5, Plan Phase 9 Abschnitt 12.4 Antwort 3a): Messpunkte "Inhalte laden" (alle
/// Ordner, kalt, einmalig und streng 400 ms), "Fachrichtung wechseln" (si -> ae bis die Inhalte, das Dashboard und
/// das Bild fertig sind; wiederholbar, 400 ms) und "Klausurauswahl FIAE" (erste Auswahl der Klausursimulation in der
/// Sicht FIAE, streng 400 ms). Dazu die Zahlen der Sicht FIAE (gemeinsame Inhalte nach einteilung_bisher.json und ab W3
/// die eigenen FIAE-Inhalte), ab W3 (Weisung P9-8) das erste Oeffnen von Karteikarten und Pruefungstrainer bei FIAE (streng
/// 400 ms) und die Layoutpruefung der Seiten, die FIAE anders zeigt (Klausurauswahl, AP2-Szenarien, Testprojekte ohne
/// Aufgaben, Optionen "Lerninhalte"). Nichts wird gespeichert: die Sicht wird nur angezeigt, am Ende wieder FISI.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> P9W2MesspunkteAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("  FEHLER: " + text);
            funde++;
        }

        // 1. Inhalte laden (beim Start im Hintergrund gemessen, Zustand.InhalteLaden)
        // Phase 10 W1 (Weisung P9-13, Nico 5): beim Start nur die bisherigen Inhalte und die gewaehlte Fachrichtung
        funde += Ergebnis("Inhalte laden (bisherige + gewaehlte Fachrichtung, kalt, einmalig)", Messwiederholung.Einmal(Zustand.InhalteLadenMs, Geraetegrenze),
            Zustand.InhalteLadenTeile);
        // Welle A 0.97.0 (Weisung P12-312 Punkt 5, Nico 3a): dasselbe mit FIAE, eigener kalter Programmstart (FISI bleibt unveraendert)
        funde += await InhalteLadenAeAsync();

        var gebaut = ansicht.GebauteSeiten.Keys.ToList();
        var vorher = ansicht.AktuelleSeite;
        await ansicht.ZeigeAsync(Seiten.Optionen);

        async Task<double?> Wechsel(string fachrichtung)
        {
            Zustand.SichtenVergessen();     // jeder Wechsel baut die Sicht neu (keine gemerkte Sicht)
            var uhr = Stopwatch.StartNew();
            ansicht.SichtAnwenden(fachrichtung);
            await Zustand.Inhalte;
            await Zustand.DashboardInhalte;
            await Zustand.Gewicht;
            await ansicht.BildFertigAsync();
            return uhr.Elapsed.TotalMilliseconds;
        }

        // 2. bis 5. je Fachrichtung mit eigenen Inhalten: FIAE (W3), FIDP (W4, Weisung P9-10)
        async Task<TrainerSeite?> SichtPruefen(string fr, string name)
        {
            // 2. Fachrichtung wechseln (Sicht si -> fr), zurueck = Sicht si (nicht gemessen)
            var erste = await Wechsel(fr);
            // Phase 10 W1: der erste Wechsel laedt die Fachrichtung nach (einmalig und streng, bis die Sicht steht)
            if (Zustand.NachladenMs.TryGetValue(fr, out var nachgeladen))
            {
                funde += Ergebnis("Fachrichtung nachladen " + name + " (Wechsel bis die Sicht steht, einmalig)",
                    Messwiederholung.Einmal(nachgeladen, Geraetegrenze), Zustand.NachladenTeile.GetValueOrDefault(fr));
            }
            else
            {
                Fund("Fachrichtung nachladen " + name + ": beim ersten Wechsel nicht nachgeladen");
            }
            var reihe = await Messwiederholung.MessenAsync(erste, Geraetegrenze, () => Wechsel(fr),
                async () => { await Wechsel("si"); }, Task.Delay);
            funde += Ergebnis("Fachrichtung wechseln SI -> " + name + " (Inhalte, Dashboard, Bild)", reihe);
            if (Zustand.Sicht != fr || await Zustand.Inhalte is not { } ae)
            {
                Fund("Fachrichtung wechseln: Sicht " + name + " nicht gesetzt");
                return null;
            }

            // 3. Zahlen der Sicht FIAE: die gemeinsamen bisherigen Inhalte (einteilung_bisher.json) und die eigenen
            //    FIAE-Inhalte (W3, Weisung P9-8); Phase 10 W2 (Weisung P10-1): dazu die eigenen Testprojekte und Fragen
            //    fuers Fachgespraech (die bisherigen Testprojekte sind alle si, vom Fachgespraech sind 42 gemeinsam)
            var einteilung = ae.Einteilung;
            var eigene = (Karten: ae.Karteikarten.Count(e => e.Zugehoerigkeit == fr), Quiz: ae.Quizfragen.Count(e => e.Zugehoerigkeit == fr),
                Ap2: ae.Ap2Szenarien.Count(e => e.Zugehoerigkeit == fr), Tp: ae.Testprojekte.Count(e => e.Zugehoerigkeit == fr),
                Fg: ae.NeueFachfragen.Count(f => f.Zugehoerigkeit == fr));
            var soll = (Karten: einteilung.Anzahl(Einteilung.Karteikarten, Fachrichtungen.Gemeinsam) + eigene.Karten,
                Quiz: einteilung.Anzahl(Einteilung.Quizfragen, Fachrichtungen.Gemeinsam) + einteilung.Anzahl(Einteilung.QuizErzeugt, Fachrichtungen.Gemeinsam) + eigene.Quiz,
                Ap1: einteilung.Anzahl(Einteilung.Ap1, Fachrichtungen.Gemeinsam),
                Tp: einteilung.Anzahl(Einteilung.Projekte, Fachrichtungen.Gemeinsam) + eigene.Tp,
                Fg: einteilung.Anzahl(Einteilung.Fachgespraech, Fachrichtungen.Gemeinsam) + eigene.Fg);
            var fachfragen = Zustand.FachfragenSicht.Count;
            // U525 Schritt 7 (P12-846): Übungsaufgaben im Format 2026 ersetzen die alten AP1- und AP2-Szenarien. Soll der Sicht = bisher
            // minus ersetzt; jedes alte AP2-Szenario der Fachrichtung hat genau seine Übungsaufgabe (Stelle im Lernstand), die
            // Fachrichtung hat eigene Übungsaufgaben in Bereich 1 und 2 (statt bis Schritt 7: eigene AP2-Szenarien > 0)
            var ap2Bisher = ae.Alle.Bisher.Ap2Szenarien.Count;
            var uebungen = (B1: Zustand.UebungBestand.Fuer(fr, EchtSaetze.B1), B2: Zustand.UebungBestand.Fuer(fr, EchtSaetze.B2));
            var ersetztAp2 = uebungen.B1.Concat(uebungen.B2).Select(u => Uebung2026.Stelle(u, ap2Bisher)).OfType<long>().ToHashSet();
            var alteAp2 = ae.Alle.Ap2Szenarien.Where(e => e.Zugehoerigkeit == fr).Select(e => (long)(e.Nummer - 1)).ToHashSet();
            var ersetztAp1 = Zustand.UebungBestand.FuerAp1(wiso: false).Concat(Zustand.UebungBestand.FuerAp1(wiso: true))
                .Select(u => Uebung2026.Stelle(u, ap2Bisher)).OfType<long>().ToHashSet();
            var sollAp1 = soll.Ap1 - ersetztAp1.Count;
            var sollAp2 = alteAp2.Except(ersetztAp2).Count();
            Messwerte.Notiere(string.Create(inv,
                $"Sicht {name}: {ae.Karteikarten.Count} Karteikarten (Soll {soll.Karten}, davon {name} {eigene.Karten}), {ae.Quizfragen.Count} Pruefungsfragen (Soll {soll.Quiz}, davon {name} {eigene.Quiz}), {ae.Ap1Szenarien.Count} AP1-Szenarien (Soll {sollAp1} = {soll.Ap1} bisher minus {ersetztAp1.Count} ersetzt), {ae.Ap2Szenarien.Count} AP2-Szenarien (davon {name} {eigene.Ap2}, Soll {sollAp2} = {alteAp2.Count} minus {ersetztAp2.Count} ersetzt), {uebungen.B1.Count} + {uebungen.B2.Count} Übungsaufgaben Bereich 1 und 2, {ae.Testprojekte.Count} Testprojekte (Soll {soll.Tp}), {fachfragen} Fragen fuers Fachgespraech (Soll {soll.Fg}, davon {name} {eigene.Fg}), {ae.ThemenReihenfolge.Count} Themen"));
            if (ae.Karteikarten.Count != soll.Karten || ae.Quizfragen.Count != soll.Quiz || ae.Ap1Szenarien.Count != sollAp1
                || ae.Ap2Szenarien.Count != eigene.Ap2 || eigene.Ap2 != sollAp2 || !ersetztAp2.IsSubsetOf(alteAp2)
                || ae.Testprojekte.Count != soll.Tp || fachfragen != soll.Fg || soll.Karten == 0
                || eigene.Karten == 0 || eigene.Quiz == 0 || eigene.Ap2 + uebungen.B1.Count == 0 || eigene.Ap2 + uebungen.B2.Count == 0)
            {
                Fund("Sicht " + name + ": Zahlen weichen von einteilung_bisher.json, den eigenen Inhalten und den Übungsaufgaben ab");
            }

            // 3a. Karteikarten und Pruefungstrainer der Fachrichtung: erstes Oeffnen in der neuen Sicht bis zum Bild (streng);
            //     Phase 10 W2 (Weisung P10-1): ebenso die Testprojekte (Liste der Sicht, FIAE mit eigenen Projekten)
            foreach (var (id, seite) in new[] { (Seiten.Karteikarten, "Karteikarten"), (Seiten.Trainer, "Pruefungstrainer"), (Seiten.Testprojekt, "Testprojekte") })
            {
                if (ansicht.GebauteSeiten.ContainsKey(id))
                {
                    Fund(seite + " " + name + ": Seite war vor dem ersten Oeffnen schon gebaut");
                    continue;
                }
                var uhr = Stopwatch.StartNew();
                // Sammelliste 534 (Weisung L-37): Zeitlinie des Oberflaechen-Fadens nur bei den Karteikarten, nur Bericht
                using var zeitlinie = id == Seiten.Karteikarten ? new UiZeitlinie(ansicht) : null;
                var zeigeAb = zeitlinie?.Jetzt ?? 0;
                await ansicht.ZeigeAsync(id);
                var gezeigt = uhr.Elapsed.TotalMilliseconds;
                IEnumerable<(string Name, double Ms)> innen = [];
                switch (ansicht.GebauteSeiten[id])
                {
                    case KarteikartenSeite karten:
                        await karten.Geladen;
                        innen = karten.Teilzeiten;
                        break;
                    case TrainerSeite neu:
                        await neu.Geladen;
                        innen = neu.Teilzeiten;
                        break;
                    case SzenarioSeite szenarien:
                        await szenarien.Geladen;
                        break;
                }
                var geladen = uhr.Elapsed.TotalMilliseconds;
                await ansicht.BildFertigAsync();
                var titel = seite + " " + name + " (erstes Oeffnen, bis zum Bild)";
                funde += Ergebnis(titel, Messwiederholung.Einmal(uhr.Elapsed.TotalMilliseconds, Geraetegrenze));
                // Weisung P12-369 Punkt 4: Teilschritte (Seite gebaut und gezeigt, Inhalt geladen, erstes Bild), nur Bericht;
                // "Seite:" = Zeitpunkte in der Seite ab ihrem Bauen
                Teilschritte(seite + " " + name + " (erstes Oeffnen)",
                    new (string, double?)[] { ("Seite gebaut und gezeigt", gezeigt), ("Inhalt geladen", geladen), ("erstes Bild", uhr.Elapsed.TotalMilliseconds) }
                        .Concat(innen.Select(t => ("Seite: " + t.Name, (double?)t.Ms))));
                if (zeitlinie is not null)
                {
                    // die Seite zaehlt ab ihrem Bauen = Zeitpunkt "Seite gebaut und eingesetzt" minus ihrer eigenen Bauzeit ist
                    // nicht bekannt; ihr Beginn liegt im Schritt "Zeige", daher ab Beginn von Zeige (hoechstens zu frueh)
                    Teilschritte(seite + " " + name + " (Zeitlinie 534)", zeitlinie.Ende(zeigeAb, zeigeAb, innen));
                }
            }

            // 4. Klausurauswahl: Pruefungstrainer neu gebaut (Sicht der Fachrichtung), Wechsel zu "Prüfung" bis zum Bild (streng)
            await ansicht.ZeigeAsync(Seiten.Trainer);
            if (ansicht.GebauteSeiten[Seiten.Trainer] is not TrainerSeite trainer)
            {
                Fund("Klausurauswahl " + name + ": Pruefungstrainer nicht gebaut");
                return null;
            }
            await trainer.Geladen;
            await ansicht.BildFertigAsync();
            funde += Ergebnis("Klausurauswahl " + name + " (Wechsel zu \"Prüfung\", bis zum Bild)",
                await BildMessenAsync(ansicht, () => trainer.ArtWaehlen(TrainerTexte.Pruefung), grenze: Geraetegrenze));
            // W3/W4/W5: FIAE, FIDP und FIDV haben eigene Aufgaben, der Hinweis darf nicht mehr zu sehen sein
            if (Textbaum(ansicht).Contains(FachrichtungTexte.KlausurOhneAufgaben))
            {
                Fund("Klausurauswahl " + name + ": Hinweis \"" + FachrichtungTexte.KlausurOhneAufgaben + "\" noch zu sehen");
            }

            // 5. Layout der Ansichten, die die Fachrichtung anders zeigt, in jeder Schriftstufe schmal und am PC
            var fenster = TopLevel.GetTopLevel(ansicht) as Window;
            var (breiteVorher, hoeheVorher) = fenster is null ? (0d, 0d) : (fenster.Width, fenster.Height);
            var layout = new List<string>();
            foreach (var stufe in Einstellungen.Schriftgroessen)
            {
                Schrift.Anwenden(Zustand.SchriftFaktor(stufe));
                foreach (var (groesse, breite, hoehe) in fenster is null ? [("wie gestartet", 0d, 0d)] : new[] { ("schmal", SchmalBreite, SchmalHoehe), ("pc", PcBreite, PcHoehe) })
                {
                    if (fenster is not null)
                    {
                        var (hoechstB, hoechstH) = Hoechstgroesse(fenster);
                        fenster.Width = Math.Min(breite, hoechstB);
                        fenster.Height = Math.Min(hoehe, hoechstH);
                    }
                    foreach (var id in new[] { Seiten.Trainer, Seiten.Ap2Szenarien, Seiten.Testprojekt, Seiten.Optionen })
                    {
                        await ansicht.ZeigeAsync(id);
                        if (ansicht.GebauteSeiten[id] is SzenarioSeite szenarien)
                        {
                            await szenarien.Geladen;
                        }
                        if (ansicht.GebauteSeiten[id] is IAufklappbar klappbar)
                        {
                            klappbar.AllesAufklappen();
                        }
                        await ansicht.BildFertigAsync();
                        await ansicht.BildFertigAsync();
                        layout.AddRange(Layoutpruefung.Pruefe(ansicht).Select(f => $"{groesse} {stufe} {name} {id}: {f}"));
                    }
                    // Phase 10 W1: Ladeanzeige beim Nachladen (ueber der Seite, nie breiter als das Fenster)
                    ansicht.NachladeanzeigeErzwungen = true;
                    await ansicht.BildFertigAsync();
                    await ansicht.BildFertigAsync();
                    var karte = ansicht.NachladeanzeigeKarte;
                    layout.AddRange(Layoutpruefung.Pruefe(karte).Select(f => $"{groesse} {stufe} {name} Ladeanzeige: {f}"));
                    if (!ansicht.NachladeanzeigeSichtbar || karte.Bounds.Width > ansicht.Bounds.Width + 0.5 || karte.Bounds.Width <= 0)
                    {
                        layout.Add(string.Create(inv, $"{groesse} {stufe} {name} Ladeanzeige: Breite {karte.Bounds.Width:F0} bei Fenster {ansicht.Bounds.Width:F0}"));
                    }
                    ansicht.NachladeanzeigeErzwungen = false;
                }
            }
            Zustand.DesignAnwenden();
            if (fenster is not null)
            {
                fenster.Width = breiteVorher;
                fenster.Height = hoeheVorher;
            }
            Messwerte.Notiere(string.Create(inv, $"Sicht {name} Layout (Klausurauswahl, AP2-Szenarien, Testprojekte, Optionen, Ladeanzeige; {Einstellungen.Schriftgroessen.Count} Schriftstufen): {layout.Count} Funde"));
            foreach (var fund in layout.Distinct().Take(20))
            {
                Fund("Layout " + fund);
            }
            return trainer;
        }

        TrainerSeite? trainer = null;
        foreach (var (fr, name) in new[] { ("ae", "AE"), ("dpa", "DPA"), ("dv", "DV") })
        {
            if (await SichtPruefen(fr, name) is not { } t)
            {
                return funde;
            }
            trainer = t;
            t.ArtWaehlen(TrainerTexte.Uebung);
        }

        // 6. zurueck auf FISI (wie gespeichert) und die vorher gebauten Seiten wieder bauen
        await Wechsel("si");
        foreach (var id in gebaut.Where(id => !ansicht.GebauteSeiten.ContainsKey(id)))
        {
            await ansicht.ZeigeAsync(id);
            switch (ansicht.GebauteSeiten[id])
            {
                case KarteikartenSeite karten:
                    await karten.Geladen;
                    break;
                case TrainerSeite neu:
                    await neu.Geladen;
                    break;
                case SzenarioSeite szenarien:
                    await szenarien.Geladen;
                    break;
            }
        }
        // 7. W4 (Weisung P9-10 Teil B): Optionen > Spiel aufklappen bis zum Bild (wiederholbar, 400 ms), die Zeile zum
        //    Platz und Schwierigkeitsgrad wird im Hintergrund gelesen; Auswahl Einmalzahlung/Miete und Erklaertext zu sehen
        await ansicht.ZeigeAsync(Seiten.Optionen);
        if (ansicht.GebauteSeiten[Seiten.Optionen] is OptionenSeite optionen && optionen.Klappe(Optionen.Spiel) is { } spielKarte)
        {
            async Task<double?> Aufklappen()
            {
                var uhr = Stopwatch.StartNew();
                spielKarte.IsExpanded = true;
                await ansicht.BildFertigAsync();
                return uhr.Elapsed.TotalMilliseconds;
            }
            spielKarte.IsExpanded = false;
            await ansicht.BildFertigAsync();
            var offen = await Aufklappen();
            funde += Ergebnis("Optionen > Spiel aufklappen (bis zum Bild)", await Messwiederholung.MessenAsync(offen, Geraetegrenze, Aufklappen,
                async () => { spielKarte.IsExpanded = false; await ansicht.BildFertigAsync(); }, Task.Delay));
            spielKarte.IsExpanded = true;
            var lesen = Stopwatch.StartNew();
            await optionen.SpielZeileGelesen;
            await ansicht.BildFertigAsync();
            var zeile = optionen.SpielZeile ?? "";
            Messwerte.Notiere(string.Create(inv, $"Optionen > Spiel: Zeile \"{zeile}\" (gelesen nach {lesen.Elapsed.TotalMilliseconds:F0} ms im Hintergrund)"));
            var text = Textbaum(spielKarte);
            if (!(zeile.StartsWith("Schwierigkeitsgrad: ", StringComparison.Ordinal) || zeile.StartsWith("Platz ", StringComparison.Ordinal))
                || !text.Contains(Beschriftungen.Gross(Core.Spiel.Wohnung.MieteTitel), StringComparison.Ordinal)
                || Core.Spiel.Wohnung.MieteWahl.Any(w => !text.Contains(w.Text, StringComparison.Ordinal))
                || !text.Contains("Gilt für den nächsten Umzug im Spiel.", StringComparison.Ordinal)
                || text.Contains(Beschriftungen.Platzhalter, StringComparison.Ordinal))
            {
                Fund("Optionen > Spiel: Zeile, WOHNUNGEN, Auswahl oder Erklaertext fehlen (oder Platzhalter zu sehen)");
            }
            spielKarte.IsExpanded = false;
        }
        else
        {
            Fund("Optionen > Spiel: Karte nicht gefunden");
        }
        // 8. Phase 11 W1 (Sammelliste 180): Optionen > Löschen zeigt „Spielstand zurücksetzen“ mit dem Text zum aktiven
        //    Platz (im Hintergrund gelesen) und „Bestenliste löschen“, Tagesziel den dritten Schalter und „Erinnerung um“;
        //    nirgends mehr der Platzhalter
        if (ansicht.GebauteSeiten[Seiten.Optionen] is OptionenSeite seiteOptionen
            && seiteOptionen.Klappe(Optionen.Loeschen) is { } loeschKarte && seiteOptionen.Klappe(Optionen.Tagesziel) is { } zielKarte)
        {
            // A 0.38.0: Loeschen (DATEN) und Tagesziel (LERNEN) liegen in verschiedenen Gruppen, nur eine ist offen:
            // nacheinander aufklappen und lesen
            seiteOptionen.OeffneBereich(Optionen.Loeschen, false);   // oeffnet Gruppe und Karte (wie die Suche)
            await seiteOptionen.SpielstandTextGelesen;
            await ansicht.BildFertigAsync();
            var text = Textbaum(loeschKarte);
            loeschKarte.IsExpanded = false;
            seiteOptionen.OeffneBereich(Optionen.Tagesziel, false);
            await ansicht.BildFertigAsync();
            text += "\n" + Textbaum(zielKarte);
            var spielstand = seiteOptionen.SpielstandText ?? "";
            Messwerte.Notiere("Optionen > Löschen: Spielstand \"" + spielstand + "\"");
            if (!spielstand.StartsWith("Setzt nur den aktiven Spielstand zurück (", StringComparison.Ordinal)
                || !text.Contains(LoeschenTexte.SpielstandKnopf, StringComparison.Ordinal)
                || !text.Contains(LoeschenTexte.BestenlisteKnopf, StringComparison.Ordinal)
                || !text.Contains(LoeschenTexte.BestenlisteText, StringComparison.Ordinal)
                || !text.Contains(TageszielTexte.Schalter[2].Text, StringComparison.Ordinal)
                || !text.Contains(TageszielTexte.ErinnerungUm, StringComparison.Ordinal)
                || text.Contains(Beschriftungen.Platzhalter, StringComparison.Ordinal))
            {
                Fund("Optionen > Löschen/Tagesziel: Spielstand, Bestenliste, Erinnerung fehlen (oder Platzhalter zu sehen)");
            }
            loeschKarte.IsExpanded = false;
            zielKarte.IsExpanded = false;
        }
        else
        {
            Fund("Optionen > Löschen/Tagesziel: Karte nicht gefunden");
        }

        await ansicht.ZeigeAsync(vorher);
        return funde;
    }

    /// <summary>Alle Texte der sichtbaren TextBlocks (fuer die Pruefung, ob ein Hinweis zu sehen ist).</summary>
    private static string Textbaum(Control wurzel) => string.Join("\n",
        Lernplattform.Views.SichtbarerBaum.Nachfahren(wurzel).OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text));
}
