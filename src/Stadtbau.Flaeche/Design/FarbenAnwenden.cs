using Lernplattform.Core.Design;

namespace Stadtbau.Bausteine;

/// <summary>
/// Setzt eine berechnete Farbwelt als Ressourcen der Anwendung. Alle Flaechen
/// und Schriften holen ihre Farbe ueber "Pinsel.&lt;name&gt;" bzw. "Verlauf.&lt;name&gt;"
/// (DynamicResource); ein Wechsel tauscht nur diese Werte aus, die Oberflaeche
/// wird nicht neu aufgebaut.
/// </summary>
public static class FarbenAnwenden
{
    public static Palette Aktuell { get; private set; } =
        Farbwelt.Berechne(Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);

    /// <summary>Setzt alle Farben der Farbwelt in einem Schritt.</summary>
    public static void Anwenden(Palette palette)
    {
        Aktuell = palette;
        Ressourcen.Setzen(Eintraege(palette));
    }

    /// <summary>Alle Ressourcen einer Farbwelt (Schluessel und Pinsel), in der Reihenfolge wie bisher gesetzt.</summary>
    internal static List<KeyValuePair<string, object?>> Eintraege(Palette palette)
    {
        var liste = new List<KeyValuePair<string, object?>>();
        void Setzen(string schluessel, object wert) => liste.Add(new(schluessel, wert));
        foreach (var (name, hex) in palette.Farben)
        {
            Setzen("Pinsel." + name, new SolidColorBrush(Color.Parse(hex)));
        }
        // Weisung P12-434: Pille der unteren Leiste, im Hellen so deutlich wie im Entwurf (aus der Farbwelt abgeleitet)
        Setzen("Pinsel.pille", new SolidColorBrush(Color.Parse(Leistenpille.Farbe(palette))));
        foreach (var (name, (von, bis)) in palette.Verlaeufe)
        {
            Setzen("Verlauf." + name, new LinearGradientBrush(Color.Parse(von), Color.Parse(bis), true));
        }
        // A 0.12.2: Verlaeufe von links nach rechts wie gradient() am Handy (Knoepfe), ausser "hero" (Banner schraeg)
        foreach (var (name, (von, bis)) in palette.Verlaeufe)
        {
            Setzen("VerlaufW." + name, Waagerecht(Color.Parse(von), Color.Parse(bis)));
        }
        foreach (var (a, b) in Paare)
        {
            Setzen(PaarSchluessel(a, b), Waagerecht(Color.Parse(palette.Farben[a]), Color.Parse(palette.Farben[b])));
        }
        foreach (var (a, b, t) in Mischungen)
        {
            Setzen(MischSchluessel(a, b, t), new SolidColorBrush(Color.Parse(Farbwelt.Mischen(palette.Farben[a], palette.Farben[b], t))));
        }
        return liste;
    }

    private static readonly HashSet<(string, string)> Paare = [];

    /// <summary>
    /// A 0.12.2: Verlauf von links nach rechts zwischen zwei Farben der Farbwelt (z. B. accent, purple wie
    /// GradientBar am Handy). Liefert den Ressourcen-Schluessel; jeder Farbwechsel rechnet ihn neu.
    /// </summary>
    public static string Paar(string a, string b)
    {
        if (Paare.Add((a, b)))
        {
            Ressourcen.Setzen(PaarSchluessel(a, b), Waagerecht(Color.Parse(Aktuell.Farben[a]), Color.Parse(Aktuell.Farben[b])));
        }
        return PaarSchluessel(a, b);
    }

    private static readonly HashSet<(string, string, double)> Mischungen = [];

    /// <summary>A 0.12.2: Mischfarbe mix(a, b, t) wie am Handy (z. B. Unterzeile im Banner); liefert den Ressourcen-Schluessel.</summary>
    public static string Mischung(string a, string b, double t)
    {
        if (Mischungen.Add((a, b, t)))
        {
            Ressourcen.Setzen(MischSchluessel(a, b, t), new SolidColorBrush(Color.Parse(Farbwelt.Mischen(Aktuell.Farben[a], Aktuell.Farben[b], t))));
        }
        return MischSchluessel(a, b, t);
    }

    /// <summary>Name einer Mischfarbe fuer Zeichnungen, die Farben selbst aufloesen (Ringe).</summary>
    public static string MischName(string a, string b, double t) => a + "|" + b + "|" + t.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Farbe der aktuellen Farbwelt zu einem Namen ("accent") oder einer Mischfarbe aus <see cref="MischName"/>.</summary>
    public static string Hex(string name)
    {
        var teile = name.Split('|');
        if (teile.Length == 3)
        {
            return Farbwelt.Mischen(Hex(teile[0]), Hex(teile[1]), double.Parse(teile[2], System.Globalization.CultureInfo.InvariantCulture));
        }
        return Aktuell.Farben.TryGetValue(name, out var hex) ? hex : "#808080";
    }

    private static string MischSchluessel(string a, string b, double t) =>
        "Mischung." + a + "." + b + "." + t.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string PaarSchluessel(string a, string b) => "Paar." + a + "." + b;

    private static LinearGradientBrush Waagerecht(Color von, Color bis) => new(von, bis);

    /// <summary>Bindet eine Eigenschaft an eine Farb-Ressource (wie DynamicResource in XAML).</summary>
    public static T Farbe<T>(this T element, Merkmal eigenschaft, string schluessel) where T : Control
    {
        element.Bind(eigenschaft, element.GetResourceObservable(schluessel));
        return element;
    }
}
