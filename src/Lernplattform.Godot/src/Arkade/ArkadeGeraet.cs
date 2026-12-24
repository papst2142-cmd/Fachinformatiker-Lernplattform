using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Merkt sich, womit gerade gespielt wird, damit Schilder, Fadenkreuz und Hinweise dazu passen. Haengt an jedem
/// <see cref="ArkadeSpiel"/> (<c>Geraet</c>) und hoert nur zu, es schluckt keine Eingabe.
/// </summary>
public sealed partial class ArkadeGeraet : Node
{
    public enum Art { Tastatur, Controller, Finger }

    public Art Jetzt { get; private set; }

    /// <summary>Es wird mit der Maus gezielt: sie wurde bewegt oder geklickt, seitdem kam kein Controller.</summary>
    public bool Maus { get; private set; }

    /// <summary>Kommt bei jedem Wechsel zwischen Tastatur, Controller und Finger.</summary>
    public event Action? Gewechselt;

    public ArkadeGeraet()
    {
    }

    public ArkadeGeraet(bool touch)
    {
        Name = "Geraet";
        ProcessMode = ProcessModeEnum.Always;
        Jetzt = touch ? Art.Finger : Art.Tastatur;
    }

    /// <summary>Spieler nutzt die Tasten zum Zielen: bis zur naechsten Mausbewegung zielt die Maus nicht mehr.</summary>
    public void MausAus() => Maus = false;

    public override void _Input(InputEvent e)
    {
        switch (e)
        {
            // aus Fingern erzeugte Mausereignisse zaehlen nicht
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }:
                break;
            case InputEventMouseMotion m when m.Relative.Length() > 1.5f:
            case InputEventMouseButton { Pressed: true }:
                Maus = true;
                Wechseln(Art.Tastatur);
                break;
            case InputEventKey { Pressed: true }:
                Wechseln(Art.Tastatur);
                break;
            case InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion j when Math.Abs(j.AxisValue) > 0.5f:
                Maus = false;
                Wechseln(Art.Controller);
                break;
            case InputEventScreenTouch { Pressed: true }:
                Maus = false;
                Wechseln(Art.Finger);
                break;
        }
    }

    private void Wechseln(Art neu)
    {
        if (neu != Jetzt)
        {
            Jetzt = neu;
            Gewechselt?.Invoke();
        }
    }
}
