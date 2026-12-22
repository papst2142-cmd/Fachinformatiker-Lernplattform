namespace Stadtbau.Messung;

/// <summary>Maus und Finger des Start-Tests: jeder Druck geht durch die Wurzel wie von der Hand, mit Trefferpruefung und Bildlauf.</summary>
public static partial class StadtbauMessung
{
    private static Bausteine.Wurzel Wurzel(Control c) => TopLevel.GetTopLevel(c) ?? throw new InvalidOperationException("Element ist in keinem Fenster");

    private static Point ImFenster(Control c, Point p) => c.TranslatePoint(p, Wurzel(c)) ?? p;

    private static double Jetzt => Dispatcher.UIThread.Uhr();

    /// <summary>Ein Finger oder die Maus; Stellen gelten im genannten Element.</summary>
    private sealed class Zeiger(PointerType art, MouseButton taste = MouseButton.Left, KeyModifiers umschalt = KeyModifiers.None)
    {
        // weit weg von den Nummern echter Finger, damit ein echter Zeiger den Test nicht stoert
        private static int _naechste = 1000;
        private readonly int _id = ++_naechste;

        public void Ab(Control c, Point p) => Wurzel(c).ZeigerAb(_id, art, ImFenster(c, p), taste, umschalt, Jetzt);

        public void Bewegt(Control c, Point p) => Wurzel(c).ZeigerBewegt(_id, art, ImFenster(c, p), umschalt, Jetzt);

        public void Auf(Control c, Point p) => Wurzel(c).ZeigerAuf(_id, art, ImFenster(c, p), taste, umschalt, Jetzt);

        public void Klick(Control c, Point p)
        {
            Ab(c, p);
            Auf(c, p);
        }
    }

    /// <summary>Wie „Aktivieren“ am Screenreader: ohne Maus und Finger; null, wenn der Knopf keinen Namen hat oder gesperrt ist.</summary>
    private static Action? Aufruf(Control? c) =>
        c is Button { IsEffectivelyEnabled: true } k && Vorlesename.Von(k) is not null ? k.Ausloesen : null;
}
