using System.Diagnostics;
using Godot;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Nur Probe (Weisung EE-W5): Hilfen fuer das echte Tippen im Android-Emulator. Punkt 2: die Probe nennt das Textfeld in
/// Bildpunkten des Bildschirms (Zeile "&lt;kennwort&gt; feld x y b h"), <c>werkzeuge/oberflaechenprobe/emulator.sh</c> tippt mit
/// <c>adb shell input tap</c> in die Mitte (Godot 4.8 oeffnet die Bildschirmtastatur erst beim Tippen ins Feld; ein GrabFocus aus dem
/// Programm setzt nur den Fokus, Lauf 7 und 8: Hoehe 0), danach Hoehe der Tastatur und ob das Feld sichtbar bleibt.
/// Gleich der Datei im Lernen-Teil (src/Lernplattform.Godot/Lernen/TippProbe.cs), dort zusaetzlich die Aehnlichkeit von Texten.
/// </summary>
internal static class TippProbe
{
    /// <summary>Rechteck eines Controls in Bildpunkten des Fensters (mit der Skala des Fensters).</summary>
    public static Rect2 Bildpunkte(Control c)
    {
        var t = c.GetGlobalTransformWithCanvas();
        var vp = c.GetViewport();
        var wurzel = c.GetTree().Root;
        while (vp is Window w && w != wurzel && w.GetParent() is { } eltern)
        {
            // eingebettetes Fenster (Dialog): eigene Skala, dann Lage im einbettenden Fenster
            t = new Transform2D(0, w.Position) * w.GetFinalTransform() * t;
            vp = eltern.GetViewport();
        }
        return vp.GetFinalTransform() * t * new Rect2(Vector2.Zero, c.Size);
    }

    public static string Text(Rect2 r) => $"{(int)r.Position.X} {(int)r.Position.Y} {(int)r.Size.X} {(int)r.Size.Y}";

    /// <summary>
    /// Nennt das Feld, wartet hoechstens 30 s auf die Bildschirmtastatur (nach dem Tippen von aussen), dann 60 Bilder fuer die
    /// angepasste Flaeche, und schreibt Hoehe, Feld, Fokus und ob das Feld ueber der Tastatur steht.
    /// </summary>
    public static async Task Ablauf(Node knoten, string kennwort, Func<Control> feld, Action<int>? nachTastatur = null)
    {
        // das Feld erst in den sichtbaren Teil rollen (im Fragen-Lernen steht es unter den Antworten)
        for (var n = feld().GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer rollen)
            {
                await Bild(knoten);
                rollen.EnsureControlVisible(feld());
                break;
            }
        }
        for (var i = 0; i < 30; i++)
        {
            await Bild(knoten);
        }
        GD.Print(kennwort + " feld " + Text(Bildpunkte(feld())) + " fenster " + DisplayServer.WindowGetSize().X + " " + DisplayServer.WindowGetSize().Y);
        var uhr = Stopwatch.StartNew();
        var hoehe = 0;
        while (uhr.Elapsed.TotalSeconds < 30 && hoehe <= 0)
        {
            await Bild(knoten);
            hoehe = DisplayServer.VirtualKeyboardGetHeight();
        }
        var bis = uhr.Elapsed.TotalMilliseconds;
        nachTastatur?.Invoke(hoehe);
        for (var i = 0; i < 60; i++)
        {
            await Bild(knoten);
        }
        hoehe = DisplayServer.VirtualKeyboardGetHeight();
        var f = feld();
        var r = Bildpunkte(f);
        var frei = DisplayServer.WindowGetSize().Y - hoehe;
        GD.Print(kennwort + " Tastatur: Hoehe " + hoehe + " px nach " + (int)bis + " ms, Feld " + Text(r) + ", Fokus " + (f.HasFocus() ? "ja" : "nein")
            + ", frei bis " + frei + " px, Feld sichtbar " + (hoehe > 0 && r.End.Y <= frei && r.Position.Y >= 0 ? "ja" : "nein"));
    }

    private static async Task Bild(Node knoten) => await knoten.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
}
