using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Design;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Alle 72 Farbwelten (6 Grundfarben x 6 Hintergruende x hell/dunkel): jede Ansicht der Aufzaehlungen in jeder Farbwelt
/// pruefen; Kontrast der verwendeten Textfarben auf ihrer Flaeche festhalten (Fund nur bei Text unter 4,6 bzw. Farbe unter 3,0).
/// </summary>
public static partial class AutoMessung
{
    /// <summary>
    /// Sammelliste 532 (Weisung L-34 Punkt 1): bisher baute die Probe fuer jede der 72 Farbwelten alle Ansichten neu auf
    /// (am Intel-Mac rund 600 s, fast die Haelfte des Teils lernen). Jetzt wird in den Gruppen, deren Neubau teuer ist, jede
    /// Ansicht einmal gebaut und danach in allen 72 Farbwelten geprueft (Farbwelt setzen, Oberflaeche fertig, Layoutpruefung);
    /// die uebrigen Gruppen laufen wie bisher je Farbwelt. Gepruefte Paare Ansicht x
    /// Farbwelt bleiben genau dieselben (Zahlen in „Layoutpruefung Zeit: Farbwelten …“). Die Farbwelt tauscht nur Pinsel
    /// (DynamicResource, <see cref="FarbenAnwenden"/>), die Ansicht wird dabei nicht neu gebaut; dass die neue Farbe in der
    /// gebauten Ansicht wirklich ankommt, prueft <see cref="FarbwechselKommtAn"/> an der ersten Ansicht jeder Aufzaehlung.
    /// </summary>
    private static async Task<int> FarbweltenAsync(MainView ansicht, Lerninhalte? inhalte, List<string> layoutFunde)
    {
        var inv = CultureInfo.InvariantCulture;
        Schrift.Anwenden(1.0);
        var funde = 0;
        var welten = new List<(string Welt, Palette Palette)>();
        foreach (var darstellung in (string[])[Farbwelt.Hell, Farbwelt.Dunkel])
        {
            foreach (var grund in Farbwelt.Grundfarben)
            {
                foreach (var hinter in Farbwelt.Hintergruende)
                {
                    welten.Add((darstellung + "/" + grund.Id + "/" + hinter.Id, Farbwelt.Berechne(darstellung, grund.Id, hinter.Id)));
                }
            }
        }
        var anwenden = new Stopwatch();
        var gegenprobe = new List<string>();
        var ressourcenFehler = new List<string>();

        // eine gebaute Ansicht in allen Farbwelten pruefen; die erste Ansicht jeder Aufzaehlung auch auf den Farbwechsel
        async Task AlleWeltenAsync(string name, bool farbeZeigen)
        {
            string? ersteFarben = null;
            var anders = false;
            if (farbeZeigen)
            {
                // Gegenprobe: ohne Farbwechsel bleiben die Textfarben gleich (der Vergleich unten sieht nur den Wechsel)
                var vor = TextFarben(ansicht);
                await ansicht.BildFertigAsync();
                if (TextFarben(ansicht) != vor)
                {
                    gegenprobe.Add(name + " (Gegenprobe: Textfarben aendern sich auch ohne Farbwechsel)");
                }
            }
            foreach (var (welt, palette) in welten)
            {
                anwenden.Start();
                FarbenAnwenden.Anwenden(palette);
                anwenden.Stop();
                await ansicht.BildFertigAsync();
                foreach (var fund in Layoutpruefung.Pruefe(ansicht))
                {
                    layoutFunde.Add($"{welt} {name}: {fund}");
                }
                if (farbeZeigen)
                {
                    // FarbenAnwenden setzt alle Eintraege in einem Schritt: jeder Pinsel der Farbwelt muss danach so in den
                    // Ressourcen stehen
                    foreach (var (fname, hex) in palette.Farben)
                    {
                        if (Avalonia.Application.Current!.Resources.TryGetResource("Pinsel." + fname, null, out var pinsel) is false
                            || pinsel is not ISolidColorBrush sb || sb.Color != Color.Parse(hex))
                        {
                            ressourcenFehler.Add(welt + " Pinsel." + fname);
                        }
                    }
                    var farben = TextFarben(ansicht);
                    anders |= ersteFarben is not null && farben != ersteFarben;
                    ersteFarben ??= farben;
                }
            }
            if (farbeZeigen && !anders)
            {
                gegenprobe.Add(name);
            }
        }

        async Task TeilAsync(string teil, IAsyncEnumerable<string> quelle)
        {
            var uhr = Stopwatch.StartNew();
            var n = 0;
            await foreach (var name in quelle)
            {
                await AlleWeltenAsync(name, n == 0);
                n += welten.Count;
            }
            ZeitDazu364("Farbwelten " + teil, uhr.Elapsed.TotalMilliseconds, n);
        }

        // W2: wie bisher nur die Ansichten 1 und 10 (die anderen sind Zwischenschritte)
        async IAsyncEnumerable<string> W2Gepruefte()
        {
            await foreach (var (name, nr) in W2Ansichten(ansicht, inhalte))
            {
                if (nr is 1 or 10)
                {
                    yield return name;
                }
            }
        }
        // Reihenfolge je Gruppe nach Messung (lokal, Start-Test lernen): wo das Neubauen teuer ist, Ansicht aussen und 72 Welten
        // innen (Pruefungstrainer 129 -> 28 s); wo das Setzen der Farbwelt teurer ist als das Neubauen (Optionen, Rechner), Welt
        // aussen wie bisher. Gepruefte Paare Ansicht x Farbwelt sind in beiden Reihenfolgen dieselben.
        await TeilAsync("W2Ansichten", W2Gepruefte());
        await TeilAsync("W1Ansichten", W1Ansichten(ansicht));
        await TeilAsync("KlausurAnsichten", KlausurAnsichten(ansicht));
        await TeilAsync("ProjektAnsichten", ProjektAnsichten(ansicht));
        await TeilAsync("W4Ansichten", W4Ansichten(ansicht));
        await TeilAsync("P8W2bAnsichten", P8W2bAnsichten(ansicht));
        var weltAussen = new (string Teil, Func<MainView, IAsyncEnumerable<string>> Quelle)[]
        {
            ("RechnerAnsichten", RechnerAnsichten), ("P5Ansichten", P5Ansichten), ("P5W2Ansichten", P5W2Ansichten),
            ("P5W3Ansichten", P5W3Ansichten), ("P6W2Ansichten", P6W2Ansichten), ("P8W2Ansichten", P8W2Ansichten), ("P8W8Ansichten", P8W8Ansichten),
        };
        foreach (var (welt, palette) in welten)
        {
            anwenden.Start();
            FarbenAnwenden.Anwenden(palette);
            anwenden.Stop();
            foreach (var (teil, quelle) in weltAussen)
            {
                await foreach (var name in Gemessen364("Farbwelten " + teil, quelle(ansicht)))
                {
                    foreach (var fund in Layoutpruefung.Pruefe(ansicht))
                    {
                        layoutFunde.Add($"{welt} {name}: {fund}");
                    }
                }
            }
        }
        async IAsyncEnumerable<string> FortschrittUndSuche()
        {
            foreach (var seite in (string[])[Seiten.Fortschritt, Seiten.Suche])
            {
                await ansicht.ZeigeAsync(seite);
                if (ansicht.GebauteSeiten[seite] is FortschrittSeite f)
                {
                    await f.Geladen;
                    await ansicht.BildFertigAsync();
                }
                yield return seite;
            }
        }
        await TeilAsync("Seiten", FortschrittUndSuche());

        Messwerte.Notiere(string.Create(inv, $"Farbwelten mit den Ansichten der Wellen 2 und 3, der Rechner-Seite, der Lernseiten (Phase 4, W1), der Klausursimulation (Phase 4, W2), des Abschlussprojekts (Phase 4, W3) und der Hilfe mit Rundgang (Phase 4, W4) geprueft: {welten.Count}"));
        Messwerte.Notiere(string.Create(inv, $"Sammelliste 532: Ansichten der Gruppen W2, W1, Pruefung, Projekt, W4, P8W2b und die Seiten Fortschritt/Suche einmal gebaut und in {welten.Count} Farbwelten geprueft, Rechner, Optionen (P5, P5W2, P5W3, P6W2, P8W2, P8W8) je Farbwelt neu; Farbwelt setzen zusammen {anwenden.Elapsed.TotalSeconds:0.0} s"));
        // Gegenprobe: in der schon gebauten Ansicht muss der Farbwechsel ankommen (sonst prueften alle Welten dieselbe Farbe)
        foreach (var name in gegenprobe)
        {
            funde++;
            Messwerte.Notiere("FEHLER: Sammelliste 532: Farbwechsel in der gebauten Ansicht " + name + " nicht pruefbar (Textfarben in allen Farbwelten gleich oder ohne Wechsel anders)");
        }
        foreach (var fehler in ressourcenFehler.Take(10))
        {
            funde++;
            Messwerte.Notiere("FEHLER: Sammelliste 532: nach dem Setzen der Farbwelt steht " + fehler + " nicht mit der Farbe der Farbwelt in den Ressourcen");
        }
        var tiefst = new Dictionary<string, (double Wert, string Welt)>(StringComparer.Ordinal);
        foreach (var (welt, palette) in welten)
        {
            foreach (var (text, flaeche) in W2Paare.Concat(W3Paare).Concat(RechnerPaare).Concat(W1Paare).Concat(KlausurPaare).Concat(ProjektPaare).Concat(W4Paare))
            {
                var wert = Farbwelt.Kontrast(palette.Farben[text], palette.Farben[flaeche]);
                var schluessel = text + " auf " + flaeche;
                if (!tiefst.TryGetValue(schluessel, out var alt) || wert < alt.Wert)
                {
                    tiefst[schluessel] = (wert, welt);
                }
            }
        }
        foreach (var (schluessel, (wert, welt)) in tiefst)
        {
            var grenze = schluessel.StartsWith("text", StringComparison.Ordinal) || schluessel.StartsWith("muted", StringComparison.Ordinal)
                ? Farbwelt.MindestKontrast : Farbwelt.BedienKontrast;
            var zuWenig = wert < grenze;
            funde += zuWenig ? 1 : 0;
            Messwerte.Notiere(string.Create(inv, $"  Kontrast {schluessel}: kleinster Wert {wert:F2} ({welt}){(zuWenig ? " UNTER " + grenze.ToString("F1", inv) : "")}"));
        }
        return funde;
    }

    /// <summary>Sammelliste 532: Textfarben aller sichtbaren Texte der Ansicht (fuer die Gegenprobe des Farbwechsels).</summary>
    private static string TextFarben(MainView ansicht) =>
        string.Join(",", ansicht.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible)
            .Select(t => t.Foreground is ISolidColorBrush b ? b.Color.ToString() : "-"));
}
