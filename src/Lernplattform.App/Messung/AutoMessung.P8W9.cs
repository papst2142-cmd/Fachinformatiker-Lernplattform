using System.Diagnostics;
using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 8 W9 (Weisung P8-32): Hoerprobe (der Spielteil mit der Stadt je Jahreszeit fiel mit dem alten Spiel weg, A 1.67.0;
/// die Jahreszeiten des Godot-Spiels prueft die Bilderprobe). Lernteil: jeden Ton-Regler verstellen, je Regler genau ein Beispiel
/// (im stillen Dienst gezaehlt), derselbe Regler stapelt nicht.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Lernteil: jeden Ton-Regler verstellen und zurueck; je Regler ein Beispiel, kein Stapeln (danach wie vorher).</summary>
    private static async Task<int> P8W9HoerprobeAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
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
            Messwerte.Notiere("  FEHLER: Optionen W9: Optionen nicht gebaut");
            return 1;
        }
        if (optionen.Klappe(Optionen.Ton) is { } klappe)
        {
            klappe.IsExpanded = true;
        }
        await ansicht.BildFertigAsync();
        Pruefe("Satz zur Hörprobe", TonTexte.ReglerSatz.EndsWith("Beim Verstellen hörst du ein kurzes Beispiel.", StringComparison.Ordinal), TonTexte.ReglerSatz);
        var startsVorher = TonDienst.ProbeStarts;
        var zeilen = new List<string>();
        var ok = true;
        foreach (var schluessel in (string[])[TonEinstellungen.Gesamt, TonEinstellungen.Musik, TonEinstellungen.Umgebung])
        {
            if (optionen.TonRegler.GetValueOrDefault(schluessel) is not { } regler || Hoerprobe.Fuer(schluessel) is not { } probe)
            {
                Pruefe("Hörprobe " + schluessel, false, "Regler fehlt");
                continue;
            }
            var anlass = Hoerprobe.Schluessel(probe);
            var vorher = TonDienst.Anlaesse.GetValueOrDefault(anlass);
            var wert = regler.Value;
            // zweimal verstellen (hin und zurueck): ein Beispiel, das zweite Verstellen klingt im selben weiter
            regler.Value = wert >= 50 ? wert - 10 : wert + 10;
            await ansicht.BildFertigAsync();
            regler.Value = wert;
            await ansicht.BildFertigAsync();
            var neu = TonDienst.Anlaesse.GetValueOrDefault(anlass) - vorher;
            ok &= neu == 1;
            zeilen.Add(string.Create(inv, $"{anlass} +{neu}"));
        }
        var starts = TonDienst.ProbeStarts - startsVorher;
        Pruefe("Hörprobe je Regler", ok && starts == 3 && TonDienst.ProbeStimmenAnzahl <= 2,
            string.Join(", ", zeilen) + string.Create(inv, $"; {starts} Beispiele, {TonDienst.ProbeStimmenAnzahl} Stimmen zugleich"));
        if (optionen.Klappe(Optionen.Ton) is { } zu)
        {
            zu.IsExpanded = false;
        }
        // A 1.67.0 (Lauf 1704): die Regler schreiben erst 500 ms nach dem letzten Verstellen; ohne sofortiges Speichern landete dieses
        // Schreiben von einstellungen.json im naechsten Schritt (Paket GitHub vergleicht dort den Datenordner vor und nach einem
        // abgelehnten Paket) und machte ihn auf schnellen Rechnern rot. Der Schritt endet darum ohne ausstehendes Schreiben.
        optionen.TonSpeichern();
        await ansicht.BildFertigAsync();
        return funde;
    }
}
