using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62k): die ganze App mit dem Controller (und der Tastatur) bedienen, an EINER Stelle fuer alle Seiten, mit
/// Godots eigener Fokus-Fuehrung (<c>ui_up/down/left/right/accept/cancel</c>, aus der Belegung gefuellt). Godot sucht den naechsten
/// Fokus nur im sichtbaren Teil einer Bildlauf-Liste (Fund Funktionsprobe: Dashboard "Vorheriger Monat" unter dem Rand war mit dem
/// Steuerkreuz nie erreichbar). Darum hier: (1) kommt "hoch"/"runter" unbehandelt an, geht der Fokus auf das naechste Feld in
/// dieser Richtung in derselben Liste (auch unter dem Rand), sonst rollt die Liste um eine halbe Hoehe; (2) wechselt der Fokus nach Controller oder Tastatur,
/// rollt die Liste ihn ganz ins Bild (Godots <c>follow_focus</c> taete das auch nach einem Mausklick; Maus und Finger bleiben wie
/// bisher). Der Fokusring zeigt sich nur nach Controller oder Tastatur (Godot-Vorgabe <c>gui/common/show_focus_state_on_pointer_event</c>
/// = 1: nach Zeiger nur bei Feldern mit Texteingabe). Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: alles das aus.
/// </summary>
public partial class LernStart
{
    /// <summary>Kam die letzte Eingabe von Maus oder Finger (dann rollt ein Fokuswechsel nichts)?</summary>
    private static bool _zeigerZuletzt = true;

    private static void FokusEingabe(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true }:
                _zeigerZuletzt = true;
                break;
            case InputEventKey { Pressed: true } or InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion m when Math.Abs(m.AxisValue) > 0.5f:
                _zeigerZuletzt = false;
                break;
        }
    }

    private void FokusFuehrungAnmelden()
    {
        if (GodotSpiel.Haupt.EingabeOhneLoesung)
        {
            return;
        }
        GetViewport().GuiFocusChanged += c =>
        {
            if (_zeigerZuletzt || !IsInstanceValid(c))
            {
                return;
            }
            for (var n = c.GetParent(); n is not null; n = n.GetParent())
            {
                if (n is ScrollContainer s)
                {
                    s.EnsureControlVisible(c);
                }
            }
        };
    }

    /// <summary>
    /// "Hoch"/"runter" ohne Ziel im sichtbaren Teil: das naechste Feld in dieser Richtung in derselben Bildlauf-Liste (auch unter dem
    /// Rand) bekommt den Fokus und wird ins Bild gerollt; gibt es keins mehr, rollt die Liste um eine halbe Hoehe (langer Text ohne
    /// Knopf). true = behandelt.
    /// </summary>
    private bool WeiterRollen(InputEvent e)
    {
        var runter = e.IsAction("ui_down");
        if ((!runter && !e.IsAction("ui_up")) || GetViewport().GuiGetFocusOwner() is not { } feld)
        {
            return false;
        }
        var hier = feld.GetGlobalRect();
        for (var n = feld.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is not ScrollContainer { VerticalScrollMode: not ScrollContainer.ScrollMode.Disabled } s)
            {
                continue;
            }
            // naechstes Feld: zuerst der kleinste senkrechte Abstand, dann der kleinste waagerechte (wie Godots Richtungssuche)
            Control? ziel = null;
            var bestes = (float.MaxValue, float.MaxValue);
            foreach (var c in Felder(s))
            {
                var r = c.GetGlobalRect();
                var abstand = runter ? r.Position.Y - hier.End.Y : hier.Position.Y - r.End.Y;
                if (c == feld || abstand < -1)
                {
                    continue;
                }
                var wert = (Math.Max(0, abstand), Math.Abs(r.GetCenter().X - hier.GetCenter().X));
                if (wert.Item1 < bestes.Item1 - 0.5f || (Math.Abs(wert.Item1 - bestes.Item1) <= 0.5f && wert.Item2 < bestes.Item2))
                {
                    (ziel, bestes) = (c, wert);
                }
            }
            if (ziel is not null)
            {
                ziel.GrabFocus();
                s.EnsureControlVisible(ziel);
                return true;
            }
            var leiste = s.GetVScrollBar();
            var vorher = s.ScrollVertical;
            s.ScrollVertical = (int)Math.Clamp(vorher + (runter ? 1 : -1) * Math.Max(40, s.Size.Y / 2), leiste.MinValue, Math.Max(0, leiste.MaxValue - leiste.Page));
            if (s.ScrollVertical != vorher)
            {
                return true;
            }
            // diese Liste ist am Ende: die aeussere versuchen
        }
        return false;
    }

    /// <summary>Sichtbare Felder mit vollem Fokus unter <paramref name="wurzel"/> (ohne gesperrte Knoepfe, wie Godots Fokus-Suche).</summary>
    private static IEnumerable<Control> Felder(Node wurzel)
    {
        foreach (var k in wurzel.GetChildren())
        {
            if (k is not Control { Visible: true } c)
            {
                continue;
            }
            if (c.FocusMode == Control.FocusModeEnum.All && c is not BaseButton { Disabled: true })
            {
                yield return c;
            }
            foreach (var t in Felder(c))
            {
                yield return t;
            }
        }
    }
}
