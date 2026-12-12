using System.Globalization;
using Avalonia.Controls;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// FW6 (Weisung P11-12, Sammelliste 177 Teil 2): eine breite Tabelle (FISI "Nutzwertanalyse zur Auswahl einer Firewall") steht am
/// Handy in jeder Schriftstufe in einem eigenen Bereich mit fester Zeichenbreite, ohne Umbruch; ist sie breiter als der Bereich,
/// laesst sie sich seitlich wischen und darunter steht "→ wischen". In der groessten Stufe muss sie wischbar sein (sonst prueft der
/// Punkt nichts). U525 Schritt 7 (P12-846): das alte Szenario ist ersetzt und wird nicht mehr angeboten; geprueft wird seither seine
/// Übungsaufgabe im Format 2026 (<see cref="Fw6Uebung"/>, gleiche Nutzwertanalyse) mit ihrer Tabellen-Anlage im selben
/// <see cref="Tabellenkasten"/> wie bisher.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Titel des alten Szenarios mit der breitesten Tabelle der Aufgabenstellung (FISI), bis Schritt 7 geprueft.</summary>
    public const string Fw6TabellenSzenario = "Nutzwertanalyse zur Auswahl einer Firewall";

    /// <summary>U525: Übungsaufgabe 2026, die das Szenario <see cref="Fw6TabellenSzenario"/> ersetzt (Anlage 1 = Bewertungstabelle).</summary>
    public const string Fw6Uebung = "si_b1_u20";

    private static async Task<int> P11Fw6TabellenAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("Tabellen am Handy (FW6): FEHLER, " + text);
            funde++;
        }
        if (TopLevel.GetTopLevel(ansicht) is not Window fenster)
        {
            Messwerte.Notiere("Tabellen am Handy (FW6): ohne Fenster nicht geprueft");
            return 0;
        }
        var vorher = Zustand.Sicht;
        var (breiteVorher, hoeheVorher) = (fenster.Width, fenster.Height);
        if (vorher != Fachrichtungen.Systemintegration)
        {
            ansicht.SichtAnwenden(Fachrichtungen.Systemintegration);
            await Zustand.Inhalte;
        }
        if (Zustand.UebungBestand.Aufgabe(Fw6Uebung) is not { } uebung)
        {
            Fund("Übungsaufgabe " + Fw6Uebung + " fehlt");
            return funde;
        }
        var (hb, hh) = Hoechstgroesse(fenster);
        fenster.Width = Math.Min(SchmalBreite, hb);
        fenster.Height = Math.Min(SchmalHoehe, hh);
        await ansicht.BildFertigAsync();
        await ansicht.UebungFuerTestsAsync(Pruefungsteile.B1, uebung);
        var trainer = (TrainerSeite)ansicht.GebauteSeiten[Seiten.Trainer];
        await trainer.Geladen;
        var echt = trainer.Klausur!.Echt;
        for (var i = 0; i < 50 && !(echt.Uebung && echt.Aktiv); i++)
        {
            await Task.Delay(20);
        }
        if (!echt.Uebung || !echt.Aktiv)
        {
            Fund("Übungsaufgabe " + Fw6Uebung + " wurde nicht gezeigt");
            fenster.Width = breiteVorher;
            fenster.Height = hoeheVorher;
            return funde;
        }
        // Umschalter auf "Anlagen" (am Handy stehen sie nicht neben der Aufgabe)
        echt.ProbeReiter("1", true);
        var erwartet = uebung.Satz.Anlagen.Where(x => x.Art == "tabelle").Select(x => EchtFormatTeil.Tabelle(x.Spalten, x.Tabelle)).ToList();
        var zeilen = new List<string>();
        foreach (var stufe in Einstellungen.Schriftgroessen)
        {
            Schrift.Anwenden(Zustand.SchriftFaktor(stufe));
            await ansicht.BildFertigAsync();
            await ansicht.BildFertigAsync();
            var tabellen = trainer.Nachfahren().OfType<Tabellenkasten>().Where(t => t.IsEffectivelyVisible).ToList();
            if (erwartet.Count == 0 || tabellen.Count != erwartet.Count)
            {
                Fund(string.Create(inv, $"{stufe}: {tabellen.Count} Tabellenbereiche statt {erwartet.Count}"));
                continue;
            }
            for (var i = 0; i < tabellen.Count; i++)
            {
                var t = tabellen[i];
                var anzahl = erwartet[i].Split('\n').Length;
                var gesetzt = t.Zeilen.TextLayout.TextLines.Count;
                var breiter = t.Rollen.Extent.Width > t.Rollen.Viewport.Width + 0.5;
                zeilen.Add(string.Create(inv, $"{stufe} {t.Zeilen.FontSize:0.0} pt, {t.Rollen.Extent.Width:F0}/{t.Rollen.Viewport.Width:F0}{(t.WischHinweis ? " wischen" : "")}"));
                if (t.Zeilen.Text != erwartet[i] || gesetzt != anzahl)
                {
                    Fund(string.Create(inv, $"{stufe}: Tabelle {i + 1} mit {gesetzt} Zeilen statt {anzahl} oder anderem Text"));
                }
                if (breiter != t.WischHinweis)
                {
                    Fund(string.Create(inv, $"{stufe}: Tabelle {i + 1} {(breiter ? "ohne" : "mit")} Hinweis wischen"));
                }
                if (stufe == Einstellungen.Schriftgroessen[^1] && !breiter)
                {
                    Fund(string.Create(inv, $"{stufe}: Tabelle {i + 1} ist nicht wischbar, der Punkt prueft nichts"));
                }
            }
        }
        Messwerte.Notiere("Tabellen am Handy (FW6, " + Fw6Uebung + " " + uebung.Satz.Aufgaben[0].Titel + "): " + string.Join("; ", zeilen) + (funde == 0 ? "" : " FEHLER"));
        Schrift.Anwenden(Zustand.SchriftFaktor(Einstellungen.Schriftgroesse(Zustand.Werte)));
        echt.UebungVerwerfenFuerTests();
        fenster.Width = breiteVorher;
        fenster.Height = hoeheVorher;
        if (vorher != Fachrichtungen.Systemintegration)
        {
            ansicht.SichtAnwenden(vorher);
            await Zustand.Inhalte;
        }
        await ansicht.BildFertigAsync();
        return funde;
    }
}
