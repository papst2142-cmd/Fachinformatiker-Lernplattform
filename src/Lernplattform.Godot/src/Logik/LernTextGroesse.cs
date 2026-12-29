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
        var laengstes = woerter.Select(w => (Wort: w, Breite: wortBreite(w, soll))).MaxBy(x => x.Breite);
        if (laengstes.Breite <= breite || soll <= untergrenze)
        {
            return soll;
        }
        // Mac-Fix A 1.68.1 (Antworten der Lernseite): Ergebnis wie das schrittweise Verkleinern (groesste Groesse, in der das Wort passt,
        // nie unter untergrenze), aber vom Schaetzwert aus (Breite waechst etwa mit der Groesse): 2 bis 3 Messungen statt bis zu 14, jede
        // neue Groesse kostet in Godot eine eigene Schrift (Messpunkt lernen_oeffnen)
        var g = Math.Clamp((int)(soll * breite / laengstes.Breite), untergrenze, soll - 1);
        if (wortBreite(laengstes.Wort, g) <= breite)
        {
            while (g + 1 < soll && wortBreite(laengstes.Wort, g + 1) <= breite)
            {
                g++;
            }
            return g;
        }
        while (g > untergrenze && wortBreite(laengstes.Wort, g) > breite)
        {
            g--;
        }
        return g;
    }
}
