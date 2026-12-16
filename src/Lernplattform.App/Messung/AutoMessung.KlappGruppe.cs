using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Lernplattform.Views;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-66 Punkt 1: Gruppen der Optionen nach L-65 (Inhalt zugeklappt nicht im Fenster) bedienen sich wie vorher.
    /// 1. Tastatur: Fokus auf dem Kopf, Eingabetaste klappt auf, der Inhalt haengt im Fenster, Tab fuehrt in den Inhalt;
    ///    Eingabetaste klappt zu, Fokus bleibt am Kopf, Tab fuehrt nicht mehr in den Inhalt (Gegenprobe), der Inhalt haengt nicht
    ///    im Fenster. 2. Suche: ein Bereich in einer zugeklappten Gruppe wird aufgeklappt und oben gezeigt (open_area).
    /// </summary>
    private static async Task<int> KlappGruppePruefenAsync(MainView ansicht)
    {
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Optionen Gruppe (L-66) " + punkt + ": " + (ok ? "" : "FEHLER ") + wert);
            if (!ok)
            {
                funde++;
            }
        }
        await ansicht.ZeigeAsync(Seiten.Optionen);
        if (ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Optionen) is not OptionenSeite optionen || optionen.GruppenKlappen.Count < 2)
        {
            Pruefe("Seite", false, "Optionen ohne Gruppen");
            return funde;
        }
        optionen.GruppenZu();
        await ansicht.BildFertigAsync();
        var gruppe = optionen.GruppenKlappen[1];
        var inhalt = gruppe.Content as Visual;
        var kopf = gruppe.Nachfahren().OfType<Button>().FirstOrDefault();
        if (kopf is null || inhalt is null)
        {
            Pruefe("Kopf", false, "kein Kopf oder Inhalt");
            return funde;
        }
        bool InInhalt(IInputElement? e) => e is Visual v && (ReferenceEquals(v, inhalt) || v.GetVisualAncestors().Contains(inhalt));
        void Taste(Key taste)
        {
            kopf.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = taste, Source = kopf });
            kopf.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = taste, Source = kopf });
        }
        // Tab wie am Geraet: Taste am Kopf, die Tastatur-Navigation des Fensters setzt den Fokus weiter; danach zurueck zum Kopf
        IInputElement? NachTab()
        {
            kopf.Focus(NavigationMethod.Tab);
            Taste(Key.Tab);
            var ziel = TopLevel.GetTopLevel(kopf)?.FocusManager?.GetFocusedElement();
            kopf.Focus(NavigationMethod.Tab);
            return ziel;
        }
        var zuTab = NachTab();
        var zuDrin = inhalt.IsAttachedToVisualTree();
        Taste(Key.Enter);
        await ansicht.BildFertigAsync();
        var aufTab = NachTab();
        Pruefe("Eingabetaste klappt auf", gruppe.IsExpanded && inhalt.IsAttachedToVisualTree() && kopf.IsFocused,
            $"offen {gruppe.IsExpanded}, Inhalt im Fenster {inhalt.IsAttachedToVisualTree()}, Fokus am Kopf {kopf.IsFocused}");
        Pruefe("Tab fuehrt in den Inhalt", InInhalt(aufTab), (aufTab as Control)?.GetType().Name ?? "nichts");
        Taste(Key.Enter);
        await ansicht.BildFertigAsync();
        Pruefe("Eingabetaste klappt zu", !gruppe.IsExpanded && !inhalt.IsAttachedToVisualTree() && kopf.IsFocused,
            $"offen {gruppe.IsExpanded}, Inhalt im Fenster {inhalt.IsAttachedToVisualTree()}, Fokus am Kopf {kopf.IsFocused}");
        // Gegenprobe: zugeklappt (vorher und nachher) fuehrt Tab nicht in den Inhalt und der Inhalt haengt nicht im Fenster
        var nachTab = NachTab();
        Pruefe("Gegenprobe zu: Tab nicht in den Inhalt", !InInhalt(zuTab) && !InInhalt(nachTab) && !zuDrin,
            $"vorher {(zuTab as Control)?.GetType().Name ?? "nichts"}, nachher {(nachTab as Control)?.GetType().Name ?? "nichts"}, Inhalt vorher im Fenster {zuDrin}");
        // Suche (open_area): ein Bereich in einer zugeklappten Gruppe, alle Gruppen zu
        optionen.GruppenZu();
        await ansicht.BildFertigAsync();
        var bereich = Core.Texte.Optionen.Pakete;
        optionen.OeffneBereich(bereich, false);
        for (var i = 0; i < 3; i++)
        {
            await ansicht.BildFertigAsync();
        }
        var karte = optionen.Klappe(bereich);
        var rollen = optionen.Content as ScrollViewer;
        var y = karte is not null && rollen is not null ? karte.TranslatePoint(default, rollen)?.Y : null;
        Pruefe("Suche klappt die Gruppe auf und zeigt den Bereich", karte is { IsExpanded: true } && karte.IsAttachedToVisualTree()
            && optionen.GruppenKlappen.Count(g => g.IsExpanded) == 1 && optionen.GruppenKlappen.First(g => g.IsExpanded).Content is Visual offen
            && karte.GetVisualAncestors().Contains(offen) && y is { } oben && oben >= 0 && oben < rollen!.Viewport.Height - 40,
            $"Karte offen {karte?.IsExpanded}, im Fenster {karte?.IsAttachedToVisualTree()}, offene Gruppen {optionen.GruppenKlappen.Count(g => g.IsExpanded)}, Abstand oben {y:0}");
        optionen.GruppenZu();
        await ansicht.BildFertigAsync();
        return funde;
    }
}
