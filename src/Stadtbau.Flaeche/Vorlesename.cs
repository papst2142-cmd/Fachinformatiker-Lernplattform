namespace Stadtbau.Bausteine;

/// <summary>
/// Der Name, den ein Screenreader fuer ein Element vorliest: der eigene Name, sonst die Beschriftung, sonst der Text des Inhalts.
/// </summary>
public static class Vorlesename
{
    public static string? Von(Control c)
    {
        if (AutomationProperties.GetName(c) is { } eigener && !string.IsNullOrWhiteSpace(eigener))
        {
            return eigener;
        }
        if (AutomationProperties.GetLabeledBy(c) is { } schild && schild != c)
        {
            return Von(schild);
        }
        return c switch
        {
            TextBlock t => t.Text,
            ContentControl { Content: string s } => s,
            ContentControl { Content: Control innen } => Von(innen),
            _ => null,
        };
    }
}
