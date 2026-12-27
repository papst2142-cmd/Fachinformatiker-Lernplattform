using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 0.89.0 (Inhaltspakete W3, Weisung P12-297 W3-4 und B) im Start-Test: echtes Laden ueber die GitHub-Quelle von einem
/// nachgestellten GitHub (<see cref="ProbeGithub"/>, Release-Liste wie <c>paket_release.yml</c> sie anlegt). In den Optionen:
/// Suchen zeigt nur die Pakete (kein Entwurf, kein Vorab-Release, kein Programm-Release), ein Paket mit falscher Pruefsumme ist rot
/// und laesst den Datenordner gleich, das Probe-Paket <c>probe_quests</c> laedt gegen den digest. Danach im Spiel: Zug in die
/// Paket-Stadt, vor dem Moebelhaus „Auftrag annehmen“ bei Greta Sommer, Ticket loesen; die Zeile <c>ticket_erledigt</c> traegt den
/// Vorsatz, die Tickets von Stadt 1 bleiben. Jeder Knopf mit einer anderen Bedienung (Maus, Finger, Eingabetaste, Screenreader).
/// A 1.67.0 (Liste GU-46 A6): der Teil im alten Spiel (Zug, Greta, Ticket) faellt mit ihm weg; die Fahrt in die Paket-Stadt und
/// zurueck prueft das Godot-Spiel (<c>--zugreise-probe</c>, <c>GodotZugreiseTests</c>). Der Teil in den Optionen bleibt und
/// laeuft jetzt im Lernteil.
/// </summary>
public static partial class AutoMessung
{
    private const string QuestPaket = "probe_quests";

    /// <summary>Alle Texte der Teile in der Reihenfolge des Aufbaus (Start-Test 350, Fotos).</summary>
    internal static List<string> TexteVon(IEnumerable<Control> teile) =>
        [.. teile.SelectMany(t => t.SelbstUndLogischeNachfahren().OfType<TextBlock>()).Select(t => t.Text ?? "").Where(t => t.Length > 0)];

    private static async Task<int> PaketGithubAsync(MainView ansicht)
    {
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Paket GitHub: " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Paket GitHub " + punkt + ": " + wert);
                funde++;
            }
        }
        if (!File.Exists(Path.Combine(EchtOrdner, "github_releases.json")) || !File.Exists(Path.Combine(EchtOrdner, "probe_quests_1.fipaket")))
        {
            Pruefe("Probe-Liste", false, "github_releases.json oder probe_quests_1.fipaket fehlt in " + EchtOrdner);
            return funde;
        }
        var daten = Ablage.Datenordner();
        using var github = new ProbeGithub(EchtOrdner);
        Environment.SetEnvironmentVariable(PaketQuelle.Umgebung, github.Liste);
        PaketDienst.NeuFuerTests();
        try
        {
            await ansicht.ZeigeAsync(Seiten.Optionen);
            if (ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Optionen) is not OptionenSeite optionen)
            {
                Pruefe("Optionen", false, "nicht gebaut");
                return funde;
            }
            optionen.OeffneBereich(Optionen.Pakete, false);
            optionen.PaketeNeu();
            await ansicht.BildFertigAsync();
            var vorher = DatenAbdruck(daten);
            if (optionen.PaketSuchenKnopf is { } suchen)
            {
                await BedienenAsync(ansicht, suchen, "Maus");
                for (var i = 0; i < 200 && !suchen.IsEnabled; i++)
                {
                    await Task.Delay(20);
                    await ansicht.BildFertigAsync();
                }
            }
            var karten = optionen.PaketKarten.Keys.Order(StringComparer.Ordinal).ToList();
            Pruefe("Suchen nur Pakete", karten.SequenceEqual(["arkadeviertel", .. FachrichtungsPaket.Fachrichtungen.Select(FachrichtungsPaket.Kennung).Order(StringComparer.Ordinal), "probe_kaputt", QuestPaket]) && github.Abfragen.Contains("/releases"),
                string.Join(", ", karten) + " (Entwurf, Vorab und Programm-Release nicht dabei; die Fachrichtungs-Zeilen sind in der App enthalten) | Abfragen: " + string.Join(", ", github.Abfragen));

            // falsche Pruefsumme (Eingabetaste): roter Grund, nichts geladen, Datenordner gleich
            if (optionen.PaketKnoepfe.GetValueOrDefault("probe_kaputt")?.GetValueOrDefault(PaketKnopf.Laden) is { } kaputt)
            {
                await BedienenAsync(ansicht, kaputt, "Eingabetaste");
                await PaketWartenAsync(ansicht, optionen);
            }
            var soll = PaketTexte.Format(PaketTexte.ZustandFehler, PaketTexte.Format(PaketTexte.Pruefsumme, "probe_kaputt_1.fipaket"));
            var text = optionen.PaketKarten.TryGetValue("probe_kaputt", out var karte) ? TexteVon([karte]) : [];
            Pruefe("Falsche Pruefsumme rot", text.Contains(soll) && DatenAbdruck(daten) == vorher && github.Abfragen.Contains("/probe_quests_1.fipaket"),
                (text.Contains(soll) ? soll : "Grund FEHLT: " + string.Join(" | ", text)) + (DatenAbdruck(daten) is var nachher && nachher == vorher ? ", Datenordner unveraendert"
                    : ", Datenordner GEAENDERT (" + string.Join(", ", nachher.Split('\n').Except(vorher.Split('\n')).Select(z => z.Split(' ')[0])) + ")"));

            // Probe-Paket laden (Finger), gegen den digest geprueft
            if (optionen.PaketKnoepfe.GetValueOrDefault(QuestPaket)?.GetValueOrDefault(PaketKnopf.Laden) is { } laden)
            {
                await BedienenAsync(ansicht, laden, "Finger");
                await PaketWartenAsync(ansicht, optionen);
            }
            var geladen = PaketDienst.Verwaltung.Zeilen().FirstOrDefault(z => z.Kennung == QuestPaket);
            Pruefe("Laden von GitHub", geladen?.Zustand == PaketZustand.Geladen && PaketDienst.Verwaltung.Staedte().Any(s => s.Kopf.Kennung == QuestPaket)
                && geladen.Angebot?.Sha256 is { Length: 64 },
                (geladen?.ZustandText ?? "keine Zeile") + ", digest " + (geladen?.Angebot?.Sha256 ?? "FEHLT"));

        }
        catch (Exception x) when (x is SpielFehler or InvalidOperationException or IOException or KeyNotFoundException)
        {
            Pruefe("Ablauf", false, x.GetType().Name + ": " + x.Message);
        }
        finally
        {
            PaketQuelleWeg(null);
            await ansicht.BildFertigAsync();
        }
        return funde;
    }
}
