using System.Text;
using System.Text.RegularExpressions;


namespace Stadtbau.Messung;

/// <summary>
/// Phase 11 W2 (Weisung P11-20, Plan Phase 11 Abschnitt 3): jedes bedienbare Element einer gezeichneten Seite
/// hat einen Namen, den ein Screenreader vorliest (NVDA am PC, TalkBack am Handy). Bedienbar heisst: sichtbar,
/// eingeschaltet und mit der Tastatur erreichbar (Focusable). Der Name ist genau der, den der Screenreader
/// bekommt: <see cref="Vorlesename.Von"/> (eigener AutomationProperties.Name, die Beschriftung oder der Text des Inhalts). Nicht geprueft wird nur die 3D-Stadt des Spiels
/// (Nico 02.11.2026, Antwort 2a). Wird von <see cref="Layoutpruefung.Pruefe"/> als Pruefung (11) aufgerufen,
/// gilt also in allen Ansichten, Groessen und Schriftstufen des Start-Tests.
/// </summary>
public static partial class Namenspruefung
{
    public const string Kennung = "ohne Namen fuer den Screenreader: ";

    public static void Pruefe(Control wurzel, List<string> funde)
    {
        foreach (var element in wurzel.GetVisualDescendants().OfType<Control>())
        {
            if (Fund(element) is { } fund)
            {
                funde.Add(fund);
            }
        }
    }

    /// <summary>Fundzeile fuer ein bedienbares Element ohne Namen, sonst null.</summary>
    public static string? Fund(Control element)
    {
        if (!Bedienbar(element))
        {
            return null;
        }
        var name = Vorlesename.Von(element);
        return Brauchbar(name) ? null : Kennung + Beschreibung(element) + (string.IsNullOrWhiteSpace(name) ? "" : $" (liest \"{name}\")");
    }

    /// <summary>
    /// Ein Name taugt nur, wenn er Buchstaben oder Ziffern ausserhalb der Symbolschrift hat (ein Symbol aus
    /// fisi_symbole.otf liegt im privaten Bereich und klingt im Screenreader nach nichts) und kein Typname ist:
    /// der Screenreader laese sonst zum Beispiel "StackPanel".
    /// </summary>
    public static bool Brauchbar(string? name) =>
        !string.IsNullOrWhiteSpace(name) && !Typname().IsMatch(name)
        && name.EnumerateRunes().Any(r => Rune.IsLetterOrDigit(r) && !Privat(r.Value));

    [GeneratedRegex(@"^(Stadtbau|Lernplattform|System)(\.[A-Za-z_][A-Za-z0-9_`]*)+$")]
    private static partial Regex Typname();

    private static bool Privat(int zeichen) => zeichen is >= 0xE000 and <= 0xF8FF or >= 0xF0000;

    public static bool Bedienbar(Control element) =>
        element is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true }
        && element.Bounds.Width > 0 && element.Bounds.Height > 0;

    /// <summary>Wo das Element steht: Typ, dann der naechste sichtbare Text darueber (zum Finden im Bild).</summary>
    private static string Beschreibung(Control element)
    {
        var text = element.GetVisualAncestors().OfType<Control>()
            .Select(v => v.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.Text))?.Text)
            .FirstOrDefault(t => t is not null);
        var kurz = text is null ? "" : text.Length <= 40 ? text : text[..40] + "…";
        return $"{element.GetType().Name} bei \"{kurz}\"";
    }
}
