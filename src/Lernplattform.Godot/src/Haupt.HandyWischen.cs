using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.64.0 (Weisung P12-916, Nico: „am Spiel-Handy kann man nicht überall scrollen“): Wurzel-Loesung an EINER Stelle fuer die
/// Rolle des Spiel-Handys. Godots Rolle (ScrollContainer) beginnt das Ziehen nur, wenn der Druck des Fingers bis zu ihr kommt; jede
/// Flaeche darunter mit MouseFilter Stop haelt ihn fest. Stop haben in Godot von Haus aus PanelContainer (Geraet, Karten, Kaesten
/// der Reiter), Panel (Schlitz), ColorRect und jedes einfache Control. Hier wird jede Flaeche in der Rolle, auch jede spaeter
/// eingesetzte (neuer Reiter, neue Liste: SceneTree.NodeAdded), auf Pass gestellt: sie bekommt den Finger weiter selbst (Tippen
/// loest aus wie bisher, <see cref="Kasten"/> und <see cref="HudRund"/> erst beim Loslassen ohne Ziehen), danach auch die Rolle.
/// Die Bildlaufleisten der Rolle behalten Stop (sie ziehen selbst). Nichts an der Optik aendert sich.
/// </summary>
public partial class Haupt
{
    /// <summary>Nur fuer die Gegenprobe der Handy-Probe (<c>--handyprobe-ohne-loesung</c>): Stand bis A 1.63.0.</summary>
    internal static bool HandyWischenOhneLoesung { get; set; }

    private ScrollContainer? _hudHandyRolle;

    /// <summary>Die Rolle des Spiel-Handys (Handy-Probe).</summary>
    internal ScrollContainer? HandyRolle => _hudHandyRolle;

    private bool _handyWischenVerbunden;

    /// <summary>Alles in <paramref name="rolle"/> (jetzt und spaeter) laesst den Finger zur Rolle durch.</summary>
    private void HandyWischenEinrichten(ScrollContainer rolle)
    {
        _hudHandyRolle = rolle;
        if (HandyWischenOhneLoesung)
        {
            return;
        }
        Durchlassen(rolle, rolle);
        if (!_handyWischenVerbunden)
        {
            _handyWischenVerbunden = true;
            GetTree().NodeAdded += HandyKnotenNeu;
        }
    }

    private void HandyKnotenNeu(Node n)
    {
        if (_hudHandyRolle is { } r && GodotObject.IsInstanceValid(r) && n is Control c && r.IsAncestorOf(c))
        {
            Durchlassen(r, c);
        }
    }

    /// <summary>Stop -> Pass fuer <paramref name="c"/> und alles darunter (ausser den Leisten der Rolle).</summary>
    private static void Durchlassen(ScrollContainer rolle, Control c)
    {
        if (c != rolle && c is not ScrollBar && c.MouseFilter == Control.MouseFilterEnum.Stop)
        {
            c.MouseFilter = Control.MouseFilterEnum.Pass;
        }
        if (c is HudRund rund)
        {
            rund.WischenDurch = true;
        }
        foreach (var k in c.GetChildren())
        {
            if (k is Control kc)
            {
                Durchlassen(rolle, kc);
            }
        }
    }
}
