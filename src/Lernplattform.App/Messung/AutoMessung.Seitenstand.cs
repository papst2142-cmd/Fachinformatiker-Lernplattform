using System.Globalization;
using Lernplattform.Core.Inhalte;
using Lernplattform.Programm;
using Lernplattform.Views;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-46 Frage 3a: Notizblock und Fortschritt rechnen beim erneuten Zeigen nur neu, wenn sich etwas geaendert
    /// hat. Probe: ohne Aenderung wird nichts neu gerechnet (sonst bleibt der Seitenwechsel langsam), nach einer neuen
    /// Antwort zeigt die Seite beim naechsten Zeigen den neuen Stand (sonst sieht man alte Werte). Beides Fund.
    /// </summary>
    private static async Task<int> SeitenstandL46Async(MainView ansicht, Lerninhalte? inhalte)
    {
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("  FEHLER: Seitenstand L-46: " + text);
            funde++;
        }
        var karte = inhalte?.Karteikarten.FirstOrDefault(k => k.Frage is not null && k.Fachbereich is not null);
        if (karte is null)
        {
            Messwerte.Notiere("Seitenstand L-46: keine Karteikarte, Probe entfaellt");
            return 0;
        }
        await ansicht.ZeigeAsync(Seiten.Notizblock);
        await ansicht.ZeigeAsync(Seiten.Fortschritt);
        if (ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Notizblock) is not NotizblockSeite notiz
            || ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Fortschritt) is not FortschrittSeite fortschritt)
        {
            Fund("Notizblock oder Fortschritt nicht gebaut");
            return funde;
        }
        await notiz.Geladen;
        await fortschritt.Geladen;
        long Heute() => fortschritt.WerteFuerProbe?.Reihe(7, DateOnly.FromDateTime(DateTime.Now), null).Werte.Sum() ?? -1;
        bool ImNotizblock() => notiz.Eintraege.Any(e => Equals(e.Schluessel, karte.Frage));

        // 1. ohne Aenderung: beide Seiten zeigen den alten Stand weiter, ohne zu rechnen
        var notizGespart = notiz.NeuGespart;
        var fortschrittGespart = fortschritt.NeuGespart;
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        await ansicht.ZeigeAsync(Seiten.Notizblock);
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        await ansicht.ZeigeAsync(Seiten.Fortschritt);
        await fortschritt.Geladen;
        Messwerte.Notiere(string.Create(CultureInfo.InvariantCulture,
            $"Seitenstand L-46 ohne Aenderung: Notizblock gespart {notiz.NeuGespart - notizGespart}, Fortschritt gespart {fortschritt.NeuGespart - fortschrittGespart} (Soll je 1)"));
        if (notiz.NeuGespart != notizGespart + 1)
        {
            Fund("Notizblock rechnet ohne Aenderung neu");
        }
        if (fortschritt.NeuGespart != fortschrittGespart + 1)
        {
            Fund("Fortschritt rechnet ohne Aenderung neu");
        }

        // 2. neue Antwort (falsch beantwortete Karteikarte): beim naechsten Zeigen sichtbar
        var heuteVorher = Heute();
        notizGespart = notiz.NeuGespart;
        fortschrittGespart = fortschritt.NeuGespart;
        if (!Zustand.Schreiber.KarteSpeichern(karte.Fachbereich!, karte.Frage!, "karte", false))
        {
            Fund("Antwort nicht gespeichert");
            return funde;
        }
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        await ansicht.ZeigeAsync(Seiten.Notizblock);
        var imNotizblock = ImNotizblock();
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        await ansicht.ZeigeAsync(Seiten.Fortschritt);
        await fortschritt.Geladen;
        var heuteNachher = Heute();
        Messwerte.Notiere(string.Create(CultureInfo.InvariantCulture,
            $"Seitenstand L-46 nach neuer Antwort: Karte im Notizblock {imNotizblock}, Fortschritt Aufgaben 7 Tage {heuteVorher} -> {heuteNachher}"));
        if (notiz.NeuGespart != notizGespart || !imNotizblock)
        {
            Fund("Notizblock zeigt die neue Antwort nicht");
        }
        if (fortschritt.NeuGespart != fortschrittGespart || heuteNachher != heuteVorher + 1)
        {
            Fund("Fortschritt zeigt die neue Antwort nicht");
        }
        await ansicht.ZeigeAsync(Seiten.Dashboard);
        return funde;
    }
}
