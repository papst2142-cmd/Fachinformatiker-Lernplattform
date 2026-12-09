using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace Lernplattform.Views;

/// <summary>
/// Weisung L-46 Frage 1a (Sammelliste 543): unsichtbare Seiten bleiben im Fenster. Wer den Baum unter dem Fenster
/// durchsucht (Start-Test, Layoutpruefung, Rundgang, Knopfsuche, Vorlesen, Markierung), darf sie nicht sehen; der Baum
/// soll aussehen wie vor 543, als versteckte Seiten ausgehaengt waren. Darum gehen alle Suchen der App ueber diese
/// Methoden statt ueber <c>GetVisualDescendants</c>/<c>GetLogicalDescendants</c> von Avalonia (Test
/// <c>SichtbarerBaumTests</c> prueft das im Quelltext): gleiche Reihenfolge wie Avalonia (Tiefe zuerst), aber eine
/// unsichtbare Seite des Seitenstapels unterhalb der Wurzel wird samt Inhalt uebersprungen. Ist die Wurzel selbst eine
/// versteckte Seite (eine Probe arbeitet gezielt auf ihr), sieht man ihren Inhalt wie frueher an der ausgehaengten Seite.
/// </summary>
internal static class SichtbarerBaum
{
    /// <summary>Unsichtbare Seite des Stapels: wird bei der Suche uebersprungen.</summary>
    internal static bool Verborgen(object element) => element is Control { IsVisible: false } c && SeitenSicht.IstSeite(c);

    /// <summary>Wie <c>GetVisualDescendants</c>, ohne unsichtbare Seiten.</summary>
    internal static IEnumerable<Visual> Nachfahren(this Visual wurzel)
    {
        foreach (var kind in wurzel.GetVisualChildren())
        {
            if (Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            foreach (var tiefer in Nachfahren(kind))
            {
                yield return tiefer;
            }
        }
    }

    /// <summary>Wie <c>GetSelfAndVisualDescendants</c>, ohne unsichtbare Seiten unterhalb der Wurzel.</summary>
    internal static IEnumerable<Visual> SelbstUndNachfahren(this Visual wurzel) => Nachfahren(wurzel).Prepend(wurzel);

    /// <summary>Wie <c>GetLogicalDescendants</c>, ohne unsichtbare Seiten.</summary>
    internal static IEnumerable<ILogical> LogischeNachfahren(this ILogical wurzel)
    {
        foreach (var kind in wurzel.LogicalChildren)
        {
            if (Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            foreach (var tiefer in LogischeNachfahren(kind))
            {
                yield return tiefer;
            }
        }
    }

    /// <summary>Wie <c>GetSelfAndLogicalDescendants</c>, ohne unsichtbare Seiten unterhalb der Wurzel.</summary>
    internal static IEnumerable<ILogical> SelbstUndLogischeNachfahren(this ILogical wurzel) => LogischeNachfahren(wurzel).Prepend(wurzel);
}
