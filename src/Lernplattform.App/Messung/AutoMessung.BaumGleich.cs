using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Lernplattform.Views;

namespace Lernplattform.Messung;

public static partial class AutoMessung
{
    /// <summary>
    /// Weisung L-60: <see cref="SichtbarerBaum.Nachfahren"/> und <see cref="SichtbarerBaum.LogischeNachfahren"/> laufen
    /// ohne Rekursion (weniger Muell, kuerzere Pausen der Speicherbereinigung). Diese Probe vergleicht sie auf dem ganzen
    /// Fenster (Seite Optionen offen, unsichtbare Seiten im Stapel) Element fuer Element mit der alten rekursiven Form;
    /// Gegenprobe: eine Liste mit vertauschten Nachbarn muss als ungleich erkannt werden.
    /// </summary>
    private static int BaumGleichPruefen(MainView ansicht)
    {
        // Weisung L-65 (L-30): zugeklappte Gruppen der Optionen haengen ihren Inhalt nicht mehr ins Fenster; fuer einen
        // grossen Baum wie bisher alle Gruppen offen, danach wieder zu
        var optionen = ansicht.GebauteSeiten.GetValueOrDefault(Seiten.Optionen) as OptionenSeite;
        optionen?.AlleGruppenAufFuerTests();
        try
        {
            return BaumGleichVergleichen(ansicht);
        }
        finally
        {
            optionen?.GruppenZu();
        }
    }

    private static int BaumGleichVergleichen(MainView ansicht)
    {
        var oben = (Visual)TopLevel.GetTopLevel(ansicht)!;
        var neu = oben.Nachfahren().ToList();
        var alt = AlteNachfahren(oben).ToList();
        var logischNeu = ((ILogical)oben).LogischeNachfahren().ToList();
        var logischAlt = AlteLogischeNachfahren(oben).ToList();
        var vertauscht = new List<Visual>(alt);
        if (vertauscht.Count >= 2)
        {
            (vertauscht[0], vertauscht[1]) = (vertauscht[1], vertauscht[0]);
        }
        var gleich = neu.SequenceEqual(alt) && logischNeu.SequenceEqual(logischAlt);
        var gegenprobe = !vertauscht.SequenceEqual(alt);
        var ok = gleich && gegenprobe && alt.Count > 1000;
        Messwerte.Notiere(ok
            ? $"Baumsuche ohne Rekursion (L-60): gleich der alten Form ({neu.Count} sichtbar, {logischNeu.Count} logisch), Gegenprobe erkannt"
            : $"Baumsuche ohne Rekursion (L-60): FEHLER (sichtbar {neu.Count}/{alt.Count}, logisch {logischNeu.Count}/{logischAlt.Count}, gleich {gleich}, Gegenprobe {gegenprobe})");
        return ok ? 0 : 1;
    }

    /// <summary>Die alte rekursive Form (bis A 1.64.0), nur als Vergleich fuer die Probe.</summary>
    private static IEnumerable<Visual> AlteNachfahren(Visual wurzel)
    {
        foreach (var kind in wurzel.GetVisualChildren())
        {
            if (SichtbarerBaum.Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            foreach (var tiefer in AlteNachfahren(kind))
            {
                yield return tiefer;
            }
        }
    }

    private static IEnumerable<ILogical> AlteLogischeNachfahren(ILogical wurzel)
    {
        foreach (var kind in wurzel.LogicalChildren)
        {
            if (SichtbarerBaum.Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            foreach (var tiefer in AlteLogischeNachfahren(kind))
            {
                yield return tiefer;
            }
        }
    }
}
