using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62k): eine anklickbare Flaeche ohne Knopf-Klasse (Kachel, Listenzeile, Antwortzeile) ist mit Controller und
/// Tastatur genauso bedienbar wie ein Godot-Knopf: sie nimmt den Fokus (Steuerkreuz, Pfeile, Tab), zeigt dann den Fokusring der Knoepfe
/// (<see cref="AppStil.FokusRing"/>, nur nach Controller oder Tastatur: <see cref="Control.HasFocus(bool)"/> mit versteckten Fokus) und
/// loest mit <c>ui_accept</c> aus (Enter, Leertaste, Controller-Knopf "Handeln" aus der Belegung). Fund Funktionsprobe: die Kacheln
/// der Seite "Lernen" nahmen den Fokus, aber der Controller-Knopf wirkte nicht (nur Enter/Leertaste waren abgefragt). Maus und Finger
/// behandelt die Flaeche weiter selbst. Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: kein Ausloesen per Controller/Tastatur.
/// </summary>
internal static class Klickflaeche
{
    /// <summary>Bestaetigen per Tastatur oder Controller (Godot-Aktion <c>ui_accept</c>), ohne Tastenwiederholung.</summary>
    public static bool Bestaetigt(InputEvent e) => !GodotSpiel.Haupt.EingabeOhneLoesung && e.IsActionPressed("ui_accept") && !e.IsEcho();

    public static void Bedienbar(Control flaeche, Palette p, float ecke, Action ausloesen)
    {
        flaeche.FocusMode = Control.FocusModeEnum.All;
        var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = p.Hell ? Colors.Black : Colors.White, AntiAliasing = true };
        ring.SetBorderWidthAll(2);
        ring.SetCornerRadiusAll((int)ecke);
        ring.SetExpandMarginAll(3);
        flaeche.FocusEntered += flaeche.QueueRedraw;
        flaeche.FocusExited += flaeche.QueueRedraw;
        flaeche.Draw += () =>
        {
            if (flaeche.HasFocus(true))
            {
                flaeche.DrawStyleBox(ring, new Rect2(Vector2.Zero, flaeche.Size));
            }
        };
        flaeche.GuiInput += e =>
        {
            if (Bestaetigt(e))
            {
                flaeche.AcceptEvent();
                ausloesen();
            }
        };
    }
}
