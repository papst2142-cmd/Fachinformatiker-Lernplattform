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
    /// <remarks>
    /// Weisung L-60: frueher rekursiv (je Ebene ein eigener Aufzaehler, jedes Element lief durch alle Aufzaehler ueber
    /// ihm). Bei ~3 700 Elementen der Seite Optionen und Tiefe ~40 waren das im Start-Test ~14 GB Muell und damit die
    /// meisten Pausen der Speicherbereinigung auf dem Mac. Jetzt ein Stapel mit Liste und Stelle: gleiche Reihenfolge
    /// (Tiefe zuerst, Kinder in Avalonia-Reihenfolge), gleich spaet gelesen (Kinder eines Elements erst nach seiner
    /// Rueckgabe), aber nur ein Aufzaehler je Suche. Die Gleichheit mit der alten Form prueft der Start-Test
    /// (<c>AutoMessung.BaumGleich</c>).
    /// </remarks>
    internal static IEnumerable<Visual> Nachfahren(this Visual wurzel)
    {
        var stapel = new Stack<(IReadOnlyList<Visual> Kinder, int Stelle)>();
        stapel.Push((Kinder(wurzel), 0));
        while (stapel.Count > 0)
        {
            var (kinder, stelle) = stapel.Pop();
            if (stelle >= kinder.Count)
            {
                continue;
            }
            stapel.Push((kinder, stelle + 1));
            var kind = kinder[stelle];
            if (Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            stapel.Push((Kinder(kind), 0));
        }
    }

    private static IReadOnlyList<Visual> Kinder(Visual element) => element.GetVisualChildren() as IReadOnlyList<Visual> ?? [.. element.GetVisualChildren()];

    /// <summary>Wie <c>GetSelfAndVisualDescendants</c>, ohne unsichtbare Seiten unterhalb der Wurzel.</summary>
    internal static IEnumerable<Visual> SelbstUndNachfahren(this Visual wurzel) => Nachfahren(wurzel).Prepend(wurzel);

    /// <summary>Wie <c>GetLogicalDescendants</c>, ohne unsichtbare Seiten.</summary>
    /// <remarks>Weisung L-60: wie <see cref="Nachfahren"/> ohne Rekursion, gleiche Reihenfolge.</remarks>
    internal static IEnumerable<ILogical> LogischeNachfahren(this ILogical wurzel)
    {
        var stapel = new Stack<(IReadOnlyList<ILogical> Kinder, int Stelle)>();
        stapel.Push((wurzel.LogicalChildren, 0));
        while (stapel.Count > 0)
        {
            var (kinder, stelle) = stapel.Pop();
            if (stelle >= kinder.Count)
            {
                continue;
            }
            stapel.Push((kinder, stelle + 1));
            var kind = kinder[stelle];
            if (Verborgen(kind))
            {
                continue;
            }
            yield return kind;
            stapel.Push((kind.LogicalChildren, 0));
        }
    }

    /// <summary>Wie <c>GetSelfAndLogicalDescendants</c>, ohne unsichtbare Seiten unterhalb der Wurzel.</summary>
    internal static IEnumerable<ILogical> SelbstUndLogischeNachfahren(this ILogical wurzel) => LogischeNachfahren(wurzel).Prepend(wurzel);
}
