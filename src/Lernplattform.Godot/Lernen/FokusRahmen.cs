using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62k, Fund Controller-Bilder): viele Felder der App zeichnen keinen eigenen Fokusring (Seitenleiste,
/// Klappkarten der Optionen, Auswahlkreise, Schalter, Antworten; ihre Flaeche "focus" ist leer wie in der App, dort zeichnete Fluent
/// den Ring). Mit dem Controller sah man darum nicht, wo man steht. Hier an EINER Stelle fuer alle: liegt der Fokus nach Controller
/// oder Tastatur auf einem Feld ohne eigenen Ring, zeichnet diese Ebene ueber allem den Ring der App (<see cref="AppStil.FokusRing"/>:
/// 2 breit, 3 ausserhalb, schwarz bzw. weiss, Rundung der Flaeche). Nach Maus oder Finger nichts (Bild wie bisher). Zeichnet nur neu,
/// wenn sich Feld, Lage oder Eingabe aendern.
/// </summary>
internal sealed partial class FokusRahmen : Control
{
    private readonly Func<Palette> _palette;
    private readonly Func<bool> _zeigen;
    private Control? _feld;
    private Rect2 _lage;

    public FokusRahmen(Func<Palette> palette, Func<bool> zeigen)
    {
        (_palette, _zeigen) = (palette, zeigen);
        MouseFilter = MouseFilterEnum.Ignore;
        FocusMode = FocusModeEnum.None;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Aktiv = this;
    }

    /// <summary>Zuletzt angelegter Rahmen (eine App, ein Lern-Start); nur fuer die Controller-Probe.</summary>
    public static FokusRahmen? Aktiv { get; private set; }

    /// <summary>Feld, um das der Ring gezeichnet wird (null = keins); nur fuer Proben.</summary>
    public Control? Feld => _feld;

    public override void _Process(double delta)
    {
        var feld = _zeigen() && GetViewport().GuiGetFocusOwner() is { } f && IsInstanceValid(f) && f.IsVisibleInTree() && OhneEigenenRing(f) ? f : null;
        var lage = feld is null ? default : new Rect2(feld.GetGlobalTransformWithCanvas().Origin, feld.Size * feld.GetGlobalTransformWithCanvas().Scale);
        if (feld != _feld || lage != _lage)
        {
            (_feld, _lage) = (feld, lage);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_feld is null || !IsInstanceValid(_feld))
        {
            return;
        }
        var flaeche = _feld.HasThemeStylebox("normal") ? _feld.GetThemeStylebox("normal") : new StyleBoxEmpty();
        DrawStyleBox(AppStil.FokusRing(_palette(), flaeche), _lage);
    }

    /// <summary>Zeichnet das Feld im Fokus selbst nichts (Flaeche "focus" fehlt oder ist leer)?</summary>
    internal static bool OhneEigenenRing(Control c) =>
        !c.HasThemeStylebox("focus") || c.GetThemeStylebox("focus") is StyleBoxEmpty;
}
