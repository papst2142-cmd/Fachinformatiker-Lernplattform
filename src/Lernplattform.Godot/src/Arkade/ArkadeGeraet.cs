using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Merkt sich, womit gerade gespielt wird, damit Schilder, Fadenkreuz und Hinweise dazu passen. Haengt an jedem
/// <see cref="ArkadeSpiel"/> (<c>Geraet</c>) und hoert nur zu. Einzige Eingabe, die es schluckt: eine
/// stehende Achse, die niemand bewegt hat (ARK-80).
/// </summary>
public sealed partial class ArkadeGeraet : Node
{
    public enum Art { Tastatur, Controller, Finger }

    public Art Jetzt { get; private set; }

    /// <summary>Es wird mit der Maus gezielt: sie wurde bewegt oder geklickt, seitdem kam kein Controller.</summary>
    public bool Maus { get; private set; }

    /// <summary>So weit (Bildpunkte) muss die Maus wandern, damit sie zielt; ein zitternder Zeiger kommt nie so weit.</summary>
    public const float MausWeg = 3;

    private Vector2 _weg;

    /// <summary>Kommt bei jedem Wechsel zwischen Tastatur, Controller und Finger.</summary>
    public event Action? Gewechselt;

    public ArkadeGeraet()
    {
    }

    public override void _EnterTree()
    {
        Input.Singleton.JoyConnectionChanged += Verbunden;
        ArkadeEingabe.AchsenPruefen();
    }

    public override void _ExitTree() => Input.Singleton.JoyConnectionChanged -= Verbunden;

    private static void Verbunden(long geraet, bool da) => ArkadeEingabe.GeraetGewechselt((int)geraet);

    public ArkadeGeraet(bool touch)
    {
        Name = "Geraet";
        ProcessMode = ProcessModeEnum.Always;
        Jetzt = touch ? Art.Finger : Art.Tastatur;
    }

    /// <summary>Spieler nutzt die Tasten zum Zielen: bis zur naechsten Mausbewegung zielt die Maus nicht mehr.</summary>
    public void MausAus() => (Maus, _weg) = (false, Vector2.Zero);

    public override void _Input(InputEvent e)
    {
        ArkadeEingabe.GeistLoslassen();
        switch (e)
        {
            // aus Fingern erzeugte Mausereignisse zaehlen nicht
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }:
                break;
            case InputEventMouseMotion m:
                // zusammenzaehlen statt je Bild messen: bei vielen Bildern je Sekunde ist jedes einzelne Stueck kleiner als ein, zwei Bildpunkte
                _weg += m.Relative;
                if (_weg.Length() > MausWeg)
                {
                    MausAn();
                }
                break;
            case InputEventMouseButton { Pressed: true }:
                MausAn();
                break;
            // EE-W62h 10: nur Tasten einer echten Tastatur; Lautstaerke (auch das Bildschirmfoto am Tablet = Ein/Aus + Leiser), Zurueck-Geste und Medientasten nicht
            case InputEventKey { Pressed: true } k when IstTastatur(k.Keycode, DisplayServer.HasHardwareKeyboard()):
                Wechseln(Art.Tastatur);
                break;
            // ARK-80: eine stehende Achse (ausgeschalteter Controller) zaehlt nicht und schaltet nicht auf Controller um
            // Sie bedient auch keine Tafel: Godot gaebe das Ereignis sonst an die Bedienelemente weiter (Auswahl wandert, Regler verstellen sich).
            case InputEventJoypadMotion j when !ArkadeEingabe.AchseGesehen(j):
                GetViewport().SetInputAsHandled();
                break;
            case InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion j2 when Math.Abs(j2.AxisValue) > 0.5f:
                MausAus();
                Wechseln(Art.Controller);
                break;
            case InputEventScreenTouch { Pressed: true }:
                MausAus();
                Wechseln(Art.Finger);
                break;
        }
    }

    /// <summary>
    /// Zaehlt diese Taste als Tastatur (Schilder zeigen dann Tasten)? Nicht, wenn keine Tastatur angeschlossen ist (Android/iOS: Godot weiss es, sonst immer eine da),
    /// und nie fuer Tasten, die auch ein Tablet ohne Tastatur hat oder schickt: Lautstaerke, Zurueck, Medien, Start-Tasten (EE-W62h 10: Nicos Lenovo zeigte WASD).
    /// </summary>
    public static bool IstTastatur(Key taste, bool tastaturDa) => tastaturDa && taste is not (Key.None or Key.Unknown or Key.Volumedown or Key.Volumeup or Key.Volumemute
        or Key.Back or Key.Forward or Key.Menu or Key.Homepage or Key.Search or Key.Standby or Key.Refresh or Key.Stop or Key.Favorites or Key.Openurl
        or Key.Mediaplay or Key.Mediastop or Key.Mediaprevious or Key.Medianext or Key.Mediarecord or Key.Launchmail or Key.Launchmedia
        or Key.Launch0 or Key.Launch1 or Key.Launch2 or Key.Launch3 or Key.Launch4 or Key.Launch5 or Key.Launch6 or Key.Launch7 or
        Key.Launch8 or Key.Launch9 or Key.Launcha or Key.Launchb or Key.Launchc or Key.Launchd or Key.Launche or Key.Launchf);

    private void MausAn()
    {
        (Maus, _weg) = (true, Vector2.Zero);
        Wechseln(Art.Tastatur);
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
