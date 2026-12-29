using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Haelt frisch angelegte Dinge fest, waehrend Godot sie liest. Godots C#-Anbindung haelt bei einem Aufruf nur das Objekt selbst fest, nie das Uebergebene:
/// Wer <c>new …</c> direkt in den Aufruf schreibt, erlaubt der Speicherbereinigung, es MITTEN im Aufruf wegzuraeumen (Fund und Belastungsprobe von Aeterna
/// Teil A, 28.12.2026: Absturz in <c>Window::_window_input</c>, 6 von 8 Laeufen, mit Festhalten 0 von 8). Dieselbe Ursache wie bei <c>NetzFelder</c>.
/// Knoten brauchen das nicht, sie raeumt C# nie weg.
/// </summary>
public static class ArkadeFesthalten
{
    private static readonly GodotObject?[] Zuletzt = new GodotObject?[32];
    private static int _nr;

    /// <summary>
    /// Fuer Netze, Stoffe, Rahmen und Bilder, die sofort in einen Aufruf oder eine Eigenschaft gehen: die letzten 32 bleiben am Leben, also auch dieses,
    /// bis Godot es selbst haelt. Nur vom Hauptstrang aus.
    /// </summary>
    public static T Halten<T>(T ding) where T : RefCounted
    {
        Zuletzt[_nr++ % Zuletzt.Length] = ding;
        return ding;
    }

    /// <summary>Schickt ein Eingabe-Ereignis an Godot (einziger Weg fuer <c>Input.ParseInputEvent</c>).</summary>
    public static void Senden(InputEvent e)
    {
        Input.ParseInputEvent(e);
        GC.KeepAlive(e);
    }

    /// <summary>Schickt ein Ereignis direkt in ein Fenster (einziger Weg fuer <c>Viewport.PushInput</c>).</summary>
    public static void Senden(Viewport fenster, InputEvent e)
    {
        fenster.PushInput(e, true);
        GC.KeepAlive(e);
    }
}
