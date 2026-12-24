using System;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Der Mauszeiger der Laternenwacht. Am PC gilt er immer, vom ersten Bild an und ohne dass die Maus erst bewegt werden muss; nur wer wirklich einen Stick,
/// einen Knopf des Controllers oder einen Finger benutzt, schaltet um, die naechste Mausbewegung schaltet zurueck. Ob der PC einen Touchschirm hat, ist egal.
/// Bilder: Goldpfeil, ueber Gegnern ein Schwert (Zeiger des Betriebssystems, laeuft also auch bei langsamen Bildern fluessig).
/// </summary>
public sealed partial class WachtZeiger : Node
{
    /// <summary>Ein Stick in Ruhe meldet bis etwa 0,2; erst darueber hat ihn jemand bewegt.</summary>
    private const float StickBewegt = 0.35f;

    private Texture2D? _pfeil, _klinge;
    private bool _gegner;
    private float _mass;

    public bool Maus { get; private set; }

    public WachtZeiger()
    {
    }

    public WachtZeiger(bool nurFinger)
    {
        Maus = !nurFinger;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Input(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }: break;
            case InputEventMouseMotion m when m.Relative != Vector2.Zero: Setzen(true); break;
            case InputEventMouseButton { Pressed: true }: Setzen(true); break;
            case InputEventJoypadButton { Pressed: true }: Setzen(false); break;
            case InputEventJoypadMotion j when j.Axis <= JoyAxis.RightY && Math.Abs(j.AxisValue) > StickBewegt: Setzen(false); break;
            case InputEventScreenTouch { Pressed: true }: Setzen(false); break;
        }
    }

    private void Setzen(bool maus)
    {
        if (Maus == maus) { return; }
        Maus = maus;
        Input.MouseMode = maus ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
    }

    /// <summary>Zeigerbilder in der Groesse zum Fenster.</summary>
    public void Bilder(WachtZeichen z, float mass)
    {
        _mass = mass;
        (_pfeil, _klinge) = (z.Bild("pfeil", mass), z.Bild("klinge", mass));
        Zeigen();
    }

    /// <summary>true = der Zeiger steht auf einem Gegner.</summary>
    public void Ueber(bool gegner)
    {
        if (_gegner == gegner) { return; }
        _gegner = gegner;
        Zeigen();
    }

    // Spitzen der Bilder: Pfeil bei 4/3, Klinge bei 6/6 von 64
    private void Zeigen() => Input.SetCustomMouseCursor(_gegner ? _klinge : _pfeil, Input.CursorShape.Arrow, (_gegner ? new Vector2(6, 6) : new Vector2(4, 3)) * _mass);

    public override void _ExitTree()
    {
        Input.SetCustomMouseCursor(null);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }
}

/// <summary>Eigene Aufgaben dieses Spiels neben der gemeinsamen Belegung; nach dem Spiel sind sie wieder weg.</summary>
public static class WachtTasten
{
    public const string Kraft1 = "wacht_kraft1", Kraft2 = "wacht_kraft2", Stehen = "wacht_stehen";

    private static readonly (string Name, InputEvent[] Womit)[] Alle =
    [
        (Kraft1, [new InputEventMouseButton { ButtonIndex = MouseButton.Right, Device = -1 }, new InputEventJoypadButton { ButtonIndex = JoyButton.RightShoulder, Device = -1 }]),
        (Kraft2, [new InputEventKey { Keycode = Key.Q, Device = -1 }, new InputEventJoypadButton { ButtonIndex = JoyButton.LeftShoulder, Device = -1 }]),
        (Stehen, [new InputEventKey { Keycode = Key.Shift, Device = -1 }]),
    ];

    public static void Einrichten(ArkadeKontext k)
    {
        ArkadeEingabe.Einrichten(k.Tasten);
        ArkadeEingabe.MausTaste(ArkadeBelegung.Schiessen, MouseButton.Left);
        foreach (var (name, womit) in Alle)
        {
            if (InputMap.HasAction(name)) { continue; }
            InputMap.AddAction(name);
            foreach (var e in womit) { InputMap.ActionAddEvent(name, e); }
        }
    }

    public static void Aufraeumen()
    {
        foreach (var (name, _) in Alle) { if (InputMap.HasAction(name)) { InputMap.EraseAction(name); } }
        ArkadeEingabe.Aufraeumen();
    }
}
