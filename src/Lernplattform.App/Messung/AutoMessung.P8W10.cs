using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 8 W10 (Weisung P8-34): Dashboard breit (4a/5a); der Spielteil (Stadt je Uhrzeit, Laternen, Hinweis oben) fiel mit dem
/// alten Spiel weg (A 1.67.0, Liste GU-46 A6). Lernteil: Dashboard breit bei PC-Groesse, schmal am
/// Handy, die Ueberschriften der fuenf Kacheln auf einer Hoehe.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Ansichten der Welle W10 im Lernteil je Schriftstufe (Dashboard 1280 x 720 und 1920 x 1080).</summary>
    public const int P8W10DashboardAnsichtenAnzahl = 2;

    /// <summary>Lernteil: Dashboard breit bei PC-Groesse, schmal am Handy; Ueberschriften der fuenf Kacheln auf einer Hoehe.</summary>
    private static async Task<int> P8W10DashboardAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Dashboard: " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Dashboard " + punkt + ": " + wert);
                funde++;
            }
        }
        if (TopLevel.GetTopLevel(ansicht) is not Window fenster)
        {
            Messwerte.Notiere("Dashboard: breit ohne Fenster (Handy) nicht gemessen");
            return 0;
        }
        var (b0, h0) = (fenster.Width, fenster.Height);
        try
        {
            foreach (var (name, breite, hoehe, breitSoll) in ((string, double, double, bool)[])[("schmal", SchmalBreite, SchmalHoehe, false), ("pc", PcBreite, PcHoehe, true)])
            {
                var (hb, hh) = Hoechstgroesse(fenster);
                fenster.Width = Math.Min(breite, hb);
                fenster.Height = Math.Min(hoehe, hh);
                await ansicht.ZeigeAsync(Seiten.Dashboard);
                if (ansicht.GebauteSeiten[Seiten.Dashboard] is not DashboardSeite dash)
                {
                    Pruefe("gebaut", false, "nein");
                    return funde;
                }
                await dash.Geladen;
                await ansicht.BildFertigAsync();
                await ansicht.BildFertigAsync();
                var elemente = dash.Nachfahren().Count();
                Pruefe("Elemente " + name + " (A 1.60.0)", elemente <= DashboardHoechstElemente,
                    string.Create(inv, $"{elemente} (hoechstens {DashboardHoechstElemente}, breit {dash.Breit})"));
                var inhalt = dash.Bounds.Width - 32;
                var soll = breitSoll && DashboardAnordnung.Breit(inhalt, Lernplattform.Design.Schrift.Faktor, Lernplattform.Design.Schrift.Gross);
                Pruefe("Anordnung " + name, dash.Breit == soll && (breitSoll || !dash.Breit),
                    string.Create(inv, $"Inhalt {inhalt:F0} Punkte, breit {dash.Breit}, Seite {dash.Hoehe:F0} Punkte hoch"));
                if (dash.Breit)
                {
                    // Ueberschriften der Kacheln der ersten Reihe auf einer Hoehe (A 1.15.0: Deine Abschlusspruefung und Erfolgsquote)
                    var titel = dash.KachelTitel();
                    var hoehen = titel.Select(t => t.TranslatePoint(new Point(0, 0), dash)?.Y ?? double.NaN).ToList();
                    Pruefe("Ueberschriften der Kacheln auf einer Hoehe", hoehen.Count == 2 && hoehen.All(y => !double.IsNaN(y)) && hoehen.Max() - hoehen.Min() <= 1,
                        string.Join(", ", hoehen.Select(y => y.ToString("F1", inv))));
                }
            }
        }
        finally
        {
            fenster.Width = b0;
            fenster.Height = h0;
            await ansicht.BildFertigAsync();
        }
        funde += await A160DashboardAsync(ansicht, Pruefe);
        return funde;
    }

    /// <summary>Hoechstens so viele Elemente hat das Dashboard (A 1.60.0, Weisung P12-889; vorher 439). Nie erhoehen.</summary>
    public const int DashboardHoechstElemente = 160;

    /// <summary>
    /// A 1.60.0 (Weisung P12-888/889; die Grenze <see cref="DashboardHoechstElemente"/> prueft die Schleife davor schmal und
    /// breit): eine Seite, deren Werte fertig sind, solange sie nur 1 x 1 Punkte gross ist (Handy beim Start), baut erst mit der echten
    /// Breite und genau einmal (vorher schmal und gleich danach breit noch einmal).
    /// </summary>
    private static async Task<int> A160DashboardAsync(MainView ansicht, Action<string, bool, string> pruefe)
    {
        var huelle = new Border { Width = 1, Height = 1 };
        var fenster = new Window { Width = 1280, Height = 800, Content = huelle, ShowActivated = false };
        try
        {
            fenster.Show();
            var probe = new DashboardSeite(() => { });
            huelle.Child = probe;
            await probe.Geladen;
            await ansicht.BildFertigAsync();
            await ansicht.BildFertigAsync();
            var bei1x1 = probe.Aufbauten;
            huelle.Width = double.NaN;
            huelle.Height = double.NaN;
            await probe.Fertig.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await ansicht.BildFertigAsync();
            pruefe("Bau bei Fenster 1x1 erst mit echter Breite, einmal (A 1.60.0)", bei1x1 == 0 && probe.Aufbauten == 1 && probe.Breit,
                string.Create(CultureInfo.InvariantCulture, $"bei 1x1 {bei1x1}, danach {probe.Aufbauten} Aufbau(ten), breit {probe.Breit}"));
        }
        catch (TimeoutException)
        {
            pruefe("Bau bei Fenster 1x1 erst mit echter Breite, einmal (A 1.60.0)", false, "nach 10 s nicht gebaut");
        }
        finally
        {
            fenster.Close();
        }
        return 0;
    }

    /// <summary>Layoutpruefung: Dashboard bei 1280 x 720 und 1920 x 1080 (hoechstens Bildschirmgroesse), danach die Groesse von vorher.</summary>
    private static async IAsyncEnumerable<string> P8W10DashboardAnsichten(MainView ansicht)
    {
        if (TopLevel.GetTopLevel(ansicht) is not Window fenster)
        {
            yield break;
        }
        var (b0, h0) = (fenster.Width, fenster.Height);
        foreach (var (breite, hoehe) in ((double, double)[])[(1280, 720), (1920, 1080)])
        {
            var (hb, hh) = Hoechstgroesse(fenster);
            fenster.Width = Math.Min(breite, hb);
            fenster.Height = Math.Min(hoehe, hh);
            await ansicht.ZeigeAsync(Seiten.Dashboard);
            if (ansicht.GebauteSeiten[Seiten.Dashboard] is DashboardSeite dash)
            {
                await dash.Geladen;
            }
            await ansicht.BildFertigAsync();
            await ansicht.BildFertigAsync();
            yield return string.Create(CultureInfo.InvariantCulture, $"dashboard/{fenster.Width:0}x{fenster.Height:0}");
        }
        fenster.Width = b0;
        fenster.Height = h0;
        await ansicht.BildFertigAsync();
    }
}
