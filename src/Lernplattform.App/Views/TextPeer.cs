using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace Lernplattform.Views;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Frage 2 = a): Vorlese-Eintrag fuer einen gezeichneten Teil (Kalendertag, Thema). Kein
/// Element, kein Layout; Lage im gezeichneten Element ueber <paramref name="lage"/>.
/// </summary>
internal sealed class TextPeer(Control wirt, string name, Func<Rect> lage) : AutomationPeer
{
    private AutomationPeer? _eltern;

    protected override void BringIntoViewCore() => wirt.BringIntoView(lage());
    protected override string? GetAcceleratorKeyCore() => null;
    protected override string? GetAccessKeyCore() => null;
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    protected override string? GetAutomationIdCore() => null;

    protected override Rect GetBoundingRectangleCore() =>
        TopLevel.GetTopLevel(wirt) is Visual wurzel && wirt.TransformToVisual(wurzel) is { } m ? lage().TransformToAABB(m) : default;

    protected override IReadOnlyList<AutomationPeer> GetOrCreateChildrenCore() => [];
    protected override string GetClassNameCore() => "Text";
    protected override AutomationPeer? GetLabeledByCore() => null;
    protected override string? GetNameCore() => name;
    protected override AutomationPeer? GetParentCore() => _eltern;
    protected override bool HasKeyboardFocusCore() => false;
    protected override bool IsContentElementCore() => true;
    protected override bool IsControlElementCore() => true;
    protected override bool IsEnabledCore() => true;
    protected override bool IsKeyboardFocusableCore() => false;
    protected override void SetFocusCore() { }
    protected override bool ShowContextMenuCore() => false;

    protected override bool TrySetParent(AutomationPeer? parent)
    {
        _eltern = parent;
        return true;
    }
}
