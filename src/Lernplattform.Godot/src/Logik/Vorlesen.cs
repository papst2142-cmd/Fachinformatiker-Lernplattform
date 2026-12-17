using Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5, Sammelliste 550): die Regeln der Ansage fuer den Bildschirmleser wie <c>Views.Ansage</c>
/// und <c>Dialog.Vorlesetext</c> der App, ohne Godot (testbar). Das Sagen selbst macht <c>Haupt.Vorlesen.cs</c> (unsichtbares Label
/// mit Live-Einstellung „assertive“).
/// </summary>
public static class Vorlesen
{
    /// <summary>Unsichtbares Zeichen, das einen gleichen Text zum neuen Text macht.</summary>
    public const string Unsichtbar = "\u200B";

    /// <summary>
    /// Neuer Inhalt der Ansage-Zeile. Wie <c>Ansage.Sagen</c>: gleicher Text zweimal hintereinander wird wieder gelesen. Die App
    /// leert die Zeile dafuer kurz; Godot meldet nur den Endstand eines Bildes, darum haengt hier ein unsichtbares Zeichen an.
    /// </summary>
    public static string Zeile(string bisher, string text) => bisher == text ? text + Unsichtbar : text;

    /// <summary>
    /// Was der Bildschirmleser beim Oeffnen eines Fensters liest, wie <c>Dialog.Vorlesetext</c> der App: Titel, dann jeder Text des
    /// Inhalts (ohne Texte in Knoepfen und Eingabefeldern), getrennt mit „. “, ohne unsichtbare Zeichen.
    /// </summary>
    public static string Dialogtext(string titel, object inhalt)
    {
        var texte = new List<string>();
        if (inhalt is Control c)
        {
            Sammeln(c, texte);
        }
        else if (inhalt?.ToString() is { } s)
        {
            texte.Add(s);
        }
        return string.Join(". ", texte.Where(x => !string.IsNullOrWhiteSpace(x)).Prepend(titel)).Replace(Unsichtbar, "", StringComparison.Ordinal);
    }

    private static void Sammeln(Control c, List<string> texte)
    {
        if (c is Button or TextBox)
        {
            return;
        }
        if (c is TextBlock t)
        {
            texte.Add(t.Text);
        }
        foreach (var k in c.Kinder)
        {
            Sammeln(k, texte);
        }
    }
}
