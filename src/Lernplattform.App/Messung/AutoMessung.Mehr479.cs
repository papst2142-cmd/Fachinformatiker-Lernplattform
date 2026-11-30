using Avalonia.Controls;
using Avalonia.LogicalTree;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 1.27.0 (Wunsch 479, Entwurf P12-302, Nico 1a/2a, Weisung P12-480): „Mehr“ ohne Doppelte und der Pfad oben.
/// Prueft im breiten Aufbau (Seitenleiste) und im schmalen Aufbau (Handy-Aufbau, auch Tablet mit grosser Schrift):
/// (a) „Mehr“ zeigt genau die Karten von <see cref="Pruefungsteile.MehrFuer"/> (breit Testprojekte und Mein Projekt,
/// schmal alle fuenf) und wird beim Wechsel des Aufbaus neu gebaut, waehrend sie offen ist; (b) die Seitenleiste hat keine
/// Zeile „ABSCHLUSSPRÜFUNG …“; (c) der Pfad über AP1 und AP2 heisst breit „PRÜFUNG / ABSCHLUSSPRÜFUNG &lt;Kürzel&gt; / AP1“,
/// (d) schmal wie bisher „ABSCHLUSSPRÜFUNG &lt;Kürzel&gt; / AP1“. Speichert nichts, stellt die Fenstergroesse wieder her.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> Mehr479Async(MainView ansicht)
    {
        var funde = 0;
        void Fehler(string text)
        {
            Messwerte.Notiere("  FEHLER: Mehr 479: " + text);
            funde++;
        }
        var fr = Core.Pruefung.Fachrichtung.Nach(Zustand.Sicht);
        var abschluss = Beschriftungen.Einsetzen(Pruefungsteile.GruppeAbschluss, FachrichtungTexte.KuerzelFuer(fr.Id));
        if (ansicht.Leisten.ZeilenFuerTests.FirstOrDefault(z => z.Titel.StartsWith("ABSCHLUSS", StringComparison.Ordinal)) is { } zeile)
        {
            Fehler("Seitenleiste mit Zeile " + zeile.Titel);
        }
        List<string> Karten() =>
            ansicht.GebauteSeiten.GetValueOrDefault(Pruefungsteile.Mehr) is { } seite
                ? [.. seite.GetLogicalDescendants().OfType<Button>().Select(b => Avalonia.Automation.AutomationProperties.GetName(b) ?? "")]
                : [];
        void KartenPruefen(string wann)
        {
            var soll = Pruefungsteile.MehrFuer(ansicht.Breit).Select(e => e.Titel).ToList();
            var ist = Karten();
            if (!ist.SequenceEqual(soll))
            {
                Fehler($"{wann}: Karten [{string.Join(", ", ist)}] statt [{string.Join(", ", soll)}]");
            }
            Messwerte.Notiere($"Mehr 479 {wann} ({(ansicht.Breit ? "breit" : "schmal")}): {string.Join(", ", ist)}");
        }
        void PfadPruefen(string id, string wann)
        {
            var teil = id == Pruefungsteile.Teil1 ? Pruefungsteile.Teil1Titel : Pruefungsteile.Teil2Titel;
            string[] soll = ansicht.Breit ? [Pruefungsteile.KopfAbschluss, abschluss, teil] : [abschluss, teil];
            var ist = ansicht.PfadFuerTests;
            if (!ist.SequenceEqual(soll))
            {
                Fehler($"{wann}: Pfad [{string.Join(" / ", ist)}] statt [{string.Join(" / ", soll)}]");
            }
            Messwerte.Notiere($"Mehr 479 Pfad {wann}: {string.Join(" / ", ist)}");
        }
        var fenster = TopLevel.GetTopLevel(ansicht) as Window;
        var (breiteVorher, hoeheVorher) = (fenster?.Width ?? 0, fenster?.Height ?? 0);
        async Task Groesse(double breite)
        {
            if (fenster is not null)
            {
                var (hoechstB, hoechstH) = Hoechstgroesse(fenster);
                fenster.Width = Math.Min(breite, hoechstB);
                fenster.Height = Math.Min(800, hoechstH);
                await ansicht.BildFertigAsync();
                await ansicht.BildFertigAsync();
            }
        }
        try
        {
            // wie gestartet, dann breit und schmal (mit offener Seite „Mehr“: Neubau beim Wechsel)
            await ansicht.ZeigeAsync(Pruefungsteile.Mehr);
            KartenPruefen("wie gestartet");
            if (fenster is not null)
            {
                await Groesse(Math.Ceiling(MainView.BreitGrenze) + 40);
                if (!ansicht.Breit)
                {
                    Messwerte.Notiere("Mehr 479: breiter Aufbau passt nicht auf den Bildschirm, nur schmal geprueft");
                }
                KartenPruefen("breit");
                await Groesse(Math.Floor(MainView.BreitGrenze) - 40);
                if (ansicht.Breit)
                {
                    Fehler("schmaler Aufbau nicht erreicht");
                }
                KartenPruefen("nach Wechsel schmal");
                await Groesse(Math.Ceiling(MainView.BreitGrenze) + 40);
                KartenPruefen("nach Wechsel zurueck");
            }
            foreach (var id in new[] { Pruefungsteile.Teil1, Pruefungsteile.Teil2 })
            {
                await ansicht.ZeigeAsync(id);
                await ansicht.BildFertigAsync();
                PfadPruefen(id, id + (ansicht.Breit ? " breit" : " schmal"));
                if (fenster is not null)
                {
                    await Groesse(Math.Floor(MainView.BreitGrenze) - 40);
                    PfadPruefen(id, id + " schmal");
                    await Groesse(Math.Ceiling(MainView.BreitGrenze) + 40);
                }
            }
        }
        finally
        {
            if (fenster is not null)
            {
                fenster.Width = breiteVorher;
                fenster.Height = hoeheVorher;
                await ansicht.BildFertigAsync();
            }
            await ansicht.ZeigeAsync(Seiten.Dashboard);
        }
        return funde;
    }
}
