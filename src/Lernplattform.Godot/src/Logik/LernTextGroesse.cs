namespace Lernplattform.GodotTeil;

/// <summary>
/// Regel von Views/LernText.cs der App fuer den Godot-Teil (Lernen/LernText.cs): passt das laengste Wort eines Texts in der eingestellten
/// Schriftgroesse nicht in die Breite, wird nur dieser Text so weit verkleinert, dass das Wort ganz bleibt, nie unter die Groesse der
/// Stufe Normal. Woerter trennt jeder Leerraum. Reines C#, damit die Tests es pruefen.
/// </summary>
public static class LernTextGroesse
{
    private static readonly char[] Leerraum = [' ', '\u00a0', '\n', '\r', '\t'];

    /// <param name="wortBreite">Breite eines Worts in einer Schriftgroesse (Godot: Font.GetStringSize).</param>
    public static int Groesse(string text, float breite, int soll, int untergrenze, Func<string, int, float> wortBreite)
    {
        var woerter = text.Split(Leerraum, StringSplitOptions.RemoveEmptyEntries);
        if (woerter.Length == 0)
        {
            return soll;
        }
        var laengstes = woerter.MaxBy(w => wortBreite(w, soll))!;
        var g = soll;
        while (g > untergrenze && wortBreite(laengstes, g) > breite)
        {
            g--;
        }
        return g;
    }
}
