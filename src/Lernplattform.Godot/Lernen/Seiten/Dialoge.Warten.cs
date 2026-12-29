using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Wartefenster wie Dialog.Warten der App: abgedunkelte Flaeche, mittig eine Karte (hoechstens 560, Rand 16) mit dem Text
/// (Mittel fett), ohne Knoepfe; jede Eingabe bleibt hier (nichts darunter laesst sich bedienen). Weg mit Dispose.
/// </summary>
internal static partial class Dialoge
{
    public static IDisposable Warten(Node wirt, Palette p, string text)
    {
        var ebene = new WarteEbene { MouseFilter = Control.MouseFilterEnum.Stop };
        ebene.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var dunkel = new ColorRect { Color = new Color(0, 0, 0, 0x99 / 255f), MouseFilter = Control.MouseFilterEnum.Stop };
        dunkel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ebene.AddChild(dunkel);
        var mitte = new CenterContainer();
        mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var karte = AppStil.Karte(AppStil.Text(text, AppStil.Mittel, true, AppStil.F(p, "text")), p);
        karte.AccessibilityName = text;
        var fenster = wirt.GetViewport().GetVisibleRect().Size;
        karte.CustomMinimumSize = new Vector2(Mathf.Min(560, fenster.X - 32), 0);
        mitte.AddChild(karte);
        ebene.AddChild(mitte);
        var schicht = new CanvasLayer { Layer = 50 };
        schicht.AddChild(ebene);
        wirt.GetTree().Root.AddChild(schicht);
        ebene.FocusMode = Control.FocusModeEnum.All;
        ebene.CallDeferred(Control.MethodName.GrabFocus);
        return new Weg(() =>
        {
            if (GodotObject.IsInstanceValid(schicht))
            {
                schicht.QueueFree();
            }
        });
    }

    private sealed partial class WarteEbene : Control
    {
        public override void _GuiInput(InputEvent e) => AcceptEvent();

        public override void _UnhandledInput(InputEvent e) => GetViewport().SetInputAsHandled();
    }

    private sealed class Weg(Action weg) : IDisposable
    {
        public void Dispose() => weg();
    }
}
