using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Lernplattform.Views;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-46 Frage 1a (Sammelliste 543): gebaute Seiten bleiben unsichtbar im Fenster. Pflicht-Gegenprobe:
    /// die Suchen der App und des Start-Tests (Knopfsuche, Layoutpruefung, Rundgang, Vorlesen ueber <see cref="SichtbarerBaum"/>),
    /// der Tastatur-Fokus (Tab-Reihenfolge) und der Bildschirmleser (Automation-Baum) sehen unsichtbare Seiten NICHT.
    /// Jeder Treffer in einer unsichtbaren Seite ist ein Fund. Gegenprobe: dieselben Pruefungen schlagen an, wenn die Seiten
    /// sichtbar geschaltet werden, und die rohe Avalonia-Suche findet sie (sie sind also wirklich im Fenster).
    /// </summary>
    private static async Task<int> UnsichtbareSeitenL46Async(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("  FEHLER: Unsichtbare Seiten L-46: " + text);
            funde++;
        }
        // mehrere grosse Seiten bauen und verstecken (Optionen mit ~3 600 Elementen, Rechner, Notizblock)
        foreach (var id in (string[])[Seiten.Optionen, Seiten.Rechner, Seiten.Notizblock, Seiten.Dashboard])
        {
            await ansicht.ZeigeAsync(id);
            await ansicht.BildFertigAsync();
        }
        var versteckt = ansicht.UnsichtbareSeiten;
        if (versteckt.Count == 0)
        {
            Fund("keine unsichtbare Seite im Fenster (Seiten bleiben nicht im Fenster)");
            return funde;
        }
        var menge = versteckt.ToHashSet();
        bool InVersteckter(object? element) => element is Visual v
            && (v is Control c && menge.Contains(c) || v.GetVisualAncestors().OfType<Control>().Any(menge.Contains));
        var oben = TopLevel.GetTopLevel(ansicht)!;

        (int Suche, int Tab, int Leser) Zaehlen()
        {
            var suche = oben.Nachfahren().Count(InVersteckter) + oben.LogischeNachfahren().Count(InVersteckter);
            // Tab wie ein echter Tastendruck, ganzer Umlauf ab dem ersten Tab-Halt
            var tab = 0;
            var erreicht = new HashSet<IInputElement>();
            IInputElement? schritt = ansicht.Nachfahren().OfType<Control>().FirstOrDefault(Tabziel);
            for (var i = 0; i < 5000 && schritt is not null && erreicht.Add(schritt); i++)
            {
                tab += InVersteckter(schritt) ? 1 : 0;
                schritt = Naechstes(schritt);
            }
            // Bildschirmleser: ganzer Automation-Baum ab dem Fenster
            var leser = 0;
            var offen = new Stack<AutomationPeer>([ControlAutomationPeer.CreatePeerForElement(oben)]);
            var besucht = 0;
            while (offen.Count > 0 && besucht++ < 100_000)
            {
                var peer = offen.Pop();
                if (peer is ControlAutomationPeer { Owner: var besitzer } && InVersteckter(besitzer))
                {
                    leser++;
                }
                foreach (var kind in peer.GetChildren())
                {
                    offen.Push(kind);
                }
            }
            return (suche, tab, leser);
        }

        var roh = oben.GetVisualDescendants().Count(InVersteckter);
        var (suche, tab, leser) = Zaehlen();
        Messwerte.Notiere(string.Create(inv,
            $"Unsichtbare Seiten L-46: {versteckt.Count} Seiten ({string.Join(", ", versteckt.Select(s => s.GetType().Name))}), roh im Fenster {roh} Elemente; gesehen: Suche {suche}, Tab {tab}, Bildschirmleser {leser} (Soll je 0)"));
        if (roh == 0)
        {
            Fund("rohe Suche findet die unsichtbaren Seiten nicht (Probe wirkungslos)");
        }
        if (suche > 0)
        {
            Fund($"Suche (Knopfsuche, Layoutpruefung, Rundgang) sieht {suche} Elemente unsichtbarer Seiten");
        }
        if (tab > 0)
        {
            Fund($"Tab erreicht {tab} Elemente unsichtbarer Seiten");
        }
        if (leser > 0)
        {
            Fund($"Bildschirmleser sieht {leser} Elemente unsichtbarer Seiten");
        }

        // Gegenprobe: dieselben Zaehler schlagen an, wenn die Seiten sichtbar sind
        foreach (var s in versteckt)
        {
            s.IsVisible = true;
        }
        await ansicht.BildFertigAsync();
        var (gSuche, gTab, gLeser) = Zaehlen();
        foreach (var s in versteckt)
        {
            s.IsVisible = false;
        }
        oben.FocusManager?.Focus(null);
        await ansicht.BildFertigAsync();
        Messwerte.Notiere(string.Create(inv, $"  Gegenprobe sichtbar geschaltet: Suche {gSuche}, Tab {gTab}, Bildschirmleser {gLeser} (Soll je > 0)"));
        if (gSuche == 0 || gTab == 0 || gLeser == 0)
        {
            Fund("Gegenprobe schlaegt nicht an (eine Pruefung saehe unsichtbare Seiten nicht einmal sichtbar)");
        }
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        return funde;
    }
}
