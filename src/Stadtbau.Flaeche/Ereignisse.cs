namespace Stadtbau.Bausteine;

[Flags]
public enum RoutingStrategies
{
    Direct = 1,
    Tunnel = 2,
    Bubble = 4,
}

/// <summary>Ereignis, das den Weg von der Wurzel zum Ziel (Tunnel) und zurueck (Bubble) laeuft.</summary>
public class RoutedEvent(string name, RoutingStrategies wege)
{
    public string Name { get; } = name;
    public RoutingStrategies Wege { get; } = wege;

    public override string ToString() => Name;
}

/// <summary>Ereignis mit der Art seiner Angaben, damit ein Handler sie ohne Umwandeln bekommt.</summary>
public sealed class RoutedEvent<T>(string name, RoutingStrategies wege) : RoutedEvent(name, wege) where T : RoutedEventArgs;

public class RoutedEventArgs(RoutedEvent? ereignis = null) : EventArgs
{
    public RoutedEvent? RoutedEvent { get; set; } = ereignis;
    public bool Handled { get; set; }
    public Control? Source { get; set; }

    /// <summary>Gerade laufende Richtung.</summary>
    public RoutingStrategies Route { get; internal set; }
}

[Flags]
public enum KeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Meta = 8,
}

public enum Key
{
    None, Back, Tab, Enter, Escape, Space, PageUp, PageDown, End, Home, Left, Up, Right, Down, Insert, Delete,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
    Add, Subtract, OemPlus, OemMinus, OemComma, OemPeriod, LeftShift, RightShift, LeftCtrl, RightCtrl, LeftAlt, RightAlt,
    Apps,
}

public sealed class KeyEventArgs(RoutedEvent? ereignis = null) : RoutedEventArgs(ereignis)
{
    public Key Key { get; init; }
    public KeyModifiers KeyModifiers { get; init; }
}

public sealed class TextInputEventArgs(RoutedEvent? ereignis = null) : RoutedEventArgs(ereignis)
{
    public string? Text { get; init; }
}

public enum PointerType
{
    Mouse,
    Touch,
    Pen,
}

public enum MouseButton
{
    None,
    Left,
    Right,
    Middle,
}

/// <summary>Ein Zeiger: die Maus oder ein Finger. Wer ihn festhaelt, bekommt alle weiteren Ereignisse.</summary>
public interface IPointer
{
    int Id { get; }
    PointerType Type { get; }
    bool IsPrimary { get; }
    Control? Captured { get; }

    void Capture(Control? ziel);
}

public readonly record struct PointerPointProperties(bool IsLeftButtonPressed, bool IsRightButtonPressed = false, bool IsMiddleButtonPressed = false);

public readonly record struct PointerPoint(IPointer Pointer, Point Position, PointerPointProperties Properties);

public class PointerEventArgs(RoutedEvent? ereignis, IPointer zeiger, Point ort, PointerPointProperties tasten, KeyModifiers umschalt, ulong zeit = 0)
    : RoutedEventArgs(ereignis)
{
    public IPointer Pointer { get; } = zeiger;
    public PointerPointProperties Properties { get; } = tasten;
    public KeyModifiers KeyModifiers { get; } = umschalt;

    /// <summary>Millisekunden.</summary>
    public ulong Timestamp { get; } = zeit;

    /// <summary>Ort im Fenster.</summary>
    internal Point Ort { get; } = ort;

    public Point GetPosition(Control? zu) => zu is null ? Ort : zu.VomFenster(Ort);

    public PointerPoint GetCurrentPoint(Control? zu) => new(Pointer, GetPosition(zu), Properties);
}

public sealed class PointerPressedEventArgs(IPointer zeiger, Point ort, PointerPointProperties tasten, KeyModifiers umschalt, int klicks, ulong zeit = 0)
    : PointerEventArgs(Control.PointerPressedEvent, zeiger, ort, tasten, umschalt, zeit)
{
    public int ClickCount { get; } = klicks;
}

public sealed class PointerReleasedEventArgs(IPointer zeiger, Point ort, PointerPointProperties tasten, KeyModifiers umschalt, MouseButton taste, ulong zeit = 0)
    : PointerEventArgs(Control.PointerReleasedEvent, zeiger, ort, tasten, umschalt, zeit)
{
    public MouseButton InitialPressMouseButton { get; } = taste;
}

public sealed class PointerWheelEventArgs(IPointer zeiger, Point ort, Vector delta, KeyModifiers umschalt, ulong zeit = 0)
    : PointerEventArgs(Control.PointerWheelChangedEvent, zeiger, ort, default, umschalt, zeit)
{
    public Vector Delta { get; } = delta;
}

public sealed class PointerCaptureLostEventArgs(IPointer zeiger) : RoutedEventArgs(Control.PointerCaptureLostEvent)
{
    public IPointer Pointer { get; } = zeiger;
}

public enum HoldingState
{
    Started,
    Completed,
    Canceled,
}

/// <summary>Langer Druck mit dem Finger.</summary>
public sealed class HoldingRoutedEventArgs(HoldingState stand, Point ort) : RoutedEventArgs(Control.HoldingEvent)
{
    public HoldingState HoldingState { get; } = stand;
    public Point Position { get; } = ort;
}

public enum NavigationMethod
{
    Unspecified,
    Tab,
    Directional,
    Pointer,
}

public sealed class GotFocusEventArgs(NavigationMethod art) : RoutedEventArgs(Control.GotFocusEvent)
{
    public NavigationMethod NavigationMethod { get; } = art;
}

public sealed class SizeChangedEventArgs(Size alt, Size neu) : RoutedEventArgs
{
    public Size PreviousSize { get; } = alt;
    public Size NewSize { get; } = neu;
}

public enum KeyboardNavigationMode
{
    Continue,
    Cycle,
}
