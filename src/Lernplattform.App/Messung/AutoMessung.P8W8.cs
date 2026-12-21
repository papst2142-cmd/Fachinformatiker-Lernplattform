using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 8 W8 (Weisungen P8-17, P8-17b, P8-17c, P8-17d): Musik und Geraeusche, Vollbild, Tastenbelegung. Im Pruefstand
/// ist der Ton still (<c>LERNPLATTFORM_TON=aus</c>), der Dienst zaehlt nur die Anlaesse. Der Spielteil (Schritte, Tueren, eigene
/// Lieder im alten Spiel) fiel mit ihm weg (A 1.67.0, Liste GU-46 A6). Lernteil: die
/// drei Karten in den Optionen (Taste neu belegen, doppelt, Esc, Standard; Vollbild ein und aus) und ihre Ansichten.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Anzahl der Ansichten der Welle W8 je Groesse und Stufe (fuer den Bericht).</summary>
    public const int P8W8AnsichtenAnzahl = 4;

    /// <summary>Name des Sinustons, den der Start-Test als eigenes Lied in den Ordner musik legt (und wieder entfernt).</summary>
    private const string ProbeLied = "Probe Sinus.wav";

    /// <summary>Lernteil: die Karten "Tastenbelegung" und "Vollbild" bedienen (gespeichert, danach wie vorher).</summary>
    private static async Task<int> P8W8OptionenAsync(MainView ansicht)
    {
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Optionen: " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Optionen " + punkt + ": " + wert);
                funde++;
            }
        }
        await ansicht.ZeigeAsync(Seiten.Optionen);
        if (ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Optionen) is not OptionenSeite optionen)
        {
            Messwerte.Notiere("  FEHLER: Optionen W8: Optionen nicht gebaut");
            return 1;
        }
        foreach (var id in (string[])[Optionen.Ton, Optionen.Vollbild, Optionen.Tasten])
        {
            if (optionen.Klappe(id) is { } klappe)
            {
                klappe.IsExpanded = true;
            }
            else
            {
                Pruefe("Karte " + id, false, "fehlt");
            }
        }
        await ansicht.BildFertigAsync();
        Pruefe("Musik und Geräusche", optionen.TonRegler.Count == 3 && optionen.LiedOrte.Count == 3
            && optionen.LiedOrte.GetValueOrDefault(TonEinstellungen.Innen)?.IsChecked == true,
            $"{optionen.TonRegler.Count} Regler, {optionen.LiedOrte.Count} Orte, Vorgabe {TonEinstellungen.Lesen(Zustand.Werte).MusikOrte}");
        try
        {
            // Taste neu belegen
            // Welle A 0.95.0: W ist jetzt „Gehen: vorwärts“, darum die freie Taste Y
            optionen.TasteWarten(Tastenbelegung.Naeher);
            var ok = optionen.TasteNehmen("Y");
            var knopf = optionen.TastenKnoepfe[Tastenbelegung.Naeher].Nachfahren().OfType<TextBlock>().FirstOrDefault()?.Text;
            Pruefe("Taste neu belegen", ok == Tastenbelegung.Ergebnis.Ok && Tastenbelegung.Aktuell.AufgabeFuer("Y") == Tastenbelegung.Naeher
                && Zustand.Werte[Tastenbelegung.Schluessel]?.ToJsonString() == "{\"naeher\":\"Y\"}" && knopf == "Y",
                $"{ok}, Knopf {knopf}, gespeichert {Zustand.Werte[Tastenbelegung.Schluessel]?.ToJsonString()}");
            // doppelt: Meldung, nichts geaendert
            optionen.TasteWarten(Tastenbelegung.Hinein);
            var doppelt = optionen.TasteNehmen("Q");
            await ansicht.BildFertigAsync();
            Pruefe("Taste doppelt", doppelt == Tastenbelegung.Ergebnis.Doppelt && optionen.TastenMeldung is { IsVisible: true }
                && Tastenbelegung.Aktuell.AufgabeFuer("Q") == Tastenbelegung.DrehLinks, optionen.TastenMeldung?.Text ?? "keine Meldung");
            // Esc bricht ab
            optionen.TasteWarten(Tastenbelegung.Links);
            var abbruch = optionen.TasteNehmen(Tastenbelegung.Abbrechen);
            Pruefe("Esc bricht ab", abbruch is null && Tastenbelegung.Aktuell.Tasten(Tastenbelegung.Links).SequenceEqual(["Left"]), abbruch?.ToString() ?? "abgebrochen");
            // Standard
            var standard = optionen.TastenStandard();
            Pruefe("Standard wiederherstellen", standard && Tastenbelegung.Aktuell.IstStandard && Zustand.Werte[Tastenbelegung.Schluessel] is null,
                Tastenbelegung.Aktuell.IstStandard ? "Standard" : "noch eigene Tasten");

            // Vollbild ein und aus (gespeichert)
            if (optionen.VollbildSchalter is { } schalter)
            {
                var war = Vollbild.Dauerhaft;
                schalter.IsChecked = !war;
                await ansicht.BildFertigAsync();
                var umgeschaltet = Vollbild.Dauerhaft == !war && VollbildWahl.Lesen(Zustand.Werte) == !war;
                schalter.IsChecked = war;
                await ansicht.BildFertigAsync();
                Pruefe("Vollbild ein und aus", umgeschaltet && Vollbild.Dauerhaft == war && VollbildWahl.Lesen(Zustand.Werte) == war,
                    umgeschaltet ? "umgeschaltet und zurück" : "nicht umgeschaltet");
            }
            else
            {
                Pruefe("Vollbild", false, "kein Schalter");
            }
            // Patch A 0.37.0 (Sammelliste 205): "Bildschirm für Vollbild" nur ab zwei Bildschirmen (hier einer), mit zwei
            // vorgetaeuschten sichtbar, mit Namen, Wahl gespeichert und wieder Vorgabe. Weisung L-65 (L-30): die Karte offen
            // (eine zugeklappte Gruppe haengt ihren Inhalt nicht ins Fenster, die Karte liest Bildschirme erst beim Oeffnen neu)
            optionen.OeffneBereich(Core.Texte.Optionen.Vollbild, false);
            await ansicht.BildFertigAsync();
            Pruefe("Bildschirm für Vollbild bei einem Bildschirm verborgen", optionen.BildschirmZeile is { IsVisible: false },
                $"{Vollbild.AlleBildschirme().Count} Bildschirm(e), Zeile sichtbar {optionen.BildschirmZeile?.IsVisible}");
            Vollbild.BildschirmeFuerTests = [new Bildschirm(0, 0, 1920, 1080, true, "A"), new Bildschirm(1920, 0, 2560, 1440, false, "B")];
            try
            {
                Vollbild.BildschirmNeu();
                await ansicht.BildFertigAsync();
                var auswahl = optionen.BildschirmAuswahl;
                var eintraege = auswahl?.ItemsSource?.Cast<object>().Select(o => o.ToString()).ToList() ?? [];
                Pruefe("Bildschirm für Vollbild bei zwei Bildschirmen", optionen.BildschirmZeile is { IsVisible: true } && auswahl is { SelectedIndex: 0 }
                    && eintraege.SequenceEqual([TonTexte.VollbildFenster, "Bildschirm 1 (1920 × 1080, Hauptbildschirm)", "Bildschirm 2 (2560 × 1440)"])
                    && Avalonia.Automation.AutomationProperties.GetName(auswahl) == TonTexte.VollbildBildschirm,
                    string.Join(" | ", eintraege));
                if (auswahl is not null)
                {
                    auswahl.SelectedIndex = 2;
                    await ansicht.BildFertigAsync();
                    var gemerkt = VollbildBildschirm.Lesen(Zustand.Werte);
                    auswahl.SelectedIndex = 0;
                    await ansicht.BildFertigAsync();
                    Pruefe("Bildschirm für Vollbild gemerkt und zurück", gemerkt is { X: 1920, Breite: 2560, Hoehe: 1440, Name: "B" }
                        && Zustand.Werte[VollbildBildschirm.Schluessel] is null, $"gemerkt {gemerkt}, danach {Zustand.Werte[VollbildBildschirm.Schluessel]?.ToJsonString() ?? "Vorgabe"}");
                }
            }
            finally
            {
                Vollbild.BildschirmeFuerTests = null;
                Vollbild.BildschirmNeu();
            }
        }
        finally
        {
            optionen.TastenStandard();
            foreach (var id in (string[])[Optionen.Ton, Optionen.Vollbild, Optionen.Tasten])
            {
                if (optionen.Klappe(id) is { } klappe)
                {
                    klappe.IsExpanded = false;
                }
            }
        }
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        return funde;
    }

    /// <summary>Ansichten: "Musik und Geräusche" mit einem eigenen Lied, "Vollbild", "Tastenbelegung" mit Meldung (ohne Speichern),
    /// seit Phase 1 (GP-38) "Grafik" mit dem Abschnitt "Spiel: neue Darstellung (Test)".</summary>
    private static async IAsyncEnumerable<string> P8W8Ansichten(MainView ansicht)
    {
        await ansicht.ZeigeAsync(Seiten.Optionen);
        if (ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Optionen) is not OptionenSeite optionen)
        {
            yield break;
        }
        void Nur(string id)
        {
            foreach (var bereich in optionen.Angezeigt)
            {
                if (optionen.Klappe(bereich.Id) is { } klappe)
                {
                    klappe.IsExpanded = bereich.Id == id;
                }
            }
        }
        async Task ObenAsync(string id)
        {
            await ansicht.BildFertigAsync();
            optionen.Klappe(id)?.BringIntoView();
            await ansicht.BildFertigAsync();
        }
        var lieder = TonDienst.Lieder;
        if (lieder is not null)
        {
            using var wav = new MemoryStream();
            Tondekoder.WavSchreiben(wav, Tondekoder.Sinus(440, 0.2, Mischer.Rate), Mischer.Rate);
            wav.Position = 0;
            lieder.Hinzufuegen(wav, ProbeLied);
        }
        try
        {
            optionen.LiederNeu();
            Nur(Optionen.Ton);
            await ObenAsync(Optionen.Ton);
            yield return "optionen/musik-und-geraeusche";
        }
        finally
        {
            lieder?.Entfernen(ProbeLied);
            optionen.LiederNeu();
        }
        Nur(Optionen.Vollbild);
        await ObenAsync(Optionen.Vollbild);
        yield return "optionen/vollbild";
        Nur(Optionen.Tasten);
        optionen.TasteWarten(Tastenbelegung.Hinein);
        optionen.TasteNehmen("Q");
        await ObenAsync(Optionen.Tasten);
        yield return "optionen/tastenbelegung";
        optionen.TastenStandard();
        // Phase 1 (GP-38): Grafik mit der Zeile „Neue Darstellung nutzt: …“ unter „Zeichenweg“ im Blick (seit A 1.67.0 ohne die
        // Wahl „Gewohnte Darstellung / Godot (Test)“; ohne Godot-Teil im Paket steht der Abschnitt nicht da)
        Nur(Optionen.Grafik);
        await ansicht.BildFertigAsync();
        optionen.GodotZeile?.BringIntoView();
        await ansicht.BildFertigAsync();
        yield return "optionen/grafik-neue-darstellung";
        Nur("");
        await ansicht.BildFertigAsync();
    }
}
